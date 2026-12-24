// AI-224 (Q-2): the spike rules slice, a port of the C# oracle (FirstMatchSimulation) for first-land: Move, Attack, Gather (gold), Build (Barracks).
// Integer logic on the cell grid exactly as the oracle (so a replay can be compared), FP only for the view position (SliceUnit.Pos).
// Left out on purpose (see the AI-224 checkpoint): fog and sight, Defend/CallDefenders, worker retaliation, Advance/Raid/Guard, repair, production,
// wood and stone gathering, walls, towers, missiles, progression, computer player. All state is in the Frame; no mutable statics.
namespace Quantum
{
    using System;
    using Photon.Deterministic;
    using AshAndIron.NavCore;

    public static unsafe class SliceSim
    {
        public const int Idle = 0, Move = 1, Attack = 2, Gather = 3, Build = 4, Stop = 5;
        public const int Worker = 0, Blade = 1, Hq = 2, Barracks = 3;
        public const int Foundation = 0, Ready = 1;
        public const int W = SliceTables.Width, H = SliceTables.Height, Cells = W * H, MaxActors = 1200; // AI-226: 96 for the 30-unit slice, raised for the 1,000-unit scale run (stack arrays of pointers only)
        static readonly int[] DirX = { 0, -1, 1, 0, -1, 1, -1, 1 };
        static readonly int[] DirY = { -1, 0, 0, 1, -1, -1, 1, 1 };

        // Frame view of every unit and structure, sorted by id (the oracle's units list order, then its buildings: ids are unique across both).
        public struct Actors { public SliceUnit** A; public EntityRef* E; public int N; public NavAgent* Agent; internal StructureHit* Hits; internal int HitCount; } // Agent: the routing state of the unit being stepped (set by Step)

        public static void Collect(Frame f, Actors* a)
        {
            a->N = 0;
            var it = f.Filter<SliceUnit>();
            while (it.NextUnsafe(out var e, out var u))
            {
                if (a->N >= MaxActors) break;
                int i = a->N++;
                while (i > 0 && a->A[i - 1]->Id > u->Id) { a->A[i] = a->A[i - 1]; a->E[i] = a->E[i - 1]; i--; }
                a->A[i] = u; a->E[i] = e;
            }
        }

        public static string RoleName(int role) => role == Worker ? "Worker" : role == Blade ? "Blade" : role == Hq ? "Headquarters" : "Barracks";
        public static string OrderName(int o) => o == Idle ? "Idle" : o == Move ? "Move" : o == Attack ? "Attack" : o == Gather ? "Gather" : o == Build ? "Build" : "Stop";
        public static bool IsStructure(int role) => role >= Hq;

        public static bool Passable(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && SliceTables.MapRows[y][x] == '1';
        static bool CanStep(int x, int y, int dx, int dy) => Passable(x + dx, y + dy) && (dx == 0 || dy == 0 || (Passable(x + dx, y) && Passable(x, y + dy)));
        static int Pace(SliceUnit* u) => SliceTables.Row(u->Team, u->Role).Pace;
        static int D2(int ax, int ay, int bx, int by) => (ax - bx) * (ax - bx) + (ay - by) * (ay - by);

        // ---- world ----------------------------------------------------------------------------------------------------------------------------
        public static EntityRef Spawn(Frame f, int id, int team, int role, int x, int y, int hp, int state)
        {
            var e = f.Create();
            var u = new SliceUnit { Id = id, Team = team, Role = role, Hp = hp, X = x, Y = y, TargetX = x, TargetY = y, Order = Idle, State = state, PrevX = x, PrevY = y, SinceStep = 99, Pos = new FPVector2(x, y) };
            f.Add(e, u);
            if (!IsStructure(role)) f.Add(e, new NavAgent { GoalX = x, GoalY = y, Class = NavWorld.Land }); // AI-235b: goal cell and movement class of a walker
            return e;
        }

        // The AI-009 seat start of first-land (NewMatch): ids 1..11, the default bank 180/110/60 for both seats.
        public static void InitWorld(Frame f)
        {
            int[] roles = { Hq, Worker, Worker, Worker, Blade, Blade, Hq, Worker, Worker, Worker, Blade };
            int[] teams = { 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1 };
            int[] xs = { 5, 4, 1, 8, 8, 8, 30, 31, 34, 27, 27 }; // AI-393
            int[] ys = { 13, 10, 16, 15, 12, 14, 13, 10, 16, 15, 12 };
            for (int i = 0; i < roles.Length; i++) Spawn(f, i + 1, teams[i], roles[i], xs[i], ys[i], SliceTables.Row(teams[i], roles[i]).Hp, Ready);
            for (int i = 0; i < Cells; i++) f.Global->NavMask[i] = (byte)(Passable(i % W, i / W) ? 1 << NavWorld.Land : 0); // AI-235b: terrain into the frame's blocker array
            f.Global->NextId = 12; f.Global->Tick = 0;
            for (int t = 0; t < 2; t++) { f.Global->Bank[t * 3] = 180; f.Global->Bank[t * 3 + 1] = 110; f.Global->Bank[t * 3 + 2] = 60; }
        }

        // The parity extras of one team (the 30-unit scale): fixed ids FirstExtraId + index, so the order of two teams' spawns never changes an id.
        public static int SpawnExtras(Frame f, int team)
        {
            int n = 0;
            if (f.Global->NextId < SliceTables.FirstExtraId + SliceTables.ExtraTeam.Length) f.Global->NextId = SliceTables.FirstExtraId + SliceTables.ExtraTeam.Length; // reserve every extra id (the oracle spawns them all first)
            for (int i = 0; i < SliceTables.ExtraTeam.Length; i++)
            {
                if (SliceTables.ExtraTeam[i] != team) continue;
                int role = SliceTables.ExtraRole[i], id = SliceTables.FirstExtraId + i;
                Spawn(f, id, team, role, SliceTables.ExtraX[i], SliceTables.ExtraY[i], SliceTables.Row(team, role).Hp, Ready); n++;
            }
            return n;
        }

        // AI-226 scale scenario: n units per team on fixed ids ScaleBase(team) + i (40% workers first, then blades), at pseudo-random open cells of the team's half.
        // A top-up only creates the missing ids, so the bots keep the unit count near n while the fight kills units.
        public static int ScaleBase(int team) => 1000 + team * 1000;

        public static int ScaleTopUp(Frame f, Actors* a, int team, int n)
        {
            if (n > 1000) n = 1000;
            int baseId = ScaleBase(team), nw = n * 2 / 5, made = 0; bool* present = stackalloc bool[n];
            for (int i = 0; i < n; i++) present[i] = false;
            for (int i = 0; i < a->N; i++) { int k = a->A[i]->Id - baseId; if (k >= 0 && k < n && a->A[i]->Hp > 0) present[k] = true; }
            for (int k = 0; k < n; k++)
            {
                if (present[k]) continue;
                uint h = unchecked((uint)(baseId + k) * 2654435761u + (uint)f.Global->Tick * 40503u);
                int x = (team == 0 ? 1 : 19) + (int)((h >> 8) % 16), y = 1 + (int)((h >> 16) % 24);
                for (int probe = 0; probe < 64 && !Passable(x, y); probe++) { x = (team == 0 ? 1 : 19) + (x + 1 - (team == 0 ? 1 : 19)) % 16; if (probe % 16 == 15) y = 1 + y % 24; }
                int role = k < nw ? Worker : Blade;
                Spawn(f, baseId + k, team, role, x, y, SliceTables.Row(team, role).Hp, Ready); made++;
            }
            if (f.Global->NextId < 3000) f.Global->NextId = 3000;
            return made;
        }

        // ---- orders (FirstMatchSimulation.Issue / TryBuild) ------------------------------------------------------------------------------------
        static SliceUnit* FindUnit(Actors* a, int id)
        { for (int i = 0; i < a->N; i++) if (a->A[i]->Id == id) return a->A[i]; return null; }

        static void ClearHold(SliceUnit* u) { int p = Pace(u); if (u->Movement >= p) u->Movement = p - 1; }

        // Returns "" when accepted, else a stable reason code.
        public static string Issue(Frame f, Actors* a, int team, int id, int op, int x, int y, int target)
        {
            var u = FindUnit(a, id);
            if (u == null || u->Team != team || u->Hp <= 0 || u->Role == Barracks) return "no_unit";
            if (u->Role == Hq) return "hq";
            if (op == Gather)
            {
                if (u->Role != Worker) return "not_worker";
                if (x != 0) return "gold_only"; // slice: gold is the one resource
                u->Order = Gather; u->Resource = 0; u->Work = 0; u->Cooldown = 0; ClearHold(u); return "";
            }
            if (op == Stop) { u->Order = Stop; u->TargetX = u->X; u->TargetY = u->Y; u->Work = 0; ClearHold(u); return ""; }
            if (op == Attack)
            {
                if (u->Role != Blade) return "not_combat";
                var e = FindUnit(a, target);
                if (e == null || e->Team == u->Team) return "bad_target";
                if (e->Hp <= 0) return "dead_target";
                u->Order = Attack; u->TargetX = e->X; u->TargetY = e->Y; u->Work = target; return "";
            }
            if (op != Move) return "unknown_order";
            if (!Passable(x, y)) return "blocked";
            u->Order = Move; u->TargetX = x; u->TargetY = y; u->Work = 0; ClearHold(u); return "";
        }

        // PlacementError minus the fog test: outside the map, terrain, then every live entity closer than the footprints allow.
        public static string PlacementError(Actors* a, int x, int y)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return "outside_map";
            if (!Passable(x, y)) return "terrain";
            int radius = SliceTables.Row(0, Barracks).BuildRadius; string seen = "";
            for (int i = 0; i < a->N; i++)
            {
                var e = a->A[i]; if (e->Hp <= 0) continue;
                bool structure = IsStructure(e->Role);
                long need = structure ? radius + SliceTables.Row(e->Team, e->Role).BuildRadius : radius + SliceTables.UnitRadius + 2;
                if ((long)D2(e->X, e->Y, x, y) * 1024 >= need * need) continue;
                if (seen == "") seen = structure ? "too_close" : "unit_in_way"; else if (structure) seen = "too_close";
            }
            return seen;
        }

        // Unlike the oracle (seat 0 only until Q-P5) both teams may build; the slice builds the team's Barracks only.
        public static string TryBuild(Frame f, Actors* a, int team, int workerId, int x, int y, out EntityRef site)
        {
            site = default;
            var w = FindUnit(a, workerId);
            if (w == null || w->Team != team || w->Hp <= 0 || w->Role != Worker) return "worker";
            string reason = PlacementError(a, x, y);
            if (reason != "") return reason;
            var row = SliceTables.Row(team, Barracks);
            if (f.Global->Bank[team * 3 + 1] < row.Wood) return "need_wood";
            if (f.Global->Bank[team * 3 + 2] < row.Stone) return "need_stone";
            if (Distance(w->X, w->Y, x, y) < 0) return "unreachable";
            f.Global->Bank[team * 3 + 1] -= row.Wood; f.Global->Bank[team * 3 + 2] -= row.Stone;
            int id = f.Global->NextId++;
            site = Spawn(f, id, team, Barracks, x, y, row.FoundationHp, Foundation);
            w->Order = Build; w->Work = id; return "";
        }

        // ---- routing (AI-235b: NavCore flow fields, hop costs, shared per (goal, class, NavHash) through NavWorld; Field() stays only for ApproachCell) -------
        static void Field(int tx, int ty, int* field, int* queue)
        {
            tx = Math.Clamp(tx, 0, W - 1); ty = Math.Clamp(ty, 0, H - 1);
            int key = ty * W + tx, head = 0, tail = 0;
            for (int i = 0; i < Cells; i++) field[i] = -1;
            field[key] = 0; queue[tail++] = key;
            while (head < tail)
            {
                int cell = queue[head++], cx = cell % W, cy = cell / W;
                for (int i = 0; i < 8; i++)
                {
                    int nx = cx - DirX[i], ny = cy - DirY[i];
                    if (nx < 0 || ny < 0 || nx >= W || ny >= H || field[ny * W + nx] >= 0) continue;
                    if (!Passable(nx, ny)) continue;
                    if (cell != key && !Passable(cx, cy)) continue;
                    if (DirX[i] != 0 && DirY[i] != 0 && (!Passable(nx + DirX[i], ny) || !Passable(nx, ny + DirY[i]))) continue;
                    field[ny * W + nx] = field[cell] + 1; queue[tail++] = ny * W + nx;
                }
            }
        }

        // Hops from (x, y) to (tx, ty) for the land class, -1 when unreachable (the oracle's FirstMatchPath.Distance).
        public static int Distance(int x, int y, int tx, int ty) => NavWorld.Field(tx, ty, NavWorld.Land).CostAt(x, y);

        struct Walker { public int Team, SelfId; public bool Avoid, Queue; }

        static bool Blocked(Actors* a, in Walker w, int x, int y)
        {
            for (int i = 0; i < a->N; i++)
            {
                var e = a->A[i]; if (e->Hp <= 0 || e->X != x || e->Y != y) continue;
                if (e->Team != w.Team && (IsStructure(e->Role) || w.Avoid)) return true; // hostile structure, or any hostile unit while attacking
                if (w.Queue && e->Team == w.Team && e->Id != w.SelfId && InPassage(x, y) && (e->Order == Move) && (e->X != e->TargetX || e->Y != e->TargetY)) return true; // PassageHeld
            }
            return false;
        }

        static bool InPassage(int x, int y) => (x == 17 || x == 18) && y >= 11 && y <= 14;

        // Occupancy filter of the field step: the oracle's Blocked() on live units (hostile structures, hostile units while attacking, the passage queue).
        struct WalkFilter : ICellFilter
        {
            public Actors* A; public Walker W;
            public bool Blocked(int x, int y) => SliceSim.Blocked(A, W, x, y);
        }

        static void NextStep(Actors* a, in Walker w, int x, int y, int tx, int ty, out int ox, out int oy)
        {
            ox = x; oy = y;
            if (x == tx && y == ty) return;
            var field = NavWorld.Field(tx, ty, a->Agent->Class);
            field.NextStep(NavWorld.Layer, x, y, new WalkFilter { A = a, W = w }, out ox, out oy);
        }

        // ---- combat ---------------------------------------------------------------------------------------------------------------------------
        static bool InReach(SliceUnit* at, int ax, int ay, SliceUnit* t)
        {
            int range = SliceTables.Row(at->Team, at->Role).BaseRange;
            if (range <= 0) return false;
            long dx = t->X - ax, dy = t->Y - ay, reach = Math.Max(range + SliceTables.Row(t->Team, t->Role).Radius, SliceTables.UnitsPerCell);
            return (dx * dx + dy * dy) * SliceTables.UnitsPerCell * SliceTables.UnitsPerCell <= reach * reach;
        }

        // FirstMatchCombat.CompareSeparation, exact on integers: sign of sep(d1, r1) - sep(d2, r2), sep = 32 sqrt(d) - r.
        static int CompareSeparation(long d1, int r1, long d2, int r2)
        {
            long c = r1 - r2, b2 = 1024 * d2;
            if (c < 0 && b2 < c * c) return 1;
            long m = 1024 * d1 - b2 - c * c, t = 64 * c;
            if (t == 0 || d2 == 0) return Math.Sign(m);
            long mm = m * m, tt = t * t * d2;
            if (t > 0) return m <= 0 ? -1 : Math.Sign(mm - tt);
            return m >= 0 ? 1 : Math.Sign(tt - mm);
        }

        static bool CanSee(SliceUnit* at, SliceUnit* t) => at != null && t != null && at->Team != t->Team && t->Hp > 0; // no fog in the slice

        static SliceUnit* AutoTarget(Actors* a, SliceUnit* u)
        {
            SliceUnit* target = null;
            for (int i = 0; i < a->N; i++)
            {
                var e = a->A[i];
                if (e->Team == u->Team || e->Hp <= 0 || !InReach(u, u->X, u->Y, e)) continue;
                int c = target == null ? -1 : CompareSeparation(D2(u->X, u->Y, e->X, e->Y), SliceTables.Row(e->Team, e->Role).Radius, D2(u->X, u->Y, target->X, target->Y), SliceTables.Row(target->Team, target->Role).Radius);
                if (c < 0 || (c == 0 && e->Id < target->Id)) target = e;
            }
            return target;
        }

        internal struct StructureHit { public SliceUnit* Attacker, Target; public int Damage; }

        static void Strike(Actors* a, SliceUnit* at, SliceUnit* b)
        {
            at->Cooldown = SliceTables.Row(at->Team, at->Role).CooldownTicks;
            int raw = SliceTables.Row(at->Team, at->Role).Damage - SliceTables.Row(b->Team, b->Role).Armor;
            int damage = Math.Max(1, raw);
            // Defer hits on the buildable structure even when it finishes this tick.
            if (b->Role == Barracks) a->Hits[a->HitCount++] = new StructureHit { Attacker = at, Target = b, Damage = damage };
            else b->Hp -= damage;
        }

        static void StrikeInReach(Actors* a, SliceUnit* u)
        {
            if (u->Role != Blade || u->Cooldown != 0) return;
            var t = AutoTarget(a, u); if (t != null) Strike(a, u, t);
        }

        // ---- per-order ticks ------------------------------------------------------------------------------------------------------------------
        static bool ApproachCell(Actors* a, SliceUnit* u, SliceUnit* target, out int ax, out int ay)
        {
            ax = u->X; ay = u->Y; int best = int.MaxValue;
            int reachCells = Math.Max(2, (Math.Max(SliceTables.Row(u->Team, u->Role).BaseRange, 0) + 30) / SliceTables.UnitsPerCell);
            int* field = stackalloc int[Cells]; int* queue = stackalloc int[Cells];
            Field(u->X, u->Y, field, queue); // symmetric on open cells: distance(u -> cell) == distance(cell -> u)
            for (int y = target->Y - reachCells; y <= target->Y + reachCells; y++)
            for (int x = target->X - reachCells; x <= target->X + reachCells; x++)
            {
                if ((x == target->X && y == target->Y) || !Passable(x, y)) continue;
                if (!InReach(u, x, y, target) || Taken(a, u, x, y)) continue;
                int d = field[y * W + x];
                if (d >= 0 && d < best) { best = d; ax = x; ay = y; }
            }
            return best != int.MaxValue;
        }

        static bool Taken(Actors* a, SliceUnit* u, int x, int y)
        { for (int i = 0; i < a->N; i++) { var v = a->A[i]; if (v != u && v->Hp > 0 && v->X == x && v->Y == y) return true; } return false; }

        static void Next(Actors* a, SliceUnit* u, out bool pursuing, bool queue, out int nx, out int ny)
        {
            SliceUnit* target = u->Order == Attack ? VisibleAttackTarget(a, u) : null;
            pursuing = target != null; int gx = u->TargetX, gy = u->TargetY;
            if (pursuing && !ApproachCell(a, u, target, out gx, out gy)) { gx = target->X; gy = target->Y; }
            var w = new Walker { Team = u->Team, SelfId = u->Id, Avoid = pursuing || u->Order == Attack, Queue = queue };
            a->Agent->GoalX = gx; a->Agent->GoalY = gy;
            NextStep(a, w, u->X, u->Y, gx, gy, out nx, out ny);
        }

        static SliceUnit* FindAny(Actors* a, int id) => FindUnit(a, id);
        static SliceUnit* VisibleAttackTarget(Actors* a, SliceUnit* u) { var t = FindAny(a, u->Work); return CanSee(u, t) ? t : null; }

        static void Walk(Actors* a, SliceUnit* u)
        {
            u->Movement += 1; if (u->Movement < Pace(u)) return;
            if (u->X == u->TargetX && u->Y == u->TargetY) { u->Movement = 0; u->Order = Idle; return; }
            Next(a, u, out bool pursuing, false, out int nx, out int ny);
            if (nx == u->X && ny == u->Y)
            {
                u->Movement = 0;
                if (u->Order == Move || (u->Order == Attack && !pursuing)) u->Order = Idle;
                return;
            }
            if (u->Order == Move && u->Movement < Pace(u) + SliceTables.PassageWaitTicks) { Next(a, u, out _, true, out nx, out ny); if (nx == u->X && ny == u->Y) return; }
            u->Movement = nx != u->X && ny != u->Y ? -((Pace(u) * 414 + 500) / 1000) : 0; // AI-361: diagonal costs sqrt(2) a straight step
            u->PrevX = u->X; u->PrevY = u->Y; u->SinceStep = 0; u->X = nx; u->Y = ny;
        }

        static void AttackTick(Actors* a, SliceUnit* u)
        {
            var t = FindAny(a, u->Work);
            if (CanSee(u, t))
            {
                u->TargetX = t->X; u->TargetY = t->Y;
                if (InReach(u, u->X, u->Y, t)) { if (u->Cooldown == 0) { Strike(a, u, t); if (t->Hp <= 0) u->Order = Idle; } return; }
            }
            else if (t != null && t->Team != u->Team && t->Hp <= 0) { u->Order = Idle; return; }
            else StrikeInReach(a, u);
            Walk(a, u);
        }

        static bool HasStand(SliceUnit* u, int gx, int gy, Actors* a)
        {
            if (Math.Max(Math.Abs(u->TargetX - gx), Math.Abs(u->TargetY - gy)) != 1 || !Passable(u->TargetX, u->TargetY)) return false;
            for (int i = 0; i < a->N; i++) { var b = a->A[i]; if (IsStructure(b->Role) && b->Role == Barracks && b->Hp > 0 && b->X == u->TargetX && b->Y == u->TargetY) return false; }
            return true;
        }

        static SliceUnit* DropOff(Actors* a, SliceUnit* u)
        { for (int i = 0; i < a->N; i++) if (a->A[i]->Team == u->Team && a->A[i]->Role == Hq) return a->A[i]; return null; }

        static void GatherTick(Frame f, Actors* a, SliceUnit* u)
        {
            int gx = u->Team == 0 ? SliceTables.DepositGoldX0 : SliceTables.DepositGoldX1, gy = SliceTables.DepositGoldY;
            if (u->Cargo == 0)
            {
                if (HasStand(u, gx, gy, a)) { if (u->X != u->TargetX || u->Y != u->TargetY) { Walk(a, u); return; } }
                else if (Math.Abs(u->X - gx) > 1 || Math.Abs(u->Y - gy) > 1) { u->TargetX = gx; u->TargetY = gy; Walk(a, u); return; }
                u->Work++; if (u->Work < SliceTables.GatherWorkTicks) return;
                u->Cargo = SliceTables.GatherAmount; u->Work = 0;
            }
            var hq = DropOff(a, u);
            if (hq != null && D2(u->X, u->Y, hq->X, hq->Y) <= SliceTables.DropOffReach2) { f.Global->Bank[u->Team * 3] += u->Cargo; u->Cargo = 0; u->Work = 0; }
            else if (hq != null)
            {
                bool stand = HasStand(u, gx, gy, a); int sx = u->TargetX, sy = u->TargetY;
                u->TargetX = hq->X; u->TargetY = hq->Y; Walk(a, u);
                if (stand) { u->TargetX = sx; u->TargetY = sy; }
            }
        }

        static void BuildTick(Actors* a, SliceUnit* u)
        {
            SliceUnit* b = null;
            for (int i = 0; i < a->N; i++) { var v = a->A[i]; if (v->Id == u->Work && v->Team == u->Team && v->Role == Barracks && v->State == Foundation && v->Hp > 0) { b = v; break; } }
            if (b == null) { u->Order = Idle; return; }
            var row = SliceTables.Row(b->Team, Barracks); int duration = row.Ticks, maxHp = row.Hp, start = row.FoundationHp;
            if (D2(u->X, u->Y, b->X, b->Y) <= 1)
            {
                int previous = (maxHp - start) * b->Work / duration;
                b->Work = Math.Min(duration, b->Work + 1);
                int next = (maxHp - start) * b->Work / duration;
                b->Hp = Math.Min(maxHp, b->Hp + next - previous);
                if (b->Work >= duration) { b->Work = duration; b->State = Ready; u->Order = Gather; }
            }
            else { u->TargetX = b->X; u->TargetY = b->Y; Walk(a, u); }
        }

        // ---- the tick -------------------------------------------------------------------------------------------------------------------------
        // Oracle order: tick++, every unit by id acts, dead units are removed. (Commands run before this, in SliceSystem.)
        public static void Step(Frame f, Actors* a)
        {
            f.Global->Tick++;
            // Each acting unit can queue at most one hit.
            StructureHit* hits = stackalloc StructureHit[a->N];
            a->Hits = hits; a->HitCount = 0;
            for (int i = 0; i < a->N; i++)
            {
                var u = a->A[i]; if (u->Hp <= 0 || IsStructure(u->Role)) continue;
                a->Agent = f.Unsafe.GetPointer<NavAgent>(a->E[i]);
                if (u->Role == Blade && u->Cooldown > 0) u->Cooldown--;
                long p0 = SliceMetrics.Profile ? System.Diagnostics.Stopwatch.GetTimestamp() : 0; int order = u->Order;
                switch (u->Order)
                {
                    case Gather: GatherTick(f, a, u); break;
                    case Build: BuildTick(a, u); break;
                    case Move: StrikeInReach(a, u); Walk(a, u); break;
                    case Attack: AttackTick(a, u); break;
                    case Idle: StrikeInReach(a, u); break;
                }
                if (SliceMetrics.Profile) SliceMetrics.AddProf(order, System.Diagnostics.Stopwatch.GetTimestamp() - p0);
            }
            for (int i = 0; i < a->HitCount; i++)
            {
                var hit = hits[i];
                if (hit.Target->Hp > 0) hit.Target->Hp -= hit.Damage;
                if (hit.Target->Hp <= 0 && hit.Attacker->Order == Attack && hit.Attacker->Work == hit.Target->Id)
                    hit.Attacker->Order = Idle;
            }
            a->Hits = null; a->HitCount = 0;
            for (int i = 0; i < a->N; i++)
            {
                var u = a->A[i];
                if (u->Hp <= 0) { f.Destroy(a->E[i]); continue; }
                // View position (FP): ease from the previous cell to the current one over one stride; at rest it is the cell itself.
                if (u->SinceStep < 99) u->SinceStep++;
                int pace = Pace(u); FP t = u->SinceStep >= pace ? FP._1 : FP._1 * u->SinceStep / pace;
                u->Pos = FPVector2.Lerp(new FPVector2(u->PrevX, u->PrevY), new FPVector2(u->X, u->Y), t);
            }
        }
    }
}

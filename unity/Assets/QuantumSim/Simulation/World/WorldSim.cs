// AI-237 (Q-7, Q-8): the world, seats and economy of the full rules port, a port of FirstMatchSimulation for the economy families: the match start (NewMatch for First
// Land, NewSkirmish for the file maps), bank, population counters, the three gather loops (work ticks, race loads, finite stock, worker limits, tapped deposits), the
// drop-off, Return, Stop, the walk, and the outcome from the living headquarters of each seat. Integer logic only; every rule state lives in the Frame.
// Construction and production (AI-238), group movement (AI-239), fog and scouting (AI-240) and combat (AI-241) are in their own files.
namespace Quantum
{
    using System;
    using System.Collections.Generic;
    using AshAndIron.NavCore;
    using AshAndIron.QuantumData;
    using Photon.Deterministic;

    public static unsafe partial class WorldSim // AI-239: partial, the movement rules are in WorldMove.cs
    {
        public const int Idle = 0, Stop = 1, Move = 2, Advance = 3, Attack = 4, Gather = 5, Build = 6, Repair = 7, Explore = 8, Defend = 9, Raid = 10, Guard = 11, Board = 12, Pickup = 13, Building = 14, Ready = 15;
        static readonly string[] OrderNames = { "Idle", "Stop", "Move", "Advance", "Attack", "Gather", "Build", "Repair", "Explore", "Defend", "Raid", "Guard", "Board", "Pickup", "Building", "Ready" };
        public static string OrderName(int o) => OrderNames[o];
        public const int PassageWaitTicks = 20, MaxActors = 1200, Stride = 1024; // Stride: FirstMatchDeposits.Stride (deposit key = y * 1024 + x)
        public const string NotYet = "not_yet";

        public struct Actors { public WorldUnit** A; public EntityRef* E; public int N; public NavAgent* Agent; } // AI-239: Agent = routing state of the unit being stepped (set by Step)

        public static void Collect(Frame f, Actors* a)
        {
            a->N = 0;
            var it = f.Filter<WorldUnit>();
            while (it.NextUnsafe(out var e, out var u))
            {
                if (u->FerryShip != 0) continue;
                if (a->N >= MaxActors) break;
                int i = a->N++;
                while (i > 0 && a->A[i - 1]->Id > u->Id) { a->A[i] = a->A[i - 1]; a->E[i] = a->E[i - 1]; i--; }
                a->A[i] = u; a->E[i] = e;
            }
        }

        public static WorldUnit* Find(Actors* a, int id)
        {
            int lo = 0, hi = a->N - 1;
            while (lo <= hi) { int mid = (lo + hi) >> 1, v = a->A[mid]->Id; if (v == id) return a->A[mid]; if (v < id) lo = mid + 1; else hi = mid - 1; }
            return null;
        }

        public static WorldNav Nav(Frame f) => WorldNav.Get(f.Global->WMap);
        static int Race(Frame f, int team) => f.Global->WRace[team];
        static int Pace(Frame f, WorldUnit* u) => WorldRules.Pace(Race(f, u->Team), u->Role);
        public static string KindOf(Frame f, WorldUnit* u) => WorldRules.Kind(Race(f, u->Team), u->Role);
        static int D2(int ax, int ay, int bx, int by) => (ax - bx) * (ax - bx) + (ay - by) * (ay - by);
        static void ClearHold(Frame f, WorldUnit* u) { int p = Pace(f, u); if (u->Movement >= p) u->Movement = p - 1; if (u->FightTarget == 0) u->FightHome = 0; } // AI-454: a new order forgets the chase anchor

        // ---- the match start ------------------------------------------------------------------------------------------------------------------
        // FirstMatchRaces.Resolve + FirstMatchSettings.Resolve: each unknown or out-of-range field falls back on its own, never throws.
        public static EntityRef Spawn(Frame f, int id, int team, int role, int x, int y)
        {
            var e = f.Create();
            f.Add(e, new WorldUnit { Id = id, Team = team, Role = role, Hp = UnitMaxHp(f, team, role), X = x, Y = y, TargetX = x, TargetY = y, Order = Idle });
            if (WorldRules.IsHero(role))
            {
                f.Global->WLiveHeroId[team] = id;
                int slot = HeroSlot(team, role);
                f.Global->WHeroXp[slot] = HeroXpAt(f, slot);
            }
            if (!WorldRules.IsStructure(role)) f.Add(e, new NavAgent { GoalX = x, GoalY = y, Class = IsShip(role) ? NavWorld.Water : NavWorld.Land });
            return e;
        }

        static bool Ok(int[] a) => a != null && a.Length == 3;
        static bool InRange(int[] a, int max) { foreach (var v in a) if (v < 0 || v > max) return false; return true; }

        // First Land roster of NewMatchCore (AI-009 ids and cells, Hall + 3 workers + 2 blades for seat 0, Hall + 3 workers + 1 blade for seat 1).
        static readonly int[] FlRole = { 5, 0, 0, 0, 1, 1, 5, 0, 0, 0, 1 }, FlTeam = { 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 1 };
        static readonly int[] FlX = { 5, 4, 1, 8, 8, 8, 30, 31, 34, 27, 27 }, FlY = { 13, 10, 16, 15, 12, 14, 13, 10, 16, 15, 12 };
        // NewSkirmish: (role, dx, dy, id of seat 0, id of seat 1), in id order of seat 0 first; the rows are sorted by id before spawning.
        // AI-393: the start-cell table and rule of FirstMatchSimulation.SkirmishRoster / StartCell (offsets in the seat-0 frame, seat 1 the point mirror).
        static readonly int[] SkirmishRoster =
        {
            5, 0, 0, 1, 7,
            0, -1, 1, 2, 8, 0, 0, 2, 3, 9, 0, 1, 2, 4, 10,
            1, 6, 1, 5, 11, 1, 4, -1, 6, 16, 1, 6, -3, 12, 17,
            3, 4, 1, 13, 18, 3, 4, -3, 14, 19, 2, 6, -1, 15, 20
        };
        public const int SkirmishFirstFreeId = 21, SkirmishUsed = 9, SkirmishSpawnSearch = 4;
        const int StartBeside = 3, StartColumns = 3, StartReach = 3;

        // The door cell and the default rally cell of the Hall (2 and FirstMatchSpread.RallyAhead = 3 cells toward the map centre); facing 0 = none.
        static bool StartReserved(int x, int y, int bx, int by, int facing) => facing != 0 && y == by && (x == bx + 2 * facing || x == bx + 3 * facing);

        // Every unit of a skirmish start as (id, team, role, cell x, cell y) in id order. Pure: the map only (read by the start_layout fixture).
        public static List<int[]> SkirmishStart(WorldNav nav)
        {
            var rows = new List<int[]>();
            for (int team = 0; team < 2; team++)
                for (int i = 0; i < SkirmishRoster.Length; i += 5)
                    rows.Add(new[] { SkirmishRoster[i + 3 + team], team, SkirmishRoster[i], SkirmishRoster[i + 1], SkirmishRoster[i + 2] });
            rows.Sort((x, y) => x[0].CompareTo(y[0]));
            var placed = new List<int[]>();
            foreach (var r in rows)
            {
                StartCell(nav, placed, r[1], r[2], r[3], r[4], out int x, out int y);
                placed.Add(new[] { x, y }); r[3] = x; r[4] = y;
            }
            return rows;
        }

        // The First Land start in the same form.
        public static List<int[]> FirstLandStart()
        {
            var rows = new List<int[]>();
            for (int i = 0; i < FlRole.Length; i++) rows.Add(new[] { i + 1, FlTeam[i], FlRole[i], FlX[i], FlY[i] });
            return rows;
        }

        static void StartCell(WorldNav nav, List<int[]> placed, int team, int role, int rx, int ry, out int x, out int y)
        {
            nav.Base(team, out int bx, out int by); int dir = team == 0 ? 1 : -1, facing = bx < nav.W / 2 ? 1 : -1;
            if (role == WorldRules.Headquarters) { SpawnCell(nav, placed, bx, by, bx, by, 0, out x, out y); return; }
            nav.DepositFor(team, 0, out int gx, out int gy);
            int vx = (gx - bx) * dir, vy = (gy - by) * dir, side = vx > 0 ? 1 : -1;
            if (role != WorldRules.Worker) { SpawnCell(nav, placed, bx - side * rx * dir, by + ry * dir, bx, by, facing, out x, out y); return; }
            int walk = Math.Max(Math.Abs(vx - rx), Math.Abs(vy - ry)), dy = Math.Clamp(vy >= 0 ? vy - walk : vy + walk, -StartReach, StartReach);
            y = by + dy * dir;
            for (int c = StartBeside; c < StartBeside + StartColumns; c++)
            {
                x = bx + side * c * dir;
                if (nav.Passable(x, y) && !Occupied(placed, x, y) && !StartReserved(x, y, bx, by, facing)) return;
            }
            SpawnCell(nav, placed, bx + side * StartBeside * dir, y, bx, by, facing, out x, out y);
        }

        static void SpawnCell(WorldNav nav, List<int[]> placed, int wx, int wy, int bx, int by, int facing, out int x, out int y)
        {
            x = wx; y = wy; int best = int.MaxValue;
            if (nav.Passable(wx, wy) && !Occupied(placed, wx, wy) && !StartReserved(wx, wy, bx, by, facing)) return;
            for (int cy = wy - SkirmishSpawnSearch; cy <= wy + SkirmishSpawnSearch; cy++)
                for (int cx = wx - SkirmishSpawnSearch; cx <= wx + SkirmishSpawnSearch; cx++)
                {
                    int d = D2(cx, cy, wx, wy);
                    if (d >= best || !nav.Passable(cx, cy) || Occupied(placed, cx, cy) || StartReserved(cx, cy, bx, by, facing)) continue;
                    best = d; x = cx; y = cy;
                }
        }

        public static void InitWorld(Frame f)
        {
            var rc = f.RuntimeConfig; var g = f.Global;
            RulesetRow profile = null;
            if (!string.IsNullOrEmpty(rc.WorldRuleset)) Rulesets.Rows.TryGetValue(rc.WorldRuleset, out profile);
            WorldProgression.Initialize(f, profile);
            int p = WorldRules.RaceIndex(rc.WorldRace0); if (p < 0) p = WorldRules.Human;
            int o = WorldRules.RaceIndex(rc.WorldRace1); if (o < 0) o = p == WorldRules.Human ? WorldRules.Orc : WorldRules.Human;
            g->WRace[0] = p; g->WRace[1] = o;
            int map = WorldNav.IndexOf(rc.WorldMap); g->WMap = map;
            g->WPopCap = rc.WorldPopulationCap >= 10 && rc.WorldPopulationCap <= 2000 ? rc.WorldPopulationCap : 500;
            int[] start = Ok(rc.WorldStarting) && InRange(rc.WorldStarting, 100000) ? rc.WorldStarting : new[] { 180, 110, 60 };
            int[] stock = Ok(rc.WorldStock) && InRange(rc.WorldStock, 1000000) ? rc.WorldStock : new[] { 0, 0, 0 };
            int[] workers = Ok(rc.WorldWorkers) && InRange(rc.WorldWorkers, 100) ? rc.WorldWorkers : new[] { 0, 0, 0 };
            for (int r = 0; r < 3; r++) { g->WStock[r] = stock[r]; g->WWorkers[r] = workers[r]; g->Bank[r] = start[r]; g->Bank[3 + r] = start[r]; }
            g->WComputerSeat1 = rc.WorldComputerSeat1 ? 1 : 0; g->WMode = 1; g->Tick = 0; g->WOutcome = 0; g->WOutcomeTick = 0;
            g->WNavRuleset = rc.WorldNavRuleset == "skirmish" ? 1 : 0; g->WNavGroupCap = rc.WorldNavGroupCap; // AI-248a, AI-248b
            g->WTaken = f.AllocateDictionary<int, int>();
            g->WMissiles = f.AllocateList<WorldMissile>(); // AI-241
            if (UsesCorpses(f)) g->WCorpses = f.AllocateList<WorldCorpse>();
            g->WAbilityTimers = f.AllocateList<WorldAbilityTimer>();
            g->WSummons = f.AllocateList<WorldSummon>();
            var nav = WorldNav.Get(map);
            for (int i = 0; i < NavWorld.MaxCells; i++) g->NavMask[i] = 0;
            for (int y = 0; y < nav.H; y++) for (int x = 0; x < nav.W; x++)
                g->NavMask[y * nav.W + x] = (byte)(nav.Passable(x, y) ? 1 << NavWorld.Land : nav.Map.IsWater(x, y) ? 1 << NavWorld.Water : 0);

            if (map == 0)
            {
                foreach (var r in FirstLandStart()) Spawn(f, r[0], r[1], r[2], r[3], r[4]);
                g->NextId = 12; g->WUsed[0] = 5; g->WUsed[1] = 4;
            }
            else
            {
                foreach (var r in SkirmishStart(nav)) Spawn(f, r[0], r[1], r[2], r[3], r[4]);
                g->NextId = SkirmishFirstFreeId; g->WUsed[0] = SkirmishUsed; g->WUsed[1] = SkirmishUsed;
            }
            g->WReserved[0] = 0; g->WReserved[1] = 0;
            StartHeroes(f, rc.WorldHeroes); // AI-459
            InitKit(f, 0, rc.WorldLoadout0); InitKit(f, 1, rc.WorldLoadout1); // AI-301c
            WorldFog.Initialize(f); // AI-240: initial fog precedes the first tick's orders.
        }

        // AI-459: the Quantum twin of FirstMatchSimulation.StartHeroes (no computer here: every seat takes the kind it was given).
        public const int HeroStartPopulation = 14;
        const int HeroSideCells = 3, HeroDepthCells = -2;
        public static bool HeroStart(Frame f) => f.RuntimeConfig.WorldHeroes != null && f.RuntimeConfig.WorldHeroes.Length == 2;
        static void StartHeroes(Frame f, int[] heroes)
        {
            if (!HeroStart(f)) return;
            var g = f.Global; int map = g->WMap; var nav = WorldNav.Get(map);
            var placed = new List<int[]>();
            foreach (var r in map == 0 ? FirstLandStart() : SkirmishStart(nav)) placed.Add(new[] { r[3], r[4] });
            for (int team = 0; team < 2; team++)
            {
                int role = heroes[team] == 1 ? WorldRules.Pathfinder : WorldRules.Vanguard;
                int x = team == 0 ? 7 : 28, y = 11;
                if (map != 0) StartCell(nav, placed, team, role, HeroSideCells, HeroDepthCells, out x, out y);
                placed.Add(new[] { x, y });
                Spawn(f, g->NextId++, team, role, x, y);
                g->WUsed[team] += PopOf(role);
            }
        }

        static bool Occupied(List<int[]> placed, int x, int y) { foreach (var c in placed) if (c[0] == x && c[1] == y) return true; return false; }

        // Live population capacity: 10 plus 10 per completed Farm, at most the settings cap (FirstMatchSimulation.PopulationLimit).
        public static int PopulationLimit(Frame f, Actors* a, int team)
        {
            int cap = HeroStart(f) ? HeroStartPopulation : 10; // AI-459
            for (int i = 0; i < a->N; i++) { var b = a->A[i]; if (b->Team == team && b->Hp > 0 && b->Order == Ready && b->Role == WorldRules.Farm) cap += 10; }
            return Math.Min(cap, f.Global->WPopCap);
        }

        // ---- deposits (FirstMatchDeposits) ----------------------------------------------------------------------------------------------------
        static int Key(int x, int y) => y * Stride + x;
        static void Decode(int target, out int x, out int y) { x = (target - 1) % Stride; y = (target - 1) / Stride; }
        static bool Valid(Frame f, int resource, int target) { if (target <= 0) return false; Decode(target, out int x, out int y); return Nav(f).TileResource(x, y) == resource; }
        static int Stock(Frame f, int resource) => resource < 0 || resource > 2 ? 0 : Math.Max(0, f.Global->WStock[resource]);
        static int Limit(Frame f, int resource) => resource < 0 || resource > 2 ? 0 : Math.Max(0, f.Global->WWorkers[resource]);
        static bool Limited(Frame f, int resource) => Stock(f, resource) > 0 || Limit(f, resource) > 0;
        static int Taken(Frame f, int x, int y) { var d = f.ResolveDictionary(f.Global->WTaken); return d.TryGetValue(Key(x, y), out int v) ? v : 0; }
        static int Remaining(Frame f, int resource, int x, int y) { int stock = Stock(f, resource); return stock == 0 ? -1 : Math.Max(0, stock - Taken(f, x, y)); }
        static bool Exhausted(Frame f, int resource, int x, int y) => Stock(f, resource) > 0 && Remaining(f, resource, x, y) == 0;

        static int Take(Frame f, int resource, int x, int y, int want)
        {
            int stock = Stock(f, resource); if (stock == 0) return want;
            var d = f.ResolveDictionary(f.Global->WTaken); int key = Key(x, y); d.TryGetValue(key, out int taken);
            int amount = Math.Max(0, Math.Min(want, stock - taken));
            if (amount == 0) return 0;
            d[key] = taken + amount; return amount;
        }

        // The worker's tapped deposit while it is valid and not exhausted (the order target is kept in the worker's otherwise unused Cooldown).
        static bool Tapped(Frame f, WorldUnit* u, out int gx, out int gy)
        {
            gx = gy = 0; if (u->Cooldown <= 0 || !Valid(f, u->Resource, u->Cooldown)) return false;
            Decode(u->Cooldown, out gx, out gy); return !Exhausted(f, u->Resource, gx, gy);
        }

        static bool Adjacent(WorldUnit* u, int x, int y) => Math.Abs(u->X - x) <= 1 && Math.Abs(u->Y - y) <= 1;

        // Workers ahead of `u` at a deposit: harvesting ones first, then waiting ones beside it by lower id (derived from stored fields only).
        static int Rank(Actors* a, WorldUnit* u, int x, int y)
        {
            int rank = 0;
            for (int i = 0; i < a->N; i++)
            {
                var w = a->A[i];
                if (w == u || w->Hp <= 0 || w->Order != Gather || w->Resource != u->Resource || w->Cargo != 0 || !Adjacent(w, x, y)) continue;
                if (w->Work > 0 || (u->Work == 0 && w->Id < u->Id)) rank++;
            }
            return rank;
        }

        // The deposit an empty-handed worker works: the nearest unexhausted candidate with a free slot, else the nearest unexhausted one. False when all are exhausted.
        static bool Choose(Frame f, Actors* a, WorldUnit* u, out int gx, out int gy)
        {
            var nav = Nav(f); var cells = nav.DepositCells(u->Team, u->Resource);
            int limit = Limit(f, u->Resource), first = -1; gx = gy = 0;
            for (int i = 0; i < cells.Length; i++)
            {
                int x = cells[i] % nav.W, y = cells[i] / nav.W;
                if (Exhausted(f, u->Resource, x, y)) continue;
                if (first < 0) first = i;
                else if (WorldFog.Unexplored(f, u->Team, x, y)) continue;
                if (limit == 0 || Rank(a, u, x, y) < limit) { gx = x; gy = y; return true; }
            }
            if (first < 0) return false;
            gx = cells[first] % nav.W; gy = cells[first] / nav.W; return true;
        }

        // AI-327: the view seam reads the deposit an empty-handed Gather worker works (FirstMatchDeposits.Key + 1), 0 otherwise. Read-only, no state change.
        public static int GatherSite(Frame f, Actors* a, WorldUnit* u)
        { if (u->Order != Gather || u->Cargo != 0) return 0; DepositCell(f, a, u, out int gx, out int gy); return gy * Stride + gx + 1; }

        static void DepositCell(Frame f, Actors* a, WorldUnit* u, out int gx, out int gy)
        {
            if (Tapped(f, u, out gx, out gy)) return;
            if (u->Cargo == 0 && Limited(f, u->Resource) && Choose(f, a, u, out gx, out gy)) return;
            Nav(f).DepositFor(u->Team, u->Resource, out gx, out gy);
        }

        // ---- orders ---------------------------------------------------------------------------------------------------------------------------
        // Every function returns "" when the rule accepted, else a stable reason code (the oracle's codes where it has one), or NotYet.
        public static string Issue(Frame f, Actors* a, int team, int id, string order, int x, int y, int target)
        {
            var u = Find(a, id);
            if (u == null || u->Team != team || u->Hp <= 0 || WorldRules.IsBuilding(u->Role)) return "no_unit"; // AI-239: a building is not an order target
            if (u->Role == WorldRules.Headquarters) return "hq";
            if (order == "Return") return IssueGroup(f, a, team, new[] { id }, order, x, y, target);
            if (order == "Gather")
            {
                if (u->Role != WorldRules.Worker) return "not_worker";
                u->Order = Gather; u->Resource = Math.Clamp(x, 0, 2); u->Work = 0; u->Cooldown = Valid(f, u->Resource, target) ? target : 0; ClearHold(f, u); return "";
            }
            if (order == "Stop") { ClearDefend(u); /* AI-241 */ u->Order = Stop; u->TargetX = u->X; u->TargetY = u->Y; u->Work = 0; ClearHold(f, u); return ""; }
            if (order == "Move" || order == "Advance") { var r = IssueMove(f, u, order, x, y); if (r == "" && !IsShip(u->Role) && f.Global->WNavRuleset == 1) SkirmishSingle(f, a, u, x, y); return r; } // AI-239, AI-248a
            if (order == "Attack") return IssueAttack(f, a, u, target); // AI-241
            if (order == "Explore") return IssueExplore(f, u); // AI-240
            return KnownOrder(order) ? NotYet : "unknown_order";
        }

        static bool KnownOrder(string order) => order == "Repair" || order == "Board" || order == "Unload" || order == "Build"; // AI-240: implemented families dispatch before this check.

        public static string IssueGroup(Frame f, Actors* a, int team, int[] ids, string order, int x, int y, int target)
        {
            if (ids == null || ids.Length == 0) return "empty";
            var group = new List<IntPtr>();
            for (int i = 0; i < ids.Length; i++)
            {
                var u = Find(a, ids[i]);
                for (int k = 0; k < i; k++) if (ids[k] == ids[i]) return "duplicate";
                if (u == null || u->Team != team || u->Hp <= 0 || u->Role == WorldRules.Headquarters || WorldRules.IsBuilding(u->Role)) return "actor";
                group.Add((IntPtr)u);
            }
            if (order == "Gather") return GroupGather(f, a, group, x, target);
            if (order == "Split") return GroupSplit(f, a, group); // AI-369
            if (order == "Return") return GroupReturn(f, group);
            // AI-238: resume an abandoned foundation with the nearest selected worker.
            if (order == "Build") return BuildRules.Resume(f, a, team, ids, x, y);
            if (order == "Move" || order == "Advance" || order == "Retreat") return GroupMove(f, a, team, group, order, x, y); // AI-239
            if (order == "Attack") return "unknown_order"; // AI-241: the oracle has no group Attack
            if (order == "Explore") return GroupExplore(f, group); // AI-240
            if (order == "Board") return IssueBoard(f, a, team, group, target);
            if (order == "Unload") return IssueUnload(f, a, team, group, target > 0, x, y);
            return KnownOrder(order) ? NotYet : "unknown_order";
        }

        // AI-408 (FirstMatchSimulation.SeatOrder): the last tie-break between equal cells, mirrored for the east seat.
        internal static int SeatOrderAt(WorldNav nav, int team, int x, int y) => SeatOrder(nav, team, x, y);
        static int SeatOrder(WorldNav nav, int team, int x, int y)
        {
            if (team != 0) { x = nav.W - 1 - x; if (nav.Index != 0) y = nav.H - 1 - y; }
            return (y << 10) | x;
        }

        // AI-408 (FirstMatchSimulation.StandsBefore): the shorter haul to the seat's nearest Hall or finished Settlement, then SeatOrder.
        static bool StandsBefore(WorldNav nav, Actors* a, int team, int[] c, int[] d)
        {
            int hc = Haul(a, team, c), hd = Haul(a, team, d);
            return hc != hd ? hc < hd : SeatOrder(nav, team, c[0], c[1]) < SeatOrder(nav, team, d[0], d[1]);
        }

        static int Haul(Actors* a, int team, int[] c)
        {
            int best = int.MaxValue;
            for (int i = 0; i < a->N; i++)
            {
                var b = a->A[i];
                if (b->Team != team || b->Hp <= 0 || !(b->Role == WorldRules.Headquarters || (b->Role == WorldRules.Settlement && b->Order == Ready))) continue;
                best = Math.Min(best, D2(c[0], c[1], b->X, b->Y));
            }
            return best;
        }

        // Group Gather: every worker gets a standing cell on the ring around the deposit (nearest worker takes the nearest free cell, ties by lower id, then StandsBefore; the ring
        // is reused when the group is larger). The cell is kept in TargetX/Y; GatherTick works from it.
        static string GroupGather(Frame f, Actors* a, List<IntPtr> group, int resource, int tapped)
        {
            foreach (var p in group) if (((WorldUnit*)p)->Role != WorldRules.Worker) return "not_worker";
            if (resource < 0 || resource > 2) return "unknown_resource";
            var nav = Nav(f); int dx, dy; bool tap = Valid(f, resource, tapped);
            if (tap) Decode(tapped, out dx, out dy); else nav.DepositFor(((WorldUnit*)group[0])->Team, resource, out dx, out dy);
            var ring = new List<int[]>();
            for (int y = dy - 1; y <= dy + 1; y++)
                for (int x = dx - 1; x <= dx + 1; x++)
                    if ((x != dx || y != dy) && nav.Passable(x, y) && !BuildingAt(a, x, y)) ring.Add(new[] { x, y });
            var left = new List<IntPtr>(group); var plan = new List<KeyValuePair<IntPtr, int[]>>();
            while (left.Count > 0)
            {
                var free = new List<int[]>(ring); bool any = false;
                while (left.Count > 0 && free.Count > 0)
                {
                    WorldUnit* bu = null; int[] bc = null; int bd = int.MaxValue;
                    foreach (var lp in left)
                    {
                        var u = (WorldUnit*)lp;
                        foreach (var c in free)
                        {
                            int d = WorkerDistance(f, a, u, c[0], c[1]);
                            if (d < 0) continue;
                            if (d < bd || (d == bd && (u->Id < bu->Id || (u->Id == bu->Id && StandsBefore(nav, a, u->Team, c, bc))))) { bd = d; bu = u; bc = c; }
                        }
                    }
                    if (bu == null) break;
                    plan.Add(new KeyValuePair<IntPtr, int[]>((IntPtr)bu, bc)); left.Remove((IntPtr)bu); free.Remove(bc); any = true;
                }
                if (!any) return "unreachable";
            }
            foreach (var kv in plan)
            {
                var u = (WorldUnit*)kv.Key;
                u->Order = Gather; u->Resource = resource; u->Work = 0; u->Cooldown = tap ? tapped : 0; u->TargetX = kv.Value[0]; u->TargetY = kv.Value[1]; ClearHold(f, u);
            }
            return "";
        }

        static bool BuildingAt(Actors* a, int x, int y)
        { for (int i = 0; i < a->N; i++) { var b = a->A[i]; if (b->Hp > 0 && b->X == x && b->Y == y && WorldRules.IsStructure(b->Role)) return true; } return false; }

        // Return cargo (a tap on an own drop-off): every worker that carries a load takes the standing Gather order for its cargo kind; the rest keep their orders.
        static string GroupReturn(Frame f, List<IntPtr> group)
        {
            bool any = false;
            foreach (var p in group) { var u = (WorldUnit*)p; if (u->Role != WorldRules.Worker) return "not_worker"; if (u->Cargo > 0) any = true; }
            if (!any) return "no_cargo";
            foreach (var p in group)
            {
                var u = (WorldUnit*)p; if (u->Cargo <= 0) continue;
                ClearDefend(u); // AI-241 (oracle GroupReturn)
                int kind = Math.Clamp(u->CargoType, 0, 2);
                if (!(u->Order == Gather && u->Resource == kind)) { u->Cooldown = Valid(f, kind, u->Cooldown) ? u->Cooldown : 0; u->TargetX = u->X; u->TargetY = u->Y; }
                u->Order = Gather; u->Resource = kind; u->Work = 0; ClearHold(f, u);
            }
            return "";
        }

        // ---- the step -------------------------------------------------------------------------------------------------------------------------
        // The filter of one walker's step: hostile structures always block; in the First Land passage a Move waiting in a queue also treats a friendly walking Move as blocking.
        struct StepBlock : ICellFilter
        {
            public Frame F; public Actors* A; public WorldUnit* Self; public bool Queue, FirstLand, Avoid; // AI-240: a pursuer treats visible hostile units as blocked.
            public bool Blocked(int x, int y)
            {
                if (FoeAt(Self->Team, x, y, true) || (Avoid && SeesHostileAt(F, A, Self->Team, x, y))) return true; // AI-240
                if (Queue && FirstLand && (x == 17 || x == 18) && y >= 11 && y <= 14)
                    for (int i = 0; i < A->N; i++)
                    {
                        var v = A->A[i];
                        if (v != Self && v->Team == Self->Team && v->Hp > 0 && (v->Order == Move || v->Order == Advance) && v->X == x && v->Y == y && (v->X != v->TargetX || v->Y != v->TargetY)) return true;
                    }
                return false;
            }
        }

        // AI-241: the step toward the order's goal; a pursuer (Attack on a visible target, Defend, Raid or Advance with a target) heads for its approach cell and treats hostile units as blocked.
        static void Next(Frame f, Actors* a, WorldUnit* u, bool queue, out int nx, out int ny, out bool pursuing, int workReach = -1)
        {
            var nav = Nav(f);
            var target = u->Order == Attack ? VisibleAttackTarget(f, a, u) : u->Order == Defend ? DefenseTarget(f, a, u) : u->Order == Raid ? RaidTarget(f, a, u) : u->Order == Advance ? AdvanceTarget(f, a, u) : null;
            pursuing = target != null;
            skHold = false; // AI-248a
            int gx = u->TargetX, gy = u->TargetY;
            if (pursuing && !ApproachCell(f, a, u, target, out gx, out gy)) { gx = target->X; gy = target->Y; }
            bool avoid = pursuing || u->Order == Attack || u->Order == Defend;
            if (a->Agent != null) { a->Agent->GoalX = gx; a->Agent->GoalY = gy; a->Agent->Class = TravelClass(u); }
            var blocked = new StepBlock { F = f, A = a, Self = u, Queue = queue, FirstLand = !nav.Route, Avoid = avoid };
            if (IsShip(u->Role))
            {
                nav.Water.NextStep(NavWorld.Layer, u->X, u->Y, gx, gy, blocked, out nx, out ny);
                return;
            }
            // SettleMove redirects own-structure goals when it can. Hostile goals use the ordinary blocked-cell approach.
            if (u->Role == WorldRules.Worker && u->Order == Move && StructureAt(gx, gy, u->Team))
            { nx = u->X; ny = u->Y; return; }
            bool useGroup = !pursuing && a->Agent != null && a->Agent->Group != 0 && f.Global->WNavRuleset == 1 && (u->Order == Move || u->Order == Advance);
            var walls = StructureTerrain(f, a, u->Team, u->Role == WorldRules.Worker, nav);
            var baseLayer = walls == null ? null : NavWorld.SwapLayer(walls.Layer);
            try
            {
                if (useGroup) SkirmishNext(f, a, u, blocked, queue, out nx, out ny); // AI-248a: FF-to-SLOT
                else
                {
                    var route = walls?.Nav ?? nav;
                    route.NextStep(NavWorld.Layer, u->X, u->Y, gx, gy, blocked, out nx, out ny);
                    if (workReach >= 0 && D2(nx, ny, gx, gy) <= workReach && StructureAt(nx, ny))
                    {
                        if (FindWorkStand(u, route, gx, gy, workReach, out int sx, out int sy))
                            route.NextStep(NavWorld.Layer, u->X, u->Y, sx, sy, blocked, out nx, out ny);
                        else { nx = u->X; ny = u->Y; }
                    }
                }
            }
            finally
            {
                if (baseLayer != null) NavWorld.SwapLayer(baseLayer);
            }
        }

        static void Walk(Frame f, Actors* a, WorldUnit* u, int workReach = -1, bool route = false)
        {
            cs.WalkCalled = true;
            WorldFog.NoteWalk(f, u); // AI-240: includes ticks spent accumulating a stride.
            int pace = Pace(f, u);
            u->Movement += 1 + WorldProgression.SpeedStep(f, u->Team) + AbilitySpeedStep(f, a, u); if (u->Movement < pace) return;
            SettleMove(f, a, u); // AI-378: a Move arriving at a held cell takes the nearest free one
            if (u->X == u->TargetX && u->Y == u->TargetY && !WorkerInside(u) && !(u->Order == Advance && AdvanceTarget(f, a, u) != null)) { u->Movement = 0; u->Order = Idle; return; } // AI-241: an Advance with a target keeps fighting on its cell
            Next(f, a, u, false, out int nx, out int ny, out bool pursuing, workReach);
            if (nx == u->X && ny == u->Y)
            {
                if (WorkerInside(u) && LeaveStructure(f, a, u, true)) return;
                u->Movement = 0;
                if (skHold) return; // AI-248a: a Skirmish unit near its slot waits (stall counter) before it settles
                if (u->Order == Defend) { ClearDefend(u); u->Work = 0; } // oracle: F-090-02
                if (u->Order == Move || u->Order == Explore || ((u->Order == Attack || u->Order == Advance || u->Order == Defend) && !pursuing)) u->Order = Idle; // a pursuer waits for a free in-reach cell
                return;
            }
            // passage queue: a Move takes a free passage lane, else holds its stride for at most PassageWaitTicks
            if ((u->Order == Move || u->Order == Advance) && u->Movement < pace + PassageWaitTicks) { Next(f, a, u, true, out nx, out ny, out _, workReach); if (nx == u->X && ny == u->Y) return; } // AI-239: Advance queues too
            int stride = nx != u->X && ny != u->Y ? -((pace * 414 + 500) / 1000) : 0; // AI-361
            if (WorldRules.IsCombat(u->Role) || u->FightTarget != 0)
            {
                cs.Moves.Add(new CombatMove { Unit = u, X = nx, Y = ny, StrideDebt = stride, Route = route });
                return;
            }
            u->Movement = stride;
            if (route) DropAnchor(f, u, nx, ny);
            int ox = u->X, oy = u->Y; u->X = nx; u->Y = ny; NoteMoved(a, u, ox, oy);
        }

        internal static bool WorkerInside(WorldUnit* u) => u->Role == WorldRules.Worker && StructureAt(u->X, u->Y, u->Team);

        static bool FindWorkStand(WorldUnit* u, WorldNav route, int gx, int gy, int reach, out int sx, out int sy)
        {
            sx = sy = 0;
            int best = int.MaxValue, tie = int.MaxValue;
            for (int y = gy - 2; y <= gy + 2; y++)
            for (int x = gx - 2; x <= gx + 2; x++)
            {
                if (D2(x, y, gx, gy) > reach || !route.Passable(x, y) || StructureAt(x, y)) continue;
                int distance = route.Distance(u->X, u->Y, x, y);
                int order = SeatOrder(route, u->Team, x, y);
                if (distance < 0 || distance > best || (distance == best && order >= tie)) continue;
                sx = x; sy = y; best = distance; tie = order;
            }
            return best != int.MaxValue;
        }

        // Walk out through friendly footprints if the current order cannot take another step.
        static void ExitStep(Frame f, Actors* a, WorldUnit* u, out int nx, out int ny)
        {
            var nav = Nav(f);
            int team = u->Team, dir = team == 0 ? 1 : -1, vertical = nav.Index == 0 ? 1 : dir;
            var route = StructureTerrain(f, a, team, true, nav)?.Nav ?? nav;
            bool Open(int x, int y) => route.Passable(x, y) && OpenCell(f, x, y) && !StructureAt(x, y, 1 - team);
            int start = u->Y * nav.W + u->X;
            int fallback = start;
            var queue = new Queue<(int cell, int first)>();
            var seen = new HashSet<int> { start };
            queue.Enqueue((start, start));
            while (queue.Count > 0)
            {
                var (cell, first) = queue.Dequeue();
                int x = cell % nav.W, y = cell / nav.W;
                if (!StructureAt(x, y, team))
                {
                    if (!TakenCell(u, x, y)) { nx = first % nav.W; ny = first / nav.W; return; }
                    if (fallback == start) fallback = first;
                    continue;
                }
                for (int dy = -vertical; dy != 2 * vertical; dy += vertical)
                for (int dx = -dir; dx != 2 * dir; dx += dir)
                {
                    int tx = x + dx, ty = y + dy, next = ty * nav.W + tx;
                    if (!Open(tx, ty) || (dx != 0 && dy != 0 && (!Open(tx, y) || !Open(x, ty))) || !seen.Add(next)) continue;
                    queue.Enqueue((next, cell == start ? next : first));
                }
            }
            nx = fallback % nav.W; ny = fallback / nav.W;
        }

        static bool LeaveStructure(Frame f, Actors* a, WorldUnit* u, bool strideDue)
        {
            int pace = Pace(f, u);
            if (!strideDue)
            {
                u->Movement += 1 + WorldProgression.SpeedStep(f, u->Team) + AbilitySpeedStep(f, a, u);
                if (u->Movement < pace) return true;
            }
            ExitStep(f, a, u, out int nx, out int ny);
            if (nx == u->X && ny == u->Y) return false;
            u->Movement = nx != u->X && ny != u->Y ? -((pace * 414 + 500) / 1000) : 0;
            int ox = u->X, oy = u->Y; u->X = nx; u->Y = ny; NoteMoved(a, u, ox, oy);
            return true;
        }

        struct CombatMove { public WorldUnit* Unit; public int X, Y, StrideDebt; public bool Route; }

        // AI-425: choose the leading claim by origin (row, column, then ID for a stack).
        // Odd and even ticks prefer opposite ends of that order, independent of traversal.
        static void ResolveCombatMoves(Frame f, Actors* a)
        {
            var claims = cs.Claims;
            bool lowFirst = (f.Global->Tick & 1) != 0;
            foreach (var move in cs.Moves)
            {
                var u = move.Unit;
                if (u->Hp <= 0) continue;
                int cell = move.Y * Stride + move.X;
                if (!claims.TryGetValue(cell, out var claim))
                {
                    claims[cell] = move;
                    continue;
                }
                var lead = claim.Unit;
                bool lower = u->Y != lead->Y ? u->Y < lead->Y : u->X != lead->X ? u->X < lead->X : u->Id < lead->Id;
                if (lower == lowFirst) claims[cell] = move;
            }
            foreach (var move in cs.Moves)
            {
                var u = move.Unit;
                if (u->Hp <= 0) continue;
                var lead = claims[move.Y * Stride + move.X].Unit;
                if (lead->Team != u->Team) { u->Movement = Pace(f, u); continue; }
                // Two friends that chose the same free passage lane from the snapshot: one takes it, the other keeps holding its stride.
                if (lead != u && (u->Order == Move || u->Order == Advance) && u->Movement < Pace(f, u) + PassageWaitTicks && IsChoke(f, move.X, move.Y)) continue;
                u->Movement = move.StrideDebt;
                if (move.Route) DropAnchor(f, u, move.X, move.Y);
                int ox = u->X, oy = u->Y; u->X = move.X; u->Y = move.Y; NoteMoved(a, u, ox, oy);
            }
            cs.Moves.Clear();
            claims.Clear();
        }

        // The Hall is the first drop-off candidate. A finished Settlement can win on distance.
        static WorldUnit* DropOff(Actors* a, WorldUnit* u)
        { for (int i = 0; i < a->N; i++) if (a->A[i]->Team == u->Team && a->A[i]->Role == WorldRules.Headquarters) return a->A[i]; return null; }

        static bool HasStand(Frame f, Actors* a, WorldUnit* u, int gx, int gy) =>
            Math.Max(Math.Abs(u->TargetX - gx), Math.Abs(u->TargetY - gy)) == 1 && Nav(f).Passable(u->TargetX, u->TargetY) && !BuildingAt(a, u->TargetX, u->TargetY);

        static void GatherTick(Frame f, Actors* a, WorldUnit* u)
        {
            bool limited = Limited(f, u->Resource);
            if (limited && u->Cargo == 0 && !Tapped(f, u, out _, out _) && !Choose(f, a, u, out _, out _)) // every deposit of this resource is exhausted
            { u->Order = Idle; u->Work = 0; u->TargetX = u->X; u->TargetY = u->Y; return; }
            DepositCell(f, a, u, out int gx, out int gy);
            if (u->Cargo == 0)
            {
                // a group Gather keeps a standing cell beside the deposit in TargetX/Y; work starts only on it
                if (HasStand(f, a, u, gx, gy)) { if (u->X != u->TargetX || u->Y != u->TargetY) { Walk(f, a, u); return; } }
                else if (Math.Abs(u->X - gx) > 1 || Math.Abs(u->Y - gy) > 1 || WorkerInside(u)) { u->TargetX = gx; u->TargetY = gy; Walk(f, a, u, 2); return; }
                if (limited)
                {
                    int limit = Limit(f, u->Resource);
                    if (u->Work > 0 && (Math.Abs(u->X - gx) > 1 || Math.Abs(u->Y - gy) > 1)) u->Work = 0; // the deposit changed: start the load over
                    if (limit > 0 && Rank(a, u, gx, gy) >= limit) return; // all slots taken: wait beside the deposit
                }
                u->Work++; if (u->Work < RulesTables.Economy.GatherWorkTicks[u->Resource]) return;
                int load = WorldRules.LoadAmount(Race(f, u->Team), u->Resource, RulesTables.Economy.GatherLoad[u->Resource]);
                u->Cargo = limited ? Take(f, u->Resource, gx, gy, load) : load; u->CargoType = u->Resource; u->Work = 0;
            }
            var hq = DropOff(a, u);
            // AI-238: the Hall wins ties against finished Settlements.
            hq = BuildRules.NearestSettlement(a, u, hq);
            if (hq != null && D2(u->X, u->Y, hq->X, hq->Y) <= 4 && !WorkerInside(u))
            {
                int resource = u->Team * 3 + u->CargoType;
                f.Global->Bank[resource] += u->Cargo;
                f.Global->WGathered[resource] += u->Cargo;
                u->Cargo = 0;
                u->Work = 0;
            }
            else if (hq != null)
            {
                bool stand = HasStand(f, a, u, gx, gy); int sx = u->TargetX, sy = u->TargetY;
                u->TargetX = hq->X; u->TargetY = hq->Y; Walk(f, a, u, 4);
                if (stand) { u->TargetX = sx; u->TargetY = sy; }
            }
        }

        public static bool HeadquartersAlive(Actors* a, int team)
        { for (int i = 0; i < a->N; i++) { var u = a->A[i]; if (u->Team == team && u->Hp > 0 && u->Role == WorldRules.Headquarters) return true; } return false; }

        public static readonly string[] OutcomeNames = { "", "Victory", "Defeat", "Draw" };
        public static string OutcomeReason(Frame f) => f.Global->WOutcome == 0 ? "" : f.Global->WSurrender != 0 ? "surrender" : "headquarters"; // AI-270

        // One simulation step N -> N+1 for the economy families (orders already applied for this tick). A match with an outcome no longer advances.
        public static void Step(Frame f, Actors* a)
        {
            var g = f.Global;
            if (g->WOutcome != 0) return;
            BuildRules.KeepTraining(f, a); // AI-502: as an order given before this step
            g->Tick++;
            WorldProgression.Tick(f, a);
            StructureRules.TickUpgrades(f, a); // AI-242: a completed upgrade affects this tick's missile impacts.
            CombatStepStart(f, a); // AI-241: scratch, retaliation timers, arrows due land
            for (int i = 0; i < a->N; i++)
            {
                var u = a->A[i]; if (u->Hp <= 0) continue;
                cs.WalkCalled = false;
                WorldFog.ResetWalk(f, u); // AI-240
                if (WorldRules.IsCombat(u->Role) && u->Cooldown > 0) u->Cooldown--;
                a->Agent = f.Unsafe.TryGetPointer<NavAgent>(a->E[i], out NavAgent* agent) ? agent : null; // AI-239
                if (KitDisengaged(f, u))
                {
                    if (u->Order == Advance) u->Order = Move;
                    if (u->Order == Move) Walk(f, a, u);
                    continue;
                }
                bool wasChase = u->Order == Attack || u->Order == Defend; // AI-331 (AI-341): a kill ends these orders Idle; the unit then takes the next target in the same tick
                if (u->FightHome != 0 && u->FightTarget == 0 && u->Order == Idle && WorldRules.IsCombat(u->Role)) u->FightHome = 0; // AI-454: home again (or stopped on the way)
                bool engaged = false; // AI-331 (AI-320): acquire (Idle combat units; Guard never acquires) and the fight overlay run before the unit's own order
                if (u->FightTarget != 0 || (u->Order == Idle && WorldRules.IsCombat(u->Role)))
                { if (u->FightTarget == 0) Acquire(f, a, u, false); if (u->FightTarget != 0) engaged = EngageTick(f, a, u); }
                if (engaged) { }
                else if (u->Order == Gather) GatherTick(f, a, u);
                // AI-238: workers act before queue advancement and recruitment.
                else if (u->Order == Build) BuildRules.BuildTick(f, a, u);
                else if (u->Order == Repair) BuildRules.RepairTick(f, a, u);
                else if (u->Order == Move) { StrikeInReach(f, a, u); Walk(f, a, u); } // AI-241
                else if (u->Order == Advance) AdvanceTick(f, a, u); // AI-239
                else if (u->Order == Explore) ExploreTick(f, a, u); // AI-240
                else if (u->Order == Raid) RaidTick(f, a, u); // AI-239
                else if (u->Order == Attack) AttackTick(f, a, u); // AI-241
                else if (u->Order == Board) BoardTick(f, a, u);
                else if (u->Order == Pickup) PickupTick(f, a, u);
                else if (u->Order == Defend) DefendTick(f, a, u); // AI-241
                else if (u->Order == Idle || u->Order == Guard) { StrikeInReach(f, a, u); SeparateIdle(f, a, u); } // AI-241; AI-378: an Idle stack spreads
                if (!cs.WalkCalled && WorkerInside(u)) LeaveStructure(f, a, u, false);
                if (wasChase && u->Order == Idle && u->FightTarget == 0 && u->Hp > 0 && WorldRules.IsCombat(u->Role)) Acquire(f, a, u, true); // AI-331 (AI-341)
            }
            ResolveStrikes(f, a);
            ResolveCombatMoves(f, a);
            // AI-238: reconcile abandoned work and drop reservations before production.
            BuildRules.AdvanceQueues(f, a);
            FireTowers(f, a); // AI-242: towers target after movement and construction, before production.
            StepKitBurn(f, a);
            for (int i = 0; i < a->N; i++) if (a->A[i]->Hp <= 0 && a->A[i]->FerryShip == 0) BuildRules.DropReservations(f, a, a->A[i]);
            StepSummons(f, a);
            StepCorpses(f, a);
            BuildRules.Produce(f, a);
            RegenerateHeroes(f, a);
            StepAbilityTimers(f, a);
            StepKits(f, a); // AI-301c (nothing without a loadout)
            SweepFerry(f, a);
            bool h0 = HeadquartersAlive(a, 0), h1 = HeadquartersAlive(a, 1);
            bool gave0 = (g->WSurrender & 1) != 0, gave1 = (g->WSurrender & 2) != 0, out0 = !h0 || gave0, out1 = !h1 || gave1; // AI-270
            int outcome = out0 && out1 ? 3 : out1 ? 1 : out0 ? 2 : 0; // FirstMatchCombat.ResolveOutcome
            if (outcome != 0) { g->WOutcome = outcome; g->WOutcomeTick = g->Tick; if (!(h0 && gave0) && !(h1 && gave1)) g->WSurrender = 0; }
            // AI-296: Destroy may invalidate the component pointers in a->A, so nothing reads them after the first removal.
            EntityRef* dead = stackalloc EntityRef[a->N];
            int deadCount = 0;
            for (int i = 0; i < a->N; i++)
            {
                var unit = a->A[i];
                if (unit->Hp > 0 || unit->FerryShip != 0) continue;
                RecordHeroFall(f, unit);
                dead[deadCount++] = a->E[i];
            }
            for (int i = 0; i < deadCount; i++) f.Destroy(dead[i]);
            WorldFog.Recompute(f); // AI-240: commands and the next step read the final sight of this tick.
        }
        // AI-238: construction and repair share the existing walk and stride handling.
        internal static void BuildWalk(Frame f, Actors* a, WorldUnit* worker, int reach) => Walk(f, a, worker, reach);
        internal static void BuildClearHold(Frame f, WorldUnit* worker) => ClearHold(f, worker);

        // Production follows combat. Later producers need the new occupancy immediately, while targets are rebuilt next tick.
        internal static bool ProductionCellTaken(WorldUnit* producer, int x, int y) => TakenCell(producer, x, y);
        internal static void NoteProductionSpawn(WorldUnit* unit) => cs.Ent[(unit->Y * cs.W + unit->X) * 2 + unit->Team]++;
    }

}

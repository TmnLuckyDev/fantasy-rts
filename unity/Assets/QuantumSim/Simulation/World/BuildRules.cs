namespace Quantum
{
    using System;
    using AshAndIron.QuantumData;
    using static Quantum.WorldRules;

    // AI-238: the Oracle's placement and foundation rules. The actor view is sorted by gameplay id.
    public static unsafe partial class BuildRules
    {
        static int Race(Frame f, int team) => f.Global->WRace[team];
        static int CellDistance2(int x, int y, int tx, int ty) => (x - tx) * (x - tx) + (y - ty) * (y - ty);
        static int Distance2(WorldUnit* u, WorldUnit* v) => CellDistance2(u->X, u->Y, v->X, v->Y);
        static bool Owned(WorldUnit* u, int team) => u != null && u->Hp > 0 && u->Team == team;
        static bool IsWorker(WorldUnit* u, int team) => Owned(u, team) && u->Role == Worker;
        static bool IsSite(WorldUnit* u, int team) => Owned(u, team) && IsBuilding(u->Role);
        static bool IsOpen(WorldUnit* u, int team) => IsSite(u, team) && u->Order == WorldSim.Building;

        static int RoleOf(Frame f, int team, string kind)
        {
            return RulesTables.Kinds.TryGetValue(kind, out var row) && Kind(Race(f, team), row.Role) == kind ? row.Role : -1;
        }

        static WorldUnit* AddActor(Frame f, WorldSim.Actors* a, int team, int role, int x, int y)
        {
            var e = WorldSim.Spawn(f, f.Global->NextId++, team, role, x, y);
            var u = f.Unsafe.GetPointer<WorldUnit>(e);
            a->A[a->N] = u;
            a->E[a->N++] = e;
            return u;
        }

        static void SetBuild(WorldUnit* worker, int siteId)
        {
            worker->Order = WorldSim.Build;
            worker->Work = siteId;
        }

        public static string Place(Frame f, WorldSim.Actors* a, int team, int workerId, string kind, int x, int y)
        {
            string reason = PlaceFoundation(f, a, team, workerId, kind, x, y, out var worker, out int site);
            if (reason == "") SetBuild(worker, site);
            return reason;
        }

        static string PlaceFoundation(Frame f, WorldSim.Actors* a, int team, int workerId, string kind, int x, int y, out WorldUnit* worker, out int site)
        {
            worker = null;
            site = 0;
            if (team == 1 && f.Global->WComputerSeat1 != 0) return "team";
            int role = RoleOf(f, team, kind);
            if (!IsBuilding(role) || role == Wall) return "unknown_kind";
            var row = Row(Race(f, team), role);
            if (row.HallTier > WorldProgression.HallLevel(f, team)) return "tier";
            worker = WorldSim.Find(a, workerId);
            if (!IsWorker(worker, team)) return "worker";

            var reason = PlaceError(f, a, team, role, x, y);
            if (reason != "") return reason;
            int bank = team * 3;
            if (f.Global->Bank[bank + Wood] < row.Wood) return "need_wood";
            if (f.Global->Bank[bank + Stone] < row.Stone) return "need_stone";
            if (WorldSim.WorkerDistance(f, a, worker, x, y) < 0) return "unreachable";
            if (a->N == WorldSim.MaxActors) return "world_full";

            f.Global->Bank[bank + Wood] -= row.Wood;
            f.Global->Bank[bank + Stone] -= row.Stone;
            site = Foundation(f, a, team, role, x, y)->Id;
            return "";
        }

        static WorldUnit* Foundation(Frame f, WorldSim.Actors* a, int team, int role, int x, int y)
        {
            var site = AddActor(f, a, team, role, x, y);
            site->Hp = Row(Race(f, team), role).FoundationHp;
            site->Order = WorldSim.Building;
            return site;
        }

        static string PlaceError(Frame f, WorldSim.Actors* a, int team, int role, int x, int y)
        {
            var nav = WorldSim.Nav(f);
            if (!nav.InBounds(x, y)) return "outside_map";
            if (WorldFog.Unexplored(f, team, x, y)) return "unexplored";
            if (!nav.Passable(x, y)) return "terrain";
            if (role == Port && !TouchesWater(nav, x, y)) return "coast";
            if (role == Wall && nav.Route)
            {
                var tile = nav.Map.TileAt(x, y);
                if (tile != TerrainTile.Grass && tile != TerrainTile.Road) return "terrain";
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                        if (nav.Map.IsWater(x + dx, y + dy)) return "shoreline";
            }

            int radius = Row(Race(f, team), role).BuildRadius;
            string seen = "";
            bool hidden = false;
            for (int i = 0; i < a->N; i++)
            {
                var actor = a->A[i];
                if (actor->Hp <= 0) continue;
                bool structure = IsStructure(actor->Role);
                if (!structure && actor->Team == team && actor->X == x && actor->Y == y && actor->Role == Worker) continue;
                int gap = radius + (structure ? Row(Race(f, actor->Team), actor->Role).BuildRadius : 11);
                if (CellDistance2(x, y, actor->X, actor->Y) * 1024L >= gap * gap) continue;
                // AI-240: a remembered structure can explain a block; a unit must be currently detectable.
                if (actor->Team != team && (structure
                    ? !WorldSim.KnownStructure(f, team, actor)
                    : WorldFog.At(f, team, actor->X, actor->Y) < 2 || !WorldFog.PassesAmbush(f, team, actor))) hidden = true;
                else if (structure) return "too_close";
                else seen = "unit_in_way";
            }
            return seen != "" ? seen : hidden ? "blocked_site" : "";
        }

        static bool TouchesWater(WorldNav nav, int x, int y)
        {
            for (int d = 1; d <= 3; d++)
                if (nav.Map.IsWater(x + d, y) || nav.Map.IsWater(x - d, y) ||
                    nav.Map.IsWater(x, y + d) || nav.Map.IsWater(x, y - d)) return true;
            return false;
        }

        public static string WallLine(Frame f, WorldSim.Actors* a, int team, int workerId, int x, int y, int endX, int endY)
        {
            if (team == 1 && f.Global->WComputerSeat1 != 0) return "team";
            var worker = WorldSim.Find(a, workerId);
            if (!IsWorker(worker, team)) return "worker";
            var nav = WorldSim.Nav(f);
            if (!nav.InBounds(x, y) || !nav.InBounds(endX, endY)) return "outside_map";

            int dx = Math.Abs(endX - x), dy = Math.Abs(endY - y);
            int sx = Math.Sign(endX - x), sy = Math.Sign(endY - y);
            int ix = 0, iy = 0, first = 0, bank = team * 3 + Stone;
            int cost = Row(Race(f, team), Wall).Stone;
            string last = "";
            while (true)
            {
                var error = PlaceError(f, a, team, Wall, x, y);
                if (error == "" && f.Global->Bank[bank] < cost) error = "need_stone";
                if (error == "" && WorldSim.WorkerDistance(f, a, worker, x, y) < 0) error = "unreachable";
                if (error == "" && a->N == WorldSim.MaxActors) error = "world_full";
                if (error == "")
                {
                    f.Global->Bank[bank] -= cost;
                    int id = Foundation(f, a, team, Wall, x, y)->Id;
                    if (first == 0) first = id;
                }
                else last = error;
                if (ix == dx && iy == dy) break;
                if (ix < dx && (iy >= dy || (2 * ix + 1) * dy <= (2 * iy + 1) * dx)) { x += sx; ix++; }
                else { y += sy; iy++; }
            }
            if (first == 0) return last;
            SetBuild(worker, first);
            return "";
        }

        static bool OtherOrdersSite(WorldSim.Actors* a, int team, int siteId, int order, int except)
        {
            for (int i = 0; i < a->N; i++)
            {
                var u = a->A[i];
                if (Owned(u, team) && u->Id != except && u->Order == order && u->Work == siteId) return true;
            }
            return false;
        }

        public static string Resume(Frame f, WorldSim.Actors* a, int team, int[] ids, int x, int y)
        {
            foreach (int id in ids)
                if (!IsWorker(WorldSim.Find(a, id), team)) return "not_worker";

            WorldUnit* site = null;
            for (int i = 0; i < a->N; i++)
            {
                var b = a->A[i];
                if (IsSite(b, team) && (y < 0 ? b->Id == x : b->X == x && b->Y == y)) { site = b; break; }
            }
            if (site == null) return "no_foundation";
            if (site->Order != WorldSim.Building) return "complete";
            if (OtherOrdersSite(a, team, site->Id, WorldSim.Build, 0)) return "has_builder";
            var worker = Nearest(f, a, ids, site);
            if (worker == null) return "unreachable";
            SetBuild(worker, site->Id);
            WorldSim.BuildClearHold(f, worker);
            return "";
        }

        static WorldUnit* Nearest(Frame f, WorldSim.Actors* a, int[] ids, WorldUnit* site)
        {
            WorldUnit* best = null;
            int shortest = int.MaxValue;
            var nav = WorldSim.Nav(f);
            foreach (int id in ids)
            {
                var u = WorldSim.Find(a, id);
                int cost = WorldSim.WorkerDistance(f, a, u, site->X, site->Y);
                if (cost < 0 || cost > shortest || (cost == shortest && id >= best->Id)) continue;
                shortest = cost;
                best = u;
            }
            return best;
        }

        public static string CancelFoundation(Frame f, WorldSim.Actors* a, int team, int id)
        {
            var site = WorldSim.Find(a, id);
            if (!IsSite(site, team)) return "no_foundation";
            if (site->Order != WorldSim.Building) return "complete";
            var row = Row(Race(f, team), site->Role);
            int remaining = row.Ticks - site->Work;
            f.Global->Bank[team * 3 + Wood] += row.Wood * remaining / row.Ticks;
            f.Global->Bank[team * 3 + Stone] += row.Stone * remaining / row.Ticks;
            for (int i = 0; i < a->N; i++)
            {
                var u = a->A[i];
                if (u->Team == team && u->Order == WorldSim.Build && u->Work == id) SetIdle(u);
            }
            site->Hp = 0;
            return "";
        }

        static void SetIdle(WorldUnit* worker)
        {
            worker->Order = WorldSim.Idle;
            worker->Work = 0;
            worker->TargetX = worker->X;
            worker->TargetY = worker->Y;
        }

        public static void BuildTick(Frame f, WorldSim.Actors* a, WorldUnit* worker)
        {
            var site = WorldSim.Find(a, worker->Work);
            if (!IsOpen(site, worker->Team)) { worker->Order = WorldSim.Idle; return; }
            if (Distance2(worker, site) > 1 || WorldSim.WorkerInside(worker))
            {
                worker->TargetX = site->X;
                worker->TargetY = site->Y;
                WorldSim.BuildWalk(f, a, worker, 1);
                return;
            }
            var row = Row(Race(f, site->Team), site->Role);
            int maxHp = StructureRules.MaxHp(f, site), gain = maxHp - row.FoundationHp;
            int hpBefore = gain * site->Work / row.Ticks;
            site->Work = Math.Min(row.Ticks, site->Work + 1);
            int hpAfter = gain * site->Work / row.Ticks;
            site->Hp = Math.Min(maxHp, site->Hp + hpAfter - hpBefore);
            if (site->Work < row.Ticks) return;
            site->Order = WorldSim.Ready;
            f.Global->WBuildingsBuilt[site->Team]++;
            if (site->Role == Wall)
            {
                for (int i = 0; i < a->N; i++)
                {
                    var next = a->A[i];
                    if (!IsOpen(next, worker->Team) || next->Role != Wall || OtherOrdersSite(a, worker->Team, next->Id, WorldSim.Build, 0)) continue;
                    SetBuild(worker, next->Id);
                    return;
                }
            }
            WorldSim.FinishBuild(f, worker); // AI-304
        }

        public static WorldUnit* NearestSettlement(WorldSim.Actors* a, WorldUnit* worker, WorldUnit* hall)
        {
            var best = hall;
            int distance = hall == null ? int.MaxValue : Distance2(worker, hall);
            for (int i = 0; i < a->N; i++)
            {
                var site = a->A[i];
                if (!Owned(site, worker->Team) || site->Role != Settlement || site->Order != WorldSim.Ready) continue;
                int d = Distance2(worker, site);
                if (d >= distance) continue;
                best = site;
                distance = d;
            }
            return best;
        }
    }
}

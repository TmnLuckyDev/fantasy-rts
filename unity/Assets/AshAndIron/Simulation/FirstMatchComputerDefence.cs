using System;
using System.Collections.Generic;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-445: the Normal and Hard computer defends its base. It pays for towers and short wall pieces with its own wood and stone and builds
    // them with its own workers, repairs what was hit, and calls a wave home only when the home guard is outmatched. Easy does none of this.
    // No save field: what stands, what is damaged and what is under attack are all read from the match.
    public static partial class FirstMatchComputer
    {
        // Private on purpose: public consts of this class are exported to rules-export.json.
        const int NormalTowers = 2, HardTowers = 4, NormalWalls = 2, HardWalls = 4, NormalTowerTick = 2200, HardTowerTick = 1600;
        const int TowerCoverCells = 4, TowerSiteCells = 3, ApproachSteps = 5, WallSteps = 9, WallGap = 2, RepairBank = 30, Spare = 50;

        public static bool Fortifies(MatchState s) => !Before && s.seats?.difficulty != MatchSetup.Easy;
        // AI-136: a Rush builds none; Defensive builds more, and two towers even on Easy (they only defend).
        public static int TowerCap(MatchState s) => StyleOf(s) is var style && style == ComputerStrategy.Rush ? 0 : !Fortifies(s) ? (style == ComputerStrategy.Defensive ? EasyDefensiveTowers : 0)
            : (s.seats?.difficulty == MatchSetup.Hard ? HardTowers : NormalTowers) + (style == ComputerStrategy.Defensive ? DefensiveExtra : 0);
        public static int WallCap(MatchState s) => !Fortifies(s) || StyleOf(s) == ComputerStrategy.Rush ? 0
            : (s.seats?.difficulty == MatchSetup.Hard ? HardWalls : NormalWalls) + (StyleOf(s) == ComputerStrategy.Defensive ? DefensiveExtra : 0);
        const int EasyDefensiveTowers = 2, DefensiveExtra = 2, DefensiveTowerTick = 600;

        // AI-136: the Defensive computer pays for its defence before its other buildings, once it can produce soldiers.
        static bool TowersFirst(MatchState s, MapTerrain terrain, MatchUnit hall, List<MatchUnit> workers, string race)
        {
            if (hall == null || StyleOf(s) != ComputerStrategy.Defensive || Standing(s, Role.Barracks) == 0) return false;
            int before = s.buildings.Count; Fortify(s, terrain, hall, workers, race);
            return s.buildings.Count != before;
        }

        static int Standing(MatchState s, Role role)
        {
            int n = 0; foreach (var b in s.buildings) if (b.team == FirstMatchRaces.ComputerTeam && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == role) n++;
            return n;
        }

        // Called by Build when nothing else is needed and nothing is waiting for resources, so a tower never delays production.
        static void Fortify(MatchState s, MapTerrain terrain, MatchUnit hall, List<MatchUnit> workers, string race)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            if (StyleOf(s) == ComputerStrategy.Defensive ? s.tick < DefensiveTowerTick
                : !Fortifies(s) || WaveIndex(hall) < 1 || s.tick < (s.seats?.difficulty == MatchSetup.Hard ? HardTowerTick : NormalTowerTick)) return;
            var builder = DefenceBuilder(s, workers);
            string tower = FirstMatchRaces.Kind(race, Role.Tower);
            int towers = Standing(s, Role.Tower);
            if (towers < TowerCap(s) && CanBuild(s, tower) && FirstMatchProgression.BuildError(s, team, tower) == "" && CanPay(s, tower))
                foreach (var a in TowerAnchors(s, terrain, hall))
                {
                    if (Covered(s, a)) continue;
                    foreach (var c in Around(a.x, a.y, TowerSiteCells))
                        if (Place(s, terrain, builder, tower, c.x, c.y)) return;
                }
            if (towers == 0 || Standing(s, Role.Wall) >= WallCap(s)) return;
            string wall = FirstMatchRaces.Kind(race, Role.Wall);
            if (!CanBuild(s, wall) || !CanPay(s, wall)) return;
            foreach (var c in WallCells(s, terrain, hall))
                if (FirstMatchWalls.SiteError(s, c.x, c.y) == "" && Place(s, terrain, builder, wall, c.x, c.y)) return;
        }

        // A wood or stone worker builds the defence (the pile that is larger), so the gold the waves are paid with keeps coming in.
        static MatchUnit DefenceBuilder(MatchState s, List<MatchUnit> workers)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            int spare = s.bank[team * 3 + 2] > s.bank[team * 3 + 1] ? 2 : 1;
            return workers.FindLast(w => w.order == "Gather" && w.resource == spare) ?? workers.FindLast(w => w.order == "Gather" && w.resource != 0) ?? workers[workers.Count - 1];
        }

        static bool CanPay(MatchState s, string kind) =>
            s.bank[FirstMatchRaces.ComputerTeam * 3 + 1] >= FirstMatchTroops.BuildWood(kind) && s.bank[FirstMatchRaces.ComputerTeam * 3 + 2] >= FirstMatchTroops.BuildStone(kind) + Spare;

        static bool Place(MatchState s, MapTerrain terrain, MatchUnit builder, string kind, int x, int y)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            if (!SiteFree(s, kind, x, y) || FirstMatchTerrain.Distance(s, builder.x, builder.y, x, y) < 0 || !KeepsOpen(s, terrain, x, y)) return false;
            s.bank[team * 3 + 1] -= FirstMatchTroops.BuildWood(kind); s.bank[team * 3 + 2] -= FirstMatchTroops.BuildStone(kind);
            var b = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = y, hp = FirstMatchTroops.FoundationHp(kind), order = "Building" };
            s.buildings.Add(b); builder.order = "Build"; builder.work = b.id; return true;
        }

        static bool Covered(MatchState s, Cell a)
        {
            foreach (var b in s.buildings)
                if (b.team == FirstMatchRaces.ComputerTeam && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == Role.Tower && (b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y) <= TowerCoverCells * TowerCoverCells) return true;
            return false;
        }

        // Where a tower is wanted, most urgent first: a damaged building (that is where the attack came), the approach to the Hall, the three
        // home deposits, and the two flanks of the approach.
        static IEnumerable<Cell> TowerAnchors(MatchState s, MapTerrain terrain, MatchUnit hall)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            foreach (var b in s.buildings)
                if (b.team == team && b.hp > 0 && b.order == "Ready" && b.hp < FirstMatchSimulation.RepairMaxHp(s, b) && FirstMatchRaces.RoleOf(b.kind) != Role.Wall) yield return new Cell(b.x, b.y);
            Approach(terrain, hall, ApproachSteps, out var front, out int px, out int py);
            yield return front;
            for (int r = 0; r < 3; r++) { FirstMatchSimulation.DepositFor(s, team, r, out int gx, out int gy); yield return new Cell(gx, gy); }
            yield return new Cell(front.x + px * 5, front.y + py * 5);
            yield return new Cell(front.x - px * 5, front.y - py * 5);
        }

        // The cell `steps` along the public route from the Hall to the player's start, and the unit step across that route.
        static void Approach(MapTerrain terrain, MatchUnit hall, int steps, out Cell at, out int px, out int py)
        {
            terrain.Base(FirstMatchRaces.PlayerTeam, out int bx, out int by);
            at = new Cell(hall.x, hall.y); var back = at;
            for (int i = 0; i < steps; i++)
            {
                var next = terrain.NextStep(at.x, at.y, bx, by, null);
                if (next.x == at.x && next.y == at.y) break;
                if (i == steps - 3) back = at;
                at = next;
            }
            int dx = at.x - back.x, dy = at.y - back.y;
            px = Math.Abs(dx) > Math.Abs(dy) * 2 ? 0 : Math.Abs(dy) > Math.Abs(dx) * 2 ? 1 : -Math.Sign(dy);
            py = Math.Abs(dx) > Math.Abs(dy) * 2 ? 1 : Math.Abs(dy) > Math.Abs(dx) * 2 ? 0 : Math.Sign(dx);
            if (px == 0 && py == 0) py = 1;
        }

        // Two short pieces across the approach with the middle (WallGap - 1 cells each side of the route) left open.
        static IEnumerable<Cell> WallCells(MatchState s, MapTerrain terrain, MatchUnit hall)
        {
            Approach(terrain, hall, WallSteps, out var at, out int px, out int py);
            for (int i = 0; i < 2; i++)
            {
                yield return new Cell(at.x + px * (WallGap + i), at.y + py * (WallGap + i));
                yield return new Cell(at.x - px * (WallGap + i), at.y - py * (WallGap + i));
            }
        }

        static List<Cell> Around(int cx, int cy, int radius)
        {
            var cells = new List<Cell>();
            for (int d = 0; d <= radius * radius; d++)
            for (int y = cy - radius; y <= cy + radius; y++)
            for (int x = cx - radius; x <= cx + radius; x++)
                if ((x - cx) * (x - cx) + (y - cy) * (y - cy) == d) cells.Add(new Cell(x, y));
            return cells;
        }

        // Would a structure on (x, y) close anything off? Floods the land from the player's Hall around the computer's own structures, with and
        // without the new one. Every other open cell must stay reachable, and every computer building, home deposit and the player's Hall that
        // had a reachable neighbour must keep one (the exit, the spawn place and the way to the mine).
        public static bool KeepsOpen(MatchState s, MapTerrain terrain, int x, int y)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            int w = terrain.Width, h = terrain.Height;
            if (x < 0 || y < 0 || x >= w || y >= h) return false;
            terrain.Base(FirstMatchRaces.PlayerTeam, out int bx, out int by);
            var open = (bool[])terrain.Grid.open.Clone();
            var keep = new List<Cell> { new Cell(bx, by) };
            foreach (var list in new[] { s.units, s.buildings })
            foreach (var b in list)
                if (b.team == team && b.hp > 0 && (list == s.buildings || FirstMatchSimulation.IsHeadquarters(b))) { open[b.y * w + b.x] = false; keep.Add(new Cell(b.x, b.y)); }
            for (int r = 0; r < 3; r++) { FirstMatchSimulation.DepositFor(s, team, r, out int gx, out int gy); keep.Add(new Cell(gx, gy)); }
            int candidate = y * w + x;
            if (!open[candidate]) return true;
            var reached = new byte[open.Length];
            var queue = new int[open.Length];
            int before = Flood(open, reached, queue, w, h, bx, by, 1, open.Length);
            if (reached[candidate] == 0) return true; // Removing an unreachable cell cannot change reachability.

            open[candidate] = false;
            // Closing a reachable cell can only remove cells. If we find all the remaining cells, the search is done.
            if (Flood(open, reached, queue, w, h, bx, by, 2, before - 1) != before - 1) return false;
            // All previously reachable neighbours except the candidate survived. Only its neighbours can lose access.
            foreach (var k in keep)
                if (Math.Abs(k.x - x) <= 1 && Math.Abs(k.y - y) <= 1 && (k.x != x || k.y != y) &&
                    !Touches(reached, w, h, k)) return false;
            return true;
        }

        static bool Touches(byte[] reached, int w, int h, Cell c)
        {
            for (int y = c.y - 1; y <= c.y + 1; y++)
            for (int x = c.x - 1; x <= c.x + 1; x++)
                if ((x != c.x || y != c.y) && x >= 0 && y >= 0 && x < w && y < h && reached[y * w + x] == 2) return true;
            return false;
        }

        // Every allowed diagonal has an open two-step cardinal route, so diagonals add no reachability.
        static int Flood(bool[] open, byte[] reached, int[] queue, int w, int h, int sx, int sy, byte mark, int target)
        {
            int read = 0, count = 0;
            void Visit(int cell)
            {
                if (!open[cell] || reached[cell] == mark) return;
                reached[cell] = mark;
                queue[count++] = cell;
            }

            for (int y = Math.Max(0, sy - 1); y <= Math.Min(h - 1, sy + 1); y++)
            for (int x = Math.Max(0, sx - 1); x <= Math.Min(w - 1, sx + 1); x++)
                if (x != sx || y != sy) Visit(y * w + x);

            while (read < count && count < target)
            {
                int cell = queue[read++], x = cell % w;
                if (x > 0) Visit(cell - 1);
                if (x + 1 < w) Visit(cell + 1);
                if (cell >= w) Visit(cell - w);
                if (cell + w < open.Length) Visit(cell + w);
            }
            return count;
        }

        // The lowest-id seen enemy fighter or structure near the computer's Hall or any of its buildings.
        static MatchUnit Intruder(MatchState s, MatchUnit hall)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            MatchUnit intruder = null;
            foreach (var list in new[] { s.units, s.buildings })
            foreach (var e in list)
            {
                if (e.team == team || e.hp <= 0 || FirstMatchSimulation.IsWorker(e) || !NearHome(s, team, hall, e)) continue;
                if (!FirstMatchSimulation.TeamSees(s, team, e) || (intruder != null && e.id > intruder.id)) continue;
                intruder = e;
            }
            return intruder;
        }

        // One worker repairs one damaged building while no enemy is seen at home (the normal repair rule and price).
        static void Mend(MatchState s, MatchUnit hall, List<MatchUnit> workers)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            if (!Fortifies(s) || s.bank[team * 3 + 1] < RepairBank || s.bank[team * 3 + 2] < RepairBank) return;
            if (workers.Exists(w => w.order == FirstMatchSimulation.RepairOrder) || Intruder(s, hall) != null) return;
            MatchUnit site = hall.hp < FirstMatchSimulation.RepairMaxHp(s, hall) && UsesBuilding(s, hall) ? hall : null;
            foreach (var b in s.buildings)
                if (b.team == team && b.hp > 0 && b.order == "Ready" && b.hp < FirstMatchSimulation.RepairMaxHp(s, b) && UsesBuilding(s, b) && (site == null || (FirstMatchRaces.RoleOf(b.kind) == Role.Tower && FirstMatchRaces.RoleOf(site.kind) != Role.Tower))) site = b;
            if (site == null) return;
            var hand = workers.Find(w => w.order == "Gather" && w.resource == 0) ?? workers.Find(w => w.order == "Gather");
            if (hand != null) FirstMatchSimulation.TryRepair(s, team, new[] { hand.id }, site.id, out _);
        }

        // A wave that is out turns back only when that helps: the seen attackers are stronger than the fighters and towers at home, and the raider
        // is still nearer to its own Hall than to the player's start.
        static void CallBack(MatchState s, MapTerrain terrain, MatchUnit hall, List<MatchUnit> army, List<MatchUnit> reserve, MatchUnit intruder)
        {
            const int team = FirstMatchRaces.ComputerTeam;
            if (!Fortifies(s)) return;
            long threat = 0, guard = 0;
            foreach (var e in s.units)
                if (e.team != team && e.hp > 0 && !FirstMatchSimulation.IsWorker(e) && NearHome(s, team, hall, e) && FirstMatchSimulation.TeamSees(s, team, e)) threat += Strength(e);
            foreach (var u in reserve) if (Dist2(u, hall) <= HomeRecallCells * HomeRecallCells) guard += Strength(u);
            foreach (var b in s.buildings) if (b.team == team && b.hp > 0 && b.order == "Ready" && FirstMatchRaces.RoleOf(b.kind) == Role.Tower) guard += Strength(b);
            if (threat <= guard) return;
            terrain.Base(FirstMatchRaces.PlayerTeam, out int bx, out int by);
            foreach (var u in army)
                if (u.order == "Raid" && Dist2(u, hall) < (u.x - bx) * (u.x - bx) + (u.y - by) * (u.y - by))
                    FirstMatchSimulation.Issue(s, team, u.id, "Advance", intruder.x, intruder.y, 0);
        }
    }
}

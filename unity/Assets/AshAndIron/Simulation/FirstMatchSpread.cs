using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-378: army clutter. A trained unit stands on the door cell (FirstMatchSimulation.TryHeroSlot, 2 cells out toward the map centre) and, with no rally set, walks to a default
    // rally 3 cells out. Move arrivals and Idle stacks settle onto distinct nearby free cells: the nearest cell by squared distance, ties by SeatOrder (AI-408), never a cell that
    // holds another unit or structure or is the target of another walker. Integer only; the same rule is WorldSim.Spread in the Quantum world.
    public static class FirstMatchSpread
    {
        public const int SettleReach = 3, SettleRings = 4, IdleRings = 3, RallyAhead = 3;

        // AI-382: formation spacing of a group Move or Advance. `cells` are the free slots, nearest first. A group of up to WideGroup keeps a free cell between any two
        // slots, up to CheckerGroup no two slots share an edge, a larger group stays dense. Slots that do not fit (passage, tight ground) follow in a tighter pass,
        // down to the nearest free cell, so a group is never refused for spacing.
        public const int WideGroup = 12, CheckerGroup = 24;
        public static List<Cell> Spaced(List<Cell> cells, int count)
        {
            if (count < 2 || count > CheckerGroup) return cells;
            var picked = new List<Cell>(); var used = new bool[cells.Count];
            for (int gap = count <= WideGroup ? 2 : 1; gap >= 0 && picked.Count < count; gap--)
                for (int i = 0; i < cells.Count && picked.Count < count; i++)
                    if (!used[i] && Apart(picked, cells[i], gap)) { used[i] = true; picked.Add(cells[i]); }
            return picked;
        }

        // gap 2: not adjacent, diagonals included; gap 1: no shared edge; gap 0: any other cell.
        static bool Apart(List<Cell> picked, Cell c, int gap)
        {
            foreach (var p in picked)
            {
                int dx = Math.Abs(p.x - c.x), dy = Math.Abs(p.y - c.y);
                if (gap == 2 ? Math.Max(dx, dy) < 2 : gap == 1 && dx + dy < 2) return false;
            }
            return true;
        }

        static bool Leaving(MatchUnit v) => (v.order == "Move" || v.order == "Advance") && (v.x != v.targetX || v.y != v.targetY);

        // AI-510: where a player's unit is sent must not depend on anything its seat cannot see. It judges a cell by its own units and buildings and by the
        // enemies it sees now; where an enemy walks to stays hidden. The computer's army is judged by everything, as before.
        static bool Ours(MatchState s, MatchUnit self, MatchUnit v) => v.team == self.team || !FirstMatchTwoSeats.HumanSeat(s, self.team);
        static bool Known(MatchState s, MatchUnit self, MatchUnit v) => Ours(s, self, v) || FirstMatchSimulation.TeamSees(s, self.team, v);

        // A cell holds another live unit that is not walking away, or any structure.
        static bool HeldByOther(MatchState s, MatchUnit self, int x, int y)
        {
            foreach (var v in s.units) if (v != self && v.hp > 0 && v.x == x && v.y == y && !Leaving(v) && Known(s, self, v)) return true;
            foreach (var b in s.buildings) if (b.hp > 0 && b.x == x && b.y == y && Known(s, self, b)) return true;
            return false;
        }

        static bool CandidateFree(MatchState s, MatchUnit self, int x, int y)
        {
            foreach (var v in s.units) if (v != self && v.hp > 0 && ((v.x == x && v.y == y && Known(s, self, v)) || ((v.order == "Move" || v.order == "Advance") && v.targetX == x && v.targetY == y && Ours(s, self, v)))) return false;
            foreach (var b in s.buildings) if (b.hp > 0 && b.x == x && b.y == y && Known(s, self, b)) return false;
            return true;
        }

        // The nearest free passable cell around (cx, cy) within `rings` Chebyshev rings, not (cx, cy) itself.
        public static bool FindCell(MatchState s, MatchUnit self, int cx, int cy, int rings, out int nx, out int ny)
        {
            nx = ny = 0; int best = int.MaxValue, order = int.MaxValue; bool firstLand = FirstMatchTerrain.Of(s) == null;
            bool worker = FirstMatchSimulation.IsWorker(self);
            for (int y = cy - rings; y <= cy + rings; y++)
            for (int x = cx - rings; x <= cx + rings; x++)
            {
                int d = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                if (d == 0 || d > best || !FirstMatchTerrain.IsPassable(s, x, y) || (firstLand && !worker && FirstMatchSimulation.InPassage(x, y)) || !CandidateFree(s, self, x, y) ||
                    (worker && FirstMatchTerrain.WorkerDistance(s, self, x, y) < 0)) continue;
                int o = FirstMatchSimulation.SeatOrder(s, self.team, x, y); if (d == best && o > order) continue;
                best = d; order = o; nx = x; ny = y;
            }
            return best != int.MaxValue;
        }

        // A Move walker within SettleReach of a target cell another unit already holds takes the nearest free cell instead.
        public static void SettleMove(MatchState s, MatchUnit u)
        {
            if (u.order != "Move" || FirstMatchRaces.IsShip(u.kind)) return;
            bool covered = FirstMatchSimulation.IsWorker(u) && FirstMatchSimulation.StructureAt(s, u.targetX, u.targetY) && KnownStructure(s, u, u.targetX, u.targetY);
            if (!covered && ((u.x == u.targetX && u.y == u.targetY) ||
                Math.Max(Math.Abs(u.x - u.targetX), Math.Abs(u.y - u.targetY)) > SettleReach || !HeldByOther(s, u, u.targetX, u.targetY))) return;
            int limit = covered ? Math.Max(FirstMatchTerrain.Width(s), FirstMatchTerrain.Height(s)) : SettleRings;
            for (int rings = SettleRings; rings <= limit; rings = rings == limit ? limit + 1 : Math.Min(limit, rings * 2))
                if (FindCell(s, u, u.targetX, u.targetY, rings, out int nx, out int ny)) { u.targetX = nx; u.targetY = ny; return; }
        }

        static bool KnownStructure(MatchState s, MatchUnit self, int x, int y)
        {
            foreach (var b in s.buildings) if (b.hp > 0 && b.x == x && b.y == y && Known(s, self, b)) return true;
            foreach (var h in s.units) if (h.hp > 0 && h.x == x && h.y == y && FirstMatchSimulation.IsHeadquarters(h) && Known(s, self, h)) return true;
            return false;
        }

        // An Idle combat unit sharing its cell with a lower-id friendly unit steps to the nearest free cell (a plain Move; the stack never persists).
        public static void SeparateIdle(MatchState s, MatchUnit u)
        {
            if (u.order != "Idle" || u.fightTarget != 0 || !FirstMatchRaces.IsCombat(u.kind) || FirstMatchRaces.IsShip(u.kind)) return;
            bool stacked = false;
            foreach (var v in s.units) if (v != u && v.hp > 0 && v.team == u.team && v.id < u.id && v.x == u.x && v.y == u.y && !Leaving(v)) { stacked = true; break; }
            if (stacked && FindCell(s, u, u.x, u.y, IdleRings, out int nx, out int ny)) { u.order = "Move"; u.targetX = nx; u.targetY = ny; u.work = 0; FirstMatchSimulation.ClearHold(u); }
        }

        // AI-497: a player's new soldier gets its own cell at spawn: the nearest one to the rally point that the player can see. A rally the player set is
        // taken exactly while it is free. Among the cells walkable from the point within MusterReach, the best tier wins, then the distance, then SeatOrder:
        // 0 in the open, off the workers' roads and no soldier on an edge neighbour; 1 in the open and off the roads; 2 in the open; 3 any free cell.
        public const int MusterReach = 8, MusterAhead = 1, MusterBelow = 2;

        static bool Soldier(MatchUnit v) => v.hp > 0 && FirstMatchRaces.IsCombat(v.kind) && !FirstMatchRaces.IsShip(v.kind);

        // Screen up is +y and structures are tall: a building covers the two rows behind it and one column to each side (a Hall three rows and two columns);
        // a tree, rock, mine or quarry covers the cell behind it. Walls are low.
        static bool Covers(MatchUnit b, int x, int y)
        {
            if (b.hp <= 0 || FirstMatchWalls.IsWall(b.kind)) return false;
            bool hall = FirstMatchRaces.IsHeadquarters(b.kind);
            return Math.Abs(x - b.x) <= (hall ? 2 : 1) && y > b.y && y - b.y <= (hall ? 3 : 2);
        }

        // `self`: judge by what its seat knows (AI-510); without it by every building.
        public static bool Hidden(MatchState s, int x, int y, MatchUnit self = null)
        {
            foreach (var b in s.buildings) if (Covers(b, x, y) && (self == null || Known(s, self, b))) return true;
            foreach (var u in s.units) if (FirstMatchSimulation.IsHeadquarters(u) && Covers(u, x, y) && (self == null || Known(s, self, u))) return true;
            var map = FirstMatchTerrain.Of(s)?.Map; if (map == null || y <= 0) return false;
            var tile = map.TileAt(x, y - 1);
            return tile == MapTile.Forest || tile == MapTile.Rock || tile == MapTile.Mine || tile == MapTile.Quarry;
        }

        // Within 1.4 cells of a straight line from an own Hall to one of the seat's deposits.
        static bool OnRoad(MatchState s, int team, int x, int y)
        {
            foreach (var h in s.units)
            {
                if (h.hp <= 0 || h.team != team || !FirstMatchSimulation.IsHeadquarters(h)) continue;
                for (int r = 0; r < 3; r++)
                {
                    FirstMatchSimulation.DepositFor(s, team, r, out int gx, out int gy);
                    long dx = gx - h.x, dy = gy - h.y, px = x - h.x, py = y - h.y, len = dx * dx + dy * dy, along = px * dx + py * dy, cross = px * dy - py * dx;
                    if (along <= 0 ? px * px + py * py <= 2 : along >= len ? (x - gx) * (x - gx) + (y - gy) * (y - gy) <= 2 : cross * cross <= 2 * len) return true;
                }
            }
            return false;
        }

        static bool SoldierBeside(MatchState s, MatchUnit self, int x, int y)
        {
            foreach (var v in s.units)
            {
                if (v == self || !Soldier(v) || !Known(s, self, v)) continue;
                bool leaving = Ours(s, self, v) && Leaving(v); int vx = leaving ? v.targetX : v.x, vy = leaving ? v.targetY : v.y;
                if (Math.Abs(vx - x) + Math.Abs(vy - y) == 1) return true;
            }
            return false;
        }

        // AI-510: false = no free cell at all, the soldier stays by the door. With nothing free within MusterReach the search widens, and then the distance alone decides.
        public static bool Muster(MatchState s, MatchUnit self, bool set, ref int x, ref int y)
        {
            if (set && CandidateFree(s, self, x, y)) return true;
            for (int reach = MusterReach; reach <= MusterReach * 4; reach *= 2)
                if (Search(s, self, reach, ref x, ref y)) return true;
            return false;
        }

        static bool Search(MatchState s, MatchUnit self, int reach, ref int x, ref int y)
        {
            bool firstLand = FirstMatchTerrain.Of(s) == null;
            int Side = 2 * reach + 1;
            var seen = new bool[Side * Side]; var queue = new int[Side * Side]; int head = 0, tail = 0, cx = x, cy = y;
            seen[reach * Side + reach] = true; queue[tail++] = reach * Side + reach;
            int tier = 4, best = int.MaxValue, order = int.MaxValue;
            while (head < tail)
            {
                int i = queue[head++], lx = i % Side, ly = i / Side, nx = cx - reach + lx, ny = cy - reach + ly;
                if (lx > 0) Reach(i - 1, nx - 1, ny);
                if (lx < Side - 1) Reach(i + 1, nx + 1, ny);
                if (ly > 0) Reach(i - Side, nx, ny - 1);
                if (ly < Side - 1) Reach(i + Side, nx, ny + 1);
                if ((firstLand && FirstMatchSimulation.InPassage(nx, ny)) || !CandidateFree(s, self, nx, ny)) continue;
                int d = (nx - cx) * (nx - cx) + (ny - cy) * (ny - cy);
                int t = reach > MusterReach ? 0 : Hidden(s, nx, ny, self) ? 3 : OnRoad(s, self.team, nx, ny) ? 2 : SoldierBeside(s, self, nx, ny) ? 1 : 0;
                if (t > tier || (t == tier && d > best)) continue;
                int o = FirstMatchSimulation.SeatOrder(s, self.team, nx, ny); if (t == tier && d == best && o > order) continue;
                tier = t; best = d; order = o; x = nx; y = ny;
            }
            return tier < 4;

            void Reach(int i, int nx, int ny) { if (!seen[i] && FirstMatchTerrain.IsPassable(s, nx, ny)) { seen[i] = true; queue[tail++] = i; } }
        }

        // The default rally of a producer: RallyAhead cells out toward the map centre (the door side), else the nearest passable cell around that point.
        // AI-497: a player's soldiers gather in front of the building instead, on the side the player sees (MusterAhead toward the centre, MusterBelow down).
        public static bool DefaultRally(MatchState s, MatchUnit producer, out int x, out int y)
        {
            bool human = FirstMatchTwoSeats.HumanSeat(s, producer.team);
            int facing = producer.x < FirstMatchTerrain.Width(s) / 2 ? 1 : -1, tx = producer.x + (human ? MusterAhead : RallyAhead) * facing, ty = producer.y - (human ? MusterBelow : 0);
            x = tx; y = ty; if (FirstMatchTerrain.IsPassable(s, tx, ty)) return true;
            int best = int.MaxValue, order = int.MaxValue;
            for (int cy = ty - 2; cy <= ty + 2; cy++)
            for (int cx = tx - 2; cx <= tx + 2; cx++)
            {
                int d = (cx - tx) * (cx - tx) + (cy - ty) * (cy - ty);
                if (d > best || !FirstMatchTerrain.IsPassable(s, cx, cy)) continue;
                int o = FirstMatchSimulation.SeatOrder(s, producer.team, cx, cy); if (d == best && o > order) continue;
                best = d; order = o; x = cx; y = cy;
            }
            return best != int.MaxValue;
        }
    }
}

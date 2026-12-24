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

        // A cell holds another live unit that is not walking away, or any structure.
        static bool HeldByOther(MatchState s, MatchUnit self, int x, int y)
        {
            foreach (var v in s.units) if (v != self && v.hp > 0 && v.x == x && v.y == y && !Leaving(v)) return true;
            foreach (var b in s.buildings) if (b.hp > 0 && b.x == x && b.y == y) return true;
            return false;
        }

        static bool CandidateFree(MatchState s, MatchUnit self, int x, int y)
        {
            foreach (var v in s.units) if (v != self && v.hp > 0 && ((v.x == x && v.y == y) || ((v.order == "Move" || v.order == "Advance") && v.targetX == x && v.targetY == y))) return false;
            foreach (var b in s.buildings) if (b.hp > 0 && b.x == x && b.y == y) return false;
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
            bool covered = FirstMatchSimulation.IsWorker(u) && FirstMatchSimulation.StructureAt(s, u.targetX, u.targetY);
            if (!covered && ((u.x == u.targetX && u.y == u.targetY) ||
                Math.Max(Math.Abs(u.x - u.targetX), Math.Abs(u.y - u.targetY)) > SettleReach || !HeldByOther(s, u, u.targetX, u.targetY))) return;
            int limit = covered ? Math.Max(FirstMatchTerrain.Width(s), FirstMatchTerrain.Height(s)) : SettleRings;
            for (int rings = SettleRings; rings <= limit; rings = rings == limit ? limit + 1 : Math.Min(limit, rings * 2))
                if (FindCell(s, u, u.targetX, u.targetY, rings, out int nx, out int ny)) { u.targetX = nx; u.targetY = ny; return; }
        }

        // An Idle combat unit sharing its cell with a lower-id friendly unit steps to the nearest free cell (a plain Move; the stack never persists).
        public static void SeparateIdle(MatchState s, MatchUnit u)
        {
            if (u.order != "Idle" || u.fightTarget != 0 || !FirstMatchRaces.IsCombat(u.kind) || FirstMatchRaces.IsShip(u.kind)) return;
            bool stacked = false;
            foreach (var v in s.units) if (v != u && v.hp > 0 && v.team == u.team && v.id < u.id && v.x == u.x && v.y == u.y && !Leaving(v)) { stacked = true; break; }
            if (stacked && FindCell(s, u, u.x, u.y, IdleRings, out int nx, out int ny)) { u.order = "Move"; u.targetX = nx; u.targetY = ny; u.work = 0; FirstMatchSimulation.ClearHold(u); }
        }

        // The default rally of a producer: RallyAhead cells out toward the map centre (the door side), else the nearest passable cell around that point.
        public static bool DefaultRally(MatchState s, MatchUnit producer, out int x, out int y)
        {
            int facing = producer.x < FirstMatchTerrain.Width(s) / 2 ? 1 : -1, tx = producer.x + RallyAhead * facing, ty = producer.y;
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

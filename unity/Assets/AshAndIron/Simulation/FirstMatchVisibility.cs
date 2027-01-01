using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    public static class FirstMatchVisibility
    {
        public const int Width = 36;
        public const int Height = 26;
        public const int CellCount = Width * Height;
        const int AmbushRevealRange = 36, ScoutAmbushRevealRange = 112;

        // det-ok: Fixed integer circle widths from the sight values in the race table.
        static readonly int[][] SightRows = BuildSightRows();

        static int[][] BuildSightRows()
        {
            int largest = 0;
            // det-ok: A maximum has the same value in every enumeration order.
            foreach (string kind in FirstMatchRaces.Kinds)
                largest = Math.Max(largest, FirstMatchRaces.Of(kind).Sight);
            largest += CampaignKeepsakes.MaxSightBonus;
            var rows = new int[largest + 1][];
            for (int radius = 0; radius <= largest; radius++)
                rows[radius] = SightRow(radius);
            return rows;
        }

        static int[] SightRow(int radius)
        {
            var row = new int[radius + 1];
            for (int dy = 0, dx = radius; dy <= radius; dy++)
            {
                while (dx * dx + dy * dy > radius * radius) dx--;
                row[dy] = dx;
            }
            return row;
        }

        public static bool Concealed(MatchState s, MatchUnit unit)
        {
            if (!FirstMatchRaces.HasElfAmbush(unit.kind) || s.tick < unit.ambushRevealedUntil) return false;
            if (unit.order == "Attack" || unit.order == "Defend" || unit.order == FirstMatchFerry.BoardOrder) return false;
            if ((unit.order == "Move" || unit.order == "Advance") && (unit.x != unit.targetX || unit.y != unit.targetY)) return false;
            if (unit.ambushWalking && (unit.order == "Raid" || unit.order == "Advance")) return false;
            return FirstMatchTerrain.BesideForest(s, unit.x, unit.y);
        }

        // Entity detection is separate from terrain fog. Every live detector shares its result with its seat.
        internal static bool PassesAmbush(MatchState s, int team, MatchUnit target, MatchUnit viewer = null)
        {
            if (target.team == team || !Concealed(s, target)) return true;
            if (DetectsAmbush(viewer, team, target)) return true;
            foreach (var unit in s.units)
                if (DetectsAmbush(unit, team, target)) return true;
            foreach (var building in s.buildings)
                if (DetectsAmbush(building, team, target)) return true;
            return false;
        }

        static bool DetectsAmbush(MatchUnit observer, int team, MatchUnit target)
        {
            if (observer == null || observer.team != team || observer.hp <= 0 || observer.order == "Building") return false;
            int range = FirstMatchScout.IsScout(observer) ? ScoutAmbushRevealRange : AmbushRevealRange;
            long dx = (long)target.x - observer.x, dy = (long)target.y - observer.y;
            const int cell = FirstMatchCombat.UnitsPerCell;
            return (dx * dx + dy * dy) * cell * cell <= range * range;
        }

        public static int[] Ensure(int[] cells)
        {
            return cells != null && cells.Length == CellCount ? cells : new int[CellCount];
        }

        public static void Recompute(int[] cells, int team, IEnumerable<MatchUnit> units, IEnumerable<MatchUnit> buildings)
        {
            if (cells == null || cells.Length != CellCount) throw new ArgumentException("Visibility must cover first-land.", nameof(cells));
            Recompute(cells, Width, Height, team, units, buildings);
        }

        public static int At(int[] cells, int x, int y)
        {
            if (cells == null || x < 0 || y < 0 || x >= Width || y >= Height) return 0;
            return cells[y * Width + x];
        }

        // AI-117b: the same rules on a loaded map's grid (FirstMatchTerrain picks the size from settings.map).
        public static int[] Ensure(int[] cells, int width, int height)
        {
            return cells != null && cells.Length == width * height ? cells : new int[width * height];
        }

        public static void Recompute(int[] cells, int width, int height, int team, IEnumerable<MatchUnit> units, IEnumerable<MatchUnit> buildings, MatchState state = null)
        {
            if (cells == null || cells.Length != width * height) throw new ArgumentException("Visibility must cover the map.", nameof(cells));
            for (var i = 0; i < cells.Length; i++) if (cells[i] == 2) cells[i] = 1;
            RevealFrom(cells, width, height, team, units, state);
            RevealFrom(cells, width, height, team, buildings, state);
        }

        internal static void Recompute(int[] cells, int width, int height, int team, List<MatchUnit> units, List<MatchUnit> buildings, MatchState state = null)
        {
            if (cells == null || cells.Length != width * height) throw new ArgumentException("Visibility must cover the map.", nameof(cells));
            for (int i = 0; i < cells.Length; i++) if (cells[i] == 2) cells[i] = 1;
            foreach (var unit in units) RevealFrom(cells, width, height, team, unit, state);
            foreach (var building in buildings) RevealFrom(cells, width, height, team, building, state);
        }

        public static int At(int[] cells, int width, int height, int x, int y)
        {
            if (cells == null || cells.Length != width * height || x < 0 || y < 0 || x >= width || y >= height) return 0;
            return cells[y * width + x];
        }

        public static bool CanTarget(MatchUnit attacker, MatchUnit target, int[] visibility)
        {
            return attacker != null && target != null && attacker.team != target.team && target.hp > 0 &&
                (attacker.team != FirstMatchRaces.PlayerTeam || At(visibility, target.x, target.y) == 2);
        }

        // AI-027: Orc-side sight without stored fog. True while `target` is inside the vision radius of any live
        // entity of `team`. The attacker is tested first because it is the usual viewer.
        public static bool Sees(int team, MatchUnit target, MatchUnit viewer, IEnumerable<MatchUnit> units, IEnumerable<MatchUnit> buildings)
        {
            if (target == null) return false;
            if (InRadius(viewer, team, target)) return true;
            foreach (var e in units) if (InRadius(e, team, target)) return true;
            foreach (var e in buildings) if (InRadius(e, team, target)) return true;
            return false;
        }

        internal static bool Sees(int team, MatchUnit target, MatchUnit viewer, List<MatchUnit> units, List<MatchUnit> buildings)
        {
            if (target == null) return false;
            if (InRadius(viewer, team, target)) return true;
            foreach (var e in units) if (InRadius(e, team, target)) return true;
            foreach (var e in buildings) if (InRadius(e, team, target)) return true;
            return false;
        }

        static bool InRadius(MatchUnit e, int team, MatchUnit target)
        {
            if (e == null || e.team != team || e.hp <= 0) return false;
            var r = Radius(e); int dx = target.x - e.x, dy = target.y - e.y;
            return dx * dx + dy * dy <= r * r;
        }

        // AI-081: Archer 6 (Phaser 8 against Footman 7, scaled to Unity's Footman 5), Pikeman 5, Archery Range 4 like a Barracks.
        // AI-093: the sight column of FirstMatchRaces (Scout 9, Ranged and Halls 6, Barracks, Range and Farm 4, others 5).
        static int Radius(MatchUnit e) => FirstMatchRaces.Of(e.kind).Sight;

        static void RevealFrom(int[] cells, int width, int height, int team, IEnumerable<MatchUnit> entities, MatchState state)
        {
            foreach (var entity in entities) RevealFrom(cells, width, height, team, entity, state);
        }

        static void RevealFrom(int[] cells, int width, int height, int team, MatchUnit entity, MatchState state)
        {
            if (entity == null || entity.team != team || entity.hp <= 0) return;
            int radius = Radius(entity) + CampaignKeepsakes.Sight(state, entity);
            int top = Math.Max(0, entity.y - radius), bottom = Math.Min(height - 1, entity.y + radius);
            var rows = radius < SightRows.Length ? SightRows[radius] : SightRow(radius);
            for (int y = top; y <= bottom; y++)
            {
                int half = rows[Math.Abs(y - entity.y)];
                int left = Math.Max(0, entity.x - half), right = Math.Min(width - 1, entity.x + half);
                if (right >= left) cells.AsSpan(y * width + left, right - left + 1).Fill(2);
            }
        }
    }
}

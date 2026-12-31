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

        public static void Recompute(int[] cells, int width, int height, int team, IEnumerable<MatchUnit> units, IEnumerable<MatchUnit> buildings)
        {
            if (cells == null || cells.Length != width * height) throw new ArgumentException("Visibility must cover the map.", nameof(cells));
            for (var i = 0; i < cells.Length; i++) if (cells[i] == 2) cells[i] = 1;
            RevealFrom(cells, width, height, team, units);
            RevealFrom(cells, width, height, team, buildings);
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

        static bool InRadius(MatchUnit e, int team, MatchUnit target)
        {
            if (e == null || e.team != team || e.hp <= 0) return false;
            var r = Radius(e); int dx = target.x - e.x, dy = target.y - e.y;
            return dx * dx + dy * dy <= r * r;
        }

        // AI-081: Archer 6 (Phaser 8 against Footman 7, scaled to Unity's Footman 5), Pikeman 5, Archery Range 4 like a Barracks.
        // AI-093: the sight column of FirstMatchRaces (Scout 9, Ranged and Halls 6, Barracks, Range and Farm 4, others 5).
        static int Radius(MatchUnit e) => FirstMatchRaces.Of(e.kind).Sight;

        static void RevealFrom(int[] cells, int width, int height, int team, IEnumerable<MatchUnit> entities)
        {
            foreach (var entity in entities)
            {
                if (entity == null || entity.team != team || entity.hp <= 0) continue;
                var radius = Radius(entity);
                // The integer disk is a contiguous span on each row. Walk outwards from the
                // centre and shrink the half-width as needed, visiting each covered cell once.
                int radiusSquared = radius * radius, halfWidth = radius;
                void RevealRow(int y)
                {
                    if (y < 0 || y >= height) return;
                    int row = y * width;
                    int start = Math.Max(0, entity.x - halfWidth);
                    int end = Math.Min(width - 1, entity.x + halfWidth);
                    for (int x = start; x <= end; x++) cells[row + x] = 2;
                }

                RevealRow(entity.y);
                for (int dy = 1; dy <= radius; dy++)
                {
                    while (halfWidth * halfWidth + dy * dy > radiusSquared) halfWidth--;
                    RevealRow(entity.y - dy);
                    RevealRow(entity.y + dy);
                }
            }
        }
    }
}

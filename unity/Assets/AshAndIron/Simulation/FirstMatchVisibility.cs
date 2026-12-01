using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    public static class FirstMatchVisibility
    {
        public const int Width = 36;
        public const int Height = 26;
        public const int CellCount = Width * Height;

        public static int[] Ensure(int[] cells)
        {
            return cells != null && cells.Length == CellCount ? cells : new int[CellCount];
        }

        public static void Recompute(int[] cells, int team, IEnumerable<MatchUnit> units, IEnumerable<MatchUnit> buildings)
        {
            if (cells == null || cells.Length != CellCount) throw new ArgumentException("Visibility must cover first-land.", nameof(cells));
            for (var i = 0; i < cells.Length; i++) if (cells[i] == 2) cells[i] = 1;
            RevealFrom(cells, team, units);
            RevealFrom(cells, team, buildings);
        }

        public static int At(int[] cells, int x, int y)
        {
            if (cells == null || x < 0 || y < 0 || x >= Width || y >= Height) return 0;
            return cells[y * Width + x];
        }

        public static bool CanTarget(MatchUnit attacker, MatchUnit target, int[] visibility)
        {
            return attacker != null && target != null && attacker.team != target.team && target.hp > 0 &&
                (attacker.team != 0 || At(visibility, target.x, target.y) == 2);
        }

        static void RevealFrom(int[] cells, int team, IEnumerable<MatchUnit> entities)
        {
            foreach (var entity in entities)
            {
                if (entity == null || entity.team != team || entity.hp <= 0) continue;
                var radius = entity.kind.Contains("Hall") ? 6 : entity.kind.Contains("Barracks") || entity.kind == "Farm" ? 4 : 5;
                for (var y = Math.Max(0, entity.y - radius); y <= Math.Min(Height - 1, entity.y + radius); y++)
                for (var x = Math.Max(0, entity.x - radius); x <= Math.Min(Width - 1, entity.x + radius); x++)
                {
                    var dx = x - entity.x;
                    var dy = y - entity.y;
                    if (dx * dx + dy * dy <= radius * radius) cells[y * Width + x] = 2;
                }
            }
        }
    }
}

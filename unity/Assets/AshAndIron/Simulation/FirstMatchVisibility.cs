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
        static int Radius(MatchUnit e) => e.kind == FirstMatchScout.Kind ? FirstMatchScout.Sight : e.kind == FirstMatchTroops.Archer ? FirstMatchTroops.ArcherSight :
            e.kind.Contains("Hall") ? 6 : e.kind.Contains("Barracks") || e.kind == "Farm" || e.kind == FirstMatchTroops.Range ? FirstMatchTroops.RangeSight : 5;

        static void RevealFrom(int[] cells, int team, IEnumerable<MatchUnit> entities)
        {
            foreach (var entity in entities)
            {
                if (entity == null || entity.team != team || entity.hp <= 0) continue;
                var radius = Radius(entity);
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

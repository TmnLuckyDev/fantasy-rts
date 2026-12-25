using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-400g: which wall piece a cell draws from its neighbours, and the cracks of a damaged one. Presentation only: the cells, blocking and rules are the
    // simulation's; nothing here is written back or saved.
    public static class FirstMatchWallPieces
    {
        public const int North = 1, East = 2, South = 4, West = 8;
        // The baked north-south curtain (atlas clips "ns_*") for a cell walled on both sides in y and on neither in x.
        public static bool Curtain(int mask) => mask == (North | South);
        // The post piece loses the arm on a side with no neighbour. A lone wall keeps both, so it still reads as a wall.
        public static bool CutWest(int mask) => mask != 0 && !Curtain(mask) && (mask & West) == 0;
        public static bool CutEast(int mask) => mask != 0 && !Curtain(mask) && (mask & East) == 0;

        // Cracks and darkening by health: 0 whole, then below 85, 60 and 35 percent.
        public static int DamageLevel(float hp) => hp < .35f ? 3 : hp < .6f ? 2 : hp < .85f ? 1 : 0;
        public static Color DamageTint(int level) => level == 3 ? new Color(.68f, .6f, .56f) : level == 2 ? new Color(.82f, .76f, .72f) : level == 1 ? new Color(.92f, .89f, .87f) : Color.white;

        // The drawn walls: own ones, and the other seat's where the player sees them (a hidden wall must not show through a join).
        static readonly HashSet<(int team, int x, int y)> cells = new HashSet<(int, int, int)>();
        public static void Rebuild(MatchState state)
        {
            cells.Clear();
            foreach (var b in state.buildings)
                if (b.hp > 0 && FirstMatchRaces.IsWall(b.kind) && (b.team == FirstMatchRaces.PlayerTeam || FirstMatchTerrain.Fog(state, b.x, b.y) == 2)) cells.Add((b.team, b.x, b.y));
        }
        static bool Has(int team, int x, int y, WallCell[] line) => cells.Contains((team, x, y)) || (line != null && System.Array.Exists(line, c => c.Valid && c.X == x && c.Y == y));
        public static int Mask(int team, int x, int y, WallCell[] line = null) =>
            (Has(team, x, y + 1, line) ? North : 0) | (Has(team, x + 1, y, line) ? East : 0) | (Has(team, x, y - 1, line) ? South : 0) | (Has(team, x - 1, y, line) ? West : 0);

        // One crack picture per level, shared by every wall: 30 x 48 sprite pixels standing just below the cell centre, dark fissures with a pale lower edge.
        const int W = 30, H = 48;
        static readonly Sprite[] cracks = new Sprite[3];
        public static Sprite Cracks(int level, float ppu)
        {
            if (level <= 0) return null;
            if (cracks[level - 1] != null) return cracks[level - 1];
            var px = new Color32[W * H];
            var dark = new Color32(14, 9, 8, 255); var rim = new Color32(232, 214, 180, 200);
            void Dot(int x, int y, int r, Color32 c) { for (var j = -r; j <= r; j++) for (var i = -r; i <= r; i++) if (x + i >= 0 && x + i < W && y + j >= 0 && y + j < H && i * i + j * j <= r * r) px[(y + j) * W + x + i] = c; }
            void Line(int[] p, int r, int dx, int dy, Color32 c)
            {
                for (var k = 0; k + 3 < p.Length; k += 2)
                {
                    var n = Mathf.Max(Mathf.Abs(p[k + 2] - p[k]), Mathf.Abs(p[k + 3] - p[k + 1]));
                    for (var s = 0; s <= n; s++) Dot(p[k] + (p[k + 2] - p[k]) * s / n + dx, p[k + 1] + (p[k + 3] - p[k + 1]) * s / n + dy, r, c);
                }
            }
            var all = new[] { new[] { 6, 44, 14, 35, 10, 27, 18, 17, 15, 9 }, new[] { 25, 34, 17, 27, 22, 18, 14, 10, 17, 2 }, new[] { 3, 24, 10, 20, 7, 11, 12, 3 } };
            foreach (var path in Take(all, level)) Line(path, 1, 1, -1, rim);
            foreach (var path in Take(all, level)) Line(path, 1, 0, 0, dark);
            if (level >= 2) { Dot(18, 18, 3, dark); Dot(14, 34, 2, dark); }
            if (level >= 3) { Dot(10, 20, 5, dark); Dot(21, 30, 4, dark); Dot(16, 10, 4, dark); }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "ai400g-cracks" + level, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply(false, true);
            var sprite = Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(.5f, 3f / H), ppu, 0, SpriteMeshType.FullRect);
            sprite.name = "cracks-" + level;
            return cracks[level - 1] = sprite;
        }
        static IEnumerable<int[]> Take(int[][] all, int n) { for (var i = 0; i < n; i++) yield return all[i]; }
    }
}

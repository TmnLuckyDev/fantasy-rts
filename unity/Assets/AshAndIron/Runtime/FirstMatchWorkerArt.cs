using UnityEngine;
using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    public static class FirstMatchWorkerArt
    {
        public static Sprite Tool(int resource) => (ResourceKind)resource switch
        {
            ResourceKind.Wood => Sprites.Axe,
            ResourceKind.Stone => Sprites.Pick,
            _ => null
        };

        public static Sprite Load(int resource) => FirstMatchFxArt.On && resource >= 0 && resource <= 2 // AI-400f: painted loads
            ? FirstMatchFxArt.Still((ResourceKind)resource == ResourceKind.Gold ? FxId.carry_gold : (ResourceKind)resource == ResourceKind.Wood ? FxId.carry_wood : FxId.carry_stone)
            : (ResourceKind)resource switch
        {
            ResourceKind.Gold => Sprites.Gold,
            ResourceKind.Wood => Sprites.Logs,
            ResourceKind.Stone => Sprites.Stone,
            _ => null
        };

        static class Sprites
        {
            // Drawn upright. Tool pivots sit in the lower handle where the worker grips it.
            public static readonly Sprite Axe = Paint("worker-wood-axe", new Vector2(6f / 13f, 3.5f / 17f), new[]
            {
                ".........##..",
                ".......##SS#.",
                "....###sSSS#.",
                "....#hsSssS#.",
                "....#hdsdsS#.",
                "....#h#ddS#..",
                "....#hb###...",
                "....#hb#.....",
                "....#hb#.....",
                "....#hb#.....",
                "....#hb#.....",
                "....#hb#.....",
                "....#hb#.....",
                "....#wb#.....",
                "....#wb#.....",
                "....#hb#.....",
                ".....##......"
            });

            public static readonly Sprite Pick = Paint("worker-stone-pick", new Vector2(8f / 15f, 3.5f / 17f), new[]
            {
                ".....#####.....",
                "...##SSSSs##...",
                "..#SSsssssss#..",
                ".#Ss###hd#dsd#.",
                ".#s#..#hb#.#dd#",
                "..#...#hb#..##.",
                "......#hb#.....",
                "......#hb#.....",
                "......#hb#.....",
                "......#hb#.....",
                "......#hb#.....",
                "......#hb#.....",
                "......#hb#.....",
                "......#wb#.....",
                "......#wb#.....",
                "......#hb#.....",
                ".......##......"
            });

            public static readonly Sprite Gold = Paint("worker-gold-sack", new Vector2(.5f, .5f), new[]
            {
                "...#GG##.....",
                "....#Ggb#....",
                ".....#T#.....",
                "....#TTb#....",
                "...#GGgGb#...",
                "..#GGGgggb#..",
                ".#GGgGgggqb#.",
                ".#GGggggqqb#.",
                ".#gGgggqqbb#.",
                "..#gqqqqbb#..",
                "...#bbbb##...",
                "....####....."
            });

            public static readonly Sprite Logs = Paint("worker-log-bundle", new Vector2(.5f, .5f), new[]
            {
                ".........####..",
                "......###hwwb#.",
                "....##hTwbbwbb#",
                "...#GGgTbwwbb#.",
                "..#Ghgq#Tbb##..",
                ".#GGgq#hTwwbb#.",
                ".#Ghg#GG#Tbb#..",
                ".#qg#Ghgq#b#...",
                "..##gGgqb##....",
                "..#qggqb#......",
                "...#####......."
            });

            public static readonly Sprite Stone = Paint("worker-stone-load", new Vector2(.5f, .5f), new[]
            {
                ".....###.....",
                "...##LLr#....",
                "..#LLLrrR##..",
                "..#LrrRR#Lr#.",
                ".##rRRR#LrrR#",
                "#LL##R#LrrRR#",
                "#LrrR##rRRRR#",
                "#rrRR#RRR###.",
                ".#RRR####....",
                "..###........"
            });
        }

        static Sprite Paint(string name, Vector2 pivot, string[] rows)
        {
            int width = rows[0].Length;
            int height = rows.Length;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                    pixels[(height - 1 - y) * width + x] = Color(rows[y][x]);

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = name,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            var sprite = Sprite.Create(texture, new Rect(0, 0, width, height), pivot, 32f, 0, SpriteMeshType.FullRect);
            sprite.name = name;
            return sprite;
        }

        static Color32 Color(char pixel) => pixel switch
        {
            '#' => new Color32(32, 25, 30, 255),
            // Steel and dark edges.
            'S' => new Color32(231, 245, 234, 255),
            's' => new Color32(150, 182, 191, 255),
            'd' => new Color32(78, 99, 114, 255),
            // Handles, bark and end grain.
            'h' => new Color32(190, 133, 74, 255),
            'w' => new Color32(137, 85, 49, 255),
            'b' => new Color32(86, 54, 41, 255),
            // Sack cloth and rope binding.
            'G' => new Color32(247, 200, 101, 255),
            'g' => new Color32(200, 142, 67, 255),
            'q' => new Color32(142, 91, 48, 255),
            'T' => new Color32(247, 228, 172, 255),
            // Stone facets.
            'L' => new Color32(198, 205, 200, 255),
            'r' => new Color32(145, 153, 167, 255),
            'R' => new Color32(87, 91, 109, 255),
            _ => default
        };
    }
}

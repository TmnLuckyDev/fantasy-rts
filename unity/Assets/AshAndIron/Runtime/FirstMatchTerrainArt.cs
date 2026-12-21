using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // One static canvas per battlefield. The paint follows cell types while the map and fog retain their own grids.
    internal static class FirstMatchTerrainArt
    {
        const int SamplesPerCell = 6;
        public static readonly Color32 Horizon = new Color32(12, 24, 24, 255);

        static readonly Color32 Grass = new Color32(127, 141, 91, 255);
        static readonly Color32 Road = new Color32(182, 152, 108, 255);
        static readonly Color32 Forest = new Color32(84, 107, 68, 255);
        static readonly Color32 Water = new Color32(50, 81, 92, 255);
        static readonly Color32 Cliff = new Color32(75, 79, 84, 255);
        static readonly Color32 Bridge = new Color32(131, 98, 65, 255);
        static readonly Color32 Dirt = new Color32(145, 112, 78, 255);

        public static Texture2D Paint(int cols, int rows, FirstMatchMapData map, bool atlas = false)
        {
            var cells = new MapTile[cols * rows];
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                cells[y * cols + x] = map == null ? FirstLand(x, y) : map.TileAt(x, y);

            int samples = Mathf.Clamp(1024 / Mathf.Max(cols, rows), 2, SamplesPerCell);
            int width = cols * samples, height = rows * samples;
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            {
                float wy = (y + .5f) / samples;
                for (int x = 0; x < width; x++)
                {
                    float wx = (x + .5f) / samples;
                    pixels[y * width + x] = atlas ? PaintAtlas(cells, cols, rows, wx, wy, x, y, map == null) : PaintSample(cells, cols, rows, wx, wy, x, y, map == null);
                }
            }

            var texture = new Texture2D(width, height, TextureFormat.RGBA32, true)
            {
                name = (map == null ? "First Land" : map.Name) + " painted ground",
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // AI-315: warm painted ground for ?art=atlas. Cell classes are blurred bilinearly after a noise warp, so edges are soft and never follow the tile grid; grass is four tones
        // chosen by low-frequency blotches. Target grass luminance (Rec.709 weights on sRGB bytes) about .27, with separation from units through hue and saturation.
        static readonly Color32 AGrassDeep = new Color32(35, 67, 32, 255), AGrassMid = new Color32(48, 80, 24, 255), AGrassWarm = new Color32(63, 80, 24, 255), AGrassDry = new Color32(76, 82, 35, 255);
        static readonly Color32 AForestFloor = new Color32(30, 50, 26, 255), ARoad = new Color32(158, 122, 78, 255), ADirt = new Color32(116, 92, 58, 255), ARock = new Color32(100, 92, 84, 255);
        static readonly Color32 ABridge = new Color32(124, 88, 52, 255), AWaterDeep = new Color32(38, 84, 106, 255), AShallow = new Color32(98, 152, 142, 255), ASand = new Color32(150, 132, 86, 255);

        static Color32 PaintAtlas(MapTile[] cells, int cols, int rows, float wx, float wy, int px, int py, bool firstLand)
        {
            float n1 = Noise(wx * .11f + 4.1f, wy * .12f + 7.7f), n2 = Noise(wx * .31f + 31.3f, wy * .33f + 11.9f), n3 = Noise(wx * .9f + 50f, wy * .9f + 3f);
            float gx = wx + (n2 - .5f) * .7f - .5f, gy = wy + (n3 - .5f) * .7f - .5f;
            int x0 = Mathf.FloorToInt(gx), y0 = Mathf.FloorToInt(gy);
            float fx = gx - x0, fy = gy - y0;
            float water = 0, road = 0, forest = 0, rock = 0, bridge = 0, dirt = 0;
            for (int j = 0; j < 2; j++)
            for (int i = 0; i < 2; i++)
            {
                float w = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy);
                switch (cells[Mathf.Clamp(y0 + j, 0, rows - 1) * cols + Mathf.Clamp(x0 + i, 0, cols - 1)])
                {
                    case MapTile.Water: water += w; break;
                    case MapTile.Road: road += w; break;
                    case MapTile.Forest: forest += w; break;
                    case MapTile.Rock: rock += w; break;
                    case MapTile.Bridge: bridge += w; break;
                    case MapTile.Mine:
                    case MapTile.Quarry: dirt += w; break;
                }
            }

            float t = Mathf.Clamp01(n1 * 1.5f - .25f) * .72f + n2 * .28f; // 0..1 across the four grass tones
            Color c = t < .33f ? Color.Lerp(AGrassDeep, AGrassMid, t / .33f) : t < .66f ? Color.Lerp(AGrassMid, AGrassWarm, (t - .33f) / .33f) : Color.Lerp(AGrassWarm, AGrassDry, Mathf.Clamp01((t - .66f) / .34f));
            c = Color.Lerp(c, ADirt, Mathf.Clamp01((n1 - .72f) * 2.2f) * .4f); // bare earth patches
            c = Color.Lerp(c, AForestFloor, Ease(Mathf.Clamp01(forest * 1.1f)) * .88f); // forest floor under tree clusters
            if (firstLand)
            {
                float track = Mathf.Abs(wy - (12.9f + Mathf.Sin(wx * .19f) * .85f));
                road = Mathf.Max(road, Mathf.Clamp01(1 - track / (.5f + n3 * .3f)));
            }
            float rd = Ease(Mathf.Clamp01((road + (n3 - .5f) * .35f - .3f) / .35f));
            Color path = Color.Lerp(ARoad, ADirt, Mathf.Clamp01(n2 * 1.3f - .3f));
            c = Color.Lerp(c, path, rd);
            c = Color.Lerp(c, ADirt, Ease(Mathf.Clamp01((dirt - .25f) / .4f)));
            c = Color.Lerp(c, ARock, Ease(Mathf.Clamp01((rock - .3f) / .35f)));
            float rockTone = rock > .5f ? 12 * Mathf.Sin((wy + wx * .24f) * 6 + n3) : 0;
            float br = Ease(Mathf.Clamp01((bridge - .35f) / .25f));
            c = Color.Lerp(c, ABridge, br);
            float wm = Ease(Mathf.Clamp01((water + (n3 - .5f) * .2f - .38f) / .24f)) * (1 - br);
            float shore = Mathf.Clamp01(Ease(Mathf.Clamp01((water - .12f) / .3f)) - wm) * (1 - br);
            c = Color.Lerp(c, ASand, shore * .75f);
            Color wc = Color.Lerp(AShallow, AWaterDeep, Ease(Mathf.Clamp01((water - .55f) / .45f)));
            c = Color.Lerp(c, wc, wm);

            float tone = (n3 - .5f) * 8 + Stipple(px, py) * .6f + rockTone * (1 - wm) + (br > .5f ? (py % 3 == 0 ? -16 : 5) : 0);
            if (wm > .5f) tone += Mathf.Max(0, Mathf.Sin(wy * 14 + wx * 1.8f + n3 * 2)) * (3 + 6 * n3);
            float edge = Mathf.Min(Mathf.Min(wx, cols - wx), Mathf.Min(wy, rows - wy));
            Color32 land = new Color32(Channel((byte)Mathf.Clamp(c.r * 255 * 1.05f, 0, 255), tone), Channel((byte)Mathf.Clamp(c.g * 255, 0, 255), tone), Channel((byte)Mathf.Clamp(c.b * 255 * .92f, 0, 255), tone), 255); // warm light bias
            return Color32.Lerp(Horizon, land, Ease(Mathf.Clamp01(edge * 1.35f)));
        }

        static MapTile FirstLand(int x, int y)
        {
            if (((x >= 1 && x <= 3) || (x >= 32 && x <= 34)) && y == 17) return MapTile.Forest;
            if ((x == 2 || x == 33) && y == 9) return MapTile.Mine;
            if ((x == 9 || x == 26) && y == 18) return MapTile.Quarry;
            return FirstMatchPath.IsPassable(x, y) ? MapTile.Grass : MapTile.Rock;
        }

        static Color32 PaintSample(MapTile[] cells, int cols, int rows, float wx, float wy, int px, int py, bool firstLand)
        {
            float wash = Noise(wx * .24f + 2.7f, wy * .26f + 9.2f);
            float brush = Noise(wx * 1.28f + wy * .43f, wy * 2.1f + 17.4f);
            float broad = (wash - .5f) * 28;
            float grain = (brush - .5f) * 19;
            int x = (int)wx, y = (int)wy;
            MapTile tile = cells[y * cols + x];
            float fx = wx - x, fy = wy - y;
            int acrossX = Mathf.Clamp(x + (fx < .5f ? -1 : 1), 0, cols - 1);
            int acrossY = Mathf.Clamp(y + (fy < .5f ? -1 : 1), 0, rows - 1);
            MapTile side = cells[y * cols + acrossX];
            MapTile above = cells[acrossY * cols + x];
            MapTile diagonal = cells[acrossY * cols + acrossX];
            float mixX = EdgeWeight(Mathf.Min(fx, 1 - fx), brush);
            float mixY = EdgeWeight(Mathf.Min(fy, 1 - fy), 1 - brush);
            Color32 pigment = Color32.Lerp(
                Color32.Lerp(Pigment(tile), Pigment(side), mixX),
                Color32.Lerp(Pigment(above), Pigment(diagonal), mixX), mixY);

            float tone = broad + grain + Stipple(px, py);
            switch (tile)
            {
                case MapTile.Grass:
                    // Low pockets of bare earth break up the meadow without repeating a texture.
                    pigment = Color32.Lerp(pigment, Dirt, Mathf.Clamp01((wash - .60f) * 1.75f));
                    if (firstLand)
                    {
                        // Paint a continuous worn track through the pass on ordinary grass.
                        float track = Mathf.Abs(wy - (12.9f + Mathf.Sin(wx * .19f) * .85f));
                        float wear = Ease(Mathf.Clamp01(1 - track / (.46f + brush * .25f)));
                        pigment = Color32.Lerp(pigment, Road, wear);
                    }
                    break;
                case MapTile.Water:
                    float bank = Mathf.Max(IsBank(side) ? mixX : 0, IsBank(above) ? mixY : 0);
                    var shallows = new Color32(100, 145, 137, 255);
                    pigment = Color32.Lerp(pigment, shallows, bank * 1.15f);
                    tone = broad + Mathf.Max(0, Mathf.Sin(wy * 14 + wx * 1.8f + brush * 2)) * (4 + 8 * brush);
                    break;
                case MapTile.Bridge:
                    tone += py % 3 == 0 ? -19 : 6;
                    break;
                case MapTile.Rock:
                    tone += 12 * Mathf.Sin((wy + wx * .24f) * 6 + brush);
                    break;
            }

            pigment = new Color32(Channel(pigment.r, tone), Channel(pigment.g, tone), Channel(pigment.b, tone), 255);
            float edge = Mathf.Min(Mathf.Min(wx, cols - wx), Mathf.Min(wy, rows - wy));
            return Color32.Lerp(Horizon, pigment, Ease(Mathf.Clamp01(edge * 1.35f)));
        }

        static Color32 Pigment(MapTile tile)
        {
            switch (tile)
            {
                case MapTile.Road: return Road;
                case MapTile.Forest: return Forest;
                case MapTile.Water: return Water;
                case MapTile.Rock: return Cliff;
                case MapTile.Bridge: return Bridge;
                case MapTile.Mine:
                case MapTile.Quarry: return Dirt;
                default: return Grass;
            }
        }

        static bool IsBank(MapTile tile) => tile != MapTile.Water && tile != MapTile.Bridge;

        static float EdgeWeight(float distance, float brush) =>
            .5f * Ease(Mathf.Clamp01(1 - distance / (.24f + brush * .20f)));

        static float Ease(float t) => t * t * (3 - 2 * t);

        static float Noise(float x, float y) => Mathf.PerlinNoise(x, y);

        static float Stipple(int x, int y) => (((x * 109 + y * 79 + x * y * 13) & 7) - 3.5f) * .85f;

        static byte Channel(byte value, float tone) => (byte)Mathf.Clamp(Mathf.RoundToInt(value + tone), 0, 255);
    }

    internal static class FirstMatchFogArt
    {
        // The middle texel preserves each cell's state. The outer texels take the
        // darker state across the boundary so bilinear filtering feathers inward.
        public const int SamplesPerCell = 3;

        public static void Paint(Color32[] pixels, int[] visibility, int width, int height)
        {
            int stride = width * SamplesPerCell;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int centre = State(visibility, width, height, x, y);
                for (int sy = 0; sy < SamplesPerCell; sy++)
                for (int sx = 0; sx < SamplesPerCell; sx++)
                {
                    int state = centre;
                    if (centre != 0)
                    {
                        int nx = x + sx - 1, ny = y + sy - 1;
                        state = Mathf.Min(state, State(visibility, width, height, nx, y));
                        state = Mathf.Min(state, State(visibility, width, height, x, ny));
                        state = Mathf.Min(state, State(visibility, width, height, nx, ny));
                    }
                    var colour = FirstMatchTerrainArt.Horizon;
                    colour.a = state == 2 ? (byte)0 : state == 1 ? (byte)136 : (byte)255;
                    pixels[(y * SamplesPerCell + sy) * stride + x * SamplesPerCell + sx] = colour;
                }
            }
        }

        static int State(int[] visibility, int width, int height, int x, int y) =>
            FirstMatchVisibility.At(visibility, width, height, x, y);
    }
}

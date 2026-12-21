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

        public static Texture2D Paint(int cols, int rows, FirstMatchMapData map, float value = 1f)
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
                    var px = PaintSample(cells, cols, rows, wx, wy, x, y, map == null);
                    if (value < 1f) px = new Color32((byte)(px.r * value), (byte)(px.g * value), (byte)(px.b * value), 255); // AI-312d: atlas mode only
                    pixels[y * width + x] = px;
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

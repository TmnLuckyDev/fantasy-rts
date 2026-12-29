using System.Collections.Generic;
using System.Runtime.CompilerServices;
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
            var job = new Job(cols, rows, map, atlas);
            job.Step(long.MaxValue);
            return job.Texture();
        }

        public static Color32[] Pixels(int cols, int rows, FirstMatchMapData map, bool atlas, out int width, out int height)
        {
            var job = new Job(cols, rows, map, atlas);
            job.Step(long.MaxValue);
            width = job.Width; height = job.Height;
            return job.Pixels;
        }

        // AI-468: one ground being painted. It can stop between two rows, so a map can be painted over several frames behind the menu.
        internal sealed class Job
        {
            public readonly int Width, Height;
            public Color32[] Pixels; // null once the texture is made and they are let go
            public const int Tile = 32; // AI-478: the side of the block that is repainted when a cell is learnt
            readonly string name;
            readonly MapTile[] cells; // what is painted
            MapTile[] truth; // AI-478: what is painted once a cell is known; null = the canvas is the whole truth
            int[] learnt, dirtyTiles; bool[] tileDirty; int dirtyCount;
            readonly byte[] kind; // per cell, painted art only: see Cells
            readonly int cols, rows, samples;
            readonly bool atlas, firstLand;
            int row;

            public bool Done => row >= Height;

            public Job(int cols, int rows, FirstMatchMapData map, bool atlas)
                : this(cols, rows, Read(cols, rows, map), map == null ? "First Land" : map.Name, map == null, atlas) { }

            static MapTile[] Read(int cols, int rows, FirstMatchMapData map)
            {
                var read = new MapTile[cols * rows];
                for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                    read[y * cols + x] = map == null ? FirstLand(x, y) : map.TileAt(x, y);
                return read;
            }

            internal Job(int cols, int rows, MapTile[] tiles, string mapName, bool firstLand, bool atlas)
            {
                this.cols = cols; this.rows = rows; this.atlas = atlas; this.firstLand = firstLand;
                name = mapName + " painted ground";
                cells = (MapTile[])tiles.Clone();
                // AI-468: the painted ground lies still under the fog, so a sample that blends its neighbours would show a hidden deposit from the explored
                // side. A mine, a quarry or a forest is painted as grass here; its earth or floor is a piece of FirstMatchGroundDetail, seen with its own cell.
                if (atlas)
                    for (int i = 0; i < cells.Length; i++)
                        if (cells[i] == MapTile.Mine || cells[i] == MapTile.Quarry || cells[i] == MapTile.Forest) cells[i] = MapTile.Grass;

                // AI-456: the painted ground is sampled finer, so its edges are lines and not fades; the classic ground is as it was.
                samples = atlas ? Mathf.Clamp(1280 / Mathf.Max(cols, rows), 6, 10) : Mathf.Clamp(1024 / Mathf.Max(cols, rows), 2, SamplesPerCell);
                Width = cols * samples; Height = rows * samples;
                Pixels = new Color32[Width * Height];
                if (atlas) kind = Cells(cells, cols, rows);
            }

            // Paints rows until the stopwatch passes `until`; at least one row.
            public void Step(long until)
            {
                while (row < Height)
                {
                    int y = row++;
                    float wy = (y + .5f) / samples;
                    int at = y * Width;
                    if (atlas) PaintRow(Pixels, at, 0, Width, samples, cells, kind, cols, rows, wy, y, firstLand);
                    else
                        for (int x = 0; x < Width; x++)
                            Pixels[at + x] = PaintSample(cells, cols, rows, (x + .5f) / samples, wy, x, y, firstLand);
                    if (System.Diagnostics.Stopwatch.GetTimestamp() >= until) break;
                }
            }

            // AI-478: the ground lies still under the fog and a sample blends its neighbours, so nothing is painted that the seat does not know: an
            // unexplored cell is grass, and Reveal repaints the blocks round a cell that turns out to be something else. Call before the first Step.
            public void HideAll()
            {
                if (truth != null || row > 0) return;
                truth = (MapTile[])cells.Clone();
                for (int i = 0; i < cells.Length; i++) cells[i] = MapTile.Grass;
                if (atlas) for (int i = 0; i < kind.Length; i++) kind[i] = Open;
                learnt = new int[cells.Length];
                tileDirty = new bool[((Width + Tile - 1) / Tile) * ((Height + Tile - 1) / Tile)];
                dirtyTiles = new int[tileDirty.Length];
            }

            // visibility null = everything is known. A cell of `sites` is known too. Returns how many blocks PaintDirty now has to paint.
            public int Reveal(int[] visibility, ICollection<Vector2Int> sites)
            {
                dirtyCount = 0;
                if (truth == null) return 0;
                int changed = 0, across = (Width + Tile - 1) / Tile;
                for (int y = 0; y < rows; y++)
                for (int x = 0; x < cols; x++)
                {
                    int i = y * cols + x;
                    var want = truth[i];
                    if (want != MapTile.Grass && visibility != null && visibility[i] == 0 && (sites == null || !sites.Contains(new Vector2Int(x, y)))) want = MapTile.Grass;
                    if (cells[i] == want) continue;
                    cells[i] = want; learnt[changed++] = i;
                }
                for (int n = 0; n < changed; n++)
                {
                    int cx = learnt[n] % cols, cy = learnt[n] / cols;
                    if (atlas)
                        for (int y = Mathf.Max(0, cy - 1); y <= Mathf.Min(rows - 1, cy + 1); y++)
                        for (int x = Mathf.Max(0, cx - 1); x <= Mathf.Min(cols - 1, cx + 1); x++)
                            kind[y * cols + x] = KindOf(cells, cols, rows, x, y);
                    // a sample reaches less than a cell, so the cell and its eight neighbours are all it can change
                    int x0 = Mathf.Max(0, (cx - 1) * samples) / Tile, x1 = Mathf.Min(Width - 1, (cx + 2) * samples - 1) / Tile;
                    int y0 = Mathf.Max(0, (cy - 1) * samples) / Tile, y1 = Mathf.Min(Height - 1, (cy + 2) * samples - 1) / Tile;
                    for (int ty = y0; ty <= y1; ty++)
                    for (int tx = x0; tx <= x1; tx++)
                    {
                        int t = ty * across + tx;
                        if (!tileDirty[t]) { tileDirty[t] = true; dirtyTiles[dirtyCount++] = t; }
                    }
                }
                return dirtyCount;
            }

            // Paints the n-th block of the last Reveal into `block` (Tile x Tile); (x0, y0) is where it lies on the canvas.
            public void PaintDirty(int n, Color32[] block, out int x0, out int y0)
            {
                int across = (Width + Tile - 1) / Tile, t = dirtyTiles[n];
                tileDirty[t] = false;
                x0 = Mathf.Min(t % across * Tile, Width - Tile); y0 = Mathf.Min(t / across * Tile, Height - Tile);
                for (int y = 0; y < Tile; y++)
                {
                    int py = y0 + y;
                    float wy = (py + .5f) / samples;
                    if (atlas) PaintRow(block, y * Tile, x0, x0 + Tile, samples, cells, kind, cols, rows, wy, py, firstLand);
                    else
                        for (int x = 0; x < Tile; x++)
                            block[y * Tile + x] = PaintSample(cells, cols, rows, (x0 + x + .5f) / samples, wy, x0 + x, py, firstLand);
                }
            }

            public Texture2D Texture(bool readable = false)
            {
                var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, true)
                {
                    name = name,
                    filterMode = FilterMode.Trilinear,
                    wrapMode = TextureWrapMode.Clamp,
                };
                texture.SetPixels32(Pixels);
                texture.Apply(true, !readable);
                return texture;
            }
        }

        // AI-315/AI-396: the painted ground of the default art. Cell classes are blended bilinearly after a noise warp, so edges are soft and never follow the tile grid.
        // AI-396 keeps it calm so units and team colours stand out: two close grass tones in wide washes, sparse brush dabs, a muted road. What can be walked on
        // (grass, road, bridge) stays light; forest floor, water and cliffs are darker or of another hue.
        internal sealed class Palette
        {
            public Color32 GrassA, GrassB, GrassDry, ForestFloor, Road, Verge, Dirt, Rock, RockFoot, Bridge, WaterDeep, Shallow, Sand;
            public float Dab; // strength of the brush dabs, in byte values
        }

        internal static Palette Look = new Palette
        {
            GrassA = new Color32(58, 74, 42, 255), GrassB = new Color32(68, 82, 46, 255), GrassDry = new Color32(80, 84, 52, 255), ForestFloor = new Color32(32, 48, 32, 255),
            Road = new Color32(138, 114, 82, 255), Verge = new Color32(92, 82, 52, 255), Dirt = new Color32(104, 88, 62, 255), Rock = new Color32(86, 83, 82, 255),
            RockFoot = new Color32(46, 44, 46, 255), Bridge = new Color32(124, 90, 56, 255), WaterDeep = new Color32(34, 74, 100, 255), Shallow = new Color32(76, 126, 128, 255),
            Sand = new Color32(132, 118, 80, 255), Dab = 9,
        };

        // AI-468: what every sample of a cell has in common. A sample is warped by less than a cell and reads a 2 x 2 block, so it can only reach the cell's
        // eight neighbours: with grass all around (Open) no other cell type can touch it, and with a different type beside it (Border) its edge is ragged.
        const byte Border = 1, Open = 2;

        static byte[] Cells(MapTile[] cells, int cols, int rows)
        {
            var kind = new byte[cols * rows];
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                kind[y * cols + x] = KindOf(cells, cols, rows, x, y);
            return kind;
        }

        static byte KindOf(MapTile[] cells, int cols, int rows, int x, int y)
        {
            var here = cells[y * cols + x];
            for (int j = Mathf.Max(0, y - 1); j <= Mathf.Min(rows - 1, y + 1); j++)
            for (int i = Mathf.Max(0, x - 1); i <= Mathf.Min(cols - 1, x + 1); i++)
                if (cells[j * cols + i] != here) return Border;
            return here == MapTile.Grass ? Open : (byte)0;
        }

        // A colour as three floats, mixed exactly as Color.Lerp mixes it (every weight here lies in 0..1; a weight of 0 changes nothing).
        readonly struct Paint3
        {
            public readonly float r, g, b;
            public Paint3(Color32 c) { r = c.r / 255f; g = c.g / 255f; b = c.b / 255f; }
            public Paint3(int red, int green, int blue) { r = red / 255f; g = green / 255f; b = blue / 255f; }
            public Paint3(float r, float g, float b) { this.r = r; this.g = g; this.b = b; }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static Paint3 Mix(Paint3 a, Paint3 to, float t) => t > 0 ? new Paint3(a.r + (to.r - a.r) * t, a.g + (to.g - a.g) * t, a.b + (to.b - a.b) * t) : a;

        // Paints the samples first..end of row py into pixels, from index `at`.
        static void PaintRow(Color32[] pixels, int at, int first, int end, int samples, MapTile[] cells, byte[] kind, int cols, int rows, float wy, int py, bool firstLand)
        {
            var look = Look;
            Paint3 grassA = new Paint3(look.GrassA), grassB = new Paint3(look.GrassB), grassDry = new Paint3(look.GrassDry),
                roadPaint = new Paint3(look.Road), verge3 = new Paint3(look.Verge), dirtPaint = new Paint3(look.Dirt), rockPaint = new Paint3(look.Rock),
                rockFoot = new Paint3(look.RockFoot), bridgePaint = new Paint3(look.Bridge), deep = new Paint3(look.WaterDeep), shallow = new Paint3(look.Shallow), sand = new Paint3(look.Sand);
            Paint3 freshPaint = new Paint3(72, 94, 46), wornPaint = new Paint3(78, 76, 46), pathEdge = new Paint3(78, 60, 40),
                trodden = new Paint3(160, 136, 96), outline = new Paint3(20, 19, 22), cragLight = new Paint3(108, 102, 96), cragDark = new Paint3(48, 46, 50),
                wetBank = new Paint3(70, 60, 40), surf = new Paint3(160, 196, 190);
            int cellRow = (int)wy * cols;
            float dabStrength = look.Dab, toEdgeY = Mathf.Min(wy, rows - wy);
            for (int px = first; px < end; px++)
            {
                float wx = (px + .5f) / samples;
                int here = kind[cellRow + (int)wx];
                float n1 = Noise(wx * .09f + 4.1f, wy * .1f + 7.7f), n2 = Noise(wx * .31f + 31.3f, wy * .33f + 11.9f), n3 = Noise(wx * .9f + 50f, wy * .9f + 3f);
                // AI-456: a slow waver plus a fine ragged one, so borders wander like a brush line. The fine one is only worked out near a border.
                float jag = 0, jag2 = 0;
                if ((here & Border) != 0)
                {
                    jag = Noise(wx * 3.1f + 9f, wy * 3.3f + 21f) - .5f; jag2 = Noise(wx * 2.9f + 63f, wy * 2.8f + 44f) - .5f;
                }
                float water = 0, road = 0, bridge = 0, rock = 0;
                if ((here & Open) == 0)
                {
                    float gx = wx + (n2 - .5f) * .55f + jag * .24f - .5f, gy = wy + (n3 - .5f) * .55f + jag2 * .24f - .5f;
                    int x0 = Mathf.FloorToInt(gx), y0 = Mathf.FloorToInt(gy);
                    float fx = gx - x0, fy = gy - y0;
                    for (int j = 0; j < 2; j++)
                    for (int i = 0; i < 2; i++)
                    {
                        float w = (i == 0 ? 1 - fx : fx) * (j == 0 ? 1 - fy : fy);
                        switch (cells[Mathf.Clamp(y0 + j, 0, rows - 1) * cols + Mathf.Clamp(x0 + i, 0, cols - 1)])
                        {
                            case MapTile.Water: water += w; break;
                            case MapTile.Road: road += w; break;
                            case MapTile.Bridge: bridge += w; break;
                        }
                    }
                    // Rock follows its cells more tightly than the soft borders: a ridge has to look impassable exactly where it is.
                    float rx = wx + jag * .16f - .5f, ry = wy + jag2 * .16f - .5f;
                    int rx0 = Mathf.FloorToInt(rx), ry0 = Mathf.FloorToInt(ry);
                    float rfx = rx - rx0, rfy = ry - ry0;
                    for (int j = 0; j < 2; j++)
                    for (int i = 0; i < 2; i++)
                        if (cells[Mathf.Clamp(ry0 + j, 0, rows - 1) * cols + Mathf.Clamp(rx0 + i, 0, cols - 1)] == MapTile.Rock) rock += (i == 0 ? 1 - rfx : rfx) * (j == 0 ? 1 - rfy : rfy);
                }

                Paint3 c = Mix(grassA, grassB, Ease(Mathf.Clamp01((n2 - .35f) / .3f)));
                c = Mix(c, grassDry, Ease(Mathf.Clamp01((n1 - .55f) / .3f)));
                // Flat patches with a clear rim, as laid on with a broad brush: a fresh green and an olive one.
                float patch = Noise(wx * .62f + n3 * .4f + 77f, wy * .7f + n2 * .4f + 13f);
                float fresh = Ease(Mathf.Clamp01((patch - .6f) / .05f)), worn = Ease(Mathf.Clamp01((.36f - patch) / .05f));
                c = Mix(c, freshPaint, fresh * .55f);
                c = Mix(c, wornPaint, worn * .55f);
                float dab = Dab(wx, wy) * dabStrength * (1 - Mathf.Clamp01(water * 4));
                if (firstLand)
                {
                    float track = Mathf.Abs(wy - (12.9f + Mathf.Sin(wx * .19f) * .85f));
                    road = Mathf.Max(road, Mathf.Clamp01(1 - track / (.5f + n3 * .3f)));
                }
                float paved = road + (n3 - .5f) * .22f + jag * .2f;
                if (paved > .19f)
                {
                    float verge = Ease(Mathf.Clamp01((paved - .2f) / .2f)), rd = Ease(Mathf.Clamp01((paved - .42f) / .1f));
                    c = Mix(c, verge3, verge * .75f);
                    if (rd > 0) c = Mix(c, Mix(roadPaint, dirtPaint, Mathf.Clamp01(n2 * 1.2f - .4f)), rd);
                    c = Mix(c, pathEdge, Rim(paved, .45f, .07f) * .7f); // the worn earth edge of a path
                    c = Mix(c, trodden, Ease(Mathf.Clamp01((patch - .58f) / .06f)) * Ease(Mathf.Clamp01((paved - .58f) / .2f)) * .45f);
                }
                // Cliffs: a near black outline, a dark foot and a broken plateau, so the unwalkable ground is one body with an edge.
                float stone = rock + jag2 * .1f;
                if (stone > .3f)
                {
                    c = Mix(c, rockFoot, Ease(Mathf.Clamp01((stone - .34f) / .1f)));
                    c = Mix(c, outline, Rim(stone, .42f, .1f));
                    float top = Ease(Mathf.Clamp01((stone - .62f) / .1f));
                    c = Mix(c, rockPaint, top);
                    if (top > 0)
                    {
                        float crag = Noise(wx * 1.7f + 5f, wy * 2.1f + 33f);
                        c = Mix(c, cragLight, top * Ease(Mathf.Clamp01((crag - .58f) / .05f)) * .8f);
                        c = Mix(c, cragDark, top * Rim(crag, .46f, .05f) * .8f);
                    }
                }
                float br = bridge > .42f ? Ease(Mathf.Clamp01((bridge - .42f) / .14f)) : 0;
                c = Mix(c, bridgePaint, br);
                float shoreline = water + (n3 - .5f) * .16f + jag * .14f, wm = 0;
                if (shoreline > .15f)
                {
                    wm = Ease(Mathf.Clamp01((shoreline - .47f) / .07f)) * (1 - br);
                    float shore = Mathf.Clamp01(Ease(Mathf.Clamp01((shoreline - .16f) / .14f)) - wm) * (1 - br);
                    c = Mix(c, sand, shore * .9f);
                    c = Mix(c, wetBank, Rim(shoreline, .45f, .07f) * (1 - br)); // wet bank
                    if (wm > 0) c = Mix(c, Mix(shallow, deep, Ease(Mathf.Clamp01((water - .62f) / .34f))), wm);
                    c = Mix(c, surf, Rim(shoreline, .57f, .06f) * (1 - br) * .65f); // surf line
                }

                float tone = Stipple(px, py) * .3f + dab * (1 - wm) + (br > .5f ? (Mathf.Repeat(wx * 3f, 1f) < .14f ? -22 : Mathf.Repeat(wx * 3f, 1f) < .3f ? 8 : 0) : 0);
                if (wm > .5f) tone += Mathf.Max(0, Mathf.Sin(wy * 9 + wx * 1.4f + n3 * 3) - .55f) * 16 * n2;
                float edge = Mathf.Min(Mathf.Min(wx, cols - wx), toEdgeY);
                Color32 land = new Color32(Channel((byte)Mathf.Clamp(c.r * 255, 0, 255), tone), Channel((byte)Mathf.Clamp(c.g * 255, 0, 255), tone), Channel((byte)Mathf.Clamp(c.b * 255, 0, 255), tone), 255);
                pixels[at + px - first] = edge * 1.35f >= 1 ? land : Color32.Lerp(Horizon, land, Ease(Mathf.Clamp01(edge * 1.35f)));
            }
        }

        // Where the painted border of a cell edge lies: a point on the cell grid moved back by the waver above, so detail can follow the paint.
        internal static Vector2 Wavered(float x, float z)
        {
            float wx = x + .5f, wy = z + .5f; // the canvas starts half a cell before the first cell's centre
            float n2 = Noise(wx * .31f + 31.3f, wy * .33f + 11.9f), n3 = Noise(wx * .9f + 50f, wy * .9f + 3f);
            return new Vector2(x - (n2 - .5f) * .55f, z - (n3 - .5f) * .55f);
        }

        // 1 where the field passes `at`, falling to 0 half a `width` away: the line along a border.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static float Rim(float value, float at, float width) => Mathf.Clamp01(1.5f - Mathf.Abs(value - at) * 2 / width);

        // Short brush strokes: at most one per patch of .7 x .5 cells, a soft ellipse a little lighter or darker than the ground, leaning a little. -1..1.
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static float Dab(float wx, float wy)
        {
            float gx = wx / .7f, gy = wy / .5f;
            int cx = Mathf.FloorToInt(gx), cy = Mathf.FloorToInt(gy);
            int h = Hash(cx, cy);
            if ((h & 3) == 0) return 0;
            float dx = gx - cx - .5f - ((h >> 4 & 15) - 7.5f) / 60f, dy = gy - cy - .5f - ((h >> 8 & 15) - 7.5f) / 60f;
            dx -= dy * .5f;
            float d = dx * dx / .14f + dy * dy / .09f;
            return d >= 1 ? 0 : ((h & 4) == 0 ? -1f : .8f) * (1 - d);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static int Hash(int x, int y)
        {
            unchecked { var h = x * 73856093 ^ y * 19349663; h ^= h >> 13; h *= 1274126177; h ^= h >> 16; return h & 0x7fffffff; }
        }

        static MapTile FirstLand(int x, int y)
        {
            if ((x == 2 || x == 33) && y == 17) return MapTile.Forest; // as the rule that hides units (FirstMatchTerrain.IsForest)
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

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static float Ease(float t) => t * t * (3 - 2 * t);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static float Noise(float x, float y) => Mathf.PerlinNoise(x, y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static float Stipple(int x, int y) => (((x * 109 + y * 79 + x * y * 13) & 7) - 3.5f) * .85f;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static byte Channel(byte value, float tone) => (byte)Mathf.Clamp(Mathf.RoundToInt(value + tone), 0, 255);
    }

    // AI-396: the fog of the default art. A soft, rounded and slightly ragged edge instead of square steps, and unexplored land as dark painted mist.
    // Shade only ever spreads from a less known cell into a better known one. Two fields are joined: the distance to each unknown square (every texel that
    // a bilinear sample inside such a square can read is fully covered) and a wide blur of the unknown cells, which runs a staircase of cells into one line.
    // The mist depends on the position alone. So nothing under the fog shows. ?art=classic keeps FirstMatchFogArt.
    public sealed class FirstMatchSoftFog
    {
        public const int SamplesPerCell = 4;
        public const byte SeenShade = 88; // alpha of explored land out of sight (AI-462: was 128, too dark on a phone)
        const int Levels = 8, Tones = 32, Unpainted = 255, Around = 2, Span = 2 * Around + 1, Block = Span * Span;
        const float MinReach = .45f, MaxReach = .9f, Guard = .5f / SamplesPerCell; // Guard: how far outside a cell a texel can still be read from inside it
        const float Sigma = .8f, BlurFrom = .12f, BlurFull = .5f, Ragged = .16f;

        public readonly int Width, Height;
        public readonly Color32[] Pixels;
        readonly int cols, rows;
        readonly byte[] grain, cells; // grain per texel: the edge's waver (low 3 bits) and the mist tone (high 5 bits); cells: the painted state
        readonly bool[] dirty;
        static readonly float[] keep = Keep(), blur = Blur();
        // AI-478: the unexplored look. Development builds can ask for the other one with ?fog=vellum.
        public static string Style = FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("fog=vellum") ? "vellum" : "mist";
        static readonly Color32[] mistTones = Mist(new Color32(30, 40, 52, 255), new Color32(43, 55, 70, 255), new Color32(60, 74, 90, 255));
        static readonly Color32[] vellumTones = Mist(new Color32(34, 30, 27, 255), new Color32(50, 43, 36, 255), new Color32(70, 60, 47, 255));
        readonly Color32[] mist = Style == "vellum" ? vellumTones : mistTones;

        public FirstMatchSoftFog(int cols, int rows)
        {
            this.cols = cols; this.rows = rows;
            Width = cols * SamplesPerCell; Height = rows * SamplesPerCell;
            Pixels = new Color32[Width * Height];
            grain = new byte[Width * Height];
            cells = new byte[cols * rows];
            dirty = new bool[cols * rows];
            for (int i = 0; i < cells.Length; i++) cells[i] = Unpainted;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                float wx = (x + .5f) / SamplesPerCell, wy = (y + .5f) / SamplesPerCell;
                float waver = Mathf.Clamp01(Mathf.PerlinNoise(wx * 1.1f + 13.7f, wy * 1.1f + 5.1f) * 1.8f - .4f);
                // AI-478: broad soft banks, and wisps bent by them so that they curl; from the position alone
                float bank = Mathf.PerlinNoise(wx * .19f + waver * .5f + 2.3f, wy * .28f + 8.9f);
                float wisp = Mathf.PerlinNoise(wx * .27f + bank * 1.5f + 21f, wy * .5f - bank * 1.2f + 4f);
                float tone = (bank - .5f) * .9f + (wisp - .5f) * .7f + .5f;
                grain[y * Width + x] = (byte)((int)(waver * (Levels - 1) + .5f) | (int)(Mathf.Clamp01(tone) * (Tones - 1) + .5f) << 3);
            }
        }

        // Repaints the texels near the cells that changed. visibility null = all unexplored. Returns false when nothing changed.
        public bool Paint(int[] visibility)
        {
            bool any = false;
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
            {
                byte state = (byte)FirstMatchVisibility.At(visibility, cols, rows, x, y);
                if (cells[y * cols + x] == state) continue;
                cells[y * cols + x] = state;
                any = true;
                for (int ny = Mathf.Max(0, y - Around); ny <= Mathf.Min(rows - 1, y + Around); ny++)
                for (int nx = Mathf.Max(0, x - Around); nx <= Mathf.Min(cols - 1, x + Around); nx++)
                    dirty[ny * cols + nx] = true;
            }
            if (!any) return false;
            for (int y = 0; y < rows; y++)
            for (int x = 0; x < cols; x++)
                if (dirty[y * cols + x]) { dirty[y * cols + x] = false; PaintCell(x, y); }
            return true;
        }

        void PaintCell(int x, int y)
        {
            int unexplored = 0, unseen = 0; // bit per cell of the 5 x 5 block; the map edge repeats
            for (int n = 0; n < Block; n++)
            {
                int state = cells[Mathf.Clamp(y + n / Span - Around, 0, rows - 1) * cols + Mathf.Clamp(x + n % Span - Around, 0, cols - 1)];
                if (state == 0) unexplored |= 1 << n;
                if (state < 2) unseen |= 1 << n;
            }
            var horizon = FirstMatchTerrainArt.Horizon;
            for (int sy = 0; sy < SamplesPerCell; sy++)
            for (int sx = 0; sx < SamplesPerCell; sx++)
            {
                int tx = x * SamplesPerCell + sx, ty = y * SamplesPerCell + sy, i = ty * Width + tx;
                if (unexplored == (1 << Block) - 1) { Pixels[i] = Hidden(tx, ty, i, 1); continue; }
                if (unseen == 0) { Pixels[i] = new Color32(horizon.r, horizon.g, horizon.b, 0); continue; }
                int level = grain[i] & 7, offset = (sy * SamplesPerCell + sx) * Block, near = level * SamplesPerCell * SamplesPerCell * Block + offset;
                float push = ((level / (Levels - 1f)) - .5f) * Ragged;
                float u = unexplored == 0 ? 0 : Cover(unexplored, near, offset, push);
                float dim = unseen == unexplored ? u : Cover(unseen, near, offset, push);
                var colour = u > 0 ? Hidden(tx, ty, i, u) : new Color32(horizon.r, horizon.g, horizon.b, 0);
                float shade = dim * SeenShade;
                colour.a = (byte)Mathf.RoundToInt(shade + (255 - shade) * u);
                Pixels[i] = colour;
            }
        }

        // The mist over a texel covered u: it depends on the position alone and thins into the backdrop at the map edge.
        Color32 Hidden(int tx, int ty, int i, float u)
        {
            float wx = (tx + .5f) / SamplesPerCell, wy = (ty + .5f) / SamplesPerCell;
            float edge = .4f + .6f * Mathf.Clamp01(Mathf.Min(Mathf.Min(wx, cols - wx), Mathf.Min(wy, rows - wy)) / 1.5f); // AI-478: not flat black along the map edge
            var colour = Color32.Lerp(FirstMatchTerrainArt.Horizon, mist[grain[i] >> 3], edge * (.45f + .55f * u)); // AI-478: a darker rim against the land
            colour.a = 255;
            return colour;
        }

        static float Cover(int mask, int near, int offset, float push)
        {
            float open = 1, spread = 0;
            for (int n = 0; n < Block; n++)
                if ((mask & 1 << n) != 0) { open *= keep[near + n]; spread += blur[offset + n]; }
            if (open <= 0) return 1;
            float t = Mathf.Clamp01((spread + push - BlurFrom) / (BlurFull - BlurFrom));
            return 1 - open * (1 - t * t * (3 - 2 * t));
        }

        // What one unknown neighbour leaves uncovered of a texel: 0 inside it (and within Guard), rising to 1 at the reach.
        static float[] Keep()
        {
            var table = new float[Levels * SamplesPerCell * SamplesPerCell * Block];
            for (int level = 0; level < Levels; level++)
            for (int sy = 0; sy < SamplesPerCell; sy++)
            for (int sx = 0; sx < SamplesPerCell; sx++)
            for (int n = 0; n < Block; n++)
            {
                float reach = MinReach + (MaxReach - MinReach) * level / (Levels - 1);
                float fx = (sx + .5f) / SamplesPerCell, fy = (sy + .5f) / SamplesPerCell;
                int dx = n % Span - Around, dy = n / Span - Around;
                float gx = Mathf.Max(0, Mathf.Max(dx - Guard - fx, fx - dx - 1 - Guard)), gy = Mathf.Max(0, Mathf.Max(dy - Guard - fy, fy - dy - 1 - Guard));
                float k = Mathf.Clamp01(1 - Mathf.Sqrt(gx * gx + gy * gy) / reach);
                table[((level * SamplesPerCell + sy) * SamplesPerCell + sx) * Block + n] = 1 - k * k;
            }
            return table;
        }

        // Gaussian weights of the 5 x 5 block around a texel, summing to 1.
        static float[] Blur()
        {
            var table = new float[SamplesPerCell * SamplesPerCell * Block];
            for (int sy = 0; sy < SamplesPerCell; sy++)
            for (int sx = 0; sx < SamplesPerCell; sx++)
            {
                int from = (sy * SamplesPerCell + sx) * Block;
                float sum = 0;
                for (int n = 0; n < Block; n++)
                {
                    float x = n % Span - Around + .5f - (sx + .5f) / SamplesPerCell, y = n / Span - Around + .5f - (sy + .5f) / SamplesPerCell;
                    float w = (float)System.Math.Exp(-(x * x + y * y) / (2 * Sigma * Sigma));
                    table[from + n] = w; sum += w;
                }
                for (int n = 0; n < Block; n++) table[from + n] /= sum;
            }
            return table;
        }

        static Color32[] Mist(Color32 deep, Color32 middle, Color32 light)
        {
            var tones = new Color32[Tones];
            for (int i = 0; i < Tones; i++)
            {
                float t = i / (Tones - 1f);
                tones[i] = t < .5f ? Color32.Lerp(deep, middle, t * 2) : Color32.Lerp(middle, light, t * 2 - 1);
            }
            return tones;
        }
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
                    colour.a = state == 2 ? (byte)0 : state == 1 ? (byte)96 : (byte)255;
                    pixels[(y * SamplesPerCell + sy) * stride + x * SamplesPerCell + sx] = colour;
                }
            }
        }

        static int State(int[] visibility, int width, int height, int x, int y) =>
            FirstMatchVisibility.At(visibility, width, height, x, y);
    }
}

using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-456: the crisp detail of the painted ground and the shape of the rock ridges. Presentation only: it reads the map's cell
    // types and nothing else, so it cannot change what is passable and it shows nothing about the match. Everything is decided by the
    // cell and the map's id, so both seats and every reload see the same picture. Flat detail lies on the ground under the fog.
    // Both pictures are made by code (no files, no download). ?art=classic never builds any of it.
    public static class FirstMatchGroundDetail
    {
        public const int Tile = 64, Columns = 8, AtlasSize = Tile * Columns, Chunk = 16;
        public const int Tuft = 0, Clump = 8, Pebbles = 12, Flowers = 16, Soil = 20, Ruts = 24, Litter = 28, Fern = 32, Rubble = 36, Reeds = 40, Foam = 44, Glint = 48, Fringe = 52, Floor = 56, Earth = 60, Tiles = 64;
        public const float RockLift = .002f;

        // AI-468: a piece is drawn only while its own cell (cx, cy) and the cell it depends on (ox, oy: the same one for most) are explored.
        public struct Decal { public int cx, cy, ox, oy, tile, turn; public float x, z, size, tint, alpha; public bool mirror; }
        // Variant 0 small, 1 medium, 2 large rock. A filler joins two rock cells and throws no shadow of its own.
        // AI-468: (ox, oy) is the second cell of a filler; open marks the sides (1 north, 2 south, 4 east, 8 west) with no rock that shape the stone.
        public struct Stone { public int cx, cy, ox, oy, open, variant; public float x, z, width, height, tint; public bool mirror, filler; }

        public static int Seed(string mapId)
        {
            unchecked
            {
                var h = 2166136261u;
                foreach (var c in mapId ?? "") { h ^= c; h *= 16777619u; }
                return (int)(h & 0x7fffffff);
            }
        }

        // ---- ridges ----

        public static List<Stone> Ridge(Func<int, int, MapTile> tile, int cols, int rows, int seed)
        {
            var stones = new List<Stone>();
            bool Rock(int x, int y) => x < 0 || y < 0 || x >= cols || y >= rows || tile(x, y) == MapTile.Rock;
            for (var y = 0; y < rows; y++)
            for (var x = 0; x < cols; x++)
            {
                if (tile(x, y) != MapTile.Rock) continue;
                bool n = Rock(x, y + 1), s = Rock(x, y - 1), e = Rock(x + 1, y), w = Rock(x - 1, y);
                var h = FirstMatchEnvArt.Hash(x, y, seed);
                var open = (n ? 0 : 1) | (s ? 0 : 2) | (e ? 0 : 4) | (w ? 0 : 8);
                var stone = Body(x, y, seed, n, s, e, w);
                stone.open = open;
                stones.Add(stone);
                // Fillers sit on the joint to the next rock cell, so a row reads as one body and not as single stones.
                if (e && x + 1 < cols && (h >> 21 & 3) != 0) stones.Add(Filler(x, y, x + 1, y, x + .5f, y - .12f + (h >> 23 & 7) * .03f, h >> 3, seed, false));
                if (n && y + 1 < rows && (h >> 26 & 1) != 0) { var north = North(x, y, seed, !e || !w); north.open = open & 12; stones.Add(north); }
            }
            return stones;
        }

        static Stone Body(int x, int y, int seed, bool n, bool s, bool e, bool w)
        {
            var h = FirstMatchEnvArt.Hash(x, y, seed);
            var inner = n && s && e && w;
            // Large bodies inside the mass, smaller ones on its rim; a rim with open land behind it stays low, so it hides little of that land.
            var pick = h % 10;
            // A stone with open land beside it stays within a cell and a quarter wide, so the ridge ends where the walking ends.
            var rim = !e || !w;
            var stone = new Stone
            {
                cx = x, cy = y, ox = x, oy = y, mirror = (h & 16) != 0,
                variant = inner ? (pick < 7 ? 2 : 1) : (pick < 5 ? 2 : 1),
                x = x + ((h >> 8 & 15) - 7.5f) * .022f + (e && !w ? .07f : w && !e ? -.07f : 0),
                z = y + ((h >> 12 & 15) - 7.5f) * .018f + (n && !s ? .08f : s && !n ? -.06f : 0),
                tint = Tone(x, y, seed, h >> 16),
            };
            stone.width = (!rim ? .94f + (h >> 5 & 7) * .032f : stone.variant == 2 ? .7f + (h >> 5 & 7) * .012f : .82f + (h >> 5 & 7) * .016f);
            // Peaks come in runs along the ridge, not cell by cell.
            var peak = Mathf.PerlinNoise(x * .31f + (seed & 255), y * .31f + 17.3f);
            stone.height = stone.width * (!n ? .82f + (h >> 18 & 7) * .02f : (rim ? .95f : .86f) + Mathf.Clamp01((peak - .35f) * 2.4f) * (rim ? .3f : .55f));
            return stone;
        }

        static Stone North(int x, int y, int seed, bool rim)
        {
            var h = FirstMatchEnvArt.Hash(x, y, seed);
            return Filler(x, y, x, y + 1, x - .2f + (h >> 27 & 7) * .06f, y + .5f, h >> 7, seed, rim);
        }

        static Stone Filler(int cx, int cy, int ox, int oy, float x, float z, int h, int seed, bool rim)
        {
            var width = .72f + (h & 7) * (rim ? .012f : .035f);
            return new Stone { cx = cx, cy = cy, ox = ox, oy = oy, x = x, z = z, variant = !rim && (h & 8) != 0 ? 1 : 0, width = width, height = width * (.85f + (h >> 4 & 7) * .05f), mirror = (h & 128) != 0, tint = Tone(cx, cy, seed, h >> 9), filler = true };
        }

        // AI-468: the stone as far as the seat knows: an unexplored neighbour counts as rock, so the shape of a stone on explored land tells nothing
        // about the land behind it; it takes its rim shape when that land is seen.
        public static bool Explored(int[] visibility, int w, int h, int x, int y) => visibility == null || x < 0 || y < 0 || x >= w || y >= h || FirstMatchVisibility.At(visibility, w, h, x, y) != 0;

        public static Stone AsKnown(Stone stone, int seed, int[] visibility, int w, int h)
        {
            if (stone.open == 0) return stone;
            int x = stone.cx, y = stone.cy;
            bool Rock(int side, int nx, int ny) => (stone.open & side) == 0 || !Explored(visibility, w, h, nx, ny);
            var known = stone.filler ? North(x, y, seed, !Rock(4, x + 1, y) || !Rock(8, x - 1, y))
                : Body(x, y, seed, Rock(1, x, y + 1), Rock(2, x, y - 1), Rock(4, x + 1, y), Rock(8, x - 1, y));
            known.open = stone.open;
            return known;
        }

        static float Tone(int x, int y, int seed, int h) =>
            Mathf.Clamp(.84f + Mathf.PerlinNoise(x * .17f + 3.1f, y * .17f + (seed & 127)) * .2f + (h & 7) * .008f, .82f, 1f);

        // ---- flat detail ----

        public static List<Decal> Scatter(Func<int, int, MapTile> tile, int cols, int rows, int seed, bool firstLand)
        {
            var decals = new List<Decal>(cols * rows);
            MapTile At(int x, int y) => tile(Mathf.Clamp(x, 0, cols - 1), Mathf.Clamp(y, 0, rows - 1));
            int cx = 0, cy = 0, h = 0, roll = 0, ox = 0, oy = 0;
            int Next() { unchecked { h = h * 1103515245 + 12345; } return roll = h >> 8 & 0xffff; }
            float Value() => (Next() & 1023) / 1023f;
            void Add(int first, int count, float x, float z, float size, float tint = 1f, float alpha = 1f, int turn = 0)
            {
                Next();
                decals.Add(new Decal { cx = cx, cy = cy, ox = ox, oy = oy, tile = first + roll % count, x = x, z = z, size = size, tint = tint, alpha = alpha, turn = turn, mirror = (roll & 64) != 0 });
            }
            void Somewhere(int first, int count, float size, float tint = 1f, float alpha = 1f, float spread = .42f) =>
                Add(first, count, cx + (Value() * 2 - 1) * spread, cy + (Value() * 2 - 1) * spread, size * (.85f + Value() * .3f), tint, alpha);
            // AI-468: the floor of a wood and the trodden earth of a mine or quarry come first, so the rest lies on them.
            for (cy = 0; cy < rows; cy++)
            for (cx = 0; cx < cols; cx++)
            {
                var t = At(cx, cy);
                if (t != MapTile.Forest && t != MapTile.Mine && t != MapTile.Quarry) continue;
                h = FirstMatchEnvArt.Hash(cx, cy, seed ^ 0x51c7); ox = cx; oy = cy;
                if (t == MapTile.Forest) Somewhere(Floor, 4, 1.8f, 1f, .97f, .08f);
                else Somewhere(Earth, 4, 1.7f, 1f, .92f, .05f);
            }
            for (cy = 0; cy < rows; cy++)
            for (cx = 0; cx < cols; cx++)
            {
                var t = At(cx, cy);
                h = FirstMatchEnvArt.Hash(cx, cy, seed ^ 0x2b1d); ox = cx; oy = cy;
                var track = firstLand && Mathf.Abs(cy - (12.9f + Mathf.Sin(cx * .19f) * .85f)) < .8f;
                if (t == MapTile.Grass && track) t = MapTile.Road;
                var lush = Mathf.PerlinNoise(cx * .19f + (seed & 63), cy * .21f + 5.7f);
                switch (t)
                {
                    case MapTile.Grass:
                        var bare = Mathf.PerlinNoise(cx * .09f + 4.1f, cy * .1f + 7.7f) > .66f; // where the base paint turns dry
                        if (bare && Value() < .45f) Somewhere(Soil, 4, 1.25f, 1f, .8f, .3f);
                        if (lush > .56f) { Somewhere(Tuft, 8, .66f); if (Value() < .75f) Somewhere(Clump, 4, .9f, .96f, .9f); }
                        else
                        {
                            var v = Value();
                            if (v < .3f) Somewhere(Tuft, 8, .55f, bare ? 1.08f : 1f); else if (v < .55f) Somewhere(Clump, 4, .85f, 1f, .75f);
                        }
                        if (Value() < (bare ? .2f : .05f)) Somewhere(Pebbles, 4, .55f, 1f, .9f);
                        if (lush > .5f && Mathf.PerlinNoise(cx * .33f + 91f, cy * .33f + (seed & 31)) > .66f && Value() < .5f) Somewhere(Flowers, 4, .6f);
                        // The edges: grass grows ragged over the road, ferns stand along the forest, reeds along the water.
                        for (var side = 0; side < 4; side++)
                        {
                            int dx = side == 1 ? 1 : side == 3 ? -1 : 0, dy = side == 0 ? 1 : side == 2 ? -1 : 0;
                            var next = At(cx + dx, cy + dy);
                            // AI-468: each side rolls for itself and is tied to the cell beyond it, so what a neighbour is changes nothing else.
                            h = FirstMatchEnvArt.Hash(cx, cy, seed ^ (0x6a09 + side)); ox = cx + dx; oy = cy + dy;
                            if (next == MapTile.Road)
                            {
                                if (Value() < .15f) continue;
                                var out_ = .3f + Value() * .12f; // rooted a little inside the grass, along the wavering border of the paint
                                var at = FirstMatchTerrainArt.Wavered(cx + dx * .5f + (dy != 0 ? (Value() - .5f) * .35f : 0), cy + dy * .5f + (dx != 0 ? (Value() - .5f) * .35f : 0));
                                Add(Fringe, 4, Mathf.Clamp(at.x - dx * (.5f - out_), cx - .5f, cx + .5f), Mathf.Clamp(at.y - dy * (.5f - out_), cy - .5f, cy + .5f), .75f + Value() * .4f, 1f, 1f, side);
                            }
                            else if (next == MapTile.Forest && Value() < .55f) Add(Value() < .5f ? Fern : Tuft, 4, cx + dx * .36f + (dx == 0 ? Value() - .5f : 0) * .7f, cy + dy * .36f + (dy == 0 ? Value() - .5f : 0) * .7f, .68f, .9f);
                            else if (next == MapTile.Water && Value() < .6f) Add(Value() < .55f ? Reeds : Pebbles, 4, cx + dx * .34f + (dx == 0 ? Value() - .5f : 0) * .7f, cy + dy * .34f + (dy == 0 ? Value() - .5f : 0) * .7f, .7f);
                        }
                        break;
                    case MapTile.Road:
                        if (Value() < .34f) Somewhere(Ruts, 4, .95f, 1f, .6f, .25f);
                        if (Value() < .2f) Somewhere(Pebbles, 4, .45f, 1.1f, .85f);
                        break;
                    case MapTile.Forest:
                        Somewhere(Litter, 4, 1.05f, 1f, .9f);
                        if (Value() < .55f) Somewhere(Fern, 4, .75f, .82f);
                        if (Value() < .3f) Somewhere(Tuft, 8, .6f, .7f);
                        break;
                    case MapTile.Rock:
                        Somewhere(Rubble, 4, 1.15f, 1f, .9f, .15f);
                        break;
                    case MapTile.Water:
                        for (var side = 0; side < 4; side++)
                        {
                            int dx = side == 1 ? 1 : side == 3 ? -1 : 0, dy = side == 0 ? 1 : side == 2 ? -1 : 0;
                            var next = At(cx + dx, cy + dy);
                            if (next == MapTile.Water || next == MapTile.Bridge) continue;
                            h = FirstMatchEnvArt.Hash(cx, cy, seed ^ (0x3c6e + side)); ox = cx + dx; oy = cy + dy;
                            var surf = FirstMatchTerrainArt.Wavered(cx + dx * .5f, cy + dy * .5f);
                            Add(Foam, 4, Mathf.Clamp(surf.x - dx * .16f, cx - .5f, cx + .5f), Mathf.Clamp(surf.y - dy * .16f, cy - .5f, cy + .5f), 1.1f, 1f, .55f, side);
                        }
                        h = FirstMatchEnvArt.Hash(cx, cy, seed ^ 0x7b91); ox = cx; oy = cy;
                        if (Value() < .14f) Somewhere(Glint, 4, .8f, 1f, .55f);
                        break;
                }
            }
            // Nothing hangs over the map's edge, where there is no fog to cover it, and detail fades out with the ground there.
            for (var i = 0; i < decals.Count; i++)
            {
                var d = decals[i];
                var reach = d.size * .5f;
                d.x = Mathf.Clamp(d.x, reach - .5f, cols - .5f - reach);
                d.z = Mathf.Clamp(d.z, reach - .5f, rows - .5f - reach);
                d.alpha *= Mathf.Clamp01((Mathf.Min(Mathf.Min(d.x + .5f, cols - .5f - d.x), Mathf.Min(d.z + .5f, rows - .5f - d.z)) - reach) * 1.35f);
                decals[i] = d;
            }
            decals.RemoveAll(d => d.alpha < .02f);
            return decals;
        }

        // ---- the meshes ----

        // The painted part of each picture, 0..1 in its tile. A quad covers only that: blending empty pixels costs a phone fill rate.
        static Rect[] painted;

        // AI-468: the flat detail of one world. A chunk's mesh holds only the pieces whose cells have been explored, and is made again when that changes.
        public sealed class Layer
        {
            readonly Transform parent;
            readonly Material material;
            readonly float height;
            readonly int cols, rows, across;
            readonly List<Decal>[] chunks;
            readonly GameObject[] drawn;
            readonly bool[] explored, dirty;

            public Layer(Transform parent, List<Decal> decals, int cols, int rows, float height, Material material)
            {
                this.parent = parent; this.material = material; this.height = height; this.cols = cols; this.rows = rows;
                across = (cols + Chunk - 1) / Chunk;
                chunks = new List<Decal>[across * ((rows + Chunk - 1) / Chunk)];
                drawn = new GameObject[chunks.Length]; dirty = new bool[chunks.Length];
                explored = new bool[cols * rows];
                foreach (var d in decals) (chunks[d.cy / Chunk * across + d.cx / Chunk] ??= new List<Decal>()).Add(d);
            }

            // visibility null = everything is seen; a known cell (the own start mine and quarry) counts as explored.
            public void Show(int[] visibility, int w, int h, ICollection<Vector2Int> known)
            {
                var changed = false;
                for (var y = 0; y < rows; y++)
                for (var x = 0; x < cols; x++)
                {
                    var see = visibility == null || FirstMatchVisibility.At(visibility, w, h, x, y) != 0 || (known != null && known.Contains(new Vector2Int(x, y)));
                    if (explored[y * cols + x] == see) continue;
                    explored[y * cols + x] = see; changed = true;
                    // a piece lives in the chunk of its own cell, at most one cell from the other one
                    Mark(x, y); Mark(x - 1, y); Mark(x + 1, y); Mark(x, y - 1); Mark(x, y + 1);
                }
                if (!changed) return;
                for (var i = 0; i < chunks.Length; i++) if (dirty[i]) { dirty[i] = false; Draw(i); }
                void Mark(int x, int y) { if (x >= 0 && y >= 0 && x < cols && y < rows) dirty[y / Chunk * across + x / Chunk] = true; }
            }

            static readonly List<Decal> seen = new List<Decal>();

            void Draw(int chunk)
            {
                if (chunks[chunk] == null) return;
                seen.Clear();
                foreach (var d in chunks[chunk]) if (explored[d.cy * cols + d.cx] && explored[d.oy * cols + d.ox]) seen.Add(d);
                var go = drawn[chunk];
                if (go == null)
                {
                    if (seen.Count == 0) return;
                    go = drawn[chunk] = new GameObject("ground detail");
                    go.transform.SetParent(parent, false);
                    go.AddComponent<MeshFilter>();
                    var renderer = go.AddComponent<MeshRenderer>();
                    renderer.sharedMaterial = material;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                    renderer.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                    renderer.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                }
                var filter = go.GetComponent<MeshFilter>();
                if (filter.sharedMesh != null) { if (Application.isPlaying) UnityEngine.Object.Destroy(filter.sharedMesh); else UnityEngine.Object.DestroyImmediate(filter.sharedMesh); }
                filter.sharedMesh = seen.Count == 0 ? null : MeshOf(seen, height);
            }
        }

        static Mesh MeshOf(List<Decal> list, float height)
        {
            var points = new Vector3[list.Count * 4];
            var uv = new Vector2[points.Length];
            var colours = new Color32[points.Length];
            var indices = new int[list.Count * 6];
            for (var i = 0; i < list.Count; i++)
            {
                var d = list[i];
                var box = painted[d.tile];
                float u = d.tile % Columns / (float)Columns, v = d.tile / Columns / (float)Columns, step = 1f / Columns;
                float u0 = u + box.xMin * step, u1 = u + box.xMax * step, v0 = v + box.yMin * step, v1 = v + box.yMax * step;
                float left = (box.xMin - .5f) * d.size, right = (box.xMax - .5f) * d.size, low = (box.yMin - .5f) * d.size, high = (box.yMax - .5f) * d.size;
                if (d.mirror) { (u0, u1) = (u1, u0); (left, right) = (-right, -left); }
                var tint = (byte)Mathf.Clamp(Mathf.RoundToInt(d.tint * 255), 0, 255);
                var colour = new Color32(tint, tint, tint, (byte)Mathf.RoundToInt(d.alpha * 255));
                for (var k = 0; k < 4; k++)
                {
                    // corners: bottom left, top left, top right, bottom right; turn 0 has the top of the picture to the north, 1 east, 2 south, 3 west
                    float px = k < 2 ? left : right, pz = k == 0 || k == 3 ? low : high;
                    for (var r = 0; r < d.turn; r++) (px, pz) = (pz, -px);
                    points[i * 4 + k] = new Vector3(d.x + px, height + i % 8 * .00005f, d.z + pz);
                    uv[i * 4 + k] = new Vector2(k < 2 ? u0 : u1, k == 0 || k == 3 ? v0 : v1);
                    colours[i * 4 + k] = colour;
                }
                int at = i * 6, first = i * 4;
                indices[at] = first; indices[at + 1] = first + 1; indices[at + 2] = first + 2;
                indices[at + 3] = first; indices[at + 4] = first + 2; indices[at + 5] = first + 3;
            }
            var mesh = new Mesh { name = "ground detail" };
            if (points.Length > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.vertices = points; mesh.uv = uv; mesh.colors32 = colours; mesh.triangles = indices;
            mesh.UploadMeshData(true);
            return mesh;
        }

        // The meshes are made per world and are not freed with their objects.
        public static void Free(GameObject world)
        {
            foreach (var filter in world.GetComponentsInChildren<MeshFilter>())
                if (filter.sharedMesh != null && filter.sharedMesh.name == "ground detail")
                {
                    if (Application.isPlaying) UnityEngine.Object.Destroy(filter.sharedMesh); else UnityEngine.Object.DestroyImmediate(filter.sharedMesh);
                }
        }

        public static int Bytes(List<Decal> decals) => decals.Count * (4 * (12 + 8 + 4) + 6 * 2);

        // ---- the little pictures ----

        static Material material;

        // One material and atlas for every world of a session.
        public static Material Material
        {
            get
            {
                if (material != null) return material;
                var texture = new Texture2D(AtlasSize, AtlasSize, TextureFormat.RGBA32, true) { name = "ground detail atlas", filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
                texture.SetPixels32(Atlas());
                texture.Apply(true, true);
                return material = new Material(Shader.Find("Sprites/Default")) { name = "Ash & Iron ground detail", mainTexture = texture, renderQueue = 1991 };
            }
        }

        public static Color32[] Atlas()
        {
            var atlas = new Color32[AtlasSize * AtlasSize];
            painted = new Rect[Tiles];
            var brush = new Brush();
            var random = 0u;
            float R(float from = 0, float to = 1) { unchecked { random = random * 1664525u + 1013904223u; } return from + (to - from) * ((random >> 16) / 65535f); }
            for (var t = 0; t < Tiles; t++)
            {
                random = (uint)(t * 7919 + 17);
                var first = t >= Earth ? Earth : t >= Floor ? Floor : t >= Fringe ? Fringe : t >= Glint ? Glint : t >= Foam ? Foam : t >= Reeds ? Reeds : t >= Rubble ? Rubble : t >= Fern ? Fern : t >= Litter ? Litter
                    : t >= Ruts ? Ruts : t >= Soil ? Soil : t >= Flowers ? Flowers : t >= Pebbles ? Pebbles : t >= Clump ? Clump : Tuft;
                switch (first)
                {
                    case Tuft:
                        brush.Clear(Rgb(92, 112, 52));
                        brush.Blob(32, 14, 17, 6, Rgb(26, 36, 20), .5f);
                        for (var i = 0; i < 11; i++)
                        {
                            var front = i > 5;
                            var x = 32 + R(-12, 12);
                            brush.Line(x, 14 + R(-2, 3), x + (x - 32) * R(.3f, 1.1f) + R(-5, 5), (front ? R(26, 40) : R(34, 52)), front ? 4.2f : 3.6f, .7f,
                                front ? Rgb(84, 106, 46) : Rgb(46, 64, 32), front ? Rgb(142, 158, 76) : Rgb(96, 118, 54));
                        }
                        break;
                    case Clump:
                        brush.Clear(Rgb(78, 98, 46));
                        for (var i = 0; i < 16; i++)
                        {
                            float x = R(8, 56), y = R(8, 50), lean = R(-4, 4);
                            var light = R() > .5f;
                            brush.Line(x, y, x + lean, y + R(6, 11), 2.8f, .6f, light ? Rgb(76, 98, 44) : Rgb(34, 50, 28), light ? Rgb(122, 140, 66) : Rgb(52, 70, 34));
                            brush.Line(x + 3, y, x + 6 + lean, y + R(4, 8), 2.4f, .6f, Rgb(46, 64, 32), Rgb(92, 112, 52));
                        }
                        break;
                    case Pebbles:
                        brush.Clear(Rgb(112, 108, 96));
                        for (var i = 0; i < 2 + t % 3; i++)
                        {
                            float x = R(16, 48), y = R(18, 46), rx = R(4, 9), ry = rx * R(.55f, .75f);
                            brush.Blob(x + 2, y - 2.5f, rx + 1.5f, ry + 1, Rgb(28, 28, 22), .55f);
                            brush.Blob(x, y, rx, ry, Rgb(92, 88, 78), 1f);
                            brush.Blob(x - rx * .22f, y + ry * .25f, rx * .6f, ry * .55f, Rgb(138, 132, 112), 1f);
                        }
                        break;
                    case Flowers:
                        brush.Clear(Rgb(88, 108, 50));
                        for (var i = 0; i < 9; i++)
                        {
                            float x = R(14, 50), y = R(12, 34);
                            brush.Line(x, y, x + R(-5, 5), y + R(7, 13), 2.6f, .8f, Rgb(48, 68, 32), Rgb(108, 130, 58));
                        }
                        var petal = t % 4 == 0 ? Rgb(214, 206, 176) : t % 4 == 1 ? Rgb(156, 128, 190) : t % 4 == 2 ? Rgb(188, 98, 78) : Rgb(128, 160, 196);
                        for (var i = 0; i < 4; i++)
                        {
                            float x = R(15, 49), y = R(26, 48);
                            brush.Blob(x, y - 1.5f, 4.4f, 3.6f, Rgb(30, 40, 22), .55f);
                            brush.Blob(x, y, 3.4f, 2.9f, petal, 1f);
                            brush.Blob(x, y, 1.3f, 1.1f, Rgb(120, 96, 40), 1f);
                        }
                        break;
                    case Soil:
                        brush.Clear(Rgb(112, 92, 62));
                        for (var i = 0; i < 9; i++) brush.Blob(R(20, 44), R(22, 42), R(8, 15), R(6, 11), Rgb(112, 92, 62), .34f);
                        for (var i = 0; i < 22; i++)
                        {
                            float x = R(12, 52), y = R(14, 50);
                            var light = R() > .5f;
                            brush.Blob(x, y, R(1.1f, 2.4f), R(.9f, 1.7f), light ? Rgb(150, 126, 86) : Rgb(70, 56, 40), .85f);
                        }
                        break;
                    case Ruts:
                        brush.Clear(Rgb(120, 96, 66));
                        for (var i = 0; i < 4; i++)
                        {
                            float x = R(8, 30), y = R(12, 52), length = R(14, 28), bend = R(-4, 4);
                            brush.Line(x, y, x + length, y + bend, 3.2f, 1.2f, Rgb(96, 74, 50), Rgb(96, 74, 50));
                            brush.Line(x + 1, y + 3, x + length, y + bend + 3, 1.8f, .8f, Rgb(172, 146, 104), Rgb(172, 146, 104));
                        }
                        for (var i = 0; i < 5; i++)
                        {
                            float x = R(10, 54), y = R(10, 54), r = R(1.8f, 3.6f);
                            brush.Blob(x + 1, y - 1.5f, r, r * .7f, Rgb(70, 52, 34), .7f);
                            brush.Blob(x, y, r, r * .7f, Rgb(164, 144, 110), 1f);
                        }
                        break;
                    case Litter:
                        brush.Clear(Rgb(70, 66, 36));
                        for (var i = 0; i < 18; i++)
                        {
                            float x = R(8, 56), y = R(8, 56), dx = R(-4, 4), dy = R(-3, 3);
                            var leaf = R(0, 4) switch { < 1 => Rgb(96, 76, 40), < 2 => Rgb(62, 82, 38), < 3 => Rgb(22, 34, 22), _ => Rgb(84, 94, 46) };
                            brush.Line(x - dx, y - dy, x + dx, y + dy, 4.2f, 1f, leaf, leaf);
                        }
                        for (var i = 0; i < 3; i++)
                        {
                            float x = R(12, 40), y = R(12, 52);
                            brush.Line(x, y, x + R(10, 18), y + R(-7, 7), 1.6f, .9f, Rgb(92, 70, 46), Rgb(54, 42, 30));
                        }
                        break;
                    case Fern:
                        brush.Clear(Rgb(56, 88, 42));
                        brush.Blob(32, 24, 19, 9, Rgb(14, 24, 16), .55f);
                        for (var i = 0; i < 9; i++)
                        {
                            var angle = (i + R(-.3f, .3f)) * Mathf.PI * 2 / 9;
                            float ex = 32 + Mathf.Cos(angle) * R(16, 25), ey = 30 + Mathf.Sin(angle) * R(12, 19);
                            var tip = Mathf.Sin(angle) > 0 ? Rgb(104, 136, 62) : Rgb(78, 110, 50);
                            brush.Line(32, 30, ex, ey, 6.4f, .8f, Rgb(30, 52, 28), tip);
                            brush.Line(32, 30, ex, ey, 1.2f, .5f, Rgb(70, 100, 46), Rgb(136, 164, 82));
                        }
                        break;
                    case Rubble:
                        brush.Clear(Rgb(100, 96, 92));
                        for (var i = 0; i < 6; i++)
                        {
                            float x = R(14, 50), y = R(16, 48), rx = R(6, 13), ry = rx * R(.6f, .8f);
                            brush.Facet(x + 2, y - 3, rx + 1, ry + 1, Rgb(30, 28, 30), .85f);
                            brush.Facet(x, y, rx, ry, Rgb(86, 82, 80), 1f);
                            brush.Facet(x - 1.5f, y + 2, rx * .66f, ry * .55f, Rgb(124, 119, 110), 1f);
                        }
                        break;
                    case Reeds:
                        brush.Clear(Rgb(96, 116, 62));
                        brush.Blob(32, 14, 17, 6, Rgb(24, 40, 34), .5f);
                        for (var i = 0; i < 9; i++)
                        {
                            float x = R(20, 44), tipX = x + R(-9, 9), tipY = R(36, 56);
                            brush.Line(x, 13, tipX, tipY, 2.6f, .9f, Rgb(54, 76, 40), Rgb(148, 156, 88));
                            if (i % 3 == 0) brush.Line(tipX, tipY - 7, tipX, tipY + 1, 4.4f, 3.4f, Rgb(92, 62, 36), Rgb(128, 90, 50));
                        }
                        break;
                    case Foam:
                        // a broken line of surf along the top of the picture, which faces the land
                        brush.Clear(Rgb(184, 210, 204));
                        for (var x = 6f; x < 58; x += R(7, 12))
                        {
                            float y = R(36, 44), w = R(5, 10);
                            brush.Line(x, y, x + w * .5f, y + R(1, 4), 3.4f, 2f, Rgb(198, 220, 212), Rgb(198, 220, 212));
                            brush.Line(x + w * .5f, y + 2, x + w, y, 2.6f, 1.2f, Rgb(184, 210, 204), Rgb(184, 210, 204));
                            if (R() > .5f) brush.Line(x, y - R(7, 11), x + w * .7f, y - R(7, 11), 1.6f, .8f, Rgb(126, 170, 172), Rgb(126, 170, 172));
                        }
                        break;
                    case Glint:
                        brush.Clear(Rgb(132, 178, 190));
                        for (var i = 0; i < 4; i++)
                        {
                            float x = R(8, 36), y = R(14, 50), w = R(9, 20);
                            brush.Line(x, y, x + w * .5f, y + 2, .8f, 2.2f, Rgb(132, 178, 190), Rgb(166, 206, 212));
                            brush.Line(x + w * .5f, y + 2, x + w, y, 2.2f, .8f, Rgb(166, 206, 212), Rgb(132, 178, 190));
                        }
                        break;
                    case Floor:
                        // the shaded floor of a wood: full in the middle, ragged at the rim, so neighbouring cells run together
                        brush.Clear(Rgb(32, 48, 32));
                        brush.Blob(32, 32, 21, 21, Rgb(32, 48, 32), 1f);
                        for (var i = 0; i < 26; i++)
                        {
                            var angle = (i + R(-.4f, .4f)) * Mathf.PI * 2 / 26;
                            var out_ = R(17, 22);
                            brush.Blob(32 + Mathf.Cos(angle) * out_, 32 + Mathf.Sin(angle) * out_, R(5, 9), R(5, 8), R() > .7f ? Rgb(24, 36, 24) : Rgb(32, 48, 32), R(.75f, 1f));
                        }
                        break;
                    case Earth:
                        brush.Clear(Rgb(104, 88, 62));
                        brush.Blob(32, 32, 19, 18, Rgb(104, 88, 62), .95f);
                        for (var i = 0; i < 20; i++)
                        {
                            var angle = (i + R(-.4f, .4f)) * Mathf.PI * 2 / 20;
                            var out_ = R(15, 21);
                            brush.Blob(32 + Mathf.Cos(angle) * out_, 32 + Mathf.Sin(angle) * out_, R(5, 8), R(4, 7), Rgb(104, 88, 62), R(.5f, .9f));
                        }
                        for (var i = 0; i < 14; i++)
                        {
                            float x = R(14, 50), y = R(14, 50), r = R(1.4f, 3f);
                            brush.Blob(x, y, r, r * .7f, R() > .5f ? Rgb(78, 64, 46) : Rgb(130, 114, 84), .9f);
                        }
                        break;
                    default:
                        // grass hanging over an edge: rooted along the middle, pointing to the top of the picture
                        brush.Clear(Rgb(68, 86, 44));
                        for (var x = 5f; x < 60; x += R(3.5f, 6))
                        {
                            float y = R(24, 30), tall = R(9, 22);
                            brush.Line(x, y + 1.5f, x + R(-5, 5), y + tall - 2, 5.6f, .8f, Rgb(40, 50, 28), Rgb(52, 66, 32));
                            brush.Line(x, y + 3, x + R(-5, 5), y + tall, 4.4f, .7f, Rgb(64, 82, 42), R() > .5f ? Rgb(120, 136, 66) : Rgb(94, 112, 52));
                            brush.Blob(x, y - 1, R(4, 6), R(3, 6), Rgb(64, 80, 43), .9f);
                        }
                        break;
                }
                brush.CopyTo(atlas, t % Columns * Tile, t / Columns * Tile);
                painted[t] = brush.Painted();
            }
            return atlas;
        }

        static Color Rgb(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        // A tiny painter for one tile, y up. Colours are straight alpha; the empty pixels keep the tile's base colour, so smaller mips do not darken.
        sealed class Brush
        {
            readonly Color[] pixels = new Color[Tile * Tile];

            public void Clear(Color under) { under.a = 0; for (var i = 0; i < pixels.Length; i++) pixels[i] = under; }

            void Put(int x, int y, Color c, float cover)
            {
                if (cover <= 0 || x < 2 || y < 2 || x >= Tile - 2 || y >= Tile - 2) return; // a clear rim, so no tile bleeds into the next
                var old = pixels[y * Tile + x];
                var a = cover + old.a * (1 - cover);
                var mixed = Color.Lerp(old, c, a <= 0 ? 0 : cover / a);
                mixed.a = a;
                pixels[y * Tile + x] = mixed;
            }

            public void Line(float x0, float y0, float x1, float y1, float from, float to, Color start, Color end)
            {
                var reach = Mathf.Max(from, to) * .5f + 1;
                float dx = x1 - x0, dy = y1 - y0, long2 = Mathf.Max(.001f, dx * dx + dy * dy);
                for (var y = Mathf.FloorToInt(Mathf.Min(y0, y1) - reach); y <= Mathf.Max(y0, y1) + reach; y++)
                for (var x = Mathf.FloorToInt(Mathf.Min(x0, x1) - reach); x <= Mathf.Max(x0, x1) + reach; x++)
                {
                    var t = Mathf.Clamp01(((x + .5f - x0) * dx + (y + .5f - y0) * dy) / long2);
                    float ox = x + .5f - x0 - dx * t, oy = y + .5f - y0 - dy * t;
                    Put(x, y, Color.Lerp(start, end, t), Mathf.Clamp01(Mathf.Lerp(from, to, t) * .5f + .5f - Mathf.Sqrt(ox * ox + oy * oy)));
                }
            }

            public void Blob(float cx, float cy, float rx, float ry, Color c, float alpha)
            {
                for (var y = Mathf.FloorToInt(cy - ry - 1); y <= cy + ry + 1; y++)
                for (var x = Mathf.FloorToInt(cx - rx - 1); x <= cx + rx + 1; x++)
                {
                    float ux = (x + .5f - cx) / rx, uy = (y + .5f - cy) / ry;
                    Put(x, y, c, alpha * Mathf.Clamp01((1 - Mathf.Sqrt(ux * ux + uy * uy)) * Mathf.Min(rx, ry) + .5f));
                }
            }

            // a hard-edged stone face: a skewed diamond with cut corners
            public void Facet(float cx, float cy, float rx, float ry, Color c, float alpha)
            {
                for (var y = Mathf.FloorToInt(cy - ry - 1); y <= cy + ry + 1; y++)
                for (var x = Mathf.FloorToInt(cx - rx - 1); x <= cx + rx + 1; x++)
                {
                    float ux = (x + .5f - cx) / rx, uy = (y + .5f - cy) / ry;
                    var d = Mathf.Max(Mathf.Max(Mathf.Abs(ux), Mathf.Abs(uy)), (Mathf.Abs(ux + uy * .3f) + Mathf.Abs(uy)) * .74f);
                    Put(x, y, c, alpha * Mathf.Clamp01((1 - d) * Mathf.Min(rx, ry) + .5f));
                }
            }

            public Rect Painted()
            {
                int left = Tile, right = 0, low = Tile, high = 0;
                for (var y = 0; y < Tile; y++)
                for (var x = 0; x < Tile; x++)
                {
                    if (pixels[y * Tile + x].a < .02f) continue;
                    left = Mathf.Min(left, x); right = Mathf.Max(right, x + 1); low = Mathf.Min(low, y); high = Mathf.Max(high, y + 1);
                }
                return Rect.MinMaxRect(left / (float)Tile, low / (float)Tile, right / (float)Tile, high / (float)Tile);
            }

            public void CopyTo(Color32[] atlas, int left, int bottom)
            {
                for (var y = 0; y < Tile; y++)
                for (var x = 0; x < Tile; x++)
                    atlas[(bottom + y) * AtlasSize + left + x] = pixels[y * Tile + x];
            }
        }
    }
}

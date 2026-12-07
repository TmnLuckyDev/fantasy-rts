using System;
using Unity.Collections;

namespace AshAndIron.Scale.Sim
{
    /// <summary>Inclusive cell rectangle.</summary>
    public struct CellRect
    {
        public int X0, Y0, X1, Y1;
        public CellRect(int x0, int y0, int x1, int y1) { X0 = x0; Y0 = y0; X1 = x1; Y1 = y1; }
        public bool Contains(int x, int y) => x >= X0 && x <= X1 && y >= Y0 && y <= Y1;
        public bool Intersects(CellRect o) => X0 <= o.X1 && o.X0 <= X1 && Y0 <= o.Y1 && o.Y0 <= Y1;
        public int Width => X1 - X0 + 1;
        public int Height => Y1 - Y0 + 1;
        public override string ToString() => $"{X0},{Y0}..{X1},{Y1}";
    }

    /// <summary>Lab map in the `ashiron-map 1` text format. Terrain plus a blocker layer with a revision counter (ai-150 2.7).</summary>
    public sealed class ScaleMap : IDisposable
    {
        public const byte Grass = 0, Road = 1, Forest = 2, Water = 3, Rock = 4, Bridge = 5;
        public const int CellMilli = 1000;

        public readonly string Id;
        public readonly int Width, Height;
        public NativeArray<byte> Tiles;     // terrain kind per cell
        public NativeArray<byte> Blocked;   // 1 = not standable for land (terrain or blocker)
        public NativeArray<byte> Blocker;   // dynamic walls written by the scenario
        public CellRect NorthZone, SouthZone;
        public int Revision;
        public CellRect LastChange;
        public readonly uint Checksum;

        ScaleMap(string id, int w, int h, uint checksum)
        {
            Id = id; Width = w; Height = h; Checksum = checksum;
            Tiles = new NativeArray<byte>(w * h, Allocator.Persistent);
            Blocked = new NativeArray<byte>(w * h, Allocator.Persistent);
            Blocker = new NativeArray<byte>(w * h, Allocator.Persistent);
        }

        public static bool TerrainBlocks(byte t) => t == Forest || t == Water || t == Rock;

        public bool IsBlocked(int x, int y) => x < 0 || y < 0 || x >= Width || y >= Height || Blocked[y * Width + x] != 0;

        public int Index(int x, int y) => y * Width + x;

        /// <summary>Set or clear a wall over a rectangle. Increments the revision and records the changed rectangle.</summary>
        public void SetBlocker(CellRect r, bool on)
        {
            for (var y = r.Y0; y <= r.Y1; y++)
            for (var x = r.X0; x <= r.X1; x++)
            {
                if (x < 0 || y < 0 || x >= Width || y >= Height) continue;
                var i = y * Width + x;
                Blocker[i] = (byte)(on ? 1 : 0);
                Blocked[i] = (byte)(on || TerrainBlocks(Tiles[i]) ? 1 : 0);
            }
            Revision++;
            LastChange = r;
        }

        /// <summary>Remove every wall and restart the revision counter (a new match starts from the plain terrain).</summary>
        public void ResetBlockers()
        {
            for (var i = 0; i < Width * Height; i++) { Blocker[i] = 0; Blocked[i] = (byte)(TerrainBlocks(Tiles[i]) ? 1 : 0); }
            Revision = 0;
            LastChange = default;
        }

        public static ScaleMap Parse(string text)
        {
            var lines = text.Replace("\r", "").Split('\n');
            if (lines.Length == 0 || lines[0] != "ashiron-map 1") throw new FormatException("Not an ashiron-map 1 file.");
            string id = "?"; int w = 0, h = 0; string[] rows = null;
            CellRect north = default, south = default; uint declared = 0; var body = new System.Text.StringBuilder();
            foreach (var line in lines)
            {
                if (line.Length == 0) continue;
                var parts = line.Split(' ');
                if (parts[0] == "checksum") { declared = Convert.ToUInt32(parts[2], 16); continue; }
                body.Append(line).Append('\n');
                switch (parts[0])
                {
                    case "id": id = parts[1]; break;
                    case "size": w = int.Parse(parts[1]); h = int.Parse(parts[2]); rows = new string[h]; break;
                    case "row": rows[int.Parse(parts[1])] = parts[2]; break;
                    case "zone":
                        var z = new CellRect(int.Parse(parts[2]), int.Parse(parts[3]), int.Parse(parts[4]), int.Parse(parts[5]));
                        if (parts[1] == "north") north = z; else south = z;
                        break;
                }
            }
            var actual = Fnv1a(body.ToString());
            if (declared != 0 && declared != actual) throw new FormatException($"Map checksum mismatch: {actual:x8} != {declared:x8}");
            var map = new ScaleMap(id, w, h, actual) { NorthZone = north, SouthZone = south };
            for (var y = 0; y < h; y++)
            {
                if (rows[y] == null || rows[y].Length != w) throw new FormatException($"Row {y} has the wrong width.");
                for (var x = 0; x < w; x++)
                {
                    byte t = rows[y][x] switch { 'g' => Grass, 'r' => Road, 'f' => Forest, 'w' => Water, 'k' => Rock, 'b' => Bridge, _ => throw new FormatException($"Tile {rows[y][x]}") };
                    map.Tiles[y * w + x] = t;
                    map.Blocked[y * w + x] = (byte)(TerrainBlocks(t) ? 1 : 0);
                }
            }
            return map;
        }

        public static uint Fnv1a(string s)
        {
            var bytes = System.Text.Encoding.UTF8.GetBytes(s);
            uint hsh = 0x811c9dc5;
            foreach (var b in bytes) { hsh ^= b; hsh *= 0x01000193; }
            return hsh;
        }

        public void Dispose()
        {
            if (Tiles.IsCreated) Tiles.Dispose();
            if (Blocked.IsCreated) Blocked.Dispose();
            if (Blocker.IsCreated) Blocker.Dispose();
        }
    }
}

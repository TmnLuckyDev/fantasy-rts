using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AshAndIron.Game.Rules
{
    // AI-117a: immutable map description parsed from the file written by unity/scripts/export-map.mjs (format in
    // docs/team/ai-117a-map-data.md). Pure: no files, no match state. Fails closed: any problem returns a reason and no map.
    public enum MapTile : byte { Grass, Road, Forest, Water, Rock, Bridge, Mine, Quarry }

    public readonly struct MapDeposit
    {
        public readonly ResourceKind Resource;
        public readonly int X, Y;
        public MapDeposit(ResourceKind resource, int x, int y) { Resource = resource; X = x; Y = y; }
    }

    // Per-resource settings. Stock and Workers of -1 mean unlimited (Phaser `null`). PerHalf counts sources in the
    // west half; the east half is the point mirror.
    public readonly struct MapSource
    {
        public readonly ResourceKind Resource;
        public readonly MapTile Tile;
        public readonly int PerHalf, Stock, Workers;
        public MapSource(ResourceKind resource, MapTile tile, int perHalf, int stock, int workers)
        { Resource = resource; Tile = tile; PerHalf = perHalf; Stock = stock; Workers = workers; }
    }

    // AI-521: hand-made campaign maps name places and rectangles for their missions and carry scenery. Skirmish maps have none of these lines.
    public readonly struct MapPlace
    {
        public readonly string Name;
        public readonly int X, Y, Width, Height; // a place is 1x1
        public MapPlace(string name, int x, int y, int width, int height) { Name = name; X = x; Y = y; Width = width; Height = height; }
        public bool Contains(int x, int y) => x >= X && y >= Y && x < X + Width && y < Y + Height;
    }

    // Scenery: a picture name and the lower left cell it stands or lies on. The rules never read it.
    public readonly struct MapProp
    {
        public readonly string Art;
        public readonly int X, Y;
        public readonly bool Mirror;
        public MapProp(string art, int x, int y, bool mirror) { Art = art; X = x; Y = y; Mirror = mirror; }
    }

    // AI-521: the scenery a map may name, with the cells it covers. A blocking kind stands where nobody can walk; the map tool writes
    // those cells as block lines, and the drawing code places the picture by the same size. Pictures come from art the game already has, and the
    // AI-541 campaign scenery (the "campaign" sheet).
    public static class MapProps
    {
        public readonly struct Kind
        {
            public readonly string Art; public readonly int Width, Height; public readonly bool Blocks;
            public Kind(string art, int width, int height, bool blocks) { Art = art; Width = width; Height = height; Blocks = blocks; }
        }
        // det-ok: Fixed list in one order, read by name.
        public static readonly Kind[] All =
        {
            new Kind("house", 3, 2, true), new Kind("house_burnt", 3, 2, true), new Kind("house_ruin", 3, 2, false),
            new Kind("tower", 3, 2, true), new Kind("stone_up", 2, 2, true), new Kind("pine", 3, 2, true), new Kind("wheel", 2, 2, true),
            new Kind("arch_s", 2, 1, true), new Kind("arch_n", 2, 1, true), new Kind("chain_w", 2, 1, true), new Kind("chain_e", 2, 1, true),
            new Kind("slab_a", 1, 1, false), new Kind("slab_b", 1, 1, false), new Kind("slab_c", 1, 1, false), new Kind("chain_floor", 1, 1, false), new Kind("arch_rubble", 1, 1, false),
            new Kind("fence_a", 1, 1, true), new Kind("fence_b", 1, 1, false), new Kind("crate", 1, 1, false), new Kind("barrel", 1, 1, false),
            new Kind("stump_a", 1, 1, false), new Kind("stump_b", 1, 1, false), new Kind("stones", 1, 1, false), new Kind("bush_a", 1, 1, false), new Kind("bush_b", 1, 1, false),
            new Kind("tuft_a", 1, 1, false), new Kind("tuft_b", 1, 1, false), new Kind("flower_cream", 1, 1, false), new Kind("flower_yellow", 1, 1, false), new Kind("flower_violet", 1, 1, false),
            // AI-541: a second state has the same size as the first, so a mission may swap them without changing what is closed
            new Kind("belfry_silent", 3, 2, true), new Kind("belfry_restored", 3, 2, true), new Kind("house_b", 3, 2, true), new Kind("house_c", 3, 2, true), new Kind("well", 1, 1, true),
            new Kind("pen_front", 1, 1, true), new Kind("pen_side", 1, 1, true), new Kind("pen_gate_closed", 2, 1, false), new Kind("pen_gate_open", 2, 1, false),
            new Kind("campfire", 1, 1, false), new Kind("tent_large", 3, 2, true), new Kind("tent_small", 2, 1, true), new Kind("loot", 2, 1, false),
            new Kind("cart_closed", 2, 1, true), new Kind("cart_open", 2, 1, true), new Kind("shrine_stone", 2, 2, true), new Kind("shrine_stone_lit", 2, 2, true),
            new Kind("tent_leader", 4, 2, true), new Kind("lookout", 2, 2, true), new Kind("spring_calm", 2, 2, true), new Kind("spring_glow", 2, 2, true)
        };
        public static bool TryGet(string art, out Kind kind)
        {
            foreach (var k in All) if (k.Art == art) { kind = k; return true; }
            kind = default; return false;
        }
    }

    public sealed class MapParseResult
    {
        public readonly FirstMatchMapData Map;
        public readonly string Error;
        public bool Ok => Map != null;
        public MapParseResult(FirstMatchMapData map, string error) { Map = map; Error = error; }
    }

    public sealed class FirstMatchMapData
    {
        public const int MaxSide = 512;
        private readonly MapTile[] tiles;
        private readonly MapDeposit[] deposits;
        private readonly MapSource[] sources;
        private readonly int[] counts;

        private MapPlace[] places = new MapPlace[0], areas = new MapPlace[0];
        private MapProp[] props = new MapProp[0];
        private bool[] blocked; // AI-521: open ground that scenery closes (a house, a fence); null when the map has none

        public readonly string Id, Name, Checksum;
        public readonly int Width, Height;
        // Start cells (tile indices, the cell holding the Phaser base point).
        public readonly int HumanX, HumanY, OrcX, OrcY;

        private FirstMatchMapData(string id, string name, string checksum, int width, int height, MapTile[] tiles,
            int[] bases, MapDeposit[] deposits, MapSource[] sources)
        {
            Id = id; Name = name; Checksum = checksum; Width = width; Height = height; this.tiles = tiles;
            HumanX = bases[0]; HumanY = bases[1]; OrcX = bases[2]; OrcY = bases[3];
            this.deposits = deposits; this.sources = sources;
            counts = new int[Enum.GetValues(typeof(MapTile)).Length];
            foreach (var t in tiles) counts[(int)t]++;
        }

        public MapTile TileAt(int x, int y) => tiles[y * Width + x];
        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        public int Count(MapTile tile) => counts[(int)tile];
        public int DepositCount => deposits.Length;
        public MapDeposit DepositAt(int index) => deposits[index];
        public int DepositsOf(ResourceKind resource) { var n = 0; foreach (var d in deposits) if (d.Resource == resource) n++; return n; }
        public int SourceCount => sources.Length;
        public MapSource SourceAt(int index) => sources[index];
        public int PlaceCount => places.Length;
        public MapPlace PlaceAt(int index) => places[index];
        public int AreaCount => areas.Length;
        public MapPlace AreaAt(int index) => areas[index];
        public int PropCount => props.Length;
        public MapProp PropAt(int index) => props[index];
        public bool TryPlace(string name, out MapPlace place) => Named(places, name, out place);
        public bool TryArea(string name, out MapPlace area) => Named(areas, name, out area);
        static bool Named(MapPlace[] list, string name, out MapPlace found)
        {
            foreach (var p in list) if (p.Name == name) { found = p; return true; }
            found = default; return false;
        }
        public bool Blocked(int x, int y) => blocked != null && InBounds(x, y) && blocked[y * Width + x];
        public bool Walkable(int x, int y)
        {
            if (!InBounds(x, y) || Blocked(x, y)) return false;
            var t = TileAt(x, y);
            return t == MapTile.Grass || t == MapTile.Road || t == MapTile.Bridge;
        }

        // FNV-1a 32 over UTF-8 text, the same function the export script uses.
        public static string Fnv1a32(string text)
        {
            var h = 0x811c9dc5u;
            foreach (var b in Encoding.UTF8.GetBytes(text)) { h ^= b; h *= 0x01000193u; }
            return h.ToString("x8", CultureInfo.InvariantCulture);
        }

        private static MapParseResult Fail(string reason) => new MapParseResult(null, reason);

        public static MapParseResult Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) return Fail("map file is empty");
            text = text.Replace("\r\n", "\n");
            if (!text.EndsWith("\n", StringComparison.Ordinal)) return Fail("map file does not end with a newline");
            var lines = text.Substring(0, text.Length - 1).Split('\n');
            if (lines.Length < 2 || lines[0] != "ashiron-map 1") return Fail("line 1: expected header 'ashiron-map 1'");
            var last = lines[lines.Length - 1];
            if (!last.StartsWith("checksum fnv1a32 ", StringComparison.Ordinal)) return Fail("missing final checksum line");
            var declared = last.Substring("checksum fnv1a32 ".Length);
            var body = text.Substring(0, text.Length - 1 - last.Length);
            var actual = Fnv1a32(body);
            if (declared != actual) return Fail("checksum mismatch: file says " + declared + ", content is " + actual);

            string id = null, name = null;
            int width = 0, height = 0;
            MapTile[] tiles = null;
            bool[] rowSeen = null;
            var bases = new[] { -1, -1, -1, -1 };
            var sources = new List<MapSource>();
            var deposits = new List<MapDeposit>();
            var places = new List<MapPlace>();
            var areas = new List<MapPlace>();
            var props = new List<MapProp>();
            bool[] blocked = null;
            var legend = new Dictionary<char, MapTile>
            { { 'g', MapTile.Grass }, { 'r', MapTile.Road }, { 'f', MapTile.Forest }, { 'w', MapTile.Water },
              { 'k', MapTile.Rock }, { 'b', MapTile.Bridge }, { 'm', MapTile.Mine }, { 'q', MapTile.Quarry } };
            for (var n = 1; n < lines.Length - 1; n++)
            {
                var at = "line " + (n + 1) + ": ";
                var p = lines[n].Split(' ');
                switch (p[0])
                {
                    case "id": if (p.Length != 2 || id != null) return Fail(at + "bad or repeated id"); id = p[1]; break;
                    case "name": if (name != null || lines[n].Length < 6) return Fail(at + "bad or repeated name"); name = lines[n].Substring(5); break;
                    case "legend": break;
                    case "size":
                        if (tiles != null || p.Length != 3 || !Int(p[1], out width) || !Int(p[2], out height)) return Fail(at + "bad size");
                        if (width < 1 || height < 1 || width > MaxSide || height > MaxSide) return Fail(at + "size out of range");
                        tiles = new MapTile[width * height]; rowSeen = new bool[height]; break;
                    case "row":
                        {
                            if (tiles == null) return Fail(at + "row before size");
                            if (p.Length != 3 || !Int(p[1], out var y) || y < 0 || y >= height) return Fail(at + "bad row index");
                            if (rowSeen[y]) return Fail(at + "row " + y + " repeated");
                            if (p[2].Length != width) return Fail(at + "row " + y + " has " + p[2].Length + " cells, expected " + width);
                            for (var x = 0; x < width; x++)
                            {
                                if (!legend.TryGetValue(p[2][x], out var tile)) return Fail(at + "unknown tile '" + p[2][x] + "' at " + x + "," + y);
                                tiles[y * width + x] = tile;
                            }
                            rowSeen[y] = true; break;
                        }
                    case "base":
                        {
                            if (tiles == null) return Fail(at + "base before size");
                            if (p.Length != 4 || !Int(p[2], out var x) || !Int(p[3], out var y)) return Fail(at + "bad base");
                            if (x < 0 || y < 0 || x >= width || y >= height) return Fail(at + "base outside the grid");
                            var o = p[1] == "human" ? 0 : p[1] == "orc" ? 2 : -1;
                            if (o < 0) return Fail(at + "unknown faction '" + p[1] + "'");
                            if (bases[o] >= 0) return Fail(at + "base " + p[1] + " repeated");
                            bases[o] = x; bases[o + 1] = y; break;
                        }
                    case "source":
                        {
                            if (p.Length != 6 || !Resource(p[1], out var res) || !Tile(p[2], out var tile)) return Fail(at + "bad source");
                            if (!Key(p[3], "perhalf", out var per) || !Key(p[4], "stock", out var stock) || !Key(p[5], "workers", out var workers)
                                || per < 0 || stock < -1 || workers < -1) return Fail(at + "bad source values");
                            sources.Add(new MapSource(res, tile, per, stock, workers)); break;
                        }
                    case "deposit":
                        {
                            if (tiles == null) return Fail(at + "deposit before size");
                            if (p.Length != 4 || !Resource(p[1], out var res) || !Int(p[2], out var x) || !Int(p[3], out var y)) return Fail(at + "bad deposit");
                            if (x < 0 || y < 0 || x >= width || y >= height) return Fail(at + "deposit outside the grid");
                            deposits.Add(new MapDeposit(res, x, y)); break;
                        }
                    case "place":
                    case "area":
                        {
                            var area = p[0] == "area"; int w = 1, h = 1;
                            if (tiles == null) return Fail(at + p[0] + " before size");
                            if (p.Length != (area ? 6 : 4) || !Int(p[2], out var x) || !Int(p[3], out var y) || (area && (!Int(p[4], out w) || !Int(p[5], out h))))
                                return Fail(at + "bad " + p[0]);
                            if (x < 0 || y < 0 || w < 1 || h < 1 || x > width - w || y > height - h) return Fail(at + p[0] + " " + p[1] + " outside the grid");
                            var list = area ? areas : places;
                            if (Named(list.ToArray(), p[1], out _)) return Fail(at + p[0] + " " + p[1] + " repeated");
                            list.Add(new MapPlace(p[1], x, y, w, h)); break;
                        }
                    case "block":
                        {
                            if (tiles == null) return Fail(at + "block before size");
                            if (p.Length != 3 || !Int(p[1], out var x) || !Int(p[2], out var y) || x < 0 || y < 0 || x >= width || y >= height) return Fail(at + "bad block");
                            (blocked ??= new bool[width * height])[y * width + x] = true; break;
                        }
                    case "prop":
                        {
                            if (tiles == null) return Fail(at + "prop before size");
                            if (p.Length < 4 || p.Length > 5 || (p.Length == 5 && p[4] != "mirror") || !Int(p[2], out var x) || !Int(p[3], out var y)
                                || x < 0 || y < 0 || x >= width || y >= height) return Fail(at + "bad prop");
                            props.Add(new MapProp(p[1], x, y, p.Length == 5)); break;
                        }
                    default: return Fail(at + "unknown directive '" + p[0] + "'");
                }
            }
            if (id == null || name == null || tiles == null) return Fail("missing id, name or size");
            for (var y = 0; y < height; y++) if (!rowSeen[y]) return Fail("row " + y + " is missing");
            if (bases[0] < 0 || bases[2] < 0) return Fail("both bases are required");
            foreach (var d in deposits)
            {
                var want = d.Resource == ResourceKind.Gold ? MapTile.Mine : d.Resource == ResourceKind.Stone ? MapTile.Quarry : MapTile.Forest;
                if (tiles[d.Y * width + d.X] != want) return Fail("deposit " + d.Resource + " at " + d.X + "," + d.Y + " is not on a " + want + " tile");
            }
            var map = new FirstMatchMapData(id, name, declared, width, height, tiles, bases, deposits.ToArray(), sources.ToArray());
            map.places = places.ToArray(); map.areas = areas.ToArray(); map.props = props.ToArray(); map.blocked = blocked;
            return new MapParseResult(map, null);
        }

        private static bool Int(string s, out int v) => int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out v);
        private static bool Key(string s, string key, out int v)
        {
            v = 0;
            return s.StartsWith(key + "=", StringComparison.Ordinal) && Int(s.Substring(key.Length + 1), out v);
        }
        private static bool Resource(string s, out ResourceKind r)
        {
            r = ResourceKind.Gold;
            if (s == "gold") return true;
            if (s == "wood") { r = ResourceKind.Wood; return true; }
            if (s == "stone") { r = ResourceKind.Stone; return true; }
            return false;
        }
        private static bool Tile(string s, out MapTile t)
        {
            t = MapTile.Grass;
            switch (s)
            {
                case "mine": t = MapTile.Mine; return true;
                case "quarry": t = MapTile.Quarry; return true;
                case "forest": t = MapTile.Forest; return true;
                default: return false;
            }
        }
    }
}

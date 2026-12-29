using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using AshAndIron.Game.Rules;

// AI-521: text drawing -> game map file (ashiron-map 1) + checks + preview picture. README.md is the guide.
static class Program
{
    const int MinSide = 24, MaxSide = 128, Group = 12, GroupReach = 3, NearRoute = 5, PocketCells = 8, PocketMouth = 2, StraightRun = 8;
    static readonly List<string> Errors = new List<string>(), Warnings = new List<string>();

    sealed class Source
    {
        public string Id, Name; public bool Ships;
        public int Width, Height; public char[,] Cells;
        public (int x, int y)? Human, Orc;
        public readonly List<(string name, int x, int y)> Places = new List<(string, int, int)>();
        public readonly List<(string name, int x, int y, int w, int h)> Areas = new List<(string, int, int, int, int)>();
        public readonly List<(string art, int x, int y, bool mirror, bool solid)> Props = new List<(string, int, int, bool, bool)>();
        public readonly List<(int x, int y, int w, int h)> Allowed = new List<(int, int, int, int)>();
    }

    static int Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (args.Length < 1) { Console.Error.WriteLine("Usage: CampaignMap <drawing.txt> [--png <preview.png>] [--out <map folder>] [--check]"); return 2; }
        string png = null, folder = null; bool checkOnly = false;
        for (int i = 1; i < args.Length; i++)
            if (args[i] == "--png" && i + 1 < args.Length) png = args[++i];
            else if (args[i] == "--out" && i + 1 < args.Length) folder = args[++i];
            else if (args[i] == "--check") checkOnly = true;
            else { Console.Error.WriteLine("Unknown argument " + args[i]); return 2; }
        try
        {
            var source = Read(args[0]);
            var text = Compose(source);
            var parsed = FirstMatchMapData.Parse(text);
            if (!parsed.Ok) throw new InvalidDataException("the game cannot read the map: " + parsed.Error);
            var map = parsed.Map;
            Check(source, map);
            if (png != null) Draw(map, png);
            foreach (var w in Warnings) Console.WriteLine("WARNING " + w);
            foreach (var e in Errors) Console.WriteLine("ERROR " + e);
            if (Errors.Count > 0) { Console.WriteLine($"CAMPAIGN_MAP_FAILED id={map.Id} errors={Errors.Count}"); return 1; }
            folder ??= FindMapFolder(args[0]);
            var path = Path.Combine(folder, map.Id + ".map.txt");
            if (checkOnly)
            {
                if (!File.Exists(path) || File.ReadAllText(path).Replace("\r\n", "\n") != text) { Console.WriteLine("ERROR " + path + " does not match the drawing; run the tool again"); return 1; }
            }
            else
            {
                File.WriteAllText(path, text, new UTF8Encoding(false));
                if (!File.Exists(path + ".meta"))
                    File.WriteAllText(path + ".meta", "fileFormatVersion: 2\nguid: " + Guid.NewGuid().ToString("N") +
                        "\nTextScriptImporter:\n  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n");
            }
            Console.WriteLine($"CAMPAIGN_MAP_OK id={map.Id} size={map.Width}x{map.Height} checksum={map.Checksum} places={map.PlaceCount} areas={map.AreaCount} props={map.PropCount} warnings={Warnings.Count}");
            return 0;
        }
        catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is InvalidDataException || ex is FormatException)
        {
            Console.WriteLine("ERROR " + ex.Message);
            return 1;
        }
    }

    static string FindMapFolder(string drawing)
    {
        foreach (var start in new[] { Path.GetDirectoryName(Path.GetFullPath(drawing)), Directory.GetCurrentDirectory() })
            for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                foreach (var rel in new[] { "unity/Assets/AshAndIron/Maps/Resources/AshAndIronMaps", "Assets/AshAndIron/Maps/Resources/AshAndIronMaps" })
                    if (Directory.Exists(Path.Combine(d.FullName, rel))) return Path.Combine(d.FullName, rel);
        throw new InvalidDataException("cannot find the game's map folder; give --out");
    }

    static Source Read(string path)
    {
        var s = new Source();
        var rows = new SortedDictionary<int, string>();
        bool inMap = false; int line = 0;
        foreach (var raw in File.ReadAllLines(path))
        {
            line++;
            var p = raw.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (p.Length == 0 || p[0].StartsWith("#")) continue;
            string at = "line " + line + ": ";
            int N(int i) => i < p.Length && int.TryParse(p[i], out var v) ? v : throw new InvalidDataException(at + "a whole number is missing");
            void Count(int n) { if (p.Length != n) throw new InvalidDataException(at + "expected " + (n - 1) + " values after " + p[0]); }
            if (inMap)
            {
                if (p[0] == "end") { inMap = false; continue; }
                Count(2);
                if (rows.ContainsKey(N(0))) throw new InvalidDataException(at + "row " + N(0) + " twice");
                rows[N(0)] = p[1];
                continue;
            }
            switch (p[0])
            {
                case "id": Count(2); s.Id = p[1]; break;
                case "name": s.Name = raw.Substring(raw.IndexOf("name", StringComparison.Ordinal) + 4).Trim(); break;
                case "ships": Count(2); s.Ships = p[1] == "yes"; break;
                case "start":
                    Count(4);
                    if (p[1] == "human") s.Human = (N(2), N(3)); else if (p[1] == "orc") s.Orc = (N(2), N(3)); else throw new InvalidDataException(at + "start is human or orc");
                    break;
                case "place": Count(4); s.Places.Add((p[1], N(2), N(3))); break;
                case "area": Count(6); s.Areas.Add((p[1], N(2), N(3), N(4), N(5))); break;
                case "allow": Count(5); s.Allowed.Add((N(1), N(2), N(3), N(4))); break;
                case "prop":
                    {
                        if (p.Length < 4) Count(4);
                        var rest = p.Skip(4).ToArray();
                        if (rest.Any(w => w != "mirror" && w != "solid")) throw new InvalidDataException(at + "after x y only 'mirror' or 'solid'");
                        if (!MapProps.TryGet(p[1], out _)) throw new InvalidDataException(at + "unknown scenery '" + p[1] + "'. Known: " + string.Join(" ", MapProps.All.Select(k => k.Art)));
                        s.Props.Add((p[1], N(2), N(3), rest.Contains("mirror"), rest.Contains("solid")));
                        break;
                    }
                case "map": inMap = true; break;
                default: throw new InvalidDataException(at + "unknown line '" + p[0] + "'");
            }
        }
        if (s.Id == null || s.Name == null || s.Human == null || s.Orc == null) throw new InvalidDataException("id, name, 'start human' and 'start orc' are required");
        if (!FirstMatchMaps.IsCampaign(s.Id)) throw new InvalidDataException("a campaign map id starts with " + FirstMatchMaps.CampaignPrefix);
        if (rows.Count == 0) throw new InvalidDataException("no map rows");
        s.Height = rows.Count; s.Width = rows.First().Value.Length;
        if (s.Width < MinSide || s.Height < MinSide || s.Width > MaxSide || s.Height > MaxSide) throw new InvalidDataException($"size {s.Width}x{s.Height}: each side is {MinSide} to {MaxSide}");
        s.Cells = new char[s.Width, s.Height];
        for (int y = 0; y < s.Height; y++)
        {
            if (!rows.TryGetValue(y, out var row)) throw new InvalidDataException("row " + y + " is missing");
            if (row.Length != s.Width) throw new InvalidDataException($"row {y} has {row.Length} cells, expected {s.Width}");
            for (int x = 0; x < s.Width; x++)
            {
                if (".rfwkbmqx".IndexOf(row[x]) < 0) throw new InvalidDataException($"row {y}: unknown letter '{row[x]}' at x {x}");
                s.Cells[x, y] = row[x];
            }
        }
        return s;
    }

    // The game's file. 'x' in the drawing is grass that nobody can walk on.
    static string Compose(Source s)
    {
        var text = new StringBuilder();
        void Line(string l) => text.Append(l).Append('\n');
        Line("ashiron-map 1"); Line("id " + s.Id); Line("name " + s.Name); Line($"size {s.Width} {s.Height}");
        Line("legend g=grass r=road f=forest w=water k=rock b=bridge m=mine q=quarry");
        var block = new SortedSet<(int y, int x)>();
        for (int y = 0; y < s.Height; y++)
        {
            var row = new char[s.Width];
            for (int x = 0; x < s.Width; x++)
            {
                var c = s.Cells[x, y];
                if (c == 'x') block.Add((y, x));
                row[x] = c == '.' || c == 'x' ? 'g' : c;
            }
            Line($"row {y} {new string(row)}");
        }
        Line($"base human {s.Human.Value.x} {s.Human.Value.y}");
        Line($"base orc {s.Orc.Value.x} {s.Orc.Value.y}");
        var deposits = new List<string>();
        for (int y = 0; y < s.Height; y++)
        for (int x = 0; x < s.Width; x++)
            if (s.Cells[x, y] == 'm') deposits.Add($"deposit gold {x} {y}");
            else if (s.Cells[x, y] == 'q') deposits.Add($"deposit stone {x} {y}");
        if (deposits.Count > 0 || s.Cells.Cast<char>().Contains('f'))
        {
            Line("source gold mine perhalf=1 stock=-1 workers=5");
            Line("source stone quarry perhalf=1 stock=-1 workers=5");
            Line("source wood forest perhalf=1 stock=-1 workers=-1");
        }
        foreach (var d in deposits) Line(d);
        foreach (var p in s.Places) Line($"place {p.name} {p.x} {p.y}");
        foreach (var a in s.Areas) Line($"area {a.name} {a.x} {a.y} {a.w} {a.h}");
        foreach (var p in s.Props)
        {
            MapProps.TryGet(p.art, out var kind);
            if (p.x < 0 || p.y < 0 || p.x + kind.Width > s.Width || p.y + kind.Height > s.Height) throw new InvalidDataException($"scenery {p.art} at {p.x},{p.y} reaches outside the map");
            if (kind.Blocks || p.solid)
                for (int y = p.y; y < p.y + kind.Height; y++)
                for (int x = p.x; x < p.x + kind.Width; x++)
                    if (".x".IndexOf(s.Cells[x, y]) >= 0) block.Add((y, x));
                    else if ("rbmq".IndexOf(s.Cells[x, y]) >= 0) Errors.Add($"scenery {p.art} at {p.x},{p.y} stands on a road, bridge or deposit ({x},{y})");
            Line($"prop {p.art} {p.x} {p.y}{(p.mirror ? " mirror" : "")}");
        }
        foreach (var (y, x) in block) Line($"block {x} {y}");
        var body = text.ToString();
        return body + "checksum fnv1a32 " + FirstMatchMapData.Fnv1a32(body) + "\n";
    }

    static void Check(Source s, FirstMatchMapData map)
    {
        int w = map.Width, h = map.Height;
        var land = new MapTerrain(map);
        int hx = map.HumanX, hy = map.HumanY;
        var places = new List<(string name, int x, int y)> { ("start-human", hx, hy), ("start-orc", map.OrcX, map.OrcY) };
        places.AddRange(s.Places);

        var reach = new bool[w * h];
        if (!map.Walkable(hx, hy)) { Errors.Add($"the human start {hx},{hy} is not open ground"); return; }
        foreach (var c in Flood((x, y) => map.Walkable(x, y), land, hx, hy)) reach[c] = true;

        // Soldiers reach every named place, also by a way at least two cells wide, so a group does not queue.
        var wide = new bool[w * h];
        for (int y = 0; y + 1 < h; y++)
        for (int x = 0; x + 1 < w; x++)
            if (map.Walkable(x, y) && map.Walkable(x + 1, y) && map.Walkable(x, y + 1) && map.Walkable(x + 1, y + 1))
                wide[y * w + x] = wide[y * w + x + 1] = wide[(y + 1) * w + x] = wide[(y + 1) * w + x + 1] = true;
        var wideReach = new bool[w * h];
        if (wide[hy * w + hx]) foreach (var c in Flood((x, y) => wide[y * w + x], land, hx, hy)) wideReach[c] = true;
        foreach (var p in places)
        {
            bool water = p.name.StartsWith("sea", StringComparison.Ordinal);
            if (water) { if (map.TileAt(p.x, p.y) != MapTile.Water) Errors.Add($"place {p.name} {p.x},{p.y} is a sea place but not water"); continue; }
            if (!map.Walkable(p.x, p.y)) { Errors.Add($"place {p.name} {p.x},{p.y} is not open ground"); continue; }
            if (!reach[p.y * w + p.x]) Errors.Add($"place {p.name} {p.x},{p.y} cannot be reached from the human start");
            else if (!wideReach[p.y * w + p.x]) Errors.Add($"place {p.name} {p.x},{p.y} is reached only through a gap one cell wide");
            else Console.WriteLine($"PLACE {p.name} {p.x},{p.y} walk_cells={land.Distance(hx, hy, p.x, p.y)} walk_seconds={land.Distance(hx, hy, p.x, p.y) * 9 / 20.0:F0}");
        }
        foreach (var a in s.Areas)
        {
            bool any = false;
            for (int y = a.y; y < a.y + a.h; y++) for (int x = a.x; x < a.x + a.w; x++) any |= reach[y * w + x];
            if (!any) Errors.Add($"area {a.name} has no cell a soldier can reach");
        }

        // Room for a group at both starts.
        foreach (var p in places.Take(2))
        {
            if (!map.Walkable(p.x, p.y)) continue;
            int room = Flood((x, y) => map.Walkable(x, y) && Math.Abs(x - p.x) <= GroupReach && Math.Abs(y - p.y) <= GroupReach, land, p.x, p.y).Count;
            if (room < Group) Errors.Add($"{p.name} has room for {room} units, {Group} are needed");
        }

        bool Allowed(int x, int y) => s.Allowed.Any(a => x >= a.x && y >= a.y && x < a.x + a.w && y < a.y + a.h);
        // Open ground nobody can get to.
        var lost = new List<(int x, int y)>();
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (map.Walkable(x, y) && !reach[y * w + x] && !Allowed(x, y)) lost.Add((x, y));
        if (lost.Count > 0) Errors.Add($"{lost.Count} open cells cannot be reached, first {lost[0].x},{lost[0].y} (mark them with 'allow x y w h' if meant)");

        // Dead ends: a single open cell with one way in, or a pocket away from every way between places with a narrow mouth and nothing named in it.
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            if (!reach[y * w + x] || Allowed(x, y)) continue;
            int ways = (map.Walkable(x + 1, y) ? 1 : 0) + (map.Walkable(x - 1, y) ? 1 : 0) + (map.Walkable(x, y + 1) ? 1 : 0) + (map.Walkable(x, y - 1) ? 1 : 0);
            if (ways <= 1) Errors.Add($"dead end at {x},{y}: one way in");
        }
        var near = new bool[w * h];
        var named = places.Where(p => map.InBounds(p.x, p.y) && map.Walkable(p.x, p.y)).ToList();
        foreach (var to in named)
        {
            // walk back from the place along falling distance to the human start
            int x = to.x, y = to.y;
            for (int steps = 0; steps < w * h; steps++)
            {
                for (int j = -NearRoute; j <= NearRoute; j++) for (int i = -NearRoute; i <= NearRoute; i++)
                    if (map.InBounds(x + i, y + j)) near[(y + j) * w + x + i] = true;
                int best = land.Distance(x, y, hx, hy), bx = x, by = y;
                if (best <= 0) break;
                for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                {
                    if (!map.Walkable(x + i, y + j)) continue;
                    int d = land.Distance(x + i, y + j, hx, hy);
                    if (d >= 0 && d < best) { best = d; bx = x + i; by = y + j; }
                }
                if (bx == x && by == y) break;
                x = bx; y = by;
            }
        }
        foreach (var a in s.Areas)
            for (int y = a.y; y < a.y + a.h; y++) for (int x = a.x; x < a.x + a.w; x++) near[y * w + x] = true;
        var seen = new bool[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            if (seen[y * w + x] || near[y * w + x] || !reach[y * w + x]) continue;
            var cells = Flood((i, j) => reach[j * w + i] && !near[j * w + i], land, x, y);
            foreach (var c in cells) seen[c] = true;
            int mouth = cells.Count(c => new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Any(d => map.Walkable(c % w + d.Item1, c / w + d.Item2) && near[(c / w + d.Item2) * w + c % w + d.Item1]));
            if (cells.Count >= PocketCells && mouth <= PocketMouth && !cells.All(c => Allowed(c % w, c / w)))
                Errors.Add($"dead end pocket of {cells.Count} cells at {x},{y} with a mouth of {mouth}: open a second way, close it, or mark it with 'allow'");
        }

        // Ships: the sea places are one water.
        var sea = s.Places.Where(p => p.name.StartsWith("sea", StringComparison.Ordinal)).ToList();
        if (s.Ships)
        {
            if (sea.Count < 2) Errors.Add("a map with ships names at least two places starting with 'sea'");
            else
            {
                var waters = new HashSet<int>(Flood((x, y) => map.TileAt(x, y) == MapTile.Water, land.Water, sea[0].x, sea[0].y));
                foreach (var p in sea.Skip(1)) if (!waters.Contains(p.y * w + p.x)) Errors.Add($"no water way from {sea[0].name} to {p.name}");
            }
        }

        // Walls of trees: a long straight forest edge looks built.
        foreach (var (dx, dy) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
        {
            int along = dx == 0 ? w : h, across = dx == 0 ? h : w;
            for (int j = 0; j < across; j++)
            {
                int run = 0;
                for (int i = 0; i <= along; i++)
                {
                    int x = dx == 0 ? i : j, y = dx == 0 ? j : i;
                    bool edge = i < along && map.TileAt(x, y) == MapTile.Forest && map.Walkable(x + dx, y + dy);
                    if (edge) { run++; continue; }
                    if (run >= StraightRun) Warnings.Add($"straight forest edge of {run} cells ending at {(dx == 0 ? x - 1 : x)},{(dx == 0 ? y : y - 1)}");
                    run = 0;
                }
            }
        }
    }

    // Cells (y * width + x) joined to the start, stepping as soldiers do (eight ways, no corner cutting).
    static List<int> Flood(Func<int, int, bool> open, MapTerrain land, int sx, int sy)
    {
        int w = land.Width, h = land.Height;
        bool Open(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && open(x, y);
        var found = new List<int>();
        if (!Open(sx, sy)) return found;
        var seen = new bool[w * h]; seen[sy * w + sx] = true; found.Add(sy * w + sx);
        for (int at = 0; at < found.Count; at++)
        {
            int x = found[at] % w, y = found[at] / w;
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if ((dx == 0 && dy == 0) || !Open(x + dx, y + dy) || (dx != 0 && dy != 0 && (!Open(x + dx, y) || !Open(x, y + dy)))) continue;
                int n = (y + dy) * w + x + dx;
                if (!seen[n]) { seen[n] = true; found.Add(n); }
            }
        }
        return found;
    }

    static void Draw(FirstMatchMapData map, string path)
    {
        const int cell = 16;
        var c = new Canvas(map.Width * cell, map.Height * cell);
        int Top(int y) => (map.Height - 1 - y) * cell; // north up
        for (int y = 0; y < map.Height; y++)
        for (int x = 0; x < map.Width; x++)
        {
            var t = map.TileAt(x, y);
            int colour = t == MapTile.Road ? 0xb6986c : t == MapTile.Forest ? 0x3f5a37 : t == MapTile.Water ? 0x32515c : t == MapTile.Rock ? 0x4b4f54
                : t == MapTile.Bridge ? 0x836241 : t == MapTile.Mine ? 0xd9b23a : t == MapTile.Quarry ? 0x9a9a9a : 0x7f8d5b;
            c.Fill(x * cell, Top(y), cell, cell, colour);
            if (t == MapTile.Forest) c.Fill(x * cell + 4, Top(y) + 3, 8, 9, 0x2a3f26);
            if (t == MapTile.Rock) c.Fill(x * cell + 3, Top(y) + 4, 10, 9, 0x6a6f74);
            if (map.Blocked(x, y)) c.Frame(x * cell + 1, Top(y) + 1, cell - 2, cell - 2, 0x40251a);
        }
        for (int i = 0; i < map.PropCount; i++)
        {
            var p = map.PropAt(i);
            MapProps.TryGet(p.Art, out var k);
            int colour = p.Art.StartsWith("house") ? 0xc9a060 : p.Art.StartsWith("fence") ? 0x5a3a22 : p.Art.StartsWith("bush") || p.Art.StartsWith("tuft") ? 0x567a34
                : p.Art.StartsWith("flower") ? 0xe0d080 : p.Art == "tower" ? 0xe8c040 : 0xb8b8b0;
            int inset = p.Art.StartsWith("house") || p.Art == "tower" || p.Art == "stone_up" ? 2 : 5;
            c.Fill(p.X * cell + inset, Top(p.Y + k.Height - 1) + inset, k.Width * cell - 2 * inset, k.Height * cell - 2 * inset, colour);
        }
        for (int i = 0; i < map.AreaCount; i++)
        {
            var a = map.AreaAt(i);
            c.Frame(a.X * cell, Top(a.Y + a.Height - 1), a.Width * cell, a.Height * cell, 0xffffff);
            c.Text(a.X * cell + 3, Top(a.Y + a.Height - 1) + 3, a.Name, 2, 0xffffff);
        }
        void Mark(string name, int x, int y, int colour)
        {
            c.Fill(x * cell + 3, Top(y) + 3, cell - 6, cell - 6, colour);
            c.Text(x * cell + cell, Top(y) + 4, name, 2, colour);
        }
        for (int i = 0; i < map.PlaceCount; i++) { var p = map.PlaceAt(i); Mark(p.Name, p.X, p.Y, 0x60e0ff); }
        Mark("human", map.HumanX, map.HumanY, 0x5090ff);
        Mark("orc", map.OrcX, map.OrcY, 0xff6040);
        c.Save(path);
    }
}

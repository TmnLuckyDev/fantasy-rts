using System;
using System.Collections.Generic;
using AshAndIron.Game;

namespace AshAndIron.Game.Rules
{
    // AI-117b: the per-match terrain. First-land (settings.map "first-land", a missing settings block, or a map that does not
    // load) answers every query through the AI-036 FirstMatchPath and the 36x26 fog unchanged, so its trace stays byte-identical.
    // A loaded map (AI-117a data) answers from its own grid: passable = grass, road, bridge; the movement step is the AI-137
    // A* route (Phaser findPath cost); path distances, fallbacks and reachability use the AI-036 breadth-first rule on the
    // map's grid. Nothing here is saved: the save stores settings.map only and the terrain is rebuilt from the map data.
    public static class FirstMatchTerrain
    {
        // The terrain of the match, or null for first-land.
        public static MapTerrain Of(MatchState s)
        {
            var m = s?.settings;
            if (m == null || m.version < FirstMatchSettings.Version || m.map == null || m.map == FirstMatchSettings.FirstLand) return null;
            return FirstMatchMaps.Get(m.map);
        }

        public static int Width(MatchState s) { var t = Of(s); return t == null ? FirstMatchPath.Width : t.Width; }
        public static int Height(MatchState s) { var t = Of(s); return t == null ? FirstMatchPath.Height : t.Height; }
        public static bool IsPassable(MatchState s, int x, int y) { var t = Of(s); return t == null ? FirstMatchPath.IsPassable(x, y) : t.IsPassable(x, y); }
        public static int Distance(MatchState s, int x, int y, int tx, int ty) { var t = Of(s); return t == null ? FirstMatchPath.Distance(x, y, tx, ty) : t.Distance(x, y, tx, ty); }
        public static Cell NextStep(MatchState s, int x, int y, int tx, int ty, Func<int, int, bool> blocked)
        { var t = Of(s); return t == null ? FirstMatchPath.NextStep(x, y, tx, ty, blocked) : t.NextStep(x, y, tx, ty, blocked); }

        // AI-163a (Phaser match.ts sail, isWater): ships move on water cells only. A water view of the map answers the same
        // questions as land (route, distance, step); first-land has no water, so nothing there is water.
        public static bool IsWater(MatchState s, int x, int y) { var t = Of(s); return t != null && t.InBounds(x, y) && t.Map.TileAt(x, y) == MapTile.Water; }

        internal static bool BesideForest(MatchState s, int x, int y)
        {
            var terrain = Of(s);
            return IsForest(terrain, x - 1, y) || IsForest(terrain, x + 1, y) ||
                IsForest(terrain, x, y - 1) || IsForest(terrain, x, y + 1);
        }

        static bool IsForest(MapTerrain terrain, int x, int y) =>
            terrain == null ? y == 17 && (x == 2 || x == 33) : // First Land's fixed wood deposits
            terrain.InBounds(x, y) && terrain.Map.TileAt(x, y) == MapTile.Forest;

        public static int ShipDistance(MatchState s, int x, int y, int tx, int ty) { var t = Of(s); return t == null ? -1 : t.Water.Distance(x, y, tx, ty); }
        public static Cell ShipStep(MatchState s, int x, int y, int tx, int ty, Func<int, int, bool> blocked) { var t = Of(s); return t == null ? new Cell(x, y) : t.Water.NextStep(x, y, tx, ty, blocked); }

        public static int WorkerDistance(MatchState s, MatchUnit worker, int tx, int ty)
        {
            var view = FirstMatchWalls.View(s, worker.team, true);
            return view == null ? Distance(s, worker.x, worker.y, tx, ty) : view.Distance(worker.x, worker.y, tx, ty);
        }

        // The seat-0 fog sized for the match's grid.
        // AI-222: in no-computer mode the seat-1 fog (twoSeats.fog1) is sized and recomputed alongside it.
        public static int[] EnsureFog(MatchState s)
        {
            var t = Of(s); int w = t == null ? FirstMatchVisibility.Width : t.Width, h = t == null ? FirstMatchVisibility.Height : t.Height;
            if (FirstMatchTwoSeats.Human1(s)) s.twoSeats.fog1 = FirstMatchVisibility.Ensure(s.twoSeats.fog1, w, h);
            return FirstMatchVisibility.Ensure(s.humanVisibility, w, h);
        }

        public static void RecomputeFog(MatchState s)
        {
            var t = Of(s); int w = t == null ? FirstMatchVisibility.Width : t.Width, h = t == null ? FirstMatchVisibility.Height : t.Height;
            FirstMatchVisibility.Recompute(s.humanVisibility, w, h, FirstMatchRaces.PlayerTeam, s.units, s.buildings, s);
            FirstMatchKits.ApplyFlareFog(s, FirstMatchRaces.PlayerTeam, w, h);
            if (FirstMatchTwoSeats.Human1(s))
            {
                FirstMatchVisibility.Recompute(s.twoSeats.fog1, w, h, FirstMatchRaces.ComputerTeam, s.units, s.buildings);
                FirstMatchKits.ApplyFlareFog(s, FirstMatchRaces.ComputerTeam, w, h);
            }
            FirstMatchWalls.RememberSeen(s); // AI-517
        }

        public static int Fog(MatchState s, int x, int y) => Fog(s, FirstMatchRaces.PlayerTeam, x, y);

        // AI-222: the fog of a human seat (seat 0 = humanVisibility, seat 1 in no-computer mode = twoSeats.fog1).
        public static int Fog(MatchState s, int team, int x, int y)
        { var t = Of(s); var cells = FirstMatchTwoSeats.FogOf(s, team); return t == null ? FirstMatchVisibility.At(cells, x, y) : FirstMatchVisibility.At(cells, t.Width, t.Height, x, y); }

        // Defend keeps its anchor cell in `cargo` as y * stride + x: 64 on first-land (unchanged), 1024 on a map (sides <= 512).
        public static int AnchorStride(MatchState s) => Of(s) == null ? 64 : 1024;
    }

    // AI-117b: loads maps by id through `TextSource` (Runtime installs a Resources reader, WebGL safe: no file access). Parsed once
    // per id and kept for the session. An id that is unknown or fails to parse gives null (LastError says why); the caller then plays first-land.
    // AI-219 (Q-P7): `Loaded` is the only process-wide map cache. A MapTerrain is a pure function of its map id (the file never changes),
    // so sharing it between matches cannot change a result; its internal memos only skip recomputation. Cache misses take a lock;
    // the rules run on one thread per process, and a per-match terrain would need no change to the rules (Of(s) is the only entry).
    public static class FirstMatchMaps
    {
        public const string ResourceFolder = "AshAndIronMaps/";
        public const string Practice = "practice";
        // AI-521: campaign maps load by their prefix. Known() and Selectable leave them out, so no menu, setting or room offers one.
        public static string CampaignPrefix => FirstMatchCampaigns.Human.MapPrefix;
        public static bool IsCampaign(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            foreach (var campaign in FirstMatchCampaigns.All())
                if (!string.IsNullOrEmpty(campaign.MapPrefix) && id.StartsWith(campaign.MapPrefix, StringComparison.Ordinal)) return true;
            return false;
        }
        // det-ok: Fixed map-id-to-resource lookup. Callers use key lookups.
        static readonly Dictionary<string, string> Files = new Dictionary<string, string>
        {
            [FirstMatchSettings.AshfordOriginal] = "ashford-classic.map", [FirstMatchSettings.AshfordExpanded] = "ashford-expanded.map", [FirstMatchSettings.PinewatchVale] = "pinewatch-vale.map",
            [FirstMatchSettings.IronbreakPass] = "ironbreak-pass.map", [FirstMatchSettings.TwinmereBasin] = "twinmere-basin.map"
        };
        // AI-162: menu names of the registered maps (Classic keeps its AI-143 name); null for an unknown id.
        public static string Name(string id) => id == FirstMatchSettings.AshfordOriginal ? "Ashford Crossing Classic" : id == FirstMatchSettings.AshfordExpanded ? "Ashford Crossing Expanded"
            : id == FirstMatchSettings.PinewatchVale ? "Pinewatch Vale" : id == FirstMatchSettings.IronbreakPass ? "Ironbreak Pass" : id == FirstMatchSettings.TwinmereBasin ? "Twinmere Basin" : null;
        // AI-162: the selectable land maps in menu order (First Land first); a Runtime selector cycles this list.
        // det-ok: Fixed menu order. Current callers only read the array.
        public static readonly string[] Selectable = { FirstMatchSettings.FirstLand, FirstMatchSettings.AshfordOriginal, FirstMatchSettings.AshfordExpanded, FirstMatchSettings.PinewatchVale, FirstMatchSettings.IronbreakPass, FirstMatchSettings.TwinmereBasin };
        // det-ok: Locked lookup of terrain by map id with fixed source bytes. Terrain computation runs on the simulation thread.
        static readonly Dictionary<string, MapTerrain> Loaded = new Dictionary<string, MapTerrain>();
        // det-ok: Map-load diagnostics for tools. Rules use the map lookup result.
        public static string LastError { get; private set; } = "";
        // AI-219 (Q-P6): the map text of a resource file name, or null when missing. The engine lives behind this seam (Runtime/FirstMatchMapSource.cs).
        // det-ok: Runtime installs a fixed file-to-text lookup before using maps. Replay and fixtures supply the same map bytes.
        public static Func<string, string> TextSource;

        public static bool Known(string id) => id != null && Files.ContainsKey(id);

        // AI-143: "" when the map loads and has two separate start bases on open ground (a skirmish can start on it), else the reason.
        public const string UnknownMap = "Choose one of the listed maps.", NeedsTwoBases = "That map needs two separate start bases.";
        public static string StartError(string id)
        {
            if (!Known(id)) return UnknownMap;
            var t = Get(id);
            return t == null ? "That map could not be loaded." : StartError(t.Map);
        }

        public static string StartError(FirstMatchMapData map) =>
            map != null && (map.HumanX != map.OrcX || map.HumanY != map.OrcY) && map.Walkable(map.HumanX, map.HumanY) && map.Walkable(map.OrcX, map.OrcY) ? "" : NeedsTwoBases;

        // det-ok: The most recently used successful lookup on this thread. Loaded maps are never replaced.
        [ThreadStatic] static (string Id, MapTerrain Terrain) lastLoaded;

        public static MapTerrain Get(string id)
        {
            if (id == null) return null;
            if (lastLoaded.Id == id) return lastLoaded.Terrain;
            MapTerrain terrain;
            lock (Loaded) terrain = GetLocked(id);
            if (terrain != null) lastLoaded = (id, terrain);
            return terrain;
        }

        static MapTerrain GetLocked(string id)
        {
            if (Loaded.TryGetValue(id, out var t)) return t;
            t = null;
            // Practice can load terrain without becoming a valid ordinary match setting.
            if (id == Practice || IsCampaign(id) || Files.TryGetValue(id, out _))
            {
                var file = Files.TryGetValue(id, out var known) ? known : id + ".map";
                if (TextSource == null) return null; // not installed yet: answer nothing and cache nothing
                var text = TextSource(file);
                if (text == null) LastError = "Map file missing for " + id + ".";
                else
                {
                    var parsed = FirstMatchMapData.Parse(text);
                    if (!parsed.Ok) LastError = parsed.Error;
                    else if (parsed.Map.Id != id) LastError = "Map file " + file + " holds " + parsed.Map.Id + ", not " + id + ".";
                    else t = new MapTerrain(parsed.Map);
                }
            }
            else LastError = "Unknown map " + id + ".";
            Loaded[id] = t; // a failure is cached too: the answer never changes within a session
            return t;
        }
    }

    // One loaded map's static terrain and its caches. Every answer is a pure function of the map, so the caches never change
    // a result (they may be dropped at any time). Seat 0 holds the west base (map "human" base), seat 1 the east (D-093-01).
    public sealed class MapTerrain
    {
        public const int FieldCacheLimit = 256, StepMemoLimit = 1 << 18;
        public readonly FirstMatchMapData Map;
        public readonly NavGrid Grid;
        public readonly FirstMatchNav Nav;
        public readonly int Width, Height;
        // det-ok: Fixed X offsets in terrain neighbor order.
        static readonly int[] DirX = { 0, -1, 1, 0, -1, 1, -1, 1 };
        // det-ok: Fixed Y offsets in terrain neighbor order.
        static readonly int[] DirY = { -1, 0, 0, 1, -1, -1, 1, 1 };
        // The shared base view's map-derived memos and route buffer have one simulation-thread owner.
        readonly Dictionary<int, int[]> fields = new Dictionary<int, int[]>();
        readonly Stack<int[]> unusedFields = new Stack<int[]>();
        readonly Queue<int> fieldOrder = new Queue<int>();
        readonly Queue<int> fieldFrontier = new Queue<int>();
        readonly Dictionary<long, int> steps = new Dictionary<long, int>();
        readonly List<Cell> route = new List<Cell>(256);
        readonly int[] deposits = new int[6]; // seat * 3 + resource -> cell index, -1 none
        readonly Dictionary<long, List<Cell>> buildSites = new Dictionary<long, List<Cell>>();

        public MapTerrain(FirstMatchMapData map) : this(map, NavGrid.FromMap(map)) { }

        // AI-123: a terrain over an explicit grid (the hostile-wall views of FirstMatchWalls; Map is null for a first-land view and is never read there).
        public MapTerrain(FirstMatchMapData map, NavGrid grid)
        {
            Map = map; Width = grid.Width; Height = grid.Height; Grid = grid; Nav = new FirstMatchNav(Grid);
            for (int i = 0; i < deposits.Length; i++) deposits[i] = -2; // -2 = not computed yet
        }

        // AI-123: this grid becomes `source` with the given cells (y * Width + x) closed; every cache is dropped.
        public void CloseCells(NavGrid source, List<int> cells)
        {
            Array.Copy(source.open, Grid.open, Grid.open.Length);
            foreach (var c in cells) Grid.open[c] = false;
            // det-ok: Every pooled buffer is overwritten before use. Buffer order is irrelevant.
            foreach (var field in fields.Values) unusedFields.Push(field);
            fields.Clear(); fieldOrder.Clear(); steps.Clear(); depositLists.Clear(); buildSites.Clear();
            for (int i = 0; i < deposits.Length; i++) deposits[i] = -2;
        }

        // AI-163a: the same map with only Water cells open (the ships' view). Built once, on first use.
        MapTerrain water;
        public MapTerrain Water
        {
            get
            {
                if (water != null) return water;
                var grid = new NavGrid(Width, Height);
                for (int y = 0; y < Height; y++) for (int x = 0; x < Width; x++) grid.open[y * Width + x] = Map.TileAt(x, y) == MapTile.Water;
                return water = new MapTerrain(Map, grid);
            }
        }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        public bool IsPassable(int x, int y) => Grid.IsOpen(x, y);
        public bool CanStep(int x, int y, int dx, int dy) =>
            IsPassable(x + dx, y + dy) && (dx == 0 || dy == 0 || (IsPassable(x + dx, y) && IsPassable(x, y + dy)));

        public void Base(int team, out int x, out int y)
        { if (team == FirstMatchRaces.PlayerTeam) { x = Map.HumanX; y = Map.HumanY; } else { x = Map.OrcX; y = Map.OrcY; } }

        // AI-036 rule on this grid: breadth-first steps (8-connected, no corner cutting); the goal itself may be impassable.
        public int Distance(int x, int y, int tx, int ty)
        {
            if (!InBounds(x, y)) return -1;
            if (!IsPassable(x, y))
                return x == Math.Clamp(tx, 0, Width - 1) && y == Math.Clamp(ty, 0, Height - 1) ? 0 : -1;
            return Field(tx, ty)[y * Width + x];
        }

        // Open endpoints are symmetric. A blocked endpoint can only be the goal,
        // so keep the original direction for those queries.
        internal int DistanceFrom(int x, int y, int tx, int ty)
        {
            if (IsPassable(x, y) && IsPassable(tx, ty))
            {
                if (fields.TryGetValue(ty * Width + tx, out var cached)) return cached[y * Width + x];
                return Field(x, y)[ty * Width + tx];
            }
            return Distance(x, y, tx, ty);
        }

        // One movement step toward (tx,ty). The AI-137 route's first cell when it is free; otherwise the AI-036 fallback: the
        // free neighbour with the lowest breadth-first distance, which must be lower than the current one (else stay).
        public Cell NextStep(int x, int y, int tx, int ty, Func<int, int, bool> blocked)
        {
            if (x == tx && y == ty) return new Cell(x, y);
            tx = Math.Clamp(tx, 0, Width - 1); ty = Math.Clamp(ty, 0, Height - 1);
            bool openGoal = IsPassable(tx, ty);
            // A successful route to an open goal already proves that its first step
            // has a finite distance. Build the breadth-first field only for fallback.
            if (Map != null && openGoal && RouteStep(x, y, tx, ty, -1, out int rx, out int ry) &&
                (blocked == null || !blocked(rx, ry))) return new Cell(rx, ry);
            var field = Field(tx, ty);
            int current = InBounds(x, y) ? field[y * Width + x] : -1;
            if (Map != null && !openGoal && RouteStep(x, y, tx, ty, current, out int sx, out int sy) && field[sy * Width + sx] >= 0 && (blocked == null || !blocked(sx, sy)))
                return new Cell(sx, sy);
            int best = -1, bestX = x, bestY = y;
            int gx = Math.Sign(tx - x), gy = Math.Sign(ty - y);
            for (int i = -1; i < 8; i++)
            {
                int dx = i < 0 ? gx : DirX[i], dy = i < 0 ? gy : DirY[i];
                if ((dx == 0 && dy == 0) || !CanStep(x, y, dx, dy)) continue;
                int nx = x + dx, ny = y + dy, d = field[ny * Width + nx];
                if (d < 0 || (blocked != null && blocked(nx, ny))) continue;
                if (best < 0 || d < best) { best = d; bestX = nx; bestY = ny; }
            }
            if (best < 0 || (current >= 0 && best >= current)) return new Cell(x, y);
            return new Cell(bestX, bestY);
        }

        // The first cell of the AI-137 route (memoised per start and goal). A blocked goal (a deposit, forest or rock cell) routes
        // to the open cell beside it that FirstMatchNav.NearestOpen ranks first; a unit already beside it has no route step.
        bool RouteStep(int x, int y, int tx, int ty, int current, out int sx, out int sy)
        {
            sx = x; sy = y;
            if (!InBounds(x, y) || !IsPassable(x, y)) return false;
            if (!IsPassable(tx, ty))
            {
                if (current >= 0 && current <= 1) return false;
                if (!Nav.NearestOpen(tx, ty, x, y, 1, out var open)) return false;
                tx = open.x; ty = open.y;
                if (tx == x && ty == y) return false;
            }
            long key = (long)(y * Width + x) * (Width * Height) + ty * Width + tx;
            if (!steps.TryGetValue(key, out int next))
            {
                next = Nav.FindPath(x, y, tx, ty, route) == NavResult.Found ? route[0].y * Width + route[0].x : -1;
                if (steps.Count >= StepMemoLimit) steps.Clear();
                steps[key] = next;
            }
            if (next < 0) return false;
            sx = next % Width; sy = next / Width;
            return true;
        }

        int[] Field(int tx, int ty)
        {
            tx = Math.Clamp(tx, 0, Width - 1); ty = Math.Clamp(ty, 0, Height - 1);
            int key = ty * Width + tx;
            if (fields.TryGetValue(key, out var field)) return field;
            if (fields.Count >= FieldCacheLimit)
            {
                int oldest = fieldOrder.Dequeue();
                field = fields[oldest];
                fields.Remove(oldest);
            }
            else field = unusedFields.Count > 0 ? unusedFields.Pop() : new int[Width * Height];
            Array.Fill(field, -1);
            var open = Grid.open;
            field[key] = 0;
            fieldFrontier.Enqueue(key);
            while (fieldFrontier.Count > 0)
            {
                int cell = fieldFrontier.Dequeue(), cx = cell % Width, cy = cell / Width;
                int distance = field[cell] + 1;
                // Only the seed may be blocked. Every cell added to the frontier is open.
                for (int i = 0; i < DirX.Length; i++)
                {
                    int dx = DirX[i], dy = DirY[i], nx = cx - dx, ny = cy - dy;
                    if (!InBounds(nx, ny)) continue;
                    int neighbor = ny * Width + nx;
                    if (field[neighbor] >= 0 || !open[neighbor]) continue;
                    if (dx != 0 && dy != 0 && (!open[neighbor + dx] || !open[neighbor + dy * Width])) continue;
                    field[neighbor] = distance;
                    fieldFrontier.Enqueue(neighbor);
                }
            }
            fields.Add(key, field);
            fieldOrder.Enqueue(key);
            return field;
        }

        // The deposit a seat works for a resource (0 gold, 1 wood, 2 stone): the map deposit (mine or quarry; for wood a forest
        // tile) nearest the seat's base by squared distance, ties by lower y then x, that a worker can reach from the base.
        // Phaser sorts gatherSites by distance to home (computer.ts:101). False when the map has none.
        public bool Deposit(int team, int resource, out int x, out int y)
        {
            int slot = (team == FirstMatchRaces.PlayerTeam ? 0 : 3) + Math.Clamp(resource, 0, 2);
            if (deposits[slot] == -2) deposits[slot] = FindDeposit(team, Math.Clamp(resource, 0, 2));
            x = deposits[slot] < 0 ? 0 : deposits[slot] % Width; y = deposits[slot] < 0 ? 0 : deposits[slot] / Width;
            return deposits[slot] >= 0;
        }

        // AI-118: the seat's reachable deposits for a resource in Deposit() order (the first equals Deposit), as cells y * Width + x,
        // at most DepositCandidates (the nearest trees for wood). Cached; finite stock and worker limits pick among them.
        public const int DepositCandidates = 8;
        readonly Dictionary<int, int[]> depositLists = new Dictionary<int, int[]>();
        public int[] DepositCells(int team, int resource)
        {
            resource = Math.Clamp(resource, 0, 2); int slot = (team == FirstMatchRaces.PlayerTeam ? 0 : 3) + resource;
            if (depositLists.TryGetValue(slot, out var known)) return known;
            Base(team, out int bx, out int by);
            var tile = resource == 0 ? MapTile.Mine : resource == 1 ? MapTile.Forest : MapTile.Quarry;
            var keys = new List<long>();
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                if (Map.TileAt(x, y) != tile) continue;
                long d = (long)(x - bx) * (x - bx) + (long)(y - by) * (y - by); keys.Add((d << 20) | (long)Turned(team, x, y));
            }
            keys.Sort(); var cells = new List<int>();
            foreach (var key in keys)
            {
                int packed = Turned(team, (int)(key & 1023), (int)((key >> 10) & 1023)), x = packed & 1023, y = packed >> 10;
                if (Distance(bx, by, x, y) < 0) continue;
                cells.Add(y * Width + x); if (cells.Count == DepositCandidates) break;
            }
            return depositLists[slot] = cells.ToArray();
        }

        // AI-408: y * 1024 + x in the seat's frame (the point mirror for the east seat), so both seats break equal distances alike. Its own inverse.
        int Turned(int team, int x, int y) => team == FirstMatchRaces.PlayerTeam ? (y << 10) | x : ((Height - 1 - y) << 10) | (Width - 1 - x);

        int FindDeposit(int team, int resource)
        {
            Base(team, out int bx, out int by);
            var tile = resource == 0 ? MapTile.Mine : resource == 1 ? MapTile.Forest : MapTile.Quarry;
            int best = -1; long bestKey = long.MaxValue;
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                if (Map.TileAt(x, y) != tile) continue;
                long d = (long)(x - bx) * (x - bx) + (long)(y - by) * (y - by), key = (d << 20) | (long)Turned(team, x, y);
                if (key >= bestKey || Distance(bx, by, x, y) < 0) continue;
                bestKey = key; best = y * Width + x;
            }
            return best;
        }

        // Computer build sites (Phaser computer.ts:21-28 and :103-106): passable cells 3..9 cells from the seat's base, nearest
        // first to base + offset * direction (+1 west seat, -1 east seat), ties by lower y then x. Static; the caller skips occupied
        // ones. AI-135: one list per offset (Barracks 6,2; Farm 4,4; Range 6,-3); BuildSites(team) is the Barracks list.
        public const int BarracksOffsetX = 6, BarracksOffsetY = 2, SiteMinCells = 3, SiteMaxCells = 9;
        public IReadOnlyList<Cell> BuildSites(int team) => BuildSites(team, BarracksOffsetX, BarracksOffsetY);
        public IReadOnlyList<Cell> BuildSites(int team, int ox, int oy)
        {
            int seat = team == FirstMatchRaces.PlayerTeam ? 0 : 1;
            long cache = ((long)seat << 40) | ((long)(ox + 512) << 20) | (long)(oy + 512);
            if (buildSites.TryGetValue(cache, out var known)) return known;
            Base(team, out int bx, out int by);
            int dir = seat == 0 ? 1 : -1, px = bx + ox * dir, py = by + oy * dir;
            var keys = new List<long>(); var cells = new List<Cell>();
            for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int d = (x - bx) * (x - bx) + (y - by) * (y - by);
                if (!IsPassable(x, y) || d < SiteMinCells * SiteMinCells || d > SiteMaxCells * SiteMaxCells || Distance(bx, by, x, y) < 0) continue;
                long key = ((long)((x - px) * (x - px) + (y - py) * (y - py)) << 20) | ((long)y << 10) | (long)x;
                int at = keys.BinarySearch(key); if (at < 0) at = ~at;
                keys.Insert(at, key); cells.Insert(at, new Cell(x, y));
            }
            return buildSites[cache] = cells;
        }
    }
}

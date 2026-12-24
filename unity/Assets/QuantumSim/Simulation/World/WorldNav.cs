// AI-237: terrain queries of the world, a port of the oracle's FirstMatchTerrain / MapTerrain / FirstMatchPath / FirstMatchNav for the six maps of MapTables
// (P0-equal to the oracle maps, AI-234). All answers are pure functions of the map, so the memo caches (distance fields, route steps, deposit lists) only skip
// recomputation and live outside the Frame; a lock guards them (several simulations may run in one process). Hops, as the oracle (AI-262 ruling 1): the breadth-first
// field counts every one of the 8 steps as 1, with the no-corner-cutting rule. First Land answers by the breadth-first field alone (FirstMatchPath); every other
// map takes the AI-137 route (A* with 1000/1414 costs, FirstMatchNav) as the step when that cell is free, and falls back to the breadth-first rule otherwise
// (MapTerrain.NextStep). NOTE for the AI-235 wrapper owner: the oracle really wires FirstMatchNav into movement on the file maps; AI-262 ruling 1 says it does not.
// AI-235 will replace the field part of this class (shared flow fields); the route step has to keep matching the oracle for P1 parity on the file maps.
namespace Quantum
{
    using System;
    using System.Collections.Generic;
    using AshAndIron.NavCore;
    using AshAndIron.QuantumData;

    public sealed class WorldNav
    {
        public static readonly string[] MapIds = { "first-land", "ashford-original", "ashford-expanded", "pinewatch-vale", "ironbreak-pass", "twinmere-basin" };
        static readonly WorldNav[] cache = new WorldNav[MapIds.Length];
        public const int DepositCandidates = 8, StepMemoLimit = 1 << 18, FieldCacheLimit = 256;

        // The map index of an id; an unknown id plays First Land, as the oracle's settings resolution does.
        public static int IndexOf(string id) { for (int i = 0; i < MapIds.Length; i++) if (MapIds[i] == id) return i; return 0; }
        public static WorldNav Get(int index) { lock (cache) return cache[index] ?? (cache[index] = new WorldNav(index)); }

        static readonly int[] DirX = { 0, -1, 1, 0, -1, 1, -1, 1 };
        static readonly int[] DirY = { -1, 0, 0, 1, -1, -1, 1, 1 };
        static readonly int[] RouteX = { 1, -1, 0, 0, 1, -1, 1, -1 };   // FirstMatchNav neighbour order: E, W, S, N, SE, NW, NE, SW
        static readonly int[] RouteY = { 0, 0, 1, -1, 1, -1, -1, 1 };
        const int Straight = 1000, Diagonal = 1414;

        public static long RouteTicks, RouteCalls; // AI-239: bench diagnostics (time in the oracle route step, calls)
        public readonly int Index, W, H;
        public readonly TerrainMap Map;
        public readonly bool Route; // false only for First Land
        readonly bool[] open;
        readonly int travelClass;
        WorldNav water;
        readonly Dictionary<int, int[]> fields = new Dictionary<int, int[]>();
        readonly Dictionary<long, int> steps = new Dictionary<long, int>();
        readonly int[][] depositLists = new int[6][];
        readonly int[] first = new int[6];
        // A* scratch (FirstMatchNav buffers)
        readonly int[] g, f, h, parent, seen, closed, heap, heapPos;
        int generation, heapCount;

        WorldNav(int index, List<int> closedCells = null, int travelClass = NavWorld.Land)
        {
            Index = index; Map = MapTables.Get(MapIds[index]); W = Map.Width; H = Map.Height;
            this.travelClass = travelClass;
            // First Land uses the same A* route step as file maps while its hostile-wall view is active.
            Route = index != 0 || closedCells != null;
            open = new bool[W * H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) open[y * W + x] = travelClass == NavWorld.Water ? Map.IsWater(x, y) : Map.IsLand(x, y);
            if (closedCells != null) foreach (int cell in closedCells) open[cell] = false;
            int n = W * H; g = new int[n]; f = new int[n]; h = new int[n]; parent = new int[n]; seen = new int[n]; closed = new int[n]; heap = new int[n]; heapPos = new int[n];
            for (int i = 0; i < first.Length; i++) first[i] = -2;
        }

        internal WorldNav WithClosedCells(List<int> cells) => new WorldNav(Index, cells); // AI-242
        internal WorldNav Water { get { lock (this) return water ?? (water = new WorldNav(Index, travelClass: NavWorld.Water)); } }

        public bool InBounds(int x, int y) => x >= 0 && y >= 0 && x < W && y < H;
        public bool Passable(int x, int y) => InBounds(x, y) && open[y * W + x];
        bool CanStep(int x, int y, int dx, int dy) => Passable(x + dx, y + dy) && (dx == 0 || dy == 0 || (Passable(x + dx, y) && Passable(x, y + dy)));

        public void Base(int team, out int x, out int y) { var p = team == 0 ? Map.Seat0 : Map.Seat1; x = p.X; y = p.Y; }

        // 0 gold, 1 wood, 2 stone for a Mine, Forest or Quarry tile of a loaded map (FirstMatchDeposits.TileResource); -1 on First Land and for any other cell.
        public int TileResource(int x, int y)
        {
            if (!Route || !InBounds(x, y)) return -1;
            var t = Map.TileAt(x, y);
            return t == TerrainTile.Mine ? 0 : t == TerrainTile.Forest ? 1 : t == TerrainTile.Quarry ? 2 : -1;
        }

        // ---- routing: the shared hop flow fields of AI-235b (NavWorld, keyed by goal, class and NavHash), never a per-unit search ----------------
        // Hops from (x, y) to the goal for the land class (the AI-036 rule: 8-connected, no corner cutting, the goal itself may be impassable), -1 when unreachable.
        // The caller must have run NavWorld.Begin for this map this tick (WorldSim does at the start of every Update).
        public int Distance(int x, int y, int tx, int ty)
        {
            if (!InBounds(x, y)) return -1;
            return NavWorld.Field(Math.Clamp(tx, 0, W - 1), Math.Clamp(ty, 0, H - 1), travelClass).CostAt(x, y);
        }

        // AI-240: choosing an Explore goal reads public terrain only. The returned field is immutable.
        internal int[] ExploreDistances(int x, int y)
        {
            lock (this) return Field(x, y);
        }

        // Static terrain only (no units, no buildings), used once per map to order the deposit lists. Not a routing path.
        int[] Field(int tx, int ty)
        {
            tx = Math.Clamp(tx, 0, W - 1); ty = Math.Clamp(ty, 0, H - 1);
            int key = ty * W + tx;
            if (fields.TryGetValue(key, out var field)) return field;
            field = new int[W * H];
            for (int i = 0; i < field.Length; i++) field[i] = -1;
            var queue = new int[W * H]; int head = 0, tail = 0;
            field[key] = 0; queue[tail++] = key;
            while (head < tail)
            {
                int cell = queue[head++], cx = cell % W, cy = cell / W;
                for (int i = 0; i < 8; i++)
                {
                    int nx = cx - DirX[i], ny = cy - DirY[i];
                    if (!InBounds(nx, ny) || field[ny * W + nx] >= 0) continue;
                    if (!Passable(nx, ny)) continue;
                    if (cell != key && !Passable(cx, cy)) continue;
                    if (DirX[i] != 0 && DirY[i] != 0 && (!Passable(nx + DirX[i], ny) || !Passable(nx, ny + DirY[i]))) continue;
                    field[ny * W + nx] = field[cell] + 1; queue[tail++] = ny * W + nx;
                }
            }
            if (fields.Count >= FieldCacheLimit) fields.Clear();
            fields[key] = field;
            return field;
        }

        // ---- one movement step ----------------------------------------------------------------------------------------------------------------
        // The flow field step (direct diagonal first, then N, W, E, S, NW, NE, SW, SE; the strictly lowest free neighbour wins and must beat the current cell,
        // else stay). On a loaded map the AI-137 route's first cell is taken first when it is free (MapTerrain.NextStep).
        public void NextStep<T>(BlockerLayer layer, int x, int y, int tx, int ty, T blocked, out int ox, out int oy) where T : struct, ICellFilter
        {
            ox = x; oy = y;
            if (x == tx && y == ty) return;
            if (Route) { tx = Math.Clamp(tx, 0, W - 1); ty = Math.Clamp(ty, 0, H - 1); }
            var field = NavWorld.Field(tx, ty, travelClass);
            if (Route && !NavWorld.IsSkirmish) // AI-248a: the real flag; Skirmish routes on the shared hop field alone (the A* route step stays for Oracle)
            {
                int current = field.CostAt(x, y);
                bool routed; int sx, sy;
                long t0 = System.Diagnostics.Stopwatch.GetTimestamp(); // AI-239: diagnostic only (bench), never read by a rule
                lock (this) routed = RouteStep(x, y, tx, ty, current, out sx, out sy);
                RouteTicks += System.Diagnostics.Stopwatch.GetTimestamp() - t0; RouteCalls++;
                if (routed && field.CostAt(sx, sy) >= 0 && !blocked.Blocked(sx, sy)) { ox = sx; oy = sy; return; }
            }
            field.NextStep(layer, x, y, blocked, out ox, out oy);
        }

        bool RouteStep(int x, int y, int tx, int ty, int current, out int sx, out int sy)
        {
            sx = x; sy = y;
            if (!InBounds(x, y) || !Passable(x, y)) return false;
            if (!Passable(tx, ty))
            {
                if (current >= 0 && current <= 1) return false;
                if (!NearestOpen(tx, ty, x, y, 1, out int ox, out int oy)) return false;
                tx = ox; ty = oy;
                if (tx == x && ty == y) return false;
            }
            long key = (long)(y * W + x) * (W * H) + ty * W + tx;
            if (!steps.TryGetValue(key, out int next))
            {
                next = FindFirstCell(x, y, tx, ty);
                if (steps.Count >= StepMemoLimit) steps.Clear();
                steps[key] = next;
            }
            if (next < 0) return false;
            sx = next % W; sy = next / W;
            return true;
        }

        // FirstMatchNav.NearestOpen: the open cell within `radius` closest to the target, then closest to the start, then lowest cell index.
        bool NearestOpen(int targetX, int targetY, int startX, int startY, int radius, out int cx, out int cy)
        {
            cx = targetX; cy = targetY; int best = -1, bestTarget = 0, bestStart = 0;
            for (int y = targetY - radius; y <= targetY + radius; y++)
                for (int x = targetX - radius; x <= targetX + radius; x++)
                {
                    if (!Passable(x, y)) continue;
                    int dt = (x - targetX) * (x - targetX) + (y - targetY) * (y - targetY), ds = (x - startX) * (x - startX) + (y - startY) * (y - startY);
                    if (best >= 0 && (dt > bestTarget || (dt == bestTarget && ds >= bestStart))) continue;
                    best = y * W + x; bestTarget = dt; bestStart = ds;
                }
            if (best < 0) return false;
            cx = best % W; cy = best / W; return true;
        }

        static int Heuristic(int dx, int dy)
        {
            dx = Math.Abs(dx); dy = Math.Abs(dy);
            return dx > dy ? Straight * dx + (Diagonal - Straight) * dy : Straight * dy + (Diagonal - Straight) * dx;
        }

        // FirstMatchNav.FindPath, returning only the first cell after the start (cell index) or -1 (start or target blocked, already there, no route).
        int FindFirstCell(int startX, int startY, int targetX, int targetY)
        {
            if (!Passable(startX, startY) || !Passable(targetX, targetY) || (startX == targetX && startY == targetY)) return -1;
            if (generation == int.MaxValue) { Array.Clear(seen, 0, seen.Length); Array.Clear(closed, 0, closed.Length); generation = 0; }
            generation++; heapCount = 0;
            int source = startY * W + startX, goal = targetY * W + targetX;
            Open(source, 0, -1, targetX, targetY);
            while (heapCount > 0)
            {
                int current = Pop();
                closed[current] = generation;
                if (current == goal)
                {
                    int id = goal; while (parent[id] != source) id = parent[id];
                    return id;
                }
                int x = current % W, y = current / W;
                for (int i = 0; i < 8; i++)
                {
                    int dx = RouteX[i], dy = RouteY[i], nx = x + dx, ny = y + dy;
                    if ((uint)nx >= (uint)W || (uint)ny >= (uint)H) continue;
                    int next = ny * W + nx;
                    if (!open[next] || (dx != 0 && dy != 0 && (!open[y * W + nx] || !open[ny * W + x]))) continue;
                    if (closed[next] == generation) continue;
                    int cost = g[current] + (dx != 0 && dy != 0 ? Diagonal : Straight);
                    if (seen[next] == generation && cost >= g[next]) continue;
                    Open(next, cost, current, targetX, targetY);
                }
            }
            return -1;
        }

        void Open(int id, int cost, int from, int targetX, int targetY)
        {
            if (seen[id] != generation) { seen[id] = generation; h[id] = Heuristic(targetX - id % W, targetY - id / W); heapPos[id] = -1; }
            g[id] = cost; f[id] = cost + h[id]; parent[id] = from;
            if (heapPos[id] < 0) { heapPos[id] = heapCount; heap[heapCount++] = id; }
            Up(heapPos[id]);
        }

        bool Before(int a, int b) => f[a] != f[b] ? f[a] < f[b] : h[a] != h[b] ? h[a] < h[b] : a < b;

        int Pop()
        {
            int top = heap[0]; heapPos[top] = -1;
            if (--heapCount > 0) { heap[0] = heap[heapCount]; heapPos[heap[0]] = 0; Down(0); }
            return top;
        }

        void Up(int i)
        {
            int id = heap[i];
            while (i > 0) { int p = (i - 1) >> 1; if (!Before(id, heap[p])) break; heap[i] = heap[p]; heapPos[heap[i]] = i; i = p; }
            heap[i] = id; heapPos[id] = i;
        }

        void Down(int i)
        {
            int id = heap[i];
            while (true)
            {
                int c = i * 2 + 1; if (c >= heapCount) break;
                if (c + 1 < heapCount && Before(heap[c + 1], heap[c])) c++;
                if (!Before(heap[c], id)) break;
                heap[i] = heap[c]; heapPos[heap[i]] = i; i = c;
            }
            heap[i] = id; heapPos[id] = i;
        }

        // ---- deposits -------------------------------------------------------------------------------------------------------------------------
        // First Land keeps its fixed cells (FirstMatchSimulation.DepositFor); a loaded map lists the seat's reachable deposits nearest the base first (MapTerrain.DepositCells),
        // at most DepositCandidates. Cells as y * W + x.
        public int[] DepositCells(int team, int resource)
        {
            resource = Math.Clamp(resource, 0, 2); int slot = (team == 0 ? 0 : 3) + resource;
            lock (this)
            {
                if (depositLists[slot] != null) return depositLists[slot];
                if (!Route)
                {
                    FixedDeposit(team, resource, out int fx, out int fy);
                    return depositLists[slot] = new[] { fy * W + fx };
                }
                Base(team, out int bx, out int by);
                var tile = resource == 0 ? TerrainTile.Mine : resource == 1 ? TerrainTile.Forest : TerrainTile.Quarry;
                var keys = new List<long>();
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        if (Map.TileAt(x, y) != tile) continue;
                        long d = (long)(x - bx) * (x - bx) + (long)(y - by) * (y - by); keys.Add((d << 20) | (long)Turned(team, x, y));
                    }
                keys.Sort(); var cells = new List<int>();
                foreach (var key in keys)
                {
                    int packed = Turned(team, (int)(key & 1023), (int)((key >> 10) & 1023)), x = packed & 1023, y = packed >> 10;
                    if (Field(x, y)[by * W + bx] < 0) continue;
                    cells.Add(y * W + x); if (cells.Count == DepositCandidates) break;
                }
                return depositLists[slot] = cells.ToArray();
            }
        }

        // The seat's own deposit cell (FirstMatchSimulation.DepositFor): the nearest reachable deposit, or the fixed First Land cell.
        public void DepositFor(int team, int resource, out int gx, out int gy)
        {
            resource = Math.Clamp(resource, 0, 2);
            if (!Route) { FixedDeposit(team, resource, out gx, out gy); return; }
            var cells = DepositCells(team, resource);
            if (cells.Length > 0) { gx = cells[0] % W; gy = cells[0] / W; return; }
            FixedDeposit(team, resource, out gx, out gy); // the oracle's fallback when a map has none
        }

        // AI-408 (MapTerrain.Turned): y * 1024 + x in the seat's frame, so both seats break equal deposit distances alike. Its own inverse.
        int Turned(int team, int x, int y) => team == 0 ? (y << 10) | x : ((H - 1 - y) << 10) | (W - 1 - x);

        static void FixedDeposit(int team, int resource, out int gx, out int gy)
        {
            gx = team == 0 ? (resource == 2 ? 9 : 2) : (resource == 2 ? 26 : 33);
            gy = resource == 0 ? 9 : resource == 1 ? 17 : 18;
        }
    }
}

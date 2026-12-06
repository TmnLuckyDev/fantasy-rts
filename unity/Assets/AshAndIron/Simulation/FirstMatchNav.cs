using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game.Rules
{
    // AI-137: deterministic grid pathfinding library for loaded maps (Phaser src/server/navigation.ts findPath, radius 0).
    // Not wired into movement yet (AI-117b). Pure integers: straight step 1000, diagonal 1414, octile heuristic,
    // 8-connected with no corner cutting, a fixed neighbour order and a total open-list order (f, then h, then cell
    // index), so the same grid and query always give the same cells. Buffers are reused: no allocation per query.
    public enum NavResult { Found, AlreadyThere, StartBlocked, TargetBlocked, NoRoute }

    [Serializable]
    public class NavGridData { public int width; public int height; public string cells; }

    public sealed class NavGrid
    {
        public readonly int Width, Height;
        internal readonly bool[] open;

        public NavGrid(int width, int height)
        {
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width));
            Width = width; Height = height; open = new bool[width * height];
        }

        // Rows top to bottom; '.' is walkable, anything else is blocked.
        public static NavGrid FromRows(params string[] rows)
        {
            var grid = new NavGrid(rows[0].Length, rows.Length);
            for (int y = 0; y < rows.Length; y++)
            {
                if (rows[y].Length != grid.Width) throw new ArgumentException("ragged row " + y);
                for (int x = 0; x < grid.Width; x++) grid.open[y * grid.Width + x] = rows[y][x] == '.';
            }
            return grid;
        }

        // AI-117a map data: grass, road and bridge are walkable (Phaser isWalkable); everything else blocks.
        public static NavGrid FromMap(FirstMatchMapData map)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            var grid = new NavGrid(map.Width, map.Height);
            for (int y = 0; y < map.Height; y++) for (int x = 0; x < map.Width; x++) grid.open[y * map.Width + x] = map.Walkable(x, y);
            return grid;
        }

        public bool InRange(int x, int y) => x >= 0 && y >= 0 && x < Width && y < Height;
        public bool IsOpen(int x, int y) => InRange(x, y) && open[y * Width + x];
        public void SetOpen(int x, int y, bool value) { if (InRange(x, y)) open[y * Width + x] = value; }

        // Phaser findPath: a diagonal step also needs both orthogonal corner cells open.
        public bool CanStep(int x, int y, int dx, int dy) =>
            IsOpen(x + dx, y + dy) && (dx == 0 || dy == 0 || (IsOpen(x + dx, y) && IsOpen(x, y + dy)));

        public NavGridData ToData()
        {
            var chars = new char[open.Length];
            for (int i = 0; i < open.Length; i++) chars[i] = open[i] ? '.' : '#';
            return new NavGridData { width = Width, height = Height, cells = new string(chars) };
        }

        // Returns null for a damaged record instead of guessing a grid.
        public static NavGrid FromData(NavGridData data)
        {
            if (data == null || data.width < 1 || data.height < 1 || data.cells == null || data.cells.Length != data.width * data.height) return null;
            var grid = new NavGrid(data.width, data.height);
            for (int i = 0; i < grid.open.Length; i++) grid.open[i] = data.cells[i] == '.';
            return grid;
        }

        public string ToJson() => JsonUtility.ToJson(ToData());
        public static NavGrid FromJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            try { return FromData(JsonUtility.FromJson<NavGridData>(json)); } catch (ArgumentException) { return null; }
        }
    }

    public sealed class FirstMatchNav
    {
        public const int StraightCost = 1000, DiagonalCost = 1414;
        public const string NoPathNotice = "No path to that spot.";
        // Phaser navigation.ts step order: E, W, S, N, SE, NW, NE, SW (y grows downward).
        static readonly int[] DirX = { 1, -1, 0, 0, 1, -1, 1, -1 };
        static readonly int[] DirY = { 0, 0, 1, -1, 1, -1, -1, 1 };

        public readonly NavGrid Grid;
        readonly int[] g, f, h, parent, seen, closed, heap, heapPos;
        int generation, heapCount;

        public int LastCost { get; private set; }
        public int LastExpanded { get; private set; }

        public FirstMatchNav(NavGrid grid)
        {
            Grid = grid ?? throw new ArgumentNullException(nameof(grid));
            int n = grid.Width * grid.Height;
            g = new int[n]; f = new int[n]; h = new int[n]; parent = new int[n];
            seen = new int[n]; closed = new int[n]; heap = new int[n]; heapPos = new int[n];
        }

        // Exact cost on open ground, so admissible and consistent.
        public static int Heuristic(int dx, int dy)
        {
            dx = Math.Abs(dx); dy = Math.Abs(dy);
            return dx > dy ? StraightCost * dx + (DiagonalCost - StraightCost) * dy : StraightCost * dy + (DiagonalCost - StraightCost) * dx;
        }

        // Fills `path` with the cells after the start up to and including the target (Phaser order). Any result other
        // than Found leaves `path` empty; the caller keeps the unit still and may show NoPathNotice.
        public NavResult FindPath(int startX, int startY, int targetX, int targetY, List<Vector2Int> path)
        {
            path.Clear(); LastCost = 0; LastExpanded = 0;
            if (!Grid.IsOpen(startX, startY)) return NavResult.StartBlocked;
            if (!Grid.IsOpen(targetX, targetY)) return NavResult.TargetBlocked;
            if (startX == targetX && startY == targetY) return NavResult.AlreadyThere;
            if (generation == int.MaxValue) { Array.Clear(seen, 0, seen.Length); Array.Clear(closed, 0, closed.Length); generation = 0; }
            generation++; heapCount = 0;
            int w = Grid.Width, rows = Grid.Height, source = startY * w + startX, goal = targetY * w + targetX;
            var open = Grid.open;
            Open(source, 0, -1, targetX, targetY);
            while (heapCount > 0)
            {
                int current = Pop();
                closed[current] = generation; LastExpanded++;
                if (current == goal)
                {
                    LastCost = g[goal];
                    for (int id = goal; id != source; id = parent[id]) path.Add(new Vector2Int(id % w, id / w));
                    path.Reverse();
                    return NavResult.Found;
                }
                int x = current % w, y = current / w;
                for (int i = 0; i < 8; i++)
                {
                    int dx = DirX[i], dy = DirY[i], nx = x + dx, ny = y + dy;
                    // Inline NavGrid.CanStep (same rule, no calls in the hot loop).
                    if ((uint)nx >= (uint)w || (uint)ny >= (uint)rows) continue;
                    int next = ny * w + nx;
                    if (!open[next] || (dx != 0 && dy != 0 && (!open[y * w + nx] || !open[ny * w + x]))) continue;
                    if (closed[next] == generation) continue;
                    int cost = g[current] + (dx != 0 && dy != 0 ? DiagonalCost : StraightCost);
                    if (seen[next] == generation && cost >= g[next]) continue;
                    Open(next, cost, current, targetX, targetY);
                }
            }
            return NavResult.NoRoute;
        }

        // Caller helper for a tap on a blocked cell (Phaser candidate rule): the open cell within `radius` closest to the
        // target, then closest to the start, then lowest cell index. False when none is open.
        public bool NearestOpen(int targetX, int targetY, int startX, int startY, int radius, out Vector2Int cell)
        {
            cell = new Vector2Int(targetX, targetY);
            int best = -1, bestTarget = 0, bestStart = 0;
            for (int y = targetY - radius; y <= targetY + radius; y++)
                for (int x = targetX - radius; x <= targetX + radius; x++)
                {
                    if (!Grid.IsOpen(x, y)) continue;
                    int dt = (x - targetX) * (x - targetX) + (y - targetY) * (y - targetY);
                    int ds = (x - startX) * (x - startX) + (y - startY) * (y - startY);
                    if (best >= 0 && (dt > bestTarget || (dt == bestTarget && ds >= bestStart))) continue;
                    best = y * Grid.Width + x; bestTarget = dt; bestStart = ds;
                }
            if (best < 0) return false;
            cell = new Vector2Int(best % Grid.Width, best / Grid.Width);
            return true;
        }

        void Open(int id, int cost, int from, int targetX, int targetY)
        {
            int w = Grid.Width;
            if (seen[id] != generation) { seen[id] = generation; h[id] = Heuristic(targetX - id % w, targetY - id / w); heapPos[id] = -1; }
            g[id] = cost; f[id] = cost + h[id]; parent[id] = from;
            if (heapPos[id] < 0) { heapPos[id] = heapCount; heap[heapCount++] = id; }
            Up(heapPos[id]);
        }

        // Total order: lower f, then lower h (nearer the goal), then lower cell index.
        bool Before(int a, int b) => f[a] != f[b] ? f[a] < f[b] : h[a] != h[b] ? h[a] < h[b] : a < b;

        int Pop()
        {
            int top = heap[0];
            heapPos[top] = -1;
            if (--heapCount > 0) { heap[0] = heap[heapCount]; heapPos[heap[0]] = 0; Down(0); }
            return top;
        }

        void Up(int i)
        {
            int id = heap[i];
            while (i > 0)
            {
                int p = (i - 1) >> 1;
                if (!Before(id, heap[p])) break;
                heap[i] = heap[p]; heapPos[heap[i]] = i; i = p;
            }
            heap[i] = id; heapPos[id] = i;
        }

        void Down(int i)
        {
            int id = heap[i];
            while (true)
            {
                int c = i * 2 + 1;
                if (c >= heapCount) break;
                if (c + 1 < heapCount && Before(heap[c + 1], heap[c])) c++;
                if (!Before(heap[c], id)) break;
                heap[i] = heap[c]; heapPos[heap[i]] = i; i = c;
            }
            heap[i] = id; heapPos[id] = i;
        }
    }
}

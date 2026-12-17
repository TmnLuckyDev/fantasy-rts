using System;

namespace AshAndIron.NavCore
{
    public readonly struct NavCosts
    {
        public readonly int Straight, Diagonal;
        public NavCosts(int straight, int diagonal) { Straight = straight; Diagonal = diagonal; }
        // Hop count: what the oracle's FirstMatchPath BFS uses (parity gate). Octile10 is the architecture's 10/14; Octile1000 is FirstMatchNav's.
        public static NavCosts Hops => new NavCosts(1, 1);
        public static NavCosts Octile10 => new NavCosts(10, 14);
        public static NavCosts Octile1000 => new NavCosts(1000, 1414);
    }

    public interface ICellFilter { bool Blocked(int x, int y); }
    public struct NoFilter : ICellFilter { public bool Blocked(int x, int y) => false; }

    // One distance field for (goal, class, NavHash): Cost[y * Width + x] is the exact cost to the goal, -1 when unreachable.
    // Immutable once built. The goal cell is seeded even if its own cell is not passable (oracle: a deposit goal).
    public sealed class FlowField
    {
        public readonly int Width, Height, GoalX, GoalY, Class;
        public readonly ulong NavHash;
        public readonly NavCosts Costs;
        internal readonly int[] cost;

        internal FlowField(int w, int h, int goalX, int goalY, int cls, ulong navHash, int[] cost, NavCosts costs)
        { Costs = costs; Width = w; Height = h; GoalX = goalX; GoalY = goalY; Class = cls; NavHash = navHash; this.cost = cost; }

        public int CostAt(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height ? cost[y * Width + x] : -1;

        // det-ok: fixed neighbour order N, W, E, S, NW, NE, SW, SE (the oracle's FirstMatchPath order and tie-break).
        static readonly int[] DirX = { 0, -1, 1, 0, -1, 1, -1, 1 };
        static readonly int[] DirY = { -1, 0, 0, 1, -1, -1, 1, 1 };
        internal static int Dx(int i) => DirX[i];
        internal static int Dy(int i) => DirY[i];

        // The oracle's step rule: try the direct (goal-sign) step first, then the eight neighbours in fixed order; lowest cost wins and the
        // first one found keeps a tie (so the direct diagonal is preferred); stay when nothing improves. `layer` must be the layer this
        // field was built from (same NavHash). `filter` marks transient blocked cells (occupancy) without changing the layer.
        public void NextStep<T>(BlockerLayer layer, int x, int y, T filter, out int nx, out int ny) where T : struct, ICellFilter
        {
            nx = x; ny = y;
            if ((x == GoalX && y == GoalY) || (uint)x >= (uint)Width || (uint)y >= (uint)Height) return;
            int current = cost[y * Width + x], best = -1, bx = x, by = y;
            int gx = Math.Sign(GoalX - x), gy = Math.Sign(GoalY - y);
            for (int i = -1; i < 8; i++)
            {
                int dx = i < 0 ? gx : DirX[i], dy = i < 0 ? gy : DirY[i];
                if ((dx == 0 && dy == 0) || !layer.CanStep(x, y, dx, dy, Class)) continue;
                int sx = x + dx, sy = y + dy, d = cost[sy * Width + sx];
                if (d < 0 || filter.Blocked(sx, sy)) continue;
                d += dx != 0 && dy != 0 ? Costs.Diagonal : Costs.Straight; // rank by cost to goal through this step; with hop costs this is the oracle's order
                if (best < 0 || d < best) { best = d; bx = sx; by = sy; }
            }
            if (best < 0 || (current >= 0 && best > current)) return;
            nx = bx; ny = by;
        }

        public void NextStep(BlockerLayer layer, int x, int y, out int nx, out int ny) => NextStep(layer, x, y, default(NoFilter), out nx, out ny);
    }

    // Dial bucket-queue builder (no heap): reverse relaxation from the goal over the blocker layer, 8-connected, no corner cutting.
    // Scratch buffers are reused; one builder per cache; not thread safe.
    internal sealed class FlowFieldBuilder
    {
        static readonly int[] DX = { 0, -1, 1, 0, -1, 1, -1, 1 }, DY = { -1, 0, 0, 1, -1, -1, 1, 1 };
        readonly int[][] buckets; readonly int[] counts; readonly int size; readonly NavCosts costs;

        public FlowFieldBuilder(NavCosts costs)
        {
            if (costs.Straight < 1 || costs.Diagonal < 1) throw new ArgumentOutOfRangeException(nameof(costs));
            this.costs = costs; size = Math.Max(costs.Straight, costs.Diagonal) + 1;
            buckets = new int[size][]; counts = new int[size];
            for (int i = 0; i < size; i++) buckets[i] = new int[64];
        }

        void Push(int b, int cell)
        {
            var a = buckets[b];
            if (counts[b] == a.Length) { Array.Resize(ref a, a.Length * 2); buckets[b] = a; }
            a[counts[b]++] = cell;
        }

        public FlowField Build(BlockerLayer layer, int goalX, int goalY, int cls)
        {
            int w = layer.Width, h = layer.Height;
            goalX = Math.Min(Math.Max(goalX, 0), w - 1); goalY = Math.Min(Math.Max(goalY, 0), h - 1);
            var cost = new int[w * h];
            for (int i = 0; i < cost.Length; i++) cost[i] = -1;
            for (int i = 0; i < size; i++) counts[i] = 0;
            int goal = goalY * w + goalX, cur = 0, pending = 1, bit = 1 << cls, sc = costs.Straight, dc = costs.Diagonal;
            var raw = layer.Raw;
            cost[goal] = 0; Push(0, goal);
            while (pending > 0)
            {
                int b = cur % size;
                while (counts[b] > 0)
                {
                    int cell = buckets[b][--counts[b]]; pending--;
                    if (cost[cell] != cur) continue; // stale entry: the cell was improved later
                    int cx = cell % w, cy = cell / w;
                    for (int i = 0; i < 8; i++)
                    {
                        int dx = DX[i], dy = DY[i], nx = cx - dx, ny = cy - dy;
                        if ((uint)nx >= (uint)w || (uint)ny >= (uint)h) continue;
                        int n = ny * w + nx;
                        if ((raw[n] & bit) == 0) continue;
                        int nd = cur + (dx != 0 && dy != 0 ? dc : sc), old = cost[n];
                        if (old >= 0 && old <= nd) continue;
                        // diagonal: both corner cells (nx+dx, ny) and (nx, ny+dy) must be passable; both are in range because the target (cx, cy) is
                        if (dx != 0 && dy != 0 && ((raw[ny * w + nx + dx] & bit) == 0 || (raw[(ny + dy) * w + nx] & bit) == 0)) continue;
                        cost[n] = nd; Push(nd % size, n); pending++;
                    }
                }
                cur++;
            }
            return new FlowField(w, h, goalX, goalY, cls, layer.NavHash, cost, costs);
        }
    }
}

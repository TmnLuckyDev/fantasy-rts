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
        internal readonly ushort[] small; // AI-248a: compact storage (0xFFFF = unreachable) of a cache built with compact = true; exactly one of cost / small is set

        internal FlowField(int w, int h, int goalX, int goalY, int cls, ulong navHash, int[] cost, NavCosts costs)
        { Costs = costs; Width = w; Height = h; GoalX = goalX; GoalY = goalY; Class = cls; NavHash = navHash; this.cost = cost; }

        internal FlowField(int w, int h, int goalX, int goalY, int cls, ulong navHash, ushort[] small, NavCosts costs) // AI-248a
        { Costs = costs; Width = w; Height = h; GoalX = goalX; GoalY = goalY; Class = cls; NavHash = navHash; this.small = small; }

        int At(int i) { if (small == null) return cost[i]; int v = small[i]; return v == 0xFFFF ? -1 : v; } // AI-248a
        public long Bytes => small != null ? small.Length * 2L : cost.Length * 4L; // AI-248a: field data of this entry

        public int CostAt(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height ? At(y * Width + x) : -1;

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
            int current = At(y * Width + x), best = -1, bx = x, by = y;
            int gx = Math.Sign(GoalX - x), gy = Math.Sign(GoalY - y);
            for (int i = -1; i < 8; i++)
            {
                int dx = i < 0 ? gx : DirX[i], dy = i < 0 ? gy : DirY[i];
                if ((dx == 0 && dy == 0) || !layer.CanStep(x, y, dx, dy, Class)) continue;
                int sx = x + dx, sy = y + dy, d = At(sy * Width + sx);
                if (d < 0 || filter.Blocked(sx, sy)) continue;
                d += dx != 0 && dy != 0 ? Costs.Diagonal : Costs.Straight; // rank by cost to goal through this step; with hop costs this is the oracle's order
                if (best < 0 || d < best) { best = d; bx = sx; by = sy; }
            }
            if (best < 0 || (current >= 0 && best > current)) return;
            nx = bx; ny = by;
        }

        public void NextStep(BlockerLayer layer, int x, int y, out int nx, out int ny) => NextStep(layer, x, y, default(NoFilter), out nx, out ny);
    }
}

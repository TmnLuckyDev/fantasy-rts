using System;

namespace AshAndIron.NavCore
{
    public struct NavTarget { public int Id, X, Y, Team, Radius; }

    public interface ITargetFilter { bool Accept(in NavTarget t); }
    public struct AcceptAll : ITargetFilter { public bool Accept(in NavTarget t) => true; }

    public static class Separation
    {
        // Sign of sep(d1, r1) - sep(d2, r2) with sep = 32 sqrt(d2cells) - radius. The oracle's FirstMatchCombat.CompareSeparation, copied with the
        // radius passed directly (the oracle looks it up by kind); exact on integers, no sqrt, no float.
        public static int Compare(long d1, int r1, long d2, int r2)
        {
            long c = r1 - r2, b2 = 1024 * d2;
            if (c < 0 && b2 < c * c) return 1;
            long m = 1024 * d1 - b2 - c * c, t = 64 * c;
            if (t == 0 || d2 == 0) return Math.Sign(m);
            long mm = m * m, tt = t * t * d2;
            if (t > 0) return m <= 0 ? -1 : Math.Sign(mm - tt);
            return m >= 0 ? 1 : Math.Sign(tt - mm);
        }
    }

    // 4 x 4 cell buckets rebuilt each tick by a counting sort over the caller's item array (a pure function of the items; scratch only,
    // not frame state). FindBest does a ring search over buckets with the oracle's ranking (smallest separation, then lowest id) and
    // stops when no farther ring can beat or tie the best found, so the answer equals a brute-force scan of all enemies.
    public sealed class TargetGrid
    {
        const int Shift = 2, Size = 1 << Shift;
        public readonly int Width, Height, Teams, BucketsX, BucketsY;
        readonly int[] start, teamCount, cursor;
        NavTarget[] items = new NavTarget[0];
        int count, maxRadius;

        public TargetGrid(int width, int height, int teams)
        {
            Width = width; Height = height; Teams = teams;
            BucketsX = (width + Size - 1) >> Shift; BucketsY = (height + Size - 1) >> Shift;
            start = new int[BucketsX * BucketsY + 1]; cursor = new int[BucketsX * BucketsY];
            teamCount = new int[BucketsX * BucketsY * teams];
        }

        int[] order = new int[0];
        public int Count => count;
        public NavTarget Item(int index) => items[index];

        // Items with a team outside 0..Teams-1 are ignored. Coordinates are clamped to the map for bucketing only.
        public void Rebuild(NavTarget[] source, int n)
        {
            items = source; count = n; maxRadius = 0;
            if (order.Length < n) order = new int[Math.Max(n, order.Length * 2)];
            int buckets = BucketsX * BucketsY;
            Array.Clear(start, 0, start.Length); Array.Clear(teamCount, 0, teamCount.Length);
            for (int i = 0; i < n; i++)
            {
                if ((uint)source[i].Team >= (uint)Teams) continue;
                int b = BucketOf(source[i].X, source[i].Y);
                start[b + 1]++; teamCount[b * Teams + source[i].Team]++;
                if (source[i].Radius > maxRadius) maxRadius = source[i].Radius;
            }
            for (int b = 0; b < buckets; b++) { start[b + 1] += start[b]; cursor[b] = start[b]; }
            for (int i = 0; i < n; i++)
            {
                if ((uint)source[i].Team >= (uint)Teams) continue;
                order[cursor[BucketOf(source[i].X, source[i].Y)]++] = i;
            }
        }

        int BucketOf(int x, int y)
        {
            int bx = Math.Min(Math.Max(x, 0), Width - 1) >> Shift, by = Math.Min(Math.Max(y, 0), Height - 1) >> Shift;
            return by * BucketsX + bx;
        }

        // Nearest enemy (team != ownTeam) by the oracle ranking. `index` is the position in the array given to Rebuild. maxDist2 bounds
        // the squared cell distance (use long.MaxValue for none). Own-team and filtered items are never returned.
        // AI-241: `slack` (cells) widens the ring and bucket bounds for callers that move items between rebuilds (they keep Item(i).X/Y live; each item moves at most `slack` cells per axis
        // since the last Rebuild), so the answer still equals a brute-force scan of the live positions.
        public bool FindBest<T>(int x, int y, int ownTeam, T filter, long maxDist2, out int index, int slack = 0) where T : struct, ITargetFilter
        {
            index = -1; long bestD2 = 0; int bestR = 0, bestId = 0;
            int cx = Math.Min(Math.Max(x, 0), Width - 1), cy = Math.Min(Math.Max(y, 0), Height - 1);
            int bx = cx >> Shift, by = cy >> Shift;
            int gap = Math.Min(Math.Min(cx - (bx << Shift) + 1, (bx << Shift) + Size - cx), Math.Min(cy - (by << Shift) + 1, (by << Shift) + Size - cy));
            int maxRing = Math.Max(BucketsX, BucketsY);
            for (int k = 0; k <= maxRing; k++)
            {
                if (k >= 1)
                {
                    long e = Math.Max(0, gap + (long)(k - 1) * Size - slack), lb = e * e;
                    if (lb > maxDist2) break;
                    if (index >= 0 && Separation.Compare(lb, maxRadius, bestD2, bestR) > 0) break;
                }
                int y0 = by - k, y1 = by + k, x0 = bx - k, x1 = bx + k;
                for (int gy = Math.Max(y0, 0); gy <= Math.Min(y1, BucketsY - 1); gy++)
                {
                    bool edgeRow = gy == y0 || gy == y1;
                    int step = edgeRow ? 1 : Math.Max(x1 - x0, 1);
                    for (int gx = x0; gx <= x1; gx += step)
                    {
                        if (gx < 0 || gx >= BucketsX) continue;
                        int b = gy * BucketsX + gx;
                        int total = start[b + 1] - start[b];
                        int own = ownTeam >= 0 && ownTeam < Teams ? teamCount[b * Teams + ownTeam] : 0;
                        if (total - own == 0) continue;
                        int ddx = Math.Max(Math.Max((gx << Shift) - cx, cx - ((gx << Shift) + Size - 1)) - slack, 0), ddy = Math.Max(Math.Max((gy << Shift) - cy, cy - ((gy << Shift) + Size - 1)) - slack, 0);
                        long bd2 = (long)ddx * ddx + (long)ddy * ddy;
                        if (bd2 > maxDist2) continue;
                        if (index >= 0 && Separation.Compare(bd2, maxRadius, bestD2, bestR) > 0) continue;
                        for (int j = start[b]; j < start[b + 1]; j++)
                        {
                            int ii = order[j];
                            ref readonly NavTarget t = ref items[ii];
                            if (t.Team == ownTeam || !filter.Accept(in t)) continue;
                            long dx = t.X - x, dy = t.Y - y, d2 = dx * dx + dy * dy;
                            if (d2 > maxDist2) continue;
                            if (index >= 0)
                            {
                                int c = Separation.Compare(d2, t.Radius, bestD2, bestR);
                                if (c > 0 || (c == 0 && t.Id >= bestId)) continue;
                            }
                            index = ii; bestD2 = d2; bestR = t.Radius; bestId = t.Id;
                        }
                    }
                }
            }
            return index >= 0;
        }

        // AI-241: item indices of `team` whose bucket overlaps the square of `radius` cells around (x, y), widened by `slack`: a superset (the caller checks live distance and state),
        // in no particular order. Returns the count (stops at results.Length).
        public int Gather(int x, int y, int radius, int team, int slack, int[] results)
        {
            int n = 0, r = radius + slack;
            int bx0 = Math.Min(Math.Max(x - r, 0), Width - 1) >> Shift, bx1 = Math.Min(Math.Max(x + r, 0), Width - 1) >> Shift;
            int by0 = Math.Min(Math.Max(y - r, 0), Height - 1) >> Shift, by1 = Math.Min(Math.Max(y + r, 0), Height - 1) >> Shift;
            for (int gy = by0; gy <= by1; gy++)
                for (int gx = bx0; gx <= bx1; gx++)
                {
                    int b = gy * BucketsX + gx;
                    for (int j = start[b]; j < start[b + 1]; j++) { int ii = order[j]; if (items[ii].Team == team && n < results.Length) results[n++] = ii; }
                }
            return n;
        }

        public bool FindBest(int x, int y, int ownTeam, out int index) => FindBest(x, y, ownTeam, default(AcceptAll), long.MaxValue, out index);
    }
}

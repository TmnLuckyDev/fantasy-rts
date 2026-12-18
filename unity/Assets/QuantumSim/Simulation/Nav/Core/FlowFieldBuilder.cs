using System;
using System.Runtime.CompilerServices;

namespace AshAndIron.NavCore
{
    // One immutable graph per movement class and blocker state, shared by every goal.
    // The low eight bits encode passable neighbours with legal corners, even for a
    // blocked centre. This lets a blocked goal seed its neighbours as before.
    internal sealed class FlowTopology
    {
        public const int Standable = 1 << 8;
        public readonly int[] Offsets;
        public readonly ushort[] Edges;

        public FlowTopology(BlockerLayer layer, int bit)
        {
            int w = layer.Width, h = layer.Height;
            var raw = layer.Raw;
            Offsets = new[] { -w, -1, 1, w, -w - 1, -w + 1, w - 1, w + 1 };
            Edges = new ushort[raw.Length];
            for (int y = 0, cell = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++, cell++)
                {
                    bool north = y > 0 && (raw[cell - w] & bit) != 0;
                    bool west = x > 0 && (raw[cell - 1] & bit) != 0;
                    bool east = x + 1 < w && (raw[cell + 1] & bit) != 0;
                    bool south = y + 1 < h && (raw[cell + w] & bit) != 0;
                    int flags = (raw[cell] & bit) != 0 ? Standable : 0;
                    if (north) flags |= 1;
                    if (west) flags |= 2;
                    if (east) flags |= 4;
                    if (south) flags |= 8;
                    if (north && west && (raw[cell - w - 1] & bit) != 0) flags |= 16;
                    if (north && east && (raw[cell - w + 1] & bit) != 0) flags |= 32;
                    if (south && west && (raw[cell + w - 1] & bit) != 0) flags |= 64;
                    if (south && east && (raw[cell + w + 1] & bit) != 0) flags |= 128;
                    Edges[cell] = (ushort)flags;
                }
            }
        }
    }

    // Reuses queue storage across goals. The cache and its builder are single-threaded.
    internal sealed partial class FlowFieldBuilder
    {
        readonly NavCosts costs;
        readonly int[][] buckets;
        readonly int[] bucketCounts;
        int[] queue = Array.Empty<int>();

        public FlowFieldBuilder(NavCosts costs)
        {
            if (costs.Straight < 1 || costs.Diagonal < 1) throw new ArgumentOutOfRangeException(nameof(costs));
            this.costs = costs;
            if (costs.Straight != costs.Diagonal)
            {
                int count = Math.Max(costs.Straight, costs.Diagonal) + 1;
                buckets = new int[count][];
                bucketCounts = new int[count];
            }
        }

        public int[] Build(FlowTopology topology, int goal, int[] into = null) // AI-248a: `into` (length = cells) is filled instead of a new array (compact cache scratch)
        {
            var distances = into ?? new int[topology.Edges.Length];
            Array.Fill(distances, -1);
            distances[goal] = 0;
            if (costs.Straight == costs.Diagonal)
                BuildUniform(topology, goal, distances);
            else
                BuildWeighted(topology, goal, distances);
            return distances;
        }

        void BuildUniform(FlowTopology topology, int goal, int[] distances)
        {
            if (queue.Length < distances.Length) queue = new int[distances.Length];
            queue[0] = goal;
            int tail = 1;
            var edges = topology.Edges;
            var offsets = topology.Offsets;
            for (int head = 0; head < tail; head++)
            {
                int cell = queue[head], mask = edges[cell], nextCost = distances[cell] + costs.Straight;
                // Keep the eight common expansions inline. The graph already checked the
                // map bounds and corners, so each legal edge just tests the destination cost.
                if ((mask & 1) != 0) Visit(cell + offsets[0], nextCost, distances, queue, ref tail);
                if ((mask & 2) != 0) Visit(cell - 1, nextCost, distances, queue, ref tail);
                if ((mask & 4) != 0) Visit(cell + 1, nextCost, distances, queue, ref tail);
                if ((mask & 8) != 0) Visit(cell + offsets[3], nextCost, distances, queue, ref tail);
                if ((mask & 16) != 0) Visit(cell + offsets[4], nextCost, distances, queue, ref tail);
                if ((mask & 32) != 0) Visit(cell + offsets[5], nextCost, distances, queue, ref tail);
                if ((mask & 64) != 0) Visit(cell + offsets[6], nextCost, distances, queue, ref tail);
                if ((mask & 128) != 0) Visit(cell + offsets[7], nextCost, distances, queue, ref tail);
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void Visit(int cell, int distance, int[] distances, int[] queue, ref int tail)
        {
            if (distances[cell] >= 0) return;
            distances[cell] = distance;
            queue[tail++] = cell;
        }

        void BuildWeighted(FlowTopology topology, int goal, int[] distances)
        {
            int size = buckets.Length;
            int straight = costs.Straight, diagonal = costs.Diagonal;
            int current = 0, bucket = 0, pending = 1;
            var edges = topology.Edges;
            var offsets = topology.Offsets;
            Push(0, goal);
            while (pending > 0)
            {
                int straightBucket = bucket + straight, diagonalBucket = bucket + diagonal;
                if (straightBucket >= size) straightBucket -= size;
                if (diagonalBucket >= size) diagonalBucket -= size;
                int nextStraight = current + straight, nextDiagonal = current + diagonal;
                while (bucketCounts[bucket] > 0)
                {
                    int cell = buckets[bucket][--bucketCounts[bucket]];
                    pending--;
                    if (distances[cell] != current) continue;
                    int mask = edges[cell];
                    if ((mask & 1) != 0) pending += Relax(cell + offsets[0], nextStraight, straightBucket, distances);
                    if ((mask & 2) != 0) pending += Relax(cell - 1, nextStraight, straightBucket, distances);
                    if ((mask & 4) != 0) pending += Relax(cell + 1, nextStraight, straightBucket, distances);
                    if ((mask & 8) != 0) pending += Relax(cell + offsets[3], nextStraight, straightBucket, distances);
                    if ((mask & 16) != 0) pending += Relax(cell + offsets[4], nextDiagonal, diagonalBucket, distances);
                    if ((mask & 32) != 0) pending += Relax(cell + offsets[5], nextDiagonal, diagonalBucket, distances);
                    if ((mask & 64) != 0) pending += Relax(cell + offsets[6], nextDiagonal, diagonalBucket, distances);
                    if ((mask & 128) != 0) pending += Relax(cell + offsets[7], nextDiagonal, diagonalBucket, distances);
                }
                current++;
                if (++bucket == size) bucket = 0;
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        int Relax(int cell, int distance, int bucket, int[] distances)
        {
            int old = distances[cell];
            if (old >= 0 && old <= distance) return 0;
            distances[cell] = distance;
            Push(bucket, cell);
            return 1;
        }

        void Push(int bucket, int cell)
        {
            var entries = buckets[bucket];
            int count = bucketCounts[bucket];
            if (entries == null) buckets[bucket] = entries = new int[64];
            else if (count == entries.Length)
            {
                Array.Resize(ref entries, entries.Length * 2);
                buckets[bucket] = entries;
            }
            entries[count] = cell;
            bucketCounts[bucket] = count + 1;
        }
    }
}

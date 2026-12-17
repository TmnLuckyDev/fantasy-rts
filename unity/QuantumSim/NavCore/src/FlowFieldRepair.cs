using System;

namespace AshAndIron.NavCore
{
    internal sealed partial class FlowFieldBuilder
    {
        static readonly int[] Opposite = { 8, 4, 2, 1, 128, 64, 32, 16 };
        int[] changed = Array.Empty<int>();
        int changedCount;
        FlowTopology comparedBefore, comparedAfter;
        int[] repairQueue = Array.Empty<int>();
        bool[] queued = Array.Empty<bool>();
        int read, write;

        public void ForgetChanges()
        {
            comparedBefore = null;
            comparedAfter = null;
        }

        // Returns the old immutable array for an unaffected field and null if a
        // full build is cheaper. Any fallback finishes synchronously in Get.
        public int[] Repair(FlowTopology before, FlowTopology after, int goal, int[] oldCosts)
        {
            int length = oldCosts.Length;
            int limit = Math.Max(128, length / 8);
            CompareEdges(before, after, Math.Min(256, limit));
            if (changedCount > changed.Length) return null;

            int first = 0;
            while (first < changedCount)
            {
                int cell = changed[first];
                if (oldCosts[cell] != FindCost(after, goal, cell, oldCosts, -1)) break;
                first++;
            }
            if (first == changedCount) return oldCosts;

            var distances = (int[])oldCosts.Clone();
            if (queue.Length < length) queue = new int[length];
            if (repairQueue.Length <= length)
            {
                repairQueue = new int[length + 1];
                queued = new bool[length];
            }

            // Invalidate a finite cost only when every shortest predecessor has
            // disappeared. Each visit follows old distances outward from the goal.
            int removed = 0;
            for (int i = first; i < changedCount; i++)
            {
                int cell = changed[i];
                if (cell != goal && distances[cell] >= 0 &&
                    FindCost(after, goal, cell, distances, distances[cell]) < 0)
                    Invalidate(cell, distances, ref removed);
            }
            for (int i = 0; i < removed; i++)
            {
                if (removed > limit) return null;
                int cell = queue[i], mask = before.Edges[cell] | after.Edges[cell];
                for (int direction = 0; direction < 8; direction++)
                {
                    if ((mask & (1 << direction)) == 0) continue;
                    int next = cell + after.Offsets[direction];
                    int expected = oldCosts[cell] + EdgeCost(direction);
                    if (distances[next] == expected && FindCost(after, goal, next, distances, expected) < 0)
                        Invalidate(next, distances, ref removed);
                }
            }

            // Remaining finite costs describe legal paths. Seed decreases from
            // changed edges and the valid boundary of the invalidated area, then
            // propagate improvements until the exact shortest distances settle.
            read = write = 0;
            for (int i = 0; i < removed; i++) Seed(after, goal, queue[i], distances);
            for (int i = 0; i < changedCount; i++) Seed(after, goal, changed[i], distances);
            int work = 0;
            while (read != write)
            {
                if (++work > limit)
                {
                    Array.Clear(queued, 0, queued.Length);
                    return null;
                }
                int cell = repairQueue[read];
                if (++read == repairQueue.Length) read = 0;
                queued[cell] = false;
                int mask = after.Edges[cell];
                for (int direction = 0; direction < 8; direction++)
                {
                    if ((mask & (1 << direction)) == 0) continue;
                    int next = cell + after.Offsets[direction];
                    Improve(next, distances[cell] + EdgeCost(direction), distances);
                }
            }
            return distances;
        }

        void CompareEdges(FlowTopology before, FlowTopology after, int limit)
        {
            if (ReferenceEquals(before, comparedBefore) && ReferenceEquals(after, comparedAfter)) return;
            comparedBefore = before;
            comparedAfter = after;
            if (changed.Length != limit) changed = new int[limit];
            changedCount = 0;
            for (int i = 0; i < before.Edges.Length; i++)
            {
                if (before.Edges[i] == after.Edges[i]) continue;
                if (changedCount == changed.Length) { changedCount++; return; }
                changed[changedCount++] = i;
            }
        }

        int EdgeCost(int direction) => direction < 4 ? costs.Straight : costs.Diagonal;

        int FindCost(FlowTopology topology, int goal, int cell, int[] distances, int expected)
        {
            if (cell == goal) return 0;
            int mask = topology.Edges[cell];
            if ((mask & FlowTopology.Standable) == 0) return -1;
            int best = -1;
            for (int direction = 0; direction < 8; direction++)
            {
                int next = cell + topology.Offsets[direction];
                // An otherwise blocked goal is seeded. Its reverse edges provide the
                // legal incoming steps here, including the same diagonal corner checks.
                if ((mask & (1 << direction)) == 0 &&
                    (next != goal || (topology.Edges[goal] & Opposite[direction]) == 0)) continue;
                int from = distances[next];
                if (from < 0) continue;
                int distance = from + EdgeCost(direction);
                if (distance == expected) return distance;
                if (expected < 0 && (best < 0 || distance < best)) best = distance;
            }
            return best;
        }

        void Invalidate(int cell, int[] distances, ref int removed)
        {
            distances[cell] = -1;
            queue[removed++] = cell;
        }

        void Seed(FlowTopology topology, int goal, int cell, int[] distances)
        {
            int distance = FindCost(topology, goal, cell, distances, -1);
            if (distance >= 0) Improve(cell, distance, distances);
        }

        void Improve(int cell, int distance, int[] distances)
        {
            int old = distances[cell];
            if (old >= 0 && old <= distance) return;
            distances[cell] = distance;
            if (queued[cell]) return;
            queued[cell] = true;
            repairQueue[write] = cell;
            if (++write == repairQueue.Length) write = 0;
        }
    }
}

using System;
using Unity.Collections;

namespace AshAndIron.Scale.Sim
{
    /// <summary>Shared flow fields (ai-150 2.7). Key = (goalCell, movementClass=land, terrainRevision). Multi-source Dijkstra from the 3x3 goal footprint,
    /// 8-connected, no corner cutting, fixed neighbour order, costs 100/141 per step (the nav 1000/1414 scaled by 1/10 so a full-map path fits a ushort).
    /// At most <see cref="BuildsPerTick"/> builds per tick; LRU cache of <see cref="Slots"/> fields; stale fields are rebuilt first and still followed meanwhile.</summary>
    public sealed class ScaleFlowFields : IDisposable
    {
        public const int Slots = 16;
        public const int BuildsPerTick = 2;
        public const ushort Unreached = 65535;
        public const byte NoDir = 255;
        public const int StateFree = 0, StateReady = 1, StateStale = 2, StatePending = 3;
        // Neighbour order N, NE, E, SE, S, SW, W, NW (y grows south).
        public static readonly int[] Dx = { 0, 1, 1, 1, 0, -1, -1, -1 };
        public static readonly int[] Dy = { -1, -1, 0, 1, 1, 1, 0, -1 };
        public static readonly int[] StepCost = { 100, 141, 100, 141, 100, 141, 100, 141 };
        // Unit direction vectors in milli (diagonals 707).
        public static readonly int[] VecX = { 0, 707, 1000, 707, 0, -707, -1000, -707 };
        public static readonly int[] VecY = { -1000, -707, 0, 707, 1000, 707, 0, -707 };

        readonly ScaleMap map;
        readonly int cells;
        public NativeArray<ushort> Cost;   // Slots * cells
        public NativeArray<byte> Dir;      // Slots * cells
        public readonly int[] GoalCell = new int[Slots], Revision = new int[Slots], LastUse = new int[Slots], State = new int[Slots], QueuedAt = new int[Slots];
        public readonly CellRect[] Reached = new CellRect[Slots];
        readonly int[] queue = new int[Slots];
        int queued;
        NativeArray<int> heapCost, heapCell;
        int heapSize;
        int seenRevision;
        public int Builds, Invalidations, QueueLong, Evictions;
        public readonly ScaleEventLog Log;

        public ScaleFlowFields(ScaleMap map, ScaleEventLog log)
        {
            this.map = map; Log = log;
            cells = map.Width * map.Height;
            Cost = new NativeArray<ushort>(Slots * cells, Allocator.Persistent);
            Dir = new NativeArray<byte>(Slots * cells, Allocator.Persistent);
            heapCost = new NativeArray<int>(cells * 8 + 16, Allocator.Persistent);
            heapCell = new NativeArray<int>(cells * 8 + 16, Allocator.Persistent);
            Reset();
        }

        public void Reset()
        {
            for (var s = 0; s < Slots; s++) { State[s] = StateFree; GoalCell[s] = -1; LastUse[s] = -1; }
            queued = 0; Builds = 0; Invalidations = 0; QueueLong = 0; Evictions = 0; seenRevision = map.Revision;
        }

        public bool IsUsable(int slot) => slot >= 0 && (State[slot] == StateReady || State[slot] == StateStale);

        /// <summary>Nearest standable cell to (x, y) by ring scan, ties broken by smaller (dy, dx) in a fixed order (unreachable-goal rule).</summary>
        public int NearestOpen(int x, int y)
        {
            x = Math.Clamp(x, 0, map.Width - 1); y = Math.Clamp(y, 0, map.Height - 1);
            if (!map.IsBlocked(x, y)) return map.Index(x, y);
            for (var r = 1; r < Math.Max(map.Width, map.Height); r++)
                for (var dy = -r; dy <= r; dy++)
                    for (var dx = -r; dx <= r; dx++)
                    {
                        if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                        if (!map.IsBlocked(x + dx, y + dy)) return map.Index(x + dx, y + dy);
                    }
            return -1;
        }

        /// <summary>Find or allocate the field for a goal cell. <paramref name="inUse"/> marks slots referenced by battalions (never evicted).</summary>
        public int Request(int goalCell, int tick, bool[] inUse)
        {
            for (var s = 0; s < Slots; s++)
                if (State[s] != StateFree && GoalCell[s] == goalCell) { LastUse[s] = tick; return s; }
            var victim = -1;
            for (var s = 0; s < Slots; s++) if (State[s] == StateFree) { victim = s; break; }
            if (victim < 0)
            {
                for (var s = 0; s < Slots; s++)
                {
                    if (inUse[s] || State[s] == StatePending) continue;
                    if (victim < 0 || LastUse[s] < LastUse[victim] || (LastUse[s] == LastUse[victim] && GoalCell[s] < GoalCell[victim])) victim = s;
                }
                if (victim < 0) return -1;
                Evictions++;
            }
            GoalCell[victim] = goalCell; State[victim] = StatePending; LastUse[victim] = tick; Revision[victim] = map.Revision; QueuedAt[victim] = tick;
            Enqueue(victim);
            return victim;
        }

        void Enqueue(int slot)
        {
            for (var i = 0; i < queued; i++) if (queue[i] == slot) return;
            queue[queued++] = slot;
        }

        /// <summary>Called once per tick: invalidation on terrain revision change, then at most BuildsPerTick builds (stale first, then by key).</summary>
        public void Service(int tick)
        {
            if (map.Revision != seenRevision)
            {
                seenRevision = map.Revision;
                for (var s = 0; s < Slots; s++)
                {
                    if (State[s] != StateReady && State[s] != StateStale) continue;
                    if (Reached[s].Intersects(map.LastChange) || Reached[s].Intersects(Grow(map.LastChange)))
                    {
                        State[s] = StateStale; QueuedAt[s] = tick; Enqueue(s); Invalidations++;
                        Log.Add(tick, ScaleEventLog.FfInvalidate, GoalCell[s], map.Revision);
                    }
                    else Revision[s] = map.Revision;
                }
            }
            for (var b = 0; b < BuildsPerTick && queued > 0; b++)
            {
                // Priority: stale before pending; then smaller goal cell (deterministic).
                var best = 0;
                for (var i = 1; i < queued; i++)
                {
                    var a = queue[i]; var c = queue[best];
                    var sa = State[a] == StateStale ? 0 : 1; var sc = State[c] == StateStale ? 0 : 1;
                    if (sa < sc || (sa == sc && GoalCell[a] < GoalCell[c])) best = i;
                }
                var slot = queue[best];
                queue[best] = queue[--queued];
                Build(slot);
                Builds++;
                Log.Add(tick, ScaleEventLog.FfBuild, GoalCell[slot], map.Revision);
            }
            for (var i = 0; i < queued; i++)
                if (tick - QueuedAt[queue[i]] == 10) { QueueLong++; Log.Add(tick, ScaleEventLog.FfQueueLong, GoalCell[queue[i]], queued); }
        }

        static CellRect Grow(CellRect r) => new(r.X0 - 1, r.Y0 - 1, r.X1 + 1, r.Y1 + 1);

        void Build(int slot)
        {
            var w = map.Width; var h = map.Height; var off = slot * cells;
            for (var i = 0; i < cells; i++) { Cost[off + i] = Unreached; Dir[off + i] = NoDir; }
            heapSize = 0;
            var gx = GoalCell[slot] % w; var gy = GoalCell[slot] / w;
            for (var dy = -1; dy <= 1; dy++)
            for (var dx = -1; dx <= 1; dx++)
            {
                int x = gx + dx, y = gy + dy;
                if (map.IsBlocked(x, y)) continue;
                Cost[off + y * w + x] = 0; Push(0, y * w + x);
            }
            int minX = gx, maxX = gx, minY = gy, maxY = gy;
            while (heapSize > 0)
            {
                Pop(out var c, out var cell);
                if (c > Cost[off + cell]) continue;
                var x = cell % w; var y = cell / w;
                if (x < minX) minX = x; if (x > maxX) maxX = x; if (y < minY) minY = y; if (y > maxY) maxY = y;
                for (var d = 0; d < 8; d++)
                {
                    int nx = x + Dx[d], ny = y + Dy[d];
                    if (map.IsBlocked(nx, ny)) continue;
                    if ((d & 1) == 1 && (map.IsBlocked(x + Dx[d], y) || map.IsBlocked(x, y + Dy[d]))) continue; // no corner cutting
                    var nc = c + StepCost[d];
                    if (nc >= Unreached) nc = Unreached - 1;
                    var ni = ny * w + nx;
                    if (nc < Cost[off + ni]) { Cost[off + ni] = (ushort)nc; Push(nc, ni); }
                }
            }
            // Directions: the neighbour with the lowest cost (strictly lower than this cell), fixed order, no corner cutting. Goal footprint keeps NoDir.
            for (var y = minY; y <= maxY; y++)
            for (var x = minX; x <= maxX; x++)
            {
                var i = y * w + x; var c = Cost[off + i];
                if (c == Unreached || c == 0) continue;
                int best = -1, bestCost = c;
                for (var d = 0; d < 8; d++)
                {
                    int nx = x + Dx[d], ny = y + Dy[d];
                    if (map.IsBlocked(nx, ny)) continue;
                    if ((d & 1) == 1 && (map.IsBlocked(x + Dx[d], y) || map.IsBlocked(x, y + Dy[d]))) continue;
                    int nc = Cost[off + ny * w + nx];
                    if (nc < bestCost) { bestCost = nc; best = d; }
                }
                Dir[off + i] = best < 0 ? NoDir : (byte)best;
            }
            Reached[slot] = new CellRect(minX, minY, maxX, maxY);
            State[slot] = StateReady; Revision[slot] = map.Revision;
        }

        void Push(int c, int cell)
        {
            var i = heapSize++;
            heapCost[i] = c; heapCell[i] = cell;
            while (i > 0)
            {
                var p = (i - 1) >> 1;
                if (Less(i, p)) { Swap(i, p); i = p; } else break;
            }
        }

        void Pop(out int c, out int cell)
        {
            c = heapCost[0]; cell = heapCell[0];
            heapSize--;
            if (heapSize == 0) return;
            heapCost[0] = heapCost[heapSize]; heapCell[0] = heapCell[heapSize];
            var i = 0;
            while (true)
            {
                int l = i * 2 + 1, r = l + 1, m = i;
                if (l < heapSize && Less(l, m)) m = l;
                if (r < heapSize && Less(r, m)) m = r;
                if (m == i) break;
                Swap(i, m); i = m;
            }
        }

        bool Less(int a, int b) => heapCost[a] < heapCost[b] || (heapCost[a] == heapCost[b] && heapCell[a] < heapCell[b]);
        void Swap(int a, int b) { (heapCost[a], heapCost[b]) = (heapCost[b], heapCost[a]); (heapCell[a], heapCell[b]) = (heapCell[b], heapCell[a]); }

        public int CostAt(int slot, int cell) => slot < 0 ? Unreached : Cost[slot * cells + cell];
        public int DirAt(int slot, int cell) => slot < 0 ? NoDir : Dir[slot * cells + cell];
        public int Queued => queued;

        public void Dispose()
        {
            if (Cost.IsCreated) Cost.Dispose(); if (Dir.IsCreated) Dir.Dispose();
            if (heapCost.IsCreated) heapCost.Dispose(); if (heapCell.IsCreated) heapCell.Dispose();
        }
    }

    /// <summary>Allocation-free event ring (tick, code, a, b). The app formats lines lazily (markers such as FF invalidate, FF->SLOT, BAT_STUCK).</summary>
    public sealed class ScaleEventLog
    {
        public const int FfInvalidate = 1, FfBuild = 2, FfQueueLong = 3, FfToSlot = 4, BatStuck = 5, BlockedDestination = 6, CohesionReformed = 7, Order = 8, Wall = 9;
        public const int Capacity = 4096;
        public readonly int[] Tick = new int[Capacity], Code = new int[Capacity], A = new int[Capacity], B = new int[Capacity];
        public int Count, Total;
        public readonly int[] CodeCounts = new int[16];

        public void Add(int tick, int code, int a, int b)
        {
            CodeCounts[code]++; Total++;
            if (Count >= Capacity) return;
            Tick[Count] = tick; Code[Count] = code; A[Count] = a; B[Count] = b; Count++;
        }

        public void Clear() { Count = 0; Total = 0; Array.Clear(CodeCounts, 0, CodeCounts.Length); }

        public static string Name(int code) => code switch
        {
            FfInvalidate => "FF invalidate", FfBuild => "FF build", FfQueueLong => "FF_QUEUE_LONG", FfToSlot => "FF->SLOT", BatStuck => "BAT_STUCK",
            BlockedDestination => "BlockedDestination", CohesionReformed => "BAT_REFORM", Order => "ORDER", Wall => "WALL", _ => "?"
        };
    }
}

using System;
using System.Collections.Generic;

namespace AshAndIron.NavCore
{
    // Field cache outside the frame. Each slot keeps the latest immutable field
    // for a goal and class. A stale slot can seed a repair for the current graph.
    // Both repair and construction compute the same costs, so evicting or flushing a slot only costs time.
    public sealed class FlowFieldCache
    {
        readonly struct Key : IEquatable<Key>
        {
            readonly int width, height, goal, cls;
            public Key(int width, int height, int goal, int cls)
            {
                this.width = width; this.height = height; this.goal = goal; this.cls = cls;
            }
            public bool Equals(Key o) => width == o.width && height == o.height && goal == o.goal && cls == o.cls;
            public override bool Equals(object o) => o is Key k && Equals(k);
            // det-ok: only used to place the key in the dictionary; it never reaches a rule result.
            public override int GetHashCode() => ((width * 31 + height) * 31 + goal) * 31 + cls;
        }

        sealed class Entry { public FlowField Field; public FlowTopology Topology; public long Stamp; }
        const int Unreachable16 = 0xFFFF;

        readonly Dictionary<Key, Entry> map = new Dictionary<Key, Entry>();
        readonly FlowFieldBuilder builder; readonly int capacity; long stamp;
        readonly NavCosts costs;
        readonly bool compact; int[] wide = Array.Empty<int>(); // AI-248a: compact = fields stored as ushort (hop cost at most 16,383 fits); `wide` is the int scratch of one build or repair
        readonly FlowTopology[] topologies = new FlowTopology[32];
        ulong topologyHash;
        public int Builds { get; private set; }
        public int Repairs { get; private set; }
        public int Hits { get; private set; }
        public int Count => map.Count;

        public long FieldBytes { get { long b = 0; foreach (var kv in map) b += kv.Value.Field.Bytes; return b; } } // AI-248a: bytes of cached field data
        public int Capacity => capacity;

        public FlowFieldCache(int capacity, NavCosts costs, bool compact = false)
        {
            this.compact = compact;
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity = capacity; this.costs = costs; builder = new FlowFieldBuilder(costs);
        }

        public FlowField Get(BlockerLayer layer, int goalX, int goalY, int cls)
        {
            goalX = Math.Min(Math.Max(goalX, 0), layer.Width - 1); goalY = Math.Min(Math.Max(goalY, 0), layer.Height - 1);
            int goal = goalY * layer.Width + goalX;
            var key = new Key(layer.Width, layer.Height, goal, cls);
            ulong hash = layer.NavHash;
            if (map.TryGetValue(key, out var e) && e.Field.NavHash == hash)
            {
                e.Stamp = ++stamp;
                Hits++;
                return e.Field;
            }

            if (topologyHash != hash)
            {
                Array.Clear(topologies, 0, topologies.Length);
                topologyHash = hash;
            }
            int bitIndex = cls & 31;
            var topology = topologies[bitIndex] ??= new FlowTopology(layer, 1 << bitIndex);
            FlowField field;
            if (compact) // AI-248a: same results, ushort storage; the old field is widened into the scratch for the repair, the new one is narrowed
            {
                int cells = layer.Width * layer.Height;
                if (wide.Length != cells) wide = new int[cells]; // exactly the cell count: Repair and Build read the array length
                int[] old = null;
                if (e != null) { var sm = e.Field.small; for (int i = 0; i < cells; i++) wide[i] = sm[i] == Unreachable16 ? -1 : sm[i]; old = wide; }
                int[] result = old == null ? null : builder.Repair(e.Topology, topology, goal, old);
                ushort[] small;
                if (result == null) { var built = builder.Build(topology, goal, wide); Builds++; small = Pack(built, cells); }
                else if (ReferenceEquals(result, old)) { Hits++; small = e.Field.small; }
                else { Builds++; Repairs++; small = Pack(result, cells); }
                field = new FlowField(layer.Width, layer.Height, goalX, goalY, cls, hash, small, costs);
            }
            else
            {
                int[] distances = e == null ? null : builder.Repair(e.Topology, topology, goal, e.Field.cost);
                if (distances == null)
                {
                    distances = builder.Build(topology, goal);
                    Builds++;
                }
                else if (ReferenceEquals(distances, e.Field.cost)) Hits++;
                else { Builds++; Repairs++; }
                field = new FlowField(layer.Width, layer.Height, goalX, goalY, cls, hash, distances, costs);
            }

            if (e == null)
            {
                if (map.Count >= capacity) Evict();
                map.Add(key, e = new Entry());
            }
            e.Field = field;
            e.Topology = topology;
            e.Stamp = ++stamp;
            return e.Field;
        }

        // AI-248a: int costs to ushort (-1 = 0xFFFF). Hop costs on at most 16,384 cells always fit; a cost model that does not fit fails loudly, never wraps.
        static ushort[] Pack(int[] d, int cells)
        {
            var r = new ushort[cells];
            for (int i = 0; i < cells; i++) { int v = d[i]; if (v < 0) r[i] = Unreachable16; else if (v >= Unreachable16) throw new InvalidOperationException("flow field cost does not fit a ushort"); else r[i] = (ushort)v; }
            return r;
        }

        void Evict()
        {
            Key victim = default; long low = long.MaxValue; bool any = false;
            foreach (var kv in map) if (kv.Value.Stamp < low) { low = kv.Value.Stamp; victim = kv.Key; any = true; }
            if (any) map.Remove(victim);
        }

        public void Flush()
        {
            map.Clear();
            Array.Clear(topologies, 0, topologies.Length);
            builder.ForgetChanges();
        }
    }
}

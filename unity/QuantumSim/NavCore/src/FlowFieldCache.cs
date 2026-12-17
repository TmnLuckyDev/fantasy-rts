using System;
using System.Collections.Generic;

namespace AshAndIron.NavCore
{
    // Field cache that lives outside any frame. A field is a pure function of (goal, class, NavHash), so a miss only costs time and
    // flushing at any moment cannot change a result. NavHash is a 64-bit content hash (see BlockerLayer); a collision between two
    // different layers is assumed not to happen (2^-64 per pair). Eviction is least recently used by an access stamp: it affects time only.
    // A returned field stays valid (it is immutable) even after eviction.
    public sealed class FlowFieldCache
    {
        readonly struct Key : IEquatable<Key>
        {
            readonly int goal, cls; readonly ulong hash;
            public Key(int goal, int cls, ulong hash) { this.goal = goal; this.cls = cls; this.hash = hash; }
            public bool Equals(Key o) => goal == o.goal && cls == o.cls && hash == o.hash;
            public override bool Equals(object o) => o is Key k && Equals(k);
            // det-ok: only used to place the key in the dictionary; it never reaches a rule result.
            public override int GetHashCode() => (int)(hash ^ (hash >> 32)) ^ (goal * 31) ^ cls;
        }

        sealed class Entry { public FlowField Field; public long Stamp; }

        readonly Dictionary<Key, Entry> map = new Dictionary<Key, Entry>();
        readonly FlowFieldBuilder builder; readonly int capacity; long stamp;
        public int Builds { get; private set; }
        public int Hits { get; private set; }
        public int Count => map.Count;

        public FlowFieldCache(int capacity, NavCosts costs)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            this.capacity = capacity; builder = new FlowFieldBuilder(costs);
        }

        public FlowField Get(BlockerLayer layer, int goalX, int goalY, int cls)
        {
            goalX = Math.Min(Math.Max(goalX, 0), layer.Width - 1); goalY = Math.Min(Math.Max(goalY, 0), layer.Height - 1);
            var key = new Key(goalY * layer.Width + goalX, cls, layer.NavHash);
            if (map.TryGetValue(key, out var e)) { e.Stamp = ++stamp; Hits++; return e.Field; }
            if (map.Count >= capacity) Evict();
            Builds++;
            e = new Entry { Field = builder.Build(layer, goalX, goalY, cls), Stamp = ++stamp };
            map[key] = e;
            return e.Field;
        }

        void Evict()
        {
            Key victim = default; long low = long.MaxValue; bool any = false;
            foreach (var kv in map) if (kv.Value.Stamp < low) { low = kv.Value.Stamp; victim = kv.Key; any = true; }
            if (any) map.Remove(victim);
        }

        public void Flush() { map.Clear(); }
    }
}

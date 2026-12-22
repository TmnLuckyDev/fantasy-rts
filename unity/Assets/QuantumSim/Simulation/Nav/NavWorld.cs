// AI-235b: glue between the frame and the NavCore library (sources in Nav/Core, compiled into Quantum.Simulation, linked by NavCore.csproj: one copy).
// The frame owns the blockers (Global->NavMask); the BlockerLayer is a derived cache rebuilt per Update from the frame content, so a rollback needs
// nothing here. The FlowFieldCache is static and outside the frame: it is keyed by (goal, class, NavHash of the content), a miss only costs time.
// Statics are a pure cache plus the thread-bound layer; no rule reads any of them except through the content-keyed field.
namespace Quantum
{
    using System;
    using AshAndIron.NavCore;

    public static unsafe class NavWorld
    {
        public const int Land = 0, Water = 1, MaxCells = 16384, CacheCapacity = 1280, SkirmishCacheCapacity = 256; // AI-239: oracle group slots give every walker its own goal cell, so 1,000 walkers need about 1,000 fields in flight (capacity 128 thrashed: 117k builds in 1,200 ticks)
        static readonly FlowFieldCache cache = new FlowFieldCache(CacheCapacity, NavCosts.Hops);
        // AI-248a: the Skirmish ruleset has its own cache: ushort fields, 256 entries (at most 8 MB on 128 x 128). The cost model is a parameter of the ruleset (AI-278 c1): NavCosts.Hops here;
        // NavCosts.Octile10 would make the compact cache throw when a cost exceeds 65,534 (never with hops: at most 16,383).
        public static readonly NavCosts SkirmishCosts = NavCosts.Hops;
        static readonly FlowFieldCache skirmishCache = new FlowFieldCache(SkirmishCacheCapacity, SkirmishCosts, true);
        [ThreadStatic] static BlockerLayer layer;
        [ThreadStatic] static bool skirmish; // AI-248a: the thread's current match plays Skirmish (set by Begin from the frame, so a cache choice is a pure function of the frame)
        public static System.Collections.Generic.HashSet<long> KeysUsed; // AI-248a: bench diagnostic only (distinct (map cells, goal, class) keys asked); never read by a rule
        public static volatile bool FlushEveryTick; // gate hook (AI-235b): the cache is emptied at the start of every Update; results must not change

        public static BlockerLayer Layer => layer;
        public static FlowFieldCache Cache => cache;
        public static FlowFieldCache SkirmishCache => skirmishCache; // AI-248a
        public static bool IsSkirmish => skirmish; // AI-248a

        // AI-242: callers restore the base layer immediately after the current seat's walk query.
        internal static BlockerLayer SwapLayer(BlockerLayer replacement)
        {
            var old = layer;
            layer = replacement;
            return old;
        }

        // Start of every Update that routes: mirror the frame's blocker bytes into this thread's layer (SetMask updates NavHash incrementally; equal bytes cost a compare).
        public static BlockerLayer Begin(Frame f, int width, int height)
        {
            if (width * height > MaxCells) throw new ArgumentOutOfRangeException(nameof(width));
            if (layer == null || layer.Width != width || layer.Height != height) layer = new BlockerLayer(width, height);
            byte* src = f.Global->NavMask;
            int n = width * height;
            for (int i = 0; i < n; i++) layer.SetMask(i % width, i / width, src[i]);
            skirmish = f.Global->WMode == 1 && f.Global->WNavRuleset == 1; // AI-248a
            if (FlushEveryTick) lock (cache) { cache.Flush(); skirmishCache.Flush(); }
            return layer;
        }

        // The only writer of blockers during a tick (a system or command that places a building, wall or gate): frame first, the layer follows.
        public static void SetMask(Frame f, int width, int x, int y, byte mask)
        {
            f.Global->NavMask[y * width + x] = mask;
            if (layer != null && layer.Width == width) layer.SetMask(x, y, mask);
        }

        public static FlowField Field(int goalX, int goalY, int cls)
        {
            lock (cache)
            {
                if (KeysUsed != null) KeysUsed.Add(((long)Math.Min(Math.Max(goalY, 0), layer.Height - 1) * layer.Width + Math.Min(Math.Max(goalX, 0), layer.Width - 1)) << 8 | (uint)cls); // AI-248a
                return (skirmish ? skirmishCache : cache).Get(layer, goalX, goalY, cls); // AI-248a
            }
        }
    }
}

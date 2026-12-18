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
        public const int Land = 0, MaxCells = 16384, CacheCapacity = 1280; // AI-239: oracle group slots give every walker its own goal cell, so 1,000 walkers need about 1,000 fields in flight (capacity 128 thrashed: 117k builds in 1,200 ticks)
        static readonly FlowFieldCache cache = new FlowFieldCache(CacheCapacity, NavCosts.Hops);
        [ThreadStatic] static BlockerLayer layer;
        public static volatile bool FlushEveryTick; // gate hook (AI-235b): the cache is emptied at the start of every Update; results must not change

        public static BlockerLayer Layer => layer;
        public static FlowFieldCache Cache => cache;

        // Start of every Update that routes: mirror the frame's blocker bytes into this thread's layer (SetMask updates NavHash incrementally; equal bytes cost a compare).
        public static BlockerLayer Begin(Frame f, int width, int height)
        {
            if (width * height > MaxCells) throw new ArgumentOutOfRangeException(nameof(width));
            if (layer == null || layer.Width != width || layer.Height != height) layer = new BlockerLayer(width, height);
            byte* src = f.Global->NavMask;
            int n = width * height;
            for (int i = 0; i < n; i++) layer.SetMask(i % width, i / width, src[i]);
            if (FlushEveryTick) lock (cache) cache.Flush();
            return layer;
        }

        // The only writer of blockers during a tick (a system or command that places a building, wall or gate): frame first, the layer follows.
        public static void SetMask(Frame f, int width, int x, int y, byte mask)
        {
            f.Global->NavMask[y * width + x] = mask;
            if (layer != null && layer.Width == width) layer.SetMask(x, y, mask);
        }

        public static FlowField Field(int goalX, int goalY, int cls) { lock (cache) return cache.Get(layer, goalX, goalY, cls); }
    }
}

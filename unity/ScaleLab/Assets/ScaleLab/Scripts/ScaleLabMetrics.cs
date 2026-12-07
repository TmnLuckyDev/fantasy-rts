using System;
using AshAndIron.Scale.Sim;

namespace AshAndIron.ScaleLab
{
    /// <summary>Frame and marker statistics. All buffers are allocated once; per-frame work allocates nothing (ai-150 2.5).</summary>
    public sealed class ScaleLabMetrics
    {
        public const int RunCapacity = 1 << 16;        // frames per run (about 9 min at 120 Hz)
        const int LiveCapacity = 4096;                 // live ring (last 10 s)
        public const int SecondsCapacity = 1800;
        public const int SimWindowCapacity = 4096;

        // Live ring: interval (0.1 ms) and frame end time.
        readonly ushort[] liveInt = new ushort[LiveCapacity];
        readonly double[] liveTime = new double[LiveCapacity];
        int liveHead, liveCount;
        readonly ushort[] scratch = new ushort[RunCapacity];

        // Run recording.
        public readonly ushort[] RunInt = new ushort[RunCapacity];
        public readonly int[] RunTick = new int[RunCapacity];
        public int RunFrames;
        public bool Recording;
        public double RunStartTime;

        // Per-second samples.
        public readonly int[] SecTick = new int[SecondsCapacity], SecAlive = new int[SecondsCapacity], SecVisible = new int[SecondsCapacity],
            SecEngaged = new int[SecondsCapacity], SecFrames = new int[SecondsCapacity], SecGc = new int[SecondsCapacity], SecTicks = new int[SecondsCapacity];
        public int Seconds;
        double nextSecond;
        int lastGc, framesThisSecond, ticksAtSecond;

        // Sim cost per 20-tick window (ms per tick, mean over the window) and the tick that ended it.
        public readonly float[] SimWindowMs = new float[SimWindowCapacity];
        public readonly int[] SimWindowEnd = new int[SimWindowCapacity];
        public int SimWindows;
        long simAccum; int simTicks;

        // Render prep per frame (InstanceData + Overlay.Build + Submit), ms in 0.01 ms units.
        public readonly ushort[] RunPrep = new ushort[RunCapacity];

        double lastFrame = -1;
        public double LastIntervalMs;

        public void BeginRun(double now)
        {
            RunFrames = 0; Seconds = 0; SimWindows = 0; simAccum = 0; simTicks = 0;
            RunStartTime = now; nextSecond = now + 1.0; framesThisSecond = 0; ticksAtSecond = 0;
            lastGc = GC.CollectionCount(0);
            Recording = true;
            foreach (var m in ScaleMarkers.All) m.ResetRun();
        }

        /// <summary>Called once at the start of each frame with the frame-start timestamp (seconds).</summary>
        public void FrameStart(double now, int tick)
        {
            if (lastFrame >= 0)
            {
                var ms = (now - lastFrame) * 1000.0;
                LastIntervalMs = ms;
                var q = (ushort)Math.Min(65535, Math.Round(ms * 10.0));
                liveInt[liveHead] = q; liveTime[liveHead] = now;
                liveHead = (liveHead + 1) % LiveCapacity; if (liveCount < LiveCapacity) liveCount++;
                if (Recording && RunFrames < RunCapacity) { RunInt[RunFrames] = q; RunTick[RunFrames] = tick; RunFrames++; }
                framesThisSecond++;
            }
            lastFrame = now;
        }

        public void RecordPrep(double ms)
        {
            if (Recording && RunFrames > 0) RunPrep[RunFrames - 1] = (ushort)Math.Min(65535, Math.Round(ms * 100.0));
        }

        /// <summary>Per-second sampling of counts. Call every frame after the sim step.</summary>
        public void SampleSecond(double now, int tick, int alive, int visible, int engaged)
        {
            if (!Recording || now < nextSecond) return;
            if (Seconds < SecondsCapacity)
            {
                var gc = GC.CollectionCount(0);
                SecTick[Seconds] = tick; SecAlive[Seconds] = alive; SecVisible[Seconds] = visible; SecEngaged[Seconds] = engaged;
                SecFrames[Seconds] = framesThisSecond; SecGc[Seconds] = gc - lastGc; SecTicks[Seconds] = tick - ticksAtSecond;
                lastGc = gc; Seconds++;
            }
            framesThisSecond = 0; ticksAtSecond = tick;
            nextSecond += 1.0; if (nextSecond < now) nextSecond = now + 1.0;
        }

        public void AddTickCost(long stopwatchTicks, int tick)
        {
            simAccum += stopwatchTicks; simTicks++;
            if (simTicks < 20) return;
            if (Recording && SimWindows < SimWindowCapacity)
            {
                SimWindowMs[SimWindows] = (float)(simAccum * 1000.0 / System.Diagnostics.Stopwatch.Frequency / simTicks);
                SimWindowEnd[SimWindows] = tick; SimWindows++;
            }
            LastSimWindowMs = simAccum * 1000.0 / System.Diagnostics.Stopwatch.Frequency / simTicks;
            simAccum = 0; simTicks = 0;
        }
        public double LastSimWindowMs;

        /// <summary>Live stats over the last <paramref name="seconds"/> seconds.</summary>
        public void Live(double now, double seconds, out float fps, out float p50, out float p95, out float p99, out float max)
        {
            var n = 0;
            for (var k = 0; k < liveCount; k++)
            {
                var i = (liveHead - 1 - k + LiveCapacity) % LiveCapacity;
                if (now - liveTime[i] > seconds) break;
                scratch[n++] = liveInt[i];
            }
            Stats(scratch, n, out p50, out p95, out p99, out max, out var sum);
            fps = sum > 0 ? (float)(n / (sum / 10000.0)) : 0f;
        }

        /// <summary>Stats over run frames [from, to).</summary>
        public void RunStats(int from, int to, out float p50, out float p95, out float p99, out float max, out int count)
        {
            count = Math.Max(0, to - from);
            Array.Copy(RunInt, from, scratch, 0, count);
            Stats(scratch, count, out p50, out p95, out p99, out max, out _);
        }

        /// <summary>Nearest rank (AI-024 1.4): p_k = value at rank ceil(k*N/100). Sorts the first n entries of buf in place.</summary>
        public static void Stats(ushort[] buf, int n, out float p50, out float p95, out float p99, out float max, out double sum)
        {
            sum = 0;
            if (n == 0) { p50 = p95 = p99 = max = 0; return; }
            Array.Sort(buf, 0, n);
            for (var i = 0; i < n; i++) sum += buf[i];
            p50 = Rank(buf, n, 50) / 10f; p95 = Rank(buf, n, 95) / 10f; p99 = Rank(buf, n, 99) / 10f; max = buf[n - 1] / 10f;
        }

        public static int Rank(ushort[] sorted, int n, int k)
        {
            var r = (int)Math.Ceiling(k * n / 100.0);
            if (r < 1) r = 1;
            return sorted[r - 1];
        }

        public static float RankF(float[] sorted, int n, int k)
        {
            if (n == 0) return 0;
            var r = (int)Math.Ceiling(k * n / 100.0);
            if (r < 1) r = 1;
            return sorted[r - 1];
        }
    }
}

using System.Diagnostics;
using Unity.Profiling;

namespace AshAndIron.Scale.Sim
{
    /// <summary>One profiling marker: a ProfilerMarker for the Unity Profiler plus a Stopwatch accumulator that also works in release Web builds (ai-150 2.14).</summary>
    public sealed class ScaleMarker
    {
        public readonly string Name;
        readonly ProfilerMarker marker;
        long started;
        public long Accum;        // stopwatch ticks since the last Take
        public int Samples;
        public long RunAccum;     // stopwatch ticks since the run started
        public int RunSamples;

        public ScaleMarker(string name) { Name = name; marker = new ProfilerMarker(name); }

        public void Begin() { marker.Begin(); started = Stopwatch.GetTimestamp(); }
        public void End()
        {
            var d = Stopwatch.GetTimestamp() - started;
            Accum += d; Samples++; RunAccum += d; RunSamples++;
            marker.End();
        }

        public double RunTotalMs => RunAccum * 1000.0 / Stopwatch.Frequency;
        public void ResetRun() { RunAccum = 0; RunSamples = 0; Accum = 0; Samples = 0; }

        /// <summary>Milliseconds accumulated since the last call, then reset.</summary>
        public double TakeMs()
        {
            var ms = Accum * 1000.0 / Stopwatch.Frequency;
            Accum = 0; Samples = 0;
            return ms;
        }
    }

    public static class ScaleMarkers
    {
        public static readonly ScaleMarker Tick = new("Scale.Sim.Tick");
        public static readonly ScaleMarker Orders = new("Scale.Sim.Orders");
        public static readonly ScaleMarker Grid = new("Scale.Sim.Grid");
        public static readonly ScaleMarker FlowBuild = new("Scale.Sim.Flow.Build");
        public static readonly ScaleMarker TargetScan = new("Scale.Sim.TargetScan");
        public static readonly ScaleMarker Steer = new("Scale.Sim.Steer");
        public static readonly ScaleMarker Combat = new("Scale.Sim.Combat");
        public static readonly ScaleMarker ApplyDamage = new("Scale.Sim.ApplyDamage");
        public static readonly ScaleMarker Battalion = new("Scale.Sim.Battalion");
        public static readonly ScaleMarker Interp = new("Scale.Render.Interp");
        public static readonly ScaleMarker InstanceData = new("Scale.Render.InstanceData");
        public static readonly ScaleMarker Cull = new("Scale.Render.Cull");
        public static readonly ScaleMarker Submit = new("Scale.Render.Submit");
        public static readonly ScaleMarker OverlayBuild = new("Scale.Overlay.Build");
        public static readonly ScaleMarker Hud = new("Scale.HUD");

        public static readonly ScaleMarker[] All =
        {
            Tick, Orders, Grid, FlowBuild, TargetScan, Steer, Combat, ApplyDamage, Battalion,
            Interp, InstanceData, Cull, Submit, OverlayBuild, Hud
        };
    }
}

// AI-224 (Q-2): the slice step system (the commands moved to CommandSystem in AI-237, which runs before this one).
namespace Quantum
{
    using Photon.Deterministic;

    public unsafe class SliceSystem : SystemMainThread
    {
        public override void OnInit(Frame f) { if (!f.RuntimeConfig.World) SliceSim.InitWorld(f); }

        public override void Update(Frame f)
        {
            if (f.RuntimeConfig.World) return; // AI-237: a world match runs on WorldSystem
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Run(f);
            SliceMetrics.Add(f.IsVerified, (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
        }

        void Run(Frame f)
        {
            NavWorld.Begin(f, SliceSim.W, SliceSim.H); // AI-235b: mirror the frame's blocker bytes into the thread's layer
            SliceUnit** ptrs = stackalloc SliceUnit*[SliceSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[SliceSim.MaxActors];
            var a = new SliceSim.Actors { A = ptrs, E = ents };
            SliceSim.Collect(f, &a);
            SliceSim.Step(f, &a);
        }
    }
}

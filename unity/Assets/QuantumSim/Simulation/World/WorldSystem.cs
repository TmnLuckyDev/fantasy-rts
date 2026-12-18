// AI-237: the world step system. OnInit builds the match from the RuntimeConfig (RuntimeConfig.World); Update runs one 20 Hz step after CommandSystem applied the
// tick's orders. A match that is not a world match (the AI-224 slice) is left to SliceSystem.
namespace Quantum
{
    public unsafe class WorldSystem : SystemMainThread
    {
        public override void OnInit(Frame f) { if (f.RuntimeConfig.World) WorldSim.InitWorld(f); }

        public override void Update(Frame f)
        {
            if (!f.RuntimeConfig.World) return;
            var nav = WorldNav.Get(f.Global->WMap); NavWorld.Begin(f, nav.W, nav.H);
            WorldUnit** ptrs = stackalloc WorldUnit*[WorldSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[WorldSim.MaxActors];
            var a = new WorldSim.Actors { A = ptrs, E = ents };
            WorldSim.Collect(f, &a);
            WorldSim.Step(f, &a);
        }
    }
}

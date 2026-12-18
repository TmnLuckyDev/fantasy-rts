// AI-237: the command dispatch, moved out of SliceSystem (AI-236 asked for it). One system applies this tick's player commands (player 0 then 1, in send order) for
// both rule sets, before the step systems run: OrderCommand goes through SimCommands.Apply (the slice or the world view of the frame, by Global->WMode),
// the legacy SliceCommand ops (spawn, scale, direct build) stay for the AI-224/226 slice runs.
namespace Quantum
{
    using Photon.Deterministic;

    public unsafe class CommandSystem : SystemMainThread
    {
        public override void Update(Frame f)
        {
            if (f.RuntimeConfig.World) RunWorld(f); else RunSlice(f);
        }

        void RunWorld(Frame f)
        {
            var nav = WorldNav.Get(f.Global->WMap); NavWorld.Begin(f, nav.W, nav.H);
            WorldUnit** ptrs = stackalloc WorldUnit*[WorldSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[WorldSim.MaxActors];
            var a = new WorldSim.Actors { A = ptrs, E = ents };
            for (int player = 0; player < 2; player++)
            {
                int n = f.GetPlayerCommandCount(player);
                for (int i = 0; i < n; i++)
                {
                    if (!(f.GetPlayerCommand(player, i) is OrderCommand oc)) continue;
                    WorldSim.Collect(f, &a); // structural changes of the previous command are visible to the next one
                    string why = SimCommands.Apply(f, null, &a, player, oc.Bad ? new SimOrder(-1) : oc.Order);
                    if (why == "") f.Global->Accepted++; else f.Global->Rejected++;
                }
            }
        }

        void RunSlice(Frame f)
        {
            NavWorld.Begin(f, SliceSim.W, SliceSim.H);
            SliceUnit** ptrs = stackalloc SliceUnit*[SliceSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[SliceSim.MaxActors];
            var a = new SliceSim.Actors { A = ptrs, E = ents };
            for (int player = 0; player < 2; player++)
            {
                int n = f.GetPlayerCommandCount(player);
                for (int i = 0; i < n; i++)
                {
                    var raw = f.GetPlayerCommand(player, i);
                    if (raw is OrderCommand oc) // AI-236: the command layer (ownership validation, then the rule)
                    {
                        SliceSim.Collect(f, &a);
                        string why = SimCommands.Apply(f, &a, player, oc.Bad ? new SimOrder(-1) : oc.Order); // an undecodable stream is a bad_kind rejection, counted and hashed
                        if (why == "") f.Global->Accepted++; else f.Global->Rejected++;
                        continue;
                    }
                    if (!(raw is SliceCommand c)) continue;
                    SliceSim.Collect(f, &a); // structural changes of the previous command (spawn, foundation) are visible to the next one
                    string reason; bool count = true;
                    switch (c.Op)
                    {
                        case SliceCommand.OpSpawn: SliceSim.SpawnExtras(f, player); reason = ""; count = false; break;
                        case SliceCommand.OpBuild: reason = SliceSim.TryBuild(f, &a, player, c.Id, c.X, c.Y, out _); break;
                        case SliceCommand.OpScale: SliceSim.ScaleTopUp(f, &a, player, c.X); reason = ""; count = false; break;
                        default:
                            if (c.Count > 1)
                            {
                                reason = "no_unit";
                                for (int j = 0; j < c.Count; j++) if (SliceSim.Issue(f, &a, player, c.Id + j, c.Op, c.X, c.Y, c.Op == SliceSim.Attack ? c.Target + j : c.Target) == "") reason = "";
                            }
                            else reason = SliceSim.Issue(f, &a, player, c.Id, c.Op, c.X, c.Y, c.Target);
                            break;
                    }
                    if (count) { if (reason == "") f.Global->Accepted++; else f.Global->Rejected++; }
                }
            }
        }
    }
}

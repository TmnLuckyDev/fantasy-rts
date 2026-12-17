// AI-224 (Q-2): one system per tick, in oracle order: apply this tick's commands (player 0 then 1, in send order), then step the units.
namespace Quantum
{
    using Photon.Deterministic;

    public unsafe class SliceSystem : SystemMainThread
    {
        public override void OnInit(Frame f) { SliceSim.InitWorld(f); }

        public override void Update(Frame f)
        {
            long t0 = System.Diagnostics.Stopwatch.GetTimestamp();
            Run(f);
            SliceMetrics.Add(f.IsVerified, (System.Diagnostics.Stopwatch.GetTimestamp() - t0) * 1000.0 / System.Diagnostics.Stopwatch.Frequency);
        }

        void Run(Frame f)
        {
            NavWorld.Begin(f, SliceSim.W, SliceSim.H); // AI-235b: mirror the frame's blocker bytes into the thread's layer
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
            SliceSim.Collect(f, &a);
            SliceSim.Step(f, &a);
        }
    }
}

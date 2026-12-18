// AI-235b gate: the same AI-226 bot script (plus scripted blocker changes) runs twice through the real SliceSystem on FrameEmulator frames, once with the warm
// static FlowFieldCache and once with the cache flushed at the start of every tick. Every tick's frame checksum must be equal; the scale bench reuses ScalePlan.
// -executeMethod AshAndIron.QuantumSpike.Editor.NavFlushGate.Run [-gateTicks 1200] [-gatePerTeam 100]; prints NAV_FLUSH_GATE_OK ticks=.. checksums=.. builds=.. or NAV_FLUSH_GATE_FAILED.
using System;
using System.Collections.Generic;
using Photon.Deterministic;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class NavFlushGate
    {
        static string Arg(string name, string def) { var a = Environment.GetCommandLineArgs(); for (var i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1]; return def; }

        public static void Run()
        {
            try
            {
                int ticks = int.Parse(Arg("-gateTicks", "1200")), perTeam = int.Parse(Arg("-gatePerTeam", "100"));
                NavWorld.Cache.Flush(); NavWorld.FlushEveryTick = false; int b0 = NavWorld.Cache.Builds;
                var warm = One(ticks, perTeam); int warmBuilds = NavWorld.Cache.Builds - b0;
                NavWorld.Cache.Flush(); NavWorld.FlushEveryTick = true; b0 = NavWorld.Cache.Builds;
                var cold = One(ticks, perTeam); int coldBuilds = NavWorld.Cache.Builds - b0;
                NavWorld.FlushEveryTick = false;
                int diff = 0, first = -1; for (int i = 0; i < warm.Count; i++) if (warm[i] != cold[i]) { diff++; if (first < 0) first = i; }
                bool distinct = new HashSet<ulong>(warm).Count > ticks / 4;
                if (diff != 0 || !distinct || coldBuilds <= warmBuilds) { Debug.LogError($"NAV_FLUSH_GATE_FAILED diff={diff} first={first} distinct={distinct} warmBuilds={warmBuilds} coldBuilds={coldBuilds}"); EditorApplication.Exit(1); return; }
                Debug.Log($"NAV_FLUSH_GATE_OK ticks={ticks} perTeam={perTeam} checksums={warm.Count} differing=0 warmBuilds={warmBuilds} coldBuilds={coldBuilds} last={warm[warm.Count - 1]:X16}");
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError("NAV_FLUSH_GATE_FAILED " + e); EditorApplication.Exit(1); }
        }

        static List<ulong> One(int ticks, int perTeam)
        {
            using var emulator = new FrameEmulator(new FrameEmulator.Args
            {
                Systems = new SystemBase[] { new CommandSystem(), new SliceSystem() }, SimulationConfig = FrameEmulator.CreateSimulationConfig(),
                SessionConfig = new DeterministicSessionConfig { PlayerCount = 2, UpdateFPS = 20 }, AssetSerializer = new QuantumUnityJsonSerializer()
            });
            var sums = new List<ulong>(); int phase = -1;
            for (int t = 0; t < ticks; t++)
            {
                if (t >= 10 && (t - 10) / 100 != phase)
                {
                    phase = (t - 10) / 100;
                    for (int seat = 0; seat < 2; seat++) { int s = seat; ScalePlan.Phase(phase, s, perTeam, c => emulator.AddCommand(s, c)); }
                }
                // scripted blocker changes (what a placed building or wall does): a 2x2 rock toggles in the open ground every 60 ticks, written to the frame's blocker array
                if (t > 0 && t % 60 == 0)
                {
                    int k = t / 60, x = 6 + (k * 7) % 22, y = 3 + (k * 5) % 18; bool open = k % 2 == 0;
                    for (int dy = 0; dy < 2; dy++) for (int dx = 0; dx < 2; dx++) NavWorld.SetMask(emulator.Frame, SliceTables.Width, x + dx, y + dy, (byte)(open ? 1 : 0));
                }
                emulator.Step();
                sums.Add((ulong)emulator.Frame.CalculateChecksum());
            }
            return sums;
        }
    }
}

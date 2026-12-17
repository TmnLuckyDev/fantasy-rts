// AI-226 (Q-3): headless scale bench in the editor (FrameEmulator, real SliceSystem, the same ScalePlan bot as the cloud client, no session).
// -executeMethod AshAndIron.QuantumSpike.Editor.SliceScaleBench.Run -benchTicks 1200 ; prints SCALE_BENCH lines per scale with a per-order cost profile.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using Photon.Deterministic;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class SliceScaleBench
    {
        static string Arg(string name, string def) { var a = Environment.GetCommandLineArgs(); for (var i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1]; return def; }

        public static void Run()
        {
            try
            {
                int ticks = int.Parse(Arg("-benchTicks", "1200"));
                foreach (var perTeam in new[] { 15, 100, 500 }) One(perTeam, ticks);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogError("SCALE_BENCH_FAILED " + e); EditorApplication.Exit(1); }
        }

        static void One(int perTeam, int ticks)
        {
            using var emulator = new FrameEmulator(new FrameEmulator.Args
            {
                Systems = new SystemBase[] { new CommandSystem(), new SliceSystem() }, SimulationConfig = FrameEmulator.CreateSimulationConfig(),
                SessionConfig = new DeterministicSessionConfig { PlayerCount = 2, UpdateFPS = 20 }, AssetSerializer = new QuantumUnityJsonSerializer()
            });
            SliceMetrics.Take(true); SliceMetrics.TakeProf(); SliceMetrics.Profile = true;
            var ms = new List<double>(); var sw = new Stopwatch(); int phase = -1, units = 0, maxUnits = 0;
            for (int t = 0; t < ticks; t++)
            {
                if (t >= 10 && (t - 10) / 100 != phase)
                {
                    phase = (t - 10) / 100;
                    for (int seat = 0; seat < 2; seat++) { int s = seat; ScalePlan.Phase(phase, s, perTeam, c => emulator.AddCommand(s, c)); }
                }
                sw.Restart(); emulator.Step(); sw.Stop(); if (t >= 20) ms.Add(sw.Elapsed.TotalMilliseconds);
                if (t % 20 == 0) { units = 0; var it = emulator.Frame.Filter<SliceUnit>(); while (it.NextUnsafe(out _, out _)) units++; if (units > maxUnits) maxUnits = units; }
            }
            var a = ms.ToArray(); Array.Sort(a); double sum = 0; foreach (var v in a) sum += v;
            var prof = SliceMetrics.TakeProf(); SliceMetrics.Profile = false; double f = 1000.0 / Stopwatch.Frequency / ticks;
            var bytes = emulator.Frame.Serialize(Photon.Deterministic.DeterministicFrameSerializeMode.Serialize);
            var s2 = Stopwatch.StartNew(); emulator.Frame.Serialize(Photon.Deterministic.DeterministicFrameSerializeMode.Serialize); s2.Stop();
            var mem = emulator.Frame.GetMemoryStats(); Debug.Log($"SCALE_MEM perTeam={perTeam} entities={mem.EntityCount} entityBytes={mem.EntityTotalMemory} heap=[{mem.HeapStats}]");
            Debug.Log($"SCALE_BENCH perTeam={perTeam} unitsEnd={units} unitsMax={maxUnits} ticks={ticks} ms_avg={sum / a.Length:F3} p95={a[(int)(a.Length * .95)]:F3} p99={a[(int)(a.Length * .99)]:F3} max={a[a.Length - 1]:F3} " +
                      $"stateBytes={bytes.Length} serializeMs={s2.Elapsed.TotalMilliseconds:F2} perTickMs idle={prof[0] * f:F3} move={prof[1] * f:F3} attack={prof[2] * f:F3} gather={prof[3] * f:F3} build={prof[4] * f:F3}");
        }
    }
}

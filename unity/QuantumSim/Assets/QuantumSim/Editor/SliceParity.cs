// AI-224 (Q-2): the Quantum side of the parity run, headless in the editor (batchmode, no session, no cloud): the AI-221 replay script is mapped
// onto SliceCommands and stepped through Quantum.Testing.FrameEmulator with the real SliceSystem. Writes the same SUMMARY blocks as Tools/OracleRunner.
// -executeMethod AshAndIron.QuantumSpike.Editor.SliceParity.Run -parityScript <file> -parityOut <file> [-parityExtras 1]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Photon.Deterministic;
using Quantum;
using Quantum.Testing;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class SliceParity
    {
        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (var i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return null;
        }

        public static void Run()
        {
            try { Execute(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("SLICE_PARITY_FAILED " + e); EditorApplication.Exit(1); }
        }

        static void Execute()
        {
            // AI-236: the AI-221 script is played through the command layer (SimScript -> OrderCommand -> SimCommands.Apply), not mapped onto slice ops.
            var script = SimScript.Parse(File.ReadAllText(Arg("-parityScript"))); int ticks = script.Ticks, every = script.Every;            using var emulator = new FrameEmulator(new FrameEmulator.Args
            {
                Systems = new SystemBase[] { new CommandSystem(), new SliceSystem() },
                SimulationConfig = FrameEmulator.CreateSimulationConfig(),
                SessionConfig = new DeterministicSessionConfig { PlayerCount = 2, UpdateFPS = 20 }
            });
            var frame = emulator.Frame; var o = new StringBuilder();
            o.Append(SliceSummary.Format(frame));
            var sw = new Stopwatch(); double total = 0, worst = 0;
            for (int t = 0; t < ticks; t++)
            {
                if (t == 0 && Arg("-parityExtras") != "0") { emulator.AddCommand(0, SliceCommand.Of(SliceCommand.OpSpawn, 0, 0, 0, 0)); emulator.AddCommand(1, SliceCommand.Of(SliceCommand.OpSpawn, 0, 0, 0, 0)); }
                script.Feed(t, (seat, order) => emulator.AddCommand(seat, OrderCommand.Of(order)));
                sw.Restart(); emulator.Step(); sw.Stop();
                double ms = sw.Elapsed.TotalMilliseconds; total += ms; if (t > 0 && ms > worst) worst = ms;
                if ((t + 1) % every == 0 || t + 1 == ticks) o.Append(SliceSummary.Format(frame));
            }
            File.WriteAllText(Arg("-parityOut"), o.ToString(), new UTF8Encoding(false));
            int actors = 0; var it = frame.Filter<SliceUnit>(); while (it.NextUnsafe(out _, out _)) actors++;
            Debug.Log($"SLICE_PARITY_DONE ticks={ticks} actors={actors} rules={SliceTables.RulesSha} ms_per_tick_avg={total / ticks:F4} ms_per_tick_max={worst:F4} total_ms={total:F1}");
        }
    }
}

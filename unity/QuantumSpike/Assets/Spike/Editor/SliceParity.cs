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

        struct Cmd { public int tick, seat; public SliceCommand command; }

        static void Execute()
        {
            var ic = CultureInfo.InvariantCulture; var rows = File.ReadAllText(Arg("-parityScript")).Replace("\r", "").Split('\n');
            int ticks = int.Parse(rows[3].Substring(6), ic), every = int.Parse(rows[4].Substring(6), ic);
            var cmds = new List<Cmd>();
            for (int i = 5; i < rows.Length; i++)
            {
                if (rows[i].Length == 0) continue;
                var f = rows[i].Split(new[] { ' ' }, 11);
                int tick = int.Parse(f[1], ic), seat = int.Parse(f[2], ic), id = f[4] == "-" ? 0 : int.Parse(f[4].Split(',')[0], ic), x = int.Parse(f[5], ic), y = int.Parse(f[6], ic), target = int.Parse(f[9], ic);
                string extra = f.Length > 10 ? f[10] : ""; SliceCommand c;
                if (f[3] == "Build" && extra == "Barracks") c = SliceCommand.Of(SliceCommand.OpBuild, id, x, y, 0);
                else if (f[3] == "Issue" && extra == "Move") c = SliceCommand.Of(SliceCommand.OpMove, id, x, y, 0);
                else if (f[3] == "Issue" && extra == "Attack") c = SliceCommand.Of(SliceCommand.OpAttack, id, x, y, target);
                else if (f[3] == "Issue" && extra == "Gather") c = SliceCommand.Of(SliceCommand.OpGather, id, x, y, 0);
                else if (f[3] == "Issue" && extra == "Stop") c = SliceCommand.Of(SliceCommand.OpStop, id, x, y, 0);
                else throw new InvalidOperationException("order outside the slice: " + rows[i]);
                cmds.Add(new Cmd { tick = tick, seat = seat, command = c });
            }
            using var emulator = new FrameEmulator(new FrameEmulator.Args
            {
                Systems = new SystemBase[] { new SliceSystem() },
                SimulationConfig = FrameEmulator.CreateSimulationConfig(),
                SessionConfig = new DeterministicSessionConfig { PlayerCount = 2, UpdateFPS = 20 }
            });
            var frame = emulator.Frame; var o = new StringBuilder(); int at = 0;
            o.Append(SliceSummary.Format(frame));
            var sw = new Stopwatch(); double total = 0, worst = 0;
            for (int t = 0; t < ticks; t++)
            {
                if (t == 0 && Arg("-parityExtras") != "0") { emulator.AddCommand(0, SliceCommand.Of(SliceCommand.OpSpawn, 0, 0, 0, 0)); emulator.AddCommand(1, SliceCommand.Of(SliceCommand.OpSpawn, 0, 0, 0, 0)); }
                while (at < cmds.Count && cmds[at].tick == t) { emulator.AddCommand(cmds[at].seat, cmds[at].command); at++; }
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

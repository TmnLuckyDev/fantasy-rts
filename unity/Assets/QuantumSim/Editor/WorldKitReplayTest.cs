// AI-301d: a session replay with hero kits. A loadout script is played while its commands are recorded, the recording is parsed and played again, and both
// runs must give the same frame checksum on every tick (learned skills, cooldowns and kit effects live in the frame). The recording is also written out, so
// the oracle runner can play it.
// -executeMethod AshAndIron.QuantumSpike.Editor.WorldKitReplayTest.Run [-kitRecording <file>]   -> AI301D_KIT_REPLAY_OK ticks=N or AI301D_KIT_REPLAY_FAILED <what>
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Quantum;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class WorldKitReplayTest
    {
        public static void Run()
        {
            try { Execute(); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogError("AI301D_KIT_REPLAY_FAILED " + e); EditorApplication.Exit(1); }
        }

        static void Execute()
        {
            var args = Environment.GetCommandLineArgs();
            int commands = 0, ticks = 0;
            foreach (var name in new[] { "p1-loadout-banner.replay", "p1-loadout-warchief-b.replay" })
            {
                var path = Path.Combine(Path.GetDirectoryName(UnityEngine.Application.dataPath), "QuantumSim", "Parity", name);
                var script = SimScript.Parse(File.ReadAllText(path));
                var live = Play(script, out string recording, out int count);
                if (!recording.Contains("\nloadout 0 ") || !recording.Contains(" LearnSkill ") || !recording.Contains(" SkillCast ")) throw new Exception(name + ": the recording has no kit");
                var again = Play(SimScript.Parse(recording), out _, out _);
                for (int t = 0; t < live.Count; t++)
                    if (live[t] != again[t]) throw new Exception(name + ": replay differs at tick " + (t + 1));
                for (int i = 0; i < args.Length - 1; i++)
                    if (args[i] == "-kitRecording") File.WriteAllText(args[i + 1] + "-" + name, recording, new UTF8Encoding(false));
                commands += count; ticks += live.Count;
            }
            Debug.Log("AI301D_KIT_REPLAY_OK ticks=" + ticks + " commands=" + commands);
        }

        static List<ulong> Play(SimScript script, out string recording, out int commands)
        {
            using var emulator = WorldParity.Make(script);
            var frame = emulator.Frame;
            var recorder = new QuantumCommandRecorder(script, frame.Number);
            var checksums = new List<ulong>(script.Ticks);
            for (int tick = 0; tick < script.Ticks; tick++)
            {
                script.Feed(tick, (seat, order) => emulator.AddCommand(seat, OrderCommand.Of(order)));
                emulator.Step();
                recorder.RecordFrame(frame);
                checksums.Add((ulong)frame.CalculateChecksum());
            }
            recording = recorder.Complete();
            commands = recorder.CommandCount;
            return checksums;
        }
    }
}

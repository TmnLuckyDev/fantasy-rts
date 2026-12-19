using System;
using System.IO;
using System.Linq;
using System.Text;
using Quantum;
using UnityEditor;
using Debug = UnityEngine.Debug;

namespace AshAndIron.QuantumSpike.Editor
{
    public static unsafe class QuantumReplay
    {
        public static void Record() => Run(() => Execute(Arguments("-replayInput").Single(),
            Arguments("-replayChecksum").Single(), Arguments("-replayRecording").Single()));

        public static void Play() => Run(() =>
        {
            var inputs = Arguments("-replayInput");
            var traces = Arguments("-replayChecksum");
            if (inputs.Length == 0 || inputs.Length != traces.Length)
                throw new ArgumentException("Supply a -replayChecksum for each -replayInput.");

            for (int i = 0; i < inputs.Length; ++i)
                Execute(inputs[i], traces[i]);
        });

        static void Run(Action run)
        {
            try
            {
                run();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogError("AI246_REPLAY_FAILED " + e);
                EditorApplication.Exit(1);
            }
        }

        static string[] Arguments(string name)
        {
            var args = Environment.GetCommandLineArgs();
            return args.Select((arg, index) => (arg, index)).Where(pair => pair.arg == name)
                .Select(pair => pair.index + 1 < args.Length ? args[pair.index + 1] : throw new ArgumentException(name))
                .ToArray();
        }

        static void Execute(string input, string tracePath, string recording = null)
        {
            var script = SimScript.Parse(File.ReadAllText(input));
            if (script.Ticks < 0 || script.Every < 1)
                throw new FormatException("The replay needs a nonnegative tick count and a positive interval.");
            if (script.Rows.Any(row => row.Tick < 0 || row.Tick >= script.Ticks || row.Seat < 0 || row.Seat >= 2))
                throw new FormatException("A command tick or seat is outside the replay.");

            using var emulator = WorldParity.Make(script);
            var frame = emulator.Frame;
            var recorder = recording == null ? null : new QuantumCommandRecorder(script, frame.Number);
            using var trace = new StreamWriter(tracePath, false, new UTF8Encoding(false)) { NewLine = "\n" };
            var checksums = new ReplayChecksums(frame, trace, script.Ticks);
            checksums.Write(0);
            for (int tick = 0; tick < script.Ticks; ++tick)
            {
                script.Feed(tick, (seat, order) => emulator.AddCommand(seat, OrderCommand.Of(order)));
                emulator.Step();
                recorder?.RecordFrame(frame);
                checksums.Write(tick + 1);
            }

            if (recorder != null)
                File.WriteAllText(recording, recorder.Complete(), new UTF8Encoding(false));

            Debug.Log($"AI246_REPLAY_DONE mode={(recorder == null ? "play" : "record")} input={Path.GetFileName(input)} " +
                $"ticks={script.Ticks} commands={recorder?.CommandCount ?? script.Rows.Count} " +
                $"accepted={frame.Global->Accepted} rejected={frame.Global->Rejected}");
        }
    }
}

// AI-231: proves Quantum local mode (DeterministicGameMode.Local, no Photon connection, no AppId) runs the slice sim.
// Editor: -executeMethod AshAndIron.QuantumSpike.Editor.LocalModeProbeEntry.Run opens the SDK scene (its QuantumRunnerLocalDebug starts a local session) in play mode.
// This probe waits for that runner, sends the two spawn commands, lets the sim run and logs LOCAL_MODE_OK / LOCAL_MODE_FAILED, then quits the editor.
using System;
using Quantum;
using UnityEngine;

namespace AshAndIron.QuantumSpike
{
    public class LocalModeProbe : MonoBehaviour
    {
        public const string Arg = "-localProbe";
        float started; bool sent; int ticksWanted = 100;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), Arg) < 0) return;
            new GameObject("LocalModeProbe").AddComponent<LocalModeProbe>();
        }

        void Start() { started = Time.realtimeSinceStartup; }

        void Finish(int code, string line)
        {
            Debug.Log(line);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.Exit(code);
#else
            Application.Quit(code);
#endif
        }

        void Update()
        {
            if (Time.realtimeSinceStartup - started > 90f) { Finish(5, "LOCAL_MODE_FAILED timeout runner=" + (QuantumRunner.Default != null)); return; }
            var runner = QuantumRunner.Default; if (runner == null || runner.Session == null) return;
            var game = runner.Game; var f = game?.Frames.Verified; if (f == null) return;
            if (!sent)
            {
                game.SendCommand(0, SliceCommand.Of(SliceCommand.OpSpawn, 0, 0, 0, 0)); game.SendCommand(1, SliceCommand.Of(SliceCommand.OpSpawn, 0, 0, 0, 0));
                sent = true; return;
            }
            if (f.Number < ticksWanted) return;
            unsafe
            {
                int units = 0; var it = f.Filter<SliceUnit>(); while (it.NextUnsafe(out _, out _)) units++;
                bool local = runner.Session.GameMode == Photon.Deterministic.DeterministicGameMode.Local;
                var sum = SliceSummary.Format(f).Split('\n');
                Finish(local && units > 0 ? 0 : 6, (local && units > 0 ? "LOCAL_MODE_OK" : "LOCAL_MODE_FAILED") + $" mode={runner.Session.GameMode} tick={f.Number} units={units} network={(runner.NetworkClient != null)} {sum[1]} {sum[2]}");
            }
        }
    }
}

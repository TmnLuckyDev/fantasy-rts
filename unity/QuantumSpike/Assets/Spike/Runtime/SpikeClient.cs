// AI-218 Q-1 spike: headless Quantum client. Joins a room on the Photon dev app, runs an empty sim,
// logs frame numbers and checksum results to a file, quits after a duration.
// Args: -spikeRoom <name> -spikeSeconds <n> -spikeLog <file> [-spikeRegion eu]
using System;
using System.IO;
using System.Text;
using Photon.Realtime;
using Quantum;
using UnityEngine;

namespace AshAndIron.QuantumSpike
{
    public class SpikeClient : MonoBehaviour
    {
        const string Tag = "SPIKE";
        string room = "ash-spike-default", logPath; float seconds = 330f;
        QuantumRunner runner; RealtimeClient client;
        float started, nextLog; int checksums, errors, lastFrame; string state = "init";
        StreamWriter log;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-spikeRoom") < 0) return;
            new GameObject("SpikeClient").AddComponent<SpikeClient>();
        }

        static string Arg(string name, string def)
        {
            var a = Environment.GetCommandLineArgs();
            for (var i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            return def;
        }

        void W(string line)
        {
            var s = $"{DateTime.UtcNow:HH:mm:ss.fff} t={(Time.realtimeSinceStartup - started):F1} {line}";
            log?.WriteLine(s); log?.Flush(); Debug.Log(Tag + " " + s);
        }

        async void Start()
        {
            DontDestroyOnLoad(gameObject);
            Application.runInBackground = true; Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0;
            room = Arg("-spikeRoom", room); seconds = float.Parse(Arg("-spikeSeconds", "330"));
            logPath = Arg("-spikeLog", Path.Combine(Application.persistentDataPath, "spike.log"));
            log = new StreamWriter(logPath, false, new UTF8Encoding(false));
            started = Time.realtimeSinceStartup;
            QuantumCallback.Subscribe(this, (CallbackChecksumComputed c) => { checksums++; W($"CHECKSUM frame={c.Frame} value={(uint)c.Checksum:X8}"); });
            QuantumCallback.Subscribe(this, (CallbackChecksumError c) => { errors++; W($"CHECKSUM_ERROR frame={c.Error.Tick}"); });
            QuantumCallback.Subscribe(this, (CallbackPluginDisconnect c) => W("PLUGIN_DISCONNECT " + c.Reason));
            QuantumCallback.Subscribe(this, (CallbackPollInput c) => { });
            try
            {
                state = "connecting";
                var settings = new AppSettings(PhotonServerSettings.Global.AppSettings);
                var region = Arg("-spikeRegion", "eu"); if (!string.IsNullOrEmpty(region)) settings.FixedRegion = region;
                W("connecting region=" + settings.FixedRegion + " room=" + room);
                client = await MatchmakingExtensions.ConnectToRoomAsync(new MatchmakingArguments
                {
                    PhotonSettings = settings, PluginName = "QuantumPlugin", MaxPlayers = Quantum.Input.MAX_COUNT,
                    RoomName = room, UserId = Guid.NewGuid().ToString()
                });
                W("joined room players=" + client.CurrentRoom.PlayerCount + " region=" + client.CurrentRegion);
                state = "starting";
                using var scope = new ConnectionServiceScope(client);
                var args = new SessionRunner.Arguments();
                args.InitForMultiplayer(new RuntimeConfig(), client, client.UserId);
                runner = (QuantumRunner)await SessionRunner.StartAsync(args);
                runner.Game.AddPlayer(new RuntimePlayer());
                state = "running"; started = Time.realtimeSinceStartup; nextLog = 0;
                W("SESSION_STARTED");
            }
            catch (Exception e) { W("FAILED " + e); state = "failed"; Finish(2); }
        }

        void Update()
        {
            if (state != "running") return;
            var t = Time.realtimeSinceStartup - started;
            var f = runner.Game.Frames.Verified;
            if (f != null) lastFrame = f.Number;
            if (t >= nextLog)
            {
                nextLog = t + 5f;
                W($"TICK verified={lastFrame} predicted={runner.Game.Frames.Predicted?.Number} players={client.CurrentRoom?.PlayerCount} checksums={checksums} errors={errors}");
            }
            if (t >= seconds)
            {
                W($"DONE frames={lastFrame} checksums={checksums} errors={errors}");
                Finish(errors == 0 && checksums > 0 ? 0 : 1);
            }
        }

        void Finish(int code) { state = "done"; log?.Flush(); Application.Quit(code); }
    }
}

// AI-218 Q-1 spike: headless Quantum client. Joins a room on the Photon dev app, runs an empty sim,
// logs frame numbers and checksum results to a file, quits after a duration.
// Args: -spikeRoom <name> -spikeSeconds <n> -spikeLog <file> [-spikeRegion eu] [-spikeSlice 1]
// AI-224 (Q-2): with -spikeSlice 1 each client also plays its team of the sim slice (a scripted bot sending SliceCommands) and logs the slice state.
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
        bool slice; int slot = -1, botStep;
        double statMax;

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
            slice = Arg("-spikeSlice", "0") == "1";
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
                if (slice) LogSlice();
            }
            if (slice) Bot();
            if (t >= seconds)
            {
                W($"DONE frames={lastFrame} checksums={checksums} errors={errors}");
                Finish(errors == 0 && checksums > 0 ? 0 : 1);
            }
        }

        // ---- AI-224 slice bot ------------------------------------------------------------------------------------------------------------
        // One order list per team, due at a verified sim tick (20 ticks = 1 s). Same ids as the parity script; the team is the sender's player slot.
        unsafe void Bot()
        {
            var f = runner.Game.Frames.Verified; if (f == null) return;
            if (slot < 0) { var local = runner.Game.Session.LocalPlayers; if (local == null || local.Count == 0) return; slot = (int)local[0]; W("SLICE_SLOT " + slot); }
            int tick = f.Global->Tick;
            while (botStep < Script.Length && tick >= Script[botStep].tick)
            {
                var s = Script[botStep++]; if (s.team != slot) continue;
                var r = runner.Game.AddCommand(SliceCommand.Of(s.op, s.id, s.x, s.y, s.target));
                W($"SLICE_CMD tick={tick} op={s.op} id={s.id} -> {r}");
            }
        }

        struct Step { public int tick, team, op, id, x, y, target; public Step(int tick, int team, int op, int id, int x = 0, int y = 0, int target = 0) { this.tick = tick; this.team = team; this.op = op; this.id = id; this.x = x; this.y = y; this.target = target; } }
        static readonly Step[] Script = BuildScript();
        static Step[] BuildScript()
        {
            var l = new System.Collections.Generic.List<Step>();
            for (int t = 0; t < 2; t++) l.Add(new Step(10, t, SliceCommand.OpSpawn, 0));
            foreach (var id in new[] { 2, 3, 12, 13, 14, 15, 16, 17 }) l.Add(new Step(40, 0, SliceCommand.OpGather, id));
            l.Add(new Step(40, 0, SliceCommand.OpBuild, 4, 9, 9)); l.Add(new Step(40, 0, SliceCommand.OpMove, 5, 24, 13)); l.Add(new Step(40, 0, SliceCommand.OpMove, 6, 24, 12));
            foreach (var id in new[] { 8, 9, 22, 23, 24, 25, 26 }) l.Add(new Step(40, 1, SliceCommand.OpGather, id));
            l.Add(new Step(40, 1, SliceCommand.OpBuild, 10, 26, 9)); // seat 1 builds too (the oracle allows seat 0 only)
            l.Add(new Step(250, 0, SliceCommand.OpAttack, 5, 0, 0, 11)); l.Add(new Step(250, 0, SliceCommand.OpAttack, 6, 0, 0, 11));
            l.Add(new Step(700, 0, SliceCommand.OpMove, 5, 12, 13)); l.Add(new Step(700, 0, SliceCommand.OpMove, 6, 12, 12));
            // a late raid: the four far-corner Grunts walk across the map (through the passage queue) onto the home Footmen
            for (int i = 0; i < 4; i++) l.Add(new Step(1400, 1, SliceCommand.OpAttack, 27 + i, 0, 0, 18 + i));
            for (int i = 0; i < 4; i++) l.Add(new Step(1700, 0, SliceCommand.OpAttack, 18 + i, 0, 0, 27 + i));
            l.Sort((a, b) => a.tick.CompareTo(b.tick));
            return l.ToArray();
        }

        unsafe void LogSlice()
        {
            var f = runner.Game.Frames.Verified; if (f == null) return;
            var st = runner.Game.Session.Stats; if (st.UpdateTime > statMax) statMax = st.UpdateTime;
            W($"SLICE simTick={f.Global->Tick} bank0={f.Global->Bank[0]} bank1={f.Global->Bank[3]} accepted={f.Global->Accepted} rejected={f.Global->Rejected} " +
              $"ping={st.Ping} rolledBack={st.RolledBack} resim={st.ResimulatedFrames} updateMs={st.UpdateTime:F3} predictMs={st.PredictionTime:F3} updateMaxMs={statMax:F3}");
            W("SLICE_STATE " + SliceSummary.Format(f).Replace('\n', '|'));
        }

        void Finish(int code) { state = "done"; log?.Flush(); Application.Quit(code); }
    }
}

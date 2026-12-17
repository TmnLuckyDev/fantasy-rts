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
        // AI-226 scale run
        int scale, lastPhase = -1, rbFrames, rbResim, rbMaxResim, frames; double rbMsSum, rbMsMax; int lastResim;
        readonly System.Collections.Generic.List<double> allV = new System.Collections.Generic.List<double>(), allP = new System.Collections.Generic.List<double>(), rbMs = new System.Collections.Generic.List<double>();
        readonly long[] profSum = new long[8]; int maxUnits, stateBytes; double serializeMs; int rejSeen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Arg("-spikeRoom", null) == null) return;
            // AI-226: the scene's own local debug runner would run a second, offline session of the same sim and double the measured load.
            foreach (var r in FindObjectsByType<QuantumRunnerLocalDebug>(FindObjectsSortMode.None)) Destroy(r.gameObject);
            new GameObject("SpikeClient").AddComponent<SpikeClient>();
        }

        // Command line (Windows, Android intent extra "unity") or, in the browser, the page URL query: ?spikeRoom=x&spikeSeconds=200 (the name without the dash).
        static string Arg(string name, string def)
        {
            var a = Environment.GetCommandLineArgs();
            for (var i = 0; i < a.Length - 1; i++) if (a[i] == name) return a[i + 1];
            var url = Application.absoluteURL; var q = url == null ? -1 : url.IndexOf('?');
            if (q >= 0) foreach (var kv in url.Substring(q + 1).Split('&')) { var p = kv.Split('='); if (p.Length == 2 && "-" + p[0] == name) return Uri.UnescapeDataString(p[1]); }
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
            scale = int.Parse(Arg("-spikeScale", "0")); slice = Arg("-spikeSlice", "0") == "1" || scale > 0;
            room = Arg("-spikeRoom", room); seconds = float.Parse(Arg("-spikeSeconds", "330"));
            if (Application.platform != RuntimePlatform.WebGLPlayer)
            {
                logPath = Arg("-spikeLog", Path.Combine(Application.persistentDataPath, "spike.log"));
                log = new StreamWriter(logPath, false, new UTF8Encoding(false));
            }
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
                if (scale > 0) LogScale(t); else if (slice) LogSlice();
            }
            if (slice) { if (scale > 0) ScaleBot(); else Bot(); }
            if (scale > 0) SampleRollback();
            if (t >= seconds)
            {
                if (scale > 0) FinalScale();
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

        // ---- AI-226 scale bot and measurements ----------------------------------------------------------------------------------------------
        // `scale` units per team (40% workers, then blades), ids ScaleBase(team) + i. Every 5 s (100 sim ticks) a phase of group orders: workers gather,
        // blades in thirds move to different places, attack paired enemy workers or blades, stop, retreat. Every second phase a top-up refills the dead.
        unsafe void ScaleBot()
        {
            var f = runner.Game.Frames.Verified; if (f == null) return;
            if (slot < 0) { var local = runner.Game.Session.LocalPlayers; if (local == null || local.Count == 0) return; slot = (int)local[0]; W("SLICE_SLOT " + slot); }
            int tick = f.Global->Tick; if (tick < 10) return;
            int phase = (tick - 10) / 100; if (phase == lastPhase) return; lastPhase = phase;
            ScalePlan.Phase(phase, slot, scale, c => { var r = runner.Game.AddCommand(c); if (rejSeen++ < 8) W($"SLICE_CMD op={c.Op} id={c.Id} count={c.Count} -> {r}"); });
        }

        unsafe void SampleRollback()
        {
            var st = runner.Game.Session.Stats; frames++;
            if (st.RolledBack) { rbFrames++; rbResim += st.ResimulatedFrames; if (st.ResimulatedFrames > rbMaxResim) rbMaxResim = st.ResimulatedFrames; rbMs.Add(st.PredictionTime * 1000.0); if (st.PredictionTime * 1000.0 > rbMsMax) rbMsMax = st.PredictionTime * 1000.0; }
        }

        static double Pct(System.Collections.Generic.List<double> l, double q) { if (l.Count == 0) return 0; var a = l.ToArray(); Array.Sort(a); return a[Math.Min(a.Length - 1, (int)(q * a.Length))]; }
        static double Avg(System.Collections.Generic.List<double> l) { if (l.Count == 0) return 0; double s = 0; foreach (var v in l) s += v; return s / l.Count; }
        static double Max(System.Collections.Generic.List<double> l) { double m = 0; foreach (var v in l) if (v > m) m = v; return m; }

        unsafe void LogScale(float t)
        {
            var f = runner.Game.Frames.Verified; if (f == null) return;
            var v = SliceMetrics.Take(true); var p = SliceMetrics.Take(false);
            var lv = new System.Collections.Generic.List<double>(v); var lp = new System.Collections.Generic.List<double>(p);
            if (t >= 20f) { allV.AddRange(v); allP.AddRange(p); } // after 20 s: JIT and the spawn burst are done
            int u0 = 0, u1 = 0; var it = f.Filter<SliceUnit>(); while (it.NextUnsafe(out _, out var u)) { if (u->Team == 0) u0++; else u1++; }
            if (u0 + u1 > maxUnits) maxUnits = u0 + u1;
            if (t >= 30f && stateBytes == 0)
            {
                try { var sw = System.Diagnostics.Stopwatch.StartNew(); var bytes = f.Serialize(Photon.Deterministic.DeterministicFrameSerializeMode.Serialize); sw.Stop(); stateBytes = bytes.Length; serializeMs = sw.Elapsed.TotalMilliseconds; var mem = f.GetMemoryStats(); W($"SCALE_MEM entities={mem.EntityCount} entityBytes={mem.EntityTotalMemory} heap=[{mem.HeapStats}]"); W($"SCALE_STATE bytes={stateBytes} serializeMs={serializeMs:F2} units={u0 + u1}"); }
                catch (Exception e) { W("SCALE_STATE_FAILED " + e.Message); stateBytes = -1; }
            }
            var st = runner.Game.Session.Stats;
            W($"SCALE simTick={f.Global->Tick} units0={u0} units1={u1} verified n={lv.Count} avg={Avg(lv):F3} p95={Pct(lv, .95):F3} max={Max(lv):F3} predicted n={lp.Count} avg={Avg(lp):F3} p95={Pct(lp, .95):F3} max={Max(lp):F3} " +
              $"ping={st.Ping} accepted={f.Global->Accepted} rejected={f.Global->Rejected} frames={frames} rollbackFrames={rbFrames} resim={rbResim} bank0={f.Global->Bank[0]} bank1={f.Global->Bank[3]} statsUpdateMs={st.UpdateTime * 1000:F3} statsPredMs={st.PredictionTime * 1000:F3}");
        }

        void FinalScale()
        {
            W($"SCALE_FINAL scale={scale} unitsMax={maxUnits} verified n={allV.Count} avg={Avg(allV):F3} p95={Pct(allV, .95):F3} p99={Pct(allV, .99):F3} max={Max(allV):F3} predicted n={allP.Count} avg={Avg(allP):F3} p95={Pct(allP, .95):F3} max={Max(allP):F3}");
            W($"SCALE_ROLLBACK frames={frames} rollbackFrames={rbFrames} share={(frames > 0 ? 100.0 * rbFrames / frames : 0):F1}% resimTotal={rbResim} resimPerRollbackAvg={(rbFrames > 0 ? (double)rbResim / rbFrames : 0):F1} resimMax={rbMaxResim} predictionMsAvg={Avg(rbMs):F3} p95={Pct(rbMs, .95):F3} max={rbMsMax:F3} window20Estimate={20 * Avg(allV):F2}ms stateBytes={stateBytes} serializeMs={serializeMs:F2}");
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

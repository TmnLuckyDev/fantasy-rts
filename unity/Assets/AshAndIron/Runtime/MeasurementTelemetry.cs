using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-025 measurement telemetry (AI-024 section 1.1 "Markers", 1.4 "Computation rules").
    // Read-only observer: it never writes MatchState, never draws random numbers and is created only when enabled,
    // so a disabled build pays one null check per hook. Output is buffered and written at non-gated moments.
    // Line grammar (one record per line, any log prefix is tolerated by the analysis script):
    //   AI025 H key=value ...                      header, once at launch (telemetry.log is truncated per launch; LAUNCH carries launch=<utc ticks>)
    //   AI025 M NAME mono_ns= boot_ns= tick= ...   marker; boot_ns is SystemClock.elapsedRealtimeNanos on Android, -1 elsewhere
    //   AI025 C mono_ns= tick= alive_h= alive_o= visible= engaged=   one per simulated second
    //   AI025 F prev_ns= at_ns= tick= us=a,b,c     frame intervals in microseconds, one line per wall second; frame i ends at prev_ns+sum(us[0..i])
    //   AI025 I mono_ns= tick= kind= accepted= ... intent log
    // mono_ns counts from telemetry creation (Stopwatch), the same clock for every record.
    public sealed class MeasurementTelemetry
    {
        public const int FormatVersion = 1;
        public const int EngagedTicks = 20;
        public const int AutoWindowDelayTicks = 200;
        public const int AutoWindowTicks = 6000;
        const long SecondNs = 1000000000L;

        readonly List<string> lines = new List<string>(1024);
        readonly List<int> frameUs = new List<int>(128);
        readonly Dictionary<int, int> lastStrike = new Dictionary<int, int>();
        readonly string logPath, commandPath;
        readonly long originTimestamp = System.Diagnostics.Stopwatch.GetTimestamp();
        long lastFrameNs = -1, bufferPrevNs, lastFrameLineNs, nextPollNs;
        int tick, firstEngagedTick = -1, windowStartTick;
        bool windowOpen, autoWindowDone;
        public readonly bool AutoWindow;

        MeasurementTelemetry(string dataPath, bool autoWindow)
        {
            logPath = Path.Combine(dataPath, "telemetry.log");
            commandPath = Path.Combine(dataPath, "telemetry.cmd");
            AutoWindow = autoWindow;
            // One launch per file: mono_ns restarts at every launch, so a log that mixed launches would be unorderable.
            try { File.WriteAllText(logPath, ""); } catch (Exception) { }
        }

        // Enabled by the AI025_TELEMETRY define (release-like build), ?telemetry=1 on the Web URL, or a telemetry.on file.
        // ?d20=1 or d20.on selects the dense passage fixture and implies telemetry with automatic windows.
        public static MeasurementTelemetry TryCreate(string dataPath, out bool density)
        {
            string url = Application.absoluteURL ?? "";
            density = url.Contains("d20=1") || File.Exists(Path.Combine(dataPath, "d20.on"));
            bool on = density || url.Contains("telemetry=1") || File.Exists(Path.Combine(dataPath, "telemetry.on"));
#if AI025_TELEMETRY
            on = true;
#endif
            return on ? new MeasurementTelemetry(dataPath, density) : null;
        }

        public static string FormatMarker(string name, long monoNs, long bootNs, int tick, string extra = "") =>
            "AI025 M " + name + " mono_ns=" + monoNs + " boot_ns=" + bootNs + " tick=" + tick + (extra.Length > 0 ? " " + extra : "");

        public static string FormatCounts(long monoNs, int tick, int aliveHuman, int aliveOrc, int visible, int engaged) =>
            "AI025 C mono_ns=" + monoNs + " tick=" + tick + " alive_h=" + aliveHuman + " alive_o=" + aliveOrc + " visible=" + visible + " engaged=" + engaged;

        // Engaged: performed a valid attack during the last 20 ticks (AI-024 definitions).
        public static bool IsEngaged(int lastStrikeTick, int currentTick) => lastStrikeTick >= 0 && currentTick - lastStrikeTick <= EngagedTicks;

        long NowNs => (long)((System.Diagnostics.Stopwatch.GetTimestamp() - originTimestamp) * (1e9 / System.Diagnostics.Stopwatch.Frequency));

        static long BootNs()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using (var clock = new AndroidJavaClass("android.os.SystemClock")) return clock.CallStatic<long>("elapsedRealtimeNanos"); }
            catch (Exception) { return -1; }
#else
            return -1;
#endif
        }

        public void Header(int density)
        {
            string quality = QualitySettings.names.Length > 0 ? QualitySettings.names[QualitySettings.GetQualityLevel()] : "none";
            lines.Add("AI025 H format=" + FormatVersion + " unity=" + Application.unityVersion + " platform=" + Application.platform +
                " debug_build=" + (Debug.isDebugBuild ? 1 : 0) + " graphics=" + SystemInfo.graphicsDeviceType + " quality=" + quality.Replace(' ', '_') +
                " vsync=" + QualitySettings.vSyncCount + " target_fps=" + Application.targetFrameRate + " screen=" + Screen.width + "x" + Screen.height +
                " dpi=" + Screen.dpi + " scene=" + (density != 0 ? "D20" : "M1") + " auto_window=" + (AutoWindow ? 1 : 0));
        }

        public void Marker(string name, string extra = "")
        {
            long now = NowNs;
            FlushFrames();
            if (name == "LAUNCH") extra = (extra.Length > 0 ? extra + " " : "") + "launch=" + DateTime.UtcNow.Ticks; // lets the analyzer tell launches apart
            lines.Add(FormatMarker(name, now, BootNs(), tick, extra));
            if (name == "WINDOW_END" || name == "PAUSE" || name == "BACKGROUND" || name == "CYCLE_END" || name == "OUTCOME" || name == "LOAD_END") Flush();
        }

        public void Frame(int currentTick)
        {
            tick = currentTick;
            long now = NowNs;
            if (lastFrameNs >= 0)
            {
                if (frameUs.Count == 0) bufferPrevNs = lastFrameNs;
                frameUs.Add((int)((now - lastFrameNs) / 1000));
            }
            lastFrameNs = now;
            if (now - lastFrameLineNs >= SecondNs) FlushFrames();
            if (now >= nextPollNs) { nextPollNs = now + SecondNs; PollCommands(); }
        }

        void FlushFrames()
        {
            if (frameUs.Count == 0) return;
            var sb = new StringBuilder(frameUs.Count * 6 + 80);
            sb.Append("AI025 F prev_ns=").Append(bufferPrevNs).Append(" at_ns=").Append(lastFrameNs).Append(" tick=").Append(tick).Append(" us=");
            for (int i = 0; i < frameUs.Count; i++) { if (i > 0) sb.Append(','); sb.Append(frameUs[i]); }
            lines.Add(sb.ToString());
            frameUs.Clear();
            lastFrameLineNs = lastFrameNs;
        }

        public void Strike(int attackerId, int currentTick) { lastStrike[attackerId] = currentTick; }

        public void Intent(string kind, bool accepted, string detail)
        {
            lines.Add("AI025 I mono_ns=" + NowNs + " tick=" + tick + " kind=" + kind + " accepted=" + (accepted ? 1 : 0) + (detail.Length > 0 ? " " + detail : ""));
        }

        // Called after every completed simulation tick. Does real work once per simulated second.
        public void AfterTick(MatchState state, Camera camera)
        {
            tick = state.tick;
            if (state.tick % 20 != 0) return;
            int aliveH = 0, aliveO = 0, visible = 0, engaged = 0;
            foreach (var u in state.units)
            {
                if (u.hp <= 0 || (u.kind != "Footman" && u.kind != "Grunt")) continue;
                if (u.team == 0) aliveH++; else aliveO++;
                if (lastStrike.TryGetValue(u.id, out int struck) && IsEngaged(struck, state.tick)) engaged++;
                if ((u.team == 0 || FirstMatchVisibility.At(state.humanVisibility, u.x, u.y) == 2) && InView(camera, u)) visible++;
            }
            if (lastStrike.Count > 256) PruneStrikes(state.tick);
            lines.Add(FormatCounts(NowNs, state.tick, aliveH, aliveO, visible, engaged));
            if (!AutoWindow || autoWindowDone) return;
            if (firstEngagedTick < 0 && engaged > 0) firstEngagedTick = state.tick;
            if (!windowOpen && firstEngagedTick >= 0 && state.tick >= firstEngagedTick + AutoWindowDelayTicks) WindowStart("auto");
            else if (windowOpen && state.tick >= windowStartTick + AutoWindowTicks) { WindowEnd(); autoWindowDone = true; }
        }

        static bool InView(Camera camera, MatchUnit u)
        {
            if (camera == null) return false;
            var v = camera.WorldToViewportPoint(new Vector3(u.x, .4f, u.y));
            return v.z > 0 && v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1;
        }

        void PruneStrikes(int currentTick)
        {
            var stale = new List<int>();
            foreach (var pair in lastStrike) if (!IsEngaged(pair.Value, currentTick)) stale.Add(pair.Key);
            foreach (var id in stale) lastStrike.Remove(id);
        }

        public void WindowStart(string how) { if (windowOpen) return; windowOpen = true; windowStartTick = tick; Marker("WINDOW_START", "how=" + how); }
        public void WindowEnd() { if (!windowOpen) return; windowOpen = false; Marker("WINDOW_END"); }

        // Commands: start, end, cycle. Delivered by SendMessage (Web) or by a one-line telemetry.cmd file (Android).
        public void Command(string command)
        {
            switch ((command ?? "").Trim().ToLowerInvariant())
            {
                case "start": WindowStart("manual"); break;
                case "end": WindowEnd(); break;
                case "cycle": Marker("CYCLE_END"); break;
            }
        }

        void PollCommands()
        {
            try
            {
                if (!File.Exists(commandPath)) return;
                var text = File.ReadAllText(commandPath);
                File.Delete(commandPath);
                foreach (var line in text.Split('\n')) Command(line);
            }
            catch (Exception) { }
        }

        public void Flush()
        {
            FlushFrames();
            if (lines.Count == 0) return;
            try { File.AppendAllText(logPath, string.Join("\n", lines) + "\n"); } catch (Exception) { }
            for (int i = 0; i < lines.Count; i += 40) Debug.Log(string.Join("\n", lines.GetRange(i, Math.Min(40, lines.Count - i))));
            lines.Clear();
        }
    }
}

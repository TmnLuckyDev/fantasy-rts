using System;
using System.Globalization;
using System.Text;
using AshAndIron.Scale.Sim;
using UnityEngine;

namespace AshAndIron.ScaleLab
{
    /// <summary>Export JSON (ai-150 2.14). Built only on demand, so its allocations never touch the frame loop.
    /// Frame intervals are raw uint16 little-endian in 0.1 ms units, base64, per window.</summary>
    public static class ScaleLabExport
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static string FileName(ScaleLabApp app) => $"scalelab-L{app.Size}-seed{app.Seed}-{DateTime.UtcNow:yyyyMMddTHHmmssZ}.json";

        public static string Build(ScaleLabApp app)
        {
            var m = app.Metrics;
            var sb = new StringBuilder(64 * 1024);
            sb.Append('{');
            Str(sb, "lab", "ai151-scalelab"); Str(sb, "version", ScaleLabApp.LabVersion); Str(sb, "sha", app.SourceSha); Str(sb, "built", app.BuiltAt);
            Str(sb, "buildGuid", Application.buildGUID); Str(sb, "layer", app.LayerLabel);
            Str(sb, "layerNote", app.LayerLabel == "phone-browser" ? "browser-on-phone, not native" : "diagnosis only, never passes a phone row");
            Num(sb, "size", app.Size); Num(sb, "seed", app.Seed); Num(sb, "sustain", app.Sustain ? 1 : 0); Num(sb, "largeBattle", 1);
            Num(sb, "runTicks", app.RunTicks); Num(sb, "tickEnd", app.Tick); Num(sb, "done", app.Done ? 1 : 0);
            Num(sb, "renderScale", app.RenderScale); Num(sb, "B", app.BatchSize); Str(sb, "camera", app.FreeCamera ? "free" : "CAM-BATTLE");
            Str(sb, "mode", app.Scripted ? "scripted" : "free-play");
            Num(sb, "freezeSim", app.FreezeSim ? 1 : 0); Num(sb, "hideArmy", app.HideArmy ? 1 : 0);
            Num(sb, "loadMs", app.LoadMs); Num(sb, "wasmHeapBytes", ScaleLabWeb.HeapBytes()); Num(sb, "managedHeapBytes", GC.GetTotalMemory(false));
            Num(sb, "hiddenEvents", ScaleLabWeb.HiddenEvents());
            sb.Append("\"unity\":{");
            Str(sb, "version", Application.unityVersion); Str(sb, "gpu", SystemInfo.graphicsDeviceName); Str(sb, "gpuVendor", SystemInfo.graphicsDeviceVendor);
            Str(sb, "api", SystemInfo.graphicsDeviceType.ToString()); Str(sb, "apiVersion", SystemInfo.graphicsDeviceVersion);
            Str(sb, "os", SystemInfo.operatingSystem); Str(sb, "device", SystemInfo.deviceModel);
            Num(sb, "screenW", Screen.width); Num(sb, "screenH", Screen.height); Num(sb, "dpi", Screen.dpi);
            Num(sb, "maxTextureSize", SystemInfo.maxTextureSize); Num(sb, "instancing", SystemInfo.supportsInstancing ? 1 : 0);
            Num(sb, "rgbaFloatTex", SystemInfo.SupportsTextureFormat(TextureFormat.RGBAFloat) ? 1 : 0);
            Num(sb, "vertexTextureFetch", SystemInfo.graphicsShaderLevel); End(sb); sb.Append("},");
            sb.Append("\"browser\":").Append(ScaleLabWeb.Info()).Append(',');

            // Hash list.
            sb.Append("\"hashes\":[");
            for (var i = 0; i < app.HashCount; i++) { if (i > 0) sb.Append(','); sb.Append("[").Append(app.HashTicks[i]).Append(",\"").Append(app.Hashes[i].ToString("x8")).Append("\"]"); }
            sb.Append("],");
            app.AppendExtraExport(sb);

            // Overall and per-window frame statistics.
            m.RunStats(0, m.RunFrames, out var a50, out var a95, out var a99, out var amax, out var an);
            sb.Append("\"overall\":{"); Num(sb, "frames", an); Num(sb, "p50", a50); Num(sb, "p95", a95); Num(sb, "p99", a99); Num(sb, "max", amax); End(sb); sb.Append("},");

            sb.Append("\"windows\":[");
            var firstWindow = true;
            foreach (var w in ScaleLabApp.Windows)
            {
                if (w.start >= app.RunTicks) break;
                var end = Math.Min(w.end, app.RunTicks);
                int f0 = -1, f1 = -1;
                for (var i = 0; i < m.RunFrames; i++)
                {
                    if (m.RunTick[i] >= w.start && m.RunTick[i] < end) { if (f0 < 0) f0 = i; f1 = i + 1; }
                }
                if (f0 < 0) continue;
                if (!firstWindow) sb.Append(','); firstWindow = false;
                sb.Append('{');
                Str(sb, "name", w.name); Num(sb, "startTick", w.start); Num(sb, "endTick", end);
                m.RunStats(f0, f1, out var p50, out var p95, out var p99, out var max, out var n);
                double sum = 0; for (var i = f0; i < f1; i++) sum += m.RunInt[i];
                var durS = sum / 10000.0;
                Num(sb, "frames", n); Num(sb, "durationS", durS); Num(sb, "p50", p50); Num(sb, "p95", p95); Num(sb, "p99", p99); Num(sb, "max", max);
                // Tick stability: |dTick - 20T| <= max(floor(0.2T), 2)
                var dTick = end - w.start;
                var expected = 20.0 * durS;
                var tol = Math.Max(Math.Floor(0.2 * durS), 2);
                Num(sb, "tickDelta", dTick); Num(sb, "tickExpected", expected); Num(sb, "tickStable", Math.Abs(dTick - expected) <= tol ? 1 : 0);
                // Sim ms (20-tick means) within the window.
                var sims = new float[m.SimWindows]; var sn = 0; double ssum = 0;
                for (var i = 0; i < m.SimWindows; i++) if (m.SimWindowEnd[i] > w.start && m.SimWindowEnd[i] <= end) { sims[sn++] = m.SimWindowMs[i]; ssum += m.SimWindowMs[i]; }
                Array.Sort(sims, 0, sn);
                Num(sb, "simMeanMs", sn > 0 ? ssum / sn : 0); Num(sb, "simP95Ms", ScaleLabMetrics.RankF(sims, sn, 95));
                var preps = new float[n]; double psum = 0;
                for (var i = 0; i < n; i++) { preps[i] = m.RunPrep[f0 + i] / 100f; psum += preps[i]; }
                Array.Sort(preps);
                Num(sb, "prepMeanMs", n > 0 ? psum / n : 0); Num(sb, "prepP95Ms", ScaleLabMetrics.RankF(preps, n, 95));
                // Density validity: >= 80 % of sampled seconds meet the window minimum (ai-150 2.16).
                int secs = 0, ok = 0, minVis = int.MaxValue, minEng = int.MaxValue, maxEng = 0;
                for (var i = 0; i < m.Seconds; i++)
                {
                    if (m.SecTick[i] <= w.start || m.SecTick[i] > end) continue;
                    secs++;
                    minVis = Math.Min(minVis, m.SecVisible[i]); minEng = Math.Min(minEng, m.SecEngaged[i]); maxEng = Math.Max(maxEng, m.SecEngaged[i]);
                    if (MeetsMinimum(w.name, app.Size, m.SecVisible[i], m.SecEngaged[i])) ok++;
                }
                Num(sb, "seconds", secs); Num(sb, "secondsMeetingMinimum", ok); Num(sb, "minVisible", secs > 0 ? minVis : 0);
                Num(sb, "minEngaged", secs > 0 ? minEng : 0); Num(sb, "maxEngaged", maxEng);
                Num(sb, "densityValid", secs > 0 && ok >= Math.Ceiling(0.8 * secs) ? 1 : 0);
                var bytes = new byte[n * 2];
                for (var i = 0; i < n; i++) { var v = m.RunInt[f0 + i]; bytes[2 * i] = (byte)v; bytes[2 * i + 1] = (byte)(v >> 8); }
                Str(sb, "intervalsB64", Convert.ToBase64String(bytes));
                End(sb); sb.Append('}');
            }
            sb.Append("],");

            sb.Append("\"seconds\":{");
            Arr(sb, "tick", m.SecTick, m.Seconds); Arr(sb, "alive", m.SecAlive, m.Seconds); Arr(sb, "visible", m.SecVisible, m.Seconds);
            Arr(sb, "engaged", m.SecEngaged, m.Seconds); Arr(sb, "frames", m.SecFrames, m.Seconds); Arr(sb, "gc", m.SecGc, m.Seconds);
            Arr(sb, "ticks", m.SecTicks, m.Seconds); End(sb); sb.Append("},");

            sb.Append("\"markers\":{");
            foreach (var mk in ScaleMarkers.All)
            {
                sb.Append('"').Append(mk.Name).Append("\":{");
                Num(sb, "totalMs", mk.RunTotalMs); Num(sb, "samples", mk.RunSamples); Num(sb, "meanMs", mk.RunSamples > 0 ? mk.RunTotalMs / mk.RunSamples : 0);
                End(sb); sb.Append("},");
            }
            End(sb); sb.Append('}');
            sb.Append('}');
            return sb.ToString();
        }

        public static bool MeetsMinimum(string window, int n, int visible, int engaged)
        {
            if (window.StartsWith("W1")) return visible >= n;
            if (window.StartsWith("W2") || window.StartsWith("W4")) return visible >= 0.95 * n;
            if (window.StartsWith("W3")) return visible >= 0.95 * n && engaged >= (n == 64 ? 16 : 0.25 * n);
            return true; // W5 PAN: no visible minimum
        }

        static void Str(StringBuilder sb, string k, string v)
        {
            sb.Append('"').Append(k).Append("\":\"");
            foreach (var c in v ?? "")
            {
                if (c == '"' || c == '\\') sb.Append('\\').Append(c);
                else if (c < 32) sb.Append("\\u").Append(((int)c).ToString("x4"));
                else sb.Append(c);
            }
            sb.Append("\",");
        }

        static void Num(StringBuilder sb, string k, double v) => sb.Append('"').Append(k).Append("\":").Append(double.IsFinite(v) ? Math.Round(v, 3).ToString(Inv) : "0").Append(',');
        static void Num(StringBuilder sb, string k, long v) => sb.Append('"').Append(k).Append("\":").Append(v.ToString(Inv)).Append(',');
        static void Num(StringBuilder sb, string k, int v) => sb.Append('"').Append(k).Append("\":").Append(v.ToString(Inv)).Append(',');

        static void Arr(StringBuilder sb, string k, int[] a, int n)
        {
            sb.Append('"').Append(k).Append("\":[");
            for (var i = 0; i < n; i++) { if (i > 0) sb.Append(','); sb.Append(a[i]); }
            sb.Append("],");
        }

        /// <summary>Drop a trailing comma before a closing brace.</summary>
        static void End(StringBuilder sb) { if (sb.Length > 0 && sb[sb.Length - 1] == ',') sb.Length--; }
    }
}

using System.Text;
using AshAndIron.Scale.Sim;
using UnityEngine;

namespace AshAndIron.ScaleLab
{
    /// <summary>Foldable IMGUI measurement HUD (ai-150 2.14). Readout text is rebuilt at 4 Hz from one reused StringBuilder.</summary>
    public sealed class ScaleLabHud
    {
        readonly ScaleLabApp app;
        readonly StringBuilder sb = new(1024);
        string text = "", firstLine = "", seedText;
        double nextText;
        bool open = true;
        GUIStyle label, button, buttonOn, panel;
        float scale = 1f;
        Rect panelRect;
        int lastSeed = int.MinValue;

        public bool PointerOverHud { get; private set; }

        public ScaleLabHud(ScaleLabApp app) { this.app = app; }

        /// <summary>Fold to the one-line readout so the battlefield stays visible on a portrait phone; LAB + expands again.</summary>
        public void Compact() => open = false;

        public void Tick(double now)
        {
            var mp = Input.mousePosition;
            var guiPoint = new Vector2(mp.x / scale, (Screen.height - mp.y) / scale);
            PointerOverHud = panelRect.Contains(guiPoint);
            if (now < nextText) return;
            nextText = now + 0.25;
            ScaleMarkers.Hud.Begin();
            BuildText(now);
            ScaleMarkers.Hud.End();
        }

        void BuildText(double now)
        {
            var m = app.Metrics;
            m.Live(now, 10.0, out var fps, out var p50, out var p95, out var p99, out var max);
            sb.Clear();
            sb.Append("FPS ").Append(fps.ToString("0.0")).Append("  p50 ").Append(p50.ToString("0.0")).Append(" p95 ").Append(p95.ToString("0.0"))
              .Append(" p99 ").Append(p99.ToString("0.0")).Append(" max ").Append(max.ToString("0.0")).Append(" ms (10 s)\n");
            if (m.RunFrames > 0)
            {
                var wi = CurrentWindowStart();
                m.RunStats(wi, m.RunFrames, out var w50, out var w95, out var w99, out var wmax, out var wn);
                sb.Append(app.WindowName()).Append(": p95 ").Append(w95.ToString("0.0")).Append(" p99 ").Append(w99.ToString("0.0"))
                  .Append(" max ").Append(wmax.ToString("0.0")).Append(" (").Append(wn).Append(" fr)\n");
            }
            sb.Append("units ").Append(app.Alive).Append("  visible ").Append(app.Visible).Append("  engaged ").Append(app.Engaged).Append('\n');
            sb.Append("instances ").Append(app.Instances).Append("  draws ").Append(app.Draws).Append("  B ").Append(app.BatchSize).Append('\n');
            sb.Append("sim ").Append(m.LastSimWindowMs.ToString("0.00")).Append(" ms/tick  prep ").Append(app.LastPrepMs.ToString("0.00")).Append(" ms\n");
            sb.Append("tick ").Append(app.Tick).Append('/').Append(app.RunTicks).Append("  ").Append(app.TicksPerSecond.ToString("0.0")).Append(" t/s  ")
              .Append(app.HashText).Append('\n');
            sb.Append("L").Append(app.Size).Append(" seed ").Append(app.Seed).Append("  rs ").Append(app.RenderScale.ToString("0.00"))
              .Append("  heap ").Append((ScaleLabWeb.HeapBytes() >> 20)).Append(" MiB  gc/s ").Append(app.GcPerSecond).Append('\n');
            sb.Append(Screen.width).Append('x').Append(Screen.height).Append("  ").Append(app.LayerLabel).Append("  ").Append(ScaleLabApp.LabVersion);
            text = sb.ToString();
            sb.Clear();
            sb.Append("FPS ").Append(fps.ToString("0.0")).Append(" p95 ").Append(p95.ToString("0.0")).Append(" p99 ").Append(p99.ToString("0.0"))
              .Append(" max ").Append(max.ToString("0.0")).Append("  ").Append(app.WindowName()).Append(' ').Append(app.Tick).Append('/').Append(app.RunTicks).Append('\n');
            sb.Append("units ").Append(app.Alive).Append(" vis ").Append(app.Visible).Append(" eng ").Append(app.Engaged)
              .Append("  inst ").Append(app.Instances).Append(" draws ").Append(app.Draws).Append(" B ").Append(app.BatchSize).Append('\n');
            sb.Append("sim ").Append(m.LastSimWindowMs.ToString("0.00")).Append(" prep ").Append(app.LastPrepMs.ToString("0.00")).Append(" ms  L").Append(app.Size)
              .Append("  ").Append(app.Status);
            firstLine = sb.ToString();
        }

        int CurrentWindowStart()
        {
            var m = app.Metrics;
            var start = 0;
            foreach (var w in ScaleLabApp.Windows) if (app.Tick >= w.start) start = w.start;
            for (var i = m.RunFrames - 1; i >= 0; i--) if (m.RunTick[i] < start) return i + 1;
            return 0;
        }

        void Styles()
        {
            if (label != null) return;
            var bg = new Texture2D(1, 1); bg.SetPixel(0, 0, new Color(0.04f, 0.07f, 0.08f, 0.78f)); bg.Apply();
            panel = new GUIStyle(GUI.skin.box) { normal = { background = bg } };
            label = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = false, richText = false, normal = { textColor = new Color(0.94f, 0.9f, 0.8f) } };
            button = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold };
            buttonOn = new GUIStyle(button) { normal = { textColor = new Color(1f, 0.78f, 0.35f) }, hover = { textColor = new Color(1f, 0.78f, 0.35f) } };
        }

        bool Button(Rect r, string s, bool on = false) => GUI.Button(r, s, on ? buttonOn : button);

        public void Draw()
        {
            Styles();
            scale = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height) / 440f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            var vw = Screen.width / scale;
            var w = Mathf.Min(vw - 8f, 430f);
            const float bh = 34f, gap = 4f;
            if (!open)
            {
                panelRect = new Rect(4, 4, Mathf.Min(vw - 8f, 430f), 54);
                GUI.Box(panelRect, GUIContent.none, panel);
                if (Button(new Rect(8, 8, 64, bh), "LAB +")) open = true;
                label.fontSize = 11;
                GUI.Label(new Rect(76, 5, panelRect.width - 74, 50), firstLine, label);
                return;
            }
            label.fontSize = 13;
            var lines = 8;
            var textH = lines * 16f + 6f;
            var h = 8 + textH + 6 * (bh + gap) + 22;
            panelRect = new Rect(4, 4, w, h);
            GUI.Box(panelRect, GUIContent.none, panel);
            GUI.Label(new Rect(10, 8, w - 12, textH), text, label);
            var y = 8 + textH;
            var cw = (w - 12 - 3 * gap) / 4f;
            for (var i = 0; i < 4; i++)
            {
                var s = ScaleLabApp.Sizes[i];
                if (Button(new Rect(8 + i * (cw + gap), y, cw, bh), "L" + s, app.Size == s)) app.Size = s;
            }
            y += bh + gap;
            if (lastSeed != app.Seed) { seedText = app.Seed.ToString(); lastSeed = app.Seed; }
            if (Button(new Rect(8, y, 40, bh), "-")) app.Seed--;
            GUI.Label(new Rect(52, y + 8, 70, bh), "seed " + seedText, label);
            if (Button(new Rect(126, y, 40, bh), "+")) app.Seed++;
            if (Button(new Rect(170, y, 50, bh), "150")) app.Seed = 150;
            if (Button(new Rect(224, y, w - 228, bh), app.Running ? "RESTART" : "START", true)) app.StartRun();
            y += bh + gap;
            var ew = (w - 12 - 3 * gap) / 4f;
            if (Button(new Rect(8, y, ew, bh), "SEND", app.Done)) ScaleLabWeb.Send(ScaleLabExport.Build(app));
            if (Button(new Rect(8 + (ew + gap), y, ew, bh), "COPY")) ScaleLabWeb.Copy(ScaleLabExport.Build(app));
            if (Button(new Rect(8 + 2 * (ew + gap), y, ew, bh), "SHOW")) ScaleLabWeb.Show(ScaleLabExport.Build(app));
            if (Button(new Rect(8 + 3 * (ew + gap), y, ew, bh), "SAVE")) ScaleLabWeb.Save(ScaleLabExport.FileName(app), ScaleLabExport.Build(app));
            y += bh + gap;
            var rw = (w - 12 - 4 * gap) / 5f;
            if (Button(new Rect(8, y, rw, bh), "rs .5", Mathf.Approximately(app.RenderScale, 0.5f))) app.ApplyRenderScale(0.5f);
            if (Button(new Rect(8 + (rw + gap), y, rw, bh), "rs .75", Mathf.Approximately(app.RenderScale, 0.75f))) app.ApplyRenderScale(0.75f);
            if (Button(new Rect(8 + 2 * (rw + gap), y, rw, bh), "rs 1", Mathf.Approximately(app.RenderScale, 1f))) app.ApplyRenderScale(1f);
            if (Button(new Rect(8 + 3 * (rw + gap), y, rw, bh), "freeze", app.FreezeSim)) app.FreezeSim = !app.FreezeSim;
            if (Button(new Rect(8 + 4 * (rw + gap), y, rw, bh), "hide", app.HideArmy)) app.HideArmy = !app.HideArmy;
            y += bh + gap;
            var hw = (w - 12 - 3 * gap) / 4f;
            if (Button(new Rect(8, y, hw, bh), app.FreeCamera ? "cam FREE" : "CAM-BATTLE", !app.FreeCamera)) app.FreeCamera = !app.FreeCamera;
            if (Button(new Rect(8 + hw + gap, y, hw, bh), app.Scripted ? "scripted" : "free play", app.Scripted)) app.Scripted = !app.Scripted;
            if (Button(new Rect(8 + 2 * (hw + gap), y, hw, bh), app.Looks ? "looks ON" : "looks off", app.Looks)) app.ApplyLooks(!app.Looks);
            if (Button(new Rect(8 + 3 * (hw + gap), y, hw, bh), "LAB -")) open = false;
            y += bh + gap;
            label.fontSize = 12;
            GUI.Label(new Rect(10, y, w - 12, 20), app.Status, label);
        }

        string FirstLine()
        {
            var nl = text.IndexOf('\n');
            return nl < 0 ? text : text.Substring(0, nl);
        }
    }
}

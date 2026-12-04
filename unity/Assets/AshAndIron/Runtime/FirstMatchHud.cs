using UnityEngine;

namespace AshAndIron.Game
{
    // AI-033: pure HUD geometry in layout units (screen pixels / scale). Presentation only, never serialized.
    public struct HudLayout
    {
        public float Scale, Width, Height, InsetL, InsetR, InsetT, InsetB, ControlH;
        public Rect Top, Bottom, Title, Notice, Selection, SelLine1, SelLine2, SelBar, Minimap, MinimapLabel, MinimapMap, Toast;
        public Rect[] Resources;
        public Rect[][] Rows;
        public float TopPixels => Top.height * Scale;
        public float BottomPixels => Bottom.height * Scale;
        // Screen pixels, origin bottom-left (Unity input space).
        public bool IsHud(float pixelY, float screenHeight) => pixelY < BottomPixels || pixelY > screenHeight - TopPixels;
    }

    public static class FirstMatchHud
    {
        public const float TopBarH = 104f, Gap = 4f, Margin = 8f, MinFont = 14f, MinWidthDp = 48f;
        public const string EndedNotice = "Match ended. Tap NEW to start another match.";
        // Text is 14 layout units, never below 14 CSS px: below scale 1 the layout size grows so the rendered size stays 14 px.
        public static int FontUnits(float scale) => scale >= 1f ? 14 : Mathf.CeilToInt(14f / Mathf.Max(.1f, scale));
        public const string MissNotice = "Outside the map. Tap the land.";
        public const float ToastSeconds = 1.2f;
        static readonly float[][] RowWeights = { new[] { 1f, 1f, 1f, 1f, 1.2f, 1f }, new[] { 1f, 1f, 1f }, new[] { 1.7f, 1.4f, 1f }, new[] { 1.4f, 1f, 1.9f, 1.4f }, new[] { 1.2f, 1f, 1f } };
        // Row indexes: 0 orders, 1 select (IDLE, SELECT, DESELECT), 2 group (SELECT ARMY, WORKERS, RETREAT), 3 build, 4 system (muted).
        public const int OrdersRow = 0, SelectRow = 1, GroupRow = 2, BuildRow = 3, SystemRow = 4, RowCount = 5;

        // A finished match shows its outcome and NEW only; a saved running match offers Resume.
        public static string[] SystemButtons(bool terminal, bool paused) => terminal ? new[] { "NEW" } : new[] { paused ? "RESUME" : "PAUSE", "SAVE", "NEW" };
        public static string LoadedNotice(string outcome) => outcome.Length > 0 ? outcome + ". Headquarters destroyed. Tap NEW to start another match." : "Saved match ready. Tap Resume.";
        // AI-075: one wide control over row slots a..b (placement CONFIRM and CANCEL reuse the build row).
        public static Rect Span(Rect[] row, int a, int b) => new Rect(row[a].x, row[a].y, row[b].xMax - row[a].x, row[a].height);
        public static Rect SystemRowRect(Rect[] row, int count) => count >= row.Length ? row[0] : new Rect(row[0].x, row[0].y, row[row.Length - 1].xMax - row[0].x, row[0].height);

        public static HudLayout Compute(float screenW, float screenH, Rect safePx)
        {
            var l = new HudLayout();
            float scale = Mathf.Max(.1f, Mathf.Min(screenW / 420f, screenH / 740f));
            l.Scale = scale; l.Width = screenW / scale; l.Height = screenH / scale;
            l.InsetL = Mathf.Max(0, safePx.xMin) / scale; l.InsetR = Mathf.Max(0, screenW - safePx.xMax) / scale;
            l.InsetT = Mathf.Max(0, screenH - safePx.yMax) / scale; l.InsetB = Mathf.Max(0, safePx.yMin) / scale;
            l.ControlH = FirstMatchGesture.ControlHeight(scale);
            float left = l.InsetL, right = l.Width - l.InsetR, inner = right - left;
            l.Top = new Rect(0, 0, l.Width, TopBarH + l.InsetT);
            float ty = l.InsetT;
            l.Title = new Rect(left + 12, ty + 8, 112, 26);
            l.Resources = new Rect[4];
            float rx = right - Margin - 4 * 72 + 2;
            for (int i = 0; i < 4; i++) l.Resources[i] = new Rect(rx + i * 72, ty + 6, 70, 34);
            l.Notice = new Rect(left + 12, ty + 42, inner - 24, 56);
            float contentH = 76 + RowCount * l.ControlH + (RowCount - 1) * Gap + Margin + Margin;
            l.Bottom = new Rect(0, l.Height - contentH - l.InsetB, l.Width, contentH + l.InsetB);
            float py = l.Bottom.y;
            l.Minimap = new Rect(right - 104, py + 8, 96, 62);
            l.MinimapLabel = new Rect(l.Minimap.x, l.Minimap.y + 1, l.Minimap.width, 18);
            l.MinimapMap = new Rect(l.Minimap.x + 4, l.Minimap.y + 20, l.Minimap.width - 8, l.Minimap.height - 24);
            l.Selection = new Rect(left + 8, py + 8, l.Minimap.x - 8 - (left + 8), 62);
            float tx = l.Selection.x + 65, tw = l.Selection.width - 70;
            l.SelLine1 = new Rect(tx, l.Selection.y + 4, tw, 20);
            l.SelLine2 = new Rect(tx, l.Selection.y + 22, tw, 20);
            l.SelBar = new Rect(tx, l.Selection.y + 47, Mathf.Max(20, l.Selection.width - 73), 8);
            l.Rows = new Rect[RowCount][];
            for (int r = 0; r < RowCount; r++)
            {
                var w = RowWeights[r]; float sum = 0; foreach (var v in w) sum += v;
                float unit = (inner - 16 - Gap * (w.Length - 1)) / sum, x = left + 8, y = py + 76 + r * (l.ControlH + Gap);
                l.Rows[r] = new Rect[w.Length];
                for (int i = 0; i < w.Length; i++) { l.Rows[r][i] = new Rect(x, y, unit * w[i], l.ControlH); x += unit * w[i] + Gap; }
            }
            float tw2 = Mathf.Min(inner - 32, 320);
            l.Toast = new Rect(left + (inner - tw2) * .5f, l.Bottom.y - 44, tw2, 34);
            return l;
        }
    }

    // Transient reject toast, unscaled seconds.
    public sealed class HudToast
    {
        string text = ""; float until;
        public void Show(string message, float now) { text = message; until = now + FirstMatchHud.ToastSeconds; }
        public bool Active(float now) => text.Length > 0 && now < until;
        public string Text => text;
    }
}

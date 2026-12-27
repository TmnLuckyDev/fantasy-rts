using UnityEngine;

namespace AshAndIron.Game
{
    // AI-270: the MENU of an online match and the small opponent line. Pure layout (HUD layout units) and words. The match keeps running under the menu.
    // Top button: RESUME, or YES, SURRENDER once asked. Bottom button: SURRENDER, or KEEP PLAYING once asked, so a double tap never surrenders.
    public struct OnlineMenuLayout { public Rect Panel, Title, Clock, Body, Top, Bottom, Comfort; }

    public static class FirstMatchOnlineMenu
    {
        public const string Title = "Menu", ConfirmTitle = "Surrender?", ResumeLabel = "RESUME", SurrenderLabel = "SURRENDER", YesLabel = "YES, SURRENDER", KeepLabel = "KEEP PLAYING",
            Body = "The match keeps running.", ConfirmBody = "You lose the match. This cannot be undone.", SentBody = "Surrendering...";

        public static OnlineMenuLayout Compute(HudLayout h)
        {
            var l = new OnlineMenuLayout();
            float fu = FirstMatchHud.FontUnits(h.Scale), inner = h.Width - h.InsetL - h.InsetR, pad = 14, pw = Mathf.Min(inner - 32, 300), w = pw - 2 * pad;
            float titleH = fu * 2f, clockH = fu * 1.5f, bodyH = fu * 2.8f, button = Mathf.Max(52, h.ControlH), g = 10;
            float ph = pad + titleH + clockH + bodyH + g + button + g + button + g + button + pad; // AI-473: COMFORT under the other two
            float x = h.InsetL + (inner - pw) * .5f, y = Mathf.Max(h.Top.yMax + 4, (h.Top.yMax + h.Bottom.y - ph) * .5f);
            l.Panel = new Rect(x, y, pw, ph); y += pad;
            l.Title = new Rect(x + pad, y, w, titleH); y += titleH;
            l.Clock = new Rect(x + pad, y, w, clockH); y += clockH;
            l.Body = new Rect(x + pad, y, w, bodyH); y += bodyH + g;
            l.Top = new Rect(x + pad, y, w, button); y += button + g;
            l.Bottom = new Rect(x + pad, y, w, button); y += button + g;
            l.Comfort = new Rect(x + pad, y, w, button);
            return l;
        }

        // Minutes and seconds of the match tick (20 per second).
        public static string Clock(int tick) { int s = Mathf.Max(0, tick) / 20; return (s / 60).ToString("00") + ":" + (s % 60).ToString("00"); }

        // The line under the top bar: who you face (their seat colour is the swatch before it) and the match clock. The room has no player names.
        public static string Identity(string race, int tick) => "Opponent: " + FirstMatchSetup.Name(race) + "  ·  " + Clock(tick);
        public static Rect IdentityRect(HudLayout h, float textWidth) { float t = FirstMatchHud.FontUnits(h.Scale) * 1.35f + 4; return new Rect(h.InsetL + FirstMatchHud.Margin, h.Top.yMax + 2, textWidth + 24, t); }
    }
}

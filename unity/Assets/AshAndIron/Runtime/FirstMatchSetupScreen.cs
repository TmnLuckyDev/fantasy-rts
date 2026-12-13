using UnityEngine;

namespace AshAndIron.Game
{
    // AI-182a: the lobby. Tag, TitleA/TitleB (the two title lines), Ornament, Header, Footer and Info are draw slots; Panel is the war table.
    public struct SetupLayout
    {
        public Rect Panel, Tag, TitleA, TitleB, Ornament, Header, Map, Info, Play, Resume, Back, Settings, Footer;
        public Rect[] Cards, Difficulty;
        public float Bottom, TitleFont; public bool Narrow;
    }

    public struct ConfirmLayout { public Rect Panel, Title, Body, Replace, Keep; public float Bottom; }

    // AI-092: pure layout for the menu, in HUD layout units (scale from FirstMatchHud.Compute).
    public static class FirstMatchSetupScreen
    {
        public const string ComingSoon = "coming soon", ConfirmTitle = "Replace your saved match?", ConfirmBody = "Starting a new match deletes the saved one.", MapName = "First Land";
        public static readonly string[] Blurbs = { "Flexible infantry. Moderate mobility.", "Fast attacks. Shorter ranged reach." };
        public static readonly string[] BlurbsShort = { "Flexible infantry", "Fast attacks" }, FactionNames = { "Valorian Crown", "Bloodfang Horde" };
        public const string Tag = "TWO FACTIONS. ONE BATTLEFIELD.";
        // AI-093 step 4: the difficulty buttons, left to right.
        public static readonly string[] Difficulties = { AshAndIron.Game.Rules.MatchSetup.Easy, AshAndIron.Game.Rules.MatchSetup.Normal, AshAndIron.Game.Rules.MatchSetup.Hard };

        // AI-182a: Play now, or Resume and New match side by side with a save. Portrait anchors the panel to the bottom and centres the
        // title above it; landscape centres the whole stack. Layout units are about dp (Scale 1 = 420x740).
        public static SetupLayout Compute(HudLayout h, bool hasSave, bool canReturn = false)
        {
            var l = new SetupLayout();
            float fu = FirstMatchHud.FontUnits(h.Scale), inner = h.Width - h.InsetL - h.InsetR, ctl = h.ControlH, g = 10, pad = 16;
            float pw = Mathf.Min(inner - 32, 420), x = h.InsetL + (inner - pw) * .5f, w0 = pw - 2 * pad, cw = (w0 - g) / 2f;
            bool landscape = h.Width > h.Height, phone = inner * h.Scale <= 360.5f; l.Narrow = cw < 180;
            float hdrH = fu * 2f, prim = Mathf.Max(56, ctl + 8), msgH = hasSave ? fu * 2.6f : fu * 1.4f, lh = fu * 1.2f;
            float cardH = l.Narrow ? 8 + 36 + 2 + 2 * (fu + 3) * 1.15f + 2 + (phone ? 1 : 2) * lh + 8 : 8 + Mathf.Max(40, 2 * (fu + 3) * 1.15f) + 4 + 2 * lh + 8;
            cardH = Mathf.Max(72, cardH);
            float panelH = pad + hdrH + g + cardH + g + prim + g + ctl + g + ctl + (canReturn ? g + ctl : 0) + 5 + msgH + pad;
            float tagH = fu * 1.3f, ornH = 27, footH = fu * 1.5f, top = h.InsetT + 8, bottom = h.Height - h.InsetB - 8;
            float desired = (landscape ? 72f : phone ? 40f : 56f) / Mathf.Min(1f, h.Scale);
            float fixedH = tagH + 4 + ornH + 12 + panelH + 6 + footH;
            l.TitleFont = Mathf.Clamp(Mathf.Min(desired, (bottom - top - fixedH) / 2.16f), 22f, desired);
            float titleH = l.TitleFont * 2.16f, blockH = tagH + 4 + titleH + ornH, py, y0;
            if (landscape) { float stack = blockH + 12 + panelH + 6 + footH; y0 = Mathf.Max(top, top + (bottom - top - stack) * .5f); py = y0 + blockH + 12; }
            else { py = bottom - footH - 6 - panelH; y0 = Mathf.Max(top, top + (py - 12 - top - blockH) * .5f); }
            l.Tag = new Rect(x, y0, pw, tagH);
            float ty = l.Tag.yMax + 4;
            l.TitleA = new Rect(x, ty, pw, l.TitleFont * 1.08f); l.TitleB = new Rect(x, l.TitleA.yMax, pw, l.TitleFont * 1.08f);
            l.Ornament = new Rect(x, l.TitleB.yMax + 13, pw, 14);
            l.Panel = new Rect(x, py, pw, panelH);
            float x0 = x + pad, y = py + pad;
            l.Header = new Rect(x0, y, w0, hdrH); y += hdrH + g;
            l.Cards = new[] { new Rect(x0, y, cw, cardH), new Rect(x0 + cw + g, y, cw, cardH) }; y += cardH + g;
            if (hasSave) { l.Resume = new Rect(x0, y, cw, prim); l.Play = new Rect(x0 + cw + g, y, cw, prim); }
            else l.Play = new Rect(x0, y, w0, prim);
            y += prim + g;
            float dw = (w0 - 12) / 3f; l.Difficulty = new Rect[3];
            for (int i = 0; i < 3; i++) l.Difficulty[i] = new Rect(x0 + i * (dw + 6), y, dw, ctl);
            y += ctl + g;
            l.Map = new Rect(x0, y, cw, ctl); l.Settings = new Rect(x0 + cw + g, y, cw, ctl); y += ctl;
            if (canReturn) { y += g; l.Back = new Rect(x0, y, w0, ctl); y += ctl; }
            y += 5; l.Info = new Rect(x0, y, w0, msgH);
            l.Footer = new Rect(x, py + panelH + 6, pw, footH);
            l.Bottom = l.Footer.yMax;
            return l;
        }

        public static ConfirmLayout ComputeConfirm(HudLayout h)
        {
            var l = new ConfirmLayout();
            float fu = FirstMatchHud.FontUnits(h.Scale), inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 32, 380), x = h.InsetL + (inner - w) * .5f, y = h.InsetT + (h.Height - h.InsetT - h.InsetB) * .3f;
            l.Title = new Rect(x + 14, y + 12, w - 28, fu * 2.2f);
            l.Body = new Rect(x + 14, l.Title.yMax + 4, w - 28, fu * 3.2f);
            float by = l.Body.yMax + 10, bw = (w - 28 - 8) / 2f;
            l.Keep = new Rect(x + 14, by, bw, h.ControlH); l.Replace = new Rect(x + 14 + bw + 8, by, bw, h.ControlH);
            l.Bottom = l.Keep.yMax + 14;
            l.Panel = new Rect(x, y, w, l.Bottom - y);
            return l;
        }

        // "Human vs Orc  ·  Normal  ·  First Land  ·  3:25 played  ·  saved Dec 5 11:42". Parts the save does not have are left out.
        public static string InfoLine(SaveInfo i, string matchup)
        {
            double secs = i.Tick / 20.0; string t = ((int)(secs / 60)) + ":" + ((int)(secs % 60)).ToString("00") + " played";
            string s = matchup + "  ·  " + (i.Map ?? MapName) + "  ·  " + t; // AI-106: the save's own map (SaveInfo.Map)
            if (i.SavedAtTicks > 0) s += "  ·  saved " + new System.DateTime(i.SavedAtTicks, System.DateTimeKind.Utc).ToLocalTime().ToString("MMM d HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            return s;
        }
    }
}

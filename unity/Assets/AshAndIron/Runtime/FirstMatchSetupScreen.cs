using UnityEngine;

namespace AshAndIron.Game
{
    public struct SetupLayout
    {
        public Rect Panel, Title, PlayerLabel, ComputerLabel, Computer, Map, DifficultyLabel, Info, Play, Resume, Back, Settings;
        public Rect[] Cards, Difficulty;
        public float Bottom;
    }

    public struct ConfirmLayout { public Rect Panel, Title, Body, Replace, Keep; public float Bottom; }

    // AI-092: pure layout for the menu, in HUD layout units (scale from FirstMatchHud.Compute).
    public static class FirstMatchSetupScreen
    {
        public const string ComingSoon = "coming soon", ConfirmTitle = "Replace your saved match?", ConfirmBody = "Starting a new match deletes the saved one.", MapName = "First Land";
        public static readonly string[] Blurbs = { "Flexible infantry · Moderate mobility", "Fast attacks · Shorter ranged reach" };
        // AI-093 step 4: the difficulty buttons, left to right.
        public static readonly string[] Difficulties = { AshAndIron.Game.Rules.MatchSetup.Easy, AshAndIron.Game.Rules.MatchSetup.Normal, AshAndIron.Game.Rules.MatchSetup.Hard };

        // Primary action is RESUME with a valid save, otherwise PLAY. Info is the toast and resume-detail slot below the primary button.
        public static SetupLayout Compute(HudLayout h, bool hasSave, bool canReturn = false)
        {
            var l = new SetupLayout();
            float fu = FirstMatchHud.FontUnits(h.Scale), inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 40, 440), x = h.InsetL + (inner - w) * .5f, y = h.InsetT + 16;
            float labelH = fu * 1.6f, cardH = 70 + 3.9f * fu;
            l.Title = new Rect(x, y, w, fu * 2.7f); y = l.Title.yMax + 6;
            l.PlayerLabel = new Rect(x, y, w, labelH); y = l.PlayerLabel.yMax + 2;
            float cw = (w - 8) / 2f;
            l.Cards = new[] { new Rect(x, y, cw, cardH), new Rect(x + cw + 8, y, cw, cardH) }; y += cardH + 8;
            l.ComputerLabel = new Rect(x, y, w, labelH); y = l.ComputerLabel.yMax + 2;
            // AI-144: the opponent and the map share one row (the menu must fit 360x640): left VS <race>, right the MAP toggle.
            float hw2 = (w - 8) / 2f; l.Computer = new Rect(x, y, hw2, h.ControlH); l.Map = new Rect(x + hw2 + 8, y, hw2, h.ControlH); y += h.ControlH + 8;
            l.DifficultyLabel = new Rect(x, y, w, labelH); y = l.DifficultyLabel.yMax + 2;
            float dw = (w - 16) / 3f; l.Difficulty = new Rect[3];
            for (int i = 0; i < 3; i++) l.Difficulty[i] = new Rect(x + i * (dw + 8), y, dw, h.ControlH);
            y += h.ControlH + 10;
            if (hasSave)
            {
                l.Resume = new Rect(x, y, w, h.ControlH + 8); y = l.Resume.yMax + 2;
                l.Info = new Rect(x, y, w, fu * 2.6f); y = l.Info.yMax + 4;
                l.Play = new Rect(x, y, w, h.ControlH); y = l.Play.yMax + 8;
            }
            else
            {
                l.Play = new Rect(x, y, w, h.ControlH + 8); y = l.Play.yMax + 2;
                l.Info = new Rect(x, y, w, fu * 2.6f); y = l.Info.yMax + 4;
            }
            // AI-106: MATCH SETTINGS is the last row; with BACK TO MATCH the two share it, so the menu still fits 360x640.
            if (canReturn) { float hw = (w - 8) / 2f; l.Settings = new Rect(x, y, hw, h.ControlH); l.Back = new Rect(x + hw + 8, y, hw, h.ControlH); y = l.Back.yMax + 8; }
            else { l.Settings = new Rect(x, y, w, h.ControlH); y = l.Settings.yMax + 8; }
            l.Bottom = y + 8;
            l.Panel = new Rect(x - 10, l.Title.y - 8, w + 20, l.Bottom - l.Title.y + 4);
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

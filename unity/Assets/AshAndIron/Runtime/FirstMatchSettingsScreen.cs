using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public struct SettingsLayout
    {
        public Rect Panel, Title, Tiers, Message, Reset, Save, Close, Sound;
        public Rect[] Labels, Minus, Values, Plus;
        public float Bottom;
    }

    // AI-106 (D-105-05..07): the match settings form. Pure: the draft, the steppers and the messages, plus the
    // layout in HUD layout units. FirstMatchFlow owns it and draws it; nothing here is saved in a match.
    public sealed class MatchSettingsForm
    {
        public const float LongPress = .45f, Repeat = .25f, ReleaseGrace = .1f;
        public const int Cap = 0, Gold = 1, Wood = 2, Stone = 3, Stock = 4, Workers = 5, Rows = 6, BigStep = 100; // AI-130j: Stock and Workers apply to all three resources; 0 = unlimited
        public const string Hint = "Tap - or + to change a value. Hold for steps of 100.";
        public static readonly string[] Names = { "POPULATION CAP", "STARTING GOLD", "STARTING WOOD", "STARTING STONE", "DEPOSIT STOCK", "WORKERS" };
        public static readonly string[] Fields = { "populationCap", "gold", "wood", "stone", "stock", "workers" };
        public MatchSettings Draft = FirstMatchSettings.Defaults();
        public int BankOverrides { get; private set; }
        public string Message = "", Field = "";
        public int Row = -1; // the stepper row the message belongs to (its value box is drawn red)
        int pressRow = -1, pressDir; bool bigStep; float pressAt; double nextBig;

        public static int SmallStep(int row) => row == Cap ? 10 : row == Stock ? 500 : row == Workers ? 1 : 5;
        public static int StepBig(int row) => row == Stock ? 5000 : row == Workers ? 5 : BigStep;
        public static string ValueText(int row, int v) => (row == Stock || row == Workers) && v == 0 ? "NONE" : v.ToString(); // AI-130j: 0 = unlimited
        public static int Min(int row) => row == Cap ? FirstMatchSettings.PopCapMin : 0;
        public static int Max(int row) => row == Cap ? FirstMatchSettings.PopCapMax : row == Stock ? FirstMatchSettings.StockMax : row == Workers ? FirstMatchSettings.WorkersMax : FirstMatchSettings.StartMax;
        // AI-472: the starting heroes are a choice, not a changed rule. Without this every match that starts with a hero read as custom.
        public static bool IsCustom(MatchSettings m)
        {
            var rules = JsonUtility.FromJson<MatchSettings>(JsonUtility.ToJson(m)); rules.heroes = new int[0];
            return JsonUtility.ToJson(rules) != JsonUtility.ToJson(FirstMatchSetup.DefaultsFor(m.map));
        }

        public bool Pressing => pressRow >= 0;
        public bool IsPressed(int row, int dir) => pressRow == row && pressDir == dir;
        public int Value(int row) => row == Cap ? Draft.populationCap : row == Stock ? Draft.stock[0] : row == Workers ? Draft.workers[0] : Draft.starting[row - 1];

        public void Open(MatchSettings settings, int? bankOverrides = null)
        {
            Draft = FirstMatchSettings.Resolve(settings);
            BankOverrides = bankOverrides ?? FirstMatchSetup.BankOverrides(Draft, FirstMatchSetup.DefaultsFor(Draft.map));
            Message = ""; Field = ""; Row = -1; Cancel();
        }

        // RESET fills the draft with this map's defaults. SAVE commits the reset.
        public void Reset() => Open(FirstMatchSetup.DefaultsFor(Draft.map), 0);
        public void Cancel() { pressRow = -1; bigStep = false; }

        // One step. A value past its bound stays at the bound and shows that field's Validate message.
        public bool Step(int row, int dir, int step)
        {
            int v = Value(row), next = v + dir * step;
            var probe = FirstMatchSettings.Resolve(Draft); Set(probe, row, next);
            var msg = FirstMatchSettings.Validate(probe, out var field);
            if (msg.Length > 0) { Message = msg; Field = field; Row = row; next = Mathf.Clamp(next, Min(row), Max(row)); }
            else { Message = ""; Field = ""; Row = -1; }
            Set(Draft, row, next);
            if (next != v && row >= Gold && row <= Stone) BankOverrides |= 1 << (row - Gold);
            Debug.Log("AI106_SETTINGS action=step field=" + Fields[row] + " value=" + next + " message=" + Message);
            return next != v;
        }

        // Pointer contract: a press shorter than LongPress is one small step on release; holding gives a step of 100 at
        // LongPress and then every Repeat, and the release adds nothing.
        public void Press(int row, int dir, float now) { pressRow = row; pressDir = dir; pressAt = now; nextBig = now + LongPress; bigStep = false; }
        public void Hold(float now, bool down)
        {
            if (!Pressing) return;
            if (!down && now - pressAt >= ReleaseGrace) { Release(now); return; }
            if (!(now >= nextBig)) return;
            int step = StepBig(pressRow);
            int remaining = pressDir > 0 ? Max(pressRow) - Value(pressRow) : Value(pressRow) - Min(pressRow);
            int untilBound = Mathf.Max(1, remaining / step + 1);
            double due = System.Math.Floor(((double)now - nextBig) / Repeat) + 1;
            int steps = (int)System.Math.Min(untilBound, due);
            for (int i = 0; i < steps; i++) Step(pressRow, pressDir, step);
            bigStep = true;
            nextBig += due * Repeat;
        }
        public void Release(float now)
        {
            if (!Pressing) return;
            Hold(now, true);
            if (!bigStep) Step(pressRow, pressDir, SmallStep(pressRow));
            Cancel();
        }
        public void Tap(int row, int dir, float now) { Press(row, dir, now); Release(now); }

        // Hall tiers and starting resources are independent settings.
        public bool Tiers => Draft.progression;
        public void SetTiers(bool on)
        {
            if (on == Draft.progression) return;
            Draft.progression = on;
            Message = ""; Field = ""; Row = -1; Cancel();
            Debug.Log("AI106_SETTINGS action=tiers value=" + (on ? "on" : "off") + " start=" + Draft.starting[0] + "," + Draft.starting[1] + "," + Draft.starting[2]);
        }
        public string TiersLabel => "HALL TIERS\n" + (Draft.progression ? "ON" : "OFF");

        static void Set(MatchSettings m, int row, int value)
        {
            if (row == Cap) m.populationCap = value;
            else if (row == Stock) m.stock = new[] { value, value, value };
            else if (row == Workers) m.workers = new[] { value, value, value };
            else m.starting[row - 1] = value;
        }
    }

    // AI-106: pure layout of the settings screen, in HUD layout units (scale from FirstMatchHud.Compute).
    public static class FirstMatchSettingsScreen
    {
        public const string Title = "MATCH SETTINGS";
        public static string MenuLabel(bool custom, bool narrow) => custom ? (narrow ? "SETTINGS\nCUSTOM" : "MATCH SETTINGS  ·  CUSTOM") : narrow ? "SETTINGS" : "MATCH SETTINGS"; // AI-182a: narrow = a half-width button

        public static SettingsLayout Compute(HudLayout h)
        {
            var l = new SettingsLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), c = h.ControlH, gap = 4, inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 40, 440), x = h.InsetL + (inner - w) * .5f, y = h.InsetT + 14;
            float room = h.Height - h.InsetT - h.InsetB;
            float noteH = fu * 2.4f, titleH = fu * 2.2f;
            if (24 + titleH + noteH + 8 * c + 7 * gap + 10 > room)
            {
                y = h.InsetT + 8; gap = 2;
                noteH = Mathf.Min(noteH, room - 26 - titleH - 8 * c - 7 * gap);
            }
            l.Title = new Rect(x, y, w, titleH); y = l.Title.yMax + 4;
            float vw = Mathf.Max(80, fu * 5.2f), lw = w - 2 * c - vw - 18;
            l.Labels = new Rect[MatchSettingsForm.Rows]; l.Minus = new Rect[MatchSettingsForm.Rows]; l.Values = new Rect[MatchSettingsForm.Rows]; l.Plus = new Rect[MatchSettingsForm.Rows];
            for (int i = 0; i < MatchSettingsForm.Rows; i++)
            {
                l.Labels[i] = new Rect(x, y, lw, c); l.Minus[i] = new Rect(x + lw + 6, y, c, c);
                l.Values[i] = new Rect(l.Minus[i].xMax + 6, y, vw, c); l.Plus[i] = new Rect(l.Values[i].xMax + 6, y, c, c);
                y += c + gap;
            }
            y += 2;
            l.Tiers = new Rect(x, y, w, c); // AI-130j (AI-457: the greyed LATER boxes are gone)
            y += c + gap;
            l.Message = new Rect(x, y, w, noteH); y = l.Message.yMax + 4;
            // AI-054: SOUND shares the button row (a row of its own does not fit a 360x640 phone with safe-area insets). It is a device
            // setting: a tap applies and saves it at once, outside the match draft and its SAVE
            float bw = (w - 24) / 4f;
            float wide = fu >= 19 ? 26 : 18, rest = bw - wide / 3; // AI-473/488: the word COMFORT needs the room at both text sizes; AI-511: large text on a 320 wide page
            l.Sound = new Rect(x, y, bw + wide, c); l.Reset = new Rect(l.Sound.xMax + 8, y, rest, c); l.Save = new Rect(l.Reset.xMax + 8, y, rest, c); l.Close = new Rect(l.Save.xMax + 8, y, rest, c);
            y += c + 10; l.Bottom = y;
            l.Panel = new Rect(x - 10, l.Title.y - 8, w + 20, l.Bottom - l.Title.y + 4);
            return h.ShortWide && l.Panel.yMax > h.Height - h.InsetB ? ComputeWide(h) : l;
        }

        // AI-488: the steppers at the left, the rest at the right, when a short wide window cannot hold the column.
        static SettingsLayout ComputeWide(HudLayout h)
        {
            var l = new SettingsLayout();
            float u = h.UnitsPerCss, fu = FirstMatchHud.FontUnits(h.CssScale), c = h.ControlH, gap = 2 * u, inner = h.Width - h.InsetL - h.InsetR;
            float w = Mathf.Min(inner - 36 * u, 700 * u), x = h.InsetL + (inner - w) * .5f, g = 14 * u, col = (w - g) * .5f, y = h.InsetT + 8 * u;
            l.Title = new Rect(x, y, w, fu * 2f); y = l.Title.yMax + gap;
            float vw = Mathf.Max(80, fu * 4.4f), lw = col - 2 * c - vw - 18;
            l.Labels = new Rect[MatchSettingsForm.Rows]; l.Minus = new Rect[MatchSettingsForm.Rows]; l.Values = new Rect[MatchSettingsForm.Rows]; l.Plus = new Rect[MatchSettingsForm.Rows];
            for (int i = 0; i < MatchSettingsForm.Rows; i++)
            {
                float ry = y + i * (c + gap);
                l.Labels[i] = new Rect(x, ry, lw, c); l.Minus[i] = new Rect(x + lw + 6, ry, c, c);
                l.Values[i] = new Rect(l.Minus[i].xMax + 6, ry, vw, c); l.Plus[i] = new Rect(l.Values[i].xMax + 6, ry, c, c);
            }
            float end = y + MatchSettingsForm.Rows * (c + gap) - gap, rx = x + col + g;
            l.Tiers = new Rect(rx, y, col, c);
            float wide = 18, bw = (col - 8) * .5f;
            l.Save = new Rect(rx, end - c, bw, c); l.Close = new Rect(rx + bw + 8, end - c, bw, c);
            l.Sound = new Rect(rx, l.Save.y - c - 8, bw + wide, c); l.Reset = new Rect(l.Sound.xMax + 8, l.Sound.y, bw - wide, c);
            l.Message = new Rect(rx, l.Tiers.yMax + gap, col, l.Sound.y - l.Tiers.yMax - 2 * gap);
            l.Bottom = end + 6 * u;
            l.Panel = new Rect(x - 10, l.Title.y - 4 * u, w + 20, l.Bottom - l.Title.y + 4 * u);
            return l;
        }
    }
}

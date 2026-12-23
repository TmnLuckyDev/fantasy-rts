using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public struct SettingsLayout
    {
        public Rect Panel, Title, Tiers, LaterLabel, Message, Reset, Save, Close, SoundLabel;
        public Rect[] Labels, Minus, Values, Plus, Later, Sound;
        public float Bottom;
    }

    // AI-106: one greyed row. Field is the MatchSettings member it stands for; its toast is the Validate text for that field.
    public struct LaterRow { public string Name, Tag, Field; public LaterRow(string n, string t, string f) { Name = n; Tag = t; Field = f; } }

    // AI-106 (D-105-05..07): the match settings form. Pure: the draft, the steppers, the LATER rows and the messages, plus the
    // layout in HUD layout units. FirstMatchFlow owns it and draws it; nothing here is saved in a match.
    public sealed class MatchSettingsForm
    {
        public const float LongPress = .45f, Repeat = .25f, ReleaseGrace = .1f;
        public const int Cap = 0, Gold = 1, Wood = 2, Stone = 3, Stock = 4, Workers = 5, Rows = 6, BigStep = 100; // AI-130j: Stock and Workers apply to all three resources; 0 = unlimited
        public const string Hint = "Tap - or + to change a value. Hold for steps of 100.", LaterTitle = "NOT IN THIS BUILD YET";
        public static readonly string[] Names = { "POPULATION CAP", "STARTING GOLD", "STARTING WOOD", "STARTING STONE", "DEPOSIT STOCK", "WORKERS" };
        public static readonly string[] Fields = { "populationCap", "gold", "wood", "stone", "stock", "workers" };
        // D-105-05 greyed rows, two per line. The toast is FirstMatchSettings.Validate's message for that field, except MORE MAPS:
        // since AI-143 Validate accepts Ashford Crossing Classic, and the map choice itself comes with AI-144 (it needs the map drawn).
        public const string MoreMapsLater = "More maps arrive in a later update.";
        public static readonly LaterRow[] Later =
        {
            new LaterRow("CONTROL POINTS", "LATER", "mode"), new LaterRow("MORE MAPS", "LATER", "map"),
            new LaterRow("TIME LIMIT", "LATER", "minutes"), // AI-130j: RANDOM STARTS and SITES PER SIDE left the screen to make room for the tiers toggle and two steppers; Validate still refuses them
        };

        public MatchSettings Draft = FirstMatchSettings.Defaults();
        public string Message = "", Field = "";
        public int Row = -1; // the stepper row the message belongs to (its value box is drawn red)
        int pressRow = -1, pressDir, bigSteps; float pressAt, nextBig;

        public static int SmallStep(int row) => row == Cap ? 10 : row == Stock ? 500 : row == Workers ? 1 : 5;
        public static int StepBig(int row) => row == Stock ? 5000 : row == Workers ? 5 : BigStep;
        public static string ValueText(int row, int v) => (row == Stock || row == Workers) && v == 0 ? "NONE" : v.ToString(); // AI-130j: 0 = unlimited
        public static int Min(int row) => row == Cap ? FirstMatchSettings.PopCapMin : 0;
        public static int Max(int row) => row == Cap ? FirstMatchSettings.PopCapMax : row == Stock ? FirstMatchSettings.StockMax : row == Workers ? FirstMatchSettings.WorkersMax : FirstMatchSettings.StartMax;
        public static string LaterText(int i) => Later[i].Name + "  ·  " + Later[i].Tag;
        public static string LaterTwoLines(int i) => Later[i].Name + "\n" + Later[i].Tag;
        public static bool IsCustom(MatchSettings m) => JsonUtility.ToJson(FirstMatchSettings.Resolve(m)) != JsonUtility.ToJson(FirstMatchSettings.Defaults());

        public bool Pressing => pressRow >= 0;
        public bool IsPressed(int row, int dir) => pressRow == row && pressDir == dir;
        public int Value(int row) => row == Cap ? Draft.populationCap : row == Stock ? Draft.stock[0] : row == Workers ? Draft.workers[0] : Draft.starting[row - 1];

        // The edit starts from a copy of the stored preference; CLOSE drops the copy.
        public void Open(MatchSettings stored) { Draft = FirstMatchSettings.Resolve(stored); Message = ""; Field = ""; Row = -1; Cancel(); }
        // RESET fills the form with Defaults(); the preference is untouched until SAVE (D-105-07, match-settings.ts:69).
        public void Reset() { Draft = FirstMatchSettings.Defaults(); Message = ""; Field = ""; Row = -1; Cancel(); }
        public void Cancel() { pressRow = -1; bigSteps = 0; }

        // One step. A value past its bound stays at the bound and shows that field's Validate message.
        public bool Step(int row, int dir, int step)
        {
            int v = Value(row), next = v + dir * step;
            var probe = FirstMatchSettings.Resolve(Draft); Set(probe, row, next);
            var msg = FirstMatchSettings.Validate(probe, out var field);
            if (msg.Length > 0) { Message = msg; Field = field; Row = row; next = Mathf.Clamp(next, Min(row), Max(row)); }
            else { Message = ""; Field = ""; Row = -1; }
            Set(Draft, row, next);
            Debug.Log("AI106_SETTINGS action=step field=" + Fields[row] + " value=" + next + " message=" + Message);
            return next != v;
        }

        // Pointer contract: a press shorter than LongPress is one small step on release; holding gives a step of 100 at
        // LongPress and then every Repeat, and the release adds nothing.
        public void Press(int row, int dir, float now) { pressRow = row; pressDir = dir; pressAt = now; nextBig = now + LongPress; bigSteps = 0; }
        public void Hold(float now, bool down)
        {
            if (!Pressing) return;
            if (!down && now - pressAt >= ReleaseGrace) { Release(now); return; }
            while (now >= nextBig) { Step(pressRow, pressDir, StepBig(pressRow)); bigSteps++; nextBig += Repeat; }
        }
        public void Release(float now)
        {
            if (!Pressing) return;
            Hold(now, true);
            if (bigSteps == 0) Step(pressRow, pressDir, SmallStep(pressRow));
            Cancel();
        }
        public void Tap(int row, int dir, float now) { Press(row, dir, now); Release(now); }

        // AI-130j (D-130-03): the TOWN HALL TIERS toggle. ON while the bank is the first-land default makes it the skirmish 300/180/120;
        // OFF while it is 300/180/120 restores the default; any custom bank is never touched.
        public static readonly int[] TiersBank = { 300, 180, 120 };
        static bool Same(int[] a, int[] b) => a != null && a.Length == 3 && a[0] == b[0] && a[1] == b[1] && a[2] == b[2];
        public bool Tiers => Draft.progression;
        public void SetTiers(bool on)
        {
            if (on == Draft.progression) return;
            Draft.progression = on;
            if (on && Same(Draft.starting, FirstMatchSettings.Defaults().starting)) Draft.starting = (int[])TiersBank.Clone();
            else if (!on && Same(Draft.starting, TiersBank)) Draft.starting = FirstMatchSettings.Defaults().starting;
            Message = ""; Field = ""; Row = -1; Cancel();
            Debug.Log("AI106_SETTINGS action=tiers value=" + (on ? "on" : "off") + " start=" + Draft.starting[0] + "," + Draft.starting[1] + "," + Draft.starting[2]);
        }
        public string TiersLabel => "HALL TIERS\n" + (Draft.progression ? "ON" : "OFF");

        // The greyed row's text: Validate's message for a draft with that field switched on. The draft is not changed.
        public string LaterMessage(int i)
        {
            var m = FirstMatchSettings.Resolve(Draft);
            switch (Later[i].Field)
            {
                case "mode": m.mode = FirstMatchSettings.Control; break;
                case "map": return MoreMapsLater;
                case "randomStarts": m.randomStarts = true; break;
                case "minutes": m.minutes = 30; break;
                case "sites": m.sites = new[] { 2, 2, 2 }; break;
            }
            return FirstMatchSettings.Validate(m, out _);
        }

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
            float fu = FirstMatchHud.FontUnits(h.Scale), c = h.ControlH, gap = 4, inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 40, 440), x = h.InsetL + (inner - w) * .5f, y = h.InsetT + 14;
            l.Title = new Rect(x, y, w, fu * 2.2f); y = l.Title.yMax + 4;
            float vw = Mathf.Max(80, fu * 5.2f), lw = w - 2 * c - vw - 18;
            l.Labels = new Rect[MatchSettingsForm.Rows]; l.Minus = new Rect[MatchSettingsForm.Rows]; l.Values = new Rect[MatchSettingsForm.Rows]; l.Plus = new Rect[MatchSettingsForm.Rows];
            for (int i = 0; i < MatchSettingsForm.Rows; i++)
            {
                l.Labels[i] = new Rect(x, y, lw, c); l.Minus[i] = new Rect(x + lw + 6, y, c, c);
                l.Values[i] = new Rect(l.Minus[i].xMax + 6, y, vw, c); l.Plus[i] = new Rect(l.Values[i].xMax + 6, y, c, c);
                y += c + gap;
            }
            y += 2;
            l.LaterLabel = new Rect(x, y, w, fu * 1.6f); y = l.LaterLabel.yMax + 2;
            float cw = (w - 8) / 2f; int n = MatchSettingsForm.Later.Length; l.Later = new Rect[n];
            for (int i = 0; i < n; i++) l.Later[i] = new Rect(x + (i % 2) * (cw + 8), y + (i / 2) * (c + gap), cw, c);
            l.Tiers = new Rect(x + (n % 2) * (cw + 8), y + (n / 2) * (c + gap), cw, c); // AI-130j: the toggle is the last grid cell
            y += (n + 2) / 2 * (c + gap);
            // AI-054: SOUND is a device setting: a tap applies and saves it at once, outside the match draft and its SAVE
            float sw = Mathf.Max(c, fu * 4.4f), slw = w - 3 * sw - 2 * gap;
            l.SoundLabel = new Rect(x, y, slw, c); l.Sound = new Rect[3];
            for (int i = 0; i < 3; i++) l.Sound[i] = new Rect(x + slw + i * (sw + gap), y, sw, c);
            y += c + gap;
            l.Message = new Rect(x, y, w, fu * 2.4f); y = l.Message.yMax + 4;
            float bw = (w - 16) / 3f;
            l.Reset = new Rect(x, y, bw, c); l.Save = new Rect(x + bw + 8, y, bw, c); l.Close = new Rect(x + 2 * (bw + 8), y, bw, c);
            y += c + 10; l.Bottom = y;
            l.Panel = new Rect(x - 10, l.Title.y - 8, w + 20, l.Bottom - l.Title.y + 4);
            return l;
        }
    }
}

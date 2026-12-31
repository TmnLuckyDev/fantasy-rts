using UnityEngine;

namespace AshAndIron.Game
{
    // AI-473: three optional comfort choices, kept on the device (PlayerPrefs), never in a match or its save. All off is the look as it was.
    // Presentation only; the rules never read any of it. The sound level is FirstMatchSoundRules.Level.
    public static class FirstMatchComfort
    {
        public const string TextKey = "ai.comfort.text", ColoursKey = "ai.comfort.colours", CalmKey = "ai.comfort.calm";
        static int loaded = -1; // bit 0 large text, bit 1 clear colours, bit 2 calm effects

        // Only the stored value 1 switches a choice on: a missing or damaged entry is off.
        static int Bits
        {
            get
            {
                if (loaded < 0)
                {
                    loaded = (PlayerPrefs.GetInt(TextKey, 0) == 1 ? 1 : 0) | (PlayerPrefs.GetInt(ColoursKey, 0) == 1 ? 2 : 0) | (PlayerPrefs.GetInt(CalmKey, 0) == 1 ? 4 : 0);
                    FirstMatchCombatFx.ReducedMotion = (loaded & 4) != 0;
                }
                return loaded;
            }
        }
        static void Set(int bit, string key, bool on)
        {
            int next = on ? Bits | bit : Bits & ~bit;
            PlayerPrefs.SetInt(key, on ? 1 : 0); PlayerPrefs.Save();
            loaded = next; FirstMatchCombatFx.ReducedMotion = (next & 4) != 0;
        }
        public static bool LargeText { get => (Bits & 1) != 0; set => Set(1, TextKey, value); }
        public static bool ClearColours { get => (Bits & 2) != 0; set => Set(2, ColoursKey, value); }
        public static bool Calm { get => (Bits & 4) != 0; set => Set(4, CalmKey, value); }
        public static void Load() { _ = Bits; }
        public static void Forget() { loaded = -1; FirstMatchCombatFx.ReducedMotion = false; }

        // Large text in layout units: 18 (13.7 CSS px at 320x568, 15.4 at 360x640, 17.7 at 412x915 on a 2x screen), more where a unit is smaller than a CSS px.
        public const int LargeUnits = 18;
        public const float LargeCss = 15.4f;
        public static int LargeFont(float scale) => scale >= 1f ? LargeUnits : Mathf.Max(LargeUnits, Mathf.CeilToInt(LargeCss / Mathf.Max(.1f, scale)));

        public static string TextLabel => "TEXT SIZE: " + (LargeText ? "LARGE" : "NORMAL");
        public static string ColoursLabel => "SIDE COLOURS: " + (ClearColours ? "CLEAR" : "NORMAL");
        public static string CalmLabel => "EFFECTS: " + (Calm ? "CALM" : "FULL");
        public static string SoundLabel => "SOUND: " + FirstMatchSoundRules.LevelNames[FirstMatchSoundRules.Level];
        public const string Title = "COMFORT", ButtonText = "COMFORT", BackText = "BACK";
        public static readonly string[] Notes = { "Bigger words in matches and menus.", "Clear: you are light blue, enemies dark orange.", "Calm: no hit flashes, lunges or pulsing.", "Off, low or normal." };
    }

    public struct ComfortLayout { public Rect Panel, Title, Back, EdgeScroll; public Rect[] Buttons, Notes; public float Bottom; }

    // Pure layout of the COMFORT page in HUD layout units: four buttons, each with one line about it, and BACK.
    public static class FirstMatchComfortScreen
    {
        public static ComfortLayout Compute(HudLayout h, bool edgeScroll = false)
        {
            var l = new ComfortLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, ctl = h.ControlH, pad = 16, g = 8;
            float pw = Mathf.Min(inner - 24, 420), x = h.InsetL + (inner - pw) * .5f, w = pw - 2 * pad, title = fu * 2f, note = fu * 2.9f;
            float room = h.Height - h.InsetT - h.InsetB - 16;
            if (pad * 2 + title + g + 4 * (ctl + 2 + note + g) + ctl > room)
                note = Mathf.Max(fu * 1.45f, (room - 2 * pad - title - 5 * g - 5 * ctl - 8) / 4);
            float ph = pad + title + g + 4 * (ctl + 2 + note + g) + ctl + pad;
            float y = h.InsetT + Mathf.Max(8, (h.Height - h.InsetT - h.InsetB - ph) * .5f);
            l.Panel = new Rect(x, y, pw, ph); y += pad;
            l.Title = new Rect(x + pad, y, w, title); y += title + g;
            l.Buttons = new Rect[4]; l.Notes = new Rect[4];
            for (int i = 0; i < 4; i++)
            {
                l.Buttons[i] = new Rect(x + pad, y, w, ctl); y += ctl + 2;
                l.Notes[i] = new Rect(x + pad, y, w, note); y += note + g;
            }
            l.Back = new Rect(x + pad, y, w, ctl); l.Bottom = l.Panel.yMax;
            if (h.ShortWide && y + ctl + pad > h.Height - h.InsetB) l = ComputeWide(h);
            if (edgeScroll)
            {
                var back = l.Back;
                float width = (back.width - g) * .68f;
                l.EdgeScroll = new Rect(back.x, back.y, width, back.height);
                l.Back.xMin = l.EdgeScroll.xMax + g;
            }
            return l;
        }

        // AI-488: two by two, then BACK, when a short wide window cannot hold the column.
        static ComfortLayout ComputeWide(HudLayout h)
        {
            var l = new ComfortLayout();
            float u = h.UnitsPerCss, fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, ctl = h.ControlH, pad = 10 * u, g = 10 * u;
            float pw = Mathf.Min(inner - 16 * u, 640 * u), x = h.InsetL + (inner - pw) * .5f, col = (pw - 2 * pad - g) * .5f, title = fu * 2f, note = fu * 2.9f;
            float ph = pad + title + 2 * (ctl + 2 + note + 4 * u) + ctl + pad;
            float y = h.InsetT + Mathf.Max(4 * u, (h.Height - h.InsetT - h.InsetB - ph) * .5f);
            l.Panel = new Rect(x, y, pw, ph); y += pad;
            l.Title = new Rect(x + pad, y, pw - 2 * pad, title); y += title;
            l.Buttons = new Rect[4]; l.Notes = new Rect[4];
            for (int i = 0; i < 4; i++)
            {
                float bx = x + pad + (i % 2) * (col + g), by = y + (i / 2) * (ctl + 2 + note + 4 * u);
                l.Buttons[i] = new Rect(bx, by, col, ctl); l.Notes[i] = new Rect(bx, by + ctl + 2, col, note);
            }
            l.Back = new Rect(x + pad, y + 2 * (ctl + 2 + note + 4 * u), pw - 2 * pad, ctl); l.Bottom = l.Panel.yMax;
            return l;
        }
    }
}

using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-125: unit names on buttons. Nothing is renamed: a name that is too wide goes on two lines, then drops to the 14 px policy size,
    // and only a single word that is still too wide is broken with a hyphen. Presentation only.
    public static class FirstMatchUnitNames
    {
        // A hero is named by the first name, as the card always has.
        public static string ButtonName(string kind) => FirstMatchRaces.IsHero(kind) ? kind.Split(' ')[0] : kind;

        // `width`: the button's width in layout units; `min`: the smallest font the policy allows. size = the font to draw the button with.
        public static string Fit(string name, float width, GUIStyle style, int min, out int size)
        {
            size = style.fontSize;
            if (Wide(name, style, size) <= width) return name;
            var two = Split(name);
            if (two.IndexOf('\n') >= 0) size = Mathf.Min(size, min); // three lines (two of name, one of price) only fit at the policy size
            if (two.IndexOf('\n') >= 0 && Wide(two, style, size) <= width) return two;
            size = Mathf.Min(size, min);
            if (Wide(two, style, size) <= width || two.IndexOf('\n') >= 0) return two;
            int cut = (name.Length + 1) / 2;
            return name.Substring(0, cut) + "-\n" + name.Substring(cut);
        }

        // The widest line, padding included.
        public static float Wide(string text, GUIStyle style, int size)
        {
            int keep = style.fontSize; style.fontSize = size; float w = 0f;
            foreach (var line in text.Split('\n')) w = Mathf.Max(w, style.CalcSize(new GUIContent(line)).x);
            style.fontSize = keep; return w;
        }

        // Two lines cut at the space that leaves the shorter longest line; a single word stays whole.
        static string Split(string name)
        {
            int best = -1, longest = int.MaxValue;
            for (int i = name.IndexOf(' '); i > 0; i = name.IndexOf(' ', i + 1))
            {
                int n = Mathf.Max(i, name.Length - i - 1);
                if (n < longest) { longest = n; best = i; }
            }
            return best < 0 ? name : name.Substring(0, best) + "\n" + name.Substring(best + 1);
        }
    }
}

using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public enum PickKind { None = 0, Map = 1, Opponent = 2, Player = 3 } // AI-515: Player = your own race, on the room page

    public struct PickLayout { public Rect Panel, Title, Back, Note, StyleLine; public Rect[] Rows, Styles; public int Columns; public float Bottom; }

    // AI-479: the MAP and OPPONENT sheets. Pure: the rows' words, the land picture of a map and the layout in HUD layout units.
    public static class FirstMatchPick
    {
        public const string MapTitle = "Choose a map", OpponentTitle = "Choose opponent", RaceTitle = "Choose your race", Back = "BACK";
        public const string OwnRaceLine = "Your own race. Choose another one.", FirstLandNote = "On First Land the computer sends only basic soldiers.";

        // How each map plays, from its land and rules. Never says where a start, a mine or a quarry is.
        public static string MapLine(string map) =>
            map == FirstMatchSettings.FirstLand ? "One gap leads across. Small raids."
            : map == FirstMatchSettings.AshfordOriginal ? "A river with two bridges. Roads lead across."
            : map == FirstMatchSettings.AshfordExpanded ? "A long river crossed by four bridges."
            : map == FirstMatchSettings.PinewatchVale ? "Woods everywhere, no river. Many ways round."
            : map == FirstMatchSettings.IronbreakPass ? "A rock ridge with three passes to hold."
            : map == FirstMatchSettings.TwinmereBasin ? "Big lakes and three bridges. Room for ships." : "";

        public static string RaceLine(string race) =>
            race == FirstMatchRaces.Orc ? "Tough Cleavers. Ogres strike two at once."
            : race == FirstMatchRaces.Dwarf ? "Slow, heavy armor. They bring siege guns."
            : race == FirstMatchRaces.Elf ? "Quick, far-shooting archers, and healers."
            : race == FirstMatchRaces.Undead ? "Cheap skeletons, and they raise the dead."
            : "Balanced army. Fast Knights, long crossbows.";

        // AI-136: the computer's play style, a row of buttons under the races with one line about the marked one.
        public static string StyleName(string style) => style == MatchSetup.Rush ? "Rush" : style == MatchSetup.Defensive ? "Defensive"
            : style == MatchSetup.Counter ? "Counter" : style == MatchSetup.Expansion ? "Expansion" : "Balanced";
        public static string StyleLine(string style) =>
            style == MatchSetup.Rush ? "Early, frequent raids after your workers."
            : style == MatchSetup.Defensive ? "Towers and walls, then late, large attacks."
            : style == MatchSetup.Counter ? "Waits, answers your army, then hits back."
            : style == MatchSetup.Expansion ? "Many workers first, then very large waves."
            : "The usual opponent: steady, growing waves.";

        public static Vector2Int Size(string map)
        {
            if (map == FirstMatchSettings.FirstLand) return new Vector2Int(FirstMatchPath.Width, FirstMatchPath.Height);
            var t = FirstMatchMaps.Get(map);
            return t == null ? Vector2Int.zero : new Vector2Int(t.Map.Width, t.Map.Height);
        }

        public static string SizeLine(string map)
        {
            var s = Size(map); int cells = s.x * s.y;
            if (cells == 0) return "";
            string word = cells < 2000 ? "Tiny" : cells < 4000 ? "Small" : cells < 8000 ? "Medium" : cells < 12000 ? "Large" : "Very large";
            return word + ", " + s.x + " x " + s.y;
        }

        public static readonly Color32 Land = new Color32(96, 128, 72, 255), Forest = new Color32(36, 76, 44, 255), Water = new Color32(72, 142, 204, 255), Rock = new Color32(172, 166, 152, 255);

        // The land picture, row 0 at the bottom as on the minimap: land, water, rock and forest only. Roads, mines and quarries take the colour
        // of the land around them, so nothing points at a start base or a deposit. Null when the map does not load.
        public static Color32[] Preview(string map, out int width, out int height)
        {
            var size = Size(map); width = size.x; height = size.y;
            if (width == 0) return null;
            var pixels = new Color32[width * height];
            if (map == FirstMatchSettings.FirstLand)
            {
                for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
                    pixels[y * width + x] = (x == 17 || x == 18) && !FirstMatchPath.IsPassable(x, y) ? Rock : Land; // only the middle ridge; the other closed cells are deposits
                return pixels;
            }
            var data = FirstMatchMaps.Get(map).Map;
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                var tile = data.TileAt(x, y);
                pixels[y * width + x] = tile == MapTile.Mine || tile == MapTile.Quarry || tile == MapTile.Road ? Around(data, x, y) : Colour(tile);
            }
            return Widen(pixels, data, width, height);
        }

        // A river or a ridge is a few cells wide and would vanish in a small picture: water and rock take one more cell to each side.
        // Bridges stay land, so a crossing still shows as a gap.
        static Color32[] Widen(Color32[] from, FirstMatchMapData data, int width, int height)
        {
            var into = (Color32[])from.Clone();
            for (int y = 0; y < height; y++) for (int x = 0; x < width; x++)
            {
                int i = y * width + x;
                if (!from[i].Equals(Land) || data.TileAt(x, y) == MapTile.Bridge) continue;
                bool Is(Color32 c) => (x > 0 && from[i - 1].Equals(c)) || (x < width - 1 && from[i + 1].Equals(c));
                if (Is(Water)) into[i] = Water; else if (Is(Rock)) into[i] = Rock;
            }
            return into;
        }

        static Color32 Colour(MapTile t) => t == MapTile.Water ? Water : t == MapTile.Rock ? Rock : t == MapTile.Forest ? Forest : Land;

        // The most common land among the eight neighbours; roads and deposits do not count, a tie or nothing is open land.
        static Color32 Around(FirstMatchMapData data, int x, int y)
        {
            int water = 0, rock = 0, forest = 0, land = 0;
            for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++)
            {
                if ((dx == 0 && dy == 0) || !data.InBounds(x + dx, y + dy)) continue;
                var t = data.TileAt(x + dx, y + dy);
                if (t == MapTile.Water) water++; else if (t == MapTile.Rock) rock++; else if (t == MapTile.Forest) forest++; else if (t == MapTile.Grass || t == MapTile.Bridge) land++;
            }
            return forest > land && forest >= rock && forest >= water ? Forest : rock > land && rock >= water ? Rock : water > land ? Water : Land;
        }

        // A title row with BACK, then the rows: one column in portrait, two in landscape. Rows share the free height and are never taller than their words need.
        public static PickLayout Compute(HudLayout h, PickKind kind, int count, bool note, int styles = 0)
        {
            var l = new PickLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, pad = 12, g = 6;
            bool landscape = h.Width > h.Height;
            l.Columns = landscape ? 2 : 1;
            float pw = Mathf.Min(inner - 16, landscape ? 1200 : 420), x = h.InsetL + (inner - pw) * .5f, w0 = pw - 2 * pad;
            float touch = 48f * Mathf.Max(1f, h.PxPerCss) / h.Scale; // 48 CSS px; the HUD caps ControlH below it on a short or narrow screen
            float head = Mathf.Max(h.ControlH, touch);
            float noteH = note ? fu * 2.6f + g : 0f, room = h.Height - h.InsetT - h.InsetB - 8;
            int per = (count + l.Columns - 1) / l.Columns;
            // AI-136: the style row takes the note's place; in landscape its line stands beside the buttons, so the rows keep their height
            float lineH = fu * 2.6f, styleH = styles > 0 ? touch + g + (landscape ? 0 : lineH + g) : 0f;
            noteH += styleH;
            // name, size and two lines of text for a map; name and two lines for a race
            float want = Mathf.Max(touch, (kind == PickKind.Map ? 4.6f : 3.4f) * fu + 16);
            float available = room - 2 * pad - head - g - noteH;
            if (per * touch + (per - 1) * g > available && !landscape)
            {
                l.Columns = 2;
                per = (count + 1) / 2;
            }
            float row = Mathf.Min(want, (available - (per - 1) * g) / per);
            float ph = 2 * pad + head + g + per * row + (per - 1) * g + noteH, y = h.InsetT + 4 + Mathf.Max(0, (room - ph) * .5f);
            l.Panel = new Rect(x, y, pw, ph);
            float backW = Mathf.Max(touch, fu * 4.5f);
            l.Title = new Rect(x + pad, y + pad, w0 - backW - g, head);
            l.Back = new Rect(x + pad + w0 - backW, y + pad, backW, head);
            float top = y + pad + head + g, cw = (w0 - (l.Columns - 1) * g) / l.Columns;
            l.Rows = new Rect[count];
            for (int i = 0; i < count; i++) l.Rows[i] = new Rect(x + pad + (i / per) * (cw + g), top + (i % per) * (row + g), cw, row);
            if (note) l.Note = new Rect(x + pad, top + per * (row + g), w0, noteH - styleH - g);
            l.Styles = new Rect[styles];
            if (styles > 0)
            {
                float sy = top + per * (row + g) + noteH - styleH, span = landscape ? Mathf.Max(styles * touch + (styles - 1) * 4, w0 * .52f) : w0, bw = (span - (styles - 1) * 4) / styles;
                for (int i = 0; i < styles; i++) l.Styles[i] = new Rect(x + pad + i * (bw + 4), sy, bw, touch);
                l.StyleLine = landscape ? new Rect(x + pad + span + g, sy, w0 - span - g, touch) : new Rect(x + pad, sy + touch + g, w0, lineH);
            }
            l.Bottom = l.Panel.yMax;
            return l;
        }
    }
}

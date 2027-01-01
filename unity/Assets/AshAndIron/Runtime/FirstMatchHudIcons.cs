using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-463: the icons of the resource bar and the command buttons, painted by code into small textures the first time each is asked for
    // (no art files, so nothing is added to the download). Outlined shapes with a lit upper left and a shaded lower right, like the unit sprites.
    // Presentation only. ?art=classic draws none of them.
    public static partial class FirstMatchHudIcons
    {
        public const string Gold = "gold", Wood = "wood", Stone = "stone", Pop = "pop", Attack = "attack", AttackMove = "attackmove", Move = "move", Stop = "stop",
            Army = "army", Workers = "workers", Recruit = "recruit", Build = "build", Repair = "repair", Retreat = "retreat", Back = "back", Explore = "explore",
            Cancel = "cancel", Select = "select", Map = "map", Menu = "menu", Base = "base", SendIdle = "sendidle", Rally = "rally", Upgrade = "upgrade",
            Research = "research", Split = "split", Fortify = "fortify", Resume = "resume", More = "more", Queue = "queue", Board = "board", Unload = "unload",
            // The abilities, one picture per kind of effect: a rally for others, arrows on an area, defence, healing, the dead raised, frost on an area, speed, the caster's own blows.
            Cry = "cry", Volley = "volley", Shield = "shield", Heal = "heal", Raise = "raise", Chill = "chill", Haste = "haste", Aim = "aim",
            Caltrop = "caltrop", Flame = "flame", // AI-301i
            Charge = "charge", Quarry = "quarry", Mark = "mark", Dart = "dart"; // AI-301g
        public static readonly string[] All = { Gold, Wood, Stone, Pop, Attack, AttackMove, Move, Stop, Army, Workers, Recruit, Build, Repair, Retreat, Back, Explore,
            Cancel, Select, Map, Menu, Base, SendIdle, Rally, Upgrade, Research, Split, Fortify, Resume, More, Queue, Board, Unload, Cry, Volley, Shield, Heal, Raise, Chill, Haste, Aim, Caltrop, Flame, Charge, Quarry, Mark, Dart };

        // The icon of a command card slot id; null = the button keeps its words only (training, building kinds). A unit ability's id is its name in capitals.
        public static string ForCommand(string id)
        {
            switch (id)
            {
                case FirstMatchCommandCard.Gold: return Gold;
                case FirstMatchCommandCard.Wood: return Wood;
                case FirstMatchCommandCard.Stone: return Stone;
                case FirstMatchCommandCard.Attack: return Attack;
                case FirstMatchCommandCard.AttackMove: return AttackMove;
                case FirstMatchCommandCard.Move: return Move;
                case FirstMatchCommandCard.Stop: return Stop;
                case FirstMatchCommandCard.Army: case FirstMatchCommandCard.TabArmy: return Army;
                case FirstMatchCommandCard.Workers: case FirstMatchCommandCard.TabWorkers: case FirstMatchCommandCard.AssignWorker: return Workers;
                case FirstMatchCommandCard.Recruit: return Recruit;
                case FirstMatchCommandCard.Build: return Build;
                case FirstMatchCommandCard.Repair: return Repair;
                case FirstMatchCommandCard.Retreat: return Retreat;
                case FirstMatchCommandCard.Back: return Back;
                case FirstMatchCommandCard.Explore: case FirstMatchCommandCard.TabScouts: return Explore;
                case FirstMatchCommandCard.Cancel: case FirstMatchCommandCard.Dismiss: case FirstMatchCommandCard.Demolish:
                case FirstMatchCommandCard.ConfirmDismiss: case FirstMatchCommandCard.ConfirmDemolish: return Cancel;
                case FirstMatchCommandCard.Select: return Select;
                case FirstMatchCommandCard.Rally: case FirstMatchCommandCard.RallyHere: return Rally;
                case FirstMatchCommandCard.UpgradeOne: case FirstMatchCommandCard.UpgradeAll: case FirstMatchCommandCard.Upgrade: return Upgrade;
                case FirstMatchCommandCard.Research: return Research;
                case FirstMatchCommandCard.Split: return Split;
                case FirstMatchCommandCard.FortressBtn: return Fortify;
                case FirstMatchCommandCard.Resume: return Resume;
                case FirstMatchCommandCard.More: return More;
                case FirstMatchCommandCard.BuildQueue: case FirstMatchCommandCard.QueueNext: return Queue;
                case FirstMatchCommandCard.BoardBtn: return Board;
                case FirstMatchCommandCard.UnloadBtn: return Unload;
                case FirstMatchCommandCard.WarCry: case "SIEGE COMMAND": return Cry;
                case FirstMatchCommandCard.ArrowStorm: return Volley;
                case "SHIELD WALL": case "STONEHEART AURA": return Shield;
                case "MEND": return Heal;
                case "RAISE THE FALLEN": return Raise;
                case "GRAVE CHILL": return Chill;
                case "WINDSTRIDE": return Haste;
                case "STEADY AIM": case "MOONSHOT": case "GRAVE MIGHT": return Aim;
                default: return null;
            }
        }

        // Where the icon and the word go on a button. 0 = no room, the button is drawn as before; 1 = icon above the word; 2 = icon at the left.
        // `widest`: the widest line of the word as it is drawn today; `size`: its font; the word is never made smaller and never wrapped anew.
        public const float MinIcon = 14f, MaxIcon = 30f;
        public static int Place(Rect button, float widest, int lines, int size, out Rect icon, out Rect words)
        {
            icon = words = default;
            float block = lines == 1 ? size * 1.2f : lines * size, side = Mathf.Min(MaxIcon, button.height - block - 4f); // two lines stand a font size apart, as on the training buttons
            if (side >= MinIcon && widest <= button.width - 4f)
            {
                float top = button.y + (button.height - side - block) * .5f;
                icon = new Rect(button.center.x - side * .5f, top, side, side);
                words = new Rect(button.x, top + side + .25f, button.width, block);
                return 1;
            }
            side = Mathf.Min(22f, button.height - 8f);
            if (widest + side + 8f > button.width || side < MinIcon) return 0;
            float left = button.center.x - (side + 3f + widest) * .5f;
            icon = new Rect(left, button.center.y - side * .5f, side, side);
            words = new Rect(left + side + 3f, button.center.y - block * .5f, widest, block);
            return 2;
        }

        // "Army (8)" and "Workers (4)" (on one line or two): the word stands alone under its icon and the number goes beside the icon.
        public static bool SplitCount(string text, out string word, out string number)
        {
            word = number = null;
            int open = text.IndexOf('(');
            if (open < 2 || text[text.Length - 1] != ')' || (text[open - 1] != ' ' && text[open - 1] != '\n')) return false;
            word = text.Substring(0, open - 1); number = text.Substring(open + 1, text.Length - open - 2);
            return (word == "Army" || word == "Workers") && int.TryParse(number, out _);
        }

        // False = no room for the word and the number that way; the button is then drawn with its two lines.
        public static bool PlaceCounted(Rect button, float wordWide, float numberWide, int size, out Rect icon, out Rect words, out Rect number, bool shift = false)
        {
            number = default;
            if (Place(button, wordWide, 1, size, out icon, out words) != 1) return false;
            number = new Rect(icon.xMax + 3f, icon.center.y - size * .65f, numberWide, size * 1.3f);
            if (number.xMax <= button.xMax - 2f) return true;
            if (!shift || icon.width + 3f + numberWide > button.width - 4f) return false;
            icon.x = button.center.x - (icon.width + 3f + numberWide) * .5f; number.x = icon.xMax + 3f; // AI-473: large text moves the pair, the picture keeps its size
            return true;
        }

        // A two-word name on one line that would come closer than SideMargin to the button's edge stands on two lines instead ("Arrow Storm").
        public const float SideMargin = 8f;
        public static bool Wraps(string text, float wide, float buttonWidth) => wide > buttonWidth - 2f * SideMargin && text.IndexOf(' ') > 0 && text.IndexOf('\n') < 0;

        public const int Size = 64;
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Texture2D Get(string key)
        {
            if (key == null) return null;
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            var p = new Painter();
            if (!Paint(p, key)) return null;
            t = new Texture2D(Size, Size, TextureFormat.RGBA32, true) { name = "ai463-icon " + key, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp };
            t.SetPixels(p.Pixels); t.Apply(true, false);
            return cache[key] = t;
        }

        static readonly Dictionary<string, Texture2D> grey = new Dictionary<string, Texture2D>();

        public static Texture2D GreySkill(string key)
        {
            if (grey.TryGetValue(key, out var cached) && cached != null) return cached;
            var original = Get(key);
            if (original == null) return null;
            var pixels = original.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                var pixel = pixels[i];
                byte luma = (byte)((54 * pixel.r + 183 * pixel.g + 19 * pixel.b) >> 8);
                pixels[i] = new Color32(luma, luma, luma, pixel.a);
            }
            var texture = new Texture2D(original.width, original.height, TextureFormat.RGBA32, true)
            {
                name = key + " locked", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear,
                hideFlags = HideFlags.HideAndDontSave
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, false);
            return grey[key] = texture;
        }

        // ---- the painter: signed distances in a 64 x 64 box, y down ----
        static Color Rgb(int c) => new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, 1f);
        static readonly Color Ink = Rgb(0x15100C);

        sealed class Painter
        {
            public readonly Color[] Pixels = new Color[Size * Size];
            public void Fill(Func<Vector2, float> d, int colour, float outline = 3.2f, bool bevel = true)
            {
                var basic = Rgb(colour);
                for (int y = 0; y < Size; y++)
                    for (int x = 0; x < Size; x++)
                    {
                        var at = new Vector2(x + .5f, y + .5f); float v = d(at);
                        if (v > outline + .7f) continue;
                        int i = (Size - 1 - y) * Size + x;
                        if (outline > 0f) Over(i, Ink, Mathf.Clamp01(.5f - (v - outline)));
                        float inside = Mathf.Clamp01(.5f - v); if (inside <= 0f) continue;
                        var c = Color.Lerp(Color.Lerp(basic, Color.white, .18f), Color.Lerp(basic, Color.black, .22f), y / (Size - 1f));
                        if (bevel)
                        {
                            if (d(at - new Vector2(2.6f, 2.6f)) > 0f) c = Color.Lerp(c, Color.white, .42f);
                            else if (d(at + new Vector2(2.6f, 2.6f)) > 0f) c = Color.Lerp(c, Color.black, .32f);
                        }
                        Over(i, c, inside);
                    }
            }
            void Over(int i, Color c, float a)
            {
                if (a <= 0f) return;
                var under = Pixels[i]; float outA = a + under.a * (1f - a);
                var rgb = (c * a + under * (under.a * (1f - a))) / outA; rgb.a = outA; Pixels[i] = rgb;
            }
        }

        static Func<Vector2, float> Circle(float x, float y, float r) => p => (p - new Vector2(x, y)).magnitude - r;
        static Func<Vector2, float> Ring(float x, float y, float r, float half) => p => Mathf.Abs((p - new Vector2(x, y)).magnitude - r) - half;
        static Func<Vector2, float> Line(float ax, float ay, float bx, float by, float r) => p =>
        {
            Vector2 a = new Vector2(ax, ay), ab = new Vector2(bx, by) - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
            return (p - a - ab * t).magnitude - r;
        };
        static Func<Vector2, float> Poly(params float[] xy) => p =>
        {
            int n = xy.Length / 2; float best = float.MaxValue; bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = new Vector2(xy[2 * i], xy[2 * i + 1]), b = new Vector2(xy[2 * j], xy[2 * j + 1]), ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (p - a - ab * t).sqrMagnitude);
                if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
            }
            return inside ? -Mathf.Sqrt(best) : Mathf.Sqrt(best);
        };

        const int Steel = 0xB9C4CC, Iron = 0x8894A0, WoodBrown = 0x9A6433, Bark = 0x74451F, Brass = 0xE6A93A, Yellow = 0xF6C944, Red = 0xD2483A,
            Green = 0x63B947, Blue = 0x4C8AD6, Parchment = 0xE3CB93, Bone = 0xF2E8CF, Rock = 0x9AA5A6, Orange = 0xE88436, Grey = 0xE4E4E4;

        static void Sword(Painter p, float dx, float dy, float k)
        {
            Func<float, float> X = v => dx + v * k, Y = v => dy + v * k;
            p.Fill(Poly(X(58), Y(6), X(55), Y(20), X(27), Y(48), X(16), Y(37), X(44), Y(9)), Steel);
            p.Fill(Line(X(12), Y(33), X(31), Y(52), 4.2f * k), Brass);
            p.Fill(Line(X(19), Y(45), X(10), Y(54), 3.6f * k), Bark);
            p.Fill(Circle(X(8), Y(56), 5f * k), Brass);
        }
        static void Helmet(Painter p, float dx, float dy, float k)
        {
            Func<float, float> X = v => dx + v * k, Y = v => dy + v * k;
            p.Fill(Poly(X(13), Y(24), X(16), Y(10), X(29), Y(3), X(45), Y(4), X(56), Y(13), X(60), Y(30), X(50), Y(22), X(40), Y(17), X(26), Y(18)), Red);
            p.Fill(Poly(X(9), Y(58), X(9), Y(34), X(13), Y(23), X(22), Y(16), X(32), Y(14), X(42), Y(16), X(51), Y(23), X(55), Y(34), X(55), Y(58), X(40), Y(56), X(38), Y(47), X(26), Y(47), X(24), Y(56)), Steel);
            p.Fill(Line(X(19), Y(36), X(45), Y(36), 3.8f * k), 0x241A14, 0f, false); p.Fill(Line(X(32), Y(36), X(32), Y(52), 3.2f * k), 0x241A14, 0f, false); // the visor
            p.Fill(Line(X(13), Y(28), X(51), Y(28), 2.6f * k), Brass, 1.6f);
        }
        static void Pick(Painter p, float dx, float dy, float k)
        {
            Func<float, float> X = v => dx + v * k, Y = v => dy + v * k;
            p.Fill(Line(X(14), Y(54), X(42), Y(24), 4.6f * k), WoodBrown);
            p.Fill(Poly(X(14), Y(14), X(30), Y(6), X(46), Y(12), X(55), Y(26), X(58), Y(46), X(48), Y(30), X(38), Y(22), X(26), Y(17)), Steel);
        }
        static void Hammer(Painter p, float dx, float dy, float k)
        {
            Func<float, float> X = v => dx + v * k, Y = v => dy + v * k;
            p.Fill(Line(X(12), Y(54), X(36), Y(28), 4.8f * k), WoodBrown);
            p.Fill(Poly(X(24), Y(17), X(37), Y(5), X(59), Y(27), X(46), Y(40), X(40), Y(33), X(31), Y(25)), Iron);
        }
        static void Arrow(Painter p, float ax, float ay, float bx, float by, float thick, float head, int colour)
        {
            Vector2 a = new Vector2(ax, ay), b = new Vector2(bx, by), u = (b - a).normalized, n = new Vector2(-u.y, u.x), neck = b - u * head;
            Vector2 p0 = a + n * thick, p1 = neck + n * thick, p2 = neck + n * head * .85f, p4 = neck - n * head * .85f, p5 = neck - n * thick, p6 = a - n * thick;
            p.Fill(Poly(p0.x, p0.y, p1.x, p1.y, p2.x, p2.y, b.x, b.y, p4.x, p4.y, p5.x, p5.y, p6.x, p6.y), colour);
        }
        static void Cross(Painter p, float x, float y, float r, float thick, int colour)
        {
            var one = Line(x - r, y - r, x + r, y + r, thick); var two = Line(x - r, y + r, x + r, y - r, thick);
            p.Fill(v => Mathf.Min(one(v), two(v)), colour);
        }
        static void Plus(Painter p, float x, float y, float r, float thick)
        {
            var one = Line(x - r, y, x + r, y, thick); var two = Line(x, y - r, x, y + r, thick);
            p.Fill(v => Mathf.Min(one(v), two(v)), Green);
        }

        static bool Paint(Painter p, string key)
        {
            switch (key)
            {
                case Gold:
                    p.Fill(Circle(42, 24, 17), 0xC98F22); p.Fill(Circle(25, 37, 22), Yellow); p.Fill(Ring(25, 37, 13.5f, 2.2f), 0xC98F22, 0f);
                    p.Fill(Poly(25, 28, 30, 37, 25, 46, 20, 37), 0xFFE79A, 0f); return true;
                case Wood:
                    p.Fill(Line(18, 20, 46, 20, 11.5f), Bark); p.Fill(Circle(47, 20, 9), Parchment, 2f); p.Fill(Ring(47, 20, 4.2f, 1.2f), WoodBrown, 0f, false);
                    p.Fill(Line(17, 43, 44, 43, 13.5f), WoodBrown); p.Fill(Circle(45, 43, 11), Parchment, 2f); p.Fill(Ring(45, 43, 5.5f, 1.3f), WoodBrown, 0f, false); return true;
                case Stone:
                    p.Fill(Poly(24, 22, 36, 6, 53, 10, 60, 30, 50, 44, 28, 40), 0x808B90);
                    p.Fill(Poly(4, 46, 12, 29, 28, 25, 42, 37, 44, 54, 30, 60, 10, 58), Rock);
                    p.Fill(Poly(12, 32, 27, 29, 36, 37, 20, 41), 0xC3CCCB, 0f, false); return true;
                case Pop: // grey: the bar tints it with the seat colour
                    p.Fill(Poly(7, 60, 9, 46, 18, 36, 32, 33, 46, 36, 55, 46, 57, 60), Grey); p.Fill(Circle(32, 19, 15), Grey); return true;
                case Attack: Sword(p, 0, 0, 1f); return true;
                case AttackMove: Sword(p, 14, -1, .8f); Arrow(p, 6, 30, 34, 58, 5f, 17f, Green); return true;
                case Move: Arrow(p, 10, 54, 54, 10, 8f, 28f, Green); return true;
                case Stop:
                    p.Fill(Poly(21, 5, 43, 5, 59, 21, 59, 43, 43, 59, 21, 59, 5, 43, 5, 21), Red); p.Fill(Line(19, 32, 45, 32, 5.5f), Bone, 2f); return true;
                case Army: Helmet(p, 0, 0, 1f); return true;
                case Workers: Pick(p, 0, 0, 1f); return true;
                case Recruit: Helmet(p, -4, 4, .9f); Plus(p, 48, 46, 11, 4.4f); return true;
                case Build: Hammer(p, 0, 0, 1f); return true;
                case Repair: Hammer(p, -2, -1, .85f); Plus(p, 47, 47, 11, 4.4f); return true;
                case Retreat: // a turn back
                    p.Fill(v => v.x < 36 ? 99f : Ring(36, 36, 16, 6.5f)(v), Orange); p.Fill(Line(20, 52, 37, 52, 6.5f), Orange); p.Fill(Line(27, 20, 37, 20, 6.5f), Orange);
                    p.Fill(Poly(5, 20, 27, 3, 27, 37), Orange); return true;
                case Back: Arrow(p, 56, 32, 6, 32, 9f, 26f, Bone); return true;
                case Explore:
                    p.Fill(Line(10, 52, 26, 37, 6f), Bark); p.Fill(Line(24, 39, 40, 24, 8.5f), Brass); p.Fill(Line(39, 25, 48, 17, 11f), Brass); p.Fill(Circle(49, 16, 9), 0x8FD0F0, 2.6f); return true;
                case Cancel: Cross(p, 32, 32, 19, 7f, Red); return true;
                case Select:
                    foreach (var (cx, cy, sx, sy) in new[] { (8f, 8f, 1f, 1f), (56f, 8f, -1f, 1f), (8f, 56f, 1f, -1f), (56f, 56f, -1f, -1f) })
                    { var h = Line(cx, cy, cx + sx * 14, cy, 3.6f); var w = Line(cx, cy, cx, cy + sy * 14, 3.6f); p.Fill(v => Mathf.Min(h(v), w(v)), Bone, 2.6f); }
                    p.Fill(Circle(32, 32, 9), Green); return true;
                case Map:
                    p.Fill(Poly(5, 13, 23, 7, 23, 51, 5, 57), Parchment); p.Fill(Poly(23, 7, 42, 13, 42, 57, 23, 51), 0xC8AC72); p.Fill(Poly(42, 13, 59, 7, 59, 51, 42, 57), Parchment);
                    p.Fill(Line(10, 44, 26, 28, 2f), Blue, 0f, false); p.Fill(Line(26, 28, 44, 38, 2f), Blue, 0f, false); Cross(p, 48, 24, 4.5f, 2.2f, Red); return true;
                case Menu:
                    for (int i = 0; i < 3; i++) p.Fill(Line(12, 14 + i * 18, 52, 14 + i * 18, 5.5f), Bone);
                    return true;
                case Base:
                    p.Fill(Poly(11, 30, 53, 30, 53, 58, 11, 58), Parchment); p.Fill(Poly(3, 32, 32, 5, 61, 32), Blue); p.Fill(Poly(26, 58, 26, 46, 32, 40, 38, 46, 38, 58), Bark, 2f); return true;
                case SendIdle: Pick(p, -3, -2, .84f); Arrow(p, 26, 50, 62, 50, 5f, 17f, Green); return true;
                case Rally:
                    p.Fill(Line(14, 7, 14, 57, 3.6f), WoodBrown); p.Fill(Poly(18, 8, 55, 12, 44, 22, 56, 35, 18, 33), Red); p.Fill(Circle(14, 7, 5), Brass, 2f); return true;
                case Upgrade:
                    p.Fill(Poly(8, 35, 32, 12, 56, 35, 48, 43, 32, 28, 16, 43), Yellow); p.Fill(Poly(8, 53, 32, 31, 56, 53, 48, 60, 32, 46, 16, 60), Brass); return true;
                case Research:
                    p.Fill(Poly(4, 14, 19, 9, 32, 16, 45, 9, 60, 14, 60, 54, 45, 50, 32, 57, 19, 50, 4, 54), Blue); p.Fill(Poly(9, 17, 20, 14, 30, 20, 30, 49, 20, 44, 9, 47), Bone, 1.5f);
                    p.Fill(Poly(55, 17, 44, 14, 34, 20, 34, 49, 44, 44, 55, 47), Bone, 1.5f); return true;
                case Split:
                    Arrow(p, 32, 58, 32, 6, 4.5f, 17f, Bone); Arrow(p, 29, 48, 6, 17, 4.5f, 16f, Yellow); Arrow(p, 35, 48, 58, 17, 4.5f, 16f, 0xB98552); return true;
                case Fortify:
                    p.Fill(Poly(6, 58, 6, 12, 18, 12, 18, 22, 26, 22, 26, 12, 38, 12, 38, 22, 46, 22, 46, 12, 58, 12, 58, 58), Rock);
                    p.Fill(Line(8, 34, 56, 34, 1.3f), Iron, 0f, false); p.Fill(Line(8, 46, 56, 46, 1.3f), Iron, 0f, false); p.Fill(Line(32, 35, 32, 45, 1.3f), Iron, 0f, false); return true;
                case Resume: p.Fill(Poly(14, 8, 56, 32, 14, 56), Green); return true;
                case More:
                    for (int i = 0; i < 3; i++) p.Fill(Circle(12 + i * 20, 32, 7), Bone);
                    return true;
                case Queue:
                    p.Fill(Poly(14, 10, 50, 10, 35, 32, 50, 54, 14, 54, 29, 32), Bone); p.Fill(Poly(21, 48, 32, 38, 43, 48), Yellow, 0f, false);
                    p.Fill(Line(12, 8, 52, 8, 4f), WoodBrown, 2.4f); p.Fill(Line(12, 56, 52, 56, 4f), WoodBrown, 2.4f); return true;
                case Board: Arrow(p, 32, 3, 32, 38, 6f, 17f, Green); p.Fill(Poly(4, 40, 60, 40, 49, 58, 15, 58), WoodBrown); return true;
                case Unload: Arrow(p, 32, 38, 32, 3, 6f, 17f, Yellow); p.Fill(Poly(4, 40, 60, 40, 49, 58, 15, 58), WoodBrown); return true;
                case Cry: // a war horn and its call
                    p.Fill(Poly(5, 40, 13, 34, 30, 30, 45, 12, 54, 52, 33, 45, 16, 49, 8, 48), Bone); p.Fill(Line(46, 13, 54, 51, 4f), Brass, 2.4f);
                    p.Fill(Line(56, 20, 61, 14, 2.6f), Yellow, 2.2f); p.Fill(Line(59, 32, 62, 32, 2.6f), Yellow, 2.2f); p.Fill(Line(20, 33, 22, 47, 3f), Red, 1.6f); return true;
                case Volley: // three arrows coming down
                    Arrow(p, 16, 4, 16, 46, 2.6f, 15f, Bone); Arrow(p, 34, 14, 34, 60, 2.6f, 15f, Yellow); Arrow(p, 52, 4, 52, 46, 2.6f, 15f, Bone); return true;
                case Shield:
                    p.Fill(Poly(8, 9, 32, 4, 56, 9, 54, 34, 45, 50, 32, 60, 19, 50, 10, 34), Steel); p.Fill(Poly(16, 16, 32, 12, 48, 16, 46, 34, 32, 50, 18, 34), Blue, 1.6f);
                    p.Fill(Circle(32, 28, 6.5f), Brass, 2f); return true;
                case Heal: Plus(p, 32, 32, 20, 9f); p.Fill(Circle(53, 10, 4), Yellow, 2f); p.Fill(Circle(10, 52, 3.5f), Yellow, 2f); return true;
                case Raise: // a skull
                    p.Fill(Poly(19, 40, 45, 40, 43, 58, 21, 58), Bone); p.Fill(Circle(32, 27, 22), Bone);
                    p.Fill(Circle(23, 28, 6.5f), 0x3A1F58, 0f, false); p.Fill(Circle(41, 28, 6.5f), 0x3A1F58, 0f, false); p.Fill(Poly(32, 35, 36, 43, 28, 43), 0x3A1F58, 0f, false);
                    p.Fill(Line(28, 50, 28, 57, 1.2f), 0x3A1F58, 0f, false); p.Fill(Line(36, 50, 36, 57, 1.2f), 0x3A1F58, 0f, false); return true;
                case Chill: // a frost star
                {
                    var a = Line(32, 6, 32, 58, 3.6f); var b = Line(9, 19, 55, 45, 3.6f); var c = Line(9, 45, 55, 19, 3.6f);
                    var t = Line(24, 10, 32, 18, 2.8f); var u = Line(40, 10, 32, 18, 2.8f); var v = Line(24, 54, 32, 46, 2.8f); var w = Line(40, 54, 32, 46, 2.8f);
                    p.Fill(q => Mathf.Min(Mathf.Min(Mathf.Min(a(q), b(q)), Mathf.Min(c(q), t(q))), Mathf.Min(Mathf.Min(u(q), v(q)), w(q))), 0x9ADCF5); return true;
                }
                case Haste: // two chevrons running ahead of speed lines
                    p.Fill(Poly(22, 10, 34, 10, 50, 32, 34, 54, 22, 54, 37, 32), Green); p.Fill(Poly(39, 10, 49, 10, 62, 32, 49, 54, 39, 54, 52, 32), 0x9BD86B);
                    p.Fill(Line(5, 20, 17, 20, 3f), Bone, 2.4f); p.Fill(Line(4, 32, 22, 32, 3f), Bone, 2.4f); p.Fill(Line(5, 44, 17, 44, 3f), Bone, 2.4f); return true;
                case Aim:
                    p.Fill(Circle(30, 34, 24), Bone); p.Fill(Circle(30, 34, 16.5f), Red, 0f); p.Fill(Circle(30, 34, 9.5f), Bone, 0f); p.Fill(Circle(30, 34, 3.8f), Red, 0f);
                    Arrow(p, 59, 5, 32, 32, 2.8f, 13f, Yellow); return true;
                case Caltrop: // AI-301i: two iron spikes
                    p.Fill(Poly(6, 54, 20, 44, 24, 14, 30, 44, 42, 56, 26, 52), Bone); p.Fill(Poly(32, 34, 44, 28, 50, 6, 52, 28, 62, 38, 48, 34), 0xC8CDD2); return true;
                case Flame: // AI-301i: a burning pot
                    p.Fill(Poly(32, 4, 44, 22, 50, 14, 54, 34, 46, 44, 18, 44, 10, 32, 16, 18, 22, 26), Yellow); p.Fill(Poly(32, 22, 40, 36, 36, 44, 27, 44, 24, 34), Red, 0f);
                    p.Fill(Poly(16, 44, 48, 44, 42, 60, 22, 60), 0x8A5A38); return true;
                case Charge: // AI-301g: a shield driven forward
                    p.Fill(Line(3, 20, 18, 20, 3f), Bone, 2.4f); p.Fill(Line(2, 32, 16, 32, 3f), Bone, 2.4f); p.Fill(Line(3, 44, 18, 44, 3f), Bone, 2.4f);
                    p.Fill(Poly(22, 10, 40, 7, 62, 32, 40, 57, 22, 54), Steel); p.Fill(Poly(29, 18, 39, 17, 51, 32, 39, 47, 29, 46), Red, 1.6f); return true;
                case Quarry: // AI-301g: a sight on the prey
                    p.Fill(Ring(32, 32, 20, 4.5f), Yellow); p.Fill(Circle(32, 32, 6.5f), Red);
                    p.Fill(Line(32, 4, 32, 16, 3.2f), Bone, 2.2f); p.Fill(Line(32, 48, 32, 60, 3.2f), Bone, 2.2f); p.Fill(Line(4, 32, 16, 32, 3.2f), Bone, 2.2f); p.Fill(Line(48, 32, 60, 32, 3.2f), Bone, 2.2f); return true;
                case Mark: // AI-301g: a painted shield with a raider's cross
                    p.Fill(Poly(8, 9, 32, 4, 56, 9, 54, 34, 45, 50, 32, 60, 19, 50, 10, 34), Parchment); Cross(p, 32, 29, 12, 5f, Red); return true;
                case Dart: // AI-301g: a feathered dart
                    p.Fill(Line(20, 44, 46, 18, 4f), WoodBrown); p.Fill(Poly(60, 4, 54, 24, 40, 10), Steel);
                    p.Fill(Poly(6, 44, 20, 34, 24, 40), Green); p.Fill(Poly(20, 58, 30, 44, 24, 40), Green); return true;
                default: return PaintMedal(p, key); // AI-472
            }
        }
    }
}

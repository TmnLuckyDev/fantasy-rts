using UnityEngine;

namespace AshAndIron.Game
{
    // AI-472: the medal pictures, in the AI-463 painter. "medal-0" is a place not yet earned, "medal-1..3" the race medals
    // (bronze, silver, gold, with as many studs as the difficulty), "medal-<id>" the play-style medals.
    public static partial class FirstMatchHudIcons
    {
        static bool PaintMedal(Painter p, string key)
        {
            if (!key.StartsWith("medal-", System.StringComparison.Ordinal)) return false;
            string id = key.Substring(6);
            int metal = id == "0" ? 0x5A666B : id == "1" ? 0xB8743B : id == "2" ? 0xC4D0D8 : 0xE6A93A;
            if (id != "0") { p.Fill(Poly(12, 3, 26, 3, 36, 24, 22, 24), Red); p.Fill(Poly(38, 3, 52, 3, 42, 24, 28, 24), Blue); }
            p.Fill(Circle(32, 39, 22), metal);
            p.Fill(Ring(32, 39, 16.5f, 1.3f), id == "0" ? 0x465156 : 0x8A5A22, 0f, false);
            switch (id)
            {
                case "0": return true;
                case "1": Star(p, 32, 39, 10); return true;
                case "2": Star(p, 24.5f, 39, 8); Star(p, 39.5f, 39, 8); return true;
                case "3": Star(p, 32, 32, 8); Star(p, 24.5f, 45, 8); Star(p, 39.5f, 45, 8); return true;
                case FirstMatchMedals.First: p.Fill(Line(25, 28, 25, 52, 1.8f), Bark, 1.6f); p.Fill(Poly(27, 28, 44, 32, 27, 40), Red, 1.8f); return true;
                case FirstMatchMedals.Swift: p.Fill(Poly(35, 26, 23, 42, 31, 42, 27, 54, 42, 36, 33, 36, 39, 26), Bone, 2f); return true;
                case FirstMatchMedals.Hero: Helmet(p, 16, 23, .5f); return true;
                case FirstMatchMedals.Unharmed:
                    p.Fill(Poly(23, 39, 41, 39, 41, 51, 23, 51), Parchment, 1.8f); p.Fill(Poly(20, 40, 32, 27, 44, 40), Blue, 1.8f); return true;
                case FirstMatchMedals.Razer: Cross(p, 32, 39, 9, 3f, Red); return true;
                case FirstMatchMedals.Army: Sword(p, 17, 24, .48f); return true;
                case FirstMatchMedals.Traveller: p.Fill(Poly(22, 30, 29, 27, 36, 31, 43, 28, 43, 48, 36, 51, 29, 47, 22, 50), Parchment, 1.8f); Cross(p, 36, 39, 3, 1.4f, Red); return true;
                case FirstMatchMedals.EveryMap:
                    p.Fill(Circle(32, 39, 11), Blue, 1.8f); p.Fill(Poly(25, 34, 32, 31, 35, 36, 31, 39, 33, 46, 28, 43), Green, 0f, false); p.Fill(Poly(38, 40, 42, 39, 40, 45), Green, 0f, false); return true;
                default: return false;
            }
        }

        static void Star(Painter p, float x, float y, float r)
        {
            var xy = new float[20];
            for (int i = 0; i < 10; i++)
            {
                float a = (i * 36 - 90) * Mathf.Deg2Rad, d = i % 2 == 0 ? r : r * .45f;
                xy[2 * i] = x + Mathf.Cos(a) * d; xy[2 * i + 1] = y + Mathf.Sin(a) * d;
            }
            p.Fill(Poly(xy), Bone, 1.6f, false);
        }
    }
}

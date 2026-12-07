using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    /// <summary>
    /// AI-095: art lookup by kind and race (presentation only). One table maps a kind to its art; the race column is the team
    /// today (D-093-04: colour follows race). Pikeman, Archer and the Archery Range are painted here in code, original pixel
    /// art (no third-party or Blizzard assets); every other kind keeps its Resources sprite. An unknown kind logs once and
    /// gets a labelled placeholder, never the blade. Nothing here reads or writes the simulation.
    /// </summary>
    public static class FirstMatchKindArt
    {
        public const string ArtRoot = "AshAndIron/ReferenceArt/";
        public const int Human = 0, Orc = 1;
        public enum Frames { Static, Worker, Blade }

        public sealed class Entry
        {
            public string Stem, FixedRace; public Frames Mode; public bool Painted;
            public Entry(string stem, Frames mode, string fixedRace = null, bool painted = false) { Stem = stem; Mode = mode; FixedRace = fixedRace; Painted = painted; }
        }

        static readonly Dictionary<string, Entry> Table = new Dictionary<string, Entry>
        {
            ["Footman"] = new Entry("blade", Frames.Blade), ["Grunt"] = new Entry("blade", Frames.Blade), ["Scout"] = new Entry("blade", Frames.Blade),
            ["Peasant"] = new Entry("worker", Frames.Worker, "human"), ["Peon"] = new Entry("worker", Frames.Worker, "orc"),
            ["Town Hall"] = new Entry("headquarters", Frames.Static, "human"), ["Great Hall"] = new Entry("headquarters", Frames.Static, "orc"),
            ["Barracks"] = new Entry("barracks", Frames.Static), ["War Barracks"] = new Entry("barracks", Frames.Static),
            ["Farm"] = new Entry("farm", Frames.Static),
            ["Pikeman"] = new Entry("pike", Frames.Blade, null, true), ["Archer"] = new Entry("archer", Frames.Blade, null, true),
            ["Archery Range"] = new Entry("range", Frames.Static, null, true),
        };
        static readonly HashSet<string> Warned = new HashSet<string>();

        // AI-093: replace with FirstMatchRaces.RaceOf(kind, team) once step 1 lands on this branch; the table above is the kind column.
        public static int RaceOf(MatchUnit e) => e.team == 0 ? Human : Orc;
        public static string RaceName(int race) => race == Orc ? "orc" : "human";

        public static bool TryGet(string kind, out Entry entry)
        {
            if (kind != null && Table.TryGetValue(kind, out entry)) return true;
            if (kind != null && kind.Contains("Barracks")) return Table.TryGetValue("Barracks", out entry);
            entry = null; return false;
        }

        public static bool IsPainted(string kind) => TryGet(kind, out var e) && e.Painted;

        // Same cadence the blade has always used (cooldown or walking) and the worker walk cycle.
        public static int Frame(MatchUnit e)
        {
            if (!TryGet(e.kind, out var entry)) return 0;
            return entry.Mode == Frames.Worker ? (e.movement / 4) % 2 : entry.Mode == Frames.Blade ? ((e.cooldown > 7 || e.movement > 4) ? 1 : 0) : 0;
        }

        public static Sprite Build(string kind, int race, int frame)
        {
            if (!TryGet(kind, out var entry)) return Placeholder(kind);
            if (entry.Painted) return Painted(entry.Stem, race, frame);
            var r = entry.FixedRace ?? RaceName(race);
            var sprite = Resources.Load<Sprite>(ArtRoot + r + "-" + entry.Stem + "-" + (entry.Mode == Frames.Static ? 0 : frame));
            return sprite != null ? sprite : Placeholder(kind);
        }

        static Sprite placeholder;
        static Sprite Placeholder(string kind)
        {
            if (Warned.Add(kind ?? "null")) Debug.LogWarning("AI-095 no art for kind '" + kind + "'; using the labelled placeholder.");
            if (placeholder != null) return placeholder;
            var p = new Px(36, 35);
            var a = new Color32(120, 40, 140, 255); var b = new Color32(30, 20, 40, 255); var w = new Color32(240, 230, 250, 255);
            for (var y = 4; y < 33; y++) for (var x = 4; x < 32; x++) p.Set(x, y, ((x / 4 + y / 4) & 1) == 0 ? a : b);
            p.Rect(15, 9, 20, 11, w); p.Rect(19, 12, 20, 15, w); p.Rect(16, 16, 19, 18, w); p.Rect(16, 21, 19, 23, w); // a "?" glyph
            p.Finish();
            return placeholder = p.ToSprite(new Vector2(.5f, .5f), "ai095-placeholder");
        }

        // ---- painted art ----
        struct Ramp { public Color32 L, M, D; public Ramp(byte lr, byte lg, byte lb, byte mr, byte mg, byte mb, byte dr, byte dg, byte db) { L = new Color32(lr, lg, lb, 255); M = new Color32(mr, mg, mb, 255); D = new Color32(dr, dg, db, 255); } }
        static readonly Ramp Cobalt = new Ramp(96, 140, 226, 46, 92, 186, 28, 56, 128), Vermilion = new Ramp(236, 118, 92, 204, 83, 64, 142, 48, 40);
        static readonly Ramp Steel = new Ramp(243, 249, 220, 159, 186, 195, 96, 112, 130), Wood = new Ramp(176, 124, 70, 128, 86, 50, 82, 52, 34),
            Leather = new Ramp(150, 104, 62, 108, 72, 44, 66, 42, 28), Skin = new Ramp(240, 196, 150, 214, 160, 118, 160, 108, 84), Brass = new Ramp(255, 231, 151, 227, 170, 87, 167, 118, 66);

        static Ramp TeamRamp(int race) => race == Orc ? Vermilion : Cobalt;
        // The three tones painted as team colour, for the readability fixtures.
        public static Color32[] TeamTones(int race) { var r = TeamRamp(race); return new[] { r.L, r.M, r.D }; }

        static readonly Dictionary<(string, int, int), Sprite> painted = new Dictionary<(string, int, int), Sprite>();

        public static Sprite Painted(string stem, int race, int frame)
        {
            var key = (stem, race, frame);
            if (painted.TryGetValue(key, out var cached) && cached != null) return cached;
            var team = TeamRamp(race);
            Sprite s = stem == "pike" ? Pikeman(team, frame, race) : stem == "archer" ? Archer(team, frame, race) : Range(team, race);
            painted[key] = s; return s;
        }

        // Feet stand where the blade's feet stand: the pivot sits 17.5 px above the bottom row on every unit canvas.
        static Vector2 FootPivot(int h) => new Vector2(.5f, 17.5f / h);

        // Pikeman 36x44: long polearm (the tallest unit silhouette), steel helm with a team plume, team tabard and pennant.
        static Sprite Pikeman(Ramp t, int frame, int race)
        {
            var p = new Px(36, 44);
            int swing = frame == 1 ? 1 : 0;
            // shaft and head
            p.Shade(25, 8, 27, 42, Wood); // AI-129: 3 px shaft, lit left column (Wood.L), shaded right column
            p.Rect(25, 2, 28, 4, Steel.M); p.Rect(26, 0, 27, 6, Steel.M); p.Rect(25, 2, 25, 4, Steel.L); p.Rect(26, 0, 26, 1, Steel.L); p.Rect(28, 3, 28, 4, Steel.D); p.Rect(27, 5, 27, 6, Steel.D);
            p.Rect(26, 7, 27, 7, Brass.M);
            p.Pennant(28, 9, 6, 5, t);
            // legs and boots
            p.Shade(10, 32, 13, 39 - swing, Steel); p.Shade(15, 32, 18, 39 + swing - 0, Steel);
            p.Shade(9 - swing, 40 - swing, 13, 43 - swing, Leather); p.Shade(15, 40 + swing - 1, 19 + swing, 43, Leather);
            // tabard (team colour) with hem tail and brass belt
            p.Shade(9, 17, 19, 33, t); p.Rect(14, 24, 14, 33, t.D); p.Rect(9, 26, 19, 27, Brass.M); p.Rect(13, 26, 15, 27, Brass.L);
            // shoulders, arms, hands
            p.Shade(6, 16, 10, 20, Steel); p.Shade(18, 16, 22, 20, Steel);
            p.Shade(6, 21, 8, 27, Steel); p.Rect(6, 28, 8, 29, Skin.M);
            p.Shade(19, 21, 25, 23, Steel); p.Rect(25, 21, 28, 24, Skin.M); p.Rect(25, 21, 28, 21, Skin.L);
            // head: steel helm, face slit, team plume
            // AI-129: the helm is 13 px wide (was 9; AI-129b: 13 of 17 shoulder px = .76, the Footman's head is about .85 of its body) so the head matches the Footman's head-to-body ratio
            p.Rect(11, 8, 17, 8, Steel.M); p.Shade(8, 9, 20, 15, Steel); p.Rect(11, 13, 17, 14, Skin.D); p.Rect(11, 13, 17, 13, Skin.M);
            p.Rect(13, 5, 16, 8, t.M); p.Rect(13, 5, 13, 8, t.L); p.Rect(16, 7, 16, 8, t.D); p.Rect(14, 4, 15, 4, t.L);
            p.Finish();
            return p.ToSprite(FootPivot(44), "ai095-pike-" + RaceName(race) + "-" + frame);
        }

        // Archer 36x35: lighter build, team hood and cape, a big bow on the left, a quiver with fletching on the back.
        static Sprite Archer(Ramp t, int frame, int race)
        {
            var p = new Px(36, 35);
            int swing = frame == 1 ? 1 : 0;
            // bow arc (left) and string
            for (var y = 3; y <= 31; y++) { var d = (y - 17) / 14f; var x = 3 + Mathf.RoundToInt(4.5f * d * d); p.Set(x, y, Wood.M); p.Set(x + 1, y, Wood.L); }
            p.Rect(6, 2, 7, 3, Wood.D); p.Rect(6, 31, 7, 32, Wood.D);
            p.Line(8, 4, 8, 30, Steel.L);
            if (frame == 1) { p.Line(8, 4, 12, 17, Steel.L); p.Line(12, 17, 8, 30, Steel.L); p.Line(1, 17, 12, 17, Steel.L); p.Rect(1, 16, 3, 18, Steel.M); }
            // quiver and arrows on the back
            p.Shade(23, 9, 26, 19, Leather); p.Rect(23, 5, 23, 9, Steel.L); p.Rect(25, 4, 25, 9, Steel.L); p.Rect(23, 4, 23, 5, Brass.L); p.Rect(25, 3, 25, 4, Brass.L);
            // legs and boots
            p.Shade(14, 27, 16, 31 - swing, Leather); p.Shade(18, 27, 20, 31 + swing, Leather);
            p.Rect(13, 32 - swing, 16, 33 - swing, Leather.D); p.Rect(18, 32 + swing - 1, 21, 33, Leather.D);
            // cape and vest
            p.Shade(11, 14, 23, 26, t); p.Rect(16, 15, 18, 23, Leather.M); p.Rect(16, 15, 16, 23, Leather.L); p.Rect(12, 20, 22, 20, Leather.D); p.Rect(16, 20, 18, 20, Brass.M);
            // arms: draw arm out to the bow
            p.Rect(8, 14, 12, 16, Skin.M); p.Rect(8, 14, 12, 14, Skin.L); p.Rect(7, 14, 8, 17, Leather.M);
            // hood and face
            // AI-129: the hood is 12 px wide (was 9; 12 of 13 cape px)
            p.Shade(11, 3, 22, 12, t); p.Rect(16, 2, 18, 2, t.L); p.Rect(14, 7, 20, 11, Skin.M); p.Rect(14, 7, 20, 7, Skin.L); p.Rect(14, 7, 14, 8, t.D);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai095-archer-" + RaceName(race) + "-" + frame);
        }

        // Archery Range 46x40: open-fronted timber lodge with a team-colour roof and pennant, a bow rack at the door and a
        // straw target on a stand that breaks the outline on the right. Reads as shooting, not as the Barracks keep.
        static Sprite Range(Ramp t, int race)
        {
            var p = new Px(46, 44);
            // AI-129: a dark ground shadow (plinth) under the walls and the target stand, as the Barracks has; the canvas gained 4 rows below
            for (var y = 33; y <= 43; y++) { var dy = (y - 38f) / 5.5f; var hw = 22.5f * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy)); for (var x = 0; x < 46; x++) if (Mathf.Abs(x - 22.5f) <= hw) p.Set(x, y, new Color32(24, 20, 26, 255)); }
            // wall with plank lines
            p.Shade(5, 20, 29, 38, Wood);
            for (var x = 8; x < 29; x += 4) p.Rect(x, 20, x, 38, Wood.D);
            // door and dark interior
            p.Rect(12, 26, 22, 38, new Color32(40, 28, 32, 255)); p.Rect(12, 25, 22, 25, Wood.D); p.Rect(11, 26, 11, 38, Wood.L); p.Rect(23, 26, 23, 38, Wood.D);
            // bow rack on the left wall and a sheaf of arrows on the right
            p.Rect(6, 25, 10, 25, Wood.L); p.Rect(6, 34, 10, 34, Wood.L);
            for (var y = 26; y <= 36; y++) { var d = (y - 31) / 5f; var x = 8 - Mathf.RoundToInt(1.4f * d * d); p.Set(x, y, Steel.L); p.Set(x + 1, y, Steel.D); }
            p.Rect(25, 27, 25, 36, Wood.L); p.Rect(27, 27, 27, 36, Wood.L); p.Rect(25, 26, 25, 27, Steel.L); p.Rect(27, 26, 27, 27, Steel.L); p.Rect(24, 36, 28, 37, Leather.M);
            // roof: team colour gable with shingle rows
            for (var r = 0; r < 12; r++)
            {
                var hw = 2 + Mathf.RoundToInt(1.3f * r); var y = 8 + r;
                for (var x = 17 - hw; x <= 17 + hw; x++) p.Set(x, y, (r & 1) == 1 && x != 17 - hw ? t.D : x == 17 - hw ? t.L : t.M);
            }
            p.Rect(1, 19, 33, 20, t.D); p.Rect(1, 19, 33, 19, t.M);
            // pole and pennant
            p.Rect(17, 0, 17, 8, Wood.D); p.Pennant(18, 1, 8, 5, t);
            // target on a stand
            p.Rect(35, 28, 36, 38, Wood.M); p.Rect(41, 28, 42, 38, Wood.M); p.Rect(33, 37, 44, 38, Wood.D);
            p.Disc(38.5f, 21.5f, 8f, Wood.D); p.Disc(38.5f, 21.5f, 7f, new Color32(214, 184, 106, 255)); p.Disc(38.5f, 21.5f, 5.5f, new Color32(238, 232, 214, 255));
            p.Disc(38.5f, 21.5f, 3.8f, new Color32(52, 44, 48, 255)); p.Disc(38.5f, 21.5f, 2.2f, new Color32(238, 232, 214, 255)); p.Disc(38.5f, 21.5f, 1f, Brass.M);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, 24f / 44f), "ai095-range-" + RaceName(race)); // pivot keeps the art where the 40-row canvas had it
        }

        // ---- tiny pixel painter (y measured from the top) ----
        sealed class Px
        {
            readonly Color32[] d; readonly int w, h;
            static readonly Color32 Outline = new Color32(28, 23, 34, 255);
            public Px(int w, int h) { this.w = w; this.h = h; d = new Color32[w * h]; }
            public void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < w && y < h) d[(h - 1 - y) * w + x] = c; }
            bool Solid(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && d[(h - 1 - y) * w + x].a > 0;
            public void Rect(int x0, int y0, int x1, int y1, Color32 c) { for (var y = y0; y <= y1; y++) for (var x = x0; x <= x1; x++) Set(x, y, c); }
            public void Shade(int x0, int y0, int x1, int y1, Ramp r)
            {
                Rect(x0, y0, x1, y1, r.M);
                if (x1 - x0 >= 2) { Rect(x0, y0, x0, y1, r.L); Rect(x1, y0, x1, y1, r.D); }
                if (y1 - y0 >= 2) Rect(x0, y1, x1, y1, r.D);
                Rect(x0, y0, x1 - (x1 > x0 ? 1 : 0), y0, r.L);
            }
            public void Disc(float cx, float cy, float rad, Color32 c) { for (var y = 0; y < h; y++) for (var x = 0; x < w; x++) { var dx = x - cx; var dy = y - cy; if (dx * dx + dy * dy <= rad * rad) Set(x, y, c); } }
            public void Line(int x0, int y0, int x1, int y1, Color32 c)
            {
                int dx = Math.Abs(x1 - x0), dy = -Math.Abs(y1 - y0), sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
                while (true) { Set(x0, y0, c); if (x0 == x1 && y0 == y1) break; var e2 = 2 * err; if (e2 >= dy) { err += dy; x0 += sx; } if (e2 <= dx) { err += dx; y0 += sy; } }
            }
            // A pennant hanging from a pole at x0: full width at the top row, tapering down.
            public void Pennant(int x0, int y0, int wide, int tall, Ramp t)
            {
                for (var r = 0; r < tall; r++) { var rw = Math.Max(1, wide - r * wide / tall); Rect(x0, y0 + r, x0 + rw - 1, y0 + r, r == 0 ? t.L : r == tall - 1 ? t.D : t.M); }
            }
            // 1 px dark outline around every opaque pixel, as the AI-042 finish does.
            public void Finish()
            {
                var add = new List<int>();
                for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
                    if (!Solid(x, y) && (Solid(x - 1, y) || Solid(x + 1, y) || Solid(x, y - 1) || Solid(x, y + 1))) add.Add(y * w + x);
                foreach (var i in add) d[(h - 1 - (i / w)) * w + i % w] = Outline;
            }
            public Sprite ToSprite(Vector2 pivot, string name)
            {
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                tex.SetPixels32(d); tex.Apply(false, false);
                var s = Sprite.Create(tex, new Rect(0, 0, w, h), pivot, 32f); s.name = name; return s;
            }
        }
    }
}

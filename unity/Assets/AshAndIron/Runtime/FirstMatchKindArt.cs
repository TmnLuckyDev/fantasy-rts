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
    public static partial class FirstMatchKindArt // AI-161p: partial; each race art card adds FirstMatchKindArt.<Race>.cs (RegisterDwarf / PaintDwarf, ...)
    {
        public const string ArtRoot = "AshAndIron/ReferenceArt/";
        public const int Human = 0, Orc = 1, Dwarf = 2, Elf = 3, Undead = 4; // AI-161p: FirstMatchRaces.RaceIndex order
        public enum Frames { Static, Worker, Blade }

        public sealed class Entry
        {
            public string Stem, FixedRace; public Frames Mode; public bool Painted;
            public Entry(string stem, Frames mode, string fixedRace = null, bool painted = false) { Stem = stem; Mode = mode; FixedRace = fixedRace; Painted = painted; }
        }

        static readonly Dictionary<string, Entry> Table = new Dictionary<string, Entry>
        {
            ["Footman"] = new Entry("blade", Frames.Blade), ["Grunt"] = new Entry("blade", Frames.Blade, "orc"), ["Scout"] = new Entry("scout", Frames.Worker, null, true),
            ["Peasant"] = new Entry("worker", Frames.Worker, "human"), ["Peon"] = new Entry("worker", Frames.Worker, "orc"),
            ["Town Hall"] = new Entry("headquarters", Frames.Static, "human"), ["Great Hall"] = new Entry("headquarters", Frames.Static, "orc"),
            ["Barracks"] = new Entry("barracks", Frames.Static), ["War Barracks"] = new Entry("barracks", Frames.Static, "orc"),
            ["Farm"] = new Entry("farm", Frames.Static),
            ["Pikeman"] = new Entry("pike", Frames.Blade, null, true), ["Archer"] = new Entry("archer", Frames.Blade, null, true),
            ["Archery Range"] = new Entry("range", Frames.Static, null, true),
            // AI-095b: the Orc rows and the AI-130 buildings. An Orc-only kind carries its race, so it never takes the Human tint.
            ["Cleaver"] = new Entry("cleaver", Frames.Blade, "orc", true), ["Spearman"] = new Entry("spearman", Frames.Blade, "orc", true),
            ["Hunting Grounds"] = new Entry("hunting", Frames.Static, "orc", true), ["Boar Farm"] = new Entry("boarfarm", Frames.Static, "orc", true),
            ["Blacksmith"] = new Entry("forge", Frames.Static, "human", true), ["War Forge"] = new Entry("forge", Frames.Static, "orc", true),
            ["Guard Tower"] = new Entry("tower", Frames.Static, "human", true), ["Watch Tower"] = new Entry("tower", Frames.Static, "orc", true),
            [Rules.FirstMatchRaces.Wall] = new Entry("wall", Frames.Static, null, true),
            // AI-185: the Elite buildings (one per race) and the shared Siege Engine (team colour follows the owner's race).
            [Rules.FirstMatchRaces.Stables] = new Entry("stables", Frames.Static, "human", true), [Rules.FirstMatchRaces.OgreDen] = new Entry("ogreden", Frames.Static, "orc", true),
            [Rules.FirstMatchRaces.SiegeEngine] = new Entry("siege", Frames.Blade, null, true),
            [Rules.FirstMatchRaces.Knight] = new Entry("knight", Frames.Blade, "human", true), [Rules.FirstMatchRaces.Ogre] = new Entry("ogre", Frames.Blade, "orc", true),
            // AI-183: the Marksman, one painted unit per race (the Orc one carries its race like the Spearman).
            [Rules.FirstMatchRaces.Crossbowman] = new Entry("crossbow", Frames.Blade, "human", true), [Rules.FirstMatchRaces.AxeThrower] = new Entry("axethrower", Frames.Blade, "orc", true),
            // AI-163b: the Harbor (Human) and War Port (Orc) docks, the shared Transport Ship and Warship (team colour follows the owner's race; the Warship's frame 1 is the strike).
            [Rules.FirstMatchRaces.Harbor] = new Entry("harbor", Frames.Static, "human", true), [Rules.FirstMatchRaces.WarPort] = new Entry("warport", Frames.Static, "orc", true),
            [Rules.FirstMatchRaces.TransportShip] = new Entry("transport", Frames.Static, null, true), [Rules.FirstMatchRaces.WarshipKind] = new Entry("warship", Frames.Blade, null, true),
            [Rules.FirstMatchRaces.SettlementKind] = new Entry("settlement", Frames.Static, null, true), // AI-169a: the shared expansion base (team colour follows the owner's race)
            // AI-186b: the four heroes, painted larger than any unit with a team cape and a gold glow outline.
            [Rules.FirstMatchRaces.AldrenTheWarden] = new Entry("aldren", Frames.Blade, "human", true), [Rules.FirstMatchRaces.NeraThePathfinder] = new Entry("nera", Frames.Blade, "human", true),
            [Rules.FirstMatchRaces.GorakIronhand] = new Entry("gorak", Frames.Blade, "orc", true), [Rules.FirstMatchRaces.VeshaEmberbow] = new Entry("vesha", Frames.Blade, "orc", true),
        };
        static readonly HashSet<string> Warned = new HashSet<string>();

        // AI-161p: the race art cards' hooks. Register adds the race's Table entries (stems unique to the race); Paint draws a stem the shared
        // switch does not know and leaves `sprite` null for any other stem. Without a race file the hooks compile away.
        static FirstMatchKindArt() { RegisterDwarf(Table); RegisterElf(Table); RegisterUndead(Table); }
        static partial void RegisterDwarf(Dictionary<string, Entry> table);
        static partial void RegisterElf(Dictionary<string, Entry> table);
        static partial void RegisterUndead(Dictionary<string, Entry> table);
        static partial void PaintDwarf(string stem, Ramp team, int race, int frame, ref Sprite sprite);
        static partial void PaintElf(string stem, Ramp team, int race, int frame, ref Sprite sprite);
        static partial void PaintUndead(string stem, Ramp team, int race, int frame, ref Sprite sprite);

        // AI-095b (F-093-05): the race of an entity's seat, read from the seats block; without a state the seat default (team 0 Human).
        public static int RaceOf(MatchUnit e, MatchState s = null) => Rules.FirstMatchRaces.RaceIndex(Rules.FirstMatchRaces.RaceOf(s, e.team)); // AI-161p: 0-4
        public static string RaceName(int race) => race > 0 && race < Rules.FirstMatchRaces.AllRaceIds.Length ? Rules.FirstMatchRaces.AllRaceIds[race] : "human";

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
            return entry.Mode == Frames.Worker ? (Math.Max(0, e.movement) / 4) % 2 /* AI-361: movement is negative while a diagonal debt is paid */ : entry.Mode == Frames.Blade ? ((e.cooldown > 7 || e.movement > 4) ? 1 : 0) : 0;
        }

        internal static int OwnerForArt(string kind, int owner)
        {
            return kind is Rules.FirstMatchRaces.AxeThrower or Rules.FirstMatchRaces.Ogre
                or Rules.FirstMatchRaces.SiegeEngine or Rules.FirstMatchRaces.WarshipKind ? owner : -1;
        }

        public static Sprite Build(string kind, int race, int frame, int owner = -1, int colour = -1)
        {
            if (!TryGet(kind, out var entry)) return Placeholder(kind);
            if (entry.FixedRace != null && entry.Painted) race = Rules.FirstMatchRaces.RaceIndex(entry.FixedRace); // AI-161p: any of the five
            if (entry.Painted) return Painted(entry.Stem, race, frame, OwnerForArt(kind, owner), colour);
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
            Orcish = new Ramp(150, 192, 96, 104, 150, 66, 64, 100, 48), Bone = new Ramp(244, 236, 210, 214, 200, 168, 150, 138, 112), Stone = new Ramp(180, 184, 192, 134, 138, 150, 88, 92, 108),
            Iron = new Ramp(120, 120, 136, 70, 70, 86, 38, 38, 50), Dirt = new Ramp(150, 118, 78, 112, 86, 56, 76, 58, 40), Leather = new Ramp(150, 104, 62, 108, 72, 44, 66, 42, 28), Skin = new Ramp(240, 196, 150, 214, 160, 118, 160, 108, 84), Brass = new Ramp(255, 231, 151, 227, 170, 87, 167, 118, 66);

        // AI-161p: Dwarf bronze, Elf green with silver light, Undead violet; Human cobalt and Orc vermilion unchanged.
        static readonly Ramp Bronze = new Ramp(232, 178, 104, 184, 128, 60, 116, 76, 36), Sylvan = new Ramp(176, 236, 212, 60, 164, 116, 28, 100, 76), Violet = new Ramp(190, 146, 232, 132, 86, 182, 78, 46, 116);
        // AI-319: ramps by seat colour (FirstMatchSeatColour order: Cobalt, Vermilion, Violet, Marigold/Bronze, Emerald/Sylvan, Teal), not by race.
        static readonly Ramp Teal = new Ramp(150, 214, 244, 30, 150, 200, 20, 86, 128);
        static readonly Ramp ClearOwnRamp = new Ramp(221, 244, 255, 111, 203, 255, 42, 120, 176), ClearEnemyRamp = new Ramp(238, 122, 42, 178, 58, 0, 94, 30, 0); // AI-473
        static Ramp ColourRamp(int colour) => colour == 6 ? ClearOwnRamp : colour == 7 ? ClearEnemyRamp : colour == 1 ? Vermilion : colour == 2 ? Violet : colour == 3 ? Bronze : colour == 4 ? Sylvan : colour == 5 ? Teal : Cobalt;
        static Ramp TeamRamp(int race) => ColourRamp(FirstMatchSeatColour.DefaultFor(RaceName(race)));
        // The three tones painted as team colour, for the readability fixtures (the race default colour).
        public static Color32[] TeamTones(int race) { var r = TeamRamp(race); return new[] { r.L, r.M, r.D }; }

        // Light cobalt linen and dark red leather separate by value in a mirror match.
        static readonly Ramp BlueLinen = new Ramp(223, 242, 255, 139, 192, 230, 56, 102, 160);
        static readonly Ramp RedLeather = new Ramp(227, 128, 99, 122, 49, 52, 72, 33, 45);
        static readonly Dictionary<(string, int, int, int, int), Sprite> painted = new Dictionary<(string, int, int, int, int), Sprite>();

        // colour -1 = the race default seat colour; `owner` is the seat colour for the four kinds that paint a cloth (Cobalt linen, Vermilion leather, else the ramp).
        public static Sprite Painted(string stem, int race, int frame, int owner = -1, int colour = -1)
        {
            var key = (stem, race, frame, owner, colour);
            if (painted.TryGetValue(key, out var cached) && cached != null) return cached;
            var team = colour < 0 ? TeamRamp(race) : ColourRamp(colour);
            var cloth = owner == 0 ? BlueLinen : owner == 1 ? RedLeather : team;
            Sprite s = null;
            PaintDwarf(stem, team, race, frame, ref s); if (s == null) PaintElf(stem, team, race, frame, ref s); if (s == null) PaintUndead(stem, team, race, frame, ref s); // AI-161p
            if (s == null) switch (stem)
            {
                case "pike": s = Pikeman(team, frame, race); break;
                case "archer": s = Archer(team, frame, race); break;
                case "cleaver": s = Cleaver(team, frame); break;
                case "spearman": s = Spearman(team, frame); break;
                case "hunting": s = HuntingGrounds(team); break;
                case "boarfarm": s = BoarFarm(team); break;
                case "forge": s = Forge(team, race); break;
                case "tower": s = Tower(team, race); break;
                case "wall": s = Wall(team, race); break;
                case "stables": s = Stables(team); break;
                case "harbor": s = Harbor(team); break;
                case "warport": s = WarPort(team); break;
                case "transport": s = Transport(team, race); break;
                case "warship": s = Warship(cloth, race, frame); break;
                case "settlement": s = Settlement(team); break;
                case "ogreden": s = OgreDen(team); break;
                case "siege": s = Siege(cloth, race, frame); break;
                case "knight": s = Knight(team, frame); break;
                case "ogre": s = Ogre(cloth, frame); break;
                case "crossbow": s = Crossbowman(team, frame); break;
                case "axethrower": s = AxeThrower(cloth, frame); break;
                case "aldren": s = Aldren(team, frame); break;
                case "nera": s = Nera(team, frame); break;
                case "gorak": s = Gorak(team, frame); break;
                case "vesha": s = Vesha(team, frame); break;
                case "scout": s = Scout(team, race, frame); break;
                default: s = Range(team, race); break;
            }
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

        // AI-183 Crossbowman 36x35: kettle helm with a team plume, team tabard, a horizontal crossbow (wood stock, steel prod and string)
        // held out to the left with a bolt loaded; frame 1 is the shot (string slack, bolt gone). Feet on the shared pivot.
        static Sprite Crossbowman(Ramp t, int frame)
        {
            var p = new Px(36, 35);
            int swing = frame == 1 ? 1 : 0;
            // legs and boots
            p.Shade(14, 27, 16, 31 - swing, Leather); p.Shade(18, 27, 20, 31 + swing, Leather);
            p.Rect(13, 32 - swing, 16, 33 - swing, Leather.D); p.Rect(18, 32 + swing - 1, 21, 33, Leather.D);
            // tabard over a steel mail shirt
            // Bright plate and a short bolt case break up the Archer's continuous hood and leather.
            p.Shade(11, 14, 23, 26, Steel); p.Rect(12, 15, 22, 15, Steel.M); p.Shade(15, 14, 19, 26, t); p.Rect(12, 21, 22, 21, Leather.D); p.Rect(16, 21, 18, 21, Brass.M);
            p.Shade(24, 13, 27, 25, Leather); p.Rect(24, 11, 24, 13, Bone.L); p.Rect(26, 10, 26, 13, Bone.L); p.Rect(24, 10, 24, 10, Steel.L); p.Rect(26, 9, 26, 9, Steel.L);
            // crossbow: a long thick stock held level at the chest, a short stiff prod across its front, string, bolt on the rail
            p.Shade(0, 15, 15, 18, Wood); p.Rect(0, 14, 15, 14, Wood.D); p.Rect(7, 15, 9, 15, Brass.M); p.Rect(1, 16, 6, 16, Wood.L);
            p.Line(7, 9, 2, 13, Iron.D);
            p.Line(2, 13, 2, 20, Iron.D);
            p.Line(2, 20, 7, 24, Iron.D);
            p.Rect(3, 13, 4, 20, Steel.L);
            p.Rect(4, 10, 7, 12, Steel.M);
            p.Rect(4, 21, 7, 23, Steel.M);
            if (frame == 0) { p.Line(5, 10, 12, 16, Bone.M); p.Line(12, 16, 5, 23, Bone.M); p.Rect(0, 13, 9, 13, Steel.L); p.Rect(0, 13, 0, 13, Iron.L); p.Rect(7, 12, 9, 12, Bone.L); }
            else p.Line(5, 10, 5, 23, Bone.M);
            // arms to the stock
            p.Rect(10, 15, 14, 17, Skin.M); p.Rect(10, 15, 14, 15, Skin.L); p.Rect(15, 14, 17, 18, Leather.M);
            // head: round kettle helm with a brim, face, team plume
            p.Rect(14, 8, 20, 11, Skin.M); p.Rect(14, 8, 20, 8, Skin.L); p.Rect(15, 9, 16, 9, Iron.D);
            p.Shade(13, 3, 21, 7, Steel); p.Rect(11, 7, 23, 7, Steel.D); p.Rect(16, 0, 18, 2, t.M); p.Rect(16, 0, 18, 0, t.L); p.Rect(19, 1, 19, 3, t.D);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai183-crossbow-" + frame);
        }

        // AI-183 Axe Thrower 36x35: green-skinned Orc with tusks, a team-colour sash over a leather harness and a hand axe raised to throw
        // (frame 1: the arm is forward and the axe has left, a second axe still on the belt).
        static Sprite AxeThrower(Ramp t, int frame)
        {
            var p = new Px(36, 35);
            int swing = frame == 1 ? 1 : 0;
            p.Shade(14, 27, 16, 31 - swing, Leather); p.Shade(18, 27, 20, 31 + swing, Leather);
            p.Rect(13, 32 - swing, 16, 33 - swing, Leather.D); p.Rect(18, 32 + swing - 1, 21, 33, Leather.D);
            // harness with a team sash, bare green arms
            p.Shade(11, 14, 23, 26, Leather); p.Line(12, 14, 22, 26, t.M); p.Line(13, 14, 23, 26, t.L); p.Line(12, 15, 22, 27, t.D); p.Rect(12, 21, 22, 21, Leather.D);
            // AI-199: a team-colour shoulder cloth (13 x 5 px) and a hanging loin cloth (7 x 7 px), light against the dark leather so they read in grayscale
            p.Shade(11, 14, 23, 21, t);
            p.Rect(12, 14, 22, 14, t.L);
            p.Rect(13, 21, 21, 21, t.D);
            p.Shade(13, 24, 21, 31, t);
            p.Rect(14, 24, 20, 24, t.L);
            p.Rect(17, 29, 17, 31, t.D);
            p.Rect(24, 22, 26, 24, Iron.M); p.Rect(24, 21, 27, 21, Iron.L); p.Rect(24, 24, 25, 26, Wood.M); // belt axe
            if (frame == 0)
            {
                p.Rect(8, 13, 11, 16, Orcish.M); p.Rect(7, 8, 9, 14, Orcish.M); p.Rect(7, 8, 7, 14, Orcish.L);
                p.Line(6, 3, 6, 12, Wood.M); p.Line(5, 3, 5, 12, Wood.L); p.Shade(1, 1, 5, 6, Iron); p.Rect(1, 2, 2, 5, Steel.L); // raised axe
            }
            else { p.Rect(3, 14, 11, 16, Orcish.M); p.Rect(3, 14, 11, 14, Orcish.L); p.Rect(1, 13, 3, 17, Orcish.D); }
            // head: heavy brow, tusks, top-knot in team colour
            p.Rect(14, 6, 21, 12, Orcish.M); p.Rect(14, 6, 21, 6, Orcish.L); p.Rect(14, 7, 21, 7, Orcish.D); p.Rect(16, 8, 16, 8, Bone.L); p.Rect(19, 8, 19, 8, Bone.L);
            p.Rect(15, 12, 15, 13, Bone.L); p.Rect(20, 12, 20, 13, Bone.L); p.Rect(16, 3, 19, 5, Iron.D); p.Rect(16, 1, 18, 3, t.M); p.Rect(16, 1, 18, 1, t.L);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai183-axethrower-" + frame);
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


        // AI-185 Stables 46x42 (Human Elite): a stone-footed timber barn with a long team-colour roof, a wide open stall with hay,
        // a horseshoe over the door and a hitching rail. Wider and lower than the Barracks keep.
        static Sprite Stables(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41);
            var dark = new Color32(40, 28, 32, 255); var hay = new Color32(222, 190, 96, 255); var hayD = new Color32(170, 136, 64, 255);
            p.Shade(3, 20, 42, 38, Wood); for (var x = 7; x < 42; x += 5) p.Rect(x, 21, x, 38, Wood.D);
            p.Shade(2, 33, 43, 38, Stone); for (var x = 6; x < 43; x += 6) p.Rect(x, 33, x, 38, Stone.D);
            p.Rect(13, 25, 31, 38, dark); p.Rect(12, 24, 32, 24, Wood.D); p.Rect(12, 25, 12, 38, Wood.L); p.Rect(32, 25, 32, 38, Wood.D);
            p.Rect(14, 34, 30, 38, hay); for (var x = 15; x < 30; x += 3) p.Rect(x, 35, x, 38, hayD); p.Rect(14, 34, 30, 34, hayD);
            p.Rect(21, 27, 23, 29, Brass.L); p.Rect(20, 28, 20, 31, Brass.M); p.Rect(24, 28, 24, 31, Brass.M); p.Rect(20, 31, 20, 31, Brass.L); p.Rect(24, 31, 24, 31, Brass.L); // horseshoe
            for (var r = 0; r < 11; r++) { var y = 9 + r; var hw = 6 + Mathf.RoundToInt(1.8f * r); for (var x = 23 - hw; x <= 22 + hw; x++) p.Set(x, y, x == 23 - hw ? t.L : (r & 1) == 1 ? t.D : t.M); }
            p.Rect(1, 19, 44, 20, t.D); p.Rect(1, 19, 44, 19, t.M);
            p.Rect(23, 0, 23, 9, Wood.D);
            p.Pennant(24, 1, 8, 5, t);
            // Vented hay lanterns give the broad stable roof two visible breaks.
            for (int x = 10; x <= 34; x += 24)
            {
                p.Shade(x - 2, 13, x + 2, 17, Wood);
                p.Rect(x - 1, 14, x + 1, 16, Iron.D);
                p.Rect(x - 3, 12, x + 3, 13, t.L);
            }
            // AI-201: a large bone-white horse head (14 x 11 px, facing left, dark mane) on the gable, and a paddock fence (three posts, two rails) on each side
            p.Rect(24, 9, 25, 11, Bone.M); p.Rect(24, 9, 24, 9, Bone.L); p.Rect(21, 11, 25, 15, Bone.M); p.Rect(21, 11, 25, 11, Bone.L); p.Rect(24, 12, 28, 19, Bone.M); p.Rect(17, 14, 21, 17, Bone.M); p.Rect(17, 14, 21, 14, Bone.L); p.Rect(17, 17, 21, 17, Bone.D); p.Rect(28, 12, 28, 19, Bone.D);
            p.Rect(26, 11, 27, 19, Wood.D); p.Rect(26, 11, 26, 14, Wood.M); p.Set(22, 12, HeroDark); p.Set(17, 15, HeroDark); p.Set(18, 15, HeroDark);
            for (var s = 0; s < 2; s++) { var fx = s == 0 ? 0 : 36; for (var k = 0; k < 3; k++) p.Rect(fx + 1 + k * 4, 31, fx + 2 + k * 4, 40, Wood.M); p.Rect(fx + 1, 33, fx + 10, 34, Wood.L); p.Rect(fx + 1, 37, fx + 10, 38, Wood.L); }
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai185-stables-human");
        }

        // AI-163b Harbor 46x42 (Human): a timber dock on pilings with a plank deck, a warehouse under a team-colour roof, a tall crane with a jib,
        // a rope, hook and hanging crate, a barrel and a team pennant on the mast.
        static Sprite Harbor(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41); var dark = new Color32(40, 28, 32, 255);
            for (var x = 3; x < 44; x += 9) { p.Rect(x, 33, x + 1, 41, Wood.D); p.Rect(x, 33, x, 41, Wood.M); }
            p.Shade(1, 30, 44, 36, Wood); for (var x = 5; x < 44; x += 4) p.Rect(x, 30, x, 36, Wood.D); p.Rect(1, 30, 44, 30, Wood.L);
            p.Shade(4, 19, 22, 30, Wood); for (var x = 8; x < 22; x += 5) p.Rect(x, 19, x, 30, Wood.D); p.Rect(10, 23, 16, 30, dark); p.Rect(9, 22, 17, 22, Wood.L);
            for (var r = 0; r < 8; r++) { var y = 11 + r; var hw = 3 + Mathf.RoundToInt(1.2f * r); for (var x = 13 - hw; x <= 12 + hw; x++) p.Set(x, y, x == 13 - hw ? t.L : (r & 1) == 1 ? t.D : t.M); }
            p.Rect(2, 18, 24, 19, t.D); p.Rect(2, 18, 24, 18, t.M);
            p.Shade(34, 6, 36, 30, Wood); p.Rect(24, 5, 44, 6, Wood.M); p.Rect(24, 5, 44, 5, Wood.L); p.Line(35, 14, 28, 6, Wood.D); p.Line(36, 14, 43, 6, Wood.D); // mast, jib and braces
            p.Rect(27, 7, 27, 19, Steel.D); p.Rect(26, 20, 28, 21, Iron.M); p.Shade(24, 22, 30, 28, Leather); p.Rect(24, 24, 30, 24, Brass.M); p.Rect(27, 22, 27, 28, Brass.D); // rope, hook, crate
            p.Rect(35, 0, 35, 5, Wood.D); p.Pennant(36, 0, 7, 4, t);
            p.Disc(41.5f, 27.5f, 2.8f, Wood.M); p.Rect(39, 26, 44, 26, Iron.D); p.Rect(39, 29, 44, 29, Iron.D);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai163b-harbor-human");
        }

        // AI-163b War Port 46x42 (Orc): a black-iron-plated dock with a hide-roofed lean-to in team red, a row of tall bone-tipped stakes along the deck
        // and iron spikes on the pilings, a skull totem with a team banner.
        static Sprite WarPort(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41); var dark = new Color32(30, 18, 22, 255);
            for (var x = 3; x < 44; x += 9) { p.Rect(x, 33, x + 1, 41, Iron.D); p.Rect(x, 33, x, 41, Iron.M); p.Set(x, 32, Steel.M); p.Set(x + 1, 31, Steel.L); } // spiked pilings
            p.Shade(1, 30, 44, 36, Leather); for (var x = 5; x < 44; x += 4) p.Rect(x, 30, x, 36, Leather.D); p.Rect(1, 33, 44, 34, Iron.M); p.Rect(1, 33, 44, 33, Iron.L);
            p.Shade(3, 20, 20, 30, Iron); p.Rect(8, 23, 15, 30, dark); p.Rect(7, 22, 16, 22, Iron.L);
            for (var r = 0; r < 9; r++) { var y = 10 + r; var hw = 3 + Mathf.RoundToInt(1.2f * r); for (var x = 12 - hw; x <= 11 + hw; x++) p.Set(x, y, x == 12 - hw || r == 0 ? t.L : (r & 1) == 1 ? t.D : t.M); }
            p.Rect(1, 19, 23, 20, t.D); p.Rect(1, 19, 23, 19, t.M);
            for (var i = 0; i < 6; i++) { var x = 26 + i * 3; var top = 18 + (i & 1) * 3; p.Rect(x, top + 2, x + 1, 30, Wood.M); p.Rect(x, top + 2, x, 30, Wood.L); p.Rect(x, top, x + 1, top + 1, Bone.M); p.Set(x, top - 1, Bone.L); p.Set(x, top, Bone.L); } // bone-tipped stakes
            p.Rect(22, 2, 22, 20, Bone.D); p.Disc(22, 3, 2.6f, Bone.M); p.Rect(20, 4, 24, 4, Bone.D); p.Set(21, 3, dark); p.Set(23, 3, dark); p.Pennant(23, 6, 8, 5, t);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai163b-warport-orc");
        }

        // AI-163b Transport Ship 44x30 (shared): a deep timber hull with a team-colour stripe, a square sail in the team colour on a single mast,
        // deck crates and a curved prow over a white wake.
        static Sprite Transport(Ramp t, int race)
        {
            var p = new Px(44, 30); var foam = new Color32(196, 224, 232, 255);
            p.Rect(5, 28, 38, 29, foam); p.Rect(9, 29, 34, 29, new Color32(150, 190, 206, 255));
            for (var y = 19; y <= 27; y++) { var inset = (y - 19) * 3 / 4; for (var x = 2 + inset; x <= 41 - inset; x++) p.Set(x, y, x == 2 + inset ? Wood.L : x == 41 - inset ? Wood.D : y == 27 ? Wood.D : Wood.M); }
            p.Rect(2, 18, 41, 18, Wood.L); p.Rect(3, 22, 40, 22, Wood.D); p.Rect(5, 23, 38, 24, t.M); p.Rect(5, 23, 38, 23, t.L); p.Rect(5, 24, 38, 24, t.D);
            p.Rect(41, 14, 43, 17, Wood.D); p.Rect(42, 12, 43, 14, Wood.M); p.Set(43, 11, Wood.L); p.Rect(1, 15, 3, 18, Wood.D); // prow and stern post
            p.Shade(5, 14, 9, 18, Leather); p.Rect(5, 16, 9, 16, Brass.M); p.Shade(11, 15, 14, 18, Leather);
            p.Rect(21, 3, 22, 17, Wood.D); p.Rect(21, 3, 21, 17, Wood.M); p.Shade(12, 4, 31, 12, t); p.Rect(21, 5, 22, 12, t.D); p.Rect(11, 13, 32, 13, Wood.D);
            p.Rect(21, 0, 21, 3, Wood.D); p.Pennant(22, 0, 6, 3, Bone);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai163b-transport-" + RaceName(race));
        }

        // AI-163b Warship 46x32 (shared): a long dark hull with an iron band, a row of team-colour shields along the rail, a furled sail on one mast with
        // a team pennant, a steel ram and a bow ballista. Frame 1 is the strike: the ballista recoils and a bolt leaves in a flash.
        static Sprite Warship(Ramp t, int race, int frame)
        {
            var p = new Px(46, 32); var foam = new Color32(196, 224, 232, 255); var dark = new Color32(30, 22, 30, 255);
            p.Rect(4, 30, 40, 31, foam); p.Rect(9, 31, 36, 31, new Color32(150, 190, 206, 255));
            for (var y = 18; y <= 29; y++) { var inset = (y - 18) * 3 / 5; for (var x = 1 + inset; x <= 41 - inset; x++) p.Set(x, y, x == 1 + inset ? Wood.M : x == 41 - inset ? Wood.D : y == 29 ? Wood.D : Wood.D); }
            p.Rect(2, 17, 41, 17, Wood.M); p.Rect(2, 17, 41, 17, Wood.M); p.Rect(3, 24, 39, 25, Iron.M); p.Rect(3, 24, 39, 24, Iron.L); p.Rect(3, 25, 39, 25, Iron.D);
            for (var x = 6; x < 40; x += 6) p.Set(x, 25, Brass.M);
            for (var x = 5; x < 39; x += 6) { p.Disc(x + 1.5f, 20.5f, 2.6f, t.M); p.Rect(x + 1, 19, x + 1, 19, t.L); p.Rect(x + 1, 22, x + 2, 22, t.D); } // shields
            p.Rect(41, 22, 45, 24, Steel.M); p.Rect(41, 22, 45, 22, Steel.L); p.Rect(41, 24, 45, 24, Steel.D); p.Set(45, 23, Steel.L); // ram
            p.Rect(0, 14, 2, 17, Wood.D); p.Rect(0, 12, 1, 14, Wood.M);
            p.Rect(18, 3, 19, 16, Wood.D); p.Rect(18, 3, 18, 16, Wood.M); p.Shade(10, 4, 28, 13, Bone);
            p.Shade(11, 5, 27, 12, t);
            p.Rect(11, 5, 27, 5, t.L);
            p.Rect(11, 12, 27, 12, t.D);
            p.Rect(18, 0, 18, 3, Wood.D); p.Pennant(19, 0, 8, 4, t);
            if (frame == 0) { p.Shade(30, 13, 38, 16, Wood); p.Line(30, 14, 38, 11, Steel.M); p.Line(31, 14, 39, 11, Steel.L); }
            else { p.Shade(28, 13, 36, 16, Wood); p.Line(28, 14, 36, 11, Steel.M); p.Disc(39, 11, 2.3f, Brass.L); p.Line(38, 10, 45, 7, Steel.L); p.Set(44, 8, Brass.M); }
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai163b-warship-" + RaceName(race) + "-" + frame);
        }

        // AI-169a Settlement 46x42 (shared): a small walled outpost. A stone yard wall with a plank gate, a timber hall with a steep
        // team-colour roof and a smoke vent, a side storehouse with a brass-banded crate and sacks, and a team pennant on a tall mast.
        static Sprite Settlement(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41);
            var dark = new Color32(40, 28, 32, 255); var sack = new Color32(214, 188, 130, 255);
            p.Shade(1, 31, 44, 38, Stone); for (var x = 5; x < 44; x += 6) p.Rect(x, 31, x, 38, Stone.D); for (var x = 1; x < 44; x += 4) p.Set(x, 30, Stone.L); // yard wall and crenels
            p.Shade(11, 19, 34, 31, Wood); for (var x = 14; x < 34; x += 5) p.Rect(x, 19, x, 31, Wood.D); // hall walls
            p.Rect(19, 24, 26, 31, dark); p.Rect(18, 23, 27, 23, Wood.L); p.Rect(22, 24, 22, 31, Wood.D); p.Rect(31, 22, 33, 25, dark); // gate door, window
            for (var r = 0; r < 12; r++) { var y = 7 + r; var hw = 5 + Mathf.RoundToInt(1.5f * r); for (var x = 23 - hw; x <= 22 + hw; x++) p.Set(x, y, x == 23 - hw ? t.L : (r & 1) == 1 ? t.D : t.M); }
            p.Rect(9, 18, 36, 19, t.D); p.Rect(9, 18, 36, 18, t.M); p.Rect(29, 4, 31, 9, Stone.M); p.Rect(29, 4, 31, 4, Stone.L); // roof eave, chimney
            p.Shade(2, 24, 9, 31, Wood); p.Rect(1, 22, 10, 23, t.D); p.Rect(1, 22, 10, 22, t.M); // storehouse
            // AI-201: a tall stone watch tower (8 px wide, 26 rows) with a battlement, an arrow slit, a team band and its own pennant, so the base is findable from afar
            p.Shade(36, 12, 43, 38, Stone); for (var y = 16; y < 38; y += 4) p.Rect(36, y, 43, y, Stone.D);
            p.Rect(35, 8, 44, 12, Stone.M); p.Rect(35, 8, 36, 8, Stone.L); p.Rect(39, 8, 40, 8, Stone.L); p.Rect(43, 8, 44, 8, Stone.L); p.Rect(37, 8, 38, 9, dark); p.Rect(41, 8, 42, 9, dark); p.Rect(35, 12, 44, 12, Stone.D);
            p.Rect(39, 16, 40, 21, dark); p.Rect(36, 24, 43, 27, t.M); p.Rect(36, 24, 43, 24, t.L); p.Rect(36, 27, 43, 27, t.D);
            p.Rect(40, 0, 40, 7, Wood.D); p.Pennant(41, 0, 6, 4, t);
            p.Disc(5.5f, 33.5f, 2.6f, sack); p.Rect(4, 31, 7, 31, Wood.D);
            p.Rect(4, 0, 4, 22, Wood.D); p.Pennant(5, 1, 9, 6, t);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai169-settlement");
        }

        // AI-185 Ogre Den 46x42 (Orc Elite): a squat mound of earth and black iron plates under a hide roof, a wide dark mouth between
        // two tusks, a skull over the entrance and a team-colour hide banner on a bone pole.
        static Sprite OgreDen(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41);
            var dark = new Color32(30, 18, 22, 255);
            for (var y = 14; y <= 38; y++) { var dy = (y - 38) / 24f; var hw = 22f * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy * .55f)); for (var x = 0; x < 46; x++) if (Mathf.Abs(x - 22.5f) <= hw) p.Set(x, y, ((x + y / 3) & 7) == 0 ? Dirt.D : y < 20 ? Dirt.L : Dirt.M); }
            p.Shade(2, 28, 12, 38, Iron); p.Shade(33, 28, 43, 38, Iron); p.Rect(7, 28, 7, 38, Iron.D); p.Rect(38, 28, 38, 38, Iron.D);
            for (var r = 0; r < 9; r++) { var y = 10 + r; var hw = 5 + Mathf.RoundToInt(2.2f * r); for (var x = 23 - hw; x <= 22 + hw; x++) p.Set(x, y, x == 23 - hw || r == 0 ? t.L : (r & 1) == 1 ? t.D : t.M); }
            p.Rect(2, 19, 43, 20, t.D); p.Rect(2, 19, 43, 19, t.M);
            p.Rect(14, 25, 31, 38, dark); p.Rect(13, 24, 32, 24, Iron.L);
            for (var i = 0; i < 4; i++) { p.Rect(14 + i * 5, 24, 16 + i * 5, 24 + 3 - (i & 1), Bone.M); p.Set(14 + i * 5, 24, Bone.L); } // teeth
            p.Rect(19, 12, 26, 17, Bone.M); p.Rect(19, 12, 26, 12, Bone.L); p.Rect(20, 18, 25, 19, Bone.D); p.Rect(20, 14, 21, 15, dark); p.Rect(24, 14, 25, 15, dark); p.Rect(22, 16, 23, 17, Bone.D); // skull
            p.Rect(8, 0, 8, 12, Bone.D); p.Pennant(9, 1, 8, 6, t); p.Rect(37, 8, 37, 18, Bone.D); p.Rect(36, 7, 38, 7, Bone.L);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai185-ogreden-orc");
        }

        // AI-185 Siege Engine 44x36 (shared): a low timber carriage on two spoked wheels with a throwing arm and a sling basket, a team
        // plate on the side and a team pennant. Frame 1 is the arm thrown forward (the strike).
        static Sprite Siege(Ramp t, int race, int frame)
        {
            // AI-201: redrawn at 52x42 (was 44x36, +20 percent, no scaling) with heavier timbers, bigger wheels, a 20 x 10 px framed team plate and a 13 x 10 px banner
            var p = new Px(52, 42); var dark = new Color32(40, 28, 32, 255);
            p.Rect(7, 39, 45, 41, new Color32(24, 20, 26, 255));
            p.Shade(9, 23, 43, 32, Wood); p.Rect(9, 28, 43, 28, Wood.D); p.Rect(14, 23, 14, 32, Wood.D); p.Rect(37, 23, 37, 32, Wood.D);
            p.Rect(16, 23, 35, 32, Brass.D); p.Rect(17, 24, 34, 31, t.M); p.Rect(17, 24, 34, 25, t.L); p.Rect(17, 31, 34, 31, t.D); p.Rect(25, 25, 26, 30, Brass.M);
            for (var w = 0; w < 2; w++)
            {
                var cx = w == 0 ? 13.5f : 38.5f; p.Disc(cx, 33.5f, 7f, Iron.D); p.Disc(cx, 33.5f, 6f, Wood.M); p.Disc(cx, 33.5f, 3.6f, Wood.D); p.Disc(cx, 33.5f, 1.4f, Brass.M);
                p.Rect((int)cx - 7, 33, (int)cx + 7, 33, Wood.L); p.Rect((int)cx, 26, (int)cx, 40, Wood.L);
            }
            p.Rect(9, 21, 43, 22, Wood.L); p.Rect(21, 13, 23, 21, Wood.D); p.Rect(29, 13, 31, 21, Wood.D); p.Rect(20, 12, 32, 13, Wood.L);
            if (frame == 0) { p.Line(26, 13, 7, 2, Wood.M); p.Line(27, 13, 8, 2, Wood.D); p.Line(26, 14, 7, 3, Wood.L); p.Shade(2, 2, 9, 7, Leather); p.Rect(3, 3, 8, 4, dark); p.Rect(3, 0, 8, 1, Steel.M); }
            else { p.Line(27, 13, 43, 0, Wood.M); p.Line(28, 13, 44, 1, Wood.D); p.Line(27, 14, 43, 1, Wood.L); p.Shade(43, 0, 50, 5, Leather); p.Rect(44, 1, 49, 2, dark); p.Disc(48, 8, 1.8f, Stone.M); }
            p.Rect(34, 0, 34, 12, Wood.D); p.Pennant(35, 1, 13, 10, t); p.Rect(35, 1, 47, 1, t.L);
            if (race == Orc) { p.Rect(10, 20, 11, 20, Iron.L); p.Rect(41, 20, 42, 20, Iron.L); p.Rect(10, 19, 10, 19, Iron.L); p.Rect(42, 19, 42, 19, Iron.L); } // spiked rail
            p.Finish();
            return p.ToSprite(FootPivot(42), "ai185-siege-" + RaceName(race) + "-" + frame);
        }

        // AI-185b Knight 40x48 (Human heavy): full steel plate, a great helm with a team plume, a team-colour tabard and a kite shield on the left, a
        // broadsword on the right. Frame 1 swings the sword across and leans in. Broader than the Footman.
        static Sprite Knight(Ramp t, int frame)
        {
            var p = new Px(40, 48); int sw = frame == 1 ? 1 : 0; var dark = new Color32(30, 24, 34, 255);
            p.Shade(12, 38, 17, 46, Steel); p.Shade(21, 38, 26, 46, Steel); p.Shade(11, 44, 18, 47, Iron); p.Shade(21, 44, 28, 47, Iron); // legs, sabatons
            p.Shade(10, 20, 27, 40, t); p.Rect(18, 28, 18, 40, t.D); p.Rect(10, 33, 27, 34, Brass.M); p.Rect(17, 33, 19, 34, Brass.L); // tabard and belt
            p.Shade(8, 15, 15, 22, Steel); p.Shade(22, 15, 29, 22, Steel); // pauldrons
            p.Shade(4, 20, 14, 36, t); p.Rect(5, 22, 13, 22, Brass.M); p.Rect(8, 22, 9, 34, Brass.M); p.Rect(4, 36, 14, 36, t.D); p.Rect(7, 37, 11, 38, t.D); p.Rect(8, 39, 9, 39, t.D); // kite shield
            p.Shade(28, 22 - sw * 2, 31, 28 - sw * 2, Steel); p.Rect(29, 29 - sw * 2, 30, 31 - sw * 2, Skin.M);
            p.Rect(33 - sw * 3, 6 + sw * 4, 34 - sw * 3, 30 - sw * 2, Steel.L); p.Rect(34 - sw * 3, 6 + sw * 4, 34 - sw * 3, 30 - sw * 2, Steel.D); p.Rect(31 - sw * 3, 30 - sw * 2, 36 - sw * 3, 31 - sw * 2, Brass.M); p.Rect(33 - sw * 3, 4 + sw * 4, 34 - sw * 3, 5 + sw * 4, Steel.L); // sword
            p.Shade(12, 4, 24, 16, Steel); p.Rect(14, 9, 22, 10, dark); p.Rect(17, 10, 19, 15, dark); p.Rect(12, 4, 24, 4, Steel.L); // great helm
            p.Rect(16, 0, 20, 3, t.M); p.Rect(16, 0, 16, 3, t.L); p.Rect(20, 2, 20, 3, t.D);
            p.Finish();
            return p.ToSprite(FootPivot(48), "ai185b-knight-" + frame);
        }

        // AI-185b Ogre 46x50 (Orc heavy): a hulking green brute with a hunched shoulder mass, tusks, a hide kilt in the team colour, a spiked iron
        // collar and a great spiked club. Frame 1 hauls the club overhead. The widest, heaviest silhouette on the field.
        static Sprite Ogre(Ramp t, int frame)
        {
            var p = new Px(46, 50); int up = frame == 1 ? 1 : 0; var dark = new Color32(30, 18, 22, 255);
            p.Shade(11, 40, 19, 49, Orcish); p.Shade(25, 40, 33, 49, Orcish); p.Shade(9, 46, 20, 49, Leather); p.Shade(24, 46, 35, 49, Leather); // legs, wraps
            p.Shade(8, 16, 36, 40, Orcish); p.Rect(10, 18, 34, 19, Orcish.L); p.Rect(18, 24, 26, 26, Orcish.D); // belly and chest
            p.Shade(9, 33, 35, 42, t); p.Rect(9, 33, 35, 33, Brass.M); p.Rect(9, 34, 35, 35, t.L); p.Rect(22, 34, 22, 42, t.D); // team hide kilt, light top band
            p.Shade(2, 18, 10, 30, Orcish); p.Shade(34, 18, 42, 30, Orcish); // shoulders
            for (var i = 0; i < 22; i++) { p.Rect(10 + i, 20 + i * 12 / 22, 13 + i, 22 + i * 12 / 22, t.M); p.Set(10 + i, 20 + i * 12 / 22, t.L); } // AI-199: a team war sash across the chest (3 px wide, 22 px long)
            p.Shade(2, 30, 8, 38, Orcish);
            p.Rect(2, 36, 8, 38, Skin.D);
            p.Shade(2, 19, 10, 27, t);
            p.Rect(3, 19, 9, 19, t.L);
            p.Rect(3, 27, 9, 27, t.D);
            p.Shade(36, 28 - up * 6, 42, 36 - up * 6, Orcish);
            // club
            p.Shade(38, 10 - up * 8, 43, 30 - up * 6, Wood); p.Shade(35, 2 - up * 2, 45, 12 - up * 8, Iron); for (var i = 0; i < 3; i++) p.Rect(34 + i * 5, 1 - up * 2, 35 + i * 5, 2 - up * 2, Steel.M);
            // head with tusks
            p.Shade(14, 4, 30, 17, Orcish); p.Rect(16, 8, 19, 9, dark); p.Rect(25, 8, 28, 9, dark); p.Rect(17, 8, 18, 8, Brass.L); p.Rect(26, 8, 27, 8, Brass.L); p.Rect(17, 13, 27, 15, dark);
            p.Rect(16, 11, 17, 14, Bone.M); p.Rect(27, 11, 28, 14, Bone.M); p.Rect(15, 12, 15, 13, Bone.L); p.Rect(29, 12, 29, 13, Bone.L);
            p.Shade(12, 18, 32, 21, Iron); for (var x = 14; x < 32; x += 4) p.Rect(x, 16, x + 1, 17, Steel.M); // spiked collar
            p.Rect(20, 1, 24, 3, t.M); p.Rect(20, 1, 20, 3, t.L); // team topknot
            p.Finish();
            return p.ToSprite(FootPivot(50), "ai185b-ogre-" + frame);
        }

        static readonly Color32 HeroGlow = new Color32(255, 206, 84, 255), HeroDark = new Color32(30, 22, 30, 255);

        // AI-199: a tapered cloak (narrow at the shoulders, wide at the hem, a diagonal hem rising to the right) instead of a full rectangle; the
        // hero glow is kept to the head and feet rows so the figure no longer reads as a framed board.
        static void Cloak(Px p, Ramp t, int top, int hem, int sx0, int sx1, int hx0, int hx1)
        {
            for (var y = top; y <= hem; y++)
            {
                var f = (y - top) / (float)(hem - top); var x0 = Mathf.RoundToInt(Mathf.Lerp(sx0, hx0, f)); var x1 = Mathf.RoundToInt(Mathf.Lerp(sx1, hx1, f));
                for (var x = x0; x <= x1; x++)
                {
                    var b = hem - Mathf.RoundToInt(2f * (x - hx0) / (hx1 - hx0));
                    if (y > b) continue;
                    p.Set(x, y, y == b ? t.D : x == x0 ? t.L : x == x1 ? t.D : y >= 44 && (x - hx0) % 5 == 0 ? t.D : t.M);
                }
            }
        }
        static bool HeadOrFeet(int y) => y < 22 || y > 48;

        // AI-186b Aldren the Warden 46x56 (Human Vanguard): a plate champion in a long team-colour cape, a gold crown on the great helm, brass-trimmed
        // pauldrons and a tall greatsword. Frame 1 sweeps the sword across.
        static Sprite Aldren(Ramp t, int frame)
        {
            var p = new Px(46, 56); int sw = frame == 1 ? 1 : 0;
            Cloak(p, t, 17, 50, 11, 34, 5, 40); // tapered cape
            p.Shade(16, 42, 21, 52, Steel); p.Shade(25, 42, 30, 52, Steel); p.Shade(14, 50, 22, 53, Iron); p.Shade(24, 50, 32, 53, Iron);
            p.Shade(14, 22, 31, 44, Steel); p.Rect(14, 37, 31, 38, Brass.M); p.Rect(21, 22, 24, 44, t.M); p.Rect(21, 22, 21, 44, t.L); p.Rect(22, 36, 23, 39, Brass.L);
            p.Shade(8, 17, 17, 27, Steel); p.Shade(28, 17, 37, 27, Steel); p.Rect(8, 17, 17, 18, Brass.M); p.Rect(28, 17, 37, 18, Brass.M);
            p.Shade(7, 27, 12, 37, Steel); p.Rect(7, 38, 12, 39, Skin.M);
            p.Shade(33 - sw * 2, 25 - sw * 2, 38 - sw * 2, 33 - sw * 2, Steel); p.Rect(34 - sw * 2, 34 - sw * 2, 36 - sw * 2, 35 - sw * 2, Skin.M);
            var bx = 38 - sw * 5; p.Rect(bx, 4 + sw * 8, bx + 2, 34 - sw * 2, Steel.L); p.Rect(bx + 2, 4 + sw * 8, bx + 2, 34 - sw * 2, Steel.D); p.Rect(bx - 3, 34 - sw * 2, bx + 5, 36 - sw * 2, Brass.M);
            p.Shade(15, 6, 30, 20, Steel); p.Rect(17, 12, 28, 13, HeroDark); p.Rect(22, 13, 23, 19, HeroDark);
            p.Rect(15, 4, 30, 6, Brass.M); p.Rect(15, 4, 30, 4, Brass.L); for (var x = 16; x <= 29; x += 3) p.Rect(x, 1, x + 1, 3, Brass.L); p.Rect(22, 0, 23, 3, t.M); // crown
            p.Rect(2, 0, 2, 40, Wood.D); p.Rect(2, 0, 2, 3, Brass.L); p.Pennant(3, 2, 10, 14, t); p.Rect(3, 2, 12, 2, t.L); p.Rect(5, 7, 8, 9, Brass.M); // AI-201: a tall warden banner on a pole (the Knight has none) breaks the profile
            p.Glow(HeroGlow, HeadOrFeet); p.Finish();
            return p.ToSprite(FootPivot(56), "ai186b-aldren-" + frame);
        }

        // AI-186b Nera the Pathfinder 46x56 (Human Pathfinder): a hooded ranger in a long team-colour cloak with a gold circlet, a tall bow and a quiver.
        // Frame 1 draws the string and shows the arrow.
        static Sprite Nera(Ramp t, int frame)
        {
            var p = new Px(46, 56); int draw = frame == 1 ? 1 : 0;
            Cloak(p, t, 14, 51, 15, 28, 12, 41);
            p.Shade(17, 43, 21, 52, Leather); p.Shade(25, 43, 29, 52, Leather); p.Shade(15, 50, 22, 53, Wood); p.Shade(24, 50, 31, 53, Wood);
            p.Shade(15, 22, 30, 44, Leather); p.Rect(15, 36, 30, 37, Brass.M); p.Rect(21, 22, 24, 44, t.M);
            p.Shade(33, 10, 37, 30, Leather); p.Rect(34, 7, 36, 10, t.L); p.Rect(33, 6, 33, 9, Steel.L); // quiver with feathers
            for (var y = 4; y <= 46; y++) { var dd = (y - 25) / 21f; var x = 11 - Mathf.RoundToInt(5f * (1f - dd * dd)); p.Set(x, y, Wood.M); p.Set(x + 1, y, Wood.D); if (y < 8 || y > 42) p.Set(x - 1, y, Wood.L); }
            p.Line(11, 4, 11 + draw * 9, 25, Steel.L); p.Line(11 + draw * 9, 25, 11, 46, Steel.L);
            p.Rect(12, 24, 17, 28, Skin.M);
            if (draw == 1) { p.Rect(12, 25, 40, 25, Wood.L); p.Rect(41, 24, 43, 26, Steel.L); p.Rect(10, 24, 12, 26, t.L); }
            p.Shade(16, 5, 29, 20, t); p.Rect(18, 9, 27, 16, Skin.M); p.Rect(20, 11, 21, 12, HeroDark); p.Rect(24, 11, 25, 12, HeroDark); p.Rect(18, 8, 27, 8, Brass.L); p.Rect(22, 6, 23, 8, Brass.L); p.Rect(22, 7, 23, 7, new Color32(120, 220, 255, 255)); // circlet
            p.Glow(HeroGlow, HeadOrFeet); p.Finish();
            return p.ToSprite(FootPivot(56), "ai186b-nera-" + frame);
        }

        // AI-186b Gorak Ironhand 50x58 (Orc Vanguard): a towering orc warlord in a team-colour hide cape, spiked iron shoulders, a horned gold crown and a
        // great axe. Frame 1 hauls the axe overhead.
        static Sprite Gorak(Ramp t, int frame)
        {
            var p = new Px(50, 58); int up = frame == 1 ? 1 : 0;
            p.Shade(3, 16, 44, 52, t); p.Rect(3, 51, 44, 52, t.D); for (var x = 6; x < 44; x += 5) p.Rect(x, 46, x, 51, t.D);
            p.Shade(14, 42, 22, 54, Orcish); p.Shade(26, 42, 34, 54, Orcish); p.Shade(13, 51, 23, 55, Leather); p.Shade(25, 51, 35, 55, Leather);
            p.Shade(11, 19, 36, 44, Orcish); p.Shade(16, 23, 31, 36, Iron); p.Rect(16, 37, 31, 38, Brass.M); p.Rect(22, 24, 25, 35, Iron.D);
            p.Shade(4, 17, 14, 27, Iron); p.Shade(33, 17, 43, 27, Iron); for (var x = 5; x <= 40; x += 35) { p.Rect(x, 12, x + 1, 17, Steel.M); p.Rect(x + 4, 13, x + 5, 17, Steel.M); }
            p.Shade(3, 27, 9, 40, Orcish); p.Rect(3, 38, 9, 40, Skin.D);
            p.Shade(36, 26 - up * 6, 42, 34 - up * 6, Orcish);
            var hx = 44; p.Rect(hx, 12 - up * 8, hx + 1, 38 - up * 6, Wood.M); p.Shade(hx - 5, 4 - up * 8, hx + 4, 16 - up * 8, Steel); p.Rect(hx - 5, 4 - up * 8, hx - 5, 16 - up * 8, Steel.L);
            p.Shade(16, 6, 31, 20, Orcish); p.Rect(18, 11, 21, 12, Brass.L); p.Rect(26, 11, 29, 12, Brass.L); p.Rect(19, 16, 28, 18, HeroDark); p.Rect(18, 15, 19, 19, Bone.M); p.Rect(28, 15, 29, 19, Bone.M);
            p.Rect(16, 5, 31, 7, Brass.M); p.Rect(16, 5, 31, 5, Brass.L); p.Rect(12, 1, 15, 6, Bone.M); p.Rect(32, 1, 35, 6, Bone.M); for (var x = 19; x <= 28; x += 3) p.Rect(x, 1, x + 1, 4, Brass.L); // horned crown
            p.Glow(HeroGlow); p.Finish();
            return p.ToSprite(FootPivot(58), "ai186b-gorak-" + frame);
        }

        // AI-186b Vesha Emberbow 46x56 (Orc Pathfinder): a hooded orc archer in a flowing team-colour cloak, tusked, with a gold brow band, an ember-lit bow
        // and a burning arrow. Frame 1 draws the bow.
        static Sprite Vesha(Ramp t, int frame)
        {
            var p = new Px(46, 56); int draw = frame == 1 ? 1 : 0; var ember = new Color32(255, 150, 54, 255); var emberL = new Color32(255, 214, 120, 255);
            Cloak(p, t, 17, 48, 16, 29, 5, 33);
            // Split armoured mantle and tall quiver separate Emberbow from Pathfinder.
            p.Line(30, 17, 39, 9, Iron.M);
            p.Line(31, 23, 40, 11, Iron.D);
            p.Rect(36, 7, 38, 13, Leather.M);
            p.Rect(37, 5, 38, 9, ember);
            p.Rect(40, 4, 40, 10, emberL);
            p.Shade(17, 43, 21, 52, Leather); p.Shade(25, 43, 29, 52, Leather); p.Shade(15, 50, 22, 53, Iron); p.Shade(24, 50, 31, 53, Iron);
            p.Shade(15, 22, 30, 44, Leather); p.Rect(15, 36, 30, 37, Iron.L); p.Rect(21, 22, 24, 44, t.M); p.Shade(11, 17, 19, 25, Iron);
            p.Shade(26, 16, 34, 24, Iron);
            p.Line(28, 17, 34, 13, Steel.L);
            for (var y = 4; y <= 46; y++) { var dd = (y - 25) / 21f; var x = 11 - Mathf.RoundToInt(5f * (1f - dd * dd)); p.Set(x, y, Iron.M); p.Set(x + 1, y, Iron.D); if (y % 6 == 0) p.Set(x - 1, y, ember); }
            p.Line(11, 4, 11 + draw * 9, 25, emberL); p.Line(11 + draw * 9, 25, 11, 46, emberL);
            p.Rect(12, 24, 17, 28, Orcish.M);
            if (draw == 1) { p.Rect(12, 25, 38, 25, Wood.L); p.Rect(39, 23, 43, 27, ember); p.Rect(41, 24, 44, 26, emberL); }
            p.Shade(16, 5, 29, 20, t); p.Rect(18, 9, 27, 17, Orcish.M); p.Rect(20, 11, 21, 12, ember); p.Rect(24, 11, 25, 12, ember); p.Rect(19, 15, 19, 17, Bone.L); p.Rect(26, 15, 26, 17, Bone.L);
            p.Rect(17, 7, 28, 8, Brass.M); p.Rect(17, 7, 28, 7, Brass.L); p.Rect(22, 4, 23, 7, Brass.L);
            p.Glow(HeroGlow, HeadOrFeet); p.Finish();
            return p.ToSprite(FootPivot(56), "ai186b-vesha-" + frame);
        }

        // ---- AI-095b: Orc units and buildings, and the AI-130 buildings (original pixel art, painted here) ----
        // Cleaver 36x44: green-skinned bruiser, tusks, team war paint and pauldrons, a broad cleaver blade on a haft.
        static Sprite Cleaver(Ramp t, int frame)
        {
            var p = new Px(36, 44); int swing = frame == 1 ? 1 : 0;
            p.Shade(25, 12, 27, 42, Wood);
            p.Shade(19, 2, 27, 13, Steel); p.Rect(19, 4, 19, 11, Steel.L); p.Rect(24, 0, 26, 2, Steel.D); p.Rect(21, 6, 26, 6, Steel.D);
            p.Shade(10, 32, 13, 39 - swing, Leather); p.Shade(15, 32, 18, 39 + swing, Leather);
            p.Shade(9 - swing, 40 - swing, 13, 43 - swing, Wood); p.Shade(15, 40 + swing - 1, 19 + swing, 43, Wood);
            p.Shade(8, 17, 20, 29, Orcish); p.Shade(8, 27, 20, 35, t); p.Rect(8, 27, 20, 27, Iron.M); p.Rect(13, 27, 15, 27, Brass.M);
            p.Shade(4, 15, 9, 21, t); p.Shade(19, 15, 24, 21, t);
            p.Shade(4, 22, 7, 28, Orcish); p.Shade(21, 22, 27, 25, Orcish);
            p.Shade(9, 5, 19, 15, Orcish); p.Rect(9, 7, 19, 7, Orcish.D); p.Rect(11, 9, 12, 9, Iron.D); p.Rect(16, 9, 17, 9, Iron.D); p.Rect(11, 8, 12, 8, Bone.L); p.Rect(16, 8, 17, 8, Bone.L);
            p.Rect(10, 13, 10, 15, Bone.L); p.Rect(18, 13, 18, 15, Bone.L); p.Rect(12, 13, 16, 14, Orcish.D);
            p.Rect(9, 4, 19, 5, t.M); p.Rect(9, 4, 19, 4, t.L); p.Rect(13, 1, 15, 3, t.M); p.Rect(13, 1, 13, 3, t.L);
            p.Finish();
            return p.ToSprite(FootPivot(44), "ai095b-cleaver-orc-" + frame);
        }

        // Spearman 36x35: lean orc javelin thrower: a javelin held up front, a sheaf of javelins on the back, team harness and band.
        static Sprite Spearman(Ramp t, int frame)
        {
            var p = new Px(36, 35); int swing = frame == 1 ? 1 : 0, lift = frame == 1 ? 3 : 0;
            p.Line(23, 14, 29, 2, Wood.M); p.Line(25, 14, 31, 4, Wood.M); p.Rect(28, 0, 30, 2, Steel.L); p.Rect(30, 2, 32, 4, Steel.M);
            p.Line(5, 30 - lift, 12, 3 - lift, Wood.M); p.Line(6, 30 - lift, 13, 3 - lift, Wood.L); p.Rect(11, 0 - lift > 0 ? 0 - lift : 0, 14, 3 - lift, Steel.M);
            p.Shade(14, 27, 16, 31 - swing, Leather); p.Shade(18, 27, 20, 31 + swing, Leather);
            p.Rect(13, 32 - swing, 16, 33 - swing, Wood.D); p.Rect(18, 32 + swing - 1, 21, 33, Wood.D);
            p.Shade(11, 14, 23, 27, Orcish); p.Shade(11, 14, 23, 20, t); p.Rect(11, 21, 23, 21, Leather.D); p.Rect(16, 14, 18, 27, Leather.M); p.Rect(16, 20, 18, 20, Brass.M);
            p.Rect(7, 15, 11, 18 - lift / 3, Orcish.M); p.Rect(7, 15, 11, 15, Orcish.L);
            p.Shade(13, 2, 21, 12, Orcish); p.Rect(15, 5, 16, 5, Iron.D); p.Rect(18, 5, 19, 5, Iron.D); p.Rect(14, 10, 14, 12, Bone.L); p.Rect(20, 10, 20, 12, Bone.L);
            p.Rect(13, 1, 21, 2, t.M); p.Rect(13, 1, 21, 1, t.L); p.Rect(21, 2, 22, 4, t.D);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai095b-spearman-orc-" + frame);
        }

        static void Plinth(Px p, int w, int top, int bottom)
        {
            var cx = (w - 1) / 2f; var cy = (top + bottom) / 2f; var ry = (bottom - top) / 2f;
            for (var y = top; y <= bottom; y++) { var dy = (y - cy) / ry; var hw = cx * Mathf.Sqrt(Mathf.Max(0f, 1f - dy * dy)); for (var x = 0; x < w; x++) if (Mathf.Abs(x - cx) <= hw) p.Set(x, y, new Color32(24, 20, 26, 255)); }
        }

        // Hunting Grounds 46x44: a hide lodge with a team-colour hide band and a skull pole, a drying rack with a boar hide and tusks.
        static Sprite HuntingGrounds(Ramp t)
        {
            var p = new Px(46, 44); Plinth(p, 46, 33, 43);
            for (var r = 0; r < 20; r++) { var hw = 1 + Mathf.RoundToInt(1.15f * r); var y = 12 + r; for (var x = 17 - hw; x <= 17 + hw; x++) p.Set(x, y, x == 17 - hw ? Leather.L : x >= 17 + hw - 1 ? Leather.D : (r >= 8 && r <= 11) ? (x == 17 ? t.D : t.M) : Leather.M); }
            p.Rect(13, 27, 21, 38 - 6, new Color32(40, 28, 32, 255)); p.Rect(12, 27, 12, 32, Wood.L); p.Rect(22, 27, 22, 32, Wood.D);
            p.Rect(2, 31, 32, 33, Wood.D); p.Rect(2, 31, 32, 31, Wood.M);
            p.Rect(17, 2, 17, 12, Wood.D); p.Disc(17, 2, 2.6f, Bone.M); p.Rect(16, 3, 18, 4, Bone.D); p.Set(16, 1, Iron.D); p.Set(18, 1, Iron.D); p.Pennant(18, 6, 7, 4, t);
            p.Rect(35, 12, 36, 34, Wood.M); p.Rect(42, 12, 43, 34, Wood.M); p.Rect(34, 12, 44, 13, Wood.D);
            p.Shade(37, 14, 41, 26, Leather); p.Rect(37, 14, 41, 15, t.M); p.Rect(38, 27, 40, 28, Leather.D); p.Rect(36, 21, 36, 25, Bone.L); p.Rect(42, 21, 42, 25, Bone.L);
            p.Rect(34, 33, 44, 34, Wood.D);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, 24f / 44f), "ai095b-hunting-orc");
        }

        // Boar Farm 44x40: a palisade pen with a boar inside, a hide hut with a team-colour roof, and a banner.
        static Sprite BoarFarm(Ramp t)
        {
            var p = new Px(44, 40); Plinth(p, 44, 29, 39);
            p.Rect(2, 18, 41, 36, Dirt.M); p.Rect(2, 18, 41, 18, Dirt.L); p.Rect(2, 35, 41, 36, Dirt.D);
            for (var x = 2; x <= 41; x += 4) { p.Shade(x, 10, x + 1, 36, Wood); p.Rect(x, 8, x + 1, 9, Wood.L); }
            p.Rect(2, 22, 41, 23, Wood.D); p.Rect(2, 22, 41, 22, Wood.M);
            p.Shade(8, 24, 25, 33, Leather); p.Rect(8, 24, 25, 25, Leather.D); p.Rect(24, 26, 28, 31, Leather.M); p.Rect(27, 27, 27, 27, Iron.D);
            p.Rect(27, 30, 29, 30, Bone.L); p.Rect(10, 33, 11, 35, Wood.D); p.Rect(22, 33, 23, 35, Wood.D); p.Rect(7, 26, 8, 27, Leather.D);
            for (var r = 0; r < 9; r++) { var hw = 1 + Mathf.RoundToInt(1.1f * r); var y = 1 + r; for (var x = 34 - hw; x <= 34 + hw; x++) p.Set(x, y, x == 34 - hw ? t.L : x == 34 + hw ? t.D : (r & 1) == 1 ? t.D : t.M); }
            p.Rect(26, 9, 42, 10, t.D); p.Rect(26, 9, 42, 9, t.M); p.Pennant(35, 0, 6, 3, t);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai095b-boarfarm-orc");
        }

        // Blacksmith (Human) 44x40: a timber and stone forge with a team gable roof, a chimney glow and an anvil by the door.
        // War Forge (Orc): a low black-iron furnace with a hide roof in the team colour, a spiked rim and a skull over the mouth.
        static Sprite Forge(Ramp t, int race)
        {
            var p = new Px(44, 40); Plinth(p, 44, 30, 39); var glow = new Color32(255, 150, 54, 255); var ember = new Color32(255, 214, 120, 255);
            if (race == Human)
            {
                p.Shade(5, 18, 33, 36, Stone); for (var y = 22; y < 36; y += 4) p.Rect(5, y, 33, y, Stone.D);
                p.Rect(12, 24, 22, 36, new Color32(40, 28, 32, 255)); p.Rect(13, 30, 21, 36, glow); p.Rect(15, 32, 19, 36, ember); p.Rect(11, 23, 23, 23, Wood.D);
                p.Shade(28, 2, 33, 16, Stone); p.Rect(27, 1, 34, 2, Iron.M); p.Rect(30, 0, 31, 0, glow);
                for (var r = 0; r < 10; r++) { var hw = 2 + Mathf.RoundToInt(1.4f * r); var y = 8 + r; for (var x = 17 - hw; x <= 17 + hw; x++) if (x < 27 || y > 12) p.Set(x, y, x == 17 - hw ? t.L : (r & 1) == 1 ? t.D : t.M); }
                p.Rect(2, 17, 32, 18, t.D); p.Rect(2, 17, 32, 17, t.M);
                p.Shade(36, 31, 42, 33, Iron); p.Rect(38, 34, 40, 36, Iron.D); p.Rect(35, 30, 36, 31, Iron.L);
            }
            else
            {
                p.Shade(4, 20, 34, 36, Iron); for (var x = 8; x < 34; x += 5) p.Rect(x, 20, x, 36, Iron.D);
                p.Rect(11, 25, 23, 36, new Color32(30, 18, 22, 255)); p.Rect(12, 30, 22, 36, glow); p.Rect(14, 32, 20, 36, ember); p.Rect(10, 24, 24, 24, Iron.L);
                for (var x = 5; x <= 33; x += 4) p.Rect(x, 15, x + 1, 19, Iron.L);
                for (var r = 0; r < 9; r++) { var hw = 3 + Mathf.RoundToInt(1.6f * r); var y = 9 + r; for (var x = 19 - hw; x <= 19 + hw; x++) p.Set(x, y, x == 19 - hw ? t.L : x == 19 + hw ? t.D : (r & 1) == 1 ? t.D : t.M); }
                p.Disc(17.5f, 22, 2.6f, Bone.M); p.Rect(16, 22, 19, 23, Bone.D); p.Set(16, 21, Iron.D); p.Set(19, 21, Iron.D);
                p.Rect(19, 0, 19, 9, Wood.D); p.Pennant(20, 0, 7, 4, t); p.Shade(36, 31, 42, 34, Iron); p.Rect(38, 35, 40, 36, Iron.D); p.Rect(41, 30, 43, 31, Iron.L);
            }
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai095b-forge-" + RaceName(race));
        }

        // Guard Tower (Human) 30x48: a round stone tower with battlements, an arrow slit and a team banner.
        // Watch Tower (Orc): a lashed-timber stilt tower with a spiked hide platform, a skull and a team hide banner.
        static Sprite Scout(Ramp team, int race, int frame)
        {
            var p = new Px(32, 35);
            var skin = race == Orc ? Orcish : Skin;
            int step = frame == 0 ? 1 : 0;
            p.Shade(11, 24, 14, 30 - step, Leather); p.Shade(17, 24, 20, 29 + step, Leather);
            p.Rect(10 - step, 30 - step, 14, 32 - step, Leather.D);
            p.Rect(17, 29 + step, 21 + step, 31 + step, Leather.D);
            p.Shade(9, 14, 22, 23, team);
            p.Rect(8, 18, 12, 24, team.D);
            p.Shade(13, 15, 20, 24, Leather);
            p.Rect(13, 21, 21, 22, Wood.D); p.Rect(17, 21, 18, 22, Brass.L);
            p.Shade(9, 6, 21, 14, team); p.Rect(12, 4, 17, 6, team.M);
            p.Rect(13, 9, 19, 13, skin.M); p.Rect(15, 9, 19, 9, skin.L);
            p.Shade(22, 15, 25, 19, Leather); p.Rect(24, 19, 26, 21, skin.M);
            p.Line(24, 18, 28, 12, Steel.L); p.Line(25, 18, 28, 14, Steel.D);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai177-scout-" + RaceName(race) + "-" + frame);
        }

        static Sprite Wall(Ramp team, int race)
        {
            var p = new Px(40, 28);
            var mortar = new Color32(47, 49, 45, 255);
            var stone = race == Orc ? new Ramp(179, 161, 130, 128, 112, 93, 79, 70, 61) : Stone;
            p.Rect(2, 22, 38, 25, new Color32(27, 31, 26, 160));
            p.Rect(3, 12, 36, 23, mortar);
            for (int row = 0; row < 3; row++)
            {
                for (int x = 3 - (row & 1) * 4; x < 36; x += 8)
                {
                    int left = Mathf.Max(3, x), right = Mathf.Min(35, x + 6), y = 12 + row * 4;
                    p.Rect(left, y, right, y + 2, ((x + row) & 1) == 0 ? stone.M : stone.D);
                    p.Rect(left, y, right, y, stone.L);
                }
            }
            p.Rect(2, 10, 36, 12, stone.D);
            p.Rect(2, 9, 36, 10, stone.L);
            for (int x = 3; x <= 30; x += 9)
            {
                p.Rect(x, 6, x + 5, 10, stone.M);
                p.Rect(x, 5, x + 5, 6, stone.L);
                p.Rect(x + 5, 7, x + 6, 10, stone.D);
            }
            p.Rect(17, 12, 22, 17, team.D);
            p.Rect(17, 12, 20, 16, team.M);
            p.Rect(18, 12, 19, 13, team.L);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .43f), "ai177-wall-" + RaceName(race));
        }

        static Sprite Tower(Ramp t, int race)
        {
            var p = new Px(30, 48); Plinth(p, 30, 41, 47); var dark = new Color32(36, 26, 32, 255);
            if (race == Human)
            {
                p.Shade(6, 14, 23, 44, Stone); for (var y = 18; y < 44; y += 4) p.Rect(6, y, 23, y, Stone.D);
                p.Shade(4, 8, 25, 14, Stone); for (var x = 4; x <= 24; x += 5) p.Rect(x, 4, x + 2, 8, Stone.M);
                p.Rect(5, 11, 24, 12, t.M); p.Rect(5, 11, 24, 11, t.L); p.Rect(5, 13, 24, 13, t.D);
                p.Rect(13, 20, 16, 26, dark); p.Rect(13, 30, 16, 33, dark); p.Rect(12, 38, 17, 44, Wood.D); p.Rect(12, 38, 12, 44, Wood.M);
                p.Rect(14, 0, 14, 4, Wood.D); p.Pennant(15, 0, 7, 4, t);
            }
            else
            {
                p.Shade(6, 20, 8, 44, Wood); p.Shade(21, 20, 23, 44, Wood); p.Rect(9, 28, 20, 29, Wood.D); p.Line(9, 44, 21, 30, Wood.D); p.Line(21, 44, 9, 30, Wood.D);
                p.Shade(3, 14, 26, 19, Wood); p.Rect(3, 14, 26, 14, Wood.L);
                p.Rect(4, 8, 25, 13, Leather.M); p.Rect(4, 8, 25, 8, Leather.L); p.Rect(4, 13, 25, 13, Leather.D); p.Rect(5, 9, 24, 10, t.M); p.Rect(5, 9, 24, 9, t.L);
                for (var x = 4; x <= 24; x += 4) p.Rect(x, 3, x + 1, 8, Bone.M);
                p.Disc(15, 5, 2.4f, Bone.M); p.Rect(14, 4, 15, 5, Iron.D); p.Rect(14, 0, 14, 3, Wood.D); p.Pennant(15, 0, 6, 3, t);
            }
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai095b-tower-" + RaceName(race));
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
            // AI-186b: a 1 px coloured halo around every opaque pixel (drawn before Finish, so the dark outline sits outside it): the hero glow.
            public void Glow(Color32 c, Func<int, bool> rows = null)
            {
                var add = new List<int>();
                for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
                    if ((rows == null || rows(y)) && !Solid(x, y) && (Solid(x - 1, y) || Solid(x + 1, y) || Solid(x, y - 1) || Solid(x, y + 1))) add.Add(y * w + x);
                foreach (var i in add) d[(h - 1 - (i / w)) * w + i % w] = c;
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

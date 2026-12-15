using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-161b: the Elf (Sylvan Covenant) art, original procedural pixel art in the house style (WC3 only as a readability reference: big
    // readable silhouettes, one strong team colour, a dark 1 px outline). Elf look: slender figures with long silver-gold hair and pointed
    // ears, pale moon-blue accents, living-wood and pale marble buildings. Team colour is the Sylvan ramp (green with a silver light tone),
    // painted on cloaks, tabards, canopies and banners (at least 8 px on every sprite, light against the dark wood and marble so it reads in
    // grayscale). The Woodland Scout, Thorn Ballista and Grove Warship reuse the shared painters with the Elf ramp; the Briar Wall has its own.
    public static partial class FirstMatchKindArt
    {
        static readonly Ramp ElfHair = new Ramp(252, 246, 218, 224, 208, 150, 156, 138, 92), ElfMoon = new Ramp(214, 232, 255, 150, 182, 238, 84, 108, 172),
            ElfMarble = new Ramp(240, 240, 232, 206, 208, 198, 148, 154, 150), ElfBark = new Ramp(156, 116, 80, 112, 80, 56, 70, 50, 38);
        static readonly Color32 ElfDark = new Color32(30, 24, 36, 255), ElfGlow = new Color32(196, 236, 255, 255);

        static partial void RegisterElf(Dictionary<string, Entry> table)
        {
            const string elf = Rules.FirstMatchRaces.Elf;
            table[Rules.FirstMatchRaces.GroveTender] = new Entry("elf-tender", Frames.Worker, elf, true);
            table[Rules.FirstMatchRaces.Bladedancer] = new Entry("elf-blade", Frames.Blade, elf, true);
            table[Rules.FirstMatchRaces.ThornGuard] = new Entry("elf-thorn", Frames.Blade, elf, true);
            table[Rules.FirstMatchRaces.SylvanArcher] = new Entry("elf-archer", Frames.Blade, elf, true);
            table[Rules.FirstMatchRaces.ForestSentinel] = new Entry("elf-sentinel", Frames.Blade, elf, true);
            table[Rules.FirstMatchRaces.GroveWarden] = new Entry("elf-warden", Frames.Blade, elf, true);
            table[Rules.FirstMatchRaces.Druid] = new Entry("elf-druid", Frames.Blade, elf, true);
            table[Rules.FirstMatchRaces.FaelarSwiftwind] = new Entry("elf-faelar", Frames.Blade, elf, true);
            table[Rules.FirstMatchRaces.AelindraMoonwhisper] = new Entry("elf-aelindra", Frames.Blade, elf, true);
            table[Rules.FirstMatchRaces.AncientGrove] = new Entry("elf-grove", Frames.Static, elf, true);
            table[Rules.FirstMatchRaces.BladeCircle] = new Entry("elf-circle", Frames.Static, elf, true);
            table[Rules.FirstMatchRaces.RangerLodge] = new Entry("elf-lodge", Frames.Static, elf, true);
            table[Rules.FirstMatchRaces.SacredTree] = new Entry("elf-tree", Frames.Static, elf, true);
            table[Rules.FirstMatchRaces.LeafweaveAtelier] = new Entry("elf-atelier", Frames.Static, elf, true);
            table[Rules.FirstMatchRaces.LivingWatchtower] = new Entry("elf-watchtower", Frames.Static, elf, true);
            table[Rules.FirstMatchRaces.MoonSanctuary] = new Entry("elf-sanctuary", Frames.Static, elf, true);
            table[Rules.FirstMatchRaces.WillowHarbor] = new Entry("elf-harbor", Frames.Static, elf, true);
            table[Rules.FirstMatchRaces.BriarWall] = new Entry("elf-wall", Frames.Static, elf, true);
            // Shared painters, Elf ramp (FixedRace "elf"): the Scout's skin is pale, the siege and the warship take the team tones.
            table[Rules.FirstMatchRaces.WoodlandScout] = new Entry("scout", Frames.Worker, elf, true);
            table[Rules.FirstMatchRaces.ThornBallista] = new Entry("siege", Frames.Blade, elf, true);
            table[Rules.FirstMatchRaces.GroveWarship] = new Entry("warship", Frames.Blade, elf, true);
        }

        static partial void PaintElf(string stem, Ramp team, int race, int frame, ref Sprite sprite)
        {
            switch (stem)
            {
                case "elf-tender": sprite = ElfTender(team, frame); break;
                case "elf-blade": sprite = ElfBladedancer(team, frame); break;
                case "elf-thorn": sprite = ElfThornGuard(team, frame); break;
                case "elf-archer": sprite = ElfArcher(team, frame); break;
                case "elf-sentinel": sprite = ElfSentinel(team, frame); break;
                case "elf-warden": sprite = ElfWarden(team, frame); break;
                case "elf-druid": sprite = ElfDruid(team, frame); break;
                case "elf-faelar": sprite = ElfFaelar(team, frame); break;
                case "elf-aelindra": sprite = ElfAelindra(team, frame); break;
                case "elf-grove": sprite = ElfGrove(team); break;
                case "elf-circle": sprite = ElfCircle(team); break;
                case "elf-lodge": sprite = ElfLodge(team); break;
                case "elf-tree": sprite = ElfSacredTree(team); break;
                case "elf-atelier": sprite = ElfAtelier(team); break;
                case "elf-watchtower": sprite = ElfWatchtower(team); break;
                case "elf-sanctuary": sprite = ElfSanctuary(team); break;
                case "elf-harbor": sprite = ElfHarbor(team); break;
                case "elf-wall": sprite = ElfBriarWall(team); break;
            }
        }

        // An elf head: long hair (silver-gold), pale face, two eyes, pointed ears and a team leaf circlet. (x0, y0) is the hair's top-left; w >= 9.
        static void ElfHead(Px p, Ramp t, int x0, int y0, int w, bool circlet = true)
        {
            int x1 = x0 + w - 1;
            p.Shade(x0, y0, x1, y0 + 9, ElfHair); p.Rect(x0, y0 + 9, x0 + 1, y0 + 13, ElfHair.M); p.Rect(x1 - 1, y0 + 9, x1, y0 + 13, ElfHair.D); // hair falls past the shoulders
            p.Rect(x0 + 2, y0 + 3, x1 - 2, y0 + 8, Skin.M); p.Rect(x0 + 2, y0 + 3, x1 - 2, y0 + 3, Skin.L);
            p.Set(x0 + 3, y0 + 5, ElfDark); p.Set(x1 - 3, y0 + 5, ElfDark);
            p.Set(x0 - 1, y0 + 4, Skin.M); p.Set(x0 - 2, y0 + 3, Skin.L); p.Set(x1 + 1, y0 + 4, Skin.M); p.Set(x1 + 2, y0 + 3, Skin.L); // ears
            if (circlet) { p.Rect(x0, y0 + 1, x1, y0 + 2, t.M); p.Rect(x0, y0 + 1, x1, y0 + 1, t.L); p.Set(x0 + w / 2, y0, t.L); }
        }

        // A leaf (team colour) at (x, y), 3 x 5, pointing up.
        static void ElfLeaf(Px p, Ramp t, int x, int y) { p.Set(x + 1, y, t.L); p.Rect(x, y + 1, x + 2, y + 3, t.M); p.Set(x, y + 1, t.L); p.Set(x + 2, y + 3, t.D); p.Set(x + 1, y + 4, t.D); }

        // A rounded canopy of team leaves: a disc in t.M with a lit upper-left rim and darker lower-right clumps.
        static void ElfCanopy(Px p, Ramp t, float cx, float cy, float r)
        {
            p.Disc(cx, cy, r, t.M);
            for (var y = (int)(cy - r); y <= (int)(cy + r); y++) for (var x = (int)(cx - r); x <= (int)(cx + r); x++)
            {
                float dx = x - cx, dy = y - cy, d = dx * dx + dy * dy; if (d > r * r) continue;
                if (dx + dy < -r * .9f && d > (r - 2.2f) * (r - 2.2f)) p.Set(x, y, t.L);
                else if (dx + dy > r * .7f && ((x + y) % 3 != 0)) p.Set(x, y, t.D);
                else if (((x * 7 + y * 5) % 11) == 0) p.Set(x, y, t.L);
            }
        }

        // ---- units ----

        // Grove Tender 32x35 (worker): a slim gardener in a team tunic with a seed pouch and a curved pruning sickle. Two walk frames.
        static Sprite ElfTender(Ramp t, int frame)
        {
            var p = new Px(32, 35); int step = frame == 0 ? 1 : 0;
            p.Shade(12, 25, 14, 30 - step, Leather); p.Shade(17, 25, 19, 29 + step, Leather);
            p.Rect(11 - step, 31 - step, 14, 32 - step, ElfBark.D); p.Rect(17, 30 + step, 20 + step, 31 + step, ElfBark.D);
            p.Shade(10, 14, 21, 26, t); p.Rect(10, 21, 21, 21, Leather.D); p.Rect(15, 21, 16, 21, ElfMoon.L); p.Rect(15, 15, 16, 20, t.D);
            p.Shade(19, 21, 23, 25, Leather); p.Rect(20, 22, 22, 22, ElfHair.M);
            p.Rect(8, 15, 10, 21, t.D); p.Rect(8, 22, 10, 23, Skin.M);
            p.Rect(21, 15, 23, 18, t.D); p.Rect(22, 18, 24, 20, Skin.M);
            p.Line(24, 20, 26, 11, ElfBark.M); p.Line(26, 11, 29, 9, Steel.L); p.Line(29, 9, 30, 12, Steel.M); p.Set(30, 13, Steel.D);
            ElfHead(p, t, 11, 3, 10);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai161b-elf-tender-" + frame);
        }

        // Bladedancer 36x35 (blade): a light duellist with a team sash and cloak tail, two curved silver blades; frame 1 sweeps both out.
        static Sprite ElfBladedancer(Ramp t, int frame)
        {
            var p = new Px(36, 35); int sw = frame == 1 ? 1 : 0;
            p.Shade(14, 26, 16, 31 - sw, Leather); p.Shade(19, 26, 21, 31 + sw, Leather);
            p.Rect(13 - sw, 32 - sw, 16, 33 - sw, ElfBark.D); p.Rect(19, 32 + sw - 1, 22 + sw, 33, ElfBark.D);
            p.Shade(21, 15, 25, 28, t); p.Rect(25, 20, 26, 29, t.D); // cloak tail behind
            p.Shade(12, 14, 22, 26, Leather); p.Line(12, 14, 22, 24, t.M); p.Line(13, 14, 22, 23, t.L); p.Line(12, 15, 21, 24, t.D); p.Rect(12, 21, 22, 21, ElfBark.D); p.Rect(16, 21, 18, 21, ElfMoon.M);
            if (sw == 0)
            {
                p.Rect(9, 15, 12, 18, Skin.M); p.Rect(23, 15, 26, 18, Skin.M);
                for (var i = 0; i < 9; i++) { p.Set(8 - i / 3, 14 - i, Steel.L); p.Set(9 - i / 3, 14 - i, Steel.M); } p.Rect(7, 15, 10, 15, Brass.M);
                for (var i = 0; i < 9; i++) { p.Set(27 + i / 3, 14 - i, Steel.L); p.Set(28 + i / 3, 14 - i, Steel.D); } p.Rect(25, 15, 28, 15, Brass.M);
            }
            else
            {
                p.Rect(6, 17, 12, 19, Skin.M); p.Rect(23, 17, 29, 19, Skin.M);
                for (var i = 0; i < 10; i++) { p.Set(5 - i, 18 + i / 4, Steel.L); p.Set(5 - i, 19 + i / 4, Steel.M); } p.Rect(5, 16, 5, 20, Brass.M);
                for (var i = 0; i < 10; i++) { p.Set(30 + i / 2, 18 - i / 2, Steel.L); p.Set(30 + i / 2, 19 - i / 2, Steel.D); } p.Rect(30, 16, 30, 20, Brass.M);
            }
            ElfHead(p, t, 12, 2, 11);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai161b-elf-blade-" + frame);
        }

        // Thorn Guard 36x44 (polearm): a tall guard with a leaf-bladed glaive, a silver leaf-crest helm and a long team tabard.
        static Sprite ElfThornGuard(Ramp t, int frame)
        {
            var p = new Px(36, 44); int swing = frame == 1 ? 1 : 0;
            p.Shade(25, 9 - swing, 27, 42, ElfBark);
            for (var r = 0; r < 9; r++) { var hw = r < 4 ? r / 2 + 1 : (9 - r) / 2 + 1; p.Rect(26 - hw, r - swing, 26 + hw, r - swing, r < 2 ? Steel.L : Steel.M); p.Set(26 + hw, r - swing, Steel.D); }
            p.Rect(23, 8 - swing, 29, 8 - swing, Brass.M); p.Set(23, 7 - swing, ElfMoon.L); p.Set(29, 7 - swing, ElfMoon.L); // leaf blade and crossguard
            p.Shade(10, 33, 13, 39, Steel); p.Shade(15, 33, 18, 39, Steel); p.Shade(9, 40, 13, 43, ElfBark); p.Shade(15, 40, 19, 43, ElfBark);
            p.Shade(9, 17, 19, 34, t); p.Rect(14, 24, 14, 34, t.D); p.Rect(9, 26, 19, 27, Steel.M); p.Rect(13, 26, 15, 27, ElfMoon.L);
            p.Shade(6, 16, 10, 20, Steel); p.Shade(18, 16, 22, 20, Steel);
            p.Shade(6, 21, 8, 27, Steel); p.Rect(6, 28, 8, 29, Skin.M);
            p.Shade(19, 21, 25, 23, Steel); p.Rect(24, 21, 27, 24, Skin.M);
            p.Rect(8, 13, 20, 16, ElfHair.M); p.Rect(8, 13, 9, 18, ElfHair.L); p.Rect(19, 13, 20, 18, ElfHair.D);
            p.Rect(10, 9, 18, 14, Skin.M); p.Rect(10, 9, 18, 9, Skin.L); p.Set(12, 11, ElfDark); p.Set(16, 11, ElfDark); p.Set(9, 10, Skin.M); p.Set(8, 9, Skin.L); p.Set(19, 10, Skin.M); p.Set(20, 9, Skin.L);
            p.Shade(9, 5, 19, 9, Steel); p.Rect(13, 1, 15, 5, t.M); p.Rect(13, 1, 13, 5, t.L); p.Rect(14, 0, 14, 0, t.L); // leaf crest in team colour
            p.Finish();
            return p.ToSprite(FootPivot(44), "ai161b-elf-thorn-" + frame);
        }

        // Sylvan Archer 36x35 (ranged): a hooded elf in a team cloak with a long recurve bow and a quiver; frame 1 draws and looses.
        static Sprite ElfArcher(Ramp t, int frame)
        {
            var p = new Px(36, 35); int swing = frame == 1 ? 1 : 0;
            for (var y = 1; y <= 33; y++) { var d = (y - 17) / 16f; var x = 4 + Mathf.RoundToInt(5f * d * d) - (y < 4 || y > 30 ? 1 : 0); p.Set(x, y, ElfBark.M); p.Set(x + 1, y, ElfBark.L); }
            p.Rect(4, 16, 6, 18, ElfMoon.L);
            if (frame == 0) p.Line(5, 2, 5, 32, ElfHair.L); else { p.Line(5, 2, 12, 17, ElfHair.L); p.Line(12, 17, 5, 32, ElfHair.L); p.Line(0, 17, 12, 17, ElfBark.L); p.Rect(0, 16, 1, 18, Steel.L); }
            p.Shade(23, 9, 26, 20, Leather); p.Rect(23, 5, 23, 9, ElfBark.L); p.Rect(25, 4, 25, 9, ElfBark.L); ElfLeaf(p, t, 22, 1);
            p.Shade(14, 27, 16, 31 - swing, Leather); p.Shade(18, 27, 20, 31 + swing, Leather);
            p.Rect(13, 32 - swing, 16, 33 - swing, ElfBark.D); p.Rect(18, 32 + swing - 1, 21, 33, ElfBark.D);
            p.Shade(11, 14, 23, 27, t); p.Rect(16, 15, 18, 24, Leather.M); p.Rect(16, 15, 16, 24, Leather.L); p.Rect(12, 21, 22, 21, ElfBark.D); p.Rect(16, 21, 18, 21, ElfMoon.M);
            p.Rect(6, 14, 12, 16, Skin.M); p.Rect(6, 14, 12, 14, Skin.L);
            p.Shade(11, 2, 22, 12, t); p.Rect(13, 5, 20, 11, Skin.M); p.Rect(13, 5, 20, 5, Skin.L); p.Set(15, 8, ElfDark); p.Set(18, 8, ElfDark);
            p.Rect(13, 4, 14, 12, ElfHair.M); p.Rect(19, 4, 20, 12, ElfHair.D); p.Set(10, 6, Skin.M); p.Set(9, 5, Skin.L); p.Set(23, 6, Skin.M); p.Set(24, 5, Skin.L); p.Rect(16, 1, 17, 1, t.L);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai161b-elf-archer-" + frame);
        }

        // Forest Sentinel 36x40 (marksman): a silver-mailed sentinel with a team half cape and a greatbow taller than the figure; frame 1 looses a moon-tipped arrow.
        static Sprite ElfSentinel(Ramp t, int frame)
        {
            var p = new Px(36, 40); int draw = frame == 1 ? 1 : 0;
            Cloak(p, t, 14, 36, 13, 24, 10, 27);
            for (var y = 0; y <= 38; y++) { var d = (y - 19) / 19f; var x = 3 + Mathf.RoundToInt(6f * d * d); p.Set(x, y, ElfBark.M); p.Set(x + 1, y, ElfBark.L); p.Set(x + 2, y, ElfBark.D); }
            p.Rect(3, 18, 5, 20, Brass.L);
            if (draw == 0) p.Line(5, 1, 5, 37, ElfHair.L); else { p.Line(5, 1, 13, 19, ElfHair.L); p.Line(13, 19, 5, 37, ElfHair.L); p.Line(0, 19, 13, 19, ElfBark.L); p.Rect(0, 18, 1, 20, ElfGlow); }
            p.Shade(14, 31, 16, 36, Steel); p.Shade(19, 31, 21, 36, Steel); p.Rect(13, 37, 16, 38, ElfBark.D); p.Rect(19, 37, 22, 38, ElfBark.D);
            p.Shade(12, 16, 23, 31, Steel); p.Rect(12, 24, 23, 25, ElfBark.D); p.Rect(17, 24, 18, 25, ElfMoon.L); p.Rect(16, 16, 19, 23, Steel.L);
            p.Shade(10, 16, 14, 19, t); p.Shade(21, 16, 25, 19, t); // team pauldrons
            p.Rect(7, 18, 12, 20, Skin.M); p.Rect(7, 18, 12, 18, Skin.L);
            p.Shade(24, 10, 27, 24, Leather); p.Rect(25, 6, 25, 10, ElfMoon.L); p.Rect(27, 5, 27, 10, ElfMoon.L);
            ElfHead(p, t, 12, 3, 11);
            p.Finish();
            return p.ToSprite(FootPivot(40), "ai161b-elf-sentinel-" + frame);
        }

        // Grove Warden 42x50 (heavy): a big guardian in bark-plate armour with a silver antlered helm, a team mantle and tabard, a round
        // wooden shield with a team leaf and a heavy wooden maul; frame 1 swings the maul down.
        static Sprite ElfWarden(Ramp t, int frame)
        {
            var p = new Px(42, 50); int sw = frame == 1 ? 1 : 0;
            p.Shade(13, 38, 18, 46, ElfBark); p.Shade(23, 38, 28, 46, ElfBark); p.Shade(11, 45, 18, 48, Leather); p.Shade(23, 45, 30, 48, Leather);
            p.Shade(10, 18, 31, 39, ElfBark); for (var y = 22; y < 39; y += 4) p.Rect(11, y, 30, y, ElfBark.D);
            p.Shade(16, 20, 25, 40, t); p.Rect(16, 20, 25, 21, t.L); p.Rect(20, 22, 21, 40, t.D); p.Rect(10, 31, 31, 32, Steel.M); p.Rect(19, 31, 22, 32, ElfMoon.L);
            p.Shade(6, 15, 15, 23, t); p.Shade(26, 15, 35, 23, t); p.Rect(6, 15, 15, 15, Steel.L); p.Rect(26, 15, 35, 15, Steel.L); // team mantle on the shoulders
            p.Disc(7.5f, 31.5f, 7f, ElfBark.D); p.Disc(7.5f, 31.5f, 6f, ElfBark.M); p.Disc(7.5f, 31.5f, 4.2f, Steel.M);
            p.Rect(7, 28, 8, 35, t.M); p.Rect(5, 30, 10, 33, t.M); p.Rect(6, 30, 9, 30, t.L); p.Set(7, 27, t.L); // shield leaf
            p.Shade(32 - sw * 2, 22, 36 - sw * 2, 30, ElfBark); p.Rect(33 - sw * 2, 30, 35 - sw * 2, 32, Skin.M);
            if (sw == 0) { p.Shade(34, 4, 36, 31, ElfBark); p.Shade(31, 1, 40, 8, ElfBark); p.Rect(31, 4, 40, 4, Steel.L); p.Rect(31, 1, 31, 8, Steel.M); }
            else { p.Shade(30, 28, 40, 30, ElfBark); p.Shade(36, 26, 41, 38, ElfBark); p.Rect(38, 26, 38, 38, Steel.L); }
            p.Rect(14, 10, 27, 18, Skin.M); p.Rect(14, 10, 27, 10, Skin.L); p.Set(17, 13, ElfDark); p.Set(24, 13, ElfDark); p.Rect(13, 13, 14, 20, ElfHair.M); p.Rect(27, 13, 28, 20, ElfHair.D);
            p.Shade(13, 5, 28, 11, Steel); p.Rect(16, 10, 25, 10, Steel.D); p.Rect(19, 6, 22, 9, ElfMoon.L);
            p.Line(14, 5, 10, 0, ElfHair.M); p.Line(11, 2, 8, 2, ElfHair.M); p.Line(27, 5, 31, 0, ElfHair.M); p.Line(30, 2, 33, 2, ElfHair.M); // antlers
            p.Finish();
            return p.ToSprite(FootPivot(50), "ai161b-elf-warden-" + frame);
        }

        // Druid 36x40 (support): a robed druid in team colour with an antler hood and a crooked staff topped by a moon orb; frame 1 raises the
        // staff and the orb glows wider.
        static Sprite ElfDruid(Ramp t, int frame)
        {
            var p = new Px(36, 40); int up = frame == 1 ? 2 : 0;
            for (var y = 16; y <= 37; y++) { var hw = 5 + (y - 16) / 3; p.Rect(17 - hw, y, 17 + hw, y, y == 37 ? t.D : t.M); p.Set(17 - hw, y, t.L); p.Set(17 + hw, y, t.D); }
            p.Rect(16, 18, 18, 37, t.D); p.Rect(12, 25, 22, 26, Leather.M); p.Rect(16, 25, 18, 26, ElfMoon.L); ElfLeaf(p, t, 10, 28); ElfLeaf(p, t, 21, 28);
            p.Rect(9, 17, 11, 25, t.D); p.Rect(9, 25, 11, 26, Skin.M);
            p.Rect(23, 17, 26, 20, t.D); p.Rect(26, 18 - up, 28, 21 - up, Skin.M);
            p.Line(28, 37, 28, 6 - up, ElfBark.M); p.Line(29, 37, 29, 7 - up, ElfBark.D); p.Line(28, 6 - up, 26, 3 - up, ElfBark.M); p.Line(29, 6 - up, 31, 3 - up, ElfBark.M);
            p.Disc(28.5f, 2.5f - up, up > 0 ? 2.8f : 2.2f, ElfMoon.M); p.Set(28, 2 - up, ElfGlow); p.Set(27, 1 - up, ElfGlow);
            if (up > 0) { p.Set(24, 0, ElfGlow); p.Set(33, 1, ElfGlow); p.Set(32, 5, ElfGlow); }
            p.Shade(11, 5, 23, 17, t); p.Rect(13, 9, 21, 15, Skin.M); p.Rect(13, 9, 21, 9, Skin.L); p.Set(15, 12, ElfDark); p.Set(19, 12, ElfDark);
            p.Rect(13, 8, 14, 16, ElfHair.L); p.Rect(20, 8, 21, 16, ElfHair.M);
            p.Line(13, 5, 9, 0, ElfBark.L); p.Line(10, 2, 8, 3, ElfBark.L); p.Line(21, 5, 25, 0, ElfBark.L); p.Line(24, 2, 26, 3, ElfBark.L); // antler hood
            p.Finish();
            return p.ToSprite(FootPivot(40), "ai161b-elf-druid-" + frame);
        }

        // Faelar Swiftwind 46x56 (Vanguard hero): a blademaster in a long tapered team cloak, silver scale armour, flowing hair under a gold
        // leaf crown and two long curved swords; frame 1 crosses them in a sweep. Gold hero glow on the head and feet rows.
        static Sprite ElfFaelar(Ramp t, int frame)
        {
            var p = new Px(46, 56); int sw = frame == 1 ? 1 : 0;
            Cloak(p, t, 17, 50, 13, 32, 6, 39);
            p.Shade(17, 42, 21, 51, Leather); p.Shade(25, 42, 29, 51, Leather); p.Shade(15, 50, 22, 53, ElfBark); p.Shade(24, 50, 31, 53, ElfBark);
            p.Shade(15, 22, 31, 43, Steel); for (var y = 25; y < 43; y += 3) p.Rect(16, y, 30, y, Steel.D); p.Rect(21, 22, 25, 43, t.M); p.Rect(21, 22, 21, 43, t.L); p.Rect(15, 35, 31, 36, Brass.M); p.Rect(22, 35, 24, 36, ElfMoon.L);
            p.Shade(10, 18, 17, 25, Steel); p.Shade(29, 18, 36, 25, Steel); p.Rect(10, 18, 17, 18, Brass.M); p.Rect(29, 18, 36, 18, Brass.M);
            if (sw == 0)
            {
                p.Rect(7, 25, 11, 29, Skin.M); p.Rect(35, 25, 39, 29, Skin.M);
                for (var i = 0; i < 20; i++) { p.Set(6 - i / 5, 25 - i, Steel.L); p.Set(7 - i / 5, 25 - i, Steel.M); } p.Rect(4, 26, 9, 27, Brass.M);
                for (var i = 0; i < 20; i++) { p.Set(40 + i / 5, 25 - i, Steel.L); p.Set(41 + i / 5, 25 - i, Steel.D); } p.Rect(37, 26, 42, 27, Brass.M);
            }
            else
            {
                p.Rect(11, 28, 18, 31, Skin.M); p.Rect(28, 28, 35, 31, Skin.M);
                p.Line(18, 30, 43, 10, Steel.L); p.Line(19, 30, 44, 11, Steel.M); p.Line(28, 30, 2, 12, Steel.L); p.Line(27, 30, 1, 13, Steel.M); p.Rect(17, 28, 19, 32, Brass.M); p.Rect(27, 28, 29, 32, Brass.M);
            }
            p.Shade(16, 6, 30, 16, ElfHair); p.Rect(16, 16, 18, 24, ElfHair.M); p.Rect(28, 16, 30, 24, ElfHair.D);
            p.Rect(18, 9, 28, 17, Skin.M); p.Rect(18, 9, 28, 9, Skin.L); p.Rect(20, 12, 21, 12, ElfDark); p.Rect(25, 12, 26, 12, ElfDark);
            p.Set(15, 11, Skin.M); p.Set(14, 10, Skin.L); p.Set(13, 9, Skin.L); p.Set(31, 11, Skin.M); p.Set(32, 10, Skin.L); p.Set(33, 9, Skin.L);
            p.Rect(16, 5, 30, 6, Brass.M); p.Rect(16, 5, 30, 5, Brass.L); for (var x = 17; x <= 29; x += 4) { p.Set(x, 4, Brass.L); p.Set(x + 1, 3, Brass.L); } p.Rect(22, 2, 24, 4, t.L); // leaf crown
            p.Glow(HeroGlow, HeadOrFeet); p.Finish();
            return p.ToSprite(FootPivot(56), "ai161b-elf-faelar-" + frame);
        }

        // Aelindra Moonwhisper 46x56 (Pathfinder hero): a moon priestess-archer in a long team cloak with a silver crescent circlet, a tall
        // white-wood bow and a quiver of moon-tipped arrows; frame 1 draws and shows a glowing arrow.
        static Sprite ElfAelindra(Ramp t, int frame)
        {
            var p = new Px(46, 56); int draw = frame == 1 ? 1 : 0;
            Cloak(p, t, 14, 51, 15, 30, 8, 37);
            p.Shade(17, 43, 21, 52, Leather); p.Shade(25, 43, 29, 52, Leather); p.Shade(15, 50, 22, 53, ElfBark); p.Shade(24, 50, 31, 53, ElfBark);
            p.Shade(15, 22, 30, 44, ElfMarble); p.Rect(15, 36, 30, 37, ElfMoon.M); p.Rect(21, 22, 24, 44, t.M); p.Rect(21, 22, 21, 44, t.L);
            p.Shade(33, 10, 37, 31, Leather); p.Rect(34, 6, 34, 10, ElfGlow); p.Rect(36, 5, 36, 10, ElfGlow);
            for (var y = 3; y <= 47; y++) { var dd = (y - 25) / 22f; var x = 10 - Mathf.RoundToInt(6f * (1f - dd * dd)); p.Set(x, y, ElfMarble.L); p.Set(x + 1, y, ElfMarble.D); if (y < 7 || y > 43) p.Set(x - 1, y, ElfMoon.M); }
            p.Line(10, 3, 10 + draw * 9, 25, ElfMoon.L); p.Line(10 + draw * 9, 25, 10, 47, ElfMoon.L);
            p.Rect(11, 24, 17, 28, Skin.M);
            if (draw == 1) { p.Rect(11, 25, 41, 25, ElfMarble.L); p.Rect(42, 24, 44, 26, ElfGlow); p.Set(45, 25, ElfGlow); }
            p.Shade(16, 6, 29, 20, ElfHair); p.Rect(16, 20, 18, 30, ElfHair.M); p.Rect(27, 20, 29, 30, ElfHair.D);
            p.Rect(18, 9, 27, 17, Skin.M); p.Rect(18, 9, 27, 9, Skin.L); p.Rect(20, 12, 21, 12, ElfDark); p.Rect(24, 12, 25, 12, ElfDark);
            p.Set(15, 11, Skin.M); p.Set(14, 10, Skin.L); p.Set(30, 11, Skin.M); p.Set(31, 10, Skin.L);
            p.Rect(17, 7, 28, 7, ElfMarble.L); p.Line(20, 3, 22, 6, ElfMoon.L); p.Line(25, 3, 23, 6, ElfMoon.L); p.Rect(22, 5, 23, 6, ElfGlow); // crescent circlet
            p.Glow(HeroGlow, HeadOrFeet); p.Finish();
            return p.ToSprite(FootPivot(56), "ai161b-elf-aelindra-" + frame);
        }

        // ---- buildings ----

        // Ancient Grove 76x64 (headquarters): a vast living tree; a hall grown into the trunk with an arched moonlit door and balcony, wide
        // roots, a team-colour canopy in three crowns with silver light and two hanging team banners.
        static Sprite ElfGrove(Ramp t)
        {
            var p = new Px(76, 64); Plinth(p, 76, 50, 63);
            for (var i = 0; i < 6; i++) { var x = 10 + i * 11; p.Line(x, 60, 38, 46, ElfBark.D); p.Line(x + 1, 60, 38, 47, ElfBark.M); } // roots
            for (var y = 18; y <= 58; y++) { var hw = 9 + (y > 46 ? (y - 46) : 0); p.Rect(38 - hw, y, 37 + hw, y, ElfBark.M); p.Set(38 - hw, y, ElfBark.L); p.Set(37 + hw, y, ElfBark.D); }
            for (var x = 31; x < 46; x += 4) p.Line(x, 20, x + 1, 44, ElfBark.D);
            p.Rect(31, 40, 44, 58, ElfDark); for (var y = 36; y < 41; y++) { var hw = 5 + (y - 36); p.Rect(38 - hw, y, 37 + hw, y, ElfDark); } // arched door
            p.Rect(33, 44, 42, 58, ElfMoon.D); p.Rect(35, 46, 40, 58, ElfMoon.M); p.Rect(37, 48, 38, 58, ElfGlow);
            p.Rect(29, 34, 46, 35, ElfMarble.M); p.Rect(29, 34, 46, 34, ElfMarble.L); for (var x = 30; x <= 45; x += 3) p.Rect(x, 30, x, 33, ElfMarble.D); p.Rect(29, 30, 46, 30, ElfMarble.L); // balcony
            p.Rect(33, 24, 36, 28, ElfGlow); p.Rect(40, 24, 43, 28, ElfGlow); p.Rect(33, 24, 36, 24, ElfMoon.M); p.Rect(40, 24, 43, 24, ElfMoon.M); // windows
            p.Line(30, 20, 16, 12, ElfBark.M); p.Line(45, 20, 60, 11, ElfBark.M); p.Line(30, 21, 16, 13, ElfBark.D); p.Line(45, 21, 60, 12, ElfBark.D);
            ElfCanopy(p, t, 16, 12, 11f); ElfCanopy(p, t, 60, 12, 11f); ElfCanopy(p, t, 38, 10, 14f);
            p.Rect(14, 22, 19, 33, t.M); p.Rect(14, 22, 14, 33, t.L); p.Rect(19, 22, 19, 33, t.D); p.Rect(15, 33, 18, 35, t.D); p.Rect(16, 26, 17, 29, ElfMoon.L); p.Rect(16, 18, 16, 22, ElfBark.D);
            p.Rect(57, 22, 62, 33, t.M); p.Rect(57, 22, 57, 33, t.L); p.Rect(62, 22, 62, 33, t.D); p.Rect(58, 33, 61, 35, t.D); p.Rect(59, 26, 60, 29, ElfMoon.L); p.Rect(59, 18, 59, 22, ElfBark.D);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161b-elf-grove");
        }

        // Blade Circle 46x40 (barracks): a ring of pale marble with two curved living-wood arches over a sparring floor, crossed blades on a
        // team banner and leaf lanterns.
        static Sprite ElfCircle(Ramp t)
        {
            var p = new Px(46, 40); Plinth(p, 46, 28, 39);
            for (var y = 26; y <= 36; y++) { var dy = (y - 31) / 5.5f; var hw = 20f * Mathf.Sqrt(Mathf.Max(0f, 1 - dy * dy)); for (var x = 0; x < 46; x++) if (Mathf.Abs(x - 22.5f) <= hw) p.Set(x, y, y < 29 ? ElfMarble.L : y > 34 ? ElfMarble.D : ElfMarble.M); }
            p.Disc(22.5f, 31f, 5f, ElfMarble.D); p.Disc(22.5f, 31f, 3.5f, ElfMoon.D); // sparring ring
            for (var i = 0; i <= 16; i++) { var a = Mathf.PI * i / 16f; int x = 22 + Mathf.RoundToInt(-17 * Mathf.Cos(a)), y = 29 - Mathf.RoundToInt(19 * Mathf.Sin(a)); p.Rect(x, y, x + 2, y + 1, ElfBark.M); p.Set(x, y, ElfBark.L); }
            for (var i = 0; i <= 12; i++) { var a = Mathf.PI * i / 12f; int x = 22 + Mathf.RoundToInt(-11 * Mathf.Cos(a)), y = 30 - Mathf.RoundToInt(13 * Mathf.Sin(a)); p.Rect(x, y, x + 1, y + 1, ElfBark.D); }
            ElfLeaf(p, t, 5, 9); ElfLeaf(p, t, 37, 9); ElfLeaf(p, t, 14, 3); ElfLeaf(p, t, 28, 3); ElfLeaf(p, t, 21, 8);
            p.Rect(18, 14, 27, 25, t.M); p.Rect(18, 14, 27, 14, t.L); p.Rect(18, 14, 18, 25, t.L); p.Rect(27, 14, 27, 25, t.D); for (var x = 18; x <= 27; x += 3) p.Set(x, 26, t.D); // banner
            p.Line(19, 16, 26, 23, Steel.L); p.Line(26, 16, 19, 23, Steel.L); p.Rect(22, 19, 23, 20, Brass.M);
            p.Rect(5, 22, 6, 30, ElfBark.D); p.Disc(5.5f, 21f, 1.8f, ElfGlow); p.Rect(39, 22, 40, 30, ElfBark.D); p.Disc(39.5f, 21f, 1.8f, ElfGlow);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161b-elf-circle");
        }

        // Ranger Lodge 46x44 (range): a treehouse lodge on living-wood stilts under a curved team leaf roof, a ladder, and a straw target with a
        // moon-blue centre on the right.
        static Sprite ElfLodge(Ramp t)
        {
            var p = new Px(46, 44); Plinth(p, 46, 33, 43);
            p.Shade(7, 24, 9, 40, ElfBark); p.Shade(24, 24, 26, 40, ElfBark); p.Line(10, 40, 23, 28, ElfBark.D);
            for (var y = 26; y <= 40; y += 3) p.Rect(14, y, 18, y, ElfBark.L); p.Rect(14, 26, 14, 40, ElfBark.D); p.Rect(18, 26, 18, 40, ElfBark.D); // ladder
            p.Shade(4, 14, 29, 24, ElfBark); for (var x = 8; x < 29; x += 4) p.Rect(x, 15, x, 23, ElfBark.D); p.Rect(12, 17, 20, 23, ElfDark); p.Rect(14, 18, 18, 23, ElfMoon.D);
            p.Rect(2, 24, 31, 25, ElfMarble.M); p.Rect(2, 24, 31, 24, ElfMarble.L);
            for (var r = 0; r < 10; r++) { var y = 4 + r; var hw = 3 + Mathf.RoundToInt(1.6f * r) - (r > 7 ? 1 : 0); for (var x = 17 - hw; x <= 16 + hw; x++) p.Set(x, y, x == 17 - hw ? t.L : ((x + r) % 4 == 0) ? t.D : t.M); }
            p.Rect(0, 13, 33, 14, t.D); p.Rect(0, 13, 33, 13, t.M); p.Set(0, 12, t.L); p.Set(33, 12, t.L); ElfLeaf(p, t, 15, 0);
            p.Rect(35, 28, 36, 40, ElfBark.M); p.Rect(41, 28, 42, 40, ElfBark.M); p.Rect(33, 39, 44, 40, ElfBark.D);
            p.Disc(38.5f, 22.5f, 7.5f, ElfBark.D); p.Disc(38.5f, 22.5f, 6.5f, new Color32(214, 190, 120, 255)); p.Disc(38.5f, 22.5f, 4.5f, new Color32(238, 232, 214, 255));
            p.Disc(38.5f, 22.5f, 2.8f, ElfMoon.M); p.Disc(38.5f, 22.5f, 1.2f, ElfGlow); p.Line(31, 18, 37, 22, ElfBark.L); p.Set(30, 17, t.L);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, 24f / 44f), "ai161b-elf-lodge");
        }

        // Sacred Tree 46x40 (farm): a broad round-crowned tree in team leaves with glowing moon fruit, a ring of white stones and a small
        // tended garden of seedlings at its roots.
        static Sprite ElfSacredTree(Ramp t)
        {
            var p = new Px(46, 40); Plinth(p, 46, 29, 39);
            p.Rect(3, 31, 42, 36, Dirt.M); p.Rect(3, 31, 42, 31, Dirt.L); for (var x = 5; x < 42; x += 4) ElfLeaf(p, t, x, 31);
            p.Shade(19, 14, 26, 33, ElfBark); p.Line(19, 33, 14, 36, ElfBark.D); p.Line(26, 33, 31, 36, ElfBark.D); p.Rect(21, 18, 21, 30, ElfBark.D);
            p.Line(20, 18, 11, 12, ElfBark.M); p.Line(25, 18, 34, 11, ElfBark.M);
            ElfCanopy(p, t, 12, 12, 9f); ElfCanopy(p, t, 34, 12, 9f); ElfCanopy(p, t, 23, 9, 11f);
            foreach (var (x, y) in new[] { (10, 13), (18, 6), (28, 10), (35, 14), (23, 14), (14, 8), (32, 6) }) { p.Set(x, y, ElfGlow); p.Set(x + 1, y, ElfMoon.M); p.Set(x, y + 1, ElfMoon.M); }
            foreach (var x in new[] { 4, 10, 36, 41 }) { p.Rect(x, 34, x + 2, 36, ElfMarble.M); p.Rect(x, 34, x + 2, 34, ElfMarble.L); }
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161b-elf-tree");
        }

        // Leafweave Atelier 44x40 (smithy): a curved-roof workshop of pale wood under a team leaf roof, a round moon window, a weaving loom with
        // team cloth on the left and a silver anvil-stone on the right.
        static Sprite ElfAtelier(Ramp t)
        {
            var p = new Px(44, 40); Plinth(p, 44, 30, 39);
            p.Shade(8, 18, 34, 36, ElfBark); for (var x = 12; x < 34; x += 4) p.Rect(x, 19, x, 36, ElfBark.D);
            p.Rect(16, 26, 25, 36, ElfDark); p.Rect(17, 28, 24, 36, ElfMoon.D); p.Rect(19, 30, 22, 36, ElfMoon.M); p.Rect(15, 25, 26, 25, ElfMarble.L);
            p.Disc(29.5f, 23.5f, 3f, ElfMarble.M); p.Disc(29.5f, 23.5f, 2f, ElfGlow);
            for (var r = 0; r < 11; r++) { var y = 6 + r; var hw = 4 + Mathf.RoundToInt(15f * Mathf.Sin(Mathf.PI * .5f * (r + 1) / 11f)); for (var x = 21 - hw; x <= 21 + hw; x++) p.Set(x, y, x == 21 - hw ? t.L : ((x - r) % 5 == 0) ? t.D : t.M); }
            p.Rect(4, 17, 39, 18, t.D); p.Rect(4, 17, 39, 17, t.M); p.Line(21, 0, 21, 6, ElfBark.D); ElfLeaf(p, t, 20, 0);
            p.Rect(1, 22, 2, 36, ElfBark.M); p.Rect(7, 22, 8, 36, ElfBark.M); p.Rect(1, 22, 8, 22, ElfBark.L); p.Shade(2, 24, 7, 33, t); for (var y = 25; y < 33; y += 2) p.Rect(3, y, 6, y, t.L); // loom
            p.Shade(36, 31, 42, 36, ElfMarble); p.Rect(37, 29, 41, 30, Steel.L);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161b-elf-atelier");
        }

        // Living Watchtower 30x48 (tower): a tall living trunk with spiralling bark, a lookout platform of pale marble with an arrow slit glow,
        // a team leaf crown on top and a team banner.
        static Sprite ElfWatchtower(Ramp t)
        {
            var p = new Px(30, 48); Plinth(p, 30, 41, 47);
            for (var y = 16; y <= 45; y++) { var hw = 5 + (y > 40 ? y - 40 : 0); p.Rect(15 - hw, y, 14 + hw, y, ElfBark.M); p.Set(15 - hw, y, ElfBark.L); p.Set(14 + hw, y, ElfBark.D); }
            for (var y = 18; y < 44; y += 5) p.Line(10, y, 19, y + 3, ElfBark.D);
            p.Rect(13, 30, 16, 35, ElfDark); p.Rect(14, 31, 15, 35, ElfGlow);
            p.Rect(4, 13, 25, 16, ElfMarble.M); p.Rect(4, 13, 25, 13, ElfMarble.L); p.Rect(4, 16, 25, 16, ElfMarble.D); for (var x = 5; x <= 24; x += 4) p.Rect(x, 11, x + 1, 12, ElfMarble.M);
            p.Rect(13, 18, 16, 22, ElfDark); p.Rect(14, 19, 15, 22, ElfMoon.M);
            ElfCanopy(p, t, 15, 6, 7.5f);
            p.Rect(22, 17, 26, 27, t.M); p.Rect(22, 17, 22, 27, t.L); p.Rect(26, 17, 26, 27, t.D); p.Rect(23, 27, 25, 28, t.D); p.Rect(24, 20, 24, 23, ElfMoon.L);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161b-elf-watchtower");
        }

        // Moon Sanctuary 46x42 (elite): a pale marble shrine with four columns under a team-colour dome, a silver crescent moon on the spire,
        // a moonlit doorway and moon-blue pools at the steps.
        static Sprite ElfSanctuary(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41);
            p.Shade(4, 33, 41, 37, ElfMarble); p.Rect(4, 33, 41, 33, ElfMarble.L); p.Rect(1, 37, 44, 38, ElfMarble.D);
            p.Rect(2, 35, 4, 37, ElfMoon.M); p.Rect(41, 35, 43, 37, ElfMoon.M);
            p.Shade(8, 19, 37, 33, ElfMarble); p.Rect(18, 23, 27, 33, ElfDark); p.Rect(19, 25, 26, 33, ElfMoon.D); p.Rect(21, 26, 24, 33, ElfGlow);
            foreach (var x in new[] { 8, 13, 31, 36 }) { p.Rect(x, 19, x + 1, 33, ElfMarble.L); p.Rect(x + 1, 19, x + 1, 33, ElfMarble.D); }
            p.Rect(6, 17, 39, 19, ElfMarble.M); p.Rect(6, 17, 39, 17, ElfMarble.L);
            for (var y = 4; y <= 16; y++) { var dy = (16 - y) / 13f; var hw = Mathf.RoundToInt(15f * Mathf.Sqrt(Mathf.Max(0f, 1 - dy * dy))); for (var x = 22 - hw; x <= 23 + hw; x++) p.Set(x, y, x <= 22 - hw + 1 ? t.L : x >= 23 + hw - 1 ? t.D : ((x + y) % 6 == 0) ? t.L : t.M); }
            p.Rect(22, 0, 23, 4, Steel.M); p.Disc(22.5f, 1f, 3f, ElfMoon.L); p.Disc(24f, 0.5f, 2.6f, new Color32(0, 0, 0, 0));
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161b-elf-sanctuary");
        }

        // Willow Harbor 46x42 (port): a curved pale-wood pier on pilings, a boathouse with a leaf roof in team colour, a willow drooping team
        // fronds over the water and a moon lantern.
        static Sprite ElfHarbor(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41);
            for (var x = 4; x < 44; x += 8) { p.Rect(x, 33, x + 1, 41, ElfBark.D); p.Rect(x, 33, x, 41, ElfBark.M); }
            p.Shade(1, 30, 44, 35, ElfMarble); for (var x = 5; x < 44; x += 4) p.Rect(x, 31, x, 35, ElfMarble.D);
            p.Shade(4, 20, 21, 30, ElfBark); p.Rect(9, 23, 16, 30, ElfDark); p.Rect(10, 25, 15, 30, ElfMoon.D);
            for (var r = 0; r < 9; r++) { var y = 11 + r; var hw = 3 + Mathf.RoundToInt(1.3f * r); for (var x = 13 - hw; x <= 12 + hw; x++) p.Set(x, y, x == 13 - hw ? t.L : ((x + r) % 4 == 0) ? t.D : t.M); }
            p.Rect(1, 19, 24, 20, t.D); p.Rect(1, 19, 24, 19, t.M);
            p.Shade(32, 10, 35, 30, ElfBark); p.Line(33, 12, 26, 8, ElfBark.M); p.Line(34, 12, 42, 7, ElfBark.M);
            ElfCanopy(p, t, 34, 7, 8f);
            for (var x = 26; x <= 43; x += 2) { var len = 8 + ((x * 5) % 7); p.Line(x, 9, x + (x < 34 ? -1 : 1), 9 + len, (x % 4 == 0) ? t.L : t.M); } // drooping fronds
            p.Rect(40, 24, 40, 30, ElfBark.D); p.Disc(40, 23, 1.8f, ElfGlow);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161b-elf-harbor");
        }

        // Briar Wall 40x28 (wall): woven living-wood stakes bound with thorny briar vines, white thorns and a team leaf knot in the middle;
        // the same footprint and pivot as the shared Wall so the wall line ghost lines up.
        static Sprite ElfBriarWall(Ramp t)
        {
            var p = new Px(40, 28);
            p.Rect(2, 22, 38, 25, new Color32(27, 31, 26, 160));
            for (var x = 3; x <= 35; x += 4) { var top = 6 + ((x / 4) % 2) * 2; p.Shade(x, top, x + 2, 23, ElfBark); p.Set(x + 1, top - 1, ElfBark.L); }
            for (var x = 2; x <= 37; x++) { var y = 12 + Mathf.RoundToInt(2f * Mathf.Sin(x * .55f)); p.Set(x, y, ElfBark.D); p.Set(x, y + 1, ElfBark.D); if (x % 3 == 0) p.Set(x, y - 1, Bone.L); }
            for (var x = 2; x <= 37; x++) { var y = 18 + Mathf.RoundToInt(2f * Mathf.Cos(x * .5f)); p.Set(x, y, ElfBark.D); if (x % 4 == 1) p.Set(x, y + 1, Bone.L); }
            p.Rect(16, 11, 22, 17, t.M); p.Rect(16, 11, 22, 11, t.L); p.Rect(16, 11, 16, 17, t.L); p.Rect(22, 12, 22, 17, t.D); p.Rect(19, 10, 19, 18, t.D); ElfLeaf(p, t, 10, 5); ElfLeaf(p, t, 27, 5);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .43f), "ai161b-elf-wall");
        }
    }
}

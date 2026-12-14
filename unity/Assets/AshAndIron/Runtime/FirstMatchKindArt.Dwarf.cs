using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-161a: the Dwarf (Ironbound Clans) painted art, original procedural pixel art in the style of the existing kinds. Warcraft III is only a
    // style reference (readable silhouettes, one strong team colour, dark outline). The team colour is the Dwarf bronze ramp; bodies are dark iron
    // and steel so the bronze keeps a clearly different grey value (readable in grayscale). Scout, Wall, Siege Cannon and Iron Warship (AI-201) have their own
    // painters below; the Settlement and Transport Ship are the shared Entries.
    public static partial class FirstMatchKindArt
    {
        static readonly Ramp Hair = new Ramp(96, 84, 90, 62, 52, 60, 36, 30, 38);
        static readonly Color32 RuneGlow = new Color32(112, 232, 220, 255), RuneDark = new Color32(36, 120, 124, 255), Ember = new Color32(255, 150, 60, 255), EmberHot = new Color32(255, 226, 140, 255);

        static partial void RegisterDwarf(Dictionary<string, Entry> table)
        {
            const string d = "dwarf";
            table[Rules.FirstMatchRaces.Delver] = new Entry("dwdelver", Frames.Worker, d, true);
            table[Rules.FirstMatchRaces.Ironbreaker] = new Entry("dwblade", Frames.Blade, d, true);
            table[Rules.FirstMatchRaces.Hammerguard] = new Entry("dwhammer", Frames.Blade, d, true);
            table[Rules.FirstMatchRaces.Thunderer] = new Entry("dwthunder", Frames.Blade, d, true);
            table[Rules.FirstMatchRaces.RuneboltGunner] = new Entry("dwgunner", Frames.Blade, d, true);
            table[Rules.FirstMatchRaces.Stoneguard] = new Entry("dwguard", Frames.Blade, d, true);
            table[Rules.FirstMatchRaces.ThorinStoneheart] = new Entry("dwthorin", Frames.Blade, d, true);
            table[Rules.FirstMatchRaces.BrommThunderforge] = new Entry("dwbromm", Frames.Blade, d, true);
            table[Rules.FirstMatchRaces.MountainHall] = new Entry("dwhall", Frames.Static, d, true);
            table[Rules.FirstMatchRaces.IronBarracks] = new Entry("dwbarracks", Frames.Static, d, true);
            table[Rules.FirstMatchRaces.PowderHall] = new Entry("dwpowder", Frames.Static, d, true);
            table[Rules.FirstMatchRaces.DeepMine] = new Entry("dwmine", Frames.Static, d, true);
            table[Rules.FirstMatchRaces.RuneForge] = new Entry("dwforge", Frames.Static, d, true);
            table[Rules.FirstMatchRaces.StoneBastion] = new Entry("dwbastion", Frames.Static, d, true);
            table[Rules.FirstMatchRaces.Foundry] = new Entry("dwfoundry", Frames.Static, d, true);
            table[Rules.FirstMatchRaces.IronDock] = new Entry("dwdock", Frames.Static, d, true);
            // own kind ids (D-161-01); AI-201: each has its own Dwarf painter
            table[Rules.FirstMatchRaces.TunnelPathfinder] = new Entry("dwscout", Frames.Worker, d, true);
            table[Rules.FirstMatchRaces.RunestoneWall] = new Entry("dwwall", Frames.Static, d, true);
            table[Rules.FirstMatchRaces.SiegeCannon] = new Entry("dwcannon", Frames.Blade, d, true);
            table[Rules.FirstMatchRaces.IronWarship] = new Entry("dwwarship", Frames.Blade, d, true);
        }

        static partial void PaintDwarf(string stem, Ramp t, int race, int frame, ref Sprite sprite)
        {
            switch (stem)
            {
                case "dwdelver": sprite = DwDelver(t, frame); break;
                case "dwblade": sprite = DwIronbreaker(t, frame); break;
                case "dwhammer": sprite = DwHammerguard(t, frame); break;
                case "dwthunder": sprite = DwThunderer(t, frame); break;
                case "dwgunner": sprite = DwGunner(t, frame); break;
                case "dwguard": sprite = DwStoneguard(t, frame); break;
                case "dwthorin": sprite = DwThorin(t, frame); break;
                case "dwbromm": sprite = DwBromm(t, frame); break;
                case "dwhall": sprite = DwHall(t); break;
                case "dwbarracks": sprite = DwBarracks(t); break;
                case "dwpowder": sprite = DwPowder(t); break;
                case "dwmine": sprite = DwMine(t); break;
                case "dwforge": sprite = DwForge(t); break;
                case "dwbastion": sprite = DwBastion(t); break;
                case "dwfoundry": sprite = DwFoundry(t); break;
                case "dwdock": sprite = DwDock(t); break;
                case "dwscout": sprite = DwScout(t, frame); break;
                case "dwwall": sprite = DwWall(t); break;
                case "dwcannon": sprite = DwCannon(t, frame); break;
                case "dwwarship": sprite = DwWarship(t, frame); break;
            }
        }

        // A dwarf head: a steel helm (x0..x0+w-1, from y0), a skin face, a dark beard hanging `beard` rows below the face and a team crest on top.
        static void DwHead(Px p, Ramp t, int x0, int y0, int w, int beard, bool crest = true)
        {
            int x1 = x0 + w - 1;
            p.Shade(x0, y0, x1, y0 + 5, Steel); p.Rect(x0, y0 + 5, x1, y0 + 5, Steel.D);
            p.Rect(x0 + 2, y0 + 6, x1 - 2, y0 + 9, Skin.M); p.Rect(x0 + 2, y0 + 6, x1 - 2, y0 + 6, Skin.L);
            p.Set(x0 + 3, y0 + 7, Iron.D); p.Set(x1 - 3, y0 + 7, Iron.D);
            p.Shade(x0 + 1, y0 + 9, x1 - 1, y0 + 9 + beard, Hair); p.Rect(x0 + 3, y0 + 9, x1 - 3, y0 + 9, Skin.D);
            p.Rect(x0 + w / 2 - 1, y0 + 1, x0 + w / 2, y0 + 5, Steel.D); // nasal bar
            if (crest) { p.Rect(x0 + w / 2 - 3, y0 - 3, x0 + w / 2 + 2, y0 - 1, t.M); p.Rect(x0 + w / 2 - 3, y0 - 3, x0 + w / 2 - 3, y0 - 1, t.L); p.Rect(x0 + w / 2 + 2, y0 - 2, x0 + w / 2 + 2, y0 - 1, t.D); }
        }

        // Delver 34x36: a miner with a steel cap and a lamp, a team tunic, a beard and a pickaxe; frame 1 is the other stride with the pick raised.
        static Sprite DwDelver(Ramp t, int frame)
        {
            var p = new Px(34, 36); int st = frame == 1 ? 1 : 0;
            p.Shade(11, 26, 14, 32 - st, Leather); p.Shade(19, 26, 22, 31 + st, Leather);
            p.Rect(10 - st, 32 - st, 14, 34 - st, Iron.D); p.Rect(19, 31 + st, 23 + st, 33 + st, Iron.D);
            p.Shade(9, 16, 24, 27, t); p.Rect(16, 20, 16, 27, t.D); p.Rect(9, 24, 24, 25, Leather.D); p.Rect(15, 24, 18, 25, Steel.M);
            p.Rect(12, 19, 21, 23, Leather.M); p.Rect(12, 19, 21, 19, Leather.L);
            p.Shade(6, 16, 9, 22, Iron); p.Rect(6, 23, 8, 25, Skin.M);
            p.Shade(24, 16, 27, 21, Iron); p.Rect(25, 22, 27, 24, Skin.M);
            int ph = st * 3;
            p.Rect(26, 6 + ph, 27, 28 + ph, Wood.M); p.Rect(26, 6 + ph, 26, 28 + ph, Wood.L);
            p.Rect(21, 6 + ph, 32, 7 + ph, Steel.M); p.Rect(21, 6 + ph, 32, 6 + ph, Steel.L); p.Rect(21, 8 + ph, 22, 9 + ph, Steel.D); p.Rect(31, 8 + ph, 32, 9 + ph, Steel.D);
            DwHead(p, t, 10, 4, 14, 6, false);
            p.Rect(15, 1, 18, 3, Brass.M); p.Rect(16, 0, 17, 0, Brass.L); // lamp
            p.Rect(10, 8, 23, 8, t.M); p.Rect(10, 8, 10, 8, t.L); p.Rect(23, 8, 23, 8, t.D);
            p.Finish();
            return p.ToSprite(FootPivot(36), "ai161a-delver-" + frame);
        }

        // Ironbreaker 38x40: a squat mail fighter with a team shield, a one-handed axe and a horned helm; frame 1 swings the axe down.
        static Sprite DwIronbreaker(Ramp t, int frame)
        {
            var p = new Px(38, 40); int sw = frame == 1 ? 1 : 0;
            p.Shade(12, 30, 16, 36, Iron); p.Shade(21, 30, 25, 36, Iron); p.Rect(11, 36, 17, 38, Iron.D); p.Rect(20, 36, 26, 38, Iron.D);
            p.Shade(10, 17, 27, 31, Iron); p.Rect(10, 17, 27, 17, Steel.M); p.Rect(10, 27, 27, 28, Leather.D); p.Rect(17, 27, 20, 28, Brass.M);
            p.Shade(16, 19, 21, 33, t); p.Rect(18, 24, 18, 33, t.D);
            p.Shade(5, 15, 11, 21, Steel); p.Shade(26, 15, 32, 21, Steel);
            p.Disc(7, 28, 6.3f, Iron.D); p.Disc(7, 28, 5.2f, t.M); p.Disc(7, 28, 4.2f, t.L); p.Rect(3, 28, 11, 28, t.D); p.Disc(7, 28, 1.7f, Steel.M);
            if (sw == 0) { p.Rect(33, 4, 34, 30, Wood.M); p.Rect(33, 4, 33, 30, Wood.L); p.Shade(30, 4, 36, 11, Steel); p.Rect(36, 5, 37, 9, Steel.L); p.Rect(30, 4, 30, 11, Steel.L); }
            else { p.Rect(31, 12, 32, 33, Wood.M); p.Shade(28, 28, 37, 34, Steel); p.Rect(37, 29, 37, 33, Steel.L); p.Rect(31, 12, 31, 33, Wood.L); }
            p.Shade(27, 22 - sw * 2, 31, 28 - sw * 2, Steel); p.Rect(28, 29 - sw * 2, 30, 31 - sw * 2, Skin.M);
            DwHead(p, t, 12, 2, 14, 7);
            p.Rect(10, 3, 11, 5, Bone.M); p.Rect(26, 3, 27, 5, Bone.M); p.Set(10, 2, Bone.L); p.Set(27, 2, Bone.L); // horns
            p.Finish();
            return p.ToSprite(FootPivot(40), "ai161a-ironbreaker-" + frame);
        }

        // Hammerguard 38x46: a heavy guard with a long haft and a big square hammer head, a team tabard and banner; frame 1 lowers the head.
        static Sprite DwHammerguard(Ramp t, int frame)
        {
            var p = new Px(38, 46); int sw = frame == 1 ? 1 : 0;
            p.Shade(26, 8 + sw * 2, 28, 44, Wood); p.Rect(23, 3 + sw * 3, 31, 3 + sw * 3, Steel.L);
            p.Shade(22, 3 + sw * 3, 32, 10 + sw * 3, Steel); p.Rect(22, 10 + sw * 3, 32, 10 + sw * 3, Steel.D); p.Rect(26, 4 + sw * 3, 28, 9 + sw * 3, Brass.M);
            p.Pennant(29, 14, 6, 6, t);
            p.Shade(11, 34, 15, 40, Iron); p.Shade(19, 34, 23, 40, Iron); p.Rect(10, 41, 16, 44, Iron.D); p.Rect(18, 41, 24, 44, Iron.D);
            p.Shade(8, 18, 24, 35, Iron); p.Rect(8, 18, 24, 18, Steel.M); p.Shade(13, 20, 19, 36, t); p.Rect(16, 26, 16, 36, t.D); p.Rect(8, 29, 24, 30, Leather.D); p.Rect(15, 29, 17, 30, Brass.M);
            p.Shade(4, 16, 10, 23, Steel); p.Shade(22, 16, 28, 23, Steel); p.Shade(5, 24, 8, 30, Iron); p.Rect(5, 31, 8, 32, Skin.M);
            p.Shade(23, 24, 27, 28, Steel); p.Rect(24, 29, 27, 31, Skin.M);
            DwHead(p, t, 9, 6, 14, 8);
            p.Finish();
            return p.ToSprite(FootPivot(46), "ai161a-hammerguard-" + frame);
        }

        // Thunderer 38x36: a gunner with a long barrelled handgonne on the shoulder, a powder keg and a team hood plate; frame 1 fires (muzzle flash).
        static Sprite DwThunderer(Ramp t, int frame)
        {
            var p = new Px(38, 36); int fire = frame == 1 ? 1 : 0;
            p.Shade(13, 27, 16, 32, Iron); p.Shade(20, 27, 23, 32, Iron); p.Rect(12, 33, 17, 34, Iron.D); p.Rect(19, 33, 24, 34, Iron.D);
            p.Shade(11, 16, 25, 28, Leather); p.Shade(14, 17, 22, 27, t); p.Rect(18, 21, 18, 27, t.D); p.Rect(11, 24, 25, 25, Iron.D); p.Rect(17, 24, 19, 25, Brass.M);
            p.Shade(26, 17, 31, 26, Wood); p.Rect(27, 15, 30, 16, Iron.D); p.Rect(27, 18, 30, 18, Iron.D); p.Rect(28, 12, 29, 14, Brass.M); // powder keg with fuse
            p.Shade(0, 15, 24, 18, Iron); p.Rect(0, 15, 24, 15, Steel.L); p.Rect(0, 14, 2, 14, Steel.M); p.Shade(18, 17, 29, 21, Wood); p.Rect(8, 19, 12, 20, Skin.M);
            p.Rect(12, 13, 14, 14, Steel.D);
            if (fire == 1) { p.Rect(0, 11, 3, 13, EmberHot); p.Rect(0, 19, 2, 21, EmberHot); p.Rect(1, 12, 1, 12, Ember); p.Rect(0, 15, 0, 18, Ember); }
            DwHead(p, t, 14, 3, 12, 5);
            p.Finish();
            return p.ToSprite(FootPivot(36), "ai161a-thunderer-" + frame);
        }

        // Runebolt Gunner 38x36: a slimmer marksman with a long runed barrel (glowing teal runes), goggles and a team cloak; frame 1 shows the bolt.
        static Sprite DwGunner(Ramp t, int frame)
        {
            var p = new Px(38, 36); int fire = frame == 1 ? 1 : 0;
            p.Shade(14, 27, 16, 32, Iron); p.Shade(20, 27, 22, 31 + fire, Iron); p.Rect(13, 33, 17, 34, Iron.D); p.Rect(19, 32 + fire, 23, 34, Iron.D);
            p.Shade(21, 14, 30, 31, t); p.Rect(21, 14, 21, 31, t.L); p.Rect(30, 18, 30, 31, t.D); // cloak
            p.Shade(12, 16, 23, 28, Iron); p.Rect(12, 16, 23, 16, Steel.M); p.Rect(12, 24, 23, 25, Leather.D); p.Rect(17, 24, 19, 25, Brass.M); p.Rect(14, 18, 19, 22, Leather.M);
            p.Shade(0, 17, 22, 19, Steel); p.Rect(0, 17, 22, 17, Steel.L); p.Shade(16, 18, 26, 22, Wood); p.Rect(9, 19, 13, 20, Skin.M);
            for (var x = 3; x <= 19; x += 4) p.Rect(x, 17, x + 1, 18, RuneGlow); p.Rect(2, 16, 2, 16, RuneDark);
            if (fire == 1) { p.Rect(0, 14, 3, 15, RuneGlow); p.Rect(0, 20, 2, 21, RuneGlow); }
            DwHead(p, t, 14, 4, 12, 6, false);
            p.Rect(15, 9, 24, 10, RuneDark); p.Rect(17, 9, 18, 9, RuneGlow); p.Rect(22, 9, 23, 9, RuneGlow); // goggles
            p.Rect(14, 4, 25, 4, t.M); p.Rect(14, 4, 14, 4, t.L); p.Rect(25, 4, 25, 4, t.D);
            p.Finish();
            return p.ToSprite(FootPivot(36), "ai161a-gunner-" + frame);
        }

        // Stoneguard 42x48: a plate giant behind a great stone shield carved with a team rune, a short hammer and a horned great helm; frame 1 shoves the shield.
        static Sprite DwStoneguard(Ramp t, int frame)
        {
            var p = new Px(42, 48); int sw = frame == 1 ? 1 : 0;
            p.Shade(14, 38, 19, 44, Iron); p.Shade(23, 38, 28, 44, Iron); p.Rect(13, 44, 20, 47, Iron.D); p.Rect(22, 44, 29, 47, Iron.D);
            p.Shade(12, 18, 29, 39, Iron); p.Rect(12, 18, 29, 19, Steel.M); p.Rect(12, 33, 29, 34, Leather.D); p.Rect(19, 33, 22, 34, Brass.M);
            p.Shade(7, 15, 14, 22, Steel); p.Shade(27, 15, 34, 22, Steel); p.Rect(7, 15, 14, 16, Steel.L); p.Rect(27, 15, 34, 16, Steel.L);
            p.Shade(33 - sw, 20, 38 - sw, 30, Steel); p.Rect(34 - sw, 31, 37 - sw, 33, Skin.M); p.Rect(34 - sw, 6, 36 - sw, 30, Wood.M); p.Shade(32 - sw, 2, 39 - sw, 9, Steel);
            var sx = 1 + sw * 2; p.Shade(sx, 18, sx + 13, 42, Stone); p.Rect(sx, 18, sx + 13, 19, Stone.L); p.Rect(sx, 41, sx + 13, 42, Stone.D);
            p.Rect(sx + 2, 21, sx + 11, 39, Iron.D); p.Rect(sx + 3, 22, sx + 10, 38, t.M); p.Rect(sx + 3, 22, sx + 3, 38, t.L); p.Rect(sx + 10, 22, sx + 10, 38, t.D);
            p.Rect(sx + 5, 26, sx + 8, 27, RuneGlow); p.Rect(sx + 6, 26, sx + 7, 34, RuneGlow); p.Rect(sx + 5, 33, sx + 8, 33, RuneGlow);
            DwHead(p, t, 14, 3, 14, 6);
            p.Rect(11, 4, 13, 7, Bone.M); p.Rect(28, 4, 30, 7, Bone.M); p.Rect(10, 3, 11, 3, Bone.L); p.Rect(30, 3, 31, 3, Bone.L);
            p.Finish();
            return p.ToSprite(FootPivot(48), "ai161a-stoneguard-" + frame);
        }

        // Thorin Stoneheart 46x56 (Vanguard): the Dwarf king in dark plate, a gold-banded crown helm, a long braided beard, a great warhammer and a
        // tapered team cloak; gold glow on head and feet like the other heroes. Frame 1 swings the hammer.
        static Sprite DwThorin(Ramp t, int frame)
        {
            var p = new Px(46, 56); int sw = frame == 1 ? 1 : 0;
            Cloak(p, t, 17, 50, 11, 34, 5, 40);
            p.Shade(16, 42, 21, 52, Iron); p.Shade(25, 42, 30, 52, Iron); p.Rect(14, 50, 22, 53, Iron.D); p.Rect(24, 50, 32, 53, Iron.D);
            p.Shade(14, 22, 31, 44, Iron); p.Rect(14, 22, 31, 23, Steel.M); p.Rect(14, 37, 31, 38, Brass.M); p.Rect(21, 24, 24, 44, t.M); p.Rect(21, 24, 21, 44, t.L); p.Rect(24, 24, 24, 44, t.D); p.Rect(22, 36, 23, 39, Brass.L);
            p.Shade(8, 17, 17, 27, Steel); p.Shade(28, 17, 37, 27, Steel); p.Rect(8, 17, 17, 18, Brass.M); p.Rect(28, 17, 37, 18, Brass.M);
            p.Shade(7, 27, 12, 37, Iron); p.Rect(7, 38, 12, 39, Skin.M);
            p.Shade(33 - sw * 2, 25 - sw * 2, 38 - sw * 2, 33 - sw * 2, Iron); p.Rect(34 - sw * 2, 34 - sw * 2, 36 - sw * 2, 35 - sw * 2, Skin.M);
            var hx = 36 - sw * 4; p.Rect(hx, 8 + sw * 8, hx + 1, 36 - sw * 2, Wood.M); p.Rect(hx, 8 + sw * 8, hx, 36 - sw * 2, Wood.L);
            p.Shade(hx - 5, 2 + sw * 8, hx + 6, 10 + sw * 8, Steel); p.Rect(hx - 5, 10 + sw * 8, hx + 6, 10 + sw * 8, Steel.D); p.Rect(hx - 1, 4 + sw * 8, hx + 2, 8 + sw * 8, RuneGlow);
            p.Shade(15, 6, 30, 19, Steel); p.Rect(17, 12, 28, 13, HeroDark); p.Rect(22, 13, 23, 18, HeroDark);
            p.Shade(16, 14, 29, 28, Hair); p.Rect(19, 12, 26, 15, Skin.M); p.Rect(20, 13, 21, 13, Iron.D); p.Rect(24, 13, 25, 13, Iron.D); p.Rect(20, 28, 25, 30, Hair.M); p.Rect(22, 30, 23, 32, Brass.M); // beard and braid ring
            p.Rect(15, 4, 30, 6, Brass.M); p.Rect(15, 4, 30, 4, Brass.L); for (var x = 16; x <= 29; x += 3) p.Rect(x, 1, x + 1, 3, Brass.L); p.Rect(21, 0, 24, 3, t.M); p.Rect(21, 0, 21, 3, t.L);
            p.Glow(HeroGlow, HeadOrFeet); p.Finish();
            return p.ToSprite(FootPivot(56), "ai161a-thorin-" + frame);
        }

        // Bromm Thunderforge 46x56 (Pathfinder): an engineer-hero with a tall runed long-gun, a tool backpack with a team banner, goggles on a leather cap
        // and a team cloak. Frame 1 fires (rune flash at the muzzle).
        static Sprite DwBromm(Ramp t, int frame)
        {
            var p = new Px(46, 56); int fire = frame == 1 ? 1 : 0;
            Cloak(p, t, 19, 50, 14, 34, 7, 41);
            p.Shade(17, 42, 21, 52, Iron); p.Shade(25, 42, 29, 52 - fire, Iron); p.Rect(15, 50, 22, 53, Iron.D); p.Rect(24, 50 - fire, 31, 53, Iron.D);
            p.Shade(15, 24, 30, 44, Leather); p.Rect(15, 24, 30, 25, Leather.L); p.Rect(15, 37, 30, 38, Iron.D); p.Rect(21, 37, 24, 38, Brass.M); p.Shade(17, 27, 28, 36, Iron);
            p.Rect(31, 20, 40, 36, Iron.D); p.Rect(33, 17, 33, 20, Wood.D); p.Pennant(34, 14, 7, 5, t); p.Rect(33, 22, 38, 24, t.M); p.Rect(33, 22, 38, 22, t.L); // backpack and team banner
            p.Shade(11, 19, 17, 27, Steel); p.Shade(26, 19, 32, 27, Steel); p.Rect(11, 19, 32, 19, Brass.M);
            p.Shade(1, 25, 33, 28, Steel); p.Rect(1, 25, 33, 25, Steel.L); p.Shade(22, 27, 34, 32, Wood);
            for (var x = 5; x <= 29; x += 5) p.Rect(x, 26, x + 1, 27, RuneGlow); p.Rect(8, 29, 12, 30, Skin.M); p.Rect(18, 29, 21, 30, Skin.M);
            if (fire == 1) { p.Rect(0, 21, 3, 24, RuneGlow); p.Rect(0, 29, 2, 32, RuneGlow); p.Rect(1, 22, 2, 23, EmberHot); }
            p.Shade(16, 8, 29, 17, Leather); p.Rect(16, 8, 29, 8, Leather.L); p.Rect(18, 12, 27, 14, Iron.D); p.Rect(19, 12, 21, 13, RuneGlow); p.Rect(24, 12, 26, 13, RuneGlow); // goggles
            p.Rect(18, 15, 27, 17, Skin.M); p.Shade(16, 17, 29, 28, Hair); p.Rect(19, 17, 26, 18, Skin.D);
            p.Rect(15, 5, 30, 8, t.M); p.Rect(15, 5, 30, 5, t.L); p.Rect(15, 8, 30, 8, t.D); p.Rect(21, 1, 24, 4, Brass.M); p.Rect(21, 1, 24, 1, Brass.L);
            p.Glow(HeroGlow, HeadOrFeet); p.Finish();
            return p.ToSprite(FootPivot(56), "ai161a-bromm-" + frame);
        }

        // Mountain Hall 70x60 (Headquarters): a stone keep cut into the mountain, a great arched gate with an iron portcullis and rune lintel, a team
        // banner on each side, braziers and a stepped stone roof.
        static Sprite DwHall(Ramp t)
        {
            var p = new Px(70, 60); Plinth(p, 70, 48, 59); var dark = new Color32(26, 20, 28, 255);
            p.Shade(4, 14, 65, 52, Stone); for (var y = 18; y < 52; y += 5) p.Rect(4, y, 65, y, Stone.D); for (var x = 8; x < 65; x += 9) for (var y = 18; y < 52; y += 10) p.Rect(x, y, x, y + 4, Stone.D);
            p.Shade(10, 6, 59, 14, Iron); for (var x = 12; x < 58; x += 7) p.Rect(x, 3, x + 3, 6, Iron.M); p.Rect(10, 6, 59, 7, Steel.M); // battlements
            p.Shade(22, 0, 47, 8, Iron); p.Rect(22, 0, 47, 1, Steel.M);
            p.Rect(26, 24, 43, 52, Iron.D); for (var y = 24; y <= 30; y++) { var inset = (30 - y) / 2; p.Rect(26 + inset, y, 43 - inset, y, Iron.D); }
            p.Rect(28, 28, 41, 52, dark); for (var x = 29; x <= 40; x += 3) p.Rect(x, 28, x, 52, Iron.M); p.Rect(28, 38, 41, 38, Iron.M); p.Rect(28, 46, 41, 46, Iron.M);
            p.Rect(24, 18, 45, 23, t.D); p.Rect(24, 18, 45, 19, t.M); p.Rect(24, 18, 45, 18, t.L); for (var x = 27; x <= 41; x += 5) p.Rect(x, 20, x + 1, 22, RuneGlow);
            for (var s = 0; s < 2; s++) { var bx = s == 0 ? 9 : 53; p.Rect(bx, 16, bx + 7, 17, Iron.D); p.Shade(bx + 1, 18, bx + 6, 38, t); p.Rect(bx + 3, 30, bx + 4, 38, t.D); p.Rect(bx + 2, 24, bx + 5, 26, Brass.L); p.Rect(bx + 1, 39, bx + 6, 40, t.D); } // banners
            for (var s = 0; s < 2; s++) { var cx = s == 0 ? 17 : 52; p.Rect(cx, 47, cx + 1, 52, Iron.D); p.Rect(cx - 1, 45, cx + 2, 47, Iron.M); p.Rect(cx, 42, cx + 1, 44, Ember); p.Rect(cx, 43, cx, 43, EmberHot); } // braziers
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161a-hall-dwarf");
        }

        // Iron Barracks 46x40: a squat stone drill hall with an iron-banded door, a team roof band, a weapon rack with axes and a team banner on a pole.
        static Sprite DwBarracks(Ramp t)
        {
            var p = new Px(46, 40); Plinth(p, 46, 29, 39); var dark = new Color32(26, 20, 28, 255);
            p.Shade(4, 16, 41, 34, Stone); for (var y = 20; y < 34; y += 4) p.Rect(4, y, 41, y, Stone.D);
            p.Shade(2, 8, 43, 16, Iron); p.Rect(2, 8, 43, 8, Steel.M); p.Rect(2, 12, 43, 13, t.M); p.Rect(2, 12, 43, 12, t.L); p.Rect(2, 14, 43, 14, t.D);
            p.Rect(17, 22, 28, 34, dark); p.Rect(16, 21, 29, 21, Iron.M); p.Rect(16, 22, 16, 34, Iron.L); p.Rect(29, 22, 29, 34, Iron.D); p.Rect(17, 27, 28, 27, Iron.M); p.Rect(22, 22, 23, 34, Iron.D);
            p.Rect(6, 22, 6, 32, Wood.M); p.Rect(10, 22, 10, 32, Wood.M); p.Rect(5, 22, 11, 23, Steel.M); p.Rect(5, 24, 6, 25, Steel.L); p.Rect(10, 24, 11, 25, Steel.L);
            p.Disc(35, 27, 3.6f, Iron.D); p.Disc(35, 27, 2.8f, t.M); p.Set(35, 27, Steel.M);
            p.Rect(22, 0, 22, 8, Iron.D); p.Pennant(23, 1, 9, 6, t);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161a-barracks-dwarf");
        }

        // Powder Hall 46x44 (Range): a stone hall with a tall smokestack, a team slate roof, stacked powder kegs and a target stand with a runed bullseye.
        static Sprite DwPowder(Ramp t)
        {
            var p = new Px(46, 44); Plinth(p, 46, 33, 43); var dark = new Color32(26, 20, 28, 255);
            p.Shade(3, 20, 28, 38, Stone); for (var y = 24; y < 38; y += 4) p.Rect(3, y, 28, y, Stone.D);
            p.Rect(10, 27, 20, 38, dark); p.Rect(9, 26, 21, 26, Iron.M); p.Rect(9, 27, 9, 38, Iron.L); p.Rect(21, 27, 21, 38, Iron.D);
            for (var r = 0; r < 11; r++) { var y = 9 + r; var hw = 3 + Mathf.RoundToInt(1.3f * r); for (var x = 16 - hw; x <= 15 + hw; x++) p.Set(x, y, x == 16 - hw ? t.L : (r & 1) == 1 ? t.D : t.M); }
            p.Rect(1, 19, 30, 20, t.D); p.Rect(1, 19, 30, 19, t.M);
            p.Shade(22, 2, 26, 18, Iron); p.Rect(21, 1, 27, 2, Iron.D); p.Rect(23, 0, 25, 0, Hair.L);
            p.Shade(30, 28, 35, 38, Wood); p.Rect(30, 31, 35, 31, Iron.D); p.Rect(30, 35, 35, 35, Iron.D); p.Shade(33, 20, 38, 30, Wood); p.Rect(33, 23, 38, 23, Iron.D); p.Rect(33, 27, 38, 27, Iron.D);
            p.Rect(40, 24, 41, 38, Iron.D); p.Rect(34, 38, 45, 38, Iron.D);
            p.Disc(40.5f, 18.5f, 6f, Iron.D); p.Disc(40.5f, 18.5f, 5f, Steel.M); p.Disc(40.5f, 18.5f, 3.6f, t.M); p.Disc(40.5f, 18.5f, 1.8f, RuneGlow);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, 24f / 44f), "ai161a-powder-dwarf");
        }

        // Deep Mine 44x38 (Farm): a timber-framed shaft mouth in a rock face with a team banner, an ore cart on rails and a heap of ore with glints.
        static Sprite DwMine(Ramp t)
        {
            var p = new Px(44, 38); Plinth(p, 44, 27, 37); var dark = new Color32(20, 16, 22, 255);
            p.Shade(3, 8, 40, 32, Stone); for (var y = 12; y < 32; y += 5) p.Rect(3, y, 40, y, Stone.D);
            for (var y = 14; y <= 32; y++) { var hw = Mathf.Min(8, 3 + (y - 14)); p.Rect(21 - hw, y, 21 + hw, y, dark); }
            p.Rect(12, 20, 13, 32, Wood.M); p.Rect(30, 20, 31, 32, Wood.M); p.Rect(11, 18, 32, 20, Wood.M); p.Rect(11, 18, 32, 18, Wood.L); p.Rect(11, 20, 32, 20, Wood.D);
            p.Rect(14, 21, 29, 22, t.M); p.Rect(14, 21, 29, 21, t.L); p.Rect(14, 22, 29, 22, t.D);
            p.Rect(2, 33, 41, 33, Iron.M); p.Rect(2, 35, 41, 35, Iron.M); for (var x = 4; x < 41; x += 5) p.Rect(x, 33, x, 36, Wood.D);
            p.Shade(26, 26, 38, 33, Iron); p.Rect(25, 25, 39, 26, Iron.D); p.Rect(27, 24, 37, 25, Stone.D); p.Rect(29, 23, 35, 24, Stone.M); p.Set(31, 23, RuneGlow); p.Set(34, 24, RuneGlow); p.Disc(28, 35, 1.6f, Steel.M); p.Disc(37, 35, 1.6f, Steel.M);
            p.Rect(4, 2, 4, 14, Wood.D); p.Pennant(5, 2, 7, 5, t);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161a-mine-dwarf");
        }

        // Rune Forge 44x40 (Smithy): a stone forge with a glowing furnace mouth, a team awning, a tall chimney with embers, an anvil and a rune-carved lintel.
        static Sprite DwForge(Ramp t)
        {
            var p = new Px(44, 40); Plinth(p, 44, 29, 39); var dark = new Color32(26, 20, 28, 255);
            p.Shade(4, 16, 36, 35, Stone); for (var y = 20; y < 35; y += 4) p.Rect(4, y, 36, y, Stone.D);
            p.Shade(2, 10, 38, 16, Iron); p.Rect(2, 10, 38, 10, Steel.M); p.Rect(5, 14, 35, 15, t.M); p.Rect(5, 14, 35, 14, t.L); p.Rect(5, 15, 35, 15, t.D);
            p.Rect(12, 22, 26, 35, dark); p.Rect(14, 26, 24, 35, Ember); p.Rect(16, 29, 22, 35, EmberHot); p.Rect(11, 21, 27, 21, Iron.M); p.Rect(11, 22, 11, 35, Iron.L); p.Rect(27, 22, 27, 35, Iron.D);
            for (var x = 13; x <= 25; x += 4) p.Rect(x, 18, x + 1, 18, RuneGlow);
            p.Shade(30, 1, 35, 14, Iron); p.Rect(29, 0, 36, 1, Iron.D); p.Set(32, 0, Ember); p.Set(34, 0, EmberHot);
            p.Rect(36, 28, 42, 30, Iron.M); p.Rect(36, 28, 42, 28, Steel.L); p.Rect(38, 31, 40, 35, Iron.D); p.Rect(36, 36, 42, 37, Iron.D);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161a-forge-dwarf");
        }

        // Stone Bastion 32x50 (Tower): a thick round stone tower with a team band under a crenellated crown, an arrow slit, a rune lintel and a pennant.
        static Sprite DwBastion(Ramp t)
        {
            var p = new Px(32, 50); Plinth(p, 32, 42, 49); var dark = new Color32(26, 20, 28, 255);
            p.Shade(6, 14, 25, 46, Stone); for (var y = 18; y < 46; y += 4) p.Rect(6, y, 25, y, Stone.D);
            p.Shade(3, 7, 28, 14, Iron); for (var x = 3; x <= 25; x += 6) p.Rect(x, 3, x + 3, 7, Iron.M); p.Rect(3, 7, 28, 7, Steel.M);
            p.Rect(4, 15, 27, 18, t.M); p.Rect(4, 15, 27, 15, t.L); p.Rect(4, 18, 27, 18, t.D);
            p.Rect(14, 22, 17, 30, dark); p.Rect(15, 23, 16, 24, RuneDark); p.Rect(13, 38, 18, 46, dark); p.Rect(12, 37, 19, 37, Iron.M);
            p.Rect(15, 0, 15, 4, Iron.D); p.Pennant(16, 0, 7, 4, t);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161a-bastion-dwarf");
        }

        // Foundry 50x44 (Elite): a big stone works with a smoking stack, a cauldron of molten metal under a team awning, a runed cannon barrel by the gate.
        static Sprite DwFoundry(Ramp t)
        {
            var p = new Px(50, 44); Plinth(p, 50, 33, 43); var dark = new Color32(26, 20, 28, 255);
            p.Shade(3, 17, 46, 38, Stone); for (var y = 21; y < 38; y += 4) p.Rect(3, y, 46, y, Stone.D);
            p.Shade(1, 9, 48, 17, Iron); p.Rect(1, 9, 48, 9, Steel.M); p.Rect(6, 13, 43, 15, t.M); p.Rect(6, 13, 43, 13, t.L); p.Rect(6, 15, 43, 15, t.D);
            p.Rect(8, 24, 22, 38, dark); p.Rect(7, 23, 23, 23, Iron.M); p.Rect(7, 24, 7, 38, Iron.L); p.Rect(23, 24, 23, 38, Iron.D); p.Rect(10, 30, 20, 38, Ember); p.Rect(12, 33, 18, 38, EmberHot);
            p.Shade(30, 1, 36, 16, Iron); p.Rect(29, 0, 37, 1, Iron.D); p.Set(32, 0, Hair.L); p.Set(34, 0, Hair.L);
            p.Shade(28, 26, 44, 36, Iron); p.Rect(28, 26, 44, 26, Steel.M); p.Rect(30, 28, 42, 28, EmberHot); p.Rect(29, 27, 43, 27, Ember);
            p.Shade(26, 36, 47, 38, Steel); p.Rect(46, 35, 48, 38, Steel.L);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161a-foundry-dwarf");
        }

        // Iron Dock 46x42 (Port): a stone-and-iron quay on piles with a plank deck, a stone warehouse under a team roof, an iron crane with a hook and a team pennant.
        static Sprite DwDock(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41); var dark = new Color32(26, 20, 28, 255);
            for (var x = 3; x < 44; x += 9) { p.Rect(x, 33, x + 1, 41, Iron.D); p.Rect(x, 33, x, 41, Iron.M); }
            p.Shade(1, 30, 44, 36, Stone); for (var x = 5; x < 44; x += 6) p.Rect(x, 30, x, 36, Stone.D); p.Rect(1, 30, 44, 30, Stone.L);
            p.Shade(4, 19, 22, 30, Stone); for (var y = 23; y < 30; y += 3) p.Rect(4, y, 22, y, Stone.D); p.Rect(10, 23, 16, 30, dark); p.Rect(9, 22, 17, 22, Iron.M);
            for (var r = 0; r < 8; r++) { var y = 11 + r; var hw = 3 + Mathf.RoundToInt(1.2f * r); for (var x = 13 - hw; x <= 12 + hw; x++) p.Set(x, y, x == 13 - hw ? t.L : (r & 1) == 1 ? t.D : t.M); }
            p.Rect(2, 18, 24, 19, t.D); p.Rect(2, 18, 24, 18, t.M);
            p.Shade(34, 6, 36, 30, Iron); p.Rect(24, 5, 44, 6, Iron.M); p.Rect(24, 5, 44, 5, Steel.M); p.Line(35, 14, 28, 6, Iron.D); p.Line(36, 14, 43, 6, Iron.D);
            p.Rect(27, 7, 27, 19, Steel.D); p.Rect(26, 20, 28, 21, Iron.M); p.Shade(24, 22, 30, 28, Iron); p.Rect(24, 24, 30, 24, Brass.M);
            p.Rect(35, 0, 35, 5, Iron.D); p.Pennant(36, 0, 7, 4, t);
            p.Disc(41.5f, 27.5f, 2.8f, Iron.M); p.Rect(39, 26, 44, 26, Iron.D); p.Rect(39, 29, 44, 29, Iron.D);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161a-dock-dwarf");
        }

        // AI-201 Tunnel Pathfinder 34x36: a lean dwarf scout, a steel helm with a team crest, a long braided beard, a team cloak behind, a brass spyglass
        // held out and a rope coil on the belt. Frame 1 is the other stride.
        static Sprite DwScout(Ramp t, int frame)
        {
            var p = new Px(34, 36); int st = frame == 1 ? 1 : 0;
            p.Shade(12, 27, 15, 33 - st, Leather); p.Shade(19, 27, 22, 32 + st, Leather);
            p.Rect(11 - st, 33 - st, 15, 35 - st, Iron.D); p.Rect(19, 32 + st, 23 + st, 34 + st, Iron.D);
            p.Shade(5, 16, 12, 32, t); p.Rect(5, 32, 12, 32, t.D); p.Rect(12, 24, 12, 32, t.D);
            p.Shade(10, 17, 23, 28, Iron); p.Rect(10, 25, 23, 26, Leather.D); p.Rect(15, 25, 18, 26, Brass.M); p.Rect(20, 26, 22, 28, Wood.M); p.Rect(20, 27, 22, 27, Wood.D);
            p.Rect(10, 16, 23, 17, t.M); p.Rect(10, 16, 23, 16, t.L);
            p.Shade(8, 18, 10, 24, Iron); p.Rect(8, 25, 10, 26, Skin.M);
            p.Shade(24, 17, 27, 21, Iron); p.Rect(27, 18, 28, 21, Skin.M);
            p.Rect(26, 14, 33, 17, Brass.M); p.Rect(26, 14, 33, 14, Brass.L); p.Rect(32, 13, 33, 18, Brass.D); p.Set(33, 15, RuneGlow);
            DwHead(p, t, 10, 4, 14, 6);
            p.Finish();
            return p.ToSprite(FootPivot(36), "ai201-dwscout-" + frame);
        }

        // AI-201 Siege Cannon 52x38: a long dark iron cannon (thick breech, brass bands, runes, a bore) on a stout timber carriage with one iron wheel, a
        // bronze shield plate and a team banner on the trail. Frame 1 fires: the barrel recoils and the muzzle flashes.
        static Sprite DwCannon(Ramp t, int frame)
        {
            var p = new Px(52, 38); int rc = frame == 1 ? -2 : 0; var dark = new Color32(20, 16, 22, 255);
            p.Rect(6, 36, 44, 37, new Color32(24, 20, 26, 255));
            p.Shade(12, 22, 38, 29, Wood); p.Shade(4, 27, 14, 30, Wood); p.Rect(4, 29, 14, 30, Wood.D);
            p.Rect(5, 8, 5, 27, Wood.D); p.Pennant(6, 8, 10, 8, t); p.Rect(6, 8, 15, 8, t.L);
            p.Shade(6 + rc, 12, 14 + rc, 22, Iron); p.Shade(12 + rc, 13, 44 + rc, 21, Iron); p.Rect(12 + rc, 13, 44 + rc, 13, Steel.M); p.Shade(41 + rc, 11, 46 + rc, 23, Iron); p.Rect(41 + rc, 11, 46 + rc, 11, Steel.L);
            p.Rect(45 + rc, 15, 46 + rc, 19, dark); p.Rect(20 + rc, 12, 21 + rc, 22, Brass.M); p.Rect(33 + rc, 12, 34 + rc, 22, Brass.M); p.Rect(12 + rc, 10, 13 + rc, 12, Brass.M);
            for (var x = 24; x <= 30; x += 3) p.Rect(x + rc, 16, x + rc, 18, RuneGlow); p.Rect(37 + rc, 16, 38 + rc, 17, RuneGlow);
            p.Rect(22, 21, 28, 24, Iron.D);
            p.Rect(27, 22, 40, 30, Iron.D); p.Rect(28, 23, 39, 29, t.M); p.Rect(28, 23, 39, 24, t.L); p.Rect(28, 29, 39, 29, t.D); p.Rect(33, 25, 34, 28, Brass.M);
            p.Disc(24.5f, 30.5f, 6.5f, Iron.D); p.Disc(24.5f, 30.5f, 5.5f, Iron.M); p.Disc(24.5f, 30.5f, 3.4f, Iron.D); p.Disc(24.5f, 30.5f, 1.4f, Brass.M);
            p.Rect(18, 30, 31, 30, Steel.D); p.Rect(24, 24, 24, 36, Steel.D);
            if (frame == 1) { p.Rect(47 + rc, 13, 51, 21, Ember); p.Rect(48 + rc, 15, 51, 19, EmberHot); p.Rect(49, 9, 51, 11, Hair.L); }
            p.Finish();
            return p.ToSprite(FootPivot(38), "ai201-dwcannon-" + frame);
        }

        // AI-201 Iron Warship 46x32: an iron-plated hull (riveted plates, a bronze team stripe), an armoured casemate with a smokestack and a team band,
        // a steel ram and a bow cannon, a team banner at the stern. Frame 1 fires the bow cannon (recoil, flash).
        static Sprite DwWarship(Ramp t, int frame)
        {
            var p = new Px(46, 32); var foam = new Color32(196, 224, 232, 255); var dark = new Color32(20, 16, 22, 255);
            p.Rect(4, 30, 40, 31, foam); p.Rect(9, 31, 36, 31, new Color32(150, 190, 206, 255));
            for (var y = 18; y <= 29; y++) { var inset = (y - 18) * 3 / 5; for (var x = 1 + inset; x <= 41 - inset; x++) p.Set(x, y, x == 1 + inset ? Iron.L : y == 29 ? Iron.D : Iron.M); }
            for (var x = 6; x < 40; x += 6) p.Rect(x, 19, x, 28, Iron.D); for (var x = 4; x < 40; x += 3) { p.Set(x, 20, Steel.M); p.Set(x, 27, Steel.M); }
            p.Rect(2, 17, 41, 17, Steel.D); p.Rect(3, 22, 39, 24, t.M); p.Rect(3, 22, 39, 22, t.L); p.Rect(3, 24, 39, 24, t.D);
            p.Rect(41, 21, 45, 24, Steel.M); p.Rect(41, 21, 45, 21, Steel.L); p.Rect(41, 24, 45, 24, Steel.D); p.Set(45, 22, Steel.L);
            p.Rect(0, 14, 2, 17, Iron.D);
            p.Shade(11, 10, 28, 17, Iron); p.Rect(11, 10, 28, 10, Steel.M); p.Rect(11, 13, 28, 13, t.M); p.Rect(11, 13, 28, 13, t.M); p.Rect(14, 14, 15, 16, dark); p.Rect(19, 14, 20, 16, dark); p.Rect(24, 14, 25, 16, dark);
            p.Shade(24, 1, 28, 9, Iron); p.Rect(23, 0, 29, 1, Iron.D); p.Rect(24, 4, 28, 5, t.M); p.Rect(24, 4, 28, 4, t.L); p.Set(26, 0, Hair.L);
            p.Rect(5, 2, 5, 17, Wood.D); p.Pennant(6, 2, 9, 6, t);
            if (frame == 0) { p.Rect(30, 14, 38, 16, Iron.D); p.Rect(30, 14, 38, 14, Steel.M); p.Rect(37, 13, 39, 17, Iron.M); }
            else { p.Rect(28, 14, 36, 16, Iron.D); p.Rect(28, 14, 36, 14, Steel.M); p.Rect(35, 13, 37, 17, Iron.M); p.Rect(38, 12, 43, 18, Ember); p.Rect(39, 13, 43, 17, EmberHot); }
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai201-dwwarship-" + frame);
        }

        // AI-201 Runestone Wall 40x28: dark quarried blocks with a glowing teal rune cut into the face of each, runed merlons and a bronze plaque in an
        // iron frame at the centre.
        static Sprite DwWall(Ramp t)
        {
            var p = new Px(40, 28); var mortar = new Color32(30, 28, 36, 255);
            p.Rect(2, 22, 38, 25, new Color32(27, 31, 26, 160));
            p.Rect(3, 12, 36, 23, mortar);
            for (int row = 0; row < 3; row++)
                for (int x = 3 - (row & 1) * 4; x < 36; x += 8)
                {
                    int left = Mathf.Max(3, x), right = Mathf.Min(35, x + 6), y = 12 + row * 4;
                    p.Rect(left, y, right, y + 2, ((x + row) & 1) == 0 ? Stone.D : Iron.M); p.Rect(left, y, right, y, ((x + row) & 1) == 0 ? Stone.M : Iron.L);
                    if (right - left >= 6) { var gx = left + 2; var k = (x / 8 + row) % 3; if (k == 0) { p.Rect(gx, y + 1, gx + 2, y + 1, RuneGlow); p.Set(gx + 1, y + 2, RuneGlow); } else if (k == 1) { p.Set(gx, y + 1, RuneGlow); p.Set(gx + 2, y + 1, RuneGlow); p.Rect(gx + 1, y + 1, gx + 1, y + 2, RuneGlow); } else { p.Rect(gx, y + 2, gx + 2, y + 2, RuneGlow); p.Set(gx + 1, y + 1, RuneGlow); } }
                }
            p.Rect(2, 10, 36, 12, Iron.D); p.Rect(2, 9, 36, 10, Iron.L);
            for (int x = 3; x <= 30; x += 9)
            {
                p.Rect(x, 6, x + 5, 10, Stone.D); p.Rect(x, 5, x + 5, 6, Stone.M); p.Rect(x + 5, 7, x + 6, 10, Iron.D); p.Rect(x + 2, 7, x + 3, 8, RuneGlow);
            }
            p.Rect(16, 11, 23, 19, Iron.D); p.Rect(17, 12, 22, 18, t.M); p.Rect(17, 12, 22, 13, t.L); p.Rect(17, 18, 22, 18, t.D); p.Rect(19, 15, 20, 16, RuneGlow);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .43f), "ai201-dwwall");
        }
    }
}

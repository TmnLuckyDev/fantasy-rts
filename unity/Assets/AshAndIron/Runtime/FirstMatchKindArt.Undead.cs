using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-161c: the Undead (Hollow Legion) art, original procedural pixel art in the house style (1 px dark outline, three-tone ramps, team colour
    // on cloth). WC3 only as a readability reference: bone-white skeletons, sickly flesh, violet cloth (the Undead team ramp), a soul-green glow
    // in eyes and on casters. Every sprite carries a large team-colour area (robes, tabards, banners) so it reads in grayscale by value too.
    // AI-202: Grave Wisp, Bone Catapult and Dread Warship have their own painters (a spectral wisp, a bone catapult, a ghost ship) instead of the shared stems.
    public static partial class FirstMatchKindArt
    {
        static readonly Ramp Rot = new Ramp(172, 184, 150, 126, 140, 108, 80, 92, 70), Basalt = new Ramp(122, 114, 134, 84, 78, 98, 52, 48, 64);
        static readonly Color32 Soul = new Color32(150, 255, 190, 255), SoulD = new Color32(70, 200, 140, 255), Void = new Color32(26, 20, 32, 255);

        static partial void RegisterUndead(Dictionary<string, Entry> table)
        {
            const string U = FirstMatchRaces.Undead;
            table[FirstMatchRaces.Thrall] = new Entry("ud-thrall", Frames.Worker, U, true);
            table[FirstMatchRaces.SkeletonWarrior] = new Entry("ud-skeleton", Frames.Blade, U, true);
            table[FirstMatchRaces.Ghoul] = new Entry("ud-ghoul", Frames.Blade, U, true);
            table[FirstMatchRaces.BoneArcher] = new Entry("ud-bonearcher", Frames.Blade, U, true);
            table[FirstMatchRaces.GraveMarksman] = new Entry("ud-marksman", Frames.Blade, U, true);
            table[FirstMatchRaces.Abomination] = new Entry("ud-abomination", Frames.Blade, U, true);
            table[FirstMatchRaces.Necromancer] = new Entry("ud-necromancer", Frames.Blade, U, true);
            table[FirstMatchRaces.Vorrak] = new Entry("ud-vorrak", Frames.Blade, U, true);
            table[FirstMatchRaces.Malachar] = new Entry("ud-malachar", Frames.Blade, U, true);
            table[FirstMatchRaces.GraveWisp] = new Entry("ud-wisp", Frames.Worker, U, true);
            table[FirstMatchRaces.BoneCatapult] = new Entry("ud-catapult", Frames.Blade, U, true);
            table[FirstMatchRaces.DreadWarship] = new Entry("ud-warship", Frames.Blade, U, true);
            table[FirstMatchRaces.Necropolis] = new Entry("ud-necropolis", Frames.Static, U, true);
            table[FirstMatchRaces.Crypt] = new Entry("ud-crypt", Frames.Static, U, true);
            table[FirstMatchRaces.BoneArsenal] = new Entry("ud-arsenal", Frames.Static, U, true);
            table[FirstMatchRaces.Graveyard] = new Entry("ud-graveyard", Frames.Static, U, true);
            table[FirstMatchRaces.DarkSanctum] = new Entry("ud-sanctum", Frames.Static, U, true);
            table[FirstMatchRaces.BoneSpire] = new Entry("ud-spire", Frames.Static, U, true);
            table[FirstMatchRaces.OssuaryWall] = new Entry("ud-ossuary", Frames.Static, U, true);
            table[FirstMatchRaces.Fleshworks] = new Entry("ud-fleshworks", Frames.Static, U, true);
            table[FirstMatchRaces.DrownedPier] = new Entry("ud-pier", Frames.Static, U, true);
        }

        // The painted Undead stems, for the art fixture and the preview sheet.
        public static readonly string[] UndeadStems = { "ud-thrall", "ud-skeleton", "ud-ghoul", "ud-bonearcher", "ud-marksman", "ud-abomination", "ud-necromancer", "ud-vorrak", "ud-malachar",
            "ud-wisp", "ud-catapult", "ud-warship", "ud-necropolis", "ud-crypt", "ud-arsenal", "ud-graveyard", "ud-sanctum", "ud-spire", "ud-ossuary", "ud-fleshworks", "ud-pier" };

        static partial void PaintUndead(string stem, Ramp t, int race, int frame, ref Sprite sprite)
        {
            switch (stem)
            {
                case "ud-thrall": sprite = Thrall(t, frame); break;
                case "ud-skeleton": sprite = Skeleton(t, frame); break;
                case "ud-ghoul": sprite = GhoulArt(t, frame); break;
                case "ud-bonearcher": sprite = BoneArcherArt(t, frame); break;
                case "ud-marksman": sprite = GraveMarksmanArt(t, frame); break;
                case "ud-abomination": sprite = AbominationArt(t, frame); break;
                case "ud-necromancer": sprite = NecromancerArt(t, frame); break;
                case "ud-vorrak": sprite = VorrakArt(t, frame); break;
                case "ud-malachar": sprite = MalacharArt(t, frame); break;
                case "ud-wisp": sprite = WispArt(t, frame); break;
                case "ud-catapult": sprite = CatapultArt(t, frame); break;
                case "ud-warship": sprite = GhostShipArt(t, frame); break;
                case "ud-necropolis": sprite = NecropolisArt(t); break;
                case "ud-crypt": sprite = CryptArt(t); break;
                case "ud-arsenal": sprite = ArsenalArt(t); break;
                case "ud-graveyard": sprite = GraveyardArt(t); break;
                case "ud-sanctum": sprite = SanctumArt(t); break;
                case "ud-spire": sprite = SpireArt(t); break;
                case "ud-ossuary": sprite = OssuaryArt(t); break;
                case "ud-fleshworks": sprite = FleshworksArt(t); break;
                case "ud-pier": sprite = PierArt(t); break;
            }
        }

        static void Skull(Px p, int x, int y) // 7x7 skull, top-left (x, y), soul-green eyes
        {
            p.Shade(x, y, x + 6, y + 5, Bone); p.Rect(x + 1, y + 6, x + 5, y + 6, Bone.D);
            p.Rect(x + 1, y + 2, x + 2, y + 3, Void); p.Rect(x + 4, y + 2, x + 5, y + 3, Void); p.Set(x + 1, y + 2, Soul); p.Set(x + 4, y + 2, Soul);
            p.Set(x + 3, y + 4, Void); p.Set(x + 2, y + 6, Void); p.Set(x + 4, y + 6, Void);
        }

        static void Ribs(Px p, int x0, int y0, int x1, int y1) { p.Rect(x0, y0, x1, y1, Void); for (var y = y0; y <= y1; y += 2) p.Rect(x0, y, x1, y, Bone.M); p.Rect((x0 + x1) / 2, y0 - 1, (x0 + x1) / 2, y1 + 1, Bone.L); }

        // Thrall 36x35 (worker): a hunched grey labourer in a team hood and rag robe with a rope belt, empty hands (the gather overlay supplies the tool). Walk frames.
        static Sprite Thrall(Ramp t, int frame)
        {
            var p = new Px(36, 35); int st = frame == 0 ? 1 : 0;
            p.Shade(12, 26, 14, 31 - st, Rot); p.Shade(18, 26, 20, 30 + st, Rot); p.Rect(11 - st, 31 - st, 14, 33 - st, Leather.D); p.Rect(18, 30 + st, 21 + st, 32 + st, Leather.D);
            p.Shade(10, 14, 22, 28, t); p.Rect(16, 18, 16, 28, t.D); p.Rect(10, 21, 22, 21, Leather.M); p.Rect(10, 27, 22, 28, t.D);
            p.Shade(10, 5, 21, 14, t); p.Rect(13, 8, 19, 13, Rot.M); p.Rect(13, 8, 19, 8, Rot.D); p.Set(14, 10, Soul); p.Set(18, 10, Soul); p.Rect(15, 12, 17, 12, Void);
            p.Shade(22, 15, 24, 21, Rot); p.Rect(23, 21, 25, 22, Rot.D);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai161c-thrall-" + frame);
        }

        // Skeleton Warrior 36x35 (blade): bare bone limbs and ribs, a team tabard and round team shield, a notched sword (frame 1 swings it).
        static Sprite Skeleton(Ramp t, int frame)
        {
            var p = new Px(36, 35); int sw = frame == 1 ? 1 : 0;
            p.Rect(13, 26, 14, 32, Bone.M); p.Rect(18, 26, 19, 32, Bone.M); p.Rect(12, 33, 15, 34, Bone.D); p.Rect(18, 33, 21, 34, Bone.D);
            Ribs(p, 12, 13, 20, 18); p.Shade(12, 19, 20, 28, t); p.Rect(16, 19, 16, 28, t.D); p.Rect(12, 19, 20, 19, Iron.M);
            p.Rect(21, 14, 22, 21, Bone.M); p.Rect(10, 14, 11, 21, Bone.M);
            p.Shade(4, 15, 11, 25, t); p.Rect(4, 15, 11, 15, Iron.M); p.Rect(4, 25, 11, 25, Iron.D); p.Rect(7, 19, 8, 21, Bone.L);
            if (sw == 0) { p.Rect(23, 4, 24, 20, Steel.M); p.Rect(23, 4, 23, 20, Steel.L); p.Set(24, 9, Void); p.Rect(21, 20, 26, 21, Iron.M); }
            else { p.Line(22, 20, 32, 9, Steel.L); p.Line(23, 20, 33, 9, Steel.D); p.Line(24, 20, 33, 10, Steel.M); p.Rect(21, 19, 23, 22, Iron.M); }
            Skull(p, 13, 4); p.Rect(12, 3, 20, 4, Iron.D); p.Rect(15, 1, 17, 3, t.M);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai161c-skeleton-" + frame);
        }

        // Ghoul 36x40 (polearm role): a hunched, long-armed flesh-eater low to the ground, a team loincloth and shoulder rag, long bone claws.
        // Frame 1 lunges the claws forward.
        static Sprite GhoulArt(Ramp t, int frame)
        {
            var p = new Px(36, 40); int l = frame == 1 ? 3 : 0;
            p.Shade(9, 30, 13, 37, Rot); p.Shade(20, 30, 24, 37, Rot); p.Rect(7, 38, 13, 39, Rot.D); p.Rect(20, 38, 26, 39, Rot.D);
            p.Shade(7, 15, 26, 30, Rot); for (var x = 9; x <= 23; x += 3) p.Rect(x, 14, x + 1, 15, Bone.M);
            p.Shade(9, 25, 24, 33, t); p.Rect(16, 26, 17, 33, t.D); p.Rect(9, 25, 24, 25, Leather.M);
            p.Shade(16, 15, 26, 21, t); p.Rect(16, 15, 26, 15, t.L);
            p.Shade(23, 12, 31, 21, Rot); p.Rect(25, 17, 31, 19, Void); for (var x = 25; x <= 31; x += 2) p.Set(x, 17, Bone.L); p.Set(28, 14, Soul); p.Set(29, 14, Soul);
            p.Shade(3, 18 - l, 8, 27 - l, Rot); p.Line(2, 27 - l, 0, 31 - l, Bone.L); p.Line(4, 28 - l, 3, 32 - l, Bone.L); p.Line(6, 28 - l, 6, 32 - l, Bone.L);
            p.Shade(27 + l, 22, 32 + l, 26, Rot); p.Line(33 + l, 23, 35, 21 - l, Bone.L); p.Line(33 + l, 25, 35, 25, Bone.L); p.Line(33 + l, 26, 35, 28, Bone.L);
            p.Finish();
            return p.ToSprite(FootPivot(40), "ai161c-ghoul-" + frame);
        }

        // Bone Archer 36x35 (ranged): a skeleton in a team hood and cape with a curved bone bow, a quiver on the back. Frame 1 draws the string.
        static Sprite BoneArcherArt(Ramp t, int frame)
        {
            var p = new Px(36, 35); int d = frame == 1 ? 1 : 0;
            p.Shade(11, 11, 23, 30, t); p.Rect(17, 14, 17, 30, t.D);
            p.Rect(13, 26, 14, 32, Bone.M); p.Rect(19, 26, 20, 32, Bone.M); p.Rect(12, 33, 15, 34, Bone.D); p.Rect(19, 33, 22, 34, Bone.D);
            Ribs(p, 13, 14, 20, 21); p.Rect(13, 22, 20, 23, Bone.D);
            p.Shade(23, 9, 26, 21, Leather); p.Rect(23, 6, 26, 8, Bone.L);
            Skull(p, 13, 5); p.Shade(12, 2, 21, 6, t); p.Rect(11, 5, 12, 10, t.D); p.Rect(21, 5, 22, 10, t.D);
            for (var y = 4; y <= 30; y++) { var k = (y - 17) / 13f; var x = 3 + Mathf.RoundToInt(4.5f * k * k); p.Set(x, y, Bone.M); p.Set(x + 1, y, Bone.D); }
            var str = new Color32(220, 214, 200, 255); p.Line(4, 5, 7 + d * 4, 17, str); p.Line(7 + d * 4, 17, 4, 29, str);
            p.Rect(8, 16, 12, 17, Bone.M); if (d == 1) { p.Rect(5, 17, 18, 17, Wood.L); p.Rect(3, 16, 4, 18, Steel.L); }
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai161c-bonearcher-" + frame);
        }

        // Grave Marksman 36x35 (marksman): a tall cowled shade in a full-length team cloak, a heavy bone crossbow held level (frame 1 recoils).
        static Sprite GraveMarksmanArt(Ramp t, int frame)
        {
            var p = new Px(36, 35); int r = frame == 1 ? 1 : 0;
            for (var y = 10; y <= 31; y++) { var hw = 5 + (y - 10) / 4; p.Rect(16 - hw, y, 16 + hw, y, y == 31 ? t.D : t.M); p.Set(16 - hw, y, t.L); p.Set(16 + hw, y, t.D); }
            p.Rect(16, 14, 16, 31, t.D); p.Rect(12, 32, 14, 34, Bone.D); p.Rect(18, 32, 20, 34, Bone.D);
            p.Shade(10, 2, 22, 12, t); p.Rect(13, 6, 19, 11, Void); p.Rect(14, 8, 15, 8, Soul); p.Rect(17, 8, 18, 8, Soul);
            p.Rect(9 - r, 17, 30 - r, 18, Wood.M); p.Rect(9 - r, 17, 30 - r, 17, Wood.L); p.Rect(29 - r, 11, 30 - r, 24, Bone.M); p.Rect(29 - r, 11, 29 - r, 24, Bone.L);
            var str = new Color32(220, 214, 200, 255); p.Line(29 - r, 11, 24 - r, 17, str); p.Line(24 - r, 18, 29 - r, 24, str);
            p.Rect(12, 18, 14, 20, Bone.M); p.Rect(22, 18, 24, 20, Bone.M); p.Rect(31 - r, 17, 33 - r, 18, Steel.L);
            p.Finish();
            return p.ToSprite(FootPivot(35), "ai161c-marksman-" + frame);
        }

        // Abomination 46x50 (heavy): a bloated stitched hulk with a small sunken head, a chain hook in the left hand and a cleaver in the right
        // (frame 1 raises the cleaver), a team-colour butcher's apron.
        static Sprite AbominationArt(Ramp t, int frame)
        {
            var p = new Px(46, 50); int up = frame == 1 ? 1 : 0;
            p.Shade(11, 40, 19, 49, Rot); p.Shade(26, 40, 34, 49, Rot); p.Rect(10, 47, 20, 49, Rot.D); p.Rect(25, 47, 35, 49, Rot.D);
            p.Disc(22.5f, 28f, 14f, Rot.M); p.Disc(19f, 24f, 8f, Rot.L); p.Disc(27f, 33f, 8f, Rot.D); p.Disc(23f, 29f, 5f, Rot.M);
            p.Line(13, 20, 31, 37, Void); for (var i = 0; i < 6; i++) { var x = 15 + i * 3; var y = 22 + i * 3; p.Line(x - 1, y + 1, x + 1, y - 1, Bone.L); }
            p.Shade(13, 32, 32, 44, t); p.Rect(13, 32, 32, 32, t.L); p.Rect(22, 33, 23, 44, t.D); p.Rect(10, 31, 35, 31, Iron.M); for (var x = 11; x < 35; x += 3) p.Set(x, 30, Iron.L);
            p.Shade(2, 17, 9, 31, Rot); p.Rect(4, 32, 5, 38, Iron.M); p.Line(5, 38, 9, 42, Steel.M); p.Line(9, 42, 10, 39, Steel.M);
            p.Shade(36, 16 - up * 5, 43, 30 - up * 5, Rot); p.Shade(35, 3 - up * 3, 45, 13 - up * 5, Steel); p.Rect(35, 13 - up * 5, 45, 13 - up * 5, Steel.D); p.Rect(38, 14 - up * 5, 40, 17 - up * 5, Wood.D);
            p.Shade(17, 6, 28, 16, Rot); p.Set(20, 10, Soul); p.Set(25, 10, Soul); p.Rect(20, 13, 25, 14, Void); p.Rect(21, 13, 24, 13, Bone.L);
            p.Finish();
            return p.ToSprite(FootPivot(50), "ai161c-abomination-" + frame);
        }

        // Necromancer 36x44 (support): a robed caster in a tapered team robe and deep hood, a dark staff crowned with a skull and a soul-green
        // flame (frame 1 flares it).
        static Sprite NecromancerArt(Ramp t, int frame)
        {
            var p = new Px(36, 44); int f = frame == 1 ? 1 : 0;
            for (var y = 14; y <= 41; y++) { var hw = 4 + (y - 14) / 3; p.Rect(16 - hw, y, 16 + hw, y, y >= 40 ? t.D : t.M); p.Set(16 - hw, y, t.L); p.Set(16 + hw, y, t.D); }
            p.Rect(15, 18, 17, 41, Void); p.Rect(16, 18, 16, 41, t.D); p.Rect(9, 27, 23, 27, Bone.M); p.Rect(15, 27, 17, 29, Bone.L);
            p.Shade(9, 3, 23, 15, t); p.Rect(12, 7, 20, 14, Void); p.Rect(13, 9, 14, 10, Soul); p.Rect(18, 9, 19, 10, Soul); p.Rect(11, 3, 21, 3, t.L);
            p.Rect(27, 9, 28, 42, Iron.M); p.Rect(27, 9, 27, 42, Iron.L); p.Rect(24, 22, 27, 24, Bone.M);
            Skull(p, 24, 3); p.Rect(26, 1 - f, 26, 2, Soul); p.Set(25, 2 - f, SoulD); p.Set(30, 2, SoulD);
            if (f == 1) { p.Set(23, 4, Soul); p.Set(31, 4, Soul); p.Set(23, 7, SoulD); p.Set(31, 7, SoulD); p.Rect(29, 0, 29, 1, Soul); }
            p.Finish();
            return p.ToSprite(FootPivot(44), "ai161c-necromancer-" + frame);
        }

        // Vorrak the Deathlord 46x56 (Vanguard hero): a death knight in black iron plate and a long tapered team cape, a horned helm with soul-green
        // eyes and a long runeblade with a green edge (frame 1 sweeps it). Gold hero glow at head and feet.
        static Sprite VorrakArt(Ramp t, int frame)
        {
            var p = new Px(46, 56); int sw = frame == 1 ? 1 : 0;
            Cloak(p, t, 17, 50, 11, 34, 5, 40);
            p.Shade(16, 42, 21, 52, Iron); p.Shade(25, 42, 30, 52, Iron); p.Shade(14, 50, 22, 53, Basalt); p.Shade(24, 50, 32, 53, Basalt);
            p.Shade(14, 22, 31, 44, Iron); p.Rect(21, 22, 24, 44, t.M); p.Rect(21, 22, 21, 44, t.L); p.Rect(14, 37, 31, 38, Bone.D); Skull(p, 19, 30);
            p.Shade(7, 16, 17, 26, Basalt); p.Shade(28, 16, 38, 26, Basalt); for (var x = 8; x <= 16; x += 4) p.Rect(x, 13, x + 1, 16, Bone.L); for (var x = 29; x <= 37; x += 4) p.Rect(x, 13, x + 1, 16, Bone.L);
            p.Shade(7, 26, 12, 37, Iron);
            p.Shade(33 - sw * 2, 25 - sw * 2, 38 - sw * 2, 33 - sw * 2, Iron);
            var bx = 38 - sw * 5; p.Rect(bx, 3 + sw * 8, bx + 2, 34 - sw * 2, Basalt.L); p.Rect(bx + 2, 3 + sw * 8, bx + 2, 34 - sw * 2, Soul); p.Rect(bx + 1, 8 + sw * 8, bx + 1, 30 - sw * 2, SoulD); p.Rect(bx - 3, 34 - sw * 2, bx + 5, 36 - sw * 2, Bone.M);
            p.Shade(15, 5, 30, 20, Iron); p.Rect(17, 12, 28, 13, Void); p.Rect(18, 12, 19, 12, Soul); p.Rect(26, 12, 27, 12, Soul); p.Rect(22, 13, 23, 19, Void);
            p.Line(15, 7, 11, 1, Bone.L); p.Line(14, 8, 10, 2, Bone.M); p.Line(30, 7, 34, 1, Bone.L); p.Line(31, 8, 35, 2, Bone.M); p.Rect(21, 3, 24, 5, t.M);
            p.Glow(HeroGlow, HeadOrFeet); p.Finish();
            return p.ToSprite(FootPivot(56), "ai161c-vorrak-" + frame);
        }

        // Malachar the Lich 46x56 (Pathfinder hero): a skeletal sorcerer in layered team robes with a bone mantle, a jagged crown and a tall staff
        // holding a soul orb (frame 1 thrusts the orb forward and it flares). Gold hero glow at head and feet.
        static Sprite MalacharArt(Ramp t, int frame)
        {
            var p = new Px(46, 56); int c = frame == 1 ? 1 : 0;
            Cloak(p, t, 18, 52, 14, 31, 8, 37);
            p.Rect(20, 22, 25, 52, t.D); p.Rect(21, 22, 21, 52, t.L); p.Rect(15, 40, 30, 41, Bone.D);
            p.Shade(12, 18, 33, 24, Bone); for (var x = 13; x < 33; x += 3) p.Rect(x, 24, x + 1, 26, Bone.M); // bone mantle
            p.Shade(8, 24, 13, 36, t); p.Rect(9, 37, 12, 39, Bone.M);
            p.Shade(32, 22, 37, 30, t); p.Rect(33, 30, 36, 32, Bone.M);
            var sx = 37 + c * 2; p.Rect(sx, 6, sx + 1, 53, Iron.M); p.Rect(sx, 6, sx, 53, Iron.L);
            p.Disc(sx + 0.5f, 4f, 3.2f + c, SoulD); p.Disc(sx + 0.5f, 4f, 2f + c, Soul); p.Rect(sx - 2, 7, sx + 3, 8, Bone.M);
            Skull(p, 19, 8); p.Rect(18, 6, 26, 7, Bone.D); for (var x = 18; x <= 26; x += 2) p.Rect(x, 3, x, 6, Brass.L); p.Rect(22, 2, 22, 3, Soul);
            p.Shade(17, 5, 18, 16, t); p.Shade(26, 5, 27, 16, t);
            p.Glow(HeroGlow, HeadOrFeet); p.Finish();
            return p.ToSprite(FootPivot(56), "ai161c-malachar-" + frame);
        }

        // AI-202 Grave Wisp 34x38 (scout): a floating spectral flame, a violet teardrop body with a wavering tail and a soul-green core, flickering
        // spikes and orbiting soul sparks; no face. It hovers over a faint ground shadow. Frame 1 bobs up and flickers the other way.
        static Sprite WispArt(Ramp t, int frame)
        {
            var p = new Px(34, 38); int b = frame == 1 ? 1 : 0; const int cx = 17; int cy = 12 + b;
            p.Rect(10, 35, 24, 36, new Color32(27, 31, 26, 120));
            for (var y = cy + 6; y <= 33; y++)
            {
                var k = (y - cy - 6) / (33f - cy - 6); var hw = Mathf.Max(1, Mathf.RoundToInt(8f * (1f - k) * (1f - k * .3f))); var wx = Mathf.RoundToInt(2.4f * Mathf.Sin(y * .55f + frame * Mathf.PI) * k);
                p.Rect(cx + wx - hw, y, cx + wx + hw, y, k > .55f ? t.D : t.M); p.Set(cx + wx - hw, y, t.L); p.Set(cx + wx + hw, y, t.D);
            }
            p.Disc(cx, cy, 9.5f, t.D); p.Disc(cx - .5f, cy - .5f, 8.5f, t.M); p.Disc(cx - 2.5f, cy - 3f, 5.5f, t.L);
            p.Disc(cx, cy + 1.5f, 4.2f, SoulD); p.Disc(cx, cy + 1.5f, 2.8f, Soul); p.Set(cx - 1, cy, Bone.L);
            p.Line(12, cy - 8, 10, 1 + b, t.M); p.Line(17, cy - 9, 18, b, t.L); p.Line(22, cy - 8, 24, 2 - b, t.M);
            p.Rect(28, 9 + b * 2, 29, 10 + b * 2, Soul); p.Rect(4, 17 - b * 2, 5, 18 - b * 2, Soul); p.Set(30, 21 - b, SoulD); p.Set(3, 11 + b, SoulD); p.Set(26, 27 - b, SoulD);
            p.Glow(SoulD); p.Finish();
            return p.ToSprite(FootPivot(38), "ai202-wisp-" + frame);
        }

        // AI-202 Bone Catapult 52x38 (siege): a bone beam on two skull-hubbed bone wheels, a ribcage A-frame holding a long bone throwing arm with an iron
        // counterweight, a team strip along the beam and a team banner on a bone pole. Frame 0 is cocked with a skull in the cup, frame 1 has thrown it.
        static Sprite CatapultArt(Ramp t, int frame)
        {
            var p = new Px(52, 38); int th = frame == 1 ? 1 : 0;
            p.Rect(8, 36, 46, 37, new Color32(24, 20, 26, 150));
            foreach (var wx in new[] { 14, 38 })
            {
                p.Disc(wx + .5f, 31f, 6.5f, Bone.D); p.Disc(wx + .5f, 31f, 5.4f, Bone.M); p.Disc(wx + .5f, 31f, 3.4f, Void);
                p.Line(wx - 5, 31, wx + 6, 31, Bone.D); p.Line(wx, 26, wx + 1, 37, Bone.D); p.Line(wx - 4, 27, wx + 5, 36, Bone.D); p.Line(wx + 5, 27, wx - 4, 36, Bone.D);
                p.Disc(wx + .5f, 31f, 1.5f, Soul);
            }
            p.Shade(6, 25, 46, 29, Bone); p.Rect(6, 29, 46, 29, Bone.D); p.Rect(9, 27, 43, 28, t.M); p.Rect(9, 27, 43, 27, t.L); p.Rect(9, 28, 43, 28, t.D);
            for (var x = 10; x <= 44; x += 6) p.Rect(x, 25, x, 29, Bone.D);
            Skull(p, 40, 21); // a skull on the front of the beam
            Ribs(p, 21, 13, 31, 24); p.Rect(21, 12, 31, 12, Bone.D); p.Rect(20, 13, 20, 25, Bone.L); p.Rect(32, 13, 32, 25, Bone.D);
            if (th == 0)
            {
                for (var o = -1; o <= 1; o++) p.Line(26, 13 + o, 13, 21 + o, o == -1 ? Bone.L : o == 0 ? Bone.M : Bone.D);
                p.Line(26, 13, 33, 17, Bone.M); p.Shade(31, 16, 36, 21, Iron); p.Rect(32, 17, 35, 17, Brass.M);
                Skull(p, 7, 19); p.Rect(7, 25, 13, 25, Bone.D);
            }
            else
            {
                for (var o = -1; o <= 1; o++) p.Line(26, 13 + o, 38, 4 + o, o == -1 ? Bone.L : o == 0 ? Bone.M : Bone.D);
                p.Line(26, 13, 21, 18, Bone.M); p.Shade(16, 17, 22, 22, Iron); p.Rect(17, 18, 21, 18, Brass.M); p.Rect(37, 2, 39, 4, Bone.D);
                Skull(p, 42, 0); p.Set(40, 3, SoulD); p.Set(39, 5, SoulD); p.Set(38, 7, Soul);
            }
            p.Disc(26.5f, 13f, 2.2f, Iron.M); p.Set(26, 12, Iron.L);
            p.Rect(4, 4, 4, 26, Bone.M); p.Rect(4, 4, 4, 26, Bone.L); p.Rect(3, 3, 5, 3, Bone.L); p.Pennant(5, 5, 9, 8, t); p.Rect(5, 5, 13, 5, t.L);
            p.Finish();
            return p.ToSprite(FootPivot(38), "ai202-catapult-" + frame);
        }

        // AI-202 Dread Warship 46x32: a ghost ship, a dark basalt hull with exposed bone ribs and gaps of void, a team gunwale band, a tall mast with a
        // torn violet sail (ragged hem and holes, a skull on it), a skull figurehead and a bone ram at the bow, a soul lantern at the stern and a
        // soul-green glow on everything above the waterline. Frame 1 flutters the sail and flares the figurehead's bolt.
        static Sprite GhostShipArt(Ramp t, int frame)
        {
            var p = new Px(46, 32); int f = frame == 1 ? 1 : 0; var clear = new Color32(0, 0, 0, 0);
            p.Rect(4, 30, 40, 31, new Color32(150, 214, 196, 255)); p.Rect(9, 31, 36, 31, new Color32(110, 170, 160, 255));
            for (var y = 18; y <= 29; y++) { var inset = (y - 18) * 3 / 5; for (var x = 1 + inset; x <= 41 - inset; x++) p.Set(x, y, x == 1 + inset ? Basalt.L : y == 29 ? Basalt.D : Basalt.M); }
            for (var x = 6; x < 40; x += 6) p.Rect(x, 20, x, 28, Basalt.D);
            foreach (var gx in new[] { 8, 18, 29 }) { p.Rect(gx, 21, gx + 4, 27, Void); p.Rect(gx, 21, gx, 27, Bone.M); p.Rect(gx + 2, 21, gx + 2, 27, Bone.M); p.Rect(gx + 4, 21, gx + 4, 27, Bone.D); p.Set(gx + 1, 24, SoulD); }
            p.Rect(2, 17, 41, 17, Bone.D); p.Rect(2, 18, 41, 19, t.M); p.Rect(2, 18, 41, 18, t.L); p.Rect(2, 19, 41, 19, t.D);
            p.Rect(41, 22, 45, 24, Bone.M); p.Rect(41, 22, 45, 22, Bone.L); p.Rect(41, 24, 45, 24, Bone.D); p.Set(45, 23, Bone.L);
            p.Rect(22, 2, 22, 17, Bone.D); p.Rect(23, 2, 23, 17, Bone.M); p.Rect(10, 2, 35, 3, Bone.M); p.Rect(10, 2, 35, 2, Bone.L);
            for (var x = 12; x <= 33; x++)
            {
                var hem = 14 - ((x * 7 + f * 3) % 5); p.Rect(x, 4, x, hem, x == 12 ? t.L : x == 33 ? t.D : t.M);
                if (((x + f) & 3) == 0) p.Rect(x, 4, x, 4, t.L);
            }
            p.Rect(14, 8, 15, 10, clear); p.Rect(30, 6, 31, 8, clear); p.Rect(26, 11, 27, 13, clear); p.Rect(17, 12, 18, 14, clear);
            Skull(p, 19, 5);
            p.Shade(36, 9, 42, 16, Bone); p.Rect(37, 11, 38, 12, Void); p.Rect(40, 11, 41, 12, Void); p.Set(37, 11, f == 1 ? Soul : SoulD); p.Set(40, 11, f == 1 ? Soul : SoulD); p.Rect(38, 14, 40, 15, Void);
            p.Rect(36, 17, 42, 17, Bone.D);
            if (f == 1) { p.Rect(43, 10, 45, 12, SoulD); p.Rect(44, 11, 45, 11, Soul); }
            p.Rect(3, 9, 3, 17, Bone.D); p.Rect(2, 5, 4, 8, SoulD); p.Rect(3, 6, 3, 7, Soul);
            p.Glow(SoulD, y => y < 18); p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai202-ghostship-" + frame);
        }

        // ---- buildings ----

        // Necropolis 70x60 (headquarters): a black basalt keep on a bone-rimmed plinth, three pointed spires with team roofs, a great skull gate
        // with soul-green light and two team banners.
        static Sprite NecropolisArt(Ramp t)
        {
            var p = new Px(70, 60); Plinth(p, 70, 45, 59);
            p.Shade(6, 30, 63, 54, Basalt); for (var y = 34; y < 54; y += 5) p.Rect(6, y, 63, y, Basalt.D); for (var x = 6; x <= 62; x += 4) p.Rect(x, 27, x + 1, 30, Bone.M);
            p.Shade(4, 14, 16, 54, Basalt); p.Shade(53, 14, 65, 54, Basalt); p.Shade(25, 6, 44, 54, Basalt);
            Spire(p, t, 10, 2, 13); Spire(p, t, 59, 2, 13); Spire(p, t, 34.5f, 0, 6);
            p.Rect(28, 36, 41, 54, Void); p.Disc(34.5f, 38f, 7f, Bone.M); p.Disc(34.5f, 38f, 5f, Void); p.Rect(31, 37, 32, 39, Soul); p.Rect(37, 37, 38, 39, Soul); p.Rect(30, 47, 39, 54, SoulD); p.Rect(31, 48, 38, 54, Void);
            for (var x = 29; x <= 40; x += 2) p.Set(x, 44, Bone.L);
            p.Rect(18, 32, 23, 50, t.M); p.Rect(18, 32, 18, 50, t.L); p.Rect(23, 32, 23, 50, t.D); p.Rect(19, 50, 22, 52, t.D);
            p.Rect(46, 32, 51, 50, t.M); p.Rect(46, 32, 46, 50, t.L); p.Rect(51, 32, 51, 50, t.D); p.Rect(47, 50, 50, 52, t.D);
            p.Rect(8, 20, 12, 24, Soul); p.Rect(57, 20, 61, 24, Soul); p.Rect(32, 16, 37, 22, Soul);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161c-necropolis");
        }

        static void Spire(Px p, Ramp t, float cx, int top, int bottom) // a pointed team roof from (cx, top) to the row `bottom`
        {
            for (var y = top; y <= bottom; y++) { var hw = 1 + (y - top) * 0.6f; for (var x = Mathf.RoundToInt(cx - hw); x <= Mathf.RoundToInt(cx + hw); x++) p.Set(x, y, x <= cx - hw + 1 ? t.L : x >= cx + hw - 1 ? t.D : t.M); }
        }

        // Crypt 46x42 (barracks): a squat stone mausoleum under a team slate roof, a dark arched door with skull keystone and two bone pillars.
        static Sprite CryptArt(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41);
            p.Shade(4, 18, 41, 38, Basalt); for (var y = 22; y < 38; y += 4) p.Rect(4, y, 41, y, Basalt.D);
            for (var r = 0; r < 10; r++) { var y = 8 + r; var hw = 6 + 2 * r; for (var x = 23 - hw; x <= 22 + hw; x++) p.Set(x, y, x == 23 - hw ? t.L : (r & 1) == 1 ? t.D : t.M); }
            p.Rect(1, 18, 44, 19, t.D);
            p.Rect(16, 24, 29, 38, Void); p.Rect(17, 23, 28, 23, Bone.D); p.Disc(22.5f, 24f, 6.5f, Void); Skull(p, 19, 17);
            p.Shade(9, 20, 12, 38, Bone); p.Shade(33, 20, 36, 38, Bone); p.Rect(18, 32, 27, 38, SoulD); p.Rect(19, 33, 26, 38, Void);
            p.Rect(22, 2, 23, 8, Iron.D); p.Pennant(24, 2, 7, 5, t);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161c-crypt");
        }

        // Bone Arsenal 46x44 (range): an open-sided bone shed under a team awning, racks of bone bows and a target of stretched hide with a skull.
        static Sprite ArsenalArt(Ramp t)
        {
            var p = new Px(46, 44); Plinth(p, 46, 33, 43);
            p.Shade(3, 20, 34, 38, Basalt); p.Rect(6, 24, 31, 37, Void);
            for (var x = 8; x <= 28; x += 5) { for (var y = 25; y <= 36; y++) { var k = (y - 30.5f) / 6f; p.Set(x + Mathf.RoundToInt(2f * k * k), y, Bone.M); } p.Rect(x + 2, 25, x + 2, 36, Bone.D); }
            for (var r = 0; r < 8; r++) { var y = 12 + r; for (var x = 1 + r / 2; x <= 36 - r / 2; x++) p.Set(x, y, (r & 1) == 1 ? t.D : t.M); }
            p.Rect(0, 19, 37, 20, t.D); p.Rect(2, 12, 2, 38, Bone.L); p.Rect(35, 12, 35, 38, Bone.L);
            p.Shade(37, 22, 45, 36, Leather); p.Disc(41f, 29f, 3f, t.M); Skull(p, 38, 26); p.Rect(40, 37, 41, 40, Wood.D);
            p.Rect(18, 4, 19, 12, Iron.D); p.Pennant(20, 4, 7, 5, t);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, 24f / 44f), "ai161c-arsenal");
        }

        // Graveyard 44x40 (farm): a fenced plot of headstones and a grave mound, an iron gate with a team banner and a soul lantern.
        static Sprite GraveyardArt(Ramp t)
        {
            var p = new Px(44, 40); Plinth(p, 44, 29, 39); var earth = new Ramp(110, 92, 80, 80, 66, 58, 54, 44, 40);
            p.Shade(3, 18, 40, 36, earth);
            for (var i = 0; i < 4; i++) { var x = 6 + i * 9; p.Shade(x, 20 + (i & 1) * 2, x + 5, 28 + (i & 1) * 2, Stone); p.Rect(x + 1, 19 + (i & 1) * 2, x + 4, 19 + (i & 1) * 2, Stone.L); p.Rect(x + 2, 22 + (i & 1) * 2, x + 3, 25 + (i & 1) * 2, Stone.D); }
            p.Disc(22f, 33f, 5f, earth.D); p.Rect(18, 30, 26, 31, Bone.M);
            for (var x = 2; x <= 41; x += 3) p.Rect(x, 14, x, 37, Iron.M); p.Rect(2, 15, 41, 15, Iron.D); p.Rect(2, 35, 41, 35, Iron.D);
            p.Rect(18, 12, 25, 37, Void); p.Rect(18, 12, 18, 37, Iron.L); p.Rect(25, 12, 25, 37, Iron.L); p.Shade(19, 13, 24, 22, t);
            p.Rect(37, 4, 37, 14, Iron.D); p.Rect(35, 4, 39, 4, Iron.D); p.Rect(35, 5, 39, 9, SoulD); p.Rect(36, 6, 38, 8, Soul);
            p.Rect(5, 2, 5, 14, Wood.D); p.Pennant(6, 2, 9, 6, t);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161c-graveyard");
        }

        // Dark Sanctum 44x40 (smithy): a stepped basalt temple with a team roof, a round soul-green rose window and a ritual brazier.
        static Sprite SanctumArt(Ramp t)
        {
            var p = new Px(44, 40); Plinth(p, 44, 30, 39);
            p.Shade(4, 22, 39, 36, Basalt); p.Shade(8, 14, 35, 22, Basalt); p.Rect(4, 22, 39, 22, Basalt.L);
            for (var r = 0; r < 9; r++) { var y = 5 + r; var hw = 3 + 2 * r; for (var x = 22 - hw; x <= 21 + hw; x++) p.Set(x, y, x == 22 - hw ? t.L : (r & 1) == 1 ? t.D : t.M); }
            p.Disc(21.5f, 17f, 4f, Bone.D); p.Disc(21.5f, 17f, 3f, SoulD); p.Disc(21.5f, 17f, 1.6f, Soul);
            p.Rect(17, 26, 26, 36, Void); p.Rect(16, 25, 27, 25, Bone.M);
            p.Rect(8, 24, 13, 36, t.M); p.Rect(8, 24, 8, 36, t.L); p.Rect(30, 24, 35, 36, t.M); p.Rect(35, 24, 35, 36, t.D);
            p.Shade(36, 30, 42, 34, Iron); p.Rect(37, 26, 41, 29, SoulD); p.Rect(38, 25, 40, 27, Soul); p.Set(39, 23, Soul);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161c-sanctum");
        }

        // Bone Spire 30x48 (tower): a tapering spire of stacked bones and vertebrae, team bands, a horned skull at the top with a soul flame.
        static Sprite SpireArt(Ramp t)
        {
            var p = new Px(30, 48); Plinth(p, 30, 41, 47);
            for (var y = 12; y <= 44; y++) { var hw = 3 + (y - 12) / 5; p.Rect(14 - hw, y, 15 + hw, y, (y & 3) == 0 ? Bone.D : Bone.M); p.Set(14 - hw, y, Bone.L); p.Set(15 + hw, y, Bone.D); }
            for (var y = 14; y <= 42; y += 4) p.Rect(13, y, 16, y + 1, Void);
            p.Rect(8, 22, 21, 24, t.M); p.Rect(8, 22, 21, 22, t.L); p.Rect(6, 33, 23, 35, t.M); p.Rect(6, 33, 23, 33, t.L); p.Rect(6, 35, 23, 35, t.D);
            Skull(p, 11, 5); p.Line(11, 6, 7, 1, Bone.L); p.Line(18, 6, 22, 1, Bone.L); p.Rect(14, 0, 15, 4, Soul); p.Set(13, 2, SoulD); p.Set(16, 2, SoulD);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161c-spire");
        }

        // Ossuary Wall 40x28 (wall): dark mortared stone with rows of skulls set into it, bone crenels and a team plaque.
        static Sprite OssuaryArt(Ramp t)
        {
            var p = new Px(40, 28);
            p.Rect(2, 22, 38, 25, new Color32(27, 31, 26, 160));
            p.Shade(3, 11, 36, 23, Basalt); for (var x = 4; x <= 30; x += 8) Skull(p, x, 14);
            p.Rect(2, 9, 36, 11, Bone.D); p.Rect(2, 9, 36, 9, Bone.L);
            for (var x = 3; x <= 30; x += 9) { p.Rect(x, 5, x + 5, 9, Bone.M); p.Rect(x, 4, x + 5, 5, Bone.L); p.Rect(x + 5, 6, x + 6, 9, Bone.D); }
            p.Rect(16, 12, 23, 13, t.M); p.Rect(16, 21, 23, 23, t.M); p.Rect(16, 12, 16, 23, t.L); p.Rect(23, 12, 23, 23, t.D);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .43f), "ai161c-ossuary");
        }

        // Fleshworks 46x42 (elite): a stitched hide-and-bone workshop under a team canopy, meat hooks on chains and a bubbling green vat.
        static Sprite FleshworksArt(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41);
            p.Shade(3, 18, 30, 38, Leather); for (var x = 6; x < 30; x += 5) p.Line(x, 19, x + 2, 37, Void); p.Rect(12, 26, 22, 38, Void);
            for (var r = 0; r < 9; r++) { var y = 9 + r; for (var x = 1 + r / 3; x <= 33 - r / 3; x++) p.Set(x, y, (r & 1) == 1 ? t.D : t.M); }
            p.Rect(0, 17, 33, 18, t.D); p.Rect(2, 4, 2, 38, Bone.L); p.Rect(31, 4, 31, 38, Bone.L); p.Rect(2, 4, 31, 5, Bone.M);
            for (var i = 0; i < 3; i++) { var x = 14 + i * 4; p.Rect(x, 19, x, 24 + i, Iron.M); p.Line(x, 24 + i, x + 2, 27 + i, Steel.L); }
            p.Shade(32, 28, 44, 38, Iron); p.Rect(33, 26, 43, 28, SoulD); p.Rect(34, 26, 42, 27, Soul); p.Set(36, 24, Soul); p.Set(40, 23, Soul); p.Set(38, 22, SoulD);
            p.Rect(36, 2, 37, 26, Wood.D); p.Pennant(38, 2, 7, 5, t);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161c-fleshworks");
        }

        // Drowned Pier 46x42 (port): a sagging black-timber dock on crooked pilings, a ruined boathouse with a team sail-cloth roof and a soul lantern.
        static Sprite PierArt(Ramp t)
        {
            var p = new Px(46, 42); Plinth(p, 46, 31, 41); var water = new Color32(60, 84, 92, 255);
            p.Rect(2, 34, 43, 38, water); for (var x = 4; x <= 42; x += 6) p.Rect(x, 30, x + 1, 39, Basalt.D);
            p.Shade(1, 28, 44, 31, Basalt); for (var x = 3; x < 44; x += 4) p.Rect(x, 28, x, 31, Void);
            p.Shade(6, 16, 26, 28, Basalt); p.Rect(12, 20, 19, 28, Void);
            for (var r = 0; r < 9; r++) { var y = 7 + r; var hw = 3 + Mathf.RoundToInt(1.3f * r); for (var x = 16 - hw; x <= 16 + hw; x++) p.Set(x, y, x == 16 - hw ? t.L : (r & 1) == 1 ? t.D : t.M); }
            p.Rect(4, 15, 28, 16, t.D);
            p.Rect(35, 6, 36, 28, Wood.D); p.Rect(33, 6, 40, 6, Wood.D); p.Rect(38, 7, 38, 9, Iron.M); p.Rect(37, 10, 39, 13, SoulD); p.Rect(38, 11, 38, 12, Soul);
            p.Line(30, 8, 35, 12, t.M); p.Line(30, 9, 34, 12, t.D);
            p.Finish();
            return p.ToSprite(new Vector2(.5f, .5f), "ai161c-pier");
        }

        // A corpse (AI-161c): a small heap of bones on a dark stain, 14x9, laid flat on the ground by FirstMatchCorpseView. Race-neutral.
        static Sprite corpse;
        public static Sprite CorpseSprite()
        {
            if (corpse != null) return corpse;
            var p = new Px(14, 9); var stain = new Color32(52, 34, 34, 200);
            p.Rect(1, 3, 12, 7, stain); p.Rect(3, 2, 10, 8, stain);
            p.Rect(2, 5, 9, 5, Bone.M); p.Rect(5, 3, 5, 7, Bone.D); p.Rect(8, 4, 11, 4, Bone.L); p.Rect(3, 6, 5, 6, Bone.D);
            p.Rect(9, 5, 12, 7, Bone.M); p.Set(10, 6, Void); p.Set(12, 6, Void);
            p.Finish();
            return corpse = p.ToSprite(new Vector2(.5f, .5f), "ai161c-corpse");
        }
    }

    // AI-161c: draws the simulation's corpses (MatchState.corpses) on the cells the player sees now. Presentation only; reads the state.
    // Nothing is created until a corpse exists, so a Human / Orc match never touches it.
    public sealed class FirstMatchCorpseView
    {
        readonly List<SpriteRenderer> pool = new List<SpriteRenderer>();
        GameObject root;

        public int Shown { get; private set; }

        public void Sync(MatchState s)
        {
            var list = s?.corpses?.list; int n = 0;
            if (list != null && list.Count > 0)
            {
                foreach (var c in list)
                {
                    if (c == null || FirstMatchTerrain.Fog(s, c.x, c.y) != 2) continue;
                    if (n == pool.Count)
                    {
                        if (root == null) root = new GameObject("ai161c corpses");
                        var go = new GameObject("corpse"); go.transform.SetParent(root.transform, false);
                        go.transform.rotation = Quaternion.Euler(90, 0, 0); go.transform.localScale = Vector3.one * 1.3f;
                        var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = FirstMatchKindArt.CorpseSprite(); sr.sortingOrder = -1; pool.Add(sr);
                        if (FirstMatchFxArt.On && FirstMatchFxArt.NeutralMaterial != null) // AI-400f: painted bones with a neutral rag
                        { sr.sprite = FirstMatchFxArt.Still(FxId.corpse_bones); sr.sharedMaterial = FirstMatchFxArt.NeutralMaterial; go.transform.localScale = Vector3.one * FirstMatchFxArt.Scale; }
                    }
                    var r = pool[n++]; r.transform.position = new Vector3(c.x + ((c.id * 7) % 5 - 2) * .06f, .1f, c.y + ((c.id * 3) % 5 - 2) * .06f);
                    r.flipX = (c.id & 1) == 1; if (!r.enabled) r.enabled = true;
                }
            }
            for (var i = n; i < pool.Count; i++) if (pool[i].enabled) pool[i].enabled = false;
            Shown = n;
        }
    }
}

using UnityEngine;

namespace AshAndIron.Game
{
    // AI-182a: the lobby. Tag, TitleA/TitleB (the two title lines), Ornament, Header, Footer and Info are draw slots; Panel is the war table.
    public struct SetupLayout
    {
        public Rect Panel, Tag, TitleA, TitleB, Ornament, Header, Help, Map, Info, Play, Resume, Back, Settings, Opponent, Online, Footer; // AI-253a: Online = PLAY ONLINE (empty rect when the build has no online match)
        public Rect Practice, Skip, Medals; // AI-472: the list button beside HOW TO PLAY
        public Rect Campaign; // AI-524: the rest of the header row
        public bool Tight; // AI-524: the rows stand closer so the title has room beside the PRACTICE row
        public Rect Hero; // AI-459: the free place after the last race card (empty with an even number of cards)
        public Rect[] Cards, Difficulty;
        public float Bottom, TitleFont, Icon; public bool Wide, Narrow, Compact, ShowTitle, OneLine; // AI-203b: ShowTitle is false when the minimum title does not fit above the panel; AI-453: OneLine then puts "Ash & Iron" on one line in TitleA
    }

    public struct ConfirmLayout { public Rect Panel, Title, Body, Replace, Keep; public float Bottom; }

    // AI-092: pure layout for the menu, in HUD layout units (scale from FirstMatchHud.Compute).
    public static class FirstMatchSetupScreen
    {
        public const string ComingSoon = "coming soon", ConfirmTitle = "Replace your saved match?", ConfirmBody = "Starting a new match deletes the saved one.", MapName = "First Land";
        public static readonly string[] Blurbs = { "Flexible infantry. Moderate mobility.", "Fast attacks. Shorter ranged reach." };
        public static readonly string[] BlurbsShort = { "Flexible infantry", "Fast attacks" }, FactionNames = { "Valorian Crown", "Bloodfang Horde" };
        // AI-161p: the card text by race id (Phaser race-rules.ts descriptions, shortened); Human and Orc keep the AI-182a lines.
        public static string Blurb(string race, bool shortText)
        {
            int i = race == AshAndIron.Game.Rules.MatchSetup.Orc ? 1 : race == AshAndIron.Game.Rules.FirstMatchRaces.Dwarf ? 2 : race == AshAndIron.Game.Rules.FirstMatchRaces.Elf ? 3 : race == AshAndIron.Game.Rules.FirstMatchRaces.Undead ? 4 : 0;
            if (i < 2) return shortText ? BlurbsShort[i] : Blurbs[i];
            return i == 2 ? (shortText ? "Armor and siege" : "Armored infantry and siege.") : i == 3 ? (shortText ? "Archers and healing" : "Mobile archers and healing.") : (shortText ? "Skeletons, corpse magic" : "Cheap skeletons, corpse magic.");
        }
        // AI-203: the Hall kind whose art is the card icon for the races without a headquarters-0 sprite (null for Human and Orc, which keep it).
        public static string HallKind(string race) => race == AshAndIron.Game.Rules.FirstMatchRaces.Dwarf ? AshAndIron.Game.Rules.FirstMatchRaces.MountainHall : race == AshAndIron.Game.Rules.FirstMatchRaces.Elf ? AshAndIron.Game.Rules.FirstMatchRaces.AncientGrove : race == AshAndIron.Game.Rules.FirstMatchRaces.Undead ? AshAndIron.Game.Rules.FirstMatchRaces.Necropolis : null;
        public const float TitleRoom = 40f; // AI-498: what the one-line title is given above the panel on a tall phone
        public const string PracticeLabel = "PRACTICE (3-5 MIN)", SkipLabel = "SKIP";
        public const string Tag = "FIVE FACTIONS. ONE BATTLEFIELD.";
        // AI-093 step 4: the difficulty buttons, left to right.
        public static readonly string[] Difficulties = { AshAndIron.Game.Rules.MatchSetup.Easy, AshAndIron.Game.Rules.MatchSetup.Normal, AshAndIron.Game.Rules.MatchSetup.Hard };

        // AI-182a: Play now, or Resume and New match side by side with a save. Portrait anchors the panel to the bottom and centres the
        // title above it; landscape centres the whole stack. Layout units are about dp (Scale 1 = 420x740).
        // AI-161p: `cards` race cards, two per row (Human and Orc today: one row, the AI-182a layout unchanged).
        public static SetupLayout Compute(HudLayout h, bool hasSave, bool canReturn = false, int cards = 2, bool online = false, bool practiceOffer = false)
        {
            bool landscape = h.Width > h.Height;
            if (!practiceOffer)
            {
                var anchored = Compute(h, hasSave, canReturn, cards, online, true);
                if (!landscape)
                {
                    float lift = anchored.Cards[0].y - anchored.Practice.y;
                    anchored.Panel.yMin += lift;
                    anchored.Header.y += lift; anchored.Help.y += lift; anchored.Medals.y += lift; anchored.Campaign.y += lift;
                    float titleTop = h.InsetT + 8, titleRoom = anchored.Panel.y - 4 - titleTop;
                    if (!anchored.ShowTitle && titleRoom >= 22)
                    {
                        anchored.OneLine = true;
                        anchored.TitleA = new Rect(anchored.Panel.x, titleTop, anchored.Panel.width, titleRoom);
                        anchored.TitleFont = Mathf.Min(anchored.TitleFont, titleRoom / 1.25f);
                    }
                }
                anchored.Practice = anchored.Skip = Rect.zero;
                return anchored;
            }

            var l = new SetupLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, ctl = h.ControlH, g = 10, pad = 16;
            float pw = Mathf.Min(inner - 32, 420), x = h.InsetL + (inner - pw) * .5f, w0 = pw - 2 * pad, cw = (w0 - g) / 2f;
            bool phone = inner * h.CssScale <= 360.5f; l.Narrow = cw < 180;
            float hdrH = ctl, prim = Mathf.Max(56, ctl + 8), msgH = hasSave ? fu * 2.6f : fu * 1.4f, lh = fu * 1.2f;
            float cardFull = l.Narrow ? 8 + 36 + 2 + 2 * (fu + 3) * 1.15f + 2 + (phone ? 1 : 2) * lh + 8 : 8 + Mathf.Max(40, 2 * (fu + 3) * 1.15f) + 4 + 2 * lh + 8;
            cardFull = Mathf.Max(72, cardFull);
            int rows = Mathf.Max(1, (cards + 1) / 2);
            float footH = fu * 1.5f, avail = h.Height - h.InsetB - 8 - (h.InsetT + 8) - footH - 6;
            if (landscape) avail -= fu * 1.3f + 4 + 27 + 12 + 22f * 2.16f; // landscape keeps the title block above the panel, at its minimum size
            // AI-208: five race cards plus the OPPONENT row do not fit a phone with the blurb cards, so when the full lobby is taller than the
            // screen the cards draw icon + name only, with tighter gaps and padding.
            bool backBeside = false, split = false; // AI-253a: on a screen where even the compact lobby is full, PLAY ONLINE shares the OPPONENT row instead of taking a row of its own
            float PanelH(float card, float vgap, float p) => p + hdrH + vgap + card + vgap + (rows - 1) * (card + vgap) + prim + vgap + ctl + vgap + ctl + vgap + ctl + (online && !split ? vgap + ctl : 0) + (canReturn && !backBeside ? vgap + ctl : 0) + 5 + msgH + p;
            l.Compact = cards > 2 && PanelH(cardFull, g, pad) > avail;
            float vg = l.Compact ? 6 : g, cardH = l.Compact ? Mathf.Max(Mathf.Ceil(44f / h.CssScale), 8 + Mathf.Max(36, 2 * (fu + 3) * 1.15f) + 8) : cardFull; if (l.Compact) pad = 12; // AI-459: a compact card is at least 44 px high (43.6 at 640x360 before)
            split = online && l.Compact && PanelH(cardH, vg, pad) > avail;
            w0 = pw - 2 * pad; cw = (w0 - g) / 2f;
            float offerH = practiceOffer ? ctl + vg : 0f;
            if (practiceOffer && !landscape && PanelH(cardH, vg, pad) + offerH > avail)
            {
                // Fit the extra row above the race cards. The bottom-anchored play controls keep their position.
                l.Compact = true;
                cardH = (avail - PanelH(0, vg, pad) - offerH) / rows;
            }
            // AI-498: a tall phone with full cards and the PRACTICE row had no place left for the title. Each card gives up the second name line it kept
            // free; the rows from PLAY down stay where they are without the offer.
            if (practiceOffer && !landscape && !l.Compact && l.Narrow && cards > 2)
            {
                float missing = TitleRoom - (h.Height - h.InsetB - 8 - footH - 6 - (PanelH(cardH, vg, pad) + offerH) - 4 - (h.InsetT + 8));
                if (missing > 0) cardH -= Mathf.Min(Mathf.Ceil(missing / rows), (fu + 3) * 1.15f);
            }
            // AI-524: a first visit on a short phone keeps the title: rows stand closer and the cards go down to 44 px.
            if (practiceOffer && !landscape && avail - PanelH(cardH, vg, pad) - offerH - 4 < TitleRoom)
            {
                l.Compact = l.Tight = true; vg = 4; offerH = ctl + vg; split = online; // PLAY ONLINE shares the OPPONENT row
                cardH = Mathf.Max(Mathf.Ceil(44f / h.CssScale), Mathf.Min(cardH, (avail - TitleRoom - 4 - PanelH(0, vg, pad) - offerH) / rows));
            }
            cardH = Mathf.Max(48 * h.UnitsPerCss, cardH);
            float panelH = PanelH(cardH, vg, pad) + offerH;
            if (landscape && panelH > avail && inner >= 440 * h.UnitsPerCss)
                return ComputeWideLobby(h, hasSave, canReturn, cards, online, practiceOffer);
            if (!landscape && panelH > avail)
            {
                // Both states reserve the same play stack on the smallest screens.
                vg = h.UnitsPerCss; pad = 4 * h.UnitsPerCss; split = online; prim = ctl;
                offerH = practiceOffer ? ctl + vg : 0;
                msgH = fu * (hasSave ? 1.6f : 1.2f);
                footH = 0; backBeside = canReturn;
                l.Tight = l.Compact = true;
                cardH = Mathf.Max(48 * h.UnitsPerCss, (avail + fu * 1.5f - PanelH(0, vg, pad) - ctl - vg) / rows);
                w0 = pw - 2 * pad; cw = (w0 - g) / 2f;
                panelH = PanelH(cardH, vg, pad) + offerH;
            }
            float tagH = fu * 1.3f, ornH = 27, top = h.InsetT + 8, bottom = h.Height - h.InsetB - 8;
            float desired = (landscape ? 72f : phone ? 40f : 56f) / Mathf.Min(1f, h.CssScale);
            float footerGap = footH > 0 ? 6 : 0;
            float fixedH = tagH + 4 + ornH + 12 + panelH + footerGap + footH;
            l.ShowTitle = (bottom - top - fixedH) / 2.16f >= 22f;
            l.TitleFont = Mathf.Clamp(Mathf.Min(desired, (bottom - top - fixedH) / 2.16f), 22f, desired);
            float titleH = l.TitleFont * 2.16f, blockH = tagH + 4 + titleH + ornH, py, y0;
            if (landscape) { float stack = blockH + 12 + panelH + footerGap + footH; y0 = Mathf.Max(top, top + (bottom - top - stack) * .5f); py = y0 + blockH + 12; }
            else { py = Mathf.Max(h.InsetT, bottom - footH - footerGap - panelH); y0 = Mathf.Max(top, top + (py - 12 - top - blockH) * .5f); }
            l.Tag = new Rect(x, y0, pw, tagH);
            float ty = l.Tag.yMax + 4;
            l.TitleA = new Rect(x, ty, pw, l.TitleFont * 1.08f); l.TitleB = new Rect(x, l.TitleA.yMax, pw, l.TitleFont * 1.08f);
            l.Ornament = new Rect(x, l.TitleB.yMax + 13, pw, 14);
            l.Panel = new Rect(x, py, pw, panelH);
            float free = py - 4 - top; // AI-453: a tall phone with five cards has no room for two lines, but it has for one
            l.OneLine = !l.ShowTitle && !landscape && free >= 22f;
            if (l.OneLine) { l.TitleFont = Mathf.Min(desired, free / 1.25f); l.TitleA = new Rect(x, top, pw, free); }
            float x0 = x + pad, y = py + pad;
            l.Header = new Rect(x0, y, w0, hdrH); float hw = Mathf.Min(160, w0 * .5f); l.Help = new Rect(x0 + w0 - hw, y, hw, hdrH);
            float medalW = Mathf.Ceil(48f * h.UnitsPerCss); l.Medals = new Rect(l.Help.x - 8 - medalW, y, medalW, hdrH); // AI-472
            l.Campaign = new Rect(x0, y, l.Medals.x - 8 - x0, hdrH); y += hdrH + vg; // AI-524
            if (practiceOffer)
            {
                float skipW = Mathf.Max(ctl, fu * 3.2f);
                l.Practice = new Rect(x0, y, w0 - skipW - g, ctl);
                l.Skip = new Rect(l.Practice.xMax + g, y, skipW, ctl);
                y += offerH;
            }
            l.Cards = new Rect[Mathf.Max(2, cards)];
            for (int i = 0; i < l.Cards.Length; i++) l.Cards[i] = new Rect(i % 2 == 0 ? x0 : x0 + cw + g, y + (i / 2) * (cardH + vg), cw, cardH);
            int n = l.Cards.Length; if (n % 2 == 1) l.Hero = new Rect(x0 + cw + g, y + (n / 2) * (cardH + vg), cw, cardH); // AI-459
            y += cardH + vg; y += (rows - 1) * (cardH + vg);
            if (hasSave) { l.Resume = new Rect(x0, y, cw, prim); l.Play = new Rect(x0 + cw + g, y, cw, prim); }
            else l.Play = new Rect(x0, y, w0, prim);
            y += prim + vg;
            float dw = (w0 - 12) / 3f; l.Difficulty = new Rect[3];
            for (int i = 0; i < 3; i++) l.Difficulty[i] = new Rect(x0 + i * (dw + 6), y, dw, ctl);
            y += ctl + vg;
            l.Map = new Rect(x0, y, cw, ctl); l.Settings = new Rect(x0 + cw + g, y, cw, ctl); y += ctl + vg;
            l.Opponent = new Rect(x0, y, w0, ctl); // AI-208: OPPONENT: <race>, one full-width row cycling the computer's race
            if (backBeside)
            {
                int columns = online ? 3 : 2;
                float col = (w0 - (columns - 1) * g) / columns;
                l.Opponent.width = col;
                if (online) l.Online = new Rect(x0 + col + g, y, col, ctl);
                l.Back = new Rect(x0 + (columns - 1) * (col + g), y, col, ctl);
                y += ctl;
            }
            else if (online && split) { float ow = (w0 - g) * .58f; l.Opponent = new Rect(x0, y, ow, ctl); l.Online = new Rect(x0 + ow + g, y, w0 - ow - g, ctl); y += ctl; } // AI-253a
            else if (online) { y += ctl + vg; l.Online = new Rect(x0, y, w0, ctl); y += ctl; }
            else y += ctl;
            if (canReturn && !backBeside) { y += vg; l.Back = new Rect(x0, y, w0, ctl); y += ctl; }
            y += 5; l.Info = new Rect(x0, y, w0, msgH);
            l.Footer = new Rect(x, py + panelH + footerGap, pw, footH);
            l.Bottom = l.Footer.yMax;
            return l;
        }

        // AI-488: a short wide window (740x360, 844x390) has no room for the column. The same rows stand in two: the header and the race cards at
        // the left, PLAY and the choices at the right, in the same order.
        static SetupLayout ComputeWideLobby(HudLayout h, bool hasSave, bool canReturn, int cards, bool online, bool practiceOffer)
        {
            var l = new SetupLayout { Wide = true, Compact = true };
            float u = h.UnitsPerCss, fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, ctl = h.ControlH, g = 8 * u, vg = 4 * u, pad = 8 * u;
            float pw = Mathf.Min(inner - 16 * u, 760 * u), x = h.InsetL + (inner - pw) * .5f, col = (pw - 2 * pad - g) * .5f, x0 = x + pad, x1 = x0 + col + g;
            float prim = Mathf.Max(56, ctl + 8), msgH = hasSave ? fu * 2.6f : 0, footH = fu * 1.5f;
            int rows = Mathf.Max(1, (cards + 1) / 2);
            float right = (practiceOffer ? ctl + vg : 0) + prim + 3 * (ctl + vg) + (canReturn ? ctl + vg : 0) + (hasSave ? msgH + vg : 0);
            float body = Mathf.Max(right, ctl + rows * (vg + ctl)), panelH = body + 2 * pad;
            float top = h.InsetT + 4 * u, room = h.Height - h.InsetB - 4 * u - top;
            bool foot = panelH + vg + footH <= room;
            float py = top + Mathf.Max(0, (room - panelH - (foot ? vg + footH : 0)) * .5f), y = py + pad;
            l.Panel = new Rect(x, py, pw, panelH); l.ShowTitle = false;
            float free = py - 4 - top; l.OneLine = free >= 30 * u; if (l.OneLine) { l.TitleFont = Mathf.Min(free / 1.25f, 40 * u); l.TitleA = new Rect(x, top, pw, free); }
            l.Header = new Rect(x0, y, col, ctl); float hw = Mathf.Min(160 * u, col * .5f); l.Help = new Rect(x0 + col - hw, y, hw, ctl);
            float medalW = Mathf.Ceil(48f * h.UnitsPerCss); l.Medals = new Rect(l.Help.x - vg - medalW, y, medalW, ctl);
            l.Campaign = new Rect(x0, y, l.Medals.x - vg - x0, ctl); // AI-524
            float cardH = (body - ctl - rows * vg) / rows, cw = (col - vg) * .5f;
            l.Icon = Mathf.Min(cardH - 8 * u, 36 * u);
            l.Cards = new Rect[Mathf.Max(2, cards)];
            for (int i = 0; i < l.Cards.Length; i++) l.Cards[i] = new Rect(x0 + (i % 2) * (cw + vg), y + ctl + vg + (i / 2) * (cardH + vg), cw, cardH);
            int n = l.Cards.Length; if (n % 2 == 1) l.Hero = new Rect(x0 + cw + vg, y + ctl + vg + (n / 2) * (cardH + vg), cw, cardH);
            float ry = y;
            if (practiceOffer)
            {
                float skipW = Mathf.Max(ctl, fu * 3.2f);
                l.Practice = new Rect(x1, ry, col - skipW - vg, ctl); l.Skip = new Rect(l.Practice.xMax + vg, ry, skipW, ctl); ry += ctl + vg;
            }
            float half = (col - vg) * .5f;
            if (hasSave) { l.Resume = new Rect(x1, ry, half, prim); l.Play = new Rect(x1 + half + vg, ry, half, prim); }
            else l.Play = new Rect(x1, ry, col, prim);
            ry += prim + vg;
            float dw = (col - 2 * vg) / 3f; l.Difficulty = new Rect[3];
            for (int i = 0; i < 3; i++) l.Difficulty[i] = new Rect(x1 + i * (dw + vg), ry, dw, ctl);
            ry += ctl + vg;
            l.Map = new Rect(x1, ry, half, ctl); l.Settings = new Rect(x1 + half + vg, ry, half, ctl); ry += ctl + vg;
            float ow = online ? (col - vg) * .58f : col; l.Opponent = new Rect(x1, ry, ow, ctl);
            if (online) l.Online = new Rect(x1 + ow + vg, ry, col - ow - vg, ctl);
            ry += ctl + vg;
            if (canReturn) { l.Back = new Rect(x1, ry, col, ctl); ry += ctl + vg; }
            l.Footer = foot ? new Rect(x, l.Panel.yMax + vg, pw, footH) : new Rect(x, l.Panel.yMax, pw, 0);
            // The save line has its place under the buttons; a short message without a save stands where the footer does.
            l.Info = hasSave ? new Rect(x1, ry, col, msgH) : foot ? l.Footer : new Rect(x1, py + panelH - fu * 1.5f, col, fu * 1.5f);
            l.Bottom = foot ? l.Footer.yMax : l.Panel.yMax;
            return l;
        }

        // AI-459: the hero picker's words. The short name is the first word of the hero's name; each line says what the hero does at level 1.
        public static string HeroShortName(string race, int pick)
        {
            var name = AshAndIron.Game.Rules.FirstMatchRaces.Kind(race, pick == 1 ? AshAndIron.Game.Rules.Role.Pathfinder : AshAndIron.Game.Rules.Role.Vanguard);
            int cut = name.IndexOf(' '); return cut < 0 ? name : name.Substring(0, cut);
        }
        public const string PickForMeLine = "A random hero of this race in each new match.";
        public static string HeroLine(string race, int pick)
        {
            if (pick < 0) return PickForMeLine;
            bool second = pick == 1;
            if (race == AshAndIron.Game.Rules.FirstMatchRaces.Dwarf) return second ? "Ranged. Nearby siege hits buildings harder." : "Melee. Nearby troops take less damage.";
            if (race == AshAndIron.Game.Rules.FirstMatchRaces.Elf) return second ? "Ranged. Moonshot: harder, longer shots." : "Melee. Windstride: nearby troops move faster.";
            if (race == AshAndIron.Game.Rules.FirstMatchRaces.Undead) return second ? "Ranged. Grave Chill: strikes 3 nearby foes." : "Melee. Grave Might: harder hits, kills heal.";
            return second ? "Ranged. Arrow Storm: hits up to 6 foes." : "Melee. War Cry: harder hits for 6 s.";
        }

        public struct HeroPickLayout { public Rect Panel, Title, Back; public Rect[] Rows, Skills; public float Bottom; } // AI-301g: Skills[i] = the right end of row i, for HERO SKILLS
        public static HeroPickLayout ComputeHero(HudLayout h)
        {
            var l = new HeroPickLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, ctl = h.ControlH, pad = 12, g = 8;
            float pw = Mathf.Min(inner - 24, h.Wide(420)), x = h.InsetL + (inner - pw) * .5f, room = h.Height - h.InsetT - h.InsetB - 16;
            float fixedH = pad + ctl + g + 3 * g + ctl + pad, row = Mathf.Min(Mathf.Max(64, fu * 1.25f * 4.6f + 10), (room - fixedH) / 3f); // AI-301g: a line more for a Standard kit's names
            float ph = fixedH + 3 * row, y = h.InsetT + 8 + (room - ph) * .5f;
            l.Panel = new Rect(x, y, pw, ph); l.Title = new Rect(x + pad, y + pad, pw - 2 * pad, ctl);
            l.Rows = new Rect[3]; l.Skills = new Rect[3]; y += pad + ctl + g;
            float bw = Mathf.Max(80, 76 * Mathf.Max(1f, h.PxPerCss) / h.Scale);
            for (int i = 0; i < 3; i++) { l.Rows[i] = new Rect(x + pad, y, pw - 2 * pad, row); l.Skills[i] = new Rect(l.Rows[i].xMax - bw, y, bw, row); y += row + g; }
            l.Back = new Rect(x + pad, y, pw - 2 * pad, ctl); l.Bottom = l.Panel.yMax;
            return l;
        }

        // AI-182d: HOW TO PLAY. The lobby version also offers entry to practice.
        public const string HowTitle = "How to play", HowBack = "BACK";
        // AI-457: the controls as they are today, then a four-line opening order.
        public static readonly string[] HowLines =
        {
            "Tap a unit to select it. Hold, then drag a box to select many.", "Tap the ground to move, or an enemy to attack.",
            "Tap a mine, forest or quarry to send your selected workers.",
            "BUILD: pick, press BUILD, then press the ground and lift to place.", "Walls: drag a line, lift to build.",
            "RECRUIT trains units. RALLY sets where new ones walk.",
            "1. Send workers to gold, wood and stone.", "2. Build a barracks.", "3. RECRUIT soldiers.", "4. Find the enemy and attack.",
            FirstMatchGoal.HowLine,
        };
        public struct HowLayout { public Rect Panel, Title, Practice, Back; public Rect[] Lines, Pictures; public float Bottom; public bool TwoColumns; }
        // AI-498: the four numbered steps stand as one list, each with the game's own button picture at its left.
        public const int FirstStep = 6;
        public static readonly string[] StepPictures = { FirstMatchHudIcons.Workers, FirstMatchHudIcons.Build, FirstMatchHudIcons.Recruit, FirstMatchHudIcons.Attack };
        static void Picture(ref HowLayout l, float fu)
        {
            l.Pictures = new Rect[StepPictures.Length];
            float side = fu * 1.5f;
            for (int i = 0; i < StepPictures.Length; i++)
            {
                var r = l.Lines[FirstStep + i];
                float icon = Mathf.Min(side, r.height);
                l.Pictures[i] = new Rect(r.x, r.y + (r.height - icon) * .5f, icon, icon);
                l.Lines[FirstStep + i] = new Rect(r.x + side + 6, r.y, r.width - side - 6, r.height);
            }
        }
        public static HowLayout ComputeHow(HudLayout h, bool lobby = false)
        {
            var l = new HowLayout(); float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, ctl = h.ControlH, pad = 16;
            float pw = Mathf.Min(inner - 32, 420), x = h.InsetL + (inner - pw) * .5f, w0 = pw - 2 * pad, lineH = 2 * fu * 1.2f + 4, titleH = fu * 2f;
            // The steps fit in one line each (the first one only on a wider panel) and leave room for large text on a short phone.
            float step = fu * 1.5f + 4, stepGap = 6;
            float LineHeight(int i) => i == FirstStep ? (w0 >= fu * 19.5f ? step : lineH) : i > FirstStep && i < FirstStep + 4 && w0 >= fu * 15f ? step : lineH;
            float panelH = pad + titleH + 8 + stepGap + 6 + ctl + pad;
            for (int i = 0; i < HowLines.Length; i++) panelH += LineHeight(i);
            float room = h.Height - h.InsetT - h.InsetB - 16;
            float excess = Mathf.Max(0, panelH - room);
            float reduction = excess / HowLines.Length;
            panelH -= excess;
            float top = h.InsetT + 8, bottom = h.Height - h.InsetB - 8, py = Mathf.Max(top, top + (bottom - top - panelH) * .5f);
            l.Panel = new Rect(x, py, pw, panelH); float y = py + pad;
            l.Title = new Rect(x + pad, y, w0, titleH); y += titleH + 8;
            l.Lines = new Rect[HowLines.Length]; for (int i = 0; i < HowLines.Length; i++) { if (i == FirstStep) y += stepGap; l.Lines[i] = new Rect(x + pad, y, w0, LineHeight(i) - reduction); y += l.Lines[i].height; }
            Picture(ref l, fu);
            float backW = lobby ? Mathf.Max(ctl, fu * 3.8f) : w0;
            l.Back = new Rect(x + pad + w0 - backW, y + 6, backW, ctl);
            if (lobby) l.Practice = new Rect(x + pad, y + 6, w0 - backW - 8, ctl);
            l.Bottom = l.Panel.yMax;
            return h.ShortWide && excess > 0 ? ComputeWideHow(h, lobby) : l;
        }

        // AI-488: the same lines in two columns when a short wide window cannot hold one.
        static HowLayout ComputeWideHow(HudLayout h, bool lobby)
        {
            var l = new HowLayout { TwoColumns = true }; float u = h.UnitsPerCss, fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, ctl = h.ControlH, pad = 10 * u, g = 14 * u;
            float pw = Mathf.Min(inner - 16 * u, 720 * u), x = h.InsetL + (inner - pw) * .5f, col = (pw - 2 * pad - g) * .5f, lineH = 2 * fu * 1.2f + 4, titleH = fu * 2f;
            int half = (HowLines.Length + 1) / 2;
            float panelH = pad + titleH + half * lineH + 4 * u + ctl + pad, top = h.InsetT + 4 * u, bottom = h.Height - h.InsetB - 4 * u, py = Mathf.Max(top, top + (bottom - top - panelH) * .5f);
            l.Panel = new Rect(x, py, pw, panelH); l.Title = new Rect(x + pad, py + pad, pw - 2 * pad, titleH);
            l.Lines = new Rect[HowLines.Length]; for (int i = 0; i < HowLines.Length; i++) l.Lines[i] = new Rect(x + pad + (i / half) * (col + g), l.Title.yMax + (i % half) * lineH, col, lineH);
            Picture(ref l, fu);
            float y = l.Title.yMax + half * lineH + 4 * u, w0 = pw - 2 * pad, backW = lobby ? col : w0;
            l.Back = new Rect(x + pad + w0 - backW, y, backW, ctl);
            if (lobby) l.Practice = new Rect(x + pad, y, col, ctl);
            l.Bottom = l.Panel.yMax; return l;
        }

        public static ConfirmLayout ComputeConfirm(HudLayout h)
        {
            var l = new ConfirmLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 32, h.Wide(380)), x = h.InsetL + (inner - w) * .5f, y = h.InsetT + (h.Height - h.InsetT - h.InsetB) * .3f;
            l.Title = new Rect(x + 14, y + 12, w - 28, fu * 2.2f);
            l.Body = new Rect(x + 14, l.Title.yMax + 4, w - 28, fu * 3.2f);
            float by = l.Body.yMax + 10, bw = (w - 28 - 8) / 2f;
            l.Keep = new Rect(x + 14, by, bw, h.ControlH); l.Replace = new Rect(x + 14 + bw + 8, by, bw, h.ControlH);
            l.Bottom = l.Keep.yMax + 14;
            l.Panel = new Rect(x, y, w, l.Bottom - y);
            return l;
        }

        // "Human vs Orc  ·  Normal  ·  First Land  ·  3:25 played  ·  saved Dec 5 11:42". Parts the save does not have are left out.
        public static string InfoLine(SaveInfo i, string matchup)
        {
            double secs = i.Tick / 20.0; string t = ((int)(secs / 60)) + ":" + ((int)(secs % 60)).ToString("00") + " played";
            string s = matchup + "  ·  " + (i.Map ?? MapName) + "  ·  " + t; // AI-106: the save's own map (SaveInfo.Map)
            if (i.SavedAtTicks > 0) s += "  ·  saved " + new System.DateTime(i.SavedAtTicks, System.DateTimeKind.Utc).ToLocalTime().ToString("MMM d HH:mm", System.Globalization.CultureInfo.InvariantCulture);
            return s;
        }
    }
}

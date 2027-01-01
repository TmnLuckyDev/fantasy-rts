using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public enum SheetKind { None, Hall, Research, Build, Recruit, Skills }

    public struct SheetLayout
    {
        public Rect Panel, Title, Body, Bar, Confirm, Close, Info, InfoText, Build; // AI-207: Info = the build panel's description strip (above the panel); AI-432: its text and its BUILD button
        public Rect[] Rows, Starts;
        public bool CoversCommands;
    }

    // AI-130j: the Town Hall upgrade sheet and the Blacksmith research sheet. Pure: texts, layout and the two Simulation calls.
    // Every rule decision stays in FirstMatchProgression; the sheet only asks and shows. Nothing here is serialized.
    public static class FirstMatchSheet
    {
        public const string Upgrade = "UPGRADE", Research = "RESEARCH";
        public const int ResearchRows = 6, BuildTiles = 9;
        public const float BuildRowH = 52f;
        public static readonly Role[] BuildRoles = { Role.Barracks, Role.Farm, Role.Range, Role.Smithy, Role.Settlement, Role.Tower, Role.Wall, Role.Elite, Role.Port }; // AI-163b: the Harbor / War Port tile closes the sheet (tier 3, as in Phaser); // AI-182b: the Elite tile (Stables / Ogre Den, tier 3); AI-169a: the Settlement tile sits between Blacksmith and Tower (as in Phaser)

        // AI-181: the build sheet. One tile per building the player's race can place, in the card's old slot order (Phaser sorts by
        // tier; here the order stays fixed so a thumb finds the same tile twice). Pure: the price, the lock reason and the tap verdict.
        public static string[] BuildKinds(string race)
        {
            var k = new string[BuildTiles];
            for (int i = 0; i < BuildTiles; i++) k[i] = FirstMatchRaces.Kind(race, BuildRoles[i]);
            return k;
        }
        // AI-527: in a mission only the open buildings, then the next one to come; elsewhere all of them. `Tiles` follows for the layout
        // (set when the sheet opens and is drawn).
        public static int Tiles = BuildTiles;
        public static string[] ShownKinds(MatchState s)
        {
            var all = BuildKinds(FirstMatchRaces.RaceOf(s, FirstMatchRaces.PlayerTeam));
            return !FirstMatchMissions.Is(s) ? all : Shown(s, all, d => d.buildings);
        }
        public static string[] ShownLines(MatchState s) => !FirstMatchMissions.Is(s) ? FirstMatchProgression.LineIds : Shown(s, FirstMatchProgression.LineIds, d => d.research);
        static string[] Shown(MatchState s, string[] panel, Func<MissionDef, string[]> list)
        {
            var shown = new List<string>();
            foreach (var id in panel) if (FirstMatchMissions.Open(s, FirstMatchRaces.PlayerTeam, list, id)) shown.Add(id);
            var next = FirstMatchMissions.NextToOpen(s, list, panel);
            if (next != null) shown.Add(next);
            return shown.ToArray();
        }
        static bool Closed(MatchState s, string kind) => !FirstMatchMissions.BuildOpen(s, FirstMatchRaces.PlayerTeam, kind);
        // Wood and stone are what the Simulation charges for a building (TryBuild), so those are the price lines on a tile.
        public static string[] TileCost(string kind)
        {
            var p = new List<string>();
            if (FirstMatchTroops.BuildWood(kind) > 0) p.Add(FirstMatchTroops.BuildWood(kind) + " wood");
            if (FirstMatchTroops.BuildStone(kind) > 0) p.Add(FirstMatchTroops.BuildStone(kind) + " stone");
            return p.ToArray();
        }
        // "" when the tile can start placement; else the visible reason (the same text BuildKind toasts): tier first, then funds.
        public static string TileReason(MatchState s, string kind)
        {
            if (Closed(s, kind)) return FirstMatchMissions.LockedNotice;
            if (FirstMatchProgression.BuildError(s, FirstMatchRaces.PlayerTeam, kind).Length > 0) return FirstMatchProgression.TierNotice(kind);
            if (s.bank[1] < FirstMatchTroops.BuildWood(kind) || s.bank[2] < FirstMatchTroops.BuildStone(kind)) return NeedText(s, kind);
            return "";
        }
        // AI-369: names what is missing and how much ("Need 40 stone", "Need 20 wood and 40 stone."); "" when the funds cover the kind.
        public static string NeedText(MatchState s, string kind)
        {
            int wood = Math.Max(0, FirstMatchTroops.BuildWood(kind) - s.bank[1]), stone = Math.Max(0, FirstMatchTroops.BuildStone(kind) - s.bank[2]);
            if (wood == 0 && stone == 0) return "";
            return "Need " + (wood > 0 ? wood + " wood" : "") + (wood > 0 && stone > 0 ? " and " : "") + (stone > 0 ? stone + " stone" : "") + ".";
        }
        // AI-182b: the compact panel. The cost line "90 wood · 45 stone"; on an unlocked tile the missing resource is tinted #FFA78C (the number stays).
        public const string Short = "#FFA78C";
        public const string CostJoin = " \u00b7 ";
        public static string TileCostLine(MatchState s, string kind, bool tint)
        {
            var p = new List<string>(); int w = FirstMatchTroops.BuildWood(kind), st = FirstMatchTroops.BuildStone(kind);
            if (w > 0) p.Add(tint && s.bank[1] < w ? "<color=" + Short + ">" + w + " wood</color>" : w + " wood");
            if (st > 0) p.Add(tint && s.bank[2] < st ? "<color=" + Short + ">" + st + " stone</color>" : st + " stone");
            return string.Join(CostJoin, p);
        }
        // "Requires Town Hall Level 2" (no full stop) for a locked tile; "" when unlocked.
        public static string TileLock(MatchState s, string kind) => Closed(s, kind) ? "Opens later in the campaign" : FirstMatchProgression.BuildError(s, FirstMatchRaces.PlayerTeam, kind).Length > 0 ? "Requires Town Hall Level " + FirstMatchProgression.BuildingTier(kind) : "";
        // The sprite kind for a tile: an Elite building without art of its own wears the Barracks sprite.
        public static string ArtKind(string race, string kind) => FirstMatchKindArt.TryGet(kind, out _) ? kind : FirstMatchRaces.Kind(race, Role.Barracks);
        // AI-207: what a building does, by role, so it works for every race ("Farm" is a Boar Farm, a Crypt ...). One or two short lines for the info strip.
        public static string RoleText(Role? role)
        {
            switch (role)
            {
                case Role.Farm: return "Farm: +10 population, so you can train more units.";
                case Role.Barracks: return "Barracks: trains your basic infantry.";
                case Role.Range: return "Range: trains archers and marksmen.";
                case Role.Smithy: return "Smithy: researches weapon and armor upgrades.";
                case Role.Settlement: return "Settlement: a drop-off for gold, wood and stone near far deposits.";
                case Role.Tower: return "Tower: shoots arrows to defend your base.";
                case Role.Wall: return "Wall: blocks the way until enemies break it.";
                case Role.Elite: return "Elite: trains heavy units.";
                case Role.Port: return "Port: trains ships that ferry troops over water.";
                default: return "";
            }
        }
        public const string InfoHint = "Tap a building to read about it.";
        public const string BuildLabel = "BUILD";
        // AI-432: what the tapped building is, costs, needs and opens, one line each. A building that cannot start says why in place of the need.
        public static string PickInfo(MatchState s, string kind)
        {
            var role = RoleText(FirstMatchRaces.RoleOf(kind)); int cut = role.IndexOf(": ", StringComparison.Ordinal);
            if (cut >= 0) role = char.ToUpperInvariant(role[cut + 2]) + role.Substring(cut + 3);
            var why = TileReason(s, kind); int tier = FirstMatchProgression.BuildingTier(kind);
            var need = why.Length > 0 ? "<color=" + Short + ">" + why + "</color>" : "Needs " + (tier > 1 && FirstMatchProgression.Enabled(s) ? "Town Hall Level " + tier : "a " + FirstMatchPlacement.WorkerName(s)) + ".";
            var opens = Opens(s, kind);
            return kind + " \u00b7 " + TileCostLine(s, kind, false) + "\n" + role + "\n" + need + (opens.Length > 0 ? " Opens " + opens + "." : "");
        }
        // The units a building of this kind trains for the player's race, in table order; "" when it trains none.
        public static string Opens(MatchState s, string kind)
        {
            var at = new MatchUnit { kind = kind, team = FirstMatchRaces.PlayerTeam }; var names = new List<string>();
            foreach (var unit in FirstMatchRaces.Kinds) if (FirstMatchRaces.Of(unit).IsUnit && FirstMatchTroops.Trains(s, at, unit) && FirstMatchMissions.TrainOpen(s, at.team, unit)) names.Add(unit);
            return string.Join(", ", names);
        }
        // The strip text for the last tapped tile: its name, the role line, then the lock reason or the price when it is not buildable now.
        public static string TileInfo(MatchState s, string kind)
        {
            var role = RoleText(FirstMatchRaces.RoleOf(kind)); int cut = role.IndexOf(": ", StringComparison.Ordinal);
            if (cut >= 0) role = char.ToUpperInvariant(role[cut + 2]) + role.Substring(cut + 3); // AI-392: the name only once
            var t = kind + " - " + role;
            var lk = TileLock(s, kind); if (lk.Length > 0) return t + " " + lk + ".";
            return t;
        }
        // AI-432: with nothing tapped only a two-line hint stands above the tiles.
        public static float HintHeight(HudLayout h) => FirstMatchHud.FontUnits(h.CssScale) * 2f + 8f;
        public static Rect InfoShown(HudLayout h, SheetLayout l, bool described)
        {
            var r = l.Info; if (!described) { r.yMin = Mathf.Max(r.yMin, r.yMax - HintHeight(h)); }
            return r;
        }
        public static int BuildCols(HudLayout h) => h.Width < h.Height && h.ControlH <= 60f ? 2 : 3; // AI-432: a very small screen takes three columns, so the information and its BUILD button keep their room
        public static string TileShort(MatchState s, string kind) => Closed(s, kind) ? "LATER" : FirstMatchProgression.BuildError(s, FirstMatchRaces.PlayerTeam, kind).Length > 0 ? "NEEDS LV" + FirstMatchProgression.BuildingTier(kind) : "";

        // A world tap, a right click or a box drag while a sheet is open only closes it: no order reaches any unit.
        public static bool ConsumesWorldTap(SheetKind open) => open != SheetKind.None;

        public static string Cost(int gold, int wood, int stone)
        {
            var p = new List<string>();
            if (gold > 0) p.Add(gold + " gold"); if (wood > 0) p.Add(wood + " wood"); if (stone > 0) p.Add(stone + " stone");
            return p.Count == 0 ? "free" : string.Join(", ", p);
        }
        public static string Seconds(int ticks) => (ticks + 19) / 20 + " s"; // 20 Hz

        public static string HallTitle(HallUpgradeInfo i) => i.Next > 0 ? "TOWN HALL  LEVEL " + i.Level + " > " + i.Next : "TOWN HALL  LEVEL " + i.Level + " (MAX)";

        public static string HallBody(HallUpgradeInfo i)
        {
            if (i.Next == 0) return "The Town Hall is at its highest level.";
            var req = new List<string>(); foreach (var r in i.Requirements) req.Add(r.Kind + (r.Ready ? " (built)" : " (missing)"));
            var text = "Cost: " + Cost(i.Gold, i.Wood, i.Stone) + "\nTime: " + Seconds(i.Ticks) + "\nRequires: " + string.Join(", ", req) + "\nUnlocks: " + string.Join(", ", i.Unlocks);
            return i.Upgrading ? text + "\nUpgrading " + i.Percent + "%." : text;
        }

        // The visible reason the confirm button is disabled; "" when it can start or is already running.
        public static string HallReason(HallUpgradeInfo i) => i.CanStart || i.Upgrading || i.Next == 0 ? "" : i.Reason;
        public static string ConfirmLabel(HallUpgradeInfo i) => i.Upgrading ? "UPGRADING " + i.Percent + "%" : i.Next == 0 ? "MAX LEVEL" : "CONFIRM UPGRADE";
        public static bool ConfirmEnabled(HallUpgradeInfo i) => i.CanStart && !i.Upgrading && i.Next > 0;

        // One call per confirm tap. The Simulation validates and deducts only on accept; a second tap meets the running job.
        public static string ConfirmHall(MatchState s, out bool accepted)
        {
            var text = FirstMatchProgression.UpgradeHall(s, FirstMatchRaces.PlayerTeam, out _);
            accepted = text.Length == 0;
            return accepted ? "Town Hall upgrade started." : text;
        }

        public static string StartResearch(MatchState s, int building, string line, out bool accepted)
        {
            var text = FirstMatchProgression.StartResearch(s, FirstMatchRaces.PlayerTeam, building, line, out _);
            accepted = text.Length == 0;
            return accepted ? FirstMatchProgression.Short(line) + " research started." : text;
        }

        static string Unit(string line) => line == FirstMatchProgression.Weapons || line == FirstMatchProgression.Precision ? " dmg" : line == FirstMatchProgression.Armor ? " armor" :
            line == FirstMatchProgression.Vitality ? " HP" : line == FirstMatchProgression.Reach ? " range" : "%";
        public static string BonusText(string line, int bonus) => "+" + bonus + Unit(line);

        public static string ResearchLine1(ResearchInfo r) => FirstMatchProgression.Short(r.Line) + "  Lv " + r.Level + "/" + r.Max + "  " +
            (r.Next == 0 ? BonusText(r.Line, r.Bonus) + " (max)" : BonusText(r.Line, r.Bonus) + " > " + BonusText(r.Line, r.NextBonus));
        public static string ResearchLine2(ResearchInfo r)
        {
            if (r.Next == 0) return "Fully researched.";
            if (r.Reason == FirstMatchMissions.LockedNotice) return r.Reason; // AI-527
            if (r.Running) return "Researching " + (r.Total > 0 ? (r.Total - r.Left) * 100 / r.Total : 0) + "%";
            var t = Cost(r.Gold, r.Wood, r.Stone) + " | " + Seconds(r.Ticks);
            return r.CanStart ? t : t + " | " + r.Reason;
        }
        public static string StartLabel(ResearchInfo r) => r.Next == 0 ? "MAX" : r.Running ? "BUSY" : r.CanStart ? "START" : "LOCKED";

        // The queue header: every running job of the team with its progress.
        public static string QueueText(MatchState s)
        {
            var jobs = FirstMatchProgression.ResearchQueue(s, FirstMatchRaces.PlayerTeam);
            if (jobs.Length == 0) return "Queue empty. One job per Blacksmith.";
            var p = new List<string>();
            foreach (var j in jobs) p.Add(FirstMatchProgression.Short(j.kind) + " " + (j.total > 0 ? (j.total - j.left) * 100 / j.total : 0) + "%");
            return "Researching: " + string.Join(", ", p);
        }

        // The hall line for the selection panel and the card hint: "Level 2/3" or "Level 1/3, upgrading 45%"; "" with tiers off.
        public static string HallStatus(MatchState s)
        {
            var label = FirstMatchProgression.HallLabel(s, FirstMatchRaces.PlayerTeam);
            if (label.Length == 0) return "";
            var i = FirstMatchProgression.HallUpgrade(s, FirstMatchRaces.PlayerTeam);
            return i.Upgrading ? label + ", upgrading " + i.Percent + "%" : label;
        }

        // Build slot lock: the card label and the toast for a kind above the hall level.
        public static string LockLabel(MatchState s, string kind)
        {
            if (FirstMatchProgression.BuildError(s, FirstMatchRaces.PlayerTeam, kind).Length == 0) return "";
            var name = kind == FirstMatchRaces.Blacksmith ? "SMITH" : kind.Substring(kind.LastIndexOf(' ') + 1).ToUpperInvariant();
            return name + "\nNEEDS LV" + FirstMatchProgression.BuildingTier(kind);
        }

        public static SheetLayout Compute(HudLayout h, SheetKind kind)
        {
            if (kind == SheetKind.Recruit) return FirstMatchRecruit.Layout(h); // AI-125
            var l = new SheetLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), c = h.ControlH, pad = 8, gap = 4, inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 16, 400);
            float x = h.InsetL + (inner - w) * .5f, top = h.Top.yMax + 6, avail = h.Bottom.y - 6 - top;
            float title = fu * 1.9f, ih = w - 2 * pad;
            switch (kind)
            {
                case SheetKind.Skills: l.CoversCommands = 2 * pad + title + 4 * c + 4 * gap > avail; break;
                case SheetKind.Hall: l.CoversCommands = 2 * pad + title + 2 * c + fu * 2.8f + 10 + 3 * gap > avail; break;
                case SheetKind.Research: l.CoversCommands = 2 * pad + title + fu * 2.8f + (ResearchRows + 1) * c + (ResearchRows + 1) * gap > avail; break;
            }
            if (l.CoversCommands) avail = h.Height - h.InsetB - 6 - top;
            if (kind == SheetKind.Skills) // AI-535: one row per kit skill with its LEARN / RANK 2 button, and CLOSE
            {
                int n = FirstMatchKits.Slots;
                float rowH = Mathf.Min(Mathf.Max(c * 1.5f, fu * 4.9f + 6), (avail - pad * 2 - title - c - gap * (n + 1)) / n);
                float full = pad + title + gap + n * (rowH + gap) + c + pad, y = top, bw = Mathf.Max(c, fu * 4.6f);
                l.Panel = new Rect(x, y, w, full); y += pad;
                l.Title = new Rect(x + pad, y, ih, title); y = l.Title.yMax + gap;
                l.Rows = new Rect[n]; l.Starts = new Rect[n];
                for (int i = 0; i < n; i++)
                {
                    l.Rows[i] = new Rect(x + pad, y, ih, rowH);
                    l.Starts[i] = new Rect(x + pad + ih - bw - 4, y + (rowH - c) * .5f, bw, c); y += rowH + gap;
                }
                l.Close = new Rect(x + pad, y, ih, c);
            }
            else if (kind == SheetKind.Hall)
            {
                float body = fu * 1.4f * 9, bar = 10, full = pad + title + body + bar + gap * 3 + c * 2 + pad;
                if (full > avail) { body -= full - avail; full = avail; }
                float y = top;
                l.Panel = new Rect(x, y, w, full); y += pad;
                l.Title = new Rect(x + pad, y, ih, title); y = l.Title.yMax + gap;
                l.Body = new Rect(x + pad, y, ih, body); y = l.Body.yMax + gap;
                l.Bar = new Rect(x + pad, y, ih, bar); y = l.Bar.yMax + gap;
                l.Confirm = new Rect(x + pad, y, ih, c); y = l.Confirm.yMax + gap;
                l.Close = new Rect(x + pad, y, ih, c);
            }
            else if (kind == SheetKind.Build)
            {
                // AI-182b: docked on the command bar, no title, no CLOSE. Portrait: full width, 2 columns, at most 45% of the screen; landscape: 3 columns bottom-right.
                bool portrait = h.Width < h.Height; int cols = BuildCols(h), rows = (Math.Max(1, Tiles) + cols - 1) / cols; float m = 8, p6 = 6, g6 = 6;
                float pw = portrait ? inner - 2 * m : Mathf.Min(600, inner * .5f);
                float infoMin = c + 4;
                if (pw < 3 * (48 * h.UnitsPerCss + g6) + 2 * p6) pw = inner - 2 * m;
                float floor = 2 * p6 + rows * c + g6 * (rows - 1);
                if (floor + infoMin + 4 > avail && cols == 2)
                {
                    cols = 3;
                    rows = (Math.Max(1, Tiles) + cols - 1) / cols;
                    floor = 2 * p6 + rows * c + g6 * (rows - 1);
                }
                l.CoversCommands = floor + infoMin + 4 > avail;
                float bottom = l.CoversCommands ? h.Height - h.InsetB - 6 : h.Bottom.y;
                float maxH = Mathf.Min(portrait ? h.Height * .45f : avail, portrait ? avail - (fu * 7f + 10) : avail); // AI-432: the tiles give up height for the six lines
                maxH = Mathf.Min(maxH, bottom - top - infoMin - 4);
                float rowH = Mathf.Clamp((maxH - 2 * p6 - g6 * (rows - 1)) / rows, c, Mathf.Max(c, FirstMatchComfort.LargeText ? 68f : BuildRowH)); // AI-392: shorter rows, more map; never under 48 dp
                float full = 2 * p6 + rows * rowH + g6 * (rows - 1), px = portrait ? h.InsetL + m : h.Width - h.InsetR - m - pw;
                l.Panel = new Rect(px, bottom - full, pw, full);
                float tw = (pw - 2 * p6 - g6 * (cols - 1)) / cols;
                float ih2 = Mathf.Min(fu * 7f + 6, Mathf.Max(0, l.Panel.y - top - 4)); // AI-207, AI-432: six text lines, drawn just above the panel (the panel keeps AI-182b's 45%)
                l.Info = new Rect(px, l.Panel.y - 4 - ih2, pw, ih2);
                float bw = Mathf.Max(76f, c);
                l.Build = new Rect(l.Info.xMax - bw - 4, l.Info.yMax - Mathf.Min(ih2 - 4, c * 1.25f) - 2, bw, Mathf.Min(ih2 - 4, c * 1.25f));
                l.InfoText = new Rect(px + 6, l.Info.y, l.Build.x - px - 10, ih2);
                l.Rows = new Rect[Tiles];
                for (int i = 0; i < Tiles; i++) l.Rows[i] = new Rect(px + p6 + (i % cols) * (tw + g6), l.Panel.y + p6 + (i / cols) * (rowH + g6), tw, rowH);
            }
            else
            {
                float head = fu * 2.8f;
                int columns = 2 * pad + title + head + c + ResearchRows * (c + gap) + gap > avail ? 2 : 1;
                int rows = (ResearchRows + columns - 1) / columns;
                float rowH = Mathf.Min(c * 1.4f, (avail - pad * 2 - title - head - c - gap * (rows + 1)) / rows);
                float col = (ih - (columns - 1) * gap) / columns;
                float full = pad + title + head + gap + rows * (rowH + gap) + c + pad;
                float y = top; float sw = columns == 1 ? Mathf.Max(80, fu * 5.4f) : c;
                l.Panel = new Rect(x, y, w, full); y += pad;
                l.Title = new Rect(x + pad, y, ih, title); y = l.Title.yMax;
                l.Body = new Rect(x + pad, y, ih, head); y = l.Body.yMax + gap;
                l.Rows = new Rect[ResearchRows]; l.Starts = new Rect[ResearchRows];
                for (int i = 0; i < ResearchRows; i++)
                {
                    float rowX = x + pad + (i / rows) * (col + gap), rowY = y + (i % rows) * (rowH + gap);
                    l.Rows[i] = new Rect(rowX, rowY, col - sw - gap, rowH);
                    l.Starts[i] = new Rect(l.Rows[i].xMax + gap, rowY, sw, rowH);
                }
                l.Close = new Rect(x + pad, y + rows * (rowH + gap), ih, c);
            }
            return l;
        }
    }
}

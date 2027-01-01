using System;
using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-301i: what the hero's skill buttons show and where a tapped cast goes. Pure: it reads the state and never writes it; every rule
    // decision stays in FirstMatchKits.
    public static class FirstMatchSkills
    {
        public enum Aim { None, Ground, Enemy }
        public enum Face { Locked, Learn, Passive, Ready, Cooling, Spend, Empty } // AI-535: Spend = SKILL +, Empty = a gap in the row
        public struct Button { public int Skill; public Face Face; public int Seconds, NeedsLevel, Rank; public bool CanRank; }

        public const string ArmPrefix = "skill:";
        public const float SnapCells = 2.5f, PotSnapCells = 1.5f; // how far from the finger a target still takes the cast
        public const int FlareCells = 8, PotCells = 2;            // the lit circle and the blast the rules use
        public const string NoTargetNotice = "No enemy there. Nothing was used.", NoMarkNotice = "No enemy worker or building there. Nothing was used.", RangeNotice = "Too far. Tap inside the ring.", EmptyBlastNotice = "Nobody in the blast. Nothing was used.", BlockedNotice = "The way is blocked. Nothing was used.";

        public static string Short(int id)
        {
            switch (id)
            {
                case FirstMatchKits.RallyingHorn: return "Horn";
                case FirstMatchKits.ShoulderCharge: return "Charge";
                case FirstMatchKits.MarkedQuarry: return "Quarry";
                case FirstMatchKits.RaidersMark: return "Mark";
                case FirstMatchKits.HamstringDart: return "Dart";
                case FirstMatchKits.BannerPlant: return "Banner";
                case FirstMatchKits.SpottersFlare: return "Flare";
                case FirstMatchKits.CaltropLine: return "Caltrops";
                case FirstMatchKits.BloodRush: return "Rush";
                case FirstMatchKits.ThickHide: return "Hide";
                case FirstMatchKits.HurledAxe: return "Axe";
                case FirstMatchKits.PaceBreaker: return "Pace";
                default: return Name(id);
            }
        }

        public static string Name(int id) => FirstMatchKits.Table.Skill(id)?.Name ?? "";

        // AI-535: what rank 2 makes better, with the numbers now and after; "" for a skill without one.
        public static string Rank2Line(int id) => FirstMatchKits.HasRank2(id) ? "Rank 2: " + Change(id) + "." : "";

        public static string Change(int id)
        {
            if (!FirstMatchKits.HasRank2(id)) return "";
            int a = FirstMatchKits.ValueAt(id, 1), b = FirstMatchKits.ValueAt(id, 2);
            string was = FirstMatchKits.IsTimedRank(id) ? Seconds(a) + " s" : a.ToString(), then = FirstMatchKits.IsTimedRank(id) ? Seconds(b) + " s" : b.ToString();
            switch (id)
            {
                case FirstMatchKits.RallyingHorn:
                case FirstMatchKits.PaceBreaker: return "Speed bonus " + was + "% -> " + then + "%";
                case FirstMatchKits.Brace: return "Damage cut " + was + "% -> " + then + "%";
                case FirstMatchKits.BloodRush: return "Extra damage +" + was + " -> +" + then;
                case FirstMatchKits.ThickHide: return "Slows the hero " + was + "% -> " + then + "%";
                case FirstMatchKits.HurledAxe: return "Damage " + was + " -> " + then;
                case FirstMatchKits.FirePot: return "First hit " + was + " -> " + then;
                case FirstMatchKits.Scavenger: return "Heal per kill " + was + " -> " + then;
                default: return "Lasts " + was + " -> " + then;
            }
        }

        // Ticks as seconds: 100 -> "5", 105 -> "5.25". Built from integers, so no culture can change it.
        static string Seconds(int ticks) => ticks % 20 == 0 ? (ticks / 20).ToString() : ticks / 20 + "." + (ticks % 20 * 5).ToString("00").TrimEnd('0');

        // One short line: what the skill does, with the rules' own numbers at `rank`.
        public static string Line(int id, int rank = 1)
        {
            var d = FirstMatchKits.Table.Skill(id); if (d == null) return "";
            int value = FirstMatchKits.ValueAt(id, rank), power = d.Power, rush = FirstMatchKits.BloodRushDamage;
            string s = Seconds(FirstMatchKits.IsTimedRank(id) ? value : d.Duration);
            if (id == FirstMatchKits.BloodRush) rush = value;
            else if (id != FirstMatchKits.ThickHide && !FirstMatchKits.IsTimedRank(id)) power = value;
            switch (id)
            {
                case FirstMatchKits.RallyingHorn: return "Troops near the hero move " + power + "% faster for " + s + " s.";
                case FirstMatchKits.Brace: return "The hero takes " + power + "% less damage for " + s + " s.";
                case FirstMatchKits.BannerPlant: return "Troops by the banner take " + power + " less per hit for " + s + " s.";
                case FirstMatchKits.Quickdraw: return "The hero shoots " + power + "% faster for " + s + " s.";
                case FirstMatchKits.SpottersFlare: return "Lights up hidden land for " + s + " s.";
                case FirstMatchKits.CaltropLine: return "Spikes slow enemies " + power + "% for " + s + " s.";
                case FirstMatchKits.BloodRush: return "Faster and +" + rush + " damage until a kill or " + s + " s.";
                case FirstMatchKits.ThickHide: return "Always: " + power + " less damage per hit, " + value + "% slower.";
                case FirstMatchKits.HurledAxe: return "Throws an axe at one enemy for " + power + " damage.";
                case FirstMatchKits.FirePot: return "Burns enemies where it lands: " + power + ", then more.";
                case FirstMatchKits.Scavenger: return "Always: each kill by the hero heals " + power + " HP.";
                case FirstMatchKits.PaceBreaker: return "Breaks off and runs " + power + "% faster for " + s + " s.";
                case FirstMatchKits.ShoulderCharge: return "Rushes an enemy: " + power + " damage, briefly slowed.";
                case FirstMatchKits.MarkedQuarry: return "Your troops hit it for +" + power + " for " + s + " s.";
                case FirstMatchKits.RaidersMark: return "Worker or building takes +" + power + "% for " + s + " s.";
                case FirstMatchKits.HamstringDart: return "Hits for " + power + " and slows by half for " + s + " s.";
                default: return d.Name + ".";
            }
        }

        public static Aim AimOf(int id)
        {
            switch (id)
            {
                case FirstMatchKits.SpottersFlare: case FirstMatchKits.CaltropLine: case FirstMatchKits.FirePot: return Aim.Ground;
                case FirstMatchKits.HurledAxe: case FirstMatchKits.PinningShot: case FirstMatchKits.MarkedQuarry:
                case FirstMatchKits.ShoulderCharge: case FirstMatchKits.RaidersMark: case FirstMatchKits.HamstringDart: return Aim.Enemy;
                default: return Aim.None;
            }
        }

        public static int Arm(string armed) => armed != null && armed.StartsWith(ArmPrefix, StringComparison.Ordinal) && int.TryParse(armed.Substring(ArmPrefix.Length), out int id) ? id : 0;
        public static string Banner(int id) => id == 0 ? "" : Short(id).ToUpperInvariant() + (AimOf(id) == Aim.Enemy ? ": tap an enemy" : ": tap the ground");

        // True when `u` is the live hero the seat's kit belongs to (a replacement of the other kind has its signature only).
        public static bool KitHero(MatchState s, MatchUnit u)
        {
            if (u == null || u.hp <= 0 || u.team != FirstMatchRaces.PlayerTeam) return false;
            var h = FirstMatchKits.HeroOfSeat(s, u.team); return h != null && h.Kind == u.kind;
        }

        // The buttons of the hero's kit, in slot order; returns how many were written.
        public static int Buttons(MatchState s, MatchUnit hero, Button[] into)
        {
            if (!KitHero(s, hero)) return 0;
            const int team = FirstMatchRaces.PlayerTeam; int n = 0;
            int points = FirstMatchKits.Points(s, team), level = FirstMatchHeroes.LevelOf(s, team, hero.kind), learned = 0;
            for (int i = 0; i < 2 * FirstMatchKits.Slots; i++) if ((s.kits.learned[team] & (1 << i)) != 0) learned++;
            for (int i = 0; i < FirstMatchKits.Slots && n < into.Length; i++)
            {
                int id = s.kits.skill[team * FirstMatchKits.Slots + i]; if (id == 0) continue;
                var b = new Button { Skill = id };
                if (!FirstMatchKits.Learned(s, team, id)) { b.Face = points > 0 ? Face.Learn : Face.Locked; b.NeedsLevel = Math.Max(level + 1, learned + 2); }
                else if (FirstMatchKits.Table.Skill(id).Kind == SkillKinds.Passive) b.Face = Face.Passive;
                else
                {
                    int left = FirstMatchKits.CooldownLeft(s, team, id);
                    b.Face = left > 0 ? Face.Cooling : Face.Ready; b.Seconds = (left + 19) / 20;
                }
                b.Rank = FirstMatchKits.Rank(s, team, id); b.CanRank = FirstMatchKits.CanRank2(s, team, id);
                into[n++] = b;
            }
            return n;
        }

        // AI-535: a point is free and something can take it, and the hero is the kit's own.
        public static bool CanSpend(MatchState s, MatchUnit hero)
        {
            if (!KitHero(s, hero) || FirstMatchKits.Points(s, hero.team) <= 0) return false;
            for (int i = 0; i < FirstMatchKits.Slots; i++)
            {
                int id = s.kits.skill[hero.team * FirstMatchKits.Slots + i];
                if (id != 0 && (!FirstMatchKits.Learned(s, hero.team, id) || FirstMatchKits.CanRank2(s, hero.team, id))) return true;
            }
            return false;
        }

        // AI-535: the row as drawn: the kit's buttons, and while a point can be used SKILL + where the first unlearned skill stood (the other
        // unlearned ones leave their places empty, so a learned button never moves). With all learned it is a fourth place. `into` needs Slots + 1.
        public static int Row(MatchState s, MatchUnit hero, Button[] into)
        {
            int n = Buttons(s, hero, into);
            if (n == 0 || !CanSpend(s, hero)) return n;
            var spend = new Button { Face = Face.Spend, Seconds = FirstMatchKits.Points(s, hero.team) };
            bool placed = false;
            for (int i = 0; i < n; i++)
            {
                if (into[i].Face != Face.Learn && into[i].Face != Face.Locked) continue;
                into[i] = placed ? new Button { Face = Face.Empty } : spend; placed = true;
            }
            if (!placed) into[n++] = spend;
            return n;
        }

        public static bool CanCast(Button b) => b.Face == Face.Ready;
        public static string FaceNote(Button b) =>
            b.Face == Face.Locked ? "Level " + b.NeedsLevel : b.Face == Face.Cooling ? b.Seconds + "s" :
            b.Face == Face.Passive ? "ON" : "";

        // The briefing shows the starting kit. Carry-over spends its points in kit order.
        public static int BriefingLearned(int level, int[] kit, int[] carried, out int spent)
        {
            int mask = 0;
            spent = 0;
            for (int i = 0; i < kit.Length && spent < level - 1; i++)
            {
                if (Array.IndexOf(carried, kit[i]) < 0) continue;
                mask |= 1 << i;
                spent++;
            }
            if (level >= FirstMatchKits.Rank2Level)
            {
                for (int i = 0; i < kit.Length && spent < level - 1; i++)
                    if ((mask & (1 << i)) != 0 && FirstMatchKits.HasRank2(kit[i]) &&
                        Array.IndexOf(carried, kit[i] + FirstMatchKits.Rank2Order) >= 0) spent++;
            }
            return mask;
        }

        // The sheet's button for a skill, or the words that stand in its place.
        public const string LearnLabel = "LEARN", RankLabel = "RANK 2", RankDone = "Rank 2", LearnedWord = "Learned";
        public static readonly string LevelWord = "Level " + FirstMatchKits.Rank2Level;
        public static string SheetWord(Button b) =>
            b.Face == Face.Locked ? FaceNote(b) : b.Face == Face.Learn ? LearnLabel : b.CanRank ? RankLabel : b.Rank == 2 ? RankDone :
            FirstMatchKits.HasRank2(b.Skill) ? LevelWord : LearnedWord;
        public static bool SheetTakes(Button b) => b.Face == Face.Learn || b.CanRank;
        // What it does now; a learned skill that has a rank 2 to come shows the change instead.
        public static string SheetText(Button b) =>
            KeepSeconds(b.Rank == 1 && FirstMatchKits.HasRank2(b.Skill) ? Change(b.Skill) + "." : Line(b.Skill, Math.Max(1, b.Rank)));
        // "6 s" never breaks between the number and the unit.
        static string KeepSeconds(string text) => text.Replace(" s.", "\u00a0s.").Replace(" s ", "\u00a0s ");

        // Why the button does nothing but explain itself; "" when a tap learns or casts.
        public static string Reason(Button b)
        {
            switch (b.Face)
            {
                case Face.Locked: return "Unlocks at level " + b.NeedsLevel + ".";
                case Face.Passive: return Name(b.Skill) + " is learned. " + Line(b.Skill, b.Rank);
                case Face.Cooling: return Name(b.Skill) + " is ready in " + b.Seconds + " s.";
                default: return "";
            }
        }

        // The row: left of DESELECT, on its line. With ARMY beside them DESELECT gives up some width (it keeps its right edge and its words).
        public const float DeselectWidth = 100f, ArmyWidth = 70f, MaxWidth = 90f;
        public static UnityEngine.Rect Deselect(HudLayout h, bool army)
        {
            var d = h.Deselect; if (army && d.width > DeselectWidth) d.xMin = d.xMax - DeselectWidth;
            return d;
        }

        public static UnityEngine.Rect Deselect(HudLayout h, int skills, bool army)
        {
            var d = Deselect(h, army || skills > FirstMatchKits.Slots);
            float touch = 48 * h.UnitsPerCss;
            int others = skills + (army ? 1 : 0);
            float usable = d.xMax - h.InsetL - FirstMatchHud.Margin - others * (touch + h.GapX);
            d.xMin = d.xMax - Math.Min(d.width, Math.Max(touch, usable));
            return d;
        }

        public static float ArmyWidthFor(HudLayout h, int skills)
        {
            float touch = 48 * h.UnitsPerCss;
            float usable = h.Deselect.x - h.InsetL - FirstMatchHud.Margin - skills * (touch + h.GapX) - h.GapX;
            return Math.Min(Math.Max(touch, ArmyWidth), Math.Max(touch, usable));
        }

        public static UnityEngine.Rect ButtonRect(HudLayout h, int i, int n, bool army)
        {
            var d = Deselect(h, n, army);
            float left = h.InsetL + FirstMatchHud.Margin, right = d.xMin - h.GapX - (army ? ArmyWidthFor(h, n) + h.GapX : 0f);
            float w = Math.Min(MaxWidth, (right - left - (n - 1) * h.GapX) / n);
            return new UnityEngine.Rect(left + i * (w + h.GapX), d.y, w, d.height);
        }

        static long Px2(long dx, long dy) => (dx * dx + dy * dy) * FirstMatchCombat.UnitsPerCell * FirstMatchCombat.UnitsPerCell;
        public static bool InRange(MatchUnit hero, int skill, int x, int y)
        {
            long r = FirstMatchKits.Table.Skill(skill).Radius; return Px2(x - hero.x, y - hero.y) <= r * r;
        }

        // Where a tap on (x, y) sends the cast: the nearest valid visible target under the finger, else the ground. "" and the aim cell, or the
        // words to show; in that case nothing is sent, so no cooldown is spent.
        public static string Snap(MatchState s, MatchUnit hero, int skill, int x, int y, out int ax, out int ay, out int target)
        {
            ax = x; ay = y; target = 0;
            var aim = AimOf(skill);
            if (aim == Aim.None) { ax = hero.x; ay = hero.y; return ""; }
            float reach = aim == Aim.Enemy ? SnapCells : skill == FirstMatchKits.FirePot ? PotSnapCells : -1f;
            MatchUnit best = null; float bd = reach * reach;
            if (reach >= 0f) Nearest(s, hero, skill, x, y, s.units, ref best, ref bd);
            // AI-301g: the two skills the rules also let fall on a building
            if (skill == FirstMatchKits.ShoulderCharge || skill == FirstMatchKits.RaidersMark) Nearest(s, hero, skill, x, y, s.buildings, ref best, ref bd);
            if (best != null) { ax = best.x; ay = best.y; target = best.id; }
            else if (aim == Aim.Enemy) return skill == FirstMatchKits.RaidersMark ? NoMarkNotice : NoTargetNotice;
            else if (!InRange(hero, skill, x, y)) return RangeNotice;
            // AI-301j: what the rules would refuse is refused here, so that nothing looks cast that was not
            if ((skill == FirstMatchKits.FirePot || skill == FirstMatchKits.CaltropLine) && !FirstMatchTerrain.IsPassable(s, ax, ay)) return BlockedNotice;
            return skill == FirstMatchKits.FirePot && !FirstMatchKits.BlastHasEnemy(s, hero, ax, ay) ? EmptyBlastNotice : "";
        }

        static void Nearest(MatchState s, MatchUnit hero, int skill, int x, int y, System.Collections.Generic.List<MatchUnit> from, ref MatchUnit best, ref float bd)
        {
            foreach (var e in from)
            {
                if (e.team == hero.team || e.hp <= 0) continue;
                if (skill == FirstMatchKits.RaidersMark && FirstMatchRaces.RoleOf(e.kind) != Role.Worker && !FirstMatchRaces.Of(e.kind).IsStructure) continue;
                float dx = e.x - x, dy = e.y - y, d = dx * dx + dy * dy;
                if (d > bd || best != null && d == bd && e.id > best.id || !InRange(hero, skill, e.x, e.y) || !FirstMatchSimulation.CanSee(s, hero, e)) continue;
                best = e; bd = d;
            }
        }

        // The four cells of a caltrop line aimed at (x, y): the rules lay it across the aim, snapped to eight headings. `seat` is the seat the rules
        // know the hero by (the joiner of a room is seat 1); it only decides which way a line aimed at the hero's own cell lies.
        public static void Caltrops(MatchUnit hero, int x, int y, UnityEngine.Vector2Int[] into, int seat)
        {
            int dx = x - hero.x, dy = y - hero.y; if (dx == 0 && dy == 0) dx = seat == 0 ? 1 : -1;
            int hx = Math.Abs(dx) * 1000 >= Math.Abs(dy) * 414 ? Math.Sign(dx) : 0, hy = Math.Abs(dy) * 1000 >= Math.Abs(dx) * 414 ? Math.Sign(dy) : 0;
            for (int i = 0; i < 4; i++) into[i] = new UnityEngine.Vector2Int(x - hy * (i - 1), y + hx * (i - 1));
        }
    }
}

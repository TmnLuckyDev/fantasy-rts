using System;
using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-301i: what the hero's skill buttons show and where a tapped cast goes. Pure: it reads the state and never writes it; every rule
    // decision stays in FirstMatchKits.
    public static class FirstMatchSkills
    {
        public enum Aim { None, Ground, Enemy }
        public enum Face { Locked, Learn, Passive, Ready, Cooling }
        public struct Button { public int Skill; public Face Face; public int Seconds, NeedsLevel; }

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

        // One short line: what the skill does, with the rules' own numbers.
        public static string Line(int id)
        {
            var d = FirstMatchKits.Table.Skill(id); if (d == null) return "";
            int s = d.Duration / 20;
            switch (id)
            {
                case FirstMatchKits.RallyingHorn: return "Troops near the hero move " + d.Power + "% faster for " + s + " s.";
                case FirstMatchKits.Brace: return "The hero takes " + d.Power + "% less damage for " + s + " s.";
                case FirstMatchKits.BannerPlant: return "Troops by the banner take " + d.Power + " less per hit for " + s + " s.";
                case FirstMatchKits.Quickdraw: return "The hero shoots " + d.Power + "% faster for " + s + " s.";
                case FirstMatchKits.SpottersFlare: return "Lights up hidden land for " + s + " s.";
                case FirstMatchKits.CaltropLine: return "Spikes slow enemies " + d.Power + "% for " + s + " s.";
                case FirstMatchKits.BloodRush: return "Faster and +" + FirstMatchKits.BloodRushDamage + " damage until a kill or " + s + " s.";
                case FirstMatchKits.ThickHide: return "Always: " + d.Power + " less damage per hit, a little slower.";
                case FirstMatchKits.HurledAxe: return "Throws an axe at one enemy for " + d.Power + ".";
                case FirstMatchKits.FirePot: return "Burns enemies where it lands: " + d.Power + ", then more.";
                case FirstMatchKits.Scavenger: return "Always: each kill by the hero heals " + d.Power + " HP.";
                case FirstMatchKits.PaceBreaker: return "Breaks off and runs " + d.Power + "% faster for " + s + " s.";
                case FirstMatchKits.ShoulderCharge: return "Rushes an enemy: " + d.Power + " damage, briefly slowed.";
                case FirstMatchKits.MarkedQuarry: return "Your troops hit it for +" + d.Power + " for " + s + " s.";
                case FirstMatchKits.RaidersMark: return "Worker or building takes +" + d.Power + "% for " + s + " s.";
                case FirstMatchKits.HamstringDart: return "Hits for " + d.Power + " and slows by half for " + s + " s.";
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
            for (int i = 0; i < FirstMatchKits.Slots; i++) if ((s.kits.learned[team] & (1 << i)) != 0) learned++;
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
                into[n++] = b;
            }
            return n;
        }

        // Why the button does nothing but explain itself; "" when a tap learns or casts.
        public static string Reason(Button b)
        {
            switch (b.Face)
            {
                case Face.Locked: return Name(b.Skill) + " can be learned at level " + b.NeedsLevel + ". " + Line(b.Skill);
                case Face.Passive: return Name(b.Skill) + " is learned. " + Line(b.Skill);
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

        public static UnityEngine.Rect ButtonRect(HudLayout h, int i, int n, bool army)
        {
            var d = Deselect(h, army);
            float left = h.InsetL + FirstMatchHud.Margin, right = d.xMin - h.GapX - (army ? ArmyWidth + h.GapX : 0f);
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

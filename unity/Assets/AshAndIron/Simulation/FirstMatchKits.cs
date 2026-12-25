using System;

namespace AshAndIron.Game.Rules
{
    // AI-301c: the skills a validated HeroLoadout adds to a seat's hero. The loadout says which kit skills the seat's hero CAN learn; a point for each
    // level above 1 learns one (LearnSkill), and SkillCast uses an active one. Only the skills below have a rule; a loadout naming any other skill,
    // another race's hero, rank 2 or more than the budget is dropped whole, so the seat plays with today's hero. Without a kit nothing here runs and
    // the block stays version 0: not saved, not hashed. The Quantum twin is WorldKits.cs. Ticks at 20 Hz, radius in Phaser px.
    [Serializable]
    public sealed class MatchKits
    {
        public int version;                                 // FirstMatchKits.Version; 0 = no seat has a kit
        public int[] hero = new int[2];                     // by seat: HeroDef.Id, 0 = none
        public int[] skill = new int[2 * FirstMatchKits.Slots];  // seat * Slots + slot: skill id, ascending, 0 = empty
        public int[] learned = new int[2];                  // by seat: bit per slot; kept through the hero's death, as its XP is
        public int[] ready = new int[2 * FirstMatchKits.Slots];  // tick from which the slot may be cast again
        public int[] until = new int[2 * FirstMatchKits.Slots];  // the slot's effect holds while tick < until
        public int[] data = new int[2 * FirstMatchKits.Slots];   // what the effect is tied to: Banner Plant's cell (x | y << 16), Pinning Shot's target id
    }

    public static class FirstMatchKits
    {
        public const int Version = 1, Slots = HeroTable.MaxSlots - 1; // the signature is not a kit slot
        public const int RallyingHorn = 20, Brace = 21, BannerPlant = 23, LastStand = 24, PinningShot = 25, Quickdraw = 26, BloodRush = 30, CleavingSwing = 31, ThickHide = 32, IntimidatingRoar = 33, HurledAxe = 34, Scavenger = 36;
        // Design section 7 numbers that the draft table has no column for.
        public const int BloodRushDamage = 5, ThickHideSlowPercent = 5, LastStandBelowPercent = 30, PinningSlowPercent = 40;
        public const string CastOk = "", CastNoSkill = "no_skill", CastNotLearned = "not_learned", CastLearned = "already_learned", CastNoPoints = "no_points", CastPassive = "passive";

        // det-ok: built once, read-only afterwards. The skills with a rule; numbers come from HeroTables.Draft (design section 7).
        static readonly int[] Supported = { RallyingHorn, Brace, BannerPlant, LastStand, PinningShot, Quickdraw, BloodRush, CleavingSwing, ThickHide, IntimidatingRoar, HurledAxe, Scavenger };
        // det-ok: built once, read-only afterwards. Today's heroes, each with the supported skills of its draft pool; no rank 2 (the design gives no rider numbers).
        public static readonly HeroTable Table = Build();

        static HeroTable Build()
        {
            var live = HeroTables.Live; var draft = HeroTables.Draft;
            var heroes = new HeroDef[live.Heroes.Length];
            for (int i = 0; i < heroes.Length; i++)
            {
                var h = live.Heroes[i];
                var pool = Array.FindAll(draft.Hero(h.Id).Pool, id => Array.IndexOf(Supported, id) >= 0);
                heroes[i] = new HeroDef(h.Id, h.Key, h.Race, h.Kind, h.Role, h.Signature, h.Innate, pool);
            }
            var skills = new SkillDef[live.Skills.Length + Supported.Length];
            for (int i = 0; i < skills.Length; i++)
            {
                var k = i < live.Skills.Length ? live.Skills[i] : draft.Skill(Supported[i - live.Skills.Length]);
                skills[i] = new SkillDef(k.Id, k.Key, k.Name, k.Kind, k.Tier, k.Prereq, 1, k.Cooldown, k.Duration, k.Radius, k.Power, k.Count, k.Cost, k.Effect);
            }
            return new HeroTable("kit-1", draft.Budget, heroes, skills);
        }

        // Match start: each seat's input is validated against its race; illegal, absent or signature-only input leaves the seat as today.
        public static void Apply(MatchState s, HeroLoadout seat0, HeroLoadout seat1)
        {
            s.kits = new MatchKits();
            Seat(s, 0, seat0); Seat(s, 1, seat1);
        }

        static void Seat(MatchState s, int team, HeroLoadout input)
        {
            if (input == null) return;
            var r = HeroLoadoutRules.Validate(Table, FirstMatchRaces.RaceOf(s, team), input);
            if (!r.Legal) return;
            var hero = Table.Hero(r.Applied.Hero); int n = 0;
            for (int i = 0; i < HeroTable.MaxSlots; i++)
            {
                int id = r.Applied.Skills[i]; if (id == 0 || id == hero.Signature) continue;
                s.kits.skill[team * Slots + n++] = id;
            }
            if (n == 0) return;
            s.kits.hero[team] = hero.Id; s.kits.version = Version;
        }

        // A loaded save is checked like a new loadout: a block that does not fit its own seats is dropped.
        public static MatchKits Clean(MatchState s, MatchKits k)
        {
            if (k == null || k.version != Version || k.hero == null || k.hero.Length != 2 || k.skill == null || k.skill.Length != 2 * Slots ||
                k.learned == null || k.learned.Length != 2 || k.ready == null || k.ready.Length != 2 * Slots || k.until == null || k.until.Length != 2 * Slots || k.data == null || k.data.Length != 2 * Slots) return new MatchKits();
            for (int team = 0; team < 2; team++)
            {
                if (k.hero[team] == 0) continue;
                var hero = Table.Hero(k.hero[team]); bool fits = hero != null && hero.Race == FirstMatchRaces.RaceOf(s, team);
                for (int i = 0; fits && i < Slots; i++) { int id = k.skill[team * Slots + i]; fits = id == 0 || Array.IndexOf(hero.Pool, id) >= 0; }
                if (!fits) return new MatchKits();
                k.learned[team] &= (1 << Slots) - 1;
            }
            return k;
        }

        static bool Any(MatchState s) => s.kits != null && s.kits.version == Version;

        // The seat's kit hero definition, or null when the seat has no kit.
        public static HeroDef HeroOfSeat(MatchState s, int team) => Any(s) && team >= 0 && team < 2 && s.kits.hero[team] != 0 ? Table.Hero(s.kits.hero[team]) : null;

        public static int SlotOf(MatchState s, int team, int skillId)
        {
            if (HeroOfSeat(s, team) == null || skillId == 0) return -1;
            for (int i = 0; i < Slots; i++) if (s.kits.skill[team * Slots + i] == skillId) return i;
            return -1;
        }

        public static bool Learned(MatchState s, int team, int skillId) { int i = SlotOf(s, team, skillId); return i >= 0 && (s.kits.learned[team] & (1 << i)) != 0; }
        public static int CooldownLeft(MatchState s, int team, int skillId) { int i = SlotOf(s, team, skillId); return i < 0 ? 0 : Math.Max(0, s.kits.ready[team * Slots + i] - s.tick); }

        // Unspent points: one for each level above 1 of the kit hero.
        public static int Points(MatchState s, int team)
        {
            var hero = HeroOfSeat(s, team); if (hero == null) return 0;
            int n = FirstMatchHeroes.LevelOf(s, team, hero.Kind) - 1;
            for (int i = 0; i < Slots; i++) if ((s.kits.learned[team] & (1 << i)) != 0) n--;
            return Math.Max(0, n);
        }

        // A learned skill's effect for the unit kind of the seat's kit hero.
        static bool Knows(MatchState s, int team, string kind, int skillId) => Learned(s, team, skillId) && HeroOfSeat(s, team).Kind == kind;
        static bool Open(MatchState s, int team, string kind, int skillId) => Knows(s, team, kind, skillId) && s.tick < s.kits.until[team * Slots + SlotOf(s, team, skillId)];

        // LearnSkill: acts for the seat, so a fallen hero's points can still be spent.
        public static string TryLearn(MatchState s, int team, int skillId, out string reason)
        {
            reason = FirstMatchHeroes.CastEnded;
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return "Match ended. Tap NEW to start another match.";
            int i = SlotOf(s, team, skillId);
            if (i < 0) { reason = CastNoSkill; return "That skill is not in your loadout."; }
            if (Learned(s, team, skillId)) { reason = CastLearned; return "Already learned."; }
            if (Points(s, team) <= 0) { reason = CastNoPoints; return "No skill point to spend."; }
            s.kits.learned[team] |= 1 << i; reason = CastOk; return "";
        }

        // SkillCast: (x, y) aims Hurled Axe and Pinning Shot (within range of the hero): the visible enemy nearest that cell is struck. Banner Plant
        // stands where the hero is; the other skills work on the hero. All of them ignore (x, y). A refusal changes nothing.
        public static string TryCast(MatchState s, int team, int heroId, int skillId, int x, int y, out string reason)
        {
            reason = FirstMatchHeroes.CastEnded;
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return "Match ended. Tap NEW to start another match.";
            var u = FirstMatchSimulation.Find(s, heroId);
            reason = FirstMatchHeroes.CastNotHero;
            if (u == null || u.team != team || !FirstMatchRaces.IsHero(u.kind)) return "Select your hero first.";
            if (u.hp <= 0) { reason = FirstMatchHeroes.CastDead; return "The hero has fallen."; }
            int i = SlotOf(s, team, skillId);
            if (i < 0 || HeroOfSeat(s, team).Kind != u.kind) { reason = CastNoSkill; return "That hero does not have this skill."; }
            if (!Learned(s, team, skillId)) { reason = CastNotLearned; return "Learn the skill first."; }
            var d = Table.Skill(skillId);
            if (d.Kind == SkillKinds.Passive) { reason = CastPassive; return d.Name + " works on its own."; }
            int at = team * Slots + i;
            if (s.tick < s.kits.ready[at]) { reason = FirstMatchHeroes.CastCooldown; return d.Name + " is on cooldown."; }
            if (skillId == HurledAxe || skillId == PinningShot)
            {
                long r2 = (long)d.Radius * d.Radius; const long px2 = (long)FirstMatchCombat.UnitsPerCell * FirstMatchCombat.UnitsPerCell;
                long ax = x - u.x, ay = y - u.y;
                if ((ax * ax + ay * ay) * px2 > r2) { reason = FirstMatchHeroes.CastRange; return "Out of range."; }
                MatchUnit target = null; long best = 0;
                foreach (var e in s.units)
                {
                    if (e.team == team || e.hp <= 0 || FirstMatchAbilities.Px2(u, e) > r2 || !FirstMatchSimulation.CanSee(s, u, e)) continue;
                    long dx = e.x - x, dy = e.y - y, c = dx * dx + dy * dy;
                    if (target == null || c < best || c == best && e.id < target.id) { target = e; best = c; }
                }
                if (target == null) { reason = FirstMatchAbilities.NoTarget; return "No visible enemy within reach."; }
                FirstMatchSimulation.SkillHit(s, team, u.kind, target, d.Power);
                if (skillId == PinningShot) s.kits.data[at] = target.id;
            }
            if (skillId == BannerPlant) s.kits.data[at] = u.x | u.y << 16;
            s.kits.ready[at] = s.tick + d.Cooldown; s.kits.until[at] = d.Duration > 0 ? s.tick + d.Duration : 0;
            FirstMatchCombat.RevealAmbusher(s, u);
            reason = CastOk; return "";
        }

        // Once per step: like the classic hero timers, a fallen hero's cooldowns and windows end; what it learned stays.
        public static void Tick(MatchState s)
        {
            if (!Any(s)) return;
            for (int team = 0; team < 2; team++)
            {
                if (HeroOfSeat(s, team) == null) continue;
                var u = LiveKitHero(s, team);
                if (u != null) { StepLastStand(s, team, u); continue; }
                for (int i = 0; i < Slots; i++) { s.kits.ready[team * Slots + i] = 0; s.kits.until[team * Slots + i] = 0; }
            }
        }

        // Last Stand: a hero below 30 percent HP heals Power percent of its max HP, spread evenly over Duration ticks; once per Cooldown.
        static void StepLastStand(MatchState s, int team, MatchUnit u)
        {
            if (!Knows(s, team, u.kind, LastStand)) return;
            var d = Table.Skill(LastStand); int at = team * Slots + SlotOf(s, team, LastStand), max = FirstMatchProgression.MaxHp(s, u);
            if (s.tick >= s.kits.ready[at] && u.hp * 100 < max * LastStandBelowPercent) { s.kits.ready[at] = s.tick + d.Cooldown; s.kits.until[at] = s.tick + d.Duration; }
            else if (s.tick <= s.kits.until[at])
            {
                int total = max * d.Power / 100, elapsed = s.tick - (s.kits.until[at] - d.Duration);
                u.hp = Math.Min(max, u.hp + total * elapsed / d.Duration - total * (elapsed - 1) / d.Duration);
            }
        }

        static MatchUnit LiveKitHero(MatchState s, int team)
        {
            var hero = HeroOfSeat(s, team); if (hero == null) return null;
            for (int i = 0; i < s.units.Count; i++) { var u = s.units[i]; if (u.team == team && u.hp > 0 && u.kind == hero.Kind) return u; }
            return null;
        }

        // ---- the effects, each read where the rule applies it; all neutral without a kit ----

        // Brace: the hero takes Power percent less, on top of any other scaling.
        public static int IncomingPercent(MatchState s, MatchUnit target, int percent) =>
            Any(s) && Open(s, target.team, target.kind, Brace) ? percent * (100 - Table.Skill(Brace).Power) / 100 : percent;

        // One movement tick whenever floor(tick * percent / 100) advances.
        static int Beat(int tick, int percent) { long t = tick; return (t * percent) / 100 != ((t - 1) * percent) / 100 ? 1 : 0; }

        // The movement ticks a kit adds (or, negative, takes) this step. Rallying Horn: allied land troops within Radius of the live hero.
        // Blood Rush: the hero is Power percent faster. Thick Hide: the hero is 5 percent slower.
        public static int SpeedStep(MatchState s, MatchUnit u)
        {
            if (!Any(s)) return 0;
            int step = 0;
            var hero = HeroOfSeat(s, u.team);
            if (hero != null)
            {
                if (Open(s, u.team, hero.Kind, RallyingHorn) && FirstMatchAbilities.Troop(u))
                {
                    var d = Table.Skill(RallyingHorn); var c = LiveKitHero(s, u.team);
                    if (c != null && FirstMatchAbilities.Px2(c, u) <= (long)d.Radius * d.Radius) step += Beat(s.tick, d.Power);
                }
                if (Open(s, u.team, u.kind, BloodRush)) step += Beat(s.tick, Table.Skill(BloodRush).Power);
                if (Knows(s, u.team, u.kind, ThickHide)) step -= Beat(s.tick, ThickHideSlowPercent);
            }
            int other = 1 - u.team; var archer = HeroOfSeat(s, other);
            if (archer != null && Open(s, other, archer.Kind, PinningShot) && s.kits.data[other * Slots + SlotOf(s, other, PinningShot)] == u.id) step -= Beat(s.tick, PinningSlowPercent);
            return step;
        }

        // What a kit adds to one ordinary hit, before the target's armor scaling. Blood Rush: the hero hits for 5 more. Thick Hide: the hero takes
        // Power less. Banner Plant: allied land troops within Radius of the banner take Power less. Intimidating Roar: an enemy unit within Radius
        // of the roaring hero hits for Power less.
        public static int HitBonus(MatchState s, int team, string kind, int attacker, MatchUnit target)
        {
            if (!Any(s)) return 0;
            int bonus = 0;
            if (Open(s, team, kind, BloodRush)) bonus += BloodRushDamage;
            if (Knows(s, target.team, target.kind, ThickHide)) bonus -= Table.Skill(ThickHide).Power;
            var banner = HeroOfSeat(s, target.team);
            if (banner != null && Open(s, target.team, banner.Kind, BannerPlant) && FirstMatchAbilities.Troop(target))
            {
                var d = Table.Skill(BannerPlant); int cell = s.kits.data[target.team * Slots + SlotOf(s, target.team, BannerPlant)];
                long dx = target.x - (cell & 0xFFFF), dy = target.y - (cell >> 16); const long px = FirstMatchCombat.UnitsPerCell;
                if ((dx * dx + dy * dy) * px * px <= (long)d.Radius * d.Radius) bonus -= d.Power;
            }
            int other = 1 - team;
            var roarer = HeroOfSeat(s, other);
            if (roarer != null && Open(s, other, roarer.Kind, IntimidatingRoar))
            {
                var d = Table.Skill(IntimidatingRoar); var c = LiveKitHero(s, other);
                for (int i = 0; c != null && i < s.units.Count; i++)
                {
                    var u = s.units[i]; if (u.id != attacker) continue;
                    if (u.hp > 0 && FirstMatchAbilities.Px2(c, u) <= (long)d.Radius * d.Radius) bonus -= d.Power;
                    break;
                }
            }
            return bonus;
        }

        // Cleaving Swing: the damage the hero's melee hit of `damage` also deals to each other enemy unit beside the target; 0 = no splash.
        public static int CleaveDamage(MatchState s, int team, string kind, int damage) =>
            Any(s) && Knows(s, team, kind, CleavingSwing) ? FirstMatchCombat.Scaled(damage, Table.Skill(CleavingSwing).Power) : 0;

        // Quickdraw: the hero's attack cooldown is Power percent faster.
        public static int AttackCooldown(MatchState s, MatchUnit u, int ticks) =>
            Any(s) && Open(s, u.team, u.kind, Quickdraw) ? ticks * 100 / (100 + Table.Skill(Quickdraw).Power) : ticks;

        // A kill by the hero (ordinary or skill hit): Scavenger restores Power HP, and Blood Rush ends.
        public static void OnKill(MatchState s, int team, string kind)
        {
            if (!Any(s)) return;
            if (Open(s, team, kind, BloodRush)) s.kits.until[team * Slots + SlotOf(s, team, BloodRush)] = 0;
            if (!Knows(s, team, kind, Scavenger)) return;
            var u = LiveKitHero(s, team);
            if (u != null) u.hp = Math.Min(FirstMatchProgression.MaxHp(s, u), u.hp + Table.Skill(Scavenger).Power);
        }
    }
}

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
        public int[] data = new int[2 * FirstMatchKits.Slots];   // what the effect is tied to: Banner Plant's cell (x | y << 16), target id, or a cell with a line direction
        public int[] burn;                                  // four Fire Pot victims per seat, allocated only with Fire Pot
    }

    public static partial class FirstMatchKits
    {
        public const int Version = 1, Slots = HeroTable.MaxSlots - 1; // the signature is not a kit slot
        public const int RallyingHorn = 20, Brace = 21, ShoulderCharge = 22, BannerPlant = 23, LastStand = 24, PinningShot = 25, Quickdraw = 26, SpottersFlare = 27, CaltropLine = 28, MarkedQuarry = 29, BloodRush = 30, CleavingSwing = 31, ThickHide = 32, IntimidatingRoar = 33, HurledAxe = 34, FirePot = 35, Scavenger = 36, PaceBreaker = 37, RaidersMark = 38, HamstringDart = 39;
        // Design section 7 numbers that the draft table has no column for.
        public const int BloodRushDamage = 5, ThickHideSlowPercent = 5, LastStandBelowPercent = 30, PinningSlowPercent = 40;
        public const string CastOk = "", CastNoSkill = "no_skill", CastNotLearned = "not_learned", CastLearned = "already_learned", CastNoPoints = "no_points", CastPassive = "passive";

        // det-ok: built once, read-only afterwards. The skills with a rule; numbers come from HeroTables.Draft (design section 7).
        static readonly int[] Supported = { RallyingHorn, Brace, ShoulderCharge, BannerPlant, LastStand, PinningShot, Quickdraw, SpottersFlare, CaltropLine, MarkedQuarry, BloodRush, CleavingSwing, ThickHide, IntimidatingRoar, HurledAxe, FirePot, Scavenger, PaceBreaker, RaidersMark, HamstringDart };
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
                heroes[i] = new HeroDef(h.Id, h.Key, h.Race, h.Kind, h.Role, h.Signature, h.Innate, pool, draft.Hero(h.Id).Standard);
            }
            var skills = new SkillDef[live.Skills.Length + Supported.Length];
            for (int i = 0; i < skills.Length; i++)
            {
                var k = i < live.Skills.Length ? live.Skills[i] : draft.Skill(Supported[i - live.Skills.Length]);
                skills[i] = new SkillDef(k.Id, k.Key, k.Name, k.Kind, k.Tier, k.Prereq, 1, k.Cooldown, k.Duration, k.Id switch
                {
                    SpottersFlare => 160, MarkedQuarry => 128, RaidersMark => 96, HamstringDart => 128, _ => k.Radius
                }, k.Power, k.Count, k.Cost, k.Effect);
            }
            return new HeroTable("kit-1", draft.Budget, heroes, skills);
        }

        // Match start: each seat's input is validated against its race; illegal, absent or signature-only input leaves the seat as today.
        // AI-301i: with `standard` a seat without a loadout of its own takes the Standard kit of its starting hero; a match without one has no kit.
        public static void Apply(MatchState s, HeroLoadout seat0, HeroLoadout seat1, bool standard = false)
        {
            s.kits = new MatchKits();
            if (standard && FirstMatchSettings.HeroStart(s)) { seat0 ??= Standard(s, 0); seat1 ??= Standard(s, 1); }
            Seat(s, 0, seat0); Seat(s, 1, seat1);
        }

        static HeroLoadout Standard(MatchState s, int team)
        {
            var hero = Table.Hero(FirstMatchRaces.RaceOf(s, team), (int)(s.settings.heroes[team] == 1 ? Role.Pathfinder : Role.Vanguard));
            return hero == null ? null : HeroLoadoutRules.StandardKit(Table, hero.Id);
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
            if (SlotOf(s, team, FirePot) >= 0 && s.kits.burn == null) s.kits.burn = new int[8];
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
                k.learned[team] = CleanLearned(k, team); // AI-535
            }
            bool fire = Array.IndexOf(k.skill, FirePot) >= 0;
            if (fire && (k.burn == null || k.burn.Length != 8)) return new MatchKits();
            if (!fire) k.burn = null;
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
            for (int i = 0; i < 2 * Slots; i++) if ((s.kits.learned[team] & (1 << i)) != 0) n--; // AI-535: rank 2 costs a point too
            return Math.Max(0, n);
        }

        // A learned skill's effect for the unit kind of the seat's kit hero.
        static bool Knows(MatchState s, int team, string kind, int skillId) => Learned(s, team, skillId) && HeroOfSeat(s, team).Kind == kind;
        static bool Open(MatchState s, int team, string kind, int skillId) => Knows(s, team, kind, skillId) && s.tick < s.kits.until[team * Slots + SlotOf(s, team, skillId)];

        static bool FallenKitHero(MatchState s, int team) => FirstMatchHeroes.Fallen(s, team, HeroOfSeat(s, team)?.Kind);

        // A fallen normal-match hero keeps its learned skills and ranks until it returns.
        public static string TryLearn(MatchState s, int team, int skillId, out string reason)
        {
            reason = FirstMatchHeroes.CastEnded;
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return "Match ended. Tap NEW to start another match.";
            if (FallenKitHero(s, team)) { reason = FirstMatchHeroes.CastDead; return "The hero has fallen."; }
            if (skillId > Rank2Order) return TryRank2(s, team, skillId - Rank2Order, out reason); // AI-535
            int i = SlotOf(s, team, skillId);
            if (i < 0) { reason = CastNoSkill; return "That skill is not in your loadout."; }
            if (Learned(s, team, skillId)) { reason = CastLearned; return "Already learned."; }
            if (Points(s, team) <= 0) { reason = CastNoPoints; return "No skill point to spend."; }
            s.kits.learned[team] |= 1 << i; reason = CastOk; return "";
        }

        // SkillCast uses grid aim for ground and enemy-targeted skills. A refusal changes nothing.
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
                long ax = (long)x - u.x, ay = (long)y - u.y;
                // AI-301j: bounded before squaring, so that no coordinate of an order can wrap into range
                if (Math.Abs(ax) > d.Radius || Math.Abs(ay) > d.Radius || (ax * ax + ay * ay) * px2 > r2) { reason = FirstMatchHeroes.CastRange; return "Out of range."; }
                MatchUnit target = null; long best = 0;
                foreach (var e in s.units)
                {
                    if (e.team == team || e.hp <= 0 || FirstMatchAbilities.Px2(u, e) > r2 || !FirstMatchSimulation.CanSee(s, u, e)) continue;
                    long dx = e.x - x, dy = e.y - y, c = dx * dx + dy * dy;
                    if (target == null || c < best || c == best && e.id < target.id) { target = e; best = c; }
                }
                // AI-301j: the aim has to be at the enemy, as the preview demands (2.5 cells)
                if (target == null || best * 4 > AimSnapHalfCells * AimSnapHalfCells) { reason = FirstMatchAbilities.NoTarget; return "No visible enemy within reach."; }
                FirstMatchSimulation.SkillHit(s, team, u.kind, target, Value(s, team, skillId));
                if (skillId == PinningShot) s.kits.data[at] = target.id;
            }
            reason = CastPoolSkill(s, u, d, at, x, y);
            if (reason != CastOk)
                return reason == FirstMatchHeroes.CastRange ? "Out of range." :
                    reason == "blocked" ? "The way is blocked." :
                    reason == "hidden" ? "That ground is hidden." : FirstMatchAbilities.Notice(reason);
            if (skillId == BannerPlant) s.kits.data[at] = u.x | u.y << 16;
            int lasts = DurationOf(s, team, d);
            s.kits.ready[at] = s.tick + d.Cooldown; s.kits.until[at] = lasts > 0 ? s.tick + lasts : 0;
            FirstMatchCombat.RevealAmbusher(s, u);
            reason = CastOk; return "";
        }

        public const int AimSnapHalfCells = 5; // 2.5 cells, the farthest an aimed enemy skill may land from its target
        const int FlareRadius = 8, FireRadius = 64, BurnInterval = 20, BurnPower = 3;

        static bool Within(int ax, int ay, int bx, int by, int radius)
        {
            long dx = (long)ax - bx, dy = (long)ay - by;
            int reach = radius / FirstMatchCombat.UnitsPerCell;
            return Math.Abs(dx) <= reach && Math.Abs(dy) <= reach &&
                (dx * dx + dy * dy) * FirstMatchCombat.UnitsPerCell * FirstMatchCombat.UnitsPerCell <= (long)radius * radius;
        }

        static string CastPoolSkill(MatchState s, MatchUnit caster, SkillDef skill, int at, int x, int y)
        {
            int team = caster.team;
            switch (skill.Id)
            {
                case PaceBreaker:
                    FirstMatchSimulation.DisengageKitHero(caster);
                    s.kits.data[at] = 0;
                    return CastOk;
                case ShoulderCharge:
                case SpottersFlare:
                case CaltropLine:
                case MarkedQuarry:
                case FirePot:
                case RaidersMark:
                case HamstringDart:
                    break;
                default:
                    return CastOk;
            }
            if (!Within(caster.x, caster.y, x, y, skill.Radius)) return FirstMatchHeroes.CastRange;
            if (x < 0 || x >= FirstMatchTerrain.Width(s) || y < 0 || y >= FirstMatchTerrain.Height(s)) return "blocked";
            int cell = x | y << 10;
            if (skill.Id == SpottersFlare)
            {
                s.kits.data[at] = cell;
                RevealFlare(s, team, cell, FirstMatchTerrain.Width(s), FirstMatchTerrain.Height(s));
                return CastOk;
            }
            if (skill.Id == FirePot || skill.Id == CaltropLine)
            {
                if (!FirstMatchTerrain.IsPassable(s, x, y)) return "blocked";
                if (!(FirstMatchTwoSeats.HumanSeat(s, team) ? FirstMatchTerrain.Fog(s, team, x, y) == 2 :
                    FirstMatchVisibility.Sees(team, new MatchUnit { x = x, y = y }, caster, s.units, s.buildings))) return "hidden";
                if (skill.Id == FirePot) return CastFirePot(s, caster, skill, x, y);
                s.kits.data[at] = cell | CaltropDirection(team, x - caster.x, y - caster.y) << 20;
                return CastOk;
            }

            MatchUnit target = null;
            foreach (var e in s.units)
                if (Eligible(e) && (target == null || e.id < target.id)) target = e;
            if (skill.Id == RaidersMark || skill.Id == ShoulderCharge)
                foreach (var e in s.buildings)
                    if (Eligible(e) && (target == null || e.id < target.id)) target = e;
            if (target == null) return FirstMatchAbilities.NoTarget;
            if (skill.Id == ShoulderCharge && !Charge(s, caster, target)) return "blocked";
            if (skill.Id == ShoulderCharge || skill.Id == HamstringDart)
                FirstMatchSimulation.SkillHit(s, team, caster.kind, target, skill.Power);
            s.kits.data[at] = target.id;
            return CastOk;

            bool Eligible(MatchUnit e) => e.x == x && e.y == y && FirstMatchSimulation.CanSee(s, caster, e) &&
                (skill.Id == ShoulderCharge || (skill.Id == RaidersMark
                    ? FirstMatchRaces.RoleOf(e.kind) == Role.Worker || FirstMatchRaces.Of(e.kind).IsStructure
                    : FirstMatchRaces.Of(e.kind).IsUnit));
        }

        static bool Charge(MatchState s, MatchUnit caster, MatchUnit target)
        {
            // Trace straight toward the target and stop on the first free cell within melee reach.
            int x = caster.x, y = caster.y, dx = target.x - x, dy = target.y - y;
            int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
            for (int i = 0; ; i++)
            {
                if (FirstMatchCombat.InReach(caster.kind, x, y, target.kind, target.x, target.y))
                {
                    caster.x = x; caster.y = y;
                    return true;
                }
                if (i == steps) return false;
                int nx = caster.x + Math.Sign(dx) * ((i + 1) * Math.Abs(dx) + steps / 2) / steps;
                int ny = caster.y + Math.Sign(dy) * ((i + 1) * Math.Abs(dy) + steps / 2) / steps;
                if (!Free(nx, ny) || (nx != x && ny != y && (!Free(nx, y) || !Free(x, ny)))) return false;
                x = nx; y = ny;
            }

            bool Free(int cx, int cy) => FirstMatchTerrain.IsPassable(s, cx, cy) &&
                !s.units.Exists(e => e != caster && e.hp > 0 && e.x == cx && e.y == cy) &&
                !s.buildings.Exists(e => e.hp > 0 && e.x == cx && e.y == cy);
        }

        // Perpendicular to the aim snapped to eight headings. An even line covers offsets -1 through 2.
        static int CaltropDirection(int team, int dx, int dy)
        {
            if (dx == 0 && dy == 0) dx = team == 0 ? 1 : -1;
            int x = Math.Abs(dx) * 1000 >= Math.Abs(dy) * 414 ? Math.Sign(dx) : 0;
            int y = Math.Abs(dy) * 1000 >= Math.Abs(dx) * 414 ? Math.Sign(dy) : 0;
            return (1 - y) | (1 + x) << 2;
        }

        static bool OnCaltrops(int cell, int x, int y)
        {
            int dx = (cell >> 20 & 3) - 1, dy = (cell >> 22 & 3) - 1;
            int cx = cell & 1023, cy = cell >> 10 & 1023;
            for (int i = -1; i <= 2; i++)
                if (x == cx + dx * i && y == cy + dy * i) return true;
            return false;
        }

        static bool InBlast(MatchState s, MatchUnit caster, MatchUnit e, int x, int y) => FirstMatchRaces.Of(e.kind).IsUnit && !FirstMatchRaces.IsShip(e.kind) &&
            Within(x, y, e.x, e.y, FireRadius) && FirstMatchSimulation.CanSee(s, caster, e);
        // AI-301j: would a Fire Pot on (x, y) reach anybody? The preview asks before it offers the cast.
        public static bool BlastHasEnemy(MatchState s, MatchUnit caster, int x, int y) => s.units.Exists(e => InBlast(s, caster, e, x, y));

        static string CastFirePot(MatchState s, MatchUnit caster, SkillDef skill, int x, int y)
        {
            var victims = s.units.FindAll(e => InBlast(s, caster, e, x, y));
            if (victims.Count == 0) return FirstMatchAbilities.NoTarget;
            // Closest to impact first, then lowest id.
            victims.Sort((a, b) =>
            {
                int cmp = FirstMatchCombat.Dist2(x, y, a.x, a.y).CompareTo(FirstMatchCombat.Dist2(x, y, b.x, b.y));
                return cmp != 0 ? cmp : a.id.CompareTo(b.id);
            });
            for (int i = 0; i < skill.Count; i++)
            {
                var e = i < victims.Count ? victims[i] : null;
                if (e != null) FirstMatchSimulation.SkillHit(s, caster.team, caster.kind, e, Value(s, caster.team, FirePot));
                s.kits.burn[caster.team * skill.Count + i] = e != null && e.hp > 0 ? e.id : 0;
            }
            return CastOk;
        }

        internal static void BurnStep(MatchState s)
        {
            if (s.kits?.burn == null) return;
            var seat0 = LiveKitHero(s, 0); var seat1 = LiveKitHero(s, 1);
            for (int team = 0; team < 2; team++)
            {
                var caster = team == 0 ? seat0 : seat1;
                int slot = SlotOf(s, team, FirePot);
                if (slot < 0) continue;
                int until = s.kits.until[team * Slots + slot], left = until - s.tick;
                if (caster == null || left < 0 || left >= 60 || left % BurnInterval != 0) continue;
                for (int i = team * 4; i < team * 4 + 4; i++)
                {
                    var e = FirstMatchSimulation.Find(s, s.kits.burn[i]);
                    if (e != null && e.hp > 0) FirstMatchSimulation.BurnHit(s, team, caster.kind, e, BurnPower);
                }
            }
        }

        internal static bool FlareCell(MatchState s, int team, int x, int y)
        {
            int slot = SlotOf(s, team, SpottersFlare);
            if (slot < 0 || s.tick >= s.kits.until[team * Slots + slot] || LiveKitHero(s, team) == null) return false;
            int cell = s.kits.data[team * Slots + slot];
            return FirstMatchCombat.Dist2(cell & 1023, cell >> 10, x, y) <= FlareRadius * FlareRadius;
        }

        internal static void ApplyFlareFog(MatchState s, int team, int w, int h)
        {
            int slot = SlotOf(s, team, SpottersFlare);
            if (slot >= 0 && s.tick < s.kits.until[team * Slots + slot] && LiveKitHero(s, team) != null)
                RevealFlare(s, team, s.kits.data[team * Slots + slot], w, h);
        }

        static void RevealFlare(MatchState s, int team, int cell, int w, int h)
        {
            if (!FirstMatchTwoSeats.HumanSeat(s, team)) return;
            var fog = FirstMatchTwoSeats.FogOf(s, team);
            int cx = cell & 1023, cy = cell >> 10;
            for (int y = Math.Max(0, cy - FlareRadius); y <= Math.Min(h - 1, cy + FlareRadius); y++)
                for (int x = Math.Max(0, cx - FlareRadius); x <= Math.Min(w - 1, cx + FlareRadius); x++)
                    if (FirstMatchCombat.Dist2(cx, cy, x, y) <= FlareRadius * FlareRadius) fog[y * w + x] = 2;
        }

        internal static bool Disengaged(MatchState s, MatchUnit u) =>
            FirstMatchRaces.RoleOf(u.kind) == Role.Pathfinder && Open(s, u.team, u.kind, PaceBreaker) && s.kits.data[u.team * Slots + SlotOf(s, u.team, PaceBreaker)] == 0;

        internal static void ResumeCombat(MatchState s, MatchUnit u)
        {
            if (Disengaged(s, u)) s.kits.data[u.team * Slots + SlotOf(s, u.team, PaceBreaker)] = 1;
        }

        static bool TargetWindow(MatchState s, int team, int id, int target)
        {
            int slot = SlotOf(s, team, id);
            return slot >= 0 && s.tick < s.kits.until[team * Slots + slot] &&
                s.kits.data[team * Slots + slot] == target && LiveKitHero(s, team) != null;
        }

        internal static int MarkDamage(MatchState s, int team, string kind, MatchUnit target, int damage)
        {
            if (!Any(s) || team == target.team || !FirstMatchRaces.Of(kind).IsUnit) return damage;
            if (TargetWindow(s, team, MarkedQuarry, target.id)) damage += Table.Skill(MarkedQuarry).Power;
            if (TargetWindow(s, team, RaidersMark, target.id)) damage = FirstMatchCombat.Scaled(damage, 100 + Table.Skill(RaidersMark).Power);
            return damage;
        }

        // Once per step: like the classic hero timers, a fallen hero's cooldowns and windows end; what it learned stays.
        public static void Tick(MatchState s)
        {
            if (!Any(s)) return;
            for (int team = 0; team < 2; team++)
            {
                var kit = HeroOfSeat(s, team);
                if (kit == null) continue;
                var u = LiveKitHero(s, team);
                if (u != null) { StepLastStand(s, team, u); continue; }
                if (FirstMatchHeroes.EmbarkedHero(s, team)?.kind == kit.Kind) continue;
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
            Any(s) && Open(s, target.team, target.kind, Brace) ? percent * (100 - Value(s, target.team, Brace)) / 100 : percent;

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
                    if (c != null && FirstMatchAbilities.Px2(c, u) <= (long)d.Radius * d.Radius) step += Beat(s.tick, Value(s, u.team, RallyingHorn));
                }
                if (Open(s, u.team, u.kind, BloodRush)) step += Beat(s.tick, Table.Skill(BloodRush).Power);
                if (Open(s, u.team, u.kind, PaceBreaker)) step += Beat(s.tick, Value(s, u.team, PaceBreaker));
                if (Knows(s, u.team, u.kind, ThickHide)) step -= Beat(s.tick, Value(s, u.team, ThickHide));
            }
            int other = 1 - u.team; var archer = HeroOfSeat(s, other);
            if (archer != null && Open(s, other, archer.Kind, PinningShot) && s.kits.data[other * Slots + SlotOf(s, other, PinningShot)] == u.id) step -= Beat(s.tick, PinningSlowPercent);
            if (TargetWindow(s, other, ShoulderCharge, u.id)) step -= Beat(s.tick, 25);
            if (TargetWindow(s, other, HamstringDart, u.id)) step -= Beat(s.tick, 50);
            int line = SlotOf(s, other, CaltropLine);
            if (line >= 0 && s.tick < s.kits.until[other * Slots + line] && !FirstMatchRaces.IsShip(u.kind) &&
                OnCaltrops(s.kits.data[other * Slots + line], u.x, u.y) && LiveKitHero(s, other) != null)
                step -= Beat(s.tick, Table.Skill(CaltropLine).Power);
            return step;
        }

        // What a kit adds to one ordinary hit, before the target's armor scaling. Blood Rush: the hero hits for 5 more. Thick Hide: the hero takes
        // Power less. Banner Plant: allied land troops within Radius of the banner take Power less. Intimidating Roar: an enemy unit within Radius
        // of the roaring hero hits for Power less.
        public static int HitBonus(MatchState s, int team, string kind, int attacker, MatchUnit target)
        {
            if (!Any(s)) return 0;
            int bonus = 0;
            if (Open(s, team, kind, BloodRush)) bonus += Value(s, team, BloodRush);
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
            if (u != null) u.hp = Math.Min(FirstMatchProgression.MaxHp(s, u), u.hp + Value(s, team, Scavenger));
        }
    }
}

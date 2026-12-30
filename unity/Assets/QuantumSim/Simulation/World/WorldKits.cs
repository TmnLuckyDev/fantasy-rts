// AI-301c: the Quantum twin of FirstMatchKits (the oracle's Simulation/FirstMatchKits.cs, where the rules are described). The loadout of a seat comes from
// RuntimeConfig.WorldLoadout0/1 as { hero, skill 1-4, rank 1-4, talent, relic } and is checked at the start against the generated kit tables. Numbers come
// from RulesTables.KitSkills / KitHeroes.
// The state is kept as rows with negative Unit keys at the FRONT of WAbilityTimers, added only for a seat with a kit: a new .qtn field or component would
// change the frame checksum of every match (the skirmish goldens), this leaves a match without a kit byte for byte as before. When a card changes the
// .qtn and rewrites the goldens anyway, these rows can become fields of their own.
//   header   Unit = -(1 + seat)                 ReadyAt = hero | skill1 << 8 | skill2 << 16 | skill3 << 24    ActiveUntil = learned bits (slot + 3: rank 2)
//   slot     Unit = -(10 + seat * 3 + slot)     ReadyAt = castable from                                        ActiveUntil = effect holds while tick < it
//   data     Unit = -(20 + seat * 3 + slot)     ReadyAt = the skill's cell, target id or other payload
//   burn     Unit = -(30 + seat * 2 + pair)     ReadyAt, ActiveUntil = two Fire Pot victim ids (only with Fire Pot)
namespace Quantum
{
    using System;
    using AshAndIron.QuantumData;

    public static unsafe partial class WorldSim
    {
        const int ShoulderCharge = 22, SpottersFlare = 27, CaltropLine = 28, MarkedQuarry = 29,
            FirePot = 35, PaceBreaker = 37, RaidersMark = 38, HamstringDart = 39;
        internal const int FlareRadius = 8;
        const int FireRadius = 64, BurnInterval = 20, BurnPower = 3;

        const int KitSlots = 3, LoadoutLength = 11;
        const int BloodRushDamage = 5, ThickHideSlowPercent = 5, LastStandBelowPercent = 30, PinningSlowPercent = 40; // as FirstMatchKits

        static RulesTables.KitHeroRow KitHeroById(int id)
        {
            foreach (var row in RulesTables.KitHeroes.Values)
                if (row.Id == id) return row;
            return null;
        }

        static RulesTables.KitSkillRow KitSkill(int id)
        {
            foreach (var row in RulesTables.KitSkills.Values)
                if (row.Id == id) return row;
            return null;
        }

        static RulesTables.KitSkillRow KitEffect(string effect) => RulesTables.KitSkills[effect];

        // AI-301i: the Standard kit of the seat's starting hero, as the loadout the config would carry; null without a starting hero.
        static int[] StandardLoadout(Frame f, int team)
        {
            if (!f.RuntimeConfig.WorldStandardKit || !HeroStart(f)) return null;
            string race = WorldRules.RaceIds[Race(f, team)];
            int role = f.RuntimeConfig.WorldHeroes[team] == 1 ? WorldRules.Pathfinder : WorldRules.Vanguard;
            foreach (var hero in RulesTables.KitHeroes.Values)
            {
                if (hero.Race != race || hero.Role != role) continue;
                var kit = new int[LoadoutLength];
                kit[0] = hero.Id; kit[1] = hero.Signature; kit[5] = 1;
                for (int i = 0; i < hero.Standard.Count && i < KitSlots; i++) { kit[2 + i] = hero.Standard[i]; kit[6 + i] = 1; }
                return kit;
            }
            return null;
        }

        static void InitKit(Frame f, int team, int[] input)
        {
            if (input == null || input.Length == 0) input = StandardLoadout(f, team); // the config travels as JSON online, where null arrives as an empty list
            if (input == null || input.Length != LoadoutLength || input[9] != 0 || input[10] != 0) return;
            var hero = KitHeroById(input[0]);
            if (hero == null || hero.Race != WorldRules.RaceIds[Race(f, team)]) return;
            int* ids = stackalloc int[4];
            int count = 0, spent = 0;
            bool signature = false;
            for (int i = 0; i < 4; i++)
            {
                int id = input[1 + i], rank = input[5 + i];
                if (id == 0) { if (rank != 0) return; continue; }
                if (rank != 1) return;
                if (id == hero.Signature) { if (signature) return; signature = true; continue; }
                bool pool = false;
                for (int p = 0; p < hero.Pool.Count; p++) pool |= hero.Pool[p] == id;
                if (!pool) return;
                int at = count;
                while (at > 0 && ids[at - 1] > id) { ids[at] = ids[at - 1]; at--; }
                if (at > 0 && ids[at - 1] == id) return;
                ids[at] = id; count++;
                spent += KitSkill(id).Cost;
            }
            if (!signature || count == 0 || count > KitSlots || spent > RulesTables.KitBudget) return;
            var timers = f.ResolveList(f.Global->WAbilityTimers); // empty at the start, so the rows are the first ones
            int packed = hero.Id;
            for (int i = 0; i < count; i++) packed |= ids[i] << (8 * (i + 1));
            timers.Add(new WorldAbilityTimer { Unit = HeaderKey(team), ReadyAt = packed });
            for (int i = 0; i < KitSlots; i++) timers.Add(new WorldAbilityTimer { Unit = SlotKey(team, i) });
            for (int i = 0; i < KitSlots; i++) timers.Add(new WorldAbilityTimer { Unit = DataKey(team, i) });
            if (KitSlot(f, team, FirePot) >= 0)
                for (int i = 0; i < 2; i++) timers.Add(new WorldAbilityTimer { Unit = BurnKey(team, i) });
        }

        static int HeaderKey(int team) => -(1 + team);
        static int SlotKey(int team, int slot) => -(10 + team * KitSlots + slot);
        static int DataKey(int team, int slot) => -(20 + team * KitSlots + slot);
        static int BurnKey(int team, int pair) => -(30 + team * 2 + pair);

        static int KitData(Frame f, int team, int slot)
        {
            KitRow(f, DataKey(team, slot), out var row);
            return row.ReadyAt;
        }

        static void SetKitData(Frame f, int team, int slot, int value)
        {
            int at = KitRow(f, DataKey(team, slot), out var row);
            row.ReadyAt = value;
            SetKitRow(f, at, row);
        }

        // Kit rows are the prefix of the list with negative keys (ordinary timers are only ever appended and removed behind them).
        static int KitRow(Frame f, int key, out WorldAbilityTimer row)
        {
            var timers = f.ResolveList(f.Global->WAbilityTimers);
            for (int i = 0; i < timers.Count; i++)
            {
                row = timers[i];
                if (row.Unit >= 0) break;
                if (row.Unit == key) return i;
            }
            row = default;
            return -1;
        }

        static void SetKitRow(Frame f, int index, WorldAbilityTimer row)
        {
            var timers = f.ResolveList(f.Global->WAbilityTimers);
            timers[index] = row;
        }

        static WorldAbilityTimer SlotRow(Frame f, int team, int slot)
        {
            KitRow(f, SlotKey(team, slot), out var row);
            return row;
        }

        // The seat's kit hero row, or null when the seat has no kit.
        static RulesTables.KitHeroRow KitHero(Frame f, int team) => KitRow(f, HeaderKey(team), out var row) < 0 ? null : KitHeroById(row.ReadyAt & 0xFF);

        static int KitSlot(Frame f, int team, int skill)
        {
            if (skill == 0 || KitRow(f, HeaderKey(team), out var row) < 0) return -1;
            for (int i = 0; i < KitSlots; i++) if (((row.ReadyAt >> (8 * (i + 1))) & 0xFF) == skill) return i;
            return -1;
        }

        static int KitLearnedBits(Frame f, int team)
        {
            KitRow(f, HeaderKey(team), out var row);
            return row.ActiveUntil;
        }

        static bool KitLearned(Frame f, int team, int role, int skill)
        {
            var hero = KitHero(f, team);
            int slot = hero == null || hero.Role != role ? -1 : KitSlot(f, team, skill);
            return slot >= 0 && (KitLearnedBits(f, team) & (1 << slot)) != 0;
        }

        static bool KitOpen(Frame f, int team, int role, int skill) =>
            KitLearned(f, team, role, skill) && f.Global->Tick < SlotRow(f, team, KitSlot(f, team, skill)).ActiveUntil;

        // AI-301d: the parity summary's kit block, written only when a seat has a kit (the oracle's MatchKits arrays).
        internal static void AppendKits(System.Text.StringBuilder text, Frame f)
        {
            if (KitHero(f, 0) == null && KitHero(f, 1) == null) return;
            int* hero = stackalloc int[2], learned = stackalloc int[2], skill = stackalloc int[2 * KitSlots], ready = stackalloc int[2 * KitSlots], until = stackalloc int[2 * KitSlots], data = stackalloc int[2 * KitSlots];
            for (int team = 0; team < 2; team++)
            {
                bool has = KitRow(f, HeaderKey(team), out var header) >= 0;
                hero[team] = has ? header.ReadyAt & 0xFF : 0;
                learned[team] = has ? header.ActiveUntil : 0;
                for (int i = 0; i < KitSlots; i++)
                {
                    var row = SlotRow(f, team, i);
                    int at = team * KitSlots + i;
                    skill[at] = has ? (header.ReadyAt >> (8 * (i + 1))) & 0xFF : 0;
                    ready[at] = row.ReadyAt;
                    until[at] = row.ActiveUntil;
                    data[at] = KitData(f, team, i);
                }
            }
            text.Append(",\"kits\":{\"hero\":[");
            Values(hero, 2);
            text.Append("],\"skill\":[");
            Values(skill, 2 * KitSlots);
            text.Append("],\"learned\":[");
            Values(learned, 2);
            text.Append("],\"ready\":[");
            Values(ready, 2 * KitSlots);
            text.Append("],\"until\":[");
            Values(until, 2 * KitSlots);
            text.Append("],\"data\":[");
            Values(data, 2 * KitSlots);
            if (KitSlot(f, 0, FirePot) >= 0 || KitSlot(f, 1, FirePot) >= 0)
            {
                int* burn = stackalloc int[8];
                for (int team = 0; team < 2; team++)
                    for (int pair = 0; pair < 2; pair++)
                    {
                        KitRow(f, BurnKey(team, pair), out var row);
                        burn[team * 4 + pair * 2] = row.ReadyAt;
                        burn[team * 4 + pair * 2 + 1] = row.ActiveUntil;
                    }
                text.Append("],\"burn\":[");
                Values(burn, 8);
            }
            text.Append("]}");

            void Values(int* values, int count)
            {
                for (int i = 0; i < count; i++)
                {
                    if (i != 0) text.Append(',');
                    text.Append(values[i]);
                }
            }
        }

        // AI-301i: the kit rows for the view; leaves the (already cleared) arrays alone for a seat without a kit.
        public static void ReadKits(Frame f, int[] hero, int[] learned, int[] skill, int[] ready, int[] until, int[] data, int[] burn)
        {
            for (int team = 0; team < 2; team++)
            {
                if (KitRow(f, HeaderKey(team), out var header) < 0) continue;
                hero[team] = header.ReadyAt & 0xFF; learned[team] = header.ActiveUntil;
                for (int i = 0; i < KitSlots; i++)
                {
                    var row = SlotRow(f, team, i); int at = team * KitSlots + i;
                    skill[at] = (header.ReadyAt >> (8 * (i + 1))) & 0xFF; ready[at] = row.ReadyAt; until[at] = row.ActiveUntil; data[at] = KitData(f, team, i);
                }
                for (int pair = 0; pair < 2; pair++)
                    if (KitRow(f, BurnKey(team, pair), out var b) >= 0) { burn[team * 4 + pair * 2] = b.ReadyAt; burn[team * 4 + pair * 2 + 1] = b.ActiveUntil; }
            }
        }

        public static string LearnSkill(Frame f, int team, int skill)
        {
            var hero = KitHero(f, team);
            if (hero != null && FallenHero(f, team, hero.Role)) return "hero_dead";
            if (skill > Rank2Order) return LearnRank2(f, team, skill - Rank2Order); // AI-535
            int slot = KitSlot(f, team, skill);
            if (hero == null || slot < 0) return "no_skill";
            int learned = KitLearnedBits(f, team);
            if ((learned & (1 << slot)) != 0) return "already_learned";
            if (KitPoints(f, team, hero) <= 0) return "no_points";
            int at = KitRow(f, HeaderKey(team), out var header);
            header.ActiveUntil = learned | 1 << slot;
            SetKitRow(f, at, header);
            return "";
        }

        public static string CastSkill(Frame f, Actors* a, int team, int id, int skill, int x, int y)
        {
            var caster = Find(a, id);
            if (caster == null || caster->Team != team || !WorldRules.IsHero(caster->Role)) return "not_hero";
            if (caster->Hp <= 0) return "hero_dead";
            var hero = KitHero(f, team);
            int slot = KitSlot(f, team, skill);
            if (hero == null || slot < 0 || hero.Role != caster->Role) return "no_skill";
            if ((KitLearnedBits(f, team) & (1 << slot)) == 0) return "not_learned";
            var row = KitSkill(skill);
            if (row.Kind == 1) return "passive"; // SkillKinds.Passive
            int tick = f.Global->Tick;
            if (tick < SlotRow(f, team, slot).ReadyAt) return "ability_cooldown";
            if (row.Effect == "hurled-axe" || row.Effect == "pinning-shot")
            {
                long ax = (long)x - caster->X, ay = (long)y - caster->Y;
                if (Math.Abs(ax) > row.Radius || Math.Abs(ay) > row.Radius || (ax * ax + ay * ay) * UnitsPerCell * UnitsPerCell > (long)row.Radius * row.Radius) return "out_of_range"; // AI-301j: bounded before squaring
                WorldUnit* target = null;
                long best = 0;
                for (int i = 0; i < a->N; i++)
                {
                    var actor = a->A[i];
                    if (actor->Team == team || actor->Hp <= 0 || WorldRules.IsBuilding(actor->Role) || !WithinAbility(caster, actor, row.Radius) || !CanSee(f, caster, actor)) continue;
                    long dx = (long)actor->X - x, dy = (long)actor->Y - y, d = dx * dx + dy * dy;
                    if (target == null || d < best) { target = actor; best = d; } // the actor view is sorted by id: a tie keeps the lowest
                }
                if (target == null || best * 4 > 25) return "no_target"; // AI-301j: within 2.5 cells of the aim (the oracle's AimSnapHalfCells)
                AbilitySkillHit(f, a, caster, target, KitValue(f, team, skill));
                if (row.Effect == "pinning-shot") SetKitData(f, team, slot, target->Id);
            }
            var reason = CastPoolSkill(f, a, caster, row, slot, x, y);
            if (reason != "") return reason;
            if (row.Effect == "banner-plant") SetKitData(f, team, slot, caster->X | caster->Y << 16);
            int at = KitRow(f, SlotKey(team, slot), out var timer);
            timer.ReadyAt = tick + row.Cooldown;
            int lasts = IsTimedRank(skill) ? KitValue(f, team, skill) : row.Duration; // AI-535
            timer.ActiveUntil = lasts > 0 ? tick + lasts : 0;
            SetKitRow(f, at, timer);
            WorldFog.Reveal(f, caster);
            return "";
        }

        static string CastPoolSkill(Frame f, Actors* a, WorldUnit* caster, RulesTables.KitSkillRow skill, int slot, int x, int y)
        {
            int team = caster->Team;
            switch (skill.Id)
            {
                case PaceBreaker:
                    if (caster->Order == Attack || caster->Order == Defend || caster->Order == Raid)
                    {
                        ClearDefend(caster);
                        caster->Order = Idle; caster->Work = 0; caster->TargetX = caster->X; caster->TargetY = caster->Y;
                    }
                    caster->FightTarget = 0; caster->FightUntil = 0; caster->FightHome = 0;
                    SetKitData(f, team, slot, 0);
                    return "";
                case ShoulderCharge:
                case SpottersFlare:
                case CaltropLine:
                case MarkedQuarry:
                case FirePot:
                case RaidersMark:
                case HamstringDart:
                    break;
                default:
                    return "";
            }
            if (!WithinAbility(caster->X, caster->Y, x, y, skill.Radius)) return "out_of_range";
            var nav = Nav(f);
            if (!nav.InBounds(x, y)) return "blocked";
            int cell = x | y << 10;
            if (skill.Id == SpottersFlare)
            {
                SetKitData(f, team, slot, cell);
                WorldFog.ScoutCircle(f, team, x, y, FlareRadius);
                return "";
            }
            if (skill.Id == FirePot || skill.Id == CaltropLine)
            {
                if (!nav.Passable(x, y)) return "blocked";
                if (!WorldFog.SeesCell(f, team, x, y)) return "hidden";
                if (skill.Id == FirePot) return CastFirePot(f, a, caster, skill, x, y);
                SetKitData(f, team, slot, cell | CaltropDirection(team, x - caster->X, y - caster->Y) << 20);
                return "";
            }

            WorldUnit* target = null;
            for (int i = 0; i < a->N && target == null; i++)
            {
                var e = a->A[i];
                if (e->X != x || e->Y != y || !CanSee(f, caster, e)) continue;
                if (skill.Id == ShoulderCharge || (skill.Id == RaidersMark
                    ? e->Role == WorldRules.Worker || WorldRules.IsStructure(e->Role)
                    : IsUnitRole(e->Role))) target = e;
            }
            if (target == null) return "no_target";
            if (skill.Id == ShoulderCharge && !Charge(f, a, caster, target)) return "blocked";
            if (skill.Id == ShoulderCharge || skill.Id == HamstringDart)
                AbilitySkillHit(f, a, caster, target, skill.Power);
            SetKitData(f, team, slot, target->Id);
            return "";
        }

        static bool Charge(Frame f, Actors* a, WorldUnit* caster, WorldUnit* target)
        {
            int x = caster->X, y = caster->Y, dx = target->X - x, dy = target->Y - y;
            int steps = Math.Max(Math.Abs(dx), Math.Abs(dy));
            int reach = Math.Max(RowOf(f, caster).BaseRange + RowOf(f, target).Radius, UnitsPerCell);
            for (int i = 0; ; i++)
            {
                if (WithinAbility(x, y, target->X, target->Y, reach))
                {
                    caster->X = x; caster->Y = y;
                    return true;
                }
                if (i == steps) return false;
                int nx = caster->X + Math.Sign(dx) * ((i + 1) * Math.Abs(dx) + steps / 2) / steps;
                int ny = caster->Y + Math.Sign(dy) * ((i + 1) * Math.Abs(dy) + steps / 2) / steps;
                if (!ChargeCell(f, a, caster, nx, ny) || (nx != x && ny != y &&
                    (!ChargeCell(f, a, caster, nx, y) || !ChargeCell(f, a, caster, x, ny)))) return false;
                x = nx; y = ny;
            }
        }

        static bool ChargeCell(Frame f, Actors* a, WorldUnit* caster, int x, int y)
        {
            if (!Nav(f).Passable(x, y)) return false;
            for (int i = 0; i < a->N; i++)
            {
                var e = a->A[i];
                if (e != caster && e->Hp > 0 && e->X == x && e->Y == y) return false;
            }
            return true;
        }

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

        static string CastFirePot(Frame f, Actors* a, WorldUnit* caster, RulesTables.KitSkillRow skill, int x, int y)
        {
            WorldUnit** victims = stackalloc WorldUnit*[4];
            int* distance = stackalloc int[4];
            int count = 0;
            for (int i = 0; i < a->N; i++)
            {
                var e = a->A[i];
                if (!IsUnitRole(e->Role) || IsShip(e->Role) || !WithinAbility(x, y, e->X, e->Y, FireRadius) || !CanSee(f, caster, e)) continue;
                int d = D2(x, y, e->X, e->Y), at = count;
                // The actor list is sorted by id, so equal distances keep the earlier actor.
                if (at == skill.Count && d >= distance[at - 1]) continue;
                if (at == skill.Count) at--;
                while (at > 0 && d < distance[at - 1])
                {
                    victims[at] = victims[at - 1]; distance[at] = distance[at - 1]; at--;
                }
                victims[at] = e; distance[at] = d;
                count = Math.Min(count + 1, skill.Count);
            }
            if (count == 0) return "no_target";
            int* ids = stackalloc int[4];
            for (int i = 0; i < skill.Count; i++)
            {
                ids[i] = 0;
                if (i >= count) continue;
                var e = victims[i];
                AbilitySkillHit(f, a, caster, e, KitValue(f, caster->Team, FirePot));
                if (e->Hp > 0) ids[i] = e->Id;
            }
            for (int pair = 0; pair < 2; pair++)
            {
                int at = KitRow(f, BurnKey(caster->Team, pair), out var row);
                row.ReadyAt = ids[pair * 2]; row.ActiveUntil = ids[pair * 2 + 1];
                SetKitRow(f, at, row);
            }
            return "";
        }

        static void StepKitBurn(Frame f, Actors* a)
        {
            int leftSlot = KitSlot(f, 0, FirePot), rightSlot = KitSlot(f, 1, FirePot);
            if (leftSlot < 0 && rightSlot < 0) return;
            var seat0 = leftSlot < 0 ? null : LiveKitHero(f, a, 0);
            var seat1 = rightSlot < 0 ? null : LiveKitHero(f, a, 1);
            for (int team = 0; team < 2; team++)
            {
                var caster = team == 0 ? seat0 : seat1;
                if (caster == null) continue;
                int slot = team == 0 ? leftSlot : rightSlot;
                int left = SlotRow(f, team, slot).ActiveUntil - f.Global->Tick;
                if (left < 0 || left >= 60 || left % BurnInterval != 0) continue;
                for (int pair = 0; pair < 2; pair++)
                {
                    KitRow(f, BurnKey(team, pair), out var row);
                    BurnHit(Find(a, row.ReadyAt));
                    BurnHit(Find(a, row.ActiveUntil));
                }
                void BurnHit(WorldUnit* e)
                {
                    if (e == null || e->Hp <= 0) return;
                    e->Hp -= BurnPower;
                    ApplyHitEffects(f, a, team, caster->Role, caster->Id, e, true, false);
                }
            }
        }

        internal static bool FlareCenter(Frame f, int team, out int x, out int y)
        {
            x = y = 0;
            int slot = KitSlot(f, team, SpottersFlare);
            if (slot < 0 || f.Global->Tick >= SlotRow(f, team, slot).ActiveUntil) return false;
            var hero = f.Global->WLiveHeroId[team];
            var it = f.Filter<WorldUnit>();
            while (it.NextUnsafe(out _, out var e))
            {
                if (e->Id != hero || e->Hp <= 0 || e->FerryShip != 0) continue;
                int cell = KitData(f, team, slot);
                x = cell & 1023; y = cell >> 10;
                return true;
            }
            return false;
        }

        internal static bool FlareCell(Frame f, int team, int x, int y) =>
            FlareCenter(f, team, out int cx, out int cy) && D2(cx, cy, x, y) <= FlareRadius * FlareRadius;

        static bool KitDisengaged(Frame f, WorldUnit* u) =>
            u->Role == WorldRules.Pathfinder && KitOpen(f, u->Team, u->Role, PaceBreaker) && KitData(f, u->Team, KitSlot(f, u->Team, PaceBreaker)) == 0;

        static bool KitTargetWindow(Frame f, Actors* a, int team, int skill, int target)
        {
            int slot = KitSlot(f, team, skill);
            return slot >= 0 && f.Global->Tick < SlotRow(f, team, slot).ActiveUntil &&
                KitData(f, team, slot) == target && LiveKitHero(f, a, team) != null;
        }

        static int KitMarkDamage(Frame f, Actors* a, int team, int role, WorldUnit* target, int damage)
        {
            if (team == target->Team || !IsUnitRole(role)) return damage;
            if (KitTargetWindow(f, a, team, MarkedQuarry, target->Id)) damage += KitSkill(MarkedQuarry).Power;
            if (KitTargetWindow(f, a, team, RaidersMark, target->Id)) damage = Scale(damage, 100 + KitSkill(RaidersMark).Power);
            return damage;
        }

        static void StepKits(Frame f, Actors* a)
        {
            for (int team = 0; team < 2; team++)
            {
                var hero = KitHero(f, team);
                if (hero == null) continue;
                var live = LiveHero(f, a, team);
                if (live != null && live->Role == hero.Role) { StepLastStand(f, live); continue; }
                var aboard = EmbarkedHero(f, a, team);
                if (aboard != null && aboard->Role == hero.Role) continue;
                for (int i = 0; i < KitSlots; i++)
                {
                    int at = KitRow(f, SlotKey(team, i), out var row);
                    row.ReadyAt = 0;
                    row.ActiveUntil = 0;
                    SetKitRow(f, at, row);
                }
            }
        }

        static void StepLastStand(Frame f, WorldUnit* hero)
        {
            var skill = KitEffect("last-stand");
            int team = hero->Team, tick = f.Global->Tick;
            if (!KitLearned(f, team, hero->Role, skill.Id)) return;
            int slot = KitSlot(f, team, skill.Id), at = KitRow(f, SlotKey(team, slot), out var row), max = UnitMaxHp(f, team, hero->Role);
            if (tick >= row.ReadyAt && hero->Hp * 100 < max * LastStandBelowPercent)
            {
                row.ReadyAt = tick + skill.Cooldown;
                row.ActiveUntil = tick + skill.Duration;
                SetKitRow(f, at, row);
            }
            else if (tick <= row.ActiveUntil)
            {
                int total = max * skill.Power / 100, elapsed = tick - (row.ActiveUntil - skill.Duration);
                hero->Hp = Math.Min(max, hero->Hp + total * elapsed / skill.Duration - total * (elapsed - 1) / skill.Duration);
            }
        }

        static int KitPercent(Frame f, WorldUnit* target, int percent) =>
            KitOpen(f, target->Team, target->Role, KitEffect("brace").Id) ? percent * (100 - KitValue(f, target->Team, KitEffect("brace").Id)) / 100 : percent;

        static int Beat(int tick, int percent) => (long)tick * percent / 100 != ((long)tick - 1) * percent / 100 ? 1 : 0;

        static int KitSpeedStep(Frame f, Actors* a, WorldUnit* unit)
        {
            var hero = KitHero(f, unit->Team);
            int step = 0, tick = f.Global->Tick;
            if (hero != null)
            {
                var horn = KitEffect("rallying-horn");
                if (KitOpen(f, unit->Team, hero.Role, horn.Id) && IsAbilityTroop(unit))
                {
                    var live = LiveKitHero(f, a, unit->Team);
                    if (live != null && WithinAbility(live, unit, horn.Radius)) step += Beat(tick, KitValue(f, unit->Team, horn.Id));
                }
                var rush = KitEffect("blood-rush");
                if (KitOpen(f, unit->Team, unit->Role, rush.Id)) step += Beat(tick, rush.Power);
                if (KitOpen(f, unit->Team, unit->Role, PaceBreaker)) step += Beat(tick, KitValue(f, unit->Team, PaceBreaker));
                if (KitLearned(f, unit->Team, unit->Role, KitEffect("thick-hide").Id)) step -= Beat(tick, KitValue(f, unit->Team, KitEffect("thick-hide").Id));
            }
            int other = 1 - unit->Team;
            var archer = KitHero(f, other);
            var pin = KitEffect("pinning-shot");
            if (archer != null && KitOpen(f, other, archer.Role, pin.Id) && KitData(f, other, KitSlot(f, other, pin.Id)) == unit->Id) step -= Beat(tick, PinningSlowPercent);
            if (KitTargetWindow(f, a, other, ShoulderCharge, unit->Id)) step -= Beat(tick, 25);
            if (KitTargetWindow(f, a, other, HamstringDart, unit->Id)) step -= Beat(tick, 50);
            int line = KitSlot(f, other, CaltropLine);
            if (line >= 0 && tick < SlotRow(f, other, line).ActiveUntil && !IsShip(unit->Role) &&
                OnCaltrops(KitData(f, other, line), unit->X, unit->Y) && LiveKitHero(f, a, other) != null)
                step -= Beat(tick, KitSkill(CaltropLine).Power);
            return step;
        }

        static WorldUnit* LiveKitHero(Frame f, Actors* a, int team)
        {
            var hero = KitHero(f, team);
            var live = hero == null ? null : LiveHero(f, a, team);
            return live != null && live->Role == hero.Role ? live : null;
        }

        static int KitHitBonus(Frame f, Actors* a, int team, int role, int attackerId, WorldUnit* target)
        {
            int bonus = 0;
            if (KitOpen(f, team, role, KitEffect("blood-rush").Id)) bonus += KitValue(f, team, KitEffect("blood-rush").Id);
            var hide = KitEffect("thick-hide");
            if (KitLearned(f, target->Team, target->Role, hide.Id)) bonus -= hide.Power;
            var owner = KitHero(f, target->Team);
            var banner = KitEffect("banner-plant");
            if (owner != null && KitOpen(f, target->Team, owner.Role, banner.Id) && IsAbilityTroop(target))
            {
                int cell = KitData(f, target->Team, KitSlot(f, target->Team, banner.Id));
                if (WithinAbility(cell & 0xFFFF, cell >> 16, target->X, target->Y, banner.Radius)) bonus -= banner.Power;
            }
            int other = 1 - team;
            var roarer = KitHero(f, other);
            var roar = KitEffect("intimidating-roar");
            if (roarer != null && KitOpen(f, other, roarer.Role, roar.Id))
            {
                var live = LiveKitHero(f, a, other);
                var attacker = Find(a, attackerId);
                if (live != null && attacker != null && attacker->Hp > 0 && !WorldRules.IsBuilding(attacker->Role) && WithinAbility(live, attacker, roar.Radius)) bonus -= roar.Power;
            }
            return bonus;
        }

        // Cleaving Swing: the hero's melee hit also strikes each other enemy unit beside the target.
        static void KitCleave(Frame f, Actors* a, WorldUnit* attacker, WorldUnit* target, int damage)
        {
            var row = KitEffect("cleaving-swing");
            bool ogre = attacker->Role == WorldRules.Heavy && f.Global->WRace[attacker->Team] == WorldRules.Orc;
            if (!ogre && !KitLearned(f, attacker->Team, attacker->Role, row.Id)) return;
            int splash = Math.Max(1, Scale(damage, ogre ? 20 : row.Power));
            for (int i = 0; i < a->N; i++)
            {
                var e = a->A[i];
                if (e == target || e->Team == attacker->Team || e->Hp <= 0 || (ogre ? !IsUnitRole(e->Role) : WorldRules.IsBuilding(e->Role)) || Math.Abs(e->X - target->X) > 1 || Math.Abs(e->Y - target->Y) > 1) continue;
                e->Hp -= splash;
                ApplyHitEffects(f, a, attacker->Team, attacker->Role, attacker->Id, e, true, true);
                if (ogre) break;
            }
        }

        static int KitCooldown(Frame f, WorldUnit* unit, int ticks) =>
            KitOpen(f, unit->Team, unit->Role, KitEffect("quickdraw").Id) ? ticks * 100 / (100 + KitEffect("quickdraw").Power) : ticks;

        static void KitOnKill(Frame f, Actors* a, int team, int role)
        {
            var rush = KitEffect("blood-rush");
            if (KitOpen(f, team, role, rush.Id))
            {
                int at = KitRow(f, SlotKey(team, KitSlot(f, team, rush.Id)), out var window);
                window.ActiveUntil = 0;
                SetKitRow(f, at, window);
            }
            var row = KitEffect("scavenger");
            if (!KitLearned(f, team, role, row.Id)) return;
            var hero = LiveKitHero(f, a, team);
            if (hero != null) hero->Hp = Math.Min(UnitMaxHp(f, team, role), hero->Hp + KitValue(f, team, row.Id));
        }
    }
}

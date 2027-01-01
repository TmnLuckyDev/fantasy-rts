namespace Quantum
{
    using System;
    using AshAndIron.QuantumData;

    public static unsafe partial class WorldSim
    {
        const int MoonshotReach = 24, GraveMightHeal = 18, MendTargets = 3;
        const int SummonTicks = 600, SummonLimit = 10, GraveyardReach = 150, GraveyardBonus = 35;

        readonly struct Ability
        {
            public readonly string Effect;
            public readonly int Cooldown, Duration, Radius, Power, Count;

            public Ability(string effect, int cooldown, int duration, int radius, int power, int count)
            {
                Effect = effect;
                Cooldown = cooldown;
                Duration = duration;
                Radius = radius;
                Power = power;
                Count = count;
            }

            public bool Classic => Effect == "war-cry" || Effect == "arrow-storm";
        }

        static Ability AbilityOf(Frame f, int team, int role)
        {
            if (WorldRules.IsHero(role))
            {
                var hero = HeroSignature(Race(f, team), role);
                return new Ability(hero.Effect, hero.Cooldown, hero.Duration, hero.Radius, hero.Power, hero.Count);
            }
            if (RulesTables.Abilities.TryGetValue(WorldRules.Kind(Race(f, team), role), out var unit))
                return new Ability(unit.RuleId, unit.Cooldown, unit.Duration, unit.Radius, unit.Bonus, MendTargets);
            return default;
        }

        static bool WithinAbility(int ax, int ay, int bx, int by, int radius)
        {
            long dx = (long)ax - bx, dy = (long)ay - by;
            long reach = radius / UnitsPerCell;
            return Math.Abs(dx) <= reach && Math.Abs(dy) <= reach &&
                (dx * dx + dy * dy) * UnitsPerCell * UnitsPerCell <= (long)radius * radius;
        }

        static bool WithinAbility(WorldUnit* a, WorldUnit* b, int radius) => WithinAbility(a->X, a->Y, b->X, b->Y, radius);

        static WorldAbilityTimer AbilityTimer(Frame f, int id)
        {
            var timers = f.ResolveList(f.Global->WAbilityTimers);
            for (int i = 0; i < timers.Count; i++)
                if (timers[i].Unit == id) return timers[i];
            return default;
        }

        public static void ReadAbilityTimes(Frame f, WorldUnit* unit, out int ready, out int active, out bool classic)
        {
            classic = WorldRules.IsHero(unit->Role) && AbilityOf(f, unit->Team, unit->Role).Classic;
            if (classic)
            {
                ready = f.Global->WHeroAbilityReady[unit->Team];
                active = f.Global->WWarCryUntil[unit->Team];
                return;
            }
            var timer = AbilityTimer(f, unit->Id);
            ready = timer.ReadyAt;
            active = timer.ActiveUntil;
        }

        public static string CastAbility(Frame f, Actors* a, int team, int id, bool heroCast, int x, int y)
        {
            var caster = Find(a, id);
            if (caster == null || caster->Team != team || (heroCast && !WorldRules.IsHero(caster->Role)))
                return heroCast ? "not_hero" : "not_own_unit";
            if (caster->Hp <= 0) return heroCast ? "hero_dead" : "unit_dead";
            // The chosen room hero casts through SkillCast, which checks the kit and learned bits.
            if (f.RuntimeConfig.WorldRuleset == "pvp1v1" && KitHero(f, team)?.Role == caster->Role) return "no_ability";
            var ability = AbilityOf(f, team, caster->Role);
            if (ability.Effect == null || (!heroCast && ability.Classic)) return "no_ability";

            int tick = f.Global->Tick;
            if (ability.Classic)
            {
                if (!WithinAbility(caster->X, caster->Y, x, y, ability.Radius)) return "out_of_range";
                if (tick < f.Global->WHeroAbilityReady[team]) return "ability_cooldown";
                f.Global->WHeroAbilityReady[team] = tick + ability.Cooldown;
                if (ability.Effect == "war-cry") f.Global->WWarCryUntil[team] = tick + ability.Duration;
                else ApplyToTargets(f, a, caster, ability, heal: false);
                return "";
            }

            if (tick < AbilityTimer(f, id).ReadyAt) return "ability_cooldown";
            switch (ability.Effect)
            {
                case "mend":
                    if (!ApplyToTargets(f, a, caster, ability, heal: true)) return "no_wounded";
                    break;
                case "grave-chill":
                    if (!ApplyToTargets(f, a, caster, ability, heal: false)) return "no_target";
                    break;
                case "raise":
                    var reason = RaiseFromCorpse(f, a, caster, ability);
                    if (reason != "") return reason;
                    break;
            }

            var timers = f.ResolveList(f.Global->WAbilityTimers);
            int index = 0;
            while (index < timers.Count && timers[index].Unit != id) index++;
            var timer = new WorldAbilityTimer { Unit = id, ReadyAt = tick + ability.Cooldown, ActiveUntil = ability.Duration == 0 ? 0 : tick + ability.Duration };
            if (index == timers.Count) timers.Add(timer);
            else timers[index] = timer;
            WorldFog.Reveal(f, caster);
            return "";
        }

        static bool ApplyToTargets(Frame f, Actors* a, WorldUnit* caster, Ability ability, bool heal)
        {
            // Select the full target list before applying hits. The actor view is sorted by id,
            // so insertion only shifts a target ahead when its distance or HP fraction is lower.
            WorldUnit** targets = stackalloc WorldUnit*[ability.Count];
            int count = 0;
            for (int i = 0; i < a->N; i++)
            {
                var actor = a->A[i];
                // The oracle stores headquarters in its unit list, so an offensive cast can hit one.
                if (actor->Hp <= 0 || WorldRules.IsBuilding(actor->Role) || !WithinAbility(caster, actor, ability.Radius)) continue;
                if (heal)
                {
                    if (actor->Team != caster->Team || !IsUnitRole(actor->Role) || IsShip(actor->Role) ||
                        actor->Hp >= UnitMaxHp(f, actor->Team, actor->Role)) continue;
                }
                else if (!CanSee(f, caster, actor)) continue;

                int at = 0;
                while (at < count && !PrecedesTarget(f, caster, actor, targets[at], heal)) at++;
                if (at == ability.Count) continue;
                if (count < ability.Count) count++;
                for (int j = count - 1; j > at; j--) targets[j] = targets[j - 1];
                targets[at] = actor;
            }

            for (int i = 0; i < count; i++)
            {
                var target = targets[i];
                if (heal) target->Hp = Math.Min(UnitMaxHp(f, target->Team, target->Role), target->Hp + ability.Power);
                else AbilitySkillHit(f, a, caster, target, ability.Power);
            }
            return count > 0;
        }

        static bool PrecedesTarget(Frame f, WorldUnit* caster, WorldUnit* left, WorldUnit* right, bool heal)
        {
            if (heal) return (long)left->Hp * UnitMaxHp(f, right->Team, right->Role) < (long)right->Hp * UnitMaxHp(f, left->Team, left->Role);
            return D2(caster->X, caster->Y, left->X, left->Y) < D2(caster->X, caster->Y, right->X, right->Y);
        }

        static bool IsAbilityTroop(WorldUnit* unit) => IsUnitRole(unit->Role) && unit->Role != WorldRules.Worker && !IsShip(unit->Role);

        static Ability ActiveAbility(Frame f, int team, int role, int id) =>
            f.Global->Tick < AbilityTimer(f, id).ActiveUntil ? AbilityOf(f, team, role) : default;

        static int AuraPower(Frame f, Actors* a, WorldUnit* at, string effect)
        {
            var timers = f.ResolveList(f.Global->WAbilityTimers);
            for (int i = 0; i < timers.Count; i++)
            {
                var timer = timers[i];
                if (f.Global->Tick >= timer.ActiveUntil) continue;
                var caster = Find(a, timer.Unit);
                if (caster == null || caster->Hp <= 0 || caster->Team != at->Team) continue;
                var ability = AbilityOf(f, caster->Team, caster->Role);
                if (ability.Effect == effect && WithinAbility(caster, at, ability.Radius)) return ability.Power;
            }
            return 0;
        }

        static int AbilitySpeedStep(Frame f, Actors* a, WorldUnit* unit) => WindStep(f, a, unit) + KitSpeedStep(f, a, unit); // AI-301c

        static int WindStep(Frame f, Actors* a, WorldUnit* unit)
        {
            if (!IsAbilityTroop(unit)) return 0;
            long tick = f.Global->Tick, bonus = AuraPower(f, a, unit, "speed-aura");
            return tick * bonus / 100 != (tick - 1) * bonus / 100 ? 1 : 0;
        }

        static int AbilityRange(Frame f, WorldUnit* unit) =>
            ActiveAbility(f, unit->Team, unit->Role, unit->Id).Effect == "own-hits-reach" ? MoonshotReach : 0;

        static int AbilityHitBonus(Frame f, Actors* a, int team, int role, int attackerId, WorldUnit* target)
        {
            var ability = ActiveAbility(f, team, role, attackerId);
            int bonus = 0;
            switch (ability.Effect)
            {
                case "own-hits":
                case "own-hits-reach":
                case "own-hits-kill-heal":
                    bonus += ability.Power;
                    break;
            }
            if (role == WorldRules.Vanguard && f.Global->Tick < f.Global->WWarCryUntil[team])
                bonus += HeroSignature(Race(f, team), role).Power;
            if (IsAbilityTroop(target)) bonus -= AuraPower(f, a, target, "armor-aura");
            if (role == WorldRules.Siege && WorldRules.IsStructure(target->Role))
            {
                var attacker = Find(a, attackerId);
                if (attacker != null && attacker->Hp > 0) bonus += AuraPower(f, a, attacker, "siege-aura");
            }
            return bonus;
        }

        static int AbilityScaleDamage(Frame f, WorldUnit* target, int raw)
        {
            var ability = ActiveAbility(f, target->Team, target->Role, target->Id);
            return Math.Max(1, Scale(raw, KitPercent(f, target, ability.Effect == "shield" ? 100 - ability.Power : 100))); // AI-301c: Brace
        }

        static int Scale(int raw, int percent) => percent == 100 || raw <= 0 ? raw : (raw * percent + 50) / 100;

        static void AbilityOnKill(Frame f, Actors* a, int team, int role, int id, WorldUnit* victim)
        {
            if (!IsUnitRole(victim->Role) || ActiveAbility(f, team, role, id).Effect != "own-hits-kill-heal") return;
            var attacker = Find(a, id);
            if (attacker != null && attacker->Hp > 0)
                attacker->Hp = Math.Min(UnitMaxHp(f, team, role), attacker->Hp + GraveMightHeal);
        }

        static void StepAbilityTimers(Frame f, Actors* a)
        {
            var summons = f.ResolveList(f.Global->WSummons);
            for (int i = summons.Count - 1; i >= 0; i--)
            {
                var unit = Find(a, summons[i].Unit);
                if (unit == null || unit->Hp <= 0) summons.RemoveAt(i);
            }
            var timers = f.ResolveList(f.Global->WAbilityTimers);
            if (timers.Count == 0) return;
            var missiles = f.ResolveList(f.Global->WMissiles);
            for (int i = timers.Count - 1; i >= 0; i--)
            {
                int id = timers[i].Unit;
                if (id < 0) continue; // AI-301c: the kit rows
                var actor = Find(a, id);
                if (actor != null && actor->Hp > 0) continue;
                if ((id == f.Global->WLiveHeroId[0] && EmbarkedHero(f, a, 0) != null)
                    || (id == f.Global->WLiveHeroId[1] && EmbarkedHero(f, a, 1) != null)) continue;
                bool flying = false;
                for (int j = 0; j < missiles.Count && !flying; j++) flying = missiles[j].Attacker == id;
                if (!flying) timers.RemoveAt(i);
            }
        }

        static string RaiseFromCorpse(Frame f, Actors* a, WorldUnit* caster, Ability ability)
        {
            int team = caster->Team, active = 0, radius = ability.Radius;
            var summons = f.ResolveList(f.Global->WSummons);
            for (int i = 0; i < summons.Count; i++)
            {
                var unit = Find(a, summons[i].Unit);
                if (unit != null && unit->Hp > 0 && unit->Team == team) active++;
            }
            if (active >= SummonLimit) return "summon_limit";
            for (int i = 0; i < a->N; i++)
            {
                var building = a->A[i];
                if (building->Team != team || building->Role != WorldRules.Farm || building->Hp <= 0 ||
                    building->Order != Ready || !WithinAbility(caster, building, GraveyardReach)) continue;
                radius += GraveyardBonus;
                break;
            }

            var corpses = f.ResolveList(f.Global->WCorpses);
            int selected = -1, best = int.MaxValue, x = 0, y = 0;
            for (int i = 0; i < corpses.Count; i++)
            {
                var corpse = corpses[i];
                if (corpse.ExpiresAt <= f.Global->Tick || !WithinAbility(caster->X, caster->Y, corpse.X, corpse.Y, radius)) continue;
                int distance = D2(caster->X, caster->Y, corpse.X, corpse.Y);
                var sightTarget = new WorldUnit { Team = 1 - team, Role = WorldRules.Worker, Hp = 1, X = corpse.X, Y = corpse.Y };
                if (distance > best || !Sees(f, team, &sightTarget) || !SummonCell(f, a, corpse.X, corpse.Y, out var cx, out var cy)) continue;
                selected = i;
                best = distance;
                x = cx;
                y = cy;
            }
            if (selected < 0) return "no_corpse";

            int pop = PopOf(WorldRules.Blade);
            if (f.Global->WUsed[team] + f.Global->WReserved[team] + pop > PopulationLimit(f, a, team) || a->N >= MaxActors) return "population";
            corpses.RemoveAt(selected);
            int id = f.Global->NextId++;
            var entity = Spawn(f, id, team, WorldRules.Blade, x, y);
            a->A[a->N] = f.Unsafe.GetPointer<WorldUnit>(entity);
            a->E[a->N++] = entity;
            f.Global->WUsed[team] += pop;
            summons.Add(new WorldSummon { Unit = id, Until = f.Global->Tick + SummonTicks });
            return "";
        }

        static bool SummonCell(Frame f, Actors* a, int x, int y, out int rx, out int ry)
        {
            rx = x;
            ry = y;
            var nav = Nav(f);
            if (!nav.Passable(x, y)) return false;
            if (FreeSummonCell(a, x, y)) return true;
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    if ((dx == 0 && dy == 0) || !nav.Passable(x + dx, y + dy) || !FreeSummonCell(a, x + dx, y + dy)) continue;
                    rx = x + dx;
                    ry = y + dy;
                    return true;
                }
            return false;
        }

        static bool FreeSummonCell(Actors* a, int x, int y)
        {
            for (int i = 0; i < a->N; i++)
            {
                var unit = a->A[i];
                if (unit->Hp > 0 && unit->X == x && unit->Y == y) return false;
            }
            return true;
        }

        static bool IsSummoned(Frame f, int id)
        {
            var summons = f.ResolveList(f.Global->WSummons);
            for (int i = 0; i < summons.Count; i++)
                if (summons[i].Unit == id) return true;
            return false;
        }

        static void StepSummons(Frame f, Actors* a)
        {
            var summons = f.ResolveList(f.Global->WSummons);
            for (int i = 0; i < summons.Count; i++)
            {
                var summon = summons[i];
                var unit = Find(a, summon.Unit);
                if (unit == null || unit->Hp <= 0 || f.Global->Tick < summon.Until) continue;
                unit->Hp = 0;
                f.Global->WUnitsLost[unit->Team]++;
                NoteDead(unit);
                f.Global->WUsed[unit->Team] = Math.Max(0, f.Global->WUsed[unit->Team] - PopOf(unit->Role));
            }
        }
    }
}

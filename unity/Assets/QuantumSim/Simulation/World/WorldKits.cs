// AI-301c: the Quantum twin of FirstMatchKits (the oracle's Simulation/FirstMatchKits.cs, where the rules are described). The loadout of a seat comes from
// RuntimeConfig.WorldLoadout0/1 as { hero, skill 1-4, rank 1-4, talent, relic }, is checked at the start against the generated kit tables and kept in the
// WorldKits singleton, which exists only when a seat has a kit. Numbers come from RulesTables.KitSkills / KitHeroes.
namespace Quantum
{
    using System;
    using AshAndIron.QuantumData;

    public static unsafe partial class WorldSim
    {
        const int KitSlots = 3, LoadoutLength = 11;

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

        static void InitKit(Frame f, int team, int[] input)
        {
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
            var kits = f.Unsafe.GetOrAddSingletonPointer<WorldKits>();
            kits->Hero[team] = hero.Id;
            for (int i = 0; i < count; i++) kits->Skill[team * KitSlots + i] = ids[i];
        }

        static bool TryKits(Frame f, out WorldKits* kits) => f.Unsafe.TryGetPointerSingleton(out kits);

        // The seat's kit hero row, or null when the seat has no kit.
        static RulesTables.KitHeroRow KitHero(Frame f, int team, out WorldKits* kits) =>
            TryKits(f, out kits) && kits->Hero[team] != 0 ? KitHeroById(kits->Hero[team]) : null;

        static int KitSlot(Frame f, int team, int skill)
        {
            if (KitHero(f, team, out var kits) == null || skill == 0) return -1;
            for (int i = 0; i < KitSlots; i++) if (kits->Skill[team * KitSlots + i] == skill) return i;
            return -1;
        }

        static bool KitLearned(Frame f, int team, int role, int skill)
        {
            var hero = KitHero(f, team, out var kits);
            int slot = hero == null || hero.Role != role ? -1 : KitSlot(f, team, skill);
            return slot >= 0 && (kits->Learned[team] & (1 << slot)) != 0;
        }

        static bool KitOpen(Frame f, int team, int role, int skill) =>
            KitLearned(f, team, role, skill) && TryKits(f, out var kits) && f.Global->Tick < kits->Until[team * KitSlots + KitSlot(f, team, skill)];

        public static string LearnSkill(Frame f, int team, int skill)
        {
            var hero = KitHero(f, team, out var kits);
            int slot = KitSlot(f, team, skill);
            if (hero == null || slot < 0) return "no_skill";
            if ((kits->Learned[team] & (1 << slot)) != 0) return "already_learned";
            int points = HeroLevel(f.Global->WHeroXp[HeroSlot(team, hero.Role)]) - 1;
            for (int i = 0; i < KitSlots; i++) if ((kits->Learned[team] & (1 << i)) != 0) points--;
            if (points <= 0) return "no_points";
            kits->Learned[team] |= 1 << slot;
            return "";
        }

        public static string CastSkill(Frame f, Actors* a, int team, int id, int skill, int x, int y)
        {
            var caster = Find(a, id);
            if (caster == null || caster->Team != team || !WorldRules.IsHero(caster->Role)) return "not_hero";
            if (caster->Hp <= 0) return "hero_dead";
            var hero = KitHero(f, team, out var kits);
            int slot = KitSlot(f, team, skill);
            if (hero == null || slot < 0 || hero.Role != caster->Role) return "no_skill";
            if ((kits->Learned[team] & (1 << slot)) == 0) return "not_learned";
            var row = KitSkill(skill);
            if (row.Kind == 1) return "passive"; // SkillKinds.Passive
            int at = team * KitSlots + slot, tick = f.Global->Tick;
            if (tick < kits->Ready[at]) return "ability_cooldown";
            if (row.Effect == "hurled-axe")
            {
                long ax = (long)x - caster->X, ay = (long)y - caster->Y;
                if ((ax * ax + ay * ay) * UnitsPerCell * UnitsPerCell > (long)row.Radius * row.Radius) return "out_of_range";
                WorldUnit* target = null;
                long best = 0;
                for (int i = 0; i < a->N; i++)
                {
                    var actor = a->A[i];
                    if (actor->Team == team || actor->Hp <= 0 || WorldRules.IsBuilding(actor->Role) || !WithinAbility(caster, actor, row.Radius) || !CanSee(f, caster, actor)) continue;
                    long dx = (long)actor->X - x, dy = (long)actor->Y - y, d = dx * dx + dy * dy;
                    if (target == null || d < best) { target = actor; best = d; } // the actor view is sorted by id: a tie keeps the lowest
                }
                if (target == null) return "no_target";
                AbilitySkillHit(f, a, caster, target, row.Power);
            }
            kits->Ready[at] = tick + row.Cooldown;
            kits->Until[at] = row.Duration > 0 ? tick + row.Duration : 0;
            WorldFog.Reveal(f, caster);
            return "";
        }

        static void StepKits(Frame f, Actors* a)
        {
            if (!TryKits(f, out var kits)) return;
            for (int team = 0; team < 2; team++)
            {
                var hero = KitHero(f, team, out _);
                if (hero == null) continue;
                var live = LiveHero(f, a, team);
                if (live != null && live->Role == hero.Role) continue;
                for (int i = 0; i < KitSlots; i++) { kits->Ready[team * KitSlots + i] = 0; kits->Until[team * KitSlots + i] = 0; }
            }
        }

        static int KitPercent(Frame f, WorldUnit* target, int percent) =>
            KitOpen(f, target->Team, target->Role, KitEffect("brace").Id) ? percent * (100 - KitEffect("brace").Power) / 100 : percent;

        static int KitSpeedStep(Frame f, Actors* a, WorldUnit* unit)
        {
            var hero = KitHero(f, unit->Team, out _);
            if (hero == null) return 0;
            var row = KitEffect("rallying-horn");
            if (!KitOpen(f, unit->Team, hero.Role, row.Id) || !IsAbilityTroop(unit)) return 0;
            var live = LiveHero(f, a, unit->Team);
            if (live == null || live->Role != hero.Role || !WithinAbility(live, unit, row.Radius)) return 0;
            long tick = f.Global->Tick;
            return tick * row.Power / 100 != (tick - 1) * row.Power / 100 ? 1 : 0;
        }

        static int KitCooldown(Frame f, WorldUnit* unit, int ticks) =>
            KitOpen(f, unit->Team, unit->Role, KitEffect("quickdraw").Id) ? ticks * 100 / (100 + KitEffect("quickdraw").Power) : ticks;

        static void KitOnKill(Frame f, Actors* a, int team, int role)
        {
            var row = KitEffect("scavenger");
            if (!KitLearned(f, team, role, row.Id)) return;
            var hero = LiveHero(f, a, team);
            if (hero != null && hero->Role == role) hero->Hp = Math.Min(UnitMaxHp(f, team, role), hero->Hp + row.Power);
        }
    }
}

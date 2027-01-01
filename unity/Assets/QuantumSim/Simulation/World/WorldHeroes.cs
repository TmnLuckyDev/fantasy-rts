namespace Quantum
{
    using System;
    using AshAndIron.QuantumData;

    public static unsafe partial class WorldSim
    {
        const int CorpseLifetime = 680, CorpseCap = 240; // FirstMatchCorpses

        static readonly RulesTables.HeroRow[,] HeroRows = ResolveHeroRows();

        static RulesTables.HeroRow[,] ResolveHeroRows()
        {
            var rows = new RulesTables.HeroRow[WorldRules.RaceIds.Length, 2];
            foreach (var row in RulesTables.LiveHeroes.Values)
                rows[WorldRules.RaceIndex(row.Race), row.Role - WorldRules.Vanguard] = row;
            return rows;
        }

        static RulesTables.HeroSkillRow HeroSkill(int id)
        {
            foreach (var skill in RulesTables.LiveHeroSkills.Values)
                if (skill.Id == id) return skill;
            throw new InvalidOperationException("Unknown live hero skill.");
        }

        public static RulesTables.HeroSkillRow HeroSignature(int race, int role) =>
            HeroSkill(HeroRows[race, role - WorldRules.Vanguard].Signature);

        static int InnatePower(int race, int role, string effect)
        {
            var innate = HeroRows[race, role - WorldRules.Vanguard].Innate;
            for (int i = 0; i < innate.Count; i++)
            {
                var skill = HeroSkill(innate[i]);
                if (skill.Effect == effect) return skill.Power;
            }
            return 0;
        }

        static WorldUnit* LiveHero(Frame f, Actors* a, int team)
        {
            int id = f.Global->WLiveHeroId[team];
            var unit = id == 0 ? null : Find(a, id);
            return unit != null && unit->Hp > 0 ? unit : null;
        }

        static WorldUnit* EmbarkedHero(Frame f, Actors* a, int team)
        {
            int id = f.Global->WLiveHeroId[team];
            if (id == 0 || f.Global->WFerrySequence == 0) return null;
            var units = f.Filter<WorldUnit>();
            while (units.NextUnsafe(out _, out var unit))
            {
                if (unit->Id != id || unit->FerryShip == 0 || unit->FerryHp <= 0) continue;
                var ship = Find(a, unit->FerryShip);
                return ship != null && ship->Hp > 0 ? unit : null;
            }
            return null;
        }

        public static bool HasLivingHero(Frame f, Actors* a, int team) =>
            LiveHero(f, a, team) != null || EmbarkedHero(f, a, team) != null;

        static int HeroSlot(int team, int role) => team * 2 + role - WorldRules.Vanguard;

        // Persist the fall alongside XP without changing the generated frame layout.
        // XP is at most 360. Readers of gameplay and view XP must mask this flag.
        const int HeroFell = 1 << 16;
        public static int HeroXpAt(Frame f, int slot) => f.Global->WHeroXp[slot] & ~HeroFell;
        public static bool HeroFellAt(Frame f, int slot) => (f.Global->WHeroXp[slot] & HeroFell) != 0;
        public static bool FallenHero(Frame f, int team, int role) => HeroFellAt(f, HeroSlot(team, role));

        static void RecordHeroFall(Frame f, WorldUnit* unit)
        {
            if (WorldRules.IsHero(unit->Role))
                f.Global->WHeroXp[HeroSlot(unit->Team, unit->Role)] |= HeroFell;
        }

        internal static int HeroLevel(int xp)
        {
            var thresholds = RulesTables.Heroes.LevelThresholds;
            for (int i = thresholds.Count - 1; i > 0; i--)
                if (xp >= thresholds[i]) return i + 1;
            return 1;
        }

        static int HeroLevelBonus(Frame f, int team, int role) =>
            WorldRules.IsHero(role) ? HeroLevel(HeroXpAt(f, HeroSlot(team, role))) - 1 : 0;

        static int UnitMaxHp(Frame f, int team, int role) =>
            WorldRules.SpawnHp(Race(f, team), role) + WorldProgression.VitalityBonus(f, team, role) +
            HeroLevelBonus(f, team, role) * RulesTables.Heroes.HpPerLevel;

        static int HeroDamageBonus(Frame f, int team, int role, WorldUnit* target)
        {
            int bonus = 0;
            if (WorldRules.IsHero(role))
                bonus = HeroLevelBonus(f, team, role) * RulesTables.Heroes.DamagePerLevel + InnatePower(Race(f, team), role, "deadeye");
            if (WorldRules.IsHero(target->Role))
                bonus -= InnatePower(Race(f, target->Team), target->Role, "iron-will");
            return bonus;
        }

        static void GainHeroXp(Frame f, WorldUnit* hero, int amount)
        {
            int slot = HeroSlot(hero->Team, hero->Role), before = HeroXpAt(f, slot);
            int after = Math.Min(RulesTables.Heroes.MaxXp, before + amount);
            f.Global->WHeroXp[slot] = after;
            int hp = (HeroLevel(after) - HeroLevel(before)) * RulesTables.Heroes.HpPerLevel;
            if (hero->FerryShip != 0) hero->FerryHp += hp;
            else hero->Hp += hp;
        }

        static void NoteHeroHit(Frame f, Actors* a, int team, int role, WorldUnit* target)
        {
            if (WorldRules.IsHero(target->Role))
                f.Global->WHeroRecoverAt[target->Team] = f.Global->Tick + RulesTables.Heroes.RecoverTicks;
            if (!WorldRules.IsHero(role)) return;
            f.Global->WHeroRecoverAt[team] = f.Global->Tick + RulesTables.Heroes.RecoverTicks;
            var hero = LiveHero(f, a, team);
            // An in-flight shot can land after its hero boards.
            if (hero == null) hero = EmbarkedHero(f, a, team);
            if (hero != null && hero->Role == role) GainHeroXp(f, hero, RulesTables.Heroes.HitXp);
        }

        static void AwardHeroKill(Frame f, Actors* a, int team, WorldUnit* victim)
        {
            var hero = LiveHero(f, a, team);
            if (hero == null || D2(hero->X, hero->Y, victim->X, victim->Y) > RulesTables.Heroes.KillRadiusCells2) return;
            GainHeroXp(f, hero, victim->Role == WorldRules.Worker ? 10 : IsUnitRole(victim->Role) ? 24 : 36);
        }

        static void RegenerateHeroes(Frame f, Actors* a)
        {
            int tick = f.Global->Tick;
            if (tick % RulesTables.Heroes.RegenEvery != 0) return;
            for (int team = 0; team < 2; team++)
            {
                int recoverAt = f.Global->WHeroRecoverAt[team];
                var hero = LiveHero(f, a, team);
                if (hero == null)
                {
                    if ((f.Global->WHeroAbilityReady[team] != 0 || f.Global->WWarCryUntil[team] != 0)
                        && EmbarkedHero(f, a, team) == null)
                        f.Global->WHeroAbilityReady[team] = f.Global->WWarCryUntil[team] = 0;
                    continue;
                }
                if (recoverAt == 0 || tick < recoverAt) continue;
                int max = UnitMaxHp(f, team, hero->Role);
                if (hero->Hp < max) hero->Hp = Math.Min(max, hero->Hp + Math.Max(1, (max * 15 + 500) / 1000));
            }
        }

        internal static bool UsesCorpses(Frame f) => Race(f, 0) == WorldRules.Undead || Race(f, 1) == WorldRules.Undead;

        static void StepCorpses(Frame f, Actors* a)
        {
            if (!UsesCorpses(f)) return;
            var corpses = f.ResolveList(f.Global->WCorpses);
            int tick = f.Global->Tick;
            while (corpses.Count > 0 && corpses[0].ExpiresAt <= tick) corpses.RemoveAt(0);
            for (int i = 0; i < a->N; i++)
            {
                var unit = a->A[i];
                if (unit->Hp > 0 || unit->FerryShip != 0 || IsSummoned(f, unit->Id) || !IsUnitRole(unit->Role) || unit->Role == WorldRules.Transport || unit->Role == WorldRules.Warship) continue;
                if (corpses.Count >= CorpseCap) corpses.RemoveAt(0);
                corpses.Add(new WorldCorpse { Id = unit->Id, X = unit->X, Y = unit->Y, ExpiresAt = tick + CorpseLifetime });
            }
        }
    }
}

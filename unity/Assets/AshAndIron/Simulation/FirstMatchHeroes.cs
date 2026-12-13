using System;

namespace AshAndIron.Game.Rules
{
    // AI-186 slice 2 (Phaser shared/heroes.ts, server/match.ts:282, 1491, 1936-1975, 1995-2011): hero experience and levels.
    // XP is kept per team and hero kind and survives a hero's death (match.ts heroExperience), so a replacement spawns at its level.
    // Level thresholds 0/60/140/240/360; each level above 1 adds 26 max HP and 4 damage. A hit by the hero gives 3 XP, a kill by the
    // team within 7 cells (224 px) of the live hero 10 (worker), 24 (other unit) or 36 (structure). A hero out of combat for 160 ticks
    // heals max(1, round(1.5% of max HP)) once per second. The block is versioned: version 0 = no hero ever fought, so a match
    // without a hero never reads or writes it.
    [Serializable]
    public sealed class MatchHeroes
    {
        public int version;                                    // FirstMatchHeroes.Version = 1; 0 = unused
        public int[] xp = new int[4];                          // team * 2 + (0 Vanguard, 1 Pathfinder)
        public int[] recover = new int[2];                     // by team: the tick from which the hero heals
    }

    public static class FirstMatchHeroes
    {
        public const int Version = 1, MaxXp = 360, HpPerLevel = 26, DamagePerLevel = 4, HitXp = 3, KillRadiusCells2 = 49, RecoverTicks = 160, RegenEvery = 20;
        static readonly int[] Thresholds = { 0, 60, 140, 240, 360 };

        public static int Level(int xp) { for (int l = Thresholds.Length; l > 1; l--) if (xp >= Thresholds[l - 1]) return l; return 1; }

        static int Slot(int team, string kind) => team * 2 + (FirstMatchRaces.RoleOf(kind) == Role.Pathfinder ? 1 : 0);

        static MatchHeroes Block(MatchState s)
        {
            var h = s.heroes ?? (s.heroes = new MatchHeroes());
            if (h.xp == null || h.xp.Length != 4) { var x = new int[4]; if (h.xp != null) Array.Copy(h.xp, x, Math.Min(4, h.xp.Length)); h.xp = x; }
            if (h.recover == null || h.recover.Length != 2) { var r = new int[2]; if (h.recover != null) Array.Copy(h.recover, r, Math.Min(2, h.recover.Length)); h.recover = r; }
            return h;
        }

        public static int Xp(MatchState s, int team, string kind) => !FirstMatchRaces.IsHero(kind) || team < 0 || team > 1 || s.heroes == null || s.heroes.xp == null || s.heroes.xp.Length != 4 ? 0 : Math.Clamp(s.heroes.xp[Slot(team, kind)], 0, MaxXp);
        public static int LevelOf(MatchState s, int team, string kind) => Level(Xp(s, team, kind));
        public static int HpBonus(MatchState s, int team, string kind) => (LevelOf(s, team, kind) - 1) * HpPerLevel;
        public static int DamageBonus(MatchState s, int team, string kind) => (LevelOf(s, team, kind) - 1) * DamagePerLevel;

        static MatchUnit HeroOf(MatchState s, int team) => s.units.Find(u => u.team == team && u.hp > 0 && FirstMatchRaces.IsHero(u.kind));

        static void Gain(MatchState s, MatchUnit hero, int amount)
        {
            var h = Block(s); h.version = Version; int i = Slot(hero.team, hero.kind), before = Math.Clamp(h.xp[i], 0, MaxXp), after = Math.Min(MaxXp, before + amount);
            if (after == before) return;
            h.xp[i] = after; int hp = (Level(after) - Level(before)) * HpPerLevel; hero.hp += hp; // match.ts:2008: the level's HP is added to max and to current
        }

        // Damage() calls this after a hit: the hero that struck gains 3 XP; a hero that was struck or struck starts its 160-tick combat pause.
        public static void OnHit(MatchState s, int attackerTeam, string attackerKind, MatchUnit target)
        {
            bool attackerHero = FirstMatchRaces.IsHero(attackerKind), targetHero = FirstMatchRaces.IsHero(target.kind);
            if (!attackerHero && !targetHero) return;
            var h = Block(s); h.version = Version;
            if (targetHero) h.recover[target.team] = s.tick + RecoverTicks;
            if (attackerHero)
            {
                h.recover[attackerTeam] = s.tick + RecoverTicks;
                var hero = s.units.Find(u => u.team == attackerTeam && u.hp > 0 && u.kind == attackerKind);
                if (hero != null) Gain(s, hero, HitXp);
            }
        }

        // Called when a hit kills `victim`: the team's live hero within 7 cells gains the reward.
        public static void OnKill(MatchState s, int team, MatchUnit victim)
        {
            var hero = HeroOf(s, team); if (hero == null) return;
            int dx = hero.x - victim.x, dy = hero.y - victim.y; if (dx * dx + dy * dy > KillRadiusCells2) return;
            Gain(s, hero, FirstMatchRaces.IsWorker(victim.kind) ? 10 : FirstMatchRaces.Of(victim.kind).IsUnit ? 24 : 36);
        }

        // match.ts:1491: once per second a living hero below max HP and past its pause heals 1.5% (at least 1).
        public static void Tick(MatchState s)
        {
            if (s.heroes == null || s.heroes.version == 0 || s.tick % RegenEvery != 0) return;
            var h = Block(s);
            foreach (var u in s.units)
            {
                if (u.hp <= 0 || !FirstMatchRaces.IsHero(u.kind) || s.tick < h.recover[u.team]) continue;
                int max = FirstMatchProgression.MaxHp(s, u); if (u.hp >= max) continue;
                u.hp = Math.Min(max, u.hp + Math.Max(1, (max * 15 + 500) / 1000));
            }
        }
    }
}

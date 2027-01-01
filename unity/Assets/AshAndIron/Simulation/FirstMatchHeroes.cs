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
        public int fallen;                                     // seat and hero role bits, using the XP slot order
        public int version;                                    // FirstMatchHeroes.Version = 1; 0 = unused
        public int[] xp = new int[4];                          // team * 2 + (0 Vanguard, 1 Pathfinder)
        public int[] recover = new int[2];                     // by team: the tick from which the hero heals
        public int[] ready = new int[2];                       // AI-186c, by team: the tick from which the ability can be cast again
        public int[] cry = new int[2];                         // AI-186c, by team: War Cry bonus holds while tick < this
    }

    public static class FirstMatchHeroes
    {
        public const int Version = 1, MaxXp = 360, HpPerLevel = 26, DamagePerLevel = 4, HitXp = 3, KillRadiusCells2 = 49, RecoverTicks = 160, RegenEvery = 20;
        // det-ok: Fixed XP thresholds, read-only after initialization.
        static readonly int[] Thresholds = { 0, 60, 140, 240, 360 };

        public static int Level(int xp) { for (int l = Thresholds.Length; l > 1; l--) if (xp >= Thresholds[l - 1]) return l; return 1; }

        public static int XpFor(int level) => Thresholds[Math.Clamp(level, 1, Thresholds.Length) - 1];

        static int Slot(int team, string kind) => team * 2 + (FirstMatchRaces.RoleOf(kind) == Role.Pathfinder ? 1 : 0);

        static MatchHeroes Block(MatchState s)
        {
            var h = s.heroes ?? (s.heroes = new MatchHeroes());
            if (h.xp == null || h.xp.Length != 4) { var x = new int[4]; if (h.xp != null) Array.Copy(h.xp, x, Math.Min(4, h.xp.Length)); h.xp = x; }
            if (h.recover == null || h.recover.Length != 2) { var r = new int[2]; if (h.recover != null) Array.Copy(h.recover, r, Math.Min(2, h.recover.Length)); h.recover = r; }
            if (h.ready == null || h.ready.Length != 2) h.ready = new int[2];
            if (h.cry == null || h.cry.Length != 2) h.cry = new int[2];
            return h;
        }

        public static int Xp(MatchState s, int team, string kind) => !FirstMatchRaces.IsHero(kind) || team < 0 || team > 1 || s.heroes == null || s.heroes.xp == null || s.heroes.xp.Length != 4 ? 0 : Math.Clamp(s.heroes.xp[Slot(team, kind)], 0, MaxXp);
        public static bool Fallen(MatchState s, int team, string kind)
        {
            if (!FirstMatchRaces.IsHero(kind) || FirstMatchMissions.Is(s) || s.settings?.map == FirstMatchMaps.Practice) return false;
            if (FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), FirstMatchRaces.RoleOf(kind).Value) != kind || LivingHero(s, team)?.kind == kind) return false;
            return ((s.heroes?.fallen ?? 0) & (1 << Slot(team, kind))) != 0;
        }

        internal static void RecordFall(MatchState s, MatchUnit unit)
        {
            if (!FirstMatchRaces.IsHero(unit.kind) || FirstMatchMissions.Is(s) || s.settings?.map == FirstMatchMaps.Practice) return;
            Block(s).fallen |= 1 << Slot(unit.team, unit.kind);
        }

        // Older saves can prove a fall through the starting roster or XP earned by an absent hero.
        public static void RestoreFallenHistory(MatchState s)
        {
            if (s?.units == null || FirstMatchMissions.Is(s) || s.settings?.map == FirstMatchMaps.Practice) return;
            for (int team = 0; team < 2; team++)
            {
                var race = FirstMatchRaces.RaceOf(s, team);
                string alive = LivingHero(s, team)?.kind;
                for (int role = 0; role < 2; role++)
                {
                    string kind = FirstMatchRaces.Kind(race, role == 0 ? Role.Vanguard : Role.Pathfinder);
                    if (kind == alive) continue;
                    if ((FirstMatchSettings.HeroStart(s) && s.settings.heroes[team] == role) || Xp(s, team, kind) > 0)
                        Block(s).fallen |= 1 << Slot(team, kind);
                }
            }
        }

        internal static void RecordReturn(MatchState s, MatchUnit unit)
        {
            if (s.heroes != null && FirstMatchRaces.IsHero(unit.kind))
                s.heroes.fallen &= ~(1 << Slot(unit.team, unit.kind));
        }

        public static int LevelOf(MatchState s, int team, string kind) => Level(Xp(s, team, kind));
        public static int HpBonus(MatchState s, int team, string kind) => (LevelOf(s, team, kind) - 1) * HpPerLevel + CampaignKeepsakes.Health(s, team, kind);
        public static int DamageBonus(MatchState s, int team, string kind) => (LevelOf(s, team, kind) - 1) * DamagePerLevel;

        static MatchUnit FieldHero(MatchState s, int team) => s.units.Find(u => u.team == team && u.hp > 0 && FirstMatchRaces.IsHero(u.kind));

        internal static MatchUnit EmbarkedHero(MatchState s, int team) =>
            s.ferry?.cargo?.Find(u => u.team == team && u.hp > 0 && FirstMatchRaces.IsHero(u.kind));

        // Ownership includes cargo. Field effects still use the hero's on-map presence.
        public static MatchUnit LivingHero(MatchState s, int team) => FieldHero(s, team) ?? EmbarkedHero(s, team);

        static void Gain(MatchState s, MatchUnit hero, int amount)
        {
            var h = Block(s); h.version = Version; int i = Slot(hero.team, hero.kind), before = Math.Clamp(h.xp[i], 0, MaxXp), after = Math.Min(FirstMatchMissions.XpCap(s, hero.team, i & 1), before + amount);
            if (after <= before) return; // AI-522: a mission may stop a hero at a level
            h.xp[i] = after; int hp = (Level(after) - Level(before)) * HpPerLevel; hero.hp += hp; // match.ts:2008: the level's HP is added to max and to current
        }

        // AI-526: a mission hands the hero a level (the level's HP comes with it, as after a kill).
        public static void RaiseTo(MatchState s, MatchUnit hero, int level)
        {
            var h = Block(s); h.version = Version; int i = Slot(hero.team, hero.kind), before = Math.Clamp(h.xp[i], 0, MaxXp);
            if (before >= XpFor(level)) return;
            h.xp[i] = XpFor(level); hero.hp += (Level(h.xp[i]) - Level(before)) * HpPerLevel;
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
                // A shot can land after its hero boards.
                hero = hero ?? EmbarkedHero(s, attackerTeam);
                if (hero != null && hero.kind == attackerKind) Gain(s, hero, HitXp);
            }
        }

        // Called when a hit kills `victim`: the team's live hero within 7 cells gains the reward.
        public static void OnKill(MatchState s, int team, MatchUnit victim)
        {
            var hero = FieldHero(s, team); if (hero == null) return;
            int dx = hero.x - victim.x, dy = hero.y - victim.y; if (dx * dx + dy * dy > KillRadiusCells2) return;
            Gain(s, hero, FirstMatchRaces.IsWorker(victim.kind) ? 10 : FirstMatchRaces.Of(victim.kind).IsUnit ? 24 : 36);
        }

        // match.ts:1491: once per second a living hero below max HP and past its pause heals 1.5% (at least 1).
        public static void Tick(MatchState s)
        {
            if (s.heroes == null || s.heroes.version == 0 || s.tick % RegenEvery != 0) return;
            var h = Block(s);
            for (int t = 0; t < 2; t++) if ((h.ready[t] != 0 || h.cry[t] != 0) && LivingHero(s, t) == null) { h.ready[t] = 0; h.cry[t] = 0; } // match.ts keeps the timers on the unit: a replacement starts fresh
            foreach (var u in s.units)
            {
                if (u.hp <= 0 || !FirstMatchRaces.IsHero(u.kind) || s.tick < h.recover[u.team]) continue;
                if (FirstMatchMissions.HeldEnemy(s, u)) continue;
                int max = FirstMatchProgression.MaxHp(s, u); if (u.hp >= max) continue;
                u.hp = Math.Min(max, u.hp + Math.Max(1, (max * 15 + 500) / 1000));
            }
        }

        // AI-186c (Phaser heroes.ts:9-10, match.ts:388-413, 1960-1970): abilities and passives.
        // War Cry (Vanguard): cooldown 260, 120 ticks of +8 damage on the hero's own attacks (match.ts:1967). Arrow Storm (Pathfinder):
        // cooldown 220, 24 power to up to 6 enemies the team can see within 108 px of the hero, nearest first, ties by id.
        // Deadeye +5 attack and Iron Will -2 damage taken (Vanguard target) apply to ordinary hits only (not Arrow Storm).
        public const int WarCryCooldown = 260, WarCryTicks = 120, WarCryRadius = 112, WarCryBonus = 8, ArrowCooldown = 220, ArrowRadius = 108, ArrowPower = 24, ArrowTargets = 6, DeadeyeBonus = 5, IronWillReduction = 2;
        public const string CastOk = "", CastNotHero = "not_hero", CastDead = "hero_dead", CastCooldown = "ability_cooldown", CastRange = "out_of_range", CastEnded = "match_ended";

        // Hit bonus for the attacker kind against the target: Deadeye, War Cry, minus Iron Will. Zero unless a hero is involved.
        public static int PassiveBonus(MatchState s, int team, string kind, MatchUnit target)
        {
            int bonus = 0; var role = FirstMatchRaces.RoleOf(kind); bool classic = !FirstMatchAbilities.Has(kind); // AI-161d: match.ts:1963-1970 classic = Human / Orc, whose heroes register no race skill
            if (role == Role.Pathfinder && classic) bonus += DeadeyeBonus;
            else if (role == Role.Vanguard && classic && s.heroes != null && s.heroes.cry != null && s.heroes.cry.Length == 2 && team >= 0 && team < 2 && s.tick < s.heroes.cry[team]) bonus += WarCryBonus;
            if (FirstMatchRaces.RoleOf(target.kind) == Role.Vanguard && !FirstMatchAbilities.Has(target.kind)) bonus -= IronWillReduction; // match.ts:1972: Iron Will for a Human / Orc Vanguard only
            return bonus;
        }

        public static int CooldownLeft(MatchState s, int team) => s.heroes == null || s.heroes.ready == null || s.heroes.ready.Length != 2 || team < 0 || team > 1 ? 0 : Math.Max(0, s.heroes.ready[team] - s.tick);
        public static bool WarCryActive(MatchState s, int team) => s.heroes != null && s.heroes.cry != null && s.heroes.cry.Length == 2 && team >= 0 && team < 2 && s.tick < s.heroes.cry[team];

        // Player-ordered cast. (x, y) is the aim cell and must lie within the ability radius of the hero (the effect is centred on the hero, as in
        // Phaser); a Runtime button passes the hero's own cell. A rejection leaves the state unchanged. Returns "" and a reason code of "" on success.
        public static string TryCast(MatchState s, int team, int heroId, int x, int y, out string reason)
        {
            reason = CastNotHero; var hero = FirstMatchSimulation.Find(s, heroId);
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = CastEnded; return "Match ended. Tap NEW to start another match."; }
            if (hero == null || hero.team != team || !FirstMatchRaces.IsHero(hero.kind)) return "Select your hero first.";
            if (hero.hp <= 0) { reason = CastDead; return "The hero has fallen."; }
            if (FirstMatchAbilities.Has(hero.kind)) return FirstMatchAbilities.TryCast(s, team, heroId, out reason); // AI-161d (match.ts:393-394): a later race's hero casts its race skill, centred on itself
            bool vanguard = FirstMatchRaces.RoleOf(hero.kind) == Role.Vanguard; int radius = vanguard ? WarCryRadius : ArrowRadius;
            long dx = x - hero.x, dy = y - hero.y; if ((dx * dx + dy * dy) * FirstMatchCombat.UnitsPerCell * FirstMatchCombat.UnitsPerCell > (long)radius * radius) { reason = CastRange; return "Out of range."; }
            var h = Block(s); if (s.tick < h.ready[team]) { reason = CastCooldown; return "Ability is on cooldown."; }
            h.version = Version; reason = CastOk; h.ready[team] = s.tick + (vanguard ? WarCryCooldown : ArrowCooldown);
            if (vanguard) { h.cry[team] = s.tick + WarCryTicks; return ""; }
            var targets = s.units.FindAll(u => IsArrowStormTarget(s, hero, u));
            targets.Sort((a, b) => { int c = CellD2(hero, a).CompareTo(CellD2(hero, b)); return c != 0 ? c : a.id.CompareTo(b.id); });
            for (int i = 0; i < targets.Count && i < ArrowTargets; i++) FirstMatchSimulation.SkillHit(s, team, hero.kind, targets[i], ArrowPower);
            return "";
        }

        internal static bool IsArrowStormTarget(MatchState s, MatchUnit hero, MatchUnit unit) =>
            CellD2(hero, unit) * FirstMatchCombat.UnitsPerCell * FirstMatchCombat.UnitsPerCell <= ArrowRadius * ArrowRadius &&
            FirstMatchSimulation.CanSee(s, hero, unit);

        static long CellD2(MatchUnit a, MatchUnit b) { long dx = a.x - b.x, dy = a.y - b.y; return dx * dx + dy * dy; }
    }
}

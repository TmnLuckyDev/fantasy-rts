using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-161p: the per-unit ability timers (Phaser match.ts unit.abilityReadyAt / abilityActiveUntil). Optional, versioned save block:
    // version 0 = no unit ability was ever cast, so a Human / Orc match never writes it and an old save (no key) loads as empty.
    [Serializable]
    public sealed class MatchAbilityTimer
    {
        public int unit, readyAt, activeUntil; // unit id; the tick from which it may cast again; its effect holds while tick < activeUntil
    }

    [Serializable]
    public sealed class MatchAbilities
    {
        public int version;                                                       // FirstMatchAbilities.Version = 1; 0 = unused
        public List<MatchAbilityTimer> timers = new List<MatchAbilityTimer>();    // one per unit that has cast, in cast order
    }

    // AI-161p: the race-neutral unit-ability layer the race cards plug into (Phaser race-rules.ts raceSkills :35-52, match.ts castRaceSkill
    // :1838-1861). A race file registers one Ability per kind (Shield Wall on the Stoneguard, Steady Aim on the Forest Sentinel, Mend on the
    // Druid, Raise the Fallen on the Necromancer, the new heroes' skills); the cast intent, cooldown and active window and the save block
    // live here. Effects that last (damage, armor, range, speed) read IsActive / Active from the rule that applies them; an instant effect
    // (Mend, Raise, Grave Chill) is the Ability's Effect, which may refuse the cast with no cooldown spent (Phaser: Mend with nobody wounded,
    // Raise without a corpse). D-161-04: Unity and Phaser both step at 20 Hz (FirstMatchSimulation 20 Hz, match-settings.ts TICKS_PER_SECOND
    // 20), so Phaser cooldown and duration ticks are used 1:1. Human and Orc register nothing: their heroes keep FirstMatchHeroes.
    public static class FirstMatchAbilities
    {
        public const int Version = 1;
        public const string CastOk = "", CastNone = "no_ability", CastNotOwn = "not_own_unit", CastDead = "unit_dead", CastCooldown = "ability_cooldown", CastEnded = "match_ended";

        public sealed class Ability
        {
            public readonly string Id, Name;
            public readonly int Cooldown, Duration, Radius, Bonus; // Phaser ticks (1:1), radius in Phaser px, a skill-specific amount
            // Instant part, run at the cast before any timer is written: "" applies (the cooldown starts), a reason code refuses (state unchanged).
            public readonly Func<MatchState, MatchUnit, Ability, string> Effect;
            // AI-161b: which rule reads Bonus while the window is open (a Lasts* constant; "" = none, an instant or not yet wired ability).
            public readonly string Lasts;

            public Ability(string id, string name, int cooldown, int duration = 0, int radius = 0, int bonus = 0, Func<MatchState, MatchUnit, Ability, string> effect = null, string lasts = "")
            { Id = id; Name = name; Cooldown = cooldown; Duration = duration; Radius = radius; Bonus = bonus; Effect = effect; Lasts = lasts ?? ""; }
        }

        static readonly Dictionary<string, Ability> ByKind = new Dictionary<string, Ability>();

        // Called from a race's Define file (inside the FirstMatchRaces static constructor). One ability per kind.
        public static void Register(string kind, Ability ability)
        {
            if (string.IsNullOrEmpty(kind) || ability == null || ability.Cooldown < 0 || ability.Duration < 0) throw new InvalidOperationException("Ability for kind '" + kind + "' is empty or has a negative timer.");
            if (ByKind.ContainsKey(kind)) throw new InvalidOperationException("Kind '" + kind + "' already has an ability.");
            ByKind[kind] = ability;
        }

        // Fixtures only: drop a probe registration again.
        public static bool Unregister(string kind) => kind != null && ByKind.Remove(kind);

        public static Ability Of(string kind)
        {
            if (FirstMatchRaces.Races.Count == 0 || kind == null) return null; // touching Races runs the race Define blocks (and their Register calls) first
            return ByKind.TryGetValue(kind, out var a) ? a : null;
        }

        public static bool Has(string kind) => Of(kind) != null;

        static MatchAbilityTimer Timer(MatchState s, int unit)
        {
            var list = s.abilities?.timers; if (list == null) return null;
            for (int i = 0; i < list.Count; i++) if (list[i] != null && list[i].unit == unit) return list[i];
            return null;
        }

        public static int ReadyAt(MatchState s, MatchUnit u) => u == null ? 0 : Timer(s, u.id)?.readyAt ?? 0;
        public static int ActiveUntil(MatchState s, MatchUnit u) => u == null ? 0 : Timer(s, u.id)?.activeUntil ?? 0;
        public static int CooldownLeft(MatchState s, MatchUnit u) => Math.Max(0, ReadyAt(s, u) - s.tick);
        public static bool IsActive(MatchState s, MatchUnit u) => u != null && s.tick < ActiveUntil(s, u);
        // The unit's ability while its window is open, else null (the rule hooks read Bonus / Radius from it).
        public static Ability Active(MatchState s, MatchUnit u) => IsActive(s, u) ? Of(u.kind) : null;

        // The `unit-ability` intent (Phaser command type 'unit-ability'). A rejection leaves the state unchanged; returns "" and reason ""
        // on success, otherwise the notice text and a reason code.
        public static string TryCast(MatchState s, int team, int unitId, out string reason)
        {
            reason = CastNone;
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) { reason = CastEnded; return "Match ended. Tap NEW to start another match."; }
            var u = FirstMatchSimulation.Find(s, unitId);
            if (u == null || u.team != team) { reason = CastNotOwn; return "Select your own unit first."; }
            if (u.hp <= 0) { reason = CastDead; return "That unit has fallen."; }
            var a = Of(u.kind); if (a == null) return "That unit has no ability.";
            if (s.tick < ReadyAt(s, u)) { reason = CastCooldown; return a.Name + " is on cooldown."; }
            if (a.Effect != null) { var why = a.Effect(s, u, a); if (!string.IsNullOrEmpty(why)) { reason = why; return a.Name + " has no effect here."; } }
            var block = s.abilities ?? (s.abilities = new MatchAbilities()); if (block.timers == null) block.timers = new List<MatchAbilityTimer>();
            block.version = Version;
            var t = Timer(s, u.id); if (t == null) block.timers.Add(t = new MatchAbilityTimer { unit = u.id });
            t.readyAt = s.tick + a.Cooldown; t.activeUntil = a.Duration > 0 ? s.tick + a.Duration : 0;
            reason = CastOk; return "";
        }

        // Once per step (after the hero tick): a dead or removed unit's timer is dropped (Phaser keeps timers on the unit). Nothing while unused.
        // AI-161b: kept while one of the unit's arrows is still in flight (Phaser's missile holds the attacker, so it lands with the bonus).
        public static void Tick(MatchState s)
        {
            var block = s.abilities; if (block == null || block.version == 0 || block.timers == null || block.timers.Count == 0) return;
            var flying = s.missiles?.list;
            block.timers.RemoveAll(t => t == null || !s.units.Exists(u => u.id == t.unit && u.hp > 0) && (flying == null || !flying.Exists(m => m != null && m.attacker == t.unit)));
        }

        // ---- AI-161b: the lasting-effect hooks (Phaser match.ts activeSkill(unit) = tick < abilityActiveUntil, read at the rule) ----
        // An Ability names the rule that reads its Bonus with `lasts`. Each rule calls one read function below at the point Phaser applies it;
        // all of them answer 0 / the neutral value at once while the block is unused (every Human / Orc match), so the pins never move.
        // To add one (AI-161c/d): append a Lasts constant, register the ability with it and add one read function here plus its call site:
        //   LastsOwnHits      (+Bonus on the caster's own ordinary hits: Steady Aim; Moonshot and Grave Might also use it) -> HitBonus, in FirstMatchSimulation.Damage
        //   (AI-161d) incoming damage x(1 - bonus) for Shield Wall, an armor aura, a range bonus (Moonshot +24) and a speed aura (Windstride) follow the same pattern.
        public const string LastsOwnHits = "own-hits";

        // The open window of unit `unitId` by id (the unit may have fallen after it fired: its arrow still carries the bonus).
        public static Ability ActiveById(MatchState s, int unitId, string kind)
        {
            var block = s.abilities; if (block == null || block.version == 0 || block.timers == null || block.timers.Count == 0) return null;
            var t = Timer(s, unitId); if (t == null || s.tick >= t.activeUntil) return null;
            return Of(kind);
        }

        // Extra damage on an ordinary hit by `attackerKind` (unit `attackerId`), summed before armor like research (match.ts:1960-1962 activeBonus).
        public static int HitBonus(MatchState s, int attackerId, string attackerKind, MatchUnit target)
        {
            var a = ActiveById(s, attackerId, attackerKind);
            return a != null && a.Lasts == LastsOwnHits ? a.Bonus : 0;
        }
    }
}

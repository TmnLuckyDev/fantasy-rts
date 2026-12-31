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
        public int fortress;                                                      // AI-161d: bit (1 << team) once that team completed Fortress Engineering (FirstMatchProgression)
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

        // det-ok: Race initialization registers fixed abilities and lookups use kind keys. Fixture probes undo their registrations.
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
            FirstMatchCombat.RevealAmbusher(s, u); // Phaser reveals a successful race-skill caster, including Steady Aim.
            reason = CastOk; return "";
        }

        // Once per step (after the hero tick): a dead or removed unit's timer is dropped (Phaser keeps timers on the unit). Nothing while unused.
        // AI-161b: kept while one of the unit's arrows is still in flight (Phaser's missile holds the attacker, so it lands with the bonus).
        public static void Tick(MatchState s)
        {
            var block = s.abilities; if (block == null || block.version == 0 || block.timers == null || block.timers.Count == 0) return;
            for (int i = block.timers.Count - 1; i >= 0; i--)
            {
                var timer = block.timers[i];
                if (timer == null || !TimerOwnerRemains(s, timer.unit)) block.timers.RemoveAt(i);
            }
        }

        static bool TimerOwnerRemains(MatchState s, int id)
        {
            if (FirstMatchSimulation.Find(s, id)?.hp > 0) return true;
            if (s.ferry?.cargo != null)
                foreach (var u in s.ferry.cargo)
                    if (u.id == id && u.hp > 0 && FirstMatchRaces.IsHero(u.kind)) return true;
            if (s.missiles?.list != null)
                foreach (var m in s.missiles.list)
                    if (m != null && m.attacker == id) return true;
            return false;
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
            return a != null && (a.Lasts == LastsOwnHits || a.Lasts == LastsOwnHitsReach || a.Lasts == LastsOwnHitsKillHeal) ? a.Bonus : 0;
        }

        // ---- AI-161d: the remaining lasting effects (Phaser race-rules.ts:35-52, match.ts:1805-1808 hasAura, 1891-1896, 1922-1926, 1955-1986) ----
        //   LastsOwnHitsReach    Moonshot: +Bonus on own hits (HitBonus) and +24 attack range (ReachBonus, economy.ts:57)
        //   LastsOwnHitsKillHeal Grave Might: +Bonus on own hits (HitBonus); a unit killed by an ordinary hit restores 18 HP (KillHeal)
        //   LastsShield          Shield Wall: incoming damage x(100 - Bonus)% rounded, floor 1, on every hit and skill hit (IncomingPercent)
        //   LastsArmorAura       Stoneheart Aura: allied land non-worker troops within Radius of the caster take Bonus less per ordinary hit (ArmorAura)
        //   LastsSiegeAura       Siege Command: allied Siege within Radius of the caster deal +Bonus to structures (SiegeAura)
        //   LastsSpeedAura       Windstride: allied land non-worker troops within Radius of the caster move Bonus% faster (SpeedStep)
        // An aura is read from the caster's live position each hit or step, as Phaser hasAura reads the hero; every read answers the neutral value at
        // once while no window is open (every Human / Orc match).
        public const string LastsOwnHitsReach = "own-hits-reach", LastsOwnHitsKillHeal = "own-hits-kill-heal", LastsShield = "shield", LastsArmorAura = "armor-aura",
            LastsSiegeAura = "siege-aura", LastsSpeedAura = "speed-aura";
        public const int MoonshotReach = 24, GraveMightHeal = 18, MaxTargets = 3;
        public const string NoWounded = "no_wounded", NoTarget = "no_target";

        static bool AnyOpen(MatchState s)
        {
            var block = s.abilities; if (block == null || block.version == 0 || block.timers == null) return false;
            foreach (var t in block.timers) if (t != null && s.tick < t.activeUntil) return true;
            return false;
        }

        public static long Px2(MatchUnit a, MatchUnit b) { long dx = a.x - b.x, dy = a.y - b.y; return (dx * dx + dy * dy) * FirstMatchCombat.UnitsPerCell * FirstMatchCombat.UnitsPerCell; }

        // The Bonus of an open aura window of `lasts` cast by a live unit of `team` within its Radius of `at`, else 0.
        static int Aura(MatchState s, int team, MatchUnit at, string lasts)
        {
            if (!AnyOpen(s)) return 0;
            foreach (var t in s.abilities.timers)
            {
                if (t == null || s.tick >= t.activeUntil) continue;
                var c = FirstMatchSimulation.Find(s, t.unit); if (c == null || c.hp <= 0 || c.team != team) continue;
                var a = Of(c.kind); if (a == null || a.Lasts != lasts) continue;
                if (Px2(c, at) <= (long)a.Radius * a.Radius) return a.Bonus;
            }
            return 0;
        }

        // A land troop an ally aura reaches (match.ts:1892, :1954: a unit kind, not the worker, not a ship).
        internal static bool Troop(MatchUnit u) { var r = FirstMatchRaces.Of(u.kind); return r.IsUnit && r.Role != Role.Worker && !FirstMatchRaces.IsShip(u.kind); }

        public static int ReachBonus(MatchState s, MatchUnit u) { var a = Active(s, u); return a != null && a.Lasts == LastsOwnHitsReach ? MoonshotReach : 0; }
        public static int IncomingPercent(MatchState s, MatchUnit target) { var a = AnyOpen(s) ? Active(s, target) : null; return FirstMatchKits.IncomingPercent(s, target, a != null && a.Lasts == LastsShield ? 100 - a.Bonus : 100); } // AI-301c: Brace
        public static int ArmorAura(MatchState s, MatchUnit target) => target != null && AnyOpen(s) && Troop(target) ? Aura(s, target.team, target, LastsArmorAura) : 0;
        public static int SiegeAura(MatchState s, int attackerId, string attackerKind, MatchUnit target)
        {
            if (target == null || !AnyOpen(s) || FirstMatchRaces.RoleOf(attackerKind) != Role.Siege || !FirstMatchRaces.Of(target.kind).IsStructure) return 0;
            var u = FirstMatchSimulation.Find(s, attackerId); return u == null || u.hp <= 0 ? 0 : Aura(s, u.team, u, LastsSiegeAura);
        }
        // Windstride: one extra movement tick whenever floor(tick * Bonus / 100) advances, so the pace averages (1 + Bonus / 100) of the base.
        public static int SpeedStep(MatchState s, MatchUnit u) => WindStep(s, u) + FirstMatchKits.SpeedStep(s, u); // AI-301c: Rallying Horn
        static int WindStep(MatchState s, MatchUnit u)
        {
            if (!AnyOpen(s) || !Troop(u)) return 0;
            int b = Aura(s, u.team, u, LastsSpeedAura); if (b == 0) return 0;
            long t = s.tick; return (t * b) / 100 != ((t - 1) * b) / 100 ? 1 : 0;
        }
        // Grave Might: the HP a kill by an ordinary hit of unit `attackerId` restores (match.ts:1984-1986: a unit victim, the attacker alive).
        public static void OnKill(MatchState s, int attackerId, string attackerKind, MatchUnit victim)
        {
            var a = ActiveById(s, attackerId, attackerKind); if (a == null || a.Lasts != LastsOwnHitsKillHeal || !FirstMatchRaces.Of(victim.kind).IsUnit) return;
            var u = FirstMatchSimulation.Find(s, attackerId); if (u == null || u.hp <= 0) return;
            u.hp = Math.Min(FirstMatchProgression.MaxHp(s, u), u.hp + GraveMightHeal);
        }

        // ---- AI-161d: instant effects (match.ts castRaceSkill :1843-1854) ----

        // Mend: up to three wounded own land units within Radius (ships excluded), lowest HP fraction first (ties by id), each +Bonus up to max HP.
        // Nobody wounded refuses the cast (no cooldown).
        public static string Mend(MatchState s, MatchUnit caster, Ability a)
        {
            long r2 = (long)a.Radius * a.Radius;
            var wounded = s.units.FindAll(u => u.team == caster.team && u.hp > 0 && FirstMatchRaces.Of(u.kind).IsUnit && !FirstMatchRaces.IsShip(u.kind) && u.hp < FirstMatchProgression.MaxHp(s, u) && Px2(caster, u) <= r2 && !FirstMatchMissions.HeldEnemy(s, u));
            if (wounded.Count == 0) return NoWounded;
            wounded.Sort((x, y) => { int c = ((long)x.hp * FirstMatchProgression.MaxHp(s, y)).CompareTo((long)y.hp * FirstMatchProgression.MaxHp(s, x)); return c != 0 ? c : x.id.CompareTo(y.id); });
            for (int i = 0; i < wounded.Count && i < MaxTargets; i++) { var u = wounded[i]; u.hp = Math.Min(FirstMatchProgression.MaxHp(s, u), u.hp + a.Bonus); }
            return "";
        }

        // Grave Chill: up to three enemies the caster's team sees within Radius, nearest first (ties by id), each a skill hit of Bonus power.
        // No target refuses the cast (no cooldown).
        public static string GraveChill(MatchState s, MatchUnit caster, Ability a)
        {
            long r2 = (long)a.Radius * a.Radius;
            var victims = s.units.FindAll(u => u.team != caster.team && u.hp > 0 && FirstMatchSimulation.CanSee(s, caster, u) && Px2(caster, u) <= r2);
            if (victims.Count == 0) return NoTarget;
            victims.Sort((x, y) => { int c = Px2(caster, x).CompareTo(Px2(caster, y)); return c != 0 ? c : x.id.CompareTo(y.id); });
            for (int i = 0; i < victims.Count && i < MaxTargets; i++) FirstMatchSimulation.SkillHit(s, caster.team, caster.kind, victims[i], a.Bonus);
            return "";
        }

        public static string Notice(string reason) => reason == NoWounded ? "No wounded ally within reach." : reason == NoTarget ? "No visible enemy within reach." : "";
    }
}

# AI-245 / Claude finish

Owner: Claude Game Coder (Sonnet). Branch `c/ai-245-finish`, worktree `.tmp/ai-245`, base `origin/main` 65f55fe, merged `origin/codex/ai-245-abilities-ferries` (8fd69d1). Not pushed.

## Conflicts and how they were resolved

- `World.qtn`: kept both. `WorldUnit` has AI-331's `FightTarget/FightHome/FightUntil` and AI-245's `FerryShip/FerryHp/FerrySequence`; the global has `WFerrySequence` next to the existing fields.
- `CombatRules.cs` (7 hunks): AI-331 refactored `Damage` into `Damage` + `HitDamage` (shared with the arrow prediction `PendingDamage`); AI-245 added `attackerId`, ability bonus/scale and `AbilitySkillHit/ApplyDamage`. Merged as `Damage(f, a, team, role, attackerId, b, extra)` -> `HitDamage(f, a, team, role, attackerId, b, extra, bool abilities)` (pure) + `ApplyHitEffects` (reveal, hero hit, kill award, population release; `NoteDead` and `AbilityOnKill` only for ordinary hits). `AbilitySkillHit` uses the same `ApplyHitEffects`. `AbilityRange` is added to `AutoTarget` reach and `ApproachCell` width. The worker retaliation keeps AI-331's own-damage rule and AI-245's `victim->Id` attacker id.
- `CombatTargets.PendingDamage`: calls `HitDamage(..., abilities: false)`, so the arrow prediction stays exactly the AI-341 oracle model (no ability terms, no shield scale, plain `Max(1, raw)`). Ability damage is therefore still not predicted, as noted in the brief. Ordinary hits (`abilities: true`) apply `AbilityHitBonus` and `AbilityScaleDamage` as Codex wrote them.
- `WorldSim.cs` (5 hunks): AI-245's side (ability and summon lists, ships on the water nav with `TravelClass`, `AbilitySpeedStep`, `StepSummons/StepAbilityTimers/SweepFerry`, ferried units excluded from drop/destroy). AI-239 `NavAgent` goal/class writes are kept, class now `TravelClass(u)`.
- `WorldNav.cs`, `WorldHeroes.cs`, `SimCommands.cs`, `QuantumCapabilities.cs`, `QuantumMatchView.cs`: AI-245's side (travel class, `Water` nav, `HeroCast/AbilityCast` commands, reject-reason list, summon/ferry exclusion in corpses). HEAD had no competing change in these hunks.
- `Parity/README.md`: kept AI-331's fight-script section.
- `docs/team/codex-outbox.md`: main's version, with the Claude finish report added on top.

## Validation (Unity 6000.6.5f1, Windows batch)

- `bootstrap.ps1 -ForceCodegen -SkipParity -SdkPackage ...`: BOOTSTRAP_OK, project compiles with the merged sim.
- `world-parity.ps1 -Out .tmp/ai-245/out-wp`: `WORLD_PARITY_OK scripts=32`, every script diffs=0 at tolerance 0, including `p1-abilities-classic`, `p1-abilities-racial`, `p1-ferry-ashford` (AI-245) and the five `p1-fight-*` (AI-331). The oracle (FirstMatchSimulation) lacked nothing AI-245 ports.
- `WorldSkirmishTest.Run -skirmishPhase golden` against the existing goldens: FAILED at `p1-movement-first-land` (checksums differ). Expected: the goldens were already stale from AI-331 (see ai-331-quantum-parity.md), and AI-245's new `World.qtn` fields change every frame checksum. Regenerated with `-writeGolden 1` (`AI248A_SKIRMISH_OK checks=4200`), then rechecked with `-writeGolden 0` (`AI248A_SKIRMISH_OK checks=4206`). All six `skirmish-*.golden` files are committed.
- `FirstMatchFixtureVerifier.RunOpeningEconomy`: exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` present, 602 pins, 0 diff against `.tmp/pins-current.txt` (CR and NAV_BUDGET ignored). Fixture runs used: 1 of 4.

## Weak spots

- Ability damage (Steady Aim, Shield Wall, auras, skill hits) is not in the arrow prediction; a ranged unit may overkill a target that an ability is about to hit.
- Skirmish ruleset is only self-consistent (golden + flush determinism), not oracle-equal, so the golden regeneration proves determinism, not rule correctness.
- Nothing checks ships under the skirmish ruleset or FirstMatch view code for ferries; only the Oracle ruleset replays are gated.
- The computer (AI-350/352) is FirstMatch only and does not cast abilities or use ferries in the Quantum port.

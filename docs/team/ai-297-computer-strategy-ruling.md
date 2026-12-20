# AI-297: computer strategy ruling (finding I-2 of AI-295)

Architect ruling, 2026-12-20. Read-only inputs: `src/server/computer.ts`, `unity/Assets/AshAndIron/Simulation/FirstMatchComputer.cs`, `docs/team/ai-295-codex-wave-review.md`. No code changed, no tests run.

## Recommendation

Make the strategy an explicit, saved setup value instead of a checksum parse, and port the remaining Phaser strategy effects as a small bounded card (Codex card below). Do this before AI-247 ports the computer to Quantum, so Quantum ports one settled rule set.

## Verified facts

- Phaser picks `computerStrategies[(map.seed ?? 0) % 5]` (`computer.ts:17-19`). Only generated maps have a `seed`. Fixed maps have none, so they get index 0, Balanced.
- Unity has no map seed. `StrategyForMap` parses `Map.Checksum` as hex (`FirstMatchComputer.cs:57-60`). So Unity gives fixed maps a non-Balanced strategy where Phaser gives Balanced. This is a deviation, not parity. A non-hex checksum silently falls back to Balanced.
- Unity ports only `counter` -> Pathfinder hero (`:110`, Phaser `:188`). `EnsureStrategy` treats cargoType 0 as unset (`:70-77`).
- Not ported (Phaser lines): first-assault modifier rush -15 s, defensive and expansion +20 s (`:55-56`); expansion +2 workers on non-easy (`:132-133`); defensive builds a tower for any race (`:252`); rush targets an enemy worker and skips the control-site objective until it would otherwise (`:351-355`); counter, or Hard, raises the ranged ratio when a visible enemy Heavy exists (`:207-209`).
- The Hard-difficulty counter (`:208`, `difficulty === 'hard'`) is also missing. It is difficulty-driven, not strategy-driven.

## Decisions

- D-297-01 Strategy selection. The strategy is an explicit field of the skirmish setup: `Balanced | Rush | Defensive | Counter | Expansion | Auto`. Default `Balanced`. Saved with the match, so load never recomputes it. A checksum or hex parse is removed.
- D-297-02 Auto rule. `Auto` resolves once at match start from a documented table `map id -> strategy` kept in the rules doc (not from a checksum or hash). Maps not in the table resolve to Balanced. Generated seeded maps, if Unity gets them, use `seed % 5` exactly as Phaser. Fixed maps without a seed follow Phaser: Balanced. The AI-264 fixtures (Ironbreak Pass = Counter) stay valid only if the table lists Ironbreak Pass as Counter. That is a deliberate, recorded Unity choice for solo variety.
- D-297-03 Port for parity. Port all five items in "Not ported" above plus the Hard counter (`difficulty == Hard || strategy == Counter`). They are small, integer-only and tick-deterministic. Easy keeps the Expansion worker bonus off, as Phaser does.
- D-297-04 Deferred, deliberately. Nothing from Phaser is deferred for the classic kinds. The later races (Dwarf, Elf, Undead) keep `Balanced` (`later ? Balanced`, line 88) until their own economy rules are settled. This is recorded, not silent.
- D-297-05 Storage. Do not keep the strategy in the Hall's `cargoType` for the Quantum port. In `FirstMatchSimulation` keep it for save compatibility with a version note, and decode "0 = unset" only for old saves. In Quantum (AI-247) it must be its own computer-seat field.
- D-297-06 Priority. No effect on PvP. `first-land` and AI-009 fixtures stay byte-stable: strategy applies only in the skirmish ruleset, and Balanced reproduces today's behaviour on `first-land`.

## Consequences

- One more setup field, one saved value, one table in the rules doc. UI exposure is optional and not required by this card; `Auto` is the default for the skirmish menu if the table is non-empty, else Balanced.
- AI-247 waits for or builds on this card: the Quantum port copies the settled behaviour and the same table. Parity checkpoints must include one Rush and one Expansion run.
- Fixtures: new pins change for Rush, Defensive, Expansion and Hard. The existing Balanced and Counter pins should not move except for the Hard counter ratio.

## Codex card (paste into the Codex inbox)

Title: AI-297 Computer strategy parity (Phaser computer.ts) and explicit strategy setup

Files:
- `unity/Assets/AshAndIron/Simulation/FirstMatchComputer.cs` (Think, Build, Maneuver, TrainArmy, strategy resolution)
- skirmish setup / save: `MatchSetup` and the save path that currently carries strategy in the Hall `cargoType`
- `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.ComputerPathfinder.cs` (strategy fixtures)
- rules or deviation doc listing the `Auto` table (map id -> strategy)

Work:
1. Add the explicit strategy setup field with default Balanced and `Auto` per D-297-01/02. Remove the checksum hex parse. Old saves with cargoType 0 read as Balanced.
2. Port Phaser `computer.ts` lines 55-56, 132-133, 207-209 (including `Hard || Counter`), 252, 351 and 355 for the classic kinds only. Later races stay Balanced.
3. Update the AI-264 fixtures for the explicit field and add one fixture each for Rush (first-assault -15 s, worker target, skips objective), Defensive (+20 s, tower), Expansion (+20 s, +2 workers non-easy, none on Easy) and the Hard ranged ratio with a visible Heavy.
4. Keep `first-land` and AI-009 fixtures unchanged.

Gate: one fixture-verifier run, all new and existing computer fixtures green, `first-land`/AI-009 outputs byte-identical, no new warnings. Report the new pins. No build or device run needed.

Effort: medium.

### AI-297 / Game Architect
- Status: Done
- Completed: ruling on I-2 with six decisions and a Codex card.
- Decisions and files changed: D-297-01..06 in `docs/team/ai-297-computer-strategy-ruling.md` (only file written).
- Validation and results: read-only comparison of Phaser `computer.ts` and Unity `FirstMatchComputer.cs`; no tests run.
- Remaining work or blockers: Codex card above; the `Auto` map table content needs one entry per fixed map (Ironbreak Pass = Counter to keep AI-264 pins).
- Recommended effort for next assignment: medium.
- Exact next action: coordinator pastes the card into the Codex inbox and sequences it before AI-247 (Quantum computer port).

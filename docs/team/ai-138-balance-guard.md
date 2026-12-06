# AI-138 Balance values guard

Owner: Game Coder (Sonnet). Source of truth: Phaser `src/shared` (read-only). Unity side: `FirstMatchRaces` rows.

## What was added

| File | Role |
|---|---|
| `unity/scripts/export-balance.mjs` | Node export. Imports `units.ts`, `economy.ts`, `race-rules.ts`, `match-settings.ts` and reads `match.ts` and `computer.ts` as text for the unexported start ranks and computer plans. Fails closed with `AI138_EXPORT_FAILED file=<name>`. Deterministic output. |
| `unity/Assets/AshAndIron/Data/phaser-values.json` | The snapshot (`rows`: 115 race/kind rows; `values`: 29 skirmish keys). Regenerate with `node --disable-warning=ExperimentalWarning unity/scripts/export-balance.mjs`. |
| `unity/Assets/AshAndIron/Editor/FirstMatchBalanceGuard.cs` | Editor-only comparison, allow-list and mutation check. No Simulation, Runtime or Presentation file is touched. |
| `FirstMatchFixtureVerifier.cs` | One call in `RunOpeningEconomy` and the key `balance_guard=1` on the marker. |

## What is compared

Human and Orc, each of the nine Unity roles mapped to a Phaser key (worker/Peasant/Peon, blade/Footman/Grunt, polearm/Pikeman/Cleaver, ranged/Archer/Spearman, scout, headquarters, barracks, range, farm).
- Units: HP, damage, armor, range, radius, gold, wood, train ticks, and cooldown when Phaser damage is above 0.
- Buildings and Hall: HP, armor, radius, wood, stone, build ticks.
- Speed: Unity has no speed value, only `Pace` (ticks per cell). The guard checks the ordering instead: if Phaser says A is faster than B, Unity's pace must not make A slower.
- Fields that do not apply to a row (Peasant cooldown, a building's cooldown) are not compared.

Rules: an unlisted difference fails. Allow-list entries need a deviation ID, and an entry that no longer matches a real difference fails (stale entry). A Phaser kind with no Unity row is logged as `AI138_NOT_PORTED race kind` and does not fail (14 kinds per race: marksman, heavy, support, siege, vanguard, pathfinder, transport, warship, settlement, port, elite, wall, smithy, tower). A snapshot that cannot be read fails with the file name.

Mutations proved inside the verifier: Footman damage 15 to 16 on the Unity side turns the guard red (`human blade damage phaser=15 unity=16`); Spearman range +1 in a snapshot copy turns it red; a malformed snapshot throws and names the file.

Skirmish start values (D-133) are exported and logged as `AI138_PENDING AI-143/AI-135 key=value`, never failing: start bank 300/180/120; start units Hall 1, worker 3, blade 3, ranged 2, polearm 1; pop cap 500, 10 per Hall, 10 per Farm; computer plans (easy/normal/hard) first 105/75/58 s, interval 38/28/24 s, wave 5/7/10, guard 3/3/4, workers 4/4/5, cadence 2/1/1. For Orc the Ranged unit is the Spearman. The guard only requires that five key values exist in the snapshot.

## Difference table

| Race | Kind | Field | Phaser | Unity | Class | ID |
|---|---|---|---|---|---|---|
| human, orc | Scout | radius (collision) | 7 | 8 | Unregistered. Unity gives the Scout the AI-009 default radius 8. Probably an oversight rather than a decision (cost, HP, train time all match). Not changed here: it is a Simulation value (AI-094 holds the chain) and a change risks the byte-identical match. | **D-138-01 proposed**, not yet in `deviation-register.md` |

Everything else compared is equal for both races: all HP, damage, armor, range, cooldown, gold, wood, stone, train and build ticks of the nine roles. Not compared as a difference: the known AI-074 Scout sight (9 against 13) because the snapshot has no sight column. The Scout speed shows as pace 5 against Footman 9 and agrees with the speed order.

Decision needed from the Architect or coordinator: enter D-138-01 in the register as an accepted deviation, or fix the Scout radius to 7 when the Simulation lock lifts and delete the two allow-list lines (the guard then fails on the stale entry until they are removed).

## Validation

See the standard report below, filled in at hand-off.

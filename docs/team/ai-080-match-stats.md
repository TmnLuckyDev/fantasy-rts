# AI-080 Match statistics counters (Simulation, versioned save field)

Owner: Game Coder (Opus, save format). Card: [AI-071 audit, AI-080](ai-071-phaser-parity-audit.md). Branch `ai-004-first-unity-match`.

## What changed

- `unity/Assets/AshAndIron/Simulation/FirstMatchStats.cs` (new): the `MatchStats` save block, the `TeamStats` read model and the `FirstMatchStats` hooks. Counter names follow Phaser `MatchStats` (`shared/match-settings.ts:32`). Each counter is updated where Phaser counts the same event:
  - `gathered`: indexed by team * 3 + resource and credited on delivery (`server/match.ts:1362`).
  - `unitsTrained` and `troopsTrained`: counted on spawn from a Barracks or a Town Hall Scout queue (`match.ts:1285`).
  - `buildingsBuilt`: counted when a foundation turns Ready (`match.ts:1332`).
  - `enemiesKilled`, `buildingsRazed`, `unitsLost` and `buildingsLost`: counted on the strike that takes HP from above 0 to 0 or below. Headquarters count as buildings, as in Phaser (`match.ts:1941`, `match.ts:2020`).
  - Starting units and the starting bank are never counted.
- `Army` and `Military` are derived when read, not stored. `Army` counts the living non-worker units. `Military` is the sum of their training gold cost, as in `match-scoring.ts`.
- Hooks are in `FirstMatchSimulation` (`GatherTick`, `BuildTick`, `ProductionTick`, `Strike`) and `FirstMatchScout.ProductionTick`. They only increment counters, never read them, and the tick order is unchanged. At the top of `Step`, after the terminal check, `FirstMatchStats.Ensure(s)` normalises the stats block. `NewMatch` calls it as well.
- `Runtime/FirstMatchRuntime.cs` has one line: `public MatchStats stats = new MatchStats();` in `MatchState`. This line deviates from the brief's "do not edit Runtime/" rule. `MatchState`, the save schema, is declared in that file, and a serialized field cannot be added anywhere else. No presentation code changed. A later refactor could move `MatchState` and `MatchUnit` into `Simulation/`.

## Save format and version

- The existing scheme is `MatchState.revision = 1`, and `MatchSaveStore.IsValid` gates on it. Earlier fields (`humanVisibility`, AI-027 and AI-029) were added as optional fields under revision 1 and normalised with an `Ensure`. AI-080 follows the same pattern, so `revision` stays 1 and `MatchSaveStore` is unchanged. Older builds still load new saves because JsonUtility ignores the unknown `stats` key.
- The field carries its own version, `stats.version` (current `FirstMatchStats.Version = 1`). `Ensure` handles each case as follows:
  - **Version 0, missing in the JSON:** the save predates AI-080. It is set to version 1 with zero counters and `sinceTick = tick` at the point of normalisation. Old saves start counting at load, as the card specifies.
  - **Damaged block (null or wrong-length array, negative value, negative `sinceTick`):** restarts the same way. It does not throw and does not invalidate the save.
  - **Version 1 or later with well-formed arrays:** kept unchanged.
- A new match has `sinceTick = 0`. When `sinceTick > 0`, the result screen should state that totals cover only the part of the match since that tick.

## End-of-match screen hook (for AI-062, Runtime)

```csharp
var human = FirstMatchStats.Read(state, 0); // also normalises an old or terminal save that never steps again
var orc   = FirstMatchStats.Read(state, 1);
// human.Gold/Wood/Stone, UnitsTrained, TroopsTrained, BuildingsBuilt, BuildingsRazed, EnemiesKilled,
// UnitsLost, BuildingsLost, Army, Military, SinceTick (0 = whole match)
```

Call it when `state.outcome` becomes non-empty, or when a terminal save is loaded. `Read` may replace `state.stats` (normalisation only), so saving afterwards is harmless.

## Fixtures (`// AI-080` block in `FirstMatchFixtureVerifier.RunOpeningEconomy`)

- `stats_counts_scripted_match` runs two scripted lines with the real Orc AI. An independent oracle checks every step from entity changes only, without reading the counters. The fixture also pins the expected counts on the baseline `cbea7f1`, which includes AI-076 and AI-079, in the order gathered 6, trained 2, built 2, razed 2, killed 2, units lost 2, buildings lost 2:
  - **Raid line (AI-004/AI-027 idle Human side, to tick 3000, no outcome since AI-076):** `0,0,0,1440,1680,875,0,3,0,1,0,0,1,2,2,1,0,0`. The Orcs gather 1440/1680/875 and train 3 Grunts. Each side builds 1 building. The Human kills 1 and the Orcs kill 2.
  - **Opening line (Peasants gather gold, wood and stone, Barracks at the checkpoint, one Footman, to tick 1000):** `360,560,300,480,560,250,1,2,1,1,0,0,0,0,0,0,0,0`.
  - The fixture also checks that a new match starts at all zeros (starting units and bank excluded), version 1, and Army 2 and Military 150 for the Human.
- `stats_old_save_loads`:
  - A tick-400 save with the `stats` key stripped loads as Current, reads zeros with `SinceTick=400`, and upgrades to version 1.
  - After continuing to tick 1000, its counters equal the full-run counters minus the counters at tick 400, and the gameplay JSON equals the uninterrupted run.
  - A terminal (Victory) old save reads zeros.
  - A wrong-length or negative block restarts at zero without throwing.
- `stats_save_restore`: the raid line is saved at ticks 1, 258, 1601, 1954 and 2500, and the opening line at 1, 300 and 700. Each stats block is restored exactly, and the continued state JSON equals the uninterrupted run.
- `stats_deterministic`: two runs give identical JSON, and a run with strike and notice callbacks counts the same.

## Checkpoints

### 2026-12-05 · Done (pending coordinator merge)

- The worktree `.tmp/ai080-unity-20261205` was rebased onto `cbea7f1`, which includes AI-076 (`6537bcc`) and AI-079. The Library was copied from AI-077.
- The `FirstMatchFixtureVerifier.RunOpeningEconomy` batch run exited 0 and printed `Exiting batchmode successfully now!`. There was no `Fixture failed` and no `error CS`. `AI004_OPENING_FIXTURES_SUCCEEDED` has 155 keys: the 151-key baseline plus the 4 `stats_*` keys.
- The AI-076 baseline is unchanged: `AI027_ORC_MILESTONES ... war_barracks_ready=258 ... first_raid=1601 hq_attacked=1954 end_tick=3000 outcome=` (empty). The log is `unity/Logs/ai080-fixtures-2.log` in the worktree.
- No Web build was made, per the brief.
- Next action: the coordinator reviews the one-line `MatchState` edit in Runtime. AI-062 then wires `FirstMatchStats.Read` into the result screen.

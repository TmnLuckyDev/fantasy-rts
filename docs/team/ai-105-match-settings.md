# AI-105: match settings model (Simulation)

Owner: Game Coder (Opus). Simulation chain. Staging worktree `.tmp/ai105-unity-20261207`, built on `b6f5d08` and rebased onto `0c72206`. No files under `unity/` changed between those two commits.

Spec: D-105-04..07 ([AI-102/105 decisions](ai-102-save-slots-settings-decisions.md)), D-130-03 ([AI-130 spec](ai-130-progression-difficulty-spec.md)), D-133-01, -02 and -04 ([AI-133 decisions](ai-132-next-wave-proposal.md)).

## What changed

- **New `Simulation/FirstMatchSettings.cs`** in namespace `AshAndIron.Game.Rules`, the same namespace as `MatchSeats`.
  - `MatchSettings` has the D-105-04 fields plus `bool progression` (D-130-03). `progression` is the last member, still at version 1.
  - `enum Ruleset { FirstLand, Skirmish }` (D-133-01).
  - `FirstMatchSettings` provides:
    - the constants from D-105-04, `AshfordOriginal` and `Damaged`;
    - `Defaults()` and `SkirmishDefaults()`;
    - `Ensure`, `Validate`, `Resolve`, `SettingsOf` and `Cap`;
    - `RulesetOf(MatchState)` and `RulesetOf(MatchSettings)`;
    - `StartBank`, `Supported` and `MapName`.
- **`MatchState.settings`** comes after `seats`. The block is optional and versioned. A missing block reads as version 0. `revision` stays 1, and `MatchSaveStore` is unchanged.
- **`FirstMatchSimulation`**:
  - `NewMatch(setup)` now calls `NewMatch(setup, null)`.
  - `NewMatch(setup, settings)` stores `Resolve(settings)` and sets the bank from `StartBank`.
  - `Step` calls `FirstMatchSettings.Ensure` next to the stats and seats `Ensure` calls.
  - `PopulationLimit` returns `Math.Min(10 + 10 * readyFarms, Cap(s))`.

### Rules as implemented

- **Validate** follows the D-105-07 order, with a `progression` row added last: "Town Hall tiers arrive in a later update."
  - A null or wrong-length array returns "Settings were damaged and have been reset." at that array's own position: `starting`, `sites`, `stock` or `workers`.
  - A null block returns field `settings`.
  - The starting-resource message names the resource: gold, wood or stone.
- **Resolve** always returns a new version-1 block and never edits its input.
  - Only `populationCap` (10..2000) and `starting` (3 values, each 0..100000) carry over.
  - Every other field is forced to its default: mode, map, random starts, minutes, sites, stock, workers and `progression=false`.
  - An invalid cap or start falls back to its default.
- **Ensure** handles the block in three ways:
  - Null, or version < 1: becomes `Defaults()`.
  - Version 1 or later with a damaged field (null string, null or wrong-length array): each damaged field is reset in place and the rest is kept.
  - Well-formed: kept as it is, same reference.
  - Ensure does not repair out-of-range values. `Cap` reads an out-of-range cap as 500.
- **SettingsOf** returns a deep copy, normalised as `Ensure` would normalise it. **Deviation from the D-105-04 sketch:** it never writes the state, following the F-093-06 read rule that `RaceOf` uses. `RulesetOf` and `Cap` are also read-only.
- **StartBank**:
  - Seat 0 gets `starting`.
  - Seat 1 gets `starting` plus 30 gold only when `RulesetOf(m) == FirstLand` (D-133-04).
  - The defaults give 45/55/20 and 75/55/20.
- **SkirmishDefaults()** is `ashford-original` with fixed starts, 300/180/120, cap 500 and progression off. Everything else is at its AI-105 default.
  - `Validate` still rejects it on `map` until AI-143 (D-133-08 row 3).
  - `Resolve` therefore turns it into first-land with 300/180/120, and `NewMatch` then gives seat 1 +30 gold. This is expected while only first-land is startable.
- **Supported**:
  - true for `mode`, `classic`, `populationCap` and `starting`;
  - false for `control`, `map`, `randomStarts`, `minutes`, `sites`, `stock`, `workers`, `progression` and unknown names.

### Existing pinned checks

The default JSON now gains `,"settings":{…}` after `seats`. Three existing checks pinned bytes from the parent, and they now strip the settings member first. This is the same strip-and-pin pattern AI-093 used for `seats`, and no pinned value changed:

- `setup_default_equals_legacy`: the EndsWith-seats check and the golden 4419 bytes / `8c1cf4db…`.
- `Ai093Identity`: the four full-match hashes under `races_default_identity`. It now also asserts that every state's settings member equals the pinned default block.
- `state_move_byte_identical` and the `AI093_STATE_MOVE` line.

## Fixtures (13 new keys; the marker has 340 keys, all `=1`)

| Key | Checks |
| --- | --- |
| `settings_default_state_identical` | `NewMatch()` == `NewMatch(setup)` == `(setup, null)` == `(setup, Defaults())` == `(null, null)`. Orc player: the same with `Defaults()`. Member order is stats, seats, settings. The removed member equals the pinned block. With both removed, the JSON is the AI-093 parent's 4419 bytes / `8c1cf4db…`. |
| `settings_reset_defaults` | `Defaults()` JSON equals the first-land column. Each call returns a new instance. It validates. |
| `settings_cap_enforced` | Cap 20 with 3 Ready Farms gives 20 for both seats. TRAIN at 20 used is rejected with the exact text and the state unchanged. A Hall head holds at the cap for 200 ticks. Cap 500 with 1 Farm gives 20, and 61 Farms give 500. An out-of-range cap reads as 500, and the read does not write. |
| `settings_start_bank` | 100/0/7 gives {100,0,7} and {130,0,7} for either race. The caller's arrays are not aliased. 0/0/0 gives 30 gold to the computer. The 100000 bound. |
| `settings_invalid_rejected_text` | 23 rows: every D-105-07 row, the progression row, the damaged arrays and two first-failure orderings, each with its exact field and message. `Validate` never edits its input. |
| `settings_unsupported_forced_default` | Control, a foreign map, random starts, minutes 5, sites, stock, workers, progression and version 7 are forced to their defaults, while cap 20 and the 100/55/20 start are kept. The input is unchanged. A resolved block always validates. Out-of-range and null values. `NewMatch` stores `Resolve(settings)`. |
| `settings_ensure_repairs` | Kept by reference. A newer version is kept. Null, version 0 and negative versions become `Defaults()`. Damaged fields are repaired one by one. `Ensure(null)`. A damaged block in a file loads, `Step` repairs it, and the run equals the straight run at 1000. |
| `settings_save_restore` | A cap-20 / 100-gold opening is saved and restored at 0, 400 and 1000, then continued to 1600: it equals the straight run and keeps cap 20. Cap 20 still binds after a round trip. |
| `settings_old_save_loads` | A save with the block stripped: revision 1, the block at version 0, and `RulesetOf`, `Cap` and `SettingsOf` read the defaults without writing. `Ensure` gives the with-block JSON. Continued to 1000 it is byte-identical. `Step` alone normalises the block. A pre-AI-093 save (no seats, no settings) continues identically. A terminal old save gives the map name First Land. |
| `settings_ruleset_of` | Default, null, `Defaults()` → FirstLand. `SkirmishDefaults()`, a stored `ashford-original` or `ashford-expanded` → Skirmish. A version-0 block, a null block or a null map → FirstLand. No write. Equal to the `SettingsOf(s).map` rule. |
| `settings_skirmish_defaults` | The pinned JSON (D-133-01). A new instance each call. Its name is "Ashford Crossing Classic". `Validate` rejects it on `map`. `Resolve` keeps 300/180/120 and cap 500. |
| `settings_head_start_first_land_only` | `StartBank`: first-land defaults give +30. Skirmish gives equal banks, including with a custom start. First-land with 300/180/120 gives +30. Null reads as the defaults. `NewMatch(SkirmishDefaults())` today gives 300/180/120 and 330/180/120. |
| `settings_supported_and_names` | The `Supported` table and `MapName`. `SettingsOf` is a deep copy. PLAY AGAIN `NewMatch(SetupOf, SettingsOf)` reproduces the match. `SettingsOf` repairs the copy, not the state. |

## Mutations (each in a throwaway copy, with `VerifySettings` moved first)

| Mutation | First failure | Card-named fixture (re-run with it first) |
| --- | --- | --- |
| (a) `PopulationLimit` ignores the cap | `settings_cap_enforced` ("cap 20 with three Ready Farms gives 20, not 40", actual 40) | the same |
| (b) seat 1 loses its +30 gold | `settings_default_state_identical` (golden sha `e7e49592…` ≠ `8c1cf4db…`) | `settings_start_bank` (actual 100,0,7,100,0,7) |
| (c) `Ensure` resets a valid custom cap | `settings_cap_enforced` (the head spawns past the cap, 21) | `settings_save_restore` ("the straight run keeps its settings to 1600", actual cap 500) |

## Validation

- Unity 6000.6.5f1 in batch mode, `FirstMatchFixtureVerifier.RunOpeningEconomy`, called through `Start-Process -Wait`. The Library was seeded from `ai138-unity-20261206`.
  - **Parent** (`b6f5d08`, unmodified staging): exit 0, marker 327 keys, 235 milestone lines captured.
  - **AI-105** (`run1`): exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with **340 keys, all `=1`**, no fixture failure and no compile error.
- **Pinned-line comparison (parent against AI-105, 235 lines):** 234 lines are byte-identical. The one that differs is `AI137_NAV_BUDGET`, and only in its wall-clock `p95_ms` and `max_ms` (0.234/0.984 → 0.118/0.319). Those are timing values. `max_expanded=914` and every allocation counter are unchanged. Byte-identical lines include:
  - `AI027_ORC_MILESTONES … war_barracks_ready=260 … first_raid=1601 hq_attacked=1954 end_tick=3000`
  - `AI083_PASSIVE end_tick=3742 outcome=Defeat hall_hp_at_3000=620`
  - both `AI080_STATS` lines
  - `AI093_STATE_MOVE sha=7a5a44cb… bytes=5441`
  - `AI093_ORC_PLAYER_PASSIVE`
  - `AI093_HUMAN_COMPUTER`
  - `AI094_EASY … end_tick=4382`
  - `AI094_HARD … hq_attacked=1661 end_tick=2258`
  - `AI094_EASY_HUMAN_COMPUTER` and `AI094_HARD_HUMAN_COMPUTER`
- No Web or Android build: the change is Simulation-only and has no presentation effect.

## Runtime sites left for AI-106 (Runtime lock: AI-093 step 4)

1. `Runtime/FirstMatchSetup.cs:56-60`: `Start(MatchSetup s, out string toast)` still calls `FirstMatchSimulation.NewMatch()`. AI-106 should add the `Start(setup, settings)` signature (D-105-06) and call `NewMatch(setup, settings)`. Today the call also drops `setup`: the AI-093 step 2 comment there says "change this one line to NewMatch(s)".
2. `Runtime/FirstMatchRuntime.cs:~113` (`NewStateWithoutSaving`): it passes `flow.Choice` only. The settings preference (`AshAndIron.Setup.MatchSettings`) needs a load and a pass-through.
3. PLAY AGAIN (`FirstMatchFlow` and `FirstMatchResultScreen`): this should use `NewMatch(SetupOf(s), SettingsOf(s))`.
4. The Resume card (`SaveSummary`, AI-102a): it should use `MapName(SettingsOf(s).map)`.
5. The HUD population limit already calls the Simulation (`FirstMatchRuntime.cs:1016` `PopulationLimit(team) => FirstMatchSimulation.PopulationLimit(state, team)`), so the cap reaches the HUD with no change.

## Checkpoint 2026-12-07

### AI-105 / Game Coder

- **Status:** Done (Simulation part), cherry-picked onto `ai-004-first-unity-match` and not pushed.
- **Completed:** Starting a match can now carry a population cap (10..2000) and starting resources. Saves keep their own settings, old saves load as the first-land defaults, and the default match is byte-identical. The model, validation messages, the ruleset reader, the skirmish defaults and the first-land-only head start are in place for AI-106 and AI-143.
- **Files:**
  - `unity/Assets/AshAndIron/Simulation/FirstMatchSettings.cs` (+ `.meta`, new)
  - `Simulation/FirstMatchState.cs`
  - `Simulation/FirstMatchSimulation.cs`
  - `Editor/FirstMatchFixtureVerifier.cs`
  - this report
- **Validation:** see above. 340 keys, all `=1`, exit 0. Every pinned line is identical, apart from the wall-clock timings in `AI137_NAV_BUDGET`. 3 of 3 mutations were caught.
- **Open:** the Runtime wiring listed above (AI-106). `SkirmishDefaults()` stays unstartable until AI-143 widens `Validate` and `Resolve` to accept `ashford-original`.
- **Exact next action:** the coordinator reviews and dispatches AI-091 (Simulation chain step 4, D-133-05) from the new HEAD.

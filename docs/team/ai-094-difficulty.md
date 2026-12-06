# AI-094: computer difficulty (Game Coder)

Brief: `ai-093-race-seat-decisions.md` (AI-094 section), amended by D-130-06 in `ai-130-progression-difficulty-spec.md` (fourth knob, no bank bonus; AI-130g folded in).

## Design

- New `Simulation/FirstMatchDifficulty.cs`: one table read from `s.seats.difficulty`. A null state, a null seats block or any unknown string reads as Normal.

| Knob | Easy | Normal | Hard |
| --- | --- | --- | --- |
| Think cadence (ticks) | 40 | 20 | 20 |
| First wave tick | 2240 | 1600 | 1240 |
| Wave size | 2 | 2 | 3 |
| Blade target (guard + wave) | 3 | 3 | 4 |
| Prefers visible workers | no | no | yes |

- `Step` thinks on `tick % ThinkTicks(s) == 0`. `ThinkComputer` reads the blade target, the first-wave tick and the wave size from the table. `RaidStartTick` and `ThinkInterval` stay as constants (Normal's values).
- `RaidTarget` for Hard: a combat unit within 3 cells, then the nearest visible worker (`CanSee`, ties to the lower id, any route stage), then the HQ rule as before.
- No economy or bank bonus. The table has no such field. `difficulty_no_bank_bonus` checks every tick.
- No save change. Easy and Hard add no state, so the seats block from AI-093 step 2 is enough.

## Finding for game-architect (worker preference vs Orc Grunts)

A Grunt's melee reach is 23 + 8 (Peasant radius) = 31 units, and a neighbouring cell is 32 units away. No cell other than the Peasant's own is in reach, and `ApproachCell` never offers the target's own cell. My first version made Hard raiders chase an idle Peasant and stall beside it for the rest of the game (the passive player never lost in 7000 ticks). Fix: a worker is preferred only if the raider can ever strike it from a neighbouring cell (`CanEverStrike`, static geometry).
- Consequence: **for an Orc computer, Hard's worker preference is dormant, because Grunts cannot hit Peasants.** It is active for a Human computer (a Footman reaches a Peon).
- This is the existing AI-081/AI-099 reach geometry; I did not change it. Making Grunts able to hit Peasants (for example a reach rule in `FirstMatchCombat`) needs an Architect decision. Normal is unaffected either way.
- The brief's example "Hard raider strikes the Peasant" is therefore fixtured with Footman vs Peon, and the Grunt vs Peasant case is a pinned reject.

## Fixtures (13 new keys, 286 total; all 273 existing keys green)

`difficulty_normal_identical`, `difficulty_unknown_normal`, `difficulty_knob_cadence`, `difficulty_knob_first_wave`, `difficulty_knob_wave_size`, `difficulty_knob_blade_target`, `difficulty_first_raid`, `difficulty_passive`, `difficulty_hard_targets_workers`, `difficulty_hard_hidden_worker_reject`, `difficulty_no_bank_bonus`, `difficulty_save_restore` (Hard at 1240/1241/2000; Easy at 39/40/2240/2241), `difficulty_never_orders_player` (Easy and Hard, both computer races, passive and pushing).

New pinned lines (passive player, both computer races give the same Easy line):
- `AI094_EASY barracks_ready=260 first_raid=2241 raiders=2 peak_blades=3 hq_attacked=2594 end_tick=4382 outcome=Defeat`
- `AI094_HARD barracks_ready=260 first_raid=1241 raiders=3 peak_blades=4 hq_attacked=1513 end_tick=2401 outcome=Defeat`
- `AI094_HARD_HUMAN_COMPUTER ... first_raid=1241 raiders=3 peak_blades=4 hq_attacked=1661 end_tick=2258 outcome=Defeat`

Hard's first raid is before 1601, so the D7 fallback is not needed. Normal is byte-identical: the 260/1601/1954 milestones, Defeat at 3742, both AI080 lines, `AI093_STATE_MOVE`, `races_default_identity`, `AI093_ORC_PLAYER_PASSIVE` and `AI093_HUMAN_COMPUTER` all passed unchanged. A save with `difficulty: "nightmare"` plays exactly like Normal.

## Mutations

- A (Easy cadence ignored: Easy thinks every 20): caught, `Easy knobs; expected=40,2240,2,3,False; actual=20,2240,2,3,False`.
- B (Hard worker preference off): caught, `Hard knobs; expected=20,1240,3,4,True; actual=20,1240,3,4,False`.
- Both were caught by the knob-table assertion, which runs first. The behavioural fixtures (think count, `difficulty_hard_targets_workers`, the pinned lines) sit behind it and were not isolated per mutation.

## Runtime change needed to turn the difficulty on (not done here)

AI-092 shows the difficulty row disabled (`FirstMatchFlow.cs:180-181` draws it with `ComingSoon`; `FirstMatchSetupScreen` lays out the three buttons). A later Runtime card must (1) make the three buttons clickable and write `Choice.difficulty`, (2) drop the "coming soon" label, and (3) update the setup fixtures that pin it disabled (`setup_*`). `FirstMatchSetup.cs:68` already clamps unknown values to Normal and `NewMatch(setup)` already copies the difficulty into the seats block, so no Simulation or save change is needed.

## Checkpoint 2026-12-06 / Game Coder

- Status: see the final hand-off for the landed SHA.
- Files: `unity/Assets/AshAndIron/Simulation/FirstMatchDifficulty.cs` (+ `.meta`), `FirstMatchSimulation.cs`, `Editor/FirstMatchFixtureVerifier.cs`, this report.
- Validation: Unity batch `RunOpeningEconomy` exit 0 with `AI004_OPENING_FIXTURES_SUCCEEDED` (286 keys) in `.tmp/ai094-unity-20261206`. No Web build (not needed).

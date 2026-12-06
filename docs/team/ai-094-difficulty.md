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

## Review

Game Reviewer (Opus), 2026-12-06. Gate: determinism and save format. Scope: `311a6d1` against the parent `3a1356d`. I did not edit the reviewed code. All runs used Unity 6000.6.5f1 in batch mode, each in a fresh worktree, `.tmp/ai094r-{unity,parent,mute,mutf}-20261206`, with `Library` copied from `.tmp/ai094-unity-20261206`. The parent run was unmodified. The candidate tree had one reviewer-only probe call at the top of `RunOpeningEconomy` (log only, not committed).

**Verdict: Pass for AI-094.**
- Normal is byte-identical to the parent, and the Easy and Hard lines are deterministic.
- My two mutations, which bypass the knob table, are both caught by behaviour fixtures.
- No save change.
- The coder's Grunt reach finding is **confirmed**. It **also affects Normal in the default match**: a parked Scout stalls Orc home defense (F-094-01). The Architect's D-094-01 ruling (reach floor, AI-127a) fixes the cause. Its fixtures should include this case.

### Findings

- **F-094-01 (Major, existing parity defect, seen in a run; not caused by `311a6d1`). In Normal, a player Scout near the Great Hall stalls Orc home defense.**
  - Reach, from `FirstMatchCombat.InReach`: (range + target radius)² ≥ d² × 32².
    - Grunt against Peasant, Peon or Scout: (23 + 8)² = 961, which is less than the 1024 an adjacent cell needs.
    - Footman against the same targets: (24 + 8)² = 1024, which reaches.
  - Probe output: `AI094R_REACH grunt_peasant_adj=False grunt_scout_adj=False grunt_peon_adj=False footman_peon_adj=True footman_scout_adj=True grunt_footman_adj=True`.
  - `ApproachCell` skips the target's own cell (`FirstMatchSimulation.cs:609`), and `Next` avoids hostile units. A Grunt therefore can **never** strike a worker or a Scout. The coder's claim is confirmed, and Scouts are affected as well.
  - Effect on the default match (Human player, Orc computer, Normal):
    - **Raids.** `RaidTarget` picks only combat units or the HQ, so Normal raiders ignore workers by design (AI-009). `AutoTarget` does include workers, but no strike in passing ever lands on a Peasant or a Scout. So the passive and opening lines are unaffected; this matches the Architect's prediction.
    - **Home defense.** `HomeDefense` accepts any visible non-worker, non-HQ player unit within 7 cells as an intruder, which includes a **Scout**. I reproduced it in the default match with only `HomeDefense` thinking: a player Scout on `Stop` at (30,8), 5 cells north of the Great Hall, puts Grunt #11 on `Attack` (work = 60). The Grunt walks next to the Scout and stays there. After 600 ticks: Scout hp 48, Grunt at (30,9), d² = 1, 0 strikes (`AI094R_SCOUT …`).
    - Because a live responder sets `hasResponder`, `HomeDefense` also stops answering any other intruder while the Scout stays. One Scout parked near the hall switches off Orc home defense and ties up a Grunt in Normal.
  - Follow-up for AI-127a (the D-094-01 commit): add a fixture where a parked Scout within 7 cells of the Great Hall is struck and killed by the home-defense Grunt, or the response ends. The fixture must fail on the current code. The ruling's `reach_floor_grunt_hits_peasant` fixture covers the strike, but not this stall in `HomeDefense`.
- **F-094-02 (Minor, coverage).** `difficulty_no_bank_bonus` checks every tick, as the brief asks: one `Equal` per resource per `Step` until the outcome or tick 4500, with at least 2000 ticks checked. Two limits:
  - It covers only the Orc computer bank (`bank[3..5]`, Grunt and War Barracks costs hard-coded) with a passive Human player. The Human-computer setups are not checked.
  - Refunds are assumed to be absent. That holds, because the script never cancels.
  - Follow-up: add the Orc-player runs (Human computer), using `Kind(RaceOf(s, 1), …)` instead of the hard-coded Grunt and War Barracks.
- **F-094-03 (Minor, evidence).**
  - My mutation F (Easy thinks every 20) passed every Easy pinned line and failed only at the think count. So `AI094_EASY` does not reflect the cadence knob, and the cadence fixture is its only guard. That guard is adequate.
  - The report says 286 keys, but the landed tree has **303** (the parent has 290; the branch moved under it). The report should be corrected.
  - Save and restore across the knob boundaries round-trips through `JsonUtility`, not `MatchSaveStore`. That is enough here, because the seats block is unchanged and `seats_save_restore_orc` already covers the store path.

### Checks against the brief

1. **Keys: verified.**
   - Candidate `311a6d1`: exit 0, 303 keys, all `=1`.
   - Parent `3a1356d`: exit 0, 290 keys, all `=1`.
   - The 13 new keys are the `difficulty_*` keys listed in the report.
2. **Normal is byte-identical: verified against my own parent run.**
   - I diffed the parent and candidate output and it is empty for: `AI027_ORC_MILESTONES` (`…260…1601…1954`), `AI083_PASSIVE end_tick=3742 outcome=Defeat`, both `AI080_STATS` lines, `AI093_STATE_MOVE sha=7a5a44cb… bytes=5441`, `AI093_ORC_PLAYER_PASSIVE` (3742) and `AI093_HUMAN_COMPUTER` (`…1601…1954 end_tick=3742`).
   - `races_default_identity` passes in both runs.
   - In the code, Normal gives 20 / 1600 / 2 / 3 / false. That matches the `ThinkInterval` and `RaidStartTick` constants and the literals it replaces (3 blades, 2 raiders), and the worker branch is gated off.
3. **The new lines are deterministic: verified.** My run reproduced `AI094_EASY …2241…2594…4382 Defeat`, `AI094_HARD …1241 raiders=3 peak_blades=4…1513…2401 Defeat`, `AI094_EASY_HUMAN_COMPUTER` and `AI094_HARD_HUMAN_COMPUTER …1661…2258` exactly as the coder pinned them. The pins are compared inside the run. Only tick-derived state is used: the cadence is `tick % ThinkTicks`.
4. **`difficulty_no_bank_bonus` checks every tick: verified by reading the code.** See F-094-02 for its scope.
5. **Save and restore across the knob boundaries: covered and green.**
   - Hard restored at 1240, 1241 and 2000, and Easy restored at 39, 40, 2240 and 2241, each continue to 3000 equal to the straight run.
   - The difficulty is read only from `s.seats.difficulty`. No new state is added.
6. **Unknown difficulty falls back to Normal: verified.**
   - `FirstMatchDifficulty.Of` maps anything other than exact `easy` or `hard` to Normal. That includes null seats, `""`, `"HARD"` and `"nightmare"`.
   - `Ensure` (step 2) normalises an unknown value to `normal` and keeps a known one, so the read before repair and the stored value always agree.
   - The fixture plays `"nightmare"` for 2100 ticks, and the JSON equals Normal.
7. **Mutations that bypass the knob table: both caught by behaviour fixtures.**
   - Mutation E: `ThinkComputer` sends a hard-coded 2 raiders, while the table still says 3 for Hard. Exit 1: `human computer, hard: wave size; expected=3; actual=2`.
   - Mutation F: `Step` uses the `ThinkInterval` constant, while the table still says 40 for Easy. Exit 1: `easy: think count in 400 ticks; expected=10; actual=20`. See also F-094-03.
8. **The Hard worker preference: verified by reading the code.**
   - Its order in `RaidTarget` is correct: combat within 3 cells first, then the nearest visible worker that can be struck, with ties going to the lower id, then the HQ.
   - `CanEverStrike` is static geometry with no occupancy check, so it is deterministic.
   - Once D-094-01 lands, Grunts pass `CanEverStrike` for workers, and `AI094_HARD` plus the Grunt reject fixture are expected to change. The ruling already allows this.

### Not verified

- I did not re-run the coder's mutations A and B.
- I did not run `npm run check` or `npm test`. `src/` is unchanged.
- No Web or device build. The difficulty buttons stay disabled in Runtime.
- I did not check that Phaser's Easy and Hard knobs give the same feel. That needs the C-RACE Hard smoke and AI-021.

### Checkpoint 2026-12-06 / Game Reviewer

- Status: review done. Verdict: Pass for AI-094.
- Changed files: this report only. The worktrees `.tmp/ai094r-*-20261206` can be deleted. `mute` and `mutf` each hold one mutation, and `unity` holds the reviewer probe.
- Exact next action: the coordinator adds the F-094-01 Scout home-defense fixture to AI-127a's D-094-01 acceptance criteria, and F-094-02 to the next Simulation card that touches the computer script.

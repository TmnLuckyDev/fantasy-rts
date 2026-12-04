# AI-036 KA-02 rule fixes

Owner: Game Coder (Opus). Branch `ai-004-first-unity-match`, base `dc4a893`. Staging worktree `.tmp/ai036-unity-20261204`. Unity 6000.6.5f1, Editor batch mode on Windows 10.

Scope: R17-U01, U02, U03, U05, U06a/b/c and U09 from the [AI-017 review](ai-017-independent-round-review.md), the Move-into-hostile-building rule and AI-016 scenario 1c from [AI-035 §4–6](ai-035-hero-rule-decisions.md), and the stacked Footman spawn from the KA-02 live replay.

## Reproduction before the change (`dc4a893`)

- U01: `FirstMatchFixtureVerifier.cs:312` asserted `NextStep(16,11,20,5) == (16,11)`, which is the stall. A Footman ordered from `(16,5)` jumped to `(16,11)` in one step.
- U02: `CombatTick` used `best=3.1f` as both the acquisition radius and the strike distance, so Guard and Raid Grunts struck from three cells.
- U03: `AdvanceCooldown` only ran in reach, so the cooldown froze during a chase.
- U05: the tick advanced before `if(tick%20==0) ThinkOrcs()`, so the first think ran in step 20.
- U06: `CombatTick` only ran for Raid and Guard. Attack kept tracking a hidden target.
- U09: `Issue` clamped the destination to `1..34/1..24` and accepted rock and deposit cells.
- Spawn: `ProductionTick` always spawned at `barracks.x+1, barracks.y`, which stacked every Footman on `(10,9)`.

## Design

- **One stepper.** `Simulation/FirstMatchSimulation.cs` (namespace `AshAndIron.Game.Rules`) now holds `NewMatch`, `Issue` (validation and the player intent), `Step` (one 20 Hz tick), `ThinkOrcs`, `NextCell` and `WillWalk`. `FirstMatchRuntime.Tick` and `Issue` call it. Telemetry strikes and HUD notices are passed in as callbacks. Every new fixture drives `Step`, the same code the player runs. This also closes the runtime-wiring gap in R17-U04 for the duel.
- **Step order.** If `tick % 20 == 0`, the AI think, or the D20 driver in density mode, runs first. Then the tick advances. Then each live actor is processed in list (ID) order. A combat unit's cooldown elapses at the start of its turn, so it behaves like Phaser's absolute `nextStrike`. Then come the dead-unit and dead-building removal, production, the walking flags, fog and the result.
- **Routing (U01).** `FirstMatchPath` uses a breadth-first distance field per goal, cached. Movement is 8-connected, one cell per step, and diagonals cannot cut a rock corner. The rock ring, the ridge columns outside rows 11–14 and the six deposit cells are impassable. When a direct diagonal step is tied for shortest, it is taken, so open-ground movement is unchanged (`(8,12)->(11,11)` still steps to `(9,11)`). Only static, public terrain is used.
- **Reach (U02).** `FirstMatchCombat.InReach` implements the AI-009 reach as base range plus target radius in units of 32 per cell, using squared integers. Footman against Grunt is 33, so orthogonal only. Grunt against Footman is 32. A Footman against a Hall is 54, so the diagonal counts. Guard, Raid, Idle, Move and Attack all use this one predicate.
- **Cooldown (U03).** `ElapseCooldown` runs for every live Footman and Grunt on every tick. The strike-on-ready cadence is still ticks 1, 13, …, 85.
- **Auto-strike (U06a/b).** Idle, Guard and Move units call `StrikeInReach`. It picks the visible hostile in reach with the smallest edge separation, which is Phaser's `separation`, with ties going to the lower ID. It never moves the unit. Units, Halls and buildings are all candidates. Move strikes and keeps walking in the same tick. The new `Stop` order never strikes and holds until the next accepted order. A STOP button was added to the bottom HUD row. AI-033 may move it.
- **Hidden Attack (U06c).** While the target is visible, `targetX/Y` tracks its cell. When the target is hidden (Human fog ≠ 2), the unit walks to the stored `targetX/Y`, which is the last cell it was seen in, and strikes in passing. On arrival it becomes Idle. If the target is visible again before arrival, the order is still Attack and the chase resumes. No new save field is needed.
- **Raid (U02 and AI-009).** The raider acquires the nearest visible Human combat unit within three cells, with ties going to the lower ID. It then closes and strikes only in reach. Otherwise it follows the route `(24,13)`, `(19,13)`, `(14,13)`, `(9,13)` and then goes to the Town Hall. Guard strikes in reach from its position only. Defensive pursuit stays deferred under AI-009.
- **Move targets (U09).** `Issue("Move")` rejects rock, deposit and out-of-bounds cells with a notice and no state change. It also rejects any order to a headquarters actor, because previously a selected Town Hall could be ordered to walk.
- **Move into a hostile building.** If a Move's best next step is a live hostile Hall or building cell, the unit stays on its current cell and becomes Idle. The check happens only on the step, when the cell is within one tile and therefore already visible. A tap is never rejected because of hidden occupancy. Other orders route around such a cell when an equal-progress alternative exists.
- **Spawn.** `TrySpawnCell` follows AI-009: grass outside the producer, nearest first, ties by `y` then `x`, never on an occupied cell. If no cell is free, the head waits at 95. The Barracks at `(9,9)` now spawns at `(9,8)`, `(8,9)` and `(10,9)`, so each Footman can be tapped on its own.
- **Side fixes that the new combat made reachable.** Dead buildings are removed and release their queued reservations without a refund. A builder whose foundation is gone becomes Idle. The "War Barracks complete." notice no longer leaks Orc progress to the player.
- **Save format.** It is unchanged: same fields, same `revision=1`. The only new value is the order string `"Stop"`, and `MatchSaveStore.IsValid` does not validate order strings. `cooldown` keeps its meaning of remaining ticks. Old saves load. A unit standing on a deposit in an old save steps off on its next move.

## Fixture keys (all appended to `AI004_OPENING_FIXTURES_SUCCEEDED`)

| Key | What `Step` proves |
| --- | --- |
| `ridge_arrival` | Nine routes from `(16,11)`, `(16,5)` and `(8,12)` to `(20,5)`, `(25,5)` and `(25,21)` each arrive. Each moves at most one cell per step and never stands on rock or a deposit. The path assertions now state the no-corner step and the passage step. |
| `strike_reach` | A Guard does not strike from 3 cells or diagonally and does strike when adjacent. A raider closes from 3 cells and every strike is in reach. |
| `chase_cooldown` | Strike at tick 1, the target steps away, a one-cell chase, then the next strike at tick 13. |
| `runtime_duel` | The AI-009 duel through `Step`: 82 HP after tick 1, the 8th strike at tick 85, the Grunt removed and its population released. |
| `orc_think_tick0` | After step 1, Peons #8, #9 and #10 hold Gather orders for gold, wood and stone. |
| `think_save_restore` | Save and restore through `MatchSaveStore` at ticks 0, 19, 20 and 21 give JSON at tick 80 identical to an uninterrupted run. |
| `raid_gate` | In the full AI run, the first Raid order comes at tick 1600 or later. |
| `idle_strike`, `idle_tie_lower_id`, `stop_no_strike` | An idle Footman hits the lower-ID Grunt of two at equal distance on tick 1 without moving. After Stop it makes no hits for 40 ticks. A new order restores hits. |
| `move_strike`, `move_no_chase` | A Move past a Grunt lands exactly one hit. The per-tick position trace is identical to the run without the Grunt, and the unit ends at its destination. |
| `attack_hidden_last_seen`, `attack_resume_visible` | When the target goes into fog, the unit walks to `(23,13)`, never beyond, and becomes Idle. In the second branch the target is seen again before arrival, the Attack resumes and lands. |
| `move_reject_blocked`, `hidden_attack_reject` | Moves to `(17,5)`, `(2,9)`, `(33,17)`, `(9,18)`, `(0,5)` and `(40,13)` and a Town Hall move are rejected with no order change. An Attack on the hidden HQ #7 is rejected. |
| `move_hostile_hq_stop` | A Move from `(14,13)` to the hidden HQ `(30,13)` is accepted as a Move. The unit never enters `(30,13)`, ends Idle next to it, and the HQ loses exactly 10 HP per hit, starting with the first ready tick in reach. |
| `spawn_offset` | Three queued Footmen spawn at `(9,8)`, `(8,9)` and `(10,9)`, and all reservations convert. |

Full AI run log line: `AI036_ORC_MILESTONES war_barracks_ready=258 first_raid=1601 end_tick=2794 outcome=Defeat`. In this run the Human side is left idle. The raid is assigned at think tick 1600 and first observed after step 1601. The idle Human side loses at tick 2794, even though both Footmen auto-strike.

## AI-016 scenario 1c, revised expectation

Tapping the last-known HQ gives a Move toward the remembered position, and never an Attack order. The unit stops on a free cell next to the HQ footprint and never stands on `(30,13)`. Once the HQ is visible and in reach, the unit strikes it without a new order, for 10 HP per hit every 12 ticks. No HUD element shows hidden state before then. Earlier contact numbers, such as the Footman at 48 HP, will differ: the Guard now strikes only when adjacent, and idle units now strike back.

## Checkpoint 1 — 2026-12-04, rules and fixtures

- Status: In Progress. All rule fixes and fixtures are implemented in the staging worktree, and the full fixture marker is green (exit 0, `Exiting batchmode successfully now!`). Log: `.tmp/ai036-unity-20261204/unity/Logs/ai036-fixtures.log`.
- Files: `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs` (new), `FirstMatchPath.cs`, `FirstMatchCombat.cs`, `Runtime/FirstMatchRuntime.cs`, `Editor/FirstMatchFixtureVerifier.cs`.
- Next action: commit, build Web from the committed SHA in the worktree with `FirstMatchWebBuild.BuildWeb`, serve on 4181, smoke and record the WASM SHA-256.

## Checkpoint 2 — 2026-12-04, frozen Web candidate

- Status: Done for the Coder. Source `b101375e8f291186808be3a4e7bea299fb5b6f24`. The staging worktree is at that SHA with no source changes. Only build-time line-ending churn remains in `ProjectSettings/*.asset`.
- Fixtures: `FirstMatchFixtureVerifier.RunOpeningEconomy` printed the full `AI004_OPENING_FIXTURES_SUCCEEDED` marker with every earlier key and the 22 new AI-036 keys, exit 0.
- Web: `FirstMatchWebBuild.BuildWeb` printed `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6410033`, exit 0. Log: `.tmp/ai036-unity-20261204/unity/Logs/ai036-web-build.log`.
- Frozen artifact: `.tmp/ai036-unity-20261204/unity/Builds/Web`, served with `node scripts/serve-web.mjs 4181` from the staging `unity/` folder. Do not rebuild over it.
  - `Build/Web.wasm.gz` SHA-256 `6ec103e0e8910058b0737f455694dda627735b155d54ca81ec2a0a2e539fcd35`
  - `Build/Web.data.gz` SHA-256 `837a0facadc32cacc117391308ef084dfb206b8609f7ae6a90b688f53c1b21ac`
- Smoke: `check-web.mjs http://127.0.0.1:4181/` passed on desktop Chromium 1440×900 in 6772 ms and with `--mobile` on Pixel 7 emulation in 14652 ms.
- Not verified by the Coder: played touch or mouse replay of the new rules in the browser, and HQ victory.
- Next action: the Playtester replays HQ victory on `http://127.0.0.1:4181/` at 420×740 with mouse, then AI-016 scenario 1c with the revised expectation above. Re-record Orc milestone ticks, because think now starts at tick 0.

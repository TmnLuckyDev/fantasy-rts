# AI-064 AI-036 review fixes

Owner: Game Coder (Opus). Branch `ai-004-first-unity-match`, base `2111d01`. Staging worktree `.tmp/ai064-unity-20261204` (Library copied from `.tmp/ai036-unity-20261204`). Unity 6000.6.5f1, Editor batch mode, Windows 10.0.19045. Scope: `unity/Assets/AshAndIron/Simulation/*.cs` and an AI-064 block in `Editor/FirstMatchFixtureVerifier.cs`. `Runtime/` is not touched (AI-033 owns it).

Findings: "AI-036 review, commit `b101375`" in [AI-017](ai-017-independent-round-review.md). A36-03 was closed by the Reviewer (no build ever wrote `"Recruit"`), so it has no change here. A36-05, A36-06 and A36-07 were added by the final review.

## Reproduction before the change (`2111d01`)

- A36-01: the new `diagonal_attack_approach` fixture, run against the AI-036 routing (mutation run, below), fails with `diagonal Attack never shares the target's cell`. The Footman at (26,11) steps onto the Grunt at (27,12).
- A36-02: with the old `target == null || hp <= 0 -> Idle` line restored, `attack_dead_hidden_walks` fails with `hidden-target run 1 stops at the last seen cell; expected=(23, 13); actual=(20, 13)`. The unit stopped at once when its target died in fog.
- A36-05, A36-06, A36-07: by source. Farm armour was 0 (a hit took 15). `ProductionTick` spawned regardless of capacity. `raid_gate` accepted `raidTick < 0`.

## Changes

- **A36-01 approach cell (`FirstMatchSimulation.Next`, `ApproachCell`).** A pursuer is an Attack unit with a visible target or a raider with a target. It routes to the free cell from which `InReach` holds, nearest by path distance (BFS field), ties by lower `y` then lower `x`, never the target's own cell. "Free" means no other live unit or structure; a Human pursuer ignores hostiles on cells it cannot see, so the choice leaks nothing. If every in-reach cell is taken, the pursuer closes on the target cell instead and waits; it keeps its order and is not presented as walking (`WillWalk` now reports whether `NextCell` actually moves). Every Attack walk and every pursuit also treats live hostile units as blocked cells. Blocking is evaluated only on the mover's neighbours, which a Human unit always sees. `NextCell` (the presentation preview) uses the same function, so the preview and the step agree. Raid route walking and Move are unchanged.
- **A36-02 missing or dead target (`AttackTick`).** A missing or dead target is handled exactly like a hidden one: strike in passing, walk to `targetX/Y` (the last seen cell), Idle on arrival (Phaser `match.ts:1537-1548`). The order ends at once only when the death is seen: this unit's own killing strike, or a corpse still in the list on a visible cell in this step. An Attack walking to its last seen cell that is blocked by a hostile ends Idle next to it, as a Move does.
  - Deviation from the Reviewer's suggested rule ("Idle at once when the last seen cell is visible"): that rule leaks. In the AI-036 fixture start the last seen cell (23,13) is visible from (20,13) while the live target is hidden at (30,21); a death in fog would then stop the unit at once, while a live hidden target keeps it walking. The rule above depends only on whether the death itself was seen.
- **A36-05.** `FirstMatchCombat.Armor` returns 1 for `Farm` and `Boar Farm`.
- **A36-06.** New `FirstMatchSimulation.PopulationLimit(state, team)`: 10 plus 10 per live Ready Farm/Boar Farm. `ProductionTick` holds the head at 95 while `used + 1 > limit`, before the spawn-cell search. The runtime HUD still has its own equal `PopulationLimit` (`FirstMatchRuntime.cs:373`); AI-033 or a later Runtime task should call the simulation one instead.
- **A36-07.** `raid_gate` now requires `raidTick >= 1600`; the destruction, builder and notice fixtures are below.
- **A36-04 D20 driver shift (recorded, no code change).** Since AI-036 the driver (like the Orc think) runs inside the step that starts at state tick 0, 20, 40, …, before `tick++`. Before AI-036 it ran after the increment, inside the step that ended at tick 20. The tick value the driver sees is the same (multiple of 20), but its effects are applied one step later: a D20 top-up is first visible in the state at tick 21, not 20. Populate's tick-0 drive is now repeated by step 1, which is a no-op (fixture-proven). The `density_fixture` and `density_drive` keys call `Populate`/`Drive` directly, not `Step`, so they assert the same values as before. The D20 driver stays fixture-only: the runtime passes it to `Step` only in density mode. Quoted D20 numbers outside the fixtures (AI-025 run 1 on port 4180: "automatic window at tick 240") come from a pre-AI-036 build. With this shift, U02 reach and A36-01 approach, they are not comparable and must be re-derived from the next D20 run rather than recomputed.

## Fixture keys (appended to `AI004_OPENING_FIXTURES_SUCCEEDED`)

| Key | What `Step` proves |
| --- | --- |
| `diagonal_attack_approach` | Footman (26,11) attacks Grunt (27,12): never shares its cell, first strike at tick 10 from (27,11). |
| `diagonal_raid_approach` | Raider (26,13) against Footman (25,12): never shares its cell, first strike at tick 10 from (26,12). |
| `approach_wait_no_stack` | All four in-reach cells held by friendly Footmen: the chaser stays at (26,11) for 40 ticks, not walking, order still Attack, no strike. When (27,11) frees it moves there, never stacks, and strikes. |
| `attack_dead_hidden_walks` | Target alive in fog, killed in fog and removed in fog give identical per-tick traces (cell, order, walking) and all end Idle at the last seen cell (23,13). |
| `attack_dead_seen_idle` | The unit's own kill ends the order at once and it never steps onto the corpse cell; a visible corpse also ends it at once without walking. |
| `farm_armor` | An idle Grunt takes a Ready Farm from 310 to 296. |
| `farm_loss_spawn_hold` | 10 used, 1 queued, Farm lost: limit 20 -> 10, no spawn for 150 ticks, head waits at 95, reservation held; one free slot spawns on the next step and converts the reservation. |
| `building_loss_release` | A destroyed Ready Barracks with 2 queued releases both reservations, refunds nothing, is removed and spawns nothing. |
| `builder_site_lost` | The builder of a destroyed Farm foundation becomes Idle. |
| `orc_build_no_notice` | In one step a War Barracks and a Barracks complete; the only notice is `Barracks complete.` |
| `d20_drive_tick` | The repeat drive after Populate is a no-op; a top-up is absent at tick 20 and present at tick 21; the driver runs at state ticks 0, 20, 40. |
| `raid_gate_required` | The full AI run must actually raid, no earlier than tick 1600 (log: `first_raid=1601`). |

Mutation evidence (fix removed, fixture run, then restored): `Logs/ai064-mutation-a3601.log` fails on `diagonal Attack never shares the target's cell`; `Logs/ai064-mutation-a3602.log` fails on `hidden-target run 1 stops at the last seen cell`. A36-05 (295 instead of 296), A36-06 (spawn at tick 95) and `raid_gate` were traced by source only.

## Known limits

- Two friendly pursuers may pick the same free cell and stack on each other; friendly stacking predates AI-064 (Move and spawn-adjacent cases too).
- A Move order may still pass over an enemy unit's cell (AI-009 line 47 makes units passable for routing); only Attack and pursuit avoid hostile units.
- A target killed by another unit later in the same step is gone by the attacker's next turn, so the attacker walks one cell onto the last seen cell and then idles (the Phaser behaviour).
- The Orc AI's `CanTarget` ignores fog (noted by the Reviewer, predates AI-036); not changed.

## Checkpoint 1 — 2026-12-04, fixes and fixtures green

- Status: In Progress until committed and the Reviewer confirms.
- Files: `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs`, `FirstMatchCombat.cs`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, this report.
- Checks: `FirstMatchFixtureVerifier.RunOpeningEconomy` in the staging worktree, exit 0, full marker with every earlier key plus the 12 AI-064 keys, `AI036_ORC_MILESTONES war_barracks_ready=258 first_raid=1601 end_tick=2794 outcome=Defeat` (unchanged), `Exiting batchmode successfully now!`. Log `.tmp/ai064-unity-20261204/unity/Logs/ai064-fixtures.log`. Only harmless obsolete `BuildTargetGroup` warnings.
- Next action: commit on `ai-004-first-unity-match`, re-run the fixtures on the committed SHA and hand the marker log to the Reviewer.

## Checkpoint 2 — 2026-12-04, committed and re-verified

- Status: Done for the Coder, pending the Reviewer's confirmation. Source commit `4d80f83` on `ai-004-first-unity-match` (cherry-picked from staging commit `cb54b34`, base `85847d2`). Not pushed.
- Fixtures on `4d80f83` (staging worktree checked out at that SHA, no source changes): `FirstMatchFixtureVerifier.RunOpeningEconomy`, exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with 64 keys (all 52 earlier keys plus 12 AI-064 keys), `AI036_ORC_MILESTONES war_barracks_ready=258 first_raid=1601 end_tick=2794 outcome=Defeat`, `Exiting batchmode successfully now!`, no `Fixture failed`, no `error CS`. Log: `.tmp/ai064-unity-20261204/unity/Logs/ai064-fixtures-4d80f83.log`.
- No Web build (AI-033 builds on top). The runtime still has its own `PopulationLimit`; replacing it with `FirstMatchSimulation.PopulationLimit` is a Runtime follow-up for AI-033.
- Next action: the Game Reviewer checks the log above and the A36-02 deviation, then gives KA-02 rules sign-off; AI-033 rebases onto `4d80f83` and keeps both fixture blocks.

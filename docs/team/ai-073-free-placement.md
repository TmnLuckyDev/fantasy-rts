# AI-073 Free building placement and multiple buildings

**Owner** Game Coder. **Tag** Simulation. **Editor** Unity 6000.6.5f1, batch `RunOpeningEconomy`, no Web build.

## Checkpoint 2026-12-05

- **Status** Done for the Simulation scope. Runtime untouched (AI-070 owns it).
- **Rules** `FirstMatchSimulation.TryBuild(state, team, workerId, kind, x, y, out reason)` returns "" when accepted, else a notice, with a stable reason code. `PlacementError(state, kind, x, y)` runs the placement checks alone (for the AI-075 ghost). `BuildAtCheckpoint(state, kind, out reason)` is the thin wrapper for the old fixed cells: Peasant 2 builds a Barracks at (9,9), Peasant 3 a Farm at (9,16); it equals `TryBuild` at those cells (fixture).
- **Checks, in order** match not ended, team 0, kind Barracks or Farm, owned living worker, inside the map, explored (`humanVisibility >= 1`), passable terrain (rock ridge, deposits, border), radial clearance, wood, stone, builder can reach the cell. Reject leaves the state JSON identical.
- **Clearance** Phaser `placementError` on the 32 px cell grid: footprint radius Barracks 20, Farm 16, Hall 30; between structures `distance < r1 + r2`; a unit blocks within `r + 9 + 2` (the two-unit margin), so a unit on the cell. Examples: Barracks needs 1.25 cells from another Barracks (orthogonal neighbour blocked, diagonal allowed), Farms may touch, a Farm cannot sit next to the Town Hall.
- **Hidden obstruction** A hostile unit not currently visible, or a hostile structure on unexplored ground, rejects with the generic `blocked_site`; once seen it reports `unit_in_way` or `too_close`. No fogged entity is leaked.
- **Reason codes** `match_ended team unknown_kind worker outside_map unexplored terrain blocked_site too_close unit_in_way need_wood need_stone unreachable`.
- **Limits lifted** No per-kind limit (Phaser `economy.ts:21`); the AI-009 one-per-kind rule is Runtime-only and stays until AI-075. Each completed Farm adds 10 through `PopulationLimit`: 10 to 20 to 30 (fixture).
- **Foundation HP** 110 for both kinds, as `BuildTick` and AI-009 did (not 20% of 310). No change.
- **Save format** Unchanged. No new field: a foundation is a `MatchUnit` in `buildings` with order "Building". Old saves load as before; fixture `build_save_restore` saves at ticks 1, 40, 120, 200 and equals the uninterrupted run at tick 400.
- **Orc AI** Unchanged, still builds at (26,9) without `TryBuild`. Milestones identical: `war_barracks_ready=258 first_raid=1601 hq_attacked=1905 end_tick=2794`.
- **Fixtures** 116 keys (106 plus 10, in a `// AI-073` block): `build_free_site_ok build_unexplored_reject build_overlap_reject build_rock_reject build_funds_worker_reject build_hidden_generic build_second_farm_raises_cap build_two_barracks_two_queues build_checkpoint_wrapper build_save_restore`. Card names map: `build_unexplored_reject`, `build_overlap_reject`, `build_rock_reject`, `build_second_farm_raises_cap`, `build_two_barracks_two_queues`, `build_save_restore` as listed; `build_free_site_ok` covers (12,16) and (12,19) with 140 wood and 40 stone spent.
- **Result** `RunOpeningEconomy` exit 0 and the `AI004_OPENING_FIXTURES_SUCCEEDED` marker with all 116 keys.

## Runtime hook for AI-075 (not applied)

1. Replace `BuildHuman` and `BuildFarm` (`FirstMatchRuntime.cs:425-426`) bodies with `notice = FirstMatchSimulation.BuildAtCheckpoint(state, "Barracks" or "Farm", out _); if (notice == "") Save();` after the existing `paused` guard. This also removes the duplicated 90/45 and 70/20 costs and the one-of-each limit.
2. For the ghost: on each drag cell, call `FirstMatchSimulation.PlacementError(state, kind, x, y)` and tint red with `PlacementNotice(code)` when non-empty. On confirm: `TryBuild(state, 0, selectedWorkerId, kind, cx, cy, out reason)`; on "" call `Save()`, else `notice = text`.
3. The HUD recruit button (`TrainHuman`, `HumanRecruitCount`) finds the first Ready Barracks only; with several Barracks pick the Barracks with the smallest `queued` (ties by lower id) or the selected one. `ProductionTick` already runs every Barracks.
4. Keep the render size for `Farm` and `Barracks` as is; the cell is the centre.

## Next action

Coordinator: record AI-073 done; AI-075 (placement UI) and AI-077 (group build) depend on this.

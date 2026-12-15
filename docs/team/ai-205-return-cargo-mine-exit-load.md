# AI-205: return cargo, gold-mine exit speed, 25 per load

Three items the user reported, all in the Unity simulation and runtime.

1. **Return cargo.** Select one or more workers that carry wood, stone or gold, then tap or right-click your own Hall or a finished Settlement. The workers deliver their loads and then go back to the resource they carried. Before this change the tap did nothing.
   - Phaser has no separate return order. Its gather job delivers first and then resumes, and Unity now gets the same effect through the normal order path: `FirstMatchPointer.Resolve` returns `PointerOrderKind.Return`, and `FirstMatchCommandCard.Execute` calls `FirstMatchSimulation.IssueGroup` with `"Return"`.
   - Only the workers carrying cargo get the order. Each one takes a standing `Gather` for its cargo kind. If the deposit it tapped last is still valid, it keeps that deposit. Delivery goes to the nearest drop-off (`DropOff`).
   - The order is rejected as a whole if nobody carries anything (`no_cargo`) or if a soldier is in the group.
   - On a damaged Hall, loaded workers return their cargo before any repair. Workers with no cargo still repair.
   - The save format is unchanged.
2. **Workers sped out of the gold mine.** The simulation was correct: a worker moves at most one cell per tick. The bug was in the presentation and had two causes:
   - `FirstMatchSimulation.NextCell` is a read-only preview used only for rendering. For a loaded gatherer holding a standing cell, it aimed at that cell, because `GatherTick` puts the standing cell back into targetX/Y after each walk step. The rendered root therefore slid back toward the deposit and then snapped about two cells forward on every step. The fixture measured a per-tick jump of 2.74 cells against a walk step of 0.125. The preview now aims at the drop-off, the same way `GatherTick` does. This bug also affected wood and stone workers ordered as a group.
   - The mine-exit pose in `AshAndIronPresentation.WorkerMotion` lerped the sprite from the mine mouth to the moving root over 7 ticks. That added the gap between the mouth and the standing cell to the walk, which peaked at about 3x walk speed. The worker now fades in and scales up where it is actually walking.
   - Neither fix changes simulation state or timing, so neither changes a pin.
3. **Slower gathering (D-205-01).** `GatherAmount` is now 25/25/25 (was 30/35/25). The AI-188 work ticks of 42/48/60 are unchanged. With race modifiers, Dwarf stone is 29 and Undead loads are 23.

## Checkpoint 2026-12-15 (Game Coder)

- **Status:** Done. Rebased onto 76d91fa.
- **Files changed:**
  - `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs`
  - `unity/Assets/AshAndIron/Runtime/FirstMatchPointer.cs`
  - `unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs`
  - `unity/Assets/AshAndIron/Runtime/FirstMatchCommandCard.cs`
  - `unity/Assets/AshAndIron/Runtime/AshAndIronPresentation.cs`
  - `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`
  - `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.Undead.cs`
  - `docs/team/deviation-register.md`
  - this report
- **New fixture keys:** `return_cargo=1 mine_exit_speed=1 gather_load_25=1`.
- **Validation:** `FirstMatchFixtureVerifier.RunOpeningEconomy` exited with code 0 and printed the `AI004_OPENING_FIXTURES_SUCCEEDED` marker with the three new keys. The log is `.tmp/buildpanel-unity-20261213/ai205-final.log`. It also printed:
  - `AI205_MINE_EXIT max_sprite_step=0.177 max_root_step=0.177 walk_step=0.125`, which is one diagonal walk step.
  - `AI205_RETURN_CARGO load=25`.
- **Re-pins, all caused by the base load of 25:**
  - AI027 and AI036 Orc milestones: Barracks paid 101 -> 161, War Barracks ready 272 -> 356, reinforcements done 470 -> 550.
  - AI093_HUMAN_COMPUTER: same values as AI027.
  - AI080 stats, opening and raid lines.
  - AI097 rates.
  - AI093_STATE_MOVE SHA, plus the four Ai093Identity trace hashes (passive, opening, hall, troops).
  - AI094: Easy and Hard, Orc and Human computer, Barracks ready 304/272 -> 356.
  - AI117B Classic raids: Hard Hall hit at 1950 for the Human player (was 1932) and 1954 for the Orc player (was 1933).
  - AI143 and AI135 skirmish runs: 2 waves instead of 3 in the passive run.
  - AI130 progression baseline: Hall 2 at 1160, Hall 3 not reached.
  - AI187 computer passive runs: heavy at 2640 on Normal. On Hard, heavy now appears at 2420 and the match ends at 2422.
  - AI118 finite-stock loads: 25, 25 and 20.
- **Fixture correction:** the AI-117b check that a routing raider heads for the Hall start now skips a raider that has a hostile in reach. While striking, `RaidTick` leaves the raider's last walk target as it was. The slower economy exposed this case on Hard at tick 1833, when a Pikeman was adjacent to the raider.
- **Next action:** a game-playtester replay of a normal match covering three things: a loaded worker tapping the Hall, a group gathering gold and exiting the mine, and the slower opening timing.

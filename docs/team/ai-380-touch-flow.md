# AI-380 Touch input fixes (playtest AI-379 issues 1, 3d, 4, 7)

Branch `c/ai-380-touch` (on main 1c68c38b).

## Checkpoint 2026-12-22 (Game Coder)

- Menu collapse: a tile pick that starts placement closes the build sheet at once (`BuildTileTap`); the placing command card (status line + STOP BUILDING) is the slim bar, the next map taps place. A world tap that closes the MENU or a sheet is used up and arms an order guard (0.4 s; also after any sheet close), so `TouchTap` never issues a move from it.
- Unit tap with the MENU open closes it and selects the unit (`MenuTapConsumed`, same as the sheet branch).
- Double tap: real time 0.35 s plus one frame of slack (capped 0.15 s), 40 dp (>= 24 px), same unit or same kind, accepts an already selected unit (`FirstMatchDoubleTap`, `FirstMatchTouchFlow`).
- Building tap priority: an idle (Idle/Stop) own unit does not beat an own building or Hall whose footprint (FootHalf) covers the tapped cell (`BuildingOverIdleUnit`); moving or attacking units keep the tap.
- Builder resume: `FirstMatchWorkers.MarkBuilder/FinishBuild` (player-side Build assignments store NoJob=2 in the unused unit field `hero` when the worker was not gathering). Finishing: gather job -> back to Gather; none -> AutoGather. Computer paths leave the flag 0 and keep the old rule. Mirrored in WorldSim (`WorldSim.MarkBuilder/FinishBuild`, `SetBuild`, `BuildTick`, queue follow-up keeps the flag).
- Fixture `VerifyTouchFlow` (`touch_flow=1`); quick entry `FirstMatchFixtureVerifier.RunTouchFlow`.
- Pins: one re-pin, `Ai093Identity("troops")` f7ae1c78c9d50000 -> ffadb716662a114e (scripted Peasants 2 and 3 were idle builders). No `^AI\d+` line changed; 33 lines added by the new fixture. See `ai-380-pins-new.txt` (679 lines).
- Validation: `RunOpeningEconomy` 3 runs (1 failed on the troops pin, 2 with mismatch logging, 3 green exit 0), `world-parity.ps1` WORLD_PARITY_OK scripts=32, `WorldSkirmishTest.Run golden` AI248A_SKIRMISH_OK checks=4206.
- Not verified on a device: the live-build tap leak itself (touch path needs a camera); the logic is pinned through the probe and source pins. Next: game-playtester replay of issues 1, 3d, 4, 7 on a fresh Web build.

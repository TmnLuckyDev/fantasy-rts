# AI-072 Attack-move (Simulation)

Owner: Game Coder. Card: `docs/team/ai-071-phaser-parity-audit.md` (AI-072). Staging: `.tmp/ai072-unity-20261205`.

## Rule

- New order string `"Advance"` for `FirstMatchSimulation.Issue` (single, combat units only) and `IssueGroup` (every combat unit gets `Advance` on its AI-029 slot; workers in a mixed group get a plain `Move`). Reject codes unchanged (`GroupOrder`, `GroupBlocked`, `GroupNoRoom`, ...).
- Destination stays in `targetX/targetY`; no target is stored. Each tick `AdvanceTarget` picks the nearest hostile combat unit within 3 cells (`RaidAcquireCells`) that passes `CanSee` (Human fog), ties by lower ID. In reach: stand and strike on cooldown. Otherwise close on it (approach cell, never onto an enemy). No target: strike in reach in passing like Move, then keep walking. Arrival with no target ends `Idle`. Hidden enemies never acquire; killed or hidden targets resume the walk.
- Passage queue (AI-029) now covers `Advance` as well as `Move`. AI-009 tick order unchanged; no Step change except the new branch.
- Save: order is a free string and `MatchSaveStore` does not validate orders, so no migration. Old saves load unchanged; nothing new is serialized.

## Runtime hook for AI-078 (do not edit Runtime here)

- Single: `FirstMatchSimulation.Issue(state, 0, selectedId, "Advance", cellX, cellY, 0)`.
- Group: `FirstMatchSimulation.IssueGroup(state, 0, ids, "Advance", cellX, cellY, out reason)`; same notice and reason handling as `IssueGroupOrder("Move", x, y)` (FirstMatchRuntime.cs ~line 219 `bool world = order=="Move"` must also be true for "Advance"; the pending-target tap then calls these).
- Presentation may read `unit.order == "Advance"` and `FirstMatchSimulation.AdvanceTarget(state, unit)` (fog-safe) for feedback; `walking` is set by `WillWalk` as for Move.

## Fixtures (`// AI-072` block, marker keys appended)

`advance_engages_in_passing`, `advance_ignores_hidden`, `advance_vs_move`, `advance_group` (mixed group, kills a Grunt on the way, idle on slots, replay identical JSON, reject codes), `advance_save_restore` (ticks 1, 40, 70, 100). Total keys 111 (106 + 5).

## Checkpoint 2026-12-05

- Status: Done in staging; fixtures green (exit 0, 111 keys).
- Command: `Start-Process Unity.exe -batchmode -nographics -quit -projectPath "<abs>" -executeMethod FirstMatchFixtureVerifier.RunOpeningEconomy -logFile "<abs>"` on Unity 6000.6.5f1, Windows. Orc milestone fixtures (`orc_milestones`) green.
- Next: rebase onto latest HEAD, cherry-pick to `ai-004-first-unity-match`, rerun fixtures, then AI-078 adds the button.

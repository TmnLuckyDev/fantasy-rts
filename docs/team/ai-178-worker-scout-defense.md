# AI-178 Worker and Scout retaliation

Owner is Game Coder. This follows AI-147 on `ai-004-first-unity-match` at `34667ae`.

## Checkpoint 2026-12-12

- **Status** Implemented and verified in the combined Unity fixture run.
- **Rules** A Peasant, Peon or Scout that survives a hit can deal 4 base damage back to the visible attacker within one cell. The normal armor calculation gives 1 damage against an unupgraded Footman or Grunt. The reply happens when melee damage or an arrow lands. It respects the 12-tick cooldown and explicit Stop. The unit stays on its current order and attacks only in response to a hit. AI-147 already enables targeting visible Peasants, Peons and Scouts on desktop and touch.
- **Files** `FirstMatchSimulation.cs`, `FirstMatchMissiles.cs`, and `FirstMatchState.cs` implement the response. The existing `queued` field saves the cooldown on workers and Scouts. `FirstMatchCombatFx.cs` uses the actual retaliation target for the lunge and hit flash. `FirstMatchFixtureVerifier.cs` adds `worker_scout_retaliation=1` for the three unit kinds, the saved cooldown, and adjacent versus distant arrows.
- **Checks** `git diff --check` passed. Unity 6000.6.5f1 batch on Windows passed `FirstMatchFixtureVerifier.RunOpeningEconomy` with 420 fixture keys, including `worker_scout_retaliation=1`. All 13 compared combat, economy and save markers match the recorded AI-118 baseline. The batch log is `.tmp/ai177-preview-20261212/unity/Logs/ai177-ai178-fixtures.log`.
- **Next action** The coordinator can include AI-178 in the combined WebGL playtest build.

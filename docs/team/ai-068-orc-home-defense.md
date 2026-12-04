# AI-068 Orc home defense (AI-065 C1)

Owner: Game Coder. Branch `ai-004-first-unity-match`, base `4303ae7`. Staging worktree `.tmp/ai068-unity-20261204` (Library copied from `.tmp/ai027-unity-20261204`). Unity 6000.6.5f1 batch mode, Windows 10.0.19045. Scope: `Simulation/FirstMatchSimulation.cs` and an `// AI-068` fixture block in `Editor/FirstMatchFixtureVerifier.cs`. `Runtime/`, `Issue`, save format untouched. No Web build.

## Rule (spec: AI-065 "Decision")

`HomeDefense(s)` is called from `ThinkOrcs` after the guard block and before the wave rule (same tick-0/every-20 think, no new per-tick scan). Constants `HomeDefenseCells = 7`, `HomeLeashCells = 11`, `HomeSkipCells = 3`, integer squared compares on cells (Hall at (30,13)).

- Intruder: living Human unit, not a Peasant, `CanSee(hall, unit)` true, within 7 cells of the Great Hall. Nearest to the Hall wins, ties by lower ID.
- Responders: Orc Grunts with order `Idle` (Guard, Raid, Build, Gather never) and more than 3 cells from the intruder get the ordinary `Attack` order on the intruder ID. No new order, field or save change.
- End: existing Attack end (target dies, or hidden: walk to last seen cell then Idle) plus, at each think, an Attack whose Human target is more than 11 cells from the Hall goes `Idle`.
- Raid precedence unchanged: responders are not `Idle`, so a pair waits for the next think.

Spec correction: the spec says Hall sight is 10 tiles; `FirstMatchVisibility.Radius` gives the Great Hall 6 (Barracks/Farm 4, others 5). The check goes through `CanSee` as specified, so an intruder between 6 and 7 cells is answered only when another Orc unit sees it within 5. Left as is; raising the Hall radius would change Orc fog (AI-027) and Human-side visuals.

## Fixture keys (appended after `terminal_no_resume`, 72 earlier keys kept)

| Key | What `Step` proves |
| --- | --- |
| `orc_home_defense_trigger` | Footman at 7.0 cells: reserve gets Attack on it, guard stays; 7.07 cells no; Peasant ignored; Raid, Build, Gather unchanged; Grunt within 3 cells skipped; nearest wins; lower ID on ties; responder strikes. |
| `orc_home_defense_end` | Target killed: Idle, no re-trigger over 80 ticks. Target moved to 12 cells while still seen by another Orc: Idle at the think, no loop. Target hidden: Grunt stops at last seen, Idle, does not chase into fog. |
| `orc_home_defense_fog` | Hidden Human unit at 8, 9, 10 cells (and 7.0 with no Orc viewer in range) gives byte-identical Orc traces to an absent one over 100 ticks. |
| `orc_home_defense_save_restore` | Save at ticks 0, 1, 19, 20, 21, 60 and restore equals the straight run to tick 200. |
| `orc_lone_footman_rush` | Footman ordered on the Great Hall at about tick 500 dies; Hall >= 1400; no outcome. |

## Checkpoint 1, 2026-12-04, implemented and green

- Status: Done for the Coder, pending review.
- Files: `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, this report.
- Check: `FirstMatchFixtureVerifier.RunOpeningEconomy`, exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with 72 earlier keys plus the 5 AI-068 keys, `Exiting batchmode successfully now!`, no `Fixture failed`, no `error CS`. Milestones unchanged: `war_barracks_ready=258 first_raid=1601 hq_attacked=1905 end_tick=2794`. Log `.tmp/ai068-unity-20261204/unity/Logs/ai068-green.log`.
- Mutation: with the `HomeDefense(s)` call disabled, exit 1, `Fixture failed: reserve answers an intruder at 7.0 cells; expected=Attack; actual=Idle`. Log `ai068-mutation.log`.
- Unity note: `Unity.exe` detaches from PowerShell; use `Start-Process -Wait -PassThru` to get the exit code.
- Next action: Playtester runs lone Footman rush x3, Line B Grunts-first x3, Line B HQ-first x3 and Line A continuous recruiting x3 on the next Runtime candidate that includes this commit.

## Checkpoint 2, 2026-12-04, review follow-up

- A68-01: the leash in `HomeDefense` now applies only when `CanSee(hall, target)` is true; a hidden target takes the ordinary hidden path (walk to the last seen cell, then Idle). `orc_home_defense_end` gained a case: a hidden target 10 cells and 12 cells from the Hall (kept out of the Grunt's walk so it stays hidden) gives identical 200-tick Orc traces. The first attempt at (20,13)/(18,13) differed because the walking Grunt legitimately saw the nearer one; that was a bad fixture position, not a leak.
- A68-02: per-fixture mutation for `orc_lone_footman_rush` (below).
- A68-03: accepted deviation, recorded: the Great Hall sight radius stays 6 (`FirstMatchVisibility.Radius`), so the trigger "within 7 cells" is "within 7 cells and seen" (an intruder between 6 and 7 is answered only when another Orc unit sees it within 5). The spec's "Hall sight is 10 tiles" was wrong.
- Check: `RunOpeningEconomy` exit 0, all 77 keys, milestones unchanged (`war_barracks_ready=258 first_raid=1601 hq_attacked=1905 end_tick=2794`), log `ai068-a6801.log`.
- A68-02 result: with the `HomeDefense(s)` call disabled and only `VerifyOrcLoneFootmanRush` run (temporary entry point, not committed), exit 1, `Fixture failed: the lone Footman dies`. Log `ai068-lone-mutation.log`. The unmutated fixture passes in the full run.

## Checkpoint 3, 2026-12-04, AI-065 reserve fallback

- Coder work is complete and the WebGL candidate is ready for replay. The two valid Line B Grunts-first runs on frozen port 4184 lost all seven Footmen, so the line could no longer meet the two-wins-in-three gate. The AI-065 fallback limits home defense to the lowest-ID eligible idle Grunt. Its ordinary Attack occupies the slot across successive Orc thinks, including while walking to its last seen cell. The existing sight check, leash and Attack end rules apply. The worktree is `.tmp/ai068-fallback-20261204`, detached from `3b02b8e`.
- Changes are in `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs` and this report. `orc_home_defense_single_reserve` puts two eligible reserves in reverse ID order, checks the response through three thinks and checks that the surviving reserve can respond after the first responder dies.
- Unity 6000.6.5f1 on Windows 10.0.19045 ran `FirstMatchFixtureVerifier.RunOpeningEconomy` with exit 0 and 106 fixture keys including the 105 earlier markers. The Orc milestones are barracks ready at 258, first raid at 1601, HQ attacked at 1905 and match end at 2794. The log is at `unity/Logs/ai068-reserve-fixtures.log` in the detached worktree.
- `FirstMatchWebBuild.BuildWeb` exited 0 with a reported WebGL build size of 6,405,503 bytes. The local `unity/Builds/Web/Build/Web.wasm.gz` and the raw HTTP response from port 4186 both have SHA-256 `E7EC321CBF99E89F5ADADD4A663FEF2744F4B5624105B505E57AA693F248B9D3`. The loader smoke passed in Pixel 7 emulation with headless Chromium. Evidence is in `unity/Logs/ai068-reserve-web-build.log`, `unity/Logs/ai068-reserve-wasm.headers` and `unity/Logs/ai068-reserve-web/mobile-startup.json`.
- The Playtester next runs three fresh Line B Grunts-first replays sequentially on frozen port 4186 to check the two-wins-in-three gate.
## Codex browser replay on 4186

The one-reserve build includes the 4185 HUD and full-viewport template. The driver uses the same Grunts-first orders as the frozen 4184 comparison and recalibrates the clicks to the full-viewport canvas. An opening attempt using uncalibrated coordinates is excluded. Evidence is under `unity/Logs/ai068-fallback-replay/`, with a separate copy of the runner in `.tmp/ai068-fallback-run.mjs`.

| Run | Result | Tick | Footmen lost | Human Town Hall |
| --- | --- | ---: | ---: | ---: |
| 1 | Victory | 1925 | 1 | 1500 |
| 2 | Victory | 2423 | 5 | 1500 |
| 3 | Victory | 1953 | 3 | 1500 |

The fallback passed the primary two-win gate with 3/3 victories. Run 2 exceeded the expected 1–4 losses by one. This is browser automation through rendered mouse controls. Exact next action: preserve the 4186 evidence and resume the remaining baseline Line A trials on 4184.

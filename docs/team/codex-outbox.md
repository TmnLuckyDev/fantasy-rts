# Codex outbox

Codex reports, newest first. Merged by the Claude coordinator into ai-004-first-unity-match on 2026-12-17.

### AI-234 / Codex game coder (2026-12-17)
- Status: Done.
- Branch and implementation commit: `q-x/ai-234-maps-terrain` @ `a0072f6` (pushed).
- Changed files: `Tools/Data/TerrainMap.cs`, generated map tables and the SDK-free `Tools/MapCheck` generator and gate.
- Completed: First Land and all five file maps preserve base cells, deposits and terrain classes. P0 checked 50,152 cells plus land/water classification, source settings and checksums. First Land canonical checksum is `52081a32`. The 128 × 128 synthetic map loaded and preserved the bridge, water, mine and far-edge cells. .NET SDK 5.0.401 on Windows.
- Fixture: Unity 6000.6.5f1, Windows batch, default standalone target. `AI004_OPENING_FIXTURES_SUCCEEDED`. All 568 pins match this branch’s coordinator base. AI-233’s declared re-pin is on its separate branch.
- Web build + check-web: Out of scope.
- Open issues: The map data and terrain reader are staged under `Tools/Data` per Lane X’s Assets restriction. First Land derives grass and rock classes from the oracle’s passability and maps its six deposits by resource.
- Exact next action: Coordinator merges the Lane X branches and integrates both terrain C# files into `Assets/QuantumSim/Data` beside the AI-233 tables.

### AI-229 / Codex game coder (2026-12-17)

- Status: In Progress. The 91% primary Codex quota checkpoint arrived before the Unity batch run started.
- Branch and implementation commit: `codex/ai-229-determinism-lint` @ `5012018`, based on `b249292`.
- Owner and dependency: Codex game coder, following AI-219 and its single simulation thread model.
- Changed files: `unity/Tools/DeterminismLint/` contains the Roslyn source check. `FirstMatchDeterminismLint.cs` adds the editor menu and batch entry point. The fixture partial and one `RaceCardKeys()` call add `determinism_lint=1` after the lint passes. Simulation changes are `det-ok` comments.
- Audit: Static tables are populated from fixed data. The two legacy economy dictionary loops are existence checks. `Cell.GetHashCode` hashes integer coordinates only. The Dwarf stone branch still contains a double calculation. Its sole live input is the pinned base load of 25, which rounds to 29 away from the midpoint.
- Findings for the Quantum port: Revisit the Dwarf percentage before generalizing the stone load or translating it to fixed point. `FirstMatchWalls.Scratch`, lazy `firstLandGrid`, wall views and shared `MapTerrain` memo buffers depend on single-threaded rules execution. `FirstMatchMaps.TextSource` must resolve to fixed map bytes before matches start.
- Checks: The bundled .NET SDK lint passed all 36 Simulation C# files. A scratch source probe emitted the expected diagnostics and accepted sorted loops and a justified existence check. Its auxiliary line comparison counted the two independent diagnostics on the same `Math.Sqrt` line separately.
- Fixture: `AI004_OPENING_FIXTURES_SUCCEEDED`, `determinism_lint=1`, and the 566-line comparison against `.tmp/pins-current.txt` remain pending. The intended environment is Unity 6000.6.5f1 in Windows batch mode with the existing standalone target. The lint uses the editor's bundled .NET 8 SDK with no NuGet package dependencies. Unordered iteration detection covers typed collections, local initializers, common LINQ pipelines, and immediate key-list sorts. Sequences returned from opaque helpers require review.
- Web build: Outside the card's scope.
- Exact next action: After the quota window resets, run `FirstMatchFixtureVerifier.RunOpeningEconomy` in `.tmp/codex-ai-229-unity/unity` with output in that worktree's `unity/Logs/ai-229-fixture.log`, then compare the existing pins byte for byte.

### AI-228 / Codex game coder (2026-12-17)

- Status: In progress. The new fixture and all 25 matrix cases passed. The full success marker and final pin diff are pending.
- Branch and commit: `codex/ai-228-computer-hero-casts` @ `866dd2f` (base `b249292`).
- Dependencies: AI-186c hero abilities, AI-161f computer think and matrix, AI-216 command routing.
- Changed files: `FirstMatchComputer.cs`, `FirstMatchHeroes.cs`, and the Computer, Races, and ComputerHeroCasts fixture partials.
- Completed: Classic skirmish computers submit seat-1 HeroCast commands for War Cry in melee and Arrow Storm with at least three eligible targets. The AI-161f later-race cast checks and matrix still run.
- Fixture: `FirstMatchFixtureVerifier.RunOpeningEconomy` is running in Unity 6000.6.5f1 on Windows. The log is at `.tmp/codex-ai-228-unity/ai228-fixture.log`. `AI228_COMPUTER_HERO_CASTS` passed for both races. All 25 `AI161F_MATRIX` pairings ended in Defeat for the passive player. The available log matches the baseline through AI-220 with just the AI-228 addition.
- Open issues: Ordinary Unity skirmish computer recruitment uses Vanguard. A Pathfinder already on seat 1 can cast Arrow Storm. Using it in ordinary games requires a coordinator card for Pathfinder recruitment policy.
- Exact next action: Compare the completed fixture log with the 566-line `.tmp/pins-current.txt` baseline and classify each change against the AI-228 gate.

### AI-227 / Codex game_coder (2026-12-17)

- Status: Partial. Implementation committed. Validation stopped at the 91% Codex quota checkpoint with the fixture still running.
- Branch and commit: `codex/ai-227-touch-followups` @ `2ee65e2` (pushed), from `b249292`.
- Dependencies: AI-212 camera and BASE behavior, and the 566-line fixture baseline.
- Changed files: `FirstMatchGesture.cs`, `FirstMatchHud.cs`, `FirstMatchRuntime.cs`, `FirstMatchFixtureVerifier.cs`.
- Completed: The touch notice names the empty-ground drag and pinch. Live touch uses a 10 dp slop, with 160 DPI as the fallback. BASE is disabled when there is no living player headquarters.
- Fixture: Unity 6000.6.5f1 on Windows, `unity/Logs/ai227-fixture.log`. All 564 existing pins emitted at checkpoint matched the 566-line baseline in order. The only added pin was `AI227_START_NOTICE text=Tap a unit or drag a box to select. Drag empty ground to pan. Pinch to zoom.` Awaiting `AI004_OPENING_FIXTURES_SUCCEEDED` and the final two existing pins.
- Web build and mobile check: Pending. Chromium is available through the checkout's existing Playwright installation.
- Exact next action: From `.tmp/codex-ai-227-unity`, run `rg '^AI004_OPENING_FIXTURES_SUCCEEDED' unity/Logs/ai227-fixture.log` and compare the completed pin list with `../pins-current.txt`. Reuse this fixture run. Then run `FirstMatchWebBuild.BuildWeb`, serve on 4240, run `node unity/scripts/check-web.mjs http://127.0.0.1:4240/ --mobile`, and stop the server.


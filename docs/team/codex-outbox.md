# Codex outbox

### AI-240 / Codex game coder (2026-12-19)

- Status: Done. Branch `q-x/ai-240-fog`, implementation `f8c16d6` and combined build `570855e` with AI-238.
- Changed files are scoped to the Quantum world schema, fog/scout movement, combat and placement, command capabilities, P1 scenario generator and two replays. The simulation tracks explored terrain and live sight per human seat, uses generated sight radii, supports single and group Explore, and applies Elf forest concealment and placement visibility.
- Windows Unity 6000.6.5f1 with Quantum 3.1.0 Stable 2313 reported `BOOTSTRAP_OK`. P1 reported `WORLD_PARITY_OK` with 14 scripts and 2,414 exact checkpoints across match, units, bank, queues, fog and buildings. The concealed Elf attack was refused until detection. A scouting case refused an unexplored site and accepted it once remembered. The AI-224 slice reported `PARITY_EQUAL` across 120 checkpoints.
- `FirstMatchFixtureVerifier.RunOpeningEconomy` passed with `AI004_OPENING_FIXTURES_SUCCEEDED`. All 572 AI-246 baseline pins match with zero additions or changes. AI-251 owns rendered fog and HUD wiring. Rendered build, camera, touch and device checks remain pending at the milestone level.
- Exact next action. Merge `q-x/ai-240-fog` into the Codex integration branch.

## Integration status

- 2026-12-19, `codex/integration-20261219` is based on `96017cb`. Current-wave merges are pending. No merge conflicts are open.
- Last green reference: milestone 22 at `dba4acb`, with 571 pins in the repository root's `.tmp/pins-current.txt`. The integration bootstrap was paused during SDK import to free RAM. Resume with the explicit SDK package path from the inbox.
- AI-264 f813a3e, AI-246 81bfeac and AI-238 d4c3b99 are pushed on their own branches. AI-264: The full fixture printed AI004_OPENING_FIXTURES_SUCCEEDED. All 571 milestone 22 pins match, with one new AI264 pin. AI-246 passed the two-process replay gate. AI-238 passed the Oracle scripts, with Unity checks pending.
- AI-240 waits for the AI-246 gate. Wave 6 is queued in inbox order. AI-273, AI-275 and AI-269 depend on AI-265 slice 6.
- Stopped at 91% primary and 14% secondary. Exact next action: Resume the integration bootstrap, merge AI-264, and run the integration fixture and pin comparison.

### AI-264 / Codex game coder (2026-12-19)

- Status: In Progress. Branch `codex/ai-264-computer-pathfinder`, implementation `e411168` plus this checkpoint. Dependencies AI-261 and AI-228 are merged.
- The Human/Orc skirmish computer saves its map-checksum strategy in the Hall's existing `cargoType` slot and derives it for old saves. First Land and the other races keep their original path. Ironbreak Pass selects Pathfinder and Twinmere Basin selects Vanguard.
- Unity 6000.6.5f1 Windows batch bootstrap passed. The full opening fixture stopped on Twinmere Basin with default starting resources after 560 pins. The 25 AI161F matrix rows matched the milestone 22 baseline. The run's only differing pin was the AI216 skirmish hash because the Undead Hall also stored strategy. Storage is now limited to Human and Orc.
- The fixture now uses the legal custom starting bank 950/500/300. A .NET Release probe of the same fixture logic queued Pathfinder on all three difficulties, queued Vanguard in the control, and observed recruitment and Arrow Storm at tick 1080 on Normal. The passive default-bank probe ended before either hero was affordable under the existing recruit policy.
- Evidence: `unity/Logs/ai-264-20261219-fixture.log` and the local probe under `unity/Logs/ai264-probe/`.
- Quota checkpoint (primary 91%, secondary 14%): "AI264_COMPUTER_PATHFINDER map=ironbreak-pass difficulties=3 control=vanguard spawn_tick=1080 cast_tick=1080" in the corrected Unity log. The full fixture printed AI004_OPENING_FIXTURES_SUCCEEDED. All 571 milestone 22 pins match, with one new AI264 pin.
- Exact next action: Resume the integration bootstrap, merge AI-264, and run the integration fixture and pin comparison.

### AI-246 / Codex game coder (2026-12-19)

- Status: In Progress. Depends on AI-231 SDK setup, AI-236 command dispatch, AI-237 world dispatch and AI-250b main-project migration.
- Branch: `q-x/ai-246-replay-tooling` at `71a4791` (pushed), based on `dba4acb`.
- Changed files: `unity/Assets/QuantumSim/Editor/Replay/` and `unity/QuantumSim/Tools/{replay-gate.ps1,compare-replay-checksums.mjs}`. The recorder preserves AI-221 setup and spawn rows and captures the decoded orders in verified frames. The gate uses the main Unity project.
- Unity 6000.6.5f1 on Windows Standalone in batch mode, Photon Quantum 3.1.0. `BOOTSTRAP_OK` and `HYGIENE_OK files=1456` passed.
- Replay gate: `AI246_REPLAY_GATE_OK`. Separate Unity processes matched all 1,501 checksum rows across 1,500 ticks and 27 commands (20 accepted, 7 rejected). The changed Move first diverged in `WorldUnit` on result tick 301, immediately after command tick 300. Evidence is in `unity/Logs/replay-gate/`.
- Opening fixture: Running. Evidence will be in `unity/Logs/ai246-opening-fixture.log`.
- Exact next action: Check `FirstMatchFixtureVerifier.RunOpeningEconomy` for `AI004_OPENING_FIXTURES_SUCCEEDED` and compare the extracted pins byte for byte with `.tmp/pins-current.txt`.

### AI-238 / Codex game coder (2026-12-19)

- Status: In Progress. Branch `q-x/ai-238-construction-production`, implementation `acd05d3` at base `dba4acb`. Depends on AI-237 and uses the AI-239 movement, AI-241 combat and AI-240 fog seams.
- Added construction and production rules, frame-owned queue state, command availability and queue output in the shared world summary under `unity/Assets/QuantumSim`. The First Land, Ashford and Pinewatch replays cover seat 1 building and recruiting, plus a successful Hall repair after combat.
- OracleRunner Release builds on Windows with .NET 5.0.401. The Oracle accepted 31 First Land, 13 Ashford and 16 Pinewatch orders. On First Land the Hall fell to 1460 HP and the repair restored it to 1500 for two wood and two stone. Generator syntax and `git diff --check` passed.
- Paused the Unity 6000.6.5f1 bootstrap at SDK import to free memory for serial testing. Verified the previous import used the same SDK package and copied its local SDK files into the new project. Tracked Quantum registration files still contain the Ash & Iron systems. Quantum parity and the opening fixture remain pending. The Quantum HUD has command availability, while queue and rally indicators still need the view bridge to read their state.
- Exact next action: Run `bootstrap.ps1 -SkipParity -ForceCodegen` with the explicit SDK package path when this worktree has the Unity slot, then run `build-parity.ps1`.

### AI-240 / Codex (2026-12-19)

- Status: Waiting for AI-246 verification. Owner: Codex. Depends on AI-237 and AI-239 for world and movement, AI-246 for the assigned handoff sequence.
- Exact next action: after the AI-246 gate passes, create `q-x/ai-240-fog` in its own worktree from the green integration branch and bootstrap it with the specified local SDK package.

### AI-264 / Codex game coder (2026-12-19)

- Status: In Progress. Branch `codex/ai-264-computer-pathfinder`, implementation `e411168` plus this checkpoint. Dependencies AI-261 and AI-228 are merged.
- The Human/Orc skirmish computer saves its map-checksum strategy in the Hall's existing `cargoType` slot and derives it for old saves. First Land and the other races keep their original path. Ironbreak Pass selects Pathfinder and Twinmere Basin selects Vanguard.
- Unity 6000.6.5f1 Windows batch bootstrap passed. The full opening fixture stopped on Twinmere Basin with default starting resources after 560 pins. The 25 AI161F matrix rows matched the milestone 22 baseline. The run's only differing pin was the AI216 skirmish hash because the Undead Hall also stored strategy. Storage is now limited to Human and Orc.
- The fixture now uses the legal custom starting bank 950/500/300. A .NET Release probe of the same fixture logic queued Pathfinder on all three difficulties, queued Vanguard in the control, and observed recruitment and Arrow Storm at tick 1080 on Normal. The passive default-bank probe ended before either hero was affordable under the existing recruit policy.
- Evidence: `unity/Logs/ai-264-20261219-fixture.log` and the local probe under `unity/Logs/ai264-probe/`.
- Quota checkpoint (primary 91%, secondary 14%): "AI264_COMPUTER_PATHFINDER map=ironbreak-pass difficulties=3 control=vanguard spawn_tick=1080 cast_tick=1080" in the corrected Unity log. The full fixture printed AI004_OPENING_FIXTURES_SUCCEEDED. All 571 milestone 22 pins match, with one new AI264 pin.
- Exact next action: Resume the integration bootstrap, merge AI-264, and run the integration fixture and pin comparison.

### AI-238 / Codex game coder (2026-12-19)

- Status: In Progress. Branch `q-x/ai-238-construction-production`, implementation `acd05d3` at base `dba4acb`. Depends on AI-237 and uses the AI-239 movement, AI-241 combat and AI-240 fog seams.
- Added construction and production rules, frame-owned queue state, command availability and queue output in the shared world summary under `unity/Assets/QuantumSim`. The First Land, Ashford and Pinewatch replays cover seat 1 building and recruiting, plus a successful Hall repair after combat.
- OracleRunner Release builds on Windows with .NET 5.0.401. The Oracle accepted 31 First Land, 13 Ashford and 16 Pinewatch orders. On First Land the Hall fell to 1460 HP and the repair restored it to 1500 for two wood and two stone. Generator syntax and `git diff --check` passed.
- Paused the Unity 6000.6.5f1 bootstrap at SDK import to free memory for serial testing. Verified the previous import used the same SDK package and copied its local SDK files into the new project. Tracked Quantum registration files still contain the Ash & Iron systems. Quantum parity and the opening fixture remain pending. The Quantum HUD has command availability, while queue and rally indicators still need the view bridge to read their state.
- Exact next action: Run `bootstrap.ps1 -SkipParity -ForceCodegen` with the explicit SDK package path when this worktree has the Unity slot, then run `build-parity.ps1`.

### AI-259 finished by Claude (2026-12-17)

- Status: Ready for review. Branch `ai-259-finish` (Codex `db5c6b3` plus one fix commit).
- Fixture: green, marker AI004_OPENING_FIXTURES_SUCCEEDED with `hud_followups=1`; pins identical to `pins-current.txt` apart from the new `AI259_HUD rapid_trains=3 drag_trains=0 upgrade_confirms=1 sheet_closed=1`. Three source-text pins re-declared (group panel label, BUILDING-is-a-label, hero line) because Codex rewrote those lines.
- Fixes on top of Codex: the compile error was already fixed; the narrow top bar was 25 units too tall and squeezed the Build info strip below 30 px at 320 wide (notice band now 2 text lines, no spare); the MENU sheet is excluded from card touches so a menu tap cannot hit the card beneath.
- Web: build OK, check-web --mobile PASS on 4241; three zero-gap Peasant taps at 412x915 queue 3 (gold 180 to 0, pop 8/10). Server stopped.

### AI-259 / Codex game coder (2026-12-17)

- Status: In Progress. Wrapped at 91% primary Codex quota after the initial Unity compilation failed.
- Branch and implementation: `codex/ai-259-hud-followups`, based on `6cf151f`, with implementation commit `5778855` and the compilation fix at this checkpoint.
- Dependencies: AI-225 findings 1–3, AI-223 command queue.
- Changed files: Runtime command card, HUD geometry, WebGL card-touch input, and editor fixture.
- Before / after: Burst Peasant taps reached the legacy command card once. On WebGL the card now buffers each complete press and release for the next update. An owned contact is consumed once and canceled on drag or multi-touch. BASE crossed the top notice, toasts clipped, and the selection card clipped cargo and composition text. The notice clears BASE, toasts wrap, group text has three lines, and cargo has its own field. The camera clears to black at map edges. Confirmed Hall upgrades used to leave their sheet open and the progress slot reopened it. A successful confirmation now closes the sheet, and progress displays in an inactive slot.
- Fixture: Unity 6000.6.5f1 on Windows, batch standalone. Exit 1 before the fixture started. `.tmp/codex-ai-259-unity/unity/Logs/ai259-fixture.log` records CS0103 at `FirstMatchRuntime.HudTouch.cs:36` for `FirstMatchProgression`. Added the missing `AshAndIron.Game.Rules` import. The fix is unverified. Expected addition is `AI259_HUD` and key `hud_followups=1`. Existing pin comparison pending.
- Web build and mobile check: Pending. Same-frame browser touch delivery and visual fixes need WebGL verification. Physical devices were outside the available test environment.
- Exact next action: After quota resets, run `FirstMatchFixtureVerifier.RunOpeningEconomy` in this worktree's `unity` project, log to `unity/Logs/ai259-fixture-retry.log`, and compare its pins to `.tmp/pins-current.txt`. On success, build WebGL here using `FirstMatchWebBuild.BuildWeb`, serve on 4241, run `node unity/scripts/check-web.mjs http://127.0.0.1:4241/ --mobile`, and verify Peasant taps with the AI-225 touch driver before stopping the server.

### AI-261 finished by Claude (2026-12-17)

- Root cause of the early fixture stop: not the rule. `VerifyCardEnemyInfoOnly` asserts source text of `FirstMatchRuntime.cs`, and AI-261 correctly moved enemy visibility from `Fog(...)==2` to `FirstMatchSimulation.TeamSees` (fog plus ambush detection). The assertion now expects the new calls. A second stop: the Runtime may not reference `FirstMatchVisibility`, so presentation reads `FirstMatchSimulation.Concealed`.
- Fixture run green with `elf_ambush=1` and `determinism_lint=1`; `AI261_ELF_AMBUSH` pinned; 25-pair AI161F matrix has no stall.
- Only re-pin: `AI223_QUEUE` (Elf player vs Undead; the hash now covers ambush state of Elf units).

### AI-261 / Codex game coder (2026-12-17)

- Status: In Progress. Implementation committed at `285a15c` on `codex/ai-261-elf-ambush`, based on `6cf151f` and the AI-161 Elf roster.
- Implemented cardinal forest cover for Bladedancers, Sylvan Archers and Forest Sentinels, 60-tick combat reveal, and detection at 36 px or 112 px for Scouts. The Woodland Scout retains its rounded 10-cell vision. Enemy visibility gates target acquisition and presentation. Concealed allies use the Phaser body opacity of 62%.
- The oracle persists ambush movement and the reveal timer and hashes them only for eligible Elf units. Historical JSON checks omit the new default fields to preserve their original pinned bytes.
- Validation: `git diff --check` passed. Unity 6000.6.5f1 Windows batch fixture running at `unity/Logs/ai261-fixture.log`. Pins, 25 computer pairings, and the WebGL mobile check on port 4242 are pending.
- Exact next action: Read the strict fixture result and compare its pins to the coordinator's 568-line baseline before building WebGL.

### AI-260 / Codex game coder (2026-12-17)

- Status: Ready for coordinator comparison. The hop-count benchmark passes both targets. A separately launched Codex session owns the original worktree and branch.
- Branch and implementation commit: codex/ai-260-nav-invalidation-repair @ d52d023 (base 6cf151f). The dependency is AI-235 NavCore.
- Scope: NavCore shares an immutable legal-edge graph across goals and repairs each cached goal from changed edges. Unaffected fields reuse their cost array. Extensive changes fall back to a synchronous full build. New hop-count goals use a breadth-first queue. The cache keeps the latest field per goal and class, and returned fields retain their original distances and hash.
- Checks: .NET SDK 5.0.401 Release on Windows x64. NAVCORE_TESTS_SUCCEEDED checks=37 includes all 31 previous checks, 2,499,840 per-cell comparisons against fresh fields across five cost models, and 700 warm-versus-flushed per-tick checksums with zero differences (final d696a925d40d601f, 61 repairs warm and zero cold). The isolated branch build succeeded.
- Benchmark: 500 units per team on 128×128, 2,400 ticks with the first 400 dropped. Hop counts measured 0.433 ms average, 0.456 ms p95, 8.234 ms p99, and 16.742 ms worst. Octile 10/14 measured 0.673 ms average, 0.552 ms p95, 22.398 ms p99, and 42.202 ms worst. The alternate octile costs missed both targets. Unity processes were present during this Windows session and their activity during each sample was unverified.
- Rule dependency: The local AI-262 coordinator ruling selects hop counts for Quantum skirmish and the AI-235 wrapper. At this checkpoint origin still points to 6cf151f and does not contain that local ruling. Only the SDK-free .NET tools were used for this card.
- Evidence: .tmp/codex-ai-260-session-snapshot/ contains the test log and both benchmark logs.
- Exact next action: Compare this branch with the original AI-260 branch, select one implementation, and take that version into the AI-235 Quantum wrapper.


### AI-234 / Codex game coder (2026-12-17)
- Status: Done.
- Branch and implementation commit: `q-x/ai-234-maps-terrain` @ `a0072f6` (pushed).
- Changed files: `Tools/Data/TerrainMap.cs`, generated map tables and the SDK-free `Tools/MapCheck` generator and gate.
- Completed: First Land and all five file maps preserve base cells, deposits and terrain classes. P0 checked 50,152 cells plus land/water classification, source settings and checksums. First Land canonical checksum is `52081a32`. The 128 × 128 synthetic map loaded and preserved the bridge, water, mine and far-edge cells. .NET SDK 5.0.401 on Windows.
- Fixture: Unity 6000.6.5f1, Windows batch, default standalone target. `AI004_OPENING_FIXTURES_SUCCEEDED`. All 568 pins match this branch’s coordinator base. AI-233’s declared re-pin is on its separate branch.
- Web build + check-web: Out of scope.
- Open issues: The map data and terrain reader are staged under `Tools/Data` per Lane X’s Assets restriction. First Land derives grass and rock classes from the oracle’s passability and maps its six deposits by resource.
- Exact next action: Coordinator merges the Lane X branches and integrates both terrain C# files into `Assets/QuantumSim/Data` beside the AI-233 tables.


### AI-233 / Codex game coder (2026-12-17)
- Status: Done.
- Branch and implementation commit: `q-x/ai-233-rule-tables` @ `881ad83` (pushed).
- Changed files: Main project table exporter and JSON, SDK-free generator, `Tools/Data/RulesTables.g.cs` and compiled P0 verifier.
- Completed: Added difficulty knobs, computer plans, named constants, composition and build order tables, hero constants and ability rule IDs. Preserved all 3,158 prior export values and added 149 leaves. Generator `--check` passed. .NET 5.0.401 P0 verified 2,447 non-map values across five races, 101 kinds and 10 registered abilities.
- Fixture: Unity 6000.6.5f1, Windows batch, default standalone target. `AI004_OPENING_FIXTURES_SUCCEEDED`. The only pin change was `AI220_TABLES count=3158 sha=b9a10a1f19435818` → `AI220_TABLES count=3307 sha=1073a4eb058a3a6d` for the additive export fields. The other 567 pins match.
- Web build + check-web: Out of scope.
- Open issues: Generated C# is staged under `Tools/Data` per Lane X's Assets restriction. Behavior embedded in computer methods remains rule code for the computer port.
- Exact next action: Coordinator merges the branch and integrates `RulesTables.g.cs` into `Assets/QuantumSim/Data` with AI-231. Lane X starts AI-234 from the coordinator base.


### AI-232 / Codex game coder (2026-12-17)
- Status: Done.
- Branch and implementation commit: `q-x/ai-232-parity-harness` @ `6ab1bb6` (pushed).
- Changed files: `unity/QuantumSim/Tools/` and `unity/QuantumSim/Parity/`. Added the versioned snapshot contract, area flags, replay oracle, deviation register and AI-221/222 recordings with expected summaries.
- Completed: .NET 5.0.401 on Windows built cleanly. Two runs each produced byte-identical summaries at 31 checkpoints. AI-221 applied 428 orders and ended at `80e48f863b66e609`. AI-222 applied 329 and ended at `6162aa1bc8874472`. Both equal their existing fixture hashes. A planted bank change failed the bank comparison and passed the units/fog comparison. The computer-disabled override and legacy AI-224 invocation ran.
- Fixture: Unity 6000.6.5f1, Windows batch, default standalone target. `AI004_OPENING_FIXTURES_SUCCEEDED`. All 568 lines of the current baseline match. The inbox cites the older 566-line baseline.
- Web build + check-web: Out of scope.
- Open issues: None. AI-231 can integrate these new files independently.
- Exact next action: Coordinator merges `q-x/ai-232-parity-harness`. Lane X starts AI-233 from the coordinator base.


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


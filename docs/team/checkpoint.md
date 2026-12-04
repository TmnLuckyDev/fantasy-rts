# Team checkpoint

This index records the latest resumable handoff for each role. The coordinator keeps it in sync with the [backlog](backlog.md). Each owner preserves detailed checkpoints in the linked assignment report.

## Current snapshot

- **Updated** 2026-12-04.
- **User decisions** Start the Unity project in this repo and use an eight-year-old Android phone as the baseline. The team selected the 2018 Google Pixel 3 with stock Android 12. Physical access remains pending.
- **Working direction** Offline portrait Human-versus-Orc on Android, with the current Phaser game as the gameplay reference. Retain Node authority for the recommended later online phase.
- **Latest result** AI-022 removed the visible holds between unit steps. The verified Web build from `d264ea7` is available on port 4178 for user playtest. The older `68635e5` build remains available on port 4177 for comparison.
- **Next action** Use the frozen 4178 build for the user's movement playtest. Keep KA-02 live combat and scouting acceptance and native device validation open.

## First-match development round

- **Base** `origin/main` verified at `d2362d48db88636f70ef0cadbca3e608cc2c10f1` on 2026-12-01. Work takes place on local branch `ai-004-first-unity-match`.
- **Scope** AI-004 implements one offline portrait match in `unity/`. AI-014 reviews the Quantum reference and sets targets. AI-015 covers fair monetization research. AI-016 prepares playtesting and AI-017 reviews the resulting diff.
- **Quota** The round started at 81% primary usage and wrapped at 87%, above the 85% threshold. All three dispatched roles saved checkpoints. The primary window reported a reset on 2026-12-01 at 14:46 Copenhagen time.
- **Resume check** The user raised the team cutoff to 90%. The signed-in local Codex client reported 99% used in its primary window, so AI-004 remains at its existing checkpoint. Check usage again before dispatch.
- **Resumed** A later live check showed 1% in the primary window and 21% in the secondary window. Restarted AI-004, AI-016 and the monetization portion of AI-017 in fresh threads using the new Luna profiles at low reasoning. The 90% cutoff remains in force.
- **Evidence boundaries** Unity 6000.6.5f1 is installed. The bundled ADB reported zero connected devices, and its SDK has no emulator executable. AI-016 playtest and AI-017 review were queued for the first validated change. AI-011 remains blocked on a physical Pixel 3 and playable APK. AI-013 has an art brief and awaits the playable build.

## Role handoffs

- **2026-12-04 · First Claude wave dispatched** Claude role profiles committed in `f41c85f` (push pending GitHub credentials). Dispatched three independent assignments: Playtester (Sonnet) replays KA-02 scouting, melee and HQ victory/reload on the frozen `d264ea7` build at 4178 under AI-004/AI-016; Coder (Sonnet) implements AI-023 / ST-01 touch arbitration in an isolated worktree serving on 4179; Architect (Opus) records the binding AI-024 / GR-04 budget and proposes card-to-ID mappings. Exact next action: collect the three handoffs and update this index and the backlog.
- **2026-12-04 · AI-024 Done; second wave** The Architect recorded the binding budget in [AI-024](ai-024-measurement-budget.md) and mapped AI-025 to AI-032. The coordinator recorded them in the backlog. Dispatched AI-026 / AR-01 (Art Director, Opus) and AI-032 / HE-01 (RTS Gameplay Expert, Opus) as document-only work. AI-025 waits until AI-023 hands back `FirstMatchRuntime.cs`. Exact next action: collect the KA-02 replay, AI-023, AI-026 and AI-032 handoffs, then dispatch AI-025.

- **2026-12-04 · AI-022 / ST-02 movement dispatched** Coder owns the runtime fix and Unity fixtures. Playtester owns independent frame evidence in the browser. At intake the Unity source was clean on `ai-004-first-unity-match` at `6d0c731`; quota was 1% primary and 23% secondary. Baseline `68635e5` WebGL succeeded and serves on 4177. The known source symptom is one logical tile step every eight or nine 50 ms ticks with rendered positions snapping at each new tile. Candidate serves separately on 4178 after build and verification.
- **AI-022 baseline reproduced** In Chromium touch emulation at 420 × 740, tap Footman #5 at `(297,408)` and ground at `(384,408)` with the default camera. The unit traveled from tile `(8,12)` to `(11,11)`. The retained 70-frame screencast shows a 433 ms stationary stretch during the march and jumps of about 9 screen pixels. First visible displacement occurred 528 ms after the tap completed. Replay the same route on 4178 and confirm the same destination. [Playtest](ai-016-first-match-playtest.md)
- **AI-022 candidate frozen** `d264ea7086711415e19e8f9368dd14446a1cc651` passed the Unity 6000.6.5f1 fixtures and the isolated WebGL build. The candidate serves on `http://127.0.0.1:4178/` with WASM SHA-256 `6D8528277C56A5855EDCBA7FA7EEDD75BBAE265A832A4833E474137BECE2EFC3`. The fixed-tick path drives visual motion during travel, taps follow rendered feet, and save data continues to use logical coordinates. Exact next action is the matched AI-016 candidate replay. [Implementation](ai-022-smooth-movement.md)
- **AI-022 / ST-02 movement complete** The same ordinary taps at the same zoom reached tile `(11,11)` on both builds. The fine ring trace reduced the longest measured interior hold within one screen pixel from 417 ms to 100 ms and the largest sampled displacement from 9.33 px to 1.86 px. Pause held the simulation and Resume advanced it. A tap on the visible moving Footman selected it and retained the destination. The candidate remains live for user playtest. Hardware frame pacing and the wider ST-02 camera scope remain open. [Playtest](ai-016-first-match-playtest.md) · [Implementation](ai-022-smooth-movement.md)

- **2026-12-03 · GR-01 / AI-019 complete** The baseline was inspected locally on `ai-004-first-unity-match` at `cdb1a645eb0d780b84eaa5ca42ce6fef8bf381bf`. The index was empty. Existing agent profiles, backlog/checkpoint edits and earlier reports were retained. No Unity source changes were present at intake. Normal startup uses `unity/Assets/Scenes/FirstMatch.unity`. The staged HUD Web build succeeded in Unity 6000.6.5f1 and serves on loopback port 4175, with WASM SHA-256 `DCC842DA09B55C82447D78A529A139301FF16AC0FF553CADC03288B290F87744`.
- **GR-01 evidence and choice** The recorded normal offline flow on `4db36f9` reached the first Footman and restored the match on reload. Later fog/target fixtures are green, while the played reveal/retreat and a full native run remain open. Vanguard and Pathfinder are established in Phaser and unverified in Unity. No Unity 32v32/64v64/100v100 evidence or physical Pixel 3 result exists. Chose **KA-01 / AI-004** for its missing player-facing queue cancellation. Game Coder owns the Unity implementation. Game Playtester is the only specialist and owns the same before/after browser scenario under AI-016. AGENTS and the seven repository role profiles govern dispatch.
- **GR-01 candidate smoke** Both desktop Chromium and Pixel 7 emulation passed on port 4175. The emulated portrait tap selected Footman #5 and showed the portrait, ring and 96/96 HP. A minimap tap moved the camera. Clipped order text and empty space beyond the edge remain UI follow-ups. Resources rendered in unexplored space at the far edge. Check that evidence under KA-02 before promoting the scouting gate. Screenshots are in `unity/Logs/ai013-hud-baseline/`.
- **GR-03 / AI-021 reference gate** Reused the existing playable and rules evidence for first economy, group redirection and retreat. The report distinguishes input observed in the Web build from Phaser tests and code inspection. It defines observable mobile targets and records the known group selection and combat divergences. The reference card is complete. Live touch and group gates remain in AI-021. [Gameplay gate](ai-021-gameplay-gate.md#pre-declared-comparison-scenarios)
- **KA-01 / AI-004 complete** `aa17430e1f60b66a61a15d5d83924c67bb2a69da` adds cancellation of the newest queued Footman. Unity 6000.6.5f1 opening fixtures passed. In a frozen Web replay through normal controls, one cancel refunded 75 gold, released one reservation and left the older recruit on schedule. The WebAssembly SHA-256 was `A3D80B3FF17CB7947569026A1F755A64906AB62323847AA1C44988B105B2416B`. Pixel 7 emulation passed startup and HUD sizing. The replay used desktop mouse. [Implementation](ai-004-unity-gameplay.md) · [Playtest](ai-016-first-match-playtest.md)
- **KA-02 / AI-004 dispatched** 77% primary and 21% secondary at dispatch. Game Coder owns the bounded AI-009 damage, cooldown, casualties and HQ result slice. Baseline `aa17430`: source subtracts 15 HP directly in melee and the human attack fires one tick late after cooldown. The expected Footman damage against Grunt armor is 12 HP, with hits on ticks 1, 13 and every 12 ticks until death at tick 85. Test victory, defeat, draw and attempts to order after resolution. Preserve 4176 for comparison. [Rules](ai-009-first-slice-rules.md)
- **KA-02 / AI-004 checkpoint** `68635e5` passed the Unity 6000.6.5f1 batch fixture for melee, armor, casualties, three HQ outcomes and terminal order rejection, with the opening and fog regressions green. The live duel/HQ replay and scout-out/scout-back rejection remain open. Final agent handoff at 87% primary. [Implementation and exact resume command](ai-004-unity-gameplay.md)
- **Touch evidence** A supplementary Chromium mobile touch run on 4176 reached cancellation using 100 ms touch presses. Its later tick timing assertion failed, so it remains inconclusive for the full touch scenario. Evidence is `unity/Logs/ka01-touch-hold.json`. The bundled ADB detected zero devices on 2026-12-03.
- **2026-12-03 wrap** The primary quota reached 90% and the secondary reached 22%. The Coder and Playtester had already completed their handoffs. The Unity WebGL build from the isolated `68635e5` staging project was still running `wasm-opt` at wrap. The success marker and live replay remain pending. KA-02 stays In Progress. Start the next wave by checking the build log and served artifact as described above.

- **Resumed 2026-12-02** The primary quota was at 1%. AI-013 resumed the HUD and terrain pass from `4db36f9`, and AI-021 resumed the scouting test on that frozen build. The browser smoke check now waits for an actual saved simulation tick. Desktop Chromium and Pixel 7 emulation both passed on the frozen artifact.
- **2026-12-02 wrap** At 93% primary usage, all active agents checkpointed. AI-013 committed brass HUD frames, labeled resource icons, unit portrait/health, a click-to-center minimap and deeper meadow values in `cdb1a64`. Unity tests passed. The isolated Web build was still running. Its log is `.tmp/ai013-hud-unity-20261202/Logs/ai013-hud-web-build.log`. After the success marker, run `node .tmp/ai013-hud-unity-20261202/scripts/serve-web.mjs 4175` and capture the unselected and selected Footman states at 412×839.
- **Frozen build evidence** AI-016 passed real Chromium mouse gathering, Barracks, recruitment, save/reload and Resume on `4db36f9`. AI-021 observed initially hidden Orcs and an accepted scout order. It still needs the HQ reveal, successful retreat and hidden-target rejection. AI-011 remains blocked on a physical Pixel 3. [Playtest](ai-016-first-match-playtest.md) · [Scout checkpoint](ai-021-gameplay-gate.md)

- **Current round baseline** Verified `origin/main` at `d2362d48db88636f70ef0cadbca3e608cc2c10f1`. The current development branch starts this round at `91c35d09090a7d6e2ba65f786e1e88e3a50367c8`. AI-019, AI-020 and AI-021 set the gates before implementation. The coordinator exported 23 original Phaser textures with `node unity/scripts/export-reference-art.mjs`.
- **Preimplementation gate** Architect, Art Director, RTS Gameplay Expert and Playtester agreed on the normal-zoom portrait opening, a timed clash using normal controls and HQ/save evidence. Coder is applying that scope under AI-004 and AI-013. AI-020 and AI-021 will both use the same frozen Web build.
- **Visual and scouting candidate** Source art export `0a7d332` and implementation `4db36f9`. Unity logged `AI018_WEBGL_BUILD_SUCCEEDED` and opening fixtures passed with `scouting=1 hidden_target=1`. The Web build is served at `http://127.0.0.1:4174/`. Matched captures are `unity/Logs/ai013/original-phaser-portrait.png` and `unity/Logs/ai020-candidate/mobile-opening.png`. The source commit removed unreachable graybox code after the build. [Visual report](ai-013-unity-visual-polish.md)
- **Next priority** Preserve the recognizable battlefield. Restore the original HUD hierarchy and darker terrain values, then replay scouting, contact and HQ/save on the same resulting build. Assemble a fresh Android APK when measuring Pixel 3. Device, crowding and willingness-to-pay results are pending.
- **Quota wrap** The primary window reached 93% against the 90% cutoff. All active roles saved their current evidence. The Gameplay Expert saw hidden Orcs and dark fog at the match opening, and still needs the actual reveal, retreat and hidden-target sequence on the same candidate. The independent source review found no new high-severity blocker in scope. [Gameplay checkpoint](ai-021-gameplay-gate.md) · [Review checkpoint](ai-017-independent-round-review.md)

- **Visual correction** The user found that the first Unity browser build did not resemble the original game. AI-013 is now P0. Captured the original in portrait at `unity/Logs/ai013/original-phaser-portrait.png`. It shows textured green voxel terrain, a stone HQ with blue roofs and banners, recognizable troops and a dark blue HUD with gold trim. Next step is to port those visual elements into the Unity opening and compare the two playable views. Unity art changes are pending.

- **Current wave** AI-018 built and served the offline Unity Web match on `http://127.0.0.1:4174/`. A browser playtest reached HQ victory, and same-origin progress and corrupt-save recovery passed. The build with terminal auto-save fix `e553d79` is live. A browser retest of the terminal outcome remains open. AI-010 fixed Windows test shutdown in `75725b8`. All 160 Node tests pass locally on Node 22 and 24. The remote browser host, CI result and physical Android evidence remain open. [Web playtest](ai-018-web-playtest.md) · [Restart report](ai-010-restart-recovery.md)

| Role | Latest checkpoint | Exact next action |
| --- | --- | --- |
| Game Architect | [AI-014 Unity architecture](ai-014-unity-round-architecture.md) | Review the first fixture commit for simulation and presentation separation. |
| Game Reviewer | [AI-017 independent review](ai-017-independent-round-review.md) | Review the committed runtime diff and incorporate the first device evidence. |
| Game Coder | [AI-004 Unity slice](ai-004-unity-gameplay.md) | Finish and verify the KA-02 melee and HQ rules slice, then prepare a Web candidate for the scouting replay. |
| Game Playtester | [AI-016 playtest protocol](ai-016-first-match-playtest.md) | Repeat the scouting and HQ scenario after the KA-02 Web build is frozen. Use the session sheet when the Pixel 3 is available. |
| Game Marketing | [AI-015 monetization hypotheses](ai-015-monetization-hypotheses.md) | Use verified footage to prepare the private willingness-to-pay test for approval once a playable match exists. |

## Handoff template

### AI-NNN / Agent Name

- **Status** In Progress, Blocked or Done.
- **Completed** What exists and where it is.
- **Decisions and files changed** What the next owner should know.
- **Validation and results** Commands, results and environment.
- **Remaining work or blockers** What the assignment still needs.
- **Exact next action** One step the next owner can perform.

### AI-002 / Game Architect

- Status: Done. Architecture recommendation recorded.
- Completed: Compared plausible migration architectures and documented Android-first native validation, iOS parity, the existing Phaser browser path, the Node/`ws` online boundary, protocol work, offline saves/reconnect, risks and the proposed offline phone slice.
- Decisions and files changed: [AI-002 architecture record](ai-002-unity-migration-architecture.md); [backlog](backlog.md) records acceptance evidence and keeps AI-004 blocked.
- Validation and results: Read `docs/architecture.md`, `docs/mobile-app.md`, package metadata and the relevant protocol, networking, solo-runtime and lifecycle source/tests. Editor diagnostics reported no errors in the new Markdown. No Unity/toolchain, build, automated gameplay or device check was run.
- Remaining work / blockers: The Android build and device checks are tracked in AI-012 and AI-011. Public platforms and the online integration phase remain future decisions.
- Exact next action: Use the narrow offline architecture for AI-004 once AI-009 and AI-012 hand off.

### AI-003 / Game Architect

- Status: Done. Product direction recorded.
- Completed: Recorded the core loop, Keep/Simplify/Defer/Revisit matrix, portrait/touch and visual direction, evidence-qualified match-length guidance, and observable slice acceptance criteria.
- Decisions and files changed: [AI-003 product direction](ai-003-mobile-product-direction.md); [backlog](backlog.md) records acceptance evidence and approval-dependent choices.
- Validation and results: Existing docs and touch/lifecycle code/tests were inspected; editor diagnostics reported no errors in the new Markdown. No player study, Unity build, physical-device, performance or playtest check was run. The proposed 10-15 minute duration is only a hypothesis to test with at least 12 observed sessions.
- Remaining work / blockers: Validate touch, readability, art direction and match duration on a playable build. The match-duration hypothesis remains provisional.
- Exact next action: Use AI-009's fixed first match and the AI-005 validation cases for the Android prototype.

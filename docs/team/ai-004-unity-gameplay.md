# AI-004: First Unity mobile vertical slice

**Owner:** Game Coder  
**Branch/baseline:** `ai-004-first-unity-match` at `d2362d48db88636f70ef0cadbca3e608cc2c10f1`  
**Status:** In Progress. The rules fixtures and an ARM64 Android development APK pass local checks. Physical-device touch and performance sign-off remain open.

## Implemented

- Pure opening economy rules and executable checks in `unity/Assets/AshAndIron/Simulation/FirstMatchEconomy.cs`. The verifier covers starting economy, one-time resource delivery, construction pause/resume/cancel, recruitment reservation/spawn/cancel, full-capacity rejection and Farm capacity.
- Recruitment fixes preserve the head unit's work when canceling the queue tail, and carry batched ticks through queued units. The verifier compares two recruits advanced as one 190-tick batch with the same queue advanced in 190 single-tick calls.
- A separate `FirstMatch` scene is the first enabled build scene. The original Smoke scene and `SmokeBuild.BuildAndroidDevelopment` entry point remain enabled and usable. `FirstMatchRuntime` starts the fixed Human–Orc match on scene launch, builds the earth/ridge/resource scene and faction silhouettes, and presents portrait HUD controls for gather, move, attack, build, recruit, pause, save and new match.
- Fixed 20 Hz runtime updates drive worker gathering and delivery, Barracks/Farm construction, Footman/Grunt production, touch selection and movement, melee, Orc economy/raids and HQ outcomes. Portrait touch pan and pinch are implemented.
- `MatchSaveStore` owns versioned structural checks, atomic current/previous generations, fallback to a valid previous generation and preservation of corrupt saves. Cold restore opens paused. Editor fixtures check restored cargo, orders, construction/recruit progress, reservations and AI route state; they also test corrupt-current fallback and rejection when both generations are invalid.

## Verification

- **Editor / host:** Unity 6000.6.5f1, Windows 10 x64, batch mode. `FirstMatchSceneSetup.Create` completed with `AI004_FIRST_MATCH_SCENE_CREATED`; no compiler errors or startup exceptions in the latest scene setup log.
- **Rules, queue and save fixtures:** `FirstMatchFixtureVerifier.RunOpeningEconomy` passed with `AI004_OPENING_FIXTURES_SUCCEEDED start=1 gather=1 construction=1 recruitment=1 queue_cancel=1 queue_batch=1 capacity=1 farm=1 save_resume=1 recovery=1`.
- **Android build:** `FirstMatchBuild.BuildAndroidDevelopment` succeeded for portrait ARM64, minimum API 31 and target API 36. APK: `unity/Builds/Android/AshAndIron-FirstMatch-Development.apk` (31,492,536 bytes on disk; Unity build summary 179,953,887 bytes). `aapt dump badging` confirmed package `com.ashandiron.unity.firstmatch.dev`, version `0.1.0`, ARM64 and portrait feature. SHA-256: `F093870C79E379FF1ADE6B5508461BDB1FC689F9F839E0E4AC8EA5C83E9A688D`.
- **Device:** bundled ADB reports zero attached devices; no emulator is installed. No claim is made for install, touch play, screenshot review, thermal/performance measurement or save/resume on hardware. The baseline Pixel 3 check remains with AI-011.
- **Scope:** Phaser, Render, root Node packages and deployment files are unchanged by this assignment.

## Parity limits and remaining work

This is a small playable slice, not full AI-009 parity. Movement uses a simplified cell stepper, combat omits armor and fog-of-war, placement is fixed to the two construction sites, and the Orc AI does not reproduce every reference decision and recovery milestone. The complete runtime tick and scene presentation still share `FirstMatchRuntime`; only the opening economy rules and save adapter are separated from presentation. No end-to-end match-to-HQ-win or physical save/reopen run has been observed. Treat the APK as a local build for acceptance, not a device-validated release.

### Checkpoint and exact next action

- **Files:** `unity/Assets/AshAndIron/`, `unity/Assets/Scenes/FirstMatch.unity`, `unity/Packages/manifest.json`, `unity/Packages/packages-lock.json`, `unity/ProjectSettings/EditorBuildSettings.asset`, `unity/ProjectSettings/ProjectSettings.asset`, and this report.
- **Decisions:** Keep the new first-match scene first in build settings and Smoke second. Keep gameplay offline and leave Phaser/Render untouched. Do not claim parity beyond the fixtures and build evidence above.
- **Commit:** Opening economy milestone is `aa5f25a`; the playable slice is committed separately after the final verification.
- **Quota at latest milestone:** 21% primary, 24% secondary; wrap threshold 90%.
- **Exact next action:** Install this APK on the baseline Pixel 3 when available, record the AI-005 touch and lifecycle cases, and address the remaining AI-009 parity gaps before marking AI-004 Done.

## 2026-12-01 scouting checkpoint

- **Status:** In Progress. The bounded AI-021 scouting correction is implemented in the same frozen Web candidate as AI-013; group control and armor remain scoped follow-ups.
- **Changes:** `FirstMatchVisibility` owns pure `0 unexplored / 1 explored / 2 visible` state for `first-land`. Living Human units and completed/present structures reveal cells, visible cells demote to explored when sight leaves, explored state persists in `MatchState`, hidden enemy views are removed, and direct attacks against hidden enemy identities are rejected before the selected unit mutates. The runtime recomputes missing visibility for older revision-1 saves.
- **Checks:** Unity 6000.6.5f1 batch fixture passed with `scouting=1 hidden_target=1` alongside all prior opening, queue, capacity, save/resume and corrupt-save recovery markers. The local Web build succeeded and desktop Chromium plus Pixel 7 emulation loaded WebAssembly without page or request errors.
- **Frozen artifact:** `unity/Builds/Web/`; `Web.wasm.gz` SHA-256 `755706DF67E0E4840317AD386B933073BEF7F7D55344189E6FCFB511F6DF5B1B`, `Web.data.gz` SHA-256 `AAC54AD3ABC8F7CAEA66C2A6D4ED4FF5AFC7C102136E5348B27520EF837BFC33`. Running capture: ignored local evidence `unity/Logs/ai004-art-candidate/mobile-running.png` at the Pixel 7 emulation viewport (412x839), 420x740 Unity reference canvas.
- **Remaining:** Same-build expert/playtester assessment, full played reveal/retreat/reload sequence, Android device checks, group control, armor and broader simulation separation.
- **Exact next action:** Run the AI-021 scouting scenario against this frozen candidate, including reveal, retreat, hidden-HQ attack rejection and reload, without rebuilding it.

## 2026-12-03 KA-01 recruitment cancellation checkpoint

- **Status:** Implemented at source commit `aa17430e1f60b66a61a15d5d83924c67bb2a69da`; final immutable-candidate replay is the remaining verification handoff. The prior `cdb1a64` normal match reproduced the gap after gathering, completing a Barracks and queueing two Footmen: the HUD had no cancel input.
- **Changes:** The normal portrait HUD now keeps an always-visible `CANCEL (n)` command beside `TRAIN FOOTMAN`. It cancels the newest unspawned Footman, refunds exactly 75 gold, releases one population reservation and preserves the head recruit's work when a tail remains. Canceling the final head clears abandoned work. Rejected empty or inconsistent cancellations do not refund. `FirstMatchRecruitment` contains the deterministic bookkeeping independently of HUD rendering and future entitlements.
- **Files:** `unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs`, `unity/Assets/AshAndIron/Simulation/FirstMatchRecruitment.cs` and `.meta`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, and this report. Phaser, Render and commerce boundaries were untouched.
- **Focused rules check:** Unity 6000.6.5f1 on Windows 10 x64, batch mode, isolated ignored staging project. `AI004_OPENING_FIXTURES_SUCCEEDED` passed all prior opening cases plus `runtime_queue_cancel=1`. The added cases verify queue `2 -> 1`, reserved `2 -> 1`, gold `0 -> 75`, unchanged 40-tick head work, final-head work reset, and no duplicate refund from an empty queue. Log: `.tmp/ka01-unity-20261203/Logs/ka01-fixtures-final.log`.
- **Normal-flow evidence:** Playwright Chromium 159.0.8154.6 at a 420 x 740 canvas used desktop mouse input and normal rendered HUD controls on port 4176. The accepted flow repeated gather, Barracks pause/resume and two recruit inputs; one cancellation changed gold `45 -> 120`, reserved `2 -> 1`, queue `2 -> 1`, preserved the head's elapsed work, produced no early unit, and then spawned the head on its original schedule. This was the same source behavior before the final label-only width correction from `CANCEL LAST (n)` to `CANCEL (n)`.
- **Final Web candidate:** Built successfully from the code committed as `aa17430` using `FirstMatchWebBuild.BuildWeb` in `.tmp/ka01-unity-20261203/Builds/Web/` (6,382,758 bytes). `Web.wasm.gz` SHA-256 `A3D80B3FF17CB7947569026A1F755A64906AB62323847AA1C44988B105B2416B`; `Web.data.gz` SHA-256 `A8E0A90F7BAD436A6E480C5653A0BC35BC861D94E45926F877265A9B8BD0AD54`. It is served separately at port 4176; frozen 4174 and staged baseline 4175 were not rebuilt.
- **Final presentation smoke:** Pixel 7 device emulation in Chromium, touch-capable profile, 412 x 839 viewport, default camera `(5,28,2.1)`, orthographic size `12.8`, tilt `68 degrees`. WebAssembly startup, first durable simulation tick and the unclipped `CANCEL (0)` label passed with no page/request errors. This check did not execute the cancellation by touch. Evidence: `.tmp/ka01-unity-20261203/Logs/browser-mobile-final/`.
- **Limitations:** No Android emulator or physical Pixel 3 was available. Native touch, lifecycle, frame-time, memory and thermal behavior remain unverified. The final label-width build changed the artifact hash after the accepted desktop cancellation flow, so retain the gameplay result only after one bounded replay confirms the immutable artifact.
- **Quota:** 66% primary and 19% secondary at the milestone, below the 90% wrap threshold.
- **Exact next action:** Rerun `.tmp/ai016-ka01-queue-cancel.mjs http://127.0.0.1:4176/` once against the frozen `aa17430` Web artifact and retain the output with its two artifact hashes above.

## 2026-12-03 KA-02 deterministic combat checkpoint

- **Status:** Verified and committed as `68635e5e387f0a60e2bf4c2c955bd62220430f0a`. The focused pre-change reproduction found raw 15-damage strikes with no armor and a 13-tick interval caused by returning after cooldown reached zero. A terminal match could also be unpaused through `RESUME`, allowing later HUD mutations.
- **Changes:** `FirstMatchCombat` now owns armor-aware damage, the 12-tick strike cadence, population-bearing unit classification, HQ result resolution and the terminal gameplay guard independently of presentation and entitlements. Runtime attacks apply `max(1, damage - armor)`, release population only for units that use it, resolve victory/defeat/draw once at tick end with reason `headquarters`, and keep Resume plus gather/build/recruit/cancel inputs closed after an outcome. `NEW` remains the explicit restart path.
- **Files:** `unity/Assets/AshAndIron/Simulation/FirstMatchCombat.cs` and `.meta`, `unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, and this report. Phaser, Render, frozen 4174/4176 artifacts and AI-016 evidence were not changed.
- **Validation:** Unity 6000.6.5f1, Windows 10 x64, batch mode, isolated ignored project `.tmp/ka02-unity-20261203`. `AI004_OPENING_FIXTURES_SUCCEEDED` passed all prior economy, queue, fog, hidden-target, save and recovery checks plus `melee=1 armor=1 casualty=1 victory=1 defeat=1 draw=1 terminal_reject=1`. The duel asserts Grunt HP 82 after tick-1 hit, HP 10 after hit seven, and removal/population release on tick 85. Independent 10-HP HQ cases assert 10 post-armor damage and all three outcomes. Log: `.tmp/ka02-unity-20261203/Logs/ka02-fixtures.log`.
- **Limitations:** No new Web or Android build was made at the 84% quota warning. Normal touch combat, simultaneous live HQ destruction, terminal reload, performance and physical Pixel 3 behavior remain unverified. The existing pure fog and hidden-target cases stayed green; the played reveal/retreat gesture remains a separate acceptance run.
- **Exact next action:** When quota permits, build `68635e5` in a separate port-4177 staging project and replay one normal-input Footman-versus-Grunt cadence plus HQ victory/terminal-Resume rejection without modifying frozen 4176.

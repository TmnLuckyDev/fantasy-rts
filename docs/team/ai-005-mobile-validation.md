# AI-005: Mobile validation plan and prototype baseline

**Owner:** Game Playtester  
**Status:** Proposed Unity matrix complete; prototype browser baseline captured; Unity, emulator and physical-phone execution pending  
**Dependencies:** AI-002, AI-003; incorporates the independent AI-006 gates  
**Evidence date/environment:** 2026-12-01, Windows, Node 24.18.1, Playwright 1.57.0 package resolution, Chromium 159.0.8154.6 / Playwright build 1255, WebKit 27.2 / build 2388

## Evidence boundary

This plan validates the proposed native Android-first, offline, portrait, human-vs-orc Unity slice. Browser automation below is actual evidence for the Phaser reference behavior only. It is not Unity, Android WebView, emulator, or physical-device evidence. Emulator results may establish installation and functional smoke coverage, but cannot pass physical touch, lifecycle, safe-area, performance, memory, battery, or thermal gates.

The minimum reference handset confirmed for planning is a **Google Pixel 3 (2018), Snapdragon 845, 4 GB RAM, stock Android 12 / API 31**. Device availability and execution are still pending. A newer Android emulator is smoke-only. At capture time no Unity `ProjectVersion.txt` was found, so Unity editor version and build target remain to be recorded from the created project/build artifact before execution.

## Reproducible test record

| Layer | Command or setup | Result | What it proves / does not prove |
| --- | --- | --- | --- |
| Build prerequisite | `npm run build` | **Pass**, Vite 7.3.8, 53 modules, server bundle produced | Produces the configured Playwright server; not native evidence. Initial focused runs failed before test execution because `dist/server/index.js` was absent. |
| Browser inventory | `npx playwright install --dry-run` then `npx playwright install chromium webkit` | **Pass** after installing the two required official engines | Dry-run paths alone did not mean binaries existed. Initial launches failed on missing `chromium_headless_shell-1255`; official install resolved it. |
| Pixel-profile offline reference | `npx playwright test tests/offline-mobile.spec.ts` | **Pass**, 1/1, 24.7 s total, scenario 16.8 s | Pixel 7 Chromium device profile: packaged-origin-only resources, socket forcibly closed, touch entry to solo, checkpoint, pause with tick stopped, resume with tick advancing, close/reopen saved match. It does not emulate Android OS lifecycle or a physical Pixel. |
| iPhone-profile offline reference | `$env:MOBILE_BROWSER='webkit'; npx playwright test tests/offline-mobile.spec.ts` | **Pass**, 1/1, 25.6 s total, scenario 19.0 s | iPhone 14 WebKit profile exercises the same offline/checkpoint flow. It is neither iOS simulator nor phone evidence. |
| TypeScript reference suite | Reviewer run: 159/160 passed; coordinator independently reproduced `on-disk restart restores both multiplayer seats and a paid training queue` timing out waiting for a room message | **Known fail; externally captured** | Offline slice scaffolding is not blocked, but the reference cannot be frozen green and online/restart parity cannot be accepted until classified. AI-005 did not duplicate the full suite. |
| Quota checkpoint | `node scripts/codex-team-usage.mjs` | Primary 31%, secondary 10%; below 85% threshold | Work may continue; this handoff is checkpointed regardless. |

## Automated browser/reference matrix

Run these at the pinned reference revision before comparing Unity behavior. Retain the list reporter output and failure trace. For the offline case, build first and install the repository-pinned Playwright browsers.

| ID | Action | Pass criterion | Current state |
| --- | --- | --- | --- |
| B-01 | Run `tests/offline-mobile.spec.ts` with default Chromium. | The exact packaged/offline/pause/reopen assertions pass. | **Passed**, evidence above. |
| B-02 | Set `MOBILE_BROWSER=webkit` and run the same file. | Same assertions pass under WebKit device profile. | **Passed**, evidence above. |
| B-03 | Run the approved focused rules manifest: resource delivery/spend, build/recruit completion, fog 0/1/2, legal/illegal orders, combat/HP, AI milestones and HQ outcome. | Pinned fixtures are green; any quarantine is unrelated, owned and expiring. | **Pending:** manifest/fixtures not yet approved. |
| B-04 | Rerun the isolated on-disk socket restart case after triage. | Pass repeatedly or be classified with owner and expiry; no silent exclusion. | **Pending:** coordinator reproduced timeout. |

For Unity automation, add seeded EditMode/PlayMode fixtures mirroring B-03. Record initial state, every accepted/rejected intent and named checkpoint. Discrete outputs must match exactly; numeric tolerance and intentional deviations require prior approval. Fresh and save/resume paths must converge on the same result.

## Android emulator matrix — smoke only

Use a clean recent phone AVD, not a Pixel 3 performance proxy. Before every run record: APK commit/hash, Unity editor version, Development/Release and IL2CPP/Mono setting, AVD name, Android API, ABI, allocated RAM/cores, host OS/CPU, renderer, graphics API (Vulkan/OpenGLES), resolution/DPI and navigation mode. Capture `adb shell getprop`, `adb shell wm size`, `adb shell wm density`, install/start logs, screenshots and Unity logs.

| ID | Exact actions | Pass criterion | State |
| --- | --- | --- | --- |
| E-01 Install/cold start | `adb install -r <apk>`; force-stop; enable airplane mode; cold launch. | Installs and reaches offline-ready portrait flow without backend wait, missing asset or crash. | **Pending Unity APK.** |
| E-02 Core loop smoke | Tap worker; tap each resource and observe delivery; place approved economy/production building; recruit basic unit; explore fog; tap-select; move; attack; destroy enemy HQ. | Every verb has visible success/error feedback; costs/population change correctly; fog changes; explicit win result appears; no mouse/keyboard/hover. | **Pending.** |
| E-03 Save/reopen | Progress past a named checkpoint; Pause; Home; resume; force-stop; cold launch; choose Resume. | Simulation tick does not advance while paused/backgrounded; the latest valid committed checkpoint returns, or an explicit recoverable error appears—never a silent blank match. | **Pending.** |
| E-04 Layout smoke | Run portrait at default font/display scale; show cutout in AVD if supported; exercise gesture and three-button navigation. Attempt rotation and resize/multi-window. | Essential controls/labels remain visible; unsupported layout is handled explicitly without corrupting/restarting the match. | **Pending; smoke only.** |
| E-05 Corrupt-save behavior | Preserve previous-good save; truncate/corrupt newest generation; relaunch. Repeat with unknown/newer schema and simulated write failure where test hooks allow. | Previous-good fallback or explicit recoverable error; bounded progress loss; no overwrite with a blank match. | **Pending persistence design/hooks.** |

An emulator pass does not change any physical-phone row to Passed.

## Minimum physical Pixel 3 matrix — required sign-off

Prerequisites: available Pixel 3 matching or worse than the reference specification; stock Android 12/API 31; battery health and free storage recorded; USB debugging/`adb`; release-like signed APK from pinned commit; Unity profiler/development telemetry build paired with the same content; airplane mode; charger state controlled; room temperature and initial battery/thermal status recorded; both gesture and three-button navigation available. Record device serial redacted, exact build fingerprint, GPU/driver, resolution/DPI, graphics API, APK hash, install type (clean/upgrade), and all numeric budgets approved before declaring performance Pass.

| ID | Exact actions | Pass criterion | State |
| --- | --- | --- | --- |
| P-01 Offline package | Clean-install; enable airplane mode before launch; cold-start; complete gather → build → recruit → explore → move/attack → destroy HQ. | Entire loop completes with no runtime network dependency or backend error blocking play. | **Pending device/build.** |
| P-02 Touch arbitration | Run: single tap select; tap empty/target; slow and fast one-finger pan in its defined mode; two-finger pan; pinch in/out; add/remove second finger mid-gesture; release outside battlefield; UI-button tap over world; edge/system gesture; rapid repeated commands; cancel target/build. Retain command log and screen recording. | Zero unintended gameplay commands in the scripted matrix; selection/order/cancel feedback is immediate and unambiguous. Drag slop/long-press rules must be frozen before execution. | **Pending gesture contract.** |
| P-03 Reach/readability/safe area | Complete P-01 one-handed with left and right hand; test both navigation modes at default text/display scale. Measure every frequent target and spacing from Unity UI metrics. | Frequent controls are at least approved 48 dp, not obscured by system/cutout areas; names, costs and actions do not clip; faction, fog, selection, target, threat, affordability and errors do not rely on color alone. | **Pending.** |
| P-04 Lifecycle | At a named tick perform Home 30 s/return, lock 30 s/unlock, audio-focus interruption, phone-call simulation where possible, notification/system dialog, five repeated background cycles, force-stop/reopen, OS process kill/reopen, and low-memory recreation. | No hidden simulation advance; valid save preserved within approved loss bound; audio/input restore once; no duplicate commands/timers; corrupt/incomplete newest save falls back or errors explicitly. | **Pending save/lifecycle contract.** |
| P-05 Cold dense battle | From cold boot run the fixed dense-battle fixture for 5 minutes while capturing frame timing, memory, GC, startup, checkpoint duration and touch-to-visible-feedback. | No crash/control loss/unreadable state and all approved p50/p95/p99, worst-hitch, memory peak/growth, startup/resume/save/input budgets pass. | **Pending fixture and numeric budgets.** |
| P-06 Sustained/thermal | At controlled starting charge/temperature, run the fixed representative match for at least 20 minutes; record battery %, thermal status, clocks/frame timing and memory at fixed intervals. | No thermal or memory-driven control/readability loss, crash, or approved budget breach; report drain and temperature, not subjective “smoothness.” | **Pending budgets.** |
| P-07 Upgrade/storage | Install prior supported build, create save, upgrade in place, resume. Repeat near storage exhaustion and after clear-data/uninstall. | Supported save migrates; storage failure is explicit/recoverable; documented clear-data/uninstall behavior matches observation. | **Pending prior build/policy.** |
| P-08 Outcome study | Run at least 12 consented sessions split across first-time/returning testers. Log start/outcome, completion/abandonment, pauses, errors, accidental commands and one perceived-length rating. | Evidence supports accepting/revising/rejecting the provisional 10–15 minute hypothesis; no duration claim is made from fewer sessions. | **Pending playable build/study.** |

## Later scope, not first-slice acceptance

Network-loss/reconnect is intentionally excluded from the offline Unity slice. When online work starts, add airplane-mode/drop/recover, background beyond grace, stale/invalid token, full-snapshot recovery, incompatible protocol version and browser-client compatibility cases. Node must remain authoritative. iOS requires a separate physical-device pass of save, lifecycle, touch, safe-area, offline packaging and performance; WebKit browser evidence cannot satisfy it.

## Handoff checkpoint

- **Assignment/status:** AI-005 is Done. The matrix and reference baseline are complete. AI-011 will track physical acceptance after AI-004 delivers the playable build.
- **Files changed:** this report only.
- **Decisions:** Pixel 3/API 31 is the minimum physical reference; newer emulator is smoke-only; browser evidence is reference-only; online loss is deferred; no Unity readiness/performance claim without retained physical evidence and approved budgets.
- **Checks/results:** focused Chromium and WebKit offline reference cases passed after `npm run build` and official browser installation. Initial missing-build and missing-browser precondition failures are recorded. Reviewer 159/160 suite result and coordinator restart-timeout reproduction are attributed, not rerun here.
- **Remaining blockers:** approved slice/rules and gesture contracts; Unity editor/build metadata and APK; Pixel 3 availability; fixed dense fixture; numeric performance/save-loss budgets; persistence failure hooks; physical execution. No physical device, Android emulator, Unity build, frame-time, memory, thermal or player-study result has been produced.
- **Exact next action:** once the Unity APK exists, record its pinned commit/editor/build settings and run E-01 through E-03 on a logged recent Android AVD; then schedule the available Pixel 3 and execute P-01 through P-04 before making touch, offline, save or lifecycle claims.

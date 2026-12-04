# AI-016: First-match playtest

**Owner:** Game Playtester  
**Status:** In Progress — frozen `4db36f9` desktop mouse economy and same-origin reload passed; combat/fog, emulator and physical-device execution remain pending.  
**Dependencies:** AI-005 validation matrix, AI-014 targets, AI-004 playable execution; AI-011 owns physical Pixel 3 acceptance.

## Evidence boundary

This report defines the repeatable session sheet and event log for the first offline portrait match. Evidence must be labeled separately as **Phaser browser reference**, **Unity Web desktop**, **Unity Web emulated mobile viewport**, **Editor/batch**, **Android emulator (smoke only)**, or **physical Pixel 3 (acceptance)**. Browser evidence can establish the playable loop and comparable framing, but cannot satisfy native Android lifecycle, physical touch, safe-area, frame-pacing, memory or thermal acceptance.

Current environment: Windows; Unity 6000.6.5f1; branch `ai-004-first-unity-match`. AI-018 records local Unity Web build `cf9ee3f` in desktop Chromium and a Pixel 7 emulated viewport: normal mouse controls completed gathering, building, recruitment, combat and an HQ victory, same-origin reload restored a progressed checkpoint, and emulated touch taps plus one-finger drag reached the canvas. The terminal-outcome fix at `e553d79` passed fixtures but has not received the required victory/reload browser retest. ADB/device execution remains unavailable. Coordinate future Unity runs with the coder to avoid project-lock conflicts.

## Preimplementation capture gate

**Verdict: Go with adjustments.** The opening, contact fight and HQ flow are reachable through the running player's normal click/tap, HUD and camera controls. Existing AI-018 evidence is sufficient to hand the capture contract to the Coder, but not to accept the corrected build. The checked-in `unity/scripts/check-web.mjs` verifies loader, canvas, WebAssembly and browser errors only; the recorded gameplay was manually driven through Playwright mouse/touch input. The corrected candidate therefore needs a retained, deterministic normal-control recording rather than a startup screenshot or a save/state mutation.

Use one candidate build SHA for every paired Unity capture. Start each run in a fresh browser profile at the served URL, keep the same origin for reload, and do not edit IndexedDB, invoke Unity internals, use a developer fixture, or seed a progressed save. Record UTC time, browser/version, viewport, device emulation, input method, canvas bounds, build SHA and whether the screenshot is a full page or canvas crop. The Phaser opening source is `unity/Logs/ai013/original-phaser-portrait.png` (1082 × 2202); compare it to a canvas-only Unity portrait crop, not to the 1440 × 900 page framing in `desktop-real-blocker.png`.

### Recordable scenario A — matched portrait opening

1. Use a fresh profile and load the normal scene at a 420 × 740 reference player or the Pixel 7 emulated 412 × 839 viewport. Wait for the loader to disappear, then define `T=0` when the match, top resources and bottom actions are all stable for 1 second.
2. At `T=1.0 s`, retain an unselected opening still showing the Human HQ, at least one worker and Footman, terrain/resource landmark, full HUD and unobscured portrait edges. Camera zoom must be the default; no browser zoom or post-capture enlargement.
3. At `T=2.0 s`, tap/click one Human worker. At the first rendered selection feedback, retain a frame and record latency from input. At `T=3.0 s`, issue GOLD through the visible HUD. Record 2 seconds before through 3 seconds after the command and retain the acknowledgement frame plus any 0.35–0.75 second order marker.
4. Repeat the same no-selection and worker-selection states in the Phaser reference through its normal controls if a new matched capture is needed. The supplied original still is valid as the composition reference only; it is not evidence of the corrected Unity candidate or of command feedback.

### Recordable scenario B — passage clash

1. Continue from a fresh normal match. Select a starting Footman, pan through the central passage with drag, scout until an Orc guard is visibly revealed, and return the camera to a portrait crop containing the passage and representatives of both factions. A single-unit route is acceptable for this round; log its tap count.
2. Start a 12-second normal-speed recording with the selected Footman, target and both faction silhouettes visible. At clip `T=2.0 s`, issue ATTACK using the visible HUD/target flow. Do not pause, slow the simulation or inject target IDs.
3. Retain frames at command acknowledgement, the first attack anticipation, the first impact/health change and `T=10.0 s`. The target/order marker should remain perceivable for 0.35–0.75 seconds; no actor may be hidden by an effect for more than 0.5 seconds. Log first-strike time and every unintended/rejected tap.
4. Make the equivalent Phaser contact capture at normal portrait zoom when available. Until that paired contact frame exists, the original opening can establish palette/proportion but not matched clash readability.

### Recordable scenario C — full HQ and persistence flow

1. From a clean match, complete gather → Barracks → recruit → scout → attack using visible world/HUD controls only. Record `LCH`, `SEL`, `ORD`, `BLD`, `REC`, `SPN`, `EXP` and first `ATT` with a monotonic timer. At a named mid-match checkpoint, press PAUSE, press SAVE, reload the same origin, press RESUME and verify the named state before continuing.
2. Reveal the full-health Orc HQ, select a Footman and issue ATTACK against the visible HQ. Start a 15-second clip at least 2 seconds before its final damage. Retain the last impact/health frame, the destroyed-HQ presentation and the explicit `Victory · HQ destroyed` overlay; the battlefield cause must remain visible behind or immediately before the result.
3. After the outcome has remained visible for 1 second, reload the same origin without pressing SAVE or mutating storage. Resume if the normal startup asks. Pass only if the terminal outcome and destroyed-HQ state are restored from the `e553d79` candidate save. Record the stored-result observation separately from the first victory observation.
4. For a browser-offline probe, allow the local assets to load, then set the context offline before the first gameplay input and keep it offline through victory. Re-enable access only to fetch the same local build during reload. This proves no runtime backend dependency after load; it does not prove native Android airplane-mode launch.

### Evidence boundaries for the corrected build

| Layer | What this round may credit | What remains outside the claim |
|---|---|---|
| Phaser browser reference | Original opening, palette/HUD/silhouette comparison, and a new matched clash if normally played | Unity behavior, Android behavior or Unity performance |
| Unity Web desktop Chromium | Normal mouse loop, exact screenshots/clips, command timing, browser save/reload and terminal-state persistence | Touch ergonomics, Android lifecycle, safe areas, Pixel 3 performance |
| Unity Web Pixel 7 emulation | Portrait layout, browser touch event delivery, tap/drag/pinch scripts and obvious clipping | Physical latency/reach, OS lifecycle, thermal, memory, GPU or Pixel 3 acceptance |
| Android emulator | E-01 through E-03 functional smoke with a real APK | Physical touch, safe area and performance acceptance |
| Physical Pixel 3 / AI-011 | P-01 through P-04 and the approved frame-time, memory, thermal and 30-attempt touch measurements | Nothing may be promoted here from browser or emulator evidence |

The opening and clash visual verdicts belong to AI-020, and the economy/group/combat/fog interpretation belongs to AI-021. AI-016 records whether the scenarios ran, their timings, inputs, errors and retained evidence.

## Frozen `4db36f9` fresh-input economy and reload run — 2026-12-02

**Evidence layer: browser automation, not an emulator or physical phone.** A fresh Playwright Chromium context opened the already-served Unity Web artifact at `http://127.0.0.1:4174/`. Environment was Windows NT 10.0.19045.0, Node 24.18.1, Chromium 159.0.8154.6, desktop mouse input, 420 × 740 viewport/canvas, device scale factor 1, and the candidate's default camera `(5,28,2.1)`, orthographic size `12.8`, tilt `68°`. The frozen source/build lineage is `4db36f9`; the current checkout SHA was not used to rebuild it. The test used a new browser context, normal rendered world/HUD clicks, and `page.evaluate(readWebMatch)` from `unity/scripts/read-web-match.mjs` to read durable snapshots. It did not inject a fixture, mutate IndexedDB, call Unity internals, or change gameplay code.

| Step | Expected | Actual |
|---|---|---|
| Fresh entry | Stable offline match and a durable tick | Passed. `LCH` was 9.643 s after navigation; no page/console errors. |
| Select Peasant #2 at `(181,462)`; click **GOLD** `(34,595)` | Gather order accepted | Passed. Durable snapshot showed Peasant #2 gathering gold. `ORD-LCH` was **1.047 s**; the click itself occurred at 0.528 s. |
| Select Peasant #3 and #4; click **WOOD** and **STONE** | Both gather orders accepted; enough Barracks resources | Passed. At tick 160 the Human bank was `[105 gold, 90 wood, 45 stone]`. |
| Click **BARRACKS** `(56,641)` | Placement starts and completes | Passed. Building existed at tick 180 and was `Ready`, 550 HP, work 140 at tick 360. |
| Click **TRAIN FOOTMAN** `(267,641)` | Queue reservation then third Footman spawn | Passed. Queue acceptance was observed at tick 380. `REC-LCH` was **17.917 s**; Footman #16 spawned at tick 480, **5.077 s** after the durable recruit observation. |
| Click **SAVE**, reload the same origin, wait for the real match, then click **RESUME** | Ready Barracks and recruited Footman persist; reload opens paused and Resume advances simulation | Passed. Reloaded durable state retained the ready Barracks and Footmen `[5,6,16]`, held at tick 540 for a two-second paused check, displayed `Saved match ready. Tap Resume.`, and advanced to tick 560 after the normal Resume click. |

There were **0 observed rejected or unintended clicks across 10 scripted mouse clicks**. This is not the 30-attempt touch metric. At normal zoom, the retained frames show blue Human workers/Footmen, the Human HQ and the completed blue-roof Barracks without overlap or HUD clipping; this is a tester observation, not participant recognition, grayscale, team-confusion or Art Director acceptance. Retained ignored evidence is `unity/Logs/ai016-4db36f9/01-fresh-opening.png` through `06-after-resume.png`; the bounded driver is `.tmp/ai016-fresh-economy.mjs`.

Pending and explicitly uncredited: the scout-owned fog/contact flow, attack/HQ victory, match duration, Phaser-paired clash, touch latency, 30-attempt accidental-tap rate, Android lifecycle, frame-time percentiles, memory, thermal behavior, safe areas, Android emulator E-01–E-03, and physical Pixel 3 P-01–P-04. No editor run, Android emulator run, or physical-phone run was performed in this checkpoint.

## KA-01 staged HUD baseline — 2026-12-03

**Evidence layer: browser automation, not an editor, simulator/emulator or physical phone.** A fresh Playwright Chromium context exercised the normal rendered world and HUD at `http://127.0.0.1:4175/`. Environment: Windows 10.0.19045, staged source/build lineage `cdb1a64`, Chromium 159.0.8154.6, 420 × 740 viewport/canvas, device scale factor 1 and desktop mouse input. Durable state was observed read-only with `readWebMatch`; no fixture, IndexedDB mutation, Unity internal call or gameplay-code edit was used. The bounded ignored driver is `.tmp/ai016-ka01-queue-cancel.mjs`; ignored screenshots are `unity/Logs/ai016-cdb1a64-ka01/01-two-queued-no-cancel-control.png` and `02-head-progress-no-cancel-control.png`.

| Exact normal-entry step | Expected | Actual |
|---|---|---|
| Fresh match; select Peasants #2/#3/#4 and issue **GOLD**, **WOOD**, **STONE**; build **BARRACKS** | Economy orders accepted and construction starts | Passed with no page or console errors. |
| At construction work 35, click **PAUSE**, wait 2 seconds, then **RESUME** | Tick, work and construction cost remain unchanged while paused; Resume completes the building | Passed. State stayed tick `208`, work `35`, wood `35`, stone `0` for the full pause; Barracks became Ready at tick `320`. |
| Wait for 150 gold; click **TRAIN FOOTMAN** twice | Gold falls by 150, queue and reserved population become 2 | Passed. Before queue: tick `460`, gold `165`, reserved `0`. Two-queue snapshot: tick `500`, gold `15`, queue `2`, reserved `2`, head progress `26`. |
| Allow the queue head to progress while the tail remains queued | Both recruits remain queued and head progress becomes observable | Passed. At tick `520`: gold `45`, queue `2`, reserved `2`, head progress `46`. |
| Through the normal HUD, cancel the newest queued recruit | Refund 75 gold, queue `2 → 1`, reserved `2 → 1`, no spawn, and preserve head progress `46` | **Not exercisable / baseline gap reproduced.** The HUD exposes no queue-cancel control, so no refund, reservation release or progress-preservation result can be credited from normal play. |

This run establishes the repeatable after-build regression scenario: reproduce the first four rows, click the candidate's visible normal-entry cancel control once, then require gold `+75`, queue `-1`, reserved `-1`, unchanged head progress and no new Footman before the original head reaches its remaining completion ticks. Pending/unmet KA-01 criteria are the actual cancel input, refund, reservation release, newest-item removal, preserved head progress and subsequent original-timing head spawn on a candidate that exposes cancellation. This baseline does not provide touch, Android lifecycle, frame-time, memory, thermal, emulator or physical-device evidence.

### KA-01 cancellation candidate retest

**PASS — browser automation only.** The same bounded fresh-context scenario ran against the separate candidate at `http://127.0.0.1:4176/` in Chromium 159.0.8154.6 on Windows 10.0.19045, 420 × 740, desktop mouse. At test time the candidate was an uncommitted source/build change on top of `cdb1a64`, so it has no distinct immutable SHA yet; do not attribute this result to a later commit without freezing or comparing that artifact. The normal rendered **CANCEL LAST (2)** button was clicked at `(344,641)`; durable state remained read-only.

- Construction pause/resume independently repeated: at tick `208`, construction work `35`, wood `35` and stone `0` stayed unchanged for two seconds; Resume completed the Barracks at tick `320`.
- Before recruitment at tick `460`: gold `165`, reserved `0`. With two queued at tick `500`: gold `15`, reserved `2`, queue `2`, head progress `25`.
- Immediately before cancellation at tick `520`: gold `45`, reserved `2`, queue `2`, head progress `45`, Footmen `2`. After the normal cancel input was durably observed at tick `540`: gold `120` (**+75**), reserved `1`, queue `1`, head progress `65`, Footmen `2`.
- Progress preservation passed: the observed head value `65` exactly equals prior progress `45` plus the 20 elapsed simulation ticks, so cancellation did not reset the head. Tick `560` still had two Footmen. The preserved head was due at simulation tick `570`; the first periodic durable snapshot after completion was tick `580`, with Footmen `3`, reserved `0` and queue `0`.
- No page or console error occurred. Ignored evidence is `unity/Logs/ai016-ka01-candidate/01-two-queued-no-cancel-control.png` and `03-candidate-cancel-and-head-spawn.png`; despite the inherited first filename, it is the candidate two-queue pre-cancel frame. The ignored driver remains `.tmp/ai016-ka01-queue-cancel.mjs`.

KA-01's normal-input cancel/refund/reservation/newest-item/head-progress scenario is satisfied for this exact port-4176 artifact. Still pending and uncredited: touch/emulated-mobile execution, Android emulator, physical Pixel 3, frame-time percentiles, memory, thermal and save/reopen with a queued/canceled recruit. **Exact next action:** freeze the port-4176 candidate as an immutable commit/build SHA, retaining this pass only if that artifact is unchanged.

**Final frozen artifact replay — PASS.** After the candidate was committed and frozen, the same browser-automation scenario passed again on port 4176 at source SHA `aa17430`. The served `Web.wasm.gz` independently matched SHA-256 `A3D80B3FF17CB7947569026A1F755A64906AB62323847AA1C44988B105B2416B`. Construction pause held tick/work/bank at `211/39/35 wood/0 stone` for two seconds and Resume completed at tick `320`. Before cancel at tick `520`, state was gold `45`, reserved `2`, queue `2`, head progress `45`, Footmen `2`; after the rendered cancel input at tick `527`, it was gold `120`, reserved `1`, queue `1`, head progress `52`, Footmen `2`. The progress value exactly preserved the prior `45` plus seven elapsed simulation ticks. Tick `560` still had two Footmen; the preserved head remained due at tick `570`, and the first periodic durable observation at tick `580` had Footmen `3`, reserved `0`, queue `0`. No page or console errors occurred. This immutable replay supersedes the earlier uncommitted-artifact caveat for KA-01. **Exact next action:** run the separately assigned KA-02 scenario against `aa17430`; KA-01 needs no further browser rerun unless the artifact changes.

## AI-022 / ST-02 rendered movement baseline — 2026-12-04

**Status: blocky baseline reproduced; matched candidate smoothing passed. Evidence layer: Unity Web browser automation, not the Unity Editor, a simulator/emulator, or a physical phone.** Gameplay code remained read-only. The frozen baseline was source `68635e5e387f0a60e2bf4c2c955bd62220430f0a`, served at `http://127.0.0.1:4177/`; its `Web.wasm.gz` SHA-256 was `735769038090C9686515CAB9294DE9DD389A276CBB06430F819CE5C403A65E01`. Environment was Windows 10.0.19045, Chromium 159.0.8154.6, a fresh touch-enabled Playwright context, 420 × 740 CSS px at DPR 1, and the build's 30 fps target. The Unity camera stayed at its default position/orthographic zoom. Touchscreen taps were delivered to the normal visible Unity canvas; no fixture, save mutation, Unity internal call or gameplay-code edit was used.

### Repeatable normal-entry route and result

1. Load a fresh context and wait for the real match plus a durable tick.
2. Tap Footman #5 at canvas `(297,408)`, corresponding to world `(8,12)`, and verify the rendered gold selection ring and `Footman #5 selected.` notice.
3. Start a PNG browser-frame screencast, wait 0.3 s, then tap open ground at `(384,408)`. The accepted order resolved to world `(11,11)`, a three-boundary diagonal/east route. Keep camera and zoom untouched and record 2.6 s.
4. Track the selected ring in every captured rendered frame. Use the durable save only to confirm the final logical endpoint, not to infer visual cadence.
5. After the capture, tap **PAUSE**, compare two durable reads 0.8 s apart, tap **RESUME**, and require the tick to advance.

| Check | Expected | Actual baseline |
|---|---|---|
| Normal touch route | Footman #5 accepts the open-ground order and reaches the target | Passed. The selected unit moved from `(8,12)` to `(11,11)`, then became `Idle`; the rendered notice said `Move order accepted.` |
| Rendered cadence | Motion between logical grid steps should progress continuously enough to read as movement | **Failed / issue reproduced.** All **70/70** captured frames contained a trackable selected-ring color signal. During the 32-frame active-travel interval its horizontal centroid had only **7 unique positions rounded to 0.1 px**; only **5/31** adjacent frame pairs moved by more than 0.15 px. The maximum single-frame jump was **9.33 px**, while the longest interior span constrained within 1 px lasted **416.6 ms across 11 frames**. The first moving frame arrived **115.5 ms after the touch tap completed**; the defect is the long holds and large jumps, not this input-to-first-frame observation. This is rendered PNG evidence, not a conclusion from logical save samples. |
| Pause/Resume | Simulation holds while paused and continues after Resume | Passed. Tick stayed `133 → 133` across the 0.8 s paused sample and advanced to `140` after Resume. |
| Moving-unit hit test (separate fresh trial) | An ordinary tap on the visibly moving selected Footman should hit the actor rather than ground and must not corrupt its route | Passed. At 650 ms after the same destination tap, a normal canvas tap at `(306,408)` visibly restored the `Footman #5 selected.` notice while the unit was away from its starting point. The unit still completed `(8,12) → (11,11)` and became `Idle`; no browser error occurred. This trial was kept separate from the cadence run. |
| Input/errors | No accidental/rejected route inputs or browser errors | Passed for this bounded trial: two intentional world taps, zero observed accidental/rejected taps, and zero page/console errors. This is not the 30-attempt physical-touch metric. |

Ignored retained cadence evidence is `unity/Logs/ai022-motion-68635e5/`: `01-selected-start.png`, `02-route-end.png`, `cadence.json`, and `frames/000.png` through `frames/069.png`. The separate moving-unit hit evidence is `unity/Logs/ai022-moving-hit-68635e5/01-moving-footman-retap.png` plus `result.json`. The bounded ignored drivers are `.tmp/ai022-motion-cadence.mjs` and `.tmp/ai022-moving-hit.mjs`. The specialist interpretation of gameplay feel and art remains with AI-021 and AI-020 respectively.

### Matched smoothing candidate — PASS for ST-02

The unchanged route was repeated against frozen source/build `d264ea7086711415e19e8f9368dd14446a1cc651` at `http://127.0.0.1:4178/`. The served `Build/Web.wasm.gz` independently hashed to `6D8528277C56A5855EDCBA7FA7EEDD75BBAE265A832A4833E474137BECE2EFC3`. Browser, viewport, DPR, touch delivery, fixed camera/zoom, unit, taps, endpoint rule, screencast format and analysis matched the baseline.

| Measure | `68635e5` baseline | `d264ea7` candidate | Result |
|---|---:|---:|---|
| Active-travel rendered frames | 32 | 29 | Comparable captured route; CDP screencast is event/frame driven and not a native frame-time trace. |
| Unique horizontal ring-color centroids, rounded to 0.1 px | 7 | **28** | Candidate advances through nearly every rendered sample. |
| Adjacent travel pairs with `|Δx| > 0.15 px` | 5 / 31 | **26 / 28** | Candidate visibly progresses instead of holding for a logical tick. |
| Maximum adjacent horizontal displacement | 9.33 px | **1.86 px** | Large grid jumps removed in the captured route. |
| Longest interior span contained within 1 px | 416.6 ms / 11 frames | **100.0 ms / 3 frames** | Meaningful hold reduced by 316.6 ms; the remainder includes 30 fps presentation and variable screencast sampling. |
| Touch-complete to first moving frame | 115.5 ms | 112.7 ms | Comparable browser observation; not physical-touch latency. |
| Logical endpoint | `(11,11)`, `Idle` | `(11,11)`, `Idle` | Preserved. |
| Pause/Resume after route | `133 → 133 → 140` | `127 → 127 → 140` | Both held while paused and advanced after Resume. |

Candidate `cadence.json` retains all 70 centroid samples. Its moving signal progresses `312.74, 314.44, 314.95, 316.50, 316.94, 317.74, 318.94…` through `339.38`; direct inspection of raw frames (for example frame 025) shows Footman #5 and its gold ring between grid endpoints. Zero page or console error occurred. Retained ignored evidence is `unity/Logs/ai022-motion-d264ea7/` with start/end stills, `cadence.json`, and `frames/000.png` through `frames/069.png`.

**Moving-unit hit test also passed in a separate fresh trial.** At 650 ms after the same destination tap, raw frame inspection placed Footman #5's visible feet at `(338,408)`. An ordinary canvas tap there visibly produced `Footman #5 selected.` and kept the ring on the moving actor; the original target and endpoint remained `(11,11)` and the unit became `Idle`. Zero browser error occurred. Earlier diagnostic taps at `(306,408)` and `(309,416)` intentionally/accidentally hit ground behind the moving sprite and are not treated as hit-test regressions. Retained ignored evidence is `unity/Logs/ai022-moving-hit-d264ea7/01-moving-footman-retap.png` plus `result.json`.

Pending and explicitly uncredited: Phaser matched movement; Unity Editor execution; Android emulator execution; physical Pixel 3 execution; native frame-time percentiles, memory, thermal, safe area and 30-attempt touch measurements. **Exact next action:** run this frozen candidate's same route once on the physical Pixel 3 under AI-011 and retain native frame-time plus touch evidence; browser ST-02 needs no rerun unless the artifact changes.

### AI-022 checkpoint

- **Assignment/status:** AI-022 / ST-02 browser comparison complete; frozen `68635e5` reproduced hold/jump motion and frozen `d264ea7` passed matched rendered cadence, Pause/Resume and moving-unit retap.
- **Files:** this AI-016 evidence section plus ignored `.tmp/ai022-motion-cadence.mjs`, `.tmp/ai022-moving-hit.mjs` and the ignored AI-022 log directories. Gameplay code was read-only.
- **Checks/result:** matched 70-frame traces. Baseline: 7 unique 0.1 px travel positions, 5/31 moving pairs, 9.33 px maximum jump, 416.6 ms longest ≤1 px hold. Candidate: 28 unique positions, 26/28 moving pairs, 1.86 px maximum movement, 100 ms longest ≤1 px hold. Both ended `(11,11)` Idle; candidate Pause held `127 → 127` and Resume reached `140`; accurate visible-feet moving retap preserved the route; zero browser errors.
- **Remaining:** Phaser pairing and native/editor/emulator/physical-device layers listed above.
- **Exact next action:** under AI-011, run the frozen `d264ea7` route once on the physical Pixel 3 and record native movement frame timing plus touch behavior.

## First-match event log (one row per observable event)

Use a monotonic timer from cold launch and a screen recording. Record the exact build commit/hash, editor version, Development/Release, Mono/IL2CPP, renderer/API, device profile, orientation, font/display scale and navigation mode before starting. Use event codes so timestamps can be compared across sessions.

| Code | Event to record | Pass evidence / failure detail |
|---|---|---|
| LCH | Cold launch reaches offline-ready match | No backend wait, crash or missing asset; record startup ms |
| SEL | First worker/unit selected | Selection ring/name/faction visible; record time and accidental taps |
| ORD | First successful gather/move/build order | Accepted intent and visible feedback; record time-to-order from ready state |
| BLD | Building placement and construction begins | Cost/resource delta, legal placement, progress visible; log rejected/duplicate taps |
| REC | First recruit command accepted | Queue reservation and cost visible; record time-to-recruit command |
| SPN | First unit spawns | Population/queue state updates; distinguish command time from spawn time |
| EXP | First fog reveal/exploration | Revealed terrain and destination are legible; no hidden command |
| MOV | Move command reaches intended destination | Unit/team identity and destination feedback unambiguous |
| ATT | Attack order and combat feedback | Target, hit/HP/damage and defeat feedback visible; no color-only dependency |
| HQW | Enemy HQ destroyed / explicit win | Outcome remains visible and match ends deterministically |
| SAV | Named checkpoint committed, pause/background/resume | Tick stops while paused/backgrounded; checkpoint timestamp and save generation recorded |
| ROP | Force-stop/cold reopen and Resume | Latest valid checkpoint returns; no blank match or silent progress loss |
| ERR | Any rejected intent, unintended tap or recovery | Capture coordinates, gesture, expected/actual result and screenshot/frame |

## Session sheet

| Field | Record |
|---|---|
| Session ID / tester / consent |  |
| Evidence layer | Phaser reference · Unity Web desktop · Unity Web emulated viewport · Editor/batch · Android emulator · physical Pixel 3 |
| Build commit/APK SHA-256 |  |
| Unity/editor/build settings | 6000.6.5f1; Development/Release; IL2CPP/Mono; graphics API |
| Device/runtime | Model, Android/API, ABI, RAM/cores, resolution/DPI, navigation, font/display scale |
| Start state | Airplane mode, battery %, temperature/thermal state, free storage, clean/upgrade install |
| Time to first order | `ORD - LCH` (ms); order type and accepted feedback |
| Time to first recruit | `REC - LCH` (ms); spawn time `SPN - REC` (ms) |
| Unintended taps | Count / total attempts; coordinates and command log links |
| Recognition | At normal zoom and grayscale: faction, selected unit, passage, fog, target, threat, affordability, error (identify without prompting) |
| Match duration/outcome | `HQW - LCH` (mm:ss), win/abandon, pauses and retries |
| Save recovery | Checkpoint name, pause/background cycles, force-stop result, loss bound, fallback/error |
| Frame timing | p50/p95/p99, worst hitch; movement/combat/camera separately; target p95 ≤36.7ms, p99 ≤50ms, no hitch >100ms |
| Memory | Warm-up and peak PSS; target ≤400 MiB and post-warm-up growth ≤50 MiB |
| Touch feedback | 30 scripted selection/target/pan/pinch attempts; accepted/rejected feedback latency, target p95 ≤100ms |
| Notes/evidence | Video, screenshots, Unity log, `dumpsys meminfo`, frame trace, command log |

## Execution status and next action

The frozen `4db36f9` browser candidate now has fresh normal-control mouse evidence for gather → Barracks → recruit and same-origin save/reopen. Its browser time-to-order and time-to-recruit values above are measured, and its scripted mouse flow had no observed rejected or unintended input. Combat/fog interpretation, HQ victory, match duration, participant recognition, terminal-outcome recovery, frame time, memory, all touch metrics and all native/device results remain **Pending**; no visual, gameplay-feel, native lifecycle or physical-device claim is approved. The 10–15 minute match-length statement remains a hypothesis requiring at least 12 consented sessions.

**Exact next action:** install the APK built from the same accepted candidate lineage on the physical Pixel 3 and run P-01 once from a clean install, recording cold-launch-to-first-order time and every touch attempt on the session sheet.

## Checkpoint

- **Assignment/status:** AI-016 In Progress; frozen `4db36f9` desktop mouse gather/build/recruit and same-origin save/reopen passed; combat/fog and device gates remain open.
- **Files changed:** this report only. Ignored evidence was added under `unity/Logs/ai016-4db36f9/`, with the ignored bounded driver at `.tmp/ai016-fresh-economy.mjs`. Gameplay code remained read-only.
- **Validation:** fresh Playwright Chromium 159.0.8154.6 context, 420 × 740 desktop canvas, normal mouse clicks and durable `readWebMatch` reads. `ORD-LCH=1.047 s`, `REC-LCH=17.917 s`, `SPN-REC=5.077 s`; Human bank reached `[105,90,45]`; Barracks became ready; Footman #16 spawned; reload retained the Barracks and Footmen `[5,6,16]`, remained paused for two seconds and advanced after Resume. Zero page/console errors and zero observed rejected/unintended clicks across 10 scripted clicks. Final quota check was 84% primary / 13% secondary, below the 90% wrap threshold.
- **Remaining work:** scout-owned fog/contact; HQ outcome and terminal reload; comparable Phaser clash; emulator E-01–E-03; physical Pixel 3 P-01–P-04; participant recognition; touch metrics; frame-time percentiles, memory, thermal and safe-area evidence.
- **Exact next action:** install the APK from the same accepted candidate lineage on the physical Pixel 3 and run P-01 once from a clean install, recording cold-launch-to-first-order time and every touch attempt on the session sheet.

## 2026-12-04 KA-02 live replay on frozen `d264ea7` (Playtester, AI-016)

**Layer:** Unity Web desktop (Playwright Chromium, mouse, 420 x 740 viewport, DPR 1; canvas element rect y = -19 so page y = canvas y - 19). Build `d264ea7` served at `http://127.0.0.1:4178/`; `Web.wasm.gz` SHA-256 `6D8528277C56A5855EDCBA7FA7EEDD75BBAE265A832A4833E474137BECE2EFC3` (verified from `.tmp/ai022-unity-20261204/unity/Builds/Web/Build/Web.wasm.gz`, no rebuild). Windows 10.0.19045. Input: normal mouse clicks on the canvas and HUD, minimap clicks for camera; state read only through `readWebMatch` (snapshots are saved about every 8-20 ticks, 20 ticks/s, so per-tick values are inferred). Tile-to-screen mapping was projected from the documented camera (x5 y28 z2.1, ortho 12.8, tilt 68) and confirmed by reading `targetX/targetY` after each tap. Drivers: `.tmp/ka02-lib.mjs`, `.tmp/ka02-scout.mjs`, `.tmp/ka02-melee.mjs`, `.tmp/ka02-hq.mjs`. Evidence: `unity/Logs/ka02-d264ea7/` (`ka02-scout.json`, `ka02-melee.json`, `ka02-hq.json`, screenshots). Zero page or console errors in all runs.

| # | Scenario | Expected | Actual (n=1 each) | Status |
|---|---|---|---|---|
| 1a | Scout Footman #5 toward Orc HQ (30,13) | HQ cell fog 0 -> 2 | Fog 0 at tick 20; Footman moved (8,12)->(25,13) target; HQ cell = 2 at saved tick 200 (Footman near x=23-25). Grunt cell (27,12) also 2 | Actual-played, pass |
| 1b | Retreat to (14,13) | HQ cell 2 -> 1 | HQ cell = 1 at saved tick 240 while Footman was walking back; arrived (14,13) by tick 320 | Actual-played, pass |
| 1c | Tap last-known HQ | Attack rejected, state unchanged | **Not as specified.** The tap on the now-hidden HQ is not treated as an attack target (hidden units are skipped by the tap picker), so it becomes a **Move** order to (30,13): Footman #5 targetX/Y changed (14,13)->(30,13), order Move, walked into the fog, was hit to 48 HP by the Grunt and reached (30,13). No attack order was created. MOVE and ATTACK HUD buttons only change the notice text and set no mode | Actual-played, **Revise** (see finding 1). `Issue("Attack")` hidden-target rejection stays fixture-only; it is unreachable by normal input |
| 2 | Melee Footman #5 vs Grunt #11 (isolated, other units idle) | 12 dmg per hit, one hit per 12 ticks, 8 hits kill 94 HP | Grunt HP by saved tick: 260:82, 280:70, 300:46, 320:22, 340:10, 360:dead. Hit ticks fit 259, 271, 283, 295, 307, 319, 331, 343 exactly (cooldown field 11 at tick 260, 12 at 280 when reset). Every delta is a multiple of 12; 8 hits, death about tick 343 (absent in 360 sample). Grunt hit Footman for 12 per hit (96->24, Footman survived). Direct per-tick timestamps are not exposed, so cadence is inferred from HP, cooldown and sample ticks | Actual-played, consistent with spec |
| 3 | Orc HQ victory | Outcome shown once, later orders rejected, final after reload | **Victory not reached.** Run: gather, Barracks, 3 Footmen recruited (ready tick 320, spawn tick 760), then Footmen #5 and #15 were sent and engaged Grunts. The 3 Orc Grunts killed them and Footman #6 and then destroyed the Human HQ at tick 2498. Outcome `Defeat / headquarters` shown once ("Defeat. Headquarters destroyed." and a "Defeat - HQ destroyed" banner). After that: Footman select/move tap, TRAIN FOOTMAN, BARRACKS and GOLD clicks left bank, reserved, used, unit positions and order fields unchanged (`ordersUnchanged: true`). SAVE, same-origin reload and RESUME clicks kept tick 2498 and outcome Defeat for 4 reads over about 10 s | Terminal **Defeat** path: actual-played, pass. **Victory path: Unverified** |

### Findings
1. **Medium, repro 1/1.** Hidden last-known HQ cannot be attack-targeted by normal input; the tap falls through to a Move into fog (unit takes damage, state changes). Scout scenario 1c acceptance ("rejected, unchanged") fails at the UI layer. Owner: Coder/Gameplay Expert decide whether a tap on a remembered enemy should show a rejection notice instead of moving.
2. **Medium, repro 2/2.** Newly recruited Footmen spawn stacked on one cell (10,9). Tap selection picks the first in list, so #17 and #18 could not be individually selected after #15 left (two attempts, orders stayed Idle at (10,9)). Also Footman #6 at (8,14) did not take a Move order in the second run (cause not isolated; may be selection of an adjacent unit or driver calibration).
3. **Low, repro 1/1.** After reload of a terminal match the notice reads "Saved match ready. Tap Resume." while the Defeat banner shows; RESUME is accepted harmlessly (no tick advance).

### Pending / unverified
- Orc HQ victory (outcome shown once, orders rejected, reload final) for the Victory outcome. The Orc AI raid defeated the unescorted Footmen at about tick 1900-2500; a victory needs either defending the base first or a larger simultaneous push, and single-select touch makes a group push slow. Draw not played.
- Per-tick hit timestamps (only saved-snapshot ticks available), emulated touch, physical Pixel 3 and frame timing remain unverified.

**Exact next action:** replay scenario 3 on `d264ea7` with all Footmen spread to separate cells first (recruit 5+, send each one at spawn, kill the 3 Grunts, then attack HQ) and reuse `unity/Logs/ka02-d264ea7/` and `.tmp/ka02-hq.mjs`; for finding 1, Coder decides the remembered-target tap behavior.

## 2026-12-04 - AI-023 independent touch playtest (P-02 touch arbitration, P-03 target size) - Game Playtester

**Layer: Unity Web emulated mobile** (Playwright Chromium 159.0.8154.6, Windows 10.0.19045, Pixel 7 UA, `hasTouch`, DPR 1, raw CDP `Input.dispatchTouchEvent`, headless software GL). Not a physical-Pixel-3 result; AI-011/AI-005 P-02/P-03 device gates stay Pending.
**Builds:** candidate `26400d6` on `http://127.0.0.1:4179/`, `Web.wasm.gz` SHA-256 `98c97826b1c73dd6844d2553435e9b5f6b8f8f2ab0ed92ee8f4e14ec8e367b8b` (verified identical to staging copy); baseline `d264ea7` on `:4178`. Viewports 420x740 and 412x915. Drivers: `.tmp/ai023-pt-lean.mjs`, `.tmp/ai023-pt-lean2.mjs`, `.tmp/ai023-pt-w2h.mjs`, `.tmp/ai023-pt-mouse.mjs` (the first heavier `ai023-pt-matrix.mjs` was abandoned: snapshot polling after each tap made it >50 min). Evidence: `unity/Logs/ai023-26400d6/` (valid-order and cancelled-gesture PNGs for both builds/viewports, `vid-4179-420x740/*.webm` screencast of the full probe run), `.tmp/ai023-pt-lean-*.json/.txt`.
**Method:** fresh context, normal touch input only. Candidate command log = console `AI023_ORDER/REJECT/SELECT`. Baseline has no log, so orders are inferred from saved-snapshot `targetX/targetY` changes (coarser; attribution can lag a probe). Classification: actual-played.

| Probe (3 reps each, per run) | Candidate 420x740 (2 runs) | Candidate 412x915 (2 runs) | Baseline d264ea7 420x740 |
|---|---|---|---|
| 30 intended ground taps | run A 20 order + 10 unlogged (not classified; see note), run B 18 order + 12 select-instead, 0 reject, 0 silent, 0 double | run A 25 order + 5 unlogged, run B 25 order + 5 select-instead, 0 silent, 0 double | n/a (no log) |
| One-finger pan fast / slow | 0 orders, view panned | 0 orders, view panned | targets changed (order issued) in 1/1 run |
| Pinch out / in | 0 orders, view changed | 0 orders | targets changed |
| Pinch with stationary finger | 0 orders | 0 orders | targets changed |
| Extra-finger tap | 0 | 0 | 0 |
| touchcancel | 0 | 0 (1 snapshot-diff, no ORDER log; not reproduced) | 0 |
| Long hold 900 ms | 0 | 0 | 0 |
| HUD top bar / selection panel taps | 0 | 0 | selection panel: targets changed |
| HUD drags (up, across) | 0 | 0 | drag across: targets changed |
| World-down, release over HUD | 0 | 0 (2 snapshot diffs in matrix, 0 ORDER logs; isolated rerun 0/5 with 5 s settles) | 0 |
| Taps after probe matrix | 4/6 and 6/6 orders | 0/6 (camera had been panned/zoomed by the probes; no reject or error logged) | 0 |

- **Totals, candidate:** 0 ORDER log lines from any of the 13 unintended-input probes in 4 matrix runs (about 156 gestures). 0 console errors. 30/30 intended taps gave exactly one acknowledgement (order or select) with no silent miss and no double order in the two classified runs (420x740 18+12, 412x915 25+5); tap-near-own-unit selects instead of moving, as designed (1.6 tile radius), but it is the reason "30/30 single order" is not literally 30 orders. Earlier "unlogged" counts were my classifier not counting `AI023_SELECT`.
- **Baseline contrast:** on `d264ea7` the same pan/pinch/stationary-finger/drag probes changed unit targets in the snapshot, consistent with unintended Move orders from pan and pinch; candidate shows none. Inference only (snapshot diff, n=1 run).
- **Mouse parity (desktop Chromium 420x740, `.tmp/ai023-pt-mouse.mjs`):** select 1/1, ground clicks 5 orders of 6 (one select-instead), 3 click-drags 0 orders, HUD clicks and world-to-HUD drags 0 orders, 0 rejects. Parity holds.
- **P-03 sizes (pixel measure of screenshots plus `FirstMatchGesture.ControlHeight` source):** 420x740 (scale 1.00): button rows 48 px high, narrowest GOLD/WOOD/STONE/MOVE 68 px; 412x915 (scale 0.98): rows 48 px, narrowest 67 px. All frequent HUD controls are at least 48 CSS px in both axes at DPR 1. Baseline was 42 layout units high, so this is an improvement. Caveats: (1) no `Screen.safeArea` handling exists in the source, and notch/cutout/gesture-bar insets cannot be emulated here (bottom NEW row ends 14 px above the 412x915 edge); (2) dp equals CSS px only assumed, DPR 1; Pixel 3 (DPR 2.75, 1080x2160) not run; (3) the minimap and the selection panel text ("Move" line clipped under the HP row) were not evaluated as targets.

### Findings
1. **Low, repro 4/4 runs.** Selected-unit panel clips its status line ("Move" cut off under the HP line) at both viewports (see PNGs). Cosmetic, for the Art Director.
2. **Low/Unverified.** After a pan+pinch sequence the camera can leave the ground points used before; 0/6 follow-up taps ordered at 412x915 with no REJECT feedback logged (taps may have selected nothing or hit non-ground). Needs a targeted check of tap-with-no-feedback when the ray misses (`TryWorldTap` returns silently if the raycast misses).
3. **Info.** No defect found in touch arbitration; candidate meets the emulated 0-unintended-orders target (0 of about 156 probe gestures; the AI-005 target of 30 attempts is covered), but only for emulated touch.

### Pending / unverified
- Physical Pixel 3 touch, lifecycle, 48 dp at DPR 2.75, safe areas/notch, touch-to-feedback latency p95 (not measured; no frame/latency capture in this run), frame-time percentiles and thermal.
- Baseline per-gesture attribution (no logs on `d264ea7`).

**Exact next action:** Architect to mark P-02/P-03 as "emulated pass, device Pending" for `26400d6`; Coder to add a safe-area inset and a visible reject notice for ray-miss taps; rerun the matrix with `.tmp/ai023-pt-lean2.mjs http://127.0.0.1:<port>/ 412x915 3` on the Pixel 3 emulator or device when attached. Proposed follow-ups: AI-023a safe-area insets, AI-023b ray-miss feedback.

## 2026-12-04 AI-036 replay on frozen `b101375` (Playtester, AI-016)

**Layer:** Unity Web desktop (Playwright Chromium, mouse, 420 x 740, DPR 1, Windows 10.0.19045). Build `b101375` on `http://127.0.0.1:4181/` (still running, not rebuilt). `Web.wasm.gz` SHA-256 `6ec103e0e8910058b0737f455694dda627735b155d54ca81ec2a0a2e539fcd35` verified from `.tmp/ai036-unity-20261204/unity/Builds/Web/Build/Web.wasm.gz`. Normal mouse and HUD input only. State read through `readWebMatch`; saved snapshots arrive about every 20 ticks (20 ticks/s), so exact ticks are +-20 and per-hit cadence is inferred from HP deltas. Classification: actual-played unless stated. Harness note: the HUD layout changed (world view ends at y about 480; minimap at x 320-409, y 498-546; bottom row PAUSE/STOP/SAVE/NEW), so `.tmp/ai036-lib.mjs` re-calibrated the minimap and projection (+7 px). The `selected` field in the state read stays false while orders work; I did not treat that as a defect.
Drivers: `.tmp/ai036-lib.mjs`, `.tmp/ai036-hq.mjs`, `.tmp/ai036-1c.mjs`. Evidence: `unity/Logs/ai036-b101375/` (`hq.json` from the last victory attempt, `1c.json`, `1c-*.png`, `hq-*.png`). Zero page or console errors in all runs.

| # | Scenario | Expected | Actual | Status |
|---|---|---|---|---|
| 1 | HQ victory through normal play | Footmen via passage destroy the Orc Great Hall | **Not reached.** Three attempts, all ended Defeat / headquarters: (a) idle base, Human HQ destroyed at tick 2794 (matches the Coder's AI-only log); (b) Footmen sent out while raiders attacked the base, Defeat 2794; (c) 3 Footmen recruited (queued at ticks 320/520/640, spawn 760), defended the first raid (Footmen 5, 6, 15 and 17 attacked raiders, tick 1740), then 2 Footmen marched and the second wave (Grunts 19, 20) destroyed the base, Defeat at tick 3412. After Defeat the result survives same-origin reload (tick 3412, outcome Defeat). Banner "Defeat - HQ destroyed" shows, but the notice still reads "Saved match ready. Tap Resume." and the bottom button reads RESUME | Terminal Defeat and reload: actual-played, pass. **Victory path: Unverified** |
| 1c | Tap last-known hidden HQ (fog 1) | Move, not Attack; unit stops on a free cell next to the HQ, never (30,13); strikes when visible and in reach, 10 HP every 12 ticks; no hidden-state HUD | Footman #5 scouted to (24,13) (tick 340), retreated to (14,13) (tick 480, HQ fog 1), tapped HQ at tick 529: `AI023_ORDER order=Move x=30 y=13`, notice "Move order accepted." (no hidden-state text, no Attack). It walked (15,13)->(26,13) in about one cell per tick pair, HQ fog 2 at tick 640, took one 12 HP hit (96->84) passing at (28,13), stopped Idle on (29,13) at tick 680 and never on (30,13) (0 of 133 samples). HQ 1500 -> 1480 at 680, then falling 10 or 20 per 20-tick sample until 50 at tick 2403: 145 hits in about 1723 ticks, 11.9 ticks per hit, consistent with 10 HP per 12 ticks. n=1 | Actual-played, **pass** |
| 2a | Ridge crossing | No stall or jump | Footman #5 crossed (14,13)->(24,13) in the rows 11-14 passage in both directions, with no stall and no sample-to-sample jump over the 20-tick sampling (17 samples with >1 cell change were all multi-tick gaps; consistent with 1 cell per tick). Route from (16,5) not tested | Actual-played, pass (passage only) |
| 2b | Idle auto-strike | Idle unit strikes in reach | Idle Footman on (29,13) struck the HQ with no new order (see 1c) | Actual-played, pass |
| 2c | STOP button | No strikes until a new order | With #5 striking at tick 2403 (HQ 50), tapped STOP (150,682): order Stop, notice "Stopped. Holds until the next accepted order."; HQ stayed 50 at tick 2500 and 2640 (more than 230 ticks). New-order restore **Unverified**: my follow-up tap landed within the 1.6 tile own-unit radius and became a select, not a Move | Actual-played, pass (stop); restore Unverified |
| 2d | Spawn cells | Separate cells, individually tappable | Three Footmen spawned at (9,8), (8,9), (10,9) in all runs; each was selected and ordered individually (Move orders to (24,12), (24,13), (24,14) accepted for all three) | Actual-played, pass |
| 2e | Move onto rock/resource | Rejected with feedback | Taps on (17,5) and (2,9): `AI023_REJECT "That ground is blocked. Tap open land."`, order unchanged. Taps meant for (9,18) and (33,17) produced Move orders to (9,19) and (33,18): the projection was one row off there, so those two cells (resource/deposit) are **Unverified** | Rock: pass; deposit: Unverified |
| 3 | Orc milestones | Moved up to 20 ticks earlier | Sampled in the web run: first Grunt present at tick 20 (initial Grunt #11); first Raid order observed at snapshot 1620 (Coder log: assigned at 1600, observed after step 1601); raiders at the Human base (14,13) at tick 1740. War Barracks ready tick is not exposed in the Web state: **Unverified** (Coder fixture value 258). Defeat at 2794 with an idle Human side matches the Coder's log | Partly verified |

### Findings
1. **Medium (balance/playability), repro 3/3.** With the normal single-select mouse flow the Orc AI beats a 3-5 Footman opening. The second Orc wave (two Grunts about every 600 ticks after the first raid) arrives while Footmen are away, so an HQ victory was not achievable in three attempts. For the Gameplay Expert: confirm the victory path needs more units than the 10 pop cap allows without a Farm, or earlier Footman production.
2. **Low, repro 3/3.** After the terminal Defeat and a reload the notice shows "Saved match ready. Tap Resume." with a RESUME button while the Defeat banner shows (unchanged from finding 3 on `d264ea7`).
3. **Info.** R17-A36-01 (diagonal attacker walking onto the target cell) was not seen: Footman #5 stopped on (29,13), diagonal-adjacent to the HQ (30,13), and did not enter it.

### Pending / unverified
HQ victory (outcome shown once, orders rejected, reload final for Victory); STOP then new-order restore; Move rejection on deposit cells (9,18)/(33,17); routes from (16,5); War Barracks ready tick; Orc individual hit timing per tick; emulated touch, physical Pixel 3, frame timing.

**Exact next action:** run a victory attempt that first builds a Farm, queues 6+ Footmen, defeats both raiding waves at base, and marches the group together to (24,13) before Attacking the Great Hall (#7); reuse `.tmp/ai036-hq.mjs` and `unity/Logs/ai036-b101375/`. Gameplay Expert to answer finding 1. Port 4181 left running.

## 2026-12-04 AI-033 replay on frozen candidate 4182 (Playtester, AI-016)

**Build:** `http://127.0.0.1:4182/` (source `dde8e39`, not rebuilt, server left running). `Web.wasm.gz` SHA-256 `34d6543c79d469231b415c0b5cddf10f5c0416297fe5c75432182ad0bfc8f57e`, verified from `.tmp/ai033-unity-20261204/unity/Builds/Web/Build/Web.wasm.gz`. Baseline 4181. This build does not contain AI-029 (see the Coder addendum).
**Environment:** Windows 10.0.19045, Playwright Chromium 159.0.8154.6 headless, DPR 1, fresh context per run.
**Layers (never merged):** (A) Unity Web emulated mobile: 412 x 915, `hasTouch`, `isMobile`, Pixel 7 user agent, raw CDP `Input.dispatchTouchEvent`. In this mode the canvas fills the viewport (no Unity footer bar). (B) Unity Web desktop: 420 x 740, mouse; the page template crops the top of the HUD by about 19 px (known, AI-026 item 6). Not physical Pixel 3, not Android emulator. Classification: actual-played unless stated.
**Drivers:** `unity/Logs/ai033-replay/ai033-lib.mjs`, `ai033-run.mjs`, `ai033-def.mjs`, `ai033-touch2.mjs`, plus `.tmp/ai033-reg.mjs` (copy of `ai023-pt-lean2.mjs`). Evidence in `unity/Logs/ai033-replay/` (`run-mouse.json`, `def-mouse.json`, `touch-run*.json`, `regression-412x915.json`, PNGs). Zero page or console errors in every run. State read through `readWebMatch` (snapshots about every 20 ticks, ticks +-20); orders read from `AI023_ORDER` / `AI023_REJECT` console logs.

| # | Scenario | Expected | Actual | Status |
|---|---|---|---|---|
| 1a | HUD controls >= 48 px | every control >= 48 px | Pixel column scan: all three button rows are 48 px tall at 420 x 740 (row 3: y 657-704) and at 412 x 915 (row 3: y 851-898; row 1 y 747-795). Narrowest button (GOLD) about 62 px wide. All controls >= 48 px at both sizes | Pass (emulated, CSS px) |
| 1b | HUD text >= 14 px | >= 14 px | Source-only: every HUD style is `fontSize` 14 or more (title 16) in layout units, multiplied by `scale = min(w/420, h/740)`. At 420 wide that is 14.0 px; at 412 x 915 scale is 0.981, so rendered text is about 13.7 px (2% under). Not measurable from pixels | Source-only. Low note, see finding 3 |
| 1c | Selected-unit panel | name, HP, order, no clip | Footman "FOOTMAN HP 96 / 96 / Move|Idle|Stop", Peasant "PEASANT HP 55 / 55 / Gather", HP bar below, no clipping, at both sizes (`touch-2`, `touch-8`, `run-1`). Longer states (carry text, Barracks panel) not exercised | Pass for Footman and Peasant |
| 2 | STOP in orders row; no strikes until a new order; new order restores | as stated | STOP is in row 1 (red). Mouse, Footman #6 striking the Orc Great Hall (#7): STOP at tick 431 (`AI023_ORDER order=Stop`), HQ 1380 at tick 440 and 1380 at tick 640 (200 ticks, 0 strikes, unit Stop at (29,13), HP 84). Then tapped the HQ: `AI023_ORDER order=Attack x=30 y=13 target=7` at tick 649, HQ 1370 at tick 660, strikes continued. **Restore now verified, n=1.** Touch: Move then STOP gave `order=Stop`, unit stayed at (6,17) with order Stop 1.5 s later | Pass (mouse n=1, touch STOP n=1) |
| 3 | Tap outside the map | Toast "Outside the map. Tap the land.", no order | Camera panned so the void is on screen (grey area left of the cliff). With a Footman selected, mouse 6 of 6 taps and touch 3 of 3 taps: `AI023_REJECT reason=Outside the map. Tap the land.`, red toast pill above the bottom panel, top notice repeats it, unit target and order unchanged. Contrast: taps on the dark fog areas are valid Move orders (fog is not void). Note: in the unpanned view the grey strip left of the map is still a map cell ("That ground is blocked. Tap open land."), only the area beyond the cliff is void | Pass (mouse 6/6, touch 3/3) |
| 4 | Defeat, reload | Only outcome and NEW | Idle base: Defeat headquarters at tick 2794 (same as 4181). After same-origin reload: tick 2794, outcome Defeat, notice "Defeat. Headquarters destroyed. Tap NEW to start another match.", bottom row is NEW only, no RESUME, no PAUSE/SAVE. Also checked Victory (see below). Orders row still shows (inert) | Pass, n=1 Defeat, n=1 Victory |
| 5 | Move onto deposit cell | Rejected | Two blocked, non-tree objects reject Move with "That ground is blocked. Tap open land.": the gold-nugget mine at about (2,9) (3 of 3 taps, Footman and Peasant) and the signpost/rock object at (9,18) (3 of 3). Their resource type for the second object is not identified. The tree cluster at about (1-3,17-19) is not blocking: Move accepted onto those cells. Whether the trees are wood deposits is **Unverified** (wood deposit cell not located) | Partly verified; gold pass, wood Unverified |
| 6 | Meadow readability | by eye | See below; screenshots `touch-0`, `run-1`, `t3-7` | Subjective |
| 7 | AI-023 regression (3 reps each, 412 x 915 touch) | 0 orders | onefingerPan, slowPan, pinchOut, pinchIn, pinchStationaryFinger, extraFingerTap, touchcancel, longHold900, hudTopBar, hudSelectionPanel, hudDragUp, hudDragAcross, worldToHudRelease: `orderLog=0`, `rejectLog=0`, `selectLog=0` for every probe (13 x 3 = 39 gestures), ticks advancing, 0 console errors. A 30-tap valid-order check gave 23 single orders, 3 rejects, 4 selects, 0 silent misses, 0 multi. `snapshotTargetsChanged` was true only for hudDragAcross, with zero order logs (earlier valid-order taps still moving units; not an input order) | Pass (emulated touch only) |

### Extra: Victory path (new evidence for AI-036 finding 1)
With the opening Footman #6 alone (no recruits), Move to (24,13) then the last-known HQ at (30,13): first strike tick 300, HP -10 per 12 ticks, STOP at 431 and Attack at 649 (about 220 ticks lost), **Victory headquarters at tick 2294**, before the Orc raid kills the base (2794). After Victory the HUD showed "Victory. Headquarters destroyed. Tap NEW to start another match.", NEW only, and survived reload (tick 2294, Victory). Victory is therefore reachable with the starting Footmen in normal play, n=1. This contradicts the AI-036 expectation that it needs 6+ Footmen; the Gameplay Expert should weigh the balance (a single idle Footman beats the Orc HQ in about 2000 ticks).

### Meadow readability (by eye, subjective)
Human units (blue shield, white), Peasants (brown) and the Orc Grunts (red/green) are distinct at 412 x 915 and 420 x 740. The gold mine and signpost read as resource objects; trees are a dark green mass. The cliff edge is clearly separable from the meadow. There is no visible road or path art in the explored area, so "paths" could not be judged. The grass has a subtle tonal patch pattern (no flat glare). The Art Director owns the verdict. Screenshots: `touch-0-start-412x915.png`, `touch-2-selected-412x915.png`, `run-1-selected-mouse.png`, `t3-7-stop-412x915.png`.

### Findings
1. **Low (feedback), repro 3/3.** After Defeat or Victory (same session and after reload) world and unit taps say "Paused. Tap Resume to select or command." (2 of 3 taps) although there is no RESUME button; only the third says "Match ended. Tap NEW to start another match." Suggest the terminal state always uses the NEW message.
2. **Low (UX), repro 1/1.** After a terminal outcome the full orders row (GOLD..STOP, BARRACKS..CANCEL) is still drawn. It is inert, but it competes with the NEW-only intent.
3. **Low (spec), source-only.** HUD font is 14 layout units times `min(w/420, h/740)`, so at 412 wide it renders about 13.7 px. Device px depend on layout scale; confirm the intent (14 layout vs 14 CSS px) with the Architect. Controls stay at 48 px.

### Pending / unverified
Physical Pixel 3 (touch, 48 dp at DPR 2.75, safe-area insets: Web reports the full screen), frame time and thermal; Android emulator; wood-deposit Move rejection (cell not located); selection panel with carry text and a Barracks; Move rejection of rock cells re-test; fog edge behaviour at the map border; AI-029 group passage is not in this build; exact font px (source-only); touch-to-feedback latency (not measured).

**Exact next action:** Coder to decide findings 1-3 (terminal message and inert orders row); Art Director to give the meadow verdict from the attached screenshots; Architect to note STOP restore and terminal NEW-only as "emulated pass, device Pending" for 4182; re-run `ai033-touch2.mjs` and `ai033-run.mjs` on the combined AI-029 + AI-033 Web build once it exists. Proposed follow-ups: AI-033a terminal-state messages and hiding the orders row, AI-033b font px policy at non-420 widths, AI-033c wood-deposit rejection test with a located cell. Port 4182 left running; no background processes of mine remain.

## 2026-12-04 AI-029/AI-065 replay on frozen candidate 4183 (Playtester, AI-016)

**Build:** `http://127.0.0.1:4183/` (AI-064, AI-027, AI-033, AI-029 phase 2; source in worktree `.tmp/ai029b-unity-20261204`, not on the branch). `Web.wasm.gz` SHA-256 `93750454BC14DA72A702EF23FB9DDA0C446ADEFCE2AE3A6F75C4E67A4633EF6E`, verified against `.tmp/ai029b-unity-20261204/unity/Builds/Web/Build/Web.wasm.gz`. Server and build untouched.
**Environment:** Windows 10.0.19045, Playwright Chromium 159.0.8154.6 headless, DPR 1, fresh context per run, normal input only (no fixtures, no save edits). Gameplay speed was about 20 ticks per second.
**Layers (never merged):** (M) Unity Web desktop, mouse, 420 x 740. (T) Unity Web emulated mobile, 412 x 915, `hasTouch`, `isMobile`, Pixel 7 user agent, raw CDP `Input.dispatchTouchEvent`. Nothing here is physical Pixel 3 or Android. Frame time and memory were not measured (headless, not a performance layer).
**Script note:** "Checkpoint 4 (Playtester script)" is not in `ai-029-group-passage.md` on the branch (it ends at Checkpoint 2) or in the worktree copy (ends at Checkpoint 3). I ran the seven steps as briefed. Say so if a different Checkpoint 4 exists.
**Drivers and evidence:** `unity/Logs/ai029b-replay/drivers/` (`ai029r-lib.mjs`, `-g.mjs`, `-line.mjs`, `-touch.mjs`, `-raid.mjs`, `-scan2.mjs`; adapted from `.tmp/ai036-*.mjs` and `ai033-reg.mjs`). JSON: `g-mouse.json`, `lineA.json`, `lineA2.json`, `lineB.json`, `touch-g.json`, `raid-watch.json`, `prev/lineA2-run1-stall.json`. Screenshots in the same folder. HUD recalibrated from `cal-420x740.png` and `cal-touch.png`: orders row, group row (SELECT ARMY, RETREAT), build row, system row; minimap at x 321-410, y 453-492.

### AI-029 steps 1-7

| # | Step | Expected | Actual | Layer | Status |
|---|---|---|---|---|---|
| 1a | RETREAT with nothing selected (tick 40) | rejected `empty` | `AI029_GROUP_ORDER reason=empty units=0 order=Retreat`, toast "Select a unit first.", no state change. 1/1 | M | Pass, actual-played |
| 1b | SELECT ARMY with 5 Footmen (tick 771) | group of 5 | `AI029_GROUP_SELECT units=5`; panel "ARMY 11 UNITS / Tap ground: group move" seen with 11 (`lineA2-raid-in-view.png`). Button label follows the count (2, 6, 12 seen). Also 2 on touch. | M, T | Pass |
| 2 | Group Move through the passage, distinct end cells (5 Footmen, tick 926, from (14-16,13-15) to (24,14)) | all 5 arrive on 5 different cells | Slots (24,15) (24,14) (24,13) (23,14) (25,14), all distinct, `reason=ok units=5`. Also (16,14) slots (14,14) (16,14) (15,13) (15,15) (15,14) arrived in 94 ticks. Every later group order (5, 7, 11, 13, 14 units) ended on distinct cells. 7+ runs, 0 duplicates. | M | Pass |
| 3a | Redirect mid-passage, forward (tick 966, units at x 18-20 inside/at the exit of columns 17-18) | new distinct slots, no deadlock | New slots (24,16) (23,16) (23,15) (22,16) (23,17), `reason=ok`; all idle on 5 distinct cells at tick 1040 (74 ticks) | M | Pass |
| 3b | Reverse (west order at 1067, east again at 1140 with units at x 14-17 on the west side of the passage) | no deadlock | Group re-routed through the passage, 5 distinct cells at tick 1240 (100 ticks). The reversal was ordered when the units had already left the passage to the west, so it is a weaker test than 3a. | M | Pass (weak) |
| 4 | RETREAT from (22-24,12-14) at tick 1267 | all go home to distinct cells | `reason=ok units=5 order=Retreat`; targets (4,13) (5,12) (6,13) (5,14) (4,12); all idle there at tick 1460 (193 ticks). Also RETREAT by touch: `units=2 ok`. | M, T | Pass |
| 5a | Blocked destination, group tap on the gold-mine cell (2,9) | reject, no state change | `reason=blocked_destination`, toast "That ground is blocked. Tap open land."; targets unchanged. 1/1 (only one valid blocked tap; taps at (3,17) and (4,18) hit a Peasant instead, see finding 3). | M | Pass, n=1 |
| 5b | Empty rejection | see 1a | Pass | M | Pass |
| 6a | Gestures with a group selected, mouse drag pan + wheel zoom | 0 group orders | 0 `AI029_GROUP_ORDER`. 1 rep only. | M | Pass, thin |
| 6b | Gestures with a group of 2 selected, touch, 3 reps each: one-finger pan, slow pan, pinch out, pinch in, pinch with stationary finger, extra-finger tap, touchcancel, 900 ms hold, top-bar tap, world drag released over RETREAT, world drag released over SELECT ARMY, HUD drag away from RETREAT | 0 group orders | 12 probes x 3 reps (36 gestures): 0 group orders, 0 `AI023_ORDER`, targets unchanged, ticks advancing. Pans and pinches changed the view; tap-like probes did not. Then one clean tap: first tap landed outside the map ("Outside the map. Tap the land.", no order), second tap produced exactly 1 `AI029_GROUP_ORDER reason=ok units=2`. | T | Pass |
| 7 | Controls on screen at 412 x 915 | group row visible, >= 48 | Pixel column scan: orders row y 696-743, group row y 747-794, build row y 799-846, system row y 851-898, each 48 px tall, bottom bezel y 912-914, all inside the viewport. SELECT ARMY about x 8-260, RETREAT about x 265-404, both text-labelled (RETREAT is also red). At DPR 1, 48 px; real dp on a Pixel 3 (DPR 2.75) is Pending. | T | Pass (emulated) |
| A29-06 | Slots split across the ridge | watch | Not observed in 9 group orders: every slot set lay on one side of the destination. No order targeted a cell next to the ridge columns 17-18, so the risky case itself is Unverified. | M | Unverified |

### AI-065 Line A (Farm and defend, then group push), Unity Web desktop mouse 420 x 740

Both runs used a Farm built at tick about 253, 4 Footmen queued (spawns 440-920, 6 total), group select for every order.

| Run | Variant | Result |
|---|---|---|
| A1 | As scripted: 6 Footmen, no replacements | **Defeat at tick 3960** (Human HQ lost). Raiders at x <= 19 from tick 1700 (pair launched 1620). Defended with 5 of 6 alive, two at 12 and 24 HP of 96. The push at 2340 met a refilled Orc pair plus the guard and lost all 6. Orc HQ stayed 1500 HP. |
| A2 | Same opening plus continuous recruiting from tick 920 (15 Footmen in total by 2300, Farm cap 20) | **Victory at tick 3031**. Footmen lost 3 of 15 (12 alive), Town Hall 1500 / 1500, Orc HQ killed in 211 ticks (2820 to 3031) with 12 attackers. Defense of both raid waves cost 0 Footmen; the 3 losses came in the push (Grunt pairs refilled twice while staging). |

Pass criteria: Victory by tick 3000 **not met (31 ticks over)**, at most 3 lost **met (3)**, Town Hall >= 1200 **met (1500)**. The push order was issued at tick 2332 against the script's 2250 (my loop waits for no raiders within x 20); about 80 ticks of that is driver latency, so the gap is within play noise, but the strict criterion is a miss and A1, the literal script (6 Footmen), is a Defeat. Orders after the result: group select said "Match ended. Tap NEW to start another match.", ground tap said "Paused. Tap Resume to select or command." (the AI-033 finding 1 wording), TRAIN and MOVE were silent, no tick or population change. Reload: same-origin reload shows tick 3031 outcome Victory "Victory. Headquarters destroyed. Tap NEW to start another match." (`lineA2-after-reload.png`); the system row shows NEW only, the orders row is still drawn (AI-033 finding 2, 3rd repeat). Classification: actual-played, n=1 Victory (A2), n=1 Defeat (A1). A run with the 15-Footman reserve is not what Line A prescribes; the Expert decides whether the prescribed 6 is the intended opening.

### AI-065 Line B (early 7-Footman push, no Farm), mouse

- 7 Footmen are not ready at tick 750 as modelled but at **tick 1040** (recruit orders 340, 480, 600, 800, 920; each waits for 75 gold, the income, not the 95-tick queue, is the limit). Group Move to (16,13) at 1062, to (23,14) at 1186, staged 1260.
- **Victory at tick 2066.** Footmen lost 1 of 7 (6 alive, one at 12 HP). Orc HQ fell in about 270 ticks (1800 to 2066). Town Hall 1500.
- **No reserve Grunt left the barracks.** Grunts #14 and #15 stayed Idle at (26,8) and (25,9) until my Footmen reached and killed them there (ticks 1260-1520); no Grunt had a Raid order or an x below 25 for the whole run. The guard #11 stayed at (27,12). Replacements #21, #22 and #25 spawned as Guards at 1460, 1560, 2000. No raid launched (first raid would have been about 1620).
- **C1 decision rule (Victory before 1600 with at least 5 alive): not met as played** (2066, 6 alive). My driver killed Grunts first (about 420 ticks, 1260-1680) as the script says; an HQ-first push was not tried, so a sub-1600 victory is neither shown nor excluded. The play does confirm that idle reserve Grunts do not respond to an intruder. Decision stays with the RTS Gameplay Expert.

### Gold per tick (one worker, Peasant #2, 0.0 other gold workers)

Steady state 30 gold per delivery every 60 ticks (deliveries at 420, 480, 540, 600, 680 on `lineA.json`) = **0.50 gold/tick**, matching the AI-065 estimate. Whole-run average, tick 0-1600, sum of positive bank steps 630 gold (21 deliveries): **0.39 gold/tick** (0.43 from the first delivery at tick 120). Resolution 20 ticks.

### KA-03 hand-in: Orc raid visible in the normal match

Orc pair (Grunts #13 and #14) got `Raid` at tick 1620 from (24,10-11), walked the passage in fog (visibility 0 at every sampled tick from 1620 to 1740), and first became visible (visibility 2) at tick 1760 at x 11-12 beside the Town Hall; first blows at tick 1780. Red Grunts and the Human units are clearly distinct in `raid-visible-0-t1760.png`, and a red dot shows on the minimap. Visible in a normal match: **yes, 1 of 1 watched; 3 of 3 runs saw raiders** (`lineA2` raid-in-view tick 1780). Warning time before contact is about 20-40 ticks (1-2 s): the raid is seen only when it arrives. Subjective, for the Expert.

### Findings

1. **Medium (balance, for the Expert), n=1 each.** Line A as scripted (6 Footmen) was Defeat at 3960. Only the 15-Footman variant won, at 3031 (31 over the 3000 criterion). The 10-population cap is not the limit (Farm gives 20) but gold and the 95-tick serial queue are. Repro `.tmp/ai029r-line.mjs A` and `A more`.
2. **Low-medium (UX), repro 1/1.** With 13 to 15 Footmen idle in the staging area, a group ground tap that lands within about a unit of a Footman selects that Footman (group dropped, order not sent, no notice). It cost a 2000-tick stall in a run (`prev/lineA2-run1-stall.json`: all Footmen idle while Orc pairs wore them down). It is the intended tap-select rule, but a crowded staging area makes it easy to hit. Same for taps (3,17) and (4,18) in step 5, which selected and moved Peasant #3.
3. **Low, repro 3/3 (3 end states).** After Victory the ground tap still says "Paused. Tap Resume..." and the orders row is still drawn (AI-033 findings 1 and 2 persist on 4183).

### Pending / unverified

Physical Pixel 3 (touch, DPR 2.75 dp sizes, safe-area, lifecycle, thermal), Android emulator, frame-time p50/p95/p99 and memory, A29-03 (Gather, Attack or Build source order replaced by a group Move), A29-06 for slots next to the ridge, group blocked-destination by touch, group Move by emulated touch through the passage (touch run used 2 Footmen and one tap), a rerun of Line A at 6 Footmen with better dispatch, HQ-first Line B, Line A n>1.

**Exact next action:** RTS Gameplay Expert to decide whether Line A's 3000-tick criterion applies to the 6-Footman opening or the recruit-continuously play (AI-052 openings), and whether Line B at 2066 closes C1; Coder (AI-066 queue) to consider a notice when a group tap selects a unit, and the terminal message. The AI-029 cherry-pick stays pending user approval.


## 2026-12-04 AI-067 / AI-066 acceptance (Unity Web desktop, 4185)

**Layer:** Unity Web desktop, Playwright Chromium 159.0.8154.6 headless, Windows 10.0.19045, DPR 1, mouse input (not touch), fresh context per run. Build: branch `807f1eb` + `3b02b8e` on port 4185; `Web.wasm.gz` served SHA-256 begins `5F6FB1A7...` (first 16 hex `5f6fb1a748c99684`, matches the frozen record). Viewports 420 x 740 and 412 x 915; canvas rect is exactly the viewport (0,0,W,H) with scrollWidth/Height equal to the viewport (no page chrome). Driver `.tmp/ai067-accept.mjs` and `.tmp/ai067-accept2.mjs`; screenshots in `unity/Logs/ai067-accept/` (`<size>-worker-selected`, `-footman-selected`, `-reject-tree`, `-group-*`, `-terminal-*`). Camera at the initial opening view; no saves or fixtures touched. Each check n=1 per size.

| Check | Expected | Actual 420x740 | Actual 412x915 | Class |
|---|---|---|---|---|
| Terminal tap text | After Defeat a ground tap says "Match ended. Tap NEW" | Defeat tick 2806; `AI023_REJECT reason=Match ended. Tap NEW to start another match.` | Same, tick 2806 | Pass, actual-played |
| Terminal row hiding | Order row and group row hidden | Panel shows only BARRACKS/FARM/TRAIN/CANCEL and NEW; GOLD..STOP, SELECT ARMY/RETREAT, PAUSE/SAVE gone. Taps on barracks, train, gold and army produced no order logs | Same | Pass, actual-played. Build row stays visible but inert; confirm that is intended |
| Group tap near Footman | Group Move, group kept | SELECT ARMY (2), then tap beside Footman: `AI029_GROUP_ORDER reason=ok units=2 at=9,14`; tap directly on Footman: `reason=ok units=2 at=8,12`; panel still "ARMY 2 UNITS" | Same (at=9,14 and at=8,12) | Pass, actual-played |
| Wood deposit Move rejected | Rejected with blocked notice | Peasant #3 selected, tap on the tree cluster (cell 2,17): `AI023_REJECT That ground is blocked. Tap open land.`, magenta marker, no order | Same message | Pass, actual-played. The tree cell is identified as wood visually only; no gold or stone cell was tapped |
| Full-viewport, no top-bar crop | Whole top bar visible | "ASH & IRON GOLD WOOD STONE POP" and notice line fully visible, no crop | Same | Pass visually, actual-played |
| Text >= 14 CSS px | >= 14 | Not measurable from the canvas | Not measurable | Source-only: `FirstMatchHud.MinFont = 14f`, styles fontSize 14, fixtures check it. Unverified at runtime |

Captured: worker selected, Footman selected and reject toast at both sizes (selected worker panel shows PEASANT HP 55/55; Footman tap logs `AI023_SELECT unit=6`). Zero page or console errors in all runs.

**Findings (Low):**
1. At 412 x 915 the "TRAIN FOOTMAN" label touches/clips both button edges and "STONE" in the top bar touches its right edge ("TRAIN FOOTMAN" is tight at 420 too). Repro 2/2 on load. Visual only, no order impact.
2. The terminal state hides the orders and group rows but leaves the inert build row (BARRACKS/FARM/TRAIN/CANCEL); taps there give no feedback in the logs (the notice line is the same text). Repro 2/2.
3. The toast on a terminal tap overlays the world and is dim; subjective.

**Pending/unverified:** runtime font size in CSS px, gold and stone deposit rejects (source fixtures only), physical Pixel 3 touch, safe-area insets, performance. Emulated-touch pass was not run in this round.

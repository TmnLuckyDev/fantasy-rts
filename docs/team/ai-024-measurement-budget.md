# AI-024 · Binding measurement budget (GR-04)

**Owner** Game Architect  
**Card** [GR-04](../../ash-iron-opgaveplan/kort/GR-04.md)  
**Dependencies** GR-01 / [AI-019](ai-019-first-match-round.md) (done), [AI-014](ai-014-unity-round-architecture.md) budgets, [AI-005](ai-005-mobile-validation.md) matrix, [AI-006](ai-006-migration-review.md) gate G-05, [measurement plan](../../ash-iron-opgaveplan/MAALEPLAN.md)  
**Status** Done as a decision record. Every number below is a **target** until a physical Pixel 3 run under AI-011 measures it.

## Recommendation

1. Use the tables in section 1 as the only performance, input and readability budget for Ash & Iron Unity work. They supersede the budget tables in AI-014 and AI-019 and the proposed values in `MAALEPLAN.md`. Those documents remain as history.
2. The local AI-014/AI-019 values win where they conflict with the measurement plan, as GR-04 requires. The binding values are frame p95 ≤ 36.7 ms and memory growth ≤ 50 MiB. The plan adds tick stability (±1 %), the three-cycle memory procedure, run validity rules and the S1–S3 tiers.
3. The browser can gate regressions now, as defined in section 2. It cannot gate absolute frame time, memory, thermal behavior, physical touch latency, lifecycle or safe areas. Those stay **Pending Pixel 3** under AI-011.
4. The next implementation step is the proposed AI-025, which adds measurement instrumentation, a release-like Android build, the D20 fixture and one shared analysis script. Without these, Playtester and Reviewer cannot compute identical results from one recording. Start AI-025 after AI-023 hands back `FirstMatchRuntime.cs`, because that file has one writer at a time.

## 1. Binding budget

### 1.1 Fixed test configuration

| Item | Binding value | Source / verified fact |
|---|---|---|
| Device | Google Pixel 3 (`blueline`), Snapdragon 845 / Adreno 630, 4 GB RAM, 1080 × 2160 px, 60 Hz display, density 2.75 (440 dpi bucket). Stock Android 12 / API 31 factory image. Record `ro.build.fingerprint`. A device worse than the reference may stand in but must be labeled. A newer device cannot stand in. | AI-005, AI-011 backlog entry |
| Device state | Airplane mode. Adaptive brightness off at a fixed 50 %. Battery saver off. Default font and display size. Gesture navigation for timing runs, and both navigation modes for readability. Charger unplugged. Battery ≥ 80 % at start. Before every cold run the device sits screen-off for ≥ 10 min at 20–25 °C room temperature and starts at thermal status 0 (`NONE`). No on-device screen recording, "Show taps", GPU overdraw or profiler is attached during acceptance runs. | AI-005 P-section, MAALEPLAN |
| Editor and build | Unity 6000.6.5f1 (`3ff58d469c8a`), built-in renderer, IL2CPP, ARM64, min API 31. **Acceptance timing** uses a non-Development ("release-like") APK with only the AI-025 telemetry enabled. **Diagnosis** uses a Development + Profiler APK from the same SHA. It may never produce a pass. Record the APK SHA-256, source SHA and package ID. | `ProjectVersion.txt`, `FirstMatchBuild.cs` (currently builds a Development APK only), `ProjectSettings.asset` |
| Resolution | Native 1080 × 2160 portrait with resolution scaling disabled (`resolutionScalingMode: 0`). Log `Screen.width/height` at startup. Any render-scale change creates a new graphics profile. | `ProjectSettings.asset` |
| Graphics profile `P3-Default` | Android default quality level index 2 "Medium" (1 pixel light, hard shadows, no MSAA). `Application.targetFrameRate = 30`. The Unity default Android graphics-API order is used. Log `SystemInfo.graphicsDeviceType`, the quality name, `vSyncCount` and the Optimized Frame Pacing setting. Changing any of these creates a new profile. | `QualitySettings.asset` `m_PerPlatformDefaultQuality Android: 2`, `FirstMatchRuntime.cs:63` |
| Simulation | Fixed 20 Hz tick (`Step = 0.05 s`), wall-clock accumulator clamped to 0.2 s per frame. The simulation contains no random source, so the **seed** is the candidate source SHA plus the frozen spawn table and order script. Autosave runs every 20 ticks on the main thread and counts inside the frame budget. | `FirstMatchRuntime.cs:34,142–143,215`. A repo search found no `Random` or seed in `Assets/AshAndIron` |
| Camera | Default gameplay view: position (5, 28, 2.1), orthographic size 12.8, tilt 68°. Camera pans only where the script calls for it. Zoom stays at default. | `FirstMatchRuntime.cs` `BuildWorld`, AI-016 |
| Scene M1 – normal match | `FirstMatch` scene on `first-land`. Starts after `pm clear` or a fresh install with a NEW match. Uses the order script frozen under GR-02/AI-016 (see section 3), which contains the 30-attempt touch set in 1.4. | AI-016 session sheet |
| Scene D20 – dense passage | The AI-014 fixture uses 20 Human and 20 Orc melee units converging on the four-cell passage. A developer-only entry runs it through the ordinary tick, fog, combat and render paths, isolated from the player path and the AI-009 fixtures. It reissues convergence on a fixed tick schedule, so density holds for 300 s. It is valid only while ≥ 20 units are visible and ≥ 10 are engaged. AI-025 builds it. | AI-014, AI-019 |
| Scenes S1 / S2 / S3 | Load scene in the separate skirmish ruleset with 32 v 32, 64 v 64 and 100 v 100 active combat units, including heroes. Validity thresholds are ≥ 32/16, ≥ 64/32 and ≥ 100/60 visible/engaged. SL-01 builds them. | MAALEPLAN |
| Definitions | **Active** is a living, commandable soldier or hero in the simulation. **Visible** means visible under fog and inside the camera frustum. **Engaged** means the unit performed or is performing a valid attack during the last 20 ticks. Buildings, projectiles and workers are counted separately. | MAALEPLAN |
| Frame source (device) | Perfetto system trace with the `android.surfaceflinger.frametimeline` data source (Android 12+), app layer only, plus `linux.process_stats`. No other heavy data sources run in acceptance runs. In-app frame intervals are diagnostic only. | AI-014 asked for SurfaceFlinger or system trace |
| Markers | The AI-025 telemetry writes markers stamped with `SystemClock.elapsedRealtimeNanos()`, the same clock as Perfetto, and the current tick. Markers are `LAUNCH`, `MATCH_READY`, `WINDOW_START`, `WINDOW_END`, `PAUSE`, `RESUME`, `BACKGROUND`, `FOREGROUND`, `LOAD_START`, `LOAD_END`, `CYCLE_END`, `OUTCOME` and `ABILITY_FIRST`. Telemetry may emit at most one counts line (alive/visible/engaged/tick) per simulated second. Output is buffered and has no per-frame `Debug.Log`. | New. Required for identical computation |

### 1.2 Pass thresholds

| Metric | Threshold (target until measured on Pixel 3) | Scope |
|---|---|---|
| Frame time p50 | ≤ 33.4 ms | Each gated window |
| Frame time p95 | **≤ 36.7 ms** | Each gated window |
| Frame time p99 | ≤ 50.0 ms | Each gated window |
| Worst frame | ≤ 100.0 ms, including the first ability cast and autosaves | Each gated window |
| Simulation tick stability | Over an active window of T seconds, the completed ticks ΔTick satisfy \|ΔTick − 20T\| ≤ max(⌊0.2T⌋, 2). For 300 s that is **5,940–6,060**. Each consecutive full 60 s sub-window must also hold **1,188–1,212** to catch growing lag. Pause holds the tick exactly: ΔTick = 0 between `PAUSE` and `RESUME`. | Same runs as the frame time |
| Touch to feedback | p95 ≤ 100 ms over the 30 intended valid taps, so at least 29 of 30 must be ≤ 100 ms. Order execution tick is recorded separately and does not gate. | RUN-TOUCH |
| Unintended orders | **0** unintended world orders across the full gesture set. Each of the 30 intended taps produces exactly one visible acknowledgment (accepted, or rejected with a reason). | RUN-TOUCH |
| Memory peak | Every sampled app TOTAL PSS ≤ **400 MiB** | RUN-COLD and RUN-WARM |
| Memory growth | PSS(C3) − PSS(C0) ≤ **50 MiB** at `CYCLE_END` | RUN-WARM |
| Stability | No crash, ANR, OS or LMK kill, or loss of control. Loss of control means a valid tap without acknowledgment for > 1 s. | All runs |
| Sustained (thermal) | The **final 300 s** dense window of RUN-WARM passes every frame-time and tick threshold above. Thermal status is recorded and not gated separately. Reaching ≥ 3 (`SEVERE`) is filed as a finding. | RUN-WARM |
| Readability | Essential text ≥ 14 sp equivalent, measured as px / 2.75 on a 1080 × 2160 capture. Text contrast ≥ 4.5:1 (WCAG relative luminance) against the median background pixel behind the glyphs. Frequent HUD hit regions ≥ 48 × 48 dp with ≥ 8 dp gaps. No clipped amounts, actions or progress labels. Controls stay clear of the cutout and system bars in both navigation modes. In grayscale captures from M1 and D20 at default zoom, **3 of 3** testers name both teams, the selection, the passage and the fog states without prompting. From S-tiers with heroes onward, they also name the own hero, a threatening effect and the selected group. The Art Director gives the verdict. | RUN-READ |
| Startup, resume, save, battery (G-05) | **Record only, not gating yet.** Proposed targets are `LAUNCH`→`MATCH_READY` ≤ 10 s cold, `FOREGROUND`→first acknowledged input ≤ 2 s, and battery drain ≤ 10 % per 20 min. Save hitches are already gated through the worst frame. Numbers become binding after the first AI-011 baseline. | All runs |

### 1.3 Reconciliation of existing numbers

| Metric | AI-014 / AI-019 | MAALEPLAN | Binding | Why |
|---|---|---|---|---|
| p95 | ≤ 36.7 ms | ≤ 35 ms | **36.7 ms** | GR-04 gives local budgets precedence. On Pixel 3's 60 Hz display, presented intervals are multiples of 16.67 ms, so both values demand the same thing: at least 95 % of frames at the 33.3 ms (30 fps) cadence. After quantization (1.4) no measurement can fall between them. 36.7 ms is kept because it states the 10 % tolerance explicitly. |
| p99 / worst | 50 / 100 ms | 50 / 100 ms | 50 / 100 ms | Same in both. |
| p50 | — | reported, no value | 33.4 ms | G-05 requires a p50 budget. It holds the 30 fps cap. |
| Tick stability | "keep 20 Hz" | 5,940–6,060 per 300 s | ±1 % plus 60 s sub-windows | The only quantified value. The sub-windows catch the "growing lag" the plan asks to investigate. Facts: the accumulator clamps at 0.2 s (`FirstMatchRuntime.cs:142`), so frames > 200 ms silently lose simulated time and this metric detects them. |
| Memory peak | ≤ 400 MiB PSS | absolute cap "from baseline" | **400 MiB** | Gives the absolute cap the plan asks for now and leaves headroom on the 4 GB device. It is revisable after the AI-011 baseline only through a new architect decision. |
| Memory growth | ≤ 50 MiB post-warm-up | ≤ 10 % over 3 identical cycles | **≤ 50 MiB, plan's 3-cycle procedure** | The local value takes precedence. A percentage would punish a lean baseline: at a ~200 MiB baseline, 10 % is 20 MiB, about one step of managed heap growth, and Unity's managed heap does not shrink. The plan's cycle procedure is kept because it makes "comparable workload" precise. |
| Touch latency | p95 ≤ 100 ms | ≥ 95 % of 30 within 100 ms | p95 ≤ 100 ms over 30 | Identical under nearest-rank: rank 29 of 30. |
| Unintended orders | 0 in 30 mixed attempts | 0 in scripted pan/pinch | 0 across the full set in 1.4 | Union of both, plus the AI-023/ST-01 cases (cancelled touch, extra finger, HUD). |
| Dense scene | 20 v 20 passage | S1–S3 tiers | D20 for the first match, S1–S3 for the skirmish | Different rulesets. The first-match proof must not wait for SL-01. |
| Repetitions | cold 5 min + 20 min | 3 comparable repetitions at the highest approved size | 3 × RUN-COLD + 1 × RUN-WARM per approved scene or tier, and **all must pass** | All-pass needs no averaging rule, so two reviewers cannot disagree. |

### 1.4 Computation rules

These rules make the pass/fail mechanical. The AI-025 analysis script implements them. Playtester and Reviewer both run that script on the same raw files and also keep its JSON output.

- **Frame.** One frame is one buffer from the app layer actually presented on the display. Its interval is the difference between consecutive present timestamps (`ts + dur` of the app layer's `actual_frame_timeline_slice` rows, excluding `present_type = 'Dropped Frame'`). A dropped frame therefore lengthens the next interval and is not discarded. The exact SQL is committed with the script. If the first trace shows different column semantics, the Architect amends this rule before any pass is recorded.
- **Gated window.** Intervals whose ending present timestamp lies in [`WINDOW_START`, `WINDOW_END`]. For RUN-COLD, `WINDOW_START` is placed 10 s after the first engaged unit, and the window lasts 300 s of active time. Load, NEW/restart (`LOAD_START`–`LOAD_END`), pause, background and the post-`OUTCOME` screen are outside windows. An interval that spans a `PAUSE`/`RESUME` or `BACKGROUND`/`FOREGROUND` pair is excluded. Nothing else is excluded: autosaves, GC, the first ability cast and camera pans all count.
- **Quantization (device only).** Read the display period P from the trace. On Pixel 3 this is ≈ 16.667 ms. Each interval becomes q = P · round(Δ / P), and thresholds are compared on q. Raw Δ is reported alongside. Sources without vsync alignment (browser, in-app) use Δ rounded to 0.1 ms.
- **Percentiles.** Nearest rank: sort the N values ascending, and p_k = value at rank ⌈k · N / 100⌉. Worst is rank N. A value equal to a threshold passes.
- **Density validity.** A run is **invalid** and must be repeated, rather than failed, if fewer than 80 % of its simulated seconds meet the scene's visible/engaged minimum. Raw counts are always kept, so an army destroyed early cannot produce a good result. A run is also invalid if its start state is wrong (thermal status not 0, charger connected, profiler or recorder attached, a different APK hash).
- **Ticks.** ΔTick is the tick at `WINDOW_END` minus the tick at `WINDOW_START`. T is the difference between the BOOTTIME stamps of those markers, minus paused time. Gated windows contain no pause. Sub-windows are consecutive 60 s slices from `WINDOW_START`, and a trailing partial slice is ignored.
- **Runs.**
  - **RUN-COLD:** cold launch, then a 300 s D20 (or S-tier) window, three repetitions with a ≥ 10 min cooldown back to thermal status 0. PSS is sampled once just after `WINDOW_END`.
  - **RUN-WARM:** ≥ 20 min. Cycle C0 is warm-up. Cycles C1–C3 and later are identical: load D20, run 240 s dense, press Home for 30 s, resume for 30 s, then `CYCLE_END`. PSS (`adb shell dumpsys meminfo <package>` TOTAL PSS, KB / 1024) is sampled at every `CYCLE_END` and every 120 s. The final 300 s window has no `dumpsys` sampling inside it, and its PSS sample is taken just after it. Thermal status (`dumpsys thermalservice`) and battery level are logged every 120 s.
  - **RUN-TOUCH:** M1 with a physical finger, filmed by an external camera at ≥ 240 fps. Latency per tap is the first video frame showing the feedback minus the first video frame of glass contact. The stated uncertainty is ±1 camera frame plus one display period. Point estimates decide. A tap that the video shows landed outside its target is repeated and logged, not scored.
  - **RUN-READ:** captures from M1 and D20 in both navigation modes.
- **Gesture set.** There are 30 intended valid taps: 6 unit selections, 6 ground moves, 6 gather or resource targets, 6 attacks on a visible enemy or a hidden-target attempt whose expected result is a rejection acknowledgment, and 6 HUD actions. The noise gestures are 10 pans, 6 pinches, 4 cancelled touches, 4 extra-finger touches and 4 HUD taps over world space. An **unintended order** is any world-order intent, accepted or rejected, in the telemetry intent log that has no matching scripted intended tap. The exact script is frozen under GR-02 before the run.
- **Tiers.** The approved battle size is the largest S-tier where all three RUN-COLD repetitions and one RUN-WARM pass. Smaller tiers are used to find the limit.

### 1.5 Raw evidence to retain per run

Retain the APK SHA-256, source SHA, `ro.build.fingerprint`, the startup log (graphics API, quality, resolution, frame pacing), start battery, thermal status and room temperature, the Perfetto trace, the telemetry marker and count log, the `dumpsys` outputs, the intent log, the touch video for touch runs, the analysis-script version and its JSON output. Use a separate run with identical content for profiler sessions and video. MAALEPLAN rule: heavy capture stays out of timing acceptance.

## 2. Evidence layers: what the browser may gate now

No physical device or emulator is attached, and AI-011 is Blocked. Every result carries one of the AI-016 labels: **Phaser browser reference**, **Unity Web desktop**, **Unity Web emulated mobile viewport**, **Editor/batch**, **Android emulator (smoke only)** or **physical Pixel 3 (acceptance)**. A result never moves to a stronger layer.

### Browser configuration (binding for browser gates)

- **B-REF** is the AI-016/AI-022 harness: Playwright Chromium 159.0.8154.6 on Windows 10.0.19045, viewport 420 × 740 at DPR 1, a fresh context and touch enabled. Use it for all A/B regression comparisons, which keeps the existing `68635e5` and `d264ea7` baselines comparable.
- **B-P3** is a 393 × 786 viewport at DPR 2.75, touch-enabled and Pixel 3-equivalent in dp. Use it only for provisional layout, readability and hit-target checks.
- For every browser result, record the WebGL renderer string (`WEBGL_debug_renderer_info`, including whether it is SwiftShader), the host CPU and GPU, the power plan and that no other heavy process was running. Baseline and candidate run interleaved on the same host (A B A B A B).

### May gate now (a failure blocks the candidate; a pass is labeled browser-only)

| Gate | Rule |
|---|---|
| Determinism and rules | Editor/batch fixtures (`FirstMatchFixtureVerifier`) stay green. The same order log gives the same tick-stamped outcome. |
| Tick stability | The section 1.2 rule over ≥ 60 s active in B-REF, with the tab in the foreground. A failure is a real defect, either in the pacing logic or from a frame over 200 ms. A pass does not certify the device. |
| Pause / resume tick hold | ΔTick = 0 while paused, and the tick advances after Resume. This is already practiced in AI-016 and AI-022. |
| Unintended orders (logic) | The section 1.4 gesture set, delivered as CDP touch events including two-finger pinch and an extra finger, gives 0 unintended world orders and 30/30 single acknowledgments. This gates the arbitration logic. Physical-finger behavior stays pending. |
| Relative frame regression | Engine frame intervals come from the AI-025 in-build logger, or from a CDP performance trace until then. The median of 3 candidate runs must have p95 and p99 each ≤ 1.10 × the baseline median of 3, on the same scene, window, host and harness. Worst frame is informative only. |
| Relative input latency | From tap complete to the first captured frame with acknowledgment, the candidate median must be ≤ the baseline median + 33.4 ms (one 30 fps frame). The browser has no absolute 100 ms gate. AI-022 measured 112.7 ms to first *motion*, which is a different event from acknowledgment. |
| Feature-specific cadence | AI-022-style rendered-centroid comparisons (holds, maximum step) for a named presentation change, using the identical route. |
| Provisional readability | At B-P3: text size in dp, contrast, clipping and hit regions per section 1.2, measured as canvas px / DPR. The label is "provisional". Safe areas and navigation modes stay pending. |

### Cannot gate in the browser, pending Pixel 3 (AI-011, later SL-06)

Absolute frame time p50/p95/p99/worst, device tick stability, physical touch latency and physical-finger unintended orders, PSS peak and growth, thermal and sustained behavior, battery, startup and resume time, Android lifecycle (P-04), safe areas and cutout, navigation modes, and device-capture tester recognition. Browser and WebAssembly heap numbers are not reported as memory evidence. **Emulator** results can pass install, launch and functional lifecycle smoke checks (E-01–E-03). They never pass a performance, touch or thermal row. The **Editor Profiler** locates costs (SL-02) and never produces a pass.

## 3. Proposed card-to-ID mapping (for the coordinator)

These mappings already exist and are unchanged: GR-01→AI-019, GR-03→AI-021, KA-01/KA-02→AI-004, ST-02 movement→AI-022, ST-01→AI-023, GR-04→AI-024.

**Proposal.** Only cards that are ready or nearly ready get an ID. Model per the [README "Model choice"](README.md): Sonnet medium by default, and Opus for determinism or tick order, save migration, cross-system work or a decision that later assignments depend on.

| Proposed ID | Card | Owner | Dependencies | Readiness | Model / effort | Acceptance check |
|---|---|---|---|---|---|---|
| AI-016 (existing) | GR-02 repeatable test match | Game Playtester | GR-01 | Ready. The AI-016 session sheet already covers most of it. | Sonnet / medium | M1 order script with the 30-tap and noise gesture set frozen. A second agent reproduces the same start twice. |
| **AI-025** | GR-04 follow-up (no card): measurement instrumentation | Game Coder | AI-024. AI-023 must hand back `FirstMatchRuntime.cs` first. | Ready after AI-023 | Sonnet / medium. Escalate to Opus if it touches tick order. | Release-like Android build entry. BOOTTIME marker, tick and count telemetry, buffered. Intent log. D20 fixture isolated from the player path. `unity/scripts/` analysis script that implements 1.4 and passes a hand-computed fixture checked by the Reviewer. Web build exposes the same telemetry. AI-009 fixtures stay green. |
| **AI-026** | AR-01 original readable form language | Game Art Director | GR-01, AI-020 evidence | Ready | Opus / medium (AR-02–05 and SL-04 depend on it) | One-page spec with worker, soldier, hero and HQ silhouettes for both sides, plus materials. One rule each for terrain contrast, team marking, selection and threat. Grayscale check. Asset provenance register. |
| **AI-027** | KA-03 Orc economy and first wave | Game Coder | KA-02 (AI-004) | Nearly ready | Sonnet / medium. Escalate to Opus if the AI cadence or tick order changes. | AI-009 timing and route. Decisions limited to own fog and economy. The hidden-target variant leaks nothing. |
| **AI-028** | KA-04 exact save and resume mid-work | Game Coder | KA-02 (AI-004) | Nearly ready. Save and recovery fixtures exist. | Opus / high (save format, determinism) | Saved and uninterrupted runs match under the same orders. Pause and background add 0 ticks. Corrupt newest file is recovered. Terminal outcome persists. Old save generations load. |
| **AI-029** | ST-03 group through the passage | Game Coder | AI-023 (ST-01), KA-02 | Nearly ready | Opus / medium (deterministic movement rules) | 6 units through the passage 3 times, including the last unit. Redirect and retreat replace the order. Blocked destination gets feedback. Terrain, fog and radius rules still pass. |
| **AI-030** | ST-02 remainder: camera glide and two refresh rates | Game Coder | AI-023, AI-024, AI-025 for measurement | Nearly ready | Sonnet / medium | Slow pan without snap-back on release, zoom limit or pause. The same order log at two display rates gives identical ticks and outcomes. B-REF relative frame gate. |
| **AI-031** | SL-01 reproducible load test S1–S3 | Game Coder | AI-024, AI-025, KA-02 | Nearly ready | Opus / high (separate skirmish ruleset entry, cross-system) | The same seed starts 32/64/100 per side. March, passage, clash, pan and new group order. Counts, ticks, frames and markers logged. Isolated from player progression. |
| **AI-032** | HE-01 hero roles and counterplay | RTS Gameplay Expert | GR-03 (AI-021) | Ready (P1, docs-only, can run in parallel) | Opus / medium (HE-02–08 depend on it) | Strength, weakness, active, passive and a "better order" case for each hero, tied to `heroes.ts` and its tests. One scenario per hero plus one enemy-reaction scenario. |

Not mapped yet because their prerequisites are open: KA-05, ST-04, ST-05, HE-02–HE-08, AR-02–AR-05, TA-01–TA-03, SL-02–SL-07 and UD-01–UD-05. SL-06 will be the Pixel 3 large-battle run under this budget. AI-011 remains the first-match Pixel 3 acceptance.

**Suggested order:** finish AI-023, then AI-025, then AI-027/AI-028 in parallel with AI-029 (one writer on `FirstMatchRuntime.cs` at a time; the rest run in worktrees), then AI-030 and AI-031. AI-026 and AI-032 are docs-only and can run at any time.

## 4. Open decisions

- **Pixel 3 availability.** Every row in section 1.2 remains a target until it exists. If the user changes the reference device, the configuration and the 60 Hz quantization in 1.4 must be re-decided. The thresholds can stay.
- **Frame-timeline SQL.** Confirm the column semantics on the first real trace (1.4). The Architect amends this report before any pass.
- **Thermal.** Status is recorded but not gated. Revisit if the warm window passes while `SEVERE` is reached.
- **G-05 record-only items** (startup, resume, save duration, battery) become binding after the first AI-011 baseline.
- AI-014 and AI-019 could carry a one-line "superseded by AI-024" note. That edit is left to their owner or the coordinator.

## Checkpoint

### AI-024 / Game Architect
- Status: Done (decision record; all numbers are targets until measured on Pixel 3)
- Completed: Binding configuration, threshold and computation table; reconciliation of AI-014/AI-019 with MAALEPLAN; browser-gate versus Pixel 3-pending split; proposed card-to-ID mapping AI-025–AI-032.
- Decisions and files changed: Created `docs/team/ai-024-measurement-budget.md` only. Binding values: p50 ≤ 33.4 ms, p95 ≤ 36.7 ms, p99 ≤ 50 ms, worst ≤ 100 ms (vsync-quantized on device), ticks 5,940–6,060 per 300 s plus 1,188–1,212 per 60 s, touch p95 ≤ 100 ms over 30 taps, 0 unintended orders, PSS peak ≤ 400 MiB, growth ≤ 50 MiB over C0→C3, all repetitions must pass.
- Validation and results: Read-only checks of `ProjectVersion.txt` (6000.6.5f1), `QualitySettings.asset` (Android default Medium), `ProjectSettings.asset` (IL2CPP, no resolution scaling, min API 31), `FirstMatchBuild.cs` (Development APK only), and `FirstMatchRuntime.cs` (targetFrameRate 30, 0.05 s step, 0.2 s accumulator clamp, autosave every 20 ticks). No random source was found in `Assets/AshAndIron`. No builds, tests or measurements were run.
- Remaining work or blockers: The AI-011 physical Pixel 3 is not available. No telemetry, release-like build, D20 fixture or analysis script exists yet (proposed AI-025).
- Recommended effort for next assignment: AI-025 Sonnet medium. Architect review of the first real trace: medium.
- Exact next action: The coordinator records AI-025–AI-032 in `backlog.md` and dispatches AI-025 to Game Coder once AI-023 hands back `FirstMatchRuntime.cs`.

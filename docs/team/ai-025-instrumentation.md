# AI-025 · Measurement instrumentation, release-like build and analysis script

**Owner** Game Coder  
**Dependencies** [AI-024](ai-024-measurement-budget.md) (binding budget and computation rules), AI-023 (released `FirstMatchRuntime.cs`)  
**Status** See the latest checkpoint at the end of this file.

## What was built

| Piece | File | Notes |
|---|---|---|
| Telemetry | `unity/Assets/AshAndIron/Runtime/MeasurementTelemetry.cs` | Read-only observer, created only when enabled. Disabled cost is one null check per hook. Buffered, flushed at non-gated moments (`WINDOW_END`, `PAUSE`, `BACKGROUND`, `CYCLE_END`, `OUTCOME`, `LOAD_END`, quit). No per-frame `Debug.Log`. |
| Hooks | `FirstMatchRuntime.cs` | `paused` became a property that emits `PAUSE`/`RESUME`. Hooks in `Start`, `NewMatch`, `Update` (frame interval), end of `Tick` (once-per-second counts), `Strike` (engaged tracking), `CheckResult` (`OUTCOME`), `OnApplicationPause`, `Issue`/`Reject` (intent log). None writes `MatchState`. |
| D20 fixture | `Runtime/FirstMatchDensityFixture.cs` | 20 Human Footmen v 20 Orc Grunts around the four-cell passage (x 17-18, y 11-14). Developer-only entry, no saves, own camera. |
| Release-like build | `Editor/FirstMatchBuild.cs` `BuildAndroidRelease` | Non-Development, IL2CPP ARM64, package `com.ashandiron.unity.firstmatch.release`, only extra define `AI025_TELEMETRY`. Development build unchanged. |
| Analysis | `unity/scripts/analyze-measurement.mjs` | Implements AI-024 1.2 and 1.4. Tests: `node --test unity/scripts/analyze-measurement.test.mjs` with the hand fixture `unity/scripts/fixtures/measurement-hand.log`. |
| Perfetto query | `unity/scripts/perfetto-present-timestamps.sql` | Present timestamps for `--source device`. Unverified until the first real trace (AI-024 section 4). |

## Enabling telemetry and the D20 scene

| Target | Telemetry | D20 |
|---|---|---|
| Release-like APK | always on (`AI025_TELEMETRY`) | file `d20.on` in `persistentDataPath` |
| Any build | file `telemetry.on` in `persistentDataPath` | file `d20.on` |
| Web | `?telemetry=1` | `?d20=1` (implies telemetry and automatic windows) |
| Normal player | off | off |

Commands `start`, `end`, `cycle` open and close windows and write `CYCLE_END`. Web: `unityInstance.SendMessage("Ash & Iron First Match","MeasureCommand","start")`. Android: write one command per line into `telemetry.cmd` in `persistentDataPath` (polled once per second, deleted after reading). In D20 the window opens automatically 200 ticks (10 s) after the first engaged unit and closes after 6,000 ticks, so the tick-stability check measures wall time for exactly 300 simulated seconds.

Output goes to `persistentDataPath/telemetry.log` and to the console (`Debug.Log`, logcat tag Unity or browser console).

## Log grammar

```
AI025 H format=1 unity= platform= debug_build= graphics= quality= vsync= target_fps= screen= dpi= scene=M1|D20 auto_window=
AI025 M NAME mono_ns= boot_ns= tick= [how=|result=]
AI025 C mono_ns= tick= alive_h= alive_o= visible= engaged=          once per simulated second
AI025 F prev_ns= at_ns= tick= us=a,b,c                              frame intervals (microseconds), one line per wall second
AI025 I mono_ns= tick= kind=world|hud accepted=0|1 ...              intent log
```

`mono_ns` is a Stopwatch clock counted from telemetry creation, the same for every record. `boot_ns` is `SystemClock.elapsedRealtimeNanos()` on Android (the Perfetto clock) and -1 elsewhere. Frame `i` of an `F` line ends at `prev_ns + sum(us[0..i]) * 1000`. Markers emitted: `LAUNCH`, `MATCH_READY`, `WINDOW_START`, `WINDOW_END`, `PAUSE`, `RESUME`, `BACKGROUND`, `FOREGROUND`, `LOAD_START`, `LOAD_END`, `CYCLE_END`, `OUTCOME`. `ABILITY_FIRST` is not emitted: the first match has no abilities. Add it with the hero work.

Definitions as AI-024: alive counts living Footmen and Grunts (no heroes exist yet); visible means own unit, or an Orc on a fog cell with visibility 2, and inside the camera viewport; engaged means a `Strike` within the last 20 ticks.

## Decisions and deviations to review

1. **D20 reinforcement.** AI-024 asks the fixture to "reissue convergence on a fixed tick schedule so density holds for 300 s". Reissuing orders alone cannot hold 20 v 20 for 300 s, because melee kills in about half a minute. Once per simulated second the driver also tops each side back up to 20 units at its spawn block, and gives every unit an Attack order on its nearest living enemy (ties: lowest id). This is fixture-only and does not touch the AI-009 rules. Raw counts are still logged, so the 80 % validity rule remains meaningful.
2. **Per-tick logging.** The completed tick is stamped on every marker, every `F` line (wall second) and every `C` line (simulated second). AI-024 caps counts at one line per simulated second, so there is no per-tick line.
3. **Sub-window tick samples.** 60 s sub-windows use the `(at_ns, tick)` of `F` lines (1 s wall cadence), the sample nearest each 60 s boundary, so a slice is 60 s plus or minus about one second. The delta is compared with 20 times the real span, with the tolerance fixed at the nominal 60 s value (12 ticks). This stays inside 1,188-1,212 for a correct run and flags 1,180.
4. **Unintended orders.** The script counts world-order intents and compares them with `--expected-intents N` (the scripted taps). Matching by scripted tap identity needs the GR-02 script, which is not frozen yet.
5. **Not covered by the script** (they need device data not produced by the app): touch-to-feedback latency from video, PSS, thermal, readability. The memory and touch rows keep their AI-024 procedures.

## Using the script

```
node unity/scripts/analyze-measurement.mjs run.log --scene d20 --source browser --label "Unity Web emulated" --json run.json
node unity/scripts/analyze-measurement.mjs run.log --scene d20 --source device --frames presents.txt --period-ms 16.667 --json run.json
```

Exit 0 pass, 1 fail, 2 invalid (repeat the run: density under 80 %, pause or background inside a window, no window) or unusable input.

`unity/scripts/capture-measurement.mjs` records the console output of a Web build in the B-REF harness (it publishes `unityInstance` by rewriting `index.html` in flight, so `--command start@12,end@80` can drive manual windows).

## Checkpoint

### AI-025 / Game Coder (2026-12-04)
- Status: Done for the instrumentation, build entry, fixture and script. Every performance number remains Pending Pixel 3 (AI-011).
- Source SHA: `471a9dd` (instrumentation, fixture, build entry, analysis script, tests); the capture script and this report were committed afterwards and do not affect any build.
- Editor/batch: `AI004_OPENING_FIXTURES_SUCCEEDED` with all 30 prior keys plus `density_fixture=1 density_drive=1 telemetry_format=1`, exit 0, Unity 6000.6.5f1 in `.tmp/ai025-unity-20261204`.
- Web build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6406424`. `Web.wasm.gz` SHA-256 `defe7e0d44c824d83e7e8e8e4e22c0200364bec718be564106ee8ff5062af635`, `Web.data.gz` `b5968faa456e2daf0a10f71619f8973b11dd761df45210cfd9da76ab2d562ba8`. Served on port 4180, then stopped.
- Release-like Android build: `AI025_ANDROID_RELEASE_BUILD_SUCCEEDED path=Builds/Android/AshAndIron-FirstMatch-Release.apk bytes=150650792 package=com.ashandiron.unity.firstmatch.release development=0 telemetry=1`. APK SHA-256 `a262fb1ebf5bd00dd1fb6fe0ff4ed0cdfb9b19c498fa68fff1ce6d8d4d8a3f56` (in the ignored worktree `.tmp/ai025-unity-20261204/unity/Builds/Android/`). Not installed or run: no device or emulator.
- Analysis tests: `node --test unity/scripts/analyze-measurement.test.mjs` 6/6 pass, including the hand-computed fixture (p50 33.3, p95 50.0, p99 100.0, worst 100.0 at N=20; 200 ticks over 10 s; density 8/10). The Reviewer should recompute those numbers from `unity/scripts/fixtures/measurement-hand.log`.
- Real-log run, **Unity Web emulated mobile viewport** (B-REF 420x740 DPR 1 touch, Chromium 159.0.8154.6, Windows 10.0.19045, WebGL renderer ANGLE Vulkan SwiftShader, so no GPU): `http://127.0.0.1:4180/?d20=1`, automatic window at tick 240, 300 s. `node unity/scripts/analyze-measurement.mjs unity/Logs/ai025-d20-run1.log --scene d20` gives a valid window with n=6,320 frames, p50 45.3, p95 64.7, p99 74.0, worst 98.7 ms (fails the frame thresholds, as expected on SwiftShader and not meaningful for the device), 6,000 ticks in 299.945 s (passes, tolerance 59), sub-windows 1,193 / 1,214 / 1,184 / 1,210 ticks over 59.7 / 60.7 / 59.2 / 60.5 s (all pass), density 300/300 seconds at 20/10, verdict FAIL on frame time only. Raw log and JSON: `unity/Logs/ai025-d20-run1.log` and `.json` (ignored directory).
- Not verified: Perfetto SQL, device-clock `boot_ns` and the `telemetry.cmd` path (no device). Disabled-versus-enabled cost was not measured; the enabled path allocates about 1 KB per second. A sub-window slice uses a 1 s-cadence tick sample, so its span is 60 s +/- about 1 s (decision 3). A window slightly under 300 s yields 4 full slices.
- Remaining work: AI-011 physical Pixel 3 runs; the Architect confirms the frame-timeline SQL on the first trace; freeze the GR-02 order script and feed `--expected-intents`; add `ABILITY_FIRST` with heroes; touch-latency and PSS inputs are outside this script.
- Exact next action: the Reviewer recomputes the hand fixture and the Playtester repeats the D20 capture A B A B A B in B-REF against the frozen baseline; the Architect reviews decision 1 (D20 reinforcement).

### AI-047 / Game Coder (2026-12-04)
- Status: Done. Fixes AI-025 review M-1, M-2, L-2 and L-4. Source SHA is the commit that carries this section.
- **M-1.** `MeasurementTelemetry` truncates `telemetry.log` in its constructor (one launch per file) and appends `launch=<utc ticks>` to the `LAUNCH` marker. The analyzer also splits on `LAUNCH` (`splitLaunches`), analyzes the last launch by default (`--launch K`, 1-based, to choose) and notes the launch count in `notes`, `launches` and the `AI025_ANALYSIS` line. Identical `LAUNCH` lines (file plus console copy of one launch) merge into one launch. Logs written before this change have no launch id, so two such launches with equal LAUNCH lines cannot be told apart; the truncation prevents new ones.
- **M-2.** Touch run marker: the `--touch` flag (also `touch: true` in `analyze`). It makes `--expected-intents N` mandatory. `N` must be a non-negative integer; NaN, negative, fractional and empty values are unusable input. Result `intents` now reports `lost` (fewer world orders than scripted taps) and `extra` (more; `unintended` kept as an alias of `extra`) separately; either one fails the intent check. Non-touch captures (D20) do not need the count.
- **L-2.** Exit 2 with `AI025_ANALYSIS UNUSABLE_INPUT <reason>` on stderr for a missing or unreadable log or `--frames` file, malformed `--frames` JSON or non-finite values, unknown `--scene`/`--source`/option, bad `--period-ms`, `--launch` out of range, a flag missing its value, and no input files. A genuine FAIL stays exit 1.
- **L-4.** New tests: a frame interval spanning a closed pause is excluded (`excludedSpanning`), a window overlapping BACKGROUND is INVALID while a BACKGROUND/FOREGROUND pair before the window is not, a pause with advancing ticks fails the hold, two windows pair with their own ends, an unclosed window is INVALID, two-launch split and file/console merge.
- Validation: `node --test unity/scripts/analyze-measurement.test.mjs` 13/13 pass. Editor fixtures in `.tmp/ai047-unity-20261204` (HEAD `d1fd874` plus the `MeasurementTelemetry.cs` change), Unity 6000.6.5f1 batch, `FirstMatchFixtureVerifier.RunOpeningEconomy` (no namespace): `AI004_OPENING_FIXTURES_SUCCEEDED` with all 30 prior keys plus `density_fixture=1 density_drive=1 telemetry_format=1`, exit 0. No Web or Android build was made (the change is telemetry-only and off by default); the on-device `telemetry.log` truncation is not exercised by the Editor fixtures.
- Remaining: callers that wrap the script must pass `--touch --expected-intents N` for the GR-02 touch runs; the AI-011 Pixel 3 runs are still pending.
- Exact next action: the Playtester uses the updated script on the next capture (`--touch --expected-intents <GR-02 tap count>` for touch runs).

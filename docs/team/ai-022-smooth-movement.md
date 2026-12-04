# AI-022 · Smooth first-match movement

## Assignment

- **Owner:** Game Coder
- **Card:** ST-02 unit-movement slice
- **Dependencies:** AI-004 normal `FirstMatch` startup, AI-009 fixed 20 Hz rules and save lifecycle, AI-021 gameplay-feel gate, and the frozen `68635e5` Web baseline on port 4177.
- **Scope boundary:** Smooth presentation for existing unit routes and touch/mouse commands. Do not change logical cell timing, path legality, fog authority, melee cadence, camera behavior, Phaser, Render, or purchase boundaries.

## Reproduction and accepted gate

The Game Playtester reproduced the normal-match issue on the frozen baseline at 420×740: select Footman #5 at `(297,408)`, tap open ground at `(384,408)`, and observe movement toward logical endpoint `(11,11)`. Rendered feet stayed still for 433–450 ms and then jumped 8.5–9.2 pixels. This is the before-fix evidence for the RTS Gameplay Expert's movement-readability gate. The Art Director's normal-zoom constraint remains in force: retain the painted sprite, selection ring and fog silhouette at gameplay zoom; this slice adds no new art or camera treatment.

## Implementation checkpoint

- **Status:** In Progress; implementation, focused fixtures, isolated Web build and browser startup smoke pass. The Playtester is completing the lifecycle trace.
- **Files:** `FirstMatchRuntime.cs`, `AshAndIronPresentation.cs`, new `FirstMatchMotion.cs`, new deterministic `FirstMatchPath.cs`, and `FirstMatchFixtureVerifier.cs`.
- **Decision:** Keep integer cells and the fixed 20 Hz simulation authoritative. Presentation previews at most the next legal cell with the existing movement counter plus the render-time sub-tick fraction. The same pure `FirstMatchPath.NextStep` function is used by `Walk` and the preview, preventing route drift. Fog, targeting, strike range, persistence and AI remain tied to logical coordinates. Touch/mouse hit selection reads rendered feet so the ring and tap target agree.
- **Lifecycle:** Paused presentation retains its last rendered position. Hidden actors update without displaying a transition and snap when revealed. NEW and successful load destroy old views and clear all motion tracks. Dead actors remove their track. `walking` is transient (`NonSerialized`), so current, previous and older JSON saves do not gain a new persisted field.

## Verification

- Unity 6000.6.5f1, Windows batch mode: the final `FirstMatchFixtureVerifier.RunOpeningEconomy` run passed after path-parity assertions were added. Marker: `AI004_OPENING_FIXTURES_SUCCEEDED ... smooth_motion=1 motion_pause=1 motion_fog=1 motion_reset=1 ... save_resume=1 recovery=1` in `unity/Logs/ai022-fixtures-final.log`.
- Existing opening economy, construction, recruitment, queue/capacity, scouting/hidden target, armor/melee/casualty, HQ outcomes and save/recovery fixtures stayed green in the same run.
- Exact detached candidate source/build: `d264ea7086711415e19e8f9368dd14446a1cc651` in `.tmp/ai022-unity-20261204`, built by `FirstMatchWebBuild.BuildWeb`. Unity logged `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6385419`. `Build/Web.wasm.gz` SHA-256 is `6D8528277C56A5855EDCBA7FA7EEDD75BBAE265A832A4833E474137BECE2EFC3`.
- Candidate URL `http://127.0.0.1:4178/` returned HTTP 200 and remains served by the isolated worktree. Desktop Chromium 1440×900 reached saved tick 20 in 8.2 s; Pixel 7 emulation reached tick 40 in 17.3 s. Both loaded the gzip WebAssembly as `application/wasm`, created one canvas, and reported no page, navigation or request failures. Evidence: `.tmp/ai022-unity-20261204/smoke-desktop` and `smoke-mobile`.
- The first candidate cadence grouping incorrectly looked like 400–450 ms holds because its grouping threshold combined every centroid within 5 px. Raw rendered PNG review instead found successive ring x positions `312.7` pre-route, then `314.2, 314.8, 316.1, 317.3, 318.4, 318.9…` across 28 advancing samples to `339.5`. The frozen baseline stays at exact tile coordinates before each ~9 px jump. Formal Playtester statistics are pending.
- `git diff --check` passed. Known compiler warnings are the pre-existing obsolete `BuildTargetGroup` overloads in the Android build scripts.
- Known browser warnings are Chromium's screenshot-related WebGL `ReadPixels` stall and Unity's deprecated manual `persistentDataPath` synchronization. Neither smoke run produced a browser error.
- No physical Android device or emulator is installed in this environment. Pixel 3 frame pacing, memory and touch acceptance remain unverified and belong to AI-011/AI-016.

## Remaining work and exact next action

Have the Playtester finish the 4178 pause, fog, reload and NEW trace, then record its exact consecutive-frame movement statistics against the frozen 4177 baseline.

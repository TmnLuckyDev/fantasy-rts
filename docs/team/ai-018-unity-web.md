# AI-018: Unity first match in a browser

**Owner:** Game Coder

**Status:** In Progress; build and runtime adaptations are implemented, browser gameplay and reload acceptance remain with the coordinator/playtester.

**Branch:** `ai-004-first-unity-match`

## Implemented

- Added `FirstMatchWebBuild.BuildWeb` for Unity 6000.6.5f1. It checks the enabled `FirstMatch` scene, selects WebGL, configures the 420×740 portrait reference size, uses gzip without a decompression fallback, retains the built-in Standard shader in `GraphicsSettings.asset`, and builds the conventional `index.html` output to `unity/Builds/Web/`.
- Adapted the HUD scale and click-exclusion rectangles for portrait and landscape browser viewports. Desktop left click selects/issues orders and left-button drag pans open land; gestures starting in the HUD are ignored by map input. Touch pan and pinch remain, and canceled touches no longer issue orders. Replaced the large Plane with a box slab and added narrow Unity linker roots for the collider wrappers required by runtime `CreatePrimitive` objects.
- Added a browser save path in `MatchSaveStore`: current and previous match JSON are stored with Unity `PlayerPrefs` on WebGL, which uses same-origin IndexedDB. The previous generation is updated only when the current one validates. Recovery archives invalid generations before clearing active keys. If storage cannot be read or preserved, the runtime offers restart but does not intentionally overwrite the saved keys. Android/editor keep the existing file store.
- Updated `unity/README.md` with the build and local serving commands, browser save behavior, and control notes.

## Verification

- **Editor / host:** Unity 6000.6.5f1, Windows 10 x64, batch mode; target `WebGL` / WebAssembly; output `unity/Builds/Web/` (ignored build artifact).
- **Build:** `FirstMatchWebBuild.BuildWeb` succeeded after shader, collider and mouse input changes. Unity logged `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6331635`. Output contains `index.html`, `Web.loader.js`, `Web.framework.js.gz`, `Web.wasm.gz`, and `Web.data.gz`. Gzip files match the existing local server's `Content-Encoding: gzip`; its `.wasm` MIME is `application/wasm`.
- **Existing opening/save fixtures:** `FirstMatchFixtureVerifier.RunOpeningEconomy` passed with `AI004_OPENING_FIXTURES_SUCCEEDED start=1 gather=1 construction=1 recruitment=1 queue_cancel=1 queue_batch=1 capacity=1 farm=1 save_resume=1 recovery=1` after the browser storage adapter changes.
- **Browser startup and persistence:** first build reached the Unity loader but logged missing colliders and a null shader in mobile emulation. After preserving Standard in Graphics Settings and the required primitive colliders with `link.xml`, the coordinator reported clean startup in desktop Chromium and mobile emulation, successful mouse SAVE, IndexedDB persistence and the same-origin resume notice on the collider-fixed build. Those checks preceded the final left-drag input build; its artifact verification is pending.
- **Terminal-state save fix:** real desktop play reached `Victory · HQ destroyed`, but the saved state remained at tick 2160 with no outcome because the final tick missed the 20-tick save cadence. `Tick` now saves immediately when an outcome is set, and the frame catch-up loop stops and clears remaining time as soon as the runtime pauses. Unity rebuilt successfully with `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6331700`; the opening/save recovery fixtures passed again. Coordinator browser retest of terminal reload is pending.
- **Scope:** no Phaser, Node server, Render or Android build scripts were changed. Web-specific persistent settings are written to `ProjectSettings/ProjectSettings.asset`; the `FirstMatch` build script sets WebGL options on each build.

## Remaining acceptance

Desktop and Android Chrome gameplay, reload/save behavior, invalid/unavailable browser storage recovery, and a complete HQ victory are not yet observed. No remote host or publication was configured. The local test URL is `http://127.0.0.1:4174/` once the build is served with `node .\unity\scripts\serve-web.mjs`.

### Checkpoint and exact next action

- **Files:** `unity/Assets/AshAndIron/Editor/FirstMatchWebBuild.cs`, its `.meta`, `unity/Assets/link.xml`, `unity/Assets/link.xml.meta`, `unity/Assets/AshAndIron/Runtime/MatchSaveStore.cs`, `unity/Assets/AshAndIron/Runtime/FirstMatchRuntime.cs`, `unity/ProjectSettings/ProjectSettings.asset`, `unity/ProjectSettings/GraphicsSettings.asset`, `unity/README.md`, and this report.
- **Decisions:** retain Unity PlayerPrefs on WebGL for same-origin IndexedDB; retain file-backed saves on Android; include the existing Standard shader explicitly; preserve only the primitive collider wrapper types required by the runtime; use gzip with a server that supplies the matching encoding and WebAssembly MIME type. Keep Unity's global run-in-background setting off to avoid changing Android behavior.
- **Artifact:** Web build output is generated locally and ignored; it is not included in the source commit.
- **Exact next action:** reload after an HQ victory in the latest served build and confirm the persisted outcome is still visible; report any remaining failure to the coder.

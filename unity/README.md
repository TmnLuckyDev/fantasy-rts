# Ash & Iron Unity first match

Open `unity/` with Unity `6000.6.5f1`. The first match is an offline Human-versus-Orc RTS slice in `Assets/Scenes/FirstMatch.unity`. The project remains independent of the Phaser/Capacitor application at the repository root.

## Art

Player builds (Web and native) draw the painted art. Add `?art=classic` to the URL (`-art classic` on a desktop command line) to draw the old art for comparison; older `?art=atlas` links still work. Play and check the plain link. Editor play mode follows the player rule (menu: Ash and Iron, Art, Classic art in play mode). Batch fixtures use classic art unless a fixture calls `FirstMatchAtlasArt.Force(true)`.

## Build for the browser

Install the Unity Web Build Support module for editor `6000.6.5f1`. From the repository root in PowerShell, run:

```powershell
$unityProject = (Resolve-Path '.\unity').Path
$unityEditor = 'C:\Program Files\Unity\Hub\Editor\6000.6.5f1\Editor\Unity.exe'
New-Item -ItemType Directory -Force (Join-Path $unityProject 'Logs') | Out-Null
& $unityEditor `
  -batchmode -nographics -quit `
  -projectPath $unityProject `
  -executeMethod FirstMatchWebBuild.BuildWeb `
  -logFile (Join-Path $unityProject 'Logs\web-build.log')
if ($LASTEXITCODE -ne 0) { throw "Unity Web build failed with exit code $LASTEXITCODE" }
```

The build entry point verifies that `FirstMatch.unity` exists and is enabled, selects WebGL, configures a 420×740 portrait reference size, uses gzip compression without the decompression fallback, and writes the conventional `index.html` output to `unity/Builds/Web/`. Serve the build over HTTP; opening `index.html` as a local file does not work. The repository's local server sets `application/wasm` and `Content-Encoding: gzip` for compressed files:

```powershell
node .\unity\scripts\serve-web.mjs
```

Open [http://127.0.0.1:4174/](http://127.0.0.1:4174/) in a browser. Use the same origin when reloading a saved match. Click or tap a unit to select it, then use the HUD or click/tap the map to issue its order. Drag open land with the left mouse button or one finger to pan; pinch with two fingers to zoom on touch devices. The fixed portrait game UI scales to fit wider desktop and narrower mobile viewports. Gestures that start in the HUD do not pan the map, and a canceled touch does not issue an order.

With the repository's Playwright dependencies and Chromium installed, smoke-test the running server from the repository root:

```powershell
node unity/scripts/check-web.mjs
node unity/scripts/check-web.mjs --mobile
```

The harness checks Unity startup, WebAssembly loading and the first saved simulation tick in a fresh browser context. It saves console evidence and screenshots in `unity/Logs/ai018-web/`.

## Online simulation (Quantum)

A fresh checkout or worktree is set up with `powershell -File unity/QuantumSim/Tools/bootstrap.ps1` (details in `unity/QuantumSim/README.md`). Bootstrap runs no parity check. After a rules change, run `powershell -File unity/QuantumSim/Tools/world-parity.ps1`: it compares the game rules with the live online simulation (WorldSim) at tolerance 0 and must print `WORLD_PARITY_OK`. The old AI-224 slice parity check was retired in AI-414; `-SkipParity` is still accepted and does nothing.

## Browser saves and recovery

On WebGL players, Unity `PlayerPrefs` stores the serialized match in the browser's same-origin IndexedDB store. Each save preserves the prior JSON generation before writing the new current generation. Startup validates both generations; a valid prior generation can be restored if the current one is corrupt. If neither validates, the game keeps both values and asks the player to choose **NEW**; recovery archives the bad values before clearing the active keys. If archiving fails, the game does not overwrite the saved values. Save exceptions are surfaced in the in-game notice. Browser private mode, storage limits and browser data clearing can prevent persistence; keep the page on the same origin for a reload to resume.

Native Android retains its file-backed current/previous save store. Build the first-match Android development APK with `FirstMatchBuild.BuildAndroidDevelopment`; the earlier bootstrap smoke APK uses `SmokeBuild.BuildAndroidDevelopment`.

`Builds/`, `Library/`, `Logs/`, `Temp/`, and per-user settings are intentionally ignored by Git.

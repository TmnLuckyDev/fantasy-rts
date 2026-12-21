# AI-290 Unity Web build size

Owner: Game Coder (Claude). Worktree `.tmp/ai-290`, branch `c/ai-290-web-size`, based on `ba08813`. Unity 6000.6.5f1, Quantum SDK 3.1.0 bootstrapped (bootstrap churn not committed).

## Before and after (gzip files in `Builds/Web/Build`, bytes)

| Step | wasm.unityweb | data.unityweb | total build dir |
| --- | --- | --- | --- |
| 0 Baseline (stripping Minimal, default codegen) | 10,414,644 | 4,515,529 | 15,064,548 |
| 1 Managed stripping High + `link.xml` preserves | 8,874,442 | 3,734,153 | 12,742,923 |
| 2 + IL2CPP code generation OptimizeSize | 8,318,924 | 3,518,483 | 11,971,735 |
| 3 + exception support ExplicitlyThrownExceptionsOnly, debug symbols off | 8,318,924 | 3,518,483 | 11,971,735 (already the project value, no change) |
| 4 Remove unused modules (particlesystem, tilemap, screencapture) | 8,320,731 | 3,518,037 | 11,973,096 (no gain, reverted) |

Final: 11.97 MB against 15.06 MB, 20.5 percent smaller (wasm -2.10 MB, data -1.00 MB). Gzip kept; `decompressionFallback` unchanged. Step 1 also shrinks Web.data because IL2CPP metadata shrinks with the managed code.

## Changes kept

- `unity/Assets/AshAndIron/Editor/FirstMatchWebBuild.cs`: new `ApplySizeSettings()` called from `ConfigurePlayer()` on every Web build. It sets `ManagedStrippingLevel.High`, `Il2CppCodeGeneration.OptimizeSize`, `WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly`, `WebGLDebugSymbolMode.Off`. Setting `AI290_OFF=strip,size,exc` in the environment skips one for measurements.
- `unity/Assets/link.xml`: `preserve="all"` for Assembly-CSharp, Quantum.Engine, Quantum.Log, Quantum.Simulation, Quantum.Unity, Quantum.Realtime, Quantum.Realtime.WebSocket, PhotonClient, websocket-sharp, AshAndIron.QuantumSim.Driver, AshAndIron.QuantumSpike, AshAndIron.QuantumSim.View (Quantum and Photon resolve types, systems and assets by reflection; game types are JsonUtility-serialized). The existing collider preserves stay.
- ProjectSettings keys changed in the committed tree: none. The build script applies the player settings through `PlayerSettings` at build time, so they appear in `ProjectSettings.asset` only after a build run (`managedStrippingLevel` WebGL entry and `il2cppCodeGeneration` WebGL entry); the commit does not include a ProjectSettings diff. `webGLExceptionSupport: 1` and `webGLDebugSymbols: 0` were already at the target values.

## Rejected or not done

- Exception support None: Quantum and Photon wrap loading and network code in try/catch; with None a thrown exception aborts the page. Not worth the risk; ExplicitlyThrown was already set.
- Removing modules: `Quantum.Unity.asmdef` and `Quantum.Simulation.asmdef` require physics, physics2d, ai and terrain; imgui, uielements and animation are referenced by Quantum runtime sources; androidjni is kept for the Android build. Only particlesystem, tilemap and screencapture are unused, and removing them changed the size by +1.8 KB (engine code stripping already drops them). Reverted, manifest untouched.
- Texture and audio import settings: the build report lists 5.1 MB uncompressed textures, of which 2.7 MB is the built-in Unity splash logo and 1.3 MB the two Ashford lobby dioramas; no audio. Compressing the dioramas or dropping the splash is an art or branding decision (splash: `m_ShowUnitySplashScreen`), so not changed. Recommendation for game-architect: hide the splash if the license allows, and let the art director decide on diorama compression (likely -0.3 to -0.8 MB).
- Higher gains need a stripped Quantum (assemblies preserved whole); a narrower link.xml per Quantum namespace would need a device playtest, left for a later card.

## Gates (final state, one run each)

See the checkpoint below.

### Checkpoint 2026-12-21 (Game Coder, final state, one run each)

- `FirstMatchFixtureVerifier.RunOpeningEconomy`: exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` printed; 0 changed pins (all 575 lines of `.tmp/pins-current.txt` found verbatim in the log).
- Web: port 4254, `check-web.mjs --mobile` PASS (Pixel 7 emulation, 18.2 s).
- Playwright smoke (412x915, headless Chromium, script `.tmp/ai-290/smoke290.mjs`, not committed): `?backend=quantum` logs `AI250B_SESSION_STARTED backend=quantum`, IDLE workers then GOLD (`AI087_TAP id=GOLD`), box select then MOVE and ground tap; 0 console errors.
- PLAY ONLINE then CREATE ROOM: `AI253A_ROOM_FAILED Online play is not configured on this build.`, no crash. Only console error is the favicon 404 (also 404 on a plain request, unrelated).
- Not run: device or Android playtest, two-client online match (AppId empty by design).

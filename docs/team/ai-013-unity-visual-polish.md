# AI-013: Unity visual identity implementation

**Owner:** Game Coder  
**Status:** In Progress; first corrected Web candidate frozen for AI-020 and AI-021 assessment.  
**Dependencies:** AI-020 visual gate, AI-021 gameplay gate, coordinator export commit `0a7d332`.

## Implemented candidate

- Added a presentation-only `AshAndIronPresentation` helper around the existing match state. It loads the 23 repository-owned Phaser PNG exports from `Resources/AshAndIron/ReferenceArt`, presents camera-facing entity and prop sprites, tiles the meadow texture, shows the rocky boundary and central passage, and renders mine, quarry and forest landmarks.
- Imported the art as 32 pixels per unit, point-filtered, uncompressed sprites with mipmaps disabled. `ReferenceArtImportSettings` keeps those choices deterministic on later imports.
- Replaced the gray opening view with the Human sandstone/cobalt HQ, workers and Footmen at readable sizes. The enemy equivalents use the same presentation path and are hidden by the new visibility state until scouted.
- Recolored the existing IMGUI HUD to the original dark blue-green and pale brass family while preserving its three action rows and normal input callbacks. Selection rings and 0.65-second move/attack markers provide immediate world feedback.
- Explicitly retained `Sprites/Default` and `Unlit/Transparent` beside `Standard` in the Web build so sprite transparency and fog survive player shader stripping.

## Evidence

- **Editor/build:** Unity 6000.6.5f1 on Windows 10 x64. `FirstMatchFixtureVerifier.RunOpeningEconomy` passed all prior cases plus scouting and hidden-target markers. `FirstMatchWebBuild.BuildWeb` succeeded with `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=6366811`.
- **Served build:** Desktop Chromium 1440x900 and Pixel 7 Chromium emulation 412x839 both passed startup against `http://127.0.0.1:4174/`. WebAssembly returned HTTP 200 with `application/wasm`; no page errors or failed requests occurred. Chrome emitted only repeated `ReadPixels` performance warnings caused by screenshot capture.
- **Visual check:** `unity/Logs/ai004-art-candidate/mobile-running.png` shows the running 412x839 portrait view after the splash: textured meadow and flowers, explored/unexplored fog edge, pale rock boundary, distinctive resource props, the painted Human HQ, three workers, two Footmen, and the complete dark teal/brass HUD. This is ignored local evidence, not a tracked asset.
- **Frozen hashes:** `Web.wasm.gz` SHA-256 `755706DF67E0E4840317AD386B933073BEF7F7D55344189E6FCFB511F6DF5B1B`; `Web.data.gz` SHA-256 `AAC54AD3ABC8F7CAEA66C2A6D4ED4FF5AFC7C102136E5348B27520EF837BFC33`.

## Limits and exact next action

The candidate has not yet been judged by AI-020, played through an Orc contact/crowded fight, or measured on the Pixel 3. Health bars, combat impact, HQ defeat art, selection portrait hierarchy, and construction progress need gate evidence before further polish. The left edge of the opening capture exposes the camera background beyond the authored map boundary and should be treated as a visual finding rather than silently reframing this frozen artifact.

**Exact next action:** AI-020 and AI-021 assess this exact frozen Web artifact and running capture, then return only evidenced P0/P1 changes before any rebuild.

# AI-396 Calm ground and soft fog edge

Status: implemented and verified on one Web build; ready for merge. Branch `c/ai-396-ground-fog`. Presentation only: no simulation file changed.

## What the player sees

- The fog edge is soft and rounded at CLOSE, NORMAL and FAR, with no square steps.
- Unexplored land is a dark blue-slate painted mist instead of flat black. Explored land out of sight is dimmed about half.
- The ground is calmer: two close grass tones, sparse brush dabs, a muted road with a soft verge, darker forest floor, cliffs with a dark foot.
- `?art=classic` keeps the old fog and ground.

## How

- `FirstMatchSoftFog` (`FirstMatchTerrainArt.cs`): 4 texels per cell. Shade only spreads from a less known cell into a better known one: the distance to each unknown square (opaque over every texel a bilinear sample inside it reads) joined with a wide blur that turns a staircase into a line. The mist depends on position alone. Only cells near a change are repainted, and the texture uploads only when the grid changed.
- Ground: the painted branch of `FirstMatchTerrainArt`. Everything is procedural, so there is no new texture and no provenance row.
- Players (not the Editor) log `AI396_COST` lines for the painting cost.

## Ground variants

`.tmp/ai-396-shots/ground-variants.png` (dotnet harness running the real painter): left two columns A (olive sage), right two B (cool moss). A was chosen: walkable grass stays clearly lighter than forest floor, and green units and trees merge less with it.

## Cost (headless desktop Chrome, not a phone)

| Twinmere 160x88 | painted (new) | classic (old fog code) |
|---|---|---|
| fog repaint per change, average / worst | 0.75 / 1.9 ms | 0.5 / 1.7 ms |
| fog at world build | 28 to 47 ms | about 1 to 2 ms |
| ground at world build | 192 to 262 ms | 113 to 132 ms |

The full fog paint at match start is not spread over frames: it runs in the same synchronous world build as the ground paint, before the first frame of the map, so it is part of that loading pause (about 15 percent of it on desktop). One first load on Pinewatch logged 110 ms for the fog start (21 ms the second time). The classic column is not the previous painted ground, so the change in ground paint time is not measured.

Texture memory, computed for the largest map: fog 480x264 to 640x352 texels, about +1.13 MiB over GPU, native and managed copies, plus 0.21 MiB of grain bytes: about +1.4 MiB (limit 2). No full-texture upload when the fog did not change.

## Evidence

- Full fixture before the AI-408 merge: `AI004_OPENING_FIXTURES_SUCCEEDED` with `soft_fog=1`, 731 pin lines, no diff against `.tmp/pins-current.txt.bak-ai408`. The merged tree (75d5cc11) fixture was not run here; the coordinator runs it.
- Web build of 75d5cc11: `AI018_WEBGL_BUILD_SUCCEEDED bytes=19071616`; SHA-256 `Web.wasm.unityweb` 6ca349f01eeaedfd475f1e209ce30ad090a88802269de93b86cbd830c464091b, `Web.data.unityweb` 3f21152f616abf66172957d1f49174b044f9be90d45c921509354f2f97547731.
- Screenshots at 412x915 (DPR 2, emulated touch) on Ashford Classic, Twinmere (water) and Pinewatch (forest), CLOSE, NORMAL and FAR: `.tmp/ai-396-shots/before-*.png` (feab14dd), `after-*.png`, sheets `_before.png` and `_after.png`. The water and forest scenes were staged by editing the saved match.

## Not verified and weak points

- No real phone; no two-client online check (the fog still reads the same `humanVisibility` grid; `soft_fog` checks that unexplored cells are opaque and terrain-independent, the online fog fixture passed).
- Trees in explored cells beside unexplored land stand out over the mist, as they did over black before.
- The brush strokes are faint and the ground still reads soft at CLOSE (6 texture samples per cell, unchanged).

Exact next action: merge `c/ai-396-ground-fog` into `ai-004-first-unity-match` and run the merged-tree fixture.

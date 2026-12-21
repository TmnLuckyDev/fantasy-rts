# AI-302 unit on-screen scale decision (D-302-07)

Date 2026-12-21. Decided by game-playtester; per D-302-07 the verdict is final.

## Decision
- **Atlas unit art scale = 1.1** (down from 1.25). One constant for every class that uses the baked atlas: worker, infantry, ranged, cavalry. Heroes and large units get their extra size from the bake itself (hero at least 1.8x soldier area, plan Size gate), not from a bigger in-engine multiplier, so one constant stays honest for tap targets.
- Where to set it: `unity/Assets/AshAndIron/Runtime/FirstMatchAtlasArt.cs` line 14, `Scale = 1.25f` -> `1.1f`. Check the sprite builder in the same file (it uses `Scale` with `Ppu = 40`). Keep `AshAndIronPresentation.cs` lines 160 and 207 (`1.25f` for default art, and the structure scales) unchanged for default art. Any later per-class rule should be a lookup next to `Scale` in `FirstMatchAtlasArt` (kind -> scale), not a change to the shared `1.25f`.
- Do not change camera zoom: the visible battlefield stays identical to today.

## Build and environment
- Build: AI-302b Web build, branch `c/ai-302b-unity`, commit 8348088 (worktree `.tmp/ai-292-web`), served on 4256 (already running from the same worktree; no second server started, none stopped). Layer: Unity Web emulated mobile, Chromium headless (Playwright), Windows 10.0.19045, SwiftShader GL.
- Viewports 390x844 and 412x915, DPR 2, `hasTouch`, `isMobile`, input emulated touch. Scene: developer fixture `?d20=1&foot=1` (20 v 20 Footmen, units 1 u apart), default and `&art=atlas`. Classification: actual-played for observed sizes, but the fixture is not a normal match and the build has **no runtime scale switch**, so 1.0 / 1.1 are a mock-up (see below), not played.
- Evidence: `.tmp/ai-302-scale/` `default-*-t3/t12.png`, `atlas-*-t3/t12.png`, `*-tap-center.png`, `mock-scales.png` (same atlas sprite scaled about the feet, 5 ranks x 3 files at 1 u pitch). Drivers: `shoot.mjs`, `.tmp/ai-302-mock.mjs`.

## Measurements (412x915, CSS px = device px / 2)
| Item | Default art | Atlas 1.25 | Atlas 1.1 (mock) | Atlas 1.0 (mock) |
| --- | --- | --- | --- | --- |
| Figure height (excl. sword) | about 38 | about 53 | about 47 | about 43 |
| Rank pitch at 1 u spacing | 33 | 33 | 33 | 33 |
| Figure height in ranks (overlap with rank behind) | 1.15 | 1.6 | 1.4 | 1.3 |
Plan target (decision 5 / size gate): 48-56 px, about +30-40 percent over today's 35-38.

## What I saw
1. Overlap: at 1.25 the head of each unit is covered by the rank in front and the sword arcs span two ranks; in a melee block (frame `atlas-412-t12.png`) individual units are hard to separate. At 1.1 heads and shoulders stay separable in the mock; at 1.0 they separate best but the unit is at the bottom of the size target.
2. Tap: tapping the centre of the fight selected one enemy Footman (card "FOOTMAN #74 ENEMY") on both the default and the atlas build; I did not run 30 deliberate crowd taps with a ground-truth map (the canvas gives no per-unit screen positions), so crowd tap accuracy is **Unverified**. The reasoning: tap target is the 1 u cell (33 CSS px pitch), unchanged by sprite scale, but a taller sprite makes the player aim at heads that belong to a different cell; a smaller sprite reduces that mismatch.
3. Coverage: sprite scale does not change how much battlefield fits (camera unchanged); only crowding changes. The fight block of 20 v 20 occupies the same screen area.
4. Readability: seat colour (blue v red) and weapon arcs read at all candidate sizes; at 1.25 the narrow E/W profile plus overlap makes a marching line look like one tall stripe (also noted in spike section 9).
5. Frame time: not affected by sprite scale (spike gates already pass); no new measurement taken.

## Why 1.1
- Meets the +25-30 percent raise over the old Footman and sits at the lower edge of the 48-56 px target (about 47 px); 1.25 overshoots the target and costs 0.2 ranks more overlap for ~13 percent more height.
- Keeps targets and overlap workable; reversible with one constant.

## Pending / unverified
- Played confirmation of 1.1 (build with `Scale = 1.1f`) in a normal match, not the fixture; 30-attempt crowd-tap test (zero unintended selections) on an emulated phone, then physical Pixel 3 (Pending, no device).
- Hero, worker and large-unit art do not exist yet; the per-class rule above is a plan, not tested.
- Art director input on the 47 px figure vs the 48-56 px size gate: ask for a one-line confirmation; if the art director needs at least 48 px, the fallback is 1.15 (about 49 px). Not below 1.1 and not above 1.15.

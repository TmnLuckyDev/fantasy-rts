# AI-314 atlas art playtest (Human units and buildings behind `?art=atlas`)

Date 2026-12-21. Game Playtester. Layer: **Unity Web emulated mobile** (headless Chromium, no device). Classification: actual-played unless noted. Nothing here counts toward AI-011 physical Pixel 3 gates.

## Build and environment

- Source SHA `099f48d` (worktree `.tmp/ai-309b`), served on the existing `http://127.0.0.1:4251/` (not restarted; ports 4220/4240-4249/4252 untouched).
- `Build/Web.wasm.unityweb` SHA-256 `a1d0b5c2c0b685b78faaeb01fd6c35bde7f81d3875a1748fa12db6e2ba43f719` (the build has no `.gz` wasm).
- Windows 10.0.19045, Playwright Chromium headless with swiftshader (software GL), viewport 412x915, DPR 1 to 3, `hasTouch` + `isMobile`, input = emulated touch taps (`touchscreen.tap`). URL `?art=atlas&facelog=1` (plus `&bshow=1/2` for the showcase check only). Default camera, no zoom or pan.
- Frame-time, memory and thermal were not measured (swiftshader timings are meaningless for the Pixel 3 budget): **Unverified**.
- Drivers: `.tmp/ai-314/drv.mjs`, `s*.mjs`. Evidence: `.tmp/ai-314/` (sheets are contact sheets, frame index in the corner; `f/` holds 261 raw fight frames and `state.txt` unit hp samples; `scout-facelog.txt`).
- Each scenario is one pass (n=1) unless stated. Game speed under swiftshader is fast relative to screenshot cadence (builds finish in about 15 s wall), so sampling is coarse (0.25 to 0.5 s between frames).

## Results

| # | Check | Expected | Actual | Evidence |
|---|---|---|---|---|
| 1a | Peasant constructing (Barracks, real build) | Tool in hand, no floating props | Peasant stands at the site and swings a hammer overhead and to the side; hammer is attached to the hand in all sampled frames. No floating prop. | `c-sheetA.png` |
| 1b | Peasant carrying gold | Cargo visible | Small gold sack at the feet on the walk back from the mine; unit fades in and out at the mine entrance (alpha dip, looks intended). Sack is small at 412 px width. | `w-zoom2.png` |
| 1c | Peasant carrying wood | Cargo visible | Log bundle at the feet while returning (frames 5, 11, 17, 23); axe raised while chopping, held horizontally on the swing. Tool never detached. | `wood-zoom.png` |
| 2 | Scout, 6 legs (diagonal and zig-zag), `facelog=1` | Few facing changes, no jitter, slide or pop | Scout flips per leg: 0, 2, 3, 3, 1, 3 (12 over 6 legs). Knight (id 16): 1 or 0 per leg, about 5 over 6 legs. Moves read smooth in the frame strips; no slide seen. Two near-instant flip pairs on the Scout: `N>E` then `E>S` 38 ms apart (NE leg), and `E>N` then `N>E` 158 ms apart (W leg). Knight on a rapid pass behind the Hall shows a translucent doubled image for 1 to 2 frames (`kn-leg-d3.png` frames 1 to 2, mixed with a Footman). | `scout-facelog.txt`, `sc-leg-*.png`, `kn-leg-*.png` |
| 3 | Footmen fight (Orc raid of 3 Grunts reached the base at about t=85 s) | Attack clip timed to the hit, no stacked lunge | Footman strike frame (body twisted, shield sideways) coincides with the hit sparks; no double lunge or offset-and-snap seen at about 0.4 s sampling. Fight over in about 2 s. Confidence is low: sampling is coarser than the attack cooldown. | `fight-zoom.png`, `f/f206-f229.jpg` |
| 4 | Construction c1, c2, c3 then complete (real Barracks) | Four distinct stages | c1 scaffold with sacks, c2 timber and stone, c3 blue roof half done with poles, then complete roof with chimney and banner; progress bar above. Stages advance cleanly with no flicker. Stables also completed and renders. | `c-sheetA.png`, `k-stab-w5.png` |
| 4b | Damage states and fire | Readable damage, fire placed on building | Checked only via `?bshow=2` showcase (not a real raid; no Human building was hit in play): fire sits on the roofs of the damaged Tower and Farm, health bars red/yellow. Looks right. | `bshow/atlas2-412x915-buildings.png`, `bshow/atlas-...` |
| 5 | 412x915 mobile | No ugly or broken UI | See findings 2 to 4. HUD and card fit; no clipping seen. | all |

## Findings (ranked)

1. **Medium: worker facing flicker at the gather and deposit loop.** Peasant ids 2 and 3 emit `W>N` then `N>W` (id 2) or `W>S` then `S>W` (id 3) about 150 to 180 ms apart, once per trip (about every 5 to 6 s each) throughout every run with workers gathering. The wrong facing shows for roughly 3 to 5 frames at 30 fps. Repro: start `?art=atlas&facelog=1`, select a Peasant, tap WOOD or STONE, read the console `AI311_FACE id=2 W>N ... AI311_FACE id=2 N>W` pairs. Seen n=6 of 6 sessions. Log: `scout-facelog.txt` (ALL section) and `f/state.txt`. Relates to AI-311 facing hysteresis not holding at arrival or turn-around.
2. **Medium: units draw over the Hall roof and tower when working behind it.** The wood-cutter stands on the Hall's tower top during chopping and walks over the roof tiles on the deposit trip (`wood-zoom.png` frames 0 to 6 and 23, `w-sel.png`). Reads as a depth-sort or sprite-anchor issue, not a floating prop, but it looks wrong for the first 10 s of every match. Repro: first screenshot of any match (`start.png`): a Peasant already appears to stand on the tower; send it to WOOD.
3. **Low: units pile into one spot.** After the fight a Footman, the Knight and the Siege Engine (queued by my taps) sit almost exactly on top of each other as one blob (`fight-zoom.png` frames 8 to 23), so the individual sprites cannot be read. Also the Knight spawns behind the Stables sprite and the lower body is the only tap target (`kn-card.png` shows the first tap selected the Stables).
4. **Low: placement text glitch.** Build hint shows `Barracks ?0 ? Choose a site and CONFIRM.` and `Stables ?0 ? ...`, so a glyph (middle dot or dash) is missing from the font (`c-placed.png`, `k-stab-ghost.png`). Not atlas-specific; probably pre-existing. The placement ghost uses the old default icon art, not the atlas.
5. Observation, not a defect: Orc Grunts and buildings still use the default art, so a fight pairs atlas Human units against flat red default Orcs. Specialists decide whether that mismatch is acceptable for this wave.
6. Gold sack cargo is small (about 12 px at 412 px width); readable at DPR 3 zoom, marginal at 1x.

## Not verified

- Wall-clock frame times, memory, touch latency, accidental-tap rate (swiftshader headless; Pixel 3 not attached): **Pending**.
- Human building damage and fire in a real raid, and the Footman attack clip at cooldown resolution: sampling too coarse; only the `bshow=2` showcase and 0.4 s frames were seen.
- Cargo of stone: not captured.
- Frame ordering of my first Knight legs was partly invalid (Move was tapped on the wrong card slot, then repeated with the right slot; the numbers above use the corrected run).

## Proposed follow-ups

- AI-314a: hold facing at the gather and deposit endpoints (investigate the `W>N>W` one-trip flip in AI-311 hysteresis).
- AI-314b: depth sort or anchor so working Peasants do not render over the Hall roof or tower.
- AI-314c: separate stacked units after combat; add Orc atlas art wave to remove the style mismatch.
- AI-314d: replace the missing glyph in the placement hint.
- Pixel 3 pass for frame time and touch (still Pending under AI-011).

## Exact next action

Coordinator: route finding 1 to the AI-311 owner (game-rts-gameplay-expert or the art-wave Unity agent) with `.tmp/ai-314/scout-facelog.txt` and the repro above, and finding 2 to game-art-director for a sort-order ruling; I then retest on the next frozen build.

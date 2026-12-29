# AI-489: less waiting from PLAY NOW to the first order

Branch `c/ai-489-match-start`, from int/heroes 3a130d8b. Presentation only: no rule, Quantum, save or ground-painting file changed.

## What changed

- The chosen map's whole world (ground, detail, stones, trees, fog) is now made behind the menu, and then the two races' atlases, one per frame.
- After PLAY NOW the match is built and drawn while the 0.35 s double-tap lock runs. The lock itself is unchanged: no input, no tick before it ends.
- The First Land world that was built at page load and then thrown away is gone. The environment atlases and the ground detail atlas are still read at page load.
- The first menu map of a page load is painted at once; a menu frame may spend 30 ms on painting (was 10).
- Returning to a saved match on the menu's map builds nothing.
- `FirstMatchStartCost.cs` logs the parts of a start as `AI489_T` lines in the player log.

## Where the time went (old build, desktop, median ms)

| Part | Classic | Expanded |
|---|---|---|
| New state and save | 66 | 92 |
| Waiting for the tap lock | 283 | 280 |
| Ground (already painted behind the menu) | 8 | 11 |
| Detail and stones | 85 | 269 |
| Trees and props | 70 | 242 |
| Explored land and fog | 76 | 134 |
| Unit and building art | 294 | 316 |
| Units made and first frame shown | 200 | 196 |
| Total | 1138 | 1532 |

This breakdown was taken 2026-12-28 while other agents loaded the computer. Use it for the order of the parts, not as timings.

## Before and after

Tap on PLAY NOW to the first frame that takes an order. 2026-12-29, headless Chromium, Intel UHD 630, 412x915 at scale 2, builds alternated. "4x" is Chrome's processor throttle. "Wait" is the time between the game's `boot_done` and the tap. Median ms [lowest-highest].

| Map, processor, wait | Runs each | Before | After | Processor load before / after |
|---|---|---|---|---|
| Classic, 1x, 4 s | 5 | 680 [668-803] | 371 [360-378] | 72% / 75% |
| Expanded, 1x, 4 s | 4 | 839 [768-1283] | 385 [382-390] | 64% / 77% |
| Classic, 4x, 4 s | 5 | 2880 [2406-2981] | 1950 [1931-2017] | 71% / 91% |
| Classic, 4x, 10 s | 3 | 2548 [2466-2585] | 1452 [1377-1513] | 91% / 75% |
| Expanded, 4x, 8 s | 3 | 5492 [4926-5513] | 3578 [2885-3584] | 83% / 86% |
| Classic, 4x, tap before the menu has been drawn | 4 | 3264 [3057-3588] | **3604 [3516-3874]** | 62% / 58% |

Load is the whole computer during the tap, the browser included.

Page open, same runs:

| Measure | Before | After |
|---|---|---|
| Game start (`boot_done`), 1x | 191-232 | 101-103 |
| Game start, 4x | 1085-1234 | 569-627 |
| First menu frame after game start, 4x | 2895-3050 | 2185-2544 |
| Page load to `boot_done`, all six rows | 2952-6605 | 2419-5705 (noisy; download and wasm start dominate) |

The last row of the first table is the one case that got worse: a tap before the menu is on screen. The old build had paid for first-time drawing with its throwaway world. Page load plus tap was 8.7 s before and 8.8 s after there.

## Picture and checks

- Old and new build, first match frame on Classic: every differing pixel is on an animating unit; ground, forest, buildings, fog and HUD are identical. Menu frame: 0 differing pixels. Resumed match: units only.
- Ground painting code is untouched. `match_start` also checks that the world built behind the menu has the same objects, places, sizes and sprites as the one a start builds (Ashford Classic).
- New fixture `VerifyMatchStart` (`match_start=1`): the above, one atlas per menu frame ending with the same set a match reads itself, and the draw-during-lock path (source check).
- Run with `quick.sh`, all passing: match_start, art_default, art_ships, art_by_race, art_release, menu_halls, ground_detail, ground_ahead, soft_fog, start_view, hud_polish, builder_visible, hidden_deposits.
- The whole fixture was not run here; the coordinator runs it on the joined version.

## Not verified

- A real phone, its memory, and an Android build. By construction a match holds the same world and atlases as before; the menu now holds them too.
- Online start and online rematch (no Photon run). They go through the same drawing path; no state, rule or hash code changed.
- PLAY AGAIN from the result screen (read from the code: same map, so no rebuild).
- Pixel pictures of the maps other than Classic.

## Weak points

- Building the world is one long menu frame (about 1 s at 4x on a large map). A tap during it is handled afterwards.
- The prepared world is drawn behind the opaque menu, so the menu costs more GPU and battery than before (before, the small First Land was drawn there).
- Changing map in the menu builds the new map's world about half a second later.
- On Expanded at 4x, showing the explored land and fog still takes 2.0-3.2 s, the same in both builds. It depends on the match's sight, so it cannot be made in the menu as it is.
- The `AI489_T` lines and the end-of-frame coroutine are kept for measuring on a phone; drop them if not wanted.

## Exact next action

The coordinator runs the whole fixture on the joined version; then measure `AI489_T` on a real phone, Ashford Expanded first. If it is still slow there, the next card is the first explored-land refresh (`env.Refresh` and `RevealGround`).

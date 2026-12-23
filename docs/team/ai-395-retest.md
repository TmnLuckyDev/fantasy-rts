# AI-395 Live-build retest of 4492ec16 (Unity Web, phone portrait)

Role: Game Playtester. Date: 2026-12-23. Status: done; no Blocker or High UI defect found, one High balance finding. Evidence (uncommitted): `c:/projects/Ash and Iron/.tmp/ai-395/` (drivers, screenshots, `ez.jsonl`).

## Build and environment

| Item | Value |
| --- | --- |
| Layer | Unity Web emulated mobile (live Render deploy). Not a physical Pixel 3: no AI-011 gate is passed or failed. |
| URL | `https://ash-and-iron-unity.onrender.com/?art=atlas` |
| Build | Release build of main `4492ec16` (as assigned). Confirmed before testing: selected Hall and Barracks show the TRAIN strip. `Build/Web.wasm.unityweb` SHA-256 `7504ac9d3349fb867f21db77f1b9366a1cc21adfa7a7c6a9e99d7532178b6b22` |
| OS / browser | Windows 10.0.19045, Playwright Chromium 159.0.8154.6 headless, D3D11 GPU |
| Viewport / input | 412x839, DPR 2, `isMobile`, `hasTouch`, emulated touch only, fresh context. 360x780 and 320x693 by viewport resize. State read from saved snapshots; no fixtures or save edits. |

## Results

| # | Item | Result | Count and notes | Evidence |
| --- | --- | --- | --- | --- |
| 1 | Hall wins the nine AI-391 taps | PASS | 9/9 select Town Hall (AI-391: 4/9). Points moved 15 px left with the new camera: (165,385), (150,385)x2, (194,358), (223,358), (194,400), (185,375), (165,350), (155,330) | `h-grid.png` |
| 1 | Soldiers beside the Hall tappable | PASS | 6/6 taps on visible soldiers (Archer 13, Footman 5 twice, Pikeman 15, Footman 6, Footman 12). A seventh point (246,381) on the Hall body gave the Hall | `s-grid.png` |
| 1 | WebGL alpha read-back: errors, hitch | PASS | No new console errors on tap. Worst frame after first tap 35 ms, later taps 14-21 ms (idle baseline worst 56 ms). Startup logs a 404 and `screen.orientation.lock` NotSupportedError | driver output |
| 2 | Pan and pinch, all corners, three zooms | PASS | Minimap view rectangle stayed inside the map at every corner checked (NORMAL, FAR, CLOSE); pinch in/out clamps. Unexplored land is flat black, so "void" cannot be told from fog by eye; judged by the minimap rectangle | `k-grid.png`, `p-grid.png`, `c?-*.png` |
| 2 | New match and PLAY AGAIN open on own Hall | PASS | 1/1 each | `c0-start.png`, `wd-320a.png` |
| 3 | One tap picks a building | PASS | 8/8 centre taps (Barracks, Farm, Guard Tower, Settlement, Stables, Wall, Harbor, Barracks) | `g-pickgrid.png`, `g-pickbgrid.png` |
| 3 | Map visible with sheet open | PARTIAL | About 204 of 559 px (36%). Buildings readable, rows about 50 px; icons small. The info box repeats the header sentence before a pick | `g-sheet.png` |
| 3 | STOP BUILDING during Wall placement | PASS | 1/1, label clear of the icon, nothing placed. Toast says "Wall x0 placed." | `w-1.png`, `w-grid.png` |
| 3 | Completed Wall | PASS | 2 segments built and reached Ready; reads as a wall | `w-5done.png` |
| 4 | x1 / x5 | PASS | x1 queued 1; x5 queued the affordable prefix | `t-grid.png` |
| 4 | Extra tap for expensive batch | PASS | "Tap again to buy 5 Footmen (375g)" and "5 Peasants (300g)", 3/3 | `t-4ask.png`, `wd-320c.png` |
| 4 | Limited gold | PASS | "4 of 5 Peasants queued: not enough gold" (240 g) | `nf-grid.png` |
| 4 | Population full | PASS | "4 of 5 ... population full", "1 of 5 ...", "Population full" | `t-6full.png`, `wd-320d.png` |
| 4 | Cancel newest with x | PASS | 6 refunds of 75 g seen in state (one further tap coincided with a unit finishing) | `x-grid.png` |
| 4 | Empty Cancel slot, crowding | PASS | Not confusing: the card shows hint text plus Rally/More. Strip costs about 50 px of map; no overlap at 412, 360 or 320. Portraits and progress readable. Buttons show the single price (75g) in x5 mode | `wd-412.png`, `wd-360.png`, `wd-320b.png` |
| 5 | Toasts neutral for success, red for refusal | PARTIAL | Correct in most cases. "Barracks x1 placed. Need 26 stone." is one red banner | `b-placed.png` |
| 5 | Rally line off the top bar | PASS | Flag on the gold mine, NORMAL and zoomed; line stayed on the land. A flag scrolled above the screen could not be produced | `r-grid.png`, `r3-grid.png` |
| 5 | LAST ATTACK only when useful | PASS | Appears when the spot is off screen, tap jumps there, hidden at the spot | `la-grid.png` |
| - | Workers stay idle after training and building | PASS | 8/8 idle before ALL IDLE TO WORK; builder idle after Wall | `r-4pan.png`, `w-5done.png` |
| - | No farm hints | PASS | None seen | - |
| 6 | Easy, slow player | See below | 25 minutes, not finished | `ez.jsonl`, `ez-*.png` |

## Easy verdict

Scripted slow new player on Ashford Classic, touch only: all workers sent once, Barracks at 0:53, one Farm at 1:02, one Footman about every 17 s, 2 extra Peasants, army left to defend itself (one manual reaction).

- **Survived, not won.** Town Hall 1500/1500 at about 25 minutes; army 15 (pop 20/20). Screen-level outcome: still running.
- **Threat:** only the first two waves felt like anything (army fell from 8 to 4). From about minute 5 the army grew through every wave. Waves arrived every 2000 ticks (100 s): 2180, 4180, 6140, 8180, 10180, 12180. After that: dull, nothing reached the Hall and nothing asked for a decision.
- A player who does nothing still loses (tick 5195, about 4:20). A separate UI-check match with little training lost at about tick 9200.
- **Unclear to a first-timer:** no visible goal or enemy direction beyond one line of text; bank piled up (7600 gold, 12500 wood, 5300 stone at the end) with nothing suggesting a use; population stopped at 20.

The script never attacked (its minimap tap only moved the camera), so winning was not tested.

## Ranked issues

1. **High (balance, needs AI-390 owner check). Easy computer stockpiles a huge army.** Living enemy non-worker units: 7 at 0:30, 42 at 10:20, 59 at 14:00, 94 at 21:00, 111 at 24:45, while waves stay small. A player who finally attacks meets all of it, and 100 extra units is a load for a phone. Repro: Ashford Classic, Easy, keep the Hall alive 10+ minutes, read team 1 units from the snapshot. Not verified visually (the enemy base was never scouted).
2. **Medium. Attack alerts are triplicated and cover the map.** Top banner "Units under attack!", a large "UNITS UNDER ATTACK TAP TO VIEW" button in the lower middle of the map, and an edge arrow at once. A tap aimed at the button just after it expires lands on the ground. Repro: let the first wave reach units off screen (`s5-grid.png`).
3. **Low-medium. WebGL context lost once, black screen for good.** Browser 1, after PLAY AGAIN and about 170 two-finger drags (tick 4680): `CONTEXT_LOST_WEBGL`, canvas blank, no message or reload prompt. 1 of 3 long pan runs; host had about 2 GB free RAM with two browsers, so probably environmental. The missing recovery message is real either way.
4. **Low. Zoom button label** names the next level, not the current one, and the first tap from the start view barely changes the size.
5. **Low. Wording.** Wall placement gives two different instructions ("tap the ground ... then CONFIRM" and "Drag a line and CONFIRM"); "Wall x0 placed." after STOP; hint line reads only "Hero 460g 80w." on the Hall.
6. **Low. Selection ring** of the Hall sits in front of the building, not around its base; some selected soldiers' rings are hidden.

Known and not counted: starting workers hidden behind the Hall (AI-393).

## Three weakest things visually (playtester opinion)

1. Large flat black areas: at the start the land is a blocky blurred island and more than a third of the map area is empty black.
2. Units overlap into unreadable clumps (start army, melee at a building, gatherers behind trees and roofs); friend and foe are hard to count in a fight.
3. Heavy chrome and stacked overlays: header, strip, button row and command card are all boxed rectangles of equal weight, and alerts and toasts add more on top of the land.

## Screenshots

`.tmp/ai-395/shots/1-opening.png`, `2-economy.png`, `3-army-selected.png`, `4-fight.png` (also shows the strip and HQ bar), `5-build-sheet.png`.

## Pending / unverified

- Physical Pixel 3: touch latency, 48 dp, frame time, thermal, context loss on device.
- A person playing Easy; winning an Easy match; wave size (only first-time raiders were counted).
- Default art (without `?art=atlas`); heroes; online.

## Exact next action

AI-390 owner: confirm the Easy stockpile (issue 1) with the editor bot by logging enemy unit count to 20 minutes, then cap Easy training near the wave size.

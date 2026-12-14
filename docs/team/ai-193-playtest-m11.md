# AI-193 · Playtest of milestone 11

2026-12-14, Game Playtester. Layer: **Unity Web emulated mobile** (headless Chromium, Pixel 7 descriptor with viewport overridden, `hasTouch`, emulated touch, DPR 2.625). Not a physical device: no Pixel 3 gate (touch, lifecycle, performance, thermal) is claimed.

- Build: frozen copy `.tmp/playtest11-20261214`, served on http://localhost:4220/, source `544406a` (docs head `0ebcc83`). Wasm gz SHA-256 `1a4d07fe029c5064e932310bdc6b9aa8c997bf166f0816212e139a627c20ba39`.
- Environment: Windows 10.0.19045, headless Chromium (Playwright), software rendering, one browser session at a time. Viewports 412x915 (main) and 360x640 (panel and HUD only).
- Input: emulated touch taps and two-finger pans only. No fixture calls, no save edits.
- Evidence: `c:\projects\Ash and Iron\.tmp\ai193\` (untracked). Drivers: `s*.mjs`, `repl.mjs`, `lib2.mjs` in the same folder (use `.tmp/ai149-lib.mjs`).
- Classification: everything below is actual-played unless marked unverified. Frame times and memory were not measured (software rendering in a headless browser is not representative).

## Findings, ranked

### F1 (medium) The third status line is cut in half at the bottom of the selection panel, at 412 and 360 px
The fix for the old clip under the X works horizontally (name, "HP 96 / 96" and the X no longer collide), but the new third line ("DMG 15 - ARM 3", "Cargo 6 / 30  ARM 4") is clipped vertically: only the top half of the glyphs is visible and the green HP bar sits directly under it. Not "fully readable" (acceptance item 1 is **not met**).
- Screenshots: `.tmp/ai193/footman-412x915.jpg`, `.tmp/ai193/footman-360x640.jpg`, `.tmp/ai193/r-ship-sel.jpg` (ship, "Cargo 6 / 30  ARM 4" cut the same way).
- Repro: First Land, PLAY NOW (Valorian), tap the lower Footman at (0.76 w, 0.54 h). Read the panel. Same for a selected Transport Ship with cargo.
- Reproducibility: 3/3 (412 footman, 360 footman, 412 ship). Also the group line "2 Footmen / Tap to move" and "3 Peasants / Tap to move" have their descenders clipped (`build-menu.jpg`, `workers-gold.jpg`), a smaller instance of the same panel height problem.
- Suggested follow-up: AI-194 (Game Coder): give the panel text block two more px of height or move the HP bar below the third line, then re-pin the 320x568 numbers. Retest at 412, 360, 320.

### F2 (low-medium) Lobby map button wraps to three lines and clips for "Ashford Crossing Expanded"
- Screenshot: `.tmp/ai193/map1.jpg` (button text "MAP: ASHFORD / CROSSING / EXPANDED", first and last lines cut at the button edge, 412x915). Other names (Pinewatch Vale, Ironbreak Pass) fit on two lines.
- Repro: lobby, tap MAP twice (First Land, Ashford Crossing Classic, Ashford Crossing Expanded). 1/1.
- Not part of milestone 11 but visible while looking for a coastal map; propose a one-line fix (shorter label, e.g. "Ashford Expanded").

### F3 (info, needs a designer decision) Gathering income looks very high in play, 5-8 gold or wood per second per worker
Even after the 42/48/60 tick change, the economy is fast because load size and walking speed are unchanged (AI-188 states this). Observations (snapshot ticks, 20 ticks per second, headless run so wall time is about 0.7x game time):
- First Land, three starting peasants, orders given at tick 140: wood 125 and stone 45 (Barracks affordable, 90w 45s) at tick 240, about **5 s after the orders**. Barracks placed at about tick 400, "Barracks ready" at tick 580. So the **first Barracks takes about 29 s of game time** from the start (driver overhead included, about 20 s with a faster driver). Evidence: `.tmp/ai193/afford.jpg`, `placed.jpg`, `ready.jpg`, console log in the session.
- Twinmere Basin: wood went 35 to 2075 in about 3 game minutes with three peasants and no Settlement (they hauled to a Town Hall 15+ tiles away). `r-wood-25s.jpg` (420 wood), `r-unload-2.jpg` (2075 wood).
- Subjective impression, not a defect: the first three minutes feel generous rather than slow. If the intent of D-188-01 was a slower opening, the load size (35) is the lever, not work ticks. Specialist (game-rts-gameplay-expert) owns the interpretation.

## Acceptance items

| # | Item | Result |
|---|---|---|
| 1 | Selection panel at 412 and 360: name, "HP n / max", "DMG n - ARM n", nothing under the X | **Partial.** Name and HP readable, X clear. DMG/ARM line clipped vertically (F1). |
| 2 | Bottom HUD restyle coherent | **Pass, actual-played.** Button tiers read clearly: neutral dark tier (Move, Select, Gold, Wood, Build), red-tinted destructive tier (Stop, Dismiss, Retreat, Cancel, Tear Down), gold highlight for armed/active (Attack, Build, Confirm, Board), grey X, gold top rule, portrait plate. Cost lines: Town Hall `Peasant 60g`, `Scout 85g`, `Aldren 460g 80w`; Harbor `Transport 160g 130w`, `Warship 230g 185w`; build menu shows wood/stone costs in the tile. `hall-412x915.jpg`, `r-harbor-card.jpg`, `build-menu.jpg`. Barracks TRAIN row not captured (unverified); the Hall and Harbor rows are. Minor: the selected-unit hint text in the top bar and the bottom panel text are two different sizes; subjective. |
| 3 | Coastal map, Harbor, Transport, BOARD, Cargo, UNLOAD | **Pass, actual-played** (details below). |
| 4 | Gathering feel, time to first Barracks | See F3. |

### Item 3 step table (Twinmere Basin, 412x915, Valorian, Normal, emulated touch)

The setup screen offers six maps (MAP button cycles: First Land, Ashford Crossing Classic, Ashford Crossing Expanded, Pinewatch Vale, Ironbreak Pass, Twinmere Basin). Twinmere Basin has lakes; start 300/180/120, six army units, three peasants.

| Step | Expected | Actual |
|---|---|---|
| Build, Harbor tile, tap near unexplored shore | Placement refused | "Explore that ground first." (red ghost) `h1.jpg`. Correct. |
| Tap on an inland land tile | Refused | "A harbor needs a navigable coastline." `harbor-try0.jpg`. Correct. |
| Scout with Army to the shore (about 15 s), then Build, Harbor on the shore | Ghost green, Confirm | "HARBOR site is clear. Tap again or CONFIRM." `harbor-ghost.jpg`. Peasants walked from base, "Harbor complete." about 20 s of wall time later. `r-harbor-done.jpg` |
| Select Harbor | Port card with train buttons | `Transport 160g 130w`, `Warship 230g 185w`, Tear Down, Cancel (0). Wood was 35, so Transport needed more wood first (peasants gathered, see F3). `r-harbor-card.jpg` |
| Train Transport | Queue, progress, ship appears | "Queue 1. Now Transport Ship 87%." at 12 s, ship on water beside the Harbor after 5 s more. Pop went 9/10 to 10/10 (ship costs 1 pop). `r-ship-wait.jpg`, `r-ship-ready.jpg` |
| Army (6 units) selected | BOARD button shown | `Board` appears between Retreat and Select. `r-army-sel.jpg` |
| Tap BOARD | Armed banner | "BOARD ARMED: tap a Transport", button highlighted. `r-board-armed.jpg` |
| Tap the ship | Units walk to the ship and vanish | All 6 left the field ("Army (0)"), the ship moved to the shore to pick them up. `r-board-2.jpg` |
| Select the ship | "Cargo n / 30", UNLOAD | Panel reads `TRANSPORT SHIP #41 / HP 550 / 550 / Cargo 6 / 30  ARM 4` (third line clipped, F1), `Unload` button at left. `r-ship-sel.jpg` |
| Tap Unload at a shore | Units appear on land, cargo 0 | Six units placed on the shore tiles, `Cargo 0 / 30`, Unload button gone. `r-unload-2.jpg` |

Not tried (time): unloading at a far shore across water, mixed land+ship group orders, Warship, Port rally on water, sinking with cargo. Reproducibility of the happy path: 1/1 (single run, driver in `repl.mjs`).

Minor visual notes (subjective, art director to judge): the unloaded units and the ship overlap the Harbor sprite at that tile (sorting looks right but crowded). Fogged water is shown as a dark blue shroud on the whole lake before exploration, so the lake shape is visible while the Harbor placement correctly demands exploration.

## Environment and harness notes (not game defects)
- One run (the third scout attempt on Twinmere at about tick 1000) ended with Playwright "Target crashed" during an IndexedDB snapshot read; I did not reproduce it (4 later runs of similar length were clean). Unverified: could be the headless software GPU/memory. Record only.
- `unity/scripts/menu-geometry.mjs` `noSave.play` clicks the Bloodfang card instead of PLAY NOW at 360x640 (phone layout); at 360 I used the pixel position (180, 451). Harness issue, the lobby itself looks fine at 360 (`footman-360x640.jpg` was first captured with the wrong faction).
- The save snapshot read by `readWebMatch` lags the live state by up to several seconds; bank values in the console log are therefore lower bounds on time-to-afford.
- Camera: after a minimap tap the camera clamps to the map and the army does not follow; scouting to a lake took several minutes of driver time. Not rated as a defect (desktop/mobile players use the minimap and pan), but the Harbor flow on a fogged map needs a scout first, which no hint tells the player beyond "Explore that ground first."

## Pending / unverified
- Pixel 3 physical gates, Android emulator, WebKit: Pending.
- Barracks TRAIN row at 412/360; Harbor/ship panels at 360; third line at 320x568: not captured.
- Frame times, memory, touch-to-feedback latency: not measured.
- Unload on a second landmass, Port rally, ferry split with mixed groups: not exercised.

## Next action
Game Coder: AI-194, fix the selection panel's third line clip (F1) and the lobby map label (F2), then re-run this 412/360 capture (`.tmp/ai193/s3.mjs <view>` for the Footman and `repl.mjs` flow for the ship). Game design: confirm whether F3 income matches the AI-188 intent.

# AI-391 Live-build retest of e0ce0797 (Unity Web, phone portrait)

Role: Game Playtester. Date: 2026-12-23. Status: done, 1 High issue found. Evidence (uncommitted screenshots and drivers): `c:/projects/Ash and Iron/.tmp/ai-391/`.

## Build and environment

| Item | Value |
| --- | --- |
| Layer | Unity Web emulated mobile (live Render deploy). Not a physical Pixel 3, so no AI-011 gate is passed or failed. |
| URL | `https://ash-and-iron-unity.onrender.com/?art=atlas` |
| Build | Release build of main `e0ce0797` (as assigned). New sheet text "Tap a building, then tap the map to start placing." seen before testing. `Build/Web.wasm.unityweb` SHA-256 `0669c40f6c55ab6679d8c00b869dcbad237322d5d68d53af3d90c8dbc93eef8f` |
| OS / browser | Windows 10.0.19045, Playwright Chromium headless, D3D11 GPU |
| Viewport / input | 412x839, DPR 2, `isMobile`, `hasTouch`, emulated touch only, fresh context. No fixtures or save edits; state read from saved snapshots. |
| Matches | Four on Ashford Classic, Easy, about 12 minutes of match time in total; no single match reached 10 minutes. |

Tap coordinates below are CSS pixels with the camera at BASE.

## Results

| # | Item | Result | Count and notes | Evidence |
| --- | --- | --- | --- | --- |
| 1 | One tap picks a building | PASS | 4/4 with Farm; description and price shown, tile highlighted | `04-pick0..3` |
| 1 | Tap outside closes and starts placing, no placement, no order | PASS | 4/4; bank, building count and worker orders unchanged | `05-closed0..3` |
| 1 | Each map tap places one | PASS | 4/4 Farms in a row; placing ends by itself when wood runs out. Wall is different (drag, then CONFIRM) and was not completed | `90-place0..3`, `07-wall2` |
| 1 | STOP BUILDING ends placing | PASS | 4/4 or more; no stray order | `06-stopped0..3` |
| 1 | No red error before the first map tap | PASS | 4/4 | `05-closed0..3` |
| 1 | Info strip leaves the map visible | PARTIAL | Strip 59 px (y 248-307), sheet 311-660. About 147 px of 559 px map (26%) stays visible and the base is covered while the menu is open. One outside tap clears it. The hint is also repeated in the top bar | `03-sheet`, `04-pick0` |
| 2 | Idle soldiers beside the Town Hall can be tapped | PASS | 7/7 in one fresh start; 3/3 more earlier, just before a fight | `31-sold0..6` |
| 2 | Units at the Barracks door can be tapped | PASS | 4/4 Footmen | `60-door0..3` |
| 2 | Tapping the building selects the building | Barracks PASS, Town Hall **FAIL** | Barracks 4/4. Town Hall 4/9: the other 5 selected a unit hidden behind it (issue 1) | `60-door5..8`, `32-hall*`, `33-hidden*` |
| 3 | Trained workers stay idle | PASS | 3/3, idle for more than 8 s | `13-trained` |
| 3 | Finished builders stay idle | PASS | 3/3 | `08-pre-idle`, `55-preidle` |
| 3 | ALL IDLE TO WORK only with idle workers | PASS | Shown with 1 or 3 idle, hidden with 0 | `14-sent`, `56-afteridle` |
| 3 | Sends all idle, leaves busy alone, correct toast | PASS | 3/3 presses (7 workers); 2 presses had busy workers and left them alone. Toasts matched the orders | `09-idle-sent`, `14-sent`, `56-afteridle` |
| 3 | Button readable, row not crowded | PASS at 412 wide | Five equal buttons, two-line label fits | `13-trained` |
| 3 | SPLIT with 3 workers gives 1/1/1 | PASS | 4/4 by state | `36-split0..3`, `38-splittoast` |
| 3 | Rally on a resource gathers | PASS | 1/1 (new Peasant went to gold) | `52-rally` |
| 4 | Group Move leaves space | PASS | 6 units and 12 units: all at least 2 cells apart | `41`, `42-group-move2`, `62-move12` |
| 4 | Group Attack Move leaves space | PASS, one exception | 6 units: all spaced. 12 units: 11 spaced, one Footman diagonal to two others (probably terrain fallback, not checked) | `43-group-amove`, `63-amove12` |
| 4 | Fight reads better | Opinion: partly | Marching and arriving groups are easy to read. Melee at a building still piles up and units disappear behind roofs | `64-am3`, `66-fight0` |
| 5 | Edge arrow looks like an arrow and points correctly | PASS | 5 captured arrows, all toward the attack (down-left, down, left) | `71-arrow`..`75-arrow` |
| 5 | Tapping the arrow jumps to the attack | PASS | 4/5. The miss: the alert expired between capture and tap, and the tap hit the ground | `71-jumped`, `73..75-jumped`, `72-jumped` |
| 5 | Move and attack rings visible | PASS | Move 4/4 (green; one capture showed only the chevron), attack 4/4 (red) | `47-mv0..3`, `64-am0..3` |
| 5 | Damage numbers clear of HP bars and readable | PASS | Above the bars in all captures; fading numbers are faint | `64-am3`, `66-fight*` |
| 6 | Normal play on Easy | See issues | Facts for AI-390 below | |

## Issues, ranked

### 1. High. Units behind the Town Hall are unrecognisable, and they take the Hall's taps
All three starting Peasants stand behind the Hall. The player sees "3 IDLE" and no workers; their see-through silhouettes look like holes torn in the blue roof (`34-hall2x`, `01-start`).
Repro: new Ashford match, BASE, then tap the Hall body.
- (180,385), (165,385) twice, (209,358): a hidden Peasant is selected.
- (238,358): hidden Archer #14 is selected.
- (209,400), (200,375), (180,350), (170,330): Town Hall.

Suggested: spawn the starting workers in front of the Hall, and let the building win a tap on a fully hidden unit. Atlas art only was checked.

### 2. Medium. Wall placement: icon covers the STOP BUILDING label
Pick Wall and tap outside. With CONFIRM / STOP BUILDING / CANCEL in one row, the wall icon is drawn over the word "Stop" (`07-wall2`). Wall also needs a drag or two points plus CONFIRM, unlike the other buildings.

### 3. Low-medium. Rally line is drawn over the top bar
Select the Town Hall, Rally, tap the gold mine: a yellow line runs across the STONE counter (`54-rallyline`).

### 4. Low. Cosmetic
- Descriptions repeat the name: "Farm - Farm: ...", "Settlement - Settlement: ...".
- Success messages ("3 workers: 1 gold, 1 wood, 1 stone") use the same dark red banner as errors.
- The greyed LAST ATTACK button hangs over the top bar edge and the message line, and looks disabled.
- At one first hit with the camera away (tick 3460-3580) no banner or arrow appeared in two captures; probably the alert cooldown, not verified.

## Facts on Easy (for AI-390, no judgement)

| Match | Player activity | Defeat tick |
| --- | --- | --- |
| 1 | Built Farm and Barracks, queued Footmen late, never ordered the army | 4081 (3:24) |
| 2 | UI checks only, no production | 4058 (3:22) |
| 3 | 12 soldiers, held the first waves; army then left far east of the base | 5444 (4:32) |

In matches 1 and 2 the six starting soldiers, left idle, beat the first wave and were lost to the next one.

## Pending / unverified

- Widths of 360 and 320 px; default art (without `?art=atlas`); a completed Wall; a single 10-minute match.
- All Pixel 3 gates (touch latency, 48 dp, frame time, thermal): Pending, no device attached.

## Exact next action

Fix issue 1 (starting worker positions, and building-over-hidden-unit tap priority), then repeat the nine Town Hall taps above on a fresh Ashford match.

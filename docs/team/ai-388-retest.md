# AI-388 Live-build retest (Unity Web, phone portrait)

Role: Game Playtester. Date: 2026-12-23. Retest of the failures in `ai-379-playtest.md`. Evidence (uncommitted screenshots, drivers, logs): `c:/projects/Ash and Iron/.tmp/ai-388/`.

## Build and environment

| Item | Value |
| --- | --- |
| Layer | Unity Web emulated mobile (live Render deploy). Not a physical Pixel 3, so no AI-011 gate is passed or failed. |
| URL | `https://ash-and-iron-unity.onrender.com/?art=atlas` |
| Build | Release build of main `7a597c14` (verified by hash by the coordinator, not re-checked here) |
| OS / browser | Windows 10.0.19045, Playwright Chromium 159 headless, hardware GL (Intel UHD 630, D3D11), not SwiftShader as in AI-379; about 100 animation frames/s on the menu |
| Viewport / input | 412x839, DPR 2, `isMobile`, `hasTouch`; emulated touch only; fresh browser context. No fixtures or save edits; state read from the saved snapshot. |

Slow frames do not explain any FAIL below: the run used the GPU, and the wave numbers are counted in game ticks (20 per second).

## Results

| # | Item | Result | Count and notes | Evidence |
| --- | --- | --- | --- | --- |
| 1 | Menu collapses at once on picking a building | **FAIL** | The first tap on a tile only shows its description; the menu stays. It collapses on the second tap. Every pick needed two taps. | `18-tile1`, `19-tile2`, `17-buildsheet` |
| 1 | Each map tap places one building | PASS | 10/10 valid taps placed one building (4 of these in the scripted matches) | `20-map1`, `22-map3`, `41-b0..2` |
| 1 | STOP BUILDING ends placement | PASS | 4/4. The mode also ends by itself when a resource runs out ("Farm x3 placed. Need 20 stone.") | `46-placing0..3`, `47-stopped0..3` |
| 1 | No stray move order | PASS | 0 stray orders in 6 checked placements and 4 STOP taps. A map tap after STOP moves the still-selected workers, which is the normal "Tap to move". | state reads, `48-aftertap0..3` |
| 2 | Tap a unit with the build menu open | PASS | 4/4: menu closed, that footman selected, no order. A fifth try is not counted (the footman was in a fight). | `29-menu-unit0..3` |
| 3 | Double-tap selects same kind | PASS | 5/5 from no selection, 4/4 on an already selected unit ("3 Footmen", "2 Archers") | `36-dt0..4`, `38-sdt0..3` |
| 4 | Tap a building with an idle unit at its door | PASS, with a new defect | 6/6 farms selected with an idle Peasant at the site. The same rule blocks soldiers beside the Town Hall (issue 1). | `43-t0..5`, `39-t0..6` |
| 5 | Builders hammer visibly | PASS | Hammer changes pose between frames about 300 ms apart; progress bar fills | `24-h0..11` |
| 5 | Builders return to gathering | Known, being removed in AI-304 | Live build: 8/8 builders ended Idle after a player-placed building | match logs, state reads |
| 5 | New workers auto-gather | Known, being removed in AI-304 | Live build: trained Peasants showed `Gather` | `m-normal.jsonl`, `m-easy.jsonl` |
| 6 | SPLIT on the worker MORE page | PASS | 4/4 with 3 workers selected. With 1 worker it is absent (1/1, by design: needs 2 or more). See issue 4. | `12-split2..4`, `45-single-more` |
| 7 | Ashford Normal computer | PARTIAL | First wave matches; growth not observed; scout late or absent. Details below. | `m-normal.jsonl`, `passive.jsonl` |
| 8 | First wave survivable for a new player | PASS | Survived on Normal and on Easy with the Town Hall untouched. Both matches were lost around the 5 minute mark. | `m-normal-end`, `m-easy-end` |

Note for AI-304 (source read, not played): for player placements `FirstMatchBuildQueue` sets the worker to `Idle` when its queue empties, after `FinishBuild` has run. That matches the 8/8 above.

## Item 7: computer waves on Ashford

A wave is counted here as new units on the `Raid` order, sampled every 1 to 2 seconds; grouping them into waves is my reading.

| Match | Raid groups (tick: size) | Scout | Orc workers |
| --- | --- | --- | --- |
| Normal, passive player | 1520: 7; 2200-2320: 4 (one at a time); Defeat at 2933, so waves 3 and 4 were not observable | none by 2933 | 4 |
| Normal, defending player | 1520: 7; 2140-2340: 4; 3220: 2; 4740: 7; then single units 4860-5400 | set at tick 2740 (id 38) | 4 until about 3200, 9 at 3820, 10 at 4340 |
| Easy, defending player | 2140: 5; 2820-2940: 5; 3420-3780: 6; then singles and one group of 3 at 4940 | none by 6079 | 4, then 5 at about 3880, 6 at about 4080 |

Against the fixture (7, 5, 11, 13; first at 1500; scout about 2200): the first wave and its tick match, the second is close (4 against 5), and no group of 11 or 13 appeared before the player lost. The fixture uses a passive player; live, a passive player is dead before wave 3. Whether the scout came near the player's base was not observed.

## Item 8: balance judgement

Both matches were played by a scripted touch player acting like a plain new player: one worker each on gold, wood and stone, a Farm, a Barracks, a few more Peasants and Footmen, and Attack Move on whatever reaches the base. It is not a human, and there is one match per difficulty.

| | Normal | Easy |
| --- | --- | --- |
| First wave | tick 1520 (about 76 s), 7 units. Survived; Town Hall 1500/1500 | tick 2140 (about 107 s), 5 units. Survived; Town Hall 1500/1500 |
| Result | Defeat at tick 5688 (4:44) | Defeat at tick 6079 (5:04) |
| Gold gathered, player / Orc | 800 / 2625 | 875 / 2125 |
| Stone gathered, player / Orc | 1650 / 1325 | 1800 / 1050 |
| Units trained, player / Orc | 14 / 34 | 15 / 26 |

- The first wave is fair. The six starting soldiers plus three trained ones hold it.
- The loss comes from attrition: a second large group (with an Ogre on Normal) and a steady stream of single units wear the army to zero, then the Town Hall falls in about 15 seconds.
- What would have been needed: about three workers on gold from the start and continuous Footman training. Gold stayed near zero while over 1000 stone sat unused.
- Easy is not clearly easier for this style of play: it lasted 20 seconds longer. A new player who does not know gold is the limit will probably lose their first Easy match.

## New issues, ranked

### 1. High. Idle soldiers beside the Town Hall cannot be tapped; the Hall takes the tap
Repro: new Ashford match, tap BASE, tap the soldiers standing east and south of the Town Hall. 4 of 7 taps on soldier sprites selected "Town Hall #1" (`39-t0..6`, also `32-dt2`, `32-dt3`). The soldiers there start inside the Hall's footprint, so double-tap on them also fails until they are moved. Likely cause (source read): `FirstMatchTouchFlow.BuildingOverIdleUnit` applies to every idle own unit, soldiers included. Suggested: apply it only to workers, or only when the tap is on the building's art and not on the unit's sprite.

### 2. High. Picking a building still needs a double tap
Repro: Peasant, BUILD, tap Farm once. Nothing is placed and the menu stays. On screen: "Tap a building to see what it does. Tap it again to place it." (`17-buildsheet`). Source read: `BuildTileTap` returns after the first tap when `buildInfoKind != kind`; the text is `FirstMatchSheet.InfoHint`. The wanted flow is one tap to pick.

### 3. Medium. Computer waves do not visibly grow in live play, and single units trickle in
See the item 7 table. A player sees one or two real attacks and then a unit every few seconds. No scout on Easy in 6079 ticks.

### 4. Low-medium. SPLIT with three workers sends all three to gold
Repro: select Workers (3), MORE, SPLIT. The message says "3 workers split over gold, wood and stone." and all three gather gold (2/2). The source rule fills gold up to 3 before wood. With the three starting workers the button does not split.

### 5. Low. Red "Too close to another building." shows as soon as placement starts
The ghost starts on top of the Town Hall, so the error appears before the player has tapped the map (`46-placing0..3`).

Already known and not repeated: group moves ending in a clump (AI-382); edge arrow, order ripple and damage number position (AI-384).

## Pending / unverified

- Waves 3 and 4 with a passive player; whether the scout reaches the player's base.
- A human new-player match, and more than one match per difficulty.
- All Pixel 3 gates (touch latency, 48 dp targets, frame time, thermal): Pending, no device attached. Frame-time percentiles were not measured.

## Exact next action

Fix issue 1 (limit the building-over-idle-unit rule so soldiers beside the Town Hall can be tapped), then retest with `39-t` style taps on a fresh Ashford match.

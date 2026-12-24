# AI-422: playtest of main ddc48394 (web-build b4f0653c)

Date: 2026-12-24. Status: **In Progress**, stopped early because the computer was being turned off.

## Build and environment

- Frozen copy `.tmp/ai-422/web` served with `node serve.mjs 4269` (not the live link). SHA-256 `Web.wasm.unityweb` `f1a68773ecf78483a09b25604d1a902f38e7e1588b9e6cae7ee5633d31ab7ef8`, `Web.data.unityweb` `e49b49e6bf106c44ab4e6b7bf66d5223d8278490e8ad262d28166f7b47488246`.
- Layer: Unity Web, emulated mobile. Windows 10.0.19045, Playwright headless Chromium (d3d11), 412x915, DPR 2, emulated touch, normal input only. State read from the save. No physical phone.
- Drivers and screenshots (not committed): `.tmp/ai-422/` (`drv.mjs`, `do.mjs`, `bot.mjs`, `./d`).

## Matches

| Match | State | Result |
| --- | --- | --- |
| Human Easy, played as a newcomer from the screen (HOW TO PLAY read once) | Finished | **Victory** at tick 12707 (about 10.6 min of game time). 37 units trained, 46 kills, 27 losses. |
| Dwarf Normal, script player | Finished | **Victory** at tick 4746 (about 4 min). One attack of 13; own Hall untouched at 1725. |
| Undead Normal | **Not started** | |
| Any check at 360x640 | **Not done** | |

## Verdicts

| Point | Verdict | Evidence / not judged |
| --- | --- | --- |
| 1. AI-419 goal | Pass for what was seen | Goal line and arrow at start (`e-000`), faded after about 7 s; back after reload and RESUME (`e-041`); enemy HQ bar in the final attack (`sheet-f3`, `e-080`); yellow ring on both minimaps with the camera away (`e-030`). **Not verified:** that the line goes at the first order (it had already faded before my first order). |
| 2. AI-405 alert | Pass for what was seen | One "Units under attack!" arrow banner on a real hit (`e-030`, `sheet-w1`), then LAST ATTACK. No warning seen before raiders hit. **Not tested:** tap on the alert. |
| 3. AI-415 / AI-397 | Partial | 14-frame walking burst: no jump or slide visible (`sheet-w1`); the column strings out and FOLLOW stays with the rear while the front fights off screen. Fight seen only in the enemy base. **Not judged:** turning round, a fight beside an own Hall. Single screenshots cannot judge smoothness at real frame rate. |
| 4. AI-054 sound | Partial | See below. **Not judged:** how anything sounds, fog silence, siege, defeat. |
| 5. AI-399 art | Partial | Dwarf Hall idle reads as a gate in a mountain (`d-000`). **Not seen:** construction, damaged Hall, Undead Crypt, Graveyard, Settlement. |
| 6. AI-404 Easy | **Pass**, the newcomer won | One match. |
| 7. Memory / console | Partial | Stable over two matches (below). Three in a row not done (a page reload sat between the two, for the sound setting check). |
| User decisions | Held where seen | Builders stayed idle after building; "Population full" with no farm hint; no warning before an attack; placing repeated until STOP BUILDING. |

### Sound (counted AudioBufferSource starts; cue named from buffer length and zero crossings)

- Started in play: sword (3 variants), arrow shot and hit, death (3), collapse, alarm, victory, hammer, place, built, trained, order ok / refused, race selection, button tap, gold.
- Unity issues two start calls on the same channel per play; they are merged here. Busiest window in match 1: 4 battle starts in 100 ms, 9 in 1 s (the rule says at most 8 per second; measured on the browser clock, so not treated as a defect).
- SOUND OFF: no starts on later taps (one stray entry right after switching), and still OFF after a reload. LOW: volume 0.4, still LOW after a reload. The button exists only in the main menu's settings, not in the in-match menu.

### Memory and console

| Point | GL live MiB (peak) | wasm MiB | JS heap MiB |
| --- | --- | --- | --- |
| Fresh menu | 21.5 | 96.7 | 50.7 |
| Human match | 109.1 to 109.4 (110.4) | 96.7 | 52 to 57.6 |
| Menu after it | 109.4 | 96.7 | 56.2 |
| Dwarf match, after a reload | 109.4 to 109.7 (112) | 96.7 | 54 to 55 |

Console: `screen.orientation.lock() is not available on this device` (NotSupportedError) recurs, expected in headless; a few 404s whose URL was not captured. No page errors or game exceptions.

## Defects, by cost to the player

1. **The enemy headquarters and buildings turn see-through during the final attack** (roof fade). The thing you are told to destroy is hard to make out among the trees. Repeat: any match, attack-move onto the enemy HQ with several melee units, look while they fight beside it (`e-080`, `sheet-f3`). How bad it looks is a judgement for the art director.
2. **The first map tap after picking a building places nothing** (3 of 3: Farm, Barracks, Guard Tower). It only closes the sheet; the next tap places. Repeat: select workers, Build, tap Farm, tap open ground once: "Placing Farm, 0 placed". The sheet does say "then tap the map to start placing", and the code does this on purpose (`ConsumesWorldTap`), but the user's rule is one tap picks and each tap places. Needs a decision.
3. **Crowded units of one kind merge into a blob** and cannot be counted or picked apart (Footmen at a Barracks door `e-060`, Dwarf Delvers and Ironbreakers `d-000`, `d-002`).
4. Possible click, unverified by ear: the decoded `order_ok_2` buffer has 38 samples above full scale (peak 8.1) near its end in headless Chromium; the source WAV peaks at 0.22.

Observation, one match by a script player, not a defect: Dwarf Normal fell to a single attack of 13 units four minutes in.

## One exact next action

game-playtester: serve `.tmp/ai-422/web` on 4269, start `node drv.mjs` in `.tmp/ai-422`, play Undead Normal with `./d bot.mjs '{"secs":300,"tag":"u"}'` (view Crypt, Graveyard, Settlement, a damaged own Hall, turning round), then repeat the start, alert-tap, goal-after-first-order and HUD checks at 360x640 (`./d "size:360,640"`).

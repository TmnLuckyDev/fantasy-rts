# AI-422: playtest of the live builds (main ddc48394, then a7f06ba4)

Date: 2026-12-24. Role: Game Playtester. Status: **Done**, with the gaps listed under "Not judged".

## Builds and environment

| | Build A (first session) | Build B (second session) |
| --- | --- | --- |
| Source | main `ddc48394` (web-build `b4f0653c`) | main `a7f06ba4` (adds AI-416 to AI-418) |
| Frozen copy, port | `.tmp/ai-422/web`, 4269 | `.tmp/ai-422/web2` (copied from `.tmp/ai-416/unity/Builds/Web`), 4270 |
| `Web.wasm.unityweb` SHA-256 | `f1a68773ecf78483a09b25604d1a902f38e7e1588b9e6cae7ee5633d31ab7ef8` | `3ddf29aa454ec62e8fbbe43bc092c25c385afe0d083158b7db73e9cb92118803` |
| `Web.data.unityweb` SHA-256 | `e49b49e6bf106c44ab4e6b7bf66d5223d8278490e8ad262d28166f7b47488246` | `3f5414e349097949295dc9c9a2f8adbb3ee957c1ad99b15be435b257e28b596b` |

Layer: **Unity Web, emulated mobile**. Windows 10.0.19045, Playwright headless Chromium (d3d11), DPR 2, emulated touch, 412x915 and 360x640, normal input only. State read from the save. No physical phone and no live-link traffic. The headless browser runs slower than real time, so times are save ticks (20 per second).

Drivers and screenshots (not committed): `.tmp/ai-422/` (`drv.mjs`, `./d`, `bot.mjs`, `wall.mjs`, `hold.mjs`, `ord.mjs`, `al.mjs`). Screenshot names below are files there.

## Matches

| Build | Match | Result |
| --- | --- | --- |
| A | Human Easy, played as a newcomer from the screen (HOW TO PLAY read once) | **Victory**, tick 12707 (about 10.6 min). 37 trained, 46 kills, 27 losses. |
| A | Dwarf Normal, script player | **Victory**, tick 4746 (about 4 min), one attack of 13; own Hall untouched. |
| B | Undead Normal #1, script player, then my wall, map and alert tests | **Defeat**, tick 5808. I had sent the army away for the tests and did not rebuild it, so this is no balance evidence. |
| B | Undead Normal #2, script player | **Defeat**, tick 6481. One attack of 21 took the enemy Town Hall to 342 while the script left home undefended. |
| B | Human Easy at 360x640, feature checks only | Not played to the end. |

Two script defeats do not show whether Undead is weaker: the script does not keep a home guard. No human-judged Undead match was won or lost.

## Verdicts

| Point | Verdict | Evidence |
| --- | --- | --- |
| 1. AI-419 goal | **Pass** | Line and arrow at start (`e-000`, `s-002`); dims at the first order (`u-001`, `u-002`); back after reload and RESUME (`e-041`); enemy HQ bar in the final attack (`sheet-f3`, `e-080`); yellow ring on both minimaps with the camera away (`e-030`, `al360-before`). |
| 2. AI-405 alert | **Pass** | One arrow banner on a real hit, then LAST ATTACK. Tapping it goes to the site at 412 (`al-before`, `al-after`) and 360 (`al360-*`). With a map open it shows as the top line. No warning before any raid hit. |
| 3. AI-415 / AI-397 walking and fighting | **Pass as far as bursts can show** | Walking out and turning round (`sheet-t1`, `sheet-t2`, `sheet-w1`): no jump or slide seen; the group strings out. Beside an own Hall, units behind it show as outlines (`sheet-uh`). Telling fighters apart in a crowd is weak (defect 2). Smoothness at real frame rate cannot be judged from screenshots. |
| 4. AI-054 sound | **Pass for starts and settings** | See below. |
| 5. AI-399 art | **Partial** | Dwarf Hall idle reads as a gate in a mountain (`d-000`). Undead Graveyard, Crypt and Settlement are distinct on the map (`u-003`, `sheet-pan`). Damaged and under-construction Dwarf Hall **not seen**. |
| 6. AI-404 Easy | **Pass**, the newcomer won | One match. |
| 7. Memory and console | **Pass** | Below. |
| AI-416 walls | **Pass** | A drag straight from the open sheet draws and builds on release (5 pieces at 412, 9 at 360); a tap builds one; second finger, system cancel and lifting over the HUD (bottom block, minimap) build nothing and say "Wall canceled. Nothing built." (`w1-*` to `w5`, `s7-*` to `s9-*`). |
| AI-417 map orders | **Pass** | Attack Move by floating minimap, strip tile and large map all gave orders, pinged and disarmed at 412 (`m1` to `m3`). At 360, a tap on the enemy's red square on the large map ordered through the fog (`s17`); strip tile worked (`s14`). Two taps on unexplored or blocked cells said "That ground is blocked. Tap open land." and stayed armed (`s13`, `s15`). |
| AI-418 hold and drag | **Pass** | Hold then drag selected at both sizes (`h1-*`, `s12`); 8 of 8 quick drags panned (`sheet-pan`). One earlier drag by my driver became an empty box; not reproduced. |
| User decisions | **Held where seen** | Builders stayed idle after building; "Population full" with no farm hint; no warning before an attack; placing repeats until STOP BUILDING. |

The first map tap after picking a building only closes the build sheet. That is the flow the user asked for (the sheet says "then tap the map to start placing"), so it is not a defect; an earlier draft of this report listed it.

### Sound

Counted `AudioBufferSource` starts; each cue named from its buffer length and zero crossings. Nobody can hear in this set-up.

- Started in real play: sword (3 variants), arrow shot and hit, death (3), collapse, alarm, victory, defeat, hammer, place, built, trained, order ok and refused, race selection, button tap, gold.
- Unity issues two start calls on one channel per play; they are merged here. Busiest window: 4 battle starts in 100 ms and 9 in 1 s (rule: 8 per second; measured on the browser clock, so not treated as a defect).
- SOUND OFF: no starts on later taps, and still OFF after a reload. LOW: volume 0.4, still LOW after a reload. NORMAL restored.
- The button is only in the main menu's SETTINGS. The in-match MENU has PAUSE, SAVE and NEW (`s20`), so muting mid-match means leaving the match.

### Memory and console

| Build and point | GL live MiB (peak) | wasm MiB | JS heap MiB |
| --- | --- | --- | --- |
| A, fresh menu | 21.5 | 96.7 | 50.7 |
| A, Human match, then menu | 109.4 (110.4) | 96.7 | 52 to 58 |
| A, Dwarf match (after a reload) | 109.7 (112) | 96.7 | 54 to 55 |
| B, fresh menu | 21.5 | 96.7 | 53.9 |
| B, after Undead #1 | 118.4 (120) | 96.7 | 88.5 |
| B, after Undead #2 | 118.5 (120.4) | 96.7 | 65.3 |
| B, third match in a row, resized to 360x640 | 103 (129 during resize) | 96.7 | 62.6 |

Three matches in one page on build B: no growth. Console: `screen.orientation.lock() is not available on this device` recurs (expected headless) and a few 404s whose URL I did not capture. No page errors or game exceptions.

## Defects, by cost to the player

1. **The enemy headquarters and buildings turn see-through during the final attack.** The thing you are told to destroy is hard to make out. Seen on build A. Repeat: any match, attack-move onto the enemy HQ with several melee units and look while they fight beside it (`e-080`, `sheet-f3`). How bad it looks is for the art director.
2. **Crowded units of one kind merge into a blob** and cannot be counted or picked apart. Repeat: let Footmen stand at a Barracks door (`e-060`), or start a Dwarf or Undead match and look at the three workers left of the headquarters (`d-000`, `u-001`).
3. **The floating minimap is very small to order on at 360x640**: the whole map is about 80 by 30 px, about 1 px per cell. The large map is fine. Repeat: 360x640, select the army, ATTACK MOVE, try to hit a chosen spot on the floating minimap.
4. **The wall instruction is cut off at 412x915 while LAST ATTACK is shown**: the button narrows the top line, it wraps to three lines and "STOP BUILDING ends it" is clipped. Repeat: after an attack, pick Wall and drag (`w1-draw`).
5. **A building placed one cell behind a taller one is nearly invisible** (a Settlement behind the Crypt, `u-042`).
6. **Possible click, unverified by ear:** the decoded `order_ok_2` buffer has 38 samples above full scale (peak 8.1) near its end in headless Chromium (build A and B); the source WAV peaks at 0.22.

Small: HOW TO PLAY says "Armed MOVE also takes a tap on a map"; ATTACK MOVE does too.

Observations, not defects: the Dwarf Normal computer fell to one attack of 13 four minutes in (one script match); the Necropolis at 52 % health showed no damage I could see (`u-051`).

## Not judged

- How anything sounds, and whether fights far from the screen or under fog are silent (not measured); siege sound (no siege units).
- Damaged and under-construction Dwarf Hall; damaged Undead buildings.
- Frame rate, smoothness, touch latency, hold time with a real thumb, finger covering the wall end, real system cancel: need a physical phone.
- Online play.

## One exact next action

game-art-director: look at `.tmp/ai-422/e-080.png` and `sheet-f3.png` and decide whether the headquarters should keep more than its faded look while it is being attacked (defect 1); propose a card for it.

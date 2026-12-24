# AI-145 gameplay verdict (2026-12-24)

**Verdict: NOT YET.** The match itself plays well. Three things should be fixed first; all are size S.

## Build, references, method

- Build: `.tmp/gate-build` (main 0bb89a5e, stated equal to the live site). `Web.wasm.unityweb` SHA-256 `90e608e4...8d7`, `Web.data.unityweb` `9615d4e9...374`.
- Served on 127.0.0.1:4263. Headless Chromium with GPU (60 fps at start), emulated touch, DPR 2, 412x915 and 360x640. Normal touch input only; state read from the saved snapshot.
- Reference: Phaser source (`src/server/computer.ts`) and project decisions. The live reference game was **not played** in this gate.
- Screenshots: `.tmp/ai-145-shots/play/`. "t" below is match time (tick / 20).
- My taps came with pauses of several seconds, so early losses are partly slower reactions than a player's.

## Journey

| Step | Result |
|---|---|
| Menu, PLAY NOW (Ashford Classic, Normal, Orc) | 1 tap, works |
| Gather with SEND IDLE | 1 tap, but no worker goes to gold (finding 2) |
| Build (BUILD, press, lift, STOP BUILDING) | 412x915: 4 farms in 5 presses. 360x640: only a refused red spot and STOP BUILDING tried; the reason was shown |
| Train | Recruit, +1 or +5: 25 units queued in 6 taps; a tap outside closes the sheet |
| Groups 1 and 2, DESELECT | Work; save and recall are 1 tap |
| Fight | 11 defenders held the first wave, Town Hall untouched; damage numbers, health bars, alert arrow |
| Save, close page, reopen, RESUME | Works; group 1 kept; menu shows 1:01 played |
| Victory | Reached at 6:36, **against Dwarf, not Orc** (my driver had cycled the OPPONENT button). Against Orc: no win (two defeats while building and training, the others passive or a broken driver script) |
| Result, PLAY AGAIN / BACK TO MENU | Works with no sheet open. **Dead when a sheet was open** (finding 1) |

## First five minutes

- **Something worth doing:** yes. Gather, farm, barracks, train and hold the first wave (arrives about t 1:40).
- **Orders acknowledged at once:** yes. Marker and "Group move accepted (6 units)" were on the first frame captured about 60 ms after the tap (`360-14-moveack.png`). This is not a latency measurement.
- **Fight readable:** yes while it is on screen. No words when a sheet or the large map covers it (finding 3).
- **Groups and build flow under pressure:** yes.

## Findings, by effect on the player

### 1. Result screen is a dead end if a sheet was open when the match ended (S, blocker)

- Evidence: 360x640, Recruit open, idle until Defeat at tick 3114. PLAY AGAIN (94,366) and BACK TO MENU (266,366) did nothing: `360-28-menu.png`, `360-32-backmenu.png`, again in `360-43-again.png`. Control run with no sheet: the same tap started a new match (`360-51-again-clean.png`). Only a page reload got out.
- Likely cause, from source and not proven by a fix: `Update` returns at `flow.Blocking` (`FirstMatchRuntime.cs` about line 186) before `SelectionUpkeep` can run `CloseSheet`, and the open sheet still claims touches inside its rectangle, which covers both buttons.
- Smallest fix: close any sheet and the large map when the outcome is set (or before the blocking return).
- Retest: lose with Recruit open, and with the build list open, at 360x640 and 412x915; both result buttons work. 412x915 was not reproduced, and the large map alone was not tested.

### 2. SEND IDLE leaves the army without gold income (S)

- Evidence: first press gives "3 workers: 1 wood, 2 stone" (`412-02-sendidle.png`, t 0:07). First match: 25 gold gathered against the computer's 850; stone and wood piled up (375 to 805) while gold stayed 0 after one order of four Footmen ("4 of 5 Footmen queued", `412-19-plus5.png`, t 2:20).
- Cause: `FirstMatchWorkers.PlanIdle` picks by stock. The start stock of 300 gold ranks gold last, and the workers then stay on wood and stone.
- Smallest fix: when no worker is on gold and gold is reachable, the first idle worker takes gold. It stays one button and workers still never start by themselves. The AI-304 split fixture expectation will change.
- Retest: a fresh match, SEND IDLE once: at least one worker on gold.

### 3. No "under attack" words while a sheet or the large map is open (S)

- Evidence: 360x640, large map open and then Recruit, Town Hall falling from 71% to 50%: the top line reads "Selection cleared." (`360-21-underattack.png`, `360-23-recruit-underattack.png`, t about 2:10). The only cue is the HQ bar.
- Cause: the alert is shown only for an attack outside the camera's land view; a sheet over that view does not count.
- Smallest fix: while a sheet or the large map is open, treat every live alert as off screen for the top line.
- Retest: open Recruit, let the base be hit: the top line says "Base under attack!".

### 4. STOP BUILDING with nothing placed says "Farm x0 placed." (S, cosmetic)

- Evidence: `360-07-stopped.png`. Fix: show nothing, or "Nothing built."

## Matter of taste or design, not counted against the build

- **Normal is harsh for a first match.** A passive player loses the six starting units to the first wave and the Town Hall at about 2:36. The first wave time and size (75 s, 7) match Phaser's Normal, so this is parity.
- Gold, wood and stone pile up late (4,800 gold at victory) with one Barracks.
- The large-map inset covers part of the land while a second small map sits in the bottom bar. For the art director.
- "Tap a building to read about it." is shown twice on the build list.
- A Town Hall that turns see-through under attack reads like a placement ghost (`412-21-base.png`).

## Observed but not established

- One attack-move of 14 units from base to the Orc side arrived strung out (x 46 to 67) and died to about 9 defenders. 37 units won. I did not compare group travel with Phaser, so this is a retest item, not a finding.

## Could not judge

- A real phone: finger occlusion of the silhouette, thumb reach, accidental taps, text legibility in the hand, safe areas, heat and frame rate.
- iOS Safari, DPR 3, Android build, sound and haptics, backgrounding the app.
- Pinch zoom, two-finger pan, wall drag, box select, online play (not exercised).
- Hidden-target rejection and the 0, 2, 1 fog sequence as a deliberate test (the map was black before scouting and the enemy base was not shown).
- MENU contents PAUSE and NEW were not exercised. The match keeps running while the MENU is open.

## Gate by criterion

| Criterion | Verdict |
|---|---|
| Early economy and first recruit | revise (finding 2) |
| Selection, groups, movement | pass (emulation) |
| Fight readability | revise (finding 3) |
| Scouting and fog | unverified |
| Save and resume | pass |
| Defeat, victory, play again | revise (finding 1); victory against the default Orc opponent unverified |
| Physical phone | unverified |

## Handoff

- Game coder: findings 1 to 3, one card.
- Playtester: the three retests above, then one Human against Orc victory on Normal.
- **Exact next action:** fix finding 1 (close sheets and the large map at the outcome) and rerun the 360x640 and 412x915 result-screen retest on the new build.

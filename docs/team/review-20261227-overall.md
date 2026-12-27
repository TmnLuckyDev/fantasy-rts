# AI-474 overall review, 2026-12-27

Build: frozen main d0322380 (`.tmp/cand-m470`), served locally on port 4297 (4295 was taken by another agent's server). Headless Chromium, software drawing, touch, 360x640 and 412x915. Not device evidence. One reviewer; the 2026-12-25 scores came from four, so a change of 1 in a single area can be reviewer difference.

Played: Easy from the menu as a new player (lost 6:12), Normal Human vs Orc with Barracks, Farm and recruiting (lost 4:33), starts of all five races, Ironbreak Pass, menus, hero choice, settings, in-match menu. Staged by editing the save: two crowd fights and one victory. New scores were set before reading the four old parts. Pictures are beside this file.

## 1. Scores (old to new)

| Area | Old | New | One reason | Picture |
|---|---|---|---|---|
| Crowding | 4 | 5 | Slim top bar; selected units, pills and messages still take much of 360x640 | 05-tap-worker |
| Reading | 5 | 6 | Larger labels and painted icons; costs still small | 10-buildlist |
| Buttons and thumb | 5 | 6 | Big command grid; MENU and BASE about 43 px and far from the thumb | 04-start-6s |
| Selecting and orders | 7 | 7 | Army, Workers, Deselect and messages work | 23-army |
| Camera and minimap | 4 | 4 | Big map is mostly empty panel; camera goes into black | 33-bigmap, 86-camera-dark |
| Build flow | 8 | 8 | Info, BUILD, silhouette, lift to place | 14-placed |
| Recruiting and groups | 7 | 7 | +1/+5 clear; the unit row itself is dead | 17-recruit2 |
| Feedback | 7 | 7 | Plain messages, but they stack over the field | 18-plus5 |
| Menus | 5 | 6 | LATER boxes gone, real in-match menu; map and opponent only cycle | 45-settings |
| Accessibility | 3 | 3 | Sound level only; AI-473 not in this build | 45-settings |
| Economy | 5 | 6 | Room to train now (10/14), one-button work; nothing suggests more workers (computer gathered 2725 gold to my 825) | 63-def |
| Building and production | 7 | 7 | Missing building is stated | 08-recruit |
| Control | 6 | 6 | No hold order; own-unit drag draws a box instead of panning | 77-crowd-centre |
| Combat choice | 4 | 4 | No visible reason to pick one unit over another (AI-052; not measured by me) | 57-recruit-scroll |
| Heroes | 5 | 6 | Hero from the start and a clear picker; skill has little presence | 42-hero |
| Race difference | 5 | 5 | Looks differ; identical start layout and army count | 66-orc, 70-* |
| Computer | 4 | 4 | Easy beats a passive-minded beginner in about 6 minutes, Normal a modest player in 4.5 | 39-later, 63-def |
| Maps and scouting | 6 | 6 | Fog and hidden base work; no preview, little to scout for | 59-bigmap |
| Pace | 4 | 4 | Hall falls before a second phase; army far away cannot get back | 61-march |
| Player against player | 4 | 4 | Not judged; old score carried | none |
| Style | 5 | 6 | Coherent painted world, weaker than the menu painting | 04-start-6s |
| Units | 5 | 5 | Footmen from behind read as figures with blue wings | 56-units-zoom |
| Buildings | 6 | 7 | Clear, distinct painted Halls per race | 70-dwarf, 70-undead |
| Terrain | 3 | 4 | Better ground and trees; large flat dark areas | 82-othermap |
| Races and colours | 5 | 6 | Five colours and Hall shapes read at once | 66-orc, 70-elf |
| Combat effects | 4 | 4 | Numbers, rings and arrows; bodies barely act | 37-wave2 |
| Phone readability | 5 | 5 | Calm scenes good, fights a heap | 76-crowd (staged) |
| HUD graphics | 5 | 6 | Painted resource and command icons | 09-workers |
| Consistency | 4 | 5 | Icons and units now match better; flat panels remain | 67-ingame-menu |
| First impression | 6 | 7 | Title now visible at both sizes, strong backdrop | 41-menu-412 |
| First five minutes | 5 | 5 | Goal line only; how to train and where to go are left to the player | 04-start-6s |
| Fun | 4 | 4 | Build, wait, get overrun | 39-later |
| Clarity in fights | 4 | 4 | Own and enemy melt together; enemies look washed out | 61-march, 74-crowd |
| Reward | 3 | 3 | Gold word and a table; AI-472 not in this build | 80-win |
| Play again | 4 | 4 | "Play again on Easy" helps; nothing else pulls | 63-def |
| Stability | 8 | 8 | No page or console errors in this session; online not run | none |
| Loading | 4 | 5 | Build folder 19.2 MB (was 22.5); menu in 7 s locally, not throttled | 01-first-360 |
| Finished product | 5 | 5 | Works end to end; fights, endings and pace feel unfinished | 76-crowd |

| Group | Old | New |
|---|---|---|
| Interface (10) | 5.5 | 5.9 |
| Gameplay (10) | 5.0 | 5.2 |
| Art (9) | 4.7 | 5.3 |
| New player (9) | 4.8 | 5.0 |
| All 38 | 5.0 | 5.4 |

What changed: art and interface rose (icons, buildings, title, in-match menu, population). Fun, pace, computer, fights and reward did not move.

## 2. Faults

| ID | Sev. | Fault and exact steps | Seen |
|---|---|---|---|
| F1 | Medium | Big map is nearly unusable: start a match, tap Map. The wide world is letterboxed in a tall panel; explored land is about a tenth of its width. | Every opening (Classic, Ironbreak), 360 and 412 |
| F2 | Medium | Tap a dark part of the big map (Ironbreak, about 206,667 at 412x915), close it: the view is almost all black (86-camera-dark). BASE recovers. | 1 of 1 tried; also reported 12-25 |
| F3 | Medium | Recruit: tap a unit's row, not +1: nothing happens and nothing says why (17-recruit2). | 1 of 1 |
| F4 | Low | Select the Town Hall while your hero lives: hero buttons show only a red price; the Recruit sheet says "One hero at a time" (92-hall-tap vs 57-recruit-scroll). | 1 of 1 |
| F5 | Low | In a match choose Menu, Main menu: the lobby shows both RESUME and BACK TO MATCH (68-mainmenu). | Every time (4) |
| F6 | Low | First paint of the lobby at 412x915 showed a building as the Hollow Legion icon; correct later (41-menu-412). | Once |
| F7 | Low | "Units under attack!" box lies over the Hall and units (71-crowd0, 72-crowd1). | 2 of 2 staged |
| D1 | Question | A drag starting on an own unit or building draws a box, by design (AI-212/418). In a crowded base that blocks panning: "No units in the box". | 2 |

## 3. Ten next steps (best gain for effort first)

Scores are estimates. Items already in work (AI-052, 107, 468, 469, 470, 472, 473) are left out.

| # | Step and what the player notices | Raises | Size | Likely files | Decision |
|---|---|---|---|---|---|
| 1 | Big map fills its panel around explored land; a tap on black goes to the nearest explored spot | Camera/minimap 4 to 6 | S/M | FirstMatchMiniMap.cs, FirstMatchHud.cs | no |
| 2 | Row tap trains one; hall says "one hero at a time"; MENU and BASE 48 px | Recruiting 7 to 8, buttons 6 to 7 | S | FirstMatchRuntime.Recruit.cs, FirstMatchCommandCard.cs, FirstMatchHud.cs | no |
| 3 | One message slot at the top, no stacking, alert never over the Hall | Crowding 5 to 6, feedback 7 to 8 | S | FirstMatchHud.cs, FirstMatchAttackAlert.cs | no |
| 4 | An ending that feels like one: centred, own hero and banner art, one line on what decided it | Reward 3 to 4, play again 4 to 5 | S | FirstMatchResultScreen.cs | no |
| 5 | Footman, pikeman, archer recognisable by shape; idle soldiers face the camera | Units 5 to 6, fight clarity 4 to 5 | M | FirstMatchAtlasArt.cs, FirstMatchKindArt*.cs, FirstMatchMotion.cs, art bake | no |
| 6 | Attack lunge, hit flash that keeps side colour, a visible fall, a larger hero skill effect (coordinate with AI-469) | Combat effects 4 to 6, fun 4 to 4.5 | M | FirstMatchCombatFx*.cs, FirstMatchMotion.cs | no |
| 7 | Painted fog and a start camera with less dead black | Terrain 4 to 5, first impression 7 to 7.5 | S/M | FirstMatchRuntime.cs (camera), FirstMatchTerrainArt.cs | no; must not show hidden mines |
| 8 | Menus: pick map and opponent from a list with size and one line each, plain settings words, one resume button | Menus 6 to 7 | S/M | FirstMatchSetupScreen.cs, FirstMatchSettingsScreen.cs, FirstMatchFlow.cs | only if a land-shape preview is wanted |
| 9 | The Town Hall shoots weakly at attackers, so a returning army has time to arrive; waves unchanged | Pace 4 to 5, fun +0.5 | M | Simulation/FirstMatchSimulation.cs, FirstMatchCombat.cs, room version | **yes** |
| 10 | Human and Orc each get one signature trait the other lacks | Race difference 5 to 6 | M | Simulation/FirstMatchRaces.cs, race card text | **yes** |

## Not judged

Real phone, frame rate (software drawing, about 12 fps measured), sound, thumb feel, real opponents and every online screen, colour blindness, balance and counters, siege, ships, research, tiers, mid and late game, a victory earned by play. At 12 fps one of my fast swipes was read as a box selection; it may have started on a unit (D1), so check gesture feel on a weak phone.

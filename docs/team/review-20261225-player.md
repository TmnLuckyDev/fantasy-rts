# Ash & Iron review, 2026-12-25: new player, whole experience

Role: Game Playtester. Build: http://127.0.0.1:4264/ (frozen copy, main 0725402f per brief; I did not hash the wasm). Layer: Unity Web, emulated mobile in headless Chromium with software drawing, Windows 10. Phone 360x640 DPR 2 with touch; menu and settings also 412x915; desktop 1366x768 menu and match start only. Pictures are in this folder.

How I played
- I read no design documents or game code before playing.
- Between my commands I held back requestAnimationFrame, so my slow tool time did not count as match time. I still had far more time to think than a real player.
- I read the saved state and the console to check numbers and to verify what I saw.
- My driver had a few slips of my own (STOP pressed by mistake, a touch left down, wrong list row). They are not counted as game faults.

## Scores

| Area | Score | One reason | Evidence |
|---|---|---|---|
| First impression and menu | 6 | Attractive painted backdrop and clear buttons, but at 412x915 the lobby panel hides the game's title, and SETTINGS shows "NOT IN THIS BUILD YET ... LATER" boxes. | 02-menu.png, 93-412-menu.png, 95-settings.png |
| Understanding the first five minutes | 5 | Goal banner, hint line, SEND IDLE and building info are good, but nothing tells a new player what to build first or how soon the enemy arrives. | 10-m1-start.png, 16-barracks-info.png |
| Fun | 4 | Normal crushed me in 3:13; the Easy win (about 10.5 min) was mostly waiting and blind marching with one good siege at the end. | 32-end.png, 72-victory.png |
| Clarity in fights | 4 | Melee piles into one red mass where I could not count or pick out units, although the HQ bar and "Units under attack!" help. | 31-fight.png |
| Progress and reward | 3 | A win gives a gold word and a statistics table, with no match time, record, unlock or next goal. | 72-victory.png |
| Wish to play again | 4 | After two losses with no explanation I would have left; after the win nothing pulls me back except another race. | 32-end.png |
| Stability and errors | 8 | 0 page errors and 0 console errors over all matches, including an online room, join and surrender; only warnings (missing Content-Length, GPU stall in software drawing, deprecated FS sync). | console.log |
| Loading time | 4 | 22.5 MB download: menu ready after 2.9 s locally, 19.2 s at 10 Mbps and 46.2 s at 4 Mbps (emulated, 60 ms latency, cold cache). | 94-loading.png, loadtime.mjs |
| Overall as a finished product | 5 | It works from menu to victory and online, but balance, fight readability and reward feel unfinished. | 31-fight.png |

### Per area: what works, what costs most, what lifts it one point

| Area | Works | Costs the most | One point up |
|---|---|---|---|
| Menu | Five factions are easy to tell apart; PLAY NOW is obvious; defaults are sensible. | Title hidden on the larger phone; unfinished "LATER" boxes. | Keep the logo visible at all sizes and remove the LATER boxes. |
| First minutes | SEND IDLE ("1 gold, 1 wood, 1 stone"), building info with BUILD, silhouette with "site is clear" / "Explore that ground first". | No opening direction; HOW TO PLAY is a text wall with "Armed MOVE also takes a tap on a map". | Rewrite HOW TO PLAY as a short opening order (workers, barracks, soldiers, defend, attack). |
| Fun | Fast economy, +5 recruiting, a real counter-attack. | Early wave on Normal; long march; soldiers leaving the target to chase. | A first match that a beginner can survive. |
| Fights | Health bars, damage numbers, attack rings, alert arrow, minimap. | Units stack; enemy tint covers shapes. | Spread melee units so each body can be seen. |
| Reward | Clean statistics table; online offers REMATCH. | Nothing is remembered or earned. | Show match time, best time per difficulty and a next challenge. |
| Play again | Five races, three difficulties, online. | No reason given to return. | Same as reward. |
| Stability | No errors, online connected at first try. | Only one session on one machine. | Long-session and phone evidence. |
| Loading | Honest percentage bar. | Size, and a plain dark screen while waiting. | Halve the download. |
| Overall | Coherent look, complete loop. | The points above. | Fix balance for beginners and fight readability. |

## Three moments that hurt most

1. **My effort changed nothing on Normal.** Match 1: I put workers to work, built barracks and farm, trained 5 footmen, and lost at tick 3871 (3:13). Two earlier matches where I gave no orders (my tool stalled) ended after about 193 s and 203 s. Pictures: 06-now.png (idle), 32-end.png (playing).
2. **The fight that lost the match was unreadable.** Enemies and my workers overlapped on top of the barracks as one red blob, while HQ fell from 45% to 15%. Picture: 31-fight.png. My army had already been lost off screen (pop 10/10 to 6/10, one footman at 16 hp far from home); the screen showed a LAST ATTACK button and a lower pop number.
3. **My army walked away from the enemy hall.** I attack-moved 28 units to tile (78,27). The enemy Town Hall dropped to 360 of 1500, then the soldiers followed raiders about 35 tiles back west with no order from me, and I had to send them again. Pictures: 65-siege.png, 68-after.png, 71-x.png.

## Best moment

The first contact with the enemy base on Easy: "Units under attack!" with a big arrow, the "Town Hall" bar at the top draining, one tap to jump there. Pictures: 64-enemy.png, 65-siege.png. Second best: tapping an abandoned site says "Blade Circle 47%. No builder." with ASSIGN WORKER (43-site-tap.png).

## Bugs and faults, with steps

| # | Severity | Fault | Steps | Seen |
|---|---|---|---|---|
| 1 | Medium | Title "Ash & Iron" is hidden behind the lobby panel. | Open the build at 412x915. Picture 93-412-menu.png. | 2/2 loads at that size |
| 2 | Medium | Soldiers chase far from an attack-move target and do not return. | Attack-move an army to the enemy base while enemy raiders leave it; watch for about 40 s. 68-after.png. | 1 time seen; a similar chase from home in match 1 |
| 3 | Low | Wrong reason on ASSIGN WORKER: "No idle worker can reach this foundation" when the cause is that no worker is idle (all gathering, "0 IDLE"). | Start a building, give its builder another job, let all workers gather, tap the site, tap ASSIGN WORKER. 44-assign.png. | 1/1 |
| 4 | Low | A new building is drawn on top of the Town Hall although placement says the site is clear. | Human, BUILD Barracks, press just left of and below the hall, lift. 20-ghost2.png, 21-built.png. | 1/1 |
| 5 | Low | Disabled READY and JOIN labels are nearly invisible (dark on dark). | PLAY ONLINE, CREATE ROOM before the guest joins; or JOIN ROOM with an empty code. 80-created.png, 82-join.png. | 2/2 |
| 6 | Low | Desktop is a stretched phone layout; the base sits in the left third and most of the field is black. | Open at 1366x768, PLAY NOW. 92-desk-match.png. | 1/1 |

Observations, not claimed as bugs
- A site with no builder has no sign on the map; you learn it by tapping it.
- DESELECT and STOP BUILDING cover a noticeable strip of the small map view.
- The online guest has no race choice on the join screens; the races come from the host's lobby (guest got the Human side).
- A few taps on the big map with ATTACK MOVE armed gave no order. A retest with the game running normally worked every time, so I blame my harness and count nothing.
- One order to the far edge (x=85, y=35) was logged without being accepted and ATTACK MOVE stayed armed with no message (seen once).

## Online

Worked from the local copy: CREATE ROOM gave a 5-character code, the second page joined, both pressed READY, the match started with opponent name and clock, MENU said "The match keeps running", SURRENDER asked for confirmation, the host got VICTORY "Your opponent surrendered" with REMATCH. No combat or lag was tested, and no rematch.

## Five most valuable improvements, in order

1. **Make the first match survivable (S).** Start new players on Easy, or give Normal's first wave less strength, without weakening later waves. Note: the user asked for harder grouped waves, so defaulting beginners to Easy is the option that leaves that decision untouched.
2. **Soldiers keep their order (M).** Limit the chase and return to the attack-move target.
3. **Readable melee (M).** Spread units around a target, keep the enemy colour on trim or rings instead of the whole body.
4. **Make winning and losing mean something (M).** Match time, personal best per difficulty, and on defeat one button to replay one step easier.
5. **Smaller download and a livelier loading screen (M).** 22.5 MB means 46 s at 4 Mbps.

Cheap extras (S): keep the title visible at 412x915, remove the "LATER" boxes, mark unattended building sites.

## Not judged

Sound and music, frame rate and heat on a phone, feel in the hand and touch accuracy, a real device, real-network online play and its speed, Orc, Dwarf and Undead, Hard, other maps, heroes, walls, towers in combat (I never placed one), saving and resuming, desktop mouse and keyboard play beyond the start, long sessions. The wasm hash of the build was not recorded.

## Log (match time = tick / 20)

| When | What I tried | What happened / confused me |
|---|---|---|
| Load | Open link at 360x640 | Ready in 3.2 s locally. |
| Menu | HOW TO PLAY, BACK, PLAY NOW (Valorian vs Orc, Normal, Ashford Classic) | "Armed MOVE" unclear. |
| Idle A and B | No orders (tool stall) | Defeat after about 203 s and 193 s. Opening MENU does not pause; there is a PAUSE button. |
| Match 1, 0:00-0:10 | SEND IDLE, +1 worker, Workers, Build | Clear and quick. |
| 0:25-1:10 | Barracks placed | "Blocked by a unit" near my own army; silhouette and messages helped. |
| about 1:40-2:00 | Farm | Army gone from base without my order; pop 6/10; LAST ATTACK appeared. |
| 2:15-2:40 | +5 footmen, second farm | Fine. |
| 3:00-3:13 | Fight at the hall | Unreadable pile; DEFEAT. No time and no hint why. |
| Match 2, start | Sylvan, Easy | Opponent changed to Human by itself (shown in menu). |
| 0:20-1:40 | Farm, barracks, workers | STOP (my slip) also stopped the builder; site sat at 47% with no map sign. |
| 2:00-6:00 | Farms, mass Bladedancers to 28 units | "2 of 5 Bladedancers queued: not enough gold" is clear. |
| 6:20-9:00 | Attack-move across the hidden map in hops | Had to explore blind; the march takes long. |
| 9:00-10:30 | Siege, chase, send again | VICTORY at about 10:34; 41 trained, 45 kills, 18 losses. |
| Extra Easy match | Sent army away, no economy | Elder Hall fell at tick 3254 (2:43). |
| Online | Two pages | See above; 0 errors. |

# AI-403: RTS gameplay review of the live Unity game (phone portrait)

Role: RTS Gameplay Expert. Date: 2026-12-23. Status: done. No game code changed.

## Build and method

- Unity: https://ash-and-iron-unity.onrender.com/ (release of main 72bc89ba, web-build 8476c3af), default painted art, Ashford Classic. `Web.wasm.unityweb` SHA-256 `1055698f9015f284cfd3344e6158c04a17942c197a27ff92ee9725e5ca7f71d0`.
- Reference: https://ash-and-iron.onrender.com, opening and Production panel only.
- Playwright Chromium, 412x915, emulated touch. Scripted matches plus hand-driven UI checks. State read from saved snapshots. Scripts, logs and screenshots are in `c:/projects/Ash and Iron/.tmp/ai-403/` (not committed; all screenshot names below are in that folder).
- The scripts read enemy positions from the save, so they are not evidence about scouting or surprise.

## Matches (20 ticks = 1 game second)

| Run | Player | Result | Notes |
| --- | --- | --- | --- |
| Easy, hand-driven | passive newcomer | **Finished, Defeat 4:22** | Workers sent, one Scout bought, army left alone. `c-attacked.png` |
| Easy `e2` | scripted newcomer | **Finished, Defeat 6:05** | Attacked at 3:13 with 10 units, lost them, then the Hall. `e2-end.png` |
| Easy `e1` | scripted newcomer, attacks at 14 | **Cut off at 21:53** by the script's time cap | Hall 1384/1500, enemy 79 fighters; two attacks of 14 both wiped. `e1-t25720.png` |
| Normal Human `n2` | scripted competent | **Finished, Victory 5:03** | One attack-move of 18 units ended it. `n2-end.png` |
| Normal Elf `f3` | scripted competent | **Finished, Victory 4:30** | Same single attack. `f3-end.png` |

Not counted: `n1`, `f1` (faults in my script) and `f2` (its log mixes two matches).

## Verdict

The base game is sound and a competent player can win it on a phone, but on touch you spend most of your taps running the base, and sending an army across the map is slow and done blind.
A newcomer is never told the goal, is given wrong selection instructions, and can lose on Easy while a competent player beats Normal with one attack in five minutes.
The biggest gains are cheap: orders on the map, a stated goal, correct touch selection, and training from anywhere as the Phaser game already does.

## What already works well

- A real opening choice: 180 wood and 120 stone pay for both a Barracks (90/45) and a Farm (70/20) at second zero, and population 9/10 makes the first decision matter.
- Double-tap selects the kind on screen ("2 Archers selected.", `g-dtap.png`).
- ALL IDLE TO WORK and one-tap building picks are quick. Workers never start by themselves.
- The selection panel names the army mix ("13 Footmen · 5 Archers"), attack-move has a clear armed banner, and Retreat is on the first card.
- Blue against red reads at once, and the painted buildings look good.
- The big map shows mines, quarries and the enemy from the start; LAST ATTACK jumps to trouble.

## Judged areas

| Area | Verdict | Evidence |
| --- | --- | --- |
| 1 Opening | Pass, with gaps for newcomers | Barracks and Farm placed by 0:28, first train order at 0:43 (`n2.jsonl`). First raid 1:20 to 1:50. Little dead time for someone who knows what to do; nothing tells a newcomer. |
| 2 Economy | Revise | Gold limits everything. Winners ended with 1,850 g / 1,360 w / 1,275 s (`n2`); the long Easy run ended with 555 g / 11,345 w / 8,730 s (`e1`). |
| 3 Fights | Revise | Sides are clear, outcome is not: units stack, archers cover each other, roofs hide soldiers (`n2-push-1-3.png`, `e1-t04880.png`, `n1-t05660.png`). |
| 4 Phone control | Revise | See ideas 1, 3, 4, 5. |
| 5 Goal | Revise | No goal in the HUD or in HOW TO PLAY (`a-howto.png`). Phaser shows "Destroy the enemy headquarters" all match (`r-open.png`). |
| 6 Match arc | Revise | Both wins were one push with no second mine, tower, upgrade or hero. Neither a comeback nor a climax appeared. |
| 7 HUD | Revise | Two minimaps plus a MAP button, a camera button row, and an IDLE box above ALL IDLE TO WORK (`b-open.png`). |

Taps in the Human win: 198 in 5:03 (about 39 a minute). Of these, 42 closed selections, 41 trained, 31 moved the camera and 24 picked a production building; the attack itself took 6. The script closes selections more often than a person would, so read this as upkeep being most of the work, not as an exact count.

## Ideas, ranked by effect against effort

**Top 3: ideas 1, 2 and 3.**

### 1. TOP. Give orders on the map (S, UI, matters more for PvP)
- Problem: with the army selected and ATTACK MOVE armed, a tap on the big map only moves the camera; no order is given (`b-amove2.png`). Attacking takes Army, MAP, tap, MAP CLOSE, ATTACK MOVE, ground, and the ground tap is often on a fully black screen (`n2-atk-view-1.png`).
- Change: while Move or Attack Move is armed, a tap on either map orders the selection there and shows a ping; unarmed taps still move the camera. The Phaser game does not do this either, so it is a new improvement.
- Risk: accidental orders. Requiring the armed state covers it.

### 2. TOP. State the goal and the direction (S, UI, mostly newcomers)
- Problem: nothing says to destroy the enemy Hall or where it is. HOW TO PLAY covers controls only. Phaser shows the goal permanently.
- Change: a goal line at match start ("Destroy the Great Hall") with a short edge arrow toward it, the same line in HOW TO PLAY, and the enemy Hall's HP bar at the top while your units are hitting it.
- Risk: low. One more line of text in a busy top bar, so let it fade.

### 3. TOP. Train from anywhere (M, UI, matters more for PvP)
- Problem: each batch needs BASE, find and tap the building, tap the unit, close; with three producers that repeats all match, and while doing it you are not looking at your army.
- Change: a RECRUIT button on the empty-selection card opening one sheet with every trainable unit, +1/+5, cost, queue count and why a unit is locked. Phaser's Production panel does this (`r-prod.png`), so its absence is a **legacy regression**.
- Risk: the sheet covers the map; keep it half height. It must use the normal train orders.

### 4. Make touch selection and its instructions agree (S, UI)
- Problem: the status line and HOW TO PLAY say "drag a box to select", but a one-finger drag pans; a box needs the SELECT toggle first (`g-box.png`; `FirstMatchGesture.Down` boxMode). Phaser's default is one-finger drag to select, two fingers to pan.
- Change: at least correct both texts. Better: hold for a short moment then drag draws a box without the toggle, and plain drag still pans.
- Risk: the hold can feel slow or fire while panning; needs a real thumb to tune.

### 5. Army bar by kind, with the hero first (M, UI, matters more for PvP)
- Problem: the only groups are Army (everything) and Workers. You cannot pull archers back or find the hero without tapping into a stack.
- Change: chips above the card for All, each kind with its count, and Hero; tap selects, double-tap jumps the camera. This is Phaser's troop bar (`r-open.png`), so a **legacy regression**. It can take the space of the row freed by idea 9.
- Risk: five or more kinds overflow 412 px; the row has to scroll.

### 6. One army rally point for all production (S, gameplay, PvP too)
- Problem: new units gather around the Hall and cover buildings (`n1-t07380.png`), and after the attack left, later recruits stayed home ("Idle@15,17", `n2.jsonl`). Rally exists but is set per building.
- Change: "Rally here" from the army card sets the rally of every military building, present and future, with one flag. Workers are not affected.
- Risk: overwrites a deliberate per-building rally; show the flags.

### 7. Show which unit is selected, and which is the hero (S, UI)
- Problem: unit selection rings sit below the body, so a ring under one archer looks like it belongs to the footman beneath (`g-dtap.png`, `b-workers.png`). The hero (403 HP, 41 damage) looks much like other soldiers (`g-hero2.png`). AI-405 covers only the Hall ring.
- Change: move unit rings to the feet, draw them above neighbouring sprites, and give the hero a permanent gold marker and HP bar.
- Risk: low; atlas pivots may differ per race.

### 8. One tap to move a worker to a resource (M, gameplay and UI, matters more for PvP)
- Problem: gold is always short while wood and stone pile up, and fixing it means finding and tapping individual workers.
- Change: show the worker count under Gold, Wood and Stone; tapping a resource moves one worker to it from the best stocked one. It is always the player's tap, so it keeps the idle-worker rule.
- Risk: taps on the top bar by mistake. It treats the symptom: wood and stone also have too few uses that a new player finds.

### 9. Remove HUD that does not earn its place (S, UI)
- Problem: a floating minimap and a strip minimap show the same thing, plus MAP, and ZOOM, FOLLOW, CENTRE take a full row although pinch and drag work (`b-open.png`).
- Change: keep one minimap (the floating one, tap to order per idea 1, long-press to enlarge) and move ZOOM, FOLLOW and CENTRE into MENU. Frees about 60 px of map.
- Risk: players who cannot pinch lose a visible zoom button.

### 10. Say what a thing does before it is bought (S, UI)
- Problem: build cards list only cost, so nothing says Farm gives +10 population or what Blacksmith unlocks (`b-build.png`). The hero button shows a name and price, needs a second tap that only the status line mentions (`g-herotrain.png`), and War Cry has no description.
- Change: one effect line per build card ("+10 population", "trains Archers"), the confirm text on the hero button itself, one line for each ability, and a red POP number at the cap. This is information, not a build-a-farm hint.
- Risk: taller sheet; keep lines very short.

### 11. Give a reason to leave the base (M, gameplay, mostly PvP)
- Problem: both wins used only the home resources; the middle of the map never mattered, and the first big fight ended the match.
- Change: make one or two central gold mines clearly richer (more per trip), shown on the minimap. Scouting and map control then pay, and the player behind has something to contest.
- Risk: balance, deterministic rules export, online parity and computer behaviour all move. Try it on a copy of the map and have two people play it first.

### 12. A result screen that explains the match (S, UI, PvP too)
- Problem: it lists totals but no match length and no moment where it turned (`n2-end.png`, `c-attacked.png`).
- Change: add match time, peak army for both sides and one line naming the biggest loss ("You lost 14 units at their base"). After a defeat this tells a newcomer what to change.
- Risk: low; the last line needs a small stat.

## Existing cards: confirm and priority

| Card | What I saw | Priority |
| --- | --- | --- |
| AI-404 Easy stockpile | Confirmed: 79 enemy fighters at 22 min; a newcomer's attacks cannot win. Also 12 by 2:50, so an early attack of 10 lost. | Keep in Now. Check the early army too, not only the late cap. |
| AI-405 alerts | Confirmed: banner, big button, edge arrow and minimap frame together (`f1-t02140.png`). | Right. |
| AI-397 pile-up | Confirmed. | Raise in Next: it decides whether fights can be read at all. |
| AI-396 ground and fog | Unexplored land is solid black, so a camera jump gives an empty screen (`n1-t03760.png`). | Slightly higher if idea 1 waits. |
| AI-398 trickle | Normal fell to one push from a competent player; fixing the trickle alone will not make a PvP difference. | Fine where it is. |
| AI-400 art | Not judged beyond idea 7. | Unchanged. |

Earlier findings: AI-395's stockpile and floating bank are confirmed. AI-390's "average script loses on Normal" was not re-run; my stronger script wins both Normal matches, which matches AI-390's "good" script, so the gap between losing and winning comfortably is large.

## What matters for PvP

Ideas 1, 3, 5 and 8 decide whether skill shows in decisions or in thumb work. Matches of about five minutes suit a phone. What is missing is a reason to scout and contest the map (idea 11) and therefore a way back after one lost fight.

## Against a user decision

None. All ideas keep idle workers, the build flow, no farm hints, no raider banner, double-tap select and original art.

## Could not judge

- Real thumb feel, mis-taps, stress and fun; frame rate, input delay, heat (software-rendered or emulated browser).
- Whether a person can follow a fight while it moves; I judged still frames.
- Focus fire by hand, a manual retreat under fire, War Cry in a fight, and whether unit mix matters: the winning runs used only basic melee and archers, with no hero.
- Scouting with the Scout and Explore, and fog as a player experiences it.
- Upgrades, towers, walls, siege, ships, Orc, Dwarf and Undead as the player, Hard, sound.
- Online play between two people, and the Phaser game beyond its opening.

## Gate verdict

Core loop: pass. Touch tactical choices: **revise** (map orders, army sub-groups, selection text). Readability of fights: **revise** (AI-397). Physical phone: **unverified**.

## Scenarios for the playtester

1. Arm Attack Move, tap the far map: the army's targets change (after idea 1).
2. One-finger drag over three units without SELECT: the result matches what the on-screen text says.
3. Easy, attack with 10 units at 3:00: record whether it can win (after AI-404).

## Exact next action

Coordinator: show the user the ranked list and make cards only for the ideas they choose.

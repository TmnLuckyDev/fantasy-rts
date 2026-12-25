# Gameplay review, 2026-12-25 (RTS gameplay)

Build: http://127.0.0.1:4264/ (frozen, main 0725402f). Headless Chromium, software drawing, 360x640 touch, desktop 1280x720 once.
All pictures and data are in this folder. Scale: the brief's 1-10, compared with good commercial mobile strategy games.

## How the evidence was made
- Played from the menu: Human vs Orc, Normal (lost at 3:49, n15.png). Elf vs Human, Hard (all units dead at 1:49, h09.png; HQ at 64%, match not played to the end).
- Play was in short segments; the match was saved and stood still between them, so I had far more thinking time than a real player. I also played badly at times (stray taps put all three workers on stone: my error, not the game's).
- Staged scene (injected save): Elf against Dwarf, 12 units a side (f0-f5). Used for combat readability and the hero button, not for balance.
- Passive-player matches in the C# simulation rebuilt from this commit: 15 matches on Ashford Classic, 3 difficulties x 5 computer races (sim/passive.sh, sim/*.jsonl). "Passive" = no commands at all.
- Army mixes and openings were not measured (another agent does that).

## Scores

| Area | Score | Reason (one sentence) | Evidence | Source |
|---|---|---|---|---|
| Economy and opening | 5 | Easy to start (one button, SEND IDLE), but the match opens at 9/10 population, so after one worker the first soldier is refused with "Population full". | n00.png; console `AI087_TRAIN kind=Footman ... reason=population` after training workers | Played |
| Building and production | 7 | The list explains the building, BUILD gives a press-drag-lift silhouette, and one recruit sheet says why something is locked. | n04.png, n05.png, n07.png, n01.png | Played |
| Control of units and groups | 6 | Army, Workers, portraits and four groups work on touch, but there is no hold-position order and a crowd is hard to pick apart. | f1-army.png, h04.png, d3-right.png | Played + staged |
| Combat and tactical choice | 4 | Damage is flat damage minus armour with no unit counters (only siege against buildings and Ghoul against workers), and fights are over in seconds. | FirstMatchCombat.cs:21-25, 54-57; f3-battle.png | Code + staged |
| Heroes | 5 | Two per race with levels and a skill button, but at 460 gold and 80 wood against a 300 gold start neither played match got near one. | n01.png, h01.png, f3-battle.png (Windstride) | Code + staged |
| Difference between the five races | 5 | Elf, Dwarf and Undead have their own numbers and skills; Human and Orc are almost the same army. | FirstMatchRaces.cs: Footman 96 HP/15/3 vs Grunt 94/15/3, Archer range 127 vs Spearman 123, identical building rows | Code |
| Computer on Easy, Normal, Hard | 4 | The three levels are clearly ordered, but even Easy sends its first wave at 1:50 and ends a passive match in about 4:20. | table below | Measured + played |
| Maps and scouting | 6 | Five point-symmetric maps (88x40 to 160x88), real fog and a hidden enemy base; only Ashford Classic was seen in play. | 0% mismatch under 180-degree rotation in all five .map.txt files; h07.png | Code + played (one map) |
| Pace and excitement start to finish | 4 | Against Normal and Hard my matches were decided before there was a middle game: no hero, elite or attack of my own. | n15.png (1 building built, 5 units trained), h09.png | Played + measured |
| Suitability for player against player | 4 | Symmetric maps, surrender and rematch are a good base, but without counters there is little to out-think an opponent with, and matching is by room code only. | FirstMatchCombat.cs; online menu code (create/join by code) | Code only, not played online |

## Per area: what works, what costs most, what lifts it one point

1. **Economy (5).** Works: three resources, a clear idle counter, SEND IDLE splits 1/1/1 and says so (h01.png). Costs: 9/10 population at the start; stone piles up unused (1,375 stone and 200 gold at the Normal defeat, with my stone mistake included). +1: two to five free population at the start.
2. **Building (7).** Works: info card states cost and what it opens; silhouette placement; STOP BUILDING is large and clear. Costs: the two heroes nobody can afford sit at the top of RECRUIT, so Archer is below the fold (n01.png); "Explore that ground first" on ground that looks near the base (n07.png). +1: soldiers first, heroes last in the sheet.
3. **Control (6).** Works: Army/Workers buttons, group save on the number buttons, retreat, attack-move, DESELECT, box select and A key on desktop. Costs: no hold position; the camera stays at home while the army fights off screen (f3-battle.png). +1: hold position, or units that keep spacing so single units can be tapped in a fight.
4. **Combat (4).** Works: damage numbers, health bars, red rings on enemies, HQ health bar in the top bar (n14.png). Costs: no counter system, so "which unit" is mostly "which costs more"; units and banners overlap; the staged 9-unit army went to 2 in about 10 seconds of game time. +1: visible counter bonuses (for example polearm against heavy, blade against archer).
5. **Heroes (5).** Works: experience kept through death (code), five levels of +26 HP and +4 damage, one active skill. Costs: price and one choice of skill; a hero was not part of either match. +1: a hero reachable in the first two minutes of play (cheaper first hero).
6. **Races (5).** Works: Dwarf toughness and Shield Wall, Elf speed, range and ambush, Undead cheap weak troops with Raise. Costs: Human against Orc. +1: one unit trait or skill each that the other lacks.
7. **Computer (4).** Works: grouped waves that grow, a visibly different timing per level, towers and walls on Normal and Hard. Costs: the floor is too high for a first-time phone player. +1: on Easy, a first wave after about 3 minutes and a smaller one.
8. **Maps (6).** Works: fairness by symmetry, fog that hides base and mines. Costs: the minimap is small and almost empty at the start (n00.png); the other four maps unverified in play. +1: could not judge what would lift it most without playing the other maps.
9. **Pace (4).** Works: something happens quickly; the result screen is clear. Costs: no build-up, no comeback. +1: a longer opening on Easy and Normal so the player makes at least one army of their own.
10. **PvP (4).** Works: deterministic integer rules, symmetric maps, surrender, rematch. Costs: depth (area 4), balance unproven, no matchmaking. +1: counters.

## Computer measurements (passive player, Ashford Classic, 300/180/120, tiers off)

| Level | First wave under way (game time, size) | First own loss | Passive player defeated |
|---|---|---|---|
| Easy | 1:50, 5 | 2:30 (Elf computer 4:00) | 4:19 - 7:38 |
| Normal | 1:20, 6-7 | 1:50 - 2:00 | 2:59 - 5:37 |
| Hard | 1:00, 7-9 | 1:30 - 1:40 | 1:56 - 4:40 |

Range = over the five computer races. Wave size read for Orc, Human and Elf computers, sampled every 10 seconds. A passive player is a worst case, not a beginner; a beginner who builds and defends will last longer. The Elf computer is consistently the slowest to finish.

## Lowest and highest

Lowest (four share 4; the three with the strongest evidence): Combat (code: no damage types or bonuses in `ApplyHit`; staged fight), Computer (15 measured matches), Pace (two played defeats at 3:49 and under 2 minutes of army). PvP is also 4 but rests on code reading only.
Highest: Building and production, 7 (n04.png, n05.png, n07.png).

## Five improvements, in order

1. **Unit counters, shown on the info card** (M). Gives every recruit and every fight a choice; lifts combat, PvP and race difference together.
2. **A gentler Easy** (S): first wave around 3:00, fewer units. The user asked on 2026-12-24 for harder grouped waves; keep that for Hard and check whether Easy was meant to be included. Retest: passive player on Easy survives at least 7 minutes against every race.
3. **More population at the start** (S): 9/10 becomes about 9/14. No farm hint needed. Retest: two workers and two soldiers can be queued in the first minute.
4. **Fights that can be followed** (M): somewhat longer time to kill and spacing between units, so retreating and focusing are possible on a phone. Retest: an even 9-against-9 fight lasts at least 20 seconds.
5. **Soldiers first in RECRUIT, heroes last, and a cheaper first hero** (S). Retest: Footman, Archer visible without scrolling at 360x640; a hero can be bought by minute 3 in a defended match.

## Not judged
- Frame rate, sound, feel in the hand, real thumb accuracy.
- A live online match or a second human; matchmaking behaviour; balance between players.
- A win, or anything past about 4 minutes of real play: mid and late game, elite units, siege, ships, research, walls in use.
- Easy played from the menu (measured only). The four maps other than Ashford Classic. Settings variants (tiers on, finite stock).
- Right-click orders on desktop (my click landed on a HUD button, so the test says nothing).
- How fog and scouting feel once a scout is out: I never sent one.

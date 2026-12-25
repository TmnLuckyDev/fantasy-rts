# AI-052 Openings and mixed armies worth choosing

2026-12-25. RTS Gameplay Expert. Status: measured, verdict **revise**. No rules changed, no push.

## Answers

1. **Two openings worth choosing?** Yes, but only two, and only just: defence with towers and a large economy. **Early soldiers is not an opening.** Which of the two wins depends on how greedy the economy is.
2. **Does one army mix counter another?** **No.** Pure Blade (Footman, Grunt, Ironbreaker, Bladedancer, Skeleton Warrior) is never beaten by any other mix of its own race, in all five races at two budgets. Scouting the opponent gives no real choice.

## Build, method, limits of the setup

- Source: `aabb1165`, `FirstMatchSimulation` compiled with dotnet 5. No Unity, browser or wasm run. The online Quantum port was not run.
- Ruleset: as online PvP plays it (two human seats, no Hall tiers, unlimited mine workers, 300/180/120, Ashford Classic).
- Lab: `unity/QuantumSim/Tools/OpeningsLab` (`dotnet build -c Release`, then `openings`, `search`, `workers`, `mirror`, `mixes`, `cross`, `towers`; see `Lab.cs`). Raw output in its `results/` (baseline) and `results/x/` (experiments).
- Openings: three scripted bots (rush, economy, tower), four variants each, both seats, 32 games per pairing per race. Tick limit 30000 (25 min).
- Mixes: 12 armies per race at equal gold plus wood (1320 and 2640; heroes, support and ships left out), attack-move and hold, both seats. Fought on a copy of Ashford with rows 8 to 31 cleared. The score is value left of one side minus the other, in percent; within 10 counts as even. No micro, research or abilities cast by hand.
- Phaser was not played. Its code was not compared for this card, so nothing here is called a legacy regression.

## Openings

Baseline, games won (both seats pooled):

| Race | rush - economy | rush - tower | economy - tower |
|---|---|---|---|
| Human | 0 - 32 | 0 - 32 | 13 - 19 |
| Orc | 2 - 30 | 0 - 32 | 12 - 20 |
| Dwarf | 0 - 32 | 0 - 32 | 10 - 22 |
| Elf | 1 - 31 | 1 - 31 | 10 - 22 |
| Undead | 0 - 32 | 0 - 32 | 11 - 21 |

- Rush wins 4 of 320. A search over 144 early-attack plans (workers, barracks, attack size, worker raiding, Blade only) against two economy plans found 5 plans with any win, the best 2 of 4.
- The large economy variant (18 workers, attack at 40) beats towers 35 of 40. The three smaller economy variants beat them 21 of 120.
- An economy that puts up barracks at once goes 16 - 16 with towers (Human).
- Towers matter: the tower plan beats the same plan without towers 23 - 9 (Human), 21 - 11 (Orc), 27 - 5 (Dwarf), 25 - 7 (Elf), 26 - 6 (Undead).
- More workers is nearly always better: 6 loses 0 - 6 to 10, 10 loses 0 - 6 to 15, 15 loses 1 - 5 to 30, 22 and 30 go 3 - 3 (Human, three army sizes).
- Timing: median match 3.0 to 3.4 minutes (Undead economy against tower 4.9). The winner is ahead for good from about 1.5 to 1.8 minutes against rush, 2.5 to 3.5 between economy and tower.

## Army mixes

Human, 2640, row's score against column:

| | Blade | Polearm | Ranged | Heavy | Siege |
|---|---|---|---|---|---|
| Blade | . | +25 | +55 | +38 | +84 |
| Polearm | -25 | . | +54 | -24 | +82 |
| Ranged | -55 | -54 | . | -73 | +73 |
| Heavy | -38 | +24 | +73 | . | +85 |
| Siege | -84 | -82 | -73 | -85 | . |

- Pure Blade: 10 or 11 wins and 0 losses against 11 mixes in all ten race and budget tables. Its worst result anywhere is -2 (Dwarf, against Blade plus Polearm).
- Siege alone loses all 11 pairings in every table. It is not too strong. Neither is ranged alone, which never beats Blade: 1 or 2 wins for Human, Orc and Dwarf, 4 or 5 for Undead, 6 or 7 for Elf.
- Even against six towers, Blades do far better (attacker margin +41 to +54) than Blade plus Siege (-25 to +6).
- Across races nothing from Human, Orc or Dwarf beats pure Elf or Undead Blades. Dwarf Blades lose to Elf Blades by 40. This is a race balance problem seen on the way, not tuned here.

## Seat fairness

Same plan in both seats, 36 games per race: west - east is Human 16 - 18, Orc 18 - 17, Dwarf 14 - 21, Elf 14 - 20, Undead 15 - 16 (11 of 180 hit the 25 minute limit). East has 92 of 169 decided games (54%), which this sample cannot tell from even. Single plans lean harder (Human economy 2 - 10), so individual matches are sensitive to small differences. No seat change proposed.

## Proposed changes (each needs its own card; none committed)

1. **Ranged damage +6, price unchanged** (Human Archer 13 to 19).
   - Problem: Ranged loses to Blade by 55 and to Heavy by 73.
   - Measured (Human, all five races' Ranged raised in the scratch copy, only Human mixes run): Ranged against Blade -1, against Polearm +25, Heavy still beats it by 41. Blade keeps 7 wins and 0 losses.
   - Risk: a viable second unit, not yet a true counter. Other races unmeasured. **Do not also cut the price:** +4 damage with 90 to 75 gold gave Human a triangle (Ranged beats Blade by 41, Heavy beats Ranged by 30, Blade beats Heavy by 38), but made Ranged dominant for Orc (9 wins 0 losses), Dwarf (10-0), Elf (11-0) and Undead (11-0).
2. **Worker train time 95 to 190 ticks.**
   - Problem: early soldiers never pay; greed is unpunished by them.
   - Measured (Human): rush against worker-first economy goes from 0 - 32 to 32 - 0, decided at 0.5 min. Economy with early barracks still beats rush 32 - 0, tower beats rush 32 - 0, tower against economy 18 - 14 and 19 - 13. So rush becomes the punishment for pure greed.
   - Risk: a large pacing change (match length about 3.5 min), all pins and computer opponents. The swing is all or nothing, so try 140 to 160 too (not measured). Worker price was the other lever and was worse: 90 gave 0 - 32, 100 gave 3 - 29, 120 gave 30 - 2.
3. **Blade price 75 to 85 gold** (Skeleton Warrior 60 to 68).
   - Problem: Blade is the best buy against everything.
   - Measured (Human): Blade against Polearm +25 to -5, against Heavy +38 to +5. Blade still has 8 wins and 0 losses; Heavy becomes 9 - 0.
   - Risk: it levels the field but creates no counter by itself, and moves dominance toward Heavy. At 95 gold Heavy wins all 11.

Also tried and not proposed: five gold workers per mine (rush still 0 - 64), Blade damage -2 (Polearm only +5 over Blade), Ranged +4 alone (still -29 against Blade), Ranged price 70 alone (still -28), Polearm +5 damage together with the +4 and 75 gold package (not isolated).

## Evidence table

| Scenario | Reference | Unity simulation | Platform/build | Evidence | Impact | Severity | Retest |
|---|---|---|---|---|---|---|---|
| Early soldiers | Card AI-052: two openings, real choice | 4 wins of 320 | dotnet, aabb1165 | `results/open-*`, `search-*` | No early pressure, greed safe | High (proposed improvement) | Rush wins 30 to 70% against worker-first economy |
| Economy against towers | same | Size decides: large 35/40, small 21/120 | same | `results/open-*` | A real but narrow choice | Medium | Each side 35 to 65% over all variants |
| Army counters | AI-052: one counter choice | Blade never loses | same | `results/mix-*`, `cross` in `results/x` | Scouting changes nothing | High (proposed improvement) | Every single-role army loses to some equal-cost mix by more than 10, in all five races |
| Seats | Fair PvP | 54% east | same | `results/x/mirror.txt` | None shown | Low | 45 to 55% over 500 or more games |

## Gate verdict

- Two openings: **revise** (two exist, one of the three is dead, proven by bots only).
- One army counter: **revise** (none exists).
- Seat fairness: **pass** within this sample.
- Played matches by people, touch feel, scouting in practice: **unverified**.

## What the bots cannot show

No focus fire, kiting, retreats, chokepoints, surrounds, walls, hero or unit abilities, research or Hall upgrades. They do not scout or change plan, so a rigid greedy economy is easier to punish and a rush less clever than a person's. A player who kites with Ranged or raids workers well may find choices that these runs rule out.

## Next action

Give proposal 1 its own card: measure +6 Ranged damage on Orc, Dwarf, Elf and Undead mixes with `-p:RulesRoot` on a scratch copy before any rules change.

## Follow-up 2026-12-25: one combined candidate for all five races

**Result: no safe set found yet.** Human, Orc and Dwarf have workable values; Elf and Undead have none among those tried. Scratch copy only, no rules change. Lab: `tune.py` (scratch copy with the numbers read from environment variables; with none set it reproduces today's Human table exactly), `run.py`, `analyze.py`, output in `results/y/`.

"Safe" here means: some mix beats pure Blade by more than 10, another beats that mix by more than 10, and Ranged alone is not unbeaten. Mix tables at 2640, as above.

| Race | Today: Ranged against Blade / Blade record | With Blade +10 gold (Undead +8) and best Ranged damage | Counter chain | Problem left |
|---|---|---|---|---|
| Human | -55 / 10-0 | +6: +42 / 5-3 | Ranged beats Blade by 42, Heavy beats Ranged by 41 | Heavy (7-0) and Polearm plus Ranged (9-0) are unbeaten |
| Orc | -56 / 11-0 | +6: +44 / 6-3 | Ranged beats Blade by 44, Heavy beats Ranged by 12 | Blade plus Ranged and Polearm plus Ranged unbeaten (9-0) |
| Dwarf | -54 / 10-0 | +4: +7 / 5-3 | Blade plus Ranged beats Blade by 14, Polearm plus Ranged beats that by 18 | Polearm plus Ranged and Blade plus Polearm unbeaten (9-0) |
| Elf | -33 / 10-0 | +0: -14 / 10-0; +1 to +6: +45 to +66 | none at +0 | From +1 Ranged is unbeaten (10-0 or 11-0) |
| Undead | -49 / 11-0 | +2: -11 / 10-0; +3: +19 / 9-1 | none up to +2 | From +3 Ranged is unbeaten (8-0 to 11-0) |

Elf and Undead need another lever than whole steps of damage on top of Blade +10 (Ranged price, hit points or range, or a smaller Blade change). Not measured.

### Worker train time (Human, with Ranged +6 and Blade +10; 32 games per cell, first name's wins - second's)

| Ticks | rush - worker-first economy | rush - economy with early barracks | rush - tower | economy - tower | early-barracks economy - tower | median minutes |
|---|---|---|---|---|---|---|
| today's numbers, 95 | 0 - 32 | 0 - 32 | 0 - 32 | 13 - 19 | 16 - 16 | 3.2 |
| 95 | 2 - 30 | 0 - 32 | 0 - 32 | 8 - 24 | 13 - 17 | 3.3 to 3.5 |
| 110 | 8 - 24 | 0 - 32 | 0 - 32 | 15 - 17 | 21 - 11 | 3.2 to 3.3 |
| 125 | 16 - 16 | 6 - 26 | 0 - 32 | 17 - 15 | 15 - 17 | 3.0 to 3.5 |
| 140 | 16 - 16 | 6 - 26 | 0 - 32 | 17 - 15 | 16 - 16 | 3.0 to 3.5 |
| 160 | 22 - 10 | 0 - 32 | 0 - 32 | 10 - 21 | 18 - 14 | 1.7 to 3.8 |

125 to 140 ticks does what was asked, without flipping all at once: an early attack goes even with pure greed and loses to both safe openings. Match length stays about the same. Against the early-barracks economy only the worker-raiding rush wins any game (6).

### Not measured

- Step 4, the 5 by 5 race table with the candidate, was **not run**. It is unknown whether any race pair gets worse.
- Worker train time on Orc, Dwarf, Elf and Undead; budget 1320 with the candidate; towers with the candidate.
- Everything under "What the bots cannot show".

### Next action

Find a second lever for Elf and Undead (Ranged price or hit points together with Blade +10), then run the 5 by 5 table (`cross` with `LAB_MIXES`) before any rules card.

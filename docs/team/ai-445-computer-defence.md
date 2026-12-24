# AI-398 / AI-445 Harder computer: gathered waves and a defence

Status: done, not merged. Unity fixtures passed once. Branch `c/ai-398-445-computer`, base main 835e8e0d. Normal and Hard only; Easy and First Land are unchanged. No new save fields; Phaser `src/` and Quantum untouched.

## What the player meets

- Normal and Hard attack in gathered waves; a wave that is out is never topped up, and waves grow. Hard opens with nine instead of seven plus stragglers.
- From the second wave on the computer builds guard towers (Normal up to 2, Hard up to 4) and short wall pieces with open gaps (Normal 2, Hard 4), with its own wood and stone and a wood or stone worker.
- A lost tower is built again, and one worker repairs damaged buildings when no enemy is seen at home.
- Soldiers at home turn on an attacker together. A wave comes back only when the attackers are stronger than the home guard and towers, and only raiders still nearer home than the player.

## What it did before

When attacked at home, idle soldiers advanced on the intruder and raiders within 14 cells of the Hall turned back. A Human or Orc computer built no tower with tiers off (the default; one with tiers on), Dwarf two, Elf and Undead one. It never built a wall and never repaired.

## Rules

- Wave: need = previous size + 1..3 (at most the planned size); after `HoldTicks` overdue, four above the guard. Hard's first wave leaves two at home.
- Towers from tick 2200 (Normal) / 1600 (Hard) and only after the first wave, never while a needed building waits for resources. Anchors: damaged buildings, approach to the Hall, the three home deposits, approach flanks.
- Walls only once a tower stands: two pieces across the approach, 9 cells out, route left open.
- `KeepsOpen`: a tower, wall (and, once walls stand, any building) is refused if it would cut off any open cell or take the last way beside a computer building, a home deposit or the player's Hall.

## Bot matrix, Ashford Classic, offsets 0/47/93/141/187

V victory of the player, D defeat, H held at 24,000 ticks. Cells: outcomes; mean end tick; mean first Hall hit.

| Difficulty / bot | Main 835e8e0d | Waves only | Waves and defence |
| --- | --- | --- | --- |
| Normal New | DDDDD 3147 / 2389 | DDDDD 4238 / 3939 | DDDDD 4248 / 3943 |
| Normal Average | DVDDV 8176 / 6889 (4 hits) | DDDDD 7930 / 7517 | DDDDD 7867 / 7190 |
| Normal Good | VVVVV 4001 / none | VVVVV 3915 / none | VVVVV 3917 / none |
| Normal Passive | DHDHD 19480 / 16031 (3 hits) | DDDDD 7930 / 7517 | DDDDD 7814 / 7329 |
| Hard New | DDDDD 2648 / 2039 | DDDDD 2366 / 1966 | DDDDD 2366 / 1966 |
| Hard Average, Passive | DDDDD 7413 / 7156 | DDDDD 6247 / 6004 | DDDDD 6354 / 6044 |
| Hard Good | VVVVV 3911 / none | VVVVV 3927 / none | VVVVV 3940 / none |

Easy: all 20 end hashes equal to main.

## Waves at offset 0 (tick:size)

| Bot | Main Normal | Now Normal | Main Hard | Now Hard |
| --- | --- | --- | --- | --- |
| New | 1501:7 and stragglers | 1501:7, 3221:8 | 1161:7 and stragglers | 1161:9 |
| Average, Passive | 1501:7, 2801:4, 4501:9, 5841:9, 7501:10 | 1501:7, 3461:8, 5281:11, 6481:13 | 1161:7, 3441:7, 5241:11, 6641:12 | 1161:9, 3441:9, 4881:14 |
| Good | 1501:7 | 1501:7 | 1161:7, 3441:7 | 1161:9, 3441:6 |

## Other computer races (Human player, same bot, Normal; outcomes and mean end tick, main to now)

| Computer | New | Average | Passive |
| --- | --- | --- | --- |
| Human | DDDDD 2986 to 3990 | DDDDD 7923 to 8258 | HDDDD 13844 to DDDDD 8258 |
| Dwarf | DDDDD 3488 to 7106 | DVVVV 8355 to DVDVD 9054 | HHHHH to HHHHD |
| Elf | DDDDD 4507 to 8597 | VVDVV 7391 to VVDDD 10457 | HHHHH to HHHHH |
| Undead | DDDDD 3796 to 3630 | VDHDD 11412 to DDDDD 8232 | DHHDH 19196 to DHDDD 12267 |

Hard is harder or equal in the same runs, except New against Elf (6179 to 5979, harder) and Undead (3732 to 3740, equal). No Good or Average match ran to 24,000 ticks.

## Checks

- Unity `RunOpeningEconomy`: exit 0, marker present, `computer_waves`, `computer_towers`, `computer_walls_open`, `computer_defends`, `computer_difficulty_guard` = 1.
- OracleRunner, 41 replays against main: identical with computer thinking off (what `world-parity.ps1` uses). With thinking on, `ai-221`, `p1-combat-pinewatch`, `p1-movement-pinewatch` differ, as expected on Normal.
- Determinism lint passed (43 files, run as a net5.0 copy; only the 5.0 SDK is installed). `world-parity.ps1`, `build-parity.ps1` and the goldens were not run.
- Pins: `.tmp/pins-ai445.txt`, 796 lines (790 plus AI398_WAVE x2 and AI445 x4). Changed lines are all Normal or Hard computer matches: AI117B (Normal and Hard fields only), AI130, AI135, AI143, AI161F (22), AI187, AI216 (skirmish hash), AI221 (computer replay), AI350 (top-up fields removed), AI353C, AI353F, AI353G, AI373, AI381.

## Weak or open

- A good player needs no longer than before: the bot attacks at about tick 3000 with far more soldiers than the computer has, so two to four towers do not hold it.
- Against a Dwarf or Elf computer on Normal a beginner now lasts about twice as long: their second wave waits for the overdue timer. An idle player (AI161F pins) also falls later against every Normal computer.
- A Normal beginner loses about 55 s later than before (first Hall hit 3943 against 2389): the old early hit came from the straggler stream.
- A wave sent by the overdue timer can be smaller than the one before.
- The matrix covers Ashford Classic with a Human player; other maps are only checked for towers, walls and open ways. No playtest by hand and no look at towers and walls on screen.

Next action: the coordinator decides whether Dwarf and Elf need a shorter second wave before merging `c/ai-398-445-computer`.

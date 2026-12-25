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

Hard is harder or equal in the same runs (New against Undead, 3732 to 3740, is equal). No Good or Average match ran to 24,000 ticks.

## Checks

- Unity `RunOpeningEconomy`: exit 0, marker present, `computer_waves`, `computer_towers`, `computer_walls_open`, `computer_defends`, `computer_difficulty_guard` = 1.
- OracleRunner, 41 replays against main: identical with computer thinking off (what `world-parity.ps1` uses). With thinking on, `ai-221`, `p1-combat-pinewatch`, `p1-movement-pinewatch` differ, as expected on Normal.
- Determinism lint passed (43 files, run as a net5.0 copy; only the 5.0 SDK is installed). `world-parity.ps1`, `build-parity.ps1` and the goldens were not run.
- Pins: `.tmp/pins-ai445.txt`, 796 lines (790 plus AI398_WAVE x2 and AI445 x4). Changed lines are all Normal or Hard computer matches: AI117B (Normal and Hard fields only), AI130, AI135, AI143, AI161F (22), AI187, AI216 (skirmish hash), AI221 (computer replay), AI350 (top-up fields removed), AI353C, AI353F, AI353G, AI373, AI381.

## Round 2: Normal's second wave comes earlier (the tables above are from round 1)

Merged c8a1838f (AI-447, AI-078, AI-446). From 700 ticks after it was due, Normal's second wave takes everyone at home, seven or more, without the strength gate; before that the old rule holds. Third attempt of three (X=900 guard 3 need 5; X=900 guard 0 need 6; X=700 guard 0 need 7). Hard end hashes equal round 1, Easy equals main (20 of 20 each).

Normal, five offsets, mean end tick. Limit is 1.3 x main.

| Computer | New: main / round 1 / now (limit) | Average now (main) | Passive now (main) |
| --- | --- | --- | --- |
| Orc | 3147 / 4248 / 3867 (4091) | DDDDD 6580 (DVDDV) | DDDDD 6580 (DHDHD) |
| Human | 2986 / 3990 / 3795 (3882) | DDDDD 8025 | DDDDD 8025 (HDDDD) |
| Dwarf | 3488 / 7106 / 4608 (4534) | DVVVD 7634 (DVVVV) | HDDHD 19940 (HHHHH) |
| Elf | 4507 / 8597 / 6789 (5859) | VDDVV 8576 (VVDVV) | HHHHH (HHHHH) |
| Undead | 3796 / 3630 / 3630 (4935) | DDDDD 7459 (VDHDD) | DDDDD 8836 (DHHDH) |

Good wins 5 of 5 against every race. Orc waves at offset 0: New 1501:7, 2861:7; Average and Passive 1501:7, 2801:7, 4721:11, 6021:13; Good 1501:7, 2761:8.

Idle player (AI161F pins), mean end tick per computer race, main / round 1 / now: Human 2945 / 3762 / 3574, Orc 3012 / 3837 / 3628, Dwarf 3269 / 5203 / 4112, Elf 3813 / 6118 / 5255, Undead 3273 / 3645 / 3583.

## Checks (merged tree)

- Unity `RunOpeningEconomy`: exit 0, marker present. `uncalled.py` lists only `VerifyAi095UnknownKindFallback`, which c8a1838f also has.
- Pins: `.tmp/pins-ai445.txt`, 801 lines: `pins-current.txt` (795) plus AI398_WAVE x2 and AI445 x4; 42 changed lines, the same groups as in round 1.
- `world-parity.ps1` (areas with stats): WORLD_PARITY_OK scripts=38. `build-parity.ps1`: AI238_BUILD_PARITY_OK scripts=7. `WorldSkirmishTest -skirmishPhase all`: exit 0, AI248A_GOLDEN scripts=6 checksumsEqual=1, AI248A_SKIRMISH_OK; no golden file changed. No Web build.
- Screen check: `.tmp/ai-445-shots/state.json` (Hard, tick 5202, four towers and three walls, three player scouts near the computer base).

## Weak or open

- Elf on Normal misses the goal: a beginner lasts 6789 against a limit of 5859 (1.5 x main). Elf soldiers come too slowly for timing alone.
- Dwarf is 74 ticks over its limit (1.32 x main).
- Undead New ends 166 ticks earlier than main (unchanged since round 1); Orc, Human, Dwarf and Elf beginners still last longer than on main.
- The forced second wave leaves no soldier at home; the towers are the guard then. A good player is not slowed by the defence.
- A later wave sent by the overdue timer can be smaller than the one before.
- No playtest by hand.

Next action: the coordinator looks at the staged save and merges `c/ai-398-445-computer`, accepting or carding the Elf gap.

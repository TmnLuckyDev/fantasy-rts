# AI-398 / AI-445 Harder computer: gathered waves and a defence

Status: In Progress (waiting for the Unity fixture run). Branch `c/ai-398-445-computer`, base main 835e8e0d. Normal and Hard only; Easy and First Land are unchanged. No new save fields; Phaser `src/` and Quantum untouched.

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

## Weak or open

- A good player needs no longer than before: the bot attacks at about tick 3000 with far more soldiers than the computer has, so two to four towers do not hold it.
- A Normal beginner loses about 55 s later than before (first Hall hit 3943 against 2389): the old early hit came from the straggler stream.
- A wave sent by the overdue timer can be smaller than the one before.
- The matrix covers Ashford Classic with a Human player; other maps and races are only checked for towers, walls and open ways.

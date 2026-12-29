# AI-493 Match length and fairness

**Complete.** Owner Codex. 4,180 new runs. Measured `bcffc05c` from `int/heroes2` on Ashford Classic with fixed starts using the Windows x64 .NET SDK 5.0.401 Release lab and three isolated match workers. The Unity project specifies 6000.6.5f1. The pre-change Normal and Hard replay uses `dc96b5fd`, after Undead carry 25 and the chase limit, before the 2,000 HP shooting halls, Ogre cleave and Standard kit rollout.

## Player script vs computer

Every difficulty × script row pools all 25 ordered race pairs, with **150 matches per arm** and six offsets per cell (0, 47, 93, 141, 187, 233 ticks). Timings are median minutes. Each slash is **current / skills off**. Damage is the first enemy HP removed by either side. Hall time uses games with a hall fall. Elapsed time includes 20-minute timeouts. The CSV gives win percentages, both hall fall times and event counts for every cell at 20 ticks per second. [Match cells](ai-493-match-cells.csv)

| Difficulty | Script | Wins | Wins before | Elapsed | First damage | First hall fall | Reached 10m |
|---|---|---:|---:|---:|---:|---:|---:|
| Easy | Beginner | 0 / 0 | — | ≥20 / ≥20 | 2.3 / 2.3 | 7.1 / 6.2 | 138 / 141 |
| Easy | Average | 147 / 147 | — | 5.9 / 5.9 | 2.3 / 2.3 | 5.9 / 5.9 | 2 / 2 |
| Easy | Good | 150 / 150 | — | 3.3 / 3.3 | 2.3 / 2.3 | 3.3 / 3.3 | 0 / 0 |
| Normal | Beginner | 0 / 0 | 0 | 3.8 / 4.3 | 1.8 / 1.8 | 3.6 / 4.1 | 26 / 13 |
| Normal | Average | 39 / 30 | 36 | 7.0 / 7.4 | 1.8 / 1.8 | 7.0 / 7.4 | 19 / 13 |
| Normal | Good | 150 / 150 | 150 | 3.3 / 3.3 | 1.7 / 1.7 | 3.3 / 3.3 | 0 / 0 |
| Hard | Beginner | 0 / 0 | 0 | 2.9 / 2.1 | 1.5 / 1.5 | 2.9 / 2.1 | 0 / 0 |
| Hard | Average | 0 / 1 | 0 | 5.5 / 5.2 | 1.4 / 1.4 | 5.5 / 5.2 | 9 / 5 |
| Hard | Good | 150 / 150 | 150 | 3.3 / 3.3 | 1.4 / 1.4 | 3.3 / 3.3 | 0 / 0 |

**Easy is too easy for these Average and Good scripts.** The Beginner script stays home, so its useful measure is survival. It held to the cap in 138/150 and lost 12, nine as Undead. **Normal is slightly easier** for Average, with wins rising from 36 to 39 of 150. **Hard has the same win rates** as before. Its Average median rose from 4.4 to 5.5 minutes. PvE lasted a median of 3.8 minutes overall. Outside Easy Beginner, 56/1,200 matches reached ten minutes.

**Hero effect.** Disabling signatures and Standard skills on both sides changed 44/1,350 outcomes and left the paired median duration unchanged. The largest win-rate effect was Normal Average, at 20% without skills and 26% with them. Heroes retained their base attacks, innate traits, XP and regeneration. The current lab scripts used a shared casting policy. The historical player script issued no casts. The shipped computer's Standard kit call runs on Normal and Hard for Human and Orc.

## Race vs race, both seats

Each pair replayed the same 12 mirrored AI-052 rush, economy or tower openings in both seats, with 24 games per arm and a 25-minute cap. The first race earns one point per win and half per draw or timeout. Brackets are approximate 95% Wilson intervals using 12 seat pairs. [AI-052 reference](ai-052-after-undead.md)

| Pair | AI-052 % | First race west / east % | Current % [95%] | Skills off % | Median min old → current |
|---|---:|---:|---:|---:|---:|
| Human–Orc | 37.5 | 75.0 / 41.7 | 58.3 [32–81] | 41.7 | 2.8 → 3.0 |
| Human–Dwarf | 72.9 | 75.0 / 75.0 | 75.0 [47–91] | 91.7 | 3.0 → 3.1 |
| Human–Elf | 14.6 | 41.7 / 37.5 | 39.6 [18–66] | 37.5 | 2.6 → 2.8 |
| Human–Undead | 52.1 | 66.7 / 75.0 | 70.8 [43–89] | 79.2 | 2.7 → 2.8 |
| Orc–Dwarf | 72.9 | 66.7 / 75.0 | 70.8 [43–89] | 83.3 | 3.0 → 3.2 |
| Orc–Elf | 16.7 | 29.2 / 4.2 | 16.7 [5–45] | 31.3 | 2.7 → 2.8 |
| Orc–Undead | 58.3 | 75.0 / 83.3 | 79.2 [51–93] | 79.2 | 2.6 → 2.8 |
| Dwarf–Elf | 4.2 | 8.3 / 0.0 | 4.2 [0–30] | 12.5 | 2.6 → 2.6 |
| Dwarf–Undead | 79.2 | 83.3 / 75.0 | 79.2 [51–93] | 75.0 | 2.8 → 2.9 |
| Elf–Undead | 91.7 | 79.2 / 62.5 | 70.8 [43–89] | 70.8 | 2.6 → 2.8 |

**Fairness and pacing.** Eight pairs fall outside the 35–65% band by script score. Human–Orc and Human–Elf are inside it. Dwarf–Elf is the clearest skew, with its interval entirely below 35%. Skills changed 42/240 outcomes. The seat-swapped median rose from 2.7 to 2.9 minutes and ten-minute games rose from 7 to 23 of 240. The skills-off arm reached ten minutes 22 times.

**What people need to verify.** Fixed openings and target selection shape the results. The player scripts omit Ogre recruitment, and the mirrored scripts know the enemy hall. Phone play is needed to judge perceived difficulty, scouting and counters, and whether a ten-minute match has a distinct second phase. Unity, Quantum and device play were outside the lab.

**Measured number option.** Halls at 2,400 HP instead of 2,000 added a paired median of 0.75 seconds on Normal and 0.65 on Hard. The Good script still won 50/50 per difficulty and zero reached ten minutes. The test covered all 25 race pairs at offsets 0 and 141. The trial ran in scratch only. Raw logs and the runner are in .tmp-lab.

**Next action.** Decide whether the measured gain justifies 2,400 HP halls.

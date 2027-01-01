# AI-572 · Race table after soldier strengths

**Complete, measure-only.** Owner Codex. Base `1f8d208e`, dependencies AI-553 and approved AI-503. [AI-052](ai-052-after-undead.md) covered Ashford cross-race pairs with 24 games each and recorded no building counts. The lab reproduced all 240 published outcomes, end ticks and first attacks from `5976b21c`, then ran the same openings on today's rules.

**Current sample.** 2,400 games on Ashford Classic and Pinewatch Vale, with 48 per ordered pair per map (24 openings × both seats). Both bots used the same rush, economy or tower script, with hero picks swapped with the seats. Scripts know the enemy hall, use fixed attack thresholds and use the historical hero setup. [All 50 rows, mirrors, win rates and durations](../../unity/Tools/RaceTableLab/results/ordered-summary.csv) · [Current match data](../../unity/Tools/RaceTableLab/results/current.csv) · [Historical reruns](../../unity/Tools/RaceTableLab/results/ai-052-replayed.csv)

Each cell is the first race's score %, with draws and 25-minute timeouts worth half. Current cells pool both orderings (96 games) and give approximate 95% Wilson intervals using the seat-swapped opening as the sample. The matched change uses the 24 original Ashford games and a 95% paired bootstrap by opening, in percentage points.

| First race vs second | AI-052 | Ashford [95%] | Pinewatch [95%] | Matched Ashford change [95%] |
| --- | ---: | ---: | ---: | ---: |
| Human vs Orc | 37.5 | 56.3 [42.3, 69.3] | 63.0 [48.9, 75.2] | +16.7 [0.0, 33.3] |
| Human vs Dwarf | 72.9 | 76.0 [62.3, 85.9] | 96.9 [87.5, 99.3] | +2.1 [−16.7, 20.8] |
| Human vs Elf | 14.6 | 28.1 [17.4, 42.1] | 27.1 [16.6, 41.0] | +14.6 [2.1, 29.2] |
| Human vs Undead | 52.1 | 76.6 [62.9, 86.3] | 100.0 [92.6, 100.0] | +18.8 [0.0, 39.6] |
| Orc vs Dwarf | 72.9 | 74.5 [60.7, 84.7] | 94.8 [84.6, 98.4] | −2.1 [−31.3, 27.1] |
| Orc vs Elf | 16.7 | 25.5 [15.3, 39.3] | 28.1 [17.4, 42.1] | +14.6 [4.2, 27.1] |
| Orc vs Undead | 58.3 | 77.1 [63.5, 86.7] | 97.9 [89.1, 99.6] | +18.8 [−2.1, 41.7] |
| Dwarf vs Elf | 4.2 | 10.4 [4.5, 22.2] | 8.9 [3.6, 20.2] | +8.3 [−8.3, 29.2] |
| Dwarf vs Undead | 79.2 | 74.0 [60.1, 84.3] | 95.8 [86.0, 98.8] | +4.2 [0.0, 12.5] |
| Elf vs Undead | 91.7 | 80.2 [66.9, 89.0] | 87.0 [74.7, 93.8] | −12.5 [−33.3, 0.0] |

Elf led all four of its cross-race matchups on both maps. Pinewatch amplified Undead's losses and Dwarf's losses to Human and Orc. On matched Ashford openings, median length went from 2:45 to 2:50, and mean completed farms/barracks/ranges/towers per side rounded to 3.3/2.2/0.8/1.1 in both runs. Combat recruits rose from 40.8 to 49.9 per side. Across the wider current sample, Ashford and Pinewatch medians were 2:53 and 3:01, with 56 and 19 timeouts. Pinewatch sides finished 4.1 farms and trained 69.7 troops on average, compared with 3.3 and 50.6 on Ashford.

**One proposal for decision.** Use producer-aware construction in future balance labs. In 192 paired reruns per map, skipping the unused Undead Range saved 0.8 completed ranges per Undead side on each map. Undead's score moved +4.9 points [0.0, 9.9] on Ashford and −1.0 [−3.1, 0.8] on Pinewatch. This is a lab policy.

**Checks and Unity.** Windows .NET SDK 5.0.401 Release (`net5.0`), collection and CSV reread, source fixture check and duplicate signature scan passed. All 240 matched end-state hashes moved. The CSVs name each matchup, seed and seat with its hash. The comparison spans AI-503, Hall/Ogre combat, fog routing and added fallen-hero hash fields. Existing pins match the base. AI-503 previously moved `troops` from `55a1d6f0009c4cfe` to `bb79537edde6c4e0` and Pinewatch combat checkpoints at ticks 100–700 as the counter hits changed damage. The headless counter replay reached hash `1a3084ceaa8e83dd` with fingerprint `30fac81e`. Unity 6000.6.5f1 still owes RECRUIT text and combat verification under player fog and Standard kits, including Quantum parity.

**Next action.** Coordinator runs `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 and records `unit_lines=1` and the existing `troops` pin.

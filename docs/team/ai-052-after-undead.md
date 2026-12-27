# AI-052 race measurements after the Undead load and chase changes

The lab and its result files are on branch `codex/ai-052-after-undead`, not on main, so links into `OpeningsLab` work only there.

**Complete.** Owner Codex. Depends on AI-145, the AI-464 worker load and the AI-454 chase rule. The Windows .NET SDK 5.0.401 Release build for `net5.0` passed with the existing `Plan.Elites` warning. A worker filled 25 gold, wood and stone on separate gather orders in both builds. With the chase rule the test Footman pursued seven cells west and resumed its attack-move to (25,12). With the four AI-454 simulation files restored to their pre-merge versions in scratch, it pursued sixteen cells and was still at (4,12) after 500 ticks.

The [live-rules run](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/after-undead-current.csv) completed 240 matches in 167 seconds on fresh seeds 1020–1031. Every seed and race pair ran in both seats on Ashford Classic with starting heroes and mirrored rush, economy or tower plans. Scores award one point for a win and half for a draw. Brackets give approximate 95% Wilson intervals using 12 seat pairs as the effective sample size. Changes use independent Newcombe intervals in percentage points against the [old table](ai-052-race-table.md).

| First race vs second | Old % | Current % [95%] | Change in points [95%] |
|---|---:|---:|---:|
| Human vs Orc | 66.7 | 37.5 [16.5, 64.6] | −29.2 [−57.8, 9.5] |
| Human vs Dwarf | 83.3 | 72.9 [44.8, 89.9] | −10.4 [−41.0, 22.5] |
| Human vs Elf | 18.8 | 14.6 [3.8, 42.6] | −4.2 [−34.4, 26.7] |
| Human vs Undead | 83.3 | 52.1 [27.0, 76.2] | −31.3 [−59.1, 5.8] |
| Orc vs Dwarf | 79.2 | 72.9 [44.8, 89.9] | −6.3 [−37.7, 26.8] |
| Orc vs Elf | 8.3 | 16.7 [4.7, 44.8] | +8.3 [−21.3, 37.3] |
| Orc vs Undead | 81.3 | 58.3 [32.0, 80.7] | −22.9 [−52.4, 13.1] |
| Dwarf vs Elf | 0.0 | 4.2 [0.4, 30.1] | +4.2 [−20.4, 30.1] |
| Dwarf vs Undead | 62.5 | 79.2 [50.9, 93.3] | +16.7 [−18.6, 47.2] |
| Elf vs Undead | 91.7 | 91.7 [64.6, 98.5] | 0.0 [−27.9, 27.9] |

Undead's scores against Human (47.9%) and Orc (41.7%) are inside 35–65% by point estimate. It is below the band against Dwarf (20.8%) and Elf (8.3%). Every per-rival interval extends below 35%, and the Elf interval reaches only 35.4%. The old-to-new intervals all include zero. That comparison mixes the load and chase changes with fresh command timing and flipped hero picks, so it cannot isolate the effect of load 25.

## Chase limit and Elf

The [96 paired control matches](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/after-undead-before-chase.csv) kept Undead carry at 25 and replayed the same Elf opponents, seeds, heroes, plans and seats. Elf went from 89.6% to 89.1% (−0.5 points, paired 95% interval −5.2 to +5.2). With the limit on, Elf scored 83–96% across opponents. Applying it changed 8 of 96 outcomes and 64 end times (43 shorter, 21 longer). Elf gained 2.1 points against Human, lost 4.2 against Orc and was flat against Dwarf and Undead.

## Elf variants

The five variants replayed 96 Elf scenarios each. Six arena settings ran 288 fights apiece on seeds 1060–1095. All 816 matches and 1,728 fights took about 11 minutes of run time across four serial workers. Each side got 2,640 gold plus wood (rounded within half a troop), six army mixes crossed with the other side's six, and one starting hero. Both seats played. The rivals' columns show **Elf match score % / arena margin**. Arena margin is Elf's remaining army value as a share of starting value minus its rival's, in points. Pooled changes have paired 95% bootstrap intervals, resampling whole seeds across seats and rivals. [Match data](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/after-undead-elf.csv) · [Arena data](../../unity/QuantumSim/Tools/OpeningsLab/results/race-table/) · [Analysis script](../../unity/QuantumSim/Tools/OpeningsLab/after-undead-report.mjs)

| Elf setting | Human | Orc | Dwarf | Undead | Pooled match % (change [95%]) | Pooled arena (change [95%]) |
|---|---:|---:|---:|---:|---:|---:|
| Current (8 ticks, 20 damage) | 85.4 / −7.9 | 83.3 / −3.5 | 95.8 / +10.5 | 91.7 / +7.5 | 89.1 | +1.7 |
| Blade and Polearm 8 → 9 ticks/step | 79.2 / −10.2 | 75.0 / −5.3 | 95.8 / +10.7 | 83.3 / +7.4 | 83.3 (−5.7 [−12.0, 0.0]) | +0.6 (−1.0 [−2.6, +0.4]) |
| Bladedancer damage 20 → 18 | 79.2 / −11.6 | 83.3 / −6.4 | 95.8 / +5.6 | 85.4 / +5.2 | 85.9 (−3.1 [−11.5, +4.2]) | −1.8 (−3.5 [−5.5, −1.8]) |
| Bladedancer damage 20 → 17 | 83.3 / −15.0 | 83.3 / −9.8 | 83.3 / +3.7 | 83.3 / +4.4 | 83.3 (−5.7 [−14.6, +2.6]) | −4.2 (−5.9 [−8.8, −3.3]) |
| 9 ticks and 18 damage | 75.0 / −13.4 | 85.4 / −8.9 | 95.8 / +6.6 | 79.2 / +3.6 | 83.9 (−5.2 [−12.5, +1.0]) | −3.0 (−4.7 [−7.6, −2.2]) |
| 9 ticks and 17 damage | 75.0 / −15.9 | 83.3 / −10.8 | 79.2 / +3.1 | 75.0 / +2.8 | 78.1 (−10.9 [−21.4, −2.1]) | −5.2 (−6.9 [−10.5, −3.6]) |

Even the largest tested reduction left Elf at 75–83% across opponents. The equal-budget results show why a broad nerf is risky. Elf already trailed Human and Orc in open-ground trades, and the strongest variant widened those deficits by 8.0 and 7.3 points respectively.

## What the bots may explain

The full-match scripts mirror each opening, see the enemy HQ before scouting, and use fixed attack thresholds and reinforcement batches. They build an Undead range even when the planned ranged troop trains at the barracks. The earlier lab found that skipping just that range raised Undead's score by 27 points and that crossing the plans cut Elf's score by 30 points. Those tests used the old rules. The arena also scripts its orders and omits the economy. Human PvP, Unity and device behavior were outside this run. [Earlier bot comparisons](ai-052-race-table.md)

**Recommendation.** Playtest slowing Elf Blade and Polearm from 8 to 9 ticks per step, with Bladedancer damage at 20. The pace change trimmed Elf's full-match lead by 5.7 points, though the interval reaches zero. It cost about one point in pooled arena margin and made Elf's already weak trade against Human about 2.4 points worse. The user decides whether to try it.

**Next action.** Decide whether to approve the 8 → 9 ticks-per-step human playtest.

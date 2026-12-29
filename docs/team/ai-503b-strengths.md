# AI-503b · Mild soldier strengths

**Recommendation.** Keep added counter damage at 0%. None of the tested strengths delivered a small, reliable advantage. Owner Codex. Based on AI-503 at `8cdb047b`.

## What the fights show

The 2,632-fight screen tested 0%, 10%, 15% and 20%. In a pure fight only its one relevant bonus can trigger, so the results also apply when that strength is isolated. The precision run used 10,080 fights, with both seats for each of 420 sampled army and spacing setups per direction and budget. Equal budgets were within 5%. The larger rival had 20–30% more to spend, targeting 25%. Paired 95% intervals for the change in wins had half-widths of at most 3.8 percentage points.

| Answer against rival | Screen wins at 0 / 10 / 15 / 20% | Precision wins at 0% → 20% (95% interval at 20%) | Larger rival wins at 20% |
| --- | ---: | ---: | ---: |
| Guards against close | 30.0 / 41.7 / 46.7 / 58.3% | 21.8 → 48.3% (43.6–53.1%) | 99.5% |
| Close against shooters | 100 / 100 / 100 / 100% | 100 → 100% (99.1–100%) | 1.1% |
| Shooters against guards | 0.8 / 4.6 / 11.5 / 13.1% | 1.7 → 19.9% (16.3–24.0%) | 100% |

Equal-cost guards at 20% won 75.3% as Human, 69.4% as Orc, 64.0% as Dwarf, 24.1% as Elf and 2.0% as Undead. Under unchanged rules, larger shooter armies won 8.2% of their fights against close troops.

**Tailored armies.** The 16,324 mixed fights covered all single, two-way and three-way strengths at each common percentage. Across 302 cost-matched comparisons per table, even the best tailored result trailed the balanced mix by 3.7 points. Against guard-heavy rivals the tailored plan bought 998 shooters and 422 close troops across 96 trials. The shooters always landed first (69 on a guard), and 894 first damaged a guard. The tailored roster reached its targets with no guard screen of its own. The isolated 20% shooter bonus raised its score from 0% to 6.3%, against 53.1% for the balanced mix. Against close-heavy rivals, the guard-heavy reply already beat the balanced mix. At 20%, 511 of its 550 guards first hit close troops, and its score rose from 50% to 64%, against 16% for balanced. The tested percentages reinforced the guard reply and left the shooter reply well behind.

## Race balance

Noise A and B used the same zero-bonus rules with different openings, 12 seat-swapped opening pairs each per matchup, on Ashford Crossing Classic. Draws count half. The 2,432 whole games include these controls and their extensions. The treatment reused each opening, hero kit and seat with only the 20% guard bonus. Scores are from the first race’s perspective. The independent-opening noise intervals had 95% half-widths of 28.4–60.7 points.

| Race pair | Unchanged A / B | Noise shift | Guard opening pairs | Guard shift ± 95% half-width |
| --- | ---: | ---: | ---: | ---: |
| Human / Orc | 45.8 / 66.7% | +20.8 | 56 | −2.7 ± 3.1 |
| Human / Dwarf | 62.5 / 64.6% | +2.1 | 96 | +0.3 ± 3.9 |
| Human / Elf | 41.7 / 45.8% | +4.2 | 96 | +2.3 ± 4.1 |
| Human / Undead | 95.8 / 83.3% | −12.5 | 56 | 0.0 ± 2.9 |
| Orc / Dwarf | 66.7 / 54.2% | −12.5 | 56 | +0.9 ± 4.1 |
| Orc / Elf | 43.8 / 66.7% | +22.9 | 72 | +3.5 ± 3.8 |
| Orc / Undead | 75.0 / 79.2% | +4.2 | 24 | +2.1 ± 4.4 |
| Dwarf / Elf | 41.7 / 37.5% | −4.2 | 72 | −4.9 ± 4.0 |
| Dwarf / Undead | 66.7 / 66.7% | 0.0 | 24 | −1.0 ± 2.2 |
| Elf / Undead | 60.4 / 56.3% | −4.2 | 56 | 0.0 ± 2.9 |

Paired 95% intervals use the average of both seats for each opening. Half-widths of 2.2–4.4 points meet the five-point resolution target. No race shift was established beyond five points, so the final table needs no race-specific correction.

## Soldier table

The matchups below describe existing open-ground results. The percentages are the recommended added damage.

| Soldier | Good against | Weak against | How much |
| --- | --- | --- | ---: |
| Close troops | Guards and shooters | — | 0% |
| Guards | Shooters | Close troops | 0% |
| Shooters | — | Guards and close troops | 0% |
| Siege and support | — | — | 0% |

**Complete.** CounterLab and this report are the only changes. Windows x64, .NET SDK 5.0.401 Release, four simulation workers and a clean compile. Both simulations on the review branch still share AI-503’s 15% table. Unity 6000.6.5f1, Quantum replay, mobile and manual unit control remain unverified. CSV shards are in CounterLab’s `obj/round2`.

**Next action.** Keep AI-503’s 15% review table out of the next integration build.

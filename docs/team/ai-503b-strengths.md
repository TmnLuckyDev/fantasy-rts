# AI-503b · Mild soldier strengths

**In progress.** Owner Codex. Based on AI-503 at `8cdb047b` and its CounterLab. Windows x64, .NET SDK 5.0.401 Release, four simulation workers. Unity 6000.6.5f1 editor and mobile gates are coordinator work.

The opening-noise pilot completed 480 games on Ashford Crossing Classic. Two independent sets of 12 openings per race pair used both seats and the same zero-bonus rules. Draws count half. Each shift is from the first race’s perspective, in percentage points.

| Race pair | Run A | Run B | Shift |
| --- | ---: | ---: | ---: |
| Human / Orc | 45.8% | 66.7% | +20.8 |
| Human / Dwarf | 62.5% | 64.6% | +2.1 |
| Human / Elf | 41.7% | 45.8% | +4.2 |
| Human / Undead | 95.8% | 83.3% | −12.5 |
| Orc / Dwarf | 66.7% | 54.2% | −12.5 |
| Orc / Elf | 43.8% | 66.7% | +22.9 |
| Orc / Undead | 75.0% | 79.2% | +4.2 |
| Dwarf / Elf | 41.7% | 37.5% | −4.2 |
| Dwarf / Undead | 66.7% | 66.7% | 0.0 |
| Elf / Undead | 60.4% | 56.3% | −4.2 |

The pilot’s 95% intervals have half-widths of 28.4–60.7 points, grouping both seats by opening. Treatment comparisons reuse opening, hero kit and seat so opening differences contribute less variance. The arena screen separates the three strength directions and tests mixtures of the three. Both shipping simulations still use the inherited rules. The lab builds with zero warnings and errors.

The 2,632-fight pure-group screen found that 20% moved guards against close troops from 30.0% to 58.3% wins. Close troops won 100% against equal-cost shooters with or without a bonus. Shooters against guards moved from 0.8% to 13.1%. The larger guard and close armies always won their respective tests. Larger shooter armies won 0.0–4.8% against close troops across the four tested strengths.

**Next action.** After `choice-screen` completes, rebuild CounterLab and run `node round2-run.mjs precision 0-0-0,20-20-20 arena-precision 5032 0 420`.

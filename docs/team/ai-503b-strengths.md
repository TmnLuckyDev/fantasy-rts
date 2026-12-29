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

All 21 nonzero tables completed the mixed-army sweep. The strongest single guard row raised the tailored guard-heavy reply’s score from 50% to 64% against close-heavy armies, against 16% for the balanced mix under the same rules. The strongest single shooter row raised the shooter-heavy reply from 0% to 6.3% against guard-heavy armies, against 53.1% for the balanced mix. Across those 96 shooter-heavy trials the shooters landed the first blow every time, hitting a guard in 69. Of the 998 shooters, 894 first damaged a guard. Those hits already reach the intended group. Replacing the balanced guard line with extra shooters still leaves a weaker army within the tested bonus range.

The precision run completed 10,080 fights with 420 independently drawn scenarios per strength direction and budget, both seats, troop counts 8–23 and gaps 5–9. The 95% Wilson win-rate intervals use the opening pair as the sample. Paired 95% shift half-widths were at most 3.8 points. Equal-cost wins at 0% and 20% were 21.8% → 48.3% for guards against close troops (43.6–53.1% at 20%), 100.0% → 100.0% for close against shooters (99.1–100%), and 1.7% → 19.9% for shooters against guards (16.3–24.0%). At 20%, the larger close, shooter and guard armies won 99.5%, 1.1% and 100% respectively. Guard wins at 20% by answering race were Human 75.3%, Orc 69.4%, Dwarf 64.0%, Elf 24.1% and Undead 2.0%.

The guard-only 20% match pilot reproduced the opening and seat of each of the 480 control games. Across ten race pairs, score shifts ranged from −4.2 to +5.2 points, with paired 95% half-widths of 2.2–9.1 points. No interval lay outside the five-point band. The precision extension is adding 72, 48 or 32 opening pairs where the pilot was wider or borderline, with both seats under both rules.

The first two extensions are complete. Human/Dwarf measures +0.3 ± 3.9 points and Human/Elf +2.3 ± 4.1, with 96 opening pairs each. Orc/Elf measures +3.5 ± 3.8 and Dwarf/Elf −4.9 ± 4.0, with 72 opening pairs each.

**Next action.** Finish `guard-narrow`, then run `node round2-summary.mjs matches noise-a,noise-b,guard-wide,guard-mid,guard-narrow guard-a guard-b guard-wide guard-mid guard-narrow` from CounterLab.

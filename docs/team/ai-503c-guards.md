# AI-503c · Guards against close troops

**Implemented for review.** Owner Codex. Based on AI-503b at `c274b01d`. Skirmish and online play share this table. RECRUIT shows “Strong vs close troops” on the four soldiers with extra damage. The old 15% counter table and its other counter text are gone. Prices, hit points and base damage are unchanged.

| Race | Soldier | Good against | Extra damage | Equal-cost wins before → after |
| --- | --- | --- | ---: | ---: |
| Human | Pikeman | Close troops | +5% | 46% → 58% |
| Orc | Cleaver | Close troops | +15% | 31% → 59% |
| Dwarf | Hammerguard | Close troops | +15% | 36% → 59% |
| Elf | Thorn Guard | Close troops | +35% | 2% → 60% |
| Undead | Ghoul | — | 0% | 0% → 0% |

Thorn Guard costs 105 gold and has 2 armor and longer reach than the 75-gold Bladedancer. Ghoul costs 105 gold and has the same 2 armor as the 60-gold Skeleton Warrior. Its speed and worker damage suit raiding. It won 16% at +35% and 68% at +70%. Abomination is the better Undead candidate at 220 gold, 6 armor and 295 hit points. It won 51% at +18.9% and 69% at +19% as hit damage rounded up, so the Undead bonus stays at zero.

**Arena.** On open ground each figure averages 240 fights, split evenly across the five opposing races and both seats (seed 503027). Close troops mixed ordinary and heavy melee soldiers. Equal costs were within 5%. Across the paired fights with about 25% extra to spend, the bigger army won 94% overall. The larger Ghoul army won 38%.

**Whole matches.** Same map, openings, heroes and seats as the zero-bonus controls, with both seats played and draws counted as half. Across 1,728 games, all ten race pairs moved by fewer than 5 points. Dwarf–Elf moved most, from 41.1% to 37.0% for Dwarf (−4.2 points, 95% interval −7.2 to −1.2, 96 opening pairs). Normal finished an average of 24.2 seconds later for the average script and 20.8 seconds later for the passive script. Hard finished 14.7 seconds earlier for each. All script outcomes matched across five starts per case, and average absolute timing changes stayed below 25 seconds.

**Checks.** Windows .NET SDK 5.0.401 Release compiled both simulations and passed the headless counter and recruit-text regression. CounterLab evidence is in `obj/round2/c-*.csv`. The online table fingerprint is `30fac81e`. Unity 6000.6.5f1 editor layout, Quantum replay and mobile builds remain for the coordinator.

**Next action.** Run the Unity `RunOpeningEconomy` gate on this branch and check `unit_lines=1`.

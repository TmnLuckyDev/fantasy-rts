| What you would notice | Who hits harder | Extra damage tested |
|---|---|---:|
| Send sword and axe troops after archers | Blades against Ranged | 25%, 40%, 60% |
| Shoot spear troops from a distance | Ranged against Polearms | 25%, 40%, 60% |
| Meet sword and axe troops with spears | Polearms against Blades | 25%, 40%, 60% |

**Recommendation.** Keep today's combat rules. "Blades hit archers harder, archers hit spears harder, and spears hit blades harder" fits in one line on the recruit screen. The first useful change appeared at 25%, when Polearms became the best answer to Blades for Human, Orc and Dwarf. Even 60% left Elf and Undead Blades unbeaten across the tested mixes and made some race scores worse. Each variant used the same bonus for all three edges, after armour on ordinary hits. The scratch switch defaults to 0%. Live rules need user approval.

**Human and Orc idea.** Give the Orc Ogre a small cleave against one adjacent enemy, using the existing cleave effect. The slower Ogre would reward fighting packed troops, while the faster Human Knight would reward flanking. Both can use their current art and attacks. This idea was untested.

### Equal-cost fights

Each setting ran 1,260 fights. Within each race, all six armies met each other at 1,320 gold plus wood, rounded within half a troop, with starting heroes and six arena scenarios in both seats. The armies were Blade, Polearm, Ranged, Heavy, Blade + Ranged and Polearm + Ranged. The margin is remaining army value as a share of starting value, minus the opponent's share.

| Bonus | Races with a mix that beats every other mix | Gain from picking for the opponent, points [95%] |
|---|---|---:|
| 0% | All five, Blade | 1.4 [0.7, 3.0] |
| 25% | Dwarf Polearm, Elf and Undead Blade | 3.5 [1.0, 7.0] |
| 40% | Elf and Undead Blade | 6.7 [3.0, 10.3] |
| 60% | Elf and Undead Blade | 11.8 [8.5, 14.5] |

The gain compares the best reply to each enemy mix with the best single mix across the same opponents. At 60% Human's best answer was Polearm against Blade and Heavy against Ranged. Human Ranged still lost to Polearm by 19.8 points [5.3, 30.1], and Undead Polearm lost to Blade by 34.4 [9.5, 54.5].

### Race against race

Each setting replayed all ten different-race pairs, with six mirrored rush, economy or tower scenarios in both seats on Ashford Classic (120 games). Wins score one and draws half. Changes below are pooled across each race's four rivals.

| Race | Today's score | 25% change | 40% change | 60% change |
|---|---:|---:|---:|---:|
| Human | 38.5% | +12.5 | +6.3 | +13.5 |
| Orc | 44.8% | -3.1 | -10.4 | -5.2 |
| Dwarf | 37.5% | +2.1 | +6.3 | +2.1 |
| Elf | 95.8% | -3.1 | 0.0 | -2.1 |
| Undead | 33.3% | -8.3 | -2.1 | -8.3 |

Every variant lowered at least one race's pooled score. At 40%, Orc fell 10.4 points [1.0, 16.7]. At 60%, Human's lead over Dwarf widened by 12.5 [0.0, 29.2], and Undead fell 8.3 points [95% interval for change -27.1 to +8.3]. Intervals resample whole scenarios with both seats together. Arena replies were selected and evaluated on the same scenarios. Scripted orders, fixed armies and one map limit what these results say about scouting, touch play and human PvP.

**Complete.** AI-052, owner Codex. Windows .NET SDK 5.0.401 Release, net5.0, two isolated workers, longest completed run 399 seconds. Unity, devices and online play were unverified. The current-branch control differed from the imported follow-up in two winners, so all comparisons use the new control. Raw CSVs (on branch codex/round-20261227d) and analysis script (on branch codex/round-20261227d).

**Next action.** Decide whether to run one lab-only follow-up with +25% Polearm damage against Blade as the sole counter.

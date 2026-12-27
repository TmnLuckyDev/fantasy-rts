| What changes | What the player notices |
| --- | --- |
| Hall defense | The hall fires an arrow once a second at a visible enemy fighter within three cells. The shot has 7 attack power before armor. |
| Hall durability | A fresh hall starts with 2,250 HP for every race. A saved hall keeps its current HP. |
| Ogre swing | An Orc Ogre deals 20% of its hit to one enemy beside the main target. |

**AI-480 implemented.** Owner Codex. Based on AI-301d2 (`dc96b5fd`). The user approved all three rules on 2026-12-27. Updated both simulations, the generated HP tables, the existing shot display, the info panel, and room version `ai480-1`. AI-107a can set only the passive hall's `fightUntil` / `FightUntil` to `int.MaxValue` at spawn. The timer is independent of recruitment and saved with the hall.

| Lab result | Control | 1,500 HP | 2,000 HP | 2,250 HP |
| --- | ---: | ---: | ---: | ---: |
| Seconds for an exposed hall to fall, normal wave / rush | | 18.1 / 19.1 | 23.3 / 25.0 | 25.8 / 27.9 |
| Halls saved with recall, normal wave / rush (40 each) | | 31 / 26 | 39 / 31 | 40 / 33 |
| Rush wins (40) | 8 | 8 | 6 | 2 |
| Economy wins (80) | 42 | 40 | 37 | 41 |
| Tower wins (40) | 30 | 31 | 37 | 37 |
| Median match minutes | 2.53 | 2.52 | 2.61 | 2.66 |

The lab ran under ten minutes with two workers. Each column used 100 Ashford bot matches across ten race pairs and both seats. The control used historical rules, including the 1,725 HP Dwarf hall. Test columns enabled both new attacks and all 40 exposed halls fell in each assault set. First-named race wins out of ten, in control / 1,500 / 2,000 / 2,250 order. Human-Orc 5/5/5/6, Human-Dwarf 9/9/7/7, Human-Elf 2/2/3/4, Human-Undead 8/8/8/7, Orc-Dwarf 8/7/7/6, Orc-Elf 2/2/3/4, Orc-Undead 8/8/6/6, Dwarf-Elf 2/2/4/4, Dwarf-Undead 7/7/8/7, Elf-Undead 6/6/7/8.

**Recommendation.** Keep the approved 2,250 in this branch and choose 2,000 for balance if revisiting it. At 2,250, rush wins fell below the 5-of-40 floor. The median match grew 5%, below the 25% threshold.

**Verified.** Windows .NET SDK 5.0.401 Release, three fixture keys with a JSON shim, generated table check, both mirrored replays and the concealed Elf replay. Both outcome replays still remove the Peasant on the Hall defeat tick. The five Normal first-wave rosters and departure times matched control. First Land Easy, Normal and Hard passive ends moved to ticks 13,531, 11,731 and 4,300. Raw lab evidence is in `.tmp/ai480-results/`.

**Goldens.** Regenerated Oracle snapshots for `ai-221`, `ai-222`, and the three maps each under `p1-combat-*`, `p1-economy-*` and `p1-movement-*`. All start with new Hall HP. Combat can also change later snapshots. The coordinator must regenerate `Ai093S2NewMatchGolden` and `StateMoveGolden` for Unity JSON and all six `skirmish-{combat,movement}-*.golden` files for Quantum frame checksums. Unity 6000.6.5f1 editor, Quantum parity, in-engine visuals and player builds are pending. Local quota data was unavailable.

**Next action.** The coordinator runs the Unity `FirstMatchFixtureVerifier.RunOpeningEconomy` gate in this worktree to obtain the new Unity JSON pins.

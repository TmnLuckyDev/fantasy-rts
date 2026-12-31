# AI-552 Campaign difficulty curve

**Lab complete.** Owner Codex. Eight Human chapters from gathered baseline `e645c386`, compared with `2750ef8a`. 30 seeds per difficulty and profile in each phase, 540 seed sequences and 2,389→2,212 attempts. Campaign clears within the retry limit rose from 237 to 270 of 270.

The lab used the production campaign record, carrying each hero’s XP and learned skills from the latest win. Retry variants stop after three attempts. Later chapters after a failed sequence use the last valid record and count as diagnostics in the chapter table. Windows, .NET SDK 5.0.401, Release. Project Unity 6000.6.5f1. Editor and mobile build checks are pending.

- **Hard spikes.** First-try wins out of 30 improved in 01 (17→27 average), 03 (14→30 new, 9→30 average), 04 (7→24 average), 06 (11→28 new) and 07 (22→25 new). Edits changed guard counts and positions, Ashford supplies, Twinmere’s reserve timing, the mine pursuit and the Narrows tower. Removing the inner Hard Empty Camp tower gave the new profile a safer route back after a buy-back.
- **Pace and buy-backs.** Chapters 02, 06 and 07 had median final attempts of 67–165s. Twinmere’s hold and ending total 630s. Ironbreak medians were 766–956s. Empty Camp lab-cap hits were 6→0. One mine attempt still timed out and won on retry. Buy-back attempts ending unsuccessfully after gold dipped below the cost of a Footman fell from 14 to 0.
- **Use.** Spotter’s Flare, Brace and Last Stand had no observed activation in the final lab runs. Every fielded unit type saw orders or combat somewhere in the campaign. Millbrook’s peasants and the mine’s Scout were idle in their own chapters.

**Table.** Before above after. One line means equal. Each cell gives wins on try 1/2/3 and unresolved, then final-attempt median seconds, median hero level from start to finish, median nonhero unit losses and mean stars. Failed runs count as zero stars.

| Mission | New | Average | Good |
|---|---|---|---|
| 01 easy | 30/0/0/0 · 146 · 1→2 · 0 · 1.0 | 30/0/0/0 · 108 · 1→2 · 2 · 1.0 | 30/0/0/0 · 147 · 1→2 · 1 · 3.0 |
| 02 easy | 30/0/0/0 · 82 · 1→3 · 1 · 3.0 | 30/0/0/0 · 72 · 1→3 · 1 · 3.0 | 30/0/0/0 · 67 · 1→3 · 1 · 3.0 |
| 03 easy | 30/0/0/0 · 585 · 2→3 · 6 · 3.0 | 30/0/0/0 · 375 · 2→3 · 4 · 3.0 | 30/0/0/0 · 265 · 2→3 · 3 · 3.0<br>30/0/0/0 · 269 · 2→3 · 3 · 3.0 |
| 04 easy | 30/0/0/0 · 630 · 3→3 · 14 · 1.4 | 30/0/0/0 · 630 · 3→3 · 12 · 2.9 | 30/0/0/0 · 630 · 3→3 · 9.5 · 3.0 |
| 05 easy | 30/0/0/0 · 343 · 3→4 · 13.5 · 1.0 | 30/0/0/0 · 260 · 3→4 · 2 · 1.0 | 30/0/0/0 · 234 · 3→4 · 1 · 1.1 |
| 06 easy | 30/0/0/0 · 78 · 3→4 · 1 · 1.0 | 30/0/0/0 · 128 · 3→4 · 0 · 1.0 | 30/0/0/0 · 157 · 3→4 · 0 · 3.0 |
| 07 easy | 30/0/0/0 · 94 · 4→5 · 1 · 1.0 | 30/0/0/0 · 95 · 4→5 · 0 · 1.0 | 29/1/0/0 · 106 · 4→5 · 0 · 3.0 |
| 08 easy | 30/0/0/0 · 789 · 5→5 · 2 · 3.0 | 30/0/0/0 · 774 · 5→5 · 1 · 3.0 | 30/0/0/0 · 782 · 5→5 · 0 · 3.0 |
| 01 normal | 30/0/0/0 · 153 · 1→2 · 1 · 1.0 | 29/1/0/0 · 130 · 1→2 · 6 · 1.0 | 30/0/0/0 · 170 · 1→2 · 7 · 3.0 |
| 02 normal | 30/0/0/0 · 90 · 1→3 · 4 · 3.0 | 30/0/0/0 · 82 · 1→3 · 3 · 3.0 | 30/0/0/0 · 77 · 1→3 · 3 · 3.0 |
| 03 normal | 30/0/0/0 · 592 · 2→3 · 13.5 · 2.9 | 30/0/0/0 · 382 · 2→3 · 13.5 · 3.0<br>30/0/0/0 · 383 · 2→3 · 13.5 · 3.0 | 30/0/0/0 · 266 · 2→3 · 9 · 3.0<br>30/0/0/0 · 268 · 2→3 · 9.5 · 3.0 |
| 04 normal | 28/2/0/0 · 630 · 3→3 · 17.5 · 1.3 | 30/0/0/0 · 630 · 3→3 · 16 · 2.9 | 30/0/0/0 · 630 · 3→3 · 16 · 3.0 |
| 05 normal | 30/0/0/0 · 466 · 3→4 · 41 · 1.0 | 30/0/0/0 · 286 · 3→4 · 12 · 1.0 | 30/0/0/0 · 244 · 3→4 · 7 · 1.0 |
| 06 normal | 22/8/0/0 · 79 · 3→4 · 1 · 1.0 | 30/0/0/0 · 129 · 3→4 · 0 · 1.0 | 30/0/0/0 · 162 · 3→4 · 1 · 3.0 |
| 07 normal | 30/0/0/0 · 105 · 4→5 · 4 · 1.0<br>30/0/0/0 · 105 · 4→5 · 5 · 1.0 | 30/0/0/0 · 95 · 4→5 · 2 · 1.0<br>30/0/0/0 · 106 · 4→5 · 1 · 1.0 | 29/1/0/0 · 116 · 4→5 · 1 · 3.0<br>28/2/0/0 · 121 · 4→5 · 1 · 3.0 |
| 08 normal | 30/0/0/0 · 794 · 5→5 · 9.5 · 3.0 | 30/0/0/0 · 786 · 5→5 · 3 · 3.0 | 30/0/0/0 · 766 · 5→5 · 1.5 · 3.0 |
| 01 hard | 29/1/0/0 · 156 · 1→2 · 2 · 1.0<br>30/0/0/0 · 152 · 1→2 · 1 · 1.0 | 17/9/2/2 · 140 · 1→2 · 6 · 0.9<br>27/3/0/0 · 136 · 1→2 · 6 · 1.0 | 28/1/1/0 · 179 · 1→2 · 7 · 3.0<br>30/0/0/0 · 172 · 1→2 · 7 · 3.0 |
| 02 hard | 30/0/0/0 · 97 · 1→3 · 6 · 3.0<br>30/0/0/0 · 96 · 1→3 · 6 · 3.0 | 30/0/0/0 · 89 · 1→3 · 5 · 3.0<br>30/0/0/0 · 85 · 1→3 · 5 · 3.0 | 30/0/0/0 · 83 · 1→3 · 5 · 3.0<br>30/0/0/0 · 81 · 1→3 · 4 · 3.0 |
| 03 hard | 14/11/1/4 · 631 · 2→3 · 43 · 1.8<br>30/0/0/0 · 610 · 2→3 · 24 · 2.3 | 9/5/7/9 · 401 · 2→3 · 45.5 · 2.1<br>30/0/0/0 · 376 · 2→3 · 21.5 · 3.0 | 29/1/0/0 · 284 · 2→3 · 37.5 · 3.0<br>30/0/0/0 · 278 · 2→3 · 20 · 3.0 |
| 04 hard | 14/11/2/3 · 630 · 3→3 · 18 · 1.5<br>25/4/1/0 · 630 · 3→3 · 19 · 1.7 | 7/7/4/12 · 630 · 3→3 · 18 · 1.7<br>24/5/1/0 · 630 · 3→3 · 18 · 2.9 | 30/0/0/0 · 630 · 3→3 · 19 · 3.0 |
| 05 hard | 24/6/0/0 · 615 · 3→4 · 73 · 1.0<br>30/0/0/0 · 530 · 3→4 · 55.5 · 1.0 | 30/0/0/0 · 287 · 3→4 · 18.5 · 1.0<br>30/0/0/0 · 285 · 3→4 · 12.5 · 1.0 | 30/0/0/0 · 248 · 3→4 · 12 · 1.0<br>30/0/0/0 · 244 · 3→4 · 7 · 1.1 |
| 06 hard | 11/6/4/9 · 82 · 3→4 · 2 · 0.7<br>28/2/0/0 · 82 · 3→4 · 2 · 1.0 | 28/2/0/0 · 133 · 3→4 · 1 · 1.0<br>29/1/0/0 · 134 · 3→4 · 1 · 1.0 | 17/8/4/1 · 165 · 3→4 · 2 · 2.9<br>21/6/3/0 · 165 · 3→4 · 3 · 3.0 |
| 07 hard | 22/4/4/0 · 110 · 4→5 · 9 · 1.0<br>25/5/0/0 · 108 · 4→5 · 8 · 1.0 | 29/1/0/0 · 108 · 4→5 · 5 · 1.0<br>30/0/0/0 · 113 · 4→5 · 6 · 1.0 | 25/5/0/0 · 118 · 4→5 · 3 · 3.0<br>28/2/0/0 · 124 · 4→5 · 3 · 3.0 |
| 08 hard | 30/0/0/0 · 956 · 5→5 · 38 · 2.2 | 30/0/0/0 · 773 · 5→5 · 7 · 3.0 | 30/0/0/0 · 767 · 5→5 · 2.5 · 3.0 |

**Verification and next action.** MissionLab passed all eight chapter fixtures. Coordinator next action is to run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on this branch. Raw attempt CSVs and the lab fixture log are under `.tmp-ai-552`.

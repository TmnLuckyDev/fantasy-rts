# AI-573 | Keepsakes proposal

**Proposal complete.** Owner Codex. AI-539 decision pending. [AI-520a](ai-520a-human-campaign.md) named four bonuses. Their later balance effect was missing.

Record one keepsake when a player wins with its optional goal complete, using the existing campaign goal record so qualifying past wins count. Apply it in later chapters, including replays, to the active campaign hero and any replacement. Skirmish and online matches use zero keepsakes.

| Optional find | Keepsake and item text | Hero bonus | Solo effect in Normal 08 |
| --- | --- | --- | --- |
| 01 · Save the reeve's chest | Reeve's Buckler · “A dented shield from the reeve's chest.” | +1 armour against ordinary attacks | 0 / 0 / 0 seconds |
| 02 · Climb to the watch stone | Marsh Cloak · “A thick cloak for the wet road.” | +30 current HP on spawn and +30 max HP | 0 / 0 / 0 seconds |
| 04 · Bring in the stranded wagon | Fenwick's Whetstone · “A pocket stone from Oda's tool roll.” | +3 ordinary attack damage | −8 / −0.1 / 0 seconds |
| 07 · Light the old beacon | Beacon Lamp · “A lamp kept burning at the crossing.” | +2 cells of fog reveal radius | +73 / +60 / +60 explored tiles |

**Measured.** [MissionLab profiles](ai-552-campaign-curve.md), Windows .NET SDK 5.0.401 Release, base `d72af91c`. Three seeds per difficulty and profile, 189 chapter pairs and 475 attempts including retries and solo runs. Pairs shared starting XP, skills and scripts and retained the finds’ existing rewards. Runs after a prior chapter failure are diagnostic. Solo effects are median changes versus zero keepsakes for new / average / good. Below, each cell shows first-try wins and wins by try three (each out of nine), then median paired changes in seconds and nonhero losses among pairs that both won.

| Mission · keepsakes tested | New | Average | Good |
| --- | --- | --- | --- |
| 02 · one | 9→9 / 9→9 · 0s · 0 | 9→9 / 9→9 · 0s · 0 | 9→9 / 9→9 · 0s · 0 |
| 03 · two | 8→8 / 9→9 · 0s · 0 | 6→7 / 8→9 · 0s · 0 | 9→9 / 9→9 · 0s · 0 |
| 04 · two | 6→7 / 7→9 · 0s · 0 | 6→7 / 7→7 · 0s · 0 | 9→9 / 9→9 · 0s · 0 |
| 05 · three | 9→9 / 9→9 · −12.8s · −2 | 9→9 / 9→9 · −0.1s · 0 | 9→9 / 9→9 · −2.4s · 0 |
| 06 · three | 9→9 / 9→9 · 0s · 0 | 9→9 / 9→9 · 0s · 0 | 8→9 / 9→9 · −0.8s · 0 |
| 07 · three | 9→9 / 9→9 · 0s · 0 | 9→9 / 9→9 · 0s · 0 | 9→9 / 9→9 · 0s · 0 |
| 08 · four | 8→9 / 9→9 · −2.5s · −2 | 9→9 / 9→9 · −0.1s · 0 | 9→9 / 9→9 · +1.6s · +1 |

**Fairness.** Zero keepsakes cleared 22/27 full sequences. On Hard Twinmere, the new profile cleared one of three seeds with zero keepsakes and all three with both available. Zero-keepsake failures were in 01, 03 and 04. Require a zero-keepsake Hard clear before enabling rewards.

**Hashes.** Expected pins are unchanged. Lab first-attempt terminal hashes moved in 16/27 pairs for `c1-02` (armour changes combat) and all pairs for `c1-03` through `c1-08` (HP, combat and, in 08, fog). Initial hashes moved in 03–08. Normal 08 average seed 1 ended `fa88b9c7ae474bf1` → `864dfec30e92a8cd`. All pairs are in `.tmp-ai-573/paired.csv`.

**Unity pending.** In 6000.6.5f1 and portrait WebGL, show the four awards on the hero and victory card, persistence through reload and buy-back, base reveal through scouting, the zero-keepsake Hard clears, and existing skirmish and online pins.

**Exact next action.** Decide AI-539 on the four listed values with the zero-keepsake Hard gate.

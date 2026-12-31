# AI-573 | Keepsakes proposal

**In progress.** Owner Codex. AI-539 decision pending. Design reference [AI-520a](ai-520a-human-campaign.md). Measurement uses [AI-552's scripted player profiles](ai-552-campaign-curve.md) on `codex/gathered` at `d72af91c`, which already includes `int/batch7`.

The four optional finds have immediate rewards. AI-520a sketched a lasting reward for each, without measuring its effect on later chapters. This proposal keeps the original mission rewards and adds one permanent campaign-wide keepsake per find. A won mission records the completed goal once. Later chapters use the recorded keepsakes on the active player hero, including Nera in Mission 06 and a bought-back hero. Each keepsake applies only in chapters after its source, including on replay. The proposal uses the existing completed-goal record so prior wins with the relevant goal qualify. Skirmish and online matches use zero keepsakes.

| Find | Keepsake | Player text | Effect on the active hero |
|---|---|---|---|
| 01 · Save the reeve's chest | Reeve's Buckler | “A dented shield from the reeve's chest.” | +1 armour against ordinary attacks |
| 02 · Climb to the watch stone | Marsh Cloak | “A thick cloak for the wet road.” | +30 maximum and starting HP |
| 04 · Bring in the stranded wagon | Fenwick's Whetstone | “Oda's stone puts an edge back on a worn blade.” | +3 ordinary attack damage, including Nera's arrows |
| 07 · Light the old beacon | Beacon Lamp | “A lamp kept burning at the crossing.” | +2 cells of fog reveal radius around the on-map hero |

**Measurement in progress.** A disposable copy of MissionLab compiled on Windows with .NET SDK 5.0.401 Release, zero warnings and errors. The experiment feeds each pair the same baseline campaign record and player seed, retaining the existing optional-find rewards. It compares none against every keepsake available by that chapter. Normal Mission 08 also runs each piece separately. All nine zero-keepsake Normal sequences cleared within three tries. On Hard Twinmere, the first three new-profile seeds went from one clear with zero keepsakes to three with the two available. Keep a zero-keepsake clear as an acceptance gate.

**Unity pending.** If approved, Unity 6000.6.5f1 must show the earn state and exact bonuses on the hero and victory card in portrait, preserve them through save and reload and hero replacement, and confirm a zero-keepsake campaign clear and unchanged skirmish and online pins.

**Exact next action.** Summarize the paired results in `.tmp-ai-573/paired.csv` after the campaign lab exits.

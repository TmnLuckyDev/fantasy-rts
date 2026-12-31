# AI-552 Campaign difficulty curve

**In progress.** Owner Codex. Baseline is the eight-chapter `codex/gathered` at `e645c386`. Candidate mission data ends at `2750ef8a`. MissionLab completed the opening, Twinmere, mine and Narrows fixtures on Windows with .NET SDK 5.0.401. Project editor is Unity 6000.6.5f1. Editor, mobile target and device checks are pending the coordinator.

MissionLab runs eight chapters per seed using the production campaign record and default kits. It retains XP and learned skills for both heroes from the latest win. Each player profile gets up to three attempts per chapter. Chapters after an exhausted retry are marked diagnostic, so they contribute to individual difficulty estimates but do not count as campaign clears.

The branch adjusts guard counts and placement in 01–03, the final Hard reserve in 04, the Hard inner tower in 05, the Hard mine pursuit in 06 and tower placement in 07. Focused Hard tests found mine gaolers reaching villagers left behind in the rescue room. Delaying the Hard chase and sending it toward the drain raised isolated first wins from 11 to 28 of 30 for the new player and from 17 to 21 for the good player. These probes are separate from the live carryover sweep.

**Evidence in progress.** Baseline CSVs start with `sweep-before-` and `before-hard-` under `.tmp-ai-552`. Candidate CSVs are `sweep-after-easy.csv`, `final-after-normal.csv`, `release-normal-good.csv` and `tower-hard-{new,average,good}-{1,11,21}.csv`. The Easy spot-check matched all 24 rows on the build with the mine and Narrows changes. The final Millbrook, Twinmere and Empty Camp adjustments only affect Hard. `node .tmp-ai-552/sweep-summary.mjs` prints paired counts, the table and telemetry.

**Exact next action.** Check that each phase contains 30 complete seed sequences for each difficulty and profile, then regenerate the paired table from `sweep-summary.mjs`.

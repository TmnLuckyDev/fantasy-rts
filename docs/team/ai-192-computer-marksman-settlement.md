# AI-192: the skirmish computer trains the Marksman and builds a Settlement

## Checkpoint 2026-12-14 (Game Coder)

- Status: Done in the worktree `.tmp/computer-unity-20261213` (base 02cc258). Committed there; not pushed.
- Phaser sources (read-only): `src/server/computer.ts:30-34` (Range recruits ranged, ranged, marksman), `:206` (marksman counts as ranged), `:209` (the 1-in-3 ranged ratio), `:237-266` (build order: no Settlement anywhere).
- Completed in `Simulation/FirstMatchComputer.cs`:
  - On Normal and Hard the Range mix is ranged, ranged, marksman (Crossbowman or Axe Thrower), and the Marksman counts toward the 1-in-3 ranged ratio (1 in 4 on Hard while it sees an enemy heavy). An unaffordable Marksman falls back to the first slot, as in Phaser. Easy keeps three ranged (D-192-01).
  - On Normal and Hard the computer places one Settlement after the Range. This happens when a gathering worker's deposit (the one an empty-handed worker would walk to) is more than 12 cells from its nearest drop-off. The site is 2 to 4 cells from that deposit, nearest first, and must be free and reachable. Easy never builds one. Phaser has no such rule (D-192-02). With unlimited stock the home deposits are 4 to 7 cells away on every land map, so the rule only fires under finite stock.
- Keys (`VerifyAi192ComputerMarksmanSettlement`): `computer_trains_marksman` (Easy queues an Archer; Normal and Hard queue the Marksman), `computer_builds_settlement` (finite gold on Classic: Normal places one at 62,32 by the deposit at 62,34 on tick 101; Easy places none). Evidence line `AI192_SETTLEMENT`.
- Pin changes against `.tmp/pins-current.txt`. None of these lines is asserted, so the first run passed. The Normal skirmish now trains a Marksman in the third Range slot; the end bank shows 45 less wood:
  - `AI143_SKIRMISH_RUN`: tick 2743 -> 2740, units 27 -> 26, computer wood 65 -> 20.
  - `AI135_SKIRMISH_PASSIVE` normal orc and normal human: third wave 2621 -> 2661, army 19 -> 18, end tick 2743 -> 2742 or 2740, wood 65 -> 20.
  - `AI187_COMPUTER_PASSIVE` normal: first heavy 2520 -> 2460, end tick 2743 -> 2742.
  - New line `AI192_SETTLEMENT`. Easy and Hard lines, first-land, progression and map lines are unchanged.
- Validation: one `RunOpeningEconomy` run, exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED ... computer_trains_marksman=1 computer_builds_settlement=1`.
- Open: the Architect should confirm D-192-01 (Easy skips the Marksman) and D-192-02 (the Settlement trigger and its 12-cell threshold). The marksman part of D-133-06a is now closed.
- Next action: the coordinator merges this commit and re-pins `.tmp/pins-current.txt` from `ai192-run1.log`.

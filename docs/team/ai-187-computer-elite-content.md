# AI-187: the skirmish computer uses the Elite content

## Checkpoint 2026-12-14 (Game Coder, Opus)

- Status: Done on branch `computer-20261213` (worktree `.tmp/computer-unity-20261213`, base cc55ed6). Not merged or pushed.
- Phaser sources (read-only): `src/server/computer.ts` (build order :247-258, elite at 90 s :257; hero :187-189; trainArmy :203-235; maneuver towers and siege :345-350), `src/server/match.ts:1533-1563` (advancing siege acquisition, 241 px against structures), `src/shared/economy.ts:182-186` (tiers).
- Completed in `FirstMatchComputer.cs`:
  - The Elite building (Stables or Ogre Den) ends both build orders, at offset (3, -2), from tick 1800 and only at hall tier 3.
  - The Elite trains. Priority: a Siege Engine when 2 or more completed enemy towers are seen and fewer than 2 engines exist, then the Range rule, then a Knight or Ogre while the army has 8 or more units and no heavy, then the Barracks. Only Ranged counts as ranged (hook: add Marksman when it lands). Hard also counters a seen enemy heavy (ranged ratio 1 in 4, Polearm at the Barracks).
  - Hero: a Vanguard at the Hall once the army has 8 units, there are 4 workers, the Hall is idle and no hero is alive. The rules still enforce one hero. Hook: hero abilities and Pathfinder (counter strategy) are not ported.
  - Waves: 2 or more seen towers within 12 cells of the enemy start hold a wave until an engine is ready or the reserve covers guard + wave + 2 per tower. Engines then lead, and the wave grows by one per tower.
  - Bombard: a raiding engine attacks the nearest seen enemy tower or wall within 241 px. It rejoins the raid when that target falls.
- Keys (verifier `VerifyAi187ComputerContent`): `computer_elite_tier3`, `computer_trains_heavy_siege`, `computer_siege_targets_tower`, `computer_one_hero`. Evidence line `AI187_COMPUTER_PASSIVE`.
- Pins re-pinned: `AI143_SKIRMISH_RUN`, `AI135_SKIRMISH_PASSIVE` (both races). Unchanged: `AI117B_RAID`, `AI027`, `AI083_PASSIVE`, `AI093`, `AI094`, `AI130_PROGRESSION_BASELINE`, `AI162_MAP`.
- Validation: two full `RunOpeningEconomy` runs, both with `AI004_OPENING_FIXTURES_SUCCEEDED`. The pins are identical across the two runs, apart from the timing line `AI137_NAV_BUDGET`.
- Next action: the coordinator merges `computer-20261213` onto the current branch and re-checks the two re-pinned lines after Marksman and Settlement land.

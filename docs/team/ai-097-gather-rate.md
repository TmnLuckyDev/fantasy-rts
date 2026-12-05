# AI-097 Gather rate check

## Checkpoint 1 (2026-12-05)

Finding: group Gather (`IssueGroup`, AI-077) is NOT faster than single Gather. Probe, 3 Peasants from the opening state, 1200 ticks (60 s), bank gain:

| Resource | single Issue | group IssueGroup | first delivery |
|---|---|---|---|
| gold | 1650 | 1560 | 54 |
| wood | 1960 | 1855 | 54 |
| stone | 1100 | 1100 | 70 |

Group is 0 to 5 percent slower (longer path to the standing cell). No double delivery, no cooldown reset, no HUD error: totals are whole multiples of the load. The AI-075 totals (1035 wood by tick 1341) match the simulation; the rate is simply high because the Unity deposits sit 3 to 4 cells from the Town Hall (about 64 ticks per wood trip, 18 trips per worker per minute, about 650 wood per worker per minute).

Phaser reference (`src/shared/economy.ts:9-13` GATHERING: gold 30/28 ticks, wood 35/24, stone 25/32; `src/server/match.ts:1395-1431` harvest: workTicks reach the table value, load carried; `match.ts:1337-1365` deposit within radius+26 px credits the load once and clears cargo; gold and stone capped at 5 workers per deposit, wood uncapped; AI-009 table row Gather). A Node probe on the Phaser Match (3 workers, 1200 ticks) gave gold 1080, wood 2625, stone 1500, so Phaser's own per-worker rates are of the same order and depend on map geometry. Zero-walk bound: 1200 / ticks x load per worker.

Real deviation found: Unity used 30 work ticks for every resource (`GatherTick`), against Phaser and AI-009 28 / 24 / 32. Fixed for single and group alike with `GatherWorkTicks = {28,24,32}` and `GatherAmount = {30,35,25}` in `FirstMatchSimulation.cs`.

Milestone change (Orc scripted AI uses single orders, but shares GatherTick): first_gold 54 to 52, first_wood 54 to 48, first_stone 70 to 72. Other milestones (barracks_paid 81, war_barracks_ready 260, reinforcements_done 450, first_raid 1601, hq_attacked 1954) were printed identical after the change. The two AI-076 stat pins changed because gathered totals change: opening `360,560,300,480,560,250` to `390,630,300,480,630,250`, raid `1440,1680` to `1500,1855`. Not verified here: the five-worker cap on gold and stone is not implemented in Unity (three workers per side, so it never binds).

Fixtures (`// AI-097` block): `group_gather_rate_equals_single`, `gather_rate_matches_phaser` (reads `src/shared/economy.ts` at test time), `group_gather_rate_save_restore`. Marker has 203 keys equal to 1 after rebase onto 39dd3de (AI-090 landed), all previous keys green.

Validation: Unity 6000.6.5f1 batch `FirstMatchFixtureVerifier.RunOpeningEconomy`, exit 0, log `.tmp/ai097-unity-20261205/Logs/fix3.log`. No Web build.

## Checkpoint 2

Rebased and cherry-picked onto 39dd3de as a1c55e4 (one conflict with AI-090 in the verifier, resolved by keeping both blocks and one marker line). Re-run in the worktree at a1c55e4: exit 0, 203 keys, same milestones. Next action: game-playtester may confirm gather feel in the browser on the next Web build; coordinator to decide whether the faster Orc economy (first_wood 54 to 48) needs a balance pass.

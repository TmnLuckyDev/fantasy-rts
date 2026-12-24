# AI-425 Neither seat strikes first

Owner: Codex. Branch: `codex/ai-425-seat-order`. Round one: `11b26655`. Round two implementation: `8504adbe`. AI-408 is in the starting branch. The coordinator's Unity gate depends on AI-270.

## What held the fights open

The trace used round one's rules and recorded live positions, HP, orders, work and fight targets, destination and stride each tick. It also logged every denied shared-cell claim. All three reported regressions had zero shared-cell denials across the entire run.

| Run | Last damage and survivors | Through tick 2,400 |
|---|---|---|
| Ironbreak melee | Tick 818. Seat 0 Blade #13 at (71,36) and seat 1 Blade #18 at (72,35), 36 HP each. Their Advance destinations were (137,67) and (6,4). Each kept acquiring the other. | At tick 827 they moved to (71,35) and (72,36), then to (72,35) and (71,36) at 836. Each stride preserved diagonal separation just outside Blade reach. At the cap they were at (71,35) and (72,36) with the same orders, targets and HP. |
| Twinmere melee | Tick 1,892. Seat 0 Blades #6, #13 and #14 were at (155,84), (156,83) and (155,83) with 90, 82 and 96 HP. Seat 1 Blades #16, #18 and #19 were at (4,3), (3,4) and (4,4) with 90, 82 and 96 HP. | The armies had separated and marched to opposite bases. Near the bases, Idle acquisition and Defend targeted workers. Seat 1's last defenders were responding to worker #4 at (3,3). After that worker died, both sides were Idle with no live target from tick 1,893 onward, in the same positions and outside reach of the Halls. |
| Twinmere mixed | Tick 945. Seat 0 Blade #14 at (79,45) and seat 1 Blade #19 at (80,42), 76 HP each. Both had Advance, with no active fight target. | Their squared separation of 10 put them outside the three-cell acquisition radius. On tick 957 they took paths away from each other, to (80,46) and (79,41), then reached their slots at (151,79) and (8,8) on tick 1,828. Both stayed Idle there at 76 HP. The living enemy Halls at (153,81) and (6,6) were visible and outside Blade reach. |

The suspected deadlock did occur in Ashford Expanded melee. At tick 2,400, opposing Blades still claimed (90,33) from (90,32)/(90,34) and (85,46) from (85,45)/(85,47), with their strides ready and neither side moving.

## Rule

Both simulations keep the committed melee strike batch, including hits by strikers killed in that batch. The step first ranks claims by origin row, column and then ID for a stack. Odd ticks choose the lowest origin and even ticks choose the highest. The leading claimant's side may enter the cell under the existing friendly stacking rules, and the other side keeps its stride ready. This comparison uses no seat priority and resolves every shared-cell contest before either side's positions change.

A diagonal adjacent pursuer uses the same map-coordinate ordering as its opponent when approach distances tie. The Ironbreak Blades now choose the same corner, and one enters reach through the shared-cell rule. Other approach ties keep their existing seat-relative ordering.

Advance still prioritizes nearby enemy combat units. Within four cells of its assigned destination, a land unit may also pursue a visible enemy Hall within three cells of that destination. This lets formations close the gap from their slots and finish an Advance at the Hall. Both implementations use integer comparisons and existing tick, order, fog and position data. No save or Quantum frame fields were added.

## The 6,000-tick oracle run

Two Human seats started with six soldiers and the usual workers and Hall per side on each file map. Both armies received a group Advance to the opposing Hall. The harness stopped on army elimination, an HQ outcome or at tick 6,000. Survivor/HP columns count soldiers only. The pre-card run used `9faa1c7f`. The round two run used `8504adbe`.

| Map | Army | Before result | Before seat 0 | Before seat 1 | Round two result | Round two seat 0 | Round two seat 1 |
|---|---|---|---:|---:|---|---:|---:|
| Ashford Classic | Melee | Open @ 6000 | 4/284 | 4/284 | HQ draw @ 1195 | 4/300 | 4/300 |
| Ashford Classic | Archers | HQ draw @ 1566 | 4/196 | 4/192 | HQ draw @ 1505 | 4/204 | 4/204 |
| Ashford Classic | Mixed | Seat 1 HQ win @ 1629 | 4/242 | 4/236 | HQ draw @ 1304 | 4/256 | 4/256 |
| Ashford Expanded | Melee | Seat 0 HQ win @ 3595 | 4/288 | 4/250 | Seat 0 HQ win @ 2155 | 4/300 | 4/300 |
| Ashford Expanded | Archers | HQ draw @ 2530 | 4/196 | 4/192 | HQ draw @ 2469 | 4/204 | 4/204 |
| Ashford Expanded | Mixed | Seat 1 HQ win @ 2609 | 4/228 | 4/236 | HQ draw @ 2277 | 4/240 | 4/240 |
| Pinewatch | Melee | Seat 0 HQ win @ 2846 | 6/562 | 6/560 | HQ draw @ 1343 | 6/576 | 6/576 |
| Pinewatch | Archers | Seat 0 HQ win @ 1591 | 6/264 | 6/264 | HQ draw @ 1547 | 6/264 | 6/264 |
| Pinewatch | Mixed | Seat 1 HQ win @ 1745 | 6/422 | 6/426 | HQ draw @ 1415 | 6/428 | 6/428 |
| Ironbreak | Melee | Seat 1 army win @ 789 | 0/0 | 3/216 | Seat 0 army win @ 785 | 3/216 | 0/0 |
| Ironbreak | Archers | Seat 1 army win @ 805 | 0/0 | 2/84 | Army draw @ 877 | 0/0 | 0/0 |
| Ironbreak | Mixed | Seat 1 army win @ 809 | 0/0 | 3/80 | Army draw @ 901 | 0/0 | 0/0 |
| Twinmere | Melee | Seat 0 army win @ 1070 | 1/24 | 0/0 | HQ draw @ 2377 | 3/288 | 3/288 |
| Twinmere | Archers | Seat 1 army win @ 979 | 0/0 | 2/108 | Army draw @ 1050 | 0/0 | 0/0 |
| Twinmere | Mixed | Seat 0 army win @ 1018 | 1/66 | 0/0 | HQ draw @ 3621 | 1/76 | 1/76 |

All 15 fights ended before the cap. The default and reversed traversal outputs were byte-identical across the 15 result rows. Reversal ran seat 1 first while preserving order within each seat. No open run needed the never-met exception. Pre-card Ashford Classic melee had combat contact and remained open at 6,000.

## Focused cases

The .NET harness ran both traversal orders for each case. Health totals below are seat 0 / seat 1.

| Case | Setup | First strike | End |
|---|---|---:|---|
| Orthogonal gap | Blades at (16,12) and (18,12), both ready to step on tick 1 | 2 | Draw at 86 |
| Orthogonal gap, even tick | Same setup, with the first step on tick 2 | 3 | Draw at 87, with the opposite claimant entering first |
| Diagonal gap | Blades at (16,12) and (18,14) | 3 | Draw at 87 |
| Diagonal contact | Blades at (16,12) and (17,13) | 2 | Draw at 86 |
| Two versus one | Blades at (16,12) and (16,13) against (18,12) | 2 | Seat 0 at 38, 48+96 / 0 HP |
| One-cell passage | Ironbreak test map narrowed to row 35 at columns 70?73, with Blades entering from (69,35) and (74,35) | 11 | Draw at 95 |
| Retreating Archer | Blade at (10,12) targets Archer at (12,12) moving to (16,12) | 1 | Blade win at 86, 46 / 0 HP |

The SeatStrikes fixture now includes the orthogonal and diagonal gap duels. The new orthogonal assertion failed under `11b26655` at the first contested step. The patched fixture passed and printed `seat_strikes=1`. The harness and logs are under `.tmp/ai425-harness` in this worktree. The passage uses a harness-only map source.

## Pins and coordinator gate

- OracleRunner and the fixture harness built on Windows with .NET SDK 5.0.401, with zero warnings and errors. The JSON save round-trip at Ironbreak tick 650 matched the uninterrupted state hashes through 900. Hygiene and replay-kind checks passed (`HYGIENE_OK files=2663`, `REPLAY_KINDS_OK checked=69`). The branch diff passed `git diff --check`.
- Four of the 11 checked-in summaries differ with the documented computer setting. Refresh `p1-combat-{ashford,first-land,pinewatch}.expected.jsonl` and `p1-movement-first-land.expected.jsonl`. Round two changes the three combat summaries relative to round one. The two outcome scripts still report Victory at tick 242 and Draw at tick 195.
- `MapRaidPin` first Hall hit ticks on Ashford Classic (Easy/Normal/Hard) are now 4799/2389/2212 for Human and 4816/2321/2066 for Orc. Raid ticks remain 2121/1501/1161 and the Barracks site remains (75,26).
- Fixture refresh candidates from round one remain `AI127A_HARD_ORC_WORKER`, `AI135_SKIRMISH_PASSIVE`, `AI187_COMPUTER_PASSIVE`, `AI161F_MATRIX`, `AI353F_CURVE`, `AI390_EASY_NEW`, `AI390_EASY_AVERAGE`, `AI404_EASY_ARMY`, `AI029_GROUP_PASSAGE`, `AI029_GROUP_HEAD_ON` and `AI029_SINGLE_QUEUE`. Verify `seat_strikes=1` in the full fixture output. Compare replay and state-hash pins for combat and movement.
- Expect changes to the three `skirmish-combat-*.golden` files and potentially `skirmish-movement-first-land.golden`. Check all six Skirmish goldens, plus fight, ability, hero, tower, wall and outcome scripts in the full parity sweep.

First Land roster options from round one remain one Blade per seat by removing seat 0's second Blade at (8,14), two per seat by adding the mirror at (27,14), or omitting First Land from PvP. Either roster change needs matching population and ID bookkeeping.

## Checkpoint

Status: implementation and no-Unity evidence complete. The project specifies Unity 6000.6.5f1. Editor fixture, Quantum compilation, runtime parity and Skirmish goldens are pending. No Unity target was built in this worktree.

Next action: after AI-270 merges, the coordinator runs the Unity AI-425 gate covering the full opening fixture, World parity and the six Skirmish goldens.

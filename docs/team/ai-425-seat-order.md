# AI-425 Neither seat strikes first

Owner: Codex. Branch: `codex/ai-425-seat-order`. Rules and fixture: `acf06978`. AI-408 is in the starting branch. The coordinator's integration gate depends on AI-270.

## Rule

Both simulations commit melee targets and integer damage during actor actions. They apply the committed hits after every actor has acted, then handle retaliation and defender orders. A melee striker killed by another committed hit still lands its own hit. Hits on an already defeated target give no additional kill credit or population release. Existing projectile impacts still land before actor actions. HQ outcomes are evaluated after combat and cleanup, so two headquarters falling on the same tick produce a Draw.

Approach-cell ties use `SeatOrder` in the attacker's frame. With melee batching and mirrored approach alone, reversing traversal still flipped Ironbreak and Twinmere. Combat walks now plan before any of those steps update occupancy. A cell claimed by both seats goes to neither, and both keep their stride ready. A Pinewatch mixed trace showed that a worker pursuing its retaliation target could still step before a Blade picked a target, so the movement batch also includes fight-overlay walks. This removes traversal priority without alternating who acts first. The batches clear before the tick boundary and add no save fields, replay commands or Quantum frame fields. Damage, speed, range, cost and armour values are unchanged.

## Oracle measurements

The small .NET harness links the simulation sources directly. It ran the file-map starts with two Human seats, six soldiers each and the three usual workers and Hall per seat. It assigned the same roles to corresponding soldiers (six Blades, six Archers or three of each) and issued each army a group Advance to the opposite Hall. It stopped on the first eliminated army, an HQ result or tick 2,400. HP excludes workers and structures. Each result shows winner and stop tick, followed by survivors/HP for seat 0 and seat 1. “Open” means the run reached the cap with both armies alive.

| Map | Army | Before result | Before seat 0 | Before seat 1 | After result | After seat 0 | After seat 1 |
|---|---|---|---:|---:|---|---:|---:|
| Ashford Classic | Melee | Open @ 2400 | 4/284 | 4/284 | Open @ 2400 | 4/284 | 4/284 |
| Ashford Classic | Archers | HQ Draw @ 1566 | 4/196 | 4/192 | HQ Draw @ 1569 | 4/192 | 4/192 |
| Ashford Classic | Mixed | Seat 1 HQ win @ 1629 | 4/242 | 4/236 | Seat 1 HQ win @ 1638 | 4/238 | 4/242 |
| Ashford Expanded | Melee | Open @ 2400 | 4/288 | 4/250 | Open @ 2400 | 4/384 | 4/384 |
| Ashford Expanded | Archers | Open @ 2400 | 4/196 | 4/192 | Open @ 2400 | 4/192 | 4/192 |
| Ashford Expanded | Mixed | Open @ 2400 | 4/228 | 4/236 | Open @ 2400 | 4/222 | 4/220 |
| Pinewatch | Melee | Open @ 2400 | 6/562 | 6/560 | Seat 1 HQ win @ 1995 | 6/560 | 6/560 |
| Pinewatch | Archers | Seat 0 HQ win @ 1591 | 6/264 | 6/264 | Seat 0 HQ win @ 1591 | 6/264 | 6/264 |
| Pinewatch | Mixed | Seat 1 HQ win @ 1745 | 6/422 | 6/426 | Seat 0 HQ win @ 1745 | 6/420 | 6/422 |
| Ironbreak | Melee | Seat 1 army win @ 789 | 0/0 | 3/216 | Open @ 2400 | 1/36 | 1/36 |
| Ironbreak | Archers | Seat 1 army win @ 805 | 0/0 | 2/84 | Army draw @ 877 | 0/0 | 0/0 |
| Ironbreak | Mixed | Seat 1 army win @ 809 | 0/0 | 3/80 | Army draw @ 901 | 0/0 | 0/0 |
| Twinmere | Melee | Seat 0 army win @ 1070 | 1/24 | 0/0 | Open @ 2400 | 3/268 | 3/268 |
| Twinmere | Archers | Seat 1 army win @ 979 | 0/0 | 2/108 | Army draw @ 1050 | 0/0 | 0/0 |
| Twinmere | Mixed | Seat 0 army win @ 1018 | 1/66 | 0/0 | Open @ 2400 | 1/76 | 1/76 |

The control changes only actor traversal to seat 1 first, preserving order within each seat. Before the fix, all six Ironbreak and Twinmere winners flipped, as did Pinewatch mixed. After the fix, all 15 result rows, ticks, survivor counts and HP totals were identical between traversal orders. Ashford and Pinewatch still have unequal HQ or HP results in some mirrored scenarios. The measurement isolates traversal priority. It leaves the path and idle-acquisition asymmetries previously identified in AI-408 untested as explanations for the residual outcomes.

## First Land options

For a PvP-specific start, give both seats one Blade by dropping seat 0's second Blade at (8,14), or give both seats two by adding its mirror at (27,14) for seat 1. Either option requires corresponding starting population and deterministic ID bookkeeping. A separate PvP map profile could carry either roster while keeping the legacy tutorial start. Keeping First Land off the PvP map list avoids offering the uneven roster while that decision is pending. This card makes no start-unit changes.

## Checks and coordinator refresh

- Clean `OracleRunner` build with .NET SDK 5.0.401 on Windows passed with zero warnings and zero errors. The worktree-local harness at `.tmp/ai425-harness` compiled and ran the new fixture with minimal editor helper shims. It emitted `seat_strikes=1` for dual lethal hits, population release, contested movement and a dual-HQ draw in both traversal orders.
- The oracle matched a JSON field round-trip resumed at Ironbreak tick 650 against straight play on every checked tick through 900. Two Pinewatch combat replay runs produced byte-identical JSONL.
- `check-hygiene.mjs` passed (`HYGIENE_OK files=2661`). `check-replay-kinds.mjs` passed with the committed rules export and all P1 scripts (`REPLAY_KINDS_OK checked=69`). `git diff --check` passed.
- The oracle reproduced the `MapRaidPin` measurement on Ashford Classic. First Hall hit ticks (Easy/Normal/Hard) moved from 4846/2305/1965 to 4856/2383/2211 for Human, and from 4848/2302/1962 to 4853/2326/2089 for Orc. Raid ticks and the Barracks site all match the old pin.
- Other pins to review against AI-408's baseline include `AI127A_HARD_ORC_WORKER`, `AI135_SKIRMISH_PASSIVE`, `AI187_COMPUTER_PASSIVE`, `AI161F_MATRIX`, `AI353F_CURVE`, `AI390_EASY_NEW`, `AI390_EASY_AVERAGE` and `AI404_EASY_ARMY` for combat timing, and `AI029_GROUP_PASSAGE`, `AI029_GROUP_HEAD_ON` and `AI029_SINGLE_QUEUE` for First Land movement. These are refresh candidates, alongside the `seat_strikes=1` marker. Compare replay and state-hash pins wherever their scripts involve changed combat or movement.
- Of the 11 committed `*.expected.jsonl` summaries, the clean oracle run changed `p1-combat-{ashford,first-land,pinewatch}` and `p1-movement-first-land`. It matched the other seven. The dedicated outcome scripts still report Victory at tick 242 and Draw at tick 195. Include fight, ability, hero, tower, wall and outcome scripts in the full parity sweep because they exercise shared hit and response rules.
- Expect changes to the three `skirmish-combat-*.golden` files and potentially `skirmish-movement-first-land.golden`. Regenerate and verify all six in the coordinator's Skirmish gate because the Quantum nav ruleset determines the checksums.

## Checkpoint

Status: implementation and no-Unity evidence complete. The project records Unity 6000.6.5f1. No Unity target was built in this worktree. The strict editor fixture, Quantum compilation, parity and Skirmish goldens await the coordinator. **Parity between the oracle and WorldSim is not proven until the post-AI-270 Unity gate passes.**

Next action: after AI-270 merges, run the combined Unity fixture, World parity and Skirmish golden refresh for AI-425.

## Round two checkpoint

Status: the oracle passed SeatStrikes and all 15 scenarios ended by tick 3,621, with identical outcomes, ticks, survivor counts and HP under reversed seat traversal. Tracing found shared-cell denial in Ashford Expanded, diagonal corner swapping in Ironbreak, and completed Advance slots outside melee reach of a Hall in Twinmere. The correction is mirrored in WorldSim. The no-Unity awkward-case run and pin comparison are pending.

Next action: run the two-versus-one, narrowed Ironbreak passage and retreating-archer cases under both traversal orders in the local .NET harness.

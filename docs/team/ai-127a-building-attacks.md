# AI-127a: reach floor (D-094-01) and attacks on enemy buildings

Owner: Game Coder (Opus, medium). Simulation chain. Staging worktree `.tmp/ai127a-unity-20261206`, rebased onto `b16c695`.

## Commit 1: D-094-01 one-cell melee reach floor

**Rule.** `FirstMatchCombat.InReach`: for an attacker with range > 0, reach = `Math.Max(range + Radius(target), UnitsPerCell)`. Orthogonal neighbours (32) are always in reach. Diagonals (45.25) and range-0 kinds are unchanged. `CanEverStrike` stays as a general guard; only its comment changed.

**What the player sees.** Before: a Grunt next to a Peasant, Peon or Scout never strikes (31 < 32). A Scout parked at (30,8) ties up Orc home defense for good (F-094-01: 0 strikes in 600 ticks). After: the Grunt strikes on its first ready tick for 15, and it kills the parked Scout. Home defense then answers the next intruder.

**Fixtures (new keys).**
- `reach_floor_grunt_hits_peasant`: a Grunt on each of the 4 orthogonal neighbours strikes on tick 1 for 15. Covers a Peasant (default setup), a Peon (Orc-player mirror setup) and a Scout.
- `reach_floor_diagonal_unchanged`: a diagonal Grunt makes 0 strikes in 40 ticks. `InReach` is false on a diagonal for the melee kinds (Footman, Grunt, Pikeman, Cleaver) against 9 unit kinds.
- `reach_floor_no_change_at_32`: the parent `InReach` table (17×17 kinds) was generated on `5e2021d` with a temporary generator and pasted in. Every cell in the −6..6 window is checked. Only `Grunt>Peasant, Grunt>Scout, Grunt>Peon` change, and only at the orthogonal neighbours. Range-0 kinds never reach.
- `difficulty_hard_orc_targets_peasant`: in a Hard Orc-computer passive run, a raider strikes a Peasant at tick 1490, before the HQ is first hit at 1661. Three raiders are adjacent. Log line: `AI127A_HARD_ORC_WORKER worker_hit=1490 hq_hit=1661 raiders_adjacent=3`.
- `reach_floor_parked_scout_home_defense` (F-094-01): default Normal match, Scout on Stop at (30,8), and only `HomeDefense` thinks. Grunt #11 takes Attack on the Scout, strikes it and kills it. Home defense then answers a Footman at (32,15).
- The AI-094 Grunt-against-Peasant reject is flipped. A Hard Grunt now takes the visible Peasant as its raid target and strikes it.

**Parent and mutation runs** (each of the 5 reach fixtures run on its own through a temporary reflection runner, not committed):

| Variant | Adjacent | Diagonal | Table | Hard Orc | Parked Scout |
|---|---|---|---|---|---|
| parent (no floor) | FAIL | pass | FAIL | FAIL (worker never hit, HQ at 1513) | FAIL (0 strikes) |
| floor applied to range 0 | pass | pass | **FAIL** (Peasant>Peasant at (0,−1)) | pass | pass |
| floor 45 | pass | pass | pass | pass | pass |
| floor 46 | pass | **FAIL** (4 diagonal strikes) | FAIL | pass | pass |

**A floor of 45 is an equivalent mutant on the cell grid, and no fixture can catch it.** The diagonal neighbour is 32√2 = 45.25 units away, and 45² = 2025 < 2048 = the diagonal's squared distance. So every floor from 32 to 45 gives the same `InReach` on integer cells. The ruling expected `reach_floor_diagonal_unchanged` to catch "floor 45". It actually catches the smallest floor that lets diagonals in, which is 46. That run is in the table above.

**Pinned lines.** Only `AI094_HARD` changed.
- Old: `AI094_HARD barracks_ready=260 first_raid=1241 raiders=3 peak_blades=4 hq_attacked=1513 end_tick=2401 outcome=Defeat`
- New: `AI094_HARD barracks_ready=260 first_raid=1241 raiders=3 peak_blades=4 hq_attacked=1661 end_tick=2258 outcome=Defeat`

Why it changed: Hard raiders now strike Peasants first (from tick 1490), so the HQ is hit later. The new line equals `AI094_HARD_HUMAN_COMPUTER`, as expected now that Grunt and Footman reach workers alike.

Every other line is byte-identical to the parent run. That covers `AI027_ORC_MILESTONES` 260/1601/1954, `AI083_PASSIVE` 3742, both `AI080_STATS`, `AI093_STATE_MOVE` (sha 7a5a44cb…, 5441 bytes), `AI093_ORC_PLAYER_PASSIVE`, `AI093_HUMAN_COMPUTER`, `AI094_EASY`, `AI094_EASY_HUMAN_COMPUTER` and `AI094_HARD_HUMAN_COMPUTER`.

## Commit 2: attacks on enemy buildings

**Phaser rules (read-only `src/server/match.ts`).**
- `:484-487`: `attack` accepts any entity of the other faction that `canSee` shows (visibility 2). Foundations are entities, so they count.
- `hit` (`:1948`) uses the normal damage − armor formula. The only structure-specific bonus is for siege, which Unity does not have.
- At 0 HP, `destroy` (`:2013`) counts `buildingsRazed` and `buildingsLost` and deletes the entity. Its queue goes with it: no refund.

**Unity changes (`FirstMatchSimulation.cs`).**
- `Issue("Attack")` looks the target up in units, then in buildings. Any enemy structure is accepted, a foundation included.
  - Own structures, the own Hall and missing ids → "That target cannot be attacked."
  - A fogged structure → "Target is hidden by fog. Scout it again."
  - A worker → "Only Footmen and Grunts can attack."
- The new public `AttackTarget(s, id)` returns the unit or building with that id. `AttackTick`, `VisibleAttackTarget` and the `WillWalk` Attack branch use it. Pursuit, the approach cell, last-seen and own-kill-Idle all work as they do for units.
- `BuildTick` ignores a site that is already at 0 HP. Before this, a builder acting after the killing strike in the same step reset the site's HP, and the razed foundation came back. The `foundation` fixture caught this, and the `no_buildtick_guard` mutation proves it.
- These rules already existed and were reused:
  - a razed producer releases its reserved population (`Step`, R17 `building_loss_release`), and its queue is dropped with no refund;
  - the Farm cap is computed live;
  - `FirstMatchStats.Destroyed` counts razed and lost buildings;
  - `CallDefenders` uses the structure radius of 9 (F-076-04).
- Computer raider targeting (`RaidTarget`) is unchanged.

**Fixtures (new keys).**
- `building_attack_every_kind`: both computer races, every role (Barracks/War Barracks, Range/Hunting Grounds, Farm/Boar Farm), completed and foundation, plus the Hall.
  - Both Blades take Attack and raze the site. Razed and lost each count 1, and it is not counted as a kill.
  - A completed Farm lowers the computer cap by 10. A foundation Farm does not.
  - The attackers leave Attack. Razing the Hall gives Victory.
  - A builder goes Idle when its foundation is razed, with no refund.
- `building_attack_own_rejected`:
  - own Barracks, own foundation and own Hall are rejected;
  - a Peasant is rejected;
  - a fogged Boar Farm is rejected without a leak;
  - the state JSON is unchanged;
  - a visible War Barracks is accepted.
- `building_destroyed_queue_dropped`: a War Barracks with 2 queued (paid) and 2 reserved is razed. Reserved goes to 0, used and the bank are unchanged (no refund), and nothing spawns in 200 ticks.
- `building_attack_raids_ignore_buildings`: a Normal raider next to a player Farm does not take it as a target and does not strike it in 40 ticks.
- `building_attack_save_restore`: a save at ticks 1, 37 and 120 during an attack on a Hunting Grounds, restored, gives the same JSON at tick 400 as the straight run.

**Mutations (each fixture run on its own).**
- With building targets removed from `Issue`, four fixtures fail: every_kind, own_rejected (hidden text), queue and save_restore. raids_ignore still passes, as it should.
- Without the `BuildTick` guard, every_kind fails ("foundation: razed by one strike").

**Pinned lines:** byte-identical to commit 1.

## Validation

- Unity 6000.6.5f1 batch `FirstMatchFixtureVerifier.RunOpeningEconomy`. Windows 10.0.19045. Library copied from `.tmp/ai094-unity-20261206`. No Web build, as the brief says.
- New parent `b16c695` (after AI-110 and AI-129b): exit 0, 317 keys.
- Rebased staging commits (commit 1 `f0b0549` + commit 2 `252d8d5`): exit 0, **327 keys, all `=1`**. That is all 317 parent keys plus 10 new ones. The marker lines diff against the parent shows only `AI094_HARD`.
- One rebased run failed on an `IOException` sharing violation on `%TEMP%\Ash and Iron\Ash & Iron\ai138-bad.json` (the AI-138 balance-guard temp file; another agent's Unity run was probably using it at the same moment). The immediate rerun passed. This flake is not caused by AI-127a.
- The first rebase (onto `8c28b34`) conflicted only in the `RunOpeningEconomy` call list and the marker, against AI-110. Resolved by keeping every AI-110 call and key and appending the AI-127a ones.
- Not done: F-094-02 (`difficulty_no_bank_bonus` on the Human-computer setups). It is optional, and this card did not touch the computer script.

## Open items for later cards (Presentation, not in this scope)

- Runtime and Presentation may look up an Attack target only among units, for example the target ring, the selection or the attack-cursor highlight, and `CombatFx` swing facing. A Runtime-lock card should check that a right click on a War Barracks shows the target and the swings. Simulation strikes are reported through the existing `strike` callback.
- A destroyed-building visual (rubble or collapse) and a building-loss notice ("War Barracks destroyed") do not exist yet. AI-129 already shows building HP bars and fire below 50%.
- Phaser also lets units attack enemy **workers** by order (`match.ts:484-487` accepts any entity). Unity still rejects an ordered Attack on a Peasant or Peon, though auto-strikes hit them. This is a small parity gap for a later Simulation card; it was not in this brief.
- AI-138a (Scout radius 7) relies on the floor: Footman against Scout becomes 31 → 32 and keeps striking.

## Checkpoint 2026-12-07

### AI-127a / Game Coder
- Status: Done (cherry-picked to `ai-004-first-unity-match`, not pushed).
- Completed: melee units always reach an orthogonal neighbour (D-094-01), so Grunts kill Peasants, Peons and Scouts, and a parked Scout no longer stalls Orc home defense (F-094-01). The player can attack and raze any visible enemy structure, foundations included, with Phaser destroy semantics.
- Files changed: `unity/Assets/AshAndIron/Simulation/FirstMatchCombat.cs`, `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, this report.
- Validation and results: `RunOpeningEconomy` exit 0, 327 keys. Only `AI094_HARD` was re-pinned (1513/2401 → 1661/2258). All other pinned lines are byte-identical.
- Remaining work or blockers: Presentation follow-ups above; worker-attack parity gap; F-094-02 optional.
- Exact next action: the Playtester runs AI-132 S4 on a fresh build from HEAD: select both Footmen and right-click the War Barracks. Expected: Attack is accepted, the building's HP falls, it is razed, and no replacement Grunts come from it.

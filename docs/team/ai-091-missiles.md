# AI-091: arrow flight, versioned `missiles` list (Simulation)

Owner: Game Coder (Opus). Simulation chain. Staging worktree `.tmp/ai091-unity-20261207`, built on `47737fd`, rebased onto `2f0766c`. No file under `unity/Assets` changed between those commits.

Spec: the AI-091 card in [AI-086 decisions](ai-086-ranged-and-orc-defense-decisions.md), D-133-05 in [AI-133 decisions](ai-132-next-wave-proposal.md). Step 0 was already done (AI-093 s0).

## Status: Landed as the AI-091 + AI-091p batch on `287327f` (see the checkpoints at the end)

The first section below records the original block. AI-091r resolved it, and the AI-091 + AI-091p batch is strict-green at 348 keys in staging. It waits for AI-129c to land.

### Original block (before AI-091r)

Rules, save block and the 7 new keys are done. All pinned lines are byte-identical. It is **not** cherry-picked onto `ai-004-first-unity-match`, for two reasons:

1. **Presentation regression (needs a Runtime change).** D-133-05 assumed "no Runtime change is required". That is wrong. `Runtime/FirstMatchCombatFx.cs` `Scan`/`Resolve` (lines 240-304) finds the victim of a strike from an HP drop **on the same tick**. With missiles, the launch tick has no HP drop, so no arrow is drawn, there is no hit flash, and there is no Archer recoil. When the arrow lands, the HP drops with no striker, so the hit gets no feedback. Fixture key `attack_anim_timed_to_strike` (AI-089) fails on this: "one arrow in flight; expected=1; actual=0". Presentation files are locked (AI-129c), so this card cannot fix it.
2. **Expected values outside the one approved change.** D-133-05 requires a one-line Architect approval for each one (see below).

## What changed

- **New `Simulation/FirstMatchMissiles.cs`** (`AshAndIron.Game.Rules`):
  - `MatchMissile {attacker, team, target, arrives, kind}` and `MatchMissiles {version, list}`, with the card's exact shape.
  - `Ensure`, `Launch` and `Land`.
  - `Version = 1` and `MaxFlightTicks = 7`.
- **`MatchState.missiles`** comes after `settings`. It is optional and versioned. `revision` stays 1, and `MatchSaveStore` is unchanged.
- **`FirstMatchCombat.FlightTicks(d2)`** is public: the smallest n >= 2 with 9n² >= 16·d2. It equals the Phaser `max(2, ceil(dist/24))` for d2 0..25 (oracle fixture). The same formula as the presentation `ArrowTicks`.
- **`FirstMatchSimulation`**:
  - `NewMatch` and the top of `Step` call `FirstMatchMissiles.Ensure`.
  - Right after `s.tick++`, `FirstMatchMissiles.Land(s, Hit)` runs, in the Phaser order (match.ts:1467-1472).
  - `Strike` sets the cooldown. A ranged kind (`FirstMatchTroops.IsRanged`: Archer, Orc Spearman) then launches and returns: no damage and no defenders at launch. Melee is unchanged.
  - The old damage block became `Damage(s, team, kind, b)`, shared by melee and landing.
  - `Hit(s, m, b)` applies `Damage` with the launch team and kind. It calls defenders only if the shooter is still alive (Phaser `units.has(attacker)`).

### Rules as implemented (Phaser match.ts:1911-1914 `fight`, 1935+ `hit`, 1637 `callDefenders`)

- **Launch.** `arrives = tick + FlightTicks(d2)`, where d2 is the shooter-target cell distance at launch. The fog gate and reach on launch are unchanged.
- **Landing.**
  - Entries due (`arrives <= tick`) are removed in insertion order, then land in that order.
  - A target that is missing from units and buildings, or has `hp <= 0`, wastes the arrow: no damage, no stat, no population change.
  - Landing homes: no reach or fog check.
  - A kill credits `Destroyed` to the launch team.
- **Outcome.** `Step` returns early after an outcome, so arrows still in flight stay in the save and do nothing.
- **Ensure.**
  - A missing block (or version 0) becomes version 1 with an empty list.
  - A null list becomes empty.
  - These entries are dropped in list order, and the others keep their order:
    - null entries;
    - entries with an unknown or non-ranged `kind`;
    - entries with a `team` other than 0 or 1;
    - entries with `arrives <= 0` or `arrives > tick + 7`;
    - a second arrow from the same shooter (cooldown 17 > flight 7).
  - Ensure never throws.

## Fixtures (verifier `// AI-091` block): 340 → 347 keys

`missile_flight_table`, `missile_lands_after_flight`, `missile_overkill_wasted`, `missile_homes`, `missile_lands_after_archer_dies`, `missiles_old_save_loads`, `missiles_save_restore`.

- **Flight table.** Oracle for d2 0..25. Cooldown > flight for Archer and Spearman.
- **Hit on arrival.** Launch on tick 1, HP unchanged on ticks 1-6, and -10 on tick 7. The duel kill is on **160** = 154 + `FlightTicks(16)`. Melee leaves nothing in flight.
- **Overkill.**
  - 2 Archers and a Footman on a 5-HP Grunt: both arrows are wasted, cooldowns stay 17, exactly one `Destroyed`, and Orc `used` drops by 1.
  - Plus 2 arrows landing on the same tick: the first kills and the second is wasted. This case catches mutation (b).
- **Homes.** The target is moved out of reach and sight after launch, and the arrow still lands.
- **Archer dies mid-flight.** The kill is still credited to Human, and no defenders are called. Control case: with the Archer alive, the defenders are called on landing and not at launch.
- **Old save.**
  - Duel and `NewMatch` saves with the key stripped load as version 1, empty. Continuing them equals the straight run byte for byte.
  - A damaged block keeps `40@103,54@107` out of 10 entries, deterministically in 2 passes. The save stays `IsValid`.
- **Save/restore.** Save at ticks 1, 2, 6 and 7 (launch, launch + 1, landing - 1, landing), then at 18, 19 and 24. Each restore equals the straight run, and a replay gives identical JSON.

The strip helper `StripMissiles` is added to the AI-093/AI-105 byte-identity checks: `AI093_STATE_MOVE`, `Ai093Identity`, `setup_default_equals_legacy` and `settings_default_state_identical`. Those identities still compare the pre-move bytes. `settings_default_state_identical` now pins the member order stats, seats, settings, missiles, and the default block `,"missiles":{"version":1,"list":[]}`.

### Mutations (both caught)

- **(a) Damage at launch:** `archer_strikes_at_range` fails ("Archer strike ticks ... actual=1,18,35,52,69").
- **(b) No waste check (`hp <= 0`):** `missile_overkill_wasted` fails ("Orc used drops by exactly 1; expected=3; actual=2").

## Pinned-line comparison (parent `47737fd` vs this candidate, full milestone-line diff)

Byte-identical, every line:

- `AI027_ORC_MILESTONES` 260/1601/1954;
- `AI036_ORC_MILESTONES`;
- `AI083_PASSIVE` 3742;
- both `AI080_STATS` lines;
- `AI093_STATE_MOVE sha=7a5a44cb…` (missiles stripped);
- `AI093_ORC_PLAYER_PASSIVE`, `AI093_HUMAN_COMPUTER`;
- `AI094_EASY`, `AI094_HARD` (hq 1661, end 2258), `AI094_EASY_HUMAN_COMPUTER`, `AI094_HARD_HUMAN_COMPUTER`;
- `AI097_RATES`, the `AI029_*` and `AI087_*` lines, and the others.

The only differing line is `AI137_NAV_BUDGET` p95/max milliseconds. That is wall-clock timing and also differs between two parent runs.

## Expected-value changes that need an Architect line (D-133-05)

| Key | Before | After | Cause |
| --- | --- | --- | --- |
| `archer_strikes_at_range` | kill tick 154 | **160** | **Approved** (D-133-05). The ridge and War Barracks sub-cases now step through the flight: HP is unchanged on the launch tick, and the same 84 / 540 lands on tick 7. |
| `archer_blocked_by_hidden_target` | 84 HP after the first seen step | 94 on that (launch) step, 84 six steps later | Arrow flight |
| `orc_defenders_archer_harass` | War Barracks 540 and both Grunts `Defend` (#40, anchor 602) after step 1 | 550 and `Idle` after step 1; 540 and `Defend` (#40, anchor 602) on tick 7. The 530 HP, 5 shots and Idle-after-kill values are unchanged | Defenders are called on landing (Phaser `hit` → `callDefenders`) |
| `melee_swing_timing` (Archer sub-case) | asserts "Archer damage is applied on the strike tick (D-086-01)" | asserts no damage at launch and 1 missile in the state | That assertion encodes D-086-01, which this card closes |
| `races_default_identity` (`troops` line) | `troops=4500:none:f268f28632ed7be8` | `troops=4500:none:135292aa83d66873` (**golden left unchanged; red**) | The only `Ai093Identity` script with Archers in combat. The `passive`, `opening` and `hall` hashes are unchanged |
| `attack_anim_timed_to_strike` (AI-089, Archer sub-case) | arrow in flight, flash on arrival, recoil | no arrow, no flash, no recoil (**left unchanged; red**) | Presentation infers the victim from an HP drop on the strike tick (blocker 1) |

## Validation

- **Run.** `Start-Process -Wait` on `FirstMatchFixtureVerifier.RunOpeningEconomy`, script `.tmp/ai091-run.ps1`.
- **Parent `47737fd`:** exit 0, 340 keys = 1.
- **Candidate, strict run (`strict1.log`):** exit 1 at `attack_anim_timed_to_strike` (the presentation regression).
- **Candidate, soft-fail diagnostic (`soft3.log`):** a temporary local edit logged failures instead of throwing. It was reverted, not committed. Results:
  - every assertion passed except the 4 presentation assertions and the `troops` hash;
  - the marker printed all **347** keys;
  - the pinned lines are as above.
- **Mutants:**
  - `.tmp/ai091-parent-20261207` held mutant (a) (`muta.log`);
  - `.tmp/ai091-mutb-20261207` held mutant (b) (`mutb-soft.log`).

## Presentation follow-up (proposed card, Runtime/presentation lock)

**AI-091p (proposed ID; the coordinator assigns it): `FirstMatchCombatFx` reads `s.missiles`.**

- In `Observe`:
  - a new entry (by attacker + arrives) spawns the arrow from the attacker to the target track, for `arrives - tick` ticks;
  - an entry removed while its target's HP dropped plays the flash, spark and push on that target at once.
- Melee keeps the HP-drop inference.
- Restore the `attack_anim_timed_to_strike` Archer assertions as written: arrow in flight, flash on arrival, recoil at launch.
- The death FX of an arrow kill then has a striker.
- Optionally use `FirstMatchCombat.FlightTicks` instead of the duplicate `ArrowTicks`.

## Checkpoint 2026-12-07

- **Status:** Blocked: an Architect ruling is needed on the value table above, and the AI-091p presentation follow-up must land first or together with this card.
- **Commits:** a staging-only candidate on branch `ai091-staging`. Nothing is cherry-picked onto `ai-004-first-unity-match`.
- **Exact next action:** the Architect rules on the four non-approved values (`archer_blocked_by_hidden_target`, `orc_defenders_archer_harass`, `melee_swing_timing`, `races_default_identity` troops golden `135292aa83d66873`) and on the AI-091p sequencing. Then the Coder updates the `troops` golden, and AI-091p lands. The Coder reruns strict (expecting 347 keys) and cherry-picks.

## Checkpoint 2026-12-07 (AI-091r rulings applied, AI-091p drafted)

Rulings: commit `5fc598b`, section "AI-091r rulings" in [AI-086 decisions](ai-086-ranged-and-orc-defense-decisions.md).

### Approved values applied (`7eae9de`)

- **`archer_blocked_by_hidden_target`.**
  - 94 HP on the launch step.
  - `land = launch + FlightTicks(d2)`, asserted equal to launch + 6.
  - 94 on every step before `land`.
  - 84 on exactly `land`, with `s.tick == land` asserted.
- **`orc_defenders_archer_harass`.**
  - 550 and Idle after step 1.
  - 540 and Defend (#40, anchor 602) on tick 7.
  - 530 HP, 5 shots and Idle-after-kill are unchanged.
- **`melee_swing_timing`, Archer sub-case (tightened).**
  - No HP change at launch.
  - Exactly one missile, with each field asserted exactly: `attacker` 40, `target` 41, `team` 0, `kind` Archer, `arrives == tick + FlightTicks(16)` (= 7).
- **`races_default_identity`, `troops` golden: `f268f28632ed7be8` → `135292aa83d66873`.**
  - The condition was a one-run diagnostic in `.tmp/ai091-parent-20261207`, soft mode, `Logs/muta-soft.log`.
  - Mutant (a) for that run: the arrow is still launched into `s.missiles`, but damage and defenders apply at launch as before AI-091, and landing applies nothing.
  - Its `troops` hash is **`f268f28632ed7be8`**: the golden check passed in that verifier, so no soft-fail line was logged for it.
  - Its `passive`, `opening` and `hall` hashes are also unchanged.
  - So arrow flight alone explains the change. The other 22 soft-fail lines in that log are the expected missile-timing assertions.

### AI-091p drafted (`d7fd58c`, `Runtime/FirstMatchCombatFx.cs`)

- **`Resolve`.** A ranged striker no longer looks for an HP-drop victim. `Launch` takes the shooter's `s.missiles` entry: one per shooter, `arrives > tick`.
  - The arrow flies `(arrives - tick) * TickSeconds`.
  - The target's `hitAt` is set to the predicted arrival, so the `Pose` flash and push land on arrival.
  - The Archer recoils at launch.
- **`Observe`** keeps a reusable `flights` snapshot of `s.missiles` (target, arrives) and runs `Land(now)` before `Resolve`.
  - A flight due this tick whose target lost HP or died spawns the flash and spark now.
  - An arrow kill claims the death and spawns its ghost now.
  - Two arrows landing on one target in the same tick flash once: the second one is wasted in the simulation.
  - A wasted arrow on a target that is already gone shows nothing.
- **`FxTick` (AI-129b held capture).**
  - The first generation's hit is spawned at launch, as before.
  - `Land` is skipped while the capture is held.
- **Unchanged and other details.**
  - Melee keeps the HP-drop inference.
  - `ArrowTicks` now returns `FirstMatchCombat.FlightTicks`.
  - No per-frame allocation: `combat_fx_pool_no_alloc` is green.
- **Fixtures.**
  - The `attack_anim_timed_to_strike` Archer assertions are unchanged from HEAD and green.
  - New key `missile_fx_hit_on_landing`:
    - no flash at launch or in flight, one flash on tick 7, and the arrow gone just after;
    - an arrow kill leaves one ghost on landing;
    - two arrows on a 5-HP Grunt give exactly one flash.

### Validation (staging tip `d7fd58c`)

- **Strict run (`Start-Process -Wait`, `Logs/strict5.log`):** exit 0, **348 keys = 1** (340 + 7 AI-091 + 1 AI-091p), no "Fixture failed".
- **Pinned lines against parent `47737fd`:** byte-identical. Only the `AI137_NAV_BUDGET` wall-clock ms differ.
- **`strict2`** was killed externally (exit 0xC000013A, a 156-byte log). It was rerun as `strict3`, and the final run is `strict5`.
- **Not yet run:** no Web build or browser visual check of AI-091p. Recommended for the playtester after landing: watch an Archer duel at 1x and with `?fxhold=1`.

### Rebased onto `955cdff` (AI-093 step 4 landed)

- **Conflicts.** The verifier conflicted in the call list, the marker and the end of the file. Resolution kept both sides: the AI-093 s4 keys come first, then the AI-091 keys.
- **Parent `955cdff` (`parent2.log`):** exit 0, 347 keys.
- **Staging tip (`strict6.log`):** exit 0, **355 keys = 1**: 347 + 7 AI-091 + 1 AI-091p.
- **Pinned lines against `parent2`:** byte-identical. Only the `AI137_NAV_BUDGET` wall-clock ms differ.

### Landing plan

- Rebase onto the branch after AI-129c lands, which also holds `FirstMatchCombatFx.cs`. Resolve any AI-129c overlap in `Observe` and `Resolve` by keeping both.
- Rerun strict, expecting 355 keys (plus any keys AI-129c adds).
- Cherry-pick as one batch, in this order:
  1. `bb8bce1`
  2. `7eae9de`
  3. `d7fd58c`
  4. the docs commit, which also closes D-086-01 and records that the D-093-02 trigger has fired
- The intermediate state after step 2 fails `attack_anim_timed_to_strike`, so the batch must be picked without a push or a hand-off in between. Squashing steps 1 and 2 is acceptable.

- **Status:** Ready, waiting on AI-129c.
- **Exact next action:** when the coordinator reports AI-129c landed, rebase `ai091-staging` onto the new HEAD, rerun strict, and cherry-pick the batch.

## Checkpoint 2026-12-10 (batch landed)

- **Rebase.** Rebased onto `287327f`, after AI-129c landed (`d30ba50`, `40f85c2`). In `FirstMatchCombatFx.cs`, only the `Track` reset line conflicted. It keeps both AI-129c `bigAt` and AI-091p `landTick`.
  - The AI-129c contact flash (white core), the lead spark and the boot-dash cue are untouched.
  - `Land` and `Launch` spawn hits through the same `SpawnHit`, so arrow landings get the AI-129c flash and lead spark.
- **Parent `287327f` (`parent3.log`):** exit 0, 347 keys.
- **Batch tip (`strict7.log`, `Start-Process -Wait`):** exit 0, **355 keys = 1**, no "Fixture failed".
- **Pinned lines against `parent3`:** byte-identical. Only the `AI137_NAV_BUDGET` wall-clock ms differ.
- **Landing.** The batch went onto `ai-004-first-unity-match` with a single fast-forward to the green tip, with the same commits as `ai091-staging`. The branch never pointed at an intermediate commit. Not pushed.
- **Status:** Done.
- **Exact next action:** Game Reviewer review of the batch, then a playtester pass on an Archer duel (1x and `?fxhold=1`) once a Web build includes it.

# AI-154 · Battalion rules for large battles

**Owner** RTS Gameplay Expert · **Date** 2026-12-07 · **Branch** `ai-004-first-unity-match` at `8040ecc` · **Status** Done (decision record, docs only)
**Inputs read** [ai-150](ai-150-scale-architecture.md) (2.8, 2.13, 2.16), [unity-parity-prompt](unity-parity-prompt.md) sections 3, 4 and 9, and the Phaser code `src/shared/army-templates.ts`, `src/server/formations.ts`, `src/server/match.ts` (order handling around lines 486-540, unit loop 1517-1600, defense 1630-1655, template orders 890-1000), `src/client/troop-bar.ts`, `src/client/battle.ts` (`retreat`, `halt`, `selectTemplate`), `tests/army-groups.test.ts`, `tests/formations.test.ts`. The live game was not played; this is a code read. Nothing here was measured or built. Every number is a rule to implement or a test threshold, not an observation.

**Reading key.** *Parity* = Phaser behaviour carried over. *Adaptation* = new for large battles and listed as a deviation (section 9). All tick counts are at 20 Hz. Phaser `TILE` is 32 px, so one "cell" below is 32 Phaser pixels.

## 1. Battalion definition

A battalion is an **Army Group (`ArmyTemplate`) with large-battle behaviour added**. It is not a second data model. The Phaser group fields carry over as they are; the additions are listed separately.

| Property | Rule | Mapping |
|---|---|---|
| Stable ID | One monotonically increasing integer per match, never reused, saved and restored with the match. Selection, chips, orders and saves refer to the ID, never to a list position or a unit set | Parity (`template.id`, persisted in `checkpoint`, restored in `army-groups.test.ts` test 1) |
| Membership | **Exclusive.** A unit is in at most one battalion. Assigning a unit to a battalion removes it from its old one. A full battalion rejects extra members **atomically** (nobody moves, the old group keeps them) | Parity (tests 2 and 5) |
| Who may be a member | Standard soldiers (melee and ranged line troops). Workers and temporary summons are not members (Phaser also drops summons). Buildings never. Special units (scout, siege, ships) are **not** auto-bundled; they may be assigned manually, as in Phaser, but they never fill the auto Reserve (section 1.3) | Parity for manual assign; auto-bundle is an adaptation |
| Heroes | A hero is **attached** to a battalion if the player assigns it (Phaser allows hero kinds in a template). The hero follows the battalion anchor and stands in the rear rank (`formations.test.ts`: heroes behind melee). It is **never selected, ordered or counted in `actual/desired` through the battalion**. It keeps its own chip and its own selection (section 2) | Parity for membership; selection split is an adaptation |
| Desired strength | `desired = sum of targets[].count` (`targetTotal`). Set from the first selection, editable (`template-save`, `template-assign` with `expand`) | Parity |
| Actual strength | `actual = living members`. A battalion with `actual < desired` is *under strength*; it is not deleted, it keeps its slot in the priority list. A battalion with `actual = 0` stays (Phaser keeps empty groups, test 3) and shows `0/desired` | Parity |
| Priority | The order of the battalion list. `template-priority` moves a battalion up or down one step. It decides who is refilled first (`replenishPlan` computes `higherPriority` from the groups above) | Parity |
| Replenish | An explicit player action with a preview (price, population room, queue) and a confirm, then recruits fill vacancies by priority. A stale preview (the `expected` list differs) is rejected and recomputed. Replenish is **not** automatic on death | Parity (`replenishPlan`, test 3). Not in the AI-151 lab (ai-150 2.13); first in AI-159 |
| Size | Default start size **25**, cap **50** per battalion. Phaser's cap is 500 members per group (`validate.ts`), so the 50 cap is new | Adaptation (D-154-01) |
| Formation | One of Line, Compact, Spread per battalion, with Phaser slot geometry (gap 30/22/43 px, columns `ceil(sqrt(n) * width)` with width 1.5, 0.8, 1.5 for Line, Compact, Spread, melee rows in front, ranged behind) | Parity for slots; a per-battalion setting is an adaptation (D-154-03) |
| Anchor | Position and heading of the battalion: the mean position of living standard members, heading = movement direction (Phaser `formationSlots` forward vector). Derived, never an authority for damage | Adaptation (needed for shared routing) |
| State | Exactly one of **Idle, Moving, Engaged, Retreating, Regrouping**. Display priority when several apply: Retreating, Engaged, Regrouping, Moving, Idle. *Engaged* = at least 3 members, or 10 % of members (whichever is larger), struck or struck an enemy in the last 40 ticks, with 20 ticks of hysteresis before it flips back. *Regrouping* = waiting at the far side of a passage (section 4). Retreating stays until the anchor is within 2 cells of the rally point | Adaptation (D-154-02) |

### 1.1 Persistence

Battalions are part of the match checkpoint (ID counter, members, targets, priority, formation, rally, state). A save taken mid-fight and resumed must give the same battalion list and the same state hash as an uninterrupted run (parity with Phaser `checkpoint` and with the AI-159 save rule).

### 1.2 Rally and retreat point

Phaser `retreat()` moves the selected units to the group's `rally` point if the group has one, otherwise to the faction base (`map.bases[faction]`). Battalions keep this: `rally` is optional per battalion; fallback is the HQ.

### 1.3 Auto-bundling of unassigned soldiers (adaptation)

In large-battle mode every standard soldier must belong to a battalion, so selection by tap never meets a loose soldier. Rules:

1. A newly trained soldier joins, in this order: (a) the highest-priority battalion that has a replenish order covering this kind (Phaser behaviour: recruits fill vacancies by priority); (b) otherwise the open **Reserve** battalion.
2. The Reserve is an ordinary battalion named `Reserve N` with a fresh stable ID. It fills to the default size (25), then a new Reserve opens. The player can rename it, reprioritise it and move units in and out like any other battalion.
3. No automatic merging or splitting after creation. Merging is `template-assign` (parity). A **split** action is not in scope (future proposal P-154-A).
4. In first-land and in matches below the large-battle threshold (section 7) none of this runs.

## 2. Selection

Large-battle mode (section 7) changes what a tap on a standard soldier selects. Below the threshold, Phaser selection is unchanged.

| Input | Result | Mapping |
|---|---|---|
| Tap a friendly standard soldier | Selects that soldier's **battalion** (all living standard members). Hero attached to it is not selected | Adaptation (D-154-03). Phaser selects only the soldier |
| Tap a friendly soldier again within 300 ms | Selects **only that soldier** | Adaptation (ai-150 2.13) |
| Tap terrain **while no military unit is selected** and the tap falls inside a friendly battalion footprint (convex hull of its living members, grown by half a formation gap) | Selects that battalion. If footprints overlap, the nearest anchor wins | Adaptation |
| Tap terrain **while a military unit or battalion is selected** | It is an **order destination** (Move, or Attack-move if armed). It does **not** reselect. Only a direct hit on a friendly unit (touch target of at least 44 CSS px around the displayed position) selects | Parity (Phaser: a tap with a selection issues the order). Chosen to keep AI-024's "no unintended order" at 0 |
| Tap a troop-bar chip | Selects that battalion by ID. Tap the same chip again to centre the camera on it. Hold opens management (rename, priority, replenish, release) | Parity (`troop-bar.ts`: "Tap again to center. Hold or right-click to manage") |
| Box select | Selects **whole battalions**: a battalion is included when its anchor is inside the box **or** at least 40 % of its living members are. A box never selects a battalion through a single straggler | Adaptation (D-154-03). Phaser selects the units inside the rectangle |
| Box select with filter `workers` | Individual workers, as today | Parity |
| Box select with filter `military` or `all` | Battalions as above, plus every hero inside the box as a **separate** selected entry, plus (filter `all`) individual workers and special units inside the box | Adaptation for the battalion part |
| Tap a worker, building, resource or special unit | Single selection, unchanged | Parity |
| Tap a hero | Selects the hero alone. The battalion it follows is not selected | Adaptation. The hero chip in the bar is always visible and always selects the hero alone (Phaser already has the `heroes` shortcut) |
| Chip for a battalion while its members die and recruits arrive | Selection follows the **ID**: new members join the selection, dead members leave it. Phaser re-applies `selectTemplateMembers` on every snapshot | Parity |

**Troop-bar capacity.** At 20 battalions per side (L1000) the bar cannot show all chips at 412 px. Rule: the bar scrolls horizontally, chips are 48 px wide, the order is priority order, `All troops` and `Hero` stay pinned at the left, and the chip of the currently selected battalion scrolls into view. A chip shows: banner symbol, `actual/desired`, one status icon. A chip whose battalion is Engaged also pulses on a hit received so off-screen fights are noticed (proposed improvement, P-154-B, optional).

**Mixed selections.** A selection may hold battalions, heroes and workers together. An order is split by type: the battalions and heroes receive the military order, workers receive their own. The player sees **one** acknowledgement (section 3).

## 3. Orders

Every order below is **one command carrying battalion IDs** and produces **one visible acknowledgement**. No per-unit markers, no per-unit sounds. The acknowledgement is: one ground marker at the destination (as in Phaser's single `mark(to, 'move')`), one banner pulse per addressed battalion, and one order sound. Touch-to-acknowledgement target is the AI-150 value (p95 ≤ 100 ms).

| Order | Behaviour | Mapping |
|---|---|---|
| **Move** | Battalion state Moving. Units path through the shared route (section 4) and settle into formation slots. While moving, units may fire at an enemy in range **without pausing or pursuing**, and do not answer CallDefenders (`unit.order.kind === 'move'` is skipped in `callDefenders`) | Parity |
| **Attack-move** (`advance`) | Units move and **stop to fight** whatever they acquire (acquire radius is the larger of 180 px and the unit's reach plus 30 in Phaser), then resume. One armed-then-tap on touch, as in the parity prompt | Parity. Existing deviation F-076-03 (advance does not answer CallDefenders) stays as is |
| **Attack target** (tap an enemy while selected) | All members of the addressed battalions attack that enemy; formation arc for the flank is used as in Phaser (`flank`). A hidden target is rejected (no precision targeting without sight) | Parity |
| **Stop** (`halt`) | Clears the order and the path of every member. Units still defend themselves in range but do not move. Battalion state Idle | Parity |
| **Line / Compact / Spread** | Sets the battalion formation. If the battalion is Idle or Moving it **re-forms in place or around the destination** at once. If it is Engaged, the new formation is stored and used on the next Move or Advance. One banner pulse, no ground marker | Adaptation (D-154-03). Phaser only applies a formation together with a move order |
| **Retreat** | A Move to the battalion `rally`, or the HQ if none, with the battalion's formation. State Retreating. Members fire at enemies in range while moving (Phaser parity) but never turn to chase. Retreat ends at the rally point | Parity for the order (`retreat()` in `battle.ts`), state label is an adaptation |
| **Withdraw one battalion, the others continue** | The command addresses only the selected battalion IDs. Orders, paths and targets of every other battalion are untouched. This must hold for battalions of the same side that share a flow field | Parity in effect (Phaser orders only the selected units), explicitly required to hold on shared fields |
| **Multi-battalion move** | One command, several battalions. Each keeps its own formation. Anchors are placed side by side across the destination, ordered by current lateral position so battalions do not swap sides, with spacing of (radius A + radius B + 1 cell) | Adaptation (D-154-03). Phaser merges all selected units into **one** formation |
| **Replenish, priority, rename, release** | Group-management orders, unchanged, never combined with a move | Parity |

**Rejections** use the existing reason texts. A battalion order with no living member, or addressing a battalion of the other side, is rejected as a whole and shows the reason; nothing partially applies.

## 4. Choke behaviour: shared routing, then reform

Phaser has no explicit choke logic: each unit routes alone (up to 48 route computations per tick, `routesPerTick`), `fitFormationSlot` pulls an unreachable slot back, and `spaceMovingUnits` pushes units apart. Large battles need a rule, because a 25-unit Line is about 7 cells wide (8 columns at 30 px) against a 2-cell gap.

1. **One route per battalion** to the passage (and beyond), not 25 routes. Battalions with the same goal cell and movement class share a field (ai-150 2.7).
2. **Column through the gap.** While the anchor is within the passage zone (the cells whose open width is below the formation width), members follow the field in single or double file. Formation slots are **not** enforced there. Local separation (ai-150 2.7) handles spacing.
3. **Cohesion wait.** After the passage the anchor waits until **80 % of living members are within 1.5 x the formation radius** of the anchor, where the formation radius is the largest distance from the anchor to any slot of the current formation. Then the battalion re-forms (state Regrouping while waiting, then back to Moving or Idle). A member that is stuck for more than 40 ticks is released from the wait and keeps following the field (`BAT_STUCK` log line).
4. **Slot fitting.** Slots that fall on blocked cells are fitted to the nearest standable cell with the same logic as Phaser `fitFormationSlot`. If no slot can be reached the unit goes to the order point (the Phaser fallback at `match.ts` ~1780).
5. **Retreat through the choke while others fight.** The retreating battalion uses the same column rule. Its rear rank is the last to enter. Friendly battalions crossing in opposite directions must not deadlock: friendly units may swap or yield; the test below is the pass condition.
6. **Walled passage.** A change of terrain revision invalidates the field (ai-150 2.7); units keep following the stale field and never enter a blocked cell. The anchor logs `FF invalidate`.

## 5. Combat

### 5.1 Targeting (D-151-01)

- **Scan.** A unit scans for a new target when `(tick + stableId) % 4 == 0`. The phase uses the **stable ID**, not the dense array index as ai-150 2.8 wrote. Swap-remove changes indices during a fight, so an index phase would reshuffle scan timing every time someone dies. Stable-ID phase is deterministic across saves and replays.
- **Never staggered:** attack resolution. A unit with a valid target in range and a ready cooldown strikes on that tick. Only the acquisition of a *new* target is staggered.
- **Immediate rescan** (next tick, ignoring the phase) when: the unit's target dies, the unit receives a direct order, the unit is hit by an enemy it can see and has no target, a CallDefenders response arrives, or the unit spawns.
- **Heroes, towers and ships** scan every tick. They are few and the Phaser behaviour is kept for them.
- **Sticky target** until it dies, leaves range plus 2 cells, or a direct order arrives (ai-150 2.8, kept).
- **Candidate cap.** The spatial query visits at most 48 candidates for a scan. Buckets are visited nearest first. If more than 48 candidates exist, the nearest bucket must be fully visited before the cap applies, so an enemy in melee reach is never missed because of a crowd behind it.
- **Choice among candidates:** nearest by separation (centre distance minus target radius), ties by smaller stable ID, exactly the Phaser rule (`separation < nearest`, ties broken by order) with the stable ID as the deterministic tie-break. Only enemies the faction currently sees can be chosen.

### 5.2 Projectiles and hits, full effects (D-151-02)

Damage is authoritative and unaffected by effects. The cap limits only presentation.

| Tier | What | Rule |
|---|---|---|
| T0, never dropped | Hero ability cast and its telegraph; every death animation; hits on, and by, a hero; damage to an HQ or tower; the first hit of a battalion into a fresh engagement | Exempt from caps (ai-150 2.12) |
| T1, protected | Strikes made by, or aimed at, a **selected** battalion; projectiles aimed at a hero | Draw before T2 and are dropped last |
| T2, capped | All other flashes, sparks, swing arcs and arrows | Drop oldest first. Caps from ai-150 2.12: 48 flashes or sparks, 24 visible projectiles, 8 swing arcs per frame on screen |
| Fairness slice | Four flash slots are reserved per side so one crowded side cannot starve the other | Added by this ruling |

A dropped effect still shows the cheap truth: the HP bar changes and a death plays. An archer's arrow, when drawn, should **arrive on the strike tick** (damage already lands then, D-086-01); the sim exposes the strike tick ahead so the renderer launches the arrow early enough. It must not arrive after the target's HP has already dropped.

## 6. Size, 20 to 50, and how to judge portrait readability

**Starting size 25.** At 500 soldiers per side that is 20 battalions per side, which fits a scrolling troop bar and still lets the player pull a battalion out without losing a large fraction of the line. Fewer than 20 gives many chips and little weight per order. More than 50 makes one withdrawal move 10 % of an L1000 army and makes banners crowd a small screen.

AI-155 builds with a size parameter and the playtester judges **20, 25 and 50** on the AI-150 reference screen: **412 x 915 portrait, CAM-BATTLE, `scale-ford`, L1000 (L500 acceptable if L1000 does not hold)**. At that framing 30 cells span 412 px, about 13.7 px per cell. A Compact 25-unit battalion is roughly 4 columns wide at 22 px, about 2.8 cells or 38 px; a Line is about 8 columns at 30 px, about 7.5 cells or 103 px. Soldiers are mostly below the LOD1 height, so readability rests on the banner pip, the team tint and the formation shape, not on single portraits.

Each size passes only if **all** hold (screenshots at actual size, grayscale and colour, 5 frames from W3 CLASH, observer not told the count):

| Check | Pass | Method |
|---|---|---|
| Battalion count | Observer counts own battalions within 1 of the real number in at least 4 of 5 frames | Screenshot count vs `readWebMatch` |
| Owner | Own versus enemy identified in grayscale for at least 95 % of 20 randomly marked soldiers | Marked-up capture |
| Role | Melee (front) versus ranged (rear) distinguishable in at least 80 % of battalions in Line | Capture |
| Tap accuracy | 30 taps on soldiers at the moment of contact, two battalions adjacent: at least 28 select the intended battalion, 0 unintended orders | Emulated touch, logged IDs |
| Chip use | The player finds and selects the intended battalion from the bar in 3 s or less in 8 of 10 trials | Timed trial |
| Banner | Banner pip and `actual/desired` visible at CAM-BATTLE | Capture |

The smallest size that passes all checks and keeps L1000 within 20 battalions per side becomes the default. Ties go to 25. The sizes are re-tested if the soldier art (AI-152) changes. All of this is **unverified** until AI-155 and a phone-browser session exist.

## 7. Where battalion mode applies

- **Never** in first-land (the fixed first match, AI-009 fixtures) and **never** below the threshold. The old selection and orders run unchanged there.
- **Threshold (proposal):** the large-battle ruleset flag is on, or alive standard soldiers per side reach 100. The mode is a per-match setting recorded in the save, not a flip in mid-fight. The coder may propose a different threshold in AI-155 with a reason.
- A player can always reach single-soldier selection by the 300 ms second tap.

## 8. Rulings on D-151-01..03

All three are **modified**, none rejected. Each is registered when AI-159 applies it to the skirmish ruleset (ai-150 section 3), not before; the lab may use them now.

### D-151-01 Staggered target scan at 5 Hz: **Modify**

Accept the stagger only for standard soldiers in battalion mode, with the changes in 5.1: stable-ID phase, never staggering attack resolution, immediate rescan on kill, direct order, being hit, defender call and spawn, every-tick scans for heroes, towers and ships, and a nearest-bucket-complete candidate cap. The worst cost is a 3-tick (150 ms) delay in picking the first target, well inside Footman's 12-tick cooldown, so no balance claim shifts except 1-on-1 ties within 3 ticks.

Tests (lab keys `bat_scan_*`):

| ID | Scenario | Expected |
|---|---|---|
| S1 | Duel Footman against Grunt, adjacent, AI-009 values, scan interval **1** (reference mode) | Grunt dies at tick **85** (hits tick 1, then every 12). Reproduces the pinned fixture, so the lab core matches AI-009 |
| S2 | Same duel, scan interval **4**, for each of the four phases (stable ID mod 4 = 0..3) | Grunt dies at tick **85 + d** with d = max(0, first scan tick - 1) and **85 <= tick <= 88**. The Footman's own HP loss is the same as S1 within one hit |
| S3 | 25 Footmen against 25 Grunts in the open, scan interval 1 against 4, 20 seeds | Same winner in every seed; mean survivors differ by at most 5 % of 25 |
| S4 | A target dies, three other enemies stand within acquire radius | The attacker strikes the next target within 2 ticks of the kill (rescan is immediate) |
| S5 | Direct attack order given to a battalion at tick T | All ordered members have the new target on tick **T + 1** regardless of phase |
| S6 | 100 enemies packed in one bucket, one Footman with an enemy at melee reach in the nearest bucket | The scan selects the reachable enemy. `hash_capHits` counted, not silent |
| S7 | Two attackers kill one target in the same tick | Both attacks count, one death (matches ai-150 `scale_death_after_all_damage`) |
| S8 | Remove 10 units mid-fight (swap-remove), replay the same seed twice | Identical `hash@tick` sequence; phases follow stable IDs, so they do not shift |

### D-151-02 Visual projectile cap: **Modify**

Accept with tiers T0 to T2, the four-slot fairness reserve and the arrive-on-strike-tick rule in 5.2. The caps (48, 24, 8) stay as starting values for the Art Director to revise after AI-153 data.

Tests (`bat_fx_*`):

| ID | Scenario | Expected |
|---|---|---|
| F1 | L1000 W3 CLASH, count effects on screen every 20 ticks | Never above 48 flashes, 24 projectiles, 8 arcs; drop counter shown and exported |
| F2 | Hero casts in W4 while the caps are saturated | Cast and telegraph always drawn; zero drops of T0 |
| F3 | Same battle with caps on and off (headless, effects disabled) | Identical `hash@tick` sequence. Effects never change simulation |
| F4 | Selected battalion fights inside a saturated crowd | At least 80 % of its strikes show an effect (T1 protection); the rest still show HP bar change and death |
| F5 | One side has 90 % of the effect budget before the fairness slice | The other side still gets its reserved 4 slots every frame |
| F6 | Archer strike tick S, arrow visible | Arrow arrives at tick S; the target's HP bar never drops before the arrow lands (check on the displayed frame) |
| F7 | Every unit death in the clash | Death animation plays for 100 % of deaths on screen (none dropped) |

### D-151-03 Battalion orders as the default for line troops in large battles: **Modify**

Accept as the default, with these limits: applies only in battalion mode (section 7); soldiers are auto-bundled (1.3); a second tap reaches a single soldier; workers, buildings, specials and heroes keep single selection; tap on terrain with a selection is an order, not a reselect; multi-battalion moves keep per-battalion formations. Per-unit orders for soldiers remain reachable and are not removed.

Tests (`bat_sel_*`, `bat_ord_*`, `bat_*`):

| ID | Scenario | Expected |
|---|---|---|
| B1 | Create from selection with duplicate and dead IDs, a summon and a worker | Members are the unique living standard soldiers; targets derived by kind. Ports Phaser test 1 |
| B2 | Assign a member to a second battalion; assign with and without `expand`; rename; release; priority up; remove | Exclusive membership; expansion only with the flag; units survive the removal. Ports test 2 |
| B3 | Fill battalion to 50, assign one more | Rejected atomically; old battalion keeps the unit. Ports test 5 at the new cap |
| B4 | Lose a soldier, replenish with a preview, then a stale preview | Recruit refills by priority; stale preview is rejected and recomputed. Ports test 3 |
| B5 | Tap one soldier of battalion A | Battalion A selected, hero attached to it not selected. A second tap within 300 ms selects only that soldier; a tap at 400 ms does not |
| B6 | Battalion A selected, tap terrain inside battalion B's footprint | One Move order for A, nothing reselected. Unintended orders over a 30-tap gesture set: **0** |
| B7 | Nothing selected, tap terrain inside battalion B's footprint | B selected. Footprints of A and B overlap: the nearer anchor is chosen |
| B8 | Box over A completely, B 30 % inside with its anchor outside, C with one straggler inside | A selected. B not selected (below 40 %, anchor outside). C not selected. A hero inside the box is selected as its own entry. Raise B to 40 % or move its anchor inside: B is selected |
| B9 | Box with filter `workers` over a mixed area | Only workers, individually |
| B10 | Chip tap, chip tap again | Select, then centre the camera. Chip count `actual/desired` follows deaths and recruits within 1 tick |
| B11 | Move order to 3 selected battalions | One command, one ground marker, three banner pulses, no per-unit markers. Anchors keep lateral order and do not overlap |
| B12 | Move with Line, Compact, Spread | Slot spread in the order Compact < Line < Spread; melee rows in front; no two slots equal. Ports `formations.test.ts` |
| B13 | Press Compact on an Idle battalion in Line | Re-forms in place with one pulse. On an Engaged battalion: stored, used on the next move |
| B14 | Stop | Every member order and path cleared; state Idle; self-defence in range still works |
| B15 | Attack-move into three enemy groups | The battalion stops at each, fights, resumes; one ground marker for the whole order |
| B16 | Retreat of one battalion while two others keep fighting on the same field | Others' orders and targets unchanged (hash of their order columns identical before and after); retreating members fire in range but do not chase; state Retreating until 2 cells from the rally |
| B17 | Save and resume with battalions mid-fight | Same battalion list, IDs, states and `hash@tick` as the uninterrupted run |

**Choke tests (`bat_choke_*`)** on `scale-ford`, ridge gap x 23 to 24 (2 cells), battalion size 25:

| ID | Scenario | Expected |
|---|---|---|
| C1 | One battalion in Line crosses the gap | At least 90 % of members cross within T = 1.5 x L / v + (n / 2) x spacing / v ticks (L path length, v speed, n members), with no entry in `BAT_STUCK` for more than 10 % of members. The coder records T from an unobstructed single-unit run first |
| C2 | Same battalion after crossing | It waits until 80 % are within 1.5 x formation radius, then re-forms; Regrouping shown while waiting; re-formed slots are not on blocked cells |
| C3 | Two friendly battalions cross in opposite directions | All survivors cross within 2 x T; no deadlock longer than 40 ticks |
| C4 | One of two battalions retreats through the gap while the other holds | Retreat completes; the holding battalion keeps its position and fight; no teleport; no unit enters a blocked cell |
| C5 | The gap is walled during the crossing, then reopened | Field is marked stale, units hold or follow the stale field without entering a blocked cell, rebuild logged, crossing finishes after reopening |
| C6 | 12 battalions order Move to the same goal | One shared flow field; at most 2 builds per tick; no order waits more than 10 ticks (`FF_QUEUE_LONG` absent) |

## 9. Mapping and proposed deviation rows

**Parity with Phaser:** stable IDs, exclusive membership, desired versus actual, priority, replenish with preview and confirm, hold-to-manage chip and tap-again-to-centre, Move/Advance/Attack/Stop semantics, retreat as a move to rally or base, formation slot geometry and rank order, hero in the rear rank, atomic rejection of a full group, persistence in the checkpoint, no chase while on a move order.

**New for large battles:** battalion tap and box selection, 300 ms single-soldier tap, per-battalion anchors and states, one command for several battalions with per-battalion formations, formation change without a move, auto-bundling and Reserve, the 50 cap and default size 25, shared routing and cohesion wait at chokes, staggered scans, effect tiers, scrolling troop bar.

Proposed rows for [deviation-register.md](deviation-register.md). Do not apply before AI-159 (the lab may run them). Column order: ID, Deviation, Source, Accepted by, Reopen when.

| ID | Deviation | Source | Accepted by | Reopen when |
|---|---|---|---|---|
| D-151-01 | In battalion mode standard soldiers acquire new targets every 4 ticks by stable-ID phase, with immediate rescan on kill, direct order, being hit, defender call and spawn. Phaser scans every tick. Heroes, towers and ships keep per-tick scans. Attack resolution is not staggered | [ai-154](ai-154-battalion-rules.md#d-151-01-staggered-target-scan-at-5-hz-modify) | RTS expert, Architect pending | Duel S2 or S3 show a winner change, or AI-021 finds late first strikes |
| D-151-02 | Effects are tiered and capped (48 flashes, 24 projectiles, 8 arcs). Authority unchanged. Deaths, hero effects and the selected battalion's strikes are protected | [ai-154](ai-154-battalion-rules.md#d-151-02-visual-projectile-cap-modify) | RTS expert, Art Director pending | AI-153 data revises the caps, or a playtest cannot follow the fight |
| D-151-03 | In large-battle mode a tap on a soldier selects its battalion and orders address battalions. Phaser selects and orders individual units | [ai-154](ai-154-battalion-rules.md#d-151-03-battalion-orders-as-the-default-for-line-troops-in-large-battles-modify) | RTS expert, Architect pending | B5 to B11 fail on touch, or the user wants per-unit as the default |
| D-154-01 | Battalion size: default 25, cap 50. Phaser caps a group at 500 members | [ai-154](ai-154-battalion-rules.md#6-size-20-to-50-and-how-to-judge-portrait-readability) | RTS expert | The readability checks in section 6 choose another size |
| D-154-02 | Battalions carry a state (Idle, Moving, Engaged, Retreating, Regrouping) and an anchor. Phaser groups have neither | [ai-154](ai-154-battalion-rules.md#1-battalion-definition) | RTS expert | The status icon misleads in a playtest |
| D-154-03 | Formation applies without a move order; several battalions moving together keep separate formations instead of Phaser's one merged formation; box select takes whole battalions (anchor in the box or 40 % of members); tap on terrain with no selection picks the battalion | [ai-154](ai-154-battalion-rules.md#2-selection) | RTS expert | B6, B7 or B8 produce an unintended order or selection on touch |
| D-154-04 | Auto-bundling: new standard soldiers fill battalions by priority, else an auto-created `Reserve` battalion. Phaser leaves soldiers unassigned | [ai-154](ai-154-battalion-rules.md#13-auto-bundling-of-unassigned-soldiers-adaptation) | RTS expert | Players dislike auto-created battalions |
| D-154-05 | Choke: one route per battalion, column through gaps without enforced slots, cohesion wait (80 % within 1.5 x formation radius) before re-forming. Phaser routes each unit alone | [ai-154](ai-154-battalion-rules.md#4-choke-behaviour-shared-routing-then-reform) | RTS expert | C1 to C6 fail, or the wait makes battalions look frozen |

## 10. Open items and proposals

- **Unverified:** everything in this document. No build, no phone, no playtest. Touch rules B5 to B8 are the biggest risk and need an emulated-touch run on the lab and then a phone-browser session.
- **P-154-A (future):** a split action to cut a battalion in two on touch. Outside this slice.
- **P-154-B (optional):** chip pulse when an off-screen battalion is hit.
- **For the architect:** ai-150 2.8 says the scan phase uses the unit index; this document changes it to the stable ID (section 5.1). The architect should amend 2.8 or confirm.
- **For the playtester:** use the scenario tables in section 8 as the fixed list for the AI-155 build. Label results lab-only, `desktop-browser` or `phone-browser` per ai-150 2.15.
- **For the Art Director:** the readability checks in section 6 need a banner pip and a battalion strength bar visible at 13.7 px per cell. Soldiers will mostly be impostors at that zoom.

## Checkpoint

### AI-154 / RTS Gameplay Expert
- **Status:** Done (decision record, docs only; nothing built or measured).
- **Changed files:** `docs/team/ai-154-battalion-rules.md` (new).
- **Completed:** battalion definition, selection, orders, choke behaviour, combat, size and readability method, rulings D-151-01..03 (all modify), 38 test scenarios (S1-S8, F1-F7, B1-B17, C1-C6), parity and deviation mapping, proposed register rows D-151-01..03 and D-154-01..05.
- **Open issues:** ai-150 2.8 scan phase must change from index to stable ID. Touch tap and box rules are untested. Large-battle threshold (100 soldiers per side) is a proposal. Register not edited.
- **Exact next action:** the coordinator dispatches AI-155 (Game Coder, Opus) with this file and the scenario tables as the key list, and asks the Architect to confirm the stable-ID scan phase and the threshold.

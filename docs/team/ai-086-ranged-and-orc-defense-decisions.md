# AI-086 Architect decisions: arrow flight (F-081-03) and Orc-side CallDefenders (F-081-05)

Owner: Game Architect (Opus). Date 2026-12-05. Source: the [AI-081 review](ai-081-pikeman-archer.md#ai-081-review). Read-only assignment: no code, backlog or checkpoint edits, no commit, no Unity run.

## Recommendation

1. **F-081-03: option (a), accept as a recorded deviation (D-086-01) with fixed triggers.** Archer damage keeps landing on the strike tick. The versioned `missiles` list is written below as a ready card (proposed **AI-091**). It is not scheduled. It becomes mandatory when the first trigger fires (see [Decision 1](#decision-1-f-081-03-arrow-flight)). When it runs, step 0 moves `MatchState` and `MatchUnit` into `Simulation/` as a move-only change.
2. **F-081-05: Go. Make `CallDefenders` team-generic, so the Orcs answer hits as Phaser does.** This is a bounded Simulation card (proposed **AI-090**). It must not merge into any frozen candidate before AI-084 records its verdict on 4188. The first Runtime candidate that contains it re-runs the full AI-082 11-run plan. A responder cap for Line B is declared now, before any run, as the only allowed fallback.

The coordinator must confirm the IDs. AI-087, AI-088 and AI-089 were allocated while this assignment ran, and AI-088 may propose cards of its own. If AI-090 or AI-091 is taken, renumber them. The content does not change.

## Evidence read

- [AI-081 report and review](ai-081-pikeman-archer.md): F-081-01 (missing radius, Blocker), F-081-03, F-081-04, F-081-05.
- [AI-009 rules](ai-009-first-slice-rules.md), "Tick, persistence and intentional deviations". It defers ranged projectiles **and defensive pursuit**. AI-076 restored defensive pursuit for the Human side as parity work under AI-071.
- [AI-076](ai-076-counterattack.md): the Human-only hook, `Defend` state in `work`/`cargo`/`queued`, and the accepted deviations F-076-03 (Advance never overridden) and F-076-04 (structure radius +1 cell).
- [AI-068](ai-068-orc-home-defense.md): Orc `HomeDefense`. It responds within 7 cells of the Hall with Idle Grunts only, using an ordinary `Attack` order. Checkpoint 3 cut it to one reserve after Line B Grunts-first lost all seven Footmen with two responders.
- [AI-082 ruling and AI-084 freeze](ai-069-victory-replay.md#ai-082-gameplay-ruling): the 11-run plan. The frozen candidate is `28956a1` on 4188, which does not contain AI-081.
- [AI-080](ai-080-match-stats.md): the versioned optional `stats` block pattern under `revision = 1`.
- Code read at HEAD `9084149`:
  - `Simulation/FirstMatchSimulation.cs`:
    - `Step` (323-355)
    - `Strike` (701-710; line 709 is the Human-only hook)
    - `CallDefenders`, `DefenseTarget` and `DefendTick` (719-756), which read `humanVisibility` directly
    - `ThinkOrcs` (768-791) and `HomeDefense` (795-834)
    - the starting Grunt #11 at (27,12) (line 18)
  - `FirstMatchVisibility.Sees(team, target, viewer, units, buildings)` (line 39)
  - `FirstMatchTroops.IsRanged` (line 23)
  - `Runtime/FirstMatchRuntime.cs:9-30` (`MatchUnit`, `MatchState`)
- Phaser at HEAD:
  - `src/server/match.ts`:
    - `Missile` type (83)
    - missile resolution at the top of `step()`, after `tick++` (1467-1472)
    - the launch in `fight` (1911-1914), with flight `max(2, ceil(distance/24))`
    - `hit`, which returns if the target is gone and calls `callDefenders(target, attacker)` for every faction (about 1935-1966)
    - `callDefenders`, which skips an attacker that is no longer alive or not seen (1637-1655)
    - checkpoint and restore of `missiles` (264-265, 275)
  - `src/server/computer.ts:329-337`: the intruder response. The Phaser guard is reserve units left idle at home.

Verified facts are the code and doc readings above. Nothing was run. Statements about how Line A or Line B will move are predictions.

## Decision 1, F-081-03 arrow flight

### Ruling: (a) recorded deviation D-086-01

| Field | Value |
| --- | --- |
| Deviation | Archer (any `FirstMatchTroops.IsRanged` kind) damage is applied on the strike tick. Phaser applies it 2-7 ticks later, from a homing missile that is wasted if the target is gone. |
| Outcome difference (from the review) | The kill lands 2-7 ticks earlier. No overkill waste, so massed Archers are systematically stronger. Defenders are called and `Destroyed` stats fire earlier, with the same totals. Homing and "the arrow lands after the Archer dies" give the same result in both builds. |
| Why accept now | AI-009 defers projectiles, and no Phaser comparator covers ranged units, so G-01 is not affected. Players cannot train Archers until AI-085 ships the hooks. The AI-084 lines use Footmen only. Adding the field means a schema change in `Runtime/FirstMatchRuntime.cs`, which already has a queue of writers: AI-075, then AI-087 and AI-085. |
| What it forbids | A balance or parity claim that involves a ranged unit. The AI-081 Playtester scenario ("2 Pikemen and 2 Archers against the 1601 raid") can run as a **functional** check only. Its result is recorded as "functional, D-086-01 open", not as a balance verdict. |

### Triggers: the first one that fires makes AI-091 mandatory before that work is accepted

1. A balance, tuning or gate claim that involves Archers. This includes any Gameplay Expert (AI-021) ruling that compares Archer and Footman outcomes, and any victory line that trains Archers.
2. Any ranged kind on the Orc side, or any tower.
3. Any AI that trains ranged units. This includes a Human AI opponent when the player plays as Orc (AI-088 race choice). The player would then face massed AI Archers whose overkill is never wasted.
4. The skirmish ruleset for large battles (toward 100 vs 100), where massed focus fire dominates.
5. AI-020 or AI-021 names the visual lead as a blocker (see the AI-089 note below).

AI-091 does **not** have to wait for the next unrelated `MatchState` change. It does not need to be bundled with the F-081-04 queue-list replacement either. Each block is versioned separately, so bundling saves nothing and couples two risks.

### Note for AI-089 (combat animations, in progress)

AI-089 draws the arrow from the `strike(id, tick)` callback. It should time the arrow's travel with the Phaser flight formula below, and play the hit flash on arrival. That way the visuals do not change when AI-091 lands. Until then, the HP bar drops up to 7 ticks (350 ms) before the arrow arrives. That lead is part of D-086-01. AI-089 must not change Simulation to hide it.

### Card AI-091 (proposed, deferred): versioned `missiles` list

**Owner:** Game Coder (Opus, save format). **Reviewer:** Game Reviewer. **Dependencies:** AI-081 re-review passed. The writer lock on `FirstMatchRuntime.cs` must be free for step 0.

**Step 0, move-only (its own commit).**
- Move `MatchUnit` and `MatchState` from `Runtime/FirstMatchRuntime.cs:9-30` to a new `Simulation/FirstMatchState.cs`.
- Keep the namespace `AshAndIron.Game`, every field name, every initializer and `[Serializable]`/`[NonSerialized]`.
- There are no asmdefs, so everything stays in Assembly-CSharp. JsonUtility depends on field names, not files.
- Acceptance:
  - same fixture key count;
  - identical `AI027_ORC_MILESTONES`, `AI083_PASSIVE` and `AI080_STATS` lines;
  - a save from the previous build loads, and its continued JSON is byte-identical to the previous build's output. Run both builds from the same save at tick 400 to tick 1000 and compare.
- No other edit in the same commit. Any card that next needs a `MatchState` field may do step 0 first. The player-team generalisation that follows AI-088 is the likely one.

**Data shape (in `FirstMatchState.cs` / a new `Simulation/FirstMatchMissiles.cs`):**

```csharp
[Serializable] public sealed class MatchMissile { public int attacker, team, target, arrives; public string kind; }
[Serializable] public sealed class MatchMissiles { public int version; public List<MatchMissile> list = new List<MatchMissile>(); }
// in MatchState:
public MatchMissiles missiles = new MatchMissiles(); // AI-091: optional, versioned (FirstMatchMissiles.Ensure)
```

`kind` and `team` are copied at launch, so the damage and the stats credit do not depend on the Archer still being alive. Phaser `hit` uses the attacker's stats even after the attacker dies.

**Flight time (integer, exact for Phaser `max(2, ceil(distance_px / 24))` with 32-px cells):**
`FlightTicks(d2)` = the smallest n >= 2 with `9 * n * n >= 16 * d2`, where `d2 = dx*dx + dy*dy` in cells between shooter and target at launch. Expected values:

| d2 | 1-2 | 4-5 | 8-9 | 10-13 | 16-20 | 22-25 |
| --- | --- | --- | --- | --- | --- | --- |
| ticks | 2 | 3 | 4 | 5 | 6 | 7 |

`FlightTicks` is public in `FirstMatchCombat`, so presentation (AI-089) can use it.

**Rules:**
- **Launch.** In `Strike`, a ranged attacker:
  - fires `strike` as now;
  - sets its cooldown;
  - appends `{attacker=a.id, team=a.team, kind=a.kind, target=b.id, arrives=s.tick + FlightTicks(d2)}`;
  - applies no damage.

  Melee is unchanged. The fog gate on launch is unchanged.
- **Landing.** In `Step`, right after `s.tick++` and before the unit loop (the Phaser order), walk the list in insertion order. Every entry with `arrives <= s.tick` is removed and then lands:
  - Find the target in `units` or `buildings`. If it is missing or `hp <= 0`, the arrow is **wasted**: no damage, no stat, no population change.
  - Otherwise apply `ApplyHit(kind, target.kind)`, then the AI-080 `Destroyed` and population bookkeeping exactly as `Strike` does now, credited to `team`.
  - Call defenders only if the attacker is still alive. Phaser requires `units.has(attacker.id)`. The attacker unit is passed in the call, as `Strike` does now.
  - Landing has no fog check and ignores reach (the arrow homes).
- **Outcome.** A landing on a headquarters resolves through the existing end-of-step outcome. After an outcome, `Step` returns early, so the entries left in flight stay in the save and are inert.
- **Size bound.** Cooldown 17 is greater than the maximum flight of 7, so each ranged unit has at most one arrow in flight. `Ensure` drops anything beyond that.

**Save versioning (AI-080 pattern, `revision` stays 1, `MatchSaveStore` unchanged):**
- `FirstMatchMissiles.Version = 1`. `Ensure(s)` runs at the top of `Step` and in `NewMatch`, as `FirstMatchStats.Ensure` does.
- **Version 0 or missing:** set version 1 with an empty list. This is correct: builds before AI-091 applied all damage instantly, so nothing is in flight.
- **Damaged:** a null list, or an entry with an unknown or non-ranged `kind`, a `team` outside 0/1, `arrives <= 0` or `arrives > tick + 7`. Drop the offending entries in list order, without throwing and without invalidating the save.
- An older build loading a newer save ignores the key. Any arrows in flight are lost. That is accepted forward compatibility, the same as AI-080.

**Fixtures (`// AI-091` block):**
- `missile_flight_table`: `FlightTicks` for d2 0..25 equals a double-precision oracle `max(2, ceil(32*sqrt(d2)/24))`.
- `missile_lands_after_flight`: an Idle Archer against a stopped Grunt 4 cells away. On the launch tick the Grunt's HP is unchanged. It drops by `max(1, 13 - armor)` at launch + 6. The kill tick becomes the last launch + 6. That is 160, not 154. Update the AI-081 `archer_strikes_at_range` expectations by recomputing them from the formula, and list every changed expected value in the report. Do not loosen any assertion.
- `missile_overkill_wasted`: two Archers and a Footman on a low-HP Grunt. The Footman kills it while both arrows are in flight. Check:
  - both arrows are wasted;
  - both Archers keep their full 17-tick cooldown;
  - exactly one `Destroyed`;
  - Orc `used` drops by exactly 1.
- `missile_homes`: the target moves out of reach after launch, and the arrow still lands.
- `missile_lands_after_archer_dies`: the damage lands and is credited to the Human team, and no defenders are called from that landing.
- `missiles_old_save_loads`: a save with the key stripped loads as version 1 with an empty list, and continuing it equals the straight run. A damaged block drops entries deterministically.
- `missiles_save_restore`: save at the launch tick, launch + 1, landing - 1 and the landing tick. Each restore equals the straight run. A replay gives identical JSON.

**Acceptance:**
- All earlier keys green.
- `AI027_ORC_MILESTONES` and `AI083_PASSIVE` unchanged. The scripted match has no ranged unit, so any change is a defect.
- One mutation each, both caught:
  - (a) apply the damage at launch;
  - (b) skip the waste check.
- Close D-086-01 in the deviation register.

## Decision 2, F-081-05 Orc-side CallDefenders

### Ruling: Go, team-generic, Phaser parity with the Unity exclusions mirrored

Reasons:
- Phaser calls defenders for both factions (`hit` calls `callDefenders` for every target).
- Without it, a Human Archer can shoot idle Grunts and the War Barracks from 4 cells, and nothing answers. This is a code reading: Grunt reach is one cell, Idle and Guard only strike in reach, and `HomeDefense` covers only 7 cells around the Hall, while (22,9) is d2 = 80 from it. This is a feel and exploit problem for the "one good offline match" goal as soon as AI-085 lets players train Archers.
- The same hook serves the player-as-Orc mode (see the race-choice note).

Rejected alternatives:
- Widening `HomeDefense` to cover buildings. That would add a non-Phaser rule and does not cover a Grunt struck in the field.
- Defer until after AI-085. That would ship the exploit with the Archer button.

### Card AI-090 (proposed, scheduled): team-generic `CallDefenders`

**Owner:** Game Coder (Sonnet is enough; the rules are fixed here). **Reviewer:** Game Reviewer. **Gameplay verdict:** RTS Gameplay Expert (AI-021) on the re-run. **Dependencies:**
- the AI-081 F-081-01 fix merged and re-reviewed (otherwise Orc defenders still cannot hurt Pikemen or Archers);
- AI-084 verdict recorded before merge (see the re-run rule).

**Scope:** `Simulation/FirstMatchSimulation.cs` and an `// AI-090` block in `Editor/FirstMatchFixtureVerifier.cs`. No Runtime, save-format or `HomeDefense` change.

**Rule:**
1. **Hook.** `Strike` calls `CallDefenders(s, b, a)` when `a.team != b.team`. It replaces `a.team == 1 && b.team == 0`.
2. **Visibility through one per-team helper.** Add `TeamSees(s, team, target)`:
   - team 0 is `FirstMatchVisibility.At(s.humanVisibility, x, y) == 2`, exactly as today;
   - team 1 is the existing live Orc sight (`FirstMatchVisibility.Sees`, as used by `CanSee` for Orc viewers; the Coder picks the viewer-independent form).

   `CallDefenders` and `DefenseTarget` use only this helper. The Human fog must never affect an Orc response (AI-027 rule).
3. **Responders, by team.**
   - Human (team 0): unchanged. Idle or Defend combat units (Footman, Pikeman, Archer). The struck unit answers itself if Idle.
   - Orc (team 1): Grunts with order `Idle` or `Defend` only.
     - `Guard` is excluded as a bystander and as a victim. Deviation **D-090-01**: Phaser's guard is an idle reserve and would respond. Unity encodes the guard as an order with no saved prior role, so a Defend ending in Idle would make `ThinkOrcs` re-pick the guard and drain a raid reserve. Guard keeps striking in reach.
     - `Raid` is excluded. It mirrors the Advance exclusion, F-076-03.
     - `Attack` is excluded. These are the AI-068 home-defense responders, and Phaser also excludes non-victim `attack`.
     - Peons never respond.
4. **Constants and state unchanged.** 8 cells, +1 for a structure victim (War Barracks, Great Hall, Archery Range), leash 11, timer 80 refreshed per hit, "switch only to a strictly closer attacker". The state stays in `work`, `cargo` and `queued`. The end path clears all three to Idle, as now.
5. **Interaction with AI-068 `HomeDefense` (verify, do not change):**
   - `HomeDefense` picks only `Idle` Grunts and counts only `Attack` Grunts as its responder, so a Grunt in `Defend` is invisible to it. Both can be active at once: at most one home-defense `Attack` plus N `Defend`. The `orc_home_defense_*` fixtures must stay green without edits.
   - The raid wave picks only `Idle` reserves, so a Grunt in `Defend` delays the next pair by at most 80 ticks plus one think. That is Phaser-consistent: defenders are not in the wave.
6. **Human side byte-identical.** All AI-076 and AI-083 fixtures pass unedited.

**Fixtures (`// AI-090` block):**
- `orc_defenders_idle_engage`:
  - A Footman hits an Idle Grunt. Bystander Idle Grunts at exactly 8 cells get `Defend` with `work` = attacker ID, `cargo` = anchor and `queued` = tick + 80; Grunts at 9 cells do not.
  - A War Barracks victim admits 9 cells but not 10.
  - Defenders kill the attacker and return Idle with `work`, `cargo` and `queued` at 0.
- `orc_defenders_exclusions`: Guard, Raid, the home-defense Attack Grunt, and Peons with Gather or Build keep their orders and fields. A struck Guard stays Guard.
- `orc_defenders_archer_harass` (the F-081-05 scenario):
  - Setup: a Human Archer at (22,9) with Attack on the War Barracks at (26,9); two Idle Grunts within 8 cells of the Barracks; the Archer in Orc sight.
  - Both Grunts take `Defend` on the first hit and reach and kill the Archer.
  - The War Barracks loses no more than the hits landed before the kill (a value, not a range: compute it from the duel trace and pin it).
  - Variant: no Orc unit sees the Archer, so no Orc unit gets `Defend`. Phaser `canSee` behaves the same way.
- `orc_defenders_fog_no_leak`: the same Orc response with `humanVisibility` showing or hiding the attacker.
- `orc_defenders_leash_timer`: an attacker pulled more than 11 cells from the anchor while still seen gives Idle. A second hit within 80 ticks refreshes `queued` and the anchor.
- `orc_defenders_home_defense_coexist`: a Footman 5 cells from the Hall hits a Grunt. Exactly one Grunt has the home-defense `Attack` (lowest ID among eligible), and the others are in `Defend`. No unit carries leftover `cargo` or `queued` in `Attack`. The next raid takes only Idle Grunts and never duplicates.
- `orc_defenders_save_restore`: identical replay, and save/restore at the hit tick, +1, +40 and +80 equals the straight run.

**Acceptance:**
- All earlier keys green, plus the AI-090 keys.
- One mutation each, both caught:
  - the hook back to Human-only;
  - Orc visibility read from `humanVisibility`.
- Record `AI027_ORC_MILESTONES` and `AI083_PASSIVE`. My prediction is that both stay unchanged. In the passive script, Human hits happen at the Human base, more than 8 cells from any idle Orc, and the raiders are excluded. Any change is reported with a trace, not "fixed".
- `passive_raid_defeat_by_4500` stays green as a hard gate.

### Victory-line re-run rule

1. **AI-084 is not touched.** The 4188 candidate (`28956a1`) contains neither AI-081 nor AI-090, and its verdict stands for that candidate. AI-090 is built in a staging worktree and merged only after AI-084 records pass or fail.
2. **What triggers a re-run.** Any Simulation change that alters what Orc or Human units do **without a player order**, in a situation the lines reach, invalidates the victory sign-off. Examples: defender rules, `HomeDefense`, wave or guard rules, cooldowns, reach or radius for Footman or Grunt. AI-090 triggers it by design.
   - AI-081 on its own does not trigger it, provided the Coder shows the `AI027_ORC_MILESTONES` and `AI083_PASSIVE` lines are byte-identical. Footman and Grunt rules are unchanged.
   - A Runtime HUD layout change (AI-075, AI-087, AI-085) triggers a driver recalibration, not a gate re-run.
3. **What is re-run.** The full AI-082 (d) plan, all 11 runs, under its gates, on **one** frozen candidate that contains AI-090. Bundle AI-081 (fixed), AI-085 and AI-090 into that candidate, so the lines run once, not twice.
4. **Pre-declared fallback, fixed before any run.** If Line B Grunts-first fails (fewer than 2/3 Victories, or outside 1900-2600 or more than 5 lost) or Line A fails the revised gate, the only lever the Gameplay Expert may use without a new Architect decision is an **Orc bystander cap**: at most one Orc bystander (the lowest-ID eligible Idle Grunt) per call, plus the struck Grunt itself. This mirrors the AI-068 single reserve.
   - The Human side keeps full parity.
   - Removing AI-090, weakening AI-076, or retuning Grunt stats needs a new Architect decision.
   - The capped build re-runs rows 1 and 2 only (3 + 3), plus the fixtures.

### Note for the race choice (AI-088 and the player-team card that follows)

- AI-090 is the right shape for playing as Orc. With a team-generic hook, the player's own idle Grunts answer hits exactly as Human Footmen do now (Phaser: both factions). The Human side, if AI-controlled, gets the same rule.
- What AI-090 deliberately leaves to the player-team card:
  - **Visibility source.** With the player as Orc, the Orc side needs persisted three-state fog for the HUD and orders, and the Human AI needs live sight. Only `TeamSees` has to change. It is the single point to switch.
  - **Orc-AI-only exclusions.** D-090-01 (Guard) and the Raid exclusion are Orc-AI roles. A player-controlled Orc has neither, so they simply never match. `ThinkOrcs` and `HomeDefense` must not run on a player team. That is the race card's decision, not this one.
  - **AI-091 trigger.** A Human AI that trains Archers fires trigger 3 above.

## Open decisions (not taken here)

- **Who.** D-090-01 (Guard excluded) is a provisional deviation. The AI-021 gameplay feel gate rules on it when the bundled candidate is played. The test: a lone Guard sniped by an Archer while both reserves are raiding. Retest: the same scenario as a fixture plus one played run.
- **Who.** The F-081-04 queue bitmask stays until a later card needs a second queue kind or a new building-side `resource` use. It is not bundled with AI-091.
- **Business.** No purchase, progression or information-visibility effect from either decision. No business review needed. Build and content cost: AI-090 is about one Coder session plus review. AI-091 is about one Opus Coder session plus review, and it touches the save format.

## Prioritized IDs

| ID | Owner | Depends on | Acceptance |
| --- | --- | --- | --- |
| AI-081 fix (F-081-01, F-081-02 a) | Game Coder, then Game Reviewer | — | Review blocker closed. Milestone lines byte-identical. |
| AI-084 verdict | Game Playtester, then RTS Gameplay Expert | 4188 | 11 runs recorded. Unaffected by this decision. |
| **AI-090** Orc CallDefenders | Game Coder (Sonnet), Game Reviewer | AI-081 fix merged | Fixtures and mutations above. Merge after the AI-084 verdict. |
| AI-085 Runtime hooks | Game Coder (Runtime writer, after AI-075/AI-087) | AI-081 fix | As in the AI-081 report |
| Bundled candidate re-run | Game Coder (freeze), Game Playtester, RTS Gameplay Expert | AI-081, AI-085, AI-090 | Full 11-run AI-082 plan. Pre-declared cap fallback only. The AI-081 Archer scenario runs as functional only (D-086-01). |
| **AI-091** missiles (deferred) | Game Coder (Opus), Game Reviewer | First trigger in Decision 1. Step 0 needs the `FirstMatchRuntime.cs` writer lock | Card above. Closes D-086-01. |

## Checkpoint

### AI-086 / Game Architect
- Status: Done
- Completed:
  - F-081-03 ruled as (a), recorded deviation D-086-01, with five triggers.
  - Card AI-091 written but deferred: data shape, integer flight formula, `Ensure`-style versioning, fixtures, and a move-only step 0 that moves `MatchState`/`MatchUnit` to `Simulation/`.
  - F-081-05 ruled Go as team-generic `CallDefenders`, card AI-090 written: Guard, Raid and Attack excluded on the Orc side, with D-090-01; `HomeDefense` interaction verified by reading.
  - Victory-line re-run rule and a pre-declared Orc bystander-cap fallback set.
  - Race-choice implications noted.
- Decisions and files changed: this file only (`docs/team/ai-086-ranged-and-orc-defense-decisions.md`). IDs AI-090 and AI-091 are proposed and need coordinator confirmation, because AI-087..AI-089 were allocated during this assignment.
- Validation and results: code and doc reading only, at HEAD `9084149` and in the Phaser sources. The flight table was computed by hand from `9n^2 >= 16*d2` and matches the review's 2-7-tick range. No Unity run, no tests, no Web build.
- Remaining work or blockers: AI-090 waits for the AI-081 fix to merge. Its merge waits for the AI-084 verdict. AI-091 waits for a trigger. D-090-01 waits for the AI-021 ruling on the bundled candidate.
- Recommended effort for next assignment: medium (AI-090 is a bounded Simulation card with fixed rules).
- Exact next action: the coordinator confirms or renumbers AI-090 and AI-091 in the backlog, records D-086-01 in the deviation register, and passes the AI-089 arrow-timing note to the AI-089 coder. Once the AI-081 F-081-01 fix has passed re-review, the coordinator dispatches the Game Coder on AI-090 in a staging worktree from that merge, with "do not merge before the AI-084 verdict" in the brief.

## AI-090 rulings

Game Architect, 2026-12-05. Source: [AI-090 review](ai-090-orc-call-defenders.md#ai-090-review). I read the review, `FirstMatchSimulation.cs` (`TeamSees` l.741, `DefenseTarget` l.745-751, `Walk` l.523-541, `ClearDefend` l.150), `FirstMatchVisibility.Sees`/`InRadius` (l.39-51), and Phaser `match.ts` (`callDefenders`/`defendedAgainst` 1630-1655, the fog update once per step at l.1612). I ran nothing.

### 1. F-090-01, no Orc defenders after a lethal hit: accept as deviation D-090-02, with one pinning fixture

- **Ruling.** Accept it. Do not add the victim as a viewer.
- **Why.**
  - In Phaser, `canSee` reads faction fog that is updated once per step, at l.1612, after the unit loop. On a lethal hit, `callDefenders` does set `defense` on bystanders. Then the next `defendedAgainst` check runs against fog that no longer has the dead victim's sight. It clears the response unless another unit of that faction sees the attacker.
  - The Unity Human side behaves the same way. Its `DefenseTarget` reads `humanVisibility`, which `Recompute` refreshes at the end of the same step.
  - So in both, a response to a kill that nobody else sees lasts at most one tick. That is about one step of walking for units later in the list, with pace 9, so usually none. It does not change a discrete outcome.
  - The proposed fix would not work as written either. `InRadius` skips a viewer with `hp <= 0`, so `Sees(team, target, victim, ...)` returns false for a dead victim. Making it work would need a new hp-blind sight path. The only effect would be Defend orders that `DefenseTarget` cancels on the responder's next tick.
- **Record.** D-090-02: "An Orc kill that only the victim saw calls no defenders. Phaser and the Unity Human side respond for at most one tick. There is no discrete-outcome difference."
- **Fixture, required, folded into the F-090-02 follow-up below.** `orc_defenders_lethal_hit_unseen`:
  - Setup: a Footman makes the killing hit on an Idle Grunt. An Idle bystander Grunt is 7 cells from the victim and outside every live Orc sight of the Footman.
  - Assert: the bystander's `order`, `work`, `cargo` and `queued` are unchanged on the hit tick and on the next tick.
  - Control case: the same setup with the bystander at 4 cells, so it sees the Footman. It takes `Defend` and pursues.
  - This pins the deviation, so any change to it is deliberate.
- **Retest owner.** RTS Gameplay Expert in the AI-021 re-run. If Line B Grunts-first shows lone Grunts dying unanswered, the lever is Orc sight or `HomeDefense`, through a new Architect decision. It is not this hook.

### 2. F-090-02, stale `work`/`cargo`/`queued` after a blocked Defend: clear them, as an AI-090 follow-up (no new ID)

- **Ruling.** In `Walk`'s blocked branch (l.533), when the order being ended is `Defend`, clear `work`, `cargo` and `queued` exactly as `DefendTick`'s end path does. That is `ClearDefend(u)` plus `u.work = 0`, called before `order = "Idle"`, because `ClearDefend` tests the current order.
- **Why.**
  - No rule reads these fields outside `Defend`, so gameplay does not change.
  - The stale anchor still leaks. It shows in the Human HUD as `Idle · CARRY <anchor>`, the F-076-01 symptom, by a second path that AI-083 did not cover. It also goes into saves and makes the AI-090 card line "no leftover `cargo` or `queued`" false.
  - Under my re-run rule this is not a behaviour change, so it does **not** trigger the 11-run plan. It should still land before the bundled candidate is frozen, so that the HUD defect does not appear in the played runs.
- **Fixture effect, decided in advance.**
  - Equality fixtures (replay, save/restore) compare two runs of the same build, so they are unaffected.
  - Some fixture might pin field values after a blocked Defend, for a Human or an Orc unit. Updating it is allowed **only if** the difference is exactly these three fields becoming 0 on a unit that has just left `Defend` through the blocked path. Any other difference is a defect.
  - `AI027_ORC_MILESTONES`, `AI083_PASSIVE` and `AI080_STATS` must be byte-identical.

**Follow-up card (AI-090 follow-up, Game Coder, Sonnet; Simulation plus the `// AI-090` verifier block):**
1. The clear in `Walk` described above.
2. Fixture `defend_blocked_clears_fields`, for both a Footman and a Grunt:
   - Setup: a Defend unit whose path to the attacker is blocked while it is not pursuing, so it ends Idle through `Walk`.
   - Assert: `work`, `cargo` and `queued` are all 0, and the next think's HomeDefense `Attack` (for the Grunt) carries no `cargo` or `queued`.
3. Fixture `orc_defenders_lethal_hit_unseen` from ruling 1.
4. Mutation: remove the clear, and fixture 2 fails.
5. Acceptance:
   - all earlier keys green;
   - the three marker lines byte-identical;
   - the report lists any pinned value that changed, under the rule above.

Review is a short delta read by the Game Reviewer.

### 3. Guard reading: confirmed

A struck Guard keeps its `Guard` order and never takes `Defend` itself. A hit on it still calls the eligible Idle or Defend Grunts nearby, the same as a hit on any other Orc victim. This is the scope of D-090-01 for AI-021.

### Checkpoint

#### AI-086 / Game Architect (AI-090 rulings)
- Status: Done
- Completed: F-090-01 accepted as deviation D-090-02, with a required pinning fixture. F-090-02 ruled as a clear in `Walk`, with a follow-up under AI-090. Guard reading confirmed.
- Decisions and files changed: this section only, in `docs/team/ai-086-ranged-and-orc-defense-decisions.md`.
- Validation and results: code and Phaser reading only. `InRadius` rejects a dead viewer (`FirstMatchVisibility.cs:49`). Phaser fog updates once per step (`match.ts:1612`). No Unity run.
- Remaining work or blockers: the AI-090 follow-up (clear, two fixtures, one mutation) and its delta review. D-090-01 and D-090-02 go to the AI-021 re-run.
- Recommended effort for next assignment: low (a bounded Simulation follow-up with the rules fixed).
- Exact next action: the coordinator records D-090-02 and dispatches the Game Coder on the AI-090 follow-up (the `Walk` clear plus `defend_blocked_clears_fields` and `orc_defenders_lethal_hit_unseen`). It must land before the bundled AI-081/AI-085/AI-090 candidate is frozen for the 11-run AI-082 plan.

## AI-091r rulings (AI-091 missiles: expected values and presentation)

**Date** 2026-12-07 · **Input** AI-091 staging `.tmp/ai091-unity-20261207`, branch `ai091-staging`, commits `bb8bce1` and `af52e18`, report `docs/team/ai-091-missiles.md` in that worktree · **Basis** D-133-05 (one approval line for each changed expected value) and the AI-091 card above.

### Expected values (D-133-05 approval lines)

| Key | Verdict | Approval line |
| --- | --- | --- |
| `archer_blocked_by_hidden_target` | **Approved** | 94 HP on the launch step and 84 HP six steps later replaces 84 on the launch step. The six must equal `FlightTicks(d2)` at launch. The fixture asserts both the unchanged HP on the launch tick and the exact landing tick; neither assertion may be a range. |
| `orc_defenders_archer_harass` | **Approved** | 550 and `Idle` after step 1, then 540 and `Defend` (#40, anchor 602) on tick 7. This replaces 540 and `Defend` after step 1. The defender call moves from launch to landing, which is Phaser parity: `hit` calls `callDefenders`, and only while the shooter is alive. The 530 HP, the 5 shots and the Idle-after-kill values must stay unchanged. D-090-02 (only viewers that see the attacker answer) is unaffected. |
| `melee_swing_timing`, Archer sub-case | **Approved, with a tightened assertion** | The old "damage on the strike tick (D-086-01)" becomes: no HP change at launch, plus exactly one missile whose `attacker`, `target`, `team`, `kind` and `arrives = tick + FlightTicks(d2)` are each asserted exactly. "1 missile in state" alone would weaken the key, and that is not allowed. The landing itself stays covered by `missile_lands_after_flight`. |
| `races_default_identity`, `troops` hash | **Approved, conditional** | The golden goes from `f268f28632ed7be8` to `135292aa83d66873`. The condition is a one-run diagnostic, recorded in the AI-091 report and not committed as code: mutant (a), damage at launch, run in soft mode. If its `troops` hash is `f268f28632ed7be8`, arrow flight alone explains the change, and the new golden stands. If it is not, the coder stops and returns the remaining difference to the Architect before landing. The existing `muta.log` stops at the first failure ("Archer strike ticks"), so it does not show the hash. The `passive`, `opening` and `hall` hashes must stay unchanged. |

Expected values beyond these four and the pre-approved `archer_strikes_at_range` 154 → 160 are not approved. Any further change stops the landing again.

### Presentation dependency (AI-091p)

1. **One landing.** AI-091 and AI-091p land in **one** batch, with no branch HEAD in between, and the strict verifier (expecting 347 keys) is green at the tip of that batch.
   - Without AI-091p, the normal game draws no arrow, no hit flash and no recoil for Archers. That is a visible player regression, because D-133-05 applies missiles in every ruleset, first-land included.
   - The strict verifier also stops at its first failing key, so a red key at HEAD would hide every later key from every chain.
   - AI-091p need not land first, because its `s.missiles` reads need the AI-091 schema. AI-091p is a separate commit inside the same batch.
2. **AI-091p waits for AI-129c**, which holds `FirstMatchCombatFx.cs`. Presentation keeps one writer.
   - AI-091p may be drafted now in the AI-091 staging worktree.
   - It is rebased onto the branch after AI-129c lands, and only then does the combined batch land.
   - The coordinator queues AI-091p **directly after AI-129c** on the presentation lock, ahead of any other presentation card.
   - Simulation-chain cards that D-133-05 orders after AI-091 (AI-117b, AI-143) may start in staging on top of `ai091-staging`, but none lands before the AI-091 batch.
3. **Relaxing `attack_anim_timed_to_strike`: rejected.** No red, skipped or weakened key goes on the branch, even temporarily. The AI-091p restore is the "as written" assertion set: arrow in flight, flash on arrival, recoil at launch.

**Correction to D-133-05.** "No Runtime change is required" was wrong. The AI-089 arrow is timed with the Phaser formula, but `FirstMatchCombatFx.Scan` and `Resolve` find the victim from an HP drop on the strike tick. AI-091p is that required change. Melee keeps the HP-drop inference.

**Deviation register: no new line.** The landing commit of the AI-091 batch marks D-086-01 **closed** and records that the D-093-02 reopen trigger ("AI-091 lands") has fired. That is a coordinator follow-up for the computer's ranged training under AI-135. Nothing changes in the register before the landing.

### Checkpoint

#### AI-091r / Game Architect
- **Status:** Done.
- **Completed:** four approval lines (two plain, one tightened, one conditional) and three sequencing rulings.
- **Decisions and files changed:** this section only.
- **Validation and results:**
  - Read the AI-091 staging report and D-133-05.
  - Checked the staging logs: `soft3.log` and `mutb-soft.log` show both `troops` hashes, and `muta.log` stops at "Archer strike ticks" before the identity key.
  - No Unity run.
- **Remaining work or blockers:**
  - The mutant (a) `troops` diagnostic.
  - AI-129c must release `FirstMatchCombatFx.cs`.
  - AI-091p must be written.
- **Recommended effort for next assignment:** AI-091 golden updates plus the diagnostic: Sonnet medium. AI-091p: Sonnet medium, or Opus if `Observe` ordering touches tick timing.
- **Exact next action:**
  - The coordinator sends these lines to the AI-091 Game Coder.
  - The coder applies the three approved expected values and the tightened `melee_swing_timing` assertion in `ai091-staging`.
  - The coder runs the mutant (a) soft diagnostic and sets the `troops` golden to `135292aa83d66873` only if the mutant reproduces `f268f28632ed7be8`.
  - AI-091p is drafted in the same worktree and lands with AI-091 as one batch right after AI-129c.

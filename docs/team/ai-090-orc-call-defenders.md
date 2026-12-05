# AI-090 Team-generic CallDefenders (Orc responders)

Owner: Game Coder. Card: [AI-086 decisions](ai-086-ranged-and-orc-defense-decisions.md#card-ai-090-proposed-scheduled-team-generic-calldefenders). Simulation only.

## Change
- `Strike` calls `CallDefenders` on any cross-team hit (`a.team != b.team`).
- New `TeamSees(s, team, target)`: team 0 reads `humanVisibility == 2`; team 1 reads live Orc sight (`FirstMatchVisibility.Sees(1, target, null, units, buildings)`). `CallDefenders` and `DefenseTarget` use only this helper, with the victim's team as viewer.
- Responders: Human unchanged. Orc: Grunts with order Idle or Defend only; Guard (D-090-01), Raid, Attack and Peons never switch. Radius 8 (+1 structure), leash 11, timer 80 and the work/cargo/queued state are unchanged. `HomeDefense` is untouched.
- Interpretation recorded for review: a hit on an Orc Guard leaves the Guard as Guard (no Defend state), but Idle bystanders in range still answer the hit.

## Fixtures (`// AI-090`, 7 keys)
`orc_defenders_idle_engage`, `orc_defenders_exclusions`, `orc_defenders_archer_harass`, `orc_defenders_fog_no_leak`, `orc_defenders_leash_timer`, `orc_defenders_home_defense_coexist`, `orc_defenders_save_restore`.
Archer harass pin: Barracks ends at 530 HP (2 arrows land on it; the Archer then retargets the nearer defending Grunts, 5 strikes total before it dies). The unseen variant (Archer at (22,8), Barracks sight 4) gives no Defend.

## Checkpoint 1 (2026-12-05) / Game Coder
- Status: Done (pending reviewer).
- Results on the rebased tree (base 66d67f1, includes AI-075 and AI-099): `AI004_OPENING_FIXTURES_SUCCEEDED` with 200 keys (180+ gate), including `passive_raid_defeat_by_4500=1`. Exit code 0, Unity 6000.6.5f1, isolated worktree `.tmp/ai090-unity-20261205`. No Web build.
- Milestones, unchanged from before the change (as the Architect predicted):
  - `AI027_ORC_MILESTONES first_gold=54 first_wood=54 first_stone=70 barracks_paid=81 war_barracks_ready=258 reinforcements_done=450 first_raid=1601 hq_attacked=1954 end_tick=3000 outcome=`
  - `AI083_PASSIVE end_tick=3742 outcome=Defeat hall_hp_at_3000=620`
  - `AI080_STATS` raid/opening lines identical on the pre-rebase run.
- Mutation A (hook back to `a.team == 1 && b.team == 0`): caught by `Grunt #61 within 8 cells defends; expected=Defend; actual=Idle` (idle_engage).
- Mutation B (`TeamSees` reads `humanVisibility` for team 1): caught by `Human fog over the attacker does not change the Orc response` (fog_no_leak).
- Open: D-090-01 awaits the AI-021 feel ruling; the victory lines must be re-run on the bundled candidate (re-run rule in the AI-086 file).

## AI-090 Review

Reviewer: Game Reviewer, 2026-12-05. Scope: 9190385 (code) and 58c225f (docs). Read-only review by code and Phaser reading plus the fixture source. No Unity run, no new tests. `git diff --check` is clean. The Coder's log marker (200 keys, exit 0) is taken from the report, not re-run.

### Verdict
No Blocker or High. The change matches the card. Two Medium-Low items and two notes are recorded below.

### Card conformance (read)
- Hook: `Strike` now calls `CallDefenders` on `a.team != b.team` (FirstMatchSimulation.cs:709). Matches card rule 1. It also fires for building victims of both teams, as the card intends.
- `TeamSees` (l.741) is the only visibility source in `CallDefenders` (l.723) and `DefenseTarget` (l.748). Team 1 calls `FirstMatchVisibility.Sees(1, ...)`, a pure function of live Orc units and buildings. `humanVisibility` is read only on the team 0 branch. Verified by grep: no other `humanVisibility` read in the defend path.
- Responders: the filter `u.team != victim.team || ... || (u.team == 1 && u.kind != "Grunt") || order not Idle/Defend` excludes Guard, Raid, Attack and Peons on the Orc side. Human responders match the old filter, because the victim's team is 0 only when the attacker is Orc, which is the old call.
- Radius 8 (+1 for a non-combat, non-worker victim), leash 11, timer 80 and "switch only to a strictly closer attacker" are untouched. The diff only changes the visibility call and the team and kind filter.
- `HomeDefense` is untouched. It reads only `Attack` Grunts and Idle reserves, so a Defend Grunt is invisible to it. The raid pick and the Guard re-pick use Idle only. Each can be delayed by at most 80 ticks plus one think, as predicted.

### Interpretation: "Guard excluded"
Accepted. The card's reason for excluding Guard is that a Defend ending in Idle would make `ThinkOrcs` re-pick it and drain the reserve. That reason applies to the Guard switching its own order. It does not apply to bystanders answering a hit on the Guard. Phaser's `callDefenders(victim, attacker)` is called for every victim, and bystanders respond whoever the victim is, so this reading is closer to Phaser than "a Guard victim calls nobody". Fixture lines 3782-3789 pin it. The wording "excluded as a victim" in the card is ambiguous. Recommend the Architect confirm it in one line when D-090-01 goes to AI-021, since a lone Guard (the AI-021 test scenario) sees no change either way.

### Findings
**F-090-01 (Medium, design/parity, not observed in a run).** `TeamSees` for Orc uses live sight, and `Strike` calls `CallDefenders` after `ApplyHit` has set the victim's `hp` to 0 or less. `Sees` skips dead entities (`InRadius`: `e.hp <= 0`). If a killing blow lands on an Orc unit whose sight is the only Orc sight over the attacker, the Orc side sees nothing and no one responds. The Human side reads the persisted fog from the last tick, which still includes the dead victim's sight, so it does answer a kill. Phaser calls `callDefenders` after the damage, but its `canSee` uses faction fog that still includes the victim. Typical case: a lone Grunt far from the others killed by a Footman. Bystanders at 6-8 cells have sight radius 5 and do not see the attacker. Effect: the Orc side answers less after kills than the Human side. Fixtures cover only non-lethal hits. Proposed follow-up: an evidence fixture (a lethal hit on an Idle Grunt with a bystander at 7 cells). The Architect then rules between accepting this as a recorded deviation and having the check use the victim as an extra viewer, for example `Sees(team, target, victim, ...)`. That changes only `TeamSees`'s caller and is Orc-only. It is not a blocker, because a Human win line that kills Grunts one at a time is the case the AI-021 re-run covers.

**F-090-02 (Low, pre-existing, now reachable by Grunts).** `Walk` ends a blocked `Defend` with `order = "Idle"` and does not clear `work`, `cargo` and `queued` (l.533; only `DefendTick` and `ClearDefend` clear them). Human units already had this. Orc Grunts now reach it too, so an Idle Grunt can carry a stale anchor and expiry. Behaviour is unaffected (the next Defend overwrites all three, and `Attack`, `Raid` and `Guard` do not read them). But the card says "No unit carries leftover `cargo` or `queued` in `Attack`", and the fixtures check this only on the unblocked path. A stale pair on a Grunt that later gets HomeDefense `Attack` would break that assertion, and it also enters the save and the `OrcFields` comparison. Proposed follow-up: clear the three fields at l.533 for Defend, or tolerate this and relax the card line. This is a Simulation change with a possible hash effect on Human fixtures, so route it to the Architect.

**F-090-03 (Low, evidence gap).** The accepted acceptance lines (`AI027_ORC_MILESTONES`, `AI083_PASSIVE`) and the 200-key marker are Coder-reported on a worktree, not re-run by me. I do not expect a difference. No Phaser or Web build was involved.

### Determinism and save
- Iteration is `foreach s.units` in list order (insertion, ids ascending), as before. `TeamSees(1)` is O(units + buildings) per candidate and has no state, so the result does not depend on order.
- `work`, `cargo` and `queued` for Grunts: before this change no Orc Grunt code read or wrote `cargo` or `queued`. `work` is used by `Attack` and `Raid` only, and it is rewritten on every entry to those orders because `HomeDefense`, the wave pick and the Guard pick choose Idle Grunts. So reuse is safe, apart from the stale-field case in F-090-02. The `Attack` responder check in `HomeDefense` reads `work` only for `Attack` units.
- Saves: no schema change. Old saves cannot hold an Orc Defend, and Human Defend is unchanged, so they load as before. `orc_defenders_save_restore` covers restore at +0/+1/+40/+80 (fixture read, not run).

### Mutation spot-check
Mutation B (`TeamSees` team 1 reading `humanVisibility`): confirmed by reading that `VerifyOrcDefendersFogNoLeak` sets a hidden cell (value 1) over the attacker for one arena and compares `OrcFields` of all Orc units against an unmodified run and an all-visible run. The Footman can still strike only if the arena's baseline fog shows the cell, so the mutation would give Defend in run `a` and none in run `b`, and the assertion would fail. The Coder's claim is credible. Mutation A is likewise caught, because the first fixture needs a Human attacker to trigger Orc defenders.

## Checkpoint (2026-12-05) / Game Reviewer
- Assignment: AI-090 review. Status: Done.
- Reviewed: 9190385, 58c225f; FirstMatchSimulation.cs, FirstMatchVisibility.cs, FirstMatchFixtureVerifier.cs (AI-090 block), Phaser `callDefenders`.
- Findings: F-090-01 Medium, F-090-02 Low, F-090-03 Low (evidence). No Blocker or High.
- Not run: Unity, `npm`.
- Next action: the Architect decides F-090-01 (accept as a deviation or add the victim as viewer) and F-090-02, and confirms the Guard reading before the AI-021 re-run. The bundled candidate may proceed to the AI-082 11-run plan once these are recorded.

## Checkpoint 2 (2026-12-05) / Game Coder: follow-up (F-090-02 clear, D-090-02 pin)
- Status: Done (pending delta review).
- `Walk` blocked branch: a Defend order now calls `ClearDefend(u)` and `u.work = 0` before becoming Idle.
- Reading note: through `Step` this branch cannot be reached for Defend, because `DefendTick` and `Next` read the same `DefenseTarget` in the same tick, so `pursuing` is always true there. The clear is therefore a defensive fix with no gameplay change, and `defend_blocked_clears_fields` calls the internal `Walk` by reflection with a Defend unit that has no live attacker and a hostile structure on its goal (Footman at the Great Hall, Grunt at the Town Hall). It also checks that the next think's home-defense `Attack` carries no `cargo` or `queued`.
- New keys: `defend_blocked_clears_fields`, `orc_defenders_lethal_hit_unseen` (bystander 7 cells away that cannot see the Footman stays unchanged on the hit tick and the next; a control bystander 4 cells away defends and pursues). 205 keys green, `passive_raid_defeat_by_4500=1`, exit code 0. No pinned value changed.
- `AI027_ORC_MILESTONES first_gold=52 first_wood=48 first_stone=72 barracks_paid=81 war_barracks_ready=260 reinforcements_done=450 first_raid=1601 hq_attacked=1954 end_tick=3000`, `AI083_PASSIVE end_tick=3742 outcome=Defeat hall_hp_at_3000=620` and both `AI080_STATS` lines are identical with and without the new code. They differ from checkpoint 1 only because of AI-097 (gather ticks) already in base a1c55e4.
- Mutation C (remove the clear): caught by `Footman keeps no defense fields after the blocked path; expected=0; actual=1040`.
- Base a1c55e4; commit cf40679 on `ai090-staging`.

### AI-090 follow-up delta review

Reviewer: Game Reviewer, 2026-12-05. Scope: b68d8de (code and fixtures) and b605442 (doc). Read-only; no Unity run. `git diff --check` is clean.

- Code change: one line in the blocked `Walk` branch, `if (u.order == "Defend") { ClearDefend(u); u.work = 0; }`, placed before the Idle transition. It is correct and only touches Defend units.
- Claim 1, "unreachable through `Step`": confirmed by reading. `DefendTick` returns to Idle without calling `Walk` when `DefenseTarget` is null. When it is non-null, `Walk` calls `Next`, which calls `DefenseTarget` again in the same tick with unchanged state, so `pursuing` is true and the blocked branch's Idle transition is skipped. The clear is therefore a defensive fix with no gameplay effect. A related line, the "at goal" Idle at Walk l.526, also does not clear Defend fields. It needs the unit to stand on its target's cell, which hostile avoidance prevents, so I treat it as unreachable too. Low note, no action.
- Claim 2, "milestones byte-identical": not re-run. By reading, the change cannot alter any `Step` trace, so the claim is credible. The difference from checkpoint 1 (first_gold=52 and so on) is attributed to AI-097 in base a1c55e4. I did not verify that attribution.
- Claim 3, "mutation caught": the reported message `expected=0; actual=1040` matches the fixture setup, since 861 (anchor 13*64+29) + 99 (work) + 80 (queued) = 1040. This confirms the assertion reads the right fields. The mutation run itself was not observed.
- `defend_blocked_clears_fields`: uses reflection on the private `Walk`, which is fragile if renamed or its signature changes, but it fails loudly (null method) and the comment explains why. It covers both teams and the follow-on home-defense `Attack` with no stale `cargo` or `queued`, which closes F-090-02.
- `orc_defenders_lethal_hit_unseen`: the arena is sound. The Grunt bystander at (22,6) is 7 cells from the victim and its sight is 5, so it cannot see the Footman at (23,13). The control at (22,9) is 4 cells away and defends. It pins the F-090-01 behaviour as D-090-02, a recorded deviation, which is the "accept" branch of my proposal. The fixture does not tell whether the Architect approved D-090-02, so the coordinator should confirm it is in the deviation register.
- Remaining gaps: the 205-key marker and exit code 0 are the Coder's report only. The F-090-03 evidence gap stays.

Verdict: Approve. F-090-02 is closed. F-090-01 is closed as a pinned deviation, pending the Architect's D-090-02 entry. No new findings above Low.

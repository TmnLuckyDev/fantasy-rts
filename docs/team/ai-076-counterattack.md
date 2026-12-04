# AI-076 Human counterattack when an ally is hit

Owner: Game Coder. Branch `ai-004-first-unity-match`, base `05d784d`. Worktree `.tmp/ai076-unity-20261205` (Library copied from `.tmp/ai073-unity-20261205`). Unity 6000.6.5f1 batch mode. Scope: `Simulation/FirstMatchSimulation.cs` and an `// AI-076` block in `Editor/FirstMatchFixtureVerifier.cs`. `Runtime/` untouched, no Web build.

## Rule (Phaser `server/match.ts` `callDefenders` / `defendedAgainst`, lines 1630-1655)

- Hook: inside `Strike`, when an Orc hits a Human unit or structure (`CallDefenders`). No tick-order change: the call happens during the existing unit loop; units later in the list act on it in the same tick, earlier ones next tick. Deterministic.
- Fog: the attacker's cell must be Human-visible (`humanVisibility == 2`) at the hit, and within 11 cells of the victim. A hidden attacker calls nobody.
- Responders: Human Footmen that are `Idle` (or already `Defend`) within 8 cells of the victim (9 for a structure, standing in for Phaser's victim radius). Move, Stop, Attack, Advance, Gather, Build are never overridden; workers never respond. The struck unit answers itself if Idle.
- Order: new order string `Defend` (not in old saves). State uses existing `MatchUnit` fields so the save format is unchanged and old saves load: `work` = attacker ID, `cargo` = anchor cell (y*64+x of the victim at the last hit), `queued` = expiry tick. Chase and strike behave like Attack.
- End (Idle where the unit stands, as Phaser): attacker dead, not Human-visible, 80 ticks since the last hit on an ally (each hit refreshes), or the unit or attacker more than 11 cells from the anchor. A responder already on another attacker switches only if the new one is closer.
- Orc side is not changed; AI-068 `HomeDefense` (Orc Idle Grunts, Attack order) is untouched. The two do not interact (different team, different order).

Brief deviation: the brief lists "Stop" as a responder. Unity `Stop` is Phaser `halt` (hold) and Phaser excludes `halt` from `callDefenders`; Stop also never strikes (R17-U06). Stop is therefore not overridden. If Stop should respond, say so; it is a one-word change.

## Fixtures (126 keys: 121 earlier plus 5)

`counterattack_idle_engages` (8 and 9 cell edge for units and for a structure, Stop victim untouched, walk, kill, back to Idle with no leftover state), `counterattack_move_priority` (Move, Stop, Advance, Attack, worker untouched; explicit Move replaces a response), `counterattack_leash_breaks_off` (attacker pulled 13 cells from the anchor while still visible: responder idles and does not chase; 80-tick timer), `counterattack_hidden_attacker_ignored` (stale-fog hit calls nobody, later visible hit does), `counterattack_save_restore` (replay identical and save/restore at ticks 1, 2, 5, 20, 60 equals the 300-tick run).

## Checkpoint 1, 2026-12-05

- Status: Done for the Coder, pending review.
- Check: `FirstMatchFixtureVerifier.RunOpeningEconomy` exit 0, 126 `=1` keys, no `Fixture failed`, no `error CS`. Log `.tmp/ai076-unity-20261205/unity/Logs/c2.log`. Baseline before the change (`base.log`) was green with 121 keys.
- Milestones: `war_barracks_ready=258`, `first_raid=1601`, `reinforcements_done=450` unchanged. `hq_attacked` moved 1905 -> 1954 and `end_tick` 2794 -> not reached by tick 3000 (Town Hall at 620 HP, no outcome).
- Why: in the scripted Orc raid the two idle Footmen now both close on the first Grunt that hits one of them (Defend, up to 80 ticks) instead of striking only in reach. Trace: both Footmen die but one Grunt dies and the other is left at 10 HP, so the Town Hall loses about 30 HP per 40 ticks instead of being razed by 2794. Before the change both Grunts survived longer. This follows Phaser, where an ally hit pulls every idle unit within 8 tiles onto the attacker. No fixture was weakened: `orc_milestones` asserts ordering only and stays green.
- Recommendation: re-run the AI-065 victory lines (Line A continuous recruiting and Line B Grunts-first, plus the lone Footman rush) on the next Runtime candidate. Only Idle Footmen near an attacked ally change behaviour, so lines that move or attack with explicit orders should be unaffected, but idle reserves at the Barracks now chase raiders up to 11 cells.
- Next action: Playtester replay of the scenario "two Footmen idle near the Barracks, let the 1601 raid arrive" after a Runtime candidate includes this commit.

## AI-076 Review

Reviewer: Game Reviewer (Sonnet), 2026-12-05. Scope: commit 6537bcc (`Simulation/FirstMatchSimulation.cs`, verifier block), against Phaser `src/server/match.ts` 1630-1655 and the call at 1977.

### Findings

- **F-076-01 (Medium, observed by code reading): the save-field reuse leaks into the HUD.** `Runtime/FirstMatchRuntime.cs:393` prints `CARRY <cargo>` whenever `unit.cargo > 0`. A Footman in `Defend` has `cargo` = anchor cell (y*64+x, up to 4095), so the selection panel shows "Defend · CARRY 1234". `Issue` (Move, Stop, Attack, Advance, group Move/Retreat, lines 45-58 and 195) resets `work` but never `cargo` or `queued`, so a Footman whose response is overridden by the player keeps the stale anchor and shows "Move · CARRY n" until it is next idle-completed. The sim itself is safe: the other reads of `cargo` (lines 358-366, 857) are Gather-only and workers cannot be Defend. `queued` is read only for Buildings and the Town Hall. No economy or production path misreads it. Follow-up: Coder clears `cargo`/`queued` on every explicit order (or the HUD gates CARRY on workers), plus a fixture that issues Move over a Defend unit and asserts cargo=0.
- **F-076-02 (Low, evidence gap): no fixture covers an explicit order replacing a Defend unit and then continuing.** The `move_priority` fixture asserts the Move replaces the response, but not that `cargo`/`queued` are clean afterwards (see F-076-01). A restored save with a stale anchor on a Move unit is harmless today but unverified.
- **F-076-03 (Low, design question): Advance is excluded; Phaser does not exclude it.** Phaser `callDefenders` skips only `move`, `halt`, `board` and (non-victim) `attack`. Phaser `advance` units (and units with other orders that carry damage) do get a `defense` overlay and fall back to it. Unity never overrides Advance. This was the brief's stated rule ("never overridden"), so it is a pre-approved choice, but it should be recorded as a deviation. Effect: attack-moving Footmen that are struck do not turn on a visible attacker outside their Advance scan, which is conservative.
- **F-076-04 (Low, accepted approximation): structure radius.** Phaser radius is 8 tiles plus the victim's pixel radius (Footman ~0.3 tile, structures 0.8-0.9 tile for Barracks/Farm/Town Hall). Unity uses 8 for units and workers and 9 for every structure. The Town Hall (radius 30 px = 0.9) is slightly over-covered at 9, and an 8.3-tile Phaser edge for a Footman victim is rounded down to 8. Discrete outcomes at the cell edge can differ by at most one cell. Documented by the Coder as a stand-in; acceptable, record it.
- **F-076-05 (Info): milestone shift is plausible, not a bug.** Phaser radius, 80-tick refresh, leash 11 and "closer attacker wins" are all reproduced (constants 8/11/4*20 match `match.ts:31-33`; Unity DefenseTicks 80 assumes TICK_HZ 20, matching the doc). In the scripted raid the two idle Footmen now converge on the first hitting Grunt, which is the Phaser rule; the raid stops razing the Town Hall by 3000. The change affects only Idle Footmen within 8-9 cells of an attacked ally. Risk is balance, not correctness: AI-065 Line A/B and the lone-Footman rush need a replay on the next Runtime candidate (Coder already recommends this). `orc_milestones` asserts ordering only, so the missing Defeat is not covered by any fixture; I did not weaken or change any.

### Checked and found correct

1. Phaser parity: radius, leash (11, both unit and attacker against the anchor), 80-tick refresh on repeat hits (anchor also refreshed, as Phaser), switch only when the new attacker is strictly closer (`<=` keeps the current one, same as Phaser), workers never respond (workers have damage 0 in Phaser; Unity `IsCombat` excludes them, and Gather/Build orders are never Idle/Defend). Stop is `halt` in Phaser and is excluded, so the Coder's deviation from the brief is correct. A victim with an Attack order keeps it (Phaser lets the victim respond only through its own attack order logic).
2. Fog: `humanVisibility == 2` at the attacker cell is required at the hit and on every tick in `DefenseTarget`; a hidden attacker calls nobody and ends an existing response. Equivalent to Phaser `canSee(victim.faction, attacker)`.
3. Determinism: responders iterate `s.units` in list order, no hashing or randomness; the tie-break is the stable distance compare. Units later in the list act the same tick, earlier ones next tick; Phaser spatial-grid order differs but is also deterministic and is not a discrete-outcome rule. Save/restore fixture at ticks 1, 2, 5, 20, 60 covers continuation.
4. Save safety: the reused fields have no other readers on Footmen apart from F-076-01. Old saves contain no `Defend`, so they load unchanged; no unit-field validation exists in `MatchSaveStore` that could reject it. A save written by this build containing `Defend` opens in an older build as an unknown order string, which falls through the order chain as inert (forward compatibility only, not required). Target death/removal: `DefenseTarget` returns null for a missing or dead attacker, `DefendTick` clears all three fields and reverts to Idle in place.
5. Explicit orders: only `Idle`/`Defend` units are retargeted; Move, Stop, Attack, Advance, Gather, Build are untouched. Explicit orders replace Defend through `Issue`.
6. Terminal-path edge: the Idle fallback at the blocked-path branch (line ~436) clears `order` without clearing the three fields, but it is only reached while pursuing (`DefenseTarget` non-null), so it is unreachable for Defend in practice.

### Mutation check (item 7)

- Scratch worktree `.tmp/ai076r-unity-20261205` created from 6537bcc, Library copied from `.tmp/ai076-unity-20261205/unity/Library`. Change: the `if (a.team == 1 && b.team == 0) CallDefenders(s, b, a);` line in `Strike` replaced with a comment. Nothing committed.
- `FirstMatchFixtureVerifier.RunOpeningEconomy`, Unity 6000.6.5f1, batch mode, exit code 1. Log `.tmp/ai076r-unity-20261205/mut.log`: `Fixture failed: #52 within 8 cells responds; expected=Defend; actual=Idle` at `VerifyCounterattackIdleEngages` (verifier line 2348). The counterattack fixtures therefore detect the removal. The verifier stops at the first failure, so the other four counterattack fixtures were not individually shown to fail; the first-failure result is enough to show the hook is covered. I did not re-run the unmutated baseline; the Coder's log `c2.log` (126 keys, exit 0) is the green evidence and I did not re-verify it.

### Release impact

None blocking. F-076-01 is a visible HUD defect on a selected Footman after the first hit on the next Runtime candidate; fix before the Playtester replay.

## Checkpoint (AI-076 Review, 2026-12-05)

- Status: Review done. 0 Blocker/High, 1 Medium (F-076-01), 3 Low, 1 Info.
- Verified: code diff and Phaser 1630-1655/1977 read; mutation run exit 1 with the expected fixture failure.
- Not verified: unmutated re-run, other four counterattack fixtures under mutation, AI-065 lines under the new rule, Runtime behaviour on device.
- Next action: Coder clears `cargo`/`queued` on explicit orders (or HUD gates CARRY on workers) with a fixture; Architect records F-076-03/04 as accepted deviations; Playtester replays the AI-065 lines.

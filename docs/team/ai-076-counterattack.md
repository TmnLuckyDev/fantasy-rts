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

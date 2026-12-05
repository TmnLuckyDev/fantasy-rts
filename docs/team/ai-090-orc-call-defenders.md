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

# AI-027 Orc AI economy, home guard and first wave (KA-03)

Owner: Game Coder. Branch `ai-004-first-unity-match`, base `3b24df6`. Staging worktree `.tmp/ai027-unity-20261204` (Library copied from `.tmp/ai064-unity-20261204`). Unity 6000.6.5f1 batch mode, Windows 10.0.19045. Scope: `Simulation/*.cs` and an `// AI-027` block in `Editor/FirstMatchFixtureVerifier.cs`. `Runtime/` untouched (AI-033). No Web build.

## Gap list (Unity at `3b24df6` against KA-03, AI-009 "Orc opponent" and Phaser `src/server/computer.ts`)

| # | Gap | Fix |
| --- | --- | --- |
| G1 | The Orc's `CanTarget` ignored fog (`team != 0` always true). KA-03 requires decisions from own sight. The visible leak: a raider past the last waypoint targeted the Human HQ even when not seen. | New `FirstMatchSimulation.CanSee` and `FirstMatchVisibility.Sees`: an Orc sees a target only inside the vision radius (Hall 6, Barracks/Farm 4, others 5) of a live Orc entity this step. Pure function of state, so no new `MatchState` field and no save change. Human path unchanged. Raiders now hold at the last waypoint when the HQ is not visible. |
| G2 | Builder #10 dying left the War Barracks foundation unbuilt forever. | Think reassigns the lowest-ID surviving worker (`#10` first) whenever a `Building` Orc structure has no builder. |
| G3 | A blocked build site was paid for and built anyway. | No payment and no foundation while (26,9) is occupied; retried at the next think. |
| G4 | If guard #11 died, nobody guarded. | Guard is the unit with order `Guard`. When none lives, the lowest-ID idle Grunt takes the post. |
| G5 | Raiders were sent one by one. AI-009: two together, and a new wave only after both previous raiders died and two reserves are ready. | At or after tick 1600, with no `Raid` unit alive, the two lowest-ID idle Grunts leave together; a single reserve waits. |
| G6 | Queueing ignored population capacity. | Queue requires `used + reserved + 1 <= PopulationLimit(team 1)`. |

Already matching, unchanged: think at tick 0 and every 20 ticks before the tick advances, worker roles #8/#9/#10, War Barracks 90 wood and 45 stone, Grunt 75 gold, grunts living plus queued capped at 3, waypoints (24,13) (19,13) (14,13) (9,13), 3 tile acquire radius with lower-ID ties, loss replacement through the same economy. Phaser's `computer.ts` differs in structure; AI-009 is the binding spec.

Not done: wave-2 and later raiders walk from the barracks (same route, `work=0`). A substitute builder returns to its own resource, not stone. The runtime must be checked once for "raid visible in the normal match" (KA-03 hand-in): needs the next Runtime candidate.

## Orc milestones (full unattended run, ticks)

`AI027_ORC_MILESTONES first_gold=54 first_wood=54 first_stone=70 barracks_paid=81 war_barracks_ready=258 reinforcements_done=450 first_raid=1601 hq_attacked=1905 end_tick=2794 outcome=Defeat`. The AI-036 milestones `war_barracks_ready=258 first_raid=1601 end_tick=2794` are unchanged, so no tick order or cadence changed and no escalation was needed.

## Fixture keys (appended to the marker, 64 earlier keys kept)

| Key | What `Step` proves |
| --- | --- |
| `orc_builder_replace` | Builder #10 killed after the foundation starts: #8 finishes the War Barracks and returns to Gather. |
| `orc_site_retry` | Occupied site: nothing paid at ticks 0 and 20; freed site is built and paid once at the next think. |
| `orc_guard_replace` | Guard is #11; when a raid is out and the guard is gone the lowest-ID idle Grunt becomes guard. |
| `orc_wave_pair` | No raider before 1600; two reserves leave together at the 1600 think; a new pair leaves only after both raiders died; one reserve stays; save/restore at 1599/1600/1601 equals the straight run to 1720. |
| `orc_fog_hold` | Visibility radius edge (5 seen, 6 not); a hidden Human unit at another cell and a hidden HQ at another cell give identical raider traces; raider holds at the last waypoint with the HQ out of sight and attacks it when in sight. |
| `orc_milestones` | Deliveries of all three resources, paid barracks, 3 Grunts before raid, one guard at raid, HQ attacked after the raid starts. |
| `orc_wave_save_restore` | See `orc_wave_pair`. |

## Checkpoint 1, 2026-12-04, implemented and green

- Status: Done for the Coder, pending review. Files: `unity/Assets/AshAndIron/Simulation/FirstMatchSimulation.cs`, `FirstMatchVisibility.cs`, `unity/Assets/AshAndIron/Editor/FirstMatchFixtureVerifier.cs`, this report.
- Check: `FirstMatchFixtureVerifier.RunOpeningEconomy`, exit 0, marker with 64 earlier keys plus 7 AI-027 keys, `Exiting batchmode successfully now!`, no `Fixture failed`, no `error CS`. Log `.tmp/ai027-unity-20261204/unity/Logs/ai027-fixtures.log`.
- Next action: the next Runtime candidate (AI-033 base) includes this; the Playtester confirms the raid is visible in the normal match.

## Checkpoint 2, 2026-12-04, review follow-up (fixtures only)

- R17-A27-01: new `VerifyOrcPopulationCap`, key `orc_pop_cap`. With used 10, or used 9 plus 1 reserved, no gold is paid and nothing is queued; with used 9 one Grunt is paid, reserved and queued. Reverting the clause at `FirstMatchSimulation.cs:307` makes the first case pay 75 and fail (traced by source, not executed).
- R17-A27-02: `VerifyOrcBuilderReplacement` kills #10 through a real `Step` (no think due), asserts that the first think at tick 20 gives #8 `Build` on the site while #9 stays `Gather`, and that the set of builders seen until completion is exactly `{8}`.
- R17-A27-03: a hidden unit inside the 3-tile radius cannot exist (Orc sight 5 covers it), so the hold case now asserts the full 80-tick trace stays at (14,13) instead of only tick 1.
- R17-A27-04 note: `Occupied(26,9)` reads hidden Human units. (26,9) is always inside Great Hall sight, so it leaks nothing today. If the site or Hall moves, route the check through `CanSee`.
- Check: staging at `5b723bf` plus these edits, `RunOpeningEconomy` exit 0, 72 keys (71 + `orc_pop_cap`), `AI036_ORC_MILESTONES war_barracks_ready=258 first_raid=1601 end_tick=2794` and `AI027_ORC_MILESTONES` unchanged, no `Fixture failed`, no `error CS`. Log `.tmp/ai027-unity-20261204/unity/Logs/ai027-followup.log`. No rule files changed.

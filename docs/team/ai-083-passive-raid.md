# AI-083 Passive raid fixture and F-076-01

Owner: Game Coder. Simulation and Editor only. Environment: worktree `.tmp/ai083-unity-20261205` from `5422519`, Unity 6000.6.5f1 batch `RunOpeningEconomy`, exit 0, no Web build.

## Checkpoint 2026-12-05

Status: Done (fixtures green).

1. `passive_raid_defeat_by_4500` (`VerifyPassiveRaidDefeat`): `NewMatch`, no orders, `Step` until outcome or tick 4500. Result: `AI083_PASSIVE end_tick=3742 outcome=Defeat hall_hp_at_3000=620`. Defeat at 3742 is inside the ruling limit of 4500 (estimate was 3800-3900). No gameplay rule changed; no Architect decision needed.
2. F-076-01 (`defend_fields_cleared_on_order`, `VerifyDefendFieldsCleared`): `ClearDefend(u)` clears `cargo` (anchor) and `queued` (expiry) when an explicit order replaces `Defend`. Called in `Issue` (Stop, Attack, Move, Advance) and in the `IssueGroup` Move/Advance/Retreat loop. Worker Gather cargo and Repair `cooldown`/`work` are untouched (guarded by `order == "Defend"`). Fixture covers Move, Advance, Stop, Attack, group Move, Retreat, and asserts a Peasant keeps `cargo=30` over a Move. The Runtime CARRY label gate stays with AI-078.
3. Baseline milestones unchanged: `war_barracks_ready=258 first_raid=1601 hq_attacked=1954`. Marker has 153 keys, all `=1`, including both new keys.

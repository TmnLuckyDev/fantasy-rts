# Codex card gather

## 2026-12-30 · AI-553 · Batch 7 gathered

Codex integrated the completed branch tips into `codex/gathered` in `.tmp/codex-ai-425`. The integration and offline checks are complete. The coordinator owns the Unity gates.

| Order | Source tip | Gather commit |
| --- | --- | --- |
| `c/ai-526-mission-one` | `7d0c7c93` | `8cfee2d8` was already integrated |
| `c/ai-542-mission-three` | `640440ab` | `b3ae4e0f` |
| `c/ai-541-campaign-props` | `1bde14e9` | `4e1de048` |
| `c/ai-537-talk-scenes` | `b204a11d` | `869bb044` |
| `c/ai-524-campaign-page` | `7ac139fb` | `38f77af9` |
| `c/ai-535-rank2` | `925e6647` | `eaa271d1` |
| `c/ai-515-room-hero` | `d5dc3638` | `c6b09a0d` |
| Main batch 6 baseline | `2c340e65` | `54c44d52` |

**Conflict resolutions**

- AI-542 added Mission03 after Mission01 and Mission02, kept AI-526's script actions and retained the campaign start difficulty parameter. AI-542, AI-537, AI-524, AI-535 and AI-515 each added their fixture registration alongside the existing `Timed(...)` calls.
- AI-537 kept AI-541's newer paired atlas and manifest, restored the cart prop identifier and combined scene drawing with CSS-scaled text. AI-524 kept both campaign navigation and the closing-talk hold before the result page.
- AI-535 combined the skill row layout with the mission HUD and kept the scripted-enemy guard before the computer learns rank 2. AI-515 kept room version `b7-1`, the room roll reset, redacted room logging, and hero-picker priority alongside campaign navigation.
- The local `main` ref pointed to `d2362d48`. The merge used the explicitly requested `2c340e65` and retained the existing team backlog and checkpoint files per the card.

**Campaign joints**

1. The campaign page launches the three real missions in order through `FirstMatchCampaign.Start`, which supplies prior hero XP and learned skills, selected kit and difficulty. The developer talk missions are registered separately and absent from the player list.
2. The outcome tick calls `Save` and records the campaign result before the result screen can appear. `CampaignEndVisible` waits for closing dialogue. The mission 3 probe confirmed a stored victory while the closing talk was pending. The revised campaign page fixture covers this sequence for the Unity run.
3. The campaign record stores both the learned skill ID and its rank 2 ID. A restricted mission kit or level cap preserves the carried entries in the record. The probe restored rank 2 and carried XP into mission 3 and verified rank 2 after reloading the victory record using a .NET JSON stand-in.
4. The probe found the opening talk queued in missions 1, 2 and 3. All three have closing `Talk` triggers. The merge corrected the developer mission and talk fixture calls to pass difficulty by name.
5. The 80×48 Millbrook map already contains 34 placements from the AI-541 atlas, including the bell, pen, shrine, cart and camps. The map is byte-identical to AI-526 after line-ending normalization. The old 56×36 patch supplied the placement reference.

**Checks**

- Every new merge passed the marker scan in `unity`, `src` and `docs`, and the `uncalled.py` scan reported only `VerifyAi095UnknownKindFallback`. Coordinator `qc.sh` passed with output redirected into the worktree and a compile-only projection for the stale `WKeep` and `WorldUnit.Seen` fields. The real generated schema still requires Unity. All 14 new metadata GUIDs are unique and 32 hexadecimal characters long.
- Windows and .NET SDK 5.0.401. Determinism lint passed for 57 simulation files. The Ash & Iron runtime and focused campaign, talk, mission-three and room-hero fixture sources compiled across separate assemblies against Unity 6000.6.5f1 references. That fixture compile used stand-ins for the shared assertion and layout helpers.
- MissionLab passed 12/12 for each mission on Easy, Normal and Hard with the good scripted player (108/108). Mission core, enemy and all three mission fixtures passed, including the mission-three save/resume check. All 96 offline replay summaries repeated byte-for-byte. The 90 existing summaries also matched the previous gather, with six new rank 2 scripts.

**Coordinator Unity gates.** Regenerate the Quantum schema in Unity 6000.6.5f1, run `FirstMatchFixtureVerifier.RunOpeningEconomy` and compare the pins, then run Quantum parity and checksum checks. In a phone-sized WebGL build, start all three missions, close and reopen during a closing talk, verify progress and rank 2, inspect Millbrook scenery, and exercise two-client PvP ready, rematch and rejoin with `b7-1`. Human mission pacing and actual browser persistence remain unverified.

**Exact next action.** Regenerate the Quantum schema for `codex/gathered` in Unity 6000.6.5f1.

**2026-12-30 · Gathered on `codex/gathered`.** Codex owns this gather. The finished queue through AI-545 is integrated. The latest mission-one tip is `7d0c7c93`. Room version is `b7-1`.

| Source, newest gather commit first | Source tip | Gather commit |
| --- | --- | --- |
| `codex/ai-545-mission-two` | `96951ec1` | `d1da7826` |
| `codex/ai-544-gull-narrows` | `a3c978e2` | `9949fc03` |
| `codex/ai-543-hales-delve` | `2180adc4` | `0e265bb5` |
| `c/ai-526-mission-one` update | `7d0c7c93` | `8cfee2d8` |
| `codex/ai-536-review30-fixes` | `79181bea` | `4b7edd0c` |
| `codex/ai-532-reedmarsh` | `7aca1af7` | `6e5996ef` |
| `codex/review-30` (report file only) | `0cb9c566` | `672b72a9` |
| `codex/ai-518-hero-at-sea` | `416e932a` | `9310b209` |
| `codex/ai-142-edge-scroll` | `02efa69c` | `d3b0c789` |
| `codex/ai-529-mission-enemy` | `d2c05db1` | Already in starting base `937a5e00` |

**Conflicts.** AI-518, AI-536 and AI-545 kept both sets of fixture registrations in `Timed(...)` form, including the shared scout timing input. AI-536 also kept the campaign economy guard and applied CSS scaling to the idle-worker button. Both missions are in `FirstMatchMissions.All`. `5af02c1a` documented the fixed prop identifiers for determinism lint.

**Checks.** Windows, .NET SDK 5.0.401. Each merge passed the conflict-marker scan, the uncalled-fixture check (only `VerifyAi095UnknownKindFallback`) and the coordinator Quantum compile project with its output redirected into the worktree. The first compile found stale generated `WKeep` and passed with the AI-526 worktree's schema snapshot. AI-536 onward additionally used a compile-only projection of the QTN `WorldUnit.Seen` field. Ten new meta GUIDs passed length and uniqueness checks. Determinism lint passed on 55 files using a local .NET 5 project. Reedmarsh's route check passed.

**Mission and replay evidence.** The Silent Bell and Eyes in the Reeds each won 12/12 per difficulty with the good scripted player (72/72 total). Mission core, enemy and both mission fixtures passed, including save/resume. All 90 offline replays matched on repeat. Against `7d0c7c93`, 89 summaries matched and `p1-walls-unseen` first differed at tick 1600 in fog after the wall-routing changes. The same 11 archived expectations differed on the base and gathered builds.

**Unity gates pending.** In Unity 6000.6.5f1, regenerate the real Quantum schema, run the full Editor fixture and pin comparison, verify Quantum parity and replay checksums, and run WebGL phone-sized campaign and PvP checks. Human mission pacing is unverified.

**Exact next action.** Regenerate the Quantum schema for `codex/gathered` in Unity 6000.6.5f1.

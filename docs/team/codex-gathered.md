# Codex card gather

## 2026-12-31 · AI-553 · Gathered and verified offline

| Finished source, newest integration first | Source tip | Gather commit |
| --- | --- | --- |
| `codex/ai-573-keepsake-proposal` | `99b48999` | `30949e22` |
| `codex/ai-585-campaign-acceptance` | `aeaac4bf` | `9a37d3b3` |
| `codex/ai-561-campaign-layout-sweep` | `18d779ed` | `d87e8726` |
| `codex/ai-552-campaign-curve` | `9330416b` | `d72af91c` |
| `codex/ai-568-random-players-mission` | `7dc6bf14` | `a07b1312` |

Both required bases were already ancestors, `int/batch7` at `d8a8271f` and `c/ai-526-mission-one` at `7d0c7c93`. Earlier source tips and merge commits are recorded in this report at `a3b6e25f` and `e645c386`. The review-30, AI-556 and AI-551 report files match their source versions exactly. AI-573 entered the finished queue during verification. Its branch contains only the proposal report, imported at `2db7a9f6`.

**Integration.** Git reported no text conflicts. AI-561 left a stale font reset in the picker, which was removed so labels fit inside fixed touch targets. Dialogue geometry moved into the HUD source in `0e82c4a8`, restoring MissionLab compilation without Unity types in the dialogue cursor. AI-585 keeps the wagon event and skips Bess's lines after she dies. The fixture list uses `Timed(...)`, the registry runs Mission01 through Mission08, and the room version is `b7-2`.

**Offline checks.** Each new merge passed the marker scan and coordinator `qc.sh` with worktree-local output, and `uncalled.py` listed only `VerifyAi095UnknownKindFallback`. Focused Runtime/Editor and tool builds passed on Windows with .NET SDK 5.0.401 and Unity 6000.6.5f1 assembly references. Determinism lint passed on 62 files. LayoutLab made 3,936,576 calls with zero geometry failures. Three calls reached 1 ms and none repeated at that threshold. All 97 replay pairs matched byte-for-byte and matched the prior gather. The same 11 archived expectations differ. Logs are in `.tmp/gather-round5`.

**Campaign.** MissionLab passed all 11 keys. Good scripted players won in all 24 mission/difficulty combinations, 214/222 overall. Hard results were 10/12 in Mission 01, 11/12 in Mission 04 and 7/12 in Mission 06. Missions 07 and 08 each won their single run per difficulty. Continuous campaign progression passed on all three difficulties with all 24 hashes matching AI-585's final run. In a separate 12-seed good-player sweep per difficulty, all eight chapters were completed in 12/12 Easy, 12/12 Normal and 11/12 Hard campaigns. Hard seed 12 lost Mission 06 on all three attempts. AI-585 still records partial evacuation credit in Mission 06 and Hard timeouts in Missions 05 and 08 for the new-player profile.

**Unity handoff.** The coordinator runs the Quantum schema regeneration, opening economy fixture and pinned hash, parity and replay checksum gates. In portrait WebGL, verify briefing and PLAY, touch hit areas and safe areas, cutscene and save/resume behavior, retry and stars, crossing and finale, and device tick cost. Run the two-client custom-kit handshake and hero buy-back on `b7-2`. Full campaign release acceptance remains open.

**Exact next action.** Regenerate the Quantum schema for `codex/gathered` in Unity 6000.6.5f1.

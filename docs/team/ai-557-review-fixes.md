# AI-557 Campaign review fixes

Status: Implemented on `codex/ai-557-campaign-review-fixes`, based on local `int/batch7` at `d8a8271f`. Owner: Codex. Reviewed AI-556 and read the unfinished Batch 7 fixture log. The local AI-551 review branch and report were unavailable at handoff.

## Fixed

| Commit | Fault and change |
| --- | --- |
| `a6a6ce51` | Bind the fixture's `IsHud` reflection calls to the `Vector2` or `Vector2, bool` signature. |
| `799b4bdc` | Preserve a recoverable victory if recording campaign progress fails. The result retries the record write and clears the mission slot only after success. The page fixture injects a failed write and reloads the pending win. |
| `79ecc573` | Continue to the next playable, unlocked mission across missing numbered slots. The page fixture covers Mission 3 to Mission 5. |
| `9d91e807` | Save an active campaign on WebGL's hidden-page event and on application quit. |
| `e75e84ed` | Keep the finale's side-gate approach unexplored when Gorak gives timed advice. Visiting the cleared shrine still reveals the route, including after the advice. |
| `b9d27780` | Give the campaign goal opener a 48 CSS px minimum hit height. |
| `4ba01923` | Let the guest acknowledge a revised race or hero kit offer until start. Once start is published, the current pair must match both the guest acknowledgement and the host's published agreement. |
| `d9ae83fd` | In The Empty Camp, resolve defeat if the Hall has fallen, the chest is unread, Aldren is gone, no worker is alive or queued, and the bank plus training refunds cannot fund a Peasant. |
| `9d54613c` | Keep the recorded skill set on a replay that drops a previously learned skill or rank. Eligible replays still keep a better XP total and can improve the skill set by retaining all of it and learning more. |
| `88ace422` | Save the first unread mission dialogue line. The line can repeat from its first page on resume. Older saves start at the earliest line because they have no recorded cursor. |

Changed areas are campaign runtime and persistence, mission rules and data, the online room driver, and editor fixtures. The report is the only documentation file changed. No expected hashes were changed.

## Default match JSON and play

The only new field in the plain match JSON is `units[].seen` (the `MatchUnit` field also applies to `buildings[]` when populated). It stores which fogged seats have seen a structure. At default start, unit IDs 1 through 11 each serialize `,"seen":0`. Eleven nine-character members account for the entire 4,423 to 4,522 difference in the fixture's legacy JSON shape. The campaign-only `mission` block and its dialogue cursor are absent from this JSON.

The .NET 5 comparison ran the fixture's passive, opening, Hall queue, and mixed-troop scripts at `83a220c5`, `d8a8271f`, and the AI-557 head. Removing only `seen` in addition to the fixture's existing legacy normalization restored the 4,423-character start and all four existing trace pins: `928b6e378b0815d8`, `6f30f42b76a0adb7`, `fbe42d0e7833b3a9`, and `bb79537edde6c4e0`. All 18,004 per-tick hashes matched across the three revisions. For those scripts the hash change was serialization only. The comparison does not establish parity for other match scripts that exercise structure discovery. The local harness and tick traces are under `.tmp/ai-557-verify` in the assigned worktree.

## Evidence and remaining checks

- The Windows .NET 5 smoke harness passed Mission 5 stranded and queued-worker recovery, the finale's timed and scouted gate states, the unread arrest burst after serialization, a failed record write followed by a successful reload and retry, and rank 2 carry through a replay.
- The prescribed Quantum compile check reported nine errors because its fallback generated types lack `WorldUnit.Seen` and `_globals_.WKeep`. Both fields are already declared in the Batch 7 schema. The late-offer fix still needs a live two-seat test.
- The briefing hang was already fixed in the reviewed base. The AI-551 review remains unread because its branch and report were absent. Unity 6000.6.5f1 editor fixtures, WebGL page close and resume, and live Photon remain unverified. Local quota data was unavailable.

Next action: Run `RunOpeningEconomy` in Unity 6000.6.5f1 on this branch with freshly generated Quantum code and check the existing trace pins.

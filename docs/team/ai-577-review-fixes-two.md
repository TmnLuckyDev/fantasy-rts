# AI-577 Review fixes

**Status** Repairs committed. Unity verification pending. Owner Codex. Both source reviews were available (AI-575 `6155c802`, AI-576 `bacb31cb`). Base `ai-004-first-unity-match` at `1f8d208e`, including AI-590.

| Finding | Repair and commit |
| --- | --- |
| Old and new clients shared a room version across a Quantum frame schema change | `b459f316` sets the room version to `b7-3`. |
| Start and rejoin accepted mismatched rules, and premature rematch commits could take effect | `43ff85dd` checks the agreed Quantum world options, including bank, cap and navigation. `f5c558ae` waits for a verified local result. |
| A late start could leave a guest stuck in the lobby after NOT READY | `adfc356b` explicitly leaves on the guest when a conflicting start marker arrives, so the opening host can exit as soon as the peer leaves. |
| Placement disclosed an unobserved structure in explored fog | `c9d1abba` shares the navigation observation rule. Unknown obstructions use the generic refusal. |
| Restart confirmation survived Menu closure, and hidden objectives captured land taps | `c82ee743` clears the confirmation on close. `ee76fd99` releases the objective list's input when a message takes its place. |
| Victory could trap the player when progress could not save | `7edb7aab` shows the retry state and allows Campaign or Escape to exit while retaining the resumable result. |
| Group and IDLE selection left SELECT on, and the attack arrow rim could miss | `4b7de117` ends SELECT on success. `e36573b5` covers the pulsing rim with the hit area and freezes the pulse in Calm. |
| Online errors clipped, and Resume replaced recovery details | `2f7691f1` fits errors into the panel's heading or info box. `d29ace96` preserves restore details and uses the visible MAIN MENU label in the lobby flow. |
| A layout change could skip or repeat dialogue on resume | `ac4f9a58` saves the unread character offset for both dialogue types. Older saves with only a page index replay the current line from its start. |

**Open decisions.** PICK FOR ME in Standard-only rematches still rerolls. AI-459 and AI-515 describe different expectations, so the user must choose. Quantum's replicated frame still contains both seats' state. Concealing it from modified clients requires an online architecture decision. The placement fix covers the normal player's feedback.

**Measured on Windows.** The 211-source Roslyn type check passed with Unity 6000.6.5f1 references under Editor and WebGL defines, including all 38 runtime partial files with no duplicate-member errors. The coordinator's Quantum check found older generated code in this worktree. A workspace-local copy of the compile check passed with current generated references from AI-270 (0 errors, 6 warnings). The guarded .NET 5 smoke check passed old-room rejection, bank/cap/navigation mismatch rejection and dialogue reflow. Source-text fixture review and `git diff --check` passed. No expected hash files changed. The six combat/movement replays for Ashford, First Land and Pinewatch issue only unit orders, so the placement refusal change has no path into those pins. No new checksum movement was measured. The 14 changed samples in each trace reported by both reviews predate this card and came from the structure visibility and worker passage updates (`d8a8271f`, `e6e2a1c6`).

**Unity gate and next action.** The coordinator runs the Unity 6000.6.5f1 WebGL gate on this branch, beginning with guest NOT READY during host start. Record both phases and verified checksums, rejection of the old room version, rollback and warm/cold rejoin, rematch after verified victory, and the placement refusal before and after scouting. Include a portrait pass at 320×568 and 412×915 in both text sizes for the repaired HUD and save paths, including sliding lower taps, group swipe-add, release-only wall placement and top-row messages.

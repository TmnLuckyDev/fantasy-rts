# AI-593 · Multiple campaigns

**Status** · Implementation and headless checks passed. Unity acceptance is pending. Codex owns AI-593 on `codex/ai-593-many-campaigns`, based on `38d80b02`. No prerequisite assignment.

**Changes** · The campaign registry owns chapter order, races, hero and kit data, page copy and tints, prior-choice rules, keepsakes and map prefixes. Progress, difficulty and resumable missions use separate campaign slots. Human keeps its original keys and `c1-01` to `c1-08` IDs. Unknown records are retained, and unavailable mission saves are preserved before slot replacement. The menu opens the original mission list directly when only one campaign is playable. Human is the only shipped campaign. The second campaign is defined in the Editor fixture and included in MissionLab. The builder guide documents how to add an entry.

**Measured** · MissionLab Release on Windows with .NET SDK 5.0.401 passed `many_campaigns=1`, the three opening mission fixtures and `campaign_row=1`. The two-chapter Orc fixture checked order, unlocking, victory, defeat, save and reload, XP and learned skills, a keepsake, an earlier choice, Great Hall buyback and unknown save preservation. Human progress and the active mission save matched byte for byte before and after the Orc fixture. All 24 Human campaign result hashes matched the recorded b12 gate. Runtime and Editor compiled separately with zero errors using Unity 6000.6.5f1 references. Determinism lint passed for 63 files. The source-literal and new meta GUID checks passed.

**Unity acceptance** · Verify the full gate hashes and `many_campaigns=1`, real WebGL PlayerPrefs resume from a legacy Human save, and the same Human menu taps and layout. The Editor-only chooser fixture checks 320×568 bounds in both text sizes. Rendering and touch still need a portrait check with the fixture campaign installed.

**Exact next action** · Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on `codex/ai-593-many-campaigns`.

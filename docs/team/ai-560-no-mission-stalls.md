# AI-560 | No mission can stall

**Status** Offline implementation in `39675565` and `c770d639` on `codex/ai-560-no-mission-stalls`. Codex owns the card. The branch starts at `codex/gathered` (`17384a3f`), which includes `int/batch7`. The coordinator owns Unity acceptance.

**What was wrong** Mission 3 could stay active with no force and no working economy. Mission 5 could stay open after the Great Hall fell even with surviving soldiers, because opening the chest requires Aldren and the player could no longer bring him back. Mission 7 waited out its deadline after the same loss of recovery options. Mission 8 already ended these runs and gave the campaign's standard defeat dialogue.

**What changed** The shared mission-core check accounts for living units and passengers, paid queues and refunds, recruitment limits and Mission 5's ability to fund Aldren through ordered gathering. The campaign defeat screen adds a short reason below the existing dialogue. Mission 4's Hall can still win by holding until dawn, and authored ending sequences retain priority. Mission revisions and save layouts are preserved.

**Measured** Windows, .NET SDK 5.0.401, Release. MissionLab `--stall-search 25` ran 600 seeded scenarios per build across Missions 1–8 and Easy, Normal and Hard. It varied orders and the timing of unit losses, queued recovery, loss of a required hero and depleted gold. The focused recovery fixture reproduces Mission 5 with the chest objective active and Aldren permanently lost, then verifies that losing him after he reads the chest still lets the closing sequence finish. It also checks that a paid replacement worker arrives. The focused Hard Mission 4 driver won 12/12 before and after the fix. The full campaign fixture returned `MISSION_OK` with 11 keys and 218/222 scripted victories, matching the gathered baseline. Runtime and focused Editor fixtures compiled as separate assemblies with zero errors.

**Hashes** Expected hashes received no edits. All 108,009 skirmish samples matched. Of 600 seeded mission hashes, 105 moved across all three difficulties. Mission 3 and 7 each had 15 total-loss runs end earlier. Mission 5 had 45 runs end when Aldren could no longer be bought back after total loss, last-worker loss or gold exhaustion. Mission 8 had 30 defeats at their original ticks with a new reason code. See `.tmp/ai560/before.txt` and `.tmp/ai560/random-final.txt` for the seed, tick and hash of each run.

**Unity gate** Unity 6000.6.5f1, portrait WebGL, remains to be verified. Confirm the full defeat explanation, Try Again, the paid-recruit recovery and normal closing dialogue. The lab tests scripted routes through gates and objectives. It samples gameplay and cannot exhaust every arrangement of units and buildings.

**Exact next action** Run `FirstMatchFixtureVerifier.RunOpeningEconomy` on this branch in Unity 6000.6.5f1.

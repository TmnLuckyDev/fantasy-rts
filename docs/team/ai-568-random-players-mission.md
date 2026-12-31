# AI-568 | A thousand random missions

**Offline complete.** Codex owns this card in `codex-ai-425`, based on `codex/gathered` at `a3b6e25f` with `int/batch7` already in its history. The coordinator owns Unity acceptance.

Mission 01 could award victory and mark “Reach the bell tower” complete even if Aldren skipped the tower. The closing trigger now waits for the bell visit, with the fights still available in any order. The existing trigger indices and save layout let in-progress saves continue. The Mission 01 fixture verifies that clearing the fights leaves the bell objective active and that returning to it wins.

MissionLab lacked a mixed-player campaign sweep. The new `--random-missions 1000` mode varies existing routes, player styles and order timing, issues extra public commands, and reloads at seeded ticks. It checks each tick for goal and prop changes, trigger timing and prerequisites, tagged identities and losses including passengers, dialogue and unlock history, and player production and progression locks.

**Measured on Windows with .NET SDK 5.0.401, Release.** All 1,000 seeds ended, with 939 victories and 61 defeats across the 24 mission and difficulty combinations. The runs checked 6,345,549 ticks, accepted 3,689 extra orders, and passed 4,034 campaign save/reloads. Twenty-four paired runs matched their outcome, tick and final hash with reloads disabled. The campaign fixtures passed all 11 keys and reproduced 214/222 scripted victories. The separate Editor compilation against Unity 6000.6.5f1 references passed. Raw evidence is in `.tmp/ai568`.

**Hashes.** All 97 replay outputs match the gathered baseline and all archived expectations were left as supplied. The Mission 01 camp-first fixture now ends one tick later in its out-of-order probe, after the bell visit. Its former and new terminal hashes are Easy `cbeebb0bd095bacd` to `2756dd30642abcfa`, Normal `d54758529cd17ad8` to `df96889af2aac1f3`, and Hard `23b703e0cc06a901` to `77860e2f9bba10be`.

**Unity pending.** In the 6000.6.5f1 Editor and portrait WebGL, verify that the camp-first route leaves the bell goal active, saving and resuming preserves it, and visiting the bell plays the closing scene and awards victory.

**Exact next action.** Run `FirstMatchFixtureVerifier.RunOpeningEconomy` in Unity 6000.6.5f1 on `codex/ai-568-random-players-mission`.

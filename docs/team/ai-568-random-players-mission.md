# AI-568 | A thousand random missions

**In progress.** Codex owns this card in `codex-ai-425`, based on `codex/gathered` at `a3b6e25f`. The branch already contains `int/batch7`. The coordinator owns Unity acceptance.

Mission 01 could award victory and mark the bell objective done without Aldren visiting the tower. Its closing trigger now waits for the bell and still accepts the fights in any order. The focused fixture covers completing the fights first and winning after the bell visit.

MissionLab now varies existing player routes and styles, sends additional public commands, and saves and reloads at seeded times. The per-tick audit checks trigger timing and prerequisites, tagged survivors and identities, objective and prop actions, dialogue and unlock history, and player production and progression. The Windows .NET SDK 5.0.401 Release build and the focused Mission 01 fixture passed. The 1,000-run batch is in progress. The first 627 runs reached a result across all 24 mission and difficulty combinations. The first 24 had identical outcome, tick and final hash with reloads disabled. All 97 non-campaign replays match the gathered hashes. The focused Editor compilation against Unity 6000.6.5f1 references passed on Windows without opening Unity.

**Exact next action.** Read the four `.tmp/ai568/final-*.log` shard logs and investigate the first failed invariant or unfinished run.

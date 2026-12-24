# AI-168 Phaser to Unity parity review

Status: In progress. Reviewed base `9faa1c7f` on `codex/ai-168-parity-review`. Owner: Codex, AI-168 parity review. Backlog dependency: AI-145 for the played gate.

## Ranked player-facing gaps

Rank weighs visibility and impact in PvP first, followed by solo and later campaign relevance. S is a short card, M a full card, and L spans multiple cards. Card references are to the current [backlog](backlog.md). “New” identifies uncovered reference behavior. No IDs are allocated here.

| Rank | What a player loses or experiences differently | Size | Backlog coverage |
| --- | --- | --- | --- |
| 1 | In a friend match, seat order can decide an even clash. First Land also gives one seat an extra soldier. | M | AI-425 and AI-270 |
| 2 | A network interruption can cost a match that Phaser lets the player recover. | M | AI-270 includes AI-275 reconnect |
| 3 | Players cannot find an opponent without already having a room code. | M | AI-167e. Friend-code-only is the agreed v1 scope, D-256-01. |
| 4 | Players cannot save an army composition, select and command it by name, or replenish losses in one action. Type shortcuts are much narrower. | L | AI-306. Include blueprint persistence and group priority in acceptance. |
| 5 | Recruitment requires finding each producer. Players lose global allocation, combined queue inspection and exact-run cancellation. | M | AI-125. Exact-run cancellation is in the archived card wording. |
| 6 | Online ranged shots have no projectile trail and hero/caster skills have less visible feedback. | S each | AI-424 and AI-045 |
| 7 | Both players cannot vote to play again, change the battlefield or swap sides. Lobby settings and seat controls are narrower. | S rematch, M lobby | AI-272 rematch. New for room setup choices beyond the AI-270 menu scope. |
| 8 | Classic HQ destruction is the only map objective. Timed score and Control Points are absent. | M | AI-121 |
| 9 | Shattered Isles, one-order cross-water Transfer and the naval computer opening are absent. | M map and AI, M Transfer | AI-163 covers the map and naval AI. New for the player Transfer order. AI-400 covers ship/harbor art. |
| 10 | Players cannot choose line, compact or spread for attack and movement. | M | AI-124 |
| 11 | Players see less economy detail and a smaller result report. | S each | AI-078 covers worker/income/deposit and repair detail. New for full post-match scoring, online stats and battlefield review. |
| 12 | Against the computer, attack timing, reserves and seeded personalities differ. | M | AI-398 waves, AI-136 personalities, AI-401 Normal verdict. |
| 13 | How to Play exists. The seven interactive lessons and the race/unit wiki are missing. | L lessons, S wiki | AI-107 merges AI-166, which covered the guide and lessons. |
| 14 | Players cannot randomize starts, set site counts or configure stock and worker limits independently per resource in the standard UI. | M random starts, S each resource control | AI-173 site counts. New for seeded starts (AI-162 left these open) and per-resource controls. |
| 15 | Desktop edge scrolling and finer unit-speed differences are absent, and several race labels differ. | S each | AI-142 and AI-140. New for mismatched content labels if exact naming is required. |

## Checkpoint

AI-168 · In progress. Ranked draft in this report only. Read the current backlog and live entry points for the five races, match setup, production, naval simulation, Quantum rooms and results. Local quota tool reported unavailable. All findings are source reads. Exact next action: add the item-by-item table with current TypeScript, offline Unity and Quantum line evidence, then repeat searches for each missing item.

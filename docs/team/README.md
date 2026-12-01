# Ash & Iron agent team

| Role | Codex profile | Model | Responsibility |
| --- | --- | --- | --- |
| Game Architect | [game_architect](../../.codex/agents/game_architect.toml) | GPT-6.2 Sol | Game audit, Unity architecture, mobile direction, backlog and sequencing |
| Game Reviewer | [game_reviewer](../../.codex/agents/game_reviewer.toml) | GPT-5.6 Sol | Independent review, findings and acceptance gates |
| Game Coder | [game_coder](../../.codex/agents/game_coder.toml) | GPT-5.6 Sol | Scoped implementation and technical validation |
| Game Playtester | [game_playtester](../../.codex/agents/game_playtester.toml) | GPT-5.6 Sol | Reproducible gameplay, touch and device testing |
| Game Marketing | [game_marketing](../../.codex/agents/game_marketing.toml) | GPT-5.6 Sol | Positioning, store drafts and creative briefs |

## Start or resume work

Open the repo root in Codex and ask it to delegate an assignment. For example, `Have game_coder pick up AI-010 from its latest checkpoint.` The Architect can prioritize the [backlog](backlog.md) and recommend the next reasoning level. Use that effort when launching the assignment. GPT-6.1 Sol is also acceptable for a directly assigned architecture task. The first audit used GPT-6.2 Sol at high effort.

The roles run on demand. Existing VS Code Copilot profiles have their own model picker. The model pins in the table apply to the Codex profiles.

Search by immutable `AI-NNN` ID, for example `rg -n AI-004 docs/team`. Each assignment records its owner, status, dependencies, deliverable and validation. The coordinator updates the shared files, while each role updates its own report. Only close an assignment when its stated deliverable and checks are complete.

## Quota and checkpoints

From the repo root, `node scripts/codex-team-usage.mjs` reads the ChatGPT quota windows available to the signed-in local Codex client. Check before starting a group of assignments and at milestones during longer work. At **85% used** in any reported window, the coordinator asks each active role to finish its current safe step, save its checkpoint and wrap up. Pause new assignments until usage permits resuming.

The [local Codex hook](../../.codex/hooks.json) surfaces the same instruction during supported prompt and tool events, using a short-lived quota cache. Review and trust the project hooks in the local Codex client. In the CLI, use `/hooks`. Clients without the hook or quota data use client warnings and the regular milestone handoff. [Codex hooks documentation](https://learn.chatgpt.com/docs/hooks)

Each checkpoint includes the assignment ID, status, changes or decisions, checks and results, blockers and one exact next action. Link it from the [checkpoint index](checkpoint.md). Checkpoint after meaningful milestones so a sudden hard cutoff still leaves a handoff. Resume the same ID from the latest checkpoint and current worktree.

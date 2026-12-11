# Ash & Iron agent team

| Role | Codex profile | Model | Responsibility |
| --- | --- | --- | --- |
| Game Architect | [game_architect](../../.codex/agents/game_architect.toml) | GPT-6.2 Sol | Unity architecture, mobile direction, backlog and sequencing |
| Game Reviewer | [game_reviewer](../../.codex/agents/game_reviewer.toml) | GPT-5.6 Sol | Independent review and acceptance gates |
| Game Coder | [game_coder](../../.codex/agents/game_coder.toml) | GPT-5.6 Sol | Scoped implementation and technical validation |
| Game Playtester | [game_playtester](../../.codex/agents/game_playtester.toml) | GPT-5.6 Sol | Reproducible gameplay, touch and device testing |
| Game Marketing | [game_marketing](../../.codex/agents/game_marketing.toml) | GPT-5.6 Sol | Positioning, store drafts and creative briefs |
| RTS Gameplay Expert | [game_rts_gameplay_expert](../../.codex/agents/game_rts_gameplay_expert.toml) | GPT-5.6 Sol | Economy, group control, pacing and combat readability |
| Art Director | [game_art_director](../../.codex/agents/game_art_director.toml) | GPT-5.6 Sol | Original art direction and visual comparison at gameplay zoom |
| Ash & Iron Expert | [game_ash_and_iron_expert](../../.codex/agents/game_ash_and_iron_expert.toml) | GPT-6.0 Sol | Verifies existing Phaser features, player choices and Unity parity |
| Mobile UI Expert | [game_mobile_ui_expert](../../.codex/agents/game_mobile_ui_expert.toml) | GPT-6.0 Sol | Improves the portrait HUD, touch controls and command feedback |
| Warcraft III Expert | [game_wc3_style_expert](../../.codex/agents/game_wc3_style_expert.toml) | GPT-6.0 Sol | Uses Warcraft III as a reference for visual and tactical readability |

## Start or resume work

Open the repo root in Codex and ask it to delegate an assignment. For example, `Have game_coder pick up AI-010 from its latest checkpoint.` When dispatching through explicit model controls, use the profile's model and effort. Pass the assignment, checkpoint and relevant paths.

The roles run on demand. Existing VS Code Copilot profiles have their own model picker. The model pins in the table apply to the Codex profiles.

Search by immutable `AI-NNN` ID, for example `rg -n AI-004 docs/team`. Each assignment records its owner, status, dependencies, deliverable and validation. The coordinator updates the shared files, while each role updates its own report. Only close an assignment when its stated deliverable and checks are complete.

## Claude Code profiles

Claude Code keeps its profiles in [`.claude/agents/`](../../.claude/agents/). Each profile sets its own model, effort and tools. The main Claude session coordinates the backlog and checkpoint index and delegates by assignment ID. The brief includes the ID, local status, relevant paths, existing evidence and desired result. Each subagent writes its own report and returns a handoff with one exact next action.

**Model choice (user rule, 2026-12-10).**
- **Sonnet is the default** for every role, the architect included, at medium effort.
- **Opus only when strictly necessary.** The coordinator escalates a single launch to Opus only when Sonnet would likely get it wrong and a mistake is costly:
  - deterministic tick-order or simulation rule changes that can shift pinned traces;
  - save-format migration;
  - a cross-system refactor touching both chains;
  - a release or milestone gate verdict.
- **Everything else stays on Sonnet:** UI screens, wiring, fixtures, replays, captures, docs, rulings with a clear spec, art and bounded fixes.
- **Running agents keep their model until they finish their card.** Restarting them cold costs more than finishing.
- **When the work turns out harder than briefed,** a Sonnet role checkpoints and recommends escalation instead of guessing.

`scripts/codex-team-usage.mjs` reads Codex quota only. Claude roles checkpoint at every milestone and before handing back, so an interrupted run still leaves a resumable handoff.

## Test budget (user rule, 2026-12-11)

The user wants more development and less testing, to spend fewer tokens on tests. This overrides heavier evidence rules elsewhere in these docs.

- **One fixture run per card, at the end.** Do not do a separate parent run. Diff the pinned lines against the newest recorded `RunOpeningEconomy` log; the latest checkpoint entry names it. Re-run a parent only if a line differs and you cannot tell why. Pinned lines and keys still must stay green, because they come from the same run.
- **One key per new rule.** Do not add one key per edge case. No mutant runs, no repeat runs and no capture series.
- **No Web build and no browser check per card.** Web builds, `check-web` and Playwright runs happen once per milestone build, such as a user playtest build. Exception: a UI card may run one `check-web` if it changes layout.
- **Reviews only at milestones.** The Reviewer, Art Director and Playtester run before a user playtest build, or for a save migration or a pinned-line change. They do not run after every card.
- **Keep reports short:** status, commits, key count, pins OK or not, open issues, and the next action.
- **Development first.** When a card is green, land it, then move on. Do not spend effort on extra evidence.

## Quota and checkpoints

From the repo root, `node scripts/codex-team-usage.mjs` reads the ChatGPT quota windows available to the signed-in local Codex client. Check before starting a group of assignments and at milestones during longer work. At **90% used** in any reported window, the coordinator asks each active role to finish its current safe step, save its checkpoint and wrap up. Pause new assignments until usage permits resuming.

The [local Codex hook](../../.codex/hooks.json) surfaces the same instruction during supported prompt and tool events, using a short-lived quota cache. Review and trust the project hooks in the local Codex client. In the CLI, use `/hooks`. Clients without the hook or quota data use client warnings and the regular milestone handoff. [Codex hooks documentation](https://learn.chatgpt.com/docs/hooks)

Each checkpoint includes the assignment ID, status, changes or decisions, checks and results, blockers and one exact next action. Link it from the [checkpoint index](checkpoint.md). Checkpoint after meaningful milestones so a sudden hard cutoff still leaves a handoff. Resume the same ID from the latest checkpoint and current worktree.

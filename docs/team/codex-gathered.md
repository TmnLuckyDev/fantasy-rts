# Codex card gather

## 2026-12-31 · AI-553 · Offline acceptance in progress

| Finished source, newest integration first | Source tip | Gather commit |
| --- | --- | --- |
| `codex/ai-585-campaign-acceptance` | `aeaac4bf` | `9a37d3b3` |
| `codex/ai-561-campaign-layout-sweep` | `18d779ed` | `d87e8726` |
| `codex/ai-552-campaign-curve` | `9330416b` | `d72af91c` |
| `codex/ai-568-random-players-mission` | `7dc6bf14` | `a07b1312` |

Both required bases were already ancestors, `int/batch7` at `d8a8271f` and `c/ai-526-mission-one` at `7d0c7c93`. Earlier branch and commit inventory is in this report at `a3b6e25f` and `e645c386`. The three pure reviews (review-30, AI-556 and AI-551) were already present as report files.

Both new merges were automatic. AI-561 left an obsolete font reset in the picker. Removing it keeps fixed touch targets and lets the label fit restore its own style. Dialogue geometry moved into the HUD source so MissionLab can build the dialogue cursor without Unity types. Mission01 through Mission08 remain in order. Both merges passed the marker scan, the fixture-call scan with only `VerifyAi095UnknownKindFallback`, Quantum compile through the coordinator script with worktree-local output, and a focused Runtime/Editor compile.

**Exact next action.** Collect the final gate results in `.tmp/gather-round5` and update this report.

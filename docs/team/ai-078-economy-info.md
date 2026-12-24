# AI-078 Economy and resource info

Status in progress. Codex owns this card from `b28bc8fa` on `codex/ai-078-economy-info`. It uses the existing local-seat view, delivery counters and repair rules. AI-446 owns the deposit interaction.

The HUD and editor fixture are implemented. The fixture adds `economy_info=1` after the existing auto-fight verification line. The rolling history lives in a local HUD preference tied to the current save timestamp, tick and local delivery totals.

`git diff --check` passed. The local quota script returned no data. Next action is to run the focused managed fixture checks with .NET.

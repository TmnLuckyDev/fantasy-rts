# AI-447 Honest answers on the HUD

**Status** Implementation complete. Unity gate pending. Owner is the Game Coder. Branch `codex/ai-447-hud-answers`, based on `b28bc8fa`. No dependencies. Scope follows AI-145 gameplay verdict problems 1, 3 and 4 and the AI-443 HUD layout.

## Changes and notice audit

| Found | Chosen behavior |
| --- | --- |
| The first-time group hint forwarded presses to the land | A press beginning inside the painted rectangle closes it. The mouse gesture keeps its HUD start and touch drops only the captured contact until lift. The rectangle is available to the next press. |
| Training refusals including population full and partial queue results, resource and build refusals, path and target rejections, unavailable commands and remote rejections | Three seconds from the answer. The same deadline applies after its toast ends. |
| Selection and group counts, worker availability, order and rally feedback, construction and repair results, training and dismissal results, start and resume messages, save feedback and other one-shot status | Three seconds. |
| Buy-again and NEW confirmation instructions | Buy-again follows the existing confirmation deadline. NEW follows its deadline and the open menu. |
| Build list, placement and wall preview, armed commands, SELECT, pause, and dismiss/demolish confirmation | Read from the active mode. A short action result can appear first, with current instructions returning after it expires. The ghost, toast and header keep one copy of matching text. Save recovery and the match result follow their current state. |
| A live off-screen attack could compete with old feedback on a crowded HUD | When the edge alert is unavailable, the live attack owns the header. Toasts and armed banners wait while that attack banner is visible. The same path serves offline and online seats. |
| STOP said "Stopped. Holds until the next order." | "Holding. Won't fight back until ordered." The local and Quantum world STOP handlers clear defense and hold the current cell. Strike acquisition and retaliation exclude the stopped order. |

## Fixture expectations

- Added `FirstMatchFixtureVerifier.HudAnswers.cs` and its meta file. The single `hud_answers=1` key runs immediately after the line starting with `VerifyAutoFight(autoKeys);`.
- Alert text fixture previously expected the header to keep showing the placement refusal after clearing its toast. It now expects the remaining notice lifetime. The new fixture checks expiry and checks priority over a fresh population refusal in Recruit and the large map.
- Runtime source checks previously expected the older attack guard and a `void DrawAttackAlert` declaration. They now expect the live attack branch and a `bool` return so the caller can keep toasts clear of the banner.
- The wording fixture previously expected the header to format the raw notice. It now expects the header to format the notice selected for the current time. The input probe reads the notice through its property, which starts the deadline on assignment.

## Evidence and gate

- Standalone .NET 5 simulation. After 20 ticks the stopped Footman stayed at (10,10) and lost 24 HP. The attacking Grunt stayed at 94 HP. A new Attack order brought the Grunt to 82 HP within 12 ticks. Quantum world behavior was checked by source inspection.
- The fixture's conservative glyph calculation fits the new STOP text in the full 360 CSS px notice at DPR 1 and 2. LAST ATTACK moves below the header when its chip would wrap STOP and there is room for the chip.
- Roslyn syntax parsing and `git diff --check` passed. Codex quota data was unavailable.
- The Unity editor specified by the project is 6000.6.5f1. Editor fixtures, pinned output, WebGL rendering, real input and a live online seat are pending. No editor or browser was started.

**Exact next action.** Run `RunOpeningEconomy` in Unity 6000.6.5f1 on this branch and confirm `hud_answers=1` and the existing pinned output.

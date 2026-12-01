# AI-003: Mobile product and gameplay direction

**Status:** Product recommendation for user approval; this is a direction brief, not a claim about a Unity build.

## Recommendation

Preserve the readable RTS fantasy of gathering, building, recruiting, exploring, commanding an army and defeating an opposing headquarters. Make the first mobile slice a compact, offline portrait match with explicit touch commands and a small set of highly legible entities. Simplify breadth before simplifying the strategic loop. The visual treatment, exact roster and match-duration target remain hypotheses for user approval and playtest.

## Core loop and feature scope

| Feature | Direction | First-slice treatment |
| --- | --- | --- |
| Gather gold, wood and stone; spend resources | **Keep** | Keep the three-resource decision, with clear source, amount and affordability states |
| Build economy/production and recruit an army | **Keep** | One worker, one economy building, one production building and a small basic-unit set |
| Explore, reveal terrain and make battlefield decisions | **Keep** | One land map with readable unexplored/visible states; show why an order cannot be issued when relevant |
| Command troops and win by destroying the enemy headquarters | **Keep** | Tap-select, clear move/attack commands, selected-unit feedback and an explicit end state |
| Solo opponent | **Simplify** | One predictable, testable AI opponent; no difficulty ladder in the first slice |
| Race identity | **Simplify** | One human-vs-orc matchup first; preserve silhouettes, names and color/icon identity, then expand by verified playtest value |
| Portrait touch and camera | **Keep** | Tap selection and contextual action panel; one-finger pan only when it does not conflict with selection, two-finger pan/pinch; never require right-click or hover |
| Fog, alerts and battlefield UI | **Simplify** | Prioritize local threats, selection, resources and actionable alerts; omit dense secondary statistics |
| Saves, pause and interruption recovery | **Keep** | Offline checkpoint and return-to-match flow in the first slice |
| Heroes, abilities, upgrades, formations and army templates | **Defer** | Add after core touch-command and economy loop is readable on a phone |
| Naval units, transports, islands and multi-map breadth | **Defer** | Land map only in first slice |
| Online rooms, matchmaking, invites and reconnect | **Defer** | Add after the offline slice and protocol decision are validated; online remains a planned product capability, not a first-slice feature |
| Practice lessons, control-point victory, advanced stats and rematch breadth | **Revisit** | Keep only if first-time-player tests show a clear onboarding or replay need |
| Browser and Capacitor prototype | **Keep as reference** | Maintain current playable path during Unity work; do not imply feature parity with Unity |

## Portrait, touch and readability direction

- Design for a single portrait phone viewport first. Keep battlefield as the dominant area, with compact resource/status information and a contextual action area that does not cover the selected target or active threat. Respect top/bottom safe areas, gesture navigation and system bars.
- Use direct tap selection, visible selection state, contextual action buttons and a deliberate confirm/target step for potentially destructive commands. Provide undo/cancel where an order is reversible. No desktop-only right-click, hover, keyboard shortcut or tiny drag target may be required to complete the loop.
- Support two-finger camera movement/zoom. Offer one-finger panning only with an obvious mode or an input rule that cannot turn an intended tap into camera movement. Keep selection and camera gestures distinguishable and test accidental-command rates.
- Use distinct unit/building silhouettes, faction marks, selection outlines and icons so team and role are not conveyed by color alone. Reserve high contrast for selected units, threats, orders and interactive controls; keep fog and terrain visually distinct without hiding critical UI.
- Proposed minimum touch target is 48 dp for frequently used controls, with spacing and safe-area checks on agreed devices. Proposed text target is readable at default system scale without truncating names, costs or commands. These are acceptance targets, not results from an existing Unity build.

### Visual direction to test

Use a hand-painted, illustrated tactical-map look with restrained texture, strong unit silhouettes and a varied, faction-coded palette. Let the battlefield carry atmosphere; keep HUD surfaces quiet, high-contrast and information-dense. Avoid relying on color alone or using tiny decorative detail at phone scale. This is a proposed art direction only: confirm whether it fits the intended audience before commissioning or porting assets. First validate grayscale/silhouette recognition and action readability with placeholder art.

## Match length

The inspected repository docs and tests provide no measured match-duration distribution or player research. Do not claim a current or shipped match length. For the first playable slice, use **10-15 minutes as a provisional playtest hypothesis only**, not a promise or release gate. Validate by recording start-to-outcome time in at least 12 observed first-time and returning-player sessions, noting abandonment, pause/resume and whether players report the match as too short/long. Review median and range with the Architect/Product owner before setting a committed target; if the sample is too small or strongly split, keep the target open.

## Observable initial-slice acceptance criteria

These are proposed targets for AI-004/AI-005 and need approval alongside the device matrix.

1. On the agreed minimum Android phone, launch directly into an offline-ready flow and start the approved portrait land match with no network connection.
2. Without keyboard, mouse or hover, a first-time tester can select a worker, gather a resource, place the approved building, recruit a unit, select it, issue a move/attack order and reach an enemy-headquarters result. Every step has visible success/error feedback; commands do not depend on color alone.
3. A tester can pause, background the app, return and resume. Force-stopping and reopening restores the latest valid checkpoint, or gives an explicit recoverable error without silently starting a blank match.
4. No essential control or label is obscured by a cutout, system bar or safe-area inset on the agreed portrait device. Frequent controls meet the proposed 48 dp target; names, costs and action labels do not clip at default text scale.
5. In a five-minute representative battle scenario on the agreed minimum device, no essential action becomes unavailable or visually unreadable as the unit count grows. Record frame-time and memory measurements; set numeric performance thresholds only after the device/toolchain baseline is agreed. No Unity performance result is asserted here.
6. In the 12-session match-length study, record match duration, completion/abandonment, pause/resume and a one-question perceived-length rating. Use the results to accept, revise or reject the provisional 10-15 minute hypothesis.

## Product decisions to validate

1. Approve the proposed illustrated tactical-map direction, or choose another art reference before asset production.
2. Approve one human-vs-orc matchup and the listed feature exclusions for the first slice.
3. Approve portrait-only for the first slice and the proposed 48 dp touch-target baseline.
4. Approve 10-15 minutes as a study hypothesis only, with the 12-session validation before committing a product target.
5. Use the 2018 Google Pixel 3 on stock Android 12 as the minimum physical test reference. Decide the later iOS testing scope from the first Android results. [AI-002](ai-002-unity-migration-architecture.md) · [AI-005](ai-005-mobile-validation.md)

**AI-003 acceptance:** the recognizable loop, feature dispositions, portrait/touch and visual direction, evidence-qualified match-length guidance, and observable slice criteria are recorded above. No player study, Unity build, physical-device test or performance measurement was run.

# AI-451: HUD review fixes (2026-12-25)

Fixes the findings F-01 to F-06 of the Codex review of `b3951787`. HUD and input only: no rules, Quantum or tap-picking change. Branch `c/ai-451-hud-review-fixes`, not pushed, not released.

## Findings

| Finding | Status | Change |
|---|---|---|
| F-01 blank top line | Fixed | An emptied notice gets no 3 s deadline, so the mode's instruction shows at once. |
| F-02 attack hides answers | Fixed | Toasts and the armed banner are drawn during an attack too. A refusal with no toast of its own gets one while the attack words own the top line. A hero (or 300 g) question stays for the whole 2 s window, the second tap buys only while it is on screen, and it leaves when answered. |
| F-03 panel locks the map | Fixed | Land presses go to the camera. A drag or pinch moves or zooms, a clean tap closes the panel with no order, presses on the panel stay with it. |
| F-04 targets over the top line | Fixed | Resource targets end at the top line in wide layouts; portrait is unchanged. |
| F-05 repair hides "Upgrading" | Fixed, fits at 360 px | While the hall upgrades, its "Level 1/3, upgrading 30%" line replaces the name; HP stays on the line below. |
| F-06 two flushes | Fixed | The income cache is set before the save's own `PlayerPrefs.Save`. |

## Evidence

- `FirstMatchFixtureVerifier.HudReview.cs`, key `hud_review=1` (F-01 to F-04; F-03 drives `BeginCardTouch` and `TouchFrame`). Logging is off inside it, so it adds no pins.
- Two source-text pins for the mouse `boxMode` line in `FirstMatchFixtureVerifier.cs` were updated.
- `RunOpeningEconomy`: exit 0, marker present, 801 pins, no difference from `.tmp/pins-current.txt` (log `unity/Logs/ai451-fix6.log`). `uncalled.py`: only `VerifyAi095UnknownKindFallback`.
- Web build at `767ef05d`: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=22446290`.
- Chromium touch emulation, 360x640, DPR 2, pictures in `.tmp-lab/ai451/` (not committed): `f01-select-on`, `f03-panel`, `f03-drag`, `f03-pinch`, `f03-tap-closed`, `f02-2` (hero question during an attack, nothing spent), `f02-3` (second tap bought), `f05-hall`. "Population full" during an attack was seen in an earlier `f02-2` of the same build (since overwritten).

## Not verified

- The last change (the question leaves once answered) came from picture `f02-3`; it is covered by the fixture but is not in the Web build.
- The old code was not run against the new fixture.
- No phone, no desktop mouse (left drag with the panel open), no wide layout on screen, no online room, F-06 frame cost not measured.
- F-01 was seen only for SELECT; placement, armed order, Build sheet and pause are fixture only.

## Weak

- Any purchase confirmation depends on the toast: if another toast replaces it inside 2 s, the next tap asks again.
- With the economy panel open a one-finger drag always pans, also in SELECT mode and placement.

## Exact next action

The coordinator merges `c/ai-451-hud-review-fixes` after the two tap-picking branches and runs one `RunOpeningEconomy` on the merged tree.

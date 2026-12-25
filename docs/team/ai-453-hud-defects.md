# AI-453: HUD defects from the review of 2026-12-25

Status: done on branch `c/ai-453-hud-defects` (code `7fcd745d`, base `513add7d`). Not merged, not released.

## Fixed

1. Edge alert: its area now starts under the goal line or headquarters bar, the online opponent line and the LAST ATTACK chip. The minimap, DESELECT, STOP BUILDING and the control row were already bounds.
2. STOP is slot 3 (upper right) on every order card. MORE or the group tab took its old place (lower right, the RECRUIT spot); on a pure army card that place is empty (RALLY HERE only when the upper slots are full).
3. No `#id` in player text. Queued site buttons read `FARM / QUEUE 1` instead of the id and cell. Logs keep ids.
4. The minimap is hidden while placing and returns on STOP BUILDING. The goal line stays where it was.
5. When the two-line title does not fit (412x915), `Ash & Iron` is drawn on one line above the lobby. Button places are unchanged.
6. JOIN and READY, when off, use a light ink on the dark fill (5.3:1) instead of dark ink at 45% alpha.

## Evidence

- `RunOpeningEconomy` (Logs/ai453-fix2.log): marker present with `hud_defects=1`. New fixtures: `FirstMatchFixtureVerifier.HudDefects.cs`.
- Pins: 841 against 801. One line changed (worker card: `MORE,...,STOP` became `STOP,...,MORE`); the other added lines are logs from the new fixture's taps and placement.
- Web build `AI018_WEBGL_BUILD_SUCCEEDED bytes=22495648`.
- Touch check, headless Chromium, 360x640 and the menu at 412x915: `.tmp-lab/ai453/sheet.png` (alert toward the top, worker card, army card, silhouette under the minimap's place, after STOP BUILDING, menu). A tap on the old RECRUIT spot left the army's orders alone; STOP at its new place stopped them.
- Changed pinned expectations: card slot order (Elf, HudFlow, card fixtures), `PIKEMAN`, `Worker building`.

## Not verified / weak

- Physical phone; online match screens (JOIN and READY labels not looked at in the browser); landscape.
- On short screens the alert area can become too small under the banner; the words then show in the top line (existing fallback).
- The placement message box can still cover the silhouette near the top of the land (not part of this card).
- Coordinates on queued site buttons are gone; two sites of one kind differ only by queue place.
- `unity/scripts` menu positions did not move, so no script changed.

Next action: merge `c/ai-453-hud-defects` (check for overlap with `c/ai-452-lobby-halls` in the lobby files).

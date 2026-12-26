# AI-460: a calmer screen with larger buttons

Branch `c/ai-460-calm-hud` from 8c1d1500, worktree `.tmp/ai-424`. Not pushed, not released.

## Layouts considered (CSS px at 360x640)

A: control row above a panel that shrinks. Rejected: the group buttons would jump when you select.
B (chosen): control row at the very bottom, order rows above, unit info on top, training queue inside the order card, one message place.
C: groups in a side column: less bar, but it covers land.

## Checkpoint

- Step 1: built (b0d6062e). Fixtures: first two runs found old assertions for the 98-unit card and the three-line panel; being updated. Old-build pictures taken (`.tmp-lab/ai460/sheet-old.png`).

## 2026-12-26 result (tree with main b090d8c7 merged in)

At 360x640 the HUD covers 24.3 percent with nothing selected (was 44) and 40.4 percent with an army or the Town Hall selected (was 52). At 412x915: 17.7 and 29.7 percent. Order, train, build and group buttons are 48 CSS px at 360 and 412 (were 43-44), about 42.7 at 320.

Removed or merged: the IDLE count chip and SELECT while something is selected (DESELECT, then one tap; hold-drag boxes; SELECT ON stays up while on). ZOOM moved into the MAP view (two taps, or pinch). The training queue is the head item plus one button for the newest with a count, inside the upper order row. The panel's card hint lines and the "NO UNIT / Tap a unit" panel. "Tap to move" and "N selected" lines, and teaching lines stop after three uses. LAST ATTACK moved under the top bar.

Places for scripts at 360x640 (CSS px): control row y 612; lower order row y 559; with nothing selected Army (154,559), Workers (235,559), Recruit (316,559); worker BUILD (136,559); DESELECT (288,400). unity/scripts/two-clients-ai270.mjs has the 412x915 places. ai106-settings-playtest.mjs was already stale (old build flow) and was not changed. two-clients-rematch.mjs only taps MENU, which did not move.

Evidence: RunOpeningEconomy marker with calm_hud=1, touch_size=1, hero_start=1, fight_read=1, hero_pick=1 and no failures (run with assertions logging instead of throwing, zero SOFTFAIL lines, then the throwing lines were restored). Pins 864 of 864; changed: AI087_BOTTOM (6, the bottom block is taller in units), AI087_CARD (19, bottom_px), AI075_PLACE_BEGIN (1, the start cell moved one row with the new bottom edge). uncalled.py: only the known VerifyAi095UnknownKindFallback. Web build 22514687 bytes. Pictures: .tmp-lab/ai460/sheet-old.png, sheet-new.png, sheet-412.png. Old pictures use the pre-AI-459 build.

Weak: the first-time "Hold a number below" hint and the "Army selected" message stand together (once per install). "Arrow Storm" touches its button edges at 360. The control row is an empty strip while the recruit or build sheet is open and mostly empty while placing. A tap where ARMY was lands on a train button once a building is selected (cancel refunds). The "two fingers move the map" placing hint and the build queue page number are gone from view. No physical phone, no online match.

Next: game-playtester replays the eight states on a phone; then skip the message while the group hint is up (FirstMatchRuntime.cs DrawMessage, add HoldHintVisible).

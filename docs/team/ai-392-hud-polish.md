# AI-392 Tap, camera and HUD fixes (AI-391 retest, AI-379 issue 8 = AI-387)

Branch `c/ai-392-hud-polish`. Presentation, input and camera only; no simulation file changed.

## Checkpoint 2026-12-23 (Game Coder)

1. **Hidden units.** A unit whose tapped point is covered by an opaque building pixel drawn in front of it no longer wins the tap; the building does. A unit in front of or beside the building still wins. IDLE still finds hidden workers. An armed ATTACK ignores the rule, so an enemy behind the own Hall can still be attacked. Atlas alpha is read back once per building frame (the textures are not readable). With default art units are drawn over buildings, so nothing is hidden there.
2. **Camera (AI-387).** The land between the bars stays on the map at every zoom; an axis the map cannot fill is centred. New match, PLAY AGAIN, a loaded save and a new map open on the own Hall at default zoom. First Land is clamped too. On Ashford in portrait the Hall sits half a cell left of screen centre because of the map edge.
3. **Toasts.** `HudToast.Show` stays red (refusals); `HudToast.Info` is neutral.
4. **STOP BUILDING** on the wall row: the icon has its own 38 unit column.
5. **Rally line** is drawn in screen pixels and cut to the land (the old pivot under the scaled matrix put it in the header).
6. Build info names the building once. LAST ATTACK is drawn on the notice line (48 dp touch rect grows upwards inside the header), not greyed, and only while the attacked spot is off screen.
7. With the training strip shown, the card's CANCEL (n) slot is left empty and "Queue n. Now X%" is dropped from the hint; other slots do not move. With the strip away (MAP open) both return.
8. **Build sheet** rows are 52 units (never under 48 dp). At 412x839 the visible map goes from about 25% to 36% of the land. At 320 wide the rows were already at 48 dp; shorter would need fewer columns' worth of text or hidden buildings, so it stays.

Changed requirement checks are marked `// AI-392` (TouchFlow start units; toast and card hint source lines).

Not verified: Web build, phone or touch device. The GPU alpha read-back was exercised once in the editor on D3D12, not in WebGL.

Next: game-playtester replays AI-391 issues 1 to 4 on a fresh Web build with `?art=atlas`, starting with the nine Town Hall taps.

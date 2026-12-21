# AI-302b in-game review: baked Footman atlas (Art Director, 2026-12-21)

Build: branch `c/ai-302b-unity` commit 8348088, port 4256, `?art=atlas` vs default. Captures: `.tmp/ai-302b-unity/shots/{default,atlas}-412x915-{fight40,closeup}.png` (412x915, DPR 2, headless Chromium). Judged from stills only; no footage, so animation criteria are partly unverified.

## Scores (1-5)

| Criterion | Default Footman | Atlas Footman | Note |
| --- | --- | --- | --- |
| Readability in 40-unit fight | 4 | 2 | Atlas blob: swords, white impact puffs, gold chevrons and neighbours merge; default reads as clean rows. |
| Team colour per seat | 5 | 3 | Blue vs red separates fine, but the mask is mostly trim and a thin tabard strip; at E/W it nearly vanishes. Orange helmet/trim on BOTH sides dilutes ownership. |
| Facing and mirroring | 4 | 3 | N/S/E/W visible, W flip around the foot pivot looks right. In the line, both armies show a narrow side view and look like stacked planks; facing against the enemy is correct but the unit reads as a thin column. |
| Value against terrain | 4 | 3 | Grey steel body is close to grass value and the light dirt road; pale armour on the road loses its edge. Dark outline is thin at this scale. |
| Steel on light ground | 3 | 2 | Silver-grey plate on the dirt track and on the grey rocks behind the fight: low separation. Needs stronger dark outline/shadow value. |
| Crowd overlap (1 u spacing) | 4 | 1 | At 1.25 scale sprites overlap by about 30 percent, sword swings cross neighbours; the close-up is unreadable (health bars lost in a pile of swords). |
| Comparison with current look | n/a | 3 | Atlas is more "real" (plate, kite sword, silhouette variety) but loses the chunky, bold colour block that makes the default read at 40 px. Default looks like a cartoon; atlas looks like a miniature, which is correct in intent but needs a bolder value structure. |
| Health bar / ring readability (13.5) | 4 | 2 | Bars survive but sit on top of sword and puff clutter; green bars visually merge with the pale armour. |

## Bible section 13 in-engine

- 13.1 Grayscale: UNVERIFIED in engine (no grayscale capture). By eye the body is a uniform mid-light grey, so the team mask gap looks too small at E/W. Revise.
- 13.2 Silhouette: REVISE. Narrow E/W profile plus a long sword reads as a pole; the unit is identifiable only at S/N.
- 13.3 Ownership: REVISE. Seat colour is present but small and the orange accents duplicate across seats, weakening identification at crowd distance.
- 13.4 Animation: UNVERIFIED (stills only). Impact puffs visible and large.
- 13.5 Crowd: FAIL at scale 1.25 and 1 u spacing; sword swings and impact FX overlap team areas.
- 13.6 Performance: PASS per the report (1.00x median, +0 ms, draw calls down). Phone run still needed. Size is fine; ASTC next.
- 13.7 Provenance: not checked here.

Overall verdict: REVISE. A good technical test, not yet shippable as the Footman look. Does not meet section 13 in the engine.

## Concrete fixes

Bake (priority order):
1. Raise the team mask share at E/W: extend the tabard/surcoat and shield face to cover at least 26 percent of the side view; make the shield the main seat-coloured surface, since it faces the camera at E/W.
2. Remove or neutralise the orange helmet plume/trim on both seats (or make it part of the mask) so that the seat colour is the only strong chroma on the unit.
3. Darken the steel: drop body plate to value about 0.40-0.50 (not near the 0.55-0.65 of grass/road), keep specular only as small highlights. Target a gray gap of 20 or more between mask and steel.
4. Thicken the outline: 1 px dark outline at 96 px bake becomes under 1 px at 40 px/unit; bake a 2 px outline in the 96 px source or add a one-texel dark rim in the shader.
5. Shorten the sword in the S/N and E/W frames by 15 to 20 percent and keep the swing arc inside the unit's own cell (impact frame may extend, not the idle/walk frames).
6. Add a soft contact shadow blob in the bake (or a shader-drawn ellipse) so the unit sits on light ground.

Shader / Unity:
7. Impact puffs (white discs) and gold chevrons: reduce puff radius/alpha 40 percent, draw behind unit sprites (sorting) and keep them off the seat-coloured area; chevrons look like a stacked indicator, make smaller or only at the contact point.
8. Sort sprites by foot Y so that front units cover back ones cleanly; health bars sort above all units, with a dark backing so green stays visible on pale armour.
9. Optional rim: add a 1 px team-colour-neutral dark rim via the shader on unit alpha edge when on light ground (road).
10. Verify the L-mapping (lum-0.18)/0.62 does not clip the steel highlights to white against the road.

## Recommended unit scale (input only; playtester decides, D-302-07)

At 1 u spacing, 1.25 is too large. Recommended range 0.95 to 1.05 (about the height of the default Footman, 1.0 is my first pick). If the larger read is wanted, 1.1 is the ceiling and only with the formation spacing raised to about 1.15 u. Below 0.9 the narrow E/W profile and 96 px bake detail are lost.

## Retest

After fixes 1 to 8: re-bake, run `checks.py` gates, produce a grayscale capture and a seat-swap capture in-engine at scale 1.0, a 40-unit fight at 412x915 with footage (5 s), and a 4-unit overlap crop with bars and rings. Then re-score. Phone measurement for ASTC and CPU cost remains with game-coder/game-playtester.

## Optional improvements

- Idle frame variety per unit (stagger phase) to avoid lockstep in rows.
- Subtle ground ring in seat colour under each unit to give ownership independent of the mask.

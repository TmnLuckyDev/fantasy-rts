# AI-367 art direction response (items 4, 5, 6, 10)

Author: Art Director. Basis: shots m2-14, m2-19, m3-01, m3-02, m4-01 and m2-00 from `.tmp/ai-367/shots/` (412x915 captures), the approved AI-335/316/338 lineups, and the audit table. I did not run the build, so terrain tiles other than grass, path and boulders are unverified.

## Item 4: x-ray silhouettes and armies merging into a ball
Verdict: REAL PROBLEM, partly mis-diagnosed.
- What the shots show: behind the Orc and Elf halls (m4-01, m3-01) the hidden unit is a flat translucent fill the colour of the seat. It has no outline and no unit shape detail, so it reads as a coloured smear on the roof. In m2-14 the Undead fill is a purple lump over a Crypt. This is the occlusion form I asked for in AI-326 (alpha about 0.35 with a light outline); the outline is missing in the build.
- An outline-only draw is correct for the building case, but a 1-2 px outline alone is too thin at 412 px wide and disappears over a dark slate roof. Use a 2 px seat-colour outline with a 1 px light edge outside it and a fill at alpha 0.12 to 0.15, drawn only for units behind a building, never in army-vs-army.
- The "one ball" army problem is not the x-ray. It is the units stacking on one spot (separation radius) plus no per-unit contrast in a crowd. Fix is sim and presentation, below.
- Fixes: 
  - A. Unity presentation: occlusion draw uses outline pass plus fill alpha 0.12 to 0.15, unit-shaped, seat-tinted. Owner Unity presentation, size S.
  - B. Sim/Unity: spawn at the door cell and rally 2 to 3 cells out; separation radius so idle and fighting units spread. Owner game-coder (sim), size M. Coordinate with game-rts-gameplay-expert.
  - C. HUD/presentation: draw HP bars last and above the outline. Size S.
- Retest: m2-19 and m2-27 equivalents; I must be able to count the army and see the Violet outline of a hidden unit on a slate roof.

## Item 5: Elf Emerald seat vanishes on grass
Verdict: REAL PROBLEM, mitigated but not solved.
- In m3-01 the Elf workers are found only by the cream hat; the green cloth merges with the grass. I rated the teal seat (hue 155) a marginal pass in AI-336; in game it fails.
- Preferred fix: use the spare Teal (hue about 194) as the Elf seat. It is a runtime seat-colour change through the team mask, so no rebake. Check it against Human Cobalt in a grayscale and side-by-side, since 194 sits next to Cobalt in hue; separate them by value (Elf lighter and more cyan, Cobalt deeper). Owner Unity presentation (palette) plus art sign-off, size S.
- Do not add a ground disc for every unit: in a crowd it adds a second layer of colour blobs on top of item 4's problem. Allow a small seat-colour ground disc only for selected units, which already have a ring (m3-02 shows a ring on the ground), or as an accessibility option.
- All five seat colours against every terrain tile: UNVERIFIED. I have grass, path and boulder only. Please capture the five seats on each terrain tile, plus the future dirt-base tile from item 10, and send them for gate.
- Retest: m3-01 equivalent with Teal; Elf workers findable without the hat.

## Item 6: "all five HQs share one template", Elf violet roof with tree portrait, Undead trio alike
Verdict: NOT a wiring bug. REAL ART PROBLEM (medium), with one wrong claim.
- Wiring: the Elf Elder Hall in m3-02 is exactly the approved AI-335 hall (violet upswept roof, ivory timber, teal valance), and the Orc hall in m4-01 matches the approved AI-316 hall. The correct atlases and tints are used. This is not the old fallback and not a wrong-atlas bug. The tree portrait on the card is the Unity portrait, independent of the atlas.
- What is real: the five HQs all use the same plan: stone box, hip roof, valance of cloth strips and banners. I directed this because the forked Human hip roof fixed the roof-shape failures in AI-316, but it makes the HQs a tinted family. The Elf roof is violet by design (AI-335 "no green anywhere"), and violet is also the Undead seat colour, which causes the audit's "Undead-like" read. The portrait (a tree) does not match the building (a pavilion).
- Undead trio: in m2-14 the Necropolis (bone arch), Crypt (coffin-lid fence, low wide roof) and Graveyard (dead tree, small hut) are in fact distinct in silhouette; they share a slate roof and a purple valance. The audit overstates this at far zoom, but the shared roof and valance are real.
- Reject "Undead ziggurat": agreed, it is too close to a well-known franchise. Original motifs (no stepped pyramid, no spires on a rectangular ziggurat):
  - Undead: bone-rib cage dome and a hanging chain/bell; a sunken crypt with an open iron gate and a bone fence; avoid a stepped pyramid. HQ top motif: the bone arch already exists, so extend it as a full ribcage over the hall.
  - Elf: keep the pavilion but replace the violet roof with a living-wood or pale-bark roof with a leaf canopy crown (matches the portrait). This also frees violet for the Undead.
  - Orc: a hide-and-bone tent roof with a tall central pole and lashed spikes, no stone box; a rough timber palisade instead of a valance.
  - Dwarf: a squat mountain gate with a heavy rock arch and a chimney stack.
  - Human: keep the current hall as the baseline.
- Fixes and owners:
  - 6a. Elf Hall roof and portrait: art (Blender), rebake Elf Hall (and Blade Circle roof) with a bark/leaf roof; size M. Palette note: a green leaf canopy sits on grass, so keep canopy at least 0.25 lighter or darker than grass and outlined.
  - 6b. Orc Great Hall: art (Blender), new tent roof; size M. Keep the 0.64 scale in game.
  - 6c. Undead trio: change the Crypt and Graveyard roofs so they are not both slate; e.g. Crypt a flat stone slab with a bone-spike ridge, Graveyard a thatch-grey lean-to; size S per building.
  - 6d. Unity portraits: update the Elf card portrait to match the final hall. Owner HUD, size XS.
  - Total: L if all, but 6a and 6b give the most recognition per unit of effort.
- Retest: 40 px silhouette sheet of the five HQs with only the outer silhouette (IoU between every pair below 0.80), plus the colour lineup.

## Item 10: flat grass, stepped fog edge, black void at the opening
Verdict: REAL PROBLEM (also listed in AI-020 as Revise for grass value).
- m4-01 and m3-01 show roughly 40 percent black above the base, a stepped fog edge of grid cells, a uniform mid-green grass and one path. Units and buildings have little ground support.
- Fixes and owners:
  - 10a. Fog edge: Unity presentation. Blur the fog mask with a bilinear sample and a low-frequency noise, add a soft painted vignette instead of cell steps; size M.
  - 10b. Opening camera: Unity presentation. Start with the base centre-low and a larger initial reveal radius so the explored area fills the view; size S. This also uses the scarce screen space.
  - 10c. Ground: art. Paint a two- or three-value ground (warm light dirt around bases and paths, darker grass at map edges, a few darker bush patches) and keep grass value below the unit cloth values; size M. Do not push the grass lighter; Elf and Dwarf units need the contrast.
  - Retest: m2-21 (zoom far) and the opening, plus the five-seat check from item 5.

## Summary table
| Item | Verdict | Owner | Size |
|---|---|---|---|
| 4 x-ray outline + fill alpha | real | Unity presentation | S |
| 4 spawn door, rally, separation | real | game-coder sim | M |
| 5 Elf seat to Teal 194 | real | Unity presentation, art sign-off | S |
| 5 five seats on all terrain | unverified | game-playtester capture | S |
| 6 Elf hall roof and portrait | real art | art (Blender), HUD | M + XS |
| 6 Orc hall tent roof | real art | art (Blender) | M |
| 6 Undead roofs differentiated | real art | art (Blender) | S x2 |
| 6 wiring | not a bug | none | none |
| 10 fog edge, camera, ground paint | real | Unity presentation, art | M + S + M |

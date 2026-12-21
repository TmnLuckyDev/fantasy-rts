# AI-309a Town Hall test bake: Art Director review (2026-12-21)

Candidate: branch c/ai-309-buildings, commit 49d6d45. Reviewed hall_compare.png and metrics.json (the check sheets were not opened individually).

## Verdict: APPROVE WITH FIXES (one rebake, technique approved)

Approved: the painted wall, stone, timber, door, window, props and outline match the new Footmen. The technique is right. The silhouette is wrong.

Not approved: the roof, and the lack of a vertical HQ read.

Findings (against the 1x compare):
- The roof is a single soft cushion. It has no tile rhythm and no ridge, and the lighter "pill" and chevron marks read as a face or a pillow. It takes about 46% of the mask and hides the structure.
- The body is a squat 2-storey-less box. Its roof-to-wall ratio is about 1:1 and its width exceeds its height. At 40 px it is a blue blob on a grey box, and a house would look the same.
- The cottage read is the main failure. The old Hall's raised keep and flag was the one thing that said "HQ" at a glance, and the new bake dropped it.
- Team colour sits on the roof only, so it is a big flat area. The gray_gap metric shows the seats are told apart by hue only, and Cobalt, Vermilion and Violet share nearly the same grey ramp. The Hall needs a shape cue or a secondary team element (a banner) so that ownership does not depend on hue alone.

## Fix list for one rebake

1. Break up the roof with structure.
   - Paint 5-6 visible shingle or tile courses with a staggered offset.
   - Add a darker lower edge on each course.
   - Add a clear ridge line with a timber or stone ridge cap.
   - Remove the pill and chevron highlight. Shading should be a planar gradient (lit left or top, shadowed right), not a bulge.
2. Make the roof steeper and a gabled hip. Raise the ridge so roof height is about 45% of the building, not 55-60%. Tighten the eaves, and keep the eave overhang to 2-3 px each side at the 40 px scale.
3. Add a raised stone keep. This is the main fix.
   - Put a narrow stone gatehouse tower on the rear-centre or rear-left, rising 35-45% above the main ridge.
   - Give it a small blue pyramid or cap roof, one arrow slit and a crenellated lip.
   - It must differ from the Alliance cupola with flanking towers: one asymmetric tower, not a symmetric three-part front.
4. Add a banner and flagpole on the keep. The flag should be 14-18 px wide at 1x and swallow-tailed, with the team mask and a pale emblem. This is the secondary team carrier, and it is a vertical element.
5. Add a stone or timber band between the roof and the wall. Use a 4-6 px dark timber eave beam on a stone course with corbel blocks. This gives a value break so the roof does not merge with the wall.
6. Rebalance the team-mask share.
   - Target 32-40% of the building (currently 46%).
   - Keep the team colour on the roof tiles and the flag.
   - Make the roof shingles less saturated, with lighter courses and a darker mid-tone.
   - Make the door banner on the wall neutral (cream or grey) or reduce it, so the large blue areas do not compete.
7. Increase height presence. Target 3.8-4.2 Footman heights including the keep and flag (currently 3.2). Keep the footprint width. The main body stays at 3.2 or so, and the keep and flag add the rest.
8. Check at 40 px in grayscale. The silhouette must show the tower plus the roof peak as two distinct vertical masses, and the construction stages must still grow monotonically (c1 < c2 < c3 < idle). Re-run metrics.json.

## Rules for the other five buildings (usable now, in parallel)

The other buildings may start now. They do not need to wait for the Hall to pass, because these rules come from the Hall findings and are independent of its rebake.

Shared rules:
- Every building needs a unique silhouette at 40 px in grayscale. No two buildings may share the same roof profile.
- No soft cushion or loaf roofs. Roofs need at least 4 visible tile courses, a ridge cap and hard planar shading.
- Each building has a vertical accent suited to its job (chimney, tower, mast, spire). Only the Hall gets a flag-topped keep.
- A roof-to-wall break (timber beam or stone band) is required on every building.
- The team mask share is 28-40% per building. Use it on roof, banner or trim, never on a single huge flat area.
- A secondary team carrier is required (banner, pennant or shield), so that ownership does not depend on hue alone.
- Height stays in the roles' target range: the Hall is the tallest, and the other buildings are 2.2-3.2 Footman heights.
- Use the same wall, stone and timber painting as the Hall (it is approved), the same outline and the same light direction.
- Each building keeps the footprint fill of 85% or more and the monotonic construction stages.

Sequencing: bake the other five against these rules now. Give the Hall rebake priority, because the reference look for the roof tiles (fix 1) will carry over to the other buildings. Compare the Hall rebake against the other five once it lands, and fix any shared roof language mismatch in one pass.

Open risk: this review is based on the compare image and metrics. I did not open colour_sheet, gray_sheet, seat_swap or the 40 px silhouette sheets. The grayscale and seat-swap criteria are unverified.

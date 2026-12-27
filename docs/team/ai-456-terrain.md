# AI-456: terrain, first slice (sharper ground, ridges as one mass)

Branch `c/ai-456-terrain`, from main 24e0a614. Painted art only; `?art=classic` is drawn as before. Presentation only: no rule, map, save or checksum file changed.

## What changed

- `FirstMatchGroundDetail.cs` (new): 56 small pictures painted by code into one 512x512 atlas (tufts, clumps, pebbles, flowers, soil, road marks, leaf litter, ferns, rubble, reeds, surf, water glints, grass edges), laid flat on the ground in 16x16 cell chunks. Picked by cell and map id, so both seats and every reload see the same picture. Mines, quarries and bridges stay bare.
- `FirstMatchTerrainArt.cs` (painted path): finer ground canvas (longest side up to 1280 px), ragged but crisp borders, dark lines along path edge, bank, surf, wood hem and rock edge, flat colour patches.
- Ridges: one stone per rock cell (mirrored, sized, shifted by cell), fillers on the joints, peaks in runs, low on the side with open land behind, narrower on the rim. First Land's rock is now drawn from its cells too.
- Trees are mirrored by cell.
- Fixture `VerifyGroundDetail` (key `ground_detail=1`).

## Results (2026-12-27)

- Final code b4b0cec8, merged with main a7a82f21 (dee1a93f). One fixture run on it: `AI004_OPENING_FIXTURES_SUCCEEDED` with `ground_detail=1`, exit 0. Pins against `.tmp/pins-current.txt` (by then 1034 lines, a newer main): no new or changed line; only lines the newer baseline has and this tree does not (AI-306 group work).
- An earlier full run failed once in `hidden_buildings` ("an attacked enemy building keeps its strength"); the fixture passed alone and in both later full runs. Treated as flaky, cause not found.
- Download: 19.08 MB before, 19.10 MB final build (19.15 MB for this card alone on 24e0a614, +0.07 MB at most).
- Texture and mesh memory, worked out from the sizes (not measured on a device): ground canvas +1.2 to +2.1 MB, detail atlas 1.4 MB, detail meshes up to 1.9 MB, plus renderers for the extra ridge stones. About 6 MB at most.
- Frame time, desktop GPU (d3d11, uncapped, 360x640 at scale 2, three rounds): median 6.0 to 10.0 ms before and 6.1 to 8.6 ms after in the two clean rounds, so no difference above the noise. Software renderer: 66.7 ms before, 66.7 to 83.3 ms after, so the extra blending is visible where fill rate is the limit. Not measured on a phone.
- Match start: the ground paint takes about 2 to 3 times as long (desktop: 60-220 ms before, 190-430 ms after, more on a busy machine; the Expanded map up to 670 ms) and the detail 10-160 ms.

## Not verified

A real phone (frame time, memory, load time, daylight readability), an Android build, an online match (no rule or checksum file touched), two devices side by side, the Elf, Orc, Dwarf and Undead starts.

## Weak points

- The stones are still the same three painted rocks; a big mass reads as a boulder field, not as a cliff with faces.
- Rim stones and peaks hide a little of the open cell behind them (units show as outlines there).
- Surf and grass hems are repetitive at length; the water is otherwise unchanged.
- The forest trees themselves are unchanged (only mirrored).

## Exact next action

The user looks at the pictures in `.tmp-lab/ai456` and picks a landmark per map; the coordinator merges `c/ai-456-terrain` and has the frame time and load time checked on a phone.

## Landmark ideas (not built, for the user to choose)

| Map | A | B | C |
|---|---|---|---|
| First Land | A broken stone arch over the worn track at the middle pass | An old toppled boundary stone with a red ribbon | A dry well with a collapsed roof beside the track |
| Ashford Classic | The stumps of an older burnt bridge beside the ford | A leaning watch beacon (cold iron basket) on the west bank | A half-sunk mill wheel in the river |
| Ashford Expanded | A ring of seven standing stones in the middle meadow | A giant rusted anvil, the "first forge", by the road | A collapsed caravan with scattered wheel rims |
| Pinewatch Vale | A dead giant pine, white and bare, taller than the woods | A hunters' lookout platform on stilts | A woodland shrine with a stone lantern |
| Ironbreak Pass | A colossal cracked iron chain stretched between two ridges | A stone giant's face carved in the cliff | A sealed mine gate with timber braces |
| Twinmere Basin | A drowned bell tower poking out of one mere | A stone heron statue on the middle shore | A wrecked flat boat on a sand spit |

Each would have to stand on cells that are already impassable, or be flat, so it never looks walkable where it is not.

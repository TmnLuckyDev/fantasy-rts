# AI-456: terrain, first slice (sharper ground, ridges as one mass)

Branch `c/ai-456-terrain`, from main 24e0a614. Painted art only; `?art=classic` is drawn as before. Presentation only: no rule, map, save or checksum file changed.

## What changed

- `FirstMatchGroundDetail.cs` (new): 56 small pictures painted by code into one 512x512 atlas (tufts, clumps, pebbles, flowers, soil, road marks, leaf litter, ferns, rubble, reeds, surf, water glints, grass edges), laid flat on the ground in 16x16 cell chunks. Picked by cell and map id, so both seats and every reload see the same picture. Mines, quarries and bridges stay bare.
- `FirstMatchTerrainArt.cs` (painted path): finer ground canvas (longest side up to 1280 px), ragged but crisp borders, dark lines along path edge, bank, surf, wood hem and rock edge, flat colour patches.
- Ridges: one stone per rock cell (mirrored, sized, shifted by cell), fillers on the joints, peaks in runs, low on the side with open land behind, narrower on the rim. First Land's rock is now drawn from its cells too.
- Trees are mirrored by cell.
- Fixture `VerifyGroundDetail` (key `ground_detail=1`).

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

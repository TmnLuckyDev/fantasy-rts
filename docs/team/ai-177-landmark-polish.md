# AI-177 · Unity landmark and battlefield polish

Status: Implemented. Owner: Game Coder, with Art Director review at the next playtest milestone.

Base: Claude's `34667ae`, including milestone 5's wall ghosts (`d698611`) and map gathering fixes.

- Three original tree sprites with visible bark, roots, spreading broadleaf crowns and a conifer silhouette. The mine has a recessed opening, weathered timber, gold seams and rails. Rocks and the quarry use the same material palette. Generated with `node unity/scripts/export-reference-art.mjs --landmarks`. The higher-resolution sprites preserve the prior world footprint. Phaser uses its existing art.
- Loaded skirmish maps use a single shaded terrain overlay for banks, shallow water, planks and less uniform ground. Forest sizes vary deterministically. Resource positions, map collision and fog rules stay as set by the match.
- Walls and wall ghosts use authored masonry with faction trim. Scouts get light cloaks and a two-frame gait so their silhouette differs from the Footman's.
- The first portrait capture showed mine doors clipped at the ground/fog plane. The follow-up places the bottom of the billboard above both planes and applies the anchor cell's visibility to the whole sprite. The fixture and a fresh browser capture verify the follow-up.

Visual acceptance: in a portrait match, locate the mine and trees at default zoom, then preview and place a wall line. Confirm the landmarks remain distinct, the previews align with their cells, and the trees leave units and paths readable. Use First Land and Ashford Crossing for the milestone.

Checks: all eight textures generated and the broadleaf, conifer and mine exports inspected. The final Unity 6000.6.5f1 Windows batch passes 420 checks, including AI-178. The compared opening and skirmish markers match the milestone 5 baseline. Final WebGL build at `ab5102a` boots First Land and Ashford Classic at 412×839 (Chromium touch emulation). Both reach tick 20. First Land's visible mine emits `AI110_TAP kind=Gather x=2 y=9 units=1` from a portrait tap. Captures are in `unity/Logs/ai177-final/`.

Preview: `http://127.0.0.1:4222/` from `.tmp/ai177-final-serve/Builds/Web`. Compressed WASM SHA-256 `562722ABF0C0B4E4977F27167C45739A7079409F8491C7FB73F1F5ED870C730A`. To restart, use `node .tmp/ai177-final-serve/scripts/serve-web.mjs 4222`.

Exact next action: place a wall line near an Ashford grove at phone zoom and check that its ghost and finished sprite both read clearly.

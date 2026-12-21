# AI-312d: environment props in Unity behind ?art=atlas

Checkpoint 2026-12-21 (Game Coder). Branch c/ai-312d-unity from 79d2a18. Status: done, one fixture run, one dev web build (port 4252).

- Imported trees, rocks, sites, decor atlases + JSON + shadows from c/ai-312-props 95016a7 into `unity/Assets/AshAndIron/Art/Wave2/Env/Resources/` (Wave2AtlasImporter settings). Cliffs not imported; tree_autumn skipped (default_set false).
- `Runtime/FirstMatchEnvArt.cs`: props (hash-picked tree, rock variant), mine 2-frame glow loop, depleted mine/quarry and tree stump from `FirstMatchDeposits.Exhausted`, sparse decor (about 1 cell in 16, off roads, water, rocks, forest, deposits and within 3 cells of any building), baked shadow ellipses, fog dimming. Scale = BuildingScale x JSON draw_scale.
- Y-sort: atlas units, buildings and props use sorting order 10 with `SpriteSortPoint.Pivot` on the camera custom axis. `?ysort=0` (dev only) restores the old order for before/after.
- Showcase gate: `FirstMatchBuildingShowcase.On` needs `Application.isEditor || Debug.isDebugBuild`; the runtime also skips it when a session (networked) match runs. `ASH_DEV_BUILD=1` makes `BuildWeb` a development build (BuildOptions.Development); without it the build is release and ignores `?bshow`. Showcase now adds a Peasant and two Footmen around the Hall for the sort proof.
- Terrain: atlas mode multiplies the painted ground by 0.54 (`FirstMatchEnvArt.TerrainValue`).
- Grass luminance (Rec.709, 412x915 capture, visible open grass): default art 0.41 to 0.54; atlas mode 0.22 to 0.28 (mean about 0.26). Footman mean 0.417 (gates.json), so Footman-vs-grass is about 0.14 or more.
- Fixture: AI004_OPENING_FIXTURES_SUCCEEDED, 574 pins, no diff against .tmp/pins-current.txt.
- Shots: `docs/team/ai-312d-shots/` (base, wide, sort-before, sort-after).

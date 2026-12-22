# AI-325 gatherers face their work and swing the right tool

Status: done, one fixture run, dev web build checked (not frozen).

- Presentation only. `FirstMatchAtlasArt.Apply`: a worker with a Gather order, `harvestSite > 0` and no cargo faces the deposit cell (tree, mine, quarry) through the existing `Facing` axis hysteresis (S/E/N plus flip). Clip by resource: wood `gather_wood`, gold and stone `gather_mine`, otherwise the `gather` alias (also when the site is unknown, e.g. the Quantum view shell, which carries neither `harvestSite` nor `resource`). Walking and carrying keep their clips. Build keeps the `gather` alias.
- `AshAndIronPresentation`: with atlas art a gold worker no longer walks into the mine and fades; it stays out and swings the pickaxe at the mine (default art unchanged).
- Art: Peasant and Orc Peon atlas png/json/mask from `.tmp/ai-324` (mask_p8 not used by Unity, not copied; Human shadow identical), `sites_atlas.png/json` from AI-312 at 0a405c6 (`sites_shadow.png` identical). `mine_idle` is one still frame; `FirstMatchEnvArt.Tick` skips non-looping variants, so no glow loop plays.
- Fixture key `gather_clip=1` (`FirstMatchFixtureVerifier.GatherClip.cs`).
- Validation: `RunOpeningEconomy` exit 0, marker incl. `gather_clip=1`; `^AI\d+` pins minus NAV_BUDGET and marker: 587 lines vs 574, the only difference is 13 `AI308_ROW/TOTAL` lines already printed by main since AI-308 (pins-current predates them); the 574 older lines are identical (0 diff). Web: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=57581082`, port 4250, `check-web.mjs --mobile ?art=atlas` PASS.
- Captures (412x915, dev build `?art=atlas`, HUD Workers then Wood/Gold, Pixel-like Chromium swiftshader): `unity/Logs/ai325-shots/` (human-wood-*, human-gold-*, orc-peon-wood-*, orc-peon-gold-*, gold-mine-crop.png). Scripts: `unity/scripts/shot-ai325.mjs`, `probe-ai325.mjs`.
- Weak spots: Quantum/PvP view shell has no `harvestSite`/`resource`, so there gatherers keep the `gather` alias and no facing; a worker queued beside a full deposit plays the alias; `?oshow=1` did not spawn its showcase in this build (not investigated); gold workers no longer vanish into the mine with atlas art (design call for the art director).
- Next: art director review of the captures on port 4250.

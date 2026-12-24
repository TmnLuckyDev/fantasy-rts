# AI-442: Dwarf soldiers, worker tools and shots you can read

## Checkpoint 2026-12-24 (Game Coder)

Status: done on `c/ai-442-import`, not merged, not pushed. Art sources are on `c/ai-442-render`.

### What the player sees
- Dwarf soldiers are told apart by outline: Ironbreaker (round shield, bearded axe), Stoneguard (tower shield, tall plume, mace), Hammerguard (long square maul), Thunderer (long gun), Gunner (swept bow arms, back cape). Skin, beard and iron are no longer orange; the seat colour sits on shields, plumes, tabards and capes. The build is as stocky as before.
- Delver carries a small hand pick with leather shoulders. Thrall carries a short grave spade, blade down, which no longer reads as a bow.
- Projectiles are bigger, turn along their flight path and have a tapered trail in the shooter's seat colour. Towers have their own shot per race (`tower_stone`, `tower_iron`, `tower_thorn`, `tower_skull`). Arrow and magic hits are 1.3x larger. Rules, flight time and damage are unchanged.

### Changes
- Runtime: `FirstMatchFxArt.cs`, `FirstMatchCombatFx.cs`. Editor: `FirstMatchFixtureVerifier.FxArt.cs` (new key `shots_read=1`).
- Atlases: Dwarf (all), `un_thrall`, `fx_atlas`.
- Render branch: the `ai-375` build clips were merged in first (without that the gather/build clips could not be re-rendered); `d_post.py` no longer warms Dwarf greys to brown; `art/run442.sh` rebuilds the units, `art/effects/paint_fx.py` the effects.
- `art.ts`, `battle.ts`, `export-reference-art.mjs` and Phaser `src/` are untouched; `?art=classic` code path is untouched.

### Evidence
- Fixtures on the final tree (`unity/Logs/ai442-fix3.log`): exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED` with `painted_fx=1 painted_fx_abilities=1 shots_read=1 gather_clip=1 site_dressing=1 damaged_cloth=1`. Pins: 790 lines, no difference from `.tmp/pins-current.txt`.
- Web build (`unity/Logs/ai442-web3.log`): exit 0, `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=22409443`.
- Download against the AI-440 build: `Web.data` 13,733,870 to 13,700,055 (-33,815), `Web.wasm` 8,570,322 to 8,571,075 (+753), net -33,062 bytes (limit +1,048,576).
- Texture memory, counted as uncompressed RGBA32 for colour plus mask: -1,859,584 bytes (Delver and Thrall atlases shrank; effects atlas +172,032).
- SHA-256 `Web.data` d05c9f854ffb5745e6f759a407f953a630e148cb50abf986e245c49cc705df23, `Web.wasm` 240c94faf3ed4ed43d3abe42472ca65cf8c352334445bb15f0bfd0e5c19ca7a3.
- Cell size, pivot, draw scale, clip names, frame counts, timings and impact frames are identical to the base atlases.
- Screenshots (not committed): `.tmp/ai-442-shots/` (`before.png`, `after.png`, `far.png`, `seats.png`, `fx.png`, `final-build.png`, `final-units.png`, `final-units-far-gray.png`, `final-workers.png`, `s-ten-*.png`, `s-tower-*.png`). Headless Chromium, software rendering, touch, 412x915 DPR 2, port 4282, staged saves; no page errors.

### Not verified
- No phone or emulator, no real GPU, no live online seats.
- Hammering and carried-load animations were checked as frames and stills, not watched as motion in a match.
- `?art=classic` was not captured.
- The tower, volley and worker motion captures were made before the last weapon shortening and the Delver shoulder change; those changed atlases only.

### Weak
- Hammerguard: the hammer head is slightly cut at the cell edge in two back-facing attack frames (up to 27 px on the edge in the 2x render). Ironbreaker has the same in two frames (9 px).
- In a tight column of Thunderers the long barrels stack into one vertical pattern.
- Thunderer and Delver show little team colour on the dark seats.
- Dwarf buildings and the cannon are still largely orange/tan (not part of this card).
- Carried loads were not enlarged. Volleys were only tested at about 4 cells range.
- Process: three bakes overlapped once, so up to three Blender processes ran at the same time, against the one-at-a-time rule.
- Three Unity fixture runs and Web builds instead of one, because the pictures showed clipped weapons and then the shoulder problem.

### Next action
Coordinator merges `c/ai-442-import` into `ai-004-first-unity-match`.

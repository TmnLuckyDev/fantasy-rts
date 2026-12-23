# AI-407 Release the painted atlases that are not in the match

Status: done, ready for merge (2026-12-23). Branch `c/ai-407-release-atlases` from a647c9b1, not pushed. Presentation and import settings only; no rules change.

## What changed

- When a new match starts or a saved one is loaded with a different pair of races, everything made from the other races' atlases is released before the new ones load: colour, mask and shadow textures, sprites, seat materials, HUD portraits, the tap test's alpha copies and the effect and view records that pointed at them. A released race loads again when it returns. The same pair (either seat order, rematch) releases and loads nothing. The menu releases nothing; it happens at the next match.
- The atlas JSON is unloaded after it is parsed.
- Team masks are imported on WebGL as R8 (40 atlases whose mask only uses red) or RGBA4444 (53 atlases, every value a multiple of 17). Both are lossless: all 93 imported masks were read back through the GPU (Direct3D 12) and compared with the PNG, 0 different. A future mask with other values stays RGBA32. This rewrites one line in each of the 93 mask `.meta` files.

Files: `Runtime/FirstMatchAtlasArt.cs`, `Runtime/FirstMatchRuntime.HudPolish.cs`, `Editor/Wave2AtlasImporter.cs`, `Editor/FirstMatchFixtureVerifier.cs`, new `Editor/FirstMatchFixtureVerifier.ReleaseAtlases.cs`, 93 `Art/Wave2/**/*_mask.png.meta`. The importer has `GetVersion`, so an existing Library reimports textures once.

## Validation

- `FirstMatchFixtureVerifier.RunOpeningEconomy`: exit 0, `AI004_OPENING_FIXTURES_SUCCEEDED ...` with the new key `art_release=1`.
- Pins: 689 against `pins-current.txt` (689), `AI302B_ATLAS_LOADED ms=*` masked, `AI137_NAV_BUDGET` and the marker left out, both sorted: no differences.
- `art_release` runs nine matches with changing and mirrored races in one presentation. After the first frame and after a unit and a building die, only the two races hold textures, materials, sprites or portraits, and every enabled sprite renderer resolves.
- Web build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=18788340`. `Web.wasm.unityweb` SHA-256 4f97e69a7a5fbbeed7422cb5a19952fa5c1facf09c10dcf83c9af45cf8c8dc85, `Web.data.unityweb` 9a5f3999ea045f750ac286d6c9fd56c326b1a67ef0e4f8a8bb47c1d1042f7ce4.

## Memory and time, before and after

Headless Chromium, 412x915, DPR 2, emulated touch, `?artstats=1`, Intel UHD 630 (D3D11), Windows 10. "Before" is the AI-400b Web build (38804dc3, port 4268), "after" is this branch (port 4269). Driver: `unity/Logs/mem/mem.mjs` (not committed), the AI-409 series plus a reload and RESUME. "MiB" is Unity `Texture.currentTextureMemory`. "World" is from the tap on PLAY or NEW MATCH to the first frame that looks like the finished view.

| # | Match (player) | Before MiB | After MiB | Fresh match, after | Before world ms | After world ms |
|---|---|---|---|---|---|---|
| 1 | Human | 101.6 | 74.0 | 74.0 | 688 | 644 |
| 2 | Elf | 168.4 | 84.5 | 84.5 | 511 | 446 |
| 3 | Undead | 232.4 | 82.9 | 82.8 | 491 | 470 |
| 4 | Dwarf | 282.1 | 73.9 | 73.8 | 436 | 471 |
| 5 | Human | 282.1 | 74.1 | 74.0 | 394 | 443 |
| 6 | Orc | 282.1 | 74.1 | 74.0 (Orc v Human) | 415 | 401 |
| 7 | Elf | 282.1 | 84.6 | 84.5 | 403 | 455 |
| - | Reload, RESUME (Elf) | 118.4 | 84.5 | 84.5 | 573 | 567 |

- Target met: after any match in the series, texture memory is within 0.1 MiB of a fresh match with the same two races.
- A fresh match is 17 to 34 MiB lower than before because of the masks. Data download is about 290 kB smaller.
- The first PLAY on a fresh page took 701 to 844 ms before and 641 to 708 ms after.
- The cost of releasing: a race that was released loads again. Where "before" had everything cached (matches 5 and 7), the load frame goes from about 10 ms to 56 to 66 ms and the world appears about 50 ms later. A rematch with the same pair is unchanged.
- The browser-side GL estimate counts RGBA4444 as 4 bytes, so it was not used for the mask saving.

## Part 2: formats

CPU copies: none. All 282 textures under `Assets/AshAndIron` are imported with Read/Write off; the tap test reads alpha back from the GPU per tapped frame.

Painted texture memory per race, RGBA32: colour Human 23.5, Orc 24.9, Dwarf 24.7, Elf 33.3, Undead 31.9 MiB; masks were the same again before this card (now about half or a quarter). Shadows are about 0.2 MiB per race, one colour (18,13,10) with varying alpha; a single-channel version needs a tint or shader and is not worth it.

Lossy formats on five colour atlases (whole atlas, Unity editor compressor, Best; per visible pixel, largest channel difference):

| Format | Bits per pixel | RMSE | Pixels off by more than 16 | Seen at zoom |
|---|---|---|---|---|
| ASTC 4x4 | 8 | 0.6 to 1.7 | 0 to 0.1 % | practically identical |
| ASTC 6x6 | 3.6 | 2.3 to 6.3 | 0.5 to 7.3 % | smeared edges, small outline changes |
| ETC2 RGBA8 | 8 | 3.1 to 5.6 | 0.6 to 5.4 % | block patches, off-colour outline pixels |
| DXT5 | 8 | 3.2 to 6.6 | 1.1 to 8.7 % | block patches |
| RGBA4444 | 16 | 6.1 to 7.4 | 0 % | every pixel shifts, purple and grey patches on flat areas, red-brown outlines |

Pictures (not committed): `unity/Logs/lossy/phone-units.png`, `phone-buildings.png`, `detail.png` in this worktree; numbers in `check.txt`.

Web support: the Unity 6 manual (Web, "Texture compression in Web") says one Web build carries one compression format, an unsupported format is decompressed at run time and uses more memory, and two formats need two builds whose data file the page template picks (DXT for desktop, ASTC for mobile). From general knowledge, not from the manual and not tested: in WebGL 2, ASTC, ETC2 and DXT are all optional extensions; current Android and iOS browsers have ASTC and ETC2 but usually not DXT, and desktop browsers usually the reverse.

Recommendation: do not use lossy formats. Make a follow-up card for a palette instead. Every one of the 97 colour atlases has at most 48 visible colours, so an R8 index texture plus a small palette is lossless, works in every WebGL 2 browser with one build, and costs 8 bits per pixel like ASTC 4x4. That is about 18 MiB saved per race (Human against Orc about 36 MiB). It needs work in the importer, `TeamSprite`, the occlusion shaders (they read alpha from the colour texture), the tap test, portraits and the placement ghost, which now uses the default sprite shader. If a palette is rejected, ASTC 4x4 in a second mobile build is the next choice.

## Not verified

- Physical phone, Android or iOS browser, real touch, texture memory and load time on phone hardware. A reload will take longer on a phone than the 60 ms seen here.
- Mask formats on a phone GPU (the read-back was Direct3D 12; in WebGL the seat colours were checked by eye at match start).
- Death ghosts, rubble and portraits after a release in the browser (covered by the fixture only).
- Android player builds still import masks as RGBA32.

## Next action

Coordinator: merge `c/ai-407-release-atlases`; then decide on the palette card.

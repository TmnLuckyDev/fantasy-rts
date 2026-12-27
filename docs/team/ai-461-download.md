# AI-461: smaller Web download

**Coordinator, 2026-12-27:** the size-optimised LTO link described below crashed the page (`RuntimeError: unreachable`) each time an online match started. It is replaced by the plain size mode: 19,081,771 bytes in total, online start and rematch pass on that build.

2026-12-27. Branch `c/ai-461-download`, code commit `6d465b83`, main `0376c4f3` (AI-462) merged in `7d935188`.

## Result

22.5 MB is now 18.7 MB (-3.8 MB, -17 %; decimal MB, all files of the build). **The goal of 16 MB is not reached**, and I found no way to reach it inside this card without a clear cost.

| File (bytes) | Before (main, gzip) | After |
| --- | ---: | ---: |
| `Web.data.unityweb` | 13,749,968 | 12,500,683 |
| `Web.wasm.unityweb` | 8,626,392 | 5,975,021 |
| `Web.framework.js.unityweb` | 80,055 | 70,083 |
| `Web.loader.js` (now holds the Brotli decoder) | 48,779 | 118,806 |
| `index.html` | 9,479 | 9,479 |
| **Total** | **22,514,673** | **18,674,072** |

Changes:

- Brotli instead of gzip, decompression fallback kept (about -3.2 MB net).
- wasm linked with `WasmCodeOptimization.DiskSizeLTO` (-0.5 MB). This is a Library setting, set in `FirstMatchWebBuild`; `AI290_OFF=lto` skips it.
- `Wave2AtlasImporter` writes transparent black into fully transparent pixels of the colour and shadow atlases and no longer bleeds colour into them (-0.1 MB). 192 `.png.meta` files changed `alphaIsTransparency` 1 to 0.

## Host: must be configured before a release

The notes of AI-292 (checkpoint) say the public static site sends `.unityweb` files with `Content-Encoding: gzip`. **With this build that header must become `br` or be removed.** A `gzip` header on a Brotli file stops the game from loading.

- No header: works everywhere; the JavaScript decoder unpacks the files.
- `Content-Encoding: br` (plus `Content-Type: application/wasm` for the wasm file): the browser unpacks them and a start is faster. Browsers accept `br` only over HTTPS or localhost.

## Load times

Measured before the AI-462 merge (file sizes differ by under 0.05 %). Time until Unity is ready, fresh profile, headless Chromium at 360x640, median of 3, local server. The "slow" rows emulate 10 Mbit/s with 4x CPU slowdown.

| Server | Before | After |
| --- | ---: | ---: |
| localhost, no header | 2.0 s | 2.7 s |
| localhost, with header | 0.6 s | 0.7 s |
| slow, no header | 21.1 s | 18.0 s |
| slow, with header | 20.2 s | 17.4 s |

`SERVE_ENCODED=1 node unity/scripts/serve-web.mjs <port>` serves `.unityweb` with the header.

Frame time in a running match at 4x CPU slowdown, four alternating pairs: 40.9 ms before, 40.0 ms after (noise; the size optimisation shows no slowdown).

## Checks

On the merged tree (`7d935188`):

- Clean Web build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=18674072`.
- Fixtures: `AI004_OPENING_FIXTURES_SUCCEEDED`, 864 pin lines, identical to `.tmp/pins-current.txt`.
- Browser, 360x640, with and without the header: menu, PLAY NOW, painted art (86 atlas loads), save, reload, RESUME, `?art=classic`, no console errors.

## No visible pixel changed

`cmp.mjs` unpacks `data.unity3d` of the main build and of the final build and compares every shipped texture by name:

- 331 textures in both. 149 are byte-identical (all team masks among them).
- 182 differ: all 118 colour atlases and 64 shadow textures. 47,957,088 pixels compared: **0 differ where alpha is above 0, and no alpha value changed.** 23,007,653 fully transparent pixels changed their hidden colour.

Edges cannot pick up the hidden colour: every atlas is sampled with point filtering and has no mipmaps (the importer, and `filter=Point` in the load lines), so no sample mixes neighbouring texels. The portraits and lobby halls are rendered through `TeamSprite`, which discards transparent texels, so the filtered render textures get the same input as before.

In the game, the pre-merge build against main, hero set to Aldren: hero list and lobby are identical (0 different pixels). Seven match views (start, hall selected, army, workers, recruit) look the same; their pixel counts differ by animation timing, about as much as two runs of main differ from each other, so the texture comparison above is the proof, not the screenshots. The mouse wheel steps in the script did not change the zoom, so zoomed views were not compared.

Pictures and scripts: `unity/Logs/ai461/` (not committed).

## Seen on the way (also on main, not changed)

After picking a hero in the list, the first tap on PLAY NOW did not start the match in the scripted runs; the second did. Without a hero pick one tap is enough. Worth a small card; not checked by hand.

## What fills the download

Textures are 255 of 257 MB of uncompressed user assets (colour atlases about 180 MB, team masks about 70 MB). Inside `data.unity3d` they are LZ4 packed, which limits what Brotli can gain on top. Nothing large is shipped unused: the biggest non-atlas asset is the lobby diorama (1.25 MB uncompressed).

## Tried and dropped, or not tried

- **Data file without LZ4, Brotli over raw pixels.** Measured offline on the old data: about 10.2 MB instead of 12.6 MB, so roughly 16 MB in total or a little under. Dropped: the data file stays in browser memory, so this should add about 250 MB of memory on a phone (not measured).
- **Atlases as PNG bytes decoded at load.** About 7.5 MB of indexed PNG before the rest of the data; no clear gain, and it needs a new loader and decoding during play. Estimate only.
- Engine module removal: not tried. Engine code stripping is already on and managed stripping is already High.

## Ways to reach 16 MB (need a decision)

1. Download the atlases of the other races when a match needs them. This is the largest possible gain, but the lobby draws all five halls and offline and online start both change. Not measured.
2. AI-412 palette textures (out of scope here).

## Not verified

- A real phone, Safari/iOS and Firefox (the JavaScript Brotli path there).
- An online match (needs the app id; the coordinator runs it). No Photon file or setting changed.
- The public host's header setup; the public site was not loaded.
- The other four races on screen (their textures are covered by the comparison above) and an Android build (the importer change applies to all platforms).
- A zoomed-in view in the browser.

## Next action

The coordinator sets or removes the `.unityweb` header on the host together with the release of this build, then runs one online match on it.

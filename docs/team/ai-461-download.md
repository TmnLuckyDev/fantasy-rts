# AI-461: smaller Web download

2026-12-26. Branch `c/ai-461-download` (from main `24c95640`), code commit `6d465b83`.

## Result

22.5 MB is now 18.7 MB (-3.8 MB, -17 %). **The goal of 16 MB is not reached**, and I found no way to reach it inside this card without a clear cost.

| File (bytes) | Before (main, gzip) | After |
| --- | ---: | ---: |
| `Web.data.unityweb` | 13,749,968 | 12,498,062 |
| `Web.wasm.unityweb` | 8,626,392 | 5,981,138 |
| `Web.framework.js.unityweb` | 80,055 | 70,083 |
| `Web.loader.js` (now holds the Brotli decoder) | 48,779 | 118,806 |
| `index.html` | 9,479 | 9,479 |
| **Total** | **22,514,673** | **18,677,568** |

Changes:

- Brotli instead of gzip, decompression fallback kept (about -3.2 MB net).
- wasm linked with `WasmCodeOptimization.DiskSizeLTO` (-0.5 MB). This is a Library setting, set in `FirstMatchWebBuild`; `AI290_OFF=lto` skips it.
- `Wave2AtlasImporter` writes transparent black into fully transparent pixels of the colour and shadow atlases and no longer bleeds colour into them (-0.1 MB). 192 `.png.meta` files changed `alphaIsTransparency` 1 to 0.

## Host: must be configured before a release

The notes of AI-292 (checkpoint) say the public static site sends `.unityweb` files with `Content-Encoding: gzip`. **With this build that header must become `br` or be removed.** A `gzip` header on a Brotli file stops the game from loading.

- No header: works everywhere; the JavaScript decoder unpacks the files.
- `Content-Encoding: br` (plus `Content-Type: application/wasm` for the wasm file): the browser unpacks them and a start is faster. Browsers accept `br` only over HTTPS or localhost.

## Load times

Time until Unity is ready, fresh profile, headless Chromium at 360x640, median of 3, local server. The "slow" rows emulate 10 Mbit/s with 4x CPU slowdown.

| Server | Before | After |
| --- | ---: | ---: |
| localhost, no header | 2.0 s | 2.7 s |
| localhost, with header | 0.6 s | 0.7 s |
| slow, no header | 21.1 s | 18.0 s |
| slow, with header | 20.2 s | 17.4 s |

`SERVE_ENCODED=1 node unity/scripts/serve-web.mjs <port>` serves `.unityweb` with the header.

Frame time in a running match at 4x CPU slowdown, four alternating pairs: 40.9 ms before, 40.0 ms after (noise; the size optimisation shows no slowdown).

## Checks

- Clean Web build: `AI018_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=18677568`.
- Browser, 360x640, with and without the header: menu, PLAY NOW, painted art (86 atlas loads), save, reload, RESUME, `?art=classic`, no console errors.
- Start picture with the hero set to Aldren: hero list, menu and match start are identical to main, 0 different pixels. ("Pick for me" chooses a random hero, so unpinned runs differ in that one unit.)
- Fixtures on `6d465b83`: `AI004_OPENING_FIXTURES_SUCCEEDED`, 864 pin lines, identical to `.tmp/pins-current.txt`.
- Pictures and scripts: `unity/Logs/ai461/` (not committed).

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
- Pixels of the other four races (only Human against Orc was compared) and an Android build (the importer change applies to all platforms).

## Next action

The coordinator sets or removes the `.unityweb` header on the host together with the release of this build, then runs one online match on it.

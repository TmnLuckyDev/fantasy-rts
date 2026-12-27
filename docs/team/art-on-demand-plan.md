# Race art on demand · AI-467

Complete | Owner Codex | Source `dfdbbc8e` | Unity 6000.6.5f1 WebGL | Depends on AI-461 and AI-452/459/463. Pilot **one LZ4 AssetBundle per race, served with HTTP Brotli**.

## What is in the 12.5 MB data file?

Decimal MB. First download is **19.08 MB**, with **12.50 MB** of packed data from [AI-461](ai-461-download.md).

| Data group | Imported payload MB | Brotli on raw payload MB | Estimated share of 12.50 MB |
| --- | ---: | ---: | ---: |
| Human | 46.85 | 1.63 | 1.59 |
| Orc | 52.38 | 1.85 | 1.80 |
| Dwarf | 51.39 | 1.79 | 1.75 |
| Elf | 57.82 | 1.78 | 1.70 |
| Undead | 54.25 | 1.83 | 1.76 |
| Shared art, including classic fallback | 4.03 | ~1.27 | ~1.20 |
| Sounds, 34 WAV TextAssets | 0.65 | 0.55 | ~0.55 |
| Rest, including atlas JSON, maps, shaders, scenes, engine assets and IL2CPP metadata | — | — | ~2.15 |

Node 24.18.1 decoded 284 race PNGs in `Wave2/*/**/Resources` using IHDR sizes and WebGL imports (63x25 to 640x1948, 2048 cap, no NPOT scaling or mipmaps). Packed RGBA32 colour/shadows and RGBA4444 or R8 masks, cleared hidden RGB as in AI-461 and ran Brotli q6 with a 22-bit window. Shared uses older imported textures, including DXT1 dioramas at 2048x1024 and 512x1024.

Calibrated against `6eb3c1d6:Build/Web.data.unityweb` from Git. Matched 329 textures and 34 sounds by serialized name and size, assigned LZ4 tokens by output range, then ran Brotli q9 per group. Groups summed to 13.70 MB versus 13.67 MB together. Raw-pixel Brotli understated old packed race shares by 5-7%. Scaled old shares to AI-461, estimated sound directly and took the rest by subtraction. Allow roughly +/-15% per race for import and compression differences. The AI-461 binary and a split build were unavailable here.

## Three WebGL options

Cold estimates include 0.25-0.45 MB for previews with either split. Totals assume each file is fetched once per release.

| Option | Wire bytes and match wait | Memory, failure, cache and tests |
| --- | --- | --- |
| **Separate AssetBundles** | Menu ~10.7–11.0 MB, saving ~8.1–8.4 MB. ~1.6–2.0 MB per cold race, or ~2.6–3.2 s for two at 10 Mbit/s before latency and loading. Through first two-race match ~14-15 MB. All five ~19.3–20.5 MB total. | Preserves formats and clips. Web holds the LZ4 archive plus loaded textures and decompresses on the main thread. Release old views and packs. Use same-origin URLs, HTTP `Content-Encoding: br` and Unity `cacheControl` set to `immutable` for hashed bundles. Gate both seats on readiness. Adapt Resources fixtures to an editor provider. |
| **Separate PNGs with UnityWebRequestTexture** | Same menu saving, plus loader overhead. The 284 source PNGs total **8.24 MB**, 1.52–1.73 MB per race. All five ~19.0–19.4 MB including metadata and loader allowance. Similar raw transfer time, with 56–58 requests per race plus decode/upload. | Use normal HTTP caching, bounded request concurrency, no mipmaps and non-readable textures. At RGBA32, sheets take 62–86 MB per fully loaded race versus 47–58 MB imported, before decode buffers. Preserve point filtering, linear masks and frame geometry explicitly. Same failure and online gate as bundles. Editor/provider fixtures plus a PNG pixel, mask and tap-picking check. |
| **Current Resources** | 19.08 MB upfront and across all races. Match start has local preload and upload only. | Packed data stays in browser memory. Existing preload/release limits live race textures. Data Caching is enabled. After boot, local play and resume need no art request. Cold boot needs the base files. Existing online READY and fixtures work as today. |

For either split, show loading progress and offer Retry on failure before match start. Offer Cancel and a cached matchup for local play, and preserve saves. Offline cold boot or cache misses can block play. Online, freeze the configured pair and hero choices. Each client publishes READY after verifying both packs and preparing opening art. The host waits for both seats. Gate auto-ready rematches and reset on failure, cancellation or room change. Fetch on play, resume or room entry. Versioned immutable URLs limit repeat host traffic. [Unity 6.6 bundles](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/building-distribution/assetbundles), [Web cache](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/develop/caching), [Web memory](https://docs.unity.com/en-us/engine/6000.6/manual/platform-specific/webgl/develop/memory), [GetTexture API](https://docs.unity3d.com/ja/6000.0/ScriptReference/Networking.UnityWebRequestTexture.GetTexture.html).

## Keep at launch and stage the change

Keep the lobby background, UI, fallbacks, five soldier thumbnails, any hall thumbnails used by menus, and both hero portraits, names and rules per race. Pick for Me rolls once at launch. Resume uses the saved hero. Both heroes' animations go in their race pack. Keep shared map/FX art, shaders and sound in base.

1. Bake menu thumbnails and use them in `FirstMatchAtlasArt.MenuHalls.cs`, `FirstMatchFlow.cs` and `FirstMatchFlow.Hero.cs`. Extend MenuHalls and HeroPick fixtures for all races. Allow 0.25–0.45 MB added.
2. Add async preparation in `FirstMatchAtlasArt.cs`, local play/resume in `FirstMatchFlow.cs` and gate READY/rematch in `FirstMatchFlow.Online.cs` and `QuantumMatchDriver.cs`. Test with a slow/failing provider and run HeroPick, Recovery and two-client rematch. Savings 0 MB until extraction.
3. Pilot Human via `FirstMatchWebBuild.cs` and `WebGLTemplates/AshIron/index.html`. Export only that race's match textures and clips, exclude duplicates from Resources and keep shared dependencies in base. Route ArtDefault/TapPick fixture lookups through the editor provider. Check ArtByRace, ReleaseAtlases, build manifest, cold/warm bytes, 404/offline, mobile memory and online start/rematch. Expected ~1.6 MB gross base saving.
4. Expand the build export and race catalog to all five. Run opening and two-client gates, test race-switch release and measure menu, first match and all-five bytes. Expected ~7.0 MB further base saving. Keep plain DiskSize linking.

Actual bundle sizes, loading stalls, phone memory, cache behavior across browsers and public host headers await the coordinator's gates. **Next action** is to run `FirstMatchWebBuild.BuildWeb` on `dfdbbc8e` and record cold menu bytes as the pilot baseline.

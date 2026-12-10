# AI-151 Scale lab v1 (Game Coder)

Spec: [ai-150-scale-architecture.md](ai-150-scale-architecture.md) (AI-151 card, sections 2.7-2.16), with the rulings in [ai-154-battalion-rules.md](ai-154-battalion-rules.md) and AI-150a.

The lab is a separate URP project at `unity/ScaleLab/` (Web/WebGL2 only), with the core in the embedded package `com.ashandiron.scale`. The main project's `unity/Assets`, `unity/Packages` and `unity/ProjectSettings` are untouched: `git diff --stat` is empty after every pick. All art is original and procedural.

## Status per milestone

| Milestone | Status | Branch commit | Frozen build (worktree `.tmp/ai151-scalelab-20261207/unity/ScaleLab/Builds/`) |
|---|---|---|---|
| S1 empty build, HUD, ladder sizes, SEND/COPY/SHOW/SAVE, LAN server | Done | 2f0766c | `S1`: wasm.gz `73d4f64e0d3f65d0b5b658f4759d25dd005e360446082cd02c0cbb8744b75325`, data.gz `5699d8f6531189345b60bf01d2a5aa30f19b76af8a1ac029266c9b95044ef158` (source cfc4d8b, clean) |
| S2 VAT format v1, instanced army, self-test | Done | 79944c1 | `S2`: wasm.gz `877b873a6a86662c631370a9da33cc8f1c8c997f4b665c1523db3e35211a7dc3`, data.gz `58fb745876e198f3e76aa7adfef5ad820703fde990d020742b585e56bbefdb7a` |
| S3 deterministic sim, flow fields, spatial hash on scale-ford | Done | 2b1f4f6 | `S3`: wasm.gz `963f5736e936ef3217718172dede2f6b8c65b303a04137f7313a368aff8acd74`, data.gz `1354dda40f3ebb261b8d156cf0c7f623a5958d8b1b16eaa46d3e4f1394a571ac` |
| S4 battalion script W1-W5, field queue fix | Done | eda8bcd | `S4`: wasm.gz `36c03eb9f7037f53025d163d5b53f062a66f86ffb922d39121f1c36065c7c47e`, data.gz `559e0fbbad8a7cf971a35935f63ee3c72bc313131b86e74503a6c131b30e5f83` |
| S5 cheap good looks | Done | 490fc52 | `S5`: wasm.gz `f942dedafaa35b6237ad1379ee1f7280a670c264d35bca48b7890daa1d928057`, data.gz `93ae530d9a3d5c0925c3401420273364759fcb06cf2bcf495b4d5ce954c87bdb` |

The S2-S5 builds were made from the worktree before each commit, so build-info says `dirty=1` against the previous SHA; the content equals the listed commit. Each build export records `version` (`ai151-s2` ... `ai151-s5`).

## What the lab does

- **Sizes** 64/200/500/1000, seed 150 (−/+ in the HUD); `?size=&seed=&ticks=&auto=1&autosend=1&rs=&cam=free&looks=0&layer=`.
- **Sim** (S3/S4): an integer SoA sim at 20 Hz in milli-cells.
  - Swap-remove with stable IDs; FNV state hash every 100 ticks.
  - Spatial hash of 2×2-cell buckets: own bucket first, then a capped 48-candidate spiral.
  - Flow fields: 16-slot LRU, 2 builds per tick, stale-first rebuild, invalidation by reach box.
  - AI-154/AI-150a scan phase `(tick + stableId) % 4`; attacks are never staggered; immediate rescans on kill, order, hit and spawn.
  - Sustain respawn after 40 ticks. `largeBattle` is fixed on at every size.
- **Script** W1 HOLD 0-600, W2 MASS-MOVE 600-1400, W3 CLASH 1400-2600, W4 RETREAT 2600-3200, W5 PAN 3200-3600.
  - W2: every battalion attack-moves to the far bank at its column. Rows step back 0.9 cell inside one 4×4 key block, so each column shares one field (10 fields at L1000).
  - W2 also walls the west bridge at tick 1000 and reopens it at 1200.
  - W3 issues no new order; the armies meet on both bridges.
  - W4: the two south battalions nearest the ridge gap retreat through it, and the first north battalion switches Line → Compact.
- **Render** (S2):
  - VAT format v1: RGBA32F positions, RGBA8 normals, vertex index in `uv1.x`, `COLOR.a` = team mask.
  - Clips: idle 20 loop, run 12 loop, attack 12 once (hit frame 6), death 16 once, at 20 fps.
  - Drawn with `Graphics.RenderMeshInstanced`, batched by (kind, 16×16-cell chunk) with CPU chunk culling. Per-instance data comes from an RGBA32F texture.
  - The self-test ladder 64...1023 sets the batch size B.
  - Interpolation prev → curr. Picking reads the display buffer.
- **Looks** (S5, ai-150 2.12), toggled with the HUD `looks` button or `?looks=0`:
  - painted terrain splat (procedural detail texture, AO, light);
  - VAT rim term;
  - team-mask colours: north light ochre, south deep slate, readable in grayscale;
  - instanced blob shadows;
  - HP bars only for damaged units, and only when a unit is ≥ 20 px tall;
  - battalion banners with strength and a retreat tint;
  - hit flashes capped at 48 with 4 reserved per side (AI-154 F5);
  - one 16³ colour-grading LUT in a URP volume.
- **Export** (SEND/COPY/SHOW/SAVE):
  - Per-window raw frame intervals (uint16, 0.1 ms, base64).
  - Per-second alive/visible/engaged, tick stability, sim/prep p95, profiler marker means, hashes and the event log.
  - Browser GPU, DPR and hidden-tab events.
  - `node unity/scripts/analyze-scalelab.mjs <export.json>` recomputes the section 2.15 verdict from the raw intervals (`analyze-scalelab.test.mjs`: 4/4).

## Verification

The editor verifier (`AshAndIron.Scale.Editor.ScaleVerifier.Run`, lab project) prints `AI151_SCALELAB_SUCCEEDED` with 24 keys, all = 1:

- `scale_vat_vertex_texel_map_stable`
- `scale_det_same_seed_same_hash`, `scale_det_order_script_replay`
- `scale_hash_stable_order`, `scale_hash_dense_bucket_capped`
- `scale_ff_bridge_reach`, `scale_ff_shared_key`, `scale_ff_queue_when_cache_full`, `scale_ff_invalidate_wall_rebuilds_only_touched`, `scale_ff_stale_never_enters_blocked`, `scale_ff_unreachable_nearest_cell`
- `scale_target_stagger_direct_order_next_tick`
- `scale_damage_attacker_index_order`, `scale_death_after_all_damage`
- `bat_scan_rescan_on_kill`, `bat_scan_phase_stable_after_swap_remove`
- `scale_zero_alloc_tick`
- `scale_bat_regroup_after_bridge`, `scale_bat_retreat_one_others_continue`
- `scale_interp_stop_no_overshoot`, `scale_interp_spawn_no_slide`
- `scale_pick_uses_display_position`
- `scale_scenario_w1_w5_l1000`
- `fx_flash_fairness_reserve`

**Cross-platform determinism.** The editor hash for L1000 seed 150 at tick 1400 equals the WebGL browser hash: `3e762edb` at S3, and `75411055` after the S4 sim change.

## Measurements (desktop-browser, diagnosis only; never a phone result)

The runs used headless Chromium with ANGLE D3D11 on an Intel UHD 630, viewport 412×915, DPR 2 and a backbuffer of 824×1830, through `run-scalelab.mjs --gpu`. Frame numbers are in ms with nearest-rank percentiles. The machine was shared with other agents' batch jobs, so isolated spikes (max) are not attributable to the lab.

**S2, render only, 600 ticks:**

| Size | p50 | p95 | p99 | max | draws | prep p95 |
|---|---|---|---|---|---|---|
| L64 | 17 | 24 | 29 | 40 | 15 | 0.3 |
| L200 | 16 | 28 | 31 | 67 | 19 | 0.6 |
| L500 | 17 | 27 | 31 | 117 | 22 | 0.4 |
| L1000 | 17 | 27 | 30 | 138 | 22 | 0.5 |

**S4, full script, 3600 ticks** (per-window p95 from the analyzer):

| Size | W1 | W2 | W3 | W4 | W5 | overall p50/p95/p99 | sim p95 ms | draws | W3 engaged median (≥ 0.25N?) | W3 alive median |
|---|---|---|---|---|---|---|---|---|---|---|
| L64 | 19 | 18 | 18 | 18 | 18 | 17/18/19 | 0.30 | 7 | 25 (yes, ≥ 16) | 56 (88 %) |
| L200 | 18 | 25 | 41 | 18 | 21 | 17/31/50 | 0.94 | 17 | 79 (yes) | 176 (88 %) |
| L500 | 37 | 18 | 18 | 19 | 27 | 17/20/36 | 1.02 | 26 | 180 (yes) | 442 (88 %) |
| L1000 | 18 | 24 | 19 | 48 | 48 | 17/26/75 | 2.17 | 25 | 352 (yes) | 889 (89 %) |

- Visible equals alive in every second, so culling never hides a living unit.
- Tick stability is OK in every window except L1000 W2, which had one 411 ms stall.
- Flow-field builds are 31 per run, with 20 invalidations and no `FF_QUEUE_LONG` or evictions.
- The verdict is **invalid** for density at all sizes; see finding F1.

**S5, looks A/B at L1000, 1700 ticks (W1-W3):**

| Looks | W1 p95 | W2 p95 | W3 p95/p99 | overall p50/p95/p99 | draws | overlay instances | overlay build ms | hash @1400 |
|---|---|---|---|---|---|---|---|---|
| on (final tone) | 18 | 18 | 18/19 | 17/18/18 | 29 | 980 | 0.085 | 75411055 |
| off (`?looks=0`) | 70* | 25* | 18/18 | 17/31/77* | 28 | 88 | 0.071 | 75411055 |

\* W1/W2 stalls on the shared machine; W3 is clean in both runs. On desktop the looks cost is not measurable at p95: about one extra draw and about 0.01 ms of overlay build.
- HP bars stay hidden at the battle camera, because units are 11 px tall, below the 20 px far-zoom rule.
- The tone was fixed before the freeze: the first painted grass was lime and too bright, and forest read as grass. The fix blends back 40 % of the per-kind colour, lowers the gain from 2.2 to 1.15 and sets the LUT saturation to 1.0.
- FX never touch the sim: the hash is identical with looks on and off.

**Phone: Afventer fysisk test (browser-on-phone).**

## Findings for the architect

- **F1 (W3 density rule cannot be met with the fixed 40-tick respawn).**
  - At every size, W3 engagement easily meets ≥ 0.25N; L1000 has a median of 352 engaged.
  - Alive (= visible) sits at about 88 % of N because the respawn pool (deaths × 2 s) holds about 11 %. L1000 W3 has alive between 874 and 908, a median of 889, and 7,546 deaths per 3,600 ticks.
  - So `visible ≥ 0.95N` fails in 0/60 W3 seconds, and the run is marked invalid even though the frame data is good.
  - W2 has the same effect, because attack-moving armies meet on the bridges during W2.
  - Proposed decision, one of:
    - (a) count `alive + respawn pool` for the W2-W4 density check;
    - (b) set W2-W4 visible ≥ 0.85N;
    - (c) shorten the lab respawn to 10 ticks.
  - I recommend (a): it keeps Phaser lethality and the 40-tick respawn, and the export already has the data (deaths/respawns).
  - Not changed unilaterally.
- **F2 (fixed in S4).**
  - In S3 a field request with no free slot was dropped, not queued, so 24 of 40 W2 battalions (the whole south army) never moved.
  - S4 makes it wait and retry each tick per ai-150 2.7: it holds or keeps the previous field, and logs `FF_QUEUE_LONG` at 10 ticks. `BPrevField` is cleared once the new field is usable, and Hold releases its field.
  - Key: `scale_ff_queue_when_cache_full`.
- **F3 (interpretation).** "To the far bank, sharing fields" is implemented as one shared goal block per column. One goal per battalion would need 40 live fields against the 16-slot cache.
- **F4 (C2 regroup window is short).**
  - With a 4-wide bridge, a 25-unit battalion only enters Regrouping when it starts strung out (the fixture uses a 1.3-cell single file), and then only for a few ticks.
  - The state shows Idle as soon as 80 % are within 1.5 × radius, even while members still walk to their slots. AI-155 may want "Idle only when members are in slots".
- **F5 (FX tiers).** S5 implements one flash tier with the 48 cap and the 4-per-side reserve. The T1/T2 tiers (24/8) from AI-154 are not separate yet.
- **Recorded interpretations:**
  - sticky-target drop distance = acquire + 2 cells;
  - melee needs a clear straight line;
  - heading is stored as a vector;
  - field cost units are 100/141 (nav costs / 10 to fit a ushort);
  - units already inside a freshly walled cell may step out;
  - RGBA32F for VAT and instance data;
  - the ridge (row 50, x 16-31, gap at x 23-24) is not full width.
- **Platform notes:**
  - URP 17.6.0, Burst, Collections and Mathematics resolved from the bundled set. `com.unity.searcher@4.9.5` and `com.unity.profiling.core@1.0.3` came from the registry once (109 s); no workarounds.
  - The 6000.6 BuildProfile API is present (`playerSettings`, `graphicsSettings`, `qualitySettings`); the lab keeps its own ProjectSettings.
  - Headless Chromium needs `--use-angle=d3d11 --enable-gpu --ignore-gpu-blocklist`; otherwise it falls back to SwiftShader.

## Phone test (for the user)

1. Start the server from the repo:
   `node unity/scripts/serve-scalelab.mjs 4210 --lan --root .tmp/ai151-scalelab-20261207/unity/ScaleLab/Builds/S5 --out .tmp/scale-results`
   (it is running now with the frozen S5 build at http://192.168.1.222:4210/).
2. On the phone, on the same Wi-Fi, open **http://192.168.1.222:4210/**. If it does not load, Windows Firewall is blocking Node on the *Public* Wi-Fi profile: allow Node.js or set the network to Private.
3. Tap `LAB +`, choose a size (start with 64, then 200, 500 and 1000), tap START and keep the screen on and the tab in front until DONE (3 minutes per size).
4. Tap SEND. The report lands in `.tmp/scale-results/` on the PC. COPY/SAVE are fallbacks.
5. Optional: repeat L1000 with `looks off` for the A/B cost.

## Files

- `unity/ScaleLab/` with `.gitignore`, `Packages/manifest.json` and `packages-lock.json`.
- `Packages/com.ashandiron.scale/`:
  - Sim: `ScaleMap`, `ScaleMarkers`, `ScaleWorld`, `ScaleSpatialHash`, `ScaleFlowFields` (+ `ScaleEventLog`), `ScaleScenario`.
  - Render: `ScaleCoords`, `ScaleTerrainMesh`, `ScaleVat`, `ScalePlaceholderSoldier`, `ScaleArmyRenderer`, `ScalePicker`, `ScaleOverlayRenderer`, `ScaleLooks`.
  - Shaders: Terrain, VatUnit, Overlay, SelfTest.
  - Editor: `ScaleVerifier` (+ `.Sim`, `.Scenario`).
- `Assets/ScaleLab/`:
  - Scripts: `ScaleLabApp` (+ `.Army`, `.Looks`), `ScaleLabMetrics`, `ScaleLabHud`, `ScaleLabExport`, `ScaleLabWeb`.
  - `Plugins/WebGL/ScaleLab.jslib`, `Editor/ScaleLabBuild.cs`, `Resources/scale-ford.map.txt`, the `ScaleLab.unity` scene, the URP assets and the `WebGLTemplates/ScaleLab` template.
- `unity/scripts/serve-scalelab.mjs`, `run-scalelab.mjs`, `analyze-scalelab.mjs`, `analyze-scalelab.test.mjs`.

## Checkpoints

### 2026-12-10, S1-S5 done (Game Coder)

- **Status:** Done. S1 2f0766c, S2 79944c1, S3 2b1f4f6, S4 eda8bcd, S5 490fc52, all on `ai-004-first-unity-match`, not pushed. `git diff --stat -- unity/Assets unity/Packages unity/ProjectSettings` is empty.
- **Validation:**
  - Lab verifier `AI151_SCALELAB_SUCCEEDED`, 24 keys, exit 0.
  - `node --test unity/scripts/analyze-scalelab.test.mjs`: 4/4.
  - `BuildWeb` gave `AI151_WEBGL_BUILD_SUCCEEDED path=Builds/Web bytes=8973125`, exit 0, frozen as `Builds/S5`.
  - Desktop-browser ladder as tabled above. The editor and browser hashes are equal.
- **Served:** LAN port 4210 serves `Builds/S5` (http://192.168.1.222:4210/, ZeroTier http://10.147.19.207:4210/). The dev server on 4211 serves `Builds/Web` locally only. Reports go to `.tmp/scale-results/` (dev runs in `.tmp/scale-results/dev/`).
- **Open:**
  - F1: the W3 density rule needs an architect decision; I recommend counting the respawn pool.
  - F4: the regroup window is short.
  - F5: the FX tiers T1/T2 are not split.
  - Phone result: Afventer fysisk test (browser-on-phone).
- **Exact next action:** the user opens http://192.168.1.222:4210/ on the phone and runs L64, L200, L500 and L1000 to DONE + SEND. Then the AI-153 playtester runs `node unity/scripts/analyze-scalelab.mjs .tmp/scale-results/*.json`, and the architect rules on F1.

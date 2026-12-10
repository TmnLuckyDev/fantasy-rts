# AI-150 · Scale architecture for 1,000 units

**Owner** Game Architect (Opus) · **Date** 2026-12-07 · **Branch** `ai-004-first-unity-match` at `8c28b34` · **Status** Done (decision record, docs only)
**Source** [master plan](unity-parity-prompt.md) sections 1, 3, 7–10, plus two coordinator changes received during the assignment: (a) testing is browser-on-phone through a Unity Web build, with no adb or APK; (b) the AI-129 scale notes from the Art Director ([ai-129](ai-129-fx-fixes.md#scale-notes-for-ai-150-not-blocking)).

All numbers in this document are **targets recorded before measurement**. Nothing here was measured. Phone status is **Afventer fysisk test** until the user runs the lab on their own phone.

## Recommendation

1. **Build a separate scale lab first, in its own Unity project at `unity/ScaleLab/`.** The lab uses URP and its own manifest, settings and Web build. It shares no file with the Runtime writer lock, the Simulation chain or the first-land build. Section 2.3 explains why a scene inside the main project is not enough: `FirstMatchRuntime` starts itself in every scene.
2. **Primary deliverable: a Unity Web (WebGL2) build** served from the dev machine on port 4200 and reachable on the LAN, so the user can open it in the phone browser. It has an in-page measurement HUD with a size selector (64/200/500/1000), a fixed seed, and export by POST to the dev server, copy or download. Native Android is optional and later.
3. **Simulation:** a single-threaded, data-oriented C# core. It uses integer fixed-point at 20 Hz, structure-of-arrays over unmanaged `NativeArray`s, shared flow fields and a counting-sort spatial hash, and has no per-unit GameObject. Kernels are written so that Jobs+Burst can wrap them later as an optional native accelerator. The Web path never depends on Burst. **No ECS.**
4. **Rendering:** VAT standard soldiers drawn with `Graphics.RenderMeshInstanced` and an instancing-capable URP Unlit-based shader. Per-instance animation data comes from a small instance-data texture read with vertex texture fetch. Batches are grouped by mesh, LOD and spatial chunk, with a batch size chosen by an on-device self-test. Rings, HP bars, swings and flashes are instanced quads per sorting band, as AI-129 requires.
5. **Pipeline isolation:** the first-land build stays on the built-in pipeline until integration card AI-158. Adding URP to the main manifest alone is safe if no pipeline asset is assigned, but switching the whole project is not safe today (section 2.4).
6. **Two tracks.** Track A is the existing Pixel 3 smaller-battle track: AI-024 budget, S1–S3 up to 100 v 100, AI-031/AI-063/AI-011, unchanged and still blocked on the device. Track B is the new 1,000-unit track: ladder L64/L200/L500/L1000, measured first as browser-on-phone on the user's phone against the budgets in section 2.15.
7. **First card: AI-151 Scale lab v1** (Game Coder, Opus, high). It can start now in its own file area. Its first milestone is an empty but measurable Web build on the phone, so the user can test the pipeline early.

## 1. Verified facts (checks I ran)

| Fact | Check |
|---|---|
| The main project manifest has only `androidjni`, `imgui` and `physics`; packages-lock adds `jsonserialize` | Read `unity/Packages/manifest.json` and `packages-lock.json` |
| Built-in pipeline: `m_CustomRenderPipeline: {fileID: 0}` in GraphicsSettings and in all six quality levels | `grep` of `ProjectSettings/GraphicsSettings.asset` and `QualitySettings.asset` |
| The editor 6000.6.5f1 ships these as built-in packages: URP 17.6.0, core RP 17.6.0, Shader Graph 17.6.0, Burst 2.0.0, Collections 6.6.0, Mathematics 1.4.0 and Entities 6.6.0 | Read `package.json` under `C:/Program Files/Unity/Hub/Editor/6000.6.5f1/Editor/Data/Resources/PackageManager/BuiltInPackages` |
| URP pulls in core RP, which depends on Burst 1.8.14+ and Collections 2.4.3+. Shader Graph depends on `com.unity.searcher` and core RP depends on `com.unity.profiling.core`, which are **not** in the built-in folder, so resolving them may need the Unity registry | Same `package.json` files |
| Installed build targets: AndroidPlayer, WebGLSupport, iOSSupport, windowsstandalonesupport | Listed `PlaybackEngines` |
| **Blender is not installed**: not on PATH, no `Program Files/Blender Foundation`, no user install | `which`, `ls`, `where` |
| First-land uses `Shader.Find("Standard")` in 4 places, plus `Sprites/Default` and `Unlit/Transparent`. `FirstMatchWebBuild` writes these into always-included shaders and saves `GraphicsSettings.asset` | `grep` of `Assets/**/*.cs`, read `FirstMatchWebBuild.cs` |
| `FirstMatchRuntime.StartMatchRuntime` is `[RuntimeInitializeOnLoadMethod(AfterSceneLoad)]` and creates the first-land match in **any** loaded scene unless one already exists | `FirstMatchRuntime.cs:49-54` |
| The sim state is class-based: `MatchUnit` has string `kind`/`order`, and `List<MatchUnit>` is serialized with JsonUtility | `Simulation/FirstMatchState.cs` |
| `FirstMatchNav` is a pure-integer A* with step 1000, diagonal 1414 and no allocation per query | `Simulation/FirstMatchNav.cs` header |
| `serve-web.mjs` binds `127.0.0.1` only, serves `unity/Builds/Web`, and accepts GET/HEAD only | Read `unity/scripts/serve-web.mjs` |
| `unity/.gitignore` anchors `/Library/`, `/Builds/`, `/Logs/` and `/Temp/` at the main project root, so a nested project needs its own ignore file | Read `unity/.gitignore` |
| Phaser default population cap is 500, max 2,000 | `src/shared/match-settings.ts:16-17` |
| `RenderMeshInstanced`: at most 1,023 instances per call; 511 with the default objectToWorld+worldToObject; `assumeuniformscaling` drops worldToObject; custom struct members other than `objectToWorld`, `renderingLayerMask` and `prevObjectToWorld` are ignored; `worldBounds` culls the whole call as one entity | [Unity 6000.0 script reference](https://docs.unity.com/en-us/engine/6000.0/script-reference/unityengine/graphics/rendermeshinstanced), fetched today |

Not verified, and assigned to AI-151 to check: whether 6000.6 Build Profiles can override Graphics settings, the real per-draw instance limit on WebGL2, whether Burst compiles or falls back on the Web target, and whether `com.unity.searcher` and `profiling.core` resolve offline.

## 2. Decisions

### 2.1 Simulation choice: data-oriented C#, Burst-ready, no ECS

| Option | Verdict | Why |
|---|---|---|
| DOTS/ECS (Entities 6.6 is available) | **Rejected for now** | The local code has no ECS basis (classes, `List<MatchUnit>`, JsonUtility saves). ECS would split the codebase into two paradigms. Entities and Entities Graphics add baking and subscene workflows that the Web target cannot accelerate: on Web, Burst is not available and jobs run on the main thread. We draw with `RenderMeshInstanced`, so Entities Graphics adds nothing we need. |
| C# Jobs + Burst as the required path | **Rejected as a dependency** | The phone test is a browser test. The Web path must be fast single-threaded. |
| **Single-threaded SoA core, Burst-ready** | **Chosen** | Unmanaged `NativeArray<T>` columns and static kernels with no managed references run inline on Web. A native build can later wrap the same kernels in `IJob`/`IJobParallelFor` with `[BurstCompile]` behind `SCALE_BURST` (optional card, section 4). `NativeArray` is in the engine core module. Collections and Burst arrive with URP anyway. |

**Revisit ECS** only if a measured run shows the SoA core missing its sim budget at L1000 for a reason that ECS would remove, such as structural churn or scheduling. Raw compute is not such a reason, because ECS does not make that faster on Web.

**Determinism.** Positions, velocities, HP and timers are `int`s: 1 cell = 1,000 sub-units, the same scale as `FirstMatchNav`. Kernels contain no floats. Integer wasm and ARM64 give identical results, so the same seed and order script give the same **state hash** in the editor, desktop browser and phone browser. The lab shows `hash@tick` (FNV-1a over the SoA columns every 100 ticks), which makes cross-platform determinism a cheap check. Floats appear only in presentation.

### 2.2 Relation to the existing integer sim

- **The lab is separate.** It shares no code or state with `MatchState`. AI-009 fixtures, the 317 verifier keys and the pinned first-land lines are untouched by construction, because the lab is a different Unity project.
- **The rules are borrowed.** The lab copies the needed melee and ranged stats from `src/shared/units.ts` through the AI-138 export, with a citation. It uses Phaser's attack, range, cooldown and acquire semantics where they apply, and lists its simplifications as candidate deviations (section 2.8).
- **Integration path** (after the lab gate):
  - **I0, now:** lab only. The main project is unchanged.
  - **I1, AI-158:** URP in the main project. First-land moves to URP materials with byte-identical fixtures and an AI-020 visual A/B. `FirstMatchRuntime` gets a scene guard. The lab core becomes a local package that the main project references through `file:`.
  - **I2, AI-159:** the skirmish ruleset runs on the scale core through an adapter. `MatchState` stays the save format for first-land. Skirmish gets a versioned SoA save at the tick boundary. **First-land keeps the old sim forever.** The AI-009 fixtures and first-land tests stay as they are, as the product direction requires.
  - **I3, later cards:** fog, minimap, AI, production and heroes on the scale core, card by card under the Simulation chain.

### 2.3 Where the lab lives and what it may touch

**Decision: a nested Unity project at `unity/ScaleLab/`**, not a scene inside `unity/Assets/`. Reasons:

1. `FirstMatchRuntime` starts itself in every scene through `AfterSceneLoad`, so a lab scene in the main project would also spawn the first-land match. Fixing that needs a Runtime-lock edit, which AI-151 must not make.
2. A project can be open in only one Unity instance. The Runtime and Simulation chains run batch verifiers on `unity/` constantly.
3. The lab needs URP as its default pipeline, its own Web template, memory settings, and maybe player settings. None of that may leak into the first-land build.

The project layout is as follows. AI-151 owns all of it.

```
unity/ScaleLab/                         Unity 6000.6.5f1 project (own .gitignore: Library, Temp, Logs, UserSettings, Builds, obj)
  Packages/manifest.json                URP 17.6.0 (brings core RP, Burst, Collections); nothing else unless justified
  Packages/com.ashandiron.scale/        embedded package, later referenced by the main project via file:
    Runtime/Sim/      AshAndIron.Scale.Sim.asmdef        SoA state, tick, grid, flow, steer, combat, battalions (no MonoBehaviour)
    Runtime/Render/   AshAndIron.Scale.Render.asmdef     instanced army + overlay renderer, VAT clip table, interpolation
    Editor/           AshAndIron.Scale.Editor.asmdef     VAT baker, procedural soldier generator, verifier
    Shaders/                                             VAT unlit, overlay quad, blob shadow, terrain splat
  Assets/ScaleLab/                      lab app: scene, scenario driver, HUD, export, settings (URP asset, renderer, build profile)
  Assets/ScaleLab/Plugins/WebGL/ScaleLab.jslib           clipboard, download, POST, rAF stamp, visibilitychange
  Assets/WebGLTemplates/ScaleLab/       mobile viewport, full-screen canvas, DOM result textarea, devicePixelRatio cap
unity/scripts/serve-scalelab.mjs        serves ScaleLab/Builds/Web; --lan binds 0.0.0.0; POST /scalelab/report → unity/ScaleLab/Logs/reports/
unity/scripts/analyze-scalelab.mjs      (+ .test.mjs) recomputes the section 2.15 pass/fail from exported raw intervals
docs/team/ai-151-scale-lab.md
```

The asmdefs make the boundary explicit. The core cannot reference first-land types, and the main project's `Assembly-CSharp` can auto-reference it later. This deviates from the "no asmdefs" fact only for the new package, and that is deliberate.

**AI-151 must not touch:** anything under `unity/Assets/`, `unity/Packages/`, `unity/ProjectSettings/`, `unity/scripts/serve-web.mjs` or the existing analysis scripts. **Acceptance check:** `git diff --stat -- unity/Assets unity/Packages unity/ProjectSettings` is empty for every AI-151 commit.

### 2.4 URP adoption plan

| Step | Where | What | Safe because |
|---|---|---|---|
| U1 (AI-151) | `unity/ScaleLab/` | URP as the lab's default pipeline, through one `ScaleLab_URP.asset` and one Universal Renderer (no depth texture, no opaque texture, no SSAO, no HDR, MSAA off, render scale set from the HUD) | A different project |
| U2 (optional, user) | `unity/Packages/manifest.json` | The coordinator said "we will add URP ourselves through the manifest". If the user adds URP to the **main** manifest before AI-158, it is safe only while **no pipeline asset is assigned** in GraphicsSettings or any quality level. Checks after the change: the verifier marker line is byte-identical, the first-land Web build starts and renders the same as before (AI-100 capture), and a startup log reads `GraphicsSettings.currentRenderPipeline == null`. **Recommended instead:** add URP to the lab manifest now and leave the main manifest alone until AI-158 | Package code compiles but stays inactive. Risk: the registry fetch for `searcher` and `profiling.core`, and a longer import |
| U3 (AI-158) | main project | Switch first-land to URP: replace the 4 `Standard` materials with URP Lit or Simple Lit or the lab's painted shader, check `Sprites/Default` and `Unlit/Transparent`, update `FirstMatchWebBuild`'s always-included list, add the `FirstMatchRuntime` scene guard, then do the AI-020 visual A/B and AI-100 frame A/B | Done under the Runtime lock with fixtures |

**Why switching the whole project now is not safe:**

- `Standard` uses the built-in `ForwardBase` pass, which URP does not render. All lit first-land meshes would turn magenta or disappear.
- The built-in quality settings (pixel light count, hard shadows) that AI-024 pins have no effect under URP, so the AI-024 configuration and the AI-100 baselines would become invalid.
- The AI-020 visual gate is in progress on the built-in look.
- `FirstMatchWebBuild` rewrites `GraphicsSettings.asset` on every build.

### 2.5 Web platform (primary) and native (optional)

- **Target:** Unity Web, WebGL2 only, single-threaded. No WebGPU and no compute shaders. No Web threads, because `SharedArrayBuffer` needs cross-origin isolation, which needs a secure context, and LAN `http://` is not one. Burst does not accelerate on Web; AI-151 records what the build log says.
- **Zero allocation per frame.** The Web GC is not incremental and runs at the end of the frame. Hot loops allocate nothing. HUD strings update at 4 Hz from a reused `StringBuilder`.
- **Memory.** Set the lab's Web initial and maximum memory explicitly. Report the wasm heap size (`HEAP8.length` through jslib) in the export.
- **Serving.** `serve-scalelab.mjs <port> [--lan]`, default port **4200** (the coordinator may reassign it). With `--lan` it binds `0.0.0.0` and prints every LAN URL. It serves only `unity/ScaleLab/Builds/Web` and accepts `POST /scalelab/report` with a body of at most 256 KB, written to `unity/ScaleLab/Logs/reports/<utc>-<size>-<ua8>.json`. It has no other write path and sends `Cache-Control: no-store`. Windows will ask once to allow Node on **private** networks. The user stops the server after the session.
- **Export from the phone, in order of preference:** (1) the **SEND** button POSTs to the origin, which works on `http`; (2) **COPY** uses `navigator.clipboard` when `isSecureContext`, and otherwise a hidden-textarea `execCommand('copy')`; (3) **SHOW** opens a selectable DOM textarea; (4) **SAVE** downloads a `.json` file through a Blob.
- **Timer precision.** Without cross-origin isolation, browsers coarsen `performance.now()` (Chrome about 0.1 ms, Safari about 1 ms). Frame intervals are fine at that precision. Sim timings are reported as means over 20-tick windows, not per tick.
- **Native** (optional card): the same project with an Android Vulkan build profile and `SCALE_BURST` jobs. It is not needed for the user's test.

### 2.6 Data layout and tick

- **Columns (SoA):** `posX, posY, prevX, prevY, velX, velY, heading` (int, milli-cells or a 1/1024 turn), `hp, team, kind, battalion, slot, order, target, cooldown, strikeTick, flags`, and `stableId` (never reused within a match). Alive units are dense (swap-remove), with a stable-ID→index map. Iteration order is the index order, and the order of swap-removes is deterministic (by stableId within a tick).
- **Tick:** fixed 20 Hz with an accumulator clamped to 0.2 s (as in AI-024). Phases per tick:
  1. Apply orders (tick-stamped)
  2. Rebuild the spatial hash
  3. Serve flow-field requests (budgeted)
  4. Target scan (staggered)
  5. Steer and move
  6. Attack resolution (writes events)
  7. Apply damage in stable order
  8. Deaths and swap-remove
  9. Battalion bookkeeping
  10. Hash (every 100 ticks)
- **Buffers** are allocated once for the size ceiling (1,000 units plus a 25 % corpse and respawn reserve) and reused.

### 2.7 Flow fields and the 2D spatial hash

**Navigation grid.** The map cell is the nav cell. There are two passability profiles, `land` and `water`; the lab uses only land, and naval work comes later. Walls and buildings write into a blocker layer. `terrainRevision` increments on every blocker change and records the changed cell rectangle.

**Flow field.**

- **Key:** `(goalCell, movementClass, terrainRevision)`.
- **Integration field:** a multi-source Dijkstra from the goal footprint, the 3×3 cells around the goal, with costs 1000 and 1414, 8-connected, no corner cutting and a fixed neighbour order. The cost is `ushort` (saturating at 65,535 means unreachable), and a `byte` holds the direction (0–7, or 255 for none). The cells reached are recorded as a bounding box.
- **Sharing:** every battalion whose order resolves to the same quantized goal cell shares one field. Mass orders are collected during the order phase, de-duplicated by key and **sorted by key** before building, which keeps them deterministic.
- **Build budget:** at most 2 field builds per tick on Web (4 native). A unit whose field is pending keeps its previous field, or holds position if it has none. A queue that stays longer than 10 ticks is logged as `FF_QUEUE_LONG`.
- **Cache:** up to 16 live fields (LRU by last use tick). Memory is about 3 bytes per cell, roughly 10 KB per field on the lab map.
- **Invalidation:** when the revision changes, a field whose reached bounding box intersects the changed rectangle is marked **stale**. Stale fields are queued for a rebuild with priority over new requests, and units keep following the stale field meanwhile. Movement never enters a blocked cell, which is a hard check in the move phase, so a stale field can cause a short stall but never an illegal position. Unaffected fields only take the new revision. Every invalidation logs `FF invalidate key=… reason=… rev=…`.
- **Unreachable goal:** if the goal cell is blocked or unreachable from the battalion anchor, the order resolves to the nearest reachable cell. The search is a ring scan, tie-broken by smaller (dy, dx) in a fixed order, and the result is `BlockedDestination` feedback.
- **Field to formation:** when a battalion's anchor is within 6 cells of the goal and the straight line from anchor to goal crosses only open cells, units switch from the field to **slot seeking** (each unit steers to its formation slot around the goal). The switch is a per-unit flag with a marker, `FF→SLOT`.

**Spatial hash.**

- **Layout:** a uniform grid of 2×2 nav cells per bucket. It is rebuilt every tick by counting sort (count, prefix sum, scatter in index order), which takes O(n), has no allocation and is stable.
- **Queries:** `ForEachNear(x, y, r, maxVisit)` visits buckets in a fixed spiral order and stops after `maxVisit` candidates. The cap is 24 for separation and 48 for target scans. This keeps a packed bridge from turning into an O(n²) scan. Dense buckets are counted (`hash_maxBucket`, `hash_capHits`) and logged once per second.
- **Reuse:** the same grid serves area abilities (hero AoE), touch picking on the interpolated positions, and the overlay selection set.

**Steering.**

- **Desired velocity:** the direction from the flow field (or slot), plus separation from up to 6 nearest same-bucket neighbours, plus cohesion to the battalion anchor while in formation.
- **Speed:** clamped to the unit's speed.
- **Blocked moves:** if the move would enter a blocked cell, the unit tries the x axis, then the y axis, then stays put.
- **No physics:** there are no colliders and no hard unit-on-unit collision.

### 2.8 Combat at scale

- **Target scan (staggered; amended by AI-150a, following [AI-154 §5.1](ai-154-battalion-rules.md#51-targeting-d-151-01)).**
  - **Phase:** a standard soldier in battalion mode scans for a new target when `(tick + stableId) % 4 == 0`, which is 5 Hz per unit. The phase uses the **stable ID**, never the dense array index: swap-remove reorders indices whenever a unit dies, which would reshuffle phases. Stable IDs are never reused and respawns get fresh IDs, so phases stay evenly spread.
  - **Immediate rescan** on the next tick, ignoring the phase, when the unit's target dies, it receives a direct order, it is hit by a visible enemy while it has no target, a defender call reaches it, or it spawns.
  - **Every-tick scans** for heroes, towers and ships.
  - **Not staggered:** attack resolution.
  - **Candidate cap:** 48, with the nearest bucket always visited completely.
  - **Choice:** nearest by separation, tie-broken by smaller stable ID, among enemies the faction sees.
  - **Sticky target** until it dies, leaves range+2, or a direct order arrives.
  - **Outside battalion mode** (first-land, and matches with the flag off), the unit scans every tick, as in Phaser.
  - **Lab key** `bat_scan_phase_stable_after_swap_remove` (AI-154 S8) joins the AI-151 key list.
- **Attack and damage are conflict-free:** each attacker writes at most one event per tick into its own slot (`eventTarget[i]`, `eventDamage[i]`). Damage is applied in attacker-index order. Deaths are resolved after all damage, so two attackers killing the same target in one tick both count, which matches applying all strikes before deaths.
- **Ranged:** damage lands on the strike tick, the same as deviation D-086-01. Projectiles are drawn only for a capped subset (section 2.12). If a later card restores flight time, it uses a projectile column with an arrival tick, still in index order.
- **Candidate deviations** (register when the lab result is applied to the skirmish ruleset, not before):
  - **D-151-01:** staggered target scan at 5 Hz per unit, against Phaser's per-tick acquisition.
  - **D-151-02:** visual projectile cap.
  - **D-151-03:** battalion-level orders as the default for line troops in large battles.

  The RTS expert rules on them in AI-154.
- **Lab-only rule, not a game rule:** **sustain respawn**. In measurement windows, a fallen unit respawns at its own deployment zone after 40 ticks and rejoins its battalion, so density holds, like the D20 top-up. It is always shown in the HUD and export as `sustain=1`.

### 2.9 Interpolation between ticks

- **Positions and headings:** the render side keeps `prev` and `curr` for each unit. Each frame it computes `alpha = accumulator / step` and lerps the position in float. The heading takes the shortest arc.
- **Spawns and teleports:** a spawn, a respawn or a teleport sets `prev = curr` for that unit, so nothing slides in from the origin.
- **Stopping:** when a unit stops, `curr == prev` after one tick, which gives no overshoot.
- **Display buffer:** the interpolated positions form a `float2` buffer. Overlays, HP bars, selection rings, touch picking and camera follow **all read that buffer**, never the raw sim positions. This avoids the "marker leads the body" class of stutter that AI-100 investigated.
- **Clips:** clip times use `_ScaleTime`, a global equal to `(tick + alpha) * 0.05 s` and set once per frame. Pause freezes animation, and an attack clip is phased so that its hit frame lands at `strikeTick`.
- **Tests:** stop, redirect, battalion retreat, and a pick at the displayed position (AI-151 fixtures).

### 2.10 Render path

- **Army draw:** `Graphics.RenderMeshInstanced` with a `struct InstanceData { Matrix4x4 objectToWorld; }` and the shader option `#pragma instancing_options assumeuniformscaling`, which leaves 64 bytes per instance in the constant buffer.
- **Per-instance animation data:** clip, clip start, phase, team, variant, tint and LOD fade are packed into an **instance-data texture**: RGBAHalf, 2 texels per instance, point sampled, uploaded once per frame with `SetPixelData` and `Apply(false)`. The vertex shader reads it with `texelFetch` at `_InstanceBase + unity_InstanceID`. `_InstanceBase` is set per call through one of a pool of reused `MaterialPropertyBlock`s. WebGL2 has no StructuredBuffers, and struct members other than the matrix are ignored by the API, so this is the portable documented route.
- **Batch size `B`:** an on-device **instance ladder self-test** at startup draws `k` instances in one call for k ∈ {64, 128, 256, 511, 1023}. Each instance writes its own index colour into a 32×32 render target, and the test reads it back once. The largest k that draws every instance correctly becomes B. B, the GPU renderer string and the graphics API go into the header. Design assumption until measured: B ≥ 128 on WebGL2.
- **Grouping:** by (mesh, LOD, material), then by spatial chunk of 16×16 cells. Each chunk-batch gets `RenderParams.worldBounds` equal to the chunk's AABB, enlarged by the VAT bounds for all clips, so animated limbs are never culled. A CPU frustum test per chunk skips off-screen chunks before submission. Expected draws at L1000: 10–20 army calls plus about 6 overlay calls. The army budget is ≤ 64 submitted calls.
- **LOD:** chosen by projected unit height in pixels, with 10 % hysteresis.

  | LOD | Unit height on screen | What is drawn |
  |---|---|---|
  | LOD0 | ≥ 48 px | 300–600 tris |
  | LOD1 | 20–48 px | 120–200 tris, same clips |
  | LOD2 | < 20 px | instanced impostor quad, 8 directions × 4 clips baked from the same VAT |

  The pivot is shared, and an LOD switch keeps the clip and time, so it causes no position pop.
- **Nothing per unit:** there is no GameObject, MonoBehaviour, SkinnedMeshRenderer, NavMeshAgent or collider per standard soldier. Heroes are the documented exception (section 2.12).
- **Verification:**
  - **Desktop browser:** a Spector.js capture of one L1000 frame shows the `drawElementsInstanced` calls and their instance counts. A Unity Frame Debugger capture in the lab editor shows the same.
  - **Native:** a RenderDoc capture, later.

### 2.11 Overlays, HP bars and selection (AI-129 scale notes)

- **Instanced quads:** one quad mesh and one overlay shader, billboarded in the vertex shader. One instanced draw per **sorting band**, keeping the AI-129 bands:

  | Band | What it draws |
  |---|---|
  | 9 | Ground: blob shadow, selection ring under the unit |
  | 10 | Ground markers: order acknowledgement, target marker |
  | 40 | HP bar back and fill (fill comes from per-instance data) |
  | 41 | Swing arcs |
  | 42 | Hit flash and spark |

  The bands are ordered by material render queue. The per-overlay data uses the same instance-data texture technique.
- **HP bars:** shown only when the unit is damaged (hp < max) or selected. They are hidden when the unit's projected height is under 20 px, which is the far-zoom rule. A battalion also gets one aggregate strength bar above its banner.
- **Selection LOD:** a ring for units at 20 px or more, and a **team-tint pulse plus a battalion pip** below 20 px. The battalion pip is a banner quad over the anchor and stays visible at every zoom.
- **Ports as they are:** the CombatFx caps (flash and spark counts) live inside the overlay instance buffer. The `?fxhold=1` (FX clocks at 0.1×) and `?fxtick=N` (freeze the first strike generation at strike+N) URL hooks keep the same names and meaning in the lab, so the Art Director's capture scripts work unchanged.

### 2.12 Cheap good looks (painted at scale, without hurting big battles)

| Element | Decision | Cost rule |
|---|---|---|
| Unit shader | One URP **Unlit-based** painted shader. The albedo is hand-painted with shading baked in. A cheap half-Lambert term from one fixed light direction uses VAT normals (a second, RGBA8 VAT texture). No real-time lights and no shadow casting | One pass, no additional lights. Optional normals are switched by keyword, and the far LOD drops them |
| Team colour | A mask channel in the albedo's alpha, tinted by per-instance team colour. Ownership is readable in grayscale through value contrast, which the Art Director's AI-026 rule checks | No extra texture fetch |
| Rim or outline | A **shader rim term** (view-dependent, from the VAT normal) on LOD0/LOD1 for silhouette separation. No post-process outline and no inverted-hull second pass at scale | Adds ALU only |
| Shadows | **Instanced blob shadows** (band 9). URP main-light shadows are **off** for the army | One draw per chunk set |
| Terrain | A splat shader with up to 4 painted layers, a **baked AO and vertex-colour pass** for cliffs, bridges and the river edge, and baked lighting. No real-time terrain lights | One draw per terrain chunk |
| Post-processing | **Only a colour-grading LUT** in the URP volume. No bloom, SSAO, depth of field or motion blur. HDR off | One full-screen pass. It can be disabled on the low profile |
| Resolution | The backbuffer uses `devicePixelRatio = min(window.devicePixelRatio, 2)` through the template. URP **render scale** is 0.75 on the mid profile and 1.0 on the high profile, and the HUD can change it at runtime (0.5/0.75/1.0). IMGUI draws at backbuffer resolution | All recorded in the export |
| LOD and impostors | See 2.10. The impostor atlas is baked from the same VAT so silhouettes match | |
| FX budget | At most **48 simultaneous hit flashes or sparks**, **24 visible projectiles** and **8 swing arcs** per frame on screen at L1000. The hero cast and its telegraph are **always shown** and are exempt from the caps. Overflow FX are dropped, oldest first, and the HUD counts the drops | The AI-129 caps are kept; the numbers are revisable by the Art Director after the AI-153 data |
| Heroes | The detailed exception: a separate mesh (≤ 3,000 tris), optionally CPU-skinned or VAT with more bones, one MeshRenderer per hero and its own material. It gets a ring and portrait icon at every zoom. Budget: ≤ 2 heroes per side in view, with the cost reported separately in the HUD (`hero_ms`) | Section 4, AI-156 |

### 2.13 Battalions

- **Model:** a battalion is a named, persistent **Army Group specialization** with a stable `battalionId`, **exclusive membership**, a `desired` composition (count per kind), a `priority`, a formation (Line, Compact or Spread), an anchor (position and heading) and a state (Idle, Moving, Engaged, Retreating, Regrouping). It builds on the Phaser Army Groups model (`src/shared/army-templates.ts`, `tests/army-groups.test.ts`) and on the Unity backlog card AI-139.
- **Orders:** Move, Attack-move, Stop, Formation and Retreat target the battalion. One order produces **one** visible acknowledgement at the anchor. Targeting stays per unit, inside the battalion's engage area.
- **Selection:** in large battles, a tap on a soldier selects its battalion; a second tap on the same soldier within 300 ms selects only that soldier. A troop-bar chip per battalion shows the banner symbol, `actual/desired` and one status icon. A box selection gathers whole battalions. Workers, buildings, special units and heroes keep their individual selection. A hero has a dedicated chip even while it follows a battalion.
- **Passage:** the battalion follows the shared flow field through a chokepoint as a column; separation handles local spacing. After the chokepoint the anchor waits (the **cohesion wait**) until 80 % of members are within 1.5× the formation radius, then re-forms. A Retreat order on one battalion leaves the others' orders untouched.
- **Size:** 20–50 soldiers. The lab default is **25** (40 battalions at L1000). AI-155 tests 20, 25 and 50 for portrait readability.
- **When battalion mode applies (AI-150a ruling).**
  - **Set at match start:** the mode is a per-match ruleset flag, `largeBattle`. It is fixed when the match starts, stored in the save and never changes during a match. A soldier count is not a trigger.
  - **Never in first-land:** first-land and every AI-009 fixture run with the flag off, and no code path may turn it on there. A fixture key `largebattle_off_in_first_land` pins this when AI-159 lands.
  - **Scale lab:** always on, at every size including L64.
  - **Skirmish:** the setup screen proposes the flag as **on** when the chosen population cap allows at least 100 standard soldiers per side. The player can change it before start. AI-159 owns the exact setting row, with AI-106.
- **Replenish:** out of scope for the lab. It is covered in AI-159 or later and follows the Phaser preview, confirm and priority rules.

### 2.14 Profiling markers and the measurement HUD

**Markers.** Each marker below is a `ProfilerMarker` for the Editor and native Profiler and also a lab `Stopwatch` accumulator for the HUD and export, which also works in a release Web build.

| Group | Markers |
|---|---|
| Sim | `Scale.Sim.Tick`, `Scale.Sim.Orders`, `Scale.Sim.Grid`, `Scale.Sim.Flow.Build`, `Scale.Sim.TargetScan`, `Scale.Sim.Steer`, `Scale.Sim.Combat`, `Scale.Sim.ApplyDamage`, `Scale.Sim.Battalion` |
| Render | `Scale.Render.Interp`, `Scale.Render.InstanceData`, `Scale.Render.Cull`, `Scale.Render.Submit`, `Scale.Overlay.Build` |
| Other | `Scale.HUD`, `Scale.Hero` (AI-156), `Scale.Save` (AI-159) |

Also recorded: GC (`GC.CollectionCount(0)` delta per second, plus managed heap size) and draws (the lab's own count of submitted calls and instances). GPU time is **not available in phone browsers** (the timer query extension is generally missing) and is reported as `n/a`. The GPU-bound check is to change the render scale while sim time stays the same.

**HUD.** The IMGUI overlay is foldable.

- **Controls:**
  - Size selector: 64, 200, 500, 1000
  - Seed: fixed default `150`, editable
  - Start or Restart
  - Scenario (scripted) or Free play
  - Render scale
  - Toggles to freeze the sim (render-only cost) and hide the army (sim-only cost)
  - Camera preset: CAM-BATTLE or free
  - Export buttons: SEND, COPY, SHOW, SAVE
- **Live readout at 4 Hz:**
  - FPS, plus p50/p95/p99 and the longest frame over the last 10 s and over the current window
  - Alive, visible and engaged counts
  - Instances and draws
  - Sim ms (mean and p95 per 20-tick window), instance prep ms
  - Ticks/s against 20, `hash@tick`, batch size B
  - Window name and phase
  - Wasm heap
- **Export JSON:**
  - Header: lab version, source SHA, build hash, `navigator.userAgent`, GPU renderer string, graphics API, screen, DPR, backbuffer, render scale, B, size, seed, sustain flag, start battery and charging state where available.
  - Windows: per window, start and end tick and time, raw frame intervals (uint16 in 0.1 ms, base64), per-second counts, marker means and p95.
  - Hash list, FX drop counts, `visibilitychange` events.

### 2.15 Target phones and budgets (recorded before measurement)

**Evidence layers.** These extend AI-024 section 2, and a result never moves to a stronger layer:

| Layer | What it is | What it can show |
|---|---|---|
| `editor` | Lab editor run | Diagnosis only |
| `desktop-browser` | The same Web build in desktop Chromium or Edge | Regression and functional checks only |
| `phone-browser` | The user's phone in Chrome (Android) or Safari (iOS) on the LAN | **The track B target for now.** It is labelled "browser-on-phone, not native" |
| `phone-native` | An optional later APK or iOS build | A native claim |

**Proposed phone classes.** The user's own phone is classified from its export (UA, GPU string, refresh rate estimate). If it is weaker than the mid class, the result is labelled `below-mid` and still reported.

| Profile | Class (example devices) | Browser | Budget |
|---|---|---|---|
| **MID** (first acceptance platform) | Modern Android mid-range from 2024–2026, 8 GB RAM (for example Galaxy A55 or A56, Pixel 8a) | Current Chrome for Android | 30 FPS floor |
| **HIGH** | Android flagship-class SoC from 2023 or later (for example Snapdragon 8 Gen 2 or newer) | Chrome | 60 FPS |
| iOS mid and high | iPhone 13/14 (A15) and iPhone 15 Pro or newer | Safari | Same as MID and HIGH. **Open** until measured on an iPhone |
| Track A | Pixel 3, Android 12 | Native APK | AI-024, unchanged, **Blocked** on the device |

**Track B budget per window**, for N ∈ {64, 200, 500, 1000}:

| Metric | MID (phone-browser) | HIGH (phone-browser) | Computation |
|---|---|---|---|
| Frame interval p50 | report only | report only | Frame interval = the difference between consecutive frame-start timestamps (`Time.realtimeSinceStartupAsDouble`, which follows rAF on Web), rounded to 0.1 ms. AI-151 cross-checks it against a JS rAF logger on desktop: the medians must agree within 0.5 ms |
| p95 | **≤ 35.0 ms** | **≤ 18.0 ms** | Nearest rank, as AI-024 1.4: `p_k = value at rank ⌈k·N/100⌉`; equal to the threshold passes |
| p99 | **≤ 50.0 ms** | ≤ 33.4 ms (Architect proposal; the plan names only p95) | Same |
| Longest frame | ≤ 100 ms, including the first hero cast (from AI-156) | ≤ 100 ms | Rank N |
| Tick stability | \|ΔTick − 20T\| ≤ max(⌊0.2T⌋, 2) per window and per 60 s sub-window | Same | As AI-024 1.2 |
| Touch to acknowledgement (from AI-155) | p95 ≤ 100 ms over 30 taps | Same | `pointerdown` `event.timeStamp` to the start of the first frame that draws the acknowledgement. Labelled as an estimate (± one frame) |
| Unintended orders | 0 | 0 | AI-024 gesture set, adapted to battalions in AI-155 |
| Memory | Wasm heap ≤ 512 MiB; no tab reload or crash in 20 min | Same | Header and end-of-run value |
| Sim (diagnostic, not a gate) | `Scale.Sim.Tick` p95 ≤ 6 ms at L1000 | ≤ 3 ms | 20-tick means |
| Render prep (diagnostic) | `InstanceData + Overlay.Build + Submit` p95 ≤ 3 ms | ≤ 1.5 ms | |
| Draws (diagnostic) | ≤ 64 army calls, ≤ 96 total | Same | Lab count |

**Validity.**

- **Density:** a window is valid only if at least 80 % of its sampled seconds meet the window's minimum (section 2.16). An invalid run is repeated, not failed.
- **Determinism:** a run with a different `hash@tick` sequence from the desktop-browser reference for the same size and seed is **invalid and a defect**.
- **Visibility:** an interval that contains a `visibilitychange` to hidden is excluded.

**Runs.**

- **3 × COLD:** reload the page, phone unplugged, screen off for ≥ 5 minutes before, battery ≥ 50 %.
- **1 × WARM:** the scenario loops for ≥ 20 minutes; the final loop's windows are gated.
- The **approved size** for a profile is the largest N where all three COLD runs and the WARM run pass. A failing ladder reports the highest passing N.

Desktop-browser numbers never pass a phone row. They gate relative regressions, using AI-024 section 2's 1.10× rule.

### 2.16 Scale ladder and the fixed start scenario

- **Ladder:** L64, L200, L500 and L1000 units **in total**: 32v32, 100v100, 250v250 and 500v500 respectively. Composition per side: 60 % melee and 40 % ranged, in battalions of 25 (L64 uses 16).
- **Map:** `scale-ford`, an original Ash & Iron lab map of **48 × 72 cells** in the `ashiron-map 1` text format.

  | Feature | Cells |
  |---|---|
  | River | rows 34–37 |
  | West bridge | x 10–13 |
  | East bridge | x 34–37 |
  | Rock ridge, with a **2-cell gap** at x 23–24 that serves as the retreat chokepoint | row 50 |
  | Forest patches | edges |
  | North deployment zone | x 10–38, y 8–22 |
  | South deployment zone | x 10–38, y 52–64 |

- **Camera CAM-BATTLE:** perspective, 55° tilt, centred on (24, 36), framed so that 30 cells span the screen width at the centre row on a portrait 9:19.5 screen. With this framing both deployment zones and the river are in view, so 1,000 simultaneously visible units is a real, marked state. AI-151 may adjust the framing by ≤ 20 % and must **freeze** it, with screenshots, before AI-153 measures. Visible = inside the camera frustum, and alive.
- **Script** (tick-stamped, seeded). There are no RNG calls except seeded spawn jitter and the variant pick.

  | Window | Ticks | What happens | Minimum (per sampled second) |
  |---|---|---|---|
  | W0 LOAD | — | Page load to first frame, recorded; not gated | — |
  | W1 HOLD | 0–600 (30 s) | All units idle or marching in place in their zones | visible = N |
  | W2 MASS-MOVE | 600–1,400 | Every battalion attack-moves to the far bank through both bridges, sharing fields. At tick 1,000 the west bridge is **walled** for 200 ticks (invalidation test), then reopened | visible ≥ 0.95 N |
  | W3 CLASH | 1,400–2,600 (60 s) | Dense combat around the river, sustain respawn on | visible ≥ 0.95 N; engaged ≥ 0.25 N (≥ 16 at L64) |
  | W4 RETREAT + FORMATION | 2,600–3,200 | Two south battalions retreat through the ridge gap while the rest fight. One north battalion switches Line → Compact. From AI-156: one hero per side casts at tick 2,700 (first cast, `ABILITY_FIRST`) | visible ≥ 0.95 N |
  | W5 PAN | 3,200–3,600 | Scripted camera pan across the full map and back while the battle continues. The visible count drops by design, so no visible minimum applies; the frame gate applies | — |

  A repetition lasts about 3 minutes. The WARM run loops W1–W5 with a reset to tick 0 and logs `CYCLE_END`.

## 3. Risks

| Risk | Impact | Mitigation and owner |
|---|---|---|
| Phone-browser single-thread sim + render does not reach L1000 at 30 FPS | Track B gate fails in the browser | The ladder finds the highest passing N. The toggles split sim from render. Fixes in order: stagger more, batch B, LOD thresholds, render scale. The native APK with Burst is the fallback claim. AI-153 reports and the Architect decides |
| WebGL2 instance limit or VTF format unsupported on a phone GPU | Wrong or missing units | Startup self-test (B ladder and an RGBAHalf VTF check). Fallback: RGBA32F texture, or per-instance data in an MPB vector array at a smaller B. AI-151 |
| Package resolution needs the registry (`searcher`, `profiling.core`) | Offline import fails | AI-151 step 1 records the resolution. The coordinator allows network access for the one-time resolve |
| Nested project confuses tools (main `.gitignore` anchoring, the IDE, Unity Hub) | Library committed or a wrong project opened | `unity/ScaleLab/.gitignore` is created first. Batch commands always pass `-projectPath unity/ScaleLab` |
| LAN server exposes files | Data leak on the home network | Serves only the lab build dir, one capped POST path, opt-in `--lan`, stopped after the session |
| Browser timer coarsening (Safari about 1 ms) | Sim ms imprecise | 20-tick means; frame metrics need only 0.1–1 ms |
| Determinism break between wasm and editor | Invalid comparisons | No floats in kernels; a hash fixture in the editor; a cross-check on desktop browser in AI-151 |
| Scope creep in AI-151 | The first phone test is late | Milestones S1–S5 with commits. S1 (empty measurable Web build) reaches the phone within the first session |
| Battalion defaults change feel or rules | A parity regression in skirmish | Deviations D-151-0x are ruled in AI-154 and registered only on integration (AI-159) |
| Two tracks get confused in reports | A wrong claim | Every result carries its track, layer and profile labels. MAALEPLAN is updated (this commit) |
| `FirstMatchRuntime` self-start hits any future scene in the main project | The lab cannot merge into the main project as is | Scene guard in AI-158 |

## 4. Cards AI-151 to AI-159

Model policy: [README "Model choice"](README.md). One executing agent plus at most one specialist per card. "Lab" means `unity/ScaleLab/**` plus the two lab scripts in `unity/scripts/`.

| ID | Card | Owner (specialist) | Model / effort | File area | Depends on | Test basis | One deliverable |
|---|---|---|---|---|---|---|---|
| **AI-151** | Scale lab v1: combined VAT + Flow Field + spatial hash Web prototype | Game Coder | Opus / high | Lab only | None (starts now) | Lab verifier keys (below); `git diff` of the main project is empty; desktop-browser run of L64–L1000 | Web build served on 4200 with LAN access, HUD and export, plus `ai-151-scale-lab.md` with desktop-browser numbers |
| **AI-152** | Two original standard soldiers (melee, ranged), 300–600 tris LOD0, LOD1 and impostor, VAT clips idle, run, attack and death | Game Coder (Game Art Director: silhouette spec first, verdict at CAM-BATTLE) | Sonnet / medium (Art Director Sonnet) | `unity/ScaleLab/Packages/com.ashandiron.scale/Editor/` generator + `Assets/ScaleLab/Art/` | AI-151 S2 (VAT format and baker committed) | Tri counts from the imported mesh; VAT round-trip fixture; grayscale readability capture at 412×915 | Two procedural meshes with VAT, a provenance note, and a capture sheet |
| **AI-153** | Track B measurement: desktop-browser ladder, plus the phone-browser protocol and analysis | Game Playtester | Sonnet / medium | `docs/team/ai-153-*.md`, `unity/ScaleLab/Logs/reports/` (read) | AI-151 (AI-152 for the art-representative rerun) | `analyze-scalelab.mjs` on the raw exports; section 2.15 rules | Table per size and layer, highest passing N, and a one-page phone instruction sheet for the user. Phone rows stay **Afventer fysisk test** until the user sends exports |
| **AI-154** | Battalion rules decision: battalion versus Army Groups, default size, per-unit versus per-battalion behaviour, D-151-01..03 rulings | RTS Gameplay Expert | Opus / medium | `docs/team/ai-154-*.md` | AI-150 | Phaser `army-templates.ts`, `army-groups.test.ts`, `formations.test.ts` | Decision record with fixtures to implement and the deviations to register |
| **AI-155** | Scale lab v2: battalion selection and orders with touch (tap battalion, double-tap soldier, chips, box select, Move, Attack-move, Stop, Retreat, Line/Compact/Spread, one acknowledgement), cohesion wait, touch latency log | Game Coder (RTS expert verdict) | Opus / medium | Lab only | AI-151, AI-154 | Lab keys `bat_*`; 30-tap gesture set in a desktop browser with emulated touch | Lab build where a player can pull one battalion back through the gap while the others fight |
| **AI-156** | Scale lab v3: one hero per side (detailed exception), one area ability resolved through the spatial hash (Arrow Storm rule: six nearest visible enemies in radius, stable tie-break), cast telegraph, `ABILITY_FIRST` cold measurement | Game Coder | Sonnet / medium (Opus if the hash query order changes) | Lab only | AI-151, AI-155 (hero chip) | Phaser `tests/hero-abilities.test.ts` tie-break case as a lab key; `Scale.Hero` marker | Hero cast in W4 of the fixed scenario with the cost reported separately |
| **AI-157** | Track B combined gate before content production: 3 × COLD and 1 × WARM at the claimed size on the user's phone (browser), Spector.js instancing check, visible count, tick, touch, hash | Game Reviewer (Game Playtester runs) | Opus / high | `docs/team/ai-157-*.md` | AI-152, AI-153, AI-155, AI-156; user's phone session | Section 2.15 budget; the raw exports | Pass/fail verdict per profile with the highest approved N. Status stays **Afventer fysisk test** until the user's exports exist |
| **AI-158** | Integration I1: URP in the main project; first-land materials to URP with byte-identical fixtures; `FirstMatchRuntime` scene guard; scale package referenced through `file:`; `FirstMatchWebBuild` shader list | Game Coder (Art Director A/B) | Opus / high | `unity/Packages/`, `unity/ProjectSettings/`, `Runtime/` (**Runtime lock**), `Editor/FirstMatchWebBuild.cs` | AI-157 pass on at least desktop-browser plus the user's go; Runtime lock free | Verifier marker line byte-identical; AI-100 frame A/B within 1.10×; AI-020 visual A/B | Main project on URP with first-land unchanged in rules and accepted in looks |
| **AI-159** | Integration I2: skirmish ruleset on the scale core through an adapter (orders, production spawn into battalions, fog at 5 Hz, minimap, tick-boundary SoA save off the frame-critical path, pop cap 500 per side); first-land keeps the old sim | Game Coder | Opus / high | `Simulation/` (**Simulation chain**) + adapter in the scale package + `Runtime/` (Runtime lock, a second step) | AI-158, AI-143, AI-117b, AI-139 | Skirmish fixtures; save/resume identical hash; first-land keys unchanged | Skirmish match at L500 per side from normal production, measured with the same HUD |

**Named, not numbered** (request an ID when scheduled): **native accelerator and APK**. This means `SCALE_BURST` job wrappers for the kernels, an Android Vulkan build profile for the lab and a native-versus-browser comparison on the same phone. It is optional, waits for device testing to return, and is Opus / high.

### AI-151 detail: the card the Game Coder starts now

**Goal.** One working path: deterministic integer sim, shared flow fields, spatial hash, battalion scripted orders, VAT instanced army, instanced overlays, interpolation and the measurement HUD with export. It runs as a Web build on a phone browser and on desktop, with the four sizes and a fixed seed.

**Milestones.** Commit and checkpoint after each one.

1. **S1, skeleton.**
   - Project and package scaffold under `unity/ScaleLab/`, including the `.gitignore`.
   - Manifest with URP 17.6.0, and a record of how packages resolved.
   - URP asset and renderer settings (2.4 U1).
   - The Web template with the DPR cap, the jslib (SEND, COPY, SHOW, SAVE, visibility) and `serve-scalelab.mjs --lan`.
   - HUD with the frame stats, an empty scene and the terrain only.
   - **Done when:** the user can open `http://<lan-ip>:4200/` on a phone and SEND a report that arrives in `Logs/reports/`. Record whether a Build Profile can carry the graphics and player overrides in 6000.6. If it cannot, the lab project's own ProjectSettings carry them, which is fine because the project is separate.
2. **S2, render.**
   - Placeholder procedural soldier with rigid parts and the VAT baker. **Publish the VAT format** (texture layout, clip table, bounds, sample rate) in the report so AI-152 can start.
   - VAT shader with the instance-data texture.
   - Instance ladder self-test (B), chunk batching and bounds, and LOD0 only at first.
   - Render-only ladder 64 to 1000 with idle and run clips.
3. **S3, sim.**
   - SoA core, spatial hash, flow fields with cache, invalidation and the unreachable-goal rule.
   - Steering, combat with conflict-free damage, sustain respawn, battalions (scripted orders, cohesion wait, field to slot), interpolation and the hash.
4. **S4, scenario and overlays.**
   - The fixed `scale-ford` map and script W0–W5.
   - Instanced overlay bands 9/10/40–42, the HP-bar and selection-LOD rules, the `fxhold` and `fxtick` hooks and the FX caps.
   - Markers, and the window and density validity checks in the export.
5. **S5, desktop evidence.**
   - Desktop-browser ladder with 3 repeats per size.
   - A Spector.js capture at L1000.
   - The hash compared between the editor and the desktop browser.
   - `analyze-scalelab.mjs` plus a hand-computed test fixture.
   - Report.

**Lab verifier keys.** These are emitted by an editor batch verifier in the lab project, as one marker line `AI151_SCALELAB_SUCCEEDED`:

- **Determinism:** `scale_det_same_seed_same_hash`, `scale_det_order_script_replay`.
- **Spatial hash:** `scale_hash_stable_order`, `scale_hash_dense_bucket_capped`.
- **Flow fields:** `scale_ff_bridge_reach`, `scale_ff_shared_key`, `scale_ff_invalidate_wall_rebuilds_only_touched`, `scale_ff_stale_never_enters_blocked`, `scale_ff_unreachable_nearest_cell`.
- **Combat:** `scale_target_stagger_direct_order_next_tick`, `bat_scan_phase_stable_after_swap_remove` (AI-150a), `scale_damage_attacker_index_order`, `scale_death_after_all_damage`.
- **Battalions:** `scale_bat_regroup_after_bridge`, `scale_bat_retreat_one_others_continue`.
- **Interpolation:** `scale_interp_stop_no_overshoot`, `scale_interp_spawn_no_slide`, `scale_pick_uses_display_position`.
- **Rendering and budget:** `scale_vat_vertex_texel_map_stable`, `scale_zero_alloc_tick` (GC alloc 0 bytes over 200 ticks at L1000 in the editor).

**Acceptance.**

- All keys are green.
- The main-project `git diff` is empty (2.3).
- The Web build runs L1000 in a desktop browser for one full scenario with no exceptions, and its hash sequence matches the editor's.
- An export from the desktop browser parses in `analyze-scalelab.mjs`.
- S1 has been opened on a phone by the user, or is recorded as awaiting the user.
- The report lists the measured desktop-browser p50/p95/p99, sim ms and draws per size, labelled `desktop-browser`.

**Out of scope:** touch commands (AI-155), heroes (AI-156), final art (AI-152) and anything in the main project.

## 5. Parity matrix block

Added as [section 9 of the parity matrix](parity-matrix.md#9-matrix-scale-and-battalions-prompt-sections-3-7-10-from-ai-150), rows 9.01–9.22. The summary counts in its section 1 are at `7a79c66` and exclude section 9.

## 6. Open decisions

1. **The user's phone.** Which phone and browser will the first session use? The export classifies it, but naming it now lets AI-153 prepare the sheet. **Owner:** the user, through the coordinator.
2. **URP in the main manifest now or at AI-158.** Recommended: at AI-158. If it is added now, run the U2 checks in 2.4.
3. **Port 4200.** The coordinator confirms or reassigns it.
4. **iOS.** Is an iPhone in scope for the first gate? If not, the iOS rows stay open, as the plan allows.
5. **Native track.** When will adb or iOS device testing return? It unblocks the native accelerator card and AI-011/AI-063 (track A).
6. **Language of the plan files.** I wrote the edits to the Danish plan files (`MAALEPLAN.md`, `OPGAVER.md`, `START-HER.md` and the SL cards) in Danish to keep each file in one language. Everything else is in English. The coordinator can ask for English instead.

## 7. Files changed in this assignment

- `docs/team/ai-150-scale-architecture.md` (new, this file)
- `docs/architecture.md` (new section: Unity scale architecture)
- `ash-iron-opgaveplan/MAALEPLAN.md` (two tracks; the track B ladder and budget)
- `ash-iron-opgaveplan/OPGAVER.md` (roadmap row group for the scale prototype; SL notes)
- `ash-iron-opgaveplan/START-HER.md` (scale goal sentence and milestone 4)
- `ash-iron-opgaveplan/kort/SL-01.md` … `SL-07.md` (track notes)
- `docs/team/parity-matrix.md` (section 9)

No code, backlog, checkpoint or handoff edits.

## Checkpoint

### AI-150 / Game Architect
- **Status:** Done (decision record; every number is a target until measured).
- **Completed:**
  - Scale architecture: sim choice, lab isolation, URP plan, Web platform, flow fields and hash, combat, interpolation, render path, overlays, cheap looks, battalions, markers and HUD, phone classes and budgets, ladder and scenario, risks.
  - Cards AI-151..AI-159.
  - Parity matrix section 9.
  - Plan docs updated for two tracks.
- **Decisions and files changed:**
  - Lab in its own Unity project `unity/ScaleLab/`, because `FirstMatchRuntime` self-starts in any scene.
  - Single-threaded integer SoA core, Burst-ready, no ECS.
  - Phone-browser Web build as the primary test layer.
  - First-land stays on the built-in pipeline until AI-158.
  - Files are listed in section 7.
- **Validation and results:**
  - Read-only checks only: the manifest, graphics and quality settings, the bundled package versions, the installed build targets, Blender absence, shader usage, the self-start hook, the serve script, the gitignore, and the RenderMeshInstanced limits from the Unity docs.
  - No build, test or measurement was run.
- **Remaining work or blockers:** the user's phone session for AI-153 and AI-157. The native and device track remains blocked.
- **Recommended effort for next assignment:** AI-151, Opus high.
- **Exact next action:** the coordinator adds AI-151..AI-159 to the backlog and dispatches AI-151 milestone S1 to the Game Coder (Opus, high) in `unity/ScaleLab/`, and dispatches AI-154 (RTS expert, docs) in parallel.

## AI-150a amendment: rulings on AI-154 points (2026-12-07)

**Input:** [AI-154 battalion rules](ai-154-battalion-rules.md), commit `4c2acf5`. This amendment is docs only. AI-151 is coding in `unity/ScaleLab/`, and the coordinator relays both rulings to it.

| Point | Verdict | Ruling | Where it is applied |
|---|---|---|---|
| 1. Scan phase uses stable ID mod 4 instead of the dense index | **Accepted** | `(tick + stableId) % 4 == 0`, together with AI-154 §5.1: immediate rescans, every-tick scans for heroes, towers and ships, no stagger on attack resolution, and a nearest-bucket-complete cap of 48. The index phase in the original 2.8 was a defect, because swap-remove would shift phases at every death. Outside battalion mode, scans stay per tick. New lab key `bat_scan_phase_stable_after_swap_remove` | §2.8 and the AI-151 key list (edited in place) |
| 2. Large-battle mode starts at 100 soldiers per side or on the ruleset flag, never in first-land | **Partly accepted** | **Accepted:** never in first-land; the mode is a per-match setting stored in the save. **Rejected:** the live count trigger "alive standard soldiers per side reach 100". It would change what a tap does in the middle of a match, which contradicts AI-154 §7's own "not a flip in mid-fight" and makes selection semantics depend on battle state. **Replaced by:** the flag alone, fixed at match start. The skirmish setup proposes it as on when the population cap allows at least 100 standard soldiers per side, and the scale lab is always on. This supersedes the trigger in AI-154 §7 and §1.3 item 4 ("below the threshold" now means "flag off") | §2.13 (edited in place) |

**Deviation register.** D-151-01..03 and D-154-01..05 are added to [deviation-register.md](deviation-register.md) as **Proposed (lab-only until AI-159)**. The Architect's rulings above close the "Architect pending" notes on D-151-01 and D-151-03. D-151-02 still waits for the Art Director's view on the caps after AI-153.

### AI-150a / Game Architect
- **Status:** Done.
- **Completed:** both rulings; the §2.8 and §2.13 amendments; one new AI-151 key; eight proposed register rows.
- **Decisions and files changed:**
  - Scan phase = stable ID mod 4 (accepted).
  - Battalion mode = per-match flag fixed at start, never in first-land, with no live count trigger.
  - Files: `docs/team/ai-150-scale-architecture.md` and `docs/team/deviation-register.md`.
- **Validation and results:** docs only. No build or test was run.
- **Remaining work or blockers:** the AI-151 coder must apply the stable-ID phase and the new key. The flag's settings row belongs to AI-159 with AI-106. The D-151-02 caps wait for AI-153.
- **Recommended effort for next assignment:** low (relay to AI-151).
- **Exact next action:** the coordinator relays both rulings to the AI-151 Game Coder, who must use `stableId` for the scan phase, add `bat_scan_phase_stable_after_swap_remove`, and run the lab with the large-battle flag always on.

## AI-151 rulings (2026-12-10)

Source: [ai-151-scale-lab.md](ai-151-scale-lab.md) findings F1 to F5. Docs only; no build or test was run. Facts below come from that report; the analyzer line numbers come from reading `unity/scripts/analyze-scalelab.mjs`.

### F1 ruling: option (a), count the respawn pool

- **Why (a):** the 40-tick sustain respawn is a lab-only rule (section 2.8) and the 11 % pool is expected, not a defect. (b) hides real unit loss behind a looser number. (c) changes lethality and the engagement picture, so the lab would no longer resemble Phaser.
- **Replaced rule text, W2, W3 and W4 (W1 stays `visible >= N`):**
  > In every counted second, `alive + pending_respawn >= 0.95 N`, **and** `visible >= 0.80 N`, **and** `visible == alive` (culling never hides a living unit). A window passes when at least 95 % of its seconds pass. W3 keeps `engaged >= 0.25 N` (>= 16 at L64).
- `pending_respawn` is the number of units dead and waiting in the 40-tick pool. The `0.80 N` floor stops "pool" from masking a collapse: the measured 88 to 89 % passes with margin, and a death spiral does not.
- The pass fraction of 95 % of seconds is the existing analyzer behaviour (kept as is). Retained W3 numbers at L1000: 889 alive median, 352 engaged.
- **Analyzer change needed:** `minimumFor` (lines 27 to 30) takes only `visible` and `engaged`. It must also take the per-second pool and alive, and apply the text above. If the export has only cumulative deaths and respawns, derive `pending = deaths - respawns` per second; if neither is exported per second, the lab export needs the field (`pendingRespawn` per second) first. The tests in `analyze-scalelab.test.mjs` must add: pool counted passes, pool 0 with alive 88 % fails the 0.95 N term only when the pool is empty, and `visible < 0.80 N` fails.
- **Owner:** the Game Coder (AI-151 follow-up patch, no new ID). The AI-153 Playtester runs the analyzer but does not edit it. The Reviewer confirms that the old exports re-judge as valid for density before the phone runs are judged.
- **Order:** the analyzer patch lands before the user's phone exports (L64 to L1000) are judged. Do not rerun the phone sessions; the raw intervals and counters are re-analysed offline. If the export lacks the pool data, the phone exports are judged on frame data only and density is marked "not evaluable", not "invalid".
- Section 2.15 table rows for W2, W3, W4 are superseded by the text above.

### Interpretations to confirm

| Interpretation | Ruling |
|---|---|
| Shared far-bank goal per column (F3) | **Confirmed.** It tests the 16-slot cache and shared fields, which is what section 2.7 measures. One goal per battalion (40 fields) is not the production case. Re-run with per-battalion goals only if AI-159 shows the cache is too small. |
| Ridge (row 50, x 16 to 31, gap x 23 to 24) not full width | **Confirmed for the lab, with a note.** A partial ridge can be bypassed, so W4 retreat does not prove the gap is the only route. AI-155 or a later map must add a full-width ridge variant if the retreat-through-gap check (B or C scenarios) is to gate. |
| Sticky-target drop = acquire + 2 cells | **Confirmed**, lab value. Revisit in AI-153 data. |
| Melee needs a clear straight line | **Confirmed**, with the risk that it thins melee engagement at bridges. W3 engagement already passes. |
| Heading stored as a vector | **Confirmed**, implementation detail. |
| Field cost units 100/141 (nav costs / 10 in a ushort) | **Confirmed.** Keep a verifier key that equal-cost paths match the Phaser nav costs ordering. |
| Units inside a freshly walled cell may step out | **Confirmed**, required so an invalidation never traps units. |
| RGBA32F for VAT and instance data | **Confirmed for the lab.** Phone result decides; the Pixel 3 gate in AI-157 must say if half-float or RGBA16F is needed. WebGL2 float-texture support is the risk. |

### F4 ruling: regroup window

- **Goes to AI-155** (P1, Game Coder), as a requirement: state is `Regrouping` until the 80 % rule holds **and** those members are in slots; Idle only when members are in slots. Add a fixture that uses the real 4-wide bridge with a full 25-unit battalion, not a 1.3-cell single file.
- Priority: P1 (it is a readability and trust matter for the status icon, not a gate for AI-153). It does not block the phone run. C2 in ai-154 stays unmet until then.

### F5 ruling: FX tiers

- **Goes to AI-155** as a small item, because tier protection needs selection (T1 = strikes by or aimed at a selected battalion), which exists only from AI-155. No new card.
- Priority: P2 inside AI-155. The Art Director revises the 48, 24 and 8 caps only after AI-153 data. Test key to add: `fx_t1_protected_80pct` (ai-154 F4: at least 80 % of selected-battalion strikes show an effect).

### Gates unaffected

AI-157 stays the single phone gate. The F1 change does not alter the frame-time budget, only how density is judged.

### AI-151 rulings / Game Architect
- Status: Done.
- Completed: F1 option (a) with a 0.80 N floor and a visible == alive check; interpretations confirmed; F4 and F5 assigned to AI-155.
- Decisions and files changed: this section only; the register is unchanged because the F1 rule is a lab measurement rule, not a Phaser deviation.
- Validation and results: docs only; no build or test run.
- Remaining work or blockers: analyzer patch and tests; export field check for the pool.
- Recommended effort for next assignment: medium (analyzer patch), low for the rest.
- Exact next action: the Game Coder patches `minimumFor` in `unity/scripts/analyze-scalelab.mjs`, adds the three tests, and confirms the export carries a per-second pool (or adds `pendingRespawn`); then the AI-153 Playtester runs it on the phone exports.

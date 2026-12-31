using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public enum MarkerKind { Move, Attack, Reject, Select, Cast }

    public sealed class AshAndIronPresentation
    {
        const string ArtRoot = "AshAndIron/ReferenceArt/";
        const float TerrainPlaneHeight = .13f;
        readonly Dictionary<string, Material> materials;
        readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        readonly FirstMatchMotion motion = new FirstMatchMotion();
        readonly Camera camera;
        readonly FirstMatchCombatFx fx;
        readonly Dictionary<int, WorkerMotion> workMotion = new Dictionary<int, WorkerMotion>();
        readonly FirstMatchBuilderView builders = new FirstMatchBuilderView(); // AI-410
        readonly HashSet<int> raised = new HashSet<int>(); // AI-469: heroes sorted in front of their crowd
        readonly FirstMatchRoofFade roofs = new FirstMatchRoofFade(); // AI-397
        public float SortDepth(int entityId, float feetY) => builders.Depth(entityId, feetY) - (raised.Contains(entityId) ? FirstMatchFightRead.HeroLift : 0f); // AI-469: the tap follows the raised hero // AI-410: the tap tie-break follows what is drawn
        public bool DrawnOverSite(int entityId) => builders.Lifted(entityId); // AI-410
        Texture2D fogTexture;
        Material fogMaterial;
        Renderer fogRenderer;
        Mesh groundMesh, fogMesh; // AI-513
        MeshRenderer campaignGroundTint;
        string groundTintMission;
        static readonly Sprite[] commandGlyphs = new Sprite[(int)MarkerKind.Cast + 1];
        SpriteRenderer orderMarker;
        float orderMarkerUntil, markerStart, markerBase;

        public AshAndIronPresentation(Camera camera, Dictionary<string, Material> materials)
        {
            this.camera = camera;
            this.materials = materials;
            fx = new FirstMatchCombatFx(camera, SpriteFor, motion.TryGetRendered); // AI-089
        }

        public FirstMatchCombatFx CombatFx => fx;
        // AI-089: called once per sim tick; reads the state only.
        public void ObserveCombat(MatchState state, bool seenOnly = false) { seats = state; fx.ViewFed = seenOnly; /* AI-424: only a session passes true */ FirstMatchSeatColour.Observe(state); fx.Observe(state, FirstMatchCombatFx.Clock(Time.unscaledTime)); corpseView.Sync(state); if (env != null && env.Observe(state, seenOnly) && envFogSeen) env.Refresh(fogLast, fogW, fogH); } // AI-161c: corpses from the state
        // AI-402: before the views of a frame: the seats decide race and colour from the very first frame (no tick may have run yet, and a new or loaded
        // match must not keep the old one's seats), and both races' painted atlases are ready before anything is drawn.
        public void BeginViews(MatchState state)
        {
            SetCampaignGroundTint(state);
            seats = state; FirstMatchSeatColour.Observe(state);
            FirstMatchAtlasArt.Preload(FirstMatchRaces.RaceOf(state, 0), FirstMatchRaces.RaceOf(state, 1));
            FirstMatchAtlasArt.Demand(state); // AI-400d: harbours, ships and the Orc siege engine, once the match has them
            RefreshMissionScenery(state);
        }
        readonly FirstMatchCorpseView corpseView = new FirstMatchCorpseView();
        MatchState seats; // AI-095b: read-only, for the race of a seat (F-093-05) and the progression HP maximum

        // Destroy outside play mode is an error; the fixtures build the world in the editor.
        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
        GameObject worldRoot;
        Texture2D terrainTexture;
        Material terrainMaterial;
        readonly List<(SpriteRenderer renderer, int x, int y)> landmarks = new List<(SpriteRenderer, int, int)>();
        FirstMatchEnvArt env; bool envFogSeen; // AI-312d: atlas-mode props (null = default props)
        FirstMatchEnvArt missionScenery;
        GameObject missionSceneryRoot;
        string sceneryMission;
        string worldMap = "";
        int fogW = FirstMatchVisibility.Width, fogH = FirstMatchVisibility.Height;
        int[] fogLast;
        Color32[] fogPixels;
        FirstMatchSoftFog softFog; // AI-396: the soft fog of the painted art (null = classic)
        // AI-396: what the painting costs on the device, in the player log only (the fixtures' logs stay as they are)
        int fogSteps; double fogStepMs, fogWorstMs;
        static void CostLog(string line) { if (!Application.isEditor) Debug.Log("AI396_COST " + line); }
        static double Ms(long since) => (System.Diagnostics.Stopwatch.GetTimestamp() - since) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        public string WorldMap => worldMap;

        // AI-468: the menu's map is painted a little per frame while the menu is up, so PLAY NOW has less to wait for. Only pictures that depend on the
        // map alone are made here; BuildWorld takes them, or finishes them itself, and nothing of an unfinished one is ever shown.
        // AI-489: with `build` the whole world of the map is then made behind the menu, so a start on that map builds nothing.
        public const int AheadWait = 15; // frames the menu must hold one map before it is painted, so stepping through the maps paints none of them
        public const double AheadMs = 30; // the most one menu frame spends on it
        bool unused; // AI-489: built behind the menu; no match has looked at it yet
        FirstMatchTerrainArt.Job ahead; FirstMatchSoftFog aheadFog; string aheadMap; int aheadHeld;

        // True when the world shown is this map's.
        public bool PrepareMap(string mapId, bool build = false)
        {
            if (!FirstMatchEnvArt.Available) return false; // the painted art only
            if (mapId == worldMap) { DropPrepared(); return true; }
            if (mapId != aheadMap) { DropPrepared(); aheadMap = mapId; return false; }
            if (aheadHeld < AheadWait && worldMap.Length > 0) { aheadHeld++; return false; } // AI-489: the first map of a page load is painted at once
            var terrain = mapId == FirstMatchSettings.FirstLand ? null : FirstMatchMaps.Get(mapId);
            if (terrain == null && mapId != FirstMatchSettings.FirstLand) return false;
            int w = terrain == null ? FirstMatchVisibility.Width : terrain.Map.Width, h = terrain == null ? FirstMatchVisibility.Height : terrain.Map.Height;
            if (ahead == null) { ahead = new FirstMatchTerrainArt.Job(w, h, terrain?.Map, true); ahead.HideAll(); }
            else if (!ahead.Done) ahead.Step(System.Diagnostics.Stopwatch.GetTimestamp() + (long)(AheadMs * System.Diagnostics.Stopwatch.Frequency / 1000));
            else if (aheadFog == null) aheadFog = new FirstMatchSoftFog(w, h);
            else if (build) { BuildWorld(mapId); unused = true; return true; }
            return false;
        }

        // AI-489: true once for a world the menu built, so its first match is framed as a newly built one is.
        public bool TakeUnused() { var was = unused; unused = false; return was; }

        // AI-489: what every painted world needs once, read at page load, so a quick tap does not pay for it.
        public void WarmUp() { if (FirstMatchEnvArt.Available) _ = FirstMatchGroundDetail.Material; }

        public void DropPrepared() { ahead = null; aheadFog = null; aheadMap = null; aheadHeld = 0; }

        // AI-144: rebuilds the ground, props and fog for a map ("" or first-land = the original 36x26 first land).
        public void BuildWorld() => BuildWorld(null);

        public void BuildWorld(string mapId)
        {
            var terrain = mapId == null || mapId == FirstMatchSettings.FirstLand ? null : FirstMatchMaps.Get(mapId);
            ClearCampaignGroundTint();
            groundTintMission = null;
            if (worldRoot != null) { FirstMatchGroundDetail.Free(worldRoot); Kill(worldRoot); }
            if (fogTexture != null) Kill(fogTexture);
            if (fogMaterial != null) Kill(fogMaterial);
            if (terrainTexture != null) Kill(terrainTexture);
            if (terrainMaterial != null) Kill(terrainMaterial);
            worldRoot = new GameObject("world");
            landmarks.Clear();
            ClearMissionScenery();
            env = FirstMatchEnvArt.Available ? new FirstMatchEnvArt(camera, worldRoot.transform) : null; envFogSeen = false;
            if (env != null && camera.transparencySortMode != TransparencySortMode.CustomAxis) { camera.transparencySortMode = TransparencySortMode.CustomAxis; camera.transparencySortAxis = new Vector3(0, 0, 1); }
            worldMap = terrain == null ? FirstMatchSettings.FirstLand : mapId;
            fogLast = null; knownSites.Clear(); unused = false;
            if (terrain != null) { BuildMapWorld(terrain); DropPrepared(); return; }
            fogW = FirstMatchVisibility.Width; fogH = FirstMatchVisibility.Height;
            BuildPaintedGround("First Land", null);
            if (env != null) BuildGroundDetail(FirstLandTile, FirstMatchGroundDetail.Seed(FirstMatchSettings.FirstLand), true);

            // AI-456: the painted art draws the First Land rock from its cells like every other ridge; these rows are the classic art.
            if (env == null) for (var x = 0; x < FirstMatchVisibility.Width; x += 2)
            {
                Prop("rock-" + ((x / 2) % 3), x, 0, 1.15f);
                Prop("rock-" + ((x / 2 + 1) % 3), x, FirstMatchVisibility.Height - 1, 1.15f);
            }
            if (env == null) for (var y = 2; y < FirstMatchVisibility.Height - 1; y += 2)
            {
                Prop("rock-" + ((y / 2) % 3), 0, y, 1.15f);
                Prop("rock-" + ((y / 2 + 1) % 3), FirstMatchVisibility.Width - 1, y, 1.15f);
            }
            if (env == null) for (var y = 1; y < FirstMatchVisibility.Height - 1; y += 2)
            {
                if (y >= 11 && y <= 14) continue;
                Prop("rock-" + (y % 3), 17, y, 1.05f);
                Prop("rock-" + ((y + 1) % 3), 18, y, 1.05f);
            }

            Prop("mine-0", 2, 9, 1.85f);
            Prop("mine-0", 33, 9, 1.85f);
            Prop("quarry-0", 9, 18, 1.68f);
            Prop("quarry-0", 26, 18, 1.68f);
            for (var i = 0; i < 3; i++)
            {
                Prop("forest-" + i, 1.85f + i * .15f, 17 + (i % 2) * .3f, 1.05f); // AI-487 (N-5): the trees stand on the one cell that hides units
                Prop("forest-" + i, 32.85f + i * .15f, 17 + (i % 2) * .3f, 1.05f);
            }
            if (env != null) { ScatterDecor(FirstMatchVisibility.Width, FirstMatchVisibility.Height, null); env.AddLandmark(FirstMatchLandmarks.Of(FirstMatchSettings.FirstLand)); } // AI-465
            BuildFog();
            DropPrepared();
        }

        // AI-540: the same plane and apron as the fog. It draws over ground detail (1991)
        // and under fog (2995), props and sprites. The built-in white texture adds no allocation.
        public void SetCampaignGroundTint(MatchState state)
        {
            var missionId = FirstMatchMissions.Is(state) ? state.mission.id : null;
            if (groundTintMission == missionId || fogRenderer == null) return;
            groundTintMission = missionId;
            var tint = CampaignPageText.GroundTint(missionId);
            if (tint.a == 0) { ClearCampaignGroundTint(); return; }

            if (campaignGroundTint == null)
            {
                var plane = new GameObject("campaign ground tint");
                plane.transform.SetParent(fogRenderer.transform, false);
                plane.AddComponent<MeshFilter>().sharedMesh = fogMesh;
                campaignGroundTint = plane.AddComponent<MeshRenderer>();
                campaignGroundTint.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                campaignGroundTint.receiveShadows = false;
                campaignGroundTint.sharedMaterial = new Material(Shader.Find("Sprites/Default"))
                {
                    name = "Ash & Iron campaign ground tint",
                    renderQueue = 1992,
                    mainTexture = Texture2D.whiteTexture,
                };
            }
            campaignGroundTint.sharedMaterial.color = tint;
        }

        void ClearCampaignGroundTint()
        {
            if (campaignGroundTint == null) return;
            campaignGroundTint.enabled = false;
            Kill(campaignGroundTint.sharedMaterial);
            Kill(campaignGroundTint.gameObject);
            campaignGroundTint = null;
        }

        // AI-312d: sparse deterministic decor on empty grass (about 1 cell in 16): never beside a road, water, rock, forest or deposit, and not on the First Land track.
        // Footprints are handled at run time (FirstMatchEnvArt.Observe hides decor within 3 cells of any building).
        void ScatterDecor(int w, int h, FirstMatchMapData map)
        {
            foreach (var spot in DecorSpots(w, h, map == null ? (System.Func<int, int, MapTile>)FirstLandTile : map.TileAt, map == null))
                if (map == null || !BesideProp(map, spot.x, spot.y)) env.AddDecor(spot.x, spot.y, spot.hash);
        }

        // AI-521: no random bush inside a campaign map's houses, fences and the like.
        static bool BesideProp(FirstMatchMapData map, float x, float y)
        {
            for (var i = 0; i < map.PropCount; i++)
            {
                var p = map.PropAt(i);
                if (MapProps.TryGet(p.Art, out var k) && x > p.X - 1.5f && x < p.X + k.Width + .5f && y > p.Y - 1.5f && y < p.Y + k.Height + .5f) return true;
            }
            return false;
        }

        // AI-468: a deposit beside counts as grass here: decor missing round a hidden mine or wood would give it away.
        public static List<(float x, float y, int hash)> DecorSpots(int w, int h, System.Func<int, int, MapTile> tile, bool firstLand)
        {
            var spots = new List<(float, float, int)>();
            for (var y = 2; y < h - 2; y++) for (var x = 2; x < w - 2; x++)
            {
                var hash = FirstMatchEnvArt.Hash(x, y, 9);
                if (hash % 16 != 0 || tile(x, y) != MapTile.Grass) continue;
                var ok = true;
                for (var dy = -2; dy <= 2 && ok; dy++) for (var dx = -2; dx <= 2 && ok; dx++)
                {
                    var near = tile(x + dx, y + dy);
                    ok = near == MapTile.Grass || near == MapTile.Mine || near == MapTile.Quarry || near == MapTile.Forest;
                    if (firstLand && (x + dx == 17 || x + dx == 18)) ok = false;
                }
                if (ok && firstLand) ok = Mathf.Abs(y - (12.9f + Mathf.Sin(x * .19f) * .85f)) > 2.2f; // off the worn track
                if (!ok) continue;
                spots.Add((x + ((hash >> 8) % 7 - 3) * .1f, y + ((hash >> 12) % 7 - 3) * .1f, hash));
            }
            return spots;
        }

        void BuildPaintedGround(string mapName, FirstMatchMapData map)
        {
            var centre = new Vector3((fogW - 1) * .5f, 0, (fogH - 1) * .5f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = mapName + " · textured meadow";
            ground.transform.SetParent(worldRoot.transform, false);
            ground.transform.position = centre - Vector3.up * .08f;
            ground.transform.localScale = new Vector3(fogW, .16f, fogH);
            ground.GetComponent<Renderer>().enabled = false;

            var since = System.Diagnostics.Stopwatch.GetTimestamp();
            var ready = env != null && aheadMap == worldMap ? ahead : null; // AI-468
            var had = ready == null ? "no" : ready.Done ? "all" : "part";
            ready?.Step(long.MaxValue);
            var job = ready ?? new FirstMatchTerrainArt.Job(fogW, fogH, map, env != null);
            FirstMatchStartCost.Mark("clear_old");job.HideAll(); // AI-478: only explored cells are painted
            job.Step(long.MaxValue);
            groundCopies = (SystemInfo.copyTextureSupport & UnityEngine.Rendering.CopyTextureSupport.Basic) != 0;
            terrainTexture = job.Texture(!groundCopies);
            job.Pixels = null; this.ground = job; groundWhole = false;
            FirstMatchStartCost.Mark("ground had="+had);CostLog("ground " + fogW + "x" + fogH + " painted=" + (env != null) + " ahead=" + had + " ms=" + Ms(since).ToString("F1"));
            var shader = Shader.Find("Sprites/Default"); // AI-513: the ground mesh carries the shade of the land past the edge in its colours
            terrainMaterial = new Material(shader)
            {
                name = "Ash & Iron painted ground",
                mainTexture = terrainTexture,
                renderQueue = 1990
            };

            var canvas = GameObject.CreatePrimitive(PrimitiveType.Quad);
            canvas.name = "painted battlefield";
            canvas.transform.SetParent(worldRoot.transform, false);
            canvas.transform.position = centre + Vector3.up * TerrainPlaneHeight;
            canvas.transform.rotation = Quaternion.Euler(90, 0, 0);
            canvas.transform.localScale = new Vector3(fogW, fogH, 1);
            Kill(canvas.GetComponent<Collider>());
            canvas.GetComponent<Renderer>().sharedMaterial = terrainMaterial;
            if (groundMesh != null) Kill(groundMesh);
            canvas.GetComponent<MeshFilter>().sharedMesh = groundMesh = FirstMatchApron.Mesh(fogW, fogH, FirstMatchApron.Shade);
        }

        // AI-478: the ground learns what the seat has explored. Only the blocks round a newly learnt cell are painted and sent to the texture.
        FirstMatchTerrainArt.Job ground; Texture2D groundStage; Color32[] groundBlock; bool groundCopies, groundWhole;
        void RevealGround(int[] visibility)
        {
            if (ground == null) return;
            groundWhole = visibility == null;
            int count = ground.Reveal(visibility, knownSites);
            if (count == 0) return;
            const int tile = FirstMatchTerrainArt.Job.Tile;
            if (groundBlock == null) groundBlock = new Color32[tile * tile];
            if (groundCopies && groundStage == null) groundStage = new Texture2D(tile, tile, TextureFormat.RGBA32, true) { name = "ground block" };
            for (var n = 0; n < count; n++)
            {
                ground.PaintDirty(n, groundBlock, out var x0, out var y0);
                if (!groundCopies) { terrainTexture.SetPixels32(x0, y0, tile, tile, groundBlock); continue; }
                groundStage.SetPixels32(groundBlock); groundStage.Apply(true, false);
                // the block's own smaller sizes go with it where it starts on their grid; the camera never shows the ground smaller than a quarter
                for (var level = 0; level < 3 && level < terrainTexture.mipmapCount && x0 % (1 << level) == 0 && y0 % (1 << level) == 0; level++)
                    Graphics.CopyTexture(groundStage, 0, level, 0, 0, tile >> level, tile >> level, terrainTexture, 0, level, x0 >> level, y0 >> level);
            }
            if (!groundCopies) terrainTexture.Apply(true, false);
        }

        static MapTile FirstLandTile(int x, int y) =>
            ((x == 2 || x == 33) && y == 9) ? MapTile.Mine : ((x == 9 || x == 26) && y == 18) ? MapTile.Quarry
            : ((x == 2 || x == 33) && y == 17) ? MapTile.Forest : FirstMatchPath.IsPassable(x, y) ? MapTile.Grass : MapTile.Rock;

        // AI-456: painted art only. Flat detail on the ground and the stones of the ridges, both from the cell types alone.
        void BuildGroundDetail(System.Func<int, int, MapTile> tile, int seed, bool firstLand)
        {
            var since = System.Diagnostics.Stopwatch.GetTimestamp();
            var decals = FirstMatchGroundDetail.Scatter(tile, fogW, fogH, seed, firstLand);
            env.Ground = new FirstMatchGroundDetail.Layer(worldRoot.transform, decals, fogW, fogH, TerrainPlaneHeight + FirstMatchGroundDetail.RockLift, FirstMatchGroundDetail.Material); // AI-468: drawn as explored
            var stones = FirstMatchGroundDetail.Ridge(tile, fogW, fogH, seed);
            foreach (var stone in stones) if (!FirstMatchLandmarks.Clears(worldMap, stone.cx, stone.cy)) env.AddStone(stone, seed); // AI-465: a landmark's foot stays in view
            FirstMatchStartCost.Mark("detail");CostLog("detail decals=" + decals.Count + " stones=" + stones.Count + " mesh_bytes=" + FirstMatchGroundDetail.Bytes(decals) + " ms=" + Ms(since).ToString("F1"));
        }

        void BuildMapWorld(MapTerrain terrain)
        {
            var map = terrain.Map;
            int w = map.Width, h = map.Height;
            fogW = w; fogH = h;
            BuildPaintedGround(map.Name, map);
            if (env != null) BuildGroundDetail(map.TileAt, FirstMatchGroundDetail.Seed(map.Id), false);

            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
            {
                switch (map.TileAt(x, y))
                {
                    case MapTile.Rock: if (env == null) Prop("rock-" + ((x + y) % 3), x, y, 1.2f); break;
                    case MapTile.Forest:
                        if (((x + y) & 1) == 0 && (env == null || !FirstMatchLandmarks.Clears(map.Id, x, y))) Prop("forest-" + ((x * 13 + y * 7) % 3), x, y, 1.62f + ((x * 7 + y * 11) & 7) * .045f);
                        break;
                    case MapTile.Mine: Prop("mine-0", x, y, 1.85f); break;
                    case MapTile.Quarry: Prop("quarry-0", x, y, 1.68f); break;
                }
            }
            if (env != null) { ScatterDecor(w, h, map); env.AddLandmark(FirstMatchLandmarks.Of(map.Id)); env.AddMapProps(map); } // AI-465, AI-521
            FirstMatchStartCost.Mark("props");
            BuildFog();
        }

        void ClearMissionScenery()
        {
            if (missionSceneryRoot != null)
            {
                missionSceneryRoot.SetActive(false);
                Kill(missionSceneryRoot);
            }
            missionSceneryRoot = null;
            missionScenery = null;
            sceneryMission = null;
        }

        void RefreshMissionScenery(MatchState state)
        {
            var id = FirstMatchMissions.Is(state) && state.settings.map == worldMap ? state.mission.id : null;
            if (sceneryMission != id)
            {
                ClearMissionScenery();
                sceneryMission = id;
                if (id != null && env != null)
                {
                    missionSceneryRoot = new GameObject("mission scenery");
                    missionSceneryRoot.transform.SetParent(worldRoot.transform, false);
                    missionScenery = new FirstMatchEnvArt(camera, missionSceneryRoot.transform);
                    missionScenery.AddMissionProps(id, worldMap);
                }
            }
            // Use scouting even if a presentation option disables the fog overlay.
            if (missionSceneryRoot == null) return;
            var visibility = state.humanVisibility;
            bool ready = visibility != null && visibility.Length == fogW * fogH;
            missionSceneryRoot.SetActive(ready);
            if (ready) missionScenery.Refresh(visibility, fogW, fogH);
        }

        public GameObject MakeEntity(MatchUnit entity)
        {
            var root = new GameObject(entity.kind + " #" + entity.id);
            var art = new GameObject("painted sprite");
            art.transform.SetParent(root.transform, false);
            art.transform.rotation = camera.transform.rotation;
            var renderer = art.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFor(entity);
            renderer.sortingOrder = SortOrder(entity);
            if (IsStructure(entity) && FirstMatchAtlasArt.OccluderMaterial != null) renderer.sharedMaterial = FirstMatchAtlasArt.OccluderMaterial; // AI-319: a default-art structure hides units too
            var scale = IsStructure(entity) ? (FirstMatchRaces.IsHeadquarters(entity.kind) ? 1.8f : 1.55f) : 1.25f;
            art.transform.localScale = Vector3.one * scale;
            art.transform.localPosition = new Vector3(0, IsStructure(entity) ? 1.35f : .8f, 0);
            if (IsStructure(entity) && renderer.sprite != null)
            {
                var outline = renderer.sprite.bounds;
                var screenUp = camera.transform.up;
                const float groundClearance = .025f;
                float baseOnScreen = art.transform.localPosition.y * screenUp.y + outline.min.y * scale;
                float contactZ = (baseOnScreen - groundClearance * screenUp.y) / Mathf.Max(.1f, screenUp.z);
                FirstMatchStructureArt.AddContact(root.transform, new Vector3(0, groundClearance, contactZ),
                    outline.size.x * scale * .84f, outline.size.y * scale * .34f);
            }
            if (FirstMatchSimulation.IsWorker(entity)) workMotion[entity.id] = new WorkerMotion(art.transform, renderer.sortingOrder + 1);

            MakeRing(root.transform, entity, scale);
            var bar = new GameObject("hp bar"); bar.transform.SetParent(root.transform, false);
            bar.transform.localPosition = new Vector3(0, 2.5f, 0); // structures keep the roof-band bar; units are placed per frame at the sprite top
            var order = 0;
            foreach (var part in new[] { "back", "track", "fill" })
            {
                var p = new GameObject(part); p.transform.SetParent(bar.transform, false);
                var pr = p.AddComponent<SpriteRenderer>(); pr.sprite = fx.PixelSprite; pr.sortingOrder = BarOrder + order++; // above every unit sprite, ring, swing and flame
                pr.color = part == "back" ? new Color(.02f, .03f, .03f, .95f) : part == "track" ? new Color(.26f, .08f, .08f, 1f) : Color.green;
            }
            foreach (var end in new[] { "enemy left", "enemy right" }) // AI-439: an enemy bar ends in two diamonds, readable without colour
            {
                var p = new GameObject(end); p.transform.SetParent(bar.transform, false);
                var pr = p.AddComponent<SpriteRenderer>(); pr.sprite = EnemyCapSprite(); pr.sortingOrder = BarOrder + order; pr.enabled = false;
            }
            bar.SetActive(false);
            if (!IsStructure(entity) && entity.team != FirstMatchRaces.PlayerTeam) MakeCollar(root.transform);
            return root;
        }

        // AI-302c: true when this unit is drawn from a baked atlas (some kind ids are shared between races, so the seat race decides).
        bool AtlasKind(MatchUnit e) => FirstMatchAtlasArt.Has(e.kind, FirstMatchRaces.RaceOf(seats, e.team));

        // AI-309b: true when this structure is drawn from a baked building atlas (art=atlas, a Human Hall, Tower, Barracks, Smithy, Range or Farm).
        bool AtlasBuilding(MatchUnit e) => FirstMatchAtlasArt.HasBuilding(e.kind, SeatRace(e));
        string SeatRace(MatchUnit e) => FirstMatchRaces.RaceOf(seats, e.team); // AI-400b: building art follows the owning seat's race

        public void UpdateEntity(GameObject view, MatchUnit entity, bool selected, bool visible, Vector2 nextPosition, float stepProgress, bool advanceMotion, float renderTick = 0f, bool concealed = false)
        {
            view.SetActive(visible);
            builders.Restore(entity.id); // AI-410
            var painted = AtlasKind(entity); // AI-469: asked once a frame
            var logical = new Vector2(entity.x, entity.y);
            var rendered = motion.Sample(entity.id, logical, nextPosition, stepProgress, visible, advanceMotion);
            var pose = fx.Pose(entity.id, FirstMatchCombatFx.Clock(Time.unscaledTime), painted, painted ? motion.DenseOf(entity.id) : 0f);
            var drawn = rendered + motion.SpreadOf(entity.id); // AI-317: crowd spread moves the whole view (sprite, ring, bar, y-sort); `rendered` stays the walk distance source
            if (entity.order == "Gather" && entity.harvestSite > 0 && entity.resource == 0 && entity.work > 0 && entity.cargo == 0 && painted)
            {   // AI-330: an atlas gold gatherer swings on the dirt in front of the mine door (darker value behind the pick), not on the stone flank; drawn only, the sim cell is untouched
                FirstMatchDeposits.Decode(entity.harvestSite, out var sx, out var sy);
                var t = Mathf.SmoothStep(0f, 1f, (entity.work - 1 + renderTick % 1f) / 6f);
                drawn = Vector2.Lerp(drawn, new Vector2(sx, Mathf.Min(drawn.y, sy - 1.05f)), t);
            }
            if (!IsStructure(entity)) drawn = motion.Glide(entity.id, logical, drawn, CellsPerSecond(entity), advanceMotion); // AI-415: no popping
            view.transform.position = new Vector3(drawn.x, .18f, drawn.y);
            workMotion.TryGetValue(entity.id, out var worker);
            if (!visible) { worker?.Clear(); return; }
            bool insideMine = false;
            var art = view.transform.Find("painted sprite");
            if (art != null)
            {
                art.rotation = camera.transform.rotation;
                var renderer = art.GetComponent<SpriteRenderer>();
                var next = SpriteFor(entity);
                if (next != null) renderer.sprite = next;
                var structure = IsStructure(entity);
                var dense = structure || !painted ? 0f : motion.DenseOf(entity.id); // AI-469: painted units in a crowded fight
                pose.rim = !structure && entity.team == FirstMatchRaces.PlayerTeam && motion.RimOf(entity.id);
                var scale = structure ? (FirstMatchRaces.IsHeadquarters(entity.kind) ? 1.8f : 1.55f) : 1.25f;
                art.localPosition = new Vector3(pose.dx, (structure ? 1.35f : .8f) + pose.dy, pose.dz);
                art.localScale = new Vector3(scale * pose.sx, scale * pose.sy, scale);
                var atlasBuilding = structure && AtlasBuilding(entity);
                var tint = atlasBuilding ? Color.white // the c1-c3 construction sprites replace the fade-in
                    : entity.order == "Building"
                    ? new Color(1, 1, 1, Mathf.Lerp(.42f, 1f, Mathf.Clamp01(entity.work / 140f)))
                    : new Color(1, 1, 1, concealed ? .62f : 1f);
                renderer.color = !structure && painted ? tint : FirstMatchComfort.Calm ? tint : FirstMatchCombatFx.Tint(tint, pose); // AI-473: calm has no hit flash; AI-455: a painted unit flashes white by material, not red
                if (entity.team != FirstMatchRaces.PlayerTeam && dense > 0f) // AI-469: the enemy a shade darker, sides told apart by value
                { var v = Mathf.Lerp(1f, FirstMatchFightRead.EnemyShade, dense); var col = renderer.color; renderer.color = new Color(col.r * v, col.g * v, col.b * v, col.a); }
                if (entity.team != FirstMatchRaces.PlayerTeam && dense > 0f && !FirstMatchComfort.ClearColours) // AI-494: clear colours has its own enemy tint
                    renderer.color *= FirstMatchFightRead.Wash(FirstMatchAtlasArt.SeatColour(FirstMatchSeatColour.Of(entity.team)), dense);
                if (worker != null)
                    insideMine = worker.Paint(art, renderer, entity, nextPosition, renderTick, camera.transform.rotation, painted);
                // AI-302b/c. AI-421: a gold worker fading out of the mine stays painted (the worker's alpha is on the renderer), not the classic sprite.
                if (painted)
                {
                    FirstMatchAtlasArt.Apply(art, renderer, entity, SeatRace(entity), logical, nextPosition, drawn, camera, pose, FirstMatchCombatFx.Clock(Time.unscaledTime));
                    if (!structure)
                    {
                        var body = dense > 0f && FirstMatchRaces.IsCombat(entity.kind) && !FirstMatchRaces.IsHero(entity.kind) && !FirstMatchRaces.IsShip(entity.kind) ? Mathf.Lerp(1f, FirstMatchRaces.RoleOf(entity.kind) == Role.Blade ? FirstMatchFightRead.SmallWide : FirstMatchFightRead.SmallBody, dense) : 1f;
                        art.localScale *= body; motion.SetBody(entity.id, body); FirstMatchAtlasArt.Shrunk(entity.id, body);
                        // AI-469: the hero sorts as if nearer: toward the camera only, so the picture stays where it is (orthographic)
                        if (dense > .05f && FirstMatchRaces.IsHero(entity.kind)) { art.position -= camera.transform.forward * (FirstMatchFightRead.HeroLift / Mathf.Max(.1f, camera.transform.forward.z)); raised.Add(entity.id); }
                        else raised.Remove(entity.id);
                    }
                }
                if (atlasBuilding)
                {
                    var buildMax = Mathf.Max(1, FirstMatchTroops.BuildTicks(entity.kind)); var hpMax = Mathf.Max(1, seats != null ? FirstMatchProgression.MaxHp(seats, entity) : FirstMatchCombatFx.MaxHp(entity));
                    FirstMatchAtlasArt.ApplyBuilding(art, renderer, entity, SeatRace(entity), entity.order == "Building" ? Mathf.Clamp01(entity.work / (float)buildMax) : -1f, entity.hp / (float)hpMax, camera, pose, FirstMatchAtlasArt.DryPort(seats, entity.kind, entity.x, entity.y));
                    RingBehind(view.transform.Find("selection ring"), art, renderer);
                }
                if (!structure && painted) FirstMatchAtlasArt.Silhouette(art, renderer, entity.team, !insideMine && entity.hp > 0); // AI-319
                if (painted && !structure && view.transform.Find("selection ring") is Transform atlasRing)
                {
                    if (FirstMatchRaces.IsShip(entity.kind)) // AI-400d: round the hull, centred on the foot pivot
                    { atlasRing.localScale = new Vector3(FirstMatchAtlasArt.ShipRingWidth, FirstMatchAtlasArt.ShipRingDepth, 1); atlasRing.localPosition = new Vector3(0, .02f, 0); }
                    else atlasRing.localScale = new Vector3(UnitRingWidth, UnitRingDiameter, 1) * FirstMatchAtlasArt.RingScale(entity.kind, SeatRace(entity)); // AI-302j: the ring follows the per-kind draw_scale
                }
                // AI-410: a working builder is drawn in front of its own painted site
                if (worker != null && painted && FirstMatchAtlasArt.YSort && FirstMatchBuilderView.Site(seats, entity, drawn - motion.SpreadOf(entity.id)) is MatchUnit site && AtlasBuilding(site))
                    builders.Lift(entity.id, camera, view.transform, art, site.y);
            }
            if (art != null && IsStructure(entity)) roofs.Paint(seats, entity, camera, art, motion.Fighting, motion.OwnFighting); // AI-397, AI-423, AI-448
            UpdateCollar(view, entity, insideMine);
            UpdateHeroMark(view, entity, insideMine);
            UpdateHpBar(view, entity);
            if (insideMine) view.transform.Find("hp bar")?.gameObject.SetActive(false);
            var ring = view.transform.Find("selection ring");
            if (ring != null)
            {
                ring.gameObject.SetActive(selected && !insideMine);
            }
            var cue = view.transform.Find("selection cue"); if (cue != null) cue.gameObject.SetActive(selected && !insideMine);
        }

        // AI-469: a body in a crowd is drawn a little smaller, never a hero and never a ship or a worker.
        public float BodyScale(MatchUnit u) => motion.BodyOf(u.id); // as last drawn: 1 outside a crowd

        // AI-469: one calm gold mark over the own hero while it fights.
        public const string HeroMarkName = "hero mark";
        static Sprite heroMark;
        void UpdateHeroMark(GameObject view, MatchUnit entity, bool insideMine)
        {
            if (entity.team != FirstMatchRaces.PlayerTeam || !FirstMatchRaces.IsHero(entity.kind)) return;
            var mark = view.transform.Find(HeroMarkName);
            var show = entity.hp > 0 && !insideMine && AtlasKind(entity) && fx.InCombat(entity.id);
            if (mark == null)
            {
                if (!show) return;
                var go = new GameObject(HeroMarkName); go.transform.SetParent(view.transform, false);
                var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = HeroMarkSprite(); sr.sortingOrder = BarOrder + 6; mark = go.transform;
            }
            mark.gameObject.SetActive(show);
            if (!show) return;
            mark.rotation = camera.transform.rotation;
            mark.position = view.transform.position + new Vector3(0, FirstMatchAtlasArt.FootY, 0) + camera.transform.up * (FirstMatchAtlasArt.BarTop(entity.kind, SeatRace(entity)) + .42f);
        }

        static Sprite HeroMarkSprite()
        {
            if (heroMark != null) return heroMark;
            const int n = 48;
            var px = FirstMatchCombatHud.Raster(n, (dx, dy) =>
            {   // a downward gold chevron-shield with a dark iron rim (dy up)
                bool In(float grow) => dy <= .22f + grow && dy >= -.42f - grow * 1.6f && Mathf.Abs(dx) <= (dy + .42f) * .68f + grow * 1.3f;
                return In(0f) ? new Color32(255, 208, 72, 255) : new Color32(28, 16, 8, (byte)(In(.14f) ? 255 : 0));
            });
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { name = "ai469-hero", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(px); tex.Apply(false, true);
            return heroMark = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n / .5f);
        }

        // AI-415: the unit's normal walking speed (20 ticks a second, one cell per Pace movement points, with Troop Speed and speed auras).
        float CellsPerSecond(MatchUnit u) => 20f * (1f + (seats == null ? 0f : .05f * FirstMatchProgression.Level(seats, u.team, FirstMatchProgression.Speed) + FirstMatchAbilities.SpeedStep(seats, u)))
            / Mathf.Max(1, FirstMatchSimulation.Pace(u));

        // One cached attachment per worker. Gather order, work, load, and the completed work tick drive the pose.
        sealed class WorkerMotion
        {
            const float EntryTicks = 6f, ExitTicks = 7f, StrikeTicks = 10f;
            readonly SpriteRenderer attachment;
            readonly SpriteRenderer stowedPick;
            Vector3 mineMouth;
            bool mining;
            float exitTick = float.NegativeInfinity;
            int facing = 1;

            public WorkerMotion(Transform parent, int order)
            {
                var prop = new GameObject("worker tool or load");
                prop.transform.SetParent(parent, false);
                attachment = prop.AddComponent<SpriteRenderer>();
                attachment.sortingOrder = order;
                attachment.enabled = false;
                var back = new GameObject("worker stowed pick");
                back.transform.SetParent(parent, false);
                stowedPick = back.AddComponent<SpriteRenderer>();
                stowedPick.sortingOrder = order - 2;
                stowedPick.enabled = false;
            }

            public void Clear()
            {
                mining = false;
                exitTick = float.NegativeInfinity;
                attachment.enabled = false;
                stowedPick.enabled = false;
            }

            public bool Paint(Transform body, SpriteRenderer renderer, MatchUnit unit, Vector2 next, float tick, Quaternion billboard, bool atlas = false)
            {
                Sprite prop = null;
                var position = Vector3.zero;
                float angle = 0f, alpha = 1f;
                var offset = Quaternion.identity;
                bool working = unit.order == "Gather" && unit.harvestSite > 0;
                bool quarrying = working && unit.work > 0 && unit.resource == 2 && unit.cargo == 0;
                int siteX = unit.x, siteY = unit.y;
                if (working) FirstMatchDeposits.Decode(unit.harvestSite, out siteX, out siteY);

                if (unit.cargo > 0)
                {
                    if (unit.cargoType == 0 && unit.order == "Gather" && (working || mining)) exitTick = Mathf.Floor(tick);
                    mining = false;
                    // AI-205: the worker fades in where its logical walk already is. The old lerp from the mine mouth to that moving
                    // spot added the mouth-to-stand gap (1-1.4 cells) to the first 7 ticks of the walk: about 3x walk speed at its peak.
                    if (unit.cargoType == 0 && unit.order == "Gather" && tick - exitTick < ExitTicks)
                    {
                        alpha = Mathf.SmoothStep(0f, 1f, (tick - exitTick) / ExitTicks);
                        body.localScale *= Mathf.Lerp(.8f, 1f, alpha);
                    }
                    else exitTick = float.NegativeInfinity;
                    if (unit.walking && Mathf.Abs(next.x - unit.x) > .5f) facing = next.x > unit.x ? 1 : -1;
                    prop = FirstMatchWorkerArt.Load(unit.cargoType);
                    float bob = unit.walking ? Mathf.Sin(tick * .78f) * .035f : 0f;
                    position = new Vector3(-facing * .21f, .045f + bob, 0f);
                    angle = -facing * (8f + bob * 120f);
                    if (atlas && FirstMatchFxArt.On) { position = new Vector3(-facing * .2f, .36f + bob, -(.36f + bob) * 2.5f - .1f); angle = -facing * (3f + bob * 60f); } // AI-400f: a painted worker has its pivot at the feet; z moves the load along the view axis only, so it y-sorts in front of its owner
                }
                else if (working && unit.resource == 0 && unit.work > 0 && !atlas) // AI-325: an atlas worker stays out and swings the pickaxe at the mine
                {
                    mining = true;
                    exitTick = float.NegativeInfinity;
                    mineMouth = MineEntrance(siteX, siteY);
                    float entering = Mathf.SmoothStep(0f, 1f, (unit.work - 1 + tick % 1f) / EntryTicks);
                    body.position = Vector3.Lerp(body.position, mineMouth, entering);
                    body.localScale *= Mathf.Lerp(1f, .8f, entering);
                    alpha = 1f - entering;
                }
                else
                {
                    mining = false;
                    exitTick = float.NegativeInfinity;
                    if (working && unit.work > 0 && (unit.resource == 1 || unit.resource == 2))
                    {
                        if (siteX != unit.x) facing = siteX > unit.x ? 1 : -1;
                        float cycle = Mathf.Repeat((unit.work - 1 + tick % 1f) / StrikeTicks, 1f);
                        float swing = cycle < .62f ? Mathf.SmoothStep(1f, 0f, cycle / .62f) : Mathf.SmoothStep(0f, 1f, (cycle - .62f) / .38f);
                        angle = facing * Mathf.Lerp(-112f, 37f, swing);
                        position = new Vector3(facing * (.20f + (1f - swing) * .06f), -.025f + swing * .085f, 0f);
                        offset = Quaternion.Euler(0f, 0f, facing * Mathf.Lerp(-9f, 6f, swing));
                        prop = FirstMatchWorkerArt.Tool(unit.resource);
                    }
                }

                if (atlas) { offset = Quaternion.identity; if (unit.cargo == 0) prop = null; } // AI-302h: the atlas gather clip draws the tool; only the carried load stays a separate prop
                body.rotation = billboard * offset;
                var tint = renderer.color;
                tint.a *= alpha;
                renderer.color = tint;
                renderer.flipX = facing < 0;
                renderer.enabled = alpha > .025f;
                // The very same pick moves to the hand during quarrying. Keep it behind the body while chopping.
                stowedPick.enabled = !atlas && renderer.enabled && !quarrying && !mining && unit.cargo == 0;
                if (stowedPick.enabled)
                {
                    if (stowedPick.sprite == null) stowedPick.sprite = FirstMatchWorkerArt.Tool(2);
                    stowedPick.color = tint;
                    stowedPick.flipX = facing < 0;
                    stowedPick.transform.localPosition = new Vector3(-facing * .18f, -.19f, 0f);
                    stowedPick.transform.localRotation = Quaternion.Euler(0f, 0f, facing * 57f);
                }
                attachment.enabled = prop != null && renderer.enabled;
                if (atlas && FirstMatchAtlasArt.YSort) { attachment.sortingOrder = FirstMatchEnvArt.YOrder; attachment.spriteSortPoint = SpriteSortPoint.Pivot; } // AI-314b: sorts with its owner like the bodies
                if (attachment.enabled)
                {
                    attachment.sprite = prop;
                    attachment.color = tint;
                    attachment.flipX = facing < 0 && unit.cargo == 0;
                    attachment.transform.localPosition = atlas && FirstMatchAtlasArt.YSort ? position + new Vector3(0f, 0f, -.04f) : position; // atlas: a hair toward the camera so the load stays in front of its owner
                    attachment.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
                return alpha < .35f;
            }

            static Vector3 MineEntrance(int x, int y) => new Vector3(x, .48f, y - .25f);
        }

        // AI-089: Phaser draws HP bars; shown only on damaged, completed actors. Reads hp, never writes.
        // AI-129: unit bars sit 2 art px above the sprite top (never on the face): 1 px frame, at most 80% of the body width.
        // Heights are world units chosen so the whole bar is 3 px at the 412x915 CSS size (35.7 px per unit): frame .026, fill .032.
        public const float BarFrame = .026f, BarFill = .032f, BarWidth = .62f, BodyWidth = .78f, BarGapPx = 2f;
        // AI-439: the painted units' bar (about 4 px high at 412x915) and the diamond at each end of an enemy bar (about 7 px).
        public const float PaintedBarFill = .08f, OwnBarFill = .131f /* AI-444: an own bar is about 5 px high */, PaintedBarFrame = .022f, EnemyCap = .2f, StructureEnemyCap = .24f;

        // AI-439: own bars run green and yellow, never red; enemy bars are red at any health. team 0 is the local seat, also online.
        // AI-473: with clear side colours an own bar is light blue (near white when low) and an enemy bar dark orange.
        public static Color BarColour(bool enemy, float f) => FirstMatchComfort.ClearColours ? (enemy ? new Color(.82f, .29f, .03f) : f > .25f ? new Color(.45f, .80f, 1f) : new Color(.90f, .97f, 1f))
            : enemy ? new Color(.98f, .25f, .2f)
            : f > .5f ? new Color(.35f, .92f, .3f) : f > .25f ? new Color(1f, .82f, .2f) : new Color(1f, .64f, .14f);

        static Sprite enemyCap, clearCap;
        public static Sprite EnemyCapSprite()
        {
            bool clear = FirstMatchComfort.ClearColours; // AI-473
            var made = clear ? clearCap : enemyCap;
            if (made != null) return made;
            const int n = 32;
            var pixels = FirstMatchCombatHud.Raster(n, (dx, dy) =>
            {
                float d = Mathf.Abs(dx) + Mathf.Abs(dy);
                return d > .5f ? new Color32(20, 4, 4, 0) : d > .3f ? new Color32(20, 4, 4, 255) : clear ? new Color32(178, 58, 0, 255) : new Color32(250, 64, 51, 255);
            });
            var t = FirstMatchCombatHud.MakeTexture(pixels, n);
            made = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), n);
            if (clear) clearCap = made; else enemyCap = made;
            return made;
        }

        void UpdateHpBar(GameObject view, MatchUnit entity)
        {
            var bar = view.transform.Find("hp bar");
            if (bar == null) return;
            var max = seats != null ? FirstMatchProgression.MaxHp(seats, entity) : FirstMatchCombatFx.MaxHp(entity); // AI-130: Vitality raises the unit maximum
            var building = entity.order == "Building";
            var construction = building && IsStructure(entity);
            var show = entity.hp > 0 && (construction || (!building && entity.hp < max));
            if (construction && entity.work == 0 && FirstMatchAtlasArt.Enabled && FirstMatchWalls.IsWall(entity.kind)) show = false; // AI-410: a queued wall line stays clean until a segment is worked
            bar.gameObject.SetActive(show);
            if (!show) return;
            var f = Mathf.Clamp01(construction ? entity.work / (float)FirstMatchTroops.BuildTicks(entity.kind)
                : entity.hp / (float)max);
            var structure = IsStructure(entity);
            float w = construction ? 1.1f : structure ? 1.5f : BarWidth;
            float frame = structure ? .025f : BarFrame;
            float fill = construction ? .045f : structure ? .08f : BarFill;
            var painted = construction && FirstMatchAtlasArt.Enabled; // AI-410: one bar above a painted site, thick enough to read on a phone
            if (painted) { fill = FirstMatchBuilderView.BarFill; frame = FirstMatchBuilderView.BarFrame; }
            if (structure && FirstMatchAtlasArt.Enabled) w = Mathf.Min(w, FirstMatchRaces.Of(entity.kind).BuildRadius / 16f - 2 * frame); // AI-410: no wider than the footprint (32 px a cell)
            if (!structure && AtlasKind(entity)) { fill = entity.team == FirstMatchRaces.PlayerTeam ? OwnBarFill : PaintedBarFill; frame = PaintedBarFrame; } // AI-439, AI-444
            bar.rotation = camera.transform.rotation;
            if (!structure) bar.position = UnitBarPosition(view.transform.position, entity, frame, fill);
            else if (painted && SiteRope(view) is Transform rope) bar.position = RopeBarPosition(view, entity, rope, fill + 2 * frame); // AI-444
            else if (painted) bar.position = view.transform.position + camera.transform.up * (PaintedSiteTop(view, entity, f) + .1f + (fill + 2 * frame) * .5f); // AI-410: a wall segment has no rope
            else if (AtlasBuilding(entity)) // AI-309b: above the baked sprite of the current state
                bar.position = view.transform.position + camera.transform.up * (FirstMatchAtlasArt.BuildingTop(entity, SeatRace(entity), construction ? f : -1f, entity.hp / (float)max) + .12f + (fill + 2 * frame) * .5f);
            var back = bar.GetChild(0); var track = bar.GetChild(1); var bright = bar.GetChild(2);
            back.localScale = new Vector3(w + 2 * frame, fill + 2 * frame, 1);
            track.localScale = new Vector3(w, fill, 1);
            bright.localScale = new Vector3(w * f, fill, 1);
            bright.localPosition = new Vector3(-w * (1 - f) * .5f, 0, 0);
            var enemy = entity.team != FirstMatchRaces.PlayerTeam;
            track.GetComponent<SpriteRenderer>().color = construction ? new Color(.20f, .15f, .10f) : enemy ? new Color(.16f, .05f, .05f) : new Color(.11f, .12f, .09f);
            bright.GetComponent<SpriteRenderer>().color = painted ? SiteBarColour(entity.team) : construction ? new Color(.84f, .63f, .31f) : BarColour(enemy, f);
            var cap = structure ? StructureEnemyCap : EnemyCap;
            for (int i = 0; i < 2; i++)
            {
                var end = bar.GetChild(3 + i);
                end.GetComponent<SpriteRenderer>().enabled = enemy;
                if (enemy) end.GetComponent<SpriteRenderer>().sprite = EnemyCapSprite();
                end.localScale = new Vector3(cap, cap, 1);
                end.localPosition = new Vector3((i == 0 ? -1 : 1) * (w * .5f + frame), 0, 0);
            }
        }

        // AI-444: the site's bar is the owner's seat colour; a seat too dark for the dark track takes its light step.
        public static Color SiteBarColour(int team)
        {
            var seat = FirstMatchSeatColour.Of(team); var c = FirstMatchAtlasArt.SeatColour(seat);
            if (.2126f * c.r + .7152f * c.g + .0722f * c.b < .3f) c = FirstMatchAtlasArt.SeatStep(seat, 2);
            c.a = 1f; return c;
        }

        static Transform SiteRope(GameObject view)
        {
            var art = view.transform.Find("painted sprite");
            var root = art != null ? art.Find(FirstMatchAtlasArt.SiteName) : null;
            var rope = root != null && root.gameObject.activeSelf ? root.Find("rope") : null;
            return rope != null && rope.gameObject.activeSelf ? rope : null;
        }

        // AI-444: the bar hangs on the underside of the site's rope. A builder standing beside or in front of the site pushes it below its feet,
        // so the hammering stays visible.
        Vector3 RopeBarPosition(GameObject view, MatchUnit entity, Transform rope, float height)
        {
            var up = camera.transform.up; var root = view.transform.position;
            var sprite = rope.GetComponent<SpriteRenderer>().sprite;
            var top = Vector3.Dot(rope.position - root, up) + sprite.bounds.min.y * rope.lossyScale.y; // screen-up offset of the lowest pennon
            var units = seats?.units;
            if (units != null) for (var i = 0; i < units.Count; i++)
            {
                var u = units[i];
                if (u.order != "Build" || u.work != entity.id || u.team != entity.team || u.hp <= 0 || u.y > entity.y) continue; // beside or in front
                top = Mathf.Min(top, (u.y - entity.y) * up.z - FirstMatchBuilderView.FeetClear);
            }
            var at = root + up * (top - height * .5f);
            return at + camera.transform.right * Vector3.Dot(rope.position - at, camera.transform.right);
        }

        // AI-444: an enemy unit that is fighting stands on a broken ring of four ember-red arcs with a dark rim. Unlike the gold selection ring
        // (whole, pale) and the attack marker (square corners), its gaps sit on the diagonals. Painted art only; it does not blink.
        public const string CollarName = "foe collar";
        public const float CollarWidth = 1.36f, CollarDepth = .92f; // about as wide as the selection ring: the side arcs show past a soldier
        public static bool CollarOff; // fixtures measure the cost without it
        static Sprite collarArt;
        public static Sprite CollarSprite()
        {
            if (collarArt != null) return collarArt;
            const float ppu = 80f;
            int w = Mathf.RoundToInt(CollarWidth * ppu), h = Mathf.RoundToInt(CollarDepth * ppu);
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "ai444-collar", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            float a = w * .5f, b = h * .5f;
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
            {
                float dx = x + .5f - a, dy = y + .5f - b;
                float f = Mathf.Sqrt(dx * dx / (a * a) + dy * dy / (b * b));
                if (f < .001f) continue;
                var inside = (1f - f) * f / Mathf.Sqrt(dx * dx / (a * a * a * a) + dy * dy / (b * b * b * b)); // texels inward from the rim
                if (inside < 0f || inside > 16f) continue;
                var angle = Mathf.Repeat(Mathf.Atan2(dy / b, dx / a) * Mathf.Rad2Deg + 45f, 90f) - 45f; // 0 at east, north, west and south
                var off = Mathf.Abs(angle);
                if (off > 31f) continue;
                var ember = inside >= 3f && inside <= 13f && off <= 27f;
                px[y * w + x] = ember ? new Color32(255, 122, 50, 255) : new Color32(22, 6, 4, 235);
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return collarArt = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), ppu);
        }

        static void MakeCollar(Transform root)
        {
            var go = new GameObject(CollarName); go.transform.SetParent(root, false);
            var sr = go.AddComponent<SpriteRenderer>(); sr.sprite = CollarSprite(); sr.sortingOrder = FirstMatchAtlasArt.BehindOrder;
            go.SetActive(false);
        }

        void UpdateCollar(GameObject view, MatchUnit entity, bool insideMine)
        {
            var collar = view.transform.Find(CollarName);
            if (collar == null) return;
            var show = !CollarOff && !insideMine && entity.hp > 0 && FirstMatchAtlasArt.Enabled && fx.InCombat(entity.id);
            collar.gameObject.SetActive(show);
            if (!show) return;
            var ring = view.transform.Find("selection ring"); // under the feet, sized to the kind like the selection ring
            if (ring == null) return;
            collar.localPosition = ring.localPosition; collar.localRotation = ring.localRotation;
            var s = ring.localScale;
            collar.localScale = new Vector3(s.x / UnitRingWidth, s.y / UnitRingDiameter, 1f);
        }

        // AI-410: the screen-up height, above the view root, that the construction bar must clear: the drawn site, the finished building
        // (so the bar does not jump between stages) and a worker hammering north of it.
        float PaintedSiteTop(GameObject view, MatchUnit entity, float f)
        {
            if (AtlasBuilding(entity))
            {
                // Only a builder north of the site reaches above it; then the bar goes over the raised hammer too.
                var north = seats?.units.Find(u => u.order == "Build" && u.work == entity.id && u.team == entity.team && u.hp > 0 && u.y > entity.y);
                var builder = north == null ? 0f : (north.y - entity.y) * camera.transform.up.z + FirstMatchAtlasArt.BarTop(north.kind, SeatRace(north)) + FirstMatchBuilderView.SwingClear;
                return Mathf.Max(builder, FirstMatchAtlasArt.BuildingTop(entity, SeatRace(entity), f, 1f), FirstMatchAtlasArt.BuildingTop(entity, SeatRace(entity), -1f, 1f));
            }
            var art = view.transform.Find("painted sprite"); var sprite = art.GetComponent<SpriteRenderer>().sprite;
            var up = camera.transform.up;
            return sprite == null ? 2f : Vector3.Dot(art.localPosition, up) + sprite.bounds.max.y * art.localScale.y;
        }

        // The unit bar centre in world space: the sprite centre plus (sprite top + 2 art px + half the bar) along the camera's up.
        // Public so the fixture can check the placement against the sprite rect.
        public Vector3 UnitBarPosition(Vector3 root, MatchUnit entity, float frame, float fill)
        {
            const float scale = 1.25f;
            if (AtlasKind(entity)) // AI-302b: foot pivot, so the bar sits above the atlas sprite
                return root + new Vector3(0, FirstMatchAtlasArt.FootY, 0) + camera.transform.up * (FirstMatchAtlasArt.BarTop(entity.kind, SeatRace(entity)) * BodyScale(entity) + BarGapPx * scale / FirstMatchAtlasArt.Ppu + (fill + 2 * frame) * .5f);
            var sprite = SpriteFor(entity);
            var top = sprite != null ? sprite.bounds.max.y * scale : .68f;
            var px = scale / (sprite != null ? sprite.pixelsPerUnit : 32f);
            return root + new Vector3(0, .8f, 0) + camera.transform.up * (top + BarGapPx * px + (fill + 2 * frame) * .5f);
        }

        // ---- AI-129 selection ring: a ground sprite with a 2 art px gold stroke and a dark outer stroke, centred on the feet ----
        static Sprite ringFront, ringBack;
        public const int RingSplitTexel = 30; // texels below this row (nearest the camera) are the front arc
        const int RingTexels = 64;
        public const int RingBackOrder = 9, RingFrontOrder = 9, BarOrder = 40;
        public const float UnitRingWidth = 1.4f; // AI-129c: wider than the 1.17 u sprite so the side arcs show past the outer files; at most 1.42 u so it never reaches the neighbour file's head rect (pitch 1 u)
        public const float UnitRingDiameter = .92f; // foot width (16 art px) plus 4 art px each side; wider than the body so the back arc shows at the sides

        // AI-129b: two halves kept as separate sprites. Drawn above the units, the front arc crossed the head of the unit in the next rank
        // (ranks are .93 u apart, the head sits right under the feet of the rank behind), so both halves now sit under every unit:
        // zero ring pixels over any head, the front arc is never covered on the front rank, the back arc shows at the body's sides.
        static Sprite RingSprite(bool front)
        {
            if (front && ringFront != null) return ringFront;
            if (!front && ringBack != null) return ringBack;
            var tex = new Texture2D(RingTexels, RingTexels, TextureFormat.RGBA32, false) { name = "ai129-ring", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[RingTexels * RingTexels];
            for (var y = 0; y < RingTexels; y++) for (var x = 0; x < RingTexels; x++)
            {
                var r = Mathf.Sqrt((x - 31.5f) * (x - 31.5f) + (y - 31.5f) * (y - 31.5f));
                Color c;
                if (r >= 29f && r <= 31.5f) c = new Color(.07f, .05f, .04f);       // outer dark stroke, 3 texels
                else if (r >= 23f && r < 29f) c = new Color(.97f, .96f, .92f);      // AI-330: bone-white stroke (never a seat colour), 6 texels (2 art px)
                else if (r >= 21.5f && r < 23f) c = new Color(.07f, .05f, .04f);   // thin inner dark edge
                else continue;
                if (front != (y < RingSplitTexel)) continue;
                const float a = 1f;
                px[y * RingTexels + x] = new Color32((byte)(c.r * 255), (byte)(c.g * 255), (byte)(c.b * 255), (byte)(a * 255));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            var made = Sprite.Create(tex, new Rect(0, 0, RingTexels, RingTexels), new Vector2(.5f, .5f), RingTexels);
            if (front) ringFront = made; else ringBack = made;
            return made;
        }

        void MakeRing(Transform root, MatchUnit entity, float scale)
        {
            var ring = new GameObject("selection ring"); ring.transform.SetParent(root, false);
            var sprite = SpriteFor(entity); var structure = IsStructure(entity);
            var up = camera.transform.up;
            var feet = (structure ? 1.35f : .8f) * up.y + (sprite != null ? sprite.bounds.min.y * scale : -.68f); // screen-up offset of the feet from the root
            float d = UnitRingDiameter, squash = 1f;
            if (structure) { d = (sprite != null ? sprite.bounds.extents.x * scale * 2f : 3f) * .8f; squash = .5f; feet += .12f; }
            ring.transform.localPosition = new Vector3(0, .02f, (feet - .02f * up.y) / Mathf.Max(.1f, up.z));
            ring.transform.rotation = Quaternion.Euler(90, 0, 0);
            ring.transform.localScale = new Vector3(structure ? d : UnitRingWidth, d * squash, 1);
            foreach (var front in new[] { false, true })
            {
                var half = new GameObject(front ? "front" : "back"); half.transform.SetParent(ring.transform, false);
                var sr = half.AddComponent<SpriteRenderer>(); sr.sprite = RingSprite(front);
                sr.sortingOrder = structure ? 4 : front ? RingFrontOrder : RingBackOrder; // units: back arc under, front arc over; structures: in front of the base
            }
            ring.SetActive(false);
            if (!structure) MakeCue(root, sprite, scale);
        }

        // AI-405: a painted building's ring goes round its base and under its picture: the walls hide the back arc, the front arc shows below them.
        public const float BaseRingWidth = 1.16f, BaseRingSquash = .55f, BaseRingDrop = .09f; // drop: share of the width the front arc hangs below the picture
        void RingBehind(Transform ring, Transform art, SpriteRenderer renderer)
        {
            if (ring == null || renderer.sprite == null) return;
            var up = camera.transform.up; var drawn = renderer.sprite.bounds; var scale = art.localScale;
            float bottom = art.localPosition.y * up.y + drawn.min.y * scale.y; // screen-up offset of the lowest painted row from the root
            float d = drawn.size.x * scale.x * BaseRingWidth, half = d * BaseRingSquash * .5f * up.z;
            ring.localPosition = new Vector3(0, .02f, (bottom - BaseRingDrop * d + half - .02f * up.y) / Mathf.Max(.1f, up.z));
            ring.localScale = new Vector3(d, d * BaseRingSquash, 1);
            var order = FirstMatchAtlasArt.YSort ? FirstMatchEnvArt.ShadowOrder : 4; // under the building, over its own baked shadow
            for (int i = 0; i < ring.childCount; i++) if (ring.GetChild(i).GetComponent<SpriteRenderer>() is SpriteRenderer arc) arc.sortingOrder = order;
        }

        // AI-129c: per-unit selection cue that survives rank overlap: two gold boot dashes (8x2 art px, 1 px dark edge) over the unit's own
        // feet, drawn above the unit sprites (order 11) but inside its own figure, so ranks (which tile head to feet) never cover it and it
        // never reaches the next rank's head. One shared sprite, one renderer, only on selected units; a far zoom can swap it for a pip.
        static Sprite cueSprite;
        public const float CueLiftArtPx = 8f; // the unit art has about 7 art px of shadow under the boots; 8 puts the dashes on the boots and legs, clear of the next rank cap
        public const int CueOrder = 11, CueTexW = 28, CueTexH = 4, CueDashW = 8;
        static Sprite CueArt()
        {
            if (cueSprite != null) return cueSprite;
            var tex = new Texture2D(CueTexW, CueTexH, TextureFormat.RGBA32, false) { name = "ai129c-cue", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[CueTexW * CueTexH]; var dark = new Color32(18, 13, 10, 255); var gold = new Color32(247, 245, 236, 255); // AI-330: white cue, dark edged
            for (var y = 0; y < CueTexH; y++) for (var x = 0; x < CueTexW; x++)
            {
                if (x >= CueDashW && x < CueTexW - CueDashW) continue;
                px[y * CueTexW + x] = y == 0 || y == CueTexH - 1 ? dark : gold;
            }
            tex.SetPixels32(px); tex.Apply(false, false);
            return cueSprite = Sprite.Create(tex, new Rect(0, 0, CueTexW, CueTexH), new Vector2(.5f, 0f), 32f);
        }

        void MakeCue(Transform root, Sprite sprite, float scale)
        {
            var cue = new GameObject("selection cue"); cue.transform.SetParent(root, false);
            var up = camera.transform.up; var minY = (sprite != null ? sprite.bounds.min.y : -.54f) * scale;
            cue.transform.rotation = camera.transform.rotation;
            cue.transform.localScale = Vector3.one * (FirstMatchAtlasArt.Enabled ? scale * FirstMatchAtlasArt.FxShrink : scale);
            cue.transform.localPosition = new Vector3(0, .8f, 0) + up * (minY + CueLiftArtPx * scale / 32f);
            var sr = cue.AddComponent<SpriteRenderer>(); sr.sprite = CueArt(); sr.sortingOrder = FirstMatchAtlasArt.Enabled ? FirstMatchAtlasArt.BehindOrder : CueOrder;
            cue.SetActive(false);
        }

        public void SpreadCrowd(IList<MatchUnit> units) { roofs.Frame(); motion.Crowd(units, seats?.buildings, FirstMatchMotion.FrameSeconds); }
        public void RemoveEntity(int entityId) { raised.Remove(entityId); builders.Restore(entityId); motion.Remove(entityId); workMotion.Remove(entityId); }

        public void ResetEntityMotion() { motion.Reset(); workMotion.Clear(); builders.Clear(); roofs.Clear(); fx.Reset(); raised.Clear(); }

        public bool TryGetRenderedPosition(int entityId, out Vector2 position) => motion.TryGetRendered(entityId, out position);

        // AI-446: `sites` (the own start mine and quarry) are drawn although unexplored, each on a small patch of remembered-looking
        // ground. Only the picture: the grid is not touched and nothing but that prop shows on the patch.
        public const int SitePatch = 8; // squared radius in cells: the soft mist eats most of a cell from the edge
        readonly HashSet<Vector2Int> knownSites = new HashSet<Vector2Int>();
        int[] fogDrawn;
        public void UpdateFog(int[] visibility, IReadOnlyList<Vector2Int> sites = null)
        {
            if (fogRenderer == null) return;
            int count = sites == null ? 0 : sites.Count; bool same_ = count == knownSites.Count;
            for (var i = 0; i < count && same_; i++) same_ = knownSites.Contains(sites[i]);
            if (!same_)
            {
                knownSites.Clear(); if (sites != null) knownSites.UnionWith(sites);
                if (env != null) { env.known.Clear(); env.known.UnionWith(knownSites); }
                fogLast = null; envFogSeen = false;
            }
            if (visibility == null)
            {
                if (!groundWhole) RevealGround(null);
                if (!fogRenderer.enabled) { if (env != null && !envFogSeen) { envFogSeen = true; env.Refresh(null, fogW, fogH); } return; }
                envFogSeen = true; env?.Refresh(null, fogW, fogH);
                fogRenderer.enabled = false;
                fogLast = null;
                foreach (var landmark in landmarks)
                {
                    landmark.renderer.enabled = true;
                    landmark.renderer.color = Color.white;
                }
                return;
            }
            if (visibility.Length != fogW * fogH) return;
            fogRenderer.enabled = true;
            if (env != null && !envFogSeen) { envFogSeen = true; env.Refresh(visibility, fogW, fogH); }
            if (fogLast != null && fogLast.Length == visibility.Length)
            {
                var same = true;
                for (var i = 0; i < visibility.Length && same; i++) same = visibility[i] == fogLast[i];
                if (same) return;
            }
            if (fogLast == null) fogLast = new int[visibility.Length];
            Array.Copy(visibility, fogLast, visibility.Length);
            RevealGround(visibility);
            foreach (var landmark in landmarks)
            {
                var state = FirstMatchVisibility.At(visibility, fogW, fogH, landmark.x, landmark.y);
                if (state == 0 && knownSites.Contains(new Vector2Int(landmark.x, landmark.y))) state = 1;
                landmark.renderer.enabled = state != 0;
                landmark.renderer.color = state == 2 ? Color.white : FirstMatchEnvArt.Remembered;
            }
            env?.Refresh(visibility, fogW, fogH);
            var since = System.Diagnostics.Stopwatch.GetTimestamp();
            var picture = visibility;
            if (knownSites.Count > 0)
            {
                if (fogDrawn == null || fogDrawn.Length != visibility.Length) fogDrawn = new int[visibility.Length];
                Array.Copy(visibility, fogDrawn, visibility.Length); picture = fogDrawn;
                foreach (var site in knownSites)
                    for (var dy = -2; dy <= 2; dy++) for (var dx = -2; dx <= 2; dx++)
                    {
                        int x = site.x + dx, y = site.y + dy;
                        if (dx * dx + dy * dy <= SitePatch && x >= 0 && y >= 0 && x < fogW && y < fogH && fogDrawn[y * fogW + x] == 0) fogDrawn[y * fogW + x] = 1;
                    }
            }
            if (softFog == null) FirstMatchFogArt.Paint(fogPixels, picture, fogW, fogH);
            else if (!softFog.Paint(picture)) return;
            fogTexture.SetPixels32(fogPixels);
            fogTexture.Apply(false, false);
            var ms = Ms(since); fogStepMs += ms; fogWorstMs = Math.Max(fogWorstMs, ms);
            if (++fogSteps == 1) CostLog("fog_first ms=" + ms.ToString("F1"));
            else if (fogSteps % 50 == 0) { CostLog("fog_steps=" + fogSteps + " avg_ms=" + (fogStepMs / fogSteps).ToString("F2") + " worst_ms=" + fogWorstMs.ToString("F1")); }
        }

        // AI-078: a light ring on the deposit shown in the selection panel. A mine or quarry has it on the ground under its art; a
        // forest's trees would hide that, so there it lies over them.
        SpriteRenderer depositMark;
        static Sprite depositRing;
        public void ShowDepositMark(int x, int y, bool overTrees)
        {
            if (depositMark == null)
            {
                depositMark = new GameObject("deposit mark").AddComponent<SpriteRenderer>();
                depositMark.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            }
            if (depositRing == null) depositRing = MakeDepositRing();
            depositMark.sprite = depositRing;
            depositMark.sortingOrder = overTrees ? FirstMatchEnvArt.YOrder + 1 : FirstMatchEnvArt.ShadowOrder + 1;
            float size = overTrees ? 1.6f : 2.9f;
            depositMark.transform.localScale = new Vector3(size, size, 1f);
            depositMark.transform.position = new Vector3(x, .2f, y);
            depositMark.enabled = true;
        }
        public void HideDepositMark() { if (depositMark != null) depositMark.enabled = false; }
        static Sprite MakeDepositRing()
        {
            const int size = 96;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { name = "deposit ring", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                float off = Mathf.Abs(new Vector2(x + .5f - size * .5f, y + .5f - size * .5f).magnitude - (size * .5f - 6f));
                var color = Color.Lerp(new Color(.10f, .07f, .055f), new Color(1f, .93f, .66f), Mathf.Clamp01(2.8f - off));
                color.a = Mathf.Clamp01(4.6f - off) * .9f;
                pixels[y * size + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        }

        public static Sprite Landmark(string key) => Resources.Load<Sprite>(ArtRoot + key);

        public void ShowMarker(float x, float y, MarkerKind kind)
        {
            if (orderMarker == null)
            {
                orderMarker = new GameObject("command acknowledgement").AddComponent<SpriteRenderer>();
                orderMarker.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                orderMarker.sortingOrder = 4;
            }
            var glyphIndex = (int)kind;
            if (commandGlyphs[glyphIndex] == null) commandGlyphs[glyphIndex] = MakeCommandGlyph(kind);
            orderMarker.sprite = commandGlyphs[glyphIndex];
            markerBase = kind == MarkerKind.Cast ? 1.8f
                : kind == MarkerKind.Attack || kind == MarkerKind.Select ? 1.25f : 1.1f;
            if (FirstMatchAtlasArt.Enabled) { markerBase *= FirstMatchAtlasArt.FxShrink; orderMarker.sortingOrder = FirstMatchAtlasArt.BehindOrder; } // atlas only: smaller, behind the units
            orderMarker.transform.localScale = new Vector3(markerBase, markerBase, 1f);
            orderMarker.transform.position = new Vector3(x, .2f, y);
            orderMarker.enabled = true;
            markerStart = Time.unscaledTime;
            orderMarkerUntil = markerStart + (kind == MarkerKind.Reject ? .9f : kind == MarkerKind.Select ? .5f : .7f);
        }

        static Sprite MakeCommandGlyph(MarkerKind kind)
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "command glyph " + kind,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            Color ink = new Color(.10f, .07f, .055f);
            Color face;
            switch (kind)
            {
                case MarkerKind.Attack: face = new Color(1f, .45f, .33f); break;
                case MarkerKind.Reject: face = new Color(.92f, .57f, .84f); break;
                case MarkerKind.Select: face = new Color(1f, .96f, .80f); break;
                case MarkerKind.Cast: face = new Color(.56f, .91f, .97f); break;
                default: face = new Color(1f, .77f, .33f); break;
            }
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                var p = new Vector2(Mathf.Abs(x + .5f - size * .5f), y + .5f - size * .5f);
                var distance = CommandGlyphDistance(kind, p);
                var color = Color.Lerp(ink, face, Mathf.Clamp01(2.5f - distance));
                color.a = Mathf.Clamp01(4.5f - distance);
                pixels[y * size + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        }

        static float CommandGlyphDistance(MarkerKind kind, Vector2 p)
        {
            switch (kind)
            {
                case MarkerKind.Move:
                    return GlyphStrokeDistance(p, new Vector2(0f, 13f), new Vector2(16f, -9f));
                case MarkerKind.Attack:
                    p.y = Mathf.Abs(p.y);
                    return Mathf.Min(GlyphStrokeDistance(p, new Vector2(7f, 17f), new Vector2(17f, 17f)),
                        GlyphStrokeDistance(p, new Vector2(17f, 17f), new Vector2(17f, 7f)));
                case MarkerKind.Reject:
                    p.y = Mathf.Abs(p.y);
                    return Mathf.Min(Mathf.Abs(p.magnitude - 17f),
                        GlyphStrokeDistance(p, Vector2.zero, new Vector2(9f, 9f)));
                case MarkerKind.Cast:
                    p.y = Mathf.Abs(p.y);
                    return Mathf.Min(Mathf.Abs(p.magnitude - 18f),
                        GlyphStrokeDistance(p, new Vector2(0f, 10f), new Vector2(8f, 0f)));
                default:
                    p.y = Mathf.Abs(p.y);
                    return GlyphStrokeDistance(p, new Vector2(0f, 16f), new Vector2(16f, 0f));
            }
        }

        static float GlyphStrokeDistance(Vector2 point, Vector2 start, Vector2 end)
        {
            var line = end - start;
            var offset = point - start;
            return (offset - line * Mathf.Clamp01(Vector2.Dot(offset, line) / line.sqrMagnitude)).magnitude;
        }

        // AI-075: the placement ghost. Presentation only: tint green when legal, red otherwise (one red for every reason,
        // so unexplored ground reveals nothing). The cell is the building centre, as the simulation places it.
        GameObject ghost;
        SpriteRenderer ghostSprite;
        Renderer ghostDisc;
        readonly Dictionary<string, MatchUnit> ghostKinds = new Dictionary<string, MatchUnit>();

        public void ShowGhost(string kind, int x, int y, bool valid)
        {
            if (ghost == null)
            {
                ghost = new GameObject("placement ghost");
                var art = new GameObject("ghost sprite");
                art.transform.SetParent(ghost.transform, false);
                art.transform.localScale = Vector3.one * 1.55f;
                art.transform.localPosition = new Vector3(0, 1.35f, 0);
                ghostSprite = art.AddComponent<SpriteRenderer>();
                ghostSprite.sortingOrder = 12;
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = "ghost footprint";
                disc.transform.SetParent(ghost.transform, false);
                disc.transform.localPosition = new Vector3(0, .06f, 0);
                disc.transform.localScale = new Vector3(1.7f, .02f, 1.7f);
                UnityEngine.Object.Destroy(disc.GetComponent<Collider>());
                ghostDisc = disc.GetComponent<Renderer>();
            }
            if (!ghostKinds.TryGetValue(kind, out var proxy)) ghostKinds[kind] = proxy = new MatchUnit { kind = kind, team = 0 };
            ghost.SetActive(true);
            ghost.transform.position = new Vector3(x, .18f, y);
            ghostSprite.transform.rotation = camera.transform.rotation;
            proxy.x = x; proxy.y = y; PaintGhostArt(ghostSprite, proxy);
            ghostSprite.color = valid ? new Color(.62f, 1f, .6f, .66f) : new Color(1f, .42f, .36f, .66f);
            // AI-427: behind a building the ghost gets the units' outline, and the building that hides it turns see-through.
            if (ghostSprite.sprite != null) { FirstMatchAtlasArt.Silhouette(ghostSprite.transform, ghostSprite, proxy.team, true); roofs.Ghost(camera, ghostSprite.transform, ghostSprite.sprite); }
            ghostDisc.sharedMaterial = Mat(valid ? "ghost valid" : "ghost invalid", valid ? new Color(.25f, .75f, .3f) : new Color(.8f, .2f, .15f));
        }

        // AI-314, AI-400b: the placement ghosts (building and wall line) draw the painted idle piece of the placing seat's race, else the classic art.
        void PaintGhostArt(SpriteRenderer sr, MatchUnit proxy)
        {
            var painted = AtlasBuilding(proxy) ? FirstMatchAtlasArt.BuildingIdle(proxy.kind, SeatRace(proxy), FirstMatchAtlasArt.DryPort(seats, proxy.kind, proxy.x, proxy.y)) : null;
            sr.sprite = painted != null ? painted : SpriteFor(proxy);
            sr.transform.localScale = Vector3.one * (painted != null ? FirstMatchAtlasArt.BuildingSc(proxy.kind, SeatRace(proxy)) : 1.55f);
            sr.transform.localPosition = new Vector3(0, painted != null ? FirstMatchAtlasArt.FootHeight : 1.35f, 0);
        }

        public void HideGhost() { if (ghost != null && ghost.activeSelf) ghost.SetActive(false); roofs.NoGhost(); HideWallLine(0); }

        // Per-cell wall ghosts: every previewed cell of the line gets its own tinted sprite and footprint (presentation only).
        readonly List<GameObject> wallGhosts = new List<GameObject>();
        public void ShowWallLine(WallCell[] cells, string wallKind = null)
        {
            wallKind = wallKind ?? FirstMatchRaces.Wall; // AI-161a: the placing seat's own Wall kind (Runestone Wall for the Dwarf)
            if (cells == null || cells.Length == 0) { HideWallLine(0); return; }
            if (!ghostKinds.TryGetValue(wallKind, out var proxy)) ghostKinds[wallKind] = proxy = new MatchUnit { kind = wallKind, team = 0 };
            for (var i = 0; i < cells.Length; i++)
            {
                if (i == wallGhosts.Count)
                {
                    var g = new GameObject("wall ghost " + i);
                    var art = new GameObject("sprite"); art.transform.SetParent(g.transform, false);
                    art.AddComponent<SpriteRenderer>().sortingOrder = 12;
                    var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); disc.name = "footprint"; disc.transform.SetParent(g.transform, false);
                    disc.transform.localPosition = new Vector3(0, .06f, 0); disc.transform.localScale = new Vector3(1.2f, .02f, 1.2f);
                    UnityEngine.Object.Destroy(disc.GetComponent<Collider>());
                    wallGhosts.Add(g);
                }
                var go = wallGhosts[i]; var c = cells[i]; var ok = c.Valid;
                go.SetActive(true); go.transform.position = new Vector3(c.X, .18f, c.Y);
                var sr = go.GetComponentInChildren<SpriteRenderer>(); sr.transform.rotation = camera.transform.rotation; PaintGhostArt(sr, proxy);
                if (AtlasBuilding(proxy)) sr.sprite = FirstMatchAtlasArt.WallIdle(proxy.kind, SeatRace(proxy), FirstMatchWallPieces.Mask(proxy.team, c.X, c.Y, cells)); // AI-400g
                sr.color = ok ? new Color(.62f, 1f, .6f, .66f) : new Color(1f, .42f, .36f, .66f);
                go.GetComponentInChildren<MeshRenderer>().sharedMaterial = Mat(ok ? "ghost valid" : "ghost invalid", ok ? new Color(.25f, .75f, .3f) : new Color(.8f, .2f, .15f));
            }
            HideWallLine(cells.Length);
            if (ghost != null) ghost.SetActive(false);
        }

        void HideWallLine(int from) { for (var i = from; i < wallGhosts.Count; i++) if (wallGhosts[i].activeSelf) wallGhosts[i].SetActive(false); }

        public void UpdateTransient()
        {
            fx.Update(FirstMatchCombatFx.Clock(Time.unscaledTime));
            FirstMatchAtlasArt.Frame(); // AI-302b: ?artstats=1 console counters
            env?.Tick(Time.unscaledTime); // AI-312d: mine glow loop
            if (orderMarker == null || !orderMarker.enabled) return;
            if (Time.unscaledTime >= orderMarkerUntil) { orderMarker.enabled = false; return; }
            var pulse = FirstMatchComfort.Calm ? 1f : 1f + .25f * Mathf.Sin((Time.unscaledTime - markerStart) * 18f);
            orderMarker.transform.localScale = new Vector3(markerBase * pulse, markerBase * pulse, 1f);
        }

        public Texture Portrait(MatchUnit selected)
        {
            if (selected == null) return null;
            if (AtlasKind(selected)) { var atlasPortrait = FirstMatchAtlasArt.Portrait(selected.kind, selected.team, SeatRace(selected)); if (atlasPortrait != null) return atlasPortrait; } // AI-302f
            if (IsStructure(selected) && AtlasBuilding(selected)) { var painted = FirstMatchAtlasArt.BuildingPortrait(selected.kind, SeatRace(selected), selected.team); if (painted != null) return painted; } // AI-400b
            var sprite = SpriteFor(selected);
            return sprite == null ? null : sprite.texture;
        }

        // AI-095: a table lookup by kind and race (FirstMatchKindArt). Props keep the plain Resources cache below.
        readonly Dictionary<(string, int, int, int, int), Sprite> kindSprites = new Dictionary<(string, int, int, int, int), Sprite>();

        public Sprite SpriteFor(MatchUnit entity)
        {
            FirstMatchSeatColour.Observe(seats); var colour = FirstMatchSeatColour.Of(entity.team); // AI-319: the team colour follows the race (and a mirror seat's next colour), not the seat index
            var owner = FirstMatchKindArt.OwnerForArt(entity.kind, colour);
            var key = (entity.kind, FirstMatchKindArt.RaceOf(entity, seats), FirstMatchKindArt.Frame(entity), owner, colour);
            if (!kindSprites.TryGetValue(key, out var sprite) || sprite == null)
                kindSprites[key] = sprite = FirstMatchKindArt.Build(key.Item1, key.Item2, key.Item3, owner, colour);
            return sprite;
        }

        void Prop(string key, float x, float y, float scale)
        {
            if (env != null) // AI-312d: atlas props (a rock, forest clump, gold mine or quarry), y-sorted with the units
            {
                env.Add(key.StartsWith("rock") ? FirstMatchEnvArt.Kind.Rock : key.StartsWith("forest") ? FirstMatchEnvArt.Kind.Tree : key.StartsWith("mine") ? FirstMatchEnvArt.Kind.Mine : FirstMatchEnvArt.Kind.Quarry, x, y);
                return;
            }
            var prop = new GameObject(key + " landmark");
            prop.transform.SetParent(worldRoot != null ? worldRoot.transform : null, false);
            // Lift the centered billboard so its base and contact shadow clear the ground and fog planes.
            float lift = .15f + camera.transform.up.y * scale * (22f / 32f);
            prop.transform.position = new Vector3(x, lift, y);
            prop.transform.rotation = camera.transform.rotation;
            prop.transform.localScale = Vector3.one * scale;
            var renderer = prop.AddComponent<SpriteRenderer>();
            if (!sprites.TryGetValue(key, out var sprite)) sprites[key] = sprite = Resources.Load<Sprite>(ArtRoot + key);
            renderer.sprite = sprite;
            renderer.sortingOrder = 3;
            renderer.enabled = false; // first visibility update reveals the anchor cell
            landmarks.Add((renderer, Mathf.RoundToInt(x), Mathf.RoundToInt(y)));
        }

        void BuildFog()
        {
            var since = System.Diagnostics.Stopwatch.GetTimestamp();
            softFog = env == null ? null : aheadMap == worldMap && aheadFog != null ? aheadFog : new FirstMatchSoftFog(fogW, fogH);
            softFog?.Paint(null);
            fogSteps = 0; fogStepMs = fogWorstMs = 0;
            int samples = softFog != null ? FirstMatchSoftFog.SamplesPerCell : FirstMatchFogArt.SamplesPerCell;
            int width = fogW * samples, height = fogH * samples;
            fogPixels = softFog?.Pixels ?? new Color32[width * height];
            if (softFog == null) FirstMatchFogArt.Paint(fogPixels, null, fogW, fogH);
            fogTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            fogTexture.name = "three-state fog";
            fogTexture.filterMode = FilterMode.Bilinear;
            fogTexture.wrapMode = TextureWrapMode.Clamp;
            fogTexture.SetPixels32(fogPixels);
            fogTexture.Apply(false, false);
            var fogPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fogPlane.name = "exploration fog";
            fogPlane.transform.SetParent(worldRoot.transform, false);
            fogPlane.transform.position = new Vector3((fogW - 1) * .5f, TerrainPlaneHeight, (fogH - 1) * .5f);
            fogPlane.transform.rotation = Quaternion.Euler(90, 0, 0);
            fogPlane.transform.localScale = new Vector3(fogW, fogH, 1);
            Kill(fogPlane.GetComponent<Collider>());
            var shader = Shader.Find("Unlit/Transparent") ?? Shader.Find("Sprites/Default");
            fogMaterial = new Material(shader) { name = "Ash & Iron exploration fog", mainTexture = fogTexture };
            fogMaterial.renderQueue = 2995;
            fogRenderer = fogPlane.GetComponent<Renderer>();
            fogRenderer.sharedMaterial = fogMaterial;
            if (fogMesh != null) Kill(fogMesh);
            fogPlane.GetComponent<MeshFilter>().sharedMesh = fogMesh = FirstMatchApron.Mesh(fogW, fogH, 1f); // AI-513: mirrored like the ground under it
            FirstMatchStartCost.Mark("fog_start");CostLog("fog_start texture=" + width + "x" + height + " ms=" + Ms(since).ToString("F1"));
        }

        Material Mat(string key, Color color)
        {
            if (!materials.TryGetValue(key, out var material))
            {
                material = new Material(Shader.Find("Standard")) { name = "Ash & Iron " + key, color = color };
                material.SetFloat("_Glossiness", .08f);
                materials.Add(key, material);
            }
            return material;
        }

        // AI-095: the Archery Range is a structure (HP bar width, ring, scale, sorting); same set as the HUD and minimap.
        public static bool IsStructure(MatchUnit entity)
        {
            return FirstMatchRaces.Of(entity.kind).IsStructure; // AI-095b: every race's Hall, Barracks, Range, Farm, Smithy and Tower
        }

        // Headquarters 5, other buildings 6, units 10.
        static int SortOrder(MatchUnit e) { var r = FirstMatchRaces.Of(e.kind); return r.Role == Role.Headquarters ? 5 : r.IsBuilding ? 6 : 10; }

    }
}

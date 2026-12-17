using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public enum MarkerKind { Move, Attack, Reject, Select }

    public sealed class AshAndIronPresentation
    {
        const string ArtRoot = "AshAndIron/ReferenceArt/";
        readonly Dictionary<string, Material> materials;
        readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        readonly FirstMatchMotion motion = new FirstMatchMotion();
        readonly Camera camera;
        readonly FirstMatchCombatFx fx;
        readonly Dictionary<int, WorkerMotion> workMotion = new Dictionary<int, WorkerMotion>();
        Texture2D fogTexture;
        GameObject fogPlane;
        GameObject orderMarker;
        float orderMarkerUntil, markerStart, markerBase;

        public AshAndIronPresentation(Camera camera, Dictionary<string, Material> materials)
        {
            this.camera = camera;
            this.materials = materials;
            fx = new FirstMatchCombatFx(camera, SpriteFor, motion.TryGetRendered); // AI-089
        }

        public FirstMatchCombatFx CombatFx => fx;
        // AI-089: called once per sim tick; reads the state only.
        public void ObserveCombat(MatchState state) { seats = state; fx.Observe(state, FirstMatchCombatFx.Clock(Time.unscaledTime)); corpseView.Sync(state); } // AI-161c: corpses from the state
        readonly FirstMatchCorpseView corpseView = new FirstMatchCorpseView();
        MatchState seats; // AI-095b: read-only, for the race of a seat (F-093-05) and the progression HP maximum

        // Destroy outside play mode is an error; the fixtures build the world in the editor.
        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }
        GameObject worldRoot;
        Texture2D terrainTexture;
        Material terrainMaterial;
        readonly List<(SpriteRenderer renderer, int x, int y)> landmarks = new List<(SpriteRenderer, int, int)>();
        string worldMap = "";
        int fogW = FirstMatchVisibility.Width, fogH = FirstMatchVisibility.Height;
        int[] fogLast;
        Color32[] fogPixels;
        public string WorldMap => worldMap;

        // AI-144: rebuilds the ground, props and fog for a map ("" or first-land = the original 36x26 first land).
        public void BuildWorld() => BuildWorld(null);

        public void BuildWorld(string mapId)
        {
            var terrain = mapId == null || mapId == FirstMatchSettings.FirstLand ? null : FirstMatchMaps.Get(mapId);
            if (worldRoot != null) { Kill(worldRoot); if (fogTexture != null) Kill(fogTexture); }
            if (terrainTexture != null) Kill(terrainTexture);
            if (terrainMaterial != null) Kill(terrainMaterial);
            worldRoot = new GameObject("world");
            landmarks.Clear();
            worldMap = terrain == null ? FirstMatchSettings.FirstLand : mapId;
            fogLast = null;
            if (terrain != null) { BuildMapWorld(terrain); return; }
            fogW = FirstMatchVisibility.Width; fogH = FirstMatchVisibility.Height;
            var meadow = Resources.Load<Texture2D>(ArtRoot + "meadow");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "First Land · textured meadow";
            ground.transform.SetParent(worldRoot.transform, false);
            ground.transform.position = new Vector3(17.5f, -.08f, 12.5f);
            ground.transform.localScale = new Vector3(36, .16f, 26);
            // Tint only the ground into the Phaser mid-green range; actor sprites stay bright.
            var groundMaterial = Mat("meadow ground", new Color(.44f, .54f, .385f));
            groundMaterial.mainTexture = meadow;
            groundMaterial.mainTextureScale = new Vector2(4.5f, 3.25f);
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;

            for (var x = 0; x < FirstMatchVisibility.Width; x += 2)
            {
                Prop("rock-" + ((x / 2) % 3), x, 0, 1.15f);
                Prop("rock-" + ((x / 2 + 1) % 3), x, FirstMatchVisibility.Height - 1, 1.15f);
            }
            for (var y = 2; y < FirstMatchVisibility.Height - 1; y += 2)
            {
                Prop("rock-" + ((y / 2) % 3), 0, y, 1.15f);
                Prop("rock-" + ((y / 2 + 1) % 3), FirstMatchVisibility.Width - 1, y, 1.15f);
            }
            for (var y = 1; y < FirstMatchVisibility.Height - 1; y += 2)
            {
                if (y >= 11 && y <= 14) continue;
                Prop("rock-" + (y % 3), 17, y, 1.05f);
                Prop("rock-" + ((y + 1) % 3), 18, y, 1.05f);
            }

            Prop("mine-0", 2, 9, 1.7f);
            Prop("mine-0", 33, 9, 1.7f);
            Prop("quarry-0", 9, 18, 1.55f);
            Prop("quarry-0", 26, 18, 1.55f);
            for (var i = 0; i < 3; i++)
            {
                Prop("forest-" + i, 1.3f + i * .8f, 17 + (i % 2) * .55f, 1.65f);
                Prop("forest-" + i, 32.2f + i * .8f, 17 + (i % 2) * .55f, 1.65f);
            }
            BuildFog();
        }

        // AI-144: a map from its data. One ground slab, one colour overlay (water, road, bridge, forest floor, rock), props from the tiles.
        static readonly Color32 WaterColor = new Color32(52, 104, 140, 255), RoadColor = new Color32(158, 128, 84, 215), BridgeColor = new Color32(112, 78, 44, 255),
            ForestFloor = new Color32(44, 78, 38, 215), RockFloor = new Color32(96, 94, 88, 255), OreFloor = new Color32(110, 98, 76, 200);

        void BuildMapWorld(MapTerrain terrain)
        {
            var map = terrain.Map; int w = map.Width, h = map.Height;
            fogW = w; fogH = h;
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = map.Name + " · textured meadow";
            ground.transform.SetParent(worldRoot.transform, false);
            ground.transform.position = new Vector3((w - 1) * .5f, -.08f, (h - 1) * .5f);
            ground.transform.localScale = new Vector3(w, .16f, h);
            var groundMaterial = Mat("meadow ground", new Color(.44f, .54f, .385f));
            groundMaterial.mainTexture = Resources.Load<Texture2D>(ArtRoot + "meadow");
            ground.GetComponent<Renderer>().sharedMaterial = groundMaterial;
            ground.GetComponent<Renderer>().material.mainTextureScale = new Vector2(w * .125f, h * .125f); // the shared material keeps the first-land repeat

            // Four samples per cell keep shorelines, stone and planks readable without extra terrain objects.
            const int samples = 4;
            int width = w * samples, height = h * samples;
            var px = new Color32[width * height];
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
            {
                var tile = map.TileAt(x, y);
                Color32 pigment;
                switch (tile)
                {
                    case MapTile.Water: pigment = WaterColor; break;
                    case MapTile.Road: pigment = RoadColor; break;
                    case MapTile.Bridge: pigment = BridgeColor; break;
                    case MapTile.Forest: pigment = ForestFloor; break;
                    case MapTile.Rock: pigment = RockFloor; break;
                    case MapTile.Mine: case MapTile.Quarry: pigment = OreFloor; break;
                    default: continue;
                }
                for (int sy = 0; sy < samples; sy++) for (int sx = 0; sx < samples; sx++)
                {
                    int dx = x * samples + sx, dy = y * samples + sy;
                    int tone = ((dx * 17 + dy * 31 + dx * dy * 7) & 15) - 7;
                    if (tile == MapTile.Water)
                    {
                        bool shore = (sx == 0 && x > 0 && IsBank(map.TileAt(x - 1, y)))
                            || (sx == samples - 1 && x + 1 < w && IsBank(map.TileAt(x + 1, y)))
                            || (sy == 0 && y > 0 && IsBank(map.TileAt(x, y - 1)))
                            || (sy == samples - 1 && y + 1 < h && IsBank(map.TileAt(x, y + 1)));
                        if (shore) tone += 24;
                        else if ((dy + dx / 4) % 9 == 0) tone += 10;
                    }
                    else if (tile == MapTile.Bridge) tone += sy % 2 == 0 ? 14 : -11;
                    px[dy * width + dx] = ShadeTerrain(pigment, tone);
                }
            }
            terrainTexture = new Texture2D(width, height, TextureFormat.RGBA32, false) { name = map.Id + " terrain", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            terrainTexture.SetPixels32(px); terrainTexture.Apply(false, true);
            var shader = Shader.Find("Unlit/Transparent") ?? Shader.Find("Sprites/Default");
            var overlay = GameObject.CreatePrimitive(PrimitiveType.Quad);
            overlay.name = "terrain colours";
            overlay.transform.SetParent(worldRoot.transform, false);
            overlay.transform.position = new Vector3((w - 1) * .5f, .09f, (h - 1) * .5f);
            overlay.transform.rotation = Quaternion.Euler(90, 0, 0);
            overlay.transform.localScale = new Vector3(w, h, 1);
            Kill(overlay.GetComponent<Collider>());
            terrainMaterial = new Material(shader) { name = "Ash & Iron terrain colours", mainTexture = terrainTexture };
            overlay.GetComponent<Renderer>().sharedMaterial = terrainMaterial;

            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
            {
                switch (map.TileAt(x, y))
                {
                    case MapTile.Rock: Prop("rock-" + ((x + y) % 3), x, y, 1.2f); break;
                    case MapTile.Forest:
                        if (((x + y) & 1) == 0) Prop("forest-" + ((x * 13 + y * 7) % 3), x, y, 1.62f + ((x * 7 + y * 11) & 7) * .045f);
                        break;
                    case MapTile.Mine: Prop("mine-0", x, y, 1.7f); break;
                    case MapTile.Quarry: Prop("quarry-0", x, y, 1.55f); break;
                }
            }
            BuildFog();
        }

        static bool IsBank(MapTile tile) => tile != MapTile.Water && tile != MapTile.Bridge;
        static Color32 ShadeTerrain(Color32 color, int tone) => new Color32(
            (byte)Mathf.Clamp(color.r + tone, 0, 255), (byte)Mathf.Clamp(color.g + tone, 0, 255),
            (byte)Mathf.Clamp(color.b + tone, 0, 255), color.a);

        public GameObject MakeEntity(MatchUnit entity)
        {
            var root = new GameObject(entity.kind + " #" + entity.id);
            var art = new GameObject("painted sprite");
            art.transform.SetParent(root.transform, false);
            art.transform.rotation = camera.transform.rotation;
            var renderer = art.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFor(entity);
            renderer.sortingOrder = SortOrder(entity);
            var scale = IsStructure(entity) ? (FirstMatchRaces.IsHeadquarters(entity.kind) ? 1.8f : 1.55f) : 1.25f;
            art.transform.localScale = Vector3.one * scale;
            art.transform.localPosition = new Vector3(0, IsStructure(entity) ? 1.35f : .8f, 0);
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
            bar.SetActive(false);
            return root;
        }

        public void UpdateEntity(GameObject view, MatchUnit entity, bool selected, bool visible, Vector2 nextPosition, float stepProgress, bool advanceMotion, float renderTick = 0f, bool concealed = false)
        {
            view.SetActive(visible);
            var logical = new Vector2(entity.x, entity.y);
            var rendered = motion.Sample(entity.id, logical, nextPosition, stepProgress, visible, advanceMotion);
            var pose = fx.Pose(entity.id, FirstMatchCombatFx.Clock(Time.unscaledTime));
            view.transform.position = new Vector3(rendered.x, .18f, rendered.y);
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
                var scale = structure ? (FirstMatchRaces.IsHeadquarters(entity.kind) ? 1.8f : 1.55f) : 1.25f;
                art.localPosition = new Vector3(pose.dx, (structure ? 1.35f : .8f) + pose.dy, pose.dz);
                art.localScale = new Vector3(scale * pose.sx, scale * pose.sy, scale);
                var tint = entity.order == "Building"
                    ? new Color(1, 1, 1, Mathf.Lerp(.42f, 1f, Mathf.Clamp01(entity.work / 140f)))
                    : new Color(1, 1, 1, concealed ? .62f : 1f);
                renderer.color = FirstMatchCombatFx.Tint(tint, pose);
                if (worker != null)
                    insideMine = worker.Paint(art, renderer, entity, nextPosition, renderTick, camera.transform.rotation);
            }
            UpdateHpBar(view, entity);
            if (insideMine) view.transform.Find("hp bar")?.gameObject.SetActive(false);
            var ring = view.transform.Find("selection ring");
            if (ring != null)
            {
                ring.gameObject.SetActive(selected && !insideMine);
            }
            var cue = view.transform.Find("selection cue"); if (cue != null) cue.gameObject.SetActive(selected && !insideMine);
        }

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

            public bool Paint(Transform body, SpriteRenderer renderer, MatchUnit unit, Vector2 next, float tick, Quaternion billboard)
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
                }
                else if (working && unit.resource == 0 && unit.work > 0)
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

                body.rotation = billboard * offset;
                var tint = renderer.color;
                tint.a *= alpha;
                renderer.color = tint;
                renderer.flipX = facing < 0;
                renderer.enabled = alpha > .025f;
                // The very same pick moves to the hand during quarrying. Keep it behind the body while chopping.
                stowedPick.enabled = renderer.enabled && !quarrying && !mining && unit.cargo == 0;
                if (stowedPick.enabled)
                {
                    if (stowedPick.sprite == null) stowedPick.sprite = FirstMatchWorkerArt.Tool(2);
                    stowedPick.color = tint;
                    stowedPick.flipX = facing < 0;
                    stowedPick.transform.localPosition = new Vector3(-facing * .18f, -.19f, 0f);
                    stowedPick.transform.localRotation = Quaternion.Euler(0f, 0f, facing * 57f);
                }
                attachment.enabled = prop != null && renderer.enabled;
                if (attachment.enabled)
                {
                    attachment.sprite = prop;
                    attachment.color = tint;
                    attachment.flipX = facing < 0 && unit.cargo == 0;
                    attachment.transform.localPosition = position;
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

        void UpdateHpBar(GameObject view, MatchUnit entity)
        {
            var bar = view.transform.Find("hp bar");
            if (bar == null) return;
            var max = seats != null ? FirstMatchProgression.MaxHp(seats, entity) : FirstMatchCombatFx.MaxHp(entity); // AI-130: Vitality raises the unit maximum
            var show = entity.hp > 0 && entity.hp < max && entity.order != "Building";
            bar.gameObject.SetActive(show);
            if (!show) return;
            var f = Mathf.Clamp01(entity.hp / (float)max);
            var structure = IsStructure(entity);
            float w = structure ? 1.5f : BarWidth, frame = structure ? .025f : BarFrame, fill = structure ? .08f : BarFill;
            bar.rotation = camera.transform.rotation;
            if (!structure) bar.position = UnitBarPosition(view.transform.position, entity, frame, fill);
            var back = bar.GetChild(0); var track = bar.GetChild(1); var bright = bar.GetChild(2);
            back.localScale = new Vector3(w + 2 * frame, fill + 2 * frame, 1);
            track.localScale = new Vector3(w, fill, 1);
            bright.localScale = new Vector3(w * f, fill, 1);
            bright.localPosition = new Vector3(-w * (1 - f) * .5f, 0, 0);
            bright.GetComponent<SpriteRenderer>().color = f > .5f ? new Color(.35f, .92f, .3f) : f > .25f ? new Color(1f, .8f, .2f) : new Color(.95f, .2f, .15f);
        }

        // The unit bar centre in world space: the sprite centre plus (sprite top + 2 art px + half the bar) along the camera's up.
        // Public so the fixture can check the placement against the sprite rect.
        public Vector3 UnitBarPosition(Vector3 root, MatchUnit entity, float frame, float fill)
        {
            const float scale = 1.25f;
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
                else if (r >= 23f && r < 29f) c = new Color(1f, .82f, .2f);        // gold stroke, 6 texels (2 art px)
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
            var px = new Color32[CueTexW * CueTexH]; var dark = new Color32(18, 13, 10, 255); var gold = new Color32(255, 209, 51, 255);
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
            cue.transform.localScale = Vector3.one * scale;
            cue.transform.localPosition = new Vector3(0, .8f, 0) + up * (minY + CueLiftArtPx * scale / 32f);
            var sr = cue.AddComponent<SpriteRenderer>(); sr.sprite = CueArt(); sr.sortingOrder = CueOrder;
            cue.SetActive(false);
        }

        public void RemoveEntity(int entityId) { motion.Remove(entityId); workMotion.Remove(entityId); }

        public void ResetEntityMotion() { motion.Reset(); workMotion.Clear(); fx.Reset(); }

        public bool TryGetRenderedPosition(int entityId, out Vector2 position) => motion.TryGetRendered(entityId, out position);

        public void UpdateFog(int[] visibility)
        {
            if (fogTexture == null || visibility == null || visibility.Length != fogW * fogH) return;
            if (fogLast != null && fogLast.Length == visibility.Length)
            {
                var same = true;
                for (var i = 0; i < visibility.Length && same; i++) same = visibility[i] == fogLast[i];
                if (same) return;
            }
            fogLast = (int[])visibility.Clone();
            foreach (var landmark in landmarks)
            {
                var state = FirstMatchVisibility.At(visibility, fogW, fogH, landmark.x, landmark.y);
                landmark.renderer.enabled = state != 0;
                landmark.renderer.color = state == 2 ? Color.white : new Color(.48f, .52f, .50f);
            }
            if (fogPixels == null || fogPixels.Length != visibility.Length) fogPixels = new Color32[visibility.Length];
            for (var y = 0; y < fogH; y++)
            for (var x = 0; x < fogW; x++)
            {
                var state = FirstMatchVisibility.At(visibility, fogW, fogH, x, y);
                fogPixels[y * fogW + x] = state == 2 ? new Color32(0, 0, 0, 0) : state == 1 ? new Color(.035f, .08f, .075f, .52f) : new Color(.015f, .035f, .04f, .92f);
            }
            fogTexture.SetPixels32(fogPixels);
            fogTexture.Apply(false, false);
        }

        public void ShowMarker(float x, float y, MarkerKind kind)
        {
            if (orderMarker == null)
            {
                orderMarker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                orderMarker.name = "command acknowledgement";
                UnityEngine.Object.Destroy(orderMarker.GetComponent<Collider>());
            }
            var color = kind == MarkerKind.Attack ? new Color(.86f, .22f, .12f) : kind == MarkerKind.Reject ? new Color(.55f, .1f, .5f) : kind == MarkerKind.Select ? new Color(.96f, .96f, .85f) : new Color(.95f, .72f, .22f);
            orderMarker.GetComponent<Renderer>().sharedMaterial = Mat("marker " + kind, color);
            markerBase = kind == MarkerKind.Reject ? 1.1f : kind == MarkerKind.Select ? 1.25f : .8f;
            orderMarker.transform.localScale = new Vector3(markerBase, .03f, markerBase);
            orderMarker.transform.position = new Vector3(x, .2f, y);
            orderMarker.SetActive(true);
            markerStart = Time.unscaledTime;
            orderMarkerUntil = markerStart + (kind == MarkerKind.Reject ? .9f : kind == MarkerKind.Select ? .5f : .7f);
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
            ghostSprite.sprite = SpriteFor(proxy);
            ghostSprite.color = valid ? new Color(.62f, 1f, .6f, .66f) : new Color(1f, .42f, .36f, .66f);
            ghostDisc.sharedMaterial = Mat(valid ? "ghost valid" : "ghost invalid", valid ? new Color(.25f, .75f, .3f) : new Color(.8f, .2f, .15f));
        }

        public void HideGhost() { if (ghost != null && ghost.activeSelf) ghost.SetActive(false); HideWallLine(0); }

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
                    art.transform.localScale = Vector3.one * 1.55f; art.transform.localPosition = new Vector3(0, 1.35f, 0);
                    art.AddComponent<SpriteRenderer>().sortingOrder = 12;
                    var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder); disc.name = "footprint"; disc.transform.SetParent(g.transform, false);
                    disc.transform.localPosition = new Vector3(0, .06f, 0); disc.transform.localScale = new Vector3(1.2f, .02f, 1.2f);
                    UnityEngine.Object.Destroy(disc.GetComponent<Collider>());
                    wallGhosts.Add(g);
                }
                var go = wallGhosts[i]; var c = cells[i]; var ok = c.Valid;
                go.SetActive(true); go.transform.position = new Vector3(c.X, .18f, c.Y);
                var sr = go.GetComponentInChildren<SpriteRenderer>(); sr.transform.rotation = camera.transform.rotation; sr.sprite = SpriteFor(proxy);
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
            if (orderMarker == null || !orderMarker.activeSelf) return;
            if (Time.unscaledTime >= orderMarkerUntil) { orderMarker.SetActive(false); return; }
            var pulse = 1f + .25f * Mathf.Sin((Time.unscaledTime - markerStart) * 18f);
            orderMarker.transform.localScale = new Vector3(markerBase * pulse, .03f, markerBase * pulse);
        }

        public Texture Portrait(MatchUnit selected)
        {
            if (selected == null) return null;
            var sprite = SpriteFor(selected);
            return sprite == null ? null : sprite.texture;
        }

        // AI-095: a table lookup by kind and race (FirstMatchKindArt). Props keep the plain Resources cache below.
        readonly Dictionary<(string, int, int), Sprite> kindSprites = new Dictionary<(string, int, int), Sprite>();

        public Sprite SpriteFor(MatchUnit entity)
        {
            var key = (entity.kind, FirstMatchKindArt.RaceOf(entity, seats), FirstMatchKindArt.Frame(entity));
            if (!kindSprites.TryGetValue(key, out var sprite) || sprite == null) kindSprites[key] = sprite = FirstMatchKindArt.Build(key.Item1, key.Item2, key.Item3);
            return sprite;
        }

        void Prop(string key, float x, float y, float scale)
        {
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
            fogTexture = new Texture2D(fogW, fogH, TextureFormat.RGBA32, false);
            fogTexture.name = "first-land three-state fog";
            fogTexture.filterMode = FilterMode.Point;
            fogTexture.wrapMode = TextureWrapMode.Clamp;
            fogPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fogPlane.name = "exploration fog";
            fogPlane.transform.SetParent(worldRoot.transform, false);
            fogPlane.transform.position = new Vector3((fogW - 1) * .5f, .13f, (fogH - 1) * .5f); // first land: 17.5, 12.5
            fogPlane.transform.rotation = Quaternion.Euler(90, 0, 0);
            fogPlane.transform.localScale = new Vector3(fogW, fogH, 1);
            Kill(fogPlane.GetComponent<Collider>());
            var shader = Shader.Find("Unlit/Transparent") ?? Shader.Find("Sprites/Default");
            var material = new Material(shader) { name = "Ash & Iron exploration fog", mainTexture = fogTexture };
            material.renderQueue = 3000;
            fogPlane.GetComponent<Renderer>().sharedMaterial = material;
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

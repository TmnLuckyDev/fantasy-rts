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
        public void ObserveCombat(MatchState state) => fx.Observe(state, Time.unscaledTime);

        public void BuildWorld()
        {
            var meadow = Resources.Load<Texture2D>(ArtRoot + "meadow");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.name = "First Land · textured meadow";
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

        public GameObject MakeEntity(MatchUnit entity)
        {
            var root = new GameObject(entity.kind + " #" + entity.id);
            var art = new GameObject("painted sprite");
            art.transform.SetParent(root.transform, false);
            art.transform.rotation = camera.transform.rotation;
            var renderer = art.AddComponent<SpriteRenderer>();
            renderer.sprite = SpriteFor(entity);
            renderer.sortingOrder = entity.kind.Contains("Hall") ? 5 : entity.kind.Contains("Barracks") || entity.kind == "Farm" || entity.kind == FirstMatchTroops.Range ? 6 : 10;
            var scale = IsStructure(entity) ? (entity.kind.Contains("Hall") ? 1.8f : 1.55f) : 1.25f;
            art.transform.localScale = Vector3.one * scale;
            art.transform.localPosition = new Vector3(0, IsStructure(entity) ? 1.35f : .8f, 0);

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "selection ring";
            ring.transform.SetParent(root.transform, false);
            ring.transform.localPosition = new Vector3(0, .02f, 0);
            ring.transform.localScale = Vector3.one * (IsStructure(entity) ? 1.45f : .95f);
            ring.transform.localScale = new Vector3(ring.transform.localScale.x, .025f, ring.transform.localScale.z);
            ring.GetComponent<Renderer>().sharedMaterial = Mat("selection idle", new Color(.14f, .22f, .17f));
            UnityEngine.Object.Destroy(ring.GetComponent<Collider>());
            var bar = new GameObject("hp bar"); bar.transform.SetParent(root.transform, false);
            bar.transform.localPosition = new Vector3(0, IsStructure(entity) ? 2.5f : 1.65f, 0);
            foreach (var part in new[] { "back", "fill" })
            {
                var p = new GameObject(part); p.transform.SetParent(bar.transform, false);
                var pr = p.AddComponent<SpriteRenderer>(); pr.sprite = fx.PixelSprite; pr.sortingOrder = part == "back" ? 30 : 31;
                pr.color = part == "back" ? new Color(.02f, .03f, .03f, .85f) : Color.green;
            }
            bar.SetActive(false);
            return root;
        }

        public void UpdateEntity(GameObject view, MatchUnit entity, bool selected, bool visible, Vector2 nextPosition, float stepProgress, bool advanceMotion)
        {
            view.SetActive(visible);
            var logical = new Vector2(entity.x, entity.y);
            var rendered = motion.Sample(entity.id, logical, nextPosition, stepProgress, visible, advanceMotion);
            var pose = fx.Pose(entity.id, Time.unscaledTime);
            view.transform.position = new Vector3(rendered.x, .18f, rendered.y);
            if (!visible) return;
            var art = view.transform.Find("painted sprite");
            if (art != null)
            {
                art.rotation = camera.transform.rotation;
                var renderer = art.GetComponent<SpriteRenderer>();
                var next = SpriteFor(entity);
                if (next != null) renderer.sprite = next;
                var structure = IsStructure(entity);
                var scale = structure ? (entity.kind.Contains("Hall") ? 1.8f : 1.55f) : 1.25f;
                art.localPosition = new Vector3(pose.dx, (structure ? 1.35f : .8f) + pose.dy, pose.dz);
                art.localScale = new Vector3(scale * pose.sx, scale * pose.sy, scale);
                renderer.color = FirstMatchCombatFx.Tint(entity.order == "Building" ? new Color(1, 1, 1, Mathf.Lerp(.42f, 1f, Mathf.Clamp01(entity.work / 140f))) : Color.white, pose);
            }
            UpdateHpBar(view, entity);
            var ring = view.transform.Find("selection ring");
            if (ring != null)
            {
                ring.gameObject.SetActive(selected);
                if (selected) ring.GetComponent<Renderer>().material.color = new Color(.96f, .72f, .22f);
            }
        }

        // AI-089: Phaser draws HP bars; shown only on damaged, completed actors. Reads hp, never writes.
        void UpdateHpBar(GameObject view, MatchUnit entity)
        {
            var bar = view.transform.Find("hp bar");
            if (bar == null) return;
            var max = FirstMatchCombatFx.MaxHp(entity);
            var show = entity.hp > 0 && entity.hp < max && entity.order != "Building";
            bar.gameObject.SetActive(show);
            if (!show) return;
            var f = Mathf.Clamp01(entity.hp / (float)max);
            var w = IsStructure(entity) ? 1.5f : .8f;
            bar.rotation = camera.transform.rotation;
            var back = bar.GetChild(0); var fill = bar.GetChild(1);
            back.localScale = new Vector3(w + .06f, .13f, 1);
            fill.localScale = new Vector3(w * f, .08f, 1);
            fill.localPosition = new Vector3(-w * (1 - f) * .5f, 0, 0);
            fill.GetComponent<SpriteRenderer>().color = f > .5f ? new Color(.3f, .8f, .3f) : f > .25f ? new Color(.95f, .75f, .2f) : new Color(.85f, .2f, .15f);
        }

        public void RemoveEntity(int entityId) => motion.Remove(entityId);

        public void ResetEntityMotion() { motion.Reset(); fx.Reset(); }

        public bool TryGetRenderedPosition(int entityId, out Vector2 position) => motion.TryGetRendered(entityId, out position);

        public void UpdateFog(int[] visibility)
        {
            if (fogTexture == null || visibility == null) return;
            for (var y = 0; y < FirstMatchVisibility.Height; y++)
            for (var x = 0; x < FirstMatchVisibility.Width; x++)
            {
                var state = FirstMatchVisibility.At(visibility, x, y);
                fogTexture.SetPixel(x, y, state == 2 ? new Color(0, 0, 0, 0) : state == 1 ? new Color(.035f, .08f, .075f, .52f) : new Color(.015f, .035f, .04f, .92f));
            }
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

        public void HideGhost() { if (ghost != null && ghost.activeSelf) ghost.SetActive(false); }

        public void UpdateTransient()
        {
            fx.Update(Time.unscaledTime);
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

        Sprite SpriteFor(MatchUnit entity)
        {
            string key;
            if (entity.kind == "Town Hall") key = "human-headquarters-0";
            else if (entity.kind == "Great Hall") key = "orc-headquarters-0";
            else if (entity.kind.Contains("Barracks") || entity.kind == FirstMatchTroops.Range) key = (entity.team == 0 ? "human" : "orc") + "-barracks-0";
            else if (entity.kind == "Farm") key = (entity.team == 0 ? "human" : "orc") + "-farm-0";
            else if (entity.kind == "Peasant") key = "human-worker-" + ((entity.movement / 4) % 2);
            else if (entity.kind == "Peon") key = "orc-worker-" + ((entity.movement / 4) % 2);
            else key = (entity.team == 0 ? "human" : "orc") + "-blade-" + ((entity.cooldown > 7 || entity.movement > 4) ? 1 : 0);
            if (!sprites.TryGetValue(key, out var sprite)) sprites[key] = sprite = Resources.Load<Sprite>(ArtRoot + key);
            return sprite;
        }

        void Prop(string key, float x, float y, float scale)
        {
            var prop = new GameObject(key + " landmark");
            prop.transform.position = new Vector3(x, .12f, y);
            prop.transform.rotation = camera.transform.rotation;
            prop.transform.localScale = Vector3.one * scale;
            var renderer = prop.AddComponent<SpriteRenderer>();
            if (!sprites.TryGetValue(key, out var sprite)) sprites[key] = sprite = Resources.Load<Sprite>(ArtRoot + key);
            renderer.sprite = sprite;
            renderer.sortingOrder = 3;
        }

        void BuildFog()
        {
            fogTexture = new Texture2D(FirstMatchVisibility.Width, FirstMatchVisibility.Height, TextureFormat.RGBA32, false);
            fogTexture.name = "first-land three-state fog";
            fogTexture.filterMode = FilterMode.Point;
            fogTexture.wrapMode = TextureWrapMode.Clamp;
            fogPlane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            fogPlane.name = "exploration fog";
            fogPlane.transform.position = new Vector3(17.5f, .13f, 12.5f);
            fogPlane.transform.rotation = Quaternion.Euler(90, 0, 0);
            fogPlane.transform.localScale = new Vector3(36, 26, 1);
            UnityEngine.Object.Destroy(fogPlane.GetComponent<Collider>());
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

        static bool IsStructure(MatchUnit entity)
        {
            return entity.kind.Contains("Hall") || entity.kind.Contains("Barracks") || entity.kind == "Farm" || entity.kind == FirstMatchTroops.Range;
        }

    }
}

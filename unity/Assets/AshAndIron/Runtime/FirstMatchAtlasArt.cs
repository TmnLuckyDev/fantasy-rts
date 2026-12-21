using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-302b phase 2: the baked Human Footman atlas (Art/Wave2/Human), drawn only behind ?art=atlas (WebGL URL, or -art atlas on a desktop command
    // line, or the editor menu toggle). Default OFF: no resource is touched and no unit changes. Presentation only: it reads MatchUnit and the
    // rendered positions and never writes logical cell coordinates. One material per seat (TeamSprite shader, mask recolour), so each seat batches.
    // Facing S/E/N from the movement or target direction on screen, W = E with flipX around the foot pivot. Clips at the bake's ms timings.
    public static class FirstMatchAtlasArt
    {
        public const string FootmanKind = "Footman";
        public const float Ppu = 40f, Scale = 1.1f, FootY = .06f; // 40 px per metre like the bake; the foot pivot sits FootY above the unit root
        // Per-kind art scale (playtester decision D-302-07: 1.1 for every atlas class; later classes can differ here, the shared default-art 1.25 stays untouched).
        public static float ScaleFor(string kind) { switch (kind) { default: return Scale; } }
        public const float FxShrink = .6f; // atlas only: impact puffs and gold order chevrons are drawn 40 percent smaller
        public const int BehindOrder = 8, ShadowOrder = 7; // under the units (10) and the selection ring (9)
        const int Idle = 0, Walk = 1, Attack = 2, Death = 3, StrikeTicks = 12;

        [Serializable] class FrameData { public int x, y, w, h, ox, oy; }
        [Serializable] class Facings { public FrameData[] S, E, N; }
        [Serializable] class ClipData { public string name; public int[] ms; public bool loop; public int impact_frame; public Facings frames; }
        [Serializable] class AtlasData { public int cell; public int[] pivot_px; public ClipData[] clips; }

        sealed class Unit { public int facing = 1; public int lastCooldown; public bool wasDead; public Transform shadow; }

        static bool inited, enabled, ready;
        static Texture2D colour, mask;
        static AtlasData data;
        static Sprite[][][] sprites; // clip, facing 0 S / 1 E / 2 N, frame
        static readonly Material[] mats = new Material[4];
        static readonly Dictionary<int, Unit> units = new Dictionary<int, Unit>();
        static float nextLog;
        static Sprite shadowSprite;

        // One shared soft ellipse (the bake has no ground shadow); built once, no per-frame allocation.
        static Sprite ShadowSprite()
        {
            if (shadowSprite != null) return shadowSprite;
            const int w = 32, h = 16; var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { name = "ai302b-shadow", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
            {
                var dx = (x + .5f - w * .5f) / (w * .5f); var dy = (y + .5f - h * .5f) / (h * .5f); var d = Mathf.Sqrt(dx * dx + dy * dy);
                px[y * w + x] = new Color32(0, 0, 0, (byte)(Mathf.Clamp01((1f - d) / .6f) * 110f));
            }
            tex.SetPixels32(px); tex.Apply(false, true);
            return shadowSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(.5f, .5f), 32f); // 1 unit wide
        }

        static readonly Color[][] Seats = {
            new[] { C("1D3F9E"), C("2F6DE0"), C("78A8FF") }, new[] { C("9A2418"), C("D8432E"), C("FF8B6E") }, // Cobalt, Vermilion
            new[] { C("4E2A8C"), C("8A4FD0"), C("C39BFF") }, new[] { C("A8660A"), C("F2B21B"), C("FFE07A") } }; // Violet, Marigold (art bible section 4)
        static Color C(string hex) => new Color(Convert.ToInt32(hex.Substring(0, 2), 16) / 255f, Convert.ToInt32(hex.Substring(2, 2), 16) / 255f, Convert.ToInt32(hex.Substring(4, 2), 16) / 255f, 1f);

        public static bool Enabled
        {
            get
            {
                if (inited) return enabled && ready;
                inited = true;
                var url = Application.absoluteURL ?? "";
                enabled = url.Contains("art=atlas");
#if UNITY_EDITOR
                enabled |= UnityEditor.EditorPrefs.GetBool("AshIron.ArtAtlas", false);
#endif
                foreach (var a in Environment.GetCommandLineArgs()) if (a == "atlas") enabled = true;
                if (enabled) ready = Load();
                return enabled && ready;
            }
        }

        static bool Load()
        {
            var t0 = Time.realtimeSinceStartup;
            colour = Resources.Load<Texture2D>("human_atlas"); mask = Resources.Load<Texture2D>("human_atlas_mask");
            var json = Resources.Load<TextAsset>("human_atlas"); var shader = Resources.Load<Shader>("TeamSprite") ?? Shader.Find("AshAndIron/TeamSprite");
            if (colour == null || mask == null || json == null || shader == null) { Debug.LogWarning("AI302B atlas art unavailable; keeping the default Footman."); return false; }
            data = JsonUtility.FromJson<AtlasData>(json.text);
            sprites = new Sprite[data.clips.Length][][];
            for (var s = 0; s < 4; s++)
            {
                var m = new Material(shader) { name = "TeamSprite seat " + s };
                m.SetTexture("_MainTex", colour); m.SetTexture("_MaskTex", mask);
                m.SetColor("_Shadow", Seats[s][0]); m.SetColor("_Base", Seats[s][1]); m.SetColor("_Light", Seats[s][2]); m.SetFloat("_Dark", s == 3 ? 0f : 1f);
                mats[s] = m;
            }
            Debug.Log("AI302B_ATLAS_LOADED ms=" + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " atlas=" + colour.width + "x" + colour.height + " filter=" + colour.filterMode);
            return true;
        }

        static FrameData[] Frames(ClipData c, int facing) => facing == 0 ? c.frames.S : facing == 2 ? c.frames.N : c.frames.E;

        static Sprite SpriteAt(int clip, int facing, int i)
        {
            var arr = sprites[clip] ??= new Sprite[3][];
            var set = arr[facing] ??= new Sprite[Frames(data.clips[clip], facing).Length];
            if (set[i] != null) return set[i];
            var f = Frames(data.clips[clip], facing)[i];
            // JSON y counts from the top; Unity rects from the bottom. The pivot is the cell pivot (feet) relative to the trimmed frame.
            var rect = new Rect(f.x, colour.height - f.y - f.h, f.w, f.h);
            var pivot = new Vector2((data.pivot_px[0] - f.ox) / (float)f.w, (f.h - (data.pivot_px[1] - f.oy)) / (float)f.h);
            var sp = Sprite.Create(colour, rect, pivot, Ppu, 0, SpriteMeshType.FullRect);
            sp.name = data.clips[clip].name + "-" + "SEN"[facing] + "-" + i;
            return set[i] = sp;
        }

        // Frame of a clip at a time in seconds (loops or holds the last frame).
        static int FrameAt(ClipData c, float seconds)
        {
            var total = 0; foreach (var ms in c.ms) total += ms;
            var t = (int)(seconds * 1000f);
            if (c.loop) t = ((t % total) + total) % total; else if (t >= total) return c.ms.Length - 1; else if (t < 0) t = 0;
            for (var i = 0; i < c.ms.Length; i++) { if (t < c.ms[i]) return i; t -= c.ms[i]; }
            return c.ms.Length - 1;
        }

        static int StartMs(ClipData c, int frame) { var t = 0; for (var i = 0; i < frame; i++) t += c.ms[i]; return t; }

        // 0 S, 1 E, 2 N, 3 W from a ground direction (x, z) seen from the camera: screen right and screen up along the ground.
        static int Facing(Camera cam, Vector2 d, int prev)
        {
            if (d.sqrMagnitude < .0004f) return prev;
            var right = cam.transform.right; var fwd = cam.transform.forward; fwd.y = 0; fwd.Normalize();
            var sx = d.x * right.x + d.y * right.z; var sy = d.x * fwd.x + d.y * fwd.z;
            if (Mathf.Abs(sx) >= Mathf.Abs(sy)) return sx >= 0 ? 1 : 3;
            return sy > 0 ? 2 : 0;
        }

        static Unit State(int id) { if (!units.TryGetValue(id, out var u)) units[id] = u = new Unit(); return u; }

        // Called by AshAndIronPresentation.UpdateEntity for a Footman after the default art and pose were applied.
        public static void Apply(Transform art, SpriteRenderer renderer, MatchUnit e, Vector2 logical, Vector2 next, Camera cam, CombatPose pose, float now)
        {
            var st = State(e.id);
            if (cam.transparencySortMode != TransparencySortMode.CustomAxis) { cam.transparencySortMode = TransparencySortMode.CustomAxis; cam.transparencySortAxis = new Vector3(0, 0, 1); } // sort by foot Y: lower on screen = in front
            var sc = ScaleFor(e.kind);
            if (st.shadow == null)
            {
                var g = new GameObject("contact shadow"); g.transform.SetParent(art.parent, false);
                g.transform.localPosition = new Vector3(0, .03f - .18f + .18f, 0); g.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
                var sr = g.AddComponent<SpriteRenderer>(); sr.sprite = ShadowSprite(); sr.sortingOrder = ShadowOrder; st.shadow = g.transform;
            }
            st.shadow.localScale = new Vector3(.85f * sc, .85f * sc, 1f);
            Vector2 dir = default;
            if (e.walking && (next - logical).sqrMagnitude > 1e-4f) dir = next - logical;
            else if (e.order == "Attack" || e.cooldown > 0) dir = new Vector2(e.targetX - e.x, e.targetY - e.y);
            var face = st.facing = Facing(cam, dir, st.facing);
            var side = face == 3 ? 1 : face == 1 ? 1 : face == 2 ? 2 : 0;
            int clip, frame;
            if (e.walking) { clip = Walk; frame = FrameAt(data.clips[clip], now + e.id * .13f); }
            else if (e.cooldown > 0 || e.order == "Attack")
            {
                // The sim strike is the impact frame: cooldown jumps to StrikeTicks on the hit and counts down. Recovery follows, then the wind-up
                // of the next strike plays in the last ticks of the cooldown, so the impact frame lands on the hit tick.
                clip = Attack; var c = data.clips[clip]; int impact = Mathf.Max(0, c.impact_frame);
                var since = (StrikeTicks - e.cooldown) * 50; var coil = StartMs(c, impact);
                var t = since < 300 && e.cooldown > 0 ? coil + since : coil - e.cooldown * 50;
                if (e.cooldown >= 6 && since >= 300) t = StartMs(c, c.ms.Length - 1);
                frame = FrameAt(c, Mathf.Max(0, t) / 1000f);
            }
            else { clip = Idle; frame = FrameAt(data.clips[clip], now + e.id * .21f); }
            st.lastCooldown = e.cooldown;
            renderer.sprite = SpriteAt(clip, side, frame);
            renderer.sharedMaterial = mats[e.team & 3];
            renderer.flipX = face == 3;
            art.localPosition = new Vector3(pose.dx, FootY + pose.dy, pose.dz);
            art.localScale = new Vector3(sc * pose.sx, sc * pose.sy, sc);
        }

        // Top of the tallest idle frame above the foot pivot, world units at Scale (for the hit point bar).
        public static float BarTop => data == null ? 1.4f : (data.pivot_px[1] - data.clips[Idle].frames.S[0].oy) / Ppu * Scale;

        // Death ghost: the death clip on the same seat material. Returns false when the atlas is off or the unit has no state.
        public static bool TryDeath(int id, string kind, out int facing)
        {
            facing = 0;
            if (kind != FootmanKind || !Enabled) return false;
            facing = units.TryGetValue(id, out var u) ? u.facing : 0;
            units.Remove(id);
            return true;
        }

        public static void PaintDeath(SpriteRenderer sr, int facing, int team, float seconds)
        {
            var c = data.clips[Death];
            sr.sprite = SpriteAt(Death, facing == 1 || facing == 3 ? 1 : facing == 2 ? 2 : 0, FrameAt(c, seconds));
            sr.sharedMaterial = mats[team & 3];
            sr.flipX = facing == 3;
        }

        // ?artstats=1 logs texture memory and frame counters every 5 s so an OFF and an ON run can be compared (browser reads the console).
        public static void Frame()
        {
            if (nextLog == 0) nextLog = (Application.absoluteURL ?? "").Contains("artstats=1") ? Time.realtimeSinceStartup + 5f : float.MaxValue;
            if (Time.realtimeSinceStartup < nextLog) return;
            nextLog = Time.realtimeSinceStartup + 5f;
            Debug.Log("AI302B_STATS t=" + Mathf.RoundToInt(Time.realtimeSinceStartup) + " texmem=" + Texture.currentTextureMemory + " texdesired=" + Texture.desiredTextureMemory
                + " gcmem=" + GC.GetTotalMemory(false) + " atlas=" + (enabled ? 1 : 0) + " units=" + units.Count);
        }
    }
}

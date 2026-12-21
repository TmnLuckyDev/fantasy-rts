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
        // AI-302c: the ten Human kinds and their atlas file prefixes (Resources/<prefix>_atlas[_mask|.json]). Infantry bakes use the 96 px cell (pivot 48,78),
        // heroes, cavalry and siege the 128 px cell (pivot 64,102); the cell and pivot are read from each JSON.
        static readonly Dictionary<string, string> Atlases = new Dictionary<string, string> {
            { "Footman", "human" }, { "Peasant", "peasant" }, { "Archer", "archer" }, { "Pikeman", "pikeman" }, { "Crossbowman", "crossbowman" }, { "Knight", "knight" },
            { "Scout", "scout" }, { "Siege Engine", "siege" }, { "Aldren the Warden", "aldren" }, { "Nera the Pathfinder", "nera" } };
        public const float Ppu = 40f, Scale = 1.1f, FootY = .06f; // 40 px per metre like the bake; the foot pivot sits FootY above the unit root
        // Per-kind art scale (playtester decision D-302-07: 1.1 for every atlas class; later classes can differ here, the shared default-art 1.25 stays untouched).
        public static float ScaleFor(string kind) { var a = Get(kind); return Scale * (a != null && a.data.draw_scale > 0f ? a.data.draw_scale : 1f); } // draw_scale from the atlas JSON (1.0 when absent)
        public static float RingScale(string kind) { var a = Get(kind); return a != null && a.data.draw_scale > 0f ? a.data.draw_scale / .943f : 1f; } // ring was sized for the common 0.943
        public const float FxShrink = .6f; // atlas only: impact puffs and gold order chevrons are drawn 40 percent smaller
        public const int BehindOrder = 8, ShadowOrder = 7; // under the units (10) and the selection ring (9)
        const int StrikeTicks = 12;

        [Serializable] class FrameData { public int x, y, w, h, ox, oy; }
        [Serializable] class Facings { public FrameData[] S, E, N; }
        [Serializable] class ClipData { public string name; public int[] ms; public bool loop; public int impact_frame; public Facings frames; }
        [Serializable] class AtlasData { public int cell; public float draw_scale; public int[] pivot_px; public ClipData[] clips; }

        sealed class Unit { public int facing = 0; public int lastCooldown; public bool wasDead; public Transform shadow; public Atlas atlas; public string kind; }

        // One loaded atlas: texture pair, JSON, lazily cut sprites and one material per seat. Loaded on first use of a kind, only when the atlas art is on.
        sealed class Atlas
        {
            public Texture2D colour, mask; public AtlasData data; public Sprite[][][] sprites; public readonly Material[] mats = new Material[4];
            public int idle, walk, attack, death, gather = -1;
        }

        static readonly string[] KindList = { "Footman", "Peasant", "Archer", "Pikeman", "Crossbowman", "Knight", "Scout", "Siege Engine", "Aldren the Warden", "Nera the Pathfinder" };
        public static int KindIndex(string kind) => Array.IndexOf(KindList, kind);
        public static string KindAt(int i) => KindList[Mathf.Clamp(i, 0, KindList.Length - 1)];

        static bool inited, enabled, ready;
        static readonly Dictionary<string, Atlas> loaded = new Dictionary<string, Atlas>();
        static Shader shader;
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
                if (enabled) ready = (shader = Resources.Load<Shader>("TeamSprite") ?? Shader.Find("AshAndIron/TeamSprite")) != null;
                return enabled && ready;
            }
        }

        // The atlas of a kind, loaded on first use; null when the kind has none or its files are missing (the default art stays).
        static Atlas Get(string kind)
        {
            if (kind == null || !Atlases.TryGetValue(kind, out var name)) return null;
            if (loaded.TryGetValue(name, out var a)) return a;
            var t0 = Time.realtimeSinceStartup;
            var colour = Resources.Load<Texture2D>(name + "_atlas"); var mask = Resources.Load<Texture2D>(name + "_atlas_mask"); var json = Resources.Load<TextAsset>(name + "_atlas");
            if (colour == null || mask == null || json == null) { Debug.LogWarning("AI302C atlas art unavailable for " + kind + "; keeping the default art."); return loaded[name] = null; }
            a = new Atlas { colour = colour, mask = mask, data = JsonUtility.FromJson<AtlasData>(json.text) };
            a.sprites = new Sprite[a.data.clips.Length][][];
            for (var i = 0; i < a.data.clips.Length; i++)
                switch (a.data.clips[i].name) { case "walk": a.walk = i; break; case "attack": a.attack = i; break; case "death": a.death = i; break; case "gather": a.gather = i; break; }
            for (var s = 0; s < 4; s++)
            {
                var m = new Material(shader) { name = "TeamSprite " + name + " seat " + s };
                m.SetTexture("_MainTex", colour); m.SetTexture("_MaskTex", mask);
                m.SetColor("_Shadow", Seats[s][0]); m.SetColor("_Base", Seats[s][1]); m.SetColor("_Light", Seats[s][2]); m.SetFloat("_Dark", s == 3 ? 0f : 1f);
                a.mats[s] = m;
            }
            Debug.Log("AI302B_ATLAS_LOADED ms=" + Mathf.RoundToInt((Time.realtimeSinceStartup - t0) * 1000f) + " kind=" + name + " atlas=" + colour.width + "x" + colour.height + " cell=" + a.data.cell + " filter=" + colour.filterMode);
            return loaded[name] = a;
        }

        // True when the atlas art is on and this unit's kind has a baked atlas (race decides the shared "Scout" id).
        public static bool Has(string kind, string race = "human") => Enabled && (kind != "Scout" || race == "human") && Get(kind) != null;

        static FrameData[] Frames(ClipData c, int facing) => facing == 0 ? c.frames.S : facing == 2 ? c.frames.N : c.frames.E;

        static Sprite SpriteAt(Atlas a, int clip, int facing, int i)
        {
            var data = a.data; var colour = a.colour; var sprites = a.sprites;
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

        static Unit State(int id, string kind) { if (!units.TryGetValue(id, out var u) || u.kind != kind) units[id] = u = new Unit { kind = kind, atlas = Get(kind) }; return u; }

        // Called by AshAndIronPresentation.UpdateEntity for a Footman after the default art and pose were applied.
        public static void Apply(Transform art, SpriteRenderer renderer, MatchUnit e, Vector2 logical, Vector2 next, Camera cam, CombatPose pose, float now)
        {
            var st = State(e.id, e.kind); var at = st.atlas; var data = at.data;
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
            if (e.walking) { clip = at.walk; frame = FrameAt(data.clips[clip], now + e.id * .13f); }
            else if (at.gather >= 0 && (e.order == "Gather" || e.order == "Build") && e.cooldown == 0) { clip = at.gather; frame = FrameAt(data.clips[clip], now + e.id * .17f); }
            else if (e.cooldown > 0 || e.order == "Attack")
            {
                // The sim strike is the impact frame: cooldown jumps to StrikeTicks on the hit and counts down. Recovery follows, then the wind-up
                // of the next strike plays in the last ticks of the cooldown, so the impact frame lands on the hit tick.
                clip = at.attack; var c = data.clips[clip]; int impact = Mathf.Max(0, c.impact_frame);
                var since = Mathf.Max(0, StrikeTicks - e.cooldown) * 50; var coil = StartMs(c, impact);
                var t = since < 300 && e.cooldown > 0 ? coil + since : coil - e.cooldown * 50;
                if (e.cooldown >= 6 && since >= 300) t = StartMs(c, c.ms.Length - 1);
                frame = FrameAt(c, Mathf.Max(0, t) / 1000f);
            }
            else { clip = at.idle; frame = FrameAt(data.clips[clip], now + e.id * .21f); }
            st.lastCooldown = e.cooldown;
            renderer.sprite = SpriteAt(at, clip, side, frame);
            renderer.sharedMaterial = at.mats[e.team & 3];
            renderer.flipX = face == 3;
            art.localPosition = new Vector3(pose.dx, FootY + pose.dy, pose.dz);
            art.localScale = new Vector3(sc * pose.sx, sc * pose.sy, sc);
        }

        // AI-302f: HUD portrait = the idle south frame 0 drawn through the seat's mask material into a small cached render texture (whole figure, aspect kept).
        static readonly Dictionary<(string, int), RenderTexture> portraits = new Dictionary<(string, int), RenderTexture>();
        public static Texture Portrait(string kind, int team)
        {
            var key = (kind, team & 3);
            if (portraits.TryGetValue(key, out var rt) && rt != null && rt.IsCreated()) return rt;
            var a = Get(kind); if (a == null) return null;
            var sp = SpriteAt(a, a.idle, 0, 0); var r = sp.textureRect;
            const int N = 64;
            rt = new RenderTexture(N, N, 0, RenderTextureFormat.ARGB32) { name = "ai302f-portrait " + kind, filterMode = FilterMode.Bilinear };
            var prev = RenderTexture.active; RenderTexture.active = rt;
            GL.Clear(false, true, new Color(0, 0, 0, 0));
            GL.PushMatrix(); GL.LoadPixelMatrix(0, N, N, 0);
            var k = Mathf.Min((N - 2f) / r.width, (N - 2f) / r.height); var w = r.width * k; var h = r.height * k;
            // GL.LoadPixelMatrix with a flipped y puts texture-up at screen-up for Graphics.DrawTexture; the source rect is normalised, origin bottom-left.
            Graphics.DrawTexture(new Rect((N - w) * .5f, (N - h) * .5f, w, h), a.colour, new Rect(r.x / a.colour.width, r.y / a.colour.height, r.width / a.colour.width, r.height / a.colour.height), 0, 0, 0, 0, Color.white, a.mats[team & 3]);
            GL.PopMatrix(); RenderTexture.active = prev;
            return portraits[key] = rt;
        }

        // Top of the tallest idle frame above the foot pivot, world units at Scale (for the hit point bar).
        public static float BarTop(string kind) { var a = Get(kind); return a == null ? 1.4f : (a.data.pivot_px[1] - a.data.clips[a.idle].frames.S[0].oy) / Ppu * ScaleFor(kind); }

        // Death ghost: the death clip on the same seat material. Returns false when the atlas is off or the unit has no state.
        public static bool TryDeath(int id, string kind, out int facing)
        {
            facing = 0;
            if (!Enabled || !units.TryGetValue(id, out var u) || u.kind != kind) return false; // only units drawn with the atlas get its death clip
            facing = u.facing;
            units.Remove(id);
            return true;
        }

        public static void PaintDeath(SpriteRenderer sr, string kind, int facing, int team, float seconds)
        {
            var a = Get(kind); var c = a.data.clips[a.death];
            sr.sprite = SpriteAt(a, a.death, facing == 1 || facing == 3 ? 1 : facing == 2 ? 2 : 0, FrameAt(c, seconds));
            sr.sharedMaterial = a.mats[team & 3];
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

using System;
using AshAndIron.Scale.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshAndIron.Scale.Render
{
    /// <summary>Instanced overlay quads per sorting band (ai-150 2.11, AI-129 bands): 9 blob shadows, 40 HP bars and battalion banners, 42 hit flashes.
    /// One quad mesh, one shader, per-instance data in an RGBA32F texture (same slot-in-matrix technique as the army). FX never touch the sim.</summary>
    public sealed class ScaleOverlayRenderer : IDisposable
    {
        public const int KindShadow = 0, KindHpBar = 1, KindBanner = 2, KindFlash = 3;
        public const int FlashCap = 48, FlashReservePerSide = 4;
        const int TexWidth = 256;

        readonly int capacity;
        readonly Mesh quad;
        readonly Material shadowMat, barMat, flashMat;
        readonly Texture2D tex;
        readonly float[] data;
        readonly Matrix4x4[] slots;
        int used;
        public int Draws, Instances, FlashDrops, FlashesShown, FlashesShownNorth, FlashesShownSouth;
        public bool ShowHpBars;

        // Flash ring (presentation only).
        const int FlashRing = 256;
        readonly float[] fX = new float[FlashRing], fZ = new float[FlashRing], fT = new float[FlashRing]; readonly byte[] fTeam = new byte[FlashRing];
        int fHead, fCount;
        public const float FlashSeconds = 0.18f;

        // Battalion aggregates (display space).
        readonly float[] bx = new float[ScaleWorld.BattalionCapacity], bz = new float[ScaleWorld.BattalionCapacity];
        readonly int[] bn = new int[ScaleWorld.BattalionCapacity];

        public ScaleOverlayRenderer(Shader shader, int capacity)
        {
            this.capacity = capacity;
            quad = new Mesh { name = "OverlayQuad" };
            quad.SetVertices(new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) });
            quad.SetUVs(0, new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) });
            quad.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            quad.bounds = new Bounds(Vector3.zero, Vector3.one * 2f);
            var rows = (capacity * 2 + TexWidth - 1) / TexWidth;
            tex = new Texture2D(TexWidth, rows, TextureFormat.RGBAFloat, false, true) { name = "ScaleOverlayData", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            data = new float[TexWidth * rows * 4];
            slots = new Matrix4x4[capacity];
            for (var i = 0; i < capacity; i++) slots[i] = Matrix4x4.Translate(new Vector3(i, 0, 0));
            shadowMat = Make(shader, "Shadow", 2600, false);   // band 9: after opaque, depth-tested, no depth write
            barMat = Make(shader, "Bars", 3040, true);         // band 40: on top
            flashMat = Make(shader, "Flash", 3042, true);      // band 42
            foreach (var m in new[] { shadowMat, barMat, flashMat }) { m.SetTexture("_OvTex", tex); m.SetVector("_OvTexSize", new Vector4(TexWidth, rows, 0, 0)); }
        }

        static Material Make(Shader s, string name, int queue, bool onTop)
        {
            var m = new Material(s) { name = "ScaleOverlay_" + name, enableInstancing = true, renderQueue = queue };
            m.SetFloat("_ZTest", onTop ? (float)CompareFunction.Always : (float)CompareFunction.LessEqual);
            return m;
        }

        public void SetTeamColours(Color north, Color south)
        {
            var arr = new Vector4[] { north.linear, south.linear };
            foreach (var m in new[] { shadowMat, barMat, flashMat }) m.SetVectorArray("_TeamColors", arr);
        }

        public void AddFlash(float x, float z, byte team, float time)
        {
            fX[fHead] = x; fZ[fHead] = z; fTeam[fHead] = team; fT[fHead] = time;
            fHead = (fHead + 1) % FlashRing; if (fCount < FlashRing) fCount++;
        }

        public void Clear() { fHead = 0; fCount = 0; FlashDrops = 0; }

        void Put(float x, float y, float z, int kind, float sx, float sy, float fill, float team)
        {
            if (used >= capacity) return;
            var t = used * 8;
            data[t] = x; data[t + 1] = y; data[t + 2] = z; data[t + 3] = kind;
            data[t + 4] = sx; data[t + 5] = sy; data[t + 6] = fill; data[t + 7] = team;
            used++;
        }

        /// <summary>Build all overlay instances for this frame from the display buffer and draw them, one call per band (split by B).</summary>
        public void Render(ScaleDisplayUnits u, ScaleWorld world, Camera cam, float time, bool shadows, float unitPx, int batch, bool hidden)
        {
            Draws = 0; Instances = 0; used = 0; FlashesShown = 0;
            if (hidden) return;
            ScaleMarkers.OverlayBuild.Begin();
            var worldBounds = new Bounds(new Vector3(24, 0, 36), new Vector3(200, 20, 200));
            // Band 9: blob shadows.
            var shadowStart = used;
            if (shadows) for (var i = 0; i < u.Count; i++) Put(u.X[i], 0.03f, u.Z[i], KindShadow, 0.62f, 0.62f, 0, u.Team[i]);
            var shadowCount = used - shadowStart;
            // Band 40: HP bars only for damaged units and only when a unit is at least 20 px tall (far-zoom rule); battalion banners at every zoom.
            var barStart = used;
            ShowHpBars = unitPx >= 20f;
            if (ShowHpBars) for (var i = 0; i < u.Count; i++) if (u.HpFrac[i] < 0.999f) Put(u.X[i], 1.25f, u.Z[i], KindHpBar, 0.55f, 0.08f, Mathf.Clamp01(u.HpFrac[i]), u.Team[i]);
            if (world != null)
            {
                for (var b = 0; b < world.BatCount; b++) { bx[b] = 0; bz[b] = 0; bn[b] = 0; }
                for (var i = 0; i < u.Count && i < world.Count; i++) { var b = world.Bat[i]; bx[b] += u.X[i]; bz[b] += u.Z[i]; bn[b]++; }
                for (var b = 0; b < world.BatCount; b++)
                {
                    if (bn[b] == 0) continue;
                    var strength = world.BCount[b] / (float)Mathf.Max(1, world.BSize[b]);
                    Put(bx[b] / bn[b], 2.1f, bz[b] / bn[b], KindBanner, 0.9f, 0.9f, strength, world.BTeam[b] + (world.BState[b] == ScaleWorld.StateRetreating ? 2 : 0));
                }
            }
            var barCount = used - barStart;
            // Band 42: hit flashes, newest first, capped at 48 with 4 slots reserved per side (AI-154 fairness slice); overflow is dropped oldest first.
            var flashStart = used;
            int shown0 = 0, shown1 = 0;
            for (var k = 0; k < fCount; k++)
            {
                var i = (fHead - 1 - k + FlashRing) % FlashRing;
                var age = time - fT[i];
                if (age < 0 || age > FlashSeconds) continue;
                var team = fTeam[i];
                var total = shown0 + shown1;
                var other = team == 0 ? shown1 : shown0;
                var reserveForOther = Mathf.Max(0, FlashReservePerSide - other);
                if (total >= FlashCap || (total >= FlashCap - reserveForOther)) { FlashDrops++; continue; }
                Put(fX[i], 0.7f, fZ[i], KindFlash, 0.5f, 0.5f, 1f - age / FlashSeconds, team);
                if (team == 0) shown0++; else shown1++;
            }
            FlashesShown = shown0 + shown1; FlashesShownNorth = shown0; FlashesShownSouth = shown1;
            var flashCount = used - flashStart;
            tex.SetPixelData(data, 0);
            tex.Apply(false, false);
            ScaleMarkers.OverlayBuild.End();
            Submit(shadowMat, shadowStart, shadowCount, batch, worldBounds);
            Submit(barMat, barStart, barCount, batch, worldBounds);
            Submit(flashMat, flashStart, flashCount, batch, worldBounds);
        }

        void Submit(Material m, int start, int count, int batch, Bounds bounds)
        {
            if (count <= 0) return;
            var rp = new RenderParams(m) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, lightProbeUsage = LightProbeUsage.Off };
            for (var s = 0; s < count; s += batch)
            {
                var n = Math.Min(batch, count - s);
                Graphics.RenderMeshInstanced(rp, quad, 0, slots, n, start + s);
                Draws++; Instances += n;
            }
        }

        public void Dispose()
        {
            UnityEngine.Object.Destroy(shadowMat); UnityEngine.Object.Destroy(barMat); UnityEngine.Object.Destroy(flashMat);
            UnityEngine.Object.Destroy(tex); UnityEngine.Object.Destroy(quad);
        }
    }
}

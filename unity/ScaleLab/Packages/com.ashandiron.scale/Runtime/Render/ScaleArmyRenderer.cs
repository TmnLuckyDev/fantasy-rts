using System;
using AshAndIron.Scale.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshAndIron.Scale.Render
{
    /// <summary>Display-side unit list (interpolated, floats only). Filled by the app each frame; the renderer, overlays and picking all read it.</summary>
    public sealed class ScaleDisplayUnits
    {
        public readonly int Capacity;
        public readonly float[] X, Z, Heading, ClipStart;
        public readonly byte[] Kind, Team, Clip;
        public readonly float[] HpFrac;
        public readonly int[] StableId;
        public int Count;

        public ScaleDisplayUnits(int capacity)
        {
            Capacity = capacity;
            X = new float[capacity]; Z = new float[capacity]; Heading = new float[capacity]; ClipStart = new float[capacity];
            Kind = new byte[capacity]; Team = new byte[capacity]; Clip = new byte[capacity]; HpFrac = new float[capacity]; StableId = new int[capacity];
        }
    }

    /// <summary>VAT army renderer (ai-150 2.10): Graphics.RenderMeshInstanced grouped by (kind, 16x16-cell chunk), CPU frustum test per chunk,
    /// per-instance data in an RGBA32F texture uploaded once per frame. No GameObject per soldier. Zero allocation per frame.</summary>
    public sealed class ScaleArmyRenderer : IDisposable
    {
        public const int ChunkCells = 16;
        public const int InstTexWidth = 256;
        public static readonly int[] Ladder = { 64, 128, 256, 511, 1023 };

        readonly ScaleVat[] vats;
        readonly Material[] materials;
        readonly int capacity, chunksX, chunksZ, chunkCount, buckets;
        readonly Matrix4x4[] slotMatrices;
        readonly Texture2D instTex;
        readonly float[] instData;
        readonly int[] bucketCount, bucketStart, bucketFill, order, unitBucket;
        readonly Plane[] planes = new Plane[6];
        readonly Bounds[] chunkBounds;
        readonly bool[] chunkVisible;
        // Corpses (presentation only): death clip plays, then the corpse fades out.
        readonly float[] cX, cZ, cH, cT; readonly byte[] cKind, cTeam; int cHead, cCount;
        public const int CorpseCapacity = 256;
        public const float CorpseSeconds = 3f;

        public int BatchSize = 1023;
        public int Draws, Instances, Visible;
        public float ModelScale = 1.25f;

        public ScaleArmyRenderer(ScaleVat[] vats, Shader shader, int unitCapacity, int mapW, int mapH)
        {
            this.vats = vats;
            capacity = unitCapacity + CorpseCapacity;
            chunksX = (mapW + ChunkCells - 1) / ChunkCells; chunksZ = (mapH + ChunkCells - 1) / ChunkCells; chunkCount = chunksX * chunksZ;
            buckets = vats.Length * chunkCount;
            slotMatrices = new Matrix4x4[capacity];
            for (var i = 0; i < capacity; i++) slotMatrices[i] = Matrix4x4.Translate(new Vector3(i, 0, 0));
            var rows = (capacity * 2 + InstTexWidth - 1) / InstTexWidth;
            instTex = new Texture2D(InstTexWidth, rows, TextureFormat.RGBAFloat, false, true) { name = "ScaleInstData", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            instData = new float[InstTexWidth * rows * 4];
            bucketCount = new int[buckets]; bucketStart = new int[buckets]; bucketFill = new int[buckets];
            order = new int[capacity]; unitBucket = new int[capacity];
            chunkBounds = new Bounds[chunkCount]; chunkVisible = new bool[chunkCount];
            var pad = 0f; foreach (var v in vats) pad = Mathf.Max(pad, v.Bounds.extents.magnitude + v.Bounds.center.magnitude);
            pad *= ModelScale;
            for (var cz = 0; cz < chunksZ; cz++)
            for (var cx = 0; cx < chunksX; cx++)
            {
                // Chunk in cells -> world AABB, enlarged by the VAT bounds of every clip so animated limbs are never culled.
                var x0 = cx * ChunkCells; var y0 = cz * ChunkCells;
                var w0 = ScaleCoords.CellToWorld(x0, y0); var w1 = ScaleCoords.CellToWorld(x0 + ChunkCells, y0 + ChunkCells);
                var b = new Bounds(); b.SetMinMax(new Vector3(Mathf.Min(w0.x, w1.x) - pad, -1f, Mathf.Min(w0.z, w1.z) - pad), new Vector3(Mathf.Max(w0.x, w1.x) + pad, 2f + pad, Mathf.Max(w0.z, w1.z) + pad));
                chunkBounds[cz * chunksX + cx] = b;
            }
            materials = new Material[vats.Length];
            for (var k = 0; k < vats.Length; k++)
            {
                materials[k] = new Material(shader) { name = "ScaleVat_" + vats[k].Name, enableInstancing = true };
                vats[k].Bind(materials[k]);
                materials[k].SetTexture("_InstTex", instTex);
                materials[k].SetVector("_InstTexSize", new Vector4(InstTexWidth, rows, 0, 0));
                materials[k].SetFloat("_Scale", ModelScale);
            }
            SetTeamColours(new Color(0.95f, 0.78f, 0.42f), new Color(0.30f, 0.36f, 0.62f));
            SetLight(new Vector3(-0.45f, 0.85f, 0.35f), 0.42f);
            cX = new float[CorpseCapacity]; cZ = new float[CorpseCapacity]; cH = new float[CorpseCapacity]; cT = new float[CorpseCapacity];
            cKind = new byte[CorpseCapacity]; cTeam = new byte[CorpseCapacity];
        }

        public Material[] Materials => materials;
        public Texture2D InstanceTexture => instTex;

        public void SetTeamColours(Color north, Color south)
        {
            var arr = new Vector4[] { north.linear, south.linear };
            foreach (var m in materials) m.SetVectorArray("_TeamColors", arr);
        }

        public void SetLight(Vector3 towardsLight, float ambient)
        {
            var d = towardsLight.normalized;
            foreach (var m in materials) m.SetVector("_LightDir", new Vector4(d.x, d.y, d.z, ambient));
        }

        public void SetLooks(bool on, Color rim, float rimStrength)
        {
            foreach (var m in materials)
            {
                if (on) m.EnableKeyword("SCALE_LOOKS"); else m.DisableKeyword("SCALE_LOOKS");
                m.SetVector("_RimColor", new Vector4(rim.r, rim.g, rim.b, rimStrength));
            }
        }

        public void AddCorpse(float x, float z, float heading, byte kind, byte team, float time)
        {
            cX[cHead] = x; cZ[cHead] = z; cH[cHead] = heading; cKind[cHead] = kind; cTeam[cHead] = team; cT[cHead] = time;
            cHead = (cHead + 1) % CorpseCapacity; if (cCount < CorpseCapacity) cCount++;
        }

        public void ClearCorpses() { cHead = 0; cCount = 0; }

        int ChunkOf(float wx, float wz)
        {
            var c = ScaleCoords.WorldToCell(new Vector3(wx, 0, wz));
            var cx = Mathf.Clamp((int)c.x / ChunkCells, 0, chunksX - 1);
            var cz = Mathf.Clamp((int)c.y / ChunkCells, 0, chunksZ - 1);
            return cz * chunksX + cx;
        }

        /// <summary>Build instance data and submit the instanced draws for this frame.</summary>
        public void Render(ScaleDisplayUnits u, Camera cam, float time, bool hidden)
        {
            Draws = 0; Instances = 0; Visible = 0;
            Shader.SetGlobalFloat("_ScaleTime", time);
            ScaleMarkers.Cull.Begin();
            GeometryUtility.CalculateFrustumPlanes(cam, planes);
            for (var c = 0; c < chunkCount; c++) chunkVisible[c] = GeometryUtility.TestPlanesAABB(planes, chunkBounds[c]);
            // Visible = alive and inside the camera frustum (point test with a small radius).
            for (var i = 0; i < u.Count; i++)
            {
                var inside = true;
                for (var p = 0; p < 6 && inside; p++)
                {
                    var n = planes[p].normal;
                    if (n.x * u.X[i] + n.y * 0.4f + n.z * u.Z[i] + planes[p].distance < -0.5f) inside = false;
                }
                if (inside) Visible++;
            }
            ScaleMarkers.Cull.End();
            if (hidden) return;

            ScaleMarkers.InstanceData.Begin();
            // Counting sort of units and corpses into (kind, chunk) buckets; slots are assigned in bucket order.
            Array.Clear(bucketCount, 0, buckets);
            var total = 0;
            for (var i = 0; i < u.Count && total < capacity; i++, total++)
            {
                var b = u.Kind[i] * chunkCount + ChunkOf(u.X[i], u.Z[i]);
                unitBucket[total] = b; bucketCount[b]++;
            }
            var corpseStart = total;
            for (var k = 0; k < cCount && total < capacity; k++, total++)
            {
                var ci = (cHead - 1 - k + CorpseCapacity) % CorpseCapacity;
                var b = cKind[ci] * chunkCount + ChunkOf(cX[ci], cZ[ci]);
                unitBucket[total] = b; bucketCount[b]++;
            }
            var run = 0;
            for (var b = 0; b < buckets; b++) { bucketStart[b] = run; bucketFill[b] = run; run += bucketCount[b]; }
            for (var e = 0; e < total; e++)
            {
                var b = unitBucket[e];
                if (!chunkVisible[b % chunkCount]) continue;
                var slot = bucketFill[b]++;
                var t = slot * 8;
                if (e < corpseStart)
                {
                    instData[t] = u.X[e]; instData[t + 1] = 0f; instData[t + 2] = u.Z[e]; instData[t + 3] = u.Heading[e];
                    instData[t + 4] = u.Clip[e]; instData[t + 5] = u.ClipStart[e]; instData[t + 6] = u.Team[e]; instData[t + 7] = 0f;
                }
                else
                {
                    var k = e - corpseStart;
                    var ci = (cHead - 1 - k + CorpseCapacity) % CorpseCapacity;
                    var age = time - cT[ci];
                    // Sink into the ground over the last second.
                    var sink = age > CorpseSeconds - 1f ? -(age - (CorpseSeconds - 1f)) * 0.5f : 0f;
                    instData[t] = cX[ci]; instData[t + 1] = sink; instData[t + 2] = cZ[ci]; instData[t + 3] = cH[ci];
                    instData[t + 4] = ScaleVat.ClipDeath; instData[t + 5] = cT[ci]; instData[t + 6] = cTeam[ci]; instData[t + 7] = 1f;
                }
            }
            instTex.SetPixelData(instData, 0);
            instTex.Apply(false, false);
            ScaleMarkers.InstanceData.End();

            ScaleMarkers.Submit.Begin();
            for (var b = 0; b < buckets; b++)
            {
                var count = bucketFill[b] - bucketStart[b];
                if (count <= 0) continue;
                var kind = b / chunkCount;
                var rp = new RenderParams(materials[kind])
                {
                    worldBounds = chunkBounds[b % chunkCount], shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false,
                    lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off, motionVectorMode = MotionVectorGenerationMode.ForceNoMotion
                };
                for (var s = 0; s < count; s += BatchSize)
                {
                    var n = Math.Min(BatchSize, count - s);
                    Graphics.RenderMeshInstanced(rp, vats[kind].Mesh, 0, slotMatrices, n, bucketStart[b] + s);
                    Draws++; Instances += n;
                }
            }
            ScaleMarkers.Submit.End();
        }

        public void ExpireCorpses(float time)
        {
            while (cCount > 0)
            {
                var oldest = (cHead - cCount + CorpseCapacity) % CorpseCapacity;
                if (time - cT[oldest] < CorpseSeconds) break;
                cCount--;
            }
        }

        public struct SelfTestResult
        {
            public int B, Largest; public bool Vtf, InstanceIdReliable; public string Detail;
        }

        /// <summary>Instance ladder self-test: draw k instances in one call into a 32x32 target, read back once, keep the largest k that draws every instance.</summary>
        public SelfTestResult RunSelfTest(Shader selfTest)
        {
            var result = new SelfTestResult { B = 0, Vtf = true, InstanceIdReliable = true };
            var mat = new Material(selfTest) { enableInstancing = true };
            mat.SetTexture("_InstTex", instTex);
            mat.SetVector("_InstTexSize", new Vector4(InstTexWidth, instTex.height, 0, 0));
            mat.SetFloat("_SelfBase", 0f);
            // Slot s holds the value s in texel 2s.x so the shader can confirm the vertex texture fetch.
            for (var s = 0; s < Math.Min(capacity, 1024); s++) instData[s * 8] = s;
            instTex.SetPixelData(instData, 0); instTex.Apply(false, false);
            var quad = new Mesh();
            quad.SetVertices(new[] { new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0), new Vector3(0, 1, 0) });
            quad.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            var rt = new RenderTexture(32, 32, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
            rt.Create();
            var read = new Texture2D(32, 32, TextureFormat.RGBA32, false, true);
            var detail = new System.Text.StringBuilder();
            foreach (var k in Ladder)
            {
                if (k > capacity) break;
                var cb = new CommandBuffer { name = "ScaleSelfTest" };
                cb.SetRenderTarget(rt);
                cb.ClearRenderTarget(false, true, Color.clear);
                cb.DrawMeshInstanced(quad, 0, mat, 0, slotMatrices, k);
                Graphics.ExecuteCommandBuffer(cb);
                cb.Release();
                var prev = RenderTexture.active;
                RenderTexture.active = rt;
                read.ReadPixels(new Rect(0, 0, 32, 32), 0, 0, false);
                read.Apply(false);
                RenderTexture.active = prev;
                var px = read.GetPixels32();
                int drawn = 0, vtf = 0, ids = 0;
                foreach (var p in px) { if (p.r > 127) drawn++; if (p.g > 127) vtf++; if (p.b > 127) ids++; }
                detail.Append(k).Append(':').Append(drawn).Append('/').Append(vtf).Append('/').Append(ids).Append(' ');
                if (drawn == k)
                {
                    result.B = k;
                    if (vtf != k) result.Vtf = false;
                    if (ids != k) result.InstanceIdReliable = false;
                }
                else break;
            }
            result.Largest = result.B;
            result.Detail = detail.ToString().Trim();
            rt.Release(); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(read); UnityEngine.Object.Destroy(quad); UnityEngine.Object.Destroy(mat);
            Array.Clear(instData, 0, instData.Length);
            if (result.B > 0) BatchSize = result.B;
            return result;
        }

        public void Dispose()
        {
            foreach (var m in materials) UnityEngine.Object.Destroy(m);
            UnityEngine.Object.Destroy(instTex);
        }
    }
}

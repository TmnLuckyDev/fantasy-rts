using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshAndIron.Scale.Render
{
    /// <summary>
    /// VAT format v1 (AI-151 S2, published for AI-152).
    /// <list type="bullet">
    /// <item>Mesh: any Unity mesh, at most 2048 vertices. TEXCOORD1.x holds the vertex index as an exact float (0..V-1); this is the texel column.
    /// COLOR.rgb is the painted albedo multiplier (white when an albedo texture carries the paint), COLOR.a is the team mask (1 = tint with team colour).
    /// TEXCOORD0 is the albedo UV.</item>
    /// <item>Position texture: RGBA32F (TextureFormat.RGBAFloat), point sampled, width V, height F (total frames of all clips).
    /// Texel (v, f) = object-space position of vertex v at frame f in model units (1 unit = 1 map cell), w = 1. Model forward is +Z, up +Y, pivot at the feet.</item>
    /// <item>Normal texture: RGBA8 (TextureFormat.RGBA32), same layout, rgb = normal * 0.5 + 0.5, a = 1.</item>
    /// <item>Clip table: rows (firstFrame, frameCount, loop 1/0, hitFrame). Fixed clip ids: 0 idle (loop), 1 run (loop), 2 attack (once, hit frame marks the strike tick),
    /// 3 death (once, holds the last frame). Sample rate 20 frames per second (one frame per sim tick); the shader lerps between adjacent frames.</item>
    /// <item>Bounds: object-space AABB over every frame of every clip, used to enlarge chunk bounds so animated limbs are never culled.</item>
    /// </list>
    /// RGBA32F rather than RGBAHalf: clip start times in the instance texture need more than 11 mantissa bits over a 3-minute run, and one format keeps one code path.
    /// </summary>
    public sealed class ScaleVat
    {
        public const int FormatVersion = 1;
        public const float SampleRate = 20f;
        public const int ClipIdle = 0, ClipRun = 1, ClipAttack = 2, ClipDeath = 3;

        public string Name;
        public Mesh Mesh;
        public Texture2D Positions, Normals;
        public Vector4[] Clips;      // firstFrame, frameCount, loop, hitFrame
        public Bounds Bounds;
        public int VertexCount, FrameCount, Triangles;

        public void Bind(Material m)
        {
            m.SetTexture("_PosTex", Positions);
            m.SetTexture("_NrmTex", Normals);
            m.SetVector("_VatInfo", new Vector4(VertexCount, FrameCount, SampleRate, 0));
            m.SetVectorArray("_Clips", Clips);
        }
    }

    /// <summary>A rigid part of a procedural rig: geometry in part space, pivot in model space.</summary>
    public sealed class RigPart
    {
        public string Name;
        public Vector3 Pivot;
        public int Parent = -1;
        public readonly List<Vector3> Verts = new();
        public readonly List<Vector3> Normals = new();
        public readonly List<Color> Colors = new();
        public readonly List<int> Tris = new();

        /// <summary>Axis-aligned box centred at c (part space) with size s. Flat-shaded.</summary>
        public RigPart Box(Vector3 c, Vector3 s, Color col, float taper = 1f)
        {
            var h = s * 0.5f;
            Vector3[] n = { Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back };
            foreach (var f in n)
            {
                var u = Mathf.Abs(f.y) > 0.5f ? Vector3.right : Vector3.up;
                var v = Vector3.Cross(f, u);
                var b = Verts.Count;
                for (var k = 0; k < 4; k++)
                {
                    var su = (k == 0 || k == 3) ? -1f : 1f;
                    var sv = (k < 2) ? -1f : 1f;
                    var p = Vector3.Scale(f + u * su + v * sv, h);
                    if (p.y > 0) { p.x *= taper; p.z *= taper; }
                    Verts.Add(c + p); Normals.Add(f); Colors.Add(col);
                }
                // Clockwise as seen from outside (Unity front face).
                Tris.Add(b); Tris.Add(b + 1); Tris.Add(b + 2); Tris.Add(b); Tris.Add(b + 2); Tris.Add(b + 3);
            }
            return this;
        }
    }

    /// <summary>Clip pose function: frame index within the clip -> local rotation (and optional offset) per part.</summary>
    public delegate void PoseFn(int clip, int frame, int frames, Quaternion[] rot, Vector3[] offset);

    public static class ScaleVatBaker
    {
        /// <summary>Bake a rigid-part rig into the VAT format. Deterministic: same rig and clips give the same bytes.</summary>
        public static ScaleVat Bake(string name, List<RigPart> parts, (int frames, bool loop, int hit)[] clips, PoseFn pose)
        {
            var verts = new List<Vector3>(); var normals = new List<Vector3>(); var colors = new List<Color>(); var tris = new List<int>(); var partOf = new List<int>();
            for (var p = 0; p < parts.Count; p++)
            {
                var b = verts.Count;
                for (var i = 0; i < parts[p].Verts.Count; i++) { verts.Add(parts[p].Verts[i]); normals.Add(parts[p].Normals[i]); colors.Add(parts[p].Colors[i]); partOf.Add(p); }
                foreach (var t in parts[p].Tris) tris.Add(b + t);
            }
            var v = verts.Count;
            if (v > 2048) throw new ArgumentException("VAT v1 supports at most 2048 vertices.");
            var total = 0; foreach (var c in clips) total += c.frames;
            var pos = new Color[v * total]; var nrm = new Color32[v * total];
            var table = new Vector4[8];
            var rot = new Quaternion[parts.Count]; var off = new Vector3[parts.Count]; var world = new Matrix4x4[parts.Count];
            var bmin = Vector3.positiveInfinity; var bmax = Vector3.negativeInfinity;
            var row = 0;
            for (var ci = 0; ci < clips.Length; ci++)
            {
                table[ci] = new Vector4(row, clips[ci].frames, clips[ci].loop ? 1 : 0, clips[ci].hit);
                for (var f = 0; f < clips[ci].frames; f++, row++)
                {
                    for (var p = 0; p < parts.Count; p++) { rot[p] = Quaternion.identity; off[p] = Vector3.zero; }
                    pose(ci, f, clips[ci].frames, rot, off);
                    for (var p = 0; p < parts.Count; p++)
                    {
                        var local = Matrix4x4.TRS(parts[p].Pivot + off[p], rot[p], Vector3.one);
                        if (parts[p].Parent >= 0) local = world[parts[p].Parent] * Matrix4x4.Translate(-parts[parts[p].Parent].Pivot) * local;
                        world[p] = local;
                    }
                    for (var i = 0; i < v; i++)
                    {
                        var m = world[partOf[i]];
                        var wp = m.MultiplyPoint3x4(verts[i]);
                        var wn = m.MultiplyVector(normals[i]).normalized;
                        pos[row * v + i] = new Color(wp.x, wp.y, wp.z, 1f);
                        nrm[row * v + i] = new Color32((byte)Mathf.RoundToInt((wn.x * 0.5f + 0.5f) * 255f), (byte)Mathf.RoundToInt((wn.y * 0.5f + 0.5f) * 255f), (byte)Mathf.RoundToInt((wn.z * 0.5f + 0.5f) * 255f), 255);
                        bmin = Vector3.Min(bmin, wp); bmax = Vector3.Max(bmax, wp);
                    }
                }
            }
            var posTex = new Texture2D(v, total, TextureFormat.RGBAFloat, false, true) { name = name + "_VatPos", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            posTex.SetPixels(pos); posTex.Apply(false, false);
            var nrmTex = new Texture2D(v, total, TextureFormat.RGBA32, false, true) { name = name + "_VatNrm", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            nrmTex.SetPixels32(nrm); nrmTex.Apply(false, false);

            // Mesh: rest pose (frame 0 of idle) so editor previews look right; uv1.x = vertex index = texel column.
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt16 };
            var rest = new Vector3[v]; var uv1 = new Vector2[v];
            for (var i = 0; i < v; i++) { var c = pos[i]; rest[i] = new Vector3(c.r, c.g, c.b); uv1[i] = new Vector2(i, 0); }
            mesh.SetVertices(rest); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetUVs(1, uv1); mesh.SetTriangles(tris, 0);
            var bounds = new Bounds((bmin + bmax) * 0.5f, bmax - bmin + Vector3.one * 0.05f);
            mesh.bounds = bounds;
            mesh.UploadMeshData(false);
            return new ScaleVat { Name = name, Mesh = mesh, Positions = posTex, Normals = nrmTex, Clips = table, Bounds = bounds, VertexCount = v, FrameCount = total, Triangles = tris.Count / 3 };
        }
    }
}

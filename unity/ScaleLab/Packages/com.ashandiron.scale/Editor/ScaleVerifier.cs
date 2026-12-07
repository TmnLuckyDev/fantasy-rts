using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Scale.Render;
using UnityEngine;

namespace AshAndIron.Scale.Editor
{
    /// <summary>AI-151 lab verifier. Batch: -executeMethod AshAndIron.Scale.Editor.ScaleVerifier.Run
    /// Prints one marker line AI151_SCALELAB_SUCCEEDED key=1 ... when every key passes, otherwise AI151_SCALELAB_FAILED with the failing keys.</summary>
    public static partial class ScaleVerifier
    {
        static readonly List<(string key, bool ok, string detail)> results = new();

        static void Check(string key, bool ok, string detail = "")
        {
            results.Add((key, ok, detail));
            Debug.Log($"AI151_KEY {key}={(ok ? 1 : 0)} {detail}");
        }

        public static void Run()
        {
            results.Clear();
            Guard("vat", VerifyVat);
            RunSimKeys();
            var sb = new StringBuilder();
            var failed = new StringBuilder();
            foreach (var r in results)
            {
                sb.Append(' ').Append(r.key).Append('=').Append(r.ok ? 1 : 0);
                if (!r.ok) failed.Append(' ').Append(r.key).Append(" (").Append(r.detail).Append(')');
            }
            if (failed.Length == 0) Debug.Log("AI151_SCALELAB_SUCCEEDED" + sb);
            else
            {
                Debug.LogError("AI151_SCALELAB_FAILED" + failed);
                if (Application.isBatchMode) EditorApplicationExit(1);
            }
        }

        static void EditorApplicationExit(int code) => UnityEditor.EditorApplication.Exit(code);

        static void Guard(string name, Action a)
        {
            try { a(); }
            catch (Exception e) { Check("exception_" + name, false, e.GetType().Name + ": " + e.Message); Debug.LogException(e); }
        }

        static partial void RunSimKeysImpl();
        static void RunSimKeys() => RunSimKeysImpl();

        /// <summary>scale_vat_vertex_texel_map_stable: uv1.x is the vertex index for every vertex, two bakes give identical textures,
        /// the mesh rest pose equals texel row 0, and the clip table covers the texture height.</summary>
        static void VerifyVat()
        {
            var ok = true; var detail = "";
            for (var kind = 0; kind < 2; kind++)
            {
                var a = ScalePlaceholderSoldier.Bake(kind);
                var b = ScalePlaceholderSoldier.Bake(kind);
                var uv = new List<Vector2>(); a.Mesh.GetUVs(1, uv);
                for (var i = 0; i < uv.Count; i++) if (Math.Abs(uv[i].x - i) > 0.0001f) { ok = false; detail += $"k{kind} uv1[{i}]={uv[i].x};"; break; }
                var pa = a.Positions.GetPixels(); var pb = b.Positions.GetPixels();
                if (pa.Length != pb.Length) { ok = false; detail += "size;"; }
                else for (var i = 0; i < pa.Length; i++) if (pa[i] != pb[i]) { ok = false; detail += $"k{kind} texel {i} differs;"; break; }
                var verts = new List<Vector3>(); a.Mesh.GetVertices(verts);
                for (var i = 0; i < verts.Count; i++)
                    if ((verts[i] - new Vector3(pa[i].r, pa[i].g, pa[i].b)).sqrMagnitude > 1e-8f) { ok = false; detail += $"k{kind} rest {i};"; break; }
                var last = a.Clips[3];
                if ((int)(last.x + last.y) != a.FrameCount || a.Positions.width != a.VertexCount || a.Positions.height != a.FrameCount) { ok = false; detail += "clip table;"; }
                detail += $"k{kind} v={a.VertexCount} tris={a.Triangles} frames={a.FrameCount};";
                UnityEngine.Object.DestroyImmediate(a.Mesh); UnityEngine.Object.DestroyImmediate(b.Mesh);
                UnityEngine.Object.DestroyImmediate(a.Positions); UnityEngine.Object.DestroyImmediate(b.Positions);
                UnityEngine.Object.DestroyImmediate(a.Normals); UnityEngine.Object.DestroyImmediate(b.Normals);
            }
            Check("scale_vat_vertex_texel_map_stable", ok, detail);
        }
    }
}

using System.Collections.Generic;
using AshAndIron.Scale.Sim;
using UnityEngine;
using UnityEngine.Rendering;

namespace AshAndIron.Scale.Render
{
    /// <summary>Procedural terrain for a lab map. Per-cell quads with height steps and side walls.
    /// Vertex colour = painted base tint with baked AO; uv0 = world XZ (for splat noise); uv1 = splat weights (grass, dirt/road, rock, water).</summary>
    public static class ScaleTerrainMesh
    {
        public static float HeightOf(byte t) => t switch
        {
            ScaleMap.Water => -0.35f,
            ScaleMap.Rock => 0.9f,
            ScaleMap.Forest => 0.25f,
            ScaleMap.Bridge => 0.05f,
            _ => 0f
        };

        static Color BaseColour(byte t, int x, int y)
        {
            var n = Hash01(x, y) * 0.08f - 0.04f;
            Color c = t switch
            {
                ScaleMap.Road => new Color(0.55f, 0.45f, 0.32f),
                ScaleMap.Forest => new Color(0.16f, 0.30f, 0.14f),
                ScaleMap.Water => new Color(0.16f, 0.33f, 0.42f),
                ScaleMap.Rock => new Color(0.46f, 0.43f, 0.40f),
                ScaleMap.Bridge => new Color(0.50f, 0.36f, 0.22f),
                _ => new Color(0.36f, 0.50f, 0.24f)
            };
            return new Color(c.r + n, c.g + n, c.b + n * 0.5f, 1f);
        }

        static Vector4 CornerSplat(ScaleMap map, int cx, int cy, float h)
        {
            var sum = Vector4.zero; var n = 0;
            for (var dy = -1; dy <= 0; dy++)
            for (var dx = -1; dx <= 0; dx++)
            {
                int x = cx + dx, y = cy + dy;
                if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) continue;
                var t = map.Tiles[map.Index(x, y)];
                if (Mathf.Abs(HeightOf(t) - h) > 0.01f) continue;
                sum += Splat(t); n++;
            }
            return n > 0 ? sum / n : new Vector4(1, 0, 0, 0);
        }

        static Vector4 Splat(byte t) => t switch
        {
            ScaleMap.Road => new Vector4(0, 1, 0, 0),
            ScaleMap.Bridge => new Vector4(0, 1, 0, 0),
            ScaleMap.Rock => new Vector4(0, 0, 1, 0),
            ScaleMap.Water => new Vector4(0, 0, 0, 1),
            ScaleMap.Forest => new Vector4(0.6f, 0.4f, 0, 0),
            _ => new Vector4(1, 0, 0, 0)
        };

        public static float Hash01(int x, int y)
        {
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        public static Mesh Build(ScaleMap map)
        {
            ScaleCoords.MapHeight = map.Height;
            var verts = new List<Vector3>(); var cols = new List<Color>(); var uv0 = new List<Vector2>(); var uv1 = new List<Vector4>(); var tris = new List<int>();
            for (var y = 0; y < map.Height; y++)
            for (var x = 0; x < map.Width; x++)
            {
                var t = map.Tiles[map.Index(x, y)];
                var h = HeightOf(t);
                var c = BaseColour(t, x, y);
                // Baked AO: darken cells next to higher neighbours (cliffs, ridge, forest edge), lighten next to water (wet edge reads darker).
                var ao = 1f;
                for (var d = 0; d < 4; d++)
                {
                    int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= map.Width || ny >= map.Height) continue;
                    var nh = HeightOf(map.Tiles[map.Index(nx, ny)]);
                    if (nh > h + 0.1f) ao -= 0.12f;
                    if (map.Tiles[map.Index(nx, ny)] == ScaleMap.Water && t != ScaleMap.Water) ao -= 0.06f;
                }
                c *= ao; c.a = ao;
                Quad(verts, cols, uv0, uv1, tris, CellToWorld(x, y, h), CellToWorld(x + 1, y, h), CellToWorld(x + 1, y + 1, h), CellToWorld(x, y + 1, h), c, Splat(t));
                // S5 splat: corner weights averaged over neighbouring cells at the same height, so grass, road and bridge blend instead of stepping per cell.
                var q = uv1.Count - 4;
                uv1[q] = CornerSplat(map, x, y, h); uv1[q + 1] = CornerSplat(map, x + 1, y, h); uv1[q + 2] = CornerSplat(map, x + 1, y + 1, h); uv1[q + 3] = CornerSplat(map, x, y + 1, h);
                // Side walls where this cell is higher than a neighbour.
                for (var d = 0; d < 4; d++)
                {
                    int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    var nh = nx < 0 || ny < 0 || nx >= map.Width || ny >= map.Height ? -0.6f : HeightOf(map.Tiles[map.Index(nx, ny)]);
                    if (nh >= h) continue;
                    var wc = c * 0.62f; wc.a = ao * 0.7f;
                    Vector3 a, b;
                    switch (d)
                    {
                        case 0: a = CellToWorld(x + 1, y + 1, 0); b = CellToWorld(x + 1, y, 0); break;
                        case 1: a = CellToWorld(x, y, 0); b = CellToWorld(x, y + 1, 0); break;
                        case 2: a = CellToWorld(x, y + 1, 0); b = CellToWorld(x + 1, y + 1, 0); break;
                        default: a = CellToWorld(x + 1, y, 0); b = CellToWorld(x, y, 0); break;
                    }
                    Quad(verts, cols, uv0, uv1, tris, new Vector3(a.x, h, a.z), new Vector3(b.x, h, b.z), new Vector3(b.x, nh, b.z), new Vector3(a.x, nh, a.z), wc, Splat(t));
                }
            }
            var mesh = new Mesh { name = "ScaleTerrain", indexFormat = verts.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(verts); mesh.SetColors(cols); mesh.SetUVs(0, uv0); mesh.SetUVs(1, uv1); mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        static Vector3 CellToWorld(float x, float y, float h) => ScaleCoords.CellToWorld(x, y, h);

        static void Quad(List<Vector3> v, List<Color> c, List<Vector2> u0, List<Vector4> u1, List<int> t, Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Color col, Vector4 splat)
        {
            var i = v.Count;
            v.Add(a); v.Add(b); v.Add(cc); v.Add(d);
            for (var k = 0; k < 4; k++) { c.Add(col); u1.Add(splat); }
            u0.Add(new Vector2(a.x, a.z)); u0.Add(new Vector2(b.x, b.z)); u0.Add(new Vector2(cc.x, cc.z)); u0.Add(new Vector2(d.x, d.z));
            // Clockwise from above for tops; the terrain shader uses Cull Off so walls need no winding care.
            t.Add(i); t.Add(i + 1); t.Add(i + 2); t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }
    }
}

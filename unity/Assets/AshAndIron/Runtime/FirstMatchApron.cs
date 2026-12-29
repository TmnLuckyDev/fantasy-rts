using UnityEngine;

namespace AshAndIron.Game
{
    // AI-513: the camera may look past the map edge (a town in a corner), and a flat dark strip showed there. The ground and fog planes now reach
    // Cells further: the same texture mirrored at each edge, so no new picture, object or draw call. The ground past the edge is a little shaded.
    // Mirrored from inside the map, it can show nothing the fog does not show there. Drawing only.
    public static class FirstMatchApron
    {
        public const float Cells = 14f, Band = .6f, Shade = .66f; // how far past the edge, over how many cells the shade comes in, and how light it stays

        // The unit quad of the map plane (-.5 to .5), grown by Cells on every side; uv inside is that of Unity's quad.
        public static Mesh Mesh(int cols, int rows, float shade)
        {
            float[] x = Lines(cols), y = Lines(rows);
            int n = x.Length;
            var points = new Vector3[n * n]; var uv = new Vector2[n * n]; var colours = new Color[n * n]; var indices = new int[(n - 1) * (n - 1) * 6];
            for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
            {
                var v = j * n + i;
                points[v] = new Vector3(x[i], y[j], 0f);
                uv[v] = new Vector2(Mirror(x[i] + .5f), Mirror(y[j] + .5f));
                var past = Mathf.Max((Mathf.Abs(x[i]) - .5f) * cols, (Mathf.Abs(y[j]) - .5f) * rows);
                var light = Mathf.Lerp(1f, shade, past / Band);
                colours[v] = new Color(light, light, light, 1f);
            }
            var at = 0;
            for (var j = 0; j < n - 1; j++)
            for (var i = 0; i < n - 1; i++)
            {
                var v = j * n + i;
                indices[at++] = v; indices[at++] = v + n; indices[at++] = v + n + 1;
                indices[at++] = v; indices[at++] = v + n + 1; indices[at++] = v + 1;
            }
            var mesh = new Mesh { name = "map and apron", vertices = points, uv = uv, colors = colours, triangles = indices };
            mesh.RecalculateBounds();
            return mesh;
        }

        static float[] Lines(int count)
        {
            float far = .5f + Mathf.Min(Cells, count) / count, near = .5f + Band / count;
            return new[] { -far, -near, -.5f, .5f, near, far };
        }

        static float Mirror(float u) => u < 0f ? -u : u > 1f ? 2f - u : u;
    }
}

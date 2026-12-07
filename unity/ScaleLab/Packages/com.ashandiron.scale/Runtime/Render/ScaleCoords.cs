using UnityEngine;

namespace AshAndIron.Scale.Render
{
    /// <summary>Sim milli-cells to world units. 1 cell = 1 world unit. Map row 0 (north) is at the far end (+Z), so north is up on screen.</summary>
    public static class ScaleCoords
    {
        public static int MapHeight = 72;

        public static Vector3 CellToWorld(float cx, float cy, float y = 0f) => new(cx, y, MapHeight - cy);
        public static Vector3 MilliToWorld(float mx, float my, float y = 0f) => new(mx * 0.001f, y, MapHeight - my * 0.001f);
        public static Vector2 WorldToCell(Vector3 w) => new(w.x, MapHeight - w.z);
    }
}

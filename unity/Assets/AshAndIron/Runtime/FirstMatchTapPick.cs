using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-308: the pure tie-break of the tap pick, shared by the runtime and the fixture. Presentation/input only; no rules, no writes.
    public struct TapBody { public int id, order; public Rect rect; public float feetY; public Vector2 feetScreen; public bool painted; }

    public static class FirstMatchTapPick
    {
        public const float FootRadiusCells = 1.6f;

        // The painted body under the finger: highest sorting order, then the front-most foot (smallest y), then the nearest foot on screen. -1 = none.
        public static int Body(IList<TapBody> bodies, Vector2 screen)
        {
            int best = -1, bo = int.MinValue; float by = 0, bn = 0;
            for (var i = 0; i < bodies.Count; i++)
            {
                var b = bodies[i];
                if (!b.painted || !b.rect.Contains(screen)) continue;
                float n = Vector2.Distance(b.feetScreen, screen);
                if (best < 0 || b.order > bo || (b.order == bo && (b.feetY < by - .001f || (Mathf.Abs(b.feetY - by) <= .001f && n < bn)))) { best = b.id; bo = b.order; by = b.feetY; bn = n; }
            }
            return best;
        }

        // The old pick: the feet nearest the rounded ground cell, strictly inside the radius. -1 = none.
        public static int Feet(IList<int> ids, IList<Vector2> feet, int cellX, int cellY)
        {
            int best = -1; float d = FootRadiusCells;
            for (var i = 0; i < ids.Count; i++) { float n = Vector2.Distance(feet[i], new Vector2(cellX, cellY)); if (n < d) { best = ids[i]; d = n; } }
            return best;
        }
    }
}

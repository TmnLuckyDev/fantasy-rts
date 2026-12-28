using System.Collections.Generic;
using UnityEngine;
using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-308: the pure tie-break of the tap pick, shared by the runtime and the fixture. Presentation/input only; no rules, no writes.
    public struct TapBody { public int id, order; public Rect rect; public float feetY; public Vector2 feetScreen; public bool painted, opaque; }

    public static class FirstMatchTapPick
    {
        public const float FootRadiusCells = 1.6f;

        // The painted body under the finger: highest sorting order, then the front-most foot (smallest y), then the nearest foot on screen. -1 = none.
        public static int Body(IList<TapBody> bodies, Vector2 screen) => Body(bodies, screen, false);

        static int Body(IList<TapBody> bodies, Vector2 screen, bool opaqueOnly)
        {
            int best = -1, bo = int.MinValue; float by = 0, bn = 0;
            for (var i = 0; i < bodies.Count; i++)
            {
                var b = bodies[i];
                if (!b.painted || (opaqueOnly && !b.opaque) || !b.rect.Contains(screen)) continue;
                float n = Vector2.Distance(b.feetScreen, screen);
                if (best < 0 || b.order > bo || (b.order == bo && (b.feetY < by - .001f || (Mathf.Abs(b.feetY - by) <= .001f && n < bn)))) { best = b.id; bo = b.order; by = b.feetY; bn = n; }
            }
            return best;
        }

        // AI-478: the depth a painted body is drawn at: with the foot-pivot y-sort that is the sprite's own z, recoil, crowd spread and a raised hero included.
        public static float Depth(SpriteRenderer r, float feetY) => r.spriteSortPoint == SpriteSortPoint.Pivot ? r.transform.position.z : feetY;

        // AI-411: a unit pick. A visible pixel under the finger counts first (front-most, as drawn); with none, the body whose centre is nearest.
        public static int Unit(IList<TapBody> bodies, Vector2 screen)
        {
            for (int i = 0; i < bodies.Count; i++)
                if (bodies[i].opaque) return Body(bodies, screen, true);
            int best = -1; float d = float.MaxValue;
            for (int i = 0; i < bodies.Count; i++)
            {
                var b = bodies[i];
                if (!b.painted || !b.rect.Contains(screen)) continue;
                float n = Vector2.Distance(b.rect.center, screen);
                if (n < d) { best = b.id; d = n; }
            }
            return best;
        }

        // AI-411: the screen rect a billboard sprite's frame is drawn in, the one place for it. Renderer.bounds is a world box: on the tilted camera its
        // screen height is about half of the drawing.
        public static Rect DrawnRect(Camera camera, SpriteRenderer r)
        {
            var b = r.sprite.bounds; float x0 = b.min.x, x1 = b.max.x;
            if (r.flipX) { x0 = -b.max.x; x1 = -b.min.x; }
            var p = (Vector2)camera.WorldToScreenPoint(r.transform.TransformPoint(new Vector3(x0, b.min.y, 0)));
            var q = (Vector2)camera.WorldToScreenPoint(r.transform.TransformPoint(new Vector3(x1, b.max.y, 0)));
            return Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y), Mathf.Max(p.x, q.x), Mathf.Max(p.y, q.y));
        }

        // AI-477: a painted sword, spear or bow soldier is his body and shield; the weapon reaches far outside it. finger (the body rect of a tap) is made
        // from the body box of the drawn frame, as BoundsRect makes it from the whole frame, so the air round a weapon is not the soldier; body is that box
        // on screen. Visible pixels count as before, except a spear over its owner's head (the caller), which gives way to a body. Others: false.
        public static bool Troop(Camera camera, SpriteRenderer r, string kind, ref Rect finger, out Rect body)
        {
            body = default; var role = FirstMatchRaces.RoleOf(kind);
            if ((role != Role.Blade && role != Role.Polearm && role != Role.Ranged) || !FirstMatchAtlasArt.BodyBox(r.sprite, out var b)) return false;
            float x0 = r.flipX ? -b.xMax : b.xMin, x1 = r.flipX ? -b.xMin : b.xMax; var t = r.transform; var size = t.lossyScale;
            var centre = t.TransformPoint(new Vector3((x0 + x1) * .5f, b.center.y, 0)); var right = camera.transform.right * ((x1 - x0) * .5f * size.x);
            var up = camera.transform.up * (b.height * .5f * size.y * Mathf.Abs(camera.transform.up.y));
            var p = (Vector2)camera.WorldToScreenPoint(centre - right - up); var q = (Vector2)camera.WorldToScreenPoint(centre + right + up);
            finger = Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y), Mathf.Max(p.x, q.x), Mathf.Max(p.y, q.y));
            p = camera.WorldToScreenPoint(t.TransformPoint(new Vector3(x0, b.yMin, 0))); q = camera.WorldToScreenPoint(t.TransformPoint(new Vector3(x1, b.yMax, 0)));
            body = Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y), Mathf.Max(p.x, q.x), Mathf.Max(p.y, q.y));
            return true;
        }

        // AI-469: the rect scaled about a screen point (the sprite's foot pivot).
        public static Rect Grow(Rect r, Vector2 about, float by) => Rect.MinMaxRect(about.x + (r.xMin - about.x) * by, about.y + (r.yMin - about.y) * by, about.x + (r.xMax - about.x) * by, about.y + (r.yMax - about.y) * by);

        // The old body rect (the world box seen from the camera): still the finger-sized target around a unit and part of a building's hit area.
        public static Rect BoundsRect(Camera camera, SpriteRenderer sr)
        {
            var b = sr.bounds; var r = camera.transform.right * b.extents.x; var up = camera.transform.up * b.extents.y;
            var p = (Vector2)camera.WorldToScreenPoint(b.center - r - up); var q = (Vector2)camera.WorldToScreenPoint(b.center + r + up);
            return Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y), Mathf.Max(p.x, q.x), Mathf.Max(p.y, q.y));
        }

        // AI-371: a building is hit by its drawn sprite bounds joined with its footprint rectangle (screen rects), not a circle at the anchor.
        public static float FootHalf(string kind) => FirstMatchRaces.Of(kind).Role == Role.Headquarters ? 2.2f : 1.5f;
        public static Rect Join(Rect a, Rect b) => Rect.MinMaxRect(Mathf.Min(a.xMin, b.xMin), Mathf.Min(a.yMin, b.yMin), Mathf.Max(a.xMax, b.xMax), Mathf.Max(a.yMax, b.yMax));
        // Only selecting, Repair and Attack take a building tap; Move, Advance, Board, Unload and Rally keep the tapped ground cell.
        public static bool SnapsTo(string arm) => arm.Length == 0 || arm == FirstMatchCommandCard.ArmAttack || arm == FirstMatchCommandCard.ArmRepair;

        // The old pick: the feet nearest the rounded ground cell, strictly inside the radius. -1 = none.
        public static int Feet(IList<int> ids, IList<Vector2> feet, int cellX, int cellY)
        {
            int best = -1; float d = FootRadiusCells;
            for (var i = 0; i < ids.Count; i++) { float n = Vector2.Distance(feet[i], new Vector2(cellX, cellY)); if (n < d) { best = ids[i]; d = n; } }
            return best;
        }
    }
}

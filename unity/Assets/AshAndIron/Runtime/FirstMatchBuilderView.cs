using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-410: the painted y-sort puts a worker who stands north of its site, or in the same row, under the wide building it hammers on.
    // A building or repairing worker at its own site is therefore given a sort depth just in front of that site. The move is along the view
    // direction of the orthographic camera, so the drawn spot, the taps and the simulation cell stay where they are, and only that one building
    // (plus what stands behind it) is passed: a building nearer the camera still covers the worker. Painted art only; presentation only.
    public sealed class FirstMatchBuilderView
    {
        public const float InFront = .02f, ArriveSlack = .75f;
        public const float BarFill = .085f, BarFrame = .028f, SwingClear = .65f; // construction bar of a painted building; SwingClear = the raised hammer over the idle head
        public static bool Off; // fixtures measure the covered state with it

        struct Saved { public Transform t; public Vector3 local; public SpriteRenderer r; public int order; public SpriteSortPoint point; }
        readonly Dictionary<int, List<Saved>> moved = new Dictionary<int, List<Saved>>();
        readonly Dictionary<int, float> depths = new Dictionary<int, float>();
        readonly Stack<List<Saved>> pool = new Stack<List<Saved>>();

        // The sort depth (world z) of a unit: the lifted one for a working builder, else `fallback` (its feet).
        public float Depth(int id, float fallback) => depths.TryGetValue(id, out var z) ? z : fallback;

        // The own site a worker builds or repairs, once it stands at it; null otherwise.
        public static MatchUnit Site(MatchState state, MatchUnit worker, Vector2 feet)
        {
            bool build = worker.order == "Build", repair = worker.order == FirstMatchSimulation.RepairOrder;
            if (state == null || worker.work <= 0 || !(build || repair)) return null;
            var site = state.buildings.Find(b => b.id == worker.work && b.team == worker.team && b.hp > 0);
            if (site == null && repair) site = state.units.Find(u => u.id == worker.work && u.team == worker.team && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));
            if (site == null) return null;
            float reach = build ? 1f : FirstMatchSimulation.IsHeadquarters(site) ? 2f : 1.415f; // the rules' build and repair reach, in cells
            return (feet - new Vector2(site.x, site.y)).magnitude <= reach + ArriveSlack ? site : null;
        }

        // Undo the last frame's move; called before the view is posed again.
        public void Restore(int id)
        {
            depths.Remove(id);
            if (!moved.TryGetValue(id, out var list)) return;
            foreach (var s in list)
            {
                if (s.t == null) continue;
                s.t.localPosition = s.local;
                if (s.r != null) { s.r.sortingOrder = s.order; s.r.spriteSortPoint = s.point; }
            }
            moved.Remove(id); list.Clear(); pool.Push(list);
        }

        public void Clear() { moved.Clear(); depths.Clear(); }

        // The body (its tool, load and silhouette are children) and, under it, the contact shadow, the selection ring and the boot cue.
        public void Lift(int id, Camera camera, Transform view, Transform art, int siteY)
        {
            if (Off) return;
            // Behind or level with the site: just in front of it (two workers at one site keep their own order). Already nearer: the body stays,
            // only what lies under it has to pass the site.
            float z = art.position.z, front = Mathf.Min(z, siteY - InFront + Mathf.Clamp(z - siteY, 0f, 8f) * .001f);
            if (!moved.TryGetValue(id, out var list)) moved[id] = list = pool.Count > 0 ? pool.Pop() : new List<Saved>();
            depths[id] = front;
            list.Add(new Saved { t = art, local = art.localPosition });
            art.position = ToDepth(camera, art.position, front);
            var ring = view.Find("selection ring");
            if (ring != null) foreach (Transform half in ring) Under(list, camera, half, front + .003f);
            Under(list, camera, view.Find("selection cue"), front + .002f);
            Under(list, camera, view.Find("contact shadow"), front + .004f);
        }

        static void Under(List<Saved> list, Camera camera, Transform t, float z)
        {
            if (t == null) return;
            var r = t.GetComponent<SpriteRenderer>(); if (r == null) return;
            list.Add(new Saved { t = t, local = t.localPosition, r = r, order = r.sortingOrder, point = r.spriteSortPoint });
            t.position = ToDepth(camera, t.position, z);
            r.sortingOrder = FirstMatchEnvArt.YOrder; r.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        public bool Lifted(int id) => depths.ContainsKey(id);

        // The screen rect of a billboard sprite's frame. (Renderer.bounds is a world box: on the tilted camera its height is only a third of the drawing.)
        public static Rect ScreenRect(Camera camera, SpriteRenderer r)
        {
            var b = r.sprite.bounds; float x0 = b.min.x, x1 = b.max.x;
            if (r.flipX) { x0 = -b.max.x; x1 = -b.min.x; }
            var p = (Vector2)camera.WorldToScreenPoint(r.transform.TransformPoint(new Vector3(x0, b.min.y, 0)));
            var q = (Vector2)camera.WorldToScreenPoint(r.transform.TransformPoint(new Vector3(x1, b.max.y, 0)));
            return Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y), Mathf.Max(p.x, q.x), Mathf.Max(p.y, q.y));
        }

        // The point on the same view ray at world depth z: it projects to the same pixel.
        public static Vector3 ToDepth(Camera camera, Vector3 point, float z) { var f = camera.transform.forward; return point + f * ((z - point.z) / f.z); }
    }
}

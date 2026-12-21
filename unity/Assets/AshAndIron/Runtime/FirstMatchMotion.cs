using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    /// <summary>
    /// Presentation-only interpolation for fixed-tick entity positions. Logical cell
    /// coordinates remain authoritative and are never written by this class.
    /// </summary>
    public sealed class FirstMatchMotion
    {
        sealed class Track
        {
            public Vector2 rendered;
            public bool visible;
            public Vector2 spread, spreadGoal; public bool still;
            public Vector2 offset, desired; // AI-311: decaying pop smoothing, presentation only
        }

        const float PopCells = .7f, SnapCells = 3f, EaseSeconds = .08f;
        readonly Dictionary<int, Track> tracks = new Dictionary<int, Track>();

        public Vector2 Sample(int entityId, Vector2 logicalPosition, Vector2 nextPosition, float stepProgress, bool visible, bool advance)
        {
            var desired = Vector2.Lerp(logicalPosition, nextPosition, Mathf.Clamp01(stepProgress));
            if (!tracks.TryGetValue(entityId, out var track))
            {
                track = new Track { rendered = desired, desired = desired, visible = visible };
                tracks.Add(entityId, track);
                return desired;
            }

            // Hidden actors follow their authoritative location without producing a
            // hidden transition. Reappearing actors snap once, so old last-seen
            // positions cannot create a stale or fog-visible ghost trail.
            if (!visible)
            {
                Snap(track, desired, false);
                return desired;
            }
            if (!track.visible)
            {
                Snap(track, desired, true);
                return desired;
            }

            if (advance)
            {
                // AI-311: when the step destination changes mid-step (chase target moved, blocker left the next cell) the desired point jumps by up to a cell.
                // A jump above PopCells is absorbed into an offset that decays in about EaseSeconds; an ordinary frame step is never that big.
                var jump = track.desired - desired; // how far the target point moved between two frames
                if (jump.sqrMagnitude >= SnapCells * SnapCells) track.offset = Vector2.zero;
                else if (jump.sqrMagnitude > PopCells * PopCells) track.offset += jump;
                else track.offset *= Mathf.Exp(-Mathf.Min(Time.unscaledDeltaTime, .1f) / (EaseSeconds * .33f));
                if (track.offset.sqrMagnitude < 1e-6f) track.offset = Vector2.zero;
                track.desired = desired;
                track.rendered = desired + track.offset;
            }
            track.visible = true;
            return track.rendered;
        }

        public void Remove(int entityId) => tracks.Remove(entityId);

        public bool TryGetRendered(int entityId, out Vector2 position)
        {
            if (tracks.TryGetValue(entityId, out var track) && track.visible)
            {
                position = track.rendered + track.spread; // AI-317: picks and fx see the drawn (spread) spot
                return true;
            }
            position = default;
            return false;
        }

        public Vector2 SpreadOf(int entityId) => tracks.TryGetValue(entityId, out var t) ? t.spread : Vector2.zero;

        // AI-317: presentation-only crowd spread. Standing units whose drawn spots lie within StackCells of another unit ease out onto a golden-angle ring
        // keyed on their id; walking units ease back to zero. Logical cells and the sampled motion are never touched. Uses last frame's positions (one frame stale is fine).
        const float StackCells = .35f, SpreadSeconds = .05f;
        readonly Dictionary<long, List<Track>> grid = new Dictionary<long, List<Track>>();
        readonly List<List<Track>> pool = new List<List<Track>>();
        public static bool Enabled => !(FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("spread=0"));

        public void Crowd(IList<MatchUnit> units, float dt)
        {
            foreach (var kv in grid) { kv.Value.Clear(); pool.Add(kv.Value); }
            grid.Clear();
            foreach (var u in units)
            {
                if (!tracks.TryGetValue(u.id, out var t)) continue;
                t.still = !u.walking && u.hp > 0;
                if (!t.visible || !Enabled) continue;
                var k = Key(t.rendered);
                if (!grid.TryGetValue(k, out var l)) { l = pool.Count > 0 ? pool[pool.Count - 1] : new List<Track>(); if (pool.Count > 0) pool.RemoveAt(pool.Count - 1); grid[k] = l; }
                l.Add(t);
            }
            var rate = 1f - Mathf.Exp(-Mathf.Clamp(dt, 0f, .1f) / SpreadSeconds);
            foreach (var u in units)
            {
                if (!tracks.TryGetValue(u.id, out var t)) continue;
                var goal = Vector2.zero;
                if (t.visible && t.still && Enabled && Crowded(t))
                {
                    var angle = u.id * 2.3999632f;
                    var radius = .25f + .15f * Mathf.Repeat(u.id * .618034f, 1f);
                    goal = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
                }
                t.spread = Vector2.Lerp(t.spread, goal, rate);
                if ((t.spread - goal).sqrMagnitude < 1e-6f) t.spread = goal;
            }
        }

        static long Key(Vector2 p) => ((long)Mathf.FloorToInt(p.x / StackCells) << 32) ^ (uint)Mathf.FloorToInt(p.y / StackCells);

        bool Crowded(Track t)
        {
            int cx = Mathf.FloorToInt(t.rendered.x / StackCells), cy = Mathf.FloorToInt(t.rendered.y / StackCells);
            for (var dx = -1; dx <= 1; dx++) for (var dy = -1; dy <= 1; dy++)
            {
                if (!grid.TryGetValue(((long)(cx + dx) << 32) ^ (uint)(cy + dy), out var l)) continue;
                foreach (var o in l) if (o != t && (o.rendered - t.rendered).sqrMagnitude < StackCells * StackCells) return true;
            }
            return false;
        }

        public void Reset() => tracks.Clear();

        static void Snap(Track track, Vector2 position, bool visible)
        {
            track.rendered = track.desired = position;
            track.offset = Vector2.zero;
            track.visible = visible;
        }
    }
}

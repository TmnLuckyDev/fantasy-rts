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
                position = track.rendered;
                return true;
            }
            position = default;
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

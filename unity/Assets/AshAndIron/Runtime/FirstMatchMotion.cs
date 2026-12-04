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
        }

        readonly Dictionary<int, Track> tracks = new Dictionary<int, Track>();

        public Vector2 Sample(int entityId, Vector2 logicalPosition, Vector2 nextPosition, float stepProgress, bool visible, bool advance)
        {
            var desired = Vector2.Lerp(logicalPosition, nextPosition, Mathf.Clamp01(stepProgress));
            if (!tracks.TryGetValue(entityId, out var track))
            {
                track = new Track { rendered = desired, visible = visible };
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

            if (advance) track.rendered = desired;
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
            track.rendered = position;
            track.visible = visible;
        }
    }
}

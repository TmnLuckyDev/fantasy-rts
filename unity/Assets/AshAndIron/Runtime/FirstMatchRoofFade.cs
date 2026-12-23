using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-397: a building whose drawing covers a fighting unit is drawn half transparent, so the fight behind the roof is seen. It stays faded for
    // HoldSeconds after the last covered fighter (no flicker as units walk under the eaves). Presentation only; taps still use the painted pixels.
    public sealed class FirstMatchRoofFade
    {
        public const float Alpha = .4f, HoldSeconds = .6f, FadeSeconds = .15f;
        public const float BodyHeight = .6f; // the middle of a unit's body above its feet, world units
        public static bool Off; // fixtures measure the roofs without it
        readonly Dictionary<int, (float alpha, float until)> roofs = new Dictionary<int, (float, float)>();

        public void Paint(int id, Camera camera, Transform art, List<Vector2> fighting)
        {
            var renderer = art.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null) return;
            var covers = !Off && Covers(camera, art.position, renderer.sprite.bounds, art.localScale, fighting);
            if (!roofs.TryGetValue(id, out var roof)) roof = (1f, 0f);
            var now = Time.unscaledTime;
            if (covers) roof.until = now + HoldSeconds;
            var goal = !Off && (covers || now < roof.until) ? Alpha : 1f;
            roof.alpha = Application.isPlaying ? Mathf.MoveTowards(roof.alpha, goal, Time.unscaledDeltaTime * (1f - Alpha) / FadeSeconds) : goal;
            roofs[id] = roof;
            if (roof.alpha < 1f) { var c = renderer.color; c.a *= roof.alpha; renderer.color = c; }
        }

        // A fighter stands behind the building (farther from the camera) and the middle of its body is inside the drawing.
        static bool Covers(Camera camera, Vector3 pivot, Bounds sprite, Vector3 scale, List<Vector2> fighting)
        {
            var up = camera.transform.up;
            float x = pivot.x, v = Vector3.Dot(pivot, up);
            float left = x + sprite.min.x * scale.x, right = x + sprite.max.x * scale.x;
            float bottom = v + sprite.min.y * scale.y, top = v + sprite.max.y * scale.y;
            foreach (var feet in fighting)
            {
                if (feet.y <= pivot.z || feet.x < left || feet.x > right) continue;
                var body = .18f * up.y + feet.y * up.z + BodyHeight;
                if (body >= bottom && body <= top) return true;
            }
            return false;
        }

        public void Clear() => roofs.Clear();
    }
}

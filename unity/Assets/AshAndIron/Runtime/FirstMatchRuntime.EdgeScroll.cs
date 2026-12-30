using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace AshAndIron.Game
{
    public static class FirstMatchEdgeScroll
    {
        public const float Band = 12f;
        public const float Delay = .2f;
        public const string PreferenceKey = "ai.camera.edgeScroll";

        public static bool Enabled
        {
            get => PlayerPrefs.GetInt(PreferenceKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(PreferenceKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static Vector2 Direction(Vector2 point, Rect window, float band)
        {
            if (!window.Contains(point)) return Vector2.zero;
            float xBand = Mathf.Min(band, window.width * .5f);
            float yBand = Mathf.Min(band, window.height * .5f);
            return new Vector2(
                point.x < window.xMin + xBand ? -1 : point.x >= window.xMax - xBand ? 1 : 0,
                point.y < window.yMin + yBand ? -1 : point.y >= window.yMax - yBand ? 1 : 0);
        }

        // All timing state is supplied by the caller so interrupted hovers can be tested without Unity input.
        public static (Vector2 Edge, float Since, Vector2 Pan) Decide(Vector2 edge, float now,
            Vector2 previous, float since, bool enabled, bool mouse, bool focused, bool blocked)
        {
            if (edge == Vector2.zero || !enabled || !mouse || !focused || blocked) return default;
            if (edge != previous) return (edge, now, Vector2.zero);
            return (edge, since, now >= since + Delay ? edge.normalized : Vector2.zero);
        }
    }

    public sealed partial class FirstMatchRuntime
    {
        (Vector2 Edge, float Since, Vector2 Pan) edgeHover;
#if UNITY_WEBGL && !UNITY_EDITOR
        int browserEdgeGeneration;
        [DllImport("__Internal")] static extern int AshAndIronReadEdgeMouse(out float x, out float y);
#else
        bool edgeWaitingForMouse;
        Vector2 edgeTouchPosition;
#endif

        internal static bool EdgeScrollAvailable => !Application.isMobilePlatform &&
#if UNITY_WEBGL && !UNITY_EDITOR
            AshAndIronHasEdgeMouse() != 0;
        [DllImport("__Internal")] static extern int AshAndIronHasEdgeMouse();
#else
            Input.mousePresent;
#endif

        void ResetEdgeScroll() => edgeHover = default;

        bool EdgeMouse(out Vector2 point)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            int sample = AshAndIronReadEdgeMouse(out float x, out float y);
            if (sample != browserEdgeGeneration) ResetEdgeScroll();
            browserEdgeGeneration = sample;
            point = new Vector2(x * Screen.width, Mathf.Min((1 - y) * Screen.height, Screen.height - 1));
            return sample > 0;
#else
            point = Input.mousePosition;
            if (Input.touchCount > 0 || Time.unscaledTime - lastTouch <= TouchMouseQuiet)
            {
                edgeTouchPosition = point;
                edgeWaitingForMouse = true;
                return false;
            }
            if (edgeWaitingForMouse && point != edgeTouchPosition) edgeWaitingForMouse = false;
            return !edgeWaitingForMouse && EdgeScrollAvailable;
#endif
        }

        void EdgeCamera(bool keyPan)
        {
            bool mouse = EdgeMouse(out var point) && Input.touchCount == 0;
            var edge = FirstMatchEdgeScroll.Direction(point, new Rect(0, 0, Screen.width, Screen.height),
                FirstMatchEdgeScroll.Band * PagePixelRatio());
            bool blocked = keyPan || density || menuOpen || paused || state.outcome.Length > 0 ||
                Cursor.lockState == CursorLockMode.Locked || placing.Active ||
                mouseGesture.Active || mouseOrderGesture.Active || mousePanGesture.Active ||
                Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2) ||
                (mouse && edge != Vector2.zero && EdgeOverHud(point));
            edgeHover = FirstMatchEdgeScroll.Decide(edge, Time.unscaledTime, edgeHover.Edge, edgeHover.Since,
                edge != Vector2.zero && FirstMatchEdgeScroll.Enabled, mouse, Application.isFocused, blocked);
            if (edgeHover.Pan != Vector2.zero)
                Pan(edgeHover.Pan * (Screen.height * .9f * Mathf.Min(Time.unscaledDeltaTime, .1f)));
        }

        bool EdgeOverHud(Vector2 point)
        {
            var h = Hud();
            // The frames cover the full width. Their empty margins still reach the window edge.
            return IsHud(point, includeBars: false) ||
                h.ToPixels(h.Menu).Contains(point) || h.ToPixels(h.Base).Contains(point) ||
                h.ToPixels(h.SelectMode).Contains(point) || h.ToPixels(h.Idle).Contains(point) ||
                h.ToPixels(h.UpperRow).Contains(point) || h.ToPixels(h.LowerRow).Contains(point) ||
                VanishedSkillHit(point, Time.unscaledTime);
        }
    }
}

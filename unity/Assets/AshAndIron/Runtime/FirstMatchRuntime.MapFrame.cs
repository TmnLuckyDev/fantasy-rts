using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-475: the large MAP view shows the explored part of the map as large as its place allows. Pure parts. The frame is made of the
    // seat's explored cells, of marks it already knows and of its own camera, so it says nothing about unexplored land.
    public static class FirstMatchMapFrame
    {
        public const int Pad = 2, Step = 4; // cells: the margin round the known part, and the calm steps its edges move in

        // A window in cells, at least MinCells a side, grown toward `aspect` (width over height of the place it is drawn in).
        public static Rect Window(RectInt known, int width, int height, float aspect)
        {
            if (known.width <= 0 || known.height <= 0) return new Rect(0, 0, width, height);
            int x0 = Mathf.Max(0, Mathf.FloorToInt((known.xMin - Pad) / (float)Step) * Step), x1 = Mathf.Min(width, Mathf.CeilToInt((known.xMax + Pad) / (float)Step) * Step);
            int y0 = Mathf.Max(0, Mathf.FloorToInt((known.yMin - Pad) / (float)Step) * Step), y1 = Mathf.Min(height, Mathf.CeilToInt((known.yMax + Pad) / (float)Step) * Step);
            float w = Mathf.Max(x1 - x0, Mathf.Min(width, FirstMatchMiniMap.MinCells)), h = Mathf.Max(y1 - y0, Mathf.Min(height, FirstMatchMiniMap.MinCells));
            if (w / h < aspect) w = Mathf.Min(width, h * aspect); else h = Mathf.Min(height, w / aspect);
            return new Rect(Mathf.Clamp((x0 + x1 - w) * .5f, 0, width - w), Mathf.Clamp((y0 + y1 - h) * .5f, 0, height - h), w, h);
        }

        // The box of the window as large as `area` holds it, centred, with a rim of `rim` round the picture.
        public static Rect Fit(Rect area, Rect window, float rim)
        {
            float s = Mathf.Min((area.width - 2 * rim) / Mathf.Max(1f, window.width), (area.height - 2 * rim) / Mathf.Max(1f, window.height));
            float w = window.width * s + 2 * rim, h = window.height * s + 2 * rim;
            return new Rect(area.x + (area.width - w) * .5f, area.y + (area.height - h) * .5f, w, h);
        }

        public static string SwitchLabel(bool whole) => whole ? "MY LAND" : "WHOLE MAP";
    }

    public sealed partial class FirstMatchRuntime
    {
        // AI-475: a tap on unexplored land takes the camera to the nearest place where explored land fills this much of the view.
        public const float LitShare = .55f;
        static int[] litSum, litCount;

        // What the camera shows between the bars, as offsets on the ground from the point under the screen's middle.
        public static void ViewOnGround(float pitch, float size, float screenW, float screenH, float bottomPx, float topPx, out float halfW, out float low, out float high)
        {
            float sin = Mathf.Sin(pitch * Mathf.Deg2Rad), unit = 2f * size / Mathf.Max(1f, screenH);
            halfW = unit * screenW * .5f; low = (bottomPx - screenH * .5f) * unit / sin; high = (screenH * .5f - topPx) * unit / sin;
        }

        // The view middle nearest `want` whose view is explored enough: LitShare of it, or nearly the most any view holds while little is
        // explored. Only the fog is read, so the answer says nothing about what lies under it.
        public static Vector2 LitCentre(Vector2 want, float halfW, float low, float high, int[] fog, int width, int height)
        {
            if (fog == null || fog.Length != width * height) return want;
            int stride = width + 1;
            if (litSum == null || litSum.Length != stride * (height + 1)) litSum = new int[stride * (height + 1)];
            if (litCount == null || litCount.Length != width * height) litCount = new int[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                litSum[(y + 1) * stride + x + 1] = (fog[y * width + x] > 0 ? 1 : 0) + litSum[y * stride + x + 1] + litSum[(y + 1) * stride + x] - litSum[y * stride + x];
            int most = 0;
            for (int i = 0; i < litCount.Length; i++)
            {
                float cx = InMap(i % width, -halfW, halfW, width), cz = InMap(i / width, low, high, height);
                int x0 = Mathf.Max(0, Mathf.CeilToInt(cx - halfW)), x1 = Mathf.Min(width, Mathf.FloorToInt(cx + halfW) + 1);
                int y0 = Mathf.Max(0, Mathf.CeilToInt(cz + low)), y1 = Mathf.Min(height, Mathf.FloorToInt(cz + high) + 1);
                int n = x1 > x0 && y1 > y0 ? litSum[y1 * stride + x1] - litSum[y0 * stride + x1] - litSum[y1 * stride + x0] + litSum[y0 * stride + x0] : 0;
                litCount[i] = n; if (n > most) most = n;
            }
            if (most == 0) return want;
            float need = Mathf.Min(LitShare * (2 * halfW) * (high - low), .85f * most), best = float.MaxValue; var found = want;
            for (int i = 0; i < litCount.Length; i++)
            {
                if (litCount[i] < need) continue;
                float cx = InMap(i % width, -halfW, halfW, width), cz = InMap(i / width, low, high, height), d = (cx - want.x) * (cx - want.x) + (cz - want.y) * (cz - want.y);
                if (d < best) { best = d; found = new Vector2(cx, cz); }
            }
            return found;
        }

        // Where a tap on a map takes the middle of the screen: the tapped spot, or for unexplored land the nearest lit place.
        Vector2 LitSpot(Vector2 want)
        {
            var fog = state.humanVisibility;
            if (fog == null || fog.Length != W * H || gameCamera == null) return want;
            if (fog[Mathf.Clamp(Mathf.RoundToInt(want.y), 0, H - 1) * W + Mathf.Clamp(Mathf.RoundToInt(want.x), 0, W - 1)] > 0) return want;
            var h = Hud();
            ViewOnGround(gameCamera.transform.eulerAngles.x, gameCamera.orthographicSize, gameCamera.pixelWidth, gameCamera.pixelHeight, hud.BottomPixels, h.TopPixels, out float halfW, out float low, out float high);
            return LitCentre(want, halfW, low, high, fog, W, H);
        }

        // ---- the large MAP view ----
        bool mapWhole, largeAll; Rect largeWindow; MatchState largeState; int largeFrame = -1;
        // The frame holds still under a finger, so a press means what was under it.
        bool LargeHeld => miniMouseDrag || mapTouchPress || mapMousePress || miniFinger >= 0 && !miniBigTouch;
        bool LargeShowsAll => mapWhole || MapOrderArmed || Time.unscaledTime < mapWideUntil; // as AI-427: an armed order can be aimed anywhere

        public static Rect OverviewArea(HudLayout h)
        {
            var row = FirstMatchHud.AwarenessRow(h); float y = h.Top.yMax + FirstMatchHud.Gap, below = ZoomRect(h).y - FirstMatchHud.Gap;
            return new Rect(row.x, y, row.width, Mathf.Max(0, below - y));
        }

        Rect LargeWindow(HudLayout h)
        {
            bool all = LargeShowsAll, same = ReferenceEquals(largeState, state) && largeAll == all && largeWindow.width > 0;
            if (same && (largeFrame == Time.frameCount || LargeHeld)) return largeWindow;
            largeState = state; largeAll = all; largeFrame = Time.frameCount;
            if (all) return largeWindow = new Rect(0, 0, W, H);
            var marks = MiniKnownMarks();
            if (gameCamera != null)
            {
                ViewOnGround(gameCamera.transform.eulerAngles.x, gameCamera.orthographicSize, gameCamera.pixelWidth, gameCamera.pixelHeight, hud.BottomPixels, h.TopPixels, out float halfW, out float low, out float high);
                var p = gameCamera.transform.position; float z = p.z + CameraGroundForward;
                marks.Add(new Vector2Int(Mathf.RoundToInt(p.x - halfW), Mathf.RoundToInt(z + low))); marks.Add(new Vector2Int(Mathf.RoundToInt(p.x + halfW), Mathf.RoundToInt(z + high)));
            }
            var area = OverviewArea(h); float rim = 2 * FirstMatchHud.MiniBigBorder;
            return largeWindow = FirstMatchMapFrame.Window(FirstMatchMiniMap.Known(state.humanVisibility, W, H, marks), W, H, (area.width - rim) / Mathf.Max(1f, area.height - rim));
        }
    }
}

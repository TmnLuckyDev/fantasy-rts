namespace AshAndIron.Game
{
    // Pure one-pointer gesture classifier (AI-023 / ST-01). A gesture yields at most one world tap and only if it
    // stayed inside the slop, ended within MaxTapSeconds, began off the HUD and never saw a second finger or a cancel.
    public sealed class FirstMatchGesture
    {
        public const float TouchSlopPixels = 24f, MouseSlopPixels = 14f, MaxTapSeconds = .6f, MinTargetDp = 48f;
        readonly float slop;
        float startX, startY, lastX, lastY, startTime;
        bool active, dragging, invalid;

        public FirstMatchGesture(float slopPixels) { slop = slopPixels; }
        public bool Active => active;
        public bool Dragging => dragging;
        // Frequent HUD control height in layout units so it is at least 48 dp at the given layout scale.
        public static float ControlHeight(float scale) => System.Math.Max(MinTargetDp, MinTargetDp / System.Math.Max(scale, .1f));

        public void Down(float x, float y, float time, bool onHud)
        { active = true; dragging = false; invalid = onHud; startX = lastX = x; startY = lastY = y; startTime = time; }

        // A second finger, a pinch or any cancel poisons the gesture until it ends.
        public void Invalidate() { if (active) { invalid = true; dragging = false; } }

        public bool Move(float x, float y, out float panX, out float panY)
        {
            panX = panY = 0f;
            if (!active || invalid) return false;
            if (!dragging && Dist(x, y) > slop) dragging = true;
            if (!dragging) return false;
            panX = lastX - x; panY = lastY - y; lastX = x; lastY = y;
            return true;
        }

        public bool Up(float x, float y, float time)
        {
            bool tap = active && !invalid && !dragging && Dist(x, y) <= slop && time - startTime <= MaxTapSeconds;
            Reset();
            return tap;
        }

        public void Cancel() => Reset();
        void Reset() { active = dragging = invalid = false; }
        float Dist(float x, float y) { float dx = x - startX, dy = y - startY; return (float)System.Math.Sqrt(dx * dx + dy * dy); }
    }
}

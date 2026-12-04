using System.Collections.Generic;
using AshAndIron.Game.Rules;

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

    // AI-029 phase 2: presentation-only group selection and routing. SELECT ARMY is a 48 dp HUD button, so it works the
    // same with touch and mouse and never competes with the pan, pinch and tap arbitration above. Never serialized.
    public enum GroundRoute { None, Single, Group }

    public static class FirstMatchGroup
    {
        public const string ArmyLabel = "SELECT ARMY", RetreatLabel = "RETREAT";

        // Sorted IDs of every living Human combat unit.
        public static int[] Army(MatchState s)
        {
            var ids = new List<int>();
            foreach (var u in s.units) if (u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsCombat(u)) ids.Add(u.id);
            ids.Sort();
            return ids.ToArray();
        }

        public static bool IsGroup(List<int> group) => group != null && group.Count > 1;

        // Drops dead or missing units; a group of fewer than two is no group.
        public static void Prune(MatchState s, List<int> group)
        {
            if (group.Count == 0) return;
            group.RemoveAll(id => { var u = s.units.Find(v => v.id == id); return u == null || u.hp <= 0; });
            if (group.Count < 2) group.Clear();
        }

        // A ground tap issues a group Move with a group, a single Move with one selected unit, else nothing.
        public static GroundRoute Route(List<int> group, int selected) => IsGroup(group) ? GroundRoute.Group : selected > 0 ? GroundRoute.Single : GroundRoute.None;

        // RETREAT and any group order take the group, else the one selected unit, else an empty list.
        public static int[] OrderIds(List<int> group, int selected) => IsGroup(group) ? group.ToArray() : selected > 0 ? new[] { selected } : new int[0];

        public static string Panel1(int count) => "ARMY  " + count + " UNITS";
        public const string Panel2 = "Tap ground: group move";
    }
}

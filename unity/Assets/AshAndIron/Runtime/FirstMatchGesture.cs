using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // Pure one-pointer gesture classifier (AI-023 / ST-01). A gesture yields at most one world tap and only if it
    // stayed inside the slop, ended within MaxTapSeconds, began off the HUD and never saw a second finger or a cancel.
    public sealed class FirstMatchGesture
    {
        public const float TouchSlopPixels = 24f, MouseSlopPixels = 14f, MaxTapSeconds = .6f, MinTargetDp = 48f;
        readonly float slop;
        float startX, startY, lastX, lastY, curX, curY, startTime;
        bool active, dragging, invalid, box;

        public FirstMatchGesture(float slopPixels) { slop = slopPixels; }
        public bool Active => active;
        public bool Dragging => dragging;
        // Frequent HUD control height in layout units so it is at least 48 dp at the given layout scale.
        public static float ControlHeight(float scale) => System.Math.Max(MinTargetDp, MinTargetDp / System.Math.Max(scale, .1f));

        // AI-070, AI-127: with boxMode (touch: SELECT toggle on; mouse: every left drag outside placement) a drag draws a
        // selection box and never pans.
        public bool Box => box;
        public bool BoxDragging => active && !invalid && dragging && box;
        public Rect BoxRect => Normalize(startX, startY, curX, curY);
        public static Rect Normalize(float x0, float y0, float x1, float y1) => new Rect(System.Math.Min(x0, x1), System.Math.Min(y0, y1), System.Math.Abs(x1 - x0), System.Math.Abs(y1 - y0));

        public void Down(float x, float y, float time, bool onHud, bool boxMode = false)
        { active = true; dragging = false; invalid = onHud; box = boxMode; startX = lastX = curX = x; startY = lastY = curY = y; startTime = time; }

        // A second finger, a pinch or any cancel poisons the gesture until it ends.
        public void Invalidate() { if (active) { invalid = true; dragging = false; } }

        public bool Move(float x, float y, out float panX, out float panY)
        {
            panX = panY = 0f;
            if (!active || invalid) return false;
            if (!dragging && Dist(x, y) > slop) dragging = true;
            if (!dragging) return false;
            if (box) { curX = x; curY = y; return false; }
            panX = lastX - x; panY = lastY - y; lastX = x; lastY = y;
            return true;
        }

        public bool Up(float x, float y, float time)
        {
            bool tap = active && !invalid && !dragging && Dist(x, y) <= slop && time - startTime <= MaxTapSeconds;
            Reset();
            return tap;
        }

        // A box gesture ends in a box, not a tap: true once, with the box in pixels, for a clean drag begun in box mode.
        public bool UpBox(float x, float y, out Rect rect)
        {
            rect = default;
            if (!(active && !invalid && box && (dragging || Dist(x, y) > slop))) return false;
            rect = Normalize(startX, startY, x, y);
            Reset();
            return true;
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

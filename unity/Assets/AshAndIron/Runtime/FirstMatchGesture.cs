using System;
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
        const float TouchSlopDp = 10f, ReferenceDpi = 160f;
        // AI-418: a touch that stays still this long may then draw a selection box. Needs a real thumb to tune: shorter fires
        // while a pan is being lined up, longer feels slow. A lift before MaxTapSeconds is still a tap.
        public const float HoldSeconds = .35f;
        readonly float slop;
        float startX, startY, lastX, lastY, curX, curY, startTime;
        bool active, dragging, invalid, box, held;

        public FirstMatchGesture(float slopPixels) { slop = slopPixels; }
        // Unity may report zero when the display density is unavailable.
        public static float TouchSlopFromDpi(float dpi) =>
            TouchSlopDp * (dpi >= 72f && dpi <= 1000f ? dpi : ReferenceDpi) / ReferenceDpi;
        public bool Active => active;
        public bool Dragging => dragging;
        // Frequent HUD control height in layout units so it is at least 48 dp at the given layout scale.
        public static float ControlHeight(float scale) => System.Math.Max(MinTargetDp, MinTargetDp / System.Math.Max(scale, .1f));

        // AI-070, AI-127: with boxMode (touch: SELECT toggle on; mouse: every left drag outside placement) a drag draws a
        // selection box and never pans.
        public bool Box => box;
        public bool BoxDragging => active && !invalid && dragging && box;
        public Vector2 BoxStart => new Vector2(startX, startY);
        public Vector2 BoxEnd => new Vector2(curX, curY);
        public Rect BoxRect => Normalize(startX, startY, curX, curY);
        public static Rect Normalize(float x0, float y0, float x1, float y1) => new Rect(System.Math.Min(x0, x1), System.Math.Min(y0, y1), System.Math.Abs(x1 - x0), System.Math.Abs(y1 - y0));

        public void Down(float x, float y, float time, bool onHud, bool boxMode = false)
        { active = true; dragging = held = false; invalid = onHud; box = boxMode; startX = lastX = curX = x; startY = lastY = curY = y; startTime = time; }

        // AI-418: the finger has rested long enough, so the next drag is a box. True once, at the moment it registers.
        public bool Held => active && held && !invalid && !dragging;
        public bool Hold(float time)
        {
            if (!active || invalid || dragging || held || time - startTime < HoldSeconds) return false;
            held = box = true;
            return true;
        }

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

        // AI-301i: while a skill is aimed, the finger may rest as long as it likes on the footprint preview; lifting it still casts.
        public bool Patient;
        public bool CanTap(float x, float y, float time) =>
            active && !invalid && !dragging && Dist(x, y) <= slop && (Patient || time - startTime <= MaxTapSeconds);

        public bool Up(float x, float y, float time)
        {
            bool tap = CanTap(x, y, time);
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
        void Reset() { active = dragging = invalid = held = false; }
        float Dist(float x, float y) { float dx = x - startX, dy = y - startY; return (float)System.Math.Sqrt(dx * dx + dy * dy); }
    }

    // One touch contact as Unity reports it in a frame (Input.GetTouch), so the arbiter below stays pure and testable.
    public struct TouchSample
    {
        public int Id; public TouchPhase Phase; public Vector2 Pos;
        public TouchSample(int id, TouchPhase phase, Vector2 pos) { Id = id; Phase = phase; Pos = pos; }
        public bool Live => Phase != TouchPhase.Ended && Phase != TouchPhase.Canceled;
    }

    // AI-110 mobile touch contract (docs/team/ai-110-mobile-touch-controls.md), after Phaser src/client/input.ts. Pure and
    // presentation-only. A contact sequence runs from the first finger down until every finger is up.
    //   One finger only: a clean tap is a world tap (select or order); a drag past the touch slop is a selection box when it began
    //   after a short still hold (AI-418), on an own unit or building, in SELECT mode or with the placement ghost up (AI-212: boxStart); a drag that began on empty
    //   ground pans the camera one-to-one and never taps.
    //   A second finger at any time makes the sequence a camera gesture: two fingers pan by their midpoint and pinch-zoom by
    //   their span (zoom starts only once the span changed by 9 px or 7%, so a pan does not jitter the zoom). Nothing in that
    //   sequence ever taps, boxes, selects or orders, including when one finger lifts first; a finger left down does nothing.
    //   A finger that starts on the HUD poisons the tap and box, and any finger on the HUD stops the camera gesture.
    public sealed class FirstMatchTouch
    {
        public const float MinZoom = 6f, MaxZoom = 19f, PinchStartPixels = 9f, PinchStartShare = .07f;
        readonly FirstMatchGesture one;
        public FirstMatchTouch(float slopPixels = FirstMatchGesture.TouchSlopPixels) { one = new FirstMatchGesture(slopPixels); }
        readonly Dictionary<int, Vector2> fingers = new Dictionary<int, Vector2>();
        int primary = -1; bool multi, hudFinger, zooming; float initialSpan, lastSpan; Vector2 lastMid; bool pair;
        // Output of the last Frame.
        public bool Tapped, Boxed; public Vector2 TapPoint; public Rect BoxPixels; public Vector2 PanPixels; public float ZoomRatio = 1f;
        public Vector2 ReleasedBoxStart, ReleasedBoxEnd;
        public FirstMatchGesture Gesture => one;
        public bool Multi => multi;
        public bool Active => fingers.Count > 0;
        public bool BoxDragging => one.BoxDragging;

        public static float Zoom(float size, float ratio) => Mathf.Clamp(size * ratio, MinZoom, MaxZoom);

        public void Frame(IList<TouchSample> touches, float time, Func<Vector2, bool> onHud, Func<Vector2, bool> boxStart = null, Func<bool> canHold = null)
        {
            Tapped = Boxed = false; PanPixels = Vector2.zero; ZoomRatio = 1f;
            // 1. The lone primary finger moves or lifts first, so a fast second tap that begins in the frame the first one ends
            // starts a new one-finger sequence instead of turning the first into a two-finger gesture (double-tap).
            if (!multi && fingers.ContainsKey(primary))
                foreach (var t in touches)
                {
                    if (t.Id != primary) continue;
                    if (t.Phase == TouchPhase.Moved || t.Phase == TouchPhase.Stationary) { if (one.Move(t.Pos.x, t.Pos.y, out var px, out var py)) PanPixels += new Vector2(px, py); }
                    else if (t.Phase == TouchPhase.Ended)
                    {
                        if (one.UpBox(t.Pos.x, t.Pos.y, out var box))
                        {
                            Boxed = true;
                            BoxPixels = box;
                            ReleasedBoxStart = one.BoxStart;
                            ReleasedBoxEnd = t.Pos;
                        }
                        else if (one.Up(t.Pos.x, t.Pos.y, time)) { Tapped = true; TapPoint = t.Pos; }
                    }
                    else if (t.Phase == TouchPhase.Canceled) one.Cancel();
                }
            foreach (var t in touches) if (!t.Live) fingers.Remove(t.Id);
            if (fingers.Count == 0) Reset();
            // 2. New fingers: the first of a sequence is the primary; any other makes the sequence a camera gesture.
            foreach (var t in touches)
            {
                if (t.Phase != TouchPhase.Began) continue;
                bool hud = onHud(t.Pos); if (hud) hudFinger = true;
                if (fingers.Count == 0 && !multi) { primary = t.Id; hudFinger = hud; one.Down(t.Pos.x, t.Pos.y, time, hud, boxStart == null || boxStart(t.Pos)); }
                else { multi = true; one.Invalidate(); }
                fingers[t.Id] = t.Pos;
            }
            foreach (var t in touches) if (!fingers.ContainsKey(t.Id) && t.Live) { fingers[t.Id] = t.Pos; if (fingers.Count > 1 || t.Id != primary) { multi = true; one.Invalidate(); } }
            if (fingers.Count > 1) { multi = true; one.Invalidate(); }
            foreach (var t in touches) if (t.Live && fingers.ContainsKey(t.Id)) fingers[t.Id] = t.Pos;
            Camera(touches);
            stale.Clear();
            foreach (var id in fingers.Keys) { bool seen = false; foreach (var t in touches) if (t.Id == id) { seen = true; break; } if (!seen) stale.Add(id); }
            foreach (var id in stale) fingers.Remove(id); // a finger Unity no longer reports is gone
            if (fingers.Count == 0) Reset();
            if (!multi && one.Active && canHold != null && canHold()) one.Hold(time); // AI-418: after the moves, so a finger already dragging pans
        }
        readonly List<int> stale = new List<int>();

        // Two live fingers: the midpoint moves the camera, the span zooms it. Returns to nothing when a finger lifts.
        void Camera(IList<TouchSample> touches)
        {
            int live = 0; Vector2 a = default, b = default;
            foreach (var t in touches) { if (!t.Live) continue; if (live == 0) a = t.Pos; else if (live == 1) b = t.Pos; live++; }
            if (!multi || live != 2 || fingers.Count != 2 || hudFinger) { pair = false; return; }
            var mid = (a + b) * .5f; float span = Mathf.Max(8f, Vector2.Distance(a, b));
            if (!pair) { pair = true; zooming = false; initialSpan = lastSpan = span; lastMid = mid; return; }
            PanPixels = lastMid - mid;
            if (!zooming && Mathf.Abs(span - initialSpan) >= Mathf.Max(PinchStartPixels, initialSpan * PinchStartShare)) { zooming = true; lastSpan = initialSpan; }
            if (zooming) ZoomRatio = lastSpan / span;
            lastMid = mid; lastSpan = span;
        }

        public void Cancel() { fingers.Clear(); Reset(); }
        void Reset() { one.Cancel(); multi = hudFinger = pair = zooming = false; primary = -1; }
    }

    // AI-110: a second tap (touch) or click (mouse) on the same own unit within 0.35 s and 40 dp (AI-380) selects every own unit of
    // that kind in view (Phaser battle.ts selectSameKind). Any other tap clears it.
    public sealed class FirstMatchDoubleTap
    {
        public const float Seconds = .35f, Pixels = 24f;
        int lastId = -1; float lastTime; Vector2 lastAt; string lastKind;
        // AI-380: the window is real time (Seconds plus the frame slack the caller passes), the distance a caller-chosen pixel count
        // (40 dp), and the second tap may land on another unit of the same kind (overlapping sprites at the default zoom).
        public bool Check(int unitId, Vector2 screen, float time, string kind = null, float pixels = Pixels, float slack = 0f)
        {
            bool hit = Match(unitId, screen, time, kind, pixels, slack);
            if (hit) lastId = -1; else { lastId = unitId; lastKind = kind; lastTime = time; lastAt = screen; }
            return hit;
        }
        public bool Pending(int unitId, Vector2 screen, float time, string kind = null, float pixels = Pixels, float slack = 0f) => Match(unitId, screen, time, kind, pixels, slack); // AI-370: Check without consuming
        bool Match(int unitId, Vector2 screen, float time, string kind, float pixels, float slack) =>
            unitId > 0 && lastId > 0 && (lastId == unitId || (kind != null && kind == lastKind)) && time - lastTime <= Seconds + slack && Vector2.Distance(lastAt, screen) <= pixels;
        public void Clear() => lastId = -1;
    }

    // AI-029 phase 2: presentation-only group selection and routing. SELECT ARMY is a 48 dp HUD button, so it works the
    // same with touch and mouse and never competes with the pan, pinch and tap arbitration above. Never serialized.
    public enum GroundRoute { None, Single, Group }

    public static class FirstMatchGroup
    {
        public const string ArmyLabel = "SELECT ARMY", RetreatLabel = "RETREAT";

        // AI-485: "my army" is every unit that fights and the support units (Druid, Necromancer), which have no attack. Not workers or scouts.
        public static bool IsSupport(MatchUnit u) => FirstMatchRaces.RoleOf(u.kind) == Role.Support;
        public static bool InArmy(MatchUnit u) => FirstMatchSimulation.IsCombat(u) || IsSupport(u);

        // Sorted IDs of every living own army unit.
        public static int[] Army(MatchState s)
        {
            var ids = new List<int>();
            foreach (var u in s.units) if (u.team == 0 && u.hp > 0 && InArmy(u)) ids.Add(u.id);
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
        // AI-110 (AI-087c): the group hint beside the panel X, short enough for 320x568 at 14 CSS px.
        public const string Panel2Touch = "Tap to move", Panel2Desktop = "Right-click: move";
        public static string Panel2(bool desktop) => desktop ? Panel2Desktop : Panel2Touch;
    }
}

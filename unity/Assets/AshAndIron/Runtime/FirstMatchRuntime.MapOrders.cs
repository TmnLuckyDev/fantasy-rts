using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-417: an armed Move or Attack Move also takes a tap on a minimap or the large map. Pure parts.
    public static class FirstMatchMapOrder
    {
        public const float QuietSeconds = .3f, PingSeconds = 1.5f;

        // Only these two orders go to a bare point; every other armed command keeps the map as a camera control.
        public static bool Armed(string arm) => arm == FirstMatchCommandCard.ArmMove || arm == FirstMatchCommandCard.ArmAdvance;

        // The map cell under a point of the drawn map (GUI coordinates, y down); the frame around the map reads as its edge.
        public static Vector2Int Cell(Rect map, Vector2 p, int width, int height) => Cell(map, p, new Rect(0, 0, width, height), width, height);

        // AI-462: the same on a minimap that shows only `window` of the map.
        public static Vector2Int Cell(Rect map, Vector2 p, Rect window, int width, int height)
        {
            var w = FirstMatchMiniMap.ToWorld(map, window, p);
            return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(w.x + .5f), 0, width - 1), Mathf.Clamp(Mathf.FloorToInt(w.y + .5f), 0, height - 1));
        }
    }

    public sealed partial class FirstMatchRuntime
    {
        FirstMatchGesture mapPress;
        bool mapTouchPress, mapMousePress; // a press that began on a map with an order armed: a tap orders, a drag only moves the camera
        Rect mapPressRect;
        float mapOrderQuiet, mapPingUntil; // the quiet time keeps the browser's mouse copy of the same tap off the camera
        Vector2Int mapPing;
        float mapWideUntil; // AI-427: the widened minimap stays a moment after its order, so the ping is seen where the finger was

        bool MapWide => state != null && (MapOrderArmed || Time.unscaledTime < mapWideUntil) && !overviewOpen && !menuOpen && sheet == SheetKind.None;
        HudLayout OrderMap(HudLayout h) => MapWide ? FirstMatchHud.WithOrderMap(h, W, H, FirstMatchGoal.SlotTop(h, session is IRoomSession) + FirstMatchHud.Gap - 2) : h;

        bool MapOrderArmed => FirstMatchMapOrder.Armed(armed);

        FirstMatchGesture MapPress()
        {
            if (mapPress == null) mapPress = new FirstMatchGesture(Mathf.Max(6f, FirstMatchGesture.TouchSlopFromDpi(Screen.dpi) / Hud().Scale));
            return mapPress;
        }

        // The touch on a map (positions in layout units). True = the camera may follow the finger.
        bool MapTouch(TouchPhase phase, Vector2 p, Rect map)
        {
            if (phase == TouchPhase.Began)
            {
                mapTouchPress = MapOrderArmed;
                if (mapTouchPress) MapPress().Down(p.x, p.y, Time.unscaledTime, false);
            }
            if (!mapTouchPress) return true;
            if (phase == TouchPhase.Canceled) { CancelMapPress(); return false; }
            MapPress().Move(p.x, p.y, out _, out _);
            bool drag = MapPress().Dragging;
            if (phase == TouchPhase.Ended)
            {
                mapTouchPress = false;
                if (MapPress().Up(p.x, p.y, Time.unscaledTime) && MapOrderArmed) MapOrder(map, p);
            }
            return drag;
        }

        void CancelMapPress() { mapTouchPress = false; mapPress?.Cancel(); }

        // AI-496: a press on a map lasts only while something is down. A release that was never delivered (a touch and its mouse copy
        // cross, or the map closed first) held both maps still for the rest of the match.
        void ForgetReleasedPresses(bool down)
        {
            if (down) return;
            miniBigDrag = miniMouseDrag = mapMousePress = false; miniFinger = -1; CancelMapPress();
        }

        // The mouse events of one map in OnGUI. True = the camera code of that map must not see this event.
        bool MapMouse(Rect rect, Rect map)
        {
            var e = Event.current;
            if (e.type != EventType.MouseDown && e.type != EventType.MouseDrag && e.type != EventType.MouseUp) return false;
            if (e.type == EventType.MouseUp && (Time.unscaledTime < mapOrderQuiet || Time.unscaledTime - lastTouch <= TouchMouseQuiet)) mapMousePress = false; // AI-496
            if (Time.unscaledTime < mapOrderQuiet) { miniMouseDrag = miniBigDrag = false; return true; }
            if (Time.unscaledTime - lastTouch <= TouchMouseQuiet) return MapOrderArmed || mapTouchPress; // AwarenessTouch owns a finger
            if (e.type == EventType.MouseDown)
            {
                if (!MapOrderArmed || e.button != FirstMatchPointer.Left || !rect.Contains(e.mousePosition)) return false;
                mapMousePress = true; mapPressRect = rect; MapPress().Down(e.mousePosition.x, e.mousePosition.y, Time.unscaledTime, false); e.Use(); return true;
            }
            if (!mapMousePress || rect != mapPressRect) return false;
            MapPress().Move(e.mousePosition.x, e.mousePosition.y, out _, out _);
            if (e.type == EventType.MouseDrag) { if (MapPress().Dragging) { MiniPan(map, e.mousePosition); } }
            else { mapMousePress = false; if (MapPress().Up(e.mousePosition.x, e.mousePosition.y, Time.unscaledTime) && MapOrderArmed) MapOrder(map, e.mousePosition); }
            e.Use(); return true;
        }

        void MapOrder(Rect map, Vector2 p) { var c = FirstMatchMapOrder.Cell(map, p, miniView, W, H); MapOrderAt(c.x, c.y); }

        // The same order a ground tap on that cell gives with Move or Attack Move armed (ArmedTap), disarming when it is accepted.
        void MapOrderAt(int x, int y)
        {
            mapOrderQuiet = Time.unscaledTime + FirstMatchMapOrder.QuietSeconds;
            if (!MapOrderArmed) return;
            var miss = FirstMatchCommandCard.ArmedOrder(state, armed, FirstMatchSelection.Current(selectedGroup, selected), x, y, null, out var order, out var ids, out var tx, out var ty, out var target);
            Debug.Log("AI417_MAP_ORDER armed=" + armed + " x=" + x + " y=" + y + " units=" + ids.Length + " tick=" + state.tick);
            if (miss.Length > 0) { Reject(miss, x, y, true); toast.Show(miss, Time.unscaledTime); return; }
            Order(order, ids, tx, ty, target, () => { if (MapWide || overviewOpen) mapWideUntil = Time.unscaledTime + .8f; Disarm(); mapPing = new Vector2Int(tx, ty); mapPingUntil = Time.unscaledTime + FirstMatchMapOrder.PingSeconds; });
        }

        void DrawMiniPing(Rect map)
        {
            if (Time.unscaledTime >= mapPingUntil) return;
            var at = MiniInside(map, mapPing.x, mapPing.y, 9f); MiniMarkAt(at, 5 + 4 * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 8f)), greenTexture, Texture2D.whiteTexture);
        }
    }
}

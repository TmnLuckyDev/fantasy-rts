using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
using AOT;
#endif

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchRuntime
    {
        readonly Queue<Action> cardTouches = new Queue<Action>();
        readonly List<LowerButton> lowerButtons = new List<LowerButton>();
        readonly LowerPress lowerPress = new LowerPress();
        bool nativeLower, mouseLower, lowerPainted;

        readonly struct LowerButton
        {
            public readonly string Id;
            public readonly Rect Bounds;
            public readonly Action Tap;
            public LowerButton(string id, Rect bounds, Action tap) { Id = id; Bounds = bounds; Tap = tap; }
        }

        // Capture geometry and identity from the same painted frame. Release never hit-tests a new layout.
        public sealed class LowerPress
        {
            public string Id { get; private set; }
            Rect bounds;

            public void Begin(string id, Rect rect) { Id = id; bounds = rect; }
            public void Cancel() => Id = null;
            public static bool Near(Rect rect, Vector2 point, float slop) =>
                new Rect(rect.x - slop, rect.y - slop, rect.width + 2 * slop, rect.height + 2 * slop).Contains(point);
            public void Move(Vector2 point, float slop)
            {
                if (!Near(bounds, point, slop)) Cancel();
            }
            public string Release(Vector2 point, float slop)
            {
                string id = Id;
                Cancel();
                return Near(bounds, point, slop) ? id : null;
            }
        }

        Action lowerTap;

        bool LowerInputAllowed => state != null && !menuOpen && !Rejoining && !PracticeInBackground &&
            !graphicsLost && (flow == null || !flow.Blocking);

        bool LowerBlocked(Vector2 point, HudLayout h)
        {
            if (EconomyShown && h.ToPixels(EconomyPanel(h)).Contains(point)) return true;
            if (sheet == SheetKind.None) return false;
            var l = FirstMatchSheet.Compute(h, sheet);
            return l.CoversCommands || h.ToPixels(l.Panel).Contains(point) ||
                sheet == SheetKind.Build && h.ToPixels(FirstMatchSheet.InfoShown(h, l, buildInfoKind.Length > 0)).Contains(point);
        }

        bool BeginLower(Vector2 point)
        {
            if (!LowerInputAllowed) return false;
            var h = Hud();
            if (LowerBlocked(point, h)) return false;
            for (int i = lowerButtons.Count - 1; i >= 0; i--)
            {
                var button = lowerButtons[i];
                if (button.Bounds.Contains(point)) return CaptureLower(button);
            }
            // Before the first repaint the command model is the available source of card geometry.
            if (lowerPainted || card == null) return false;
            var pressed = card;
            if (ArmyShortcutHit(h, point))
                return CaptureLower(new LowerButton("army-shortcut", h.ToPixels(ArmyShortcutRect(h)), TapArmyShortcut));
            var slots = FirstMatchCommandCard.Rects(h, pressed);
            for (int i = 0; i < slots.Length; i++)
            {
                string id = pressed.Slots[i];
                var bounds = h.ToPixels(slots[i]);
                if (IsCardButton(id) && !CardSlotHidden(id) && bounds.Contains(point))
                    return CaptureLower(new LowerButton("card:" + id, bounds, () => TapCapturedCard(id, pressed)));
            }
            return false;
        }

        bool CaptureLower(LowerButton button)
        {
            lowerPress.Begin(button.Id, button.Bounds);
            lowerTap = button.Tap;
            return true;
        }

        void TapArmyShortcut()
        {
            if (ArmyShortcutCount() > 0) DispatchCardTap(FirstMatchCommandCard.Army, captured: true);
        }

        float LowerTouchSlop => 8f * Hud().PxPerCss;

        void EndLower(Vector2 point, float slop)
        {
            if (lowerPress.Release(point, slop) != null && lowerTap != null) cardTouches.Enqueue(lowerTap);
            lowerTap = null;
        }

        void CancelLower() { lowerPress.Cancel(); lowerTap = null; }

        void DrawLowerButton(Rect rect, string words, GUIStyle style, string id, Action tap)
        {
            if (Event.current.type != EventType.Repaint || rect.width <= 0 || rect.height <= 0) return;
            if (GUI.enabled) lowerButtons.Add(new LowerButton(id, Hud().ToPixels(rect), tap));
            bool held = id == lowerPress.Id;
            var colour = GUI.color;
            if (held) GUI.color = colour * new Color(.73f, .73f, .73f, 1f);
            style.Draw(rect, new GUIContent(words), false, held, false, false);
            GUI.color = colour;
        }

        bool NativeLowerInput()
        {
            if (Input.touchCount == 0)
            {
                if (nativeLower) CancelLower();
                nativeLower = false;
                return false;
            }
            var t = Input.GetTouch(0);
            if (t.phase == TouchPhase.Began && Input.touchCount == 1) nativeLower = false;
            if (!nativeLower && Input.touchCount == 1 && t.phase == TouchPhase.Began && BeginLower(t.position))
            {
                nativeLower = true;
                sound?.Play(SoundCue.UiTap);
            }
            if (!nativeLower) return false;
            if (Input.touchCount > 1 || t.phase == TouchPhase.Canceled) CancelLower();
            else if (t.phase == TouchPhase.Ended) EndLower(t.position, LowerTouchSlop);
            else if (t.phase == TouchPhase.Moved) lowerPress.Move(t.position, LowerTouchSlop);
            return true;
        }

        void LowerGui(HudLayout h)
        {
            var e = Event.current;
            if (e.type == EventType.Repaint) { lowerButtons.Clear(); lowerPainted = true; return; }
            if (e.type != EventType.MouseDown && e.type != EventType.MouseDrag && e.type != EventType.MouseUp) return;
            var p = new Vector2(e.mousePosition.x * h.Scale, (h.Height - e.mousePosition.y) * h.Scale);
            bool finger = Input.touchCount > 0 || Time.unscaledTime - lastTouch <= TouchMouseQuiet;
            if (finger && nativeLower) { e.Use(); return; }
            if (e.type == EventType.MouseDown && !finger) mouseLower = BeginLower(p);
            if (!mouseLower) return;
            if (e.type == EventType.MouseDrag) lowerPress.Move(p, 3f * h.PxPerCss);
            if (e.type == EventType.MouseUp)
            {
                mouseLower = false;
                if (finger) CancelLower();
                else EndLower(p, 3f * h.PxPerCss);
            }
            e.Use();
        }

        void TapCapturedCard(string id, CommandCard pressed)
        {
            if (card == null || !IsCardButton(id) || CardSlotHidden(id) || !card.Has(id)) return;
            if ((pressed.Producer > 0 && pressed.Producer != card.Producer) ||
                (pressed.Site > 0 && pressed.Site != card.Site)) return;
            DispatchCardTap(id, captured: true);
        }

        bool IsCardButton(string id) =>
            id.Length > 0 && id != FirstMatchCommandCard.Building &&
            (id != FirstMatchCommandCard.Upgrade ||
                (!hallUpgradePending && !FirstMatchProgression.HallUpgrade(state, 0).Upgrading));

        bool BeginCardTouch(Vector2 point)
        {
            if (flow != null && flow.Blocking) return false; // AI-441: the menu and the result page own every contact
            if (BeginEconomyPress(point)) { desktopInput = false; lastTouch = Time.unscaledTime; return true; }
            if (RecruitDown(point)) { desktopInput = false; lastTouch = Time.unscaledTime; return true; } // AI-125: the recruit sheet owns its contacts
            if (GroupDown(point)) { desktopInput = false; lastTouch = Time.unscaledTime; return true; } // AI-434: a group button, tap or hold
            if (ArmyTileDown(point)) { desktopInput = false; lastTouch = Time.unscaledTime; return true; } // AI-306: a portrait of a mixed selection
            if (!BeginLower(point)) return false;
            sound?.Play(SoundCue.UiTap);
            desktopInput = false;
            lastTouch = Time.unscaledTime;
            return true;
        }

        void MoveCardTouch(Vector2 point)
        {
            MoveEconomyPress(point);
            if (economyOwned) return;
            if (recruitFinger) { RecruitMove(point); return; }
            if (groupPress > 0) { GroupMove(point); return; }
            if (tilePress) { ArmyTileMove(point); return; }
            lowerPress.Move(point, LowerTouchSlop);
        }

        void EndCardTouch(Vector2 point)
        {
            lastTouch = Time.unscaledTime;
            if (EndEconomyPress(point)) return;
            if (recruitFinger) { RecruitUp(point); return; }
            if (groupPress > 0) { GroupUp(point); return; }
            if (tilePress) { ArmyTileUp(point); return; }
            EndLower(point, LowerTouchSlop);
        }

        void DrainCardTouches()
        {
            while (cardTouches.Count > 0)
            {
                var tap = cardTouches.Dequeue();
                if (LowerInputAllowed) tap();
            }
        }

        void ClearCardTouches()
        {
            CancelEconomyPress();
            economyNativeTouch = false;
            cardTouches.Clear();
            groupPress = groupTap = groupAdd = 0;
            tilePress = tileTapped = false;
            CancelLower();
            nativeLower = mouseLower = lowerPainted = false;
            lowerButtons.Clear();
        }

        void StartWebCardTouch()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            webCardTouchOwner = this;
            AshAndIronBindCardTouch(ReceiveWebCardTouch);
#endif
        }

#if UNITY_WEBGL && !UNITY_EDITOR
        // The browser supplies each physical press/release, including multiple pairs between two Unity frames.
        static FirstMatchRuntime webCardTouchOwner;
        delegate int BrowserCardTouch(int phase, float x, float y);
        [DllImport("__Internal")] static extern void AshAndIronBindCardTouch(BrowserCardTouch callback);
        [DllImport("__Internal")] static extern void AshAndIronUnbindCardTouch();

        [MonoPInvokeCallback(typeof(BrowserCardTouch))]
        static int ReceiveWebCardTouch(int phase, float x, float y)
        {
            var runtime = webCardTouchOwner;
            if (runtime == null) return 0;
            var point = new Vector2(x * Screen.width, (1 - y) * Screen.height);
            switch (phase)
            {
                case 0: return runtime.BeginCardTouch(point) ? 1 : 0;
                case 1: runtime.MoveCardTouch(point); break;
                case 2: runtime.EndCardTouch(point); break;
                case 3: runtime.CancelLower(); runtime.recruitFinger = false; runtime.groupPress = 0; runtime.tilePress = false; runtime.CancelEconomyPress(); break;
            }
            return 0;
        }

        void OnDestroy()
        {
            if (webCardTouchOwner != this) return;
            AshAndIronUnbindCardTouch();
            webCardTouchOwner = null;
        }
#endif
    }
}

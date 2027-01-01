using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-434: the four group buttons at the right end of the awareness row (FirstMatchHud.GroupSlot). A tap on an empty place saves the
    // selection there, a tap on a group selects it and a second tap moves the camera to it.
    // Hold to replace, or swipe up from the button to add the selected combat units.
    public sealed partial class FirstMatchRuntime
    {
        public const float GroupHoldSeconds = .5f, GroupFlashSeconds = .6f;
        public const string GroupHow = "Select units, then tap a group number.";
        int groupPress, groupTap, groupAdd, groupFlash; float groupPressTime, groupFlashUntil; Vector2 groupPressPoint; Rect groupPressBounds; // 1..4, 0 = none; presentation only
        bool groupHeld, groupSwipe;

        bool GroupsShown => state != null && !placing.Active && sheet == SheetKind.None && !menuOpen && state.outcome.Length == 0;

        Rect GroupRect(HudLayout h, int number) => FirstMatchHud.GroupSlot(FirstMatchHud.AwarenessRow(h), number - 1);

        int GroupAt(Vector2 pixel)
        {
            if (!GroupsShown || (flow != null && flow.Blocking)) return 0;
            var h = Hud();
            for (int n = 1; n <= ArmyGroupCount; n++) if (h.ToPixels(GroupRect(h, n)).Contains(pixel)) return n;
            return 0;
        }

        // A selection that a group can hold: at least one own unit (a building is not one).
        bool GroupableSelection
        {
            get
            {
                var view = MatchView;
                foreach (int id in FirstMatchSelection.Current(selectedGroup, selected)) if (TryGroupUnit(view, id, out _)) return true;
                return false;
            }
        }

        bool GroupDown(Vector2 pixel)
        {
            int n = GroupAt(pixel);
            if (n == 0) return false;
            groupPress = n; groupPressTime = Time.unscaledTime; groupPressPoint = pixel; groupPressBounds = Hud().ToPixels(GroupRect(Hud(), n)); groupHeld = groupSwipe = false;
            return true;
        }

        // Leave through the top before the hold fires. The swipe owns the contact until release or cancellation.
        void GroupMove(Vector2 pixel)
        {
            if (groupPress == 0) return;
            if (!GroupsShown || (flow != null && flow.Blocking)) { groupPress = 0; return; }
            var rect = groupPressBounds;
            if (!groupSwipe && LowerPress.Near(rect, pixel, Mathf.Min(LowerTouchSlop, rect.height * .1f))) return;
            if (!groupHeld && pixel.x >= rect.xMin && pixel.x < rect.xMax && pixel.y >= rect.yMax &&
                (groupSwipe || Time.unscaledTime - groupPressTime < GroupHoldSeconds))
                groupSwipe = true;
            else groupPress = 0;
        }

        void GroupUp(Vector2 pixel)
        {
            GroupMove(pixel);
            if (groupPress > 0 && !groupHeld)
            {
                if (!groupSwipe) groupTap = groupPress;
                else if (pixel.y - groupPressPoint.y >= Hud().ControlH * Hud().Scale)
                    groupAdd = groupPress;
            }
            groupPress = 0;
        }

        // Editor, Android and desktop input; a Web touch arrives through the card's browser bridge (BeginCardTouch).
        void GroupInput()
        {
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                if (Input.touchCount > 1 || t.phase == TouchPhase.Canceled) { groupPress = 0; tilePress = false; }
                else if (t.phase == TouchPhase.Began) { if (!GroupDown(t.position)) ArmyTileDown(t.position); } // AI-306: the portraits press the same way
                else if (t.phase == TouchPhase.Ended) { GroupUp(t.position); ArmyTileUp(t.position); }
                else { GroupMove(t.position); ArmyTileMove(t.position); }
            }
            else if (Time.unscaledTime - lastTouch > TouchMouseQuiet)
            {
                var point = (Vector2)Input.mousePosition;
                if (Input.GetMouseButtonDown(0)) { if (!GroupDown(point)) ArmyTileDown(point); }
                else if (Input.GetMouseButtonUp(0)) { GroupUp(point); ArmyTileUp(point); }
                else if (Input.GetMouseButton(0)) { GroupMove(point); ArmyTileMove(point); }
            }
        }

        // Once a frame: the hold that replaces, and the tap that waited for the game's own frame.
        void GroupFrame()
        {
            if (!GroupsShown) { groupPress = groupTap = groupAdd = 0; return; }
            if (groupPress > 0 && !groupHeld && !groupSwipe && Time.unscaledTime - groupPressTime >= GroupHoldSeconds && CanUseGroups && GroupableSelection)
            {
                groupHeld = true;
                SaveGroup(groupPress);
            }
            if (groupAdd > 0)
            {
                int slot = groupAdd; groupAdd = 0;
                if (AddSelectedTroops(slot))
                {
                    sound?.Play(SoundCue.UiTap);
                    groupFlash = slot; groupFlashUntil = Time.unscaledTime + GroupFlashSeconds;
                    GroupSay("Group " + slot + ": " + Group(slot).Count + " units.");
                }
            }
            if (groupTap == 0) return;
            int n = groupTap; groupTap = 0;
            sound?.Play(SoundCue.UiTap);
            if (!CanUseGroups) { GroupSay(PausedGroups); return; }
            var info = Group(n);
            if (info.Count == 0) { if (GroupableSelection) SaveGroup(n); else GroupSay(GroupHow); return; }
            var result = Select(n);
            if (result == GroupSelectResult.Centre) CentreArmyGroup(n);
            else if (result == GroupSelectResult.Selected) notice = "Group " + n + " selected.";
            else GroupSay("Group " + n + " is aboard a ship.");
            Debug.Log("AI434_GROUP_TAP n=" + n + " result=" + result + " count=" + Group(n).Count + " tick=" + state.tick);
        }

        const string PausedGroups = "Tap RESUME to use groups.";
        void GroupSay(string text) { notice = text; toast.Info(text, Time.unscaledTime); }

        void SaveGroup(int n)
        {
            bool replaced = Group(n).Count > 0;
            Assign(n);
            holdHintUntil = 0f; // AI-443: the player has found it
            int count = Group(n).Count;
            groupFlash = n; groupFlashUntil = Time.unscaledTime + GroupFlashSeconds;
            GroupSay("Group " + n + (replaced ? " replaced: " : " saved: ") + count + (count == 1 ? " unit." : " units."));
            Debug.Log("AI434_GROUP_SAVE n=" + n + " count=" + count + " replaced=" + (replaced ? 1 : 0) + " tick=" + state.tick);
        }

        GUIStyle groupNumberStyle, groupCountStyle;

        void DrawGroups(HudLayout h)
        {
            if (!GroupsShown) return;
            if (groupNumberStyle == null)
            {
                groupNumberStyle = new GUIStyle(statusStyle) { alignment = TextAnchor.UpperLeft };
                groupCountStyle = new GUIStyle(statusStyle) { alignment = TextAnchor.LowerRight, normal = { textColor = Color.white } };
            }
            groupNumberStyle.fontSize = groupCountStyle.fontSize = FirstMatchHud.FontUnits(h.CssScale);
            bool groupable = GroupableSelection;
            for (int n = 1; n <= ArmyGroupCount; n++)
            {
                var r = GroupRect(h, n);
                var info = Group(n);
                if (info.Count == 0)
                {
                    DrawEmptyGroup(r, n, h.CssScale, groupable);
                }
                else
                {
                    if (info.IsSelected) GUI.DrawTexture(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), armTexture);
                    DrawPiece(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2));
                    float icon = r.width * .72f;
                    if (info.MainKind != null) DrawQueuePortrait(new Rect(r.center.x - icon * .5f, r.center.y - icon * .5f - 3, icon, icon + 6), info.MainKind);
                    GUI.Label(new Rect(r.x + 4, r.y + 1, r.width - 8, r.height - 2), n.ToString(), groupNumberStyle);
                    GUI.Label(new Rect(r.x + 2, r.y + 2, r.width - 6, r.height - 4), info.Count.ToString(), groupCountStyle);
                }
                if (groupPress == n && !groupSwipe) ReadyEdge(r);
                // The hold fills the button from below; a saved group is framed for a moment.
                if (groupPress == n && !groupHeld && !groupSwipe && groupable)
                {
                    float f = Mathf.Clamp01((Time.unscaledTime - groupPressTime) / GroupHoldSeconds);
                    GUI.DrawTexture(new Rect(r.x, r.yMax - r.height * f, r.width, r.height * f), boxFillTexture);
                }
                if (groupFlash == n && Time.unscaledTime < groupFlashUntil)
                {
                    GUI.DrawTexture(new Rect(r.x, r.y, r.width, 3), armTexture); GUI.DrawTexture(new Rect(r.x, r.yMax - 3, r.width, 3), armTexture);
                    GUI.DrawTexture(new Rect(r.x, r.y, 3, r.height), armTexture); GUI.DrawTexture(new Rect(r.xMax - 3, r.y, 3, r.height), armTexture);
                }
            }
            DrawHoldHint(h);
        }
    }
}

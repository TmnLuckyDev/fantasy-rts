using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-434: the four group buttons at the right end of the awareness row (FirstMatchHud.GroupSlot). A tap on an empty place saves the
    // selection there, a tap on a group selects it and a second tap moves the camera to it; only holding a button replaces a group.
    public sealed partial class FirstMatchRuntime
    {
        public const float GroupHoldSeconds = .5f, GroupFlashSeconds = .6f;
        public const string GroupHow = "Select units, then tap a group number.";
        int groupPress, groupTap, groupFlash; float groupPressTime, groupFlashUntil; Vector2 groupPressPoint; // 1..4, 0 = none; presentation only
        bool groupHeld;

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
            groupPress = n; groupPressTime = Time.unscaledTime; groupPressPoint = pixel; groupHeld = false;
            return true;
        }

        // Sliding off the button gives it up.
        void GroupMove(Vector2 pixel)
        {
            if (groupPress > 0 && GroupAt(pixel) != groupPress) groupPress = 0;
        }

        void GroupUp(Vector2 pixel)
        {
            GroupMove(pixel);
            if (groupPress > 0 && !groupHeld) groupTap = groupPress;
            groupPress = 0;
        }

        // Editor, Android and desktop input; a Web touch arrives through the card's browser bridge (BeginCardTouch).
        void GroupInput()
        {
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                if (Input.touchCount > 1 || t.phase == TouchPhase.Canceled) groupPress = 0;
                else if (t.phase == TouchPhase.Began) GroupDown(t.position);
                else if (t.phase == TouchPhase.Ended) GroupUp(t.position);
                else GroupMove(t.position);
            }
            else if (Time.unscaledTime - lastTouch > TouchMouseQuiet)
            {
                var point = (Vector2)Input.mousePosition;
                if (Input.GetMouseButtonDown(0)) GroupDown(point);
                else if (Input.GetMouseButtonUp(0)) GroupUp(point);
                else if (Input.GetMouseButton(0)) GroupMove(point);
            }
        }

        // Once a frame: the hold that replaces, and the tap that waited for the game's own frame.
        void GroupFrame()
        {
            if (!GroupsShown) { groupPress = groupTap = 0; return; }
            if (groupPress > 0 && !groupHeld && Time.unscaledTime - groupPressTime >= GroupHoldSeconds && CanUseGroups && GroupableSelection)
            {
                groupHeld = true;
                SaveGroup(groupPress);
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
            int count = Group(n).Count;
            groupFlash = n; groupFlashUntil = Time.unscaledTime + GroupFlashSeconds;
            GroupSay("Group " + n + (replaced ? " replaced: " : " saved: ") + count + (count == 1 ? " unit." : " units."));
            Debug.Log("AI434_GROUP_SAVE n=" + n + " count=" + count + " replaced=" + (replaced ? 1 : 0) + " tick=" + state.tick);
        }

        GUIStyle groupNumberStyle, groupCountStyle, groupEmptyStyle;
        Texture2D groupQuiet;

        void DrawGroups(HudLayout h)
        {
            if (!GroupsShown) return;
            if (groupNumberStyle == null)
            {
                groupNumberStyle = new GUIStyle(statusStyle) { alignment = TextAnchor.UpperLeft };
                groupCountStyle = new GUIStyle(statusStyle) { alignment = TextAnchor.LowerRight, normal = { textColor = Color.white } };
                groupEmptyStyle = new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter };
                groupQuiet = Solid(new Color(.07f, .12f, .13f, .45f));
            }
            groupNumberStyle.fontSize = groupCountStyle.fontSize = groupEmptyStyle.fontSize = FirstMatchHud.FontUnits(h.Scale);
            for (int n = 1; n <= ArmyGroupCount; n++)
            {
                var r = GroupRect(h, n);
                var info = Group(n);
                if (info.Count == 0)
                {
                    GUI.DrawTexture(r, groupQuiet);
                    var keep = GUI.color; GUI.color = new Color(1f, 1f, 1f, .55f);
                    GUI.Label(r, n.ToString(), groupEmptyStyle); GUI.color = keep;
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
                // The hold fills the button from below; a saved group is framed for a moment.
                if (groupPress == n && !groupHeld && GroupableSelection)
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
        }
    }
}

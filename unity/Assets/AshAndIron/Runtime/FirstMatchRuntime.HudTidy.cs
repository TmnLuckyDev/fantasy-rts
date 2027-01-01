using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-443: draws the tidier phone HUD (minimap rim, mixed-army portraits, empty group buttons, the first-time hint and the
    // blocked-ground mark). Presentation only; works on the view-fed state of an online seat as on a local match.
    public sealed partial class FirstMatchRuntime
    {
        Texture2D miniGold, miniRimDark, tileShade, slotDark, crossArt;
        GUIStyle tileCountStyle, totalStyle, slotNumberStyle, slotPlusStyle, holdHintStyle;
        readonly List<FirstMatchHudTidy.Kind> armyKinds = new List<FirstMatchHudTidy.Kind>();
        float holdHintUntil, blockedUntil, blockedStart; Vector2 blockedAt; bool holdHintSeen;
        readonly HashSet<int> holdHintTouches = new HashSet<int>();
        int holdHintDismissedFrame = -1;
        Rect holdHintDismissedRect;

        static Rect MiniInner(Rect r) => new Rect(r.x + FirstMatchHud.MiniBigBorder, r.y + FirstMatchHud.MiniBigBorder, r.width - 2 * FirstMatchHud.MiniBigBorder, r.height - 2 * FirstMatchHud.MiniBigBorder);

        void DrawMiniRim(Rect r)
        {
            miniGold ??= Solid(new Color(.86f, .68f, .32f, 1f)); miniRimDark ??= Solid(new Color(.05f, .04f, .03f, 1f));
            GUI.DrawTexture(r, miniRimDark);
            GUI.DrawTexture(new Rect(r.x + 1, r.y + 1, r.width - 2, r.height - 2), miniGold);
            GUI.DrawTexture(MiniInner(r), miniRimDark);
        }

        void DrawArmyTiles(HudLayout h, List<int> group)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (tileCountStyle == null)
            {
                tileCountStyle = new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, padding = new RectOffset(), clipping = TextClipping.Overflow, normal = { textColor = Color.white } };
                totalStyle = new GUIStyle(tileCountStyle) { normal = { textColor = new Color(1f, .84f, .48f) } };
                tileShade = Solid(new Color(.02f, .03f, .03f, .82f));
            }
            int font = FirstMatchHud.FontUnits(h.CssScale);
            tileCountStyle.fontSize = totalStyle.fontSize = font;
            FirstMatchHudTidy.Tally(state, group, armyKinds);
            var plan = FirstMatchHudTidy.PlanTiles(h, armyKinds.Count);
            int total = 0;
            foreach (var kind in armyKinds) total += kind.Count;
            int first = plan.More ? armyPage % FirstMatchHudTidy.Pages(plan) * plan.Shown : 0, rest = total;
            for (int i = 0; i < plan.Shown && first + i < armyKinds.Count; i++)
            {
                var r = FirstMatchHudTidy.Tile(plan, i);
                var kind = armyKinds[first + i];
                rest -= kind.Count;
                DrawPiece(r);
                float side = r.width - 2;
                DrawTileArt(new Rect(r.x + 1, r.y + 1, side, Mathf.Min(side, r.height - 2)), kind.Name);
                string count = kind.Count.ToString();
                float w = tileCountStyle.CalcSize(new GUIContent(count)).x + 4, tall = font + 1f;
                var tag = new Rect(r.xMax - w - 1, r.yMax - tall - 1, w, tall);
                GUI.DrawTexture(tag, tileShade); GUI.Label(tag, count, tileCountStyle);
                if (tilePress && tilePressKind == kind.Name) GUI.DrawTexture(r, boxFillTexture);
            }
            if (plan.More)
            {
                var r = FirstMatchHudTidy.Tile(plan, plan.Shown);
                DrawPiece(r); GUI.Label(r, "+" + rest, tileCountStyle);
                if (tilePress && tilePressKind == null) GUI.DrawTexture(r, boxFillTexture);
            }
            if (plan.Total.width <= 0) return;
            GUI.Label(new Rect(plan.Total.x, plan.Total.y + 1, plan.Total.width, plan.Total.height * .5f), total.ToString(), totalStyle);
            GUI.Label(new Rect(plan.Total.x, plan.Total.y + plan.Total.height * .5f - 1, plan.Total.width, plan.Total.height * .5f), "units", tileCountStyle);
        }

        // ---- AI-306: a tap on a portrait keeps only that kind selected ----
        bool tilePress, tileTapped; string tilePressKind, tileTapKind; Rect tilePressRect; int armyPage; // kind null = the "+N" cell; presentation only

        bool ArmyTilesShown => state != null && !placing.Active && sheet == SheetKind.None && !menuOpen && state.outcome.Length == 0 &&
            (flow == null || !flow.Blocking) && enemySel <= 0 && FirstMatchGroup.IsGroup(selectedGroup);

        bool ArmyTileDown(Vector2 pixel)
        {
            tilePress = false;
            if (!ArmyTilesShown) return false;
            var h = Hud();
            if (!h.ToPixels(h.Selection).Contains(pixel)) return false;
            FirstMatchHudTidy.Tally(state, selectedGroup, armyKinds);
            if (armyKinds.Count < 2) return false;
            var plan = FirstMatchHudTidy.PlanTiles(h, armyKinds.Count);
            int first = plan.More ? armyPage % FirstMatchHudTidy.Pages(plan) * plan.Shown : 0;
            for (int i = 0; i < plan.Shown + (plan.More ? 1 : 0); i++)
            {
                var r = h.ToPixels(FirstMatchHudTidy.TileTarget(h, plan, i));
                if (!r.Contains(pixel) || (i < plan.Shown && first + i >= armyKinds.Count)) continue;
                tilePress = true; tilePressRect = r; tilePressKind = i < plan.Shown ? armyKinds[first + i].Name : null;
                return true;
            }
            return false;
        }

        // Sliding off the portrait gives it up.
        void ArmyTileMove(Vector2 pixel)
        {
            if (tilePress && !LowerPress.Near(tilePressRect, pixel, LowerTouchSlop)) tilePress = false;
        }

        // The kind was fixed at the press: units that die before the release may move the portraits, never the choice.
        void ArmyTileUp(Vector2 pixel)
        {
            ArmyTileMove(pixel);
            if (tilePress) { tileTapped = true; tileTapKind = tilePressKind; }
            tilePress = false;
        }

        // Once a frame, like the group buttons.
        void ArmyTileFrame()
        {
            if (!tileTapped) return;
            tileTapped = false;
            if (!ArmyTilesShown) return;
            sound?.Play(SoundCue.UiTap);
            if (tileTapKind == null) { armyPage++; return; }
            KeepKind(tileTapKind);
        }

        void KeepKind(string kind)
        {
            if (!SelectGate()) return;
            var ids = FirstMatchSelection.Current(selectedGroup, selected).FindAll(id => { var u = Find(id); return u != null && u.team == 0 && u.hp > 0 && u.kind == kind; });
            if (ids.Count == 0) return; // the last of them fell under the finger
            CancelMouseGestures(); Disarm(); CloseUnitMenus(); cardTab = ""; siteSel = enemySel = -1;
            FirstMatchSelection.Commit(ids, ref selected, selectedGroup);
            notice = FirstMatchSelection.Counts(state, ids) + " selected.";
            Debug.Log("AI306_KIND_TAP kind=" + kind.Replace(' ', '_') + " units=" + ids.Count + " tick=" + state.tick);
        }

        void DrawTileArt(Rect rect, string kind)
        {
            if (!queuePortraits.TryGetValue(kind, out var item))
                queuePortraits[kind] = item = new MatchUnit { kind = kind, team = FirstMatchRaces.PlayerTeam };
            var icon = presentation?.Portrait(item);
            if (icon != null) GUI.DrawTexture(rect, icon, ScaleMode.ScaleToFit, true);
            else GUI.Label(rect, kind.Substring(0, Mathf.Min(2, kind.Length)), tileCountStyle);
        }

        // An empty place is a button too: dark riveted tile in a bronze frame, the number large, a "+" under it.
        void DrawEmptyGroup(Rect r, int number, float scale, bool ready)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (slotNumberStyle == null)
            {
                slotNumberStyle = new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, padding = new RectOffset(), clipping = TextClipping.Overflow, normal = { textColor = new Color(.98f, .9f, .7f) } };
                slotPlusStyle = new GUIStyle(slotNumberStyle) { normal = { textColor = new Color(.95f, .74f, .36f) } };
                slotDark = Solid(new Color(.07f, .1f, .11f, 1f));
            }
            int font = FirstMatchHud.FontUnits(scale);
            slotNumberStyle.fontSize = Mathf.RoundToInt(font * 1.45f); slotPlusStyle.fontSize = Mathf.RoundToInt(font * 1.2f);
            DrawPiece(r);
            GUI.DrawTexture(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), slotDark);
            for (int i = 0; i < 4; i++) GUI.DrawTexture(new Rect((i & 1) == 0 ? r.x + 5 : r.xMax - 8, (i & 2) == 0 ? r.y + 5 : r.yMax - 8, 3, 3), bronzeHighlight);
            GUI.Label(new Rect(r.x, r.y + r.height * .1f, r.width, r.height * .5f), number.ToString(), slotNumberStyle);
            var keep = GUI.color; GUI.color = new Color(1f, 1f, 1f, ready ? 1f : .6f);
            GUI.Label(new Rect(r.x, r.y + r.height * .58f, r.width, r.height * .34f), "+", slotPlusStyle);
            GUI.color = keep;
        }

        bool ArmySelected
        {
            get
            {
                var view = MatchView;
                foreach (int id in FirstMatchSelection.Current(selectedGroup, selected))
                    if (TryGroupUnit(view, id, out var unit) && FirstMatchRaces.Of(unit.Kind).Role != Role.Worker && FirstMatchRaces.Of(unit.Kind).Role != Role.Scout) return true;
                return false;
            }
        }

        bool AnyGroupSaved { get { for (int n = 1; n <= ArmyGroupCount; n++) if (Group(n).Count > 0) return true; return false; } }

        bool HoldHintEligible => !IsPractice && armed.Length == 0 && !toast.Active(Time.unscaledTime) && DeselectShown && GroupsShown && !paused && ArmySelected && ArmyShortcutCount() == 0 && !SkillStripShown; // AI-301i: the hero's skill row has that place; AI-475: never a second box beside an answer or the armed banner
        bool HoldHintVisible => Time.unscaledTime < holdHintUntil && HoldHintEligible;

        bool ConsumeHoldHint(Vector2 pixel, HudLayout h)
        {
            if (!HoldHintVisible) return false;
            var rect = FirstMatchHudTidy.HintRect(h, selectMode);
            if (!h.ToPixels(rect).Contains(pixel)) return false;
            holdHintUntil = 0f;
            holdHintDismissedFrame = Time.frameCount;
            holdHintDismissedRect = rect;
            return true;
        }

        bool HoldHintGuiHit(HudLayout h, Vector2 point) =>
            (HoldHintVisible && FirstMatchHudTidy.HintRect(h, selectMode).Contains(point)) ||
            (holdHintDismissedFrame == Time.frameCount && holdHintDismissedRect.Contains(point));

        // Keep only the claimed finger out of the arbiter until lift. An existing world gesture keeps its own start.
        void FilterHoldHintTouches(HudLayout h)
        {
            for (int i = 0; i < touchFrame.Count; )
            {
                var t = touchFrame[i];
                if (t.Phase == TouchPhase.Began)
                {
                    holdHintTouches.Remove(t.Id);
                    if (ConsumeHoldHint(t.Pos, h)) holdHintTouches.Add(t.Id);
                }
                if (!holdHintTouches.Contains(t.Id)) { i++; continue; }
                if (!t.Live) holdHintTouches.Remove(t.Id);
                touchFrame.RemoveAt(i);
            }
        }

        // Once per install, the first time soldiers are selected while a place is free.
        bool HoldHintDue()
        {
            if (!HoldHintEligible) return false;
            float now = Time.unscaledTime;
            if (!holdHintSeen)
            {
                holdHintSeen = true;
                if (PlayerPrefs.GetInt(FirstMatchHudTidy.HintSeenKey, 0) == 0 && !AnyGroupSaved)
                {
                    holdHintUntil = now + FirstMatchHudTidy.HintSeconds;
                    PlayerPrefs.SetInt(FirstMatchHudTidy.HintSeenKey, 1); PlayerPrefs.Save();
                }
            }
            return now < holdHintUntil;
        }

        // The painted rectangle is also the press target.
        void DrawHoldHint(HudLayout h)
        {
            if (Event.current.type != EventType.Repaint || !HoldHintDue()) return;
            holdHintStyle ??= new GUIStyle(bannerStyle) { wordWrap = true };
            holdHintStyle.fontSize = FirstMatchHud.FontUnits(h.CssScale);
            GUI.Box(FirstMatchHudTidy.HintRect(h, selectMode), Say(FirstMatchHudTidy.HintText), holdHintStyle);
        }

        // An accepted walk that nobody can finish gets the cross instead of the move marker.
        void MarkOrder(string order, int[] ids, int x, int y, int toX, int toY) // AI-446: (toX, toY) is the cell the order went to
        {
            bool walk = order == "Move" || order == "Advance";
            if (walk && FirstMatchHudTidy.NobodyReaches(state, ids, toX, toY)) AddBlockedMark(x, y);
            else AddOrderMark(x, y, order == "Attack" || order == "Advance");
        }

        bool MarkBlocked(string message, int x, int y)
        {
            if (!FirstMatchHudTidy.SpotRefused(message)) return false;
            AddBlockedMark(x, y);
            return true;
        }

        void AddBlockedMark(int x, int y)
        {
            blockedAt = MarkSpot(x, y); blockedStart = Time.unscaledTime; blockedUntil = blockedStart + FirstMatchHudTidy.BlockedLife;
            combatHud.ClearMarks();
        }

        // Over the world (IMGUI), so no tree or rock can hide it.
        void DrawBlockedMark(HudLayout h, Rect land)
        {
            float now = Time.unscaledTime;
            if (now >= blockedUntil) return;
            var p = CombatPoint(h, blockedAt.x, blockedAt.y, 0f); var centre = new Vector2(p.x, p.y);
            if (p.z <= 0 || !land.Contains(centre)) return;
            float age = Mathf.Clamp01((now - blockedStart) / FirstMatchHudTidy.BlockedLife);
            float side = FirstMatchHudTidy.BlockedSize * Mathf.Lerp(1.45f, 1f, Mathf.Clamp01(age * 5f));
            if (crossArt == null) crossArt = FirstMatchCombatHud.MakeTexture(FirstMatchHudTidy.CrossPixels(), FirstMatchHudTidy.BlockedTextureSize);
            var keep = GUI.color; GUI.color = new Color(1f, 1f, 1f, FirstMatchCombatHud.MarkAlpha(age));
            GUI.DrawTexture(new Rect(centre.x - side / 2, centre.y - side / 2, side, side), crossArt);
            GUI.color = keep;
        }
    }
}

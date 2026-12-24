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
        GUIStyle tileCountStyle, totalStyle, tileHintStyle, slotNumberStyle, slotPlusStyle, holdHintStyle;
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
                tileHintStyle = new GUIStyle(tileCountStyle) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Normal, normal = { textColor = statusStyle.normal.textColor } };
                tileShade = Solid(new Color(.02f, .03f, .03f, .82f));
            }
            int font = FirstMatchHud.FontUnits(h.Scale);
            tileCountStyle.fontSize = totalStyle.fontSize = tileHintStyle.fontSize = font;
            FirstMatchHudTidy.Tally(state, group, armyKinds);
            var plan = FirstMatchHudTidy.PlanTiles(h, armyKinds.Count);
            int total = 0, rest = 0;
            for (int i = 0; i < armyKinds.Count; i++) { total += armyKinds[i].Count; if (i >= plan.Shown) rest += armyKinds[i].Count; }
            for (int i = 0; i < plan.Shown; i++)
            {
                var r = FirstMatchHudTidy.Tile(plan, i);
                DrawPiece(r);
                float side = r.width - 2;
                DrawTileArt(new Rect(r.x + 1, r.y + 1, side, Mathf.Min(side, r.height - 2)), armyKinds[i].Name);
                string count = armyKinds[i].Count.ToString();
                float w = tileCountStyle.CalcSize(new GUIContent(count)).x + 4, tall = font + 1f;
                var tag = new Rect(r.xMax - w - 1, r.yMax - tall - 1, w, tall);
                GUI.DrawTexture(tag, tileShade); GUI.Label(tag, count, tileCountStyle);
            }
            if (plan.More)
            {
                var r = FirstMatchHudTidy.Tile(plan, plan.Shown);
                DrawPiece(r); GUI.Label(r, "+" + rest, tileCountStyle);
            }
            GUI.Label(new Rect(plan.Total.x, plan.Total.y + 1, plan.Total.width, plan.Total.height * .5f), total.ToString(), totalStyle);
            GUI.Label(new Rect(plan.Total.x, plan.Total.y + plan.Total.height * .5f - 1, plan.Total.width, plan.Total.height * .5f), "units", tileCountStyle);
            GUI.Label(plan.Hint, FirstMatchGroup.Panel2(desktopInput), tileHintStyle);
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

        bool HoldHintEligible => DeselectShown && GroupsShown && !paused && ArmySelected;
        bool HoldHintVisible => Time.unscaledTime < holdHintUntil && HoldHintEligible;

        bool ConsumeHoldHint(Vector2 pixel, HudLayout h)
        {
            if (!HoldHintVisible) return false;
            var rect = FirstMatchHudTidy.HintRect(h);
            if (!h.ToPixels(rect).Contains(pixel)) return false;
            holdHintUntil = 0f;
            holdHintDismissedFrame = Time.frameCount;
            holdHintDismissedRect = rect;
            return true;
        }

        bool HoldHintGuiHit(HudLayout h, Vector2 point) =>
            (HoldHintVisible && FirstMatchHudTidy.HintRect(h).Contains(point)) ||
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
            holdHintStyle.fontSize = FirstMatchHud.FontUnits(h.Scale);
            GUI.Box(FirstMatchHudTidy.HintRect(h), Say(FirstMatchHudTidy.HintText), holdHintStyle);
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

using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public enum PlacePressEvent { None, Held, Released, Dropped }

    // AI-432: the one finger that places a building. It starts on the land as the only finger and is followed until it lifts
    // (Released), however long it rested and however far it went. A second finger or a system cancel drops it, and a finger
    // left on the screen afterwards never starts again. Pure and presentation-only.
    public sealed class FirstMatchPlacePress
    {
        int id;
        public bool Live { get; private set; }
        public Vector2 Start { get; private set; }
        public Vector2 Point { get; private set; }

        public PlacePressEvent Frame(IList<TouchSample> touches, System.Func<Vector2, bool> onHud)
        {
            if (!Live)
            {
                if (touches.Count != 1 || touches[0].Phase != TouchPhase.Began || onHud(touches[0].Pos)) return PlacePressEvent.None;
                id = touches[0].Id; Start = Point = touches[0].Pos; Live = true;
                return PlacePressEvent.Held;
            }
            bool mine = false, lifted = false, other = false;
            foreach (var t in touches)
            {
                if (t.Id != id) { other |= t.Live; continue; }
                mine = t.Phase != TouchPhase.Canceled; lifted = t.Phase == TouchPhase.Ended;
                if (mine) Point = t.Pos;
            }
            // The lift counts before a finger that lands in the same frame.
            if (mine && lifted) { Live = false; return PlacePressEvent.Released; }
            if (!mine || other) { Live = false; return PlacePressEvent.Dropped; }
            return PlacePressEvent.Held;
        }

        public void Reset() => Live = false;
    }

    public sealed partial class FirstMatchRuntime
    {
        public const string PlaceCanceled = "Canceled. Nothing built.";
        public const float FingerLift = 60f, CreepEdge = 40f, CreepDwell = .35f, CreepSpeed = .35f; // layout units, layout units, seconds, screen heights per second
        readonly FirstMatchPlacePress placePress = new FirstMatchPlacePress();
        bool pressOverHud;
        float creepSince = -1f;

        // The silhouette stands above the finger, so the finger does not hide it; it never goes under the top bar.
        Vector2 PlaceSpot(Vector2 finger)
        {
            var h = Hud();
            return new Vector2(finger.x, Mathf.Min(finger.y + FingerLift * h.Scale, Screen.height - h.TopPixels - 1));
        }

        // Press: a silhouette appears. Drag: it follows. Lift: the building is placed there through the ordinary world tap,
        // so every rule and notice is the same as for a mouse click.
        void PlaceFinger()
        {
            var ev = placePress.Frame(touchFrame, IsHud);
            if (ev == PlacePressEvent.None) { creepSince = -1f; return; }
            if (ev == PlacePressEvent.Dropped) { LiftPlacement(); Debug.Log("AI432_PLACE_DROP tick=" + state.tick); return; }
            var finger = placePress.Point; var at = PlaceSpot(finger);
            bool over = IsHud(finger) || IsHud(at) || !GroundHit(gameCamera.ScreenPointToRay(at), out var hit);
            if (ev == PlacePressEvent.Released)
            {
                LiftPlacement();
                if (over) { notice = PlaceCanceled; toast.Info(PlaceCanceled, Time.unscaledTime); Debug.Log("AI432_PLACE_CANCEL tick=" + state.tick); return; }
                TryWorldTap(at, false);
                placing.Set = false; // a red spot says why in the toast; the silhouette goes with the finger
                return;
            }
            pressOverHud = over;
            if (over) { placing.Set = false; }
            else if (GroundHit(gameCamera.ScreenPointToRay(at), out var spot)) placing.MoveTo(Mathf.RoundToInt(spot.point.x), Mathf.RoundToInt(spot.point.z));
            CreepCamera(finger);
        }

        void LiftPlacement() { placing.Set = false; pressOverHud = false; creepSince = -1f; }

        // A dragged silhouette that rests near an edge of the land moves the camera slowly that way. A tap never does.
        void CreepCamera(Vector2 finger)
        {
            var h = Hud(); float edge = CreepEdge * h.Scale;
            var dir = new Vector2(finger.x < edge ? -1 : finger.x > Screen.width - edge ? 1 : 0,
                finger.y > Screen.height - h.TopPixels - edge ? 1 : finger.y < h.BottomPixels + edge ? -1 : 0);
            float slop = FirstMatchGesture.TouchSlopFromDpi(Screen.dpi);
            if (dir == Vector2.zero || IsHud(finger) || (finger - placePress.Start).sqrMagnitude <= slop * slop) { creepSince = -1f; return; }
            if (creepSince < 0f) creepSince = Time.unscaledTime;
            if (Time.unscaledTime - creepSince >= CreepDwell) Pan(dir * (CreepSpeed * Screen.height * Mathf.Min(Time.unscaledDeltaTime, .1f)));
        }

        // Lifting over the HUD cancels; the box says so above the finger.
        void DrawPlaceCancel(HudLayout h)
        {
            if (!placePress.Live || !pressOverHud || !placing.Active) return;
            float inner = h.Width - h.InsetL - h.InsetR, tw = Mathf.Min(inner - 16, 260), th = 44;
            float x = Mathf.Clamp(placePress.Point.x / h.Scale - tw * .5f, h.InsetL + 8, h.Width - h.InsetR - 8 - tw);
            float y = Mathf.Clamp((Screen.height - placePress.Point.y) / h.Scale - th - 56, h.Top.yMax + 4, h.Stop.y - th - 4);
            GUI.Box(new Rect(x, y, tw, th), "Lift here to cancel", ghostBadStyle);
        }

        // AI-433: DESELECT while units or a building are selected. AI-432: while placing, STOP BUILDING stands there instead.
        bool DeselectShown => state != null && !placing.Active && sheet == SheetKind.None && !menuOpen && !overviewOpen && state.outcome.Length == 0
            && (FirstMatchSelection.Has(state, selectedGroup, selected) || siteSel > 0 || enemySel > 0 || DepositShown);

        // Development builds: ?stop=row shows the other tried place of STOP BUILDING (in the awareness row, which then hides).
        bool StopInRow => FirstMatchAtlasArt.DevBuild && (Application.absoluteURL ?? "").Contains("stop=row");

        // AI-460: something is selected, so the unit panel and the upper order row are up.
        bool PanelUp => FirstMatchSelection.Has(state, selectedGroup, selected) || siteSel > 0 || enemySel > 0 || DepositShown;
        bool SelectShown(HudLayout h) => h.SelectMode.width > 0 && (h.Short || selectMode) && state.outcome.Length == 0 && !paused && !placing.Active && sheet == SheetKind.None && !menuOpen && confirm.Length == 0;

        // A tap that selects raises the upper row where land was: for a moment its STOP and RETREAT ignore a second tap.
        public const float GrowGrace = .35f;
        bool panelWasUp; float panelUpAt = -1f;
        void TrackPanel(bool up) { if (up && !panelWasUp && Application.isPlaying) panelUpAt = Time.unscaledTime; panelWasUp = up; }
        bool JustGrewUnder(string id) => (id == FirstMatchCommandCard.Stop || id == FirstMatchCommandCard.Retreat) && Time.unscaledTime - panelUpAt < GrowGrace && panelUpAt >= 0f;

        // Reuse ARMY in the exit row only while there is a selection it can change.
        int ArmyShortcutCount()
        {
            if (!DeselectShown || paused || (flow != null && flow.Blocking)) return 0;
            if (SkillStripShown && ReadSkills() > FirstMatchKits.Slots) return 0; // AI-535: SKILL + beside three learned skills takes its room
            bool multi = FirstMatchGroup.IsGroup(selectedGroup);
            int count = 0, alreadySelected = 0;
            foreach (var unit in state.units)
            {
                if (unit.team != FirstMatchRaces.PlayerTeam || unit.hp <= 0 || !FirstMatchGroup.InArmy(unit)) continue;
                count++;
                if (multi ? selectedGroup.Contains(unit.id) : selected == unit.id) alreadySelected++;
            }
            int selectionCount = multi ? selectedGroup.Count : selected > 0 ? 1 : 0;
            return count == alreadySelected && count == selectionCount ? 0 : count;
        }

        Rect ArmyShortcutRect(HudLayout h)
        {
            float right = h.Deselect.xMin - h.GapX;
            float left = Mathf.Max(h.SelectMode.xMax + h.GapX, right - (SkillStripShown ? FirstMatchSkills.ArmyWidthFor(h, ReadSkills()) : 100f)); // AI-301i
            return new Rect(left, h.Deselect.y, Mathf.Max(0f, right - left), h.Deselect.height);
        }

        bool ArmyShortcutHit(HudLayout h, Vector2 pixel) =>
            h.ToPixels(ArmyShortcutRect(h)).Contains(pixel) && ArmyShortcutCount() > 0;

        bool ExitHit(Vector2 pixel)
        {
            if (placing.Active) return Hud().ToPixels(Hud().Stop).Contains(pixel);
            if (DeselectShown && SelectShown(Hud()) && Hud().ToPixels(Hud().SelectMode).Contains(pixel)) return true; // AI-460: SELECT ON over the land
            return SkillHit(pixel) || ArmyShortcutHit(Hud(), pixel) || DeselectShown && Hud().ToPixels(Hud().Deselect).Contains(pixel);
        }

        void DrawDeselect(HudLayout h)
        {
            int army = ArmyShortcutCount();
            if (army > 0) IconBtn(ArmyShortcutRect(h), Cased("ARMY\n(" + army + ")"), buttonStyle, FirstMatchHudIcons.Army, "army-shortcut", () => { if (ArmyShortcutCount() > 0) DispatchCardTap(FirstMatchCommandCard.Army, captured: true); });
            if (DeselectShown) IconBtn(h.Deselect, Cased(FirstMatchSelection.DeselectLabel), stopButtonStyle, FirstMatchHudIcons.Cancel, "deselect", Deselect);
        }

    }
}

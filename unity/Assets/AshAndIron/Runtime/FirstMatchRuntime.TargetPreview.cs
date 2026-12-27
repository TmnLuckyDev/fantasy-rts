using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchRuntime
    {
        struct TapPick
        {
            public int X, Y;
            public float Distance;
            public MatchUnit Nearest, ForcedSite, Cover;
        }

        struct TouchResolution
        {
            public MatchUnit Foundation, Site, Nearest;
            public bool Work, Crowded, OwnUnit, Guarded;
            public PointerOrder Order;
        }

        enum PreviewMark { None, Move, Attack, Gold, Wood, Stone, Build }

        struct TargetPreview
        {
            public PreviewMark Mark;
            public int Target, X, Y;
        }

        readonly List<TapBody> tapBodies = new List<TapBody>(32);
        readonly Dictionary<int, MatchUnit> tapBuildingLookup = new Dictionary<int, MatchUnit>(32);
        readonly List<int> singleTapSelection = new List<int>(1);
        TargetPreview targetPreview;
        static Texture2D targetRing, targetMove;

        List<int> TapSelection()
        {
            if (FirstMatchGroup.IsGroup(selectedGroup)) return selectedGroup;
            singleTapSelection.Clear();
            if (selected > 0) singleTapSelection.Add(selected);
            return singleTapSelection;
        }

        MatchUnit SiteAtTap(int x, int y, float unitDistance, MatchUnit forced)
        {
            var site = forced ?? FirstMatchPlacement.OwnBuildingAt(state, x, y);
            return site != null && unitDistance >= Vector2.Distance(new Vector2(site.x, site.y), new Vector2(x, y)) ? site : null;
        }

        // The contextual touch decision. The press draws it; only the ordinary release path applies it.
        TouchResolution ResolveTouch(TapPick pick, List<int> ids, PointerActors actors, Vector2 screen, float clock, float pixels, float slack)
        {
            int x = pick.X, y = pick.Y;
            var nearest = pick.Nearest;
            var tap = new TouchResolution { Nearest = nearest };
            var site = SiteAtTap(x, y, pick.Distance, pick.ForcedSite);
            if (FirstMatchPlacement.IsFoundation(site))
            {
                tap.Foundation = site;
                if (FirstMatchPlacement.CanResume(state, site, actors.Workers ? 1 : 0))
                    tap.Order = new PointerOrder { Kind = PointerOrderKind.Resume, X = site.x, Y = site.y, Target = site.id };
                return tap;
            }

            bool ownUnit = nearest != null && nearest.team == 0 && !FirstMatchSimulation.IsHeadquarters(nearest);
            if (actors.Workers && !(ownUnit && doubleTap.Pending(nearest.id, screen, clock, nearest.kind, pixels, slack)))
            {
                var work = FirstMatchPointer.Describe(state, actors, x, y, nearest, false);
                if (work.Kind == PointerOrderKind.Gather ||
                    ((work.Kind == PointerOrderKind.Repair || work.Kind == PointerOrderKind.Return) &&
                     (!ownUnit || pick.Distance >= Vector2.Distance(new Vector2(work.X, work.Y), new Vector2(x, y)))))
                {
                    tap.Order = work;
                    tap.Work = true;
                    return tap;
                }
            }

            tap.Site = SiteAtTap(x, y, nearest != null ? pick.Distance : 9f, pick.ForcedSite);
            if (tap.Site != null) return tap;

            var crowd = FirstMatchPointer.CrowdedEnemy(state, ids, nearest, EnemyUnitAt(x, y, pick.Cover), x, y);
            if (crowd != null) { tap.Nearest = nearest = crowd; tap.Crowded = true; }
            tap.OwnUnit = nearest != null && nearest.team == 0;
            bool hasSelection = FirstMatchSelection.Has(state, selectedGroup, selected);
            tap.Guarded = !tap.OwnUnit && hasSelection &&
                !FirstMatchTouchFlow.OrderAllowed(Time.unscaledTime, Mathf.Max(orderGuardUntil, sheetShut + FirstMatchTouchFlow.OrderGuardSeconds));
            if (!tap.OwnUnit && !tap.Guarded && hasSelection)
                tap.Order = FirstMatchPointer.Describe(state, actors, x, y, nearest, false);
            return tap;
        }

        bool TargetPreviewBlocked() => state == null || paused || state.outcome.Length > 0 || menuOpen ||
            sheet != SheetKind.None || overviewOpen || EconomyShown || placing.Active || selectMode ||
            armed.Length > 0 || confirm.Length > 0 || (flow != null && flow.Blocking);

        static bool TargetPreviewContact(FirstMatchTouch gesture, int count, TouchSample finger, float clock) =>
            count == 1 && finger.Live && !gesture.Multi && !gesture.BoxDragging &&
            gesture.Gesture.CanTap(finger.Pos.x, finger.Pos.y, clock);

        void UpdateTargetPreview()
        {
            if (TargetPreviewBlocked() || touchFrame.Count != 1) return;
            var finger = touchFrame[0];
            float clock = Time.unscaledTime;
            if (!TargetPreviewContact(touch, touchFrame.Count, finger, clock) || IsHud(finger.Pos)) return;
            if (!GroundHit(gameCamera.ScreenPointToRay(finger.Pos), out var hit)) return;
            int x = Mathf.RoundToInt(hit.point.x), y = Mathf.RoundToInt(hit.point.z);
            targetPreview = DescribeTargetPreview(x, y, finger.Pos, clock, FirstMatchTouchFlow.DoubleTapPixels(Screen.dpi),
                FirstMatchTouchFlow.Slack(Time.unscaledDeltaTime));
        }

        TargetPreview DescribeTargetPreview(int x, int y, Vector2 screen, float clock, float pixels, float slack)
        {
            var ids = TapSelection();
            var actors = FirstMatchPointer.Actors(state, ids);
            if (!actors.Any) return default;
            var pick = PickWorldTap(x, y, screen, false, false, false);
            var order = ResolveTouch(pick, ids, actors, screen, clock, pixels, slack).Order;
            // Black land always shows the same mark. The one exception is the own start mine and quarry: they are drawn there and a tap
            // gathers from them (a Gather order never names a deposit the seat does not know, FirstMatchPointer.DepositCellAt).
            if (!FirstMatchKnownDeposits.Explored(state, x, y) && order.Kind != PointerOrderKind.Gather)
                return new TargetPreview { Mark = PreviewMark.Move, X = x, Y = y };

            var preview = new TargetPreview { X = order.X, Y = order.Y, Target = order.Target };
            switch (order.Kind)
            {
                case PointerOrderKind.Move: preview.Mark = PreviewMark.Move; break;
                case PointerOrderKind.Attack: preview.Mark = PreviewMark.Attack; break;
                case PointerOrderKind.Gather:
                    var cell = FirstMatchPointer.GatherCell(state, order);
                    preview.X = cell.x; preview.Y = cell.y; preview.Target = 0;
                    preview.Mark = order.X == 0 ? PreviewMark.Gold : order.X == 1 ? PreviewMark.Wood : PreviewMark.Stone;
                    break;
                case PointerOrderKind.Repair:
                case PointerOrderKind.Resume: preview.Mark = PreviewMark.Build; break;
            }
            return preview;
        }

        void DrawTargetPreview(HudLayout hud)
        {
            if (Event.current.type != EventType.Repaint || targetPreview.Mark == PreviewMark.None || TargetPreviewBlocked()) return;
            var feet = new Vector2(targetPreview.X, targetPreview.Y);
            if (targetPreview.Target > 0 && presentation != null && presentation.TryGetRenderedPosition(targetPreview.Target, out var rendered))
                feet = rendered;
            var center = gameCamera.WorldToScreenPoint(new Vector3(feet.x, .08f, feet.y));
            if (center.z <= 0f || IsHud(center)) return;
            bool move = targetPreview.Mark == PreviewMark.Move;
            float size = move ? 10f : Mathf.Clamp(Screen.height / (2f * gameCamera.orthographicSize * hud.Scale) * 1.4f, 20f, 48f);
            float height = move ? size : size * .72f;
            var rect = new Rect(center.x / hud.Scale - size / 2f, (Screen.height - center.y) / hud.Scale - height / 2f, size, height);
            var color = GUI.color;
            switch (targetPreview.Mark)
            {
                case PreviewMark.Attack: GUI.color = new Color(1f, .29f, .23f); break;
                case PreviewMark.Gold: GUI.color = new Color(1f, .79f, .27f); break;
                case PreviewMark.Wood: GUI.color = new Color(.42f, .86f, .38f); break;
                case PreviewMark.Stone: GUI.color = new Color(.75f, .77f, .80f); break;
                case PreviewMark.Build: GUI.color = new Color(.35f, .70f, 1f); break;
                default: GUI.color = new Color(.84f, .85f, .83f); break;
            }
            GUI.DrawTexture(rect, move ? targetMove : targetRing);
            GUI.color = color;
        }

        static void PrepareTargetPreview()
        {
            if (targetRing == null) targetRing = MakePreviewTexture(false);
            if (targetMove == null) targetMove = MakePreviewTexture(true);
        }

        static Texture2D MakePreviewTexture(bool move)
        {
            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                var p = new Vector2(x + .5f - size / 2f, y + .5f - size / 2f);
                float edge = move ? Mathf.Abs(p.x) + Mathf.Abs(p.y) - 12f : Mathf.Abs(p.magnitude - 12f) - 1.15f;
                float light = Mathf.Clamp01(.5f - edge);
                float alpha = Mathf.Clamp01(1.7f - edge);
                texture.SetPixel(x, y, new Color(light, light, light, alpha * .9f));
            }
            texture.Apply(false, true);
            return texture;
        }
    }
}

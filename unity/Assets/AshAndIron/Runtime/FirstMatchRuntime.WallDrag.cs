using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    using AshAndIron.Game.View;

    // AI-416: what became of a wall drag this frame. Pure and presentation-only.
    //   Update() with the drag alive (the line shows, or the finger is over the HUD), Release() when the finger lifts,
    //   Lost() once a frame afterwards: true = a live drag vanished without a release (second finger, system cancel, right click).
    public sealed class FirstMatchWallDrag
    {
        bool seen;
        public bool Live { get; private set; }
        public bool OverHud { get; private set; }
        public void Update(bool overHud) { Live = seen = true; OverHud = overHud; }
        public void Release() => Reset();
        public bool Lost()
        {
            bool lost = Live && !seen;
            seen = false;
            if (lost) Reset();
            return lost;
        }
        public void Reset() { Live = OverHud = seen = false; }
    }

    public sealed partial class FirstMatchRuntime
    {
        public const string WallCanceled = "Wall canceled. Nothing built.";
        readonly FirstMatchWallDrag wallDrag = new FirstMatchWallDrag();
        string wallCount = "";

        bool PlacingWall => placing.Active && FirstMatchWalls.IsWall(placing.Kind);

        void UpdateWallDrag(Vector2 start, Vector2 end, bool released)
        {
            int width = FirstMatchTerrain.Width(state), height = FirstMatchTerrain.Height(state), ax = -1, ay = -1;
            RaycastHit first = default, last = default;
            bool off = IsHud(end) || !GroundHit(gameCamera.ScreenPointToRay(start), out first) || !GroundHit(gameCamera.ScreenPointToRay(end), out last);
            if (!off) { ax = Mathf.RoundToInt(first.point.x); ay = Mathf.RoundToInt(first.point.z); off = ax < 0 || ax >= width || ay < 0 || ay >= height; }
            if (off) { if (released) { wallDrag.Release(); AbandonWall(); } else wallDrag.Update(true); return; }
            int dx = Mathf.RoundToInt(last.point.x) - ax, dy = Mathf.RoundToInt(last.point.z) - ay;
            float angle = Mathf.Round(Mathf.Atan2(dy, dx) / (Mathf.PI / 4f)) * (Mathf.PI / 4f);
            int sx = Mathf.RoundToInt(Mathf.Cos(angle)), sy = Mathf.RoundToInt(Mathf.Sin(angle));
            int steps = Mathf.RoundToInt((dx * sx + dy * sy) / (float)(sx * sx + sy * sy));
            if (sx != 0) steps = Mathf.Min(steps, sx > 0 ? width - 1 - ax : ax);
            if (sy != 0) steps = Mathf.Min(steps, sy > 0 ? height - 1 - ay : ay);
            int x = ax + sx * steps, y = ay + sy * steps;
            if (!released) { wallDragPreview = (ax, ay, x, y); wallDrag.Update(false); return; }
            wallDrag.Release();
            Debug.Log("AI299_WALL_DRAG from=" + ax + "," + ay + " to=" + x + "," + y);
            ReleaseWall(ax, ay, x, y);
        }

        // The finger lifted on the land: the line is built at once.
        void ReleaseWall(int ax, int ay, int x, int y)
        {
            if (!FirstMatchCombat.CanAcceptGameplay(state.outcome)) { Reject(FirstMatchHud.EndedNotice, 0, 0, false); return; }
            if (paused) { Reject("Resume before building.", 0, 0, false); return; }
            if (placeBusy) return;
            var workers = SelectedWorkers(); if (workers.Length == 0) { CancelPlacement(); return; }
            placing.MoveTo(x, y);
            BuildWall(FirstMatchPlacement.PickWorker(state, workers, ax, ay), ax, ay, x, y);
        }

        void AbandonWall()
        {
            notice = WallCanceled; toast.Info(WallCanceled, Time.unscaledTime);
            placing.Set = false; ghostKey = "";
            Debug.Log("AI416_WALL_CANCEL tick=" + state.tick);
        }

        void WallDragLost() { if (wallDrag.Lost() && state != null && PlacingWall) AbandonWall(); }

        // AI-123: every legal, affordable segment of the line is paid and founded (the Simulation's own rule); one worker builds them in order.
        void BuildWall(int wid, int ax, int ay, int x, int y)
        {
            if (!MatchView.Supports((int)MatchCommandKind.BuildWallLine)) { notice = FirstMatchViewBridge.NotAvailableNotice; toast.Show(notice, Time.unscaledTime); return; }
            var preview = FirstMatchPlacement.WallPreviewOf(state, wid, ax, ay, x, y);
            string kind = placing.Kind;
            if (preview.Valid == 0)
            {
                placing.Set = false;
                if (FirstMatchPlacement.Affordability(state, kind).Length > 0) { EndPlacementShort(kind); return; } // AI-370
                var message = FirstMatchPlacement.WallCount(preview);
                Reject(message, x, y, true); toast.Show(message, Time.unscaledTime); return;
            }
            placeBusy = true; int request = placementSession, cells = preview.Cells.Length; string why = preview.Notice;
            Sink.SubmitBatch(new[] { FirstMatchOrders.Of(MatchCommandKind.BuildWallLine, new[] { wid }, ax, ay, 0, "", x, y) }, rs =>
            {
                placeBusy = false; var text = rs[0].Text; var reason = rs[0].Reason; int placed = state.buildings.Count - rs[0].Buildings;
                Debug.Log("AI123_WALL_LINE from=" + ax + "," + ay + " to=" + x + "," + y + " placed=" + placed + " reason=" + (reason.Length > 0 ? reason : "ok") + " tick=" + state.tick);
                if (text.Length > 0) { Reject(text, x, y, true); toast.Show(text, Time.unscaledTime); return; }
                var builder = Find(wid); if (builder != null) builder.walking = FirstMatchSimulation.WillWalk(state, builder);
                bool here = request == placementSession && placing.Active;
                if (here) { placing.Begin(kind, x, y); placedCount += placed; ghostKey = ""; }
                presentation?.ShowMarker(x, y, MarkerKind.Move);
                if (placed < cells)
                {
                    string done = "Wall: " + placed + " of " + cells + " pieces placed.";
                    notice = done + (why.Length > 0 ? " " + why : "");
                    toast.Mixed(notice, done, why.Length > 0 ? why : "The rest did not fit.", Time.unscaledTime); // AI-405
                }
                else notice = "Wall line placed (" + placed + " pieces). The " + FirstMatchPlacement.WorkerName(state) + " is on the way.";
                orderSeq++; telemetry?.Intent("world", true, "order=Build kind=Wall unit=" + wid); Save();
                if (here && FirstMatchPlacement.Affordability(state, kind).Length > 0) EndPlacementShort(kind); // AI-370: the next piece is unaffordable
            });
        }

        void WallUpkeep()
        {
            var (ax, ay, x, y) = wallDragPreview ?? (placing.X, placing.Y, placing.X, placing.Y);
            var pv = FirstMatchPlacement.WallPreviewOf(state, SelectedWorkers()[0], ax, ay, x, y);
            ghostReason = FirstMatchPlacement.WallReason(pv); wallCells = pv.Cells; wallCount = FirstMatchPlacement.WallCount(pv);
            var key = "W" + ax + "," + ay + ">" + x + "," + y + pv.Valid + ghostReason + wallDragPreview.HasValue;
            if (key == ghostKey) return;
            ghostKey = key;
            if (!wallDragPreview.HasValue) notice = wallCount + ". Click to build it."; // the mouse hover
            else if (desktopInput) notice = wallCount + ". Release to build it."; // AI-416: the top line follows the dragged line
        }

        // While the finger draws: pieces and price above its end, and how to abandon the drag. Over the HUD: lifting abandons.
        void DrawWallDrag(HudLayout h)
        {
            if (!wallDrag.Live || !PlacingWall || gameCamera == null) return;
            bool over = wallDrag.OverHud || !wallDragPreview.HasValue;
            var text = over ? (desktopInput ? "Release here to cancel the wall" : "Lift here to cancel the wall")
                : wallCount + (desktopInput ? "\nRelease to build · right-click cancels" : "\nLift to build · second finger cancels");
            float inner = h.Width - h.InsetL - h.InsetR, tw = Mathf.Min(inner - 16, 340), th = 46;
            float x = h.InsetL + (inner - tw) * .5f, y = h.Bottom.y - th - 4;
            if (!over)
            {
                var sp = gameCamera.WorldToScreenPoint(new Vector3(wallDragPreview.Value.x, .4f, wallDragPreview.Value.y));
                x = Mathf.Clamp(sp.x / h.Scale - tw * .5f, h.InsetL + 8, h.Width - h.InsetR - 8 - tw);
                y = Mathf.Clamp((Screen.height - sp.y) / h.Scale - th - 64, h.Top.yMax + 4, h.Bottom.y - th - 4); // above the finger
            }
            GUI.Box(new Rect(x, y, tw, th), text, over || ghostReason.Length > 0 ? ghostBadStyle : ghostOkStyle);
        }
    }
}

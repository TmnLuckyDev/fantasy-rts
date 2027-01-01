using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    using AshAndIron.Game.Rules;
    using AshAndIron.Game.View;

    // AI-269: presentation-only phone awareness. A map gives an order only while Move or Attack Move is armed (AI-417, MapOrders).
    public sealed partial class FirstMatchRuntime
    {
        bool overviewOpen, miniMouseDrag, miniBigTouch;
        int miniFinger = -1;

        float AwarenessMinZoom() => Mathf.Max(12.8f, 7f / Mathf.Max(.1f, (float)Screen.width / Screen.height));
        // AI-376: CLOSE is the minimum, NORMAL the old mid size, FAR 1.45x NORMAL (about 2.1x the area); a pinch moves continuously between CLOSE and FAR.
        public const float FarOverNormal = 1.45f;
        public static float ZoomNormal(float close) => (close + Mathf.Max(19f, close)) * .5f;
        public static float ZoomFar(float close) => ZoomNormal(close) * FarOverNormal;
        public static float AreaRatio(float a, float b) => (a * a) / (b * b);
        float ClampAwarenessZoom(float size) => Mathf.Clamp(size, AwarenessMinZoom(), ZoomFar(AwarenessMinZoom()));
        Rect AwarenessButtons(HudLayout h) => FirstMatchHud.AwarenessRow(h);
        Rect AwarenessOverviewRect(HudLayout h) => FirstMatchMapFrame.Fit(OverviewArea(h), LargeWindow(h), FirstMatchHud.MiniBigBorder); // AI-475
        // AI-460, AI-475: the MAP view's own button (my land or the whole map), between the large map and the panel.
        public static Rect ZoomRect(HudLayout h) { float w = Mathf.Min(140f, h.Width - h.InsetL - h.InsetR - 2 * FirstMatchHud.Margin); return new Rect(h.InsetL + (h.Width - h.InsetL - h.InsetR - w) * .5f, h.Bottom.y - FirstMatchHud.Gap - h.ControlH, w, h.ControlH); }
        bool AwarenessIsHud(Vector2 p)
        {
            if (state == null) return false;
            if (MissionHit(p)) return true; // AI-525
            var h = Hud();
            var row = AwarenessButtons(h); if (!GroupsShown) row.xMax = FirstMatchHud.AwarenessSlot(row, FirstMatchHud.AwarenessSlots - 1).xMax; // AI-434: without the group buttons their places are land
            return !(placing.Active && StopInRow) && h.ToPixels(row).Contains(p) || BigMinimapShown(h) && h.ToPixels(h.MiniBig).Contains(p)  || (overviewOpen && (h.ToPixels(AwarenessOverviewRect(h)).Contains(p) || h.ToPixels(ZoomRect(h)).Contains(p))) || attackWords.width > 0 && h.ToPixels(attackWords).Contains(p) || lowChip.width > 0 && h.ToPixels(lowChip).Contains(p);
        }
        void DrawAwarenessControls(HudLayout h)
        {
            if (menuOpen || sheet != SheetKind.None || placing.Active && StopInRow) return;
            var row = AwarenessButtons(h);
            Rect Button(int n) => FirstMatchHud.AwarenessSlot(row, n + 1); // AI-304: slot 0, above IDLE, is ALL IDLE TO WORK; the four keep their places while it is hidden
            Locked(Rejoining); // AI-482: an order; the map buttons stay
            if ((!InMission || Have().Economy) && FirstMatchHud.ShowIdleWork(FirstMatchViewBridge.IdleWorkers(MatchView).Length, state.outcome.Length == 0)) IconBtn(FirstMatchHud.AwarenessSlot(row, 0), Cased(FirstMatchHud.IdleWorkText(FirstMatchHud.AwarenessSlot(row, 0).width, FirstMatchHud.FontUnits(h.CssScale))), p2Style, FirstMatchHudIcons.SendIdle, "idle-work", SendIdleToWork);
            Locked(false);
            IconBtn(Button(0), Cased(overviewOpen ? "HIDE\nMAP" : "MAP"), overviewOpen ? modeOnStyle : p2Style, FirstMatchHudIcons.Map, "map-toggle", () => { overviewOpen = !overviewOpen; mapWhole = false; largeState = null; });
            if (overviewOpen && !MapOrderArmed) Btn(ZoomRect(h), FirstMatchMapFrame.SwitchLabel(mapWhole), p2Style, "map-zoom", () => mapWhole = !mapWhole); // AI-475: a pinch zooms the camera
        }
        // AI-371: the live attack the player cannot see (hit cell outside the land view), or null. Presentation only.
        FirstMatchAttackAlert.Entry? OffScreenAlert()
        {
            if (state == null || gameCamera == null || MatchView.Outcome != ViewOutcome.None) return null;
            var h = Hud();
            bool covered = sheet != SheetKind.None || overviewOpen; // AI-441: a sheet or the large map hides the fight, so the words come up
            return FirstMatchAttackAlert.OffScreen(attackAlert.Visible, (x, y) => !covered && OnScreen(x, y));
        }
        bool OnScreen(int x, int y)
        {
            var h = Hud(); var sp = gameCamera.WorldToScreenPoint(new Vector3(x, .4f, y));
            return sp.z > 0 && FirstMatchAttackAlert.InLand(sp.x, sp.y, gameCamera.pixelWidth, gameCamera.pixelHeight, h.BottomPixels, h.TopPixels);
        }
        // The HQ HP bar in the top bar, only below 75%.
        void DrawHqHp(HudLayout h)
        {
            var hall = state.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));
            if (hall == null) return;
            int max = MaxHp(hall); if (!FirstMatchAttackAlert.HqLow(hall.hp, max)) return;
            var r = h.HqBar; float f = Mathf.Clamp01(hall.hp / (float)max);
            GUI.DrawTexture(r, blackTexture); var fill = r; fill.width *= f; GUI.DrawTexture(fill, HpTex(f));
            if (r.height >= 14) { var lab = new Rect(r.x + 4, r.y - 1, r.width - 8, r.height + 2); GUI.Label(lab, "HQ " + Mathf.CeilToInt(f * 100) + "%", hqHpStyle ?? (hqHpStyle = new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } })); }
        }
        // AI-371: a thin bar over the sprite of every visible building under construction; gone when it completes.
        void DrawBuildBars(HudLayout h)
        {
            if (gameCamera == null || FirstMatchAtlasArt.Enabled) return; // AI-410: painted sites carry their bar in the world, above the building
            foreach (var b in state.buildings)
            {
                float f = FirstMatchAttackAlert.BuildFraction(b, b.team == 0 || FirstMatchTerrain.Fog(state, b.x, b.y) == 2); if (f < 0) continue;
                var top = new Vector3(b.x, 1.6f, b.y);
                if (views.TryGetValue(b.id, out var v) && v != null) { var art = v.transform.Find("painted sprite"); var sr = art != null ? art.GetComponent<SpriteRenderer>() : null; if (sr != null && sr.sprite != null) top = new Vector3(sr.bounds.center.x, sr.bounds.max.y, sr.bounds.center.z); }
                var sp = gameCamera.WorldToScreenPoint(top); if (sp.z <= 0) continue;
                float x = sp.x / h.Scale, y = (Screen.height - sp.y) / h.Scale - 9, w = 46;
                if (sp.y < h.BottomPixels || sp.y > Screen.height - h.TopPixels) continue;
                var r = new Rect(x - w * .5f, y, w, 7);
                GUI.DrawTexture(new Rect(r.x - 1, r.y - 1, r.width + 2, r.height + 2), blackTexture); GUI.DrawTexture(new Rect(r.x, r.y, r.width * f, r.height), brassTexture);
            }
        }
        GUIStyle hqHpStyle;
        bool BigMinimapShown(HudLayout h) => state != null && h.MiniBig.width > 0 && !placing.Active && !overviewOpen && !menuOpen && sheet == SheetKind.None; // AI-453: while placing, the land under it is for the silhouette
        // AI-376, AI-443: the small minimap under the top bar, in the map's own shape with a thin gold rim; tap or drag pans the camera.
        void DrawBigMinimap(HudLayout h)
        {
            if (!BigMinimapShown(h)) return;
            var rect = h.MiniBig; DrawMiniRim(rect); var map = MiniRect(MiniInner(rect)); var picture = MiniTexture();
            UseMiniWindow();
            GUI.DrawTextureWithTexCoords(map, picture, new Rect(miniView.x / W, miniView.y / H, miniView.width / W, miniView.height / H));
            DrawMiniLandmarks(map);
            foreach (var b in state.buildings) DrawMiniActor(map, b);
            foreach (var u in state.units) DrawMiniActor(map, u); // AI-439: the army on top of the buildings
            DrawMiniAlerts(map); DrawMinimapCamera(map, h); DrawMiniPing(map);
            if (MapMouse(rect, map)) return; // AI-417
            var e = Event.current;
            if (e.type == EventType.MouseDown && e.button == FirstMatchPointer.Left && rect.Contains(e.mousePosition)) miniBigDrag = true;
            if (miniBigDrag && (e.type == EventType.MouseDown || e.type == EventType.MouseDrag))
            {
                MiniPan(map, e.mousePosition); e.Use();
            }
            if (e.type == EventType.MouseUp) miniBigDrag = false;
        }
        bool miniBigDrag;
        // AI-462: miniView is the part of the map drawn by the minimap being drawn or pressed (the large MAP view: all of it). miniWindow is
        // the small minimap's explored part; it holds still under a finger, and an armed order widens it to the whole map so a far spot can be aimed at.
        Rect miniView, miniWindow; MatchState miniWindowState; int miniWindowKnown;
        void UseMiniWindow()
        {
            if (!ReferenceEquals(miniWindowState, state) || miniKnownCells < miniWindowKnown) { miniWindow = default; miniWindowState = state; }
            miniWindowKnown = miniKnownCells;
            bool held = miniBigDrag || mapTouchPress || mapMousePress || miniFinger >= 0 && miniBigTouch;
            // AI-496: it changes only when it is painted, so a press is read against the picture that was on the screen
            bool painting = Event.current == null || Event.current.type == EventType.Repaint;
            if (miniWindow.width <= 0 || painting && !held)
                miniWindow = FirstMatchMiniMap.Window(miniWindow, FirstMatchMiniMap.Known(miniSeen, W, H, MiniKnownMarks()), W, H, ViewCells());
            miniView = MapWide ? new Rect(0, 0, W, H) : miniWindow;
        }
        // AI-496: the ground between the bars, in the minimap's cell-edge coordinates; zero without a camera.
        Rect ViewCells()
        {
            if (gameCamera == null) return default;
            var h = Hud();
            FirstMatchRuntime.ViewOnGround(gameCamera.transform.eulerAngles.x, gameCamera.orthographicSize, gameCamera.pixelWidth, gameCamera.pixelHeight, h.BottomPixels, h.TopPixels, out float halfW, out float low, out float high);
            var p = gameCamera.transform.position; float z = p.z + CameraGroundForward + .5f;
            return Rect.MinMaxRect(p.x + .5f - halfW, z + low, p.x + .5f + halfW, z + high);
        }
        // What the seat knows outside its explored cells: its own start mine and quarry, and the enemy headquarters once found; and
        // where its own units and buildings stand.
        List<Vector2Int> MiniKnownMarks()
        {
            var marks = new List<Vector2Int>();
            foreach (var d in FirstMatchKnownDeposits.MapMarks(state)) marks.Add(new Vector2Int(d.X, d.Y));
            if (FirstMatchGoal.EnemyFound(state) && FirstMatchGoal.EnemyStart(state, W, out int x, out int y)) marks.Add(new Vector2Int(x, y));
            foreach (var u in state.units) if (u.team == 0 && u.hp > 0) marks.Add(new Vector2Int(u.x, u.y));
            foreach (var b in state.buildings) if (b.team == 0 && b.hp > 0) marks.Add(new Vector2Int(b.x, b.y));
            return marks;
        }
        void MiniPan(Rect map, Vector2 p)
        {
            var at = FirstMatchMiniMap.ToWorld(map, miniView.width > 0 ? miniView : new Rect(0, 0, W, H), p);
            at = LitSpot(new Vector2(Mathf.Clamp(at.x, 0, W - 1), Mathf.Clamp(at.y, 0, H - 1))); // AI-475: never into the dark
            gameCamera.transform.position = new Vector3(at.x, gameCamera.transform.position.y, at.y - CameraGroundForward);
        }
        // AI-446: gold mines (gold) and quarries (pale grey) once this seat has explored them (FirstMatchKnownDeposits).
        // AI-431: the enemy headquarters (red) only once this seat has explored it; it then stays marked, also out of sight.
        public static bool MiniLandmarkIsMine(ResourceKind r) => r == ResourceKind.Gold;
        public static bool MiniLandmarkShown(ResourceKind r) => r == ResourceKind.Gold || r == ResourceKind.Stone;
        void DrawMiniLandmarks(Rect map)
        {
            miniEdge ??= Solid(new Color(.05f, .04f, .03f, 1f)); miniDiamondGold ??= DiamondTexture(MiniGold); miniDiamondStone ??= DiamondTexture(MiniStone); miniEnemy ??= Solid(new Color(.95f, .2f, .15f, 1f));
            foreach (var d in FirstMatchKnownDeposits.MapMarks(state)) MiniDeposit(map, d.X, d.Y, MiniLandmarkIsMine(d.Resource) ? miniDiamondGold : miniDiamondStone);
            if (FirstMatchGoal.EnemyFound(state) && FirstMatchGoal.EnemyStart(state, W, out int ex, out int ey)) MiniMark(map, ex, ey, 9, miniEnemy, Texture2D.whiteTexture); // a white ring keeps it apart from an Orc seat's red dots
        }
        Texture2D miniEnemy;
        // AI-439: deposits are small dim diamonds, so the armies are the loud thing on the map.
        public const float MiniDepositSize = 6f; // a diamond: half the area of a square this wide
        public static readonly Color32 MiniGold = new Color32(172, 142, 62, 255), MiniStone = new Color32(146, 152, 166, 255);
        // AI-462: a mark outside the drawn part is left out; an attack mark or an order ping is held just inside the edge instead.
        bool MiniOn(Rect map, Vector2 at) => map.Contains(at);
        Vector2 MiniInside(Rect map, int cx, int cy, float size)
        {
            var at = FirstMatchMiniMap.ToMap(map, miniView, cx, cy); float half = size * .5f;
            return new Vector2(Mathf.Clamp(at.x, map.x + half, map.xMax - half), Mathf.Clamp(at.y, map.y + half, map.yMax - half));
        }
        void MiniDeposit(Rect map, int cx, int cy, Texture2D art) { var at = FirstMatchMiniMap.ToMap(map, miniView, cx, cy); if (MiniOn(map, at)) GUI.DrawTexture(new Rect(at.x - MiniDepositSize * .5f, at.y - MiniDepositSize * .5f, MiniDepositSize, MiniDepositSize), art); }
        void MiniMark(Rect map, int cx, int cy, float size, Texture2D fill, Texture2D edge = null) { var at = FirstMatchMiniMap.ToMap(map, miniView, cx, cy); if (MiniOn(map, at)) MiniMarkAt(at, size, fill, edge); }
        void MiniMarkAt(Vector2 at, float size, Texture2D fill, Texture2D edge = null)
        {
            var dot = new Rect(at.x - size * .5f, at.y - size * .5f, size, size);
            GUI.DrawTexture(new Rect(dot.x - 2, dot.y - 2, dot.width + 4, dot.height + 4), edge ?? miniEdge); GUI.DrawTexture(dot, fill);
        }
        // AI-405/419: the minimap mark of the alert: a pulsing yellow ring round each live attack the player cannot see (the enemy headquarters is a square).
        void DrawMiniAlerts(Rect map)
        {
            foreach (var a in attackAlert.Visible)
            {
                if (OnScreen(a.X, a.Y)) continue;
                float size = FirstMatchComfort.Calm ? 17f : 13 + 6 * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
                var at = MiniInside(map, a.X, a.Y, 19f);
                GUI.DrawTexture(new Rect(at.x - size * .5f, at.y - size * .5f, size, size), AttackMarkArt());
            }
        }
        // AI-376: developer-only (editor and development builds): ?zoom=close|normal|far sets the camera once per match, ?zoomstats=1 logs AI376_ZOOM every 3 s (visible sprites, mean frame ms).
        MatchState zoomHookState; float zoomStatT, zoomStatSum; int zoomStatN;
        void ZoomDevHooks()
        {
            if (state == null || gameCamera == null || !FirstMatchAtlasArt.DevBuild) return;
            var url = Application.absoluteURL ?? ""; if (url.Length == 0) return;
            if (!ReferenceEquals(zoomHookState, state))
            {
                zoomHookState = state; float close = AwarenessMinZoom();
                if (url.Contains("zoom=far")) gameCamera.orthographicSize = ZoomFar(close); else if (url.Contains("zoom=normal")) gameCamera.orthographicSize = ZoomNormal(close); else if (url.Contains("zoom=close")) gameCamera.orthographicSize = close;
            }
            if (!url.Contains("zoomstats=1")) return;
            zoomStatSum += Time.unscaledDeltaTime; zoomStatN++;
            if (Time.unscaledTime - zoomStatT < 3f) return;
            int sprites = 0; foreach (var r in FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None)) if (r.isVisible && r.enabled) sprites++;
            Debug.Log("AI376_ZOOM size=" + gameCamera.orthographicSize.ToString("0.0") + " sprites=" + sprites + " frame_ms=" + (zoomStatSum / Mathf.Max(1, zoomStatN) * 1000f).ToString("0.0") + " frames=" + zoomStatN);
            zoomStatT = Time.unscaledTime; zoomStatSum = 0; zoomStatN = 0;
        }
        bool AwarenessVisible(MatchUnit u) => FirstMatchSimulation.TeamSees(state, 0, u); // AI-251: a session reads the same rule on its view-fed state
        void DrawMinimapCamera(Rect map, HudLayout h)
        {
            var plane = new Plane(Vector3.up, Vector3.zero); float minX = W, maxX = 0, minZ = H, maxZ = 0; bool hit = false;
            for (int corner = 0; corner < 4; corner++)
            {
                float x = (corner & 1) == 0 ? 0 : Screen.width;
                float y = (corner & 2) == 0 ? h.BottomPixels : Screen.height - h.TopPixels;
                var ray = gameCamera.ScreenPointToRay(new Vector3(x, y, 0));
                if (!plane.Raycast(ray, out float distance)) continue;
                var p = ray.GetPoint(distance); minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); minZ = Mathf.Min(minZ, p.z); maxZ = Mathf.Max(maxZ, p.z); hit = true;
            }
            if (!hit) return;
            var from = FirstMatchMiniMap.ToMap(map, miniView, minX, maxZ); var to = FirstMatchMiniMap.ToMap(map, miniView, maxX, minZ);
            float x0 = Mathf.Clamp(from.x, map.x, map.xMax), x1 = Mathf.Clamp(to.x, map.x, map.xMax);
            float y0 = Mathf.Clamp(from.y, map.y, map.yMax), y1 = Mathf.Clamp(to.y, map.y, map.yMax);
            var col = GUI.color; GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x0, y0, Mathf.Max(1, x1 - x0), 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x0, y1, Mathf.Max(1, x1 - x0), 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x0, y0, 1, Mathf.Max(1, y1 - y0)), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x1, y0, 1, Mathf.Max(1, y1 - y0)), Texture2D.whiteTexture); GUI.color = col;
        }
        void AwarenessTouch()
        {
            if (state == null || Input.touchCount != 1 || menuOpen || sheet != SheetKind.None) { miniFinger = -1; CancelMapPress(); return; }
            var t = Input.GetTouch(0); var h = Hud(); var outer = overviewOpen ? AwarenessOverviewRect(h) : Rect.zero;
            if (t.phase == TouchPhase.Began && BigMinimapShown(h) && h.ToPixels(h.MiniBig).Contains(t.position)) { miniFinger = t.fingerId; miniBigTouch = true; }
            else if (t.phase == TouchPhase.Began) miniBigTouch = false;
            if (miniBigTouch && BigMinimapShown(h)) outer = h.MiniBig;
            if (t.phase == TouchPhase.Began && !miniBigTouch && h.ToPixels(outer).Contains(t.position)) miniFinger = t.fingerId;
            if (miniFinger != t.fingerId) return;
            if (outer.width <= 0) { miniFinger = -1; return; }
            var map = miniBigTouch ? MiniRect(MiniInner(outer)) : MiniInner(outer); // AI-475: the large map fills its box
            if (t.phase == TouchPhase.Began) miniView = miniBigTouch ? (MapWide ? new Rect(0, 0, W, H) : miniWindow) : LargeWindow(h); // AI-462: the mapping of what is under the finger
            if (miniView.width <= 0) miniView = new Rect(0, 0, W, H);
            var p = new Vector2(t.position.x / h.Scale, h.Height - t.position.y / h.Scale);
            if (MapTouch(t.phase, p, map) && t.phase != TouchPhase.Canceled)
            {
                MiniPan(map, p);
            }
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) miniFinger = -1;
        }
    }
}

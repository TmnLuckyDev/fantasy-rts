using UnityEngine;

namespace AshAndIron.Game
{
    using AshAndIron.Game.Rules;

    // AI-269: presentation-only phone awareness. The map never supplies game orders.
    public sealed partial class FirstMatchRuntime
    {
        bool overviewOpen, followSelection, miniMouseDrag;
        int miniFinger = -1, miniFogTick = -1, miniFogWidth, miniFogHeight;
        Texture2D miniFog;
        int[] miniFogSource; MatchState miniFogState;
        Color32[] miniFogPixels;
        float AwarenessMinZoom() => Mathf.Max(12.8f, 7f / Mathf.Max(.1f, (float)Screen.width / Screen.height));
        float ClampAwarenessZoom(float size) => Mathf.Clamp(size, AwarenessMinZoom(), Mathf.Max(19f, AwarenessMinZoom()));
        Rect AwarenessButtons(HudLayout h) => new Rect(h.InsetL + FirstMatchHud.Margin, h.Bottom.y - h.ControlH - FirstMatchHud.Gap, h.Width - h.InsetL - h.InsetR - 2 * FirstMatchHud.Margin, h.ControlH);
        Rect AwarenessOverviewRect(HudLayout h)
        {
            var row = AwarenessButtons(h); float side = Mathf.Max(0, Mathf.Min(row.width, row.y - h.Top.yMax - 2 * FirstMatchHud.Gap));
            return new Rect(row.x + (row.width - side) * .5f, row.y - side - FirstMatchHud.Gap, side, side);
        }
        bool AwarenessIsHud(Vector2 p)
        {
            if (state == null) return false;
            var h = Hud();
            return h.ToPixels(AwarenessButtons(h)).Contains(p) || (overviewOpen && h.ToPixels(AwarenessOverviewRect(h)).Contains(p));
        }
        void DrawAwarenessControls(HudLayout h)
        {
            if (menuOpen || sheet != SheetKind.None) return;
            var row = AwarenessButtons(h); float width = (row.width - 3 * FirstMatchHud.Gap) / 4;
            Rect Button(int n) => new Rect(row.x + n * (width + FirstMatchHud.Gap), row.y, width, row.height);
            if (Btn(Button(0), overviewOpen ? "MAP\nCLOSE" : "MAP", overviewOpen ? modeOnStyle : p2Style)) overviewOpen = !overviewOpen;
            float close = AwarenessMinZoom(), far = Mathf.Max(19f, close), normal = (close + far) * .5f;
            float size = gameCamera.orthographicSize;
            int zoom = size < (close + normal) * .5f ? 0 : size < (normal + far) * .5f ? 1 : 2;
            if (Btn(Button(1), zoom == 0 ? "ZOOM\nCLOSE" : zoom == 1 ? "ZOOM\nNORMAL" : "ZOOM\nFAR", p2Style))
                gameCamera.orthographicSize = zoom == 0 ? normal : zoom == 1 ? far : close;
            if (Btn(Button(2), followSelection ? "FOLLOW\nON" : "FOLLOW", followSelection ? modeOnStyle : p2Style)) { followSelection = !followSelection; if (followSelection) CentreSelection(); }
            if (Btn(Button(3), "CENTRE", p2Style)) CentreSelection();
        }
        void CentreSelection()
        {
            var u = Find(selected); if (u == null && selectedGroup.Count > 0) u = Find(selectedGroup[0]);
            if (u == null && siteSel > 0) u = state.buildings.Find(b => b.id == siteSel);
            if (u == null) { notice = "Select a unit or building first."; followSelection = false; return; }
            gameCamera.transform.position = new Vector3(u.x, gameCamera.transform.position.y, u.y - CameraGroundForward);
        }
        void UpdateCameraFollow() { if (followSelection && state != null) CentreSelection(); }
        bool AwarenessVisible(MatchUnit u)
        {
            if (session == null) return FirstMatchSimulation.TeamSees(state, 0, u);
            int[] fog = MatchView.Visibility; int i = u.y * W + u.x;
            return fog != null && fog.Length == W * H && u.x >= 0 && u.x < W && u.y >= 0 && u.y < H &&
                fog[i] == 2 && FirstMatchSimulation.TeamSees(state, 0, u);
        }
        void DrawMinimapFog(Rect map)
        {
            int[] fog = session != null ? MatchView.Visibility : state.humanVisibility;
            if (miniFog == null || miniFogWidth != W || miniFogHeight != H)
            {
                if (miniFog != null) Destroy(miniFog);
                miniFogWidth = W; miniFogHeight = H; miniFogTick = -1;
                miniFog = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                miniFogPixels = new Color32[W * H];
            }
            if ((fog != null && miniFogTick != state.tick) || miniFogSource != fog || miniFogState != state)
            {
                bool valid = fog != null && fog.Length == miniFogPixels.Length;
                for (int i = 0; i < miniFogPixels.Length; i++) { int v = valid ? fog[i] : 0; miniFogPixels[i] = v == 2 ? new Color32(0, 0, 0, 0) : v == 1 ? new Color32(0, 0, 0, 145) : new Color32(0, 0, 0, 245); }
                miniFog.SetPixels32(miniFogPixels); miniFog.Apply(false, false); miniFogTick = state.tick; miniFogSource = fog; miniFogState = state;
            }
            GUI.DrawTexture(map, miniFog);
        }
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
            float x0 = map.x + Mathf.Clamp01(minX / W) * map.width, x1 = map.x + Mathf.Clamp01(maxX / W) * map.width;
            float y0 = map.y + (1 - Mathf.Clamp01(maxZ / H)) * map.height, y1 = map.y + (1 - Mathf.Clamp01(minZ / H)) * map.height;
            var col = GUI.color; GUI.color = Color.white;
            GUI.DrawTexture(new Rect(x0, y0, Mathf.Max(1, x1 - x0), 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x0, y1, Mathf.Max(1, x1 - x0), 1), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x0, y0, 1, Mathf.Max(1, y1 - y0)), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(x1, y0, 1, Mathf.Max(1, y1 - y0)), Texture2D.whiteTexture); GUI.color = col;
        }
        void AwarenessTouch()
        {
            if (state == null || Input.touchCount != 1 || menuOpen || sheet != SheetKind.None) { miniFinger = -1; return; }
            var t = Input.GetTouch(0); var h = Hud(); var outer = overviewOpen ? AwarenessOverviewRect(h) : h.Minimap;
            if (t.phase == TouchPhase.Began && h.ToPixels(outer).Contains(t.position)) miniFinger = t.fingerId;
            if (miniFinger != t.fingerId) return;
            if (t.phase != TouchPhase.Canceled)
            {
                var map = MiniRect(new Rect(outer.x + 3, outer.y + 3, outer.width - 6, outer.height - 6));
                var p = new Vector2(t.position.x / h.Scale, h.Height - t.position.y / h.Scale);
                float x = Mathf.Clamp01((p.x - map.x) / map.width) * (W - 1), z = Mathf.Clamp01(1 - (p.y - map.y) / map.height) * (H - 1);
                followSelection = false; gameCamera.transform.position = new Vector3(x, gameCamera.transform.position.y, z - CameraGroundForward);
            }
            if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) miniFinger = -1;
        }
    }
}

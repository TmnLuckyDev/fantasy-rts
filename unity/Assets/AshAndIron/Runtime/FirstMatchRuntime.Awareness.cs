using UnityEngine;

namespace AshAndIron.Game
{
    using AshAndIron.Game.Rules;
    using AshAndIron.Game.View;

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
            return h.ToPixels(AwarenessButtons(h)).Contains(p) || (OffScreenAlert() != null && !menuOpen && sheet == SheetKind.None && h.ToPixels(AlertRect(h)).Contains(p)) || (overviewOpen && h.ToPixels(AwarenessOverviewRect(h)).Contains(p));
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
        // AI-371: the live attack the player cannot see (hit cell outside the land view), or null. Presentation only.
        FirstMatchAttackAlert.Entry? OffScreenAlert()
        {
            if (state == null || gameCamera == null || MatchView.Outcome != ViewOutcome.None) return null;
            var h = Hud();
            return FirstMatchAttackAlert.OffScreen(attackAlert.Visible, (x, y) => { var sp = gameCamera.WorldToScreenPoint(new Vector3(x, .4f, y)); return sp.z > 0 && FirstMatchAttackAlert.InLand(sp.x, sp.y, Screen.width, Screen.height, h.BottomPixels, h.TopPixels); });
        }
        Rect AlertRect(HudLayout h) => h.AlertBtn;
        void DrawBaseAlertButton(HudLayout h)
        {
            if (menuOpen || sheet != SheetKind.None || OffScreenAlert() is not { } a) return;
            float pulse = .5f + .5f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
            var r = AlertRect(h); var col = GUI.color; GUI.color = new Color(1f, .45f + .35f * (1 - pulse), .4f + .3f * (1 - pulse), .8f + .2f * pulse);
            bool hit = Btn(r, FirstMatchAttackAlert.Text(a.Kind).ToUpperInvariant().Replace("!", "") + FirstMatchAttackAlert.ButtonSuffix, bannerStyle); GUI.color = col;
            if (hit) JumpToAttack(a.X, a.Y);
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
            if (gameCamera == null) return;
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
        void DrawMinimapAlertEdge(Rect rect)
        {
            if (OffScreenAlert() == null) return;
            float pulse = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)), t = 2 + 2 * pulse; var col = GUI.color; GUI.color = new Color(1f, .3f, .25f, .6f + .4f * pulse);
            GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, t), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(rect.x, rect.yMax - t, rect.width, t), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(rect.x, rect.y, t, rect.height), Texture2D.whiteTexture); GUI.DrawTexture(new Rect(rect.xMax - t, rect.y, t, rect.height), Texture2D.whiteTexture); GUI.color = col;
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

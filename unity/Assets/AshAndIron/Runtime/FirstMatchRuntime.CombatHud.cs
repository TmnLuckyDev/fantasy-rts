using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-305: draws the pooled damage numbers, the order marker and the AI-371 alert as a directional edge arrow. Presentation only.
    // Ported from the Codex checkpoint 1ccf4e3e: the ring pools and edge geometry are reused; the second alert system is not.
    public sealed partial class FirstMatchRuntime
    {
        readonly FirstMatchCombatHud combatHud = new FirstMatchCombatHud();
        MatchState combatHudOwner;
        GUIStyle damageHudStyle;
        readonly Texture2D[] arrowArt = new Texture2D[FirstMatchCombatHud.ArrowSteps];
        Texture2D ringArt;
        readonly Texture2D[] headArt = new Texture2D[FirstMatchCombatHud.Heads];
        Vector2 markScreen; float markScreenAt = -1f; // AI-439: where the finger (or the right click) last touched the world

        // AI-251: an enemy hit is numbered only on a cell this seat sees now; the same grid offline and in a session.
        bool NumberVisible(ViewEvent e) => e.Seat == FirstMatchRaces.PlayerTeam || FirstMatchTerrain.Fog(state, e.X, e.Y) == 2;

        void ObserveCombatHud()
        {
            if (!ReferenceEquals(combatHudOwner, state)) { combatHudOwner = state; combatHud.Reset(); alertShownAt = -1f; }
            var crowded = presentation != null && presentation.CombatFx.Crowded;
            combatHud.Limit = crowded ? FirstMatchFightRead.CrowdNumbers : FirstMatchCombatHud.Cap; // AI-455
            combatHud.Ingest(MatchView.Events, Time.unscaledTime, NumberVisible);
        }

        // AI-439: the marker of an accepted order: at the tapped spot when the order is for that spot, else on the ordered cell (a building, a deposit, a minimap tap).
        void AddOrderMark(int x, int y, bool attack)
        {
            var at = MarkSpot(x, y);
            blockedUntil = 0f; // AI-443: one answer at a time
            combatHud.AddMark(at.x, at.y, attack, Time.unscaledTime);
        }

        Vector2 MarkSpot(int x, int y)
        {
            var at = new Vector2(x, y);
            if (gameCamera != null && markScreenAt >= 0f && Time.unscaledTime - markScreenAt < 2f && // a slow frame must not lose the spot; the cell check below guards it
                GroundHit(gameCamera.ScreenPointToRay(markScreen), out var hit))
            {
                var spot = new Vector2(hit.point.x, hit.point.z);
                if (Mathf.Abs(spot.x - x) <= .51f && Mathf.Abs(spot.y - y) <= .51f) at = spot;
            }
            return at;
        }

        Vector3 CombatPoint(HudLayout h, float x, float y, float elevation)
        {
            var p = gameCamera.WorldToScreenPoint(new Vector3(x, elevation, y));
            return new Vector3(p.x / h.Scale, h.Height - p.y / h.Scale, p.z);
        }
        static Rect CombatLand(HudLayout h) => Rect.MinMaxRect(h.InsetL + 4, h.Top.yMax + 4, h.Width - h.InsetR - 4, h.Bottom.yMin - 4);
        float UnitsPerWorld(HudLayout h) => Screen.height / (2f * Mathf.Max(.1f, gameCamera.orthographicSize)) / h.Scale;
        Texture2D ArrowArt(float angle)
        {
            int i = FirstMatchCombatHud.ArrowStep(angle);
            if (arrowArt[i] == null) arrowArt[i] = FirstMatchCombatHud.MakeTexture(FirstMatchCombatHud.ArrowPixels(angle), FirstMatchCombatHud.ArrowTextureSize);
            return arrowArt[i];
        }

        // AI-405: the one alert for an attack the player cannot see: rect (all of it takes the tap) = arrow + words. False when nothing is off screen or a sheet, menu, pause or the large map is up.
        const float AttackArrowGrowth = 3f;

        bool EdgeAlert(HudLayout h, out Rect rect, out Rect arrow, out Rect label, out float angle, out FirstMatchAttackAlert.Entry alert)
        {
            rect = arrow = label = default; angle = 0; alert = default;
            if (gameCamera == null || menuOpen || sheet != SheetKind.None || paused || overviewOpen || OffScreenAlert() is not { } a) return false;
            alert = a;
            var p = CombatPoint(h, a.X, a.Y, .4f);
            var below = UnderBanners(h); // AI-453
            label = MessageRect(h, FirstMatchHud.FontUnits(h.CssScale) * 2.5f + 8); // AI-475: the words' place; the arrow stays clear of it
            if (p.z <= 0 || !FirstMatchCombatHud.PlaceEdgeArrow(new Vector2(p.x, p.y), below, BigMinimapShown(h), out arrow, out angle)) return false;
            rect = GrowAttackArrow(arrow, FirstMatchComfort.Calm ? 0f : AttackArrowGrowth);
            return true;
        }

        // AI-453: the land the alert may use starts under everything drawn below the top bar: the goal line or headquarters bar, the
        // opponent line of an online match and the LAST ATTACK chip. The bars, DESELECT, STOP BUILDING and the row bound it from below.
        HudLayout UnderBanners(HudLayout h)
        {
            GoalLayout(h, out var line, out _, out _, out var bar);
            float y = Mathf.Max(h.Top.yMax, OnlineMatch ? FirstMatchGoal.SlotTop(h, true) - 2 : 0f);
            if (line.width > 0) y = Mathf.Max(y, line.yMax);
            if (bar.width > 0) y = Mathf.Max(y, bar.yMax);
            if (lowChip.width > 0) y = Mathf.Max(y, lowChip.yMax);
            h.Top = Rect.MinMaxRect(h.Top.xMin, h.Top.yMin, h.Top.xMax, y);
            return h;
        }

        Rect alertShown; float alertShownAt = -1f; // AI-405: screen pixels of the alert as last drawn
        bool CombatHudHit(Vector2 pixel, HudLayout h) => EdgeAlert(h, out var r, out _, out var words, out _, out _) && (h.ToPixels(r).Contains(pixel) || BottomLine(h).Length == 0 && h.ToPixels(words).Contains(pixel)) || FirstMatchCombatHud.LateAlertTap(alertShown, alertShownAt, Time.unscaledTime, pixel);

        void DrawCombatHud(HudLayout h)
        {
            if (gameCamera == null || menuOpen || sheet != SheetKind.None) return;
            var land = CombatLand(h);
            if (Event.current.type == EventType.Repaint) { DrawNumbers(h, land); DrawMarks(h, land); DrawBlockedMark(h, land); DrawCastName(h, land); }
            if (!EdgeAlert(h, out var r, out var arrow, out _, out float angle, out var alert)) return;
            alertShown = h.ToPixels(r); alertShownAt = Time.unscaledTime;
            if (Btn(r, "", GUIStyle.none)) JumpToAttack(alert.X, alert.Y);
            if (Event.current.type != EventType.Repaint) return;
            var before = GUI.color;
            float grow = FirstMatchComfort.Calm ? 0f : AttackArrowGrowth * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
            GUI.color = Color.white;
            GUI.DrawTexture(GrowAttackArrow(arrow, grow), ArrowArt(angle));
            GUI.color = before;
        }

        static Rect GrowAttackArrow(Rect arrow, float grow) =>
            Rect.MinMaxRect(arrow.xMin - grow, arrow.yMin - grow, arrow.xMax + grow, arrow.yMax + grow);

        // The HP bar in GUI units, read from the drawn entity; kept when the unit is gone so the last number stays put.
        Rect NumberBar(HudLayout h, int index)
        {
            var n = combatHud.Numbers[index];
            var bar = views.TryGetValue(n.Id, out var view) && view != null ? view.transform.Find("hp bar") : null;
            if (bar != null && bar.gameObject.activeSelf && bar.childCount > 0)
            {
                var size = bar.GetChild(0).lossyScale;
                n.Anchored = true; n.Anchor = bar.position; n.BarW = size.x; n.BarH = size.y;
            }
            else if (!n.Anchored) { n.Anchored = true; n.Anchor = new Vector3(n.X, .18f, n.Y) + gameCamera.transform.up * 1.6f; n.BarW = AshAndIronPresentation.BarWidth; n.BarH = .1f; }
            combatHud.Numbers[index] = n;
            var p = CombatPoint(h, n.Anchor.x, n.Anchor.z, n.Anchor.y);
            float u = UnitsPerWorld(h), w = n.BarW * u, t = n.BarH * u;
            return new Rect(p.x - w / 2, p.y - t / 2, w, t);
        }

        void DrawNumbers(HudLayout h, Rect land)
        {
            float now = Time.unscaledTime;
            damageHudStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, padding = new RectOffset(), clipping = TextClipping.Overflow };
            int font = FirstMatchHud.FontUnits(h.CssScale);
            var before = GUI.color;
            for (int i = 0; i < combatHud.Numbers.Length; i++)
            {
                if (combatHud.Numbers[i].End <= now) continue;
                var bar = NumberBar(h, i); var n = combatHud.Numbers[i];
                float age = Mathf.Clamp01((now - n.Start) / FirstMatchCombatHud.NumberLife);
                damageHudStyle.fontSize = NumberFont(font, n.Own);
                if (combatHud.Limit < FirstMatchCombatHud.Cap) damageHudStyle.fontSize = Mathf.RoundToInt(damageHudStyle.fontSize * FirstMatchFightRead.CrowdFont);
                var b = FirstMatchCombatHud.NumberRect(bar, n.Slot, age, damageHudStyle.fontSize * 1.25f);
                if (!land.Contains(b.min) || !land.Contains(b.max)) continue;
                float a = Mathf.Min(1, (1 - age) * 2.5f);
                GUI.color = new Color(0f, 0f, 0f, a);
                for (int k = 0; k < 4; k++) { var s = b; s.position += new Vector2(k < 2 ? k * 2 - 1 : 0, k < 2 ? 0 : k * 2 - 5); GUI.Label(s, n.Text, damageHudStyle); }
                GUI.color = n.Own ? new Color(1f, .5f, .36f, a) : new Color(1f, .93f, .78f, a); GUI.Label(b, n.Text, damageHudStyle);
            }
            GUI.color = before;
        }

        GUIStyle castStyle;
        // AI-476: the name of a hero's skill over the hero, for a moment: the own side in gold, the enemy in red.
        void DrawCastName(HudLayout h, Rect land)
        {
            var fx = presentation?.CombatFx; if (fx == null) return;
            var left = fx.CastNameUntil - FirstMatchCombatFx.Clock(Time.unscaledTime);
            if (left <= 0f || !views.TryGetValue(fx.CastUnit, out var view) || view == null || !view.activeSelf) return;
            castStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, padding = new RectOffset(), clipping = TextClipping.Overflow, wordWrap = false };
            castStyle.fontSize = Mathf.RoundToInt(FirstMatchHud.FontUnits(h.CssScale) * 1.2f);
            var at = CombatPoint(h, view.transform.position.x, view.transform.position.z, view.transform.position.y);
            float w = castStyle.fontSize * 12f, height = castStyle.fontSize * 1.4f;
            var box = new Rect(Mathf.Clamp(at.x - w / 2f, land.xMin, Mathf.Max(land.xMin, land.xMax - w)), at.y + .9f * UnitsPerWorld(h), w, height); // under the feet and clear of the fighters: the sign has the air above
            if (at.z <= 0 || !land.Contains(box.center)) return;
            var before = GUI.color; var a = Mathf.Min(1f, left * 3f);
            GUI.color = new Color(0f, 0f, 0f, a);
            for (var k = 0; k < 4; k++) { var s = box; s.position += new Vector2(k < 2 ? k * 4 - 2 : 0, k < 2 ? 0 : k * 4 - 10); GUI.Label(s, fx.CastName, castStyle); }
            GUI.color = fx.CastEnemy ? new Color(1f, .55f, .42f, a) : new Color(1f, .88f, .42f, a); GUI.Label(box, fx.CastName, castStyle);
            GUI.color = before;
        }

        // AI-439: smaller than the HUD text on purpose; hits on the own side a little stronger.
        public static int NumberFont(int hudFont, bool own) => Mathf.RoundToInt(hudFont * (own ? .9f : .72f));

        // AI-439: over the world (IMGUI), so no building or unit can hide it.
        void DrawMarks(HudLayout h, Rect land)
        {
            float now = Time.unscaledTime; var before = GUI.color;
            foreach (var o in combatHud.Marks)
            {
                if (o.End <= now) continue;
                var p = CombatPoint(h, o.X, o.Y, 0f); var centre = new Vector2(p.x, p.y); if (p.z <= 0 || !land.Contains(centre)) continue;
                float age = Mathf.Clamp01((now - o.Start) / FirstMatchCombatHud.MarkLife);
                if (ringArt == null) ringArt = FirstMatchCombatHud.MakeTexture(FirstMatchCombatHud.RingPixels(), FirstMatchCombatHud.RingTextureSize);
                var c = FirstMatchCombatHud.MarkColour(o.Attack); c.a = FirstMatchCombatHud.MarkAlpha(age); GUI.color = c;
                GUI.DrawTexture(FirstMatchCombatHud.MarkRect(centre), ringArt);
                for (int i = 0; i < FirstMatchCombatHud.Heads; i++)
                {
                    if (headArt[i] == null) headArt[i] = FirstMatchCombatHud.MakeTexture(FirstMatchCombatHud.HeadPixels(i), FirstMatchCombatHud.HeadTextureSize);
                    GUI.DrawTexture(FirstMatchCombatHud.HeadRect(centre, i, age), headArt[i]);
                }
            }
            GUI.color = before;
        }
    }
}

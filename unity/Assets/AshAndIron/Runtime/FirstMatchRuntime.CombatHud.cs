using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-305: draws the pooled damage numbers, the order ripple and the AI-371 alert as a directional edge arrow. Presentation only.
    // Ported from the Codex checkpoint 1ccf4e3e: the ring pools and edge geometry are reused; the second alert system is not.
    public sealed partial class FirstMatchRuntime
    {
        readonly FirstMatchCombatHud combatHud = new FirstMatchCombatHud();
        MatchState combatHudOwner;
        GUIStyle damageHudStyle;
        readonly Texture2D[] arrowArt = new Texture2D[FirstMatchCombatHud.ArrowSteps];
        Texture2D ringArt;

        bool NumberVisible(ViewEvent e)
        {
            if (e.Seat == FirstMatchRaces.PlayerTeam) return true;
            var v = MatchView.Visibility;
            if (v == null) return true; // no fog grid in this rule set: everything is shown
            return e.X >= 0 && e.Y >= 0 && e.X < W && e.Y < H && e.Y * W + e.X < v.Length && v[e.Y * W + e.X] == 2;
        }

        void ObserveCombatHud()
        {
            if (!ReferenceEquals(combatHudOwner, state)) { combatHudOwner = state; combatHud.Reset(); }
            combatHud.Ingest(MatchView.Events, Time.unscaledTime, NumberVisible);
        }

        void AddOrderRipple(int x, int y, bool attack) => combatHud.AddRipple(x, y, attack, Time.unscaledTime);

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

        bool EdgeArrowRect(HudLayout h, out Rect r, out float angle, out FirstMatchAttackAlert.Entry alert)
        {
            r = default; angle = 0; alert = default;
            if (gameCamera == null || menuOpen || sheet != SheetKind.None || paused || overviewOpen || OffScreenAlert() is not { } a) return false;
            alert = a;
            var p = CombatPoint(h, a.X, a.Y, .4f);
            return p.z > 0 && FirstMatchCombatHud.PlaceEdgeArrow(new Vector2(p.x, p.y), h, BigMinimapShown(h), out r, out angle);
        }

        bool CombatHudHit(Vector2 pixel, HudLayout h) => EdgeArrowRect(h, out var r, out _, out _) && h.ToPixels(r).Contains(pixel);

        void DrawCombatHud(HudLayout h)
        {
            if (gameCamera == null || menuOpen || sheet != SheetKind.None) return;
            var land = CombatLand(h);
            if (Event.current.type == EventType.Repaint) { DrawRipples(h, land); DrawNumbers(h, land); }
            if (!EdgeArrowRect(h, out var r, out float angle, out var alert)) return;
            if (Btn(r, "", GUIStyle.none)) JumpToAttack(alert.X, alert.Y);
            if (Event.current.type != EventType.Repaint) return;
            var before = GUI.color;
            float pulse = Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f)), grow = 3f * pulse;
            GUI.color = Color.white;
            GUI.DrawTexture(new Rect(r.x - grow, r.y - grow, r.width + 2 * grow, r.height + 2 * grow), ArrowArt(angle));
            GUI.color = before;
        }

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
            damageHudStyle.fontSize = Mathf.Max(13, FirstMatchHud.FontUnits(h.Scale));
            float height = damageHudStyle.fontSize * 1.25f;
            var before = GUI.color;
            for (int i = 0; i < combatHud.Numbers.Length; i++)
            {
                if (combatHud.Numbers[i].End <= now) continue;
                var bar = NumberBar(h, i); var n = combatHud.Numbers[i];
                float age = Mathf.Clamp01((now - n.Start) / FirstMatchCombatHud.NumberLife);
                var b = FirstMatchCombatHud.NumberRect(bar, n.Slot, age, height);
                if (!land.Contains(b.min) || !land.Contains(b.max)) continue;
                float a = Mathf.Min(1, (1 - age) * 2.5f);
                GUI.color = new Color(0f, 0f, 0f, a);
                for (int k = 0; k < 4; k++) { var s = b; s.position += new Vector2(k < 2 ? k * 2 - 1 : 0, k < 2 ? 0 : k * 2 - 5); GUI.Label(s, n.Text, damageHudStyle); }
                GUI.color = new Color(1f, .9f, .6f, a); GUI.Label(b, n.Text, damageHudStyle);
            }
            GUI.color = before;
        }

        void DrawRipples(HudLayout h, Rect land)
        {
            float now = Time.unscaledTime; var before = GUI.color;
            if (ringArt == null) ringArt = FirstMatchCombatHud.MakeTexture(FirstMatchCombatHud.RingPixels(), FirstMatchCombatHud.RingTextureSize);
            foreach (var o in combatHud.Ripples)
            {
                if (o.End <= now) continue;
                var p = CombatPoint(h, o.X, o.Y, .08f); if (p.z <= 0 || !land.Contains(new Vector2(p.x, p.y))) continue;
                float age = Mathf.Clamp01((now - o.Start) / FirstMatchCombatHud.RippleLife);
                var c = FirstMatchCombatHud.RippleColour(o.Attack); c.a = Mathf.Min(1f, (1 - age) * 2.5f);
                GUI.color = c;
                GUI.DrawTexture(FirstMatchCombatHud.RippleRect(new Vector2(p.x, p.y), age, UnitsPerWorld(h)), ringArt);
            }
            GUI.color = before;
        }
    }
}

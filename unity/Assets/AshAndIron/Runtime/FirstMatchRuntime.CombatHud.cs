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

        bool EdgeArrowRect(HudLayout h, out Rect r, out float angle, out FirstMatchAttackAlert.Entry alert)
        {
            r = default; angle = 0; alert = default;
            if (gameCamera == null || menuOpen || sheet != SheetKind.None || paused || OffScreenAlert() is not { } a) return false;
            alert = a;
            var p = CombatPoint(h, a.X, a.Y, .4f);
            return p.z > 0 && FirstMatchCombatHud.EdgeArrow(new Vector2(p.x, p.y), CombatLand(h), h.ControlH, out r, out angle);
        }

        bool CombatHudHit(Vector2 pixel, HudLayout h) => EdgeArrowRect(h, out var r, out _, out _) && h.ToPixels(r).Contains(pixel);

        void DrawCombatHud(HudLayout h)
        {
            if (gameCamera == null || menuOpen || sheet != SheetKind.None) return;
            var land = CombatLand(h);
            if (Event.current.type == EventType.Repaint) { DrawNumbers(h, land); DrawRipples(h, land); }
            if (!EdgeArrowRect(h, out var r, out float angle, out var alert)) return;
            if (Btn(r, "", bannerStyle)) JumpToAttack(alert.X, alert.Y);
            if (Event.current.type != EventType.Repaint) return;
            var m = GUI.matrix; var before = GUI.color; var c = r.center;
            GUIUtility.RotateAroundPivot(angle, c);
            float pulse = .8f + .2f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 5f));
            GUI.color = new Color(1f, .5f, .4f, pulse);
            GUI.DrawTexture(new Rect(c.x - 8, c.y - 2, 15, 4), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(c.x + 3, c.y - 5, 5, 10), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(c.x + 8, c.y - 2, 3, 4), Texture2D.whiteTexture);
            GUI.color = before; GUI.matrix = m;
        }

        // Small, to the side of the unit at chest height: clear of the HP bar, which sits centred above the head.
        void DrawNumbers(HudLayout h, Rect land)
        {
            float now = Time.unscaledTime;
            damageHudStyle ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            damageHudStyle.fontSize = Mathf.Max(11, FirstMatchHud.FontUnits(h.Scale) - 2);
            var before = GUI.color;
            foreach (var n in combatHud.Numbers)
            {
                if (n.End <= now) continue;
                var p = CombatPoint(h, n.X, n.Y, .35f); if (p.z <= 0) continue;
                float age = Mathf.Clamp01((now - n.Start) / FirstMatchCombatHud.NumberLife);
                var b = new Rect(p.x + FirstMatchCombatHud.NumberSideDx - 20, p.y - 8 - FirstMatchCombatHud.NumberRise * age, 40, 16);
                if (!land.Contains(b.min) || !land.Contains(b.max)) continue;
                float a = Mathf.Min(1, (1 - age) * 2.5f);
                GUI.color = new Color(.07f, .04f, .02f, a); var s = b; s.position += Vector2.one; GUI.Label(s, n.Text, damageHudStyle);
                GUI.color = new Color(1f, .85f, .56f, a); GUI.Label(b, n.Text, damageHudStyle);
            }
            GUI.color = before;
        }

        void DrawRipples(HudLayout h, Rect land)
        {
            float now = Time.unscaledTime; var before = GUI.color;
            foreach (var o in combatHud.Ripples)
            {
                if (o.End <= now) continue;
                var p = CombatPoint(h, o.X, o.Y, .08f); if (p.z <= 0 || !land.Contains(new Vector2(p.x, p.y))) continue;
                float age = Mathf.Clamp01((now - o.Start) / FirstMatchCombatHud.RippleLife), rad = Mathf.Lerp(7, 24, age);
                GUI.color = o.Attack ? new Color(1f, .45f, .32f, 1 - age) : new Color(1f, .82f, .48f, 1 - age);
                for (int i = 0; i < 12; i++)
                {
                    float t = 2 * Mathf.PI * i / 12;
                    var d = new Rect(p.x + Mathf.Cos(t) * rad - 1.5f, p.y + Mathf.Sin(t) * rad * .62f - 1.5f, 3, 3);
                    if (land.Contains(d.min) && land.Contains(d.max)) GUI.DrawTexture(d, Texture2D.whiteTexture);
                }
            }
            GUI.color = before;
        }
    }
}

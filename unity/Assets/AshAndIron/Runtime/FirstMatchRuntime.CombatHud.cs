using System;
using System.Globalization;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchRuntime
    {
        const float DamageHudLifetime = .7f, OrderRippleLifetime = .48f;
        readonly DamageHudEntry[] damageHud = new DamageHudEntry[24];
        readonly OrderRippleEntry[] orderRipples = new OrderRippleEntry[4];
        MatchState combatHudOwner;
        int nextDamageHud, nextOrderRipple, damageHudTick = -1;
        GUIStyle damageHudStyle;

        struct DamageHudEntry
        {
            public string Text;
            public int X, Y, Seat, Id;
            public float Start, End;
        }

        struct OrderRippleEntry
        {
            public int X, Y;
            public bool Attack;
            public float Start, End;
        }

        void ResetCombatHudIfNeeded()
        {
            if (ReferenceEquals(combatHudOwner, state)) return;
            combatHudOwner = state;
            Array.Clear(damageHud, 0, damageHud.Length);
            Array.Clear(orderRipples, 0, orderRipples.Length);
            nextDamageHud = nextOrderRipple = 0;
            damageHudTick = -1;
        }

        bool DamageHudVisible(int seat, int id, int x, int y)
        {
            if (seat == FirstMatchRaces.PlayerTeam) return true;
            var visibility = MatchView.Visibility;
            if (visibility == null || x < 0 || y < 0 || x >= W || y >= H) return false;
            int cell = y * W + x;
            if (cell >= visibility.Length || visibility[cell] != 2) return false;
            var unit = Find(id) ?? state.buildings.Find(b => b.id == id);
            return unit != null && FirstMatchSimulation.TeamSees(state, FirstMatchRaces.PlayerTeam, unit);
        }

        void ObserveCombatHud()
        {
            ResetCombatHudIfNeeded();
            float now = Time.unscaledTime;
            int newest = damageHudTick;
            foreach (var hit in MatchView.Events)
            {
                if (hit.Kind != ViewEventKind.Hit || hit.Amount <= 0 || hit.Tick <= damageHudTick) continue;
                newest = Math.Max(newest, hit.Tick);
                if (!DamageHudVisible(hit.Seat, hit.Id, hit.X, hit.Y)) continue;
                damageHud[nextDamageHud] = new DamageHudEntry
                {
                    X = hit.X, Y = hit.Y, Seat = hit.Seat, Id = hit.Id,
                    Text = hit.Amount.ToString(CultureInfo.InvariantCulture),
                    Start = now, End = now + DamageHudLifetime
                };
                nextDamageHud = (nextDamageHud + 1) % damageHud.Length;
            }
            damageHudTick = newest;
        }

        void AddOrderRipple(int x, int y, bool attack)
        {
            ResetCombatHudIfNeeded();
            float now = Time.unscaledTime;
            orderRipples[nextOrderRipple] = new OrderRippleEntry { X = x, Y = y, Attack = attack, Start = now, End = now + OrderRippleLifetime };
            nextOrderRipple = (nextOrderRipple + 1) % orderRipples.Length;
        }

        Vector3 CombatHudPoint(HudLayout hud, int x, int y, float elevation)
        {
            var position = gameCamera.WorldToScreenPoint(new Vector3(x, elevation, y));
            return new Vector3(position.x / hud.Scale, hud.Height - position.y / hud.Scale, position.z);
        }

        static Rect CombatHudWorldArea(HudLayout hud) =>
            Rect.MinMaxRect(hud.InsetL + 4, hud.Top.yMax + 4, hud.Width - hud.InsetR - 4, hud.Bottom.yMin - 4);

        void DrawCombatHud(HudLayout hud)
        {
            if (gameCamera == null || menuOpen || sheet != SheetKind.None) return;
            if (Event.current.type == EventType.Repaint)
            {
                ResetCombatHudIfNeeded();
                var area = CombatHudWorldArea(hud);
                DrawDamageHud(hud, area);
                DrawOrderRipples(hud, area);
            }

            var alert = attackAlert.Top;
            var edge = AttackEdgeRect(hud, alert, out float angle);
            if (edge.width <= 0 || !alert.HasValue) return;
            if (Btn(edge, "", bannerStyle))
                JumpToAttack(alert.Value.X, alert.Value.Y);
            if (Event.current.type != EventType.Repaint) return;
            var matrix = GUI.matrix;
            var before = GUI.color;
            GUIUtility.RotateAroundPivot(angle, edge.center);
            GUI.color = new Color(1f, .83f, .51f);
            var point = edge.center;
            GUI.DrawTexture(new Rect(point.x - 8, point.y - 2, 15, 4), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(point.x + 3, point.y - 4, 5, 8), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(point.x + 8, point.y - 2, 3, 4), Texture2D.whiteTexture);
            GUI.color = before;
            GUI.matrix = matrix;
        }

        Rect AttackEdgeRect(HudLayout hud, FirstMatchAttackAlert.Entry? alert, out float angle)
        {
            angle = 0;
            if (gameCamera == null || menuOpen || sheet != SheetKind.None || paused || !alert.HasValue) return default;
            var point = CombatHudPoint(hud, alert.Value.X, alert.Value.Y, 0);
            var area = CombatHudWorldArea(hud);
            float size = hud.ControlH;
            if (area.width < size * 2 || area.height < size * 2 || point.z <= 0 ||
                area.Contains(new Vector2(point.x, point.y))) return default;
            var direction = new Vector2(point.x, point.y) - area.center;
            float xScale = (area.width - size) / (2 * Mathf.Max(.001f, Mathf.Abs(direction.x)));
            float yScale = (area.height - size) / (2 * Mathf.Max(.001f, Mathf.Abs(direction.y)));
            var centre = area.center + direction * Mathf.Min(xScale, yScale);
            angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            return new Rect(centre.x - size / 2, centre.y - size / 2, size, size);
        }

        bool CombatHudHit(Vector2 pixel, HudLayout hud) =>
            hud.ToPixels(AttackEdgeRect(hud, attackAlert.Top, out _)).Contains(pixel);

        void DrawDamageHud(HudLayout hud, Rect area)
        {
            float now = Time.unscaledTime;
            damageHudStyle ??= new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, richText = false
            };
            damageHudStyle.fontSize = FirstMatchHud.FontUnits(hud.Scale);
            var before = GUI.color;
            foreach (var damage in damageHud)
            {
                if (damage.End <= now || !DamageHudVisible(damage.Seat, damage.Id, damage.X, damage.Y)) continue;
                var point = CombatHudPoint(hud, damage.X, damage.Y, .9f);
                float age = Mathf.Clamp01((now - damage.Start) / DamageHudLifetime);
                var bounds = new Rect(point.x - 32, point.y - 29 - 17 * age, 64, 23);
                if (point.z <= 0 || !area.Contains(bounds.min) || !area.Contains(bounds.max)) continue;
                float opacity = Mathf.Min(1, (1 - age) * 2.5f);
                GUI.color = new Color(.07f, .04f, .02f, opacity);
                var shadow = bounds;
                shadow.position += Vector2.one;
                GUI.Label(shadow, damage.Text, damageHudStyle);
                GUI.color = new Color(1f, .85f, .56f, opacity);
                GUI.Label(bounds, damage.Text, damageHudStyle);
            }
            GUI.color = before;
        }

        void DrawOrderRipples(HudLayout hud, Rect area)
        {
            float now = Time.unscaledTime;
            var before = GUI.color;
            foreach (var order in orderRipples)
            {
                if (order.End <= now) continue;
                var p = CombatHudPoint(hud, order.X, order.Y, .08f);
                if (p.z <= 0 || !area.Contains(new Vector2(p.x, p.y))) continue;
                float age = Mathf.Clamp01((now - order.Start) / OrderRippleLifetime);
                float radius = Mathf.Lerp(7, 24, age);
                GUI.color = order.Attack ? new Color(1f, .45f, .32f, 1 - age) : new Color(1f, .82f, .48f, 1 - age);
                for (int i = 0; i < 16; i++)
                {
                    float angle = 2 * Mathf.PI * i / 16;
                    var dot = new Rect(p.x + Mathf.Cos(angle) * radius - 1.5f, p.y + Mathf.Sin(angle) * radius * .62f - 1.5f, 3, 3);
                    if (area.Contains(dot.min) && area.Contains(dot.max)) GUI.DrawTexture(dot, Texture2D.whiteTexture);
                }
            }
            GUI.color = before;
        }
    }
}

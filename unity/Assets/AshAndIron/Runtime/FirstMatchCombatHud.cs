using System;
using System.Collections.Generic;
using System.Globalization;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-305: pure, pooled combat feedback state. Damage numbers (fixed ring of Cap), order ripples (ring of RippleCap) and the
    // edge-arrow geometry for the AI-371 alert. Presentation only: reads view events, never writes a rule or a saved field.
    // Hit sparks and death puffs already live in FirstMatchCombatFx (pooled); this adds the part that was missing.
    public sealed class FirstMatchCombatHud
    {
        public const int Cap = 24, RippleCap = 4;
        public const float NumberLife = .7f, RippleLife = .48f, NumberSideDx = 24f, NumberRise = 12f;
        public struct Number { public string Text; public int X, Y; public float Start, End; }
        public struct Ripple { public int X, Y; public bool Attack; public float Start, End; }

        public readonly Number[] Numbers = new Number[Cap];
        public readonly Ripple[] Ripples = new Ripple[RippleCap];
        int nextNumber, nextRipple, lastTick = -1;
        static readonly string[] Cached = BuildCache();
        static string[] BuildCache() { var t = new string[100]; for (int i = 0; i < t.Length; i++) t[i] = i.ToString(CultureInfo.InvariantCulture); return t; }
        static string Label(int amount) => amount >= 0 && amount < Cached.Length ? Cached[amount] : amount.ToString(CultureInfo.InvariantCulture);

        public void Reset() { Array.Clear(Numbers, 0, Cap); Array.Clear(Ripples, 0, RippleCap); nextNumber = nextRipple = 0; lastTick = -1; }

        // Takes the Hit events of the newest tick; visible(e) decides fog. Returns the numbers spawned. The ring overwrites the oldest, so the pool never grows.
        public int Ingest(IReadOnlyList<ViewEvent> events, float now, Func<ViewEvent, bool> visible)
        {
            int spawned = 0, newest = lastTick;
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                if (e.Kind != ViewEventKind.Hit || e.Amount <= 0 || e.Tick <= lastTick) continue;
                if (e.Tick > newest) newest = e.Tick;
                if (visible != null && !visible(e)) continue;
                Numbers[nextNumber] = new Number { Text = Label(e.Amount), X = e.X, Y = e.Y, Start = now, End = now + NumberLife };
                nextNumber = (nextNumber + 1) % Cap; spawned++;
            }
            lastTick = newest;
            return spawned;
        }

        public void AddRipple(int x, int y, bool attack, float now)
        {
            Ripples[nextRipple] = new Ripple { X = x, Y = y, Attack = attack, Start = now, End = now + RippleLife };
            nextRipple = (nextRipple + 1) % RippleCap;
        }

        public int ActiveNumbers(float now) { int n = 0; foreach (var d in Numbers) if (d.End > now) n++; return n; }

        // The arrow sits on the border of the land rect, on the line from its centre to the off-screen point. angle in degrees (GUI space, y down).
        public static bool EdgeArrow(Vector2 point, Rect area, float size, out Rect rect, out float angle)
        {
            rect = default; angle = 0;
            if (area.width < size * 2 || area.height < size * 2 || area.Contains(point)) return false;
            var d = point - area.center;
            float sx = (area.width - size) / (2 * Mathf.Max(.001f, Mathf.Abs(d.x))), sy = (area.height - size) / (2 * Mathf.Max(.001f, Mathf.Abs(d.y)));
            var c = area.center + d * Mathf.Min(sx, sy);
            angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            rect = new Rect(c.x - size / 2, c.y - size / 2, size, size);
            return true;
        }
    }
}

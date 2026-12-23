using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.View;
using UnityEngine;

// AI-305 combat_fx: a visible hit spawns one pooled damage number, the ring never exceeds its cap, fog and repeats spawn none, and the
// alert edge arrow lands on the land rect border. Presentation only. Sparks and death puffs are the pooled FirstMatchCombatFx items
// already covered by combat_fx_pool_no_alloc and missile_fx_hit_on_landing.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyCombatHud(System.Text.StringBuilder keys)
    {
        var hud = new FirstMatchCombatHud();
        var hit = new List<ViewEvent> { new ViewEvent { Kind = ViewEventKind.Hit, Tick = 5, Id = 2, Seat = 0, X = 10, Y = 10, Amount = 7 } };
        Equal(1, hud.Ingest(hit, 1f, null), "combat_fx: a hit spawns one number");
        Equal("7", hud.Numbers[0].Text, "combat_fx: the number is the damage");
        Equal(0, hud.Ingest(hit, 1f, null), "combat_fx: the same tick spawns nothing twice");
        var hidden = new List<ViewEvent> { new ViewEvent { Kind = ViewEventKind.Hit, Tick = 6, Seat = 1, X = 3, Y = 3, Amount = 4 } };
        Equal(0, hud.Ingest(hidden, 1f, e => false), "combat_fx: a hit in the fog spawns nothing");
        var burst = new List<ViewEvent>();
        for (int i = 0; i < 100; i++) burst.Add(new ViewEvent { Kind = ViewEventKind.Hit, Tick = 7, Seat = 0, X = i % 20, Y = 5, Amount = 3 + i % 200 });
        hud.Ingest(burst, 1.1f, null);
        True(hud.ActiveNumbers(1.2f) == FirstMatchCombatHud.Cap && hud.Numbers.Length == FirstMatchCombatHud.Cap, "combat_fx: the number pool stays at its cap");
        Equal(0, hud.ActiveNumbers(3f), "combat_fx: numbers expire");
        for (int i = 0; i < 9; i++) hud.AddRipple(i, i, i % 2 == 0, 0f);
        Equal(FirstMatchCombatHud.RippleCap, hud.Ripples.Length, "combat_fx: the ripple pool stays at its cap");
        var land = new Rect(4, 60, 360, 400);
        True(FirstMatchCombatHud.EdgeArrow(new Vector2(900, 200), land, 48, out var r, out float ang) && r.xMin >= land.xMin && r.xMax <= land.xMax && r.yMin >= land.yMin && r.yMax <= land.yMax && Mathf.Abs(ang) < 45f, "combat_fx: an alert to the right lands on the right edge");
        True(!FirstMatchCombatHud.EdgeArrow(new Vector2(100, 200), land, 48, out _, out _), "combat_fx: an on-screen alert has no edge arrow");
        VerifyAlertArrow(land);
        VerifyRippleAndNumbers();
        keys.Append(" combat_fx=1");
    }

    // AI-384: the arrow is generated pixels (no glyph), its tip points at the attack, and its tap target is at least 48 dp.
    static void VerifyAlertArrow(Rect land)
    {
        int n = FirstMatchCombatHud.ArrowTextureSize;
        foreach (var angle in new[] { 0f, 45f, 90f, 180f, -90f, -135f })
        {
            var px = FirstMatchCombatHud.ArrowPixels(angle);
            var tip = Vector2.zero; int filled = 0;
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            {
                var c = px[j * n + i]; if (!c.Equals(FirstMatchCombatHud.ArrowFill)) continue;
                filled++;
                var d = new Vector2(i + .5f - n / 2f, n / 2f - (j + .5f)); // GUI space, y down
                if (d.sqrMagnitude > tip.sqrMagnitude) tip = d;
            }
            True(filled > n * n / 12, "combat_fx: the arrow is a solid shape at " + angle);
            True(Mathf.Abs(Mathf.DeltaAngle(angle, Mathf.Atan2(tip.y, tip.x) * Mathf.Rad2Deg)) < 8f, "combat_fx: the arrow tip points at " + angle);
            True(px[0].a == 0, "combat_fx: the arrow is not a filled square");
        }
        var h = FirstMatchHud.Compute(412, 839, new Rect(0, 0, 412, 839));
        var area = Rect.MinMaxRect(4, h.Top.yMax + 4, h.Width - 4, h.AlertBtn.y);
        var far = new[] { new Vector2(900, 0), new Vector2(0, 900), new Vector2(-900, 0), new Vector2(0, -900), new Vector2(900, -900) };
        foreach (var dir in far)
        {
            var point = area.center + dir;
            True(FirstMatchCombatHud.PlaceEdgeArrow(point, h, h.MiniBig.width > 0, out var r, out float ang), "combat_fx: an off-screen attack has an arrow " + dir);
            var to = point - r.center;
            True(Mathf.Abs(Mathf.DeltaAngle(ang, Mathf.Atan2(to.y, to.x) * Mathf.Rad2Deg)) < 12f, "combat_fx: the arrow angle leads to the attack " + dir);
            True(h.ToPixels(r).width >= FirstMatchGesture.MinTargetDp && h.ToPixels(r).height >= FirstMatchGesture.MinTargetDp, "combat_fx: the arrow hit area is at least 48 dp");
            True(!r.Overlaps(h.AlertBtn) && !r.Overlaps(h.Bottom) && !r.Overlaps(h.Top) && !r.Overlaps(h.MiniBig), "combat_fx: the arrow is clear of the HUD " + dir);
        }
    }

    // AI-384: the ripple is a wide ring at the default zoom, and damage numbers never touch the HP bar or each other.
    static void VerifyRippleAndNumbers()
    {
        var h = FirstMatchHud.Compute(412, 839, new Rect(0, 0, 412, 839));
        float close = Mathf.Max(12.8f, 7f / (412f / 839f));
        foreach (var size in new[] { close, FirstMatchRuntime.ZoomNormal(close), FirstMatchRuntime.ZoomFar(close) })
        {
            float cell = 839f / (2f * size) / h.Scale;
            var from = FirstMatchCombatHud.RippleRect(Vector2.zero, 0f, cell); var to = FirstMatchCombatHud.RippleRect(Vector2.zero, 1f, cell);
            True(to.width * h.Scale >= 64f && to.width >= from.width * 2f, "combat_fx: the ripple expands to at least 64 px at zoom " + size);
        }
        True(FirstMatchCombatHud.RippleColour(true) != FirstMatchCombatHud.RippleColour(false), "combat_fx: move and attack ripples differ in colour");
        True(FirstMatchCombatHud.RingPixels()[FirstMatchCombatHud.RingTextureSize * (FirstMatchCombatHud.RingTextureSize / 2) + FirstMatchCombatHud.RingTextureSize / 2].a < 64, "combat_fx: the ripple is a ring, not a disc");

        var bar = new Rect(100, 200, 18, 3);
        var hud = new FirstMatchCombatHud();
        var hits = new List<ViewEvent>();
        for (int i = 0; i < FirstMatchCombatHud.NumberSlots; i++) hits.Add(new ViewEvent { Kind = ViewEventKind.Hit, Tick = 1, Id = 2, X = 10 + i % 2, Y = 10, Amount = 10 });
        hud.Ingest(hits, 0f, null);
        var boxes = new List<Vector2>();
        for (int i = 0; i < hits.Count; i++)
        {
            foreach (var age in new[] { 0f, .5f, 1f }) True(!FirstMatchCombatHud.NumberRect(bar, hud.Numbers[i].Slot, age, 17.5f).Overlaps(bar), "combat_fx: a number never intersects the HP bar");
            var at = FirstMatchCombatHud.NumberRect(bar, hud.Numbers[i].Slot, 0f, 17.5f).center + new Vector2((hud.Numbers[i].X - 10) * FirstMatchCombatHud.NominalCell, 0f);
            True(boxes.TrueForAll(o => Mathf.Abs(o.x - at.x) >= 18f || Mathf.Abs(o.y - at.y) >= 13f), "combat_fx: simultaneous numbers do not stack");
            boxes.Add(at);
        }
        var apart = new FirstMatchCombatHud();
        apart.Ingest(new List<ViewEvent> { new ViewEvent { Kind = ViewEventKind.Hit, Tick = 1, X = 9, Y = 10, Amount = 4 }, new ViewEvent { Kind = ViewEventKind.Hit, Tick = 1, X = 9, Y = 11, Amount = 4 } }, 0f, null);
        Equal(0, apart.Numbers[0].Slot + apart.Numbers[1].Slot, "combat_fx: hits that cannot overlap keep their numbers on their own unit");
    }
}

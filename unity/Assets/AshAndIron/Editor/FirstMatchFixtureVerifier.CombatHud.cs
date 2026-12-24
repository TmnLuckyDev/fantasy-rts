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
        for (int i = 0; i < 100; i++) burst.Add(new ViewEvent { Kind = ViewEventKind.Hit, Tick = 7, Id = 10 + i, Seat = 0, X = i % 20, Y = 5, Amount = 3 + i % 200 });
        hud.Ingest(burst, 1.1f, null);
        True(hud.ActiveNumbers(1.2f) == FirstMatchCombatHud.Cap && hud.Numbers.Length == FirstMatchCombatHud.Cap, "combat_fx: the number pool stays at its cap");
        Equal(0, hud.ActiveNumbers(3f), "combat_fx: numbers expire");
        for (int i = 0; i < 9; i++) hud.AddMark(i, i, i % 2 == 0, 0f);
        True(hud.Marks.Length == FirstMatchCombatHud.MarkCap && hud.Marks[0].X == 8f, "combat_fx: only the newest order marker is kept");
        var land = new Rect(4, 60, 360, 400);
        True(FirstMatchCombatHud.EdgeArrow(new Vector2(900, 200), land, 48, out var r, out float ang) && r.xMin >= land.xMin && r.xMax <= land.xMax && r.yMin >= land.yMin && r.yMax <= land.yMax && Mathf.Abs(ang) < 45f, "combat_fx: an alert to the right lands on the right edge");
        True(!FirstMatchCombatHud.EdgeArrow(new Vector2(100, 200), land, 48, out _, out _), "combat_fx: an on-screen alert has no edge arrow");
        VerifyAlertArrow(land);
        VerifyMarkAndNumbers();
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

    // AI-439: the order marker, and damage numbers never touch the HP bar or each other.
    static void VerifyMarkAndNumbers()
    {
        var centre = new Vector2(200, 300);
        var ring = FirstMatchCombatHud.MarkRect(centre);
        True(ring.center == centre && ring.width == 36f, "order_marker: a 36 px ring centred on the spot");
        for (int i = 0; i < FirstMatchCombatHud.Heads; i++)
        {
            var from = FirstMatchCombatHud.HeadRect(centre, i, 0f).center - centre; var to = FirstMatchCombatHud.HeadRect(centre, i, 1f).center - centre;
            True(to.magnitude < from.magnitude * .6f && Vector2.Dot(from.normalized, to.normalized) > .99f, "order_marker: arrowhead " + i + " closes inward");
            True(FirstMatchCombatHud.HeadPixels(i)[FirstMatchCombatHud.HeadTextureSize * (FirstMatchCombatHud.HeadTextureSize / 2) + FirstMatchCombatHud.HeadTextureSize / 2].a == 255, "order_marker: arrowhead " + i + " is solid");
        }
        True(FirstMatchCombatHud.MarkLife >= .7f && FirstMatchCombatHud.MarkLife <= .9f && FirstMatchCombatHud.MarkAlpha(0f) == 1f && FirstMatchCombatHud.MarkAlpha(1f) == 0f, "order_marker: full at once, gone after about 0.8 s");
        var gold = FirstMatchCombatHud.MarkColour(false); var red = FirstMatchCombatHud.MarkColour(true);
        True(gold.g > .7f && red.g < .5f, "order_marker: gold for move, red for attack");
        True(FirstMatchCombatHud.RingPixels()[FirstMatchCombatHud.RingTextureSize * (FirstMatchCombatHud.RingTextureSize / 2) + FirstMatchCombatHud.RingTextureSize / 2].a < 64, "order_marker: the ring is a ring, not a disc");

        var bar = new Rect(100, 200, 18, 3);
        var hud = new FirstMatchCombatHud();
        var hits = new List<ViewEvent>();
        for (int i = 0; i < FirstMatchCombatHud.Cap; i++) hits.Add(new ViewEvent { Kind = ViewEventKind.Hit, Tick = 1, Id = 2 + i, X = 10 + i % 2, Y = 10, Amount = 10 });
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
        apart.Ingest(new List<ViewEvent> { new ViewEvent { Kind = ViewEventKind.Hit, Tick = 1, Id = 1, X = 9, Y = 10, Amount = 4 }, new ViewEvent { Kind = ViewEventKind.Hit, Tick = 1, Id = 2, X = 9, Y = 11, Amount = 4 } }, 0f, null);
        Equal(0, apart.Numbers[0].Slot + apart.Numbers[1].Slot, "combat_fx: hits that cannot overlap keep their numbers on their own unit");
    }
}

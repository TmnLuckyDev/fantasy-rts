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
        keys.Append(" combat_fx=1");
    }
}

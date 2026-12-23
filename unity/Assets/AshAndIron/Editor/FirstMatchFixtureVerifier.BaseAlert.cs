using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier // AI-371: base_alert
{
    // The off-screen attack alert, the HQ HP bar below 75%, and the building hit area (drawn bounds joined with the footprint, not a circle at the anchor).
    private static void VerifyBaseAlert()
    {
        var s = RallyScene(out _); var t = new FirstMatchAttackAlert(); t.Observe(s);
        var hall = FirstMatchSimulation.Find(s, 1); int max = FirstMatchCommandCard.MaxHp(hall);
        s.tick += 1; hall.hp -= 5; t.Observe(s);
        True(FirstMatchAttackAlert.OffScreen(t.Visible, (x, y) => false) is { } a && a.X == hall.x && a.Y == hall.y && a.Kind == "base", "base_alert: damage off screen raises the button for the hit cell");
        True(FirstMatchAttackAlert.OffScreen(t.Visible, (x, y) => true) == null, "base_alert: damage on screen raises no button");
        True(FirstMatchAttackAlert.InLand(100, 400, 360, 740, 150, 90) && !FirstMatchAttackAlert.InLand(100, 100, 360, 740, 150, 90) && !FirstMatchAttackAlert.InLand(100, 700, 360, 740, 150, 90) && !FirstMatchAttackAlert.InLand(-5, 400, 360, 740, 150, 90), "base_alert: only the land between the bars counts as seen");
        True(!FirstMatchAttackAlert.HqLow(max, max) && !FirstMatchAttackAlert.HqLow(max * 3 / 4, max) && FirstMatchAttackAlert.HqLow(max * 3 / 4 - 1, max) && !FirstMatchAttackAlert.HqLow(0, max), "base_alert: the HQ HP shows only below 75%");
        foreach (var px in new[] { new Vector2(360, 740), new Vector2(412, 915) })
        {
            var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y));
            True(h.AlertBtn.height >= 48f && !h.AlertBtn.Overlaps(h.Toast) && h.AlertBtn.yMax < h.Bottom.y && h.AlertBtn.y > h.Top.yMax, "base_alert: the alert button is 48 high, above the toast, inside the land band");
            True(h.HqBar.width >= 150f && h.HqBar.height >= 14f && !h.HqBar.Overlaps(h.Notice) && !h.HqBar.Overlaps(h.Resources[0]) && !h.HqBar.Overlaps(h.Base) && h.HqBar.xMax <= h.Width, "base_alert: the HQ HP bar is legible beside the tiles and the notice");
        }
        // Hit area: the roof (above the anchor) and a footprint corner both select the Hall; a Footman in front keeps priority.
        var sprite = Rect.MinMaxRect(100, 150, 220, 300); var foot = Rect.MinMaxRect(90, 140, 230, 200);
        var join = FirstMatchTapPick.Join(sprite, foot);
        True(join.Contains(new Vector2(160, 290)) && join.Contains(new Vector2(92, 142)) && !join.Contains(new Vector2(80, 142)), "base_alert: the hit rect is the sprite bounds joined with the footprint");
        True(FirstMatchTapPick.FootHalf("Town Hall") > FirstMatchTapPick.FootHalf("Barracks") && FirstMatchTapPick.FootHalf("Barracks") > FirstMatchTapPick.FootRadiusCells * .9f, "base_alert: every building has a footprint half-extent");
        var bodies = new List<TapBody> { new TapBody { id = 1, order = 5, rect = join, feetY = 10, feetScreen = new Vector2(160, 170), painted = true }, new TapBody { id = 2, order = 5, rect = Rect.MinMaxRect(300, 150, 400, 260), feetY = 10, feetScreen = new Vector2(350, 170), painted = true } };
        Equal(1, FirstMatchTapPick.Body(bodies, new Vector2(160, 290)), "base_alert: a roof tap selects the building");
        Equal(1, FirstMatchTapPick.Body(bodies, new Vector2(93, 143)), "base_alert: a footprint corner tap selects the building");
        Equal(-1, FirstMatchTapPick.Body(bodies, new Vector2(260, 290)), "base_alert: a tap beside the building selects nothing");
        True(FirstMatchTapPick.SnapsTo("") && FirstMatchTapPick.SnapsTo("repair") && FirstMatchTapPick.SnapsTo("attack") && !FirstMatchTapPick.SnapsTo("move") && !FirstMatchTapPick.SnapsTo("rally"), "base_alert: select, Repair and Attack snap to the building; Move and Rally keep the ground");
        // Repair on a damaged HQ roof tap: the roof's ground cell is 3 cells behind the anchor (old miss); the snapped anchor is accepted.
        hall.hp = max / 2; Unit(s, 77, 0, "Peasant", hall.x + 3, hall.y - 3);
        var miss = FirstMatchCommandCard.ArmedOrder(s, "repair", L(77), hall.x, hall.y + 3, null, out _, out _, out _, out _, out _);
        True(miss.Length > 0, "base_alert: the old roof cell misses the Hall");
        miss = FirstMatchCommandCard.ArmedOrder(s, "repair", L(77), hall.x, hall.y, hall, out var order, out var ids, out var tx, out var ty, out var target);
        True(miss == "" && order == FirstMatchSimulation.RepairOrder && target == hall.id && ids.Length == 1, "base_alert: Repair on the Hall's snapped roof tap is accepted");
        Equal("", FirstMatchCommandCard.Execute(s, order, ids, tx, ty, target, out _), "base_alert: the Repair order is accepted by the rules");
        // Construction bar: own foundation while building, an enemy one only when visible, gone when Ready.
        var site = new MatchUnit { id = 90, team = 0, kind = "Barracks", x = 20, y = 20, hp = 40, order = "Building", work = FirstMatchTroops.BuildTicks("Barracks") / 2 };
        float bf = FirstMatchAttackAlert.BuildFraction(site, true);
        True(bf > .45f && bf < .55f && FirstMatchAttackAlert.BuildFraction(site, false) < 0, "base_alert: the bar fills with progress and hides when the site is not visible");
        site.order = "Ready"; True(FirstMatchAttackAlert.BuildFraction(site, true) < 0, "base_alert: the bar is gone when construction completes");
        // Towers: every race's tower kind shoots a visible tracer arrow plus a muzzle flash.
        foreach (var tk in new[] { FirstMatchRaces.GuardTower, FirstMatchRaces.WatchTower, FirstMatchRaces.StoneBastion, FirstMatchRaces.LivingWatchtower, FirstMatchRaces.BoneSpire })
        {
            var fx = NewFx();
            try
            {
                var ts = Arena(); ts.buildings.Add(new MatchUnit { id = 91, team = 0, kind = tk, x = 10, y = 13, hp = 400, order = "Ready", targetX = 10, targetY = 13 }); Unit(ts, 41, 1, "Grunt", 13, 13, "Stop");
                int strikes = 0; fx.Observe(ts, 0); for (int i = 0; i < 3 && fx.MuzzleFlashes == 0; i++) FxStep(ts, fx, ref strikes);
                True(fx.MuzzleFlashes == 1 && fx.ActiveArrows >= 1, "base_alert: a " + tk + " shot draws a flash at the tower top and an arrow to the target");
            }
            finally { DropFx(fx); }
        }
        var src = RuntimeSource(); var aw = System.IO.File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.Awareness.cs");
        True(src.Contains("var bld=BuildingBodyAt(tapScreen);") && src.Contains("nearest==null&&FirstMatchTapPick.SnapsTo(armed)") && src.Contains("DrawCombatHud(h);") && src.Contains("DrawHqHp(h);") && src.Contains("DrawMiniAlerts(map);"), "base_alert: the runtime wires the building snap, the edge alert, the HQ bar and the minimap mark");
        var fx405 = System.IO.File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.CombatHud.cs");
        True(fx405.Contains("JumpToAttack(alert.X, alert.Y)") && fx405.Contains("h.ToPixels(r).Contains(pixel)") && !aw.Contains("TAP TO VIEW"), "base_alert: the one alert jumps like LAST ATTACK and blocks world taps");
    }
}

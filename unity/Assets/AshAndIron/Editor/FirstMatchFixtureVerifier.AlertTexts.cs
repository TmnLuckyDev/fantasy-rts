using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier // AI-405: alerts_405
{
    // One attack alert, no late move order, two-part messages, the current zoom level, one copy of a message, the ring behind the building.
    static void VerifyAlertTexts(System.Text.StringBuilder keys)
    {
        AlertGeometry();
        var was = FirstMatchAtlasArt.Forced;
        var logged = Debug.unityLogger.filterLogType; // the orders and art loads of this stage are not new pins
        try { Debug.unityLogger.filterLogType = LogType.Warning; FirstMatchAtlasArt.Force(true); AlertInTheRuntime(); }
        finally { Debug.unityLogger.filterLogType = logged; FirstMatchAtlasArt.Force(was); }
        keys.Append(" alerts_405=1");
    }

    static void AlertGeometry()
    {
        foreach (var px in new[] { new Vector2(320, 693), new Vector2(360, 740), new Vector2(412, 915), new Vector2(1080, 2340) })
        {
            var plain = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y));
            foreach (var h in new[] { plain, FirstMatchHud.WithTrainStrip(plain) })
                foreach (var minimap in new[] { true, false })
                    for (int angle = 0; angle < 360; angle += 15)
                    {
                        var point = new Vector2(h.Width / 2, h.Height / 2) + 4000f * new Vector2(Mathf.Cos(angle * Mathf.Deg2Rad), Mathf.Sin(angle * Mathf.Deg2Rad));
                        bool shown = minimap && h.MiniBig.width > 0; string at = " at " + px + " angle " + angle + " minimap " + shown;
                        True(FirstMatchCombatHud.PlaceEdgeArrow(point, h, shown, out var arrow, out _), "alerts_405: an off-screen attack has an alert" + at);
                        var all = FirstMatchCombatHud.AlertWithLabel(ref arrow, h, shown, out var label);
                        True(h.ToPixels(all).width >= FirstMatchGesture.MinTargetDp && h.ToPixels(all).height >= FirstMatchGesture.MinTargetDp, "alerts_405: the alert is at least 48 dp" + at);
                        True(label.width >= 100 && !label.Overlaps(arrow) && all.xMin >= 0 && all.xMax <= h.Width, "alerts_405: the words sit beside the arrow, on screen: " + label + at);
                        True(!all.Overlaps(h.Bottom) && !all.Overlaps(h.Top) && !all.Overlaps(FirstMatchHud.AwarenessRow(h)) && !all.Overlaps(h.Toast) && !(shown && all.Overlaps(h.MiniBig)), "alerts_405: clear of the card, the bars, the toast and the minimap: " + all + at);
                    }
        }
        var was = new Rect(10, 10, 100, 50);
        True(FirstMatchCombatHud.LateAlertTap(was, 5f, 5.3f, new Vector2(50, 30)), "alerts_405: a tap just after the alert is dropped");
        True(!FirstMatchCombatHud.LateAlertTap(was, 5f, 5.01f + FirstMatchCombatHud.AlertGrace, new Vector2(50, 30)), "alerts_405: the grace time ends");
        True(!FirstMatchCombatHud.LateAlertTap(was, 5f, 5.3f, new Vector2(200, 30)) && !FirstMatchCombatHud.LateAlertTap(was, -1f, 0f, new Vector2(50, 30)), "alerts_405: only the alert's own area, and only after one was drawn");
        Equal("ZOOM\nNEAR", FirstMatchRuntime.ZoomLabel(0), "alerts_405: the button names the close level while close");
        Equal("ZOOM\nMID", FirstMatchRuntime.ZoomLabel(1), "alerts_405: normal");
        Equal("ZOOM\nFAR", FirstMatchRuntime.ZoomLabel(2), "alerts_405: far");
        True(FirstMatchRuntime.Repeats("a", "a", "") && FirstMatchRuntime.Repeats("a", "", "a") && !FirstMatchRuntime.Repeats("a", "b", "c") && !FirstMatchRuntime.Repeats("", "", ""), "alerts_405: the top line gives way to the same words elsewhere");
    }

    static void AlertInTheRuntime()
    {
        var s = FirstMatchSimulation.NewMatchOnMap(new MatchSetup(), ClassicSettings());
        var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        using var stage = new TouchStage(s);
        var p = stage.P; var h = FirstMatchHud.Compute(824, 1678, new Rect(0, 0, 824, 1678));
        p.Set("hud", h); p.Set("hudW", Screen.width); p.Set("hudH", Screen.height); p.Set("hudSafe", Screen.safeArea);
        float close = Mathf.Max(12.8f, 7f / stage.Cam.aspect);
        stage.Frame(hall, close);

        // The selection ring of the painted Hall goes round its base and under its picture.
        var view = p.Get<System.Collections.Generic.Dictionary<int, GameObject>>("views")[hall.id];
        var ring = view.transform.Find("selection ring"); var art = view.transform.Find("painted sprite").GetComponent<SpriteRenderer>();
        var box = art.sprite.bounds; // the painted picture itself (a world box would flatten the tilted sprite)
        var low = stage.Cam.WorldToScreenPoint(art.transform.TransformPoint(new Vector3(box.min.x, box.min.y))); var high = stage.Cam.WorldToScreenPoint(art.transform.TransformPoint(new Vector3(box.max.x, box.max.y)));
        var drawn = Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        var centre = stage.Cam.WorldToScreenPoint(ring.position);
        var front = stage.Cam.WorldToScreenPoint(ring.position - Vector3.forward * ring.lossyScale.y * .5f);
        var side = stage.Cam.WorldToScreenPoint(ring.position + Vector3.right * ring.lossyScale.x * .5f);
        True(centre.y > drawn.yMin && front.y < drawn.yMin && side.x > drawn.xMax, "alerts_405: the ring goes round the Hall's base: centre " + centre.y + " front " + front.y + " side " + side.x + " Hall " + drawn);
        foreach (var half in ring.GetComponentsInChildren<SpriteRenderer>(true)) True(half.sortingOrder < art.sortingOrder, "alerts_405: the ring is drawn behind the Hall: " + half.sortingOrder + " / " + art.sortingOrder);

        // One alert: nothing while the hit is on screen, the arrow with words once it is not.
        var alert = p.Get<FirstMatchAttackAlert>("attackAlert");
        alert.Observe(s); s.tick++; hall.hp -= 5; alert.Observe(s);
        var args = new object[] { h, null, null, null, null, null };
        False((bool)p.Ret("EdgeAlert", args), "alerts_405: no alert for an attack on screen");
        True(p.Ret("OffScreenAlert") == null, "alerts_405: and no top line or minimap mark for it either");
        stage.Cam.transform.position += new Vector3(40, 0, 0);
        True((bool)p.Ret("EdgeAlert", args), "alerts_405: the alert shows once the attack is off screen");
        var area = h.ToPixels((Rect)args[1]); var words = h.ToPixels((Rect)args[3]);
        True((bool)p.Ret("CombatHudHit", words.center, h), "alerts_405: the words take the tap too");
        p.Set("sheet", SheetKind.Build);
        False((bool)p.Ret("EdgeAlert", args), "alerts_405: a sheet hides the arrow (the top line stands in)");
        p.Set("sheet", SheetKind.None);
        var src = RuntimeSource();
        True(!src.Contains("DrawBaseAlertButton") && src.Contains("if(off.HasValue)") && src.Contains("var attackText=AttackHeaderText(h,off.Value);") && src.Contains("if(ShowLastAttack(h))"), "alerts_405: no button, no second banner, no LAST ATTACK beside a live alert");

        // A tap in the alert's area just after it went away is not a map tap.
        s.tick += FirstMatchAttackAlert.Lifetime; alert.Observe(s);
        p.Set("alertShown", area); p.Set("alertShownAt", Time.unscaledTime);
        True((bool)p.Ret("CombatHudHit", area.center, h), "alerts_405: the late tap is held back");
        p.Set("alertShownAt", -1f);
        False((bool)p.Ret("CombatHudHit", area.center, h), "alerts_405: without a shown alert the land takes the tap");

        // A message that reports both has two parts.
        var toast = p.Get<HudToast>("toast");
        for (int i = 0; i < s.bank.Length; i++) s.bank[i] = 0;
        p.Set("placedCount", 1); p.Call("EndPlacementShort", "Barracks");
        True(toast.Done == "Barracks x1 placed" && toast.Refused.StartsWith("Need ") && toast.Text == p.Get<string>("notice"), "alerts_405: placed and short are two parts: " + toast.Done + " | " + toast.Refused);
        p.Call("RefuseTraining", "3 of 5 Footmen queued: not enough gold");
        True(toast.Done == "3 of 5 Footmen queued" && toast.Refused == "Not enough gold", "alerts_405: queued and refused are two parts: " + toast.Done + " | " + toast.Refused);
        p.Call("RefuseTraining", "Population full");
        True(toast.Done == "" && toast.Refused == "" && toast.Bad, "alerts_405: a plain refusal stays one red line");

        // One copy of a refused placement: the label at the ghost, not the toast and the top line as well.
        const string explore = "Explore that ground first.";
        var placing = p.Get<FirstMatchPlacement>("placing"); placing.Begin("Barracks", hall.x, hall.y); placing.MoveTo(hall.x + 30, hall.y);
        p.Set("ghostReason", FirstMatchSimulation.BuildUnexplored); p.Set("notice", explore); toast.Show(explore, Time.unscaledTime);
        Equal(explore, (string)p.Ret("GhostLabelText"), "alerts_405: the ghost label says why");
        False((bool)p.Ret("ToastShown", h), "alerts_405: no toast with the same words");
        Equal("", (string)p.Ret("HeaderText", h), "alerts_405: no top line with the same words");
        placing.Cancel(); True((bool)p.Ret("ToastShown", h), "alerts_405: without a label the toast is the one copy");
        Equal("", (string)p.Ret("HeaderText", h), "alerts_405: the top line waits for the toast");
        toast.Clear(); Equal(explore, (string)p.Ret("HeaderText", h), "alerts_405: then shows the rest of the notice lifetime");
    }
}

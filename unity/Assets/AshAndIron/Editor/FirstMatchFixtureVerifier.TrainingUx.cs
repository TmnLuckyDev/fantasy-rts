using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-303 training_ux: x5 is five ordinary orders (prefix accepted and reported), heroes stay x1, the strip follows the queue, cancel newest refunds as before,
// refusals name the exact shortage, a new match starts clean, delivery lines stay off the status line and the strip overlaps no other HUD control.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyTrainingUx(StringBuilder keys)
    {
        var logger = Debug.unityLogger; bool logEnabled = logger.logEnabled;
        logger.logEnabled = false; // the HUD's live diagnostics stay out of the pinned trace
        try { TrainingUxOrders(); TrainingUxLayout(); }
        finally { logger.logEnabled = logEnabled; }
        keys.Append(" training_ux=1");
    }

    static void TrainingUxOrders()
    {
        var s = ProgressionScene(false);
        var barracks = ReadyBuilding(s, 0, Role.Barracks, 9, 9);
        for (int i = 0; i < 3; i++) ReadyBuilding(s, 0, Role.Farm, 12 + 2 * i, 16);
        var layout = FirstMatchHud.Compute(412, 839, new Rect(0, 0, 412, 839));
        using var probe = new InputProbe(s);
        probe.Set("hud", layout); probe.Set("hudW", Screen.width); probe.Set("hudH", Screen.height); probe.Set("hudSafe", Screen.safeArea);
        var strip = layout.ToPixels(FirstMatchHud.TrainStrip(layout)).center;
        probe.Call("RefreshCard");
        False((bool)probe.Ret("IsHud", strip), "training_ux: no strip without a producer");
        void SelectBuilding() { probe.Set("selected", -1); probe.Set("siteSel", barracks.id); probe.Call("RefreshCard"); }
        SelectBuilding();
        True((bool)probe.Ret("IsHud", strip), "training_ux: the strip takes its own taps");

        string footman = FirstMatchRaces.Footman; int cost = FirstMatchTroops.GoldCost(footman);
        void Tap() { probe.Call("CardTap", FirstMatchCommandCard.TrainFootman); }
        void Buy() { Tap(); if (FirstMatchCommandCard.NeedsConfirm(footman, probe.Get<int>("trainBatch"))) Tap(); }
        void Empty() { while (barracks.queued > 0) probe.Call("CancelQueue"); }
        string Notice() => probe.Get<string>("notice");

        probe.Set("trainBatch", 5);
        True(cost * 5 >= FirstMatchCommandCard.ConfirmGold && !FirstMatchCommandCard.NeedsConfirm(footman), "training_ux: five Footmen cross the confirm price, one does not");
        Tap(); Equal(0, barracks.queued, "training_ux: the first x5 tap only asks");
        Equal("Tap again to buy 5 Footmen (" + cost * 5 + "g)", Notice(), "training_ux: the confirm names the x5 total");
        Tap(); Equal(5, barracks.queued, "training_ux: the second tap queues five");
        Equal(5000 - 5 * cost, s.bank[0], "training_ux: five ordinary charges");
        Equal("5 Footmen queued.", Notice(), "training_ux: the accepted count");
        Empty(); Equal(5000, s.bank[0], "training_ux: cancels refund everything");

        s.bank[0] = 3 * cost + 20; Buy();
        Equal(3, barracks.queued, "training_ux: the affordable prefix");
        Equal("3 of 5 Footmen queued: not enough gold", Notice(), "training_ux: partial for gold");
        Empty(); s.bank[0] = 5000;
        int reserved = s.reserved[0]; s.used[0] = FirstMatchSimulation.PopulationLimit(s, 0) - 2 - reserved; Buy();
        Equal(2, barracks.queued, "training_ux: two fit");
        Equal("2 of 5 Footmen queued: population full", Notice(), "training_ux: partial for population");
        Buy(); Equal(2, barracks.queued, "training_ux: none fit"); Equal("Population full", Notice(), "training_ux: population refusal, no hint");
        Empty(); s.used[0] = 3;

        probe.Set("trainBatch", 1);
        s.bank[0] = cost - 40; Tap(); Equal("Need 40 gold", Notice(), "training_ux: the gold shortage"); Equal(0, barracks.queued, "training_ux: nothing queued");
        Equal("Need 10 wood", FirstMatchTraining.Refusal(FirstMatchTroops.TrainWood, FirstMatchRaces.NeraThePathfinder, 0, FirstMatchTroops.UnitWood(FirstMatchRaces.NeraThePathfinder) - 10, ""), "training_ux: the wood shortage");
        s.bank[0] = 5000;

        // Strip order, head progress, cancel newest.
        Tap(); probe.Call("CardTap", FirstMatchCommandCard.TrainPikeman);
        for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(s, NoThink);
        var args = new object[] { barracks, 0f };
        var queued = (string[])probe.Ret("QueueOf", args);
        Equal(footman + "," + FirstMatchTroops.Pikeman, string.Join(",", queued), "training_ux: head first, newest last");
        Equal(barracks.cooldown / (float)FirstMatchTroops.TrainTicks(footman), (float)args[1], "training_ux: the head's progress");
        True((float)args[1] > 0f, "training_ux: the progress moves");
        int gold = s.bank[0];
        probe.Call("CancelQueue");
        Equal(1, barracks.queued, "training_ux: one recruit left");
        Equal(footman, FirstMatchTroops.HeadKind(s, barracks), "training_ux: the newest went");
        Equal(gold + FirstMatchTroops.GoldCost(FirstMatchTroops.Pikeman), s.bank[0], "training_ux: its full refund");
        Equal("0,1,2", string.Join(",", FirstMatchTraining.Icons(3, 6)), "training_ux: icons");
        Equal("0,1,-5,7", string.Join(",", FirstMatchTraining.Icons(8, 4)), "training_ux: a long queue keeps the head and the newest");

        // Heroes stay x1.
        Empty(); var hall = FirstMatchScout.Hall(s, 0); probe.Set("siteSel", -1); probe.Select(hall.id); probe.Set("trainBatch", 5); probe.Call("RefreshCard");
        string hero = FirstMatchRaces.AldrenTheWarden; string heroId = "TRAIN " + hero.ToUpperInvariant();
        probe.Call("CardTap", heroId); probe.Call("CardTap", heroId);
        Equal(1, hall.queued, "training_ux: one hero at x5");

        // Status line: deliveries are filtered, other simulation lines pass.
        probe.Set("notice", "Selected.");
        probe.Call("ObserveSimulationNotice", FirstMatchTraining.DeliveryNotice); Equal("Selected.", Notice(), "training_ux: delivery filtered");
        probe.Call("ObserveSimulationNotice", "Farm repaired."); Equal("Farm repaired.", Notice(), "training_ux: other lines pass");

        // A new match: clean status, x1, no toast or armed purchase.
        probe.Set("trainBatch", 5); probe.Set("buyPending", "x"); probe.Get<HudToast>("toast").Show("old", Time.unscaledTime);
        probe.Call("NewStateWithoutSaving");
        Equal(FirstMatchHud.StartNotice, Notice(), "training_ux: clean status at match start");
        Equal(1, probe.Get<int>("trainBatch"), "training_ux: a new match is x1");
        False(probe.Get<HudToast>("toast").Active(Time.unscaledTime), "training_ux: no old toast");
        Equal("", probe.Get<string>("buyPending"), "training_ux: no armed purchase");
    }

    static void TrainingUxLayout()
    {
        foreach (var v in new[] { new Vector2Int(412, 839), new Vector2Int(360, 640), new Vector2Int(320, 568) })
        {
            var plain = FirstMatchHud.Compute(v.x, v.y, new Rect(0, 0, v.x, v.y)); var h = FirstMatchHud.WithTrainStrip(plain);
            var strip = FirstMatchHud.TrainStrip(h); string at = " at " + v.x;
            var others = new[] { h.Bottom, h.UpperRow, h.LowerRow, h.Idle, h.Minimap, h.MiniBig, h.Top, h.Toast, h.AlertBtn, FirstMatchHud.AwarenessRow(h) };
            for (int i = 0; i < others.Length; i++) False(strip.Overlaps(others[i]), "training_ux: the strip is clear of rect " + i + at);
            False(h.Toast.Overlaps(FirstMatchHud.AwarenessRow(h)) || h.AlertBtn.Overlaps(h.Toast) || h.AlertBtn.Overlaps(h.MiniBig), "training_ux: toast and alert clear" + at);
            True(h.AlertBtn.width * h.Scale >= 47.99f && h.AlertBtn.height * h.Scale >= 47.99f, "training_ux: the alert stays 48 dp" + at);
            foreach (var p in new[] { new Vector2(-500, 2000), new Vector2(2000, 2000), new Vector2(200, 2000), new Vector2(2000, 200) })
                True(!FirstMatchCombatHud.PlaceEdgeArrow(p, h, true, out var arrow, out _) || !arrow.Overlaps(strip), "training_ux: the edge arrow is clear" + at);
            int capacity = FirstMatchTraining.Capacity(h); True(capacity >= 3, "training_ux: at least three queue icons" + at);
            var toggle = FirstMatchTraining.Toggle(h);
            True(LabelFits("TRAIN\nx5", toggle, FirstMatchHud.FontUnits(h.Scale)), "training_ux: the toggle label fits" + at);
            for (int i = -1; i < capacity; i++)
            {
                var r = i < 0 ? toggle : FirstMatchTraining.Icon(h, i);
                True(r.width * h.Scale >= 47.99f && r.height * h.Scale >= 47.99f, "training_ux: 48 dp" + at);
                True(r.x >= strip.x - .01f && r.xMax <= strip.xMax + .01f, "training_ux: inside the strip" + at);
            }
        }
    }
}

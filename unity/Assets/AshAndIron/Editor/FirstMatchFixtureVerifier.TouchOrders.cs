using System;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyTouchOrders(System.Text.StringBuilder keys)
    {
        VerifyWallRelease(); keys.Append(" wall_release=1");
    }

    // One finger scripts through the touch classifier and the wall drag, the way TouchFrame and WallDragLost drive them.
    // "B" = built on release, "C" = the drag was abandoned, "" = neither.
    private static string WallRun(params System.Collections.Generic.List<TouchSample>[] frames)
    {
        var t = new FirstMatchTouch(); var w = new FirstMatchWallDrag(); string got = ""; float time = 0;
        foreach (var f in frames)
        {
            t.Frame(f, time, NoHud); time += .05f;
            if (t.Boxed && !t.Multi) { bool over = NoHud(t.ReleasedBoxEnd); w.Release(); got += over ? "C" : "B"; }
            else if (t.BoxDragging && !t.Multi) w.Update(NoHud(t.Gesture.BoxEnd));
            if (w.Lost()) got += "C";
        }
        if (w.Lost()) got += "C";
        return got;
    }

    private static void VerifyWallRelease()
    {
        Equal("B", WallRun(TS((1, Began, 100, 300)), TS((1, Moved, 160, 300)), TS((1, Still, 160, 300)), TS((1, Ended, 220, 300))), "wall_release: one drag builds once, on release");
        Equal("C", WallRun(TS((1, Began, 100, 300)), TS((1, Moved, 160, 300)), TS((1, Still, 160, 300), (2, Began, 250, 400)), TS((1, Ended, 220, 300), (2, Still, 250, 400)), TS((2, Ended, 250, 400))), "wall_release: a second finger cancels the drag");
        Equal("C", WallRun(TS((1, Began, 100, 300)), TS((1, Moved, 160, 300)), TS((1, TouchPhase.Canceled, 160, 300)), TS()), "wall_release: a system cancel builds nothing");
        Equal("C", WallRun(TS((1, Began, 100, 300)), TS((1, Moved, 160, 300)), TS((1, Moved, 160, 30)), TS((1, Still, 160, 30)), TS((1, Ended, 160, 30))), "wall_release: lifting over the HUD cancels");
        Equal("", WallRun(TS((1, Began, 100, 300), (2, Began, 300, 300)), TS((1, Moved, 60, 300), (2, Moved, 340, 300)), TS((1, Ended, 60, 300)), TS((2, Moved, 380, 300)), TS((2, Ended, 380, 300))), "wall_release: a two-finger pan or pinch never builds");
        Equal("", WallRun(TS((1, Began, 100, 30)), TS((1, Moved, 160, 300)), TS((1, Ended, 160, 300))), "wall_release: a drag begun on the HUD never builds");

        // The runtime: a release founds the whole line at once; a partly blocked or unaffordable line follows the Simulation and says so.
        var s = BuildArena(500, 500);
        using (var p = new InputProbe(s))
        {
            p.Select(2); var placing = p.Get<FirstMatchPlacement>("placing"); placing.Begin(FirstMatchRaces.Wall, 12, 6);
            p.Call("ReleaseWall", 12, 6, 15, 6);
            Equal(4, s.buildings.FindAll(b => b.kind == FirstMatchRaces.Wall).Count, "wall_release: four pieces on one release, no CONFIRM"); Equal(500 - 112, s.bank[2], "wall_release: 28 stone each");
            True(placing.Active && p.Get<int>("placedCount") == 4, "wall_release: placement stays until STOP BUILDING");
            p.Call("ReleaseWall", 14, 6, 17, 6); // two of the four cells already hold a wall
            var toast = p.Get<HudToast>("toast"); True(toast.Done.Contains("2 of 4") && toast.Refused.Length > 0, "wall_release: a partly blocked line says what was placed and what was not: " + toast.Text);
            p.Call("PlacementTap", 12, 9); Equal(7, s.buildings.FindAll(b => b.kind == FirstMatchRaces.Wall).Count, "wall_release: a tap builds one piece");
            var card = CardOf(s, new CardContext { Placing = true, PlaceKind = FirstMatchRaces.Wall, Placed = 7 }); True(card.Has(FirstMatchCommandCard.StopBuilding) && !card.Has("CONFIRM"), "wall_release: STOP BUILDING and no CONFIRM");
        }
        var short_ = BuildArena(500, 60);
        using (var p = new InputProbe(short_))
        {
            p.Select(2); var placing = p.Get<FirstMatchPlacement>("placing"); placing.Begin(FirstMatchRaces.Wall, 12, 6);
            p.Call("ReleaseWall", 12, 6, 15, 6);
            Equal(2, short_.buildings.FindAll(b => b.kind == FirstMatchRaces.Wall).Count, "wall_release: 60 stone pays two pieces"); Equal(4, short_.bank[2], "wall_release: and keeps the rest");
            False(placing.Active, "wall_release: placement ends when the next piece is unaffordable"); True(p.Get<string>("notice").Contains("stone"), "wall_release: and names stone: " + p.Get<string>("notice"));
        }
        foreach (var text in new[] { FirstMatchPlacement.StartNotice(FirstMatchRaces.Wall), FirstMatchCommandCard.PlacingHint })
            False(text.Contains("CONFIRM"), "wall_release: no text mentions CONFIRM for walls: " + text);
    }
}

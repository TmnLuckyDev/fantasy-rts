using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-441 result_buttons: nothing of the match HUD survives the end of the match, SEND IDLE puts somebody on gold in the opening,
// an attack under an open sheet or the large map still has its words, and STOP with nothing built says so.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyResultButtons(System.Text.StringBuilder keys)
    {
        foreach (var kind in new[] { SheetKind.Recruit, SheetKind.Build, SheetKind.Hall })
        {
            var s = BuildArena(500, 500);
            using var p = new InputProbe(s);
            p.Set("sheet", kind); p.Set("overviewOpen", true); p.Set("recruitFinger", true);
            p.Call("CloseEndedHud"); Equal(kind, p.Get<SheetKind>("sheet"), "result_buttons: a running match keeps its sheet");
            s.outcome = "Defeat"; p.Call("CloseEndedHud");
            Equal(SheetKind.None, p.Get<SheetKind>("sheet"), "result_buttons: " + kind + " closes when the match has ended");
            False(p.Get<bool>("overviewOpen") || p.Get<bool>("recruitFinger"), "result_buttons: so do the large map and a held finger");
        }
        string touch = System.IO.File.ReadAllText("Assets/AshAndIron/Runtime/FirstMatchRuntime.HudTouch.cs"), run = System.IO.ReadFixtureSource("Assets/AshAndIron/Runtime/FirstMatchRuntime.cs");
        int guard = touch.IndexOf("flow.Blocking) return false", System.StringComparison.Ordinal), recruit = touch.IndexOf("if (RecruitDown(point))", System.StringComparison.Ordinal);
        True(guard > 0 && guard < recruit, "result_buttons: the menu and the result page come before the recruit sheet's contacts");
        True(System.Text.RegularExpressions.Regex.IsMatch(run, @"flow\.Blocking\)\s*\{\s*accumulator=0;CloseEndedHud\(\);"), "result_buttons: the blocked frame closes the ended HUD");

        Equal("1/1/1", IdleSplit(IdleArena(300, 180, 120, 3)), "result_buttons: the opening sends one worker to each resource");
        Equal("0/1/1", IdleSplit(IdleArena(300, 180, 120, 2)), "result_buttons: two idle workers follow the shortage");
        Equal("0/1/2", IdleSplit(IdleArena(400, 180, 120, 3)), "result_buttons: with enough gold the shortage decides");

        var ps = BuildArena(500, 500);
        using (var p = new InputProbe(ps))
        {
            p.Get<FirstMatchPlacement>("placing").Begin(FirstMatchRaces.Farm, 12, 16); p.Call("FinishPlacement", true);
            Equal("Nothing was built.", p.Get<string>("notice"), "result_buttons: STOP with nothing built");
        }
        keys.Append(" result_buttons=1");
    }
}

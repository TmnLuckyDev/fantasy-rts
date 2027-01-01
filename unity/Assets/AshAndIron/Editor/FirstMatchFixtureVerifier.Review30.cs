using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyReview30(StringBuilder keys)
    {
        const string fingerprint = "30fac81e";
        string setup = new RoomSetup().Encode(fingerprint);
        True(setup.StartsWith("b7-2|", StringComparison.Ordinal) &&
            RoomSetup.TryParse(setup, out _, out _, fingerprint), "review30: current rooms work");
        False(RoomSetup.TryParse("b7-1" + setup.Substring(setup.IndexOf('|')), out _, out string error, fingerprint),
            "review30: the immediately previous room version is refused");
        Equal("This room was made by a different version of the game.", error, "review30: existing version message");

        foreach (var (w, height, inset, ratio) in new[] { (568, 200, 0, 1), (568, 148, 8, 2), (320, 92, 5, 1), (568, 60, 8, 1) })
        {
            var h = FirstMatchHud.Compute(w * ratio, height * ratio,
                new Rect(0, inset * ratio, w * ratio, (height - 2 * inset) * ratio), ratio);
            var expected = FirstMatchResultScreen.Compute(h, true, RematchStatus.Ready).Menu;
            foreach (RematchStatus status in Enum.GetValues(typeof(RematchStatus)))
            {
                var layout = FirstMatchResultScreen.Compute(h, true, status);
                Equal(expected, layout.Menu, "review30: menu stays put through a disconnect");
                True(layout.Menu.yMin >= h.InsetT && layout.Menu.yMax <= h.Height - h.InsetB + .01f &&
                    layout.Menu.height >= Mathf.Min(48 * h.UnitsPerCss, h.Height - h.InsetT - h.InsetB) - .01f,
                    "review30: menu remains inside the safe area");
                False(layout.Menu.Overlaps(layout.Rematch) || layout.Menu.Overlaps(layout.CancelRematch),
                    "review30: menu has its own hit target");
            }
        }

        foreach (Role role in new[] { Role.Worker, Role.Blade })
        {
            var state = WorkerPassArena();
            var mover = WorkerPassUnit(state, 0, "human", role, new Cell(8, 15));
            var scout = WorkerPassUnit(state, 0, "human", Role.Blade, new Cell(14, 12));
            var wall = new MatchUnit { id = state.nextId++, team = 1, kind = "Wall", x = 15, y = 12, hp = 1000, order = "Ready" };
            state.buildings.Add(wall);
            FirstMatchTerrain.RecomputeFog(state);
            scout.x = 6;
            FirstMatchTerrain.RecomputeFog(state);
            True(wall.seen == 1 && FirstMatchTerrain.Fog(state, 0, wall.x, wall.y) == 1, "review30: goal is a remembered wall");
            Equal("", FirstMatchSimulation.Issue(state, 0, mover.id, "Move", wall.x, wall.y, 0), "review30: move accepted");
            for (int i = 0; i < 160; i++) FirstMatchSimulation.Step(state, NoThink);
            Equal("Idle", mover.order, "review30: mover settles");
            Equal(1, Math.Max(Math.Abs(mover.x - wall.x), Math.Abs(mover.y - wall.y)), "review30: mover reaches the wall");
        }
        True(RoomCodes.LogTag("ABCDE").Length == 2 && RoomCodes.LogTag("") == "-", "review30: diagnostics only get a short tag");
        Review30InviteWaits();
        keys.Append(" review30_fixes=1");
    }

    static void Review30InviteWaits()
    {
        var load = RejoinStore.Load;
        try
        {
            RejoinStore.Load = () => "";
            MatchState active = null;
            var flow = new FirstMatchFlow(new MemorySetupStore(), new FakeProbe(), () => { }, () => { }, () => active);
            flow.OfferInvite("#room=ABCDE");
            True(flow.TakeInvite() && flow.LinkPage && flow.JoinCode == "ABCDE", "review30: idle page opens the invite");

            flow.PendingRoom = new FogRoom();
            flow.OfferInvite("#room=K7MQ2");
            False(flow.TakeInvite(), "review30: invite waits while a room owns the seat");
            flow.PendingRoom = null;
            active = new MatchState();
            flow.SetupVisible = false;
            False(flow.TakeInvite(), "review30: invite waits during play");
            flow.SetupVisible = true;
            False(flow.TakeInvite(), "review30: invite also waits over a live match");
            active.outcome = "Defeat";
            flow.OnlineMatch = true;
            False(flow.TakeInvite(), "review30: wait until the ended online session has left the room");
            flow.OnlineMatch = false;
            True(flow.TakeInvite() && flow.LinkPage && flow.JoinCode == "K7MQ2" && flow.Room == null,
                "review30: back at the menu, the latest invite opens and waits for JOIN");
        }
        finally { RejoinStore.Load = load; }
    }

}

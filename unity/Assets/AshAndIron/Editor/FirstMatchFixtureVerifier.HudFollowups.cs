using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyHudFollowups(StringBuilder keys)
    {
        var state = ProgressionScene(true);
        ReadyBuilding(state, 0, Role.Barracks, 9, 9);
        ReadyBuilding(state, 0, Role.Smithy, 12, 16);
        var layout = FirstMatchHud.Compute(412, 915, new Rect(0, 0, 412, 915));
        var logger = Debug.unityLogger;
        bool logEnabled = logger.logEnabled;
        logger.logEnabled = false; // Keep existing live HUD diagnostics out of the pinned trace.
        try
        {
            using var probe = new InputProbe(state);
            probe.Set("hud", layout);
            probe.Set("hudW", Screen.width);
            probe.Set("hudH", Screen.height);
            probe.Set("hudSafe", Screen.safeArea);
            probe.Select(1);
            probe.Call("RefreshCard");

            var card = probe.Get<CommandCard>("card");
            var slots = FirstMatchCommandCard.Rects(layout, card);
            var train = layout.ToPixels(slots[card.IndexOf(FirstMatchCommandCard.TrainPeasant)]).center;
            for (int i = 0; i < 3; i++)
            {
                True((bool)probe.Ret("BeginCardTouch", train), "AI-259: the Peasant button owns the touch");
                probe.Call("EndCardTouch", train);
            }
            True((bool)probe.Ret("BeginCardTouch", train), "AI-259: a drag begins on the same button");
            probe.Call("MoveCardTouch", train + new Vector2(0, 80));
            probe.Call("EndCardTouch", train);
            probe.Call("DrainCardTouches");
            var hall = FirstMatchScout.Hall(state, 0);
            Equal(3, hall.queued, "AI-259: three same-frame Peasant taps produce three orders and the drag produces none");

            while (hall.queued > 0) probe.Call("CancelQueue");
            probe.Call("CardTap", FirstMatchCommandCard.Upgrade);
            Equal(SheetKind.Hall, probe.Get<SheetKind>("sheet"), "AI-259: the available upgrade opens its sheet");
            var queue = probe.Get<FirstMatchCommandQueue>("queue");
            int spentWood = state.bank[1] - FirstMatchProgression.HallUpgrade(state, 0).Wood;
            probe.CallBeforeTick("ConfirmHallTap");
            probe.CallBeforeTick("ConfirmHallTap");
            Equal(1, queue.Pending, "AI-259: a double confirm queues one upgrade");
            probe.Flush();
            Equal(spentWood, state.bank[1], "AI-259: one upgrade charge");
            Equal(SheetKind.None, probe.Get<SheetKind>("sheet"), "AI-259: confirmed upgrade closes the sheet");
            probe.Call("CardTap", FirstMatchCommandCard.Upgrade);
            Equal(SheetKind.None, probe.Get<SheetKind>("sheet"), "AI-259: progress cannot reopen the sheet");
        }
        finally
        {
            logger.logEnabled = logEnabled;
        }

        Debug.Log("AI259_HUD rapid_trains=3 drag_trains=0 upgrade_confirms=1 sheet_closed=1");
        keys.Append(" hud_followups=1");
    }
}

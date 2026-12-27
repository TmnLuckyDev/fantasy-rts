using System;
using System.Text;
using AshAndIron.Game.View;

public static partial class FirstMatchFixtureVerifier
{
    public static void RunMatchRejoin()
    {
        var keys = new StringBuilder();
        VerifyMatchRejoin(keys);
        Console.WriteLine(keys.ToString().Trim());
    }

    private static void VerifyMatchRejoin(StringBuilder keys)
    {
        var now = DateTimeOffset.FromUnixTimeSeconds(1760000000);
        const string appVersion = "1.2.3";
        var round = Guid.Parse("47d21d6f-21ce-4be7-984e-39be31e83ce3");
        var user = Guid.Parse("74606e59-9ed1-44ed-b869-2faaa5505706");
        var record = UnfinishedMatch.FromVerifiedPlay("ash-ABCDE", round, user, "eu", appVersion, now);
        var encoded = record.Encode();
        var lastValid = now.AddSeconds(UnfinishedMatch.RecordLifetimeSeconds - 1);

        CheckRejoin(UnfinishedMatch.Read(encoded, appVersion, lastValid, out var loaded) == RejoinRecordStatus.Usable &&
            loaded.Encode() == encoded && loaded.Room == record.Room && loaded.Region == "eu" &&
            loaded.AppVersion == appVersion && loaded.RoundId == round && loaded.AnonymousUserId == user, "round trip");
        CheckRejoin(UnfinishedMatch.Read(encoded, appVersion, lastValid.AddSeconds(1), out var expired) ==
            RejoinRecordStatus.Expired && expired == null, "exact expiry");
        CheckRejoin(UnfinishedMatch.Read(encoded, appVersion, now.AddSeconds(-1), out _) ==
            RejoinRecordStatus.Invalid, "expiry beyond the allowed horizon");
        CheckRejoin(UnfinishedMatch.Read(encoded, "1.2.4", now, out _) == RejoinRecordStatus.Incompatible, "app version");
        CheckRejoin(UnfinishedMatch.Read(encoded.Replace("|" + RoomSetup.Version + "|", "|old|"), appVersion, now, out _) ==
            RejoinRecordStatus.Incompatible, "rules version");
        CheckRejoin(UnfinishedMatch.Read("2" + encoded.Substring(1), appVersion, now, out _) ==
            RejoinRecordStatus.Incompatible, "schema version");
        CheckRejoin(UnfinishedMatch.Read(encoded + "|extra", appVersion, now, out _) ==
            RejoinRecordStatus.Invalid, "unknown field");
        CheckRejoin(UnfinishedMatch.Read(encoded.Replace(round.ToString("N"), Guid.Empty.ToString("N")), appVersion, now, out _) ==
            RejoinRecordStatus.Invalid, "empty round");
        CheckRejoin(UnfinishedMatch.Read(null, appVersion, now, out _) == RejoinRecordStatus.Missing, "missing record");

        const RejoinRecordStatus usable = RejoinRecordStatus.Usable;
        var cases = new[]
        {
            (RejoinPhase.Menu, RejoinRecordStatus.Missing, RejoinTerminal.None, false, true, RejoinAction.ShowMenu),
            (RejoinPhase.Menu, RejoinRecordStatus.Incompatible, RejoinTerminal.None, false, true, RejoinAction.ClearAndShowMenu),
            (RejoinPhase.Menu, RejoinRecordStatus.Invalid, RejoinTerminal.None, false, true, RejoinAction.ClearAndShowMenu),
            (RejoinPhase.Menu, RejoinRecordStatus.Expired, RejoinTerminal.None, false, true, RejoinAction.ClearAndShowMenu),
            (RejoinPhase.Menu, usable, RejoinTerminal.None, false, true, RejoinAction.OfferRejoin),
            (RejoinPhase.Requested, usable, RejoinTerminal.None, false, true, RejoinAction.StartRejoin),
            (RejoinPhase.Interrupted, usable, RejoinTerminal.None, false, true, RejoinAction.StartRejoin),
            (RejoinPhase.Interrupted, usable, RejoinTerminal.None, false, false, RejoinAction.WaitToRetry),
            (RejoinPhase.Joining, usable, RejoinTerminal.None, false, true, RejoinAction.ShowReconnecting),
            (RejoinPhase.Syncing, usable, RejoinTerminal.None, false, true, RejoinAction.ShowSyncing),
            (RejoinPhase.Syncing, RejoinRecordStatus.Expired, RejoinTerminal.None, false, true, RejoinAction.ClearAndShowUnavailable),
            (RejoinPhase.Joining, usable, RejoinTerminal.Unavailable, false, true, RejoinAction.ClearAndShowUnavailable),
            (RejoinPhase.Playing, usable, RejoinTerminal.None, true, true, RejoinAction.PlayWithOpponentAway),
            (RejoinPhase.Playing, RejoinRecordStatus.Missing, RejoinTerminal.None, false, true, RejoinAction.Play),
            (RejoinPhase.Syncing, RejoinRecordStatus.Expired, RejoinTerminal.Result, true, true, RejoinAction.ClearAndShowResult),
            (RejoinPhase.Playing, usable, RejoinTerminal.NoResult, true, true, RejoinAction.ClearAndShowNoResult)
        };
        foreach (var (phase, status, terminal, away, mayRetry, action) in cases)
            CheckRejoin(MatchRejoin.Decide(phase, status, terminal, away, mayRetry) == action, action.ToString());

        // AI-482: what a player who cannot get back is told, and what the rooms hand out.
        CheckRejoin(MatchRejoin.LostReason(true, 0) == "missed" && MatchRejoin.LostReason(false, 69) == "connection_lost" && MatchRejoin.LostReason(false, 70) == "away", "lost reason");
        CheckRejoin(UnfinishedMatch.SecondsSinceVerified(encoded, now.AddSeconds(200)) == 200 && UnfinishedMatch.SecondsSinceVerified("", now) == 0, "seconds away");
        foreach (var rematch in new[] { false, true })
        {
            var options = AshAndIron.QuantumSim.Driver.QuantumMatchDriver.RoomOptionsFor(rematch, null);
            CheckRejoin(!options.PublishUserId, "user ids stay private");
            CheckRejoin(options.PlayerTtl == 0 && options.MaxPlayers == 2 && options.IsOpen && options.IsVisible != rematch && options.Plugins.Length == 1 && options.Plugins[0] == "QuantumPlugin", "no seat time in the lobby");
        }

        VerifyRejoinStorage();
        VerifyPeerSeat();
        keys.Append(" online_rejoin=1");
    }

    // AI-481: the record is written only after verified play, every 5 s, and removed at a final end.
    private static void VerifyRejoinStorage()
    {
        var load = RejoinStore.Load; var save = RejoinStore.Save;
        try
        {
            var text = ""; int writes = 0;
            RejoinStore.Load = () => text; RejoinStore.Save = s => { text = s; writes++; };
            var keeper = new RejoinKeeper();
            keeper.Running(-1, 0, () => "a"); keeper.Running(5, 1, () => "a"); keeper.Running(5, 9, () => "a");
            CheckRejoin(writes == 0, "no record before the verified tick advances");
            keeper.Running(6, 10, () => "a"); keeper.Running(60, 14.9, () => "b");
            CheckRejoin(writes == 1 && text == "a", "first record, then no early refresh");
            keeper.Running(6, 20, () => "b");
            CheckRejoin(writes == 1, "a stalled match is not refreshed");
            keeper.Running(80, 20, () => "b");
            CheckRejoin(writes == 2 && text == "b", "refresh");
            keeper.Final();
            CheckRejoin(text == "", "final end clears");
            keeper.Running(90, 30, () => "c");
            CheckRejoin(text == "", "a new round starts over");
        }
        finally { RejoinStore.Load = load; RejoinStore.Save = save; }
    }

    // AI-481: the presence table of the player who stays.
    private static void VerifyPeerSeat()
    {
        var seat = new PeerSeat();
        seat.Step(true, true, "", 0);
        CheckRejoin(seat.SecondsLeft == -1 && !seat.Forfeited, "present");
        seat.Step(true, false, "", 10);
        CheckRejoin(seat.SecondsLeft == 60 && !seat.Forfeited, "inactive starts the seat time");
        seat.Step(true, true, "", 30);
        CheckRejoin(seat.SecondsLeft == 40 && !seat.Forfeited, "reconnected but not synced keeps the deadline");
        seat.Step(true, false, "", 40);
        CheckRejoin(seat.SecondsLeft == 30, "a second drop does not extend it");
        seat.Step(true, true, "s1", 50);
        CheckRejoin(seat.SecondsLeft == -1 && !seat.Forfeited, "synced in time");
        seat.Step(true, false, "s1", 100);
        CheckRejoin(seat.SecondsLeft == 60, "a later drop has its own seat time");
        seat.Step(true, false, "s1", 159.5);
        CheckRejoin(!seat.Forfeited && seat.SecondsLeft == 1, "last second");
        seat.Step(true, false, "s1", 160);
        CheckRejoin(seat.Forfeited && seat.SecondsLeft == -1, "nobody back in time");
        seat.Step(true, true, "s2", 161);
        CheckRejoin(seat.Forfeited, "a forfeit stands");

        var late = new PeerSeat();
        late.Step(true, false, "", 0); late.Step(true, true, "s1", 61);
        CheckRejoin(late.Forfeited, "synced too late");

        var gone = new PeerSeat();
        gone.Step(false, false, "", 0); gone.Step(false, false, "", .9);
        CheckRejoin(!gone.Forfeited && gone.SecondsLeft == -1, "a removed actor waits one second");
        gone.Step(false, false, "", 1);
        CheckRejoin(gone.Forfeited, "left");
    }

    private static void CheckRejoin(bool condition, string scenario)
    {
        if (!condition) throw new InvalidOperationException("online_rejoin: " + scenario);
    }
}

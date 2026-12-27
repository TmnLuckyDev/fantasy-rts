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

        keys.Append(" online_rejoin=1");
    }

    private static void CheckRejoin(bool condition, string scenario)
    {
        if (!condition) throw new InvalidOperationException("online_rejoin: " + scenario);
    }
}

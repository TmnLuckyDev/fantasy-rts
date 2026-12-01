using System;
using AshAndIron.Game.Rules;
using UnityEngine;

public static class FirstMatchFixtureVerifier
{
    public static void RunOpeningEconomy()
    {
        VerifyStartAndDelivery();
        VerifyConstructionPauseResumeAndCancel();
        VerifyRecruitmentAndRejections();
        Debug.Log("AI004_OPENING_FIXTURES_SUCCEEDED start=1 gather=1 construction=1 recruitment=1");
    }

    private static void VerifyStartAndDelivery()
    {
        var match = new FirstMatchEconomy();
        Equal(45, match.HumanBank.Gold, "start gold");
        Equal(55, match.HumanBank.Wood, "start wood");
        Equal(20, match.HumanBank.Stone, "start stone");
        Equal(5, match.PopulationUsed, "start population");
        Equal(0, match.PopulationReserved, "start reserved population");
        Equal(10, match.PopulationLimit, "start limit");
        Equal(3, match.Workers.Count, "worker count");

        True(match.Collect(2, ResourceKind.Gold), "collect gold");
        True(match.Collect(3, ResourceKind.Wood), "collect wood");
        True(match.Collect(4, ResourceKind.Stone), "collect stone");
        Equal(45, match.HumanBank.Gold, "collection does not credit gold");
        Equal(55, match.HumanBank.Wood, "collection does not credit wood");
        Equal(20, match.HumanBank.Stone, "collection does not credit stone");
        True(match.Deliver(2), "deliver gold");
        True(match.Deliver(3), "deliver wood");
        True(match.Deliver(4), "deliver stone");
        Equal(75, match.HumanBank.Gold, "delivered gold");
        Equal(90, match.HumanBank.Wood, "delivered wood");
        Equal(45, match.HumanBank.Stone, "delivered stone");
        False(match.Deliver(2), "cargo cannot be delivered twice");
    }

    private static void VerifyConstructionPauseResumeAndCancel()
    {
        var match = GatheredMatch();
        True(match.TryStartBarracks(2, out var barracks), "start barracks");
        Equal(12, barracks.Id, "first assigned entity ID");
        Equal(0, match.HumanBank.Wood, "barracks wood spend");
        Equal(0, match.HumanBank.Stone, "barracks stone spend");
        Equal(110, barracks.HitPoints, "foundation HP");
        False(match.TryRecruitFootman(barracks.Id), "unfinished barracks rejects recruit");
        match.AdvanceConstruction(barracks.Id, 40);
        Equal(40, barracks.WorkTicks, "construction work 40");
        Equal(235, barracks.HitPoints, "construction HP 40");
        True(match.PauseConstruction(2, barracks.Id), "pause construction");
        match.AdvanceConstruction(barracks.Id, 20);
        Equal(40, barracks.WorkTicks, "idle ticks do not construct");
        True(match.ResumeConstruction(3, barracks.Id), "resume with another worker");
        match.AdvanceConstruction(barracks.Id, 100);
        True(barracks.IsComplete, "barracks complete");
        Equal(550, barracks.HitPoints, "completed barracks HP");

        var cancellation = GatheredMatch();
        True(cancellation.TryStartBarracks(2, out var cancelled), "start cancellation branch");
        cancellation.AdvanceConstruction(cancelled.Id, 40);
        True(cancellation.CancelConstruction(cancelled.Id), "cancel foundation");
        Equal(64, cancellation.HumanBank.Wood, "cancel wood refund");
        Equal(32, cancellation.HumanBank.Stone, "cancel stone refund");
    }

    private static void VerifyRecruitmentAndRejections()
    {
        var match = CompletedBarracksMatch(out var barracks);
        True(match.TryRecruitFootman(barracks.Id), "queue footman");
        Equal(0, match.HumanBank.Gold, "recruit gold spend");
        Equal(1, match.PopulationReserved, "reserve population");
        match.AdvanceRecruitment(barracks.Id, 94);
        Equal(0, match.SpawnedFootmen.Count, "no spawn at 94 ticks");
        Equal(1, match.PopulationReserved, "reservation at 94 ticks");
        match.AdvanceRecruitment(barracks.Id, 1);
        Equal(1, match.SpawnedFootmen.Count, "spawn at tick 95");
        Equal(13, match.SpawnedFootmen[0], "spawn entity ID");
        Equal(6, match.PopulationUsed, "spawned population used");
        Equal(0, match.PopulationReserved, "spawn releases reservation");
        False(match.TryRecruitFootman(barracks.Id), "zero gold rejects second recruit");

        var cancellation = CompletedBarracksMatch(out var cancellationBarracks);
        True(cancellation.TryRecruitFootman(cancellationBarracks.Id), "queue cancellation unit");
        True(cancellation.CancelLastRecruit(cancellationBarracks.Id), "cancel last recruit");
        Equal(75, cancellation.HumanBank.Gold, "full recruit refund");
        Equal(0, cancellation.PopulationReserved, "cancel releases reservation");
        Equal(0, cancellation.SpawnedFootmen.Count, "cancel creates no unit");
    }

    private static FirstMatchEconomy GatheredMatch()
    {
        var match = new FirstMatchEconomy();
        True(match.Collect(2, ResourceKind.Gold) && match.Deliver(2), "fixture gold delivery");
        True(match.Collect(3, ResourceKind.Wood) && match.Deliver(3), "fixture wood delivery");
        True(match.Collect(4, ResourceKind.Stone) && match.Deliver(4), "fixture stone delivery");
        return match;
    }

    private static FirstMatchEconomy CompletedBarracksMatch(out BuildingState barracks)
    {
        var match = GatheredMatch();
        True(match.TryStartBarracks(2, out barracks), "fixture barracks start");
        match.AdvanceConstruction(barracks.Id, FirstMatchEconomy.BarracksBuildTicks);
        return match;
    }

    private static void True(bool value, string label)
    {
        if (!value) throw new InvalidOperationException("Fixture failed: " + label);
    }

    private static void False(bool value, string label) => True(!value, label);

    private static void Equal<T>(T expected, T actual, string label)
    {
        if (!Equals(expected, actual))
            throw new InvalidOperationException($"Fixture failed: {label}; expected={expected}; actual={actual}");
    }
}

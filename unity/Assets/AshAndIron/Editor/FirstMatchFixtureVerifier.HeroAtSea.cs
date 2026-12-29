using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyHeroAtSea(StringBuilder keys)
    {
        CheckHeroAtSea(s => MatchSaveStore.Parse(MatchSaveStore.Text(s)));
        keys.Append(" hero_at_sea=1");
    }

    static void CheckHeroAtSea(Func<MatchState, MatchState> roundTrip)
    {
        const string kind = FirstMatchRaces.AldrenTheWarden;
        var s = FirstMatchSimulation.NewMatch();
        var hall = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsHeadquarters(u));
        s.bank[0] = 1000;
        s.bank[1] = 500;
        var hero = FirstMatchSimulation.Add(s, 900, 0, kind, 10, 10, 403);
        var ship = FirstMatchSimulation.Add(s, 901, 0, FirstMatchRaces.Trained(s, 0, Role.Transport), 11, 10, 100);
        Equal("", FirstMatchFerry.TryBoard(s, 0, new List<MatchUnit> { hero }, ship.id, out _), "hero boards");
        Equal(1, FirstMatchFerry.Aboard(s, ship.id), "hero is aboard");
        var loaded = roundTrip(s);
        Equal(1, FirstMatchFerry.Aboard(loaded, ship.id), "loaded save contains the hero aboard");

        var checks = new List<string>();
        foreach (var state in new[] { s, loaded })
        {
            string label = state == s ? "aboard" : "loaded aboard";
            if (!FirstMatchTroops.HasHero(state, 0)) checks.Add(label + " does not occupy the hero slot");
            FirstMatchTroops.Train(roundTrip(state), 0, hall.id, kind, out var reason);
            if (reason != FirstMatchTroops.TrainHeroLimit) checks.Add(label + " permits a second hero (" + reason + ")");
        }

        // Use the normal cargo cleanup path. Sinking the Transport frees the team's slot.
        var sunk = loaded;
        sunk.units.Find(u => u.id == ship.id).hp = 0;
        FirstMatchFerry.Sweep(sunk);
        Equal(0, FirstMatchFerry.Aboard(sunk, ship.id), "sinking removes the hero");
        Equal(false, FirstMatchTroops.HasHero(sunk, 0), "dead hero frees the slot");
        FirstMatchTroops.Train(sunk, 0, hall.id, kind, out var buy);
        Equal("", buy, "a dead hero can be bought back");
        Equal(true, FirstMatchTroops.HasHero(sunk, 0), "hero in training occupies the slot");
        FirstMatchTroops.Train(sunk, 0, hall.id, kind, out var queued);
        Equal(FirstMatchTroops.TrainHeroLimit, queued, "a queued hero blocks a second purchase");
        Equal("", string.Join("; ", checks), "aboard hero recruitment");
    }
}

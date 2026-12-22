using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier // AI-319: the seat colour follows the race and two seats never share one
{
    private static void VerifySeatColours()
    {
        Equal(0, FirstMatchSeatColour.DefaultFor(FirstMatchRaces.Human), "seat_colours: Human is Cobalt");
        Equal(1, FirstMatchSeatColour.DefaultFor(FirstMatchRaces.Orc), "seat_colours: Orc is Vermilion");
        Equal(5, FirstMatchSeatColour.DefaultFor(FirstMatchRaces.Elf), "seat_colours: Elf is Teal"); // AI-377
        var mirrorE = FirstMatchSeatColour.Resolve(FirstMatchRaces.Elf, FirstMatchRaces.Elf); Equal(5, mirrorE[0], "seat_colours: Elf mirror first seat is Teal"); Equal(4, mirrorE[1], "seat_colours: Elf mirror spare is Emerald, not Cobalt"); // AI-377
        foreach (var a in FirstMatchRaces.AllRaceIds) foreach (var b in FirstMatchRaces.AllRaceIds)
        {
            var c = FirstMatchSeatColour.Resolve(a, b);
            True(c[0] != c[1], "seat_colours: " + a + " vs " + b + " shows two different colours");
            Equal(FirstMatchSeatColour.DefaultFor(a), c[0], "seat_colours: the player seat keeps its race colour against " + b);
        }
        var mirrorH = FirstMatchSeatColour.Resolve(FirstMatchRaces.Human, FirstMatchRaces.Human); Equal(0, mirrorH[0], "seat_colours: Human mirror first seat"); Equal(1, mirrorH[1], "seat_colours: Human mirror second seat");
        var mirrorO = FirstMatchSeatColour.Resolve(FirstMatchRaces.Orc, FirstMatchRaces.Orc); Equal(1, mirrorO[0], "seat_colours: Orc mirror first seat"); Equal(2, mirrorO[1], "seat_colours: Orc mirror second seat");
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = MatchSetup.Orc, opponentRace = MatchSetup.Human });
        FirstMatchSeatColour.Observe(s); Equal(1, FirstMatchSeatColour.Of(0), "seat_colours: an Orc player (team 0) is Vermilion"); Equal(0, FirstMatchSeatColour.Of(1), "seat_colours: the Human opponent is Cobalt");
        FirstMatchSeatColour.Observe(null); Equal(0, FirstMatchSeatColour.Of(0), "seat_colours: no state answers the seat default");
        foreach (var r in FirstMatchRaces.AllRaceIds) foreach (var o in new[] { r, FirstMatchRaces.Human }) // AI-377b: the POP swatch is the player seat colour for every race, mirror included
        {
            var ps = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = r, opponentRace = o }); FirstMatchSeatColour.Observe(ps);
            var want = Color.Lerp(FirstMatchAtlasArt.SeatColour(FirstMatchSeatColour.DefaultFor(r)), Color.white, .15f);
            True(FirstMatchAtlasArt.PopSwatch(FirstMatchRaces.PlayerTeam) == want, "seat_colours: the POP swatch of " + r + " vs " + o + " is its seat colour");
        }
        FirstMatchSeatColour.Observe(null);
        var orc = FirstMatchKindArt.TeamTones(FirstMatchKindArt.Orc); var hum = FirstMatchKindArt.TeamTones(FirstMatchKindArt.Human);
        True(orc[1].r > orc[1].b && hum[1].b > hum[1].r, "seat_colours: the default art ramp of the Orc is red and of the Human blue");
        foreach (var sh in new[] { "TeamSprite", "OccluderSprite", "OcclusionSilhouette" }) True(Resources.Load<Shader>(sh) != null, "seat_colours: shader " + sh + " is in Resources");
    }
}

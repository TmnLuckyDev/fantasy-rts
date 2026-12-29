using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyEasyHallGrace(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        foreach (var style in new[] { MatchSetup.Balanced, MatchSetup.Defensive })
        {
            // A raider close enough to hit the hall turns back before the cutoff.
            var early = EasyHallApproach(style, 8398, Role.Blade, 1, out var home, out var raider);
            int hp = home.hp;
            FirstMatchSimulation.Step(early, think: _ => { });
            Equal("Move", raider.order, "AI-501: early raider turns home, " + style);
            True(raider.targetX > raider.x, "AI-501: the retreat points back to the computer base");
            Equal(hp, home.hp, "AI-501: no early hall strike");

            // Cover the range of a cannon, including the shots it could take while moving away.
            var siege = EasyHallApproach(style, 8370, Role.Siege, 4, out home, out raider);
            hp = home.hp;
            for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(siege, think: _ => { });
            Equal("Move", raider.order, "AI-501: early siege turns back from its firing position");
            Equal(hp, home.hp, "AI-501: retreating siege cannot hit the hall");

            var late = EasyHallApproach(style, 8399, Role.Blade, 1, out home, out raider);
            hp = home.hp;
            FirstMatchSimulation.Step(late, think: _ => { });
            True(home.hp < hp, "AI-501: the hall can be hit at seven minutes, " + style);
        }

        var opening = FirstMatchEasyBot.Start(MatchSetup.Easy, opponent: MatchSetup.Orc, heroes: true);
        while (opening.tick < 2121) FirstMatchSimulation.Step(opening);
        Equal(5, opening.units.FindAll(u => u.team == FirstMatchRaces.ComputerTeam && u.order == "Raid").Count,
            "AI-501: the first Easy wave still departs at tick 2120 with five raiders");
        keys.Append(" easy_hall_grace=1");
    }

    static MatchState EasyHallApproach(string style, int tick, Role role, int distance, out MatchUnit home, out MatchUnit raider)
    {
        var s = FirstMatchEasyBot.Start(MatchSetup.Easy, style, FirstMatchRaces.Dwarf);
        home = s.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && FirstMatchSimulation.IsHeadquarters(u));
        raider = s.units.Find(u => u.team == FirstMatchRaces.ComputerTeam && FirstMatchSimulation.IsCombat(u));
        var playerHall = home;
        var computerHall = FirstMatchComputer.Hall(s);
        var attacker = raider;
        s.units.RemoveAll(u => u != playerHall && u != computerHall && u != attacker);
        raider.kind = FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, role);
        raider.x = home.x + distance;
        raider.y = home.y;
        raider.order = "Raid";
        raider.work = 4;
        raider.cooldown = 0;
        s.tick = tick;
        return s;
    }
}

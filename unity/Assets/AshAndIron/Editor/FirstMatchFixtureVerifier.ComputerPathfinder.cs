using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyComputerPathfinder(StringBuilder keys)
    {
        const int computer = FirstMatchRaces.ComputerTeam;
        const int player = FirstMatchRaces.PlayerTeam;
        var counter = FirstMatchSettings.SkirmishDefaults();
        counter.map = FirstMatchSettings.IronbreakPass;
        // Pick a legal custom bank: on the default opening both strategies spend their gold on regular recruits before they can pay for a hero.
        counter.starting = new[] { 950, 500, 300 };
        var balanced = FirstMatchSettings.SkirmishDefaults();
        balanced.map = FirstMatchSettings.TwinmereBasin;
        balanced.starting = counter.starting;
        var control = FirstMatchSimulation.NewMatch(new MatchSetup(), balanced);
        Equal(ComputerStrategy.Balanced, (ComputerStrategy)FirstMatchComputer.Hall(control).cargoType, "AI-264 balanced map");
        Ai264QueueHero(control, Role.Vanguard);

        int spawnTick = 0, castTick = 0;
        foreach (var difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            var game = FirstMatchSimulation.NewMatch(new MatchSetup { difficulty = difficulty }, counter);
            Equal(ComputerStrategy.Counter, (ComputerStrategy)FirstMatchComputer.Hall(game).cargoType, "AI-264 counter map");
            if (difficulty == MatchSetup.Easy) FirstMatchComputer.Hall(game).cargoType = 0; // older save on a counter map
            Ai264QueueHero(game, Role.Pathfinder);
            if (difficulty != MatchSetup.Normal) continue;

            game = Clone(game);
            Equal(ComputerStrategy.Counter, (ComputerStrategy)FirstMatchComputer.Hall(game).cargoType, "AI-264 counter strategy survives save/load");
            MatchUnit hero = null;
            while (game.tick < 6000 && game.outcome.Length == 0 && hero == null)
            {
                FirstMatchSimulation.Step(game);
                hero = game.units.Find(u => u.team == computer && u.hp > 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Pathfinder);
            }
            True(hero != null, "AI-264 the queued hero spawns in the running skirmish");
            spawnTick = game.tick;

            // Reuse AI-228's three-target setup, with this match's own recruited hero and opposing soldiers.
            var foes = game.units.FindAll(u => u.team == player && u.hp > 0 && FirstMatchSimulation.IsCombat(u));
            True(foes.Count >= 3, "AI-264 three live opponents remain at hero spawn");
            var foe = foes[0];
            var second = foes[1];
            var third = foes[2];
            foreach (var enemy in new[] { foe, second, third })
            {
                var cell = F161Free(game, hero.x, hero.y);
                enemy.x = cell.x;
                enemy.y = cell.y;
            }
            int firstHp = foe.hp, secondHp = second.hp, thirdHp = third.hp;
            FirstMatchSimulation.ThinkComputer(game);
            Equal(FirstMatchHeroes.ArrowCooldown, FirstMatchHeroes.CooldownLeft(game, computer), "AI-264 the recruited Pathfinder casts Arrow Storm");
            True(foe.hp < firstHp && second.hp < secondHp && third.hp < thirdHp, "AI-264 Arrow Storm damages all three targets");
            castTick = game.tick;
        }
        Debug.Log("AI264_COMPUTER_PATHFINDER map=ironbreak-pass difficulties=3 control=vanguard spawn_tick=" + spawnTick + " cast_tick=" + castTick);
        keys.Append(" computer_pathfinder=1");
    }

    private static void Ai264QueueHero(MatchState game, Role expected)
    {
        var hall = FirstMatchComputer.Hall(game);
        while (game.tick < 5000 && game.outcome.Length == 0 && hall.hero == 0)
            FirstMatchSimulation.Step(game);
        True(hall.hero != 0, "AI-264 the computer queues a hero for " + game.settings.map + " on " + game.seats.difficulty);
        Equal(expected, FirstMatchRaces.RoleOf(FirstMatchTroops.KindAt(game, hall, 0)).GetValueOrDefault(),
            "AI-264 the Hall queues the strategy's hero");
    }
}

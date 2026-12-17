using System.Text;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyComputerHeroCasts(StringBuilder keys)
    {
        const int computer = FirstMatchRaces.ComputerTeam, player = FirstMatchRaces.PlayerTeam;
        const int x = 20, y = 10; // Open road between the bases on the default skirmish map.
        foreach (var race in new[] { FirstMatchRaces.Human, FirstMatchRaces.Orc })
        {
            string opponent = race == FirstMatchRaces.Human ? FirstMatchRaces.Orc : FirstMatchRaces.Human;
            string enemyKind = FirstMatchRaces.Kind(opponent, Role.Blade);
            var cry = F161Rich(race, opponent);
            var vanguard = F161Grown(cry, Role.Vanguard);
            vanguard.x = x;
            vanguard.y = y;
            var foe = Troop(cry, cry.nextId++, player, enemyKind, x + 2, y);
            True(FirstMatchSimulation.CanSee(cry, vanguard, foe), race + " War Cry fixture starts with a visible foe");
            FirstMatchSimulation.ThinkComputer(cry);
            Equal(0, FirstMatchHeroes.CooldownLeft(cry, computer), race + " War Cry waits for melee");

            foe.x = x + 1;
            FirstMatchSimulation.ThinkComputer(cry);
            int cryCooldown = FirstMatchHeroes.CooldownLeft(cry, computer);
            int cryBonus = FirstMatchHeroes.PassiveBonus(cry, computer, vanguard.kind, foe);
            int cryDuration = cry.heroes.cry[computer] - cry.tick;
            Equal(260, cryCooldown, race + " War Cry sets the existing cooldown");
            Equal(8, cryBonus, race + " War Cry gives the Vanguard +8 on its hits");
            Equal(120, cryDuration, race + " War Cry lasts 120 ticks");
            cry.tick += cryDuration;
            FirstMatchSimulation.ThinkComputer(cry);
            False(FirstMatchHeroes.WarCryActive(cry, computer), race + " War Cry expires and waits for cooldown");
            Equal(0, FirstMatchHeroes.CooldownLeft(cry, player), race + " War Cry applies to seat 1");

            var storm = F161Rich(race, opponent);
            var pathfinder = F161Grown(storm, Role.Pathfinder);
            pathfinder.x = x;
            pathfinder.y = y;
            var first = Troop(storm, storm.nextId++, player, enemyKind, x + 1, y);
            var second = Troop(storm, storm.nextId++, player, enemyKind, x + 2, y);
            var third = Troop(storm, storm.nextId++, player, enemyKind, x + 4, y);
            int firstHp = first.hp, secondHp = second.hp, thirdHp = third.hp;
            True(FirstMatchSimulation.CanSee(storm, pathfinder, third), race + " Arrow Storm fixture starts with a visible foe outside the radius");
            FirstMatchSimulation.ThinkComputer(storm);
            Equal(0, FirstMatchHeroes.CooldownLeft(storm, computer), race + " Arrow Storm waits for a third foe in range");
            Equal(firstHp, first.hp, race + " Arrow Storm deals no damage with only two targets");

            third.x = x + 3;
            FirstMatchSimulation.ThinkComputer(storm);
            int stormCooldown = FirstMatchHeroes.CooldownLeft(storm, computer);
            int damage = FirstMatchHeroes.ArrowPower - FirstMatchCombat.Armor(enemyKind);
            Equal(220, stormCooldown, race + " Arrow Storm sets the existing cooldown");
            Equal(firstHp - damage, first.hp, race + " Arrow Storm hits the first foe");
            Equal(secondHp - damage, second.hp, race + " Arrow Storm hits the second foe");
            Equal(thirdHp - damage, third.hp, race + " Arrow Storm hits the third foe");
            storm.tick += stormCooldown - 1;
            FirstMatchSimulation.ThinkComputer(storm);
            Equal(firstHp - damage, first.hp, race + " Arrow Storm cannot hit again during cooldown");
            Equal(0, FirstMatchHeroes.CooldownLeft(storm, player), race + " Arrow Storm applies to seat 1");
        }

        Debug.Log("AI228_COMPUTER_HERO_CASTS races=2 war_cry_bonus=8 war_cry_ticks=120 war_cry_cooldown=260 arrow_storm_targets=3 arrow_storm_power=24 arrow_storm_cooldown=220");
        keys.Append(" computer_hero_casts=1");
    }
}

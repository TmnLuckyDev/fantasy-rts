using System;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-485 support_march: Druids and Necromancers are part of "my army" (never workers or scouts), and every order of the
    // army card takes them along without being refused; on ATTACK they walk to a cell behind the fighters' target.
    static void VerifySupportMarch(StringBuilder keys)
    {
        var logged = Debug.unityLogger.filterLogType;
        try { Debug.unityLogger.filterLogType = LogType.Warning; SupportMarch(FirstMatchRaces.Elf); SupportMarch(FirstMatchRaces.Undead); SupportRally(); }
        finally { Debug.unityLogger.filterLogType = logged; }
        keys.Append(" support_march=1");
    }

    static MatchState SupportScene(string race, out MatchUnit blade, out MatchUnit archer, out MatchUnit support, out MatchUnit worker, out MatchUnit scout, out MatchUnit enemy)
    {
        var s = BuildArena(500, 500);
        s.seats = FirstMatchRaces.SeatsFor(new MatchSetup { playerRace = race, opponentRace = FirstMatchRaces.Human, difficulty = MatchSetup.Normal });
        s.units.Clear();
        string Own(Role r) => FirstMatchRaces.Kind(race, r);
        Unit(s, 90, 0, Own(Role.Headquarters), 4, 4);
        blade = Unit(s, 91, 0, Own(Role.Blade), 8, 12); archer = Unit(s, 92, 0, Own(Role.Ranged), 8, 13); support = Unit(s, 93, 0, Own(Role.Support), 8, 14);
        worker = Unit(s, 94, 0, Own(Role.Worker), 8, 15); scout = Unit(s, 95, 0, Own(Role.Scout), 8, 16);
        enemy = Unit(s, 96, 1, FirstMatchRaces.Footman, 13, 13);
        return s;
    }

    static void SupportMarch(string race)
    {
        string at = "support_march " + race + ": ";
        var s = SupportScene(race, out var blade, out var archer, out var support, out var worker, out var scout, out var enemy);
        var army = FirstMatchGroup.Army(s);
        Equal("91,92,93", string.Join(",", army), at + "ARMY takes the fighters and the support unit, not the worker or the scout");
        Equal("ARMY\n(3)", FirstMatchCommandCard.Label(s, new CardContext(), new CommandCard(), FirstMatchCommandCard.Army), at + "the button counts them");
        True(Array.IndexOf(FirstMatchSelection.InBox(s, new Rect(0, 0, 99, 99), u => Vector2.one), support.id) >= 0, at + "a box takes the support unit");

        foreach (var order in new[] { "Move", "Advance", "Retreat", "Stop" })
        {
            s = SupportScene(race, out blade, out archer, out support, out worker, out scout, out enemy);
            Equal("", FirstMatchCommandCard.Execute(s, order, army, 10, 10, 0, out int accepted), at + order + " is accepted");
            Equal(3, accepted, at + order + " takes all three");
            Equal(order == "Stop" ? "Stop" : "Move", support.order, at + order + ": the support unit goes");
            Equal(order == "Advance" ? "Advance" : order == "Stop" ? "Stop" : "Move", blade.order, at + order + ": the fighter as before");
        }

        s = SupportScene(race, out blade, out archer, out support, out worker, out scout, out enemy);
        Equal("", FirstMatchCommandCard.Execute(s, "Attack", army, enemy.x, enemy.y, enemy.id, out int took), at + "ATTACK is accepted");
        Equal("2,Attack,Attack,Move", took + "," + blade.order + "," + archer.order + "," + support.order, at + "the fighters attack, the support unit walks");
        int behind = Math.Max(Math.Abs(support.targetX - enemy.x), Math.Abs(support.targetY - enemy.y));
        True(behind >= 2 && behind <= FirstMatchCommandCard.SupportBack + 1 && support.targetX < enemy.x, at + "it stops a little behind, on our side: " + support.targetX + "," + support.targetY);

        s = SupportScene(race, out blade, out archer, out support, out worker, out scout, out enemy);
        True(FirstMatchCommandCard.Execute(s, "Attack", army, 13, 13, 9999, out _).Length > 0, at + "a refused attack is still told, the walk does not hide it");

        s = SupportScene(race, out blade, out archer, out support, out worker, out scout, out enemy);
        Equal("", FirstMatchCommandCard.Execute(s, "Advance", new[] { support.id }, 10, 10, 0, out _), at + "a lone support unit walks on ATTACK MOVE");
        Equal("Move", support.order, at + "as a Move");
        s = SupportScene(race, out blade, out archer, out support, out worker, out scout, out enemy);
        True(FirstMatchCommandCard.Execute(s, "Attack", new[] { support.id }, enemy.x, enemy.y, enemy.id, out _).Length > 0 && support.order == "Idle", at + "alone it cannot attack, as before");

        var miss = FirstMatchCommandCard.ArmedOrder(s, FirstMatchCommandCard.ArmAttack, new System.Collections.Generic.List<int> { support.id, worker.id }, enemy.x, enemy.y, enemy, out _, out var ids, out _, out _, out _);
        Equal("|93,94", miss + "|" + string.Join(",", ids), at + "with a worker in the selection the worker still attacks");

        s = SupportScene(race, out blade, out archer, out support, out worker, out scout, out enemy);
        blade.hp = 0; archer.hp = 0;
        Equal(support.id.ToString(), string.Join(",", FirstMatchGroup.Army(s)), at + "a support unit alone is an army");
    }

    static void SupportRally()
    {
        var s = SupportScene(FirstMatchRaces.Undead, out _, out _, out var standing, out _, out _, out _);
        s.armyRally.on = true; s.armyRally.x = 12; s.armyRally.y = 8;
        FirstMatchArmyRally.Keep(s);
        Equal(0, FirstMatchArmyRally.Due(s).Count, "support_march: a Necromancer already standing is not moved by setting the rally");
        var born = Unit(s, 97, 0, FirstMatchRaces.Necromancer, 6, 6);
        var due = FirstMatchArmyRally.Due(s);
        Equal(1, due.Count, "support_march: a new Necromancer is sent");
        Equal("", FirstMatchCommands.Apply(s, due[0]), "support_march: by an ordinary Move");
        Equal("Move,12,8", born.order + "," + born.targetX + "," + born.targetY, "support_march: to the army rally");
        Equal(0, FirstMatchArmyRally.Due(s).Count, "support_march: once");
    }
}

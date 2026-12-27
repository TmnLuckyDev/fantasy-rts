using System;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-423 attacked_building: a building the player attacks keeps its strength; an own building fades as before.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyAttackedBuilding(System.Text.StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced; var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        var savedFrame = FirstMatchMotion.FixedFrame;
        try
        {
            FirstMatchAtlasArt.Force(true);
            FirstMatchMotion.FixedFrame = FirstMatchRoofFade.FadeSeconds; // one drawn frame is a whole fade
            float Drawn(int team, bool attacking, out MatchState s, out MatchUnit house)
            {
                s = ArtMatch(MatchSetup.Human, MatchSetup.Orc); s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
                var hall = ArtHall(s);
                house = ViewUnit(s, FirstMatchRaces.Kind(team == 0 ? MatchSetup.Human : MatchSetup.Orc, Role.Barracks), hall.x + 8, hall.y + 2, "Ready"); house.team = team; s.buildings.Add(house);
                for (var i = -1; i <= 1; i++)
                {
                    var man = ViewUnit(s, FirstMatchRaces.Kind(MatchSetup.Human, Role.Blade), house.x + i, house.y + 1, attacking ? "Attack" : "Idle"); man.work = attacking ? house.id : 0; s.units.Add(man);
                    var foe = ViewUnit(s, FirstMatchRaces.Kind(MatchSetup.Orc, Role.Blade), house.x + i, house.y + 2, "Idle"); foe.team = 1; s.units.Add(foe);
                }
                Array.Fill(s.humanVisibility, 2);
                using var stage = new TouchStage(s);
                stage.Frame(house, 17.3f); stage.Frame(house, 17.3f);
                return ViewSprite(stage, house.id).color.a;
            }
            var enemy = Drawn(1, true, out _, out _); var own = Drawn(0, false, out var state, out var mine);
            True(Mathf.Abs(enemy - FirstMatchRoofFade.AttackedAlpha) < .01f, "attacked_building: the enemy building under attack keeps its strength, alpha " + enemy);
            True(Mathf.Abs(own - FirstMatchRoofFade.Alpha) < .01f, "attacked_building: an own building fades as before, alpha " + own);
            var roofs = new FirstMatchRoofFade(); var target = new MatchUnit { id = 900, team = 1, hp = 500 };
            True(!roofs.Attacked(state, target), "attacked_building: an untouched enemy building is not a target");
            target.hp = 480; True(roofs.Attacked(state, target), "attacked_building: a blow makes it one, as for a building hit by arrows or an online match");
            mine.hp -= 20; True(!roofs.Attacked(state, mine), "attacked_building: an own building never is");
        }
        finally { FirstMatchMotion.FixedFrame = savedFrame; FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" attacked_building=1");
    }
}

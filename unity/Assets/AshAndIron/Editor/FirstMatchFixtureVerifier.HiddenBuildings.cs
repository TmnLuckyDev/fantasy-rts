using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-427 points 2 and 3, handed to the build-flow card: the attack chip leaves a long text its line; a building hidden behind another is let through.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyHiddenBuildings(System.Text.StringBuilder keys)
    {
        var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try
        {
            foreach (var px in new[] { new Vector2(360, 640), new Vector2(412, 915) })
            {
                var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y));
                var low = FirstMatchRuntime.LowAttackChip(h, false, false);
                var under = FirstMatchGoal.Slot(h, true, false, 30, low.yMax + 2);
                True(low.y >= h.Top.yMax && low.height >= h.ControlH && !low.Overlaps(h.MiniBig) && !low.Overlaps(under), "hidden_buildings: the low chip, the goal line and the minimap keep apart " + low + " " + under + " at " + px);
            }
            HiddenBuildings();
        }
        finally { Debug.unityLogger.logEnabled = logged; }
        keys.Append(" hidden_buildings=1");
    }

    static void HiddenBuildings()
    {
        var was = FirstMatchAtlasArt.Forced;
        var savedFrame = FirstMatchMotion.FixedFrame;
        try
        {
            FirstMatchAtlasArt.Force(true);
            FirstMatchMotion.FixedFrame = FirstMatchRoofFade.FadeSeconds; // one drawn frame is a whole fade
            var front = new Rect(0, 0, 4, 4);
            True(FirstMatchRoofFade.Hides(front, 10, new Rect(1, 1, 2, 2), 11) && !FirstMatchRoofFade.Hides(front, 10, new Rect(1, 3, 2, 3), 11)
                && !FirstMatchRoofFade.Hides(front, 10, new Rect(1, 1, 2, 2), 9) && !FirstMatchRoofFade.Hides(front, 10, new Rect(1, 1, 2, 2), 10), "hidden_buildings: only a building mostly hidden behind counts");

            // Keep the front Crypt on its real seat so attacking it does not change the sprite used for overlap.
            var s = ArtMatch(FirstMatchRaces.Undead, FirstMatchRaces.Undead); s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
            var hall = ArtHall(s); Array.Fill(s.humanVisibility, 2);
            MatchUnit Build(Role role, int x, int y, string order) { var b = ViewUnit(s, FirstMatchRaces.Kind(FirstMatchRaces.Undead, role), x, y, order); s.buildings.Add(b); return b; }
            var tall = Build(Role.Barracks, hall.x + 9, hall.y, "Ready");
            tall.team = FirstMatchRaces.ComputerTeam;
            using var stage = new TouchStage(s);
            float Alpha(MatchUnit b) => ViewSprite(stage, b.id).color.a;
            void Frames() { for (var i = 0; i < 3; i++) stage.Frame(tall, 17.3f); }
            Frames(); Equal(1f, Alpha(tall), "hidden_buildings: a building alone is solid");
            var art = stage.P.Get<AshAndIronPresentation>("presentation");
            art.ShowGhost(FirstMatchRaces.Kind(FirstMatchRaces.Undead, Role.Farm), tall.x, tall.y + 1, true); Frames();
            True(Mathf.Abs(Alpha(tall) - FirstMatchRoofFade.HidingAlpha) < .01f, "hidden_buildings: the building in front of the ghost is see-through, alpha " + Alpha(tall));
            art.HideGhost();
            var farm = Build(Role.Farm, tall.x, tall.y + 1, "Building"); Frames();
            True(Mathf.Abs(Alpha(tall) - FirstMatchRoofFade.HidingAlpha) < .01f, "hidden_buildings: so is the one in front of a new foundation, alpha " + Alpha(tall));
            for (var i = 0; i < 6; i++) { stage.Frame(tall, 17.3f); True(Mathf.Abs(Alpha(tall) - FirstMatchRoofFade.HidingAlpha) < .01f && Alpha(farm) > .4f, "hidden_buildings: it does not flicker"); }
            farm.order = "Ready"; farm.hp = FirstMatchCombatFx.MaxHp(farm); Frames();
            True(Mathf.Abs(Alpha(tall) - FirstMatchRoofFade.HidingAlpha) < .01f, "hidden_buildings: and a finished one, alpha " + Alpha(tall));
            tall.hp -= 5; var man = ViewUnit(s, FirstMatchRaces.Kind(FirstMatchRaces.Undead, Role.Blade), tall.x, tall.y - 3, "Attack"); man.work = tall.id; s.units.Add(man); Frames();
            True(Mathf.Abs(Alpha(tall) - FirstMatchRoofFade.AttackedAlpha) < .01f, "hidden_buildings: an attacked enemy building keeps its strength, alpha " + Alpha(tall));
        }
        finally { FirstMatchMotion.FixedFrame = savedFrame; FirstMatchAtlasArt.Force(was); }
    }
}

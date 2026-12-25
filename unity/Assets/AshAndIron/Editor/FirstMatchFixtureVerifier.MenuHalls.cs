using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-452 menu_halls: every race card gets its hall picture one step at a time, nothing before it is asked for, the sheets are let go unless a match
// holds them, a held one stays, and classic art gets none (the card keeps the old icon).
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyMenuHalls(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // load timings must not reach the pins
        try
        {
            var loaded = ArtLoaded; loaded.Clear(); FirstMatchAtlasArt.Force(false);
            foreach (var race in FirstMatchRaces.AllRaceIds) True(FirstMatchAtlasArt.MenuHall(race) == null, "menu_halls: classic has no picture of " + race);
            FirstMatchAtlasArt.PumpMenuHalls(); True(loaded.Count == 0, "menu_halls: classic reads nothing");
            FirstMatchAtlasArt.Force(true); FirstMatchAtlasArt.PumpMenuHalls(); True(loaded.Count == 0, "menu_halls: nothing is read before a card asks");
            foreach (var race in FirstMatchRaces.AllRaceIds) True(FirstMatchAtlasArt.MenuHall(race) == null, "menu_halls: the old icon first for " + race);
            var seen = new HashSet<Texture>();
            foreach (var race in FirstMatchRaces.AllRaceIds)
            {
                FirstMatchAtlasArt.PumpMenuHalls();
                var picture = FirstMatchAtlasArt.MenuHall(race);
                True(picture != null && picture.width == FirstMatchAtlasArt.MenuHallSize && seen.Add(picture), "menu_halls: the picture of " + race);
                True(loaded.Count == 0, "menu_halls: the sheet of " + race + " is let go");
            }
            // A match that holds the Human hall keeps it when the menu draws its picture.
            FirstMatchAtlasArt.Force(true); loaded.Clear();
            True(FirstMatchAtlasArt.HasBuilding("Town Hall", "human") && loaded.Contains("hall"), "menu_halls: the match holds the Human hall");
            FirstMatchAtlasArt.MenuHall("human"); FirstMatchAtlasArt.PumpMenuHalls();
            True(FirstMatchAtlasArt.MenuHall("human") != null && loaded.Contains("hall"), "menu_halls: a held sheet stays");
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" menu_halls=1");
    }
}

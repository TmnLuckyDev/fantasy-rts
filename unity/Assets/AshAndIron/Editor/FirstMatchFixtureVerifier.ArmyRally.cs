using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier // AI-420 army_rally
{
    static void VerifyArmyRally(System.Text.StringBuilder keys)
    {
        var logged = Debug.unityLogger.filterLogType; // the orders of this stage are not new pins
        try { Debug.unityLogger.filterLogType = LogType.Warning; ArmyRally(); }
        finally { Debug.unityLogger.filterLogType = logged; }
        keys.Append(" army_rally=1");
    }

    static void ArmyRally()
    {
        var s = BuildArena(2000, 2000); s.bank[0] = 5000;
        var a = Placed(s, FirstMatchRaces.Barracks, 14, 10); var b = Placed(s, FirstMatchRaces.Barracks, 14, 16); var site = Placed(s, FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Range), 18, 10, "Building");
        int x = -1, y = -1;
        for (int cx = 20; cx < 28 && x < 0; cx++) if (FirstMatchTerrain.IsPassable(s, cx, 13) && FirstMatchTerrain.IsPassable(s, cx, 16)) x = cx;
        True(x > 0, "army_rally: an open rally cell"); y = 13;
        using var p = new InputProbe(s);
        string At(MatchUnit u) => FirstMatchRally.TryGet(s, u.id, out int rx, out int ry) ? rx + "," + ry : "-";
        p.Call("SetArmyRally", x, y);
        var hall = s.units.Find(u => FirstMatchSimulation.IsHeadquarters(u) && u.team == 0);
        Equal(x + "," + y + "|" + x + "," + y + "|-|-", At(a) + "|" + At(b) + "|" + At(site) + "|" + At(hall), "army_rally: the military buildings, not the Hall, not a foundation");
        p.Call("ArmyRallyUpkeep"); site.order = "Ready"; p.Call("ArmyRallyUpkeep");
        Equal(x + "," + y, At(site), "army_rally: a building finished later gets it");
        Equal("", FirstMatchRally.TrySet(s, 0, a.id, x, 16, out _), "army_rally: an own rally");
        FirstMatchArmyRally.Note(s.armyRally, a.id, true); p.Call("ArmyRallyUpkeep");
        Equal(x + ",16", At(a), "army_rally: a building's own rally wins");
        False(FirstMatchArmyRally.Follows(s, a), "army_rally: it no longer follows");

        var saved = MatchSaveStore.Parse(MatchSaveStore.Text(s));
        True(saved.armyRally.on && saved.armyRally.x == x && saved.armyRally.own.Contains(a.id) && saved.armyRally.seen.Count == 3, "army_rally: it survives save and load");
        False(MatchSaveStore.Parse(JsonUtility.ToJson(s)).armyRally.on, "army_rally: an old save has none");
        True(!JsonUtility.ToJson(s).Contains("armyRally"), "army_rally: the state's own JSON, and so every trace pin, is unchanged");

        Equal("", FirstMatchTroops.Train(s, 0, b.id, FirstMatchRaces.Footman, out _), "army_rally: train");
        int count = s.units.Count;
        for (int i = 0; i < 600 && s.units.Count == count; i++) FirstMatchSimulation.Step(s);
        var man = s.units[s.units.Count - 1];
        Equal("Move " + x + "," + y, man.order + " " + man.targetX + "," + man.targetY, "army_rally: its soldier walks to the flag");
        True(s.units.FindAll(u => FirstMatchSimulation.IsWorker(u) && u.team == 0).TrueForAll(u => u.order == "Idle"), "army_rally: workers stay idle");

        p.Set("selected", man.id); p.Call("RefreshCard");
        True(p.Get<CommandCard>("card").Has(FirstMatchCommandCard.RallyHere), "army_rally: RALLY HERE on the army card");
        p.Call("CardTap", FirstMatchCommandCard.RallyHere); Equal(FirstMatchCommandCard.ArmRallyHere, p.Get<string>("armed"), "army_rally: armed");
        p.Call("CardTap", FirstMatchCommandCard.RallyHere);
        Equal(x + ",16|-|-", At(a) + "|" + At(b) + "|" + At(site), "army_rally: clearing keeps only the own rally");
        False(s.armyRally.on, "army_rally: cleared");
    }
}

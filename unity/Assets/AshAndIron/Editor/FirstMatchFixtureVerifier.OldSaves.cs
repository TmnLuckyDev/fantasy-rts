using System.IO;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyOldSaves(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        var early = ReadOldSave("f9a027c3-human-early");
        Equal(30, early.tick, "live early save tick");
        True(!FirstMatchSettings.HeroStart(early), "no starting-hero setting in the live save");
        Equal(1500, FirstMatchSimulation.Find(early, 1).hp, "live full hall keeps its saved HP");
        Equal(2000, FirstMatchProgression.MaxHp(early, FirstMatchSimulation.Find(early, 1)), "hall uses the current maximum");
        Equal(1, FirstMatchBuildQueue.Waiting(early, 2), "queued foundation");
        Equal(1, FirstMatchTroops.HeroSlot(FirstMatchSimulation.Find(early, 1)), "queued hero");
        Equal(5, early.armyGroups.one[0], "saved army group");
        True(early.armyRally.on && FirstMatchRally.TryGet(early, 1, out int x, out int y) &&
            x == early.armyRally.x && y == early.armyRally.y, "saved army and producer rallies");

        var middle = ReadOldSave("5ba2839b-human-middle");
        Equal(1937, FirstMatchSimulation.Find(middle, 1).hp, "damage in range survives the 2250-to-2000 change");
        Equal(2000, FirstMatchSimulation.Find(middle, 7).hp, "legacy hall above the current maximum is capped");
        Equal(20, middle.kits.skill[0], "old kit skill");
        Equal(1, middle.kits.learned[0], "skill learned");
        Equal(1170, middle.kits.ready[0], "skill cooldown");
        Equal(950, middle.kits.until[0], "active skill window");

        var late = ReadOldSave("f9a027c3-elf-late");
        Equal(1187, FirstMatchSimulation.Find(late, 1).hp, "live damaged hall keeps its saved HP");
        Equal(0, late.kits.version, "old save without a kit stays without one");
        Equal(1, late.fort.jobs.Count, "wall upgrade in progress");
        Equal(1, late.progression.research[0], "completed Weapons research");
        Equal(FirstMatchProgression.Armor, late.progression.jobs[0].kind, "Armor research in progress");
        Equal(1, FirstMatchFerry.Load(late, late.ferry.ship[0]), "embarked swordsman");
        Equal(late.ferry.cargo[0].id, late.armyGroups.two[0], "group still includes its embarked member");

        var current = FirstMatchSimulation.NewMatch(
            new MatchSetup { standardKit = true }, new MatchSettings { heroes = new[] { 0, 0 } });
        Equal(1, current.kits.version, "current save exercises a Standard kit");
        foreach (var state in new[] { early, middle, late, current })
        {
            string text = MatchSaveStore.Text(state);
            Equal(text, MatchSaveStore.Text(MatchSaveStore.Parse(text)), "current save round-trips byte for byte");
        }

        foreach (var state in new[] { early, middle, late })
        {
            FirstMatchTerrain.EnsureFog(state);
            FirstMatchTerrain.RecomputeFog(state);
            int target = state.tick + 3000;
            while (state.tick < target && state.outcome.Length == 0) FirstMatchSimulation.Step(state);
            Equal(target, state.tick, "legacy match advances 3000 ticks with the computer enabled");
            True(MatchSaveStore.IsValid(state), "continued match is saveable");
        }
        keys.Append(" old_saves=1");
    }

    static MatchState ReadOldSave(string file)
    {
        var path = Path.Combine(Application.dataPath, "AshAndIron", "Editor", "OldSaves", file + ".json");
        True(MatchSaveStore.TryLoad(path, out var state, out var result), "load " + file);
        Equal(MatchSaveLoadResult.Current, result, "read the stored save directly");
        return state;
    }
}

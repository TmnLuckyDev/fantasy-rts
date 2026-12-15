using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-220 (Q-P9): export every rule table, read the file back and compare every value with the live tables.
    private static void VerifyTableExport(System.Text.StringBuilder keys)
    {
        var written = FirstMatchTableExport.Export();
        var bytes = File.ReadAllBytes(FirstMatchTableExport.FilePath);
        var back = FirstMatchTableExport.Read(System.Text.Encoding.UTF8.GetString(bytes));
        var live = FirstMatchTableExport.Build(); // a second build of the live tables: same text, same values, same order
        if (live.Text.ToString() != written.Text.ToString()) throw new Exception("AI220: export is not deterministic.");
        if (back.Count == 0 || back.Count != live.Flat.Count) throw new Exception("AI220: value count " + back.Count + " vs live " + live.Flat.Count);
        var map = new Dictionary<string, string>();
        for (int i = 0; i < back.Count; i++)
        {
            if (back[i].Key != live.Flat[i].Key || back[i].Value != live.Flat[i].Value) throw new Exception("AI220: mismatch at " + live.Flat[i].Key + " file=" + back[i].Value + " live=" + live.Flat[i].Value);
            if (!map.TryAdd(back[i].Key, back[i].Value)) throw new Exception("AI220: duplicate path " + back[i].Key);
        }
        // Cross-check the file against the public accessors the rules use, for every kind of all five races.
        int kinds = 0;
        foreach (var kind in FirstMatchRaces.Kinds)
        {
            var r = FirstMatchRaces.Of(kind); string p = "kinds/" + kind + "/"; kinds++;
            ExpectInt(map, p + "hp", r.IsUnit ? FirstMatchRaces.MaxHp(kind) : r.Hp); ExpectInt(map, p + "gold", FirstMatchRaces.GoldCost(kind));
            ExpectInt(map, p + "ticks", r.IsUnit ? FirstMatchRaces.TrainTicks(kind) : r.IsBuilding ? FirstMatchRaces.BuildTicks(kind) : 0); ExpectInt(map, p + "population", r.IsUnit ? FirstMatchTroops.Pop(kind) : 0);
            if (r.IsBuilding) { ExpectInt(map, p + "wood", FirstMatchRaces.BuildWood(kind)); ExpectInt(map, p + "stone", FirstMatchRaces.BuildStone(kind)); ExpectInt(map, p + "foundationHp", FirstMatchRaces.FoundationHp(kind)); }
            ExpectInt(map, p + "pace", FirstMatchRaces.PaceOf(kind)); ExpectInt(map, p + "role", (int)FirstMatchRaces.RoleOf(kind).Value);
        }
        int roles = Enum.GetNames(typeof(Role)).Length, seats = 0;
        foreach (var race in FirstMatchRaces.AllRaceIds)
        {
            if (!FirstMatchRaces.IsRace(race)) throw new Exception("AI220: race " + race + " not registered.");
            for (int i = 0; i < roles; i++) if (map["races/" + race + "/kindByRole/" + i] != "\"" + FirstMatchRaces.Kind(race, (Role)i) + "\"") throw new Exception("AI220: kindByRole " + race + " " + i);
            seats++;
        }
        foreach (var line in FirstMatchProgression.LineIds)
            for (int l = 1; l <= FirstMatchProgression.MaxResearchLevel; l++)
            {
                ExpectInt(map, "research/" + line + "/gold/" + (l - 1), FirstMatchProgression.ResearchCost(line, l, 0));
                ExpectInt(map, "research/" + line + "/ticksWithTiers/" + (l - 1), FirstMatchProgression.ResearchTicks(line, l, true));
            }
        foreach (var kind in FirstMatchRaces.Kinds) if (FirstMatchAbilities.Of(kind) != null) ExpectInt(map, "abilities/" + kind + "/cooldown", FirstMatchAbilities.Of(kind).Cooldown);
        foreach (var id in FirstMatchMaps.Selectable) if (id != FirstMatchSettings.FirstLand) ExpectInt(map, "maps/" + id + "/width", FirstMatchMaps.Get(id).Map.Width);
        if (seats != 5 || kinds < 50) throw new Exception("AI220: races=" + seats + " kinds=" + kinds);
        Debug.Log("AI220_TABLES count=" + back.Count + " sha=" + FirstMatchTableExport.Sha16(bytes));
        keys.Append(" table_export=1");
    }

    private static void ExpectInt(Dictionary<string, string> map, string path, int expected)
    {
        if (!map.TryGetValue(path, out var v) || v != expected.ToString(System.Globalization.CultureInfo.InvariantCulture)) throw new Exception("AI220: " + path + " file=" + (v ?? "missing") + " live=" + expected);
    }
}

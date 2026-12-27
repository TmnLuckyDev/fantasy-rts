using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-138: compares the Phaser snapshot (Data/phaser-values.json, written by unity/scripts/export-balance.mjs from src/shared)
// with the Unity race table. Editor-only; reads Simulation, never edits it. An unlisted difference fails; every accepted one
// cites its deviation ID in docs/team/deviation-register.md. A Phaser kind with no Unity row is reported "not ported" and does not fail.
public static class FirstMatchBalanceGuard
{
    [Serializable] public sealed class Row
    {
        public string race, kind, group;
        public int health, damage, armor, range, cooldown, radius, gold, wood, stone, ticks;
        public float speed;
    }
    [Serializable] public sealed class Pair { public string key; public int value; }
    [Serializable] sealed class Snapshot { public string[] source; public Row[] rows; public Pair[] values; }

    // A difference that is accepted: (race, Phaser kind, field) -> the Unity value it must have, and the register ID.
    public readonly struct Accepted
    {
        public readonly string Race, Kind, Field, Id; public readonly int Unity;
        public Accepted(string race, string kind, string field, int unity, string id) { Race = race; Kind = kind; Field = field; Unity = unity; Id = id; }
    }

    // Empty of unexplained entries: each line cites a register ID (docs/team/deviation-register.md).
    public static readonly Accepted[] AllowList = {
        new Accepted(FirstMatchRaces.Human, "worker", "damage", 5, "D-320-01"), new Accepted(FirstMatchRaces.Human, "worker", "range", 24, "D-320-01"), // AI-320 (user 2026-12-22): workers fight
        new Accepted(FirstMatchRaces.Orc, "worker", "damage", 5, "D-320-01"), new Accepted(FirstMatchRaces.Orc, "worker", "range", 24, "D-320-01"),
        new Accepted(FirstMatchRaces.Human, "headquarters", "health", 2000, "D-480-01"), new Accepted(FirstMatchRaces.Orc, "headquarters", "health", 2000, "D-480-01"), // AI-480 (user 2026-12-27): a stronger hall
    };

    static readonly (Role role, string phaser)[] Map = {
        (Role.Worker, "worker"), (Role.Blade, "blade"), (Role.Polearm, "polearm"), (Role.Ranged, "ranged"), (Role.Scout, "scout"),
        (Role.Headquarters, "headquarters"), (Role.Barracks, "barracks"), (Role.Range, "range"), (Role.Farm, "farm"), (Role.Smithy, "smithy"), (Role.Tower, "tower"), (Role.Marksman, "marksman"), (Role.Port, "port"), (Role.Transport, "transport"), (Role.Warship, "warship") }; // AI-130: smithy, tower; AI-183: marksman

    // Which Phaser races Unity ports, by Unity race id (the ids are equal strings).
    static readonly string[] Races = { FirstMatchRaces.Human, FirstMatchRaces.Orc };

    // D-133 skirmish start values (bank, start units, population, computer plan). Unity ports them in AI-143 / AI-135, so they are
    // listed as pending and never fail; the snapshot must still carry them (the Orc Ranged unit in those counts is the Spearman).
    public static Pair[] LoadValues(string path) { var s = JsonUtility.FromJson<Snapshot>(File.ReadAllText(path)); return s?.values ?? new Pair[0]; }

    public static Row[] Load(string path)
    {
        if (!File.Exists(path)) throw new InvalidOperationException("balance snapshot missing: " + path);
        Snapshot s;
        try { s = JsonUtility.FromJson<Snapshot>(File.ReadAllText(path)); }
        catch (Exception e) { throw new InvalidOperationException("balance snapshot unreadable: " + path + " (" + e.Message + ")"); }
        if (s == null || s.rows == null || s.rows.Length == 0) throw new InvalidOperationException("balance snapshot has no rows: " + path);
        return s.rows;
    }

    static Row Find(Row[] rows, string race, string kind) { foreach (var r in rows) if (r.race == race && r.kind == kind) return r; return null; }

    // Returns the unlisted differences ("race kind field phaser=a unity=b") and the "not ported" Phaser kinds. Pure; `unityOf`
    // lets the mutation test change one Unity value without touching the table. Fields compared apply to the row's group only.
    public static List<string> Compare(Row[] rows, Func<string, Role, FirstMatchRaces.Stats> unityOf, List<string> notPorted, List<string> accepted)
    {
        var bad = new List<string>();
        foreach (var race in Races)
        {
            var mapped = new HashSet<string>();
            foreach (var (role, key) in Map)
            {
                mapped.Add(key);
                var p = Find(rows, race, key);
                if (p == null) { bad.Add(race + " " + key + " missing from snapshot"); continue; }
                var u = unityOf(race, role);
                bool unit = u.IsUnit;
                void Check(string field, int phaser, int unity)
                {
                    if (phaser == unity) return;
                    string line = race + " " + key + " " + field + " phaser=" + phaser + " unity=" + unity;
                    foreach (var a in AllowList)
                        if (a.Race == race && a.Kind == key && a.Field == field && a.Unity == unity && !string.IsNullOrEmpty(a.Id)) { accepted?.Add(line + " [" + a.Id + "]"); return; }
                    bad.Add(line);
                }
                Check("health", p.health, u.Hp); Check("armor", p.armor, u.Armor); Check("radius", p.radius, u.Radius);
                if (unit) { Check("damage", p.damage, u.Damage); Check("range", p.range, u.BaseRange); Check("gold", p.gold, u.Gold); Check("trainTicks", p.ticks, u.Ticks); Check("wood", p.wood, u.Wood);
                            if (p.damage > 0) Check("cooldown", p.cooldown, u.CooldownTicks); }
                else { Check("wood", p.wood, u.Wood); Check("stone", p.stone, u.Stone); Check("buildTicks", p.ticks, u.Ticks); }
            }
            foreach (var r in rows) if (r.race == race && !mapped.Contains(r.kind)) notPorted?.Add(race + " " + r.kind);
        }
        // Speed: Unity has no speed value, only Pace (ticks per cell; lower is faster). Phaser speed must order the same way.
        foreach (var race in Races)
            foreach (var (r1, k1) in Map) foreach (var (r2, k2) in Map)
            {
                var a = Find(rows, race, k1); var b = Find(rows, race, k2);
                if (a == null || b == null || a.group != "unit" || b.group != "unit") continue;
                int pa = Pace(r1), pb = Pace(r2);
                if (a.speed > b.speed && pa > pb) bad.Add(race + " " + k1 + " vs " + k2 + " speed order phaser " + a.speed + ">" + b.speed + " unity pace " + pa + ">" + pb);
            }
        return bad;
    }

    static int Pace(Role r) => FirstMatchSimulation.Pace(new AshAndIron.Game.MatchUnit { kind = FirstMatchRaces.Kind(FirstMatchRaces.Human, r) });

    public static List<string> CompareLive(Row[] rows, List<string> notPorted, List<string> accepted) =>
        Compare(rows, (race, role) => FirstMatchRaces.Of(FirstMatchRaces.Kind(race, role)), notPorted, accepted);

    public static string SnapshotPath => Path.Combine(Application.dataPath, "AshAndIron", "Data", "phaser-values.json");

    public static void Verify()
    {
        var rows = Load(SnapshotPath);
        var notPorted = new List<string>(); var accepted = new List<string>();
        var bad = CompareLive(rows, notPorted, accepted);
        foreach (var a in accepted) Debug.Log("AI138_ACCEPTED " + a);
        foreach (var n in notPorted) Debug.Log("AI138_NOT_PORTED " + n);
        if (bad.Count > 0) throw new InvalidOperationException("AI-138 unlisted balance differences:\n" + string.Join("\n", bad));
        foreach (var a in AllowList) if (string.IsNullOrEmpty(a.Id)) throw new InvalidOperationException("AI-138 allow-list entry without a deviation ID: " + a.Race + " " + a.Kind + " " + a.Field);
        // Stale entries fail too: an allow-list line that matches no difference means the value was fixed or the entry is wrong.
        if (accepted.Count != AllowList.Length) throw new InvalidOperationException("AI-138 allow-list has " + AllowList.Length + " entries but " + accepted.Count + " matched a real difference.");

        var values = LoadValues(SnapshotPath);
        foreach (var key in new[] { "start.bank.gold", "pop.cap", "start.unit.ranged", "plan.normal.first", "plan.hard.workers" })
            if (Array.Exists(values, v => v.key == key) == false) throw new InvalidOperationException("AI-138 snapshot lacks skirmish value " + key);
        foreach (var v in values) Debug.Log("AI138_PENDING AI-143/AI-135 " + v.key + "=" + v.value);

        // Mutation 1: Footman damage 15 -> 16 on the Unity side must turn the guard red.
        var mutated = CompareLive(rows, null, null);
        var m1 = Compare(rows, (race, role) => { var s = FirstMatchRaces.Of(FirstMatchRaces.Kind(race, role)); return role == Role.Blade && race == FirstMatchRaces.Human ? Bump(s, 1) : s; }, null, null);
        if (m1.Count <= mutated.Count || !m1.Exists(l => l.Contains("human blade damage phaser=15 unity=16"))) throw new InvalidOperationException("AI-138 mutation (Footman damage 16) did not fail the guard.");
        // Mutation 2: the same change in the snapshot copy (Phaser side) also fails.
        var copy = new Row[rows.Length];
        for (int i = 0; i < rows.Length; i++) copy[i] = JsonUtility.FromJson<Row>(JsonUtility.ToJson(rows[i]));
        Find(copy, "orc", "ranged").range += 1;
        if (!CompareLive(copy, null, null).Exists(l => l.Contains("orc ranged range"))) throw new InvalidOperationException("AI-138 mutation (Spearman range in snapshot) did not fail the guard.");
        // Fail closed: an unreadable snapshot throws and names the file.
        var tmp = Path.Combine(Application.temporaryCachePath, "ai138-bad.json"); File.WriteAllText(tmp, "{not json");
        try { Load(tmp); throw new InvalidOperationException("AI-138 bad snapshot did not throw."); }
        catch (InvalidOperationException e) when (e.Message.Contains("ai138-bad.json")) { }
        finally { File.Delete(tmp); }
    }

    // A copy of a row with Damage + delta (the row type is immutable).
    static FirstMatchRaces.Stats Bump(FirstMatchRaces.Stats s, int delta) =>
        new FirstMatchRaces.Stats(s.Role, s.Producer, s.Hp, s.Damage + delta, s.Armor, s.BaseRange, s.Radius, s.CooldownTicks, s.Sight, s.Gold, s.Wood, s.Stone, s.Ticks, s.FoundationHp, s.BuildRadius, s.Pace);
}

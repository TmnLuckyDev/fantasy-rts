using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-220 (Q-P9): writes every rule table to one deterministic JSON (stable key order, integers and ids only, "\n" endings, no BOM).
// Read-only over the live tables; nothing in Simulation/ changes. Batch: -executeMethod FirstMatchTableExport.Export.
public static class FirstMatchTableExport
{
    public const int Version = 1;
    public const string AssetPath = "AshAndIron/Data/rules-export.json"; // under Assets/

    public sealed class Writer
    {
        public readonly StringBuilder Text = new StringBuilder();
        public readonly List<KeyValuePair<string, string>> Flat = new List<KeyValuePair<string, string>>(); // leaf path -> int text, or "quoted" string
        readonly List<string> path = new List<string>();
        readonly List<int> counts = new List<int>();

        static string Quote(string s) => "\"" + s.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        string Full(string key) { var p = string.Join("/", path.FindAll(x => x.Length > 0)); return p.Length == 0 ? key : p + "/" + key; }
        void Member(string key)
        {
            if (counts.Count == 0) return;
            if (counts[counts.Count - 1]++ > 0) Text.Append(',');
            Text.Append('\n').Append(' ', counts.Count * 2).Append(Quote(key)).Append(": ");
        }
        public void Obj(string key) { Member(key); Text.Append('{'); path.Add(key ?? ""); counts.Add(0); }
        public void End() { bool any = counts[counts.Count - 1] > 0; counts.RemoveAt(counts.Count - 1); path.RemoveAt(path.Count - 1); if (any) Text.Append('\n').Append(' ', counts.Count * 2); Text.Append('}'); if (counts.Count == 0) Text.Append('\n'); }
        public void Int(string key, long v) { Member(key); var t = v.ToString(CultureInfo.InvariantCulture); Text.Append(t); Flat.Add(new KeyValuePair<string, string>(Full(key), t)); }
        public void Str(string key, string v) { Member(key); Text.Append(Quote(v)); Flat.Add(new KeyValuePair<string, string>(Full(key), "\"" + v + "\"")); }
        public void Ints(string key, IList<int> v)
        {
            Member(key); Text.Append('[');
            for (int i = 0; i < v.Count; i++) { if (i > 0) Text.Append(','); var t = v[i].ToString(CultureInfo.InvariantCulture); Text.Append(t); Flat.Add(new KeyValuePair<string, string>(Full(key) + "/" + i, t)); }
            Text.Append(']');
        }
        public void Strs(string key, IList<string> v)
        {
            Member(key); Text.Append('[');
            for (int i = 0; i < v.Count; i++) { if (i > 0) Text.Append(','); Text.Append(Quote(v[i])); Flat.Add(new KeyValuePair<string, string>(Full(key) + "/" + i, "\"" + v[i] + "\"")); }
            Text.Append(']');
        }
    }

    public static Writer Build()
    {
        var w = new Writer();
        var roleNames = Enum.GetNames(typeof(Role));
        w.Obj(null);
        w.Int("version", Version);
        w.Strs("roles", roleNames);
        w.Strs("resources", Enum.GetNames(typeof(ResourceKind)));
        w.Strs("mapTiles", Enum.GetNames(typeof(MapTile)));

        w.Obj("economy");
        w.Int("barracksWoodCost", FirstMatchEconomy.BarracksWoodCost); w.Int("barracksStoneCost", FirstMatchEconomy.BarracksStoneCost);
        w.Int("barracksBuildTicks", FirstMatchEconomy.BarracksBuildTicks); w.Int("barracksInitialHitPoints", FirstMatchEconomy.BarracksInitialHitPoints);
        w.Int("barracksMaxHitPoints", FirstMatchEconomy.BarracksMaxHitPoints); w.Int("footmanGoldCost", FirstMatchEconomy.FootmanGoldCost);
        w.Int("footmanRecruitTicks", FirstMatchEconomy.FootmanRecruitTicks); w.Int("farmWoodCost", FirstMatchEconomy.FarmWoodCost);
        w.Int("farmStoneCost", FirstMatchEconomy.FarmStoneCost); w.Int("farmBuildTicks", FirstMatchEconomy.FarmBuildTicks);
        w.Ints("gatherWorkTicks", FirstMatchSimulation.GatherWorkTicks);
        w.Ints("gatherLoad", FirstMatchSimulation.GatherAmount);
        w.End();

        w.Obj("races");
        foreach (var race in FirstMatchRaces.Races)
        {
            w.Obj(race);
            w.Str("faction", FirstMatchRaces.FactionName(race)); w.Int("index", FirstMatchRaces.RaceIndex(race));
            var kinds = new string[roleNames.Length];
            for (int i = 0; i < kinds.Length; i++) kinds[i] = FirstMatchRaces.Kind(race, (Role)i);
            w.Strs("kindByRole", kinds);
            w.End();
        }
        w.End();

        w.Obj("kinds"); // unit and building rows; a kind shared by races (Scout, Wall, ships) appears once
        foreach (var kind in FirstMatchRaces.Kinds)
        {
            var r = FirstMatchRaces.Of(kind);
            w.Obj(kind);
            w.Int("role", (int)r.Role.Value); w.Int("producer", r.Producer == null ? -1 : (int)r.Producer.Value);
            w.Int("hp", r.Hp); w.Int("damage", r.Damage); w.Int("armor", r.Armor); w.Int("baseRange", r.BaseRange); w.Int("radius", r.Radius);
            w.Int("cooldownTicks", r.CooldownTicks); w.Int("sight", r.Sight); w.Int("gold", r.Gold); w.Int("wood", r.Wood); w.Int("stone", r.Stone);
            w.Int("ticks", r.Ticks); w.Int("foundationHp", r.FoundationHp); w.Int("buildRadius", r.BuildRadius); w.Int("pace", r.Pace);
            w.Int("population", r.IsUnit ? FirstMatchTroops.Pop(kind) : 0);
            w.Int("hallTier", r.IsStructure ? FirstMatchProgression.BuildingTier(kind) : 0);
            w.End();
        }
        w.End();

        w.Obj("abilities"); // data only; the Effect delegate is code (Quantum maps `lasts` and the id to its own system)
        foreach (var kind in FirstMatchRaces.Kinds)
        {
            var a = FirstMatchAbilities.Of(kind); if (a == null) continue;
            w.Obj(kind);
            w.Str("id", a.Id); w.Str("name", a.Name); w.Str("lasts", a.Lasts);
            w.Str("ruleId", a.Effect == null ? a.Lasts : a.Id);
            w.Int("cooldown", a.Cooldown); w.Int("duration", a.Duration); w.Int("radius", a.Radius); w.Int("bonus", a.Bonus);
            w.End();
        }
        w.End();

        w.Obj("research");
        var lines = new List<string>(FirstMatchProgression.LineIds) { FirstMatchProgression.Fortress };
        w.Strs("lines", lines); w.Int("maxLevel", FirstMatchProgression.MaxResearchLevel);
        foreach (var line in lines)
        {
            int max = line == FirstMatchProgression.Fortress ? 1 : FirstMatchProgression.MaxResearchLevel;
            w.Obj(line);
            w.Str("name", FirstMatchProgression.ResearchName(line)); w.Int("bonusPerLevel", FirstMatchProgression.BonusPerLevel(line)); w.Int("levels", max);
            var gold = new int[max]; var wood = new int[max]; var stone = new int[max]; var tiered = new int[max]; var flat = new int[max]; var hall = new int[max];
            for (int l = 1; l <= max; l++)
            {
                gold[l - 1] = FirstMatchProgression.ResearchCost(line, l, 0); wood[l - 1] = FirstMatchProgression.ResearchCost(line, l, 1); stone[l - 1] = FirstMatchProgression.ResearchCost(line, l, 2);
                tiered[l - 1] = FirstMatchProgression.ResearchTicks(line, l, true); flat[l - 1] = FirstMatchProgression.ResearchTicks(line, l, false); hall[l - 1] = FirstMatchProgression.ResearchTier(l);
            }
            w.Ints("gold", gold); w.Ints("wood", wood); w.Ints("stone", stone); w.Ints("ticksWithTiers", tiered); w.Ints("ticksFlat", flat); w.Ints("hallLevelNeeded", hall);
            w.End();
        }
        w.End();

        // Hall upgrade tables are private; read them by reflection (read-only) so Simulation/ stays untouched. Index = level reached.
        var pt = typeof(FirstMatchProgression); const BindingFlags f = BindingFlags.NonPublic | BindingFlags.Static;
        var cost = (int[,])pt.GetField("HallCost", f).GetValue(null); var req = (Role[][])pt.GetField("HallRequires", f).GetValue(null);
        w.Obj("hall"); w.Int("maxLevel", FirstMatchProgression.MaxHallLevel);
        for (int l = 2; l <= FirstMatchProgression.MaxHallLevel; l++)
        {
            w.Obj("level" + l);
            w.Int("gold", cost[l, 0]); w.Int("wood", cost[l, 1]); w.Int("stone", cost[l, 2]); w.Int("ticks", cost[l, 3]);
            var rr = new List<int>(); foreach (var role in req[l]) rr.Add((int)role); w.Ints("requiresRoles", rr);
            w.End();
        }
        w.End();

        w.Obj("heroes");
        w.Int("maxXp", FirstMatchHeroes.MaxXp); w.Int("hpPerLevel", FirstMatchHeroes.HpPerLevel); w.Int("damagePerLevel", FirstMatchHeroes.DamagePerLevel);
        w.Int("hitXp", FirstMatchHeroes.HitXp); w.Int("killRadiusCells2", FirstMatchHeroes.KillRadiusCells2); w.Int("recoverTicks", FirstMatchHeroes.RecoverTicks); w.Int("regenEvery", FirstMatchHeroes.RegenEvery);
        var th = new List<int> { 0 }; // xp needed per level, found through the public Level(xp)
        for (int l = 2; ; l++) { int xp = 0; while (xp <= FirstMatchHeroes.MaxXp && FirstMatchHeroes.Level(xp) < l) xp++; if (xp > FirstMatchHeroes.MaxXp) break; th.Add(xp); }
        w.Ints("levelThresholds", th);
        w.Int("warCryCooldown", FirstMatchHeroes.WarCryCooldown); w.Int("warCryTicks", FirstMatchHeroes.WarCryTicks);
        w.Int("warCryRadius", FirstMatchHeroes.WarCryRadius); w.Int("warCryBonus", FirstMatchHeroes.WarCryBonus);
        w.Int("arrowCooldown", FirstMatchHeroes.ArrowCooldown); w.Int("arrowRadius", FirstMatchHeroes.ArrowRadius);
        w.Int("arrowPower", FirstMatchHeroes.ArrowPower); w.Int("arrowTargets", FirstMatchHeroes.ArrowTargets);
        w.Int("deadeyeBonus", FirstMatchHeroes.DeadeyeBonus); w.Int("ironWillReduction", FirstMatchHeroes.IronWillReduction);
        w.Int("moonshotReach", FirstMatchAbilities.MoonshotReach); w.Int("graveMightHeal", FirstMatchAbilities.GraveMightHeal);
        w.Int("abilityMaxTargets", FirstMatchAbilities.MaxTargets);
        w.Str("vanguardCastRuleId", "war-cry"); w.Str("pathfinderCastRuleId", "arrow-storm");
        w.End();

        w.Obj("difficulty");
        WriteDifficulty(w, MatchSetup.Easy, FirstMatchDifficulty.Easy);
        WriteDifficulty(w, MatchSetup.Normal, FirstMatchDifficulty.Normal);
        WriteDifficulty(w, MatchSetup.Hard, FirstMatchDifficulty.Hard);
        w.End();

        w.Obj("computer");
        w.Obj("plans");
        WritePlan(w, MatchSetup.Easy, FirstMatchComputer.Easy);
        WritePlan(w, MatchSetup.Normal, FirstMatchComputer.Normal);
        WritePlan(w, MatchSetup.Hard, FirstMatchComputer.Hard);
        w.End();
        var computer = typeof(FirstMatchComputer);
        w.Obj("constants");
        var constants = computer.GetFields(BindingFlags.Public | BindingFlags.Static);
        Array.Sort(constants, (a, b) => StringComparer.Ordinal.Compare(a.Name, b.Name));
        foreach (var field in constants)
            if (field.IsLiteral && field.FieldType == typeof(int))
                w.Int(char.ToLowerInvariant(field.Name[0]) + field.Name.Substring(1), (int)field.GetRawConstantValue());
        w.End();
        w.Ints("assignments", (int[])computer.GetField("Assignments", f).GetValue(null));
        foreach (var name in new[] { "BarracksMix", "RangeMix", "EasyRangeMix", "EliteMix", "ArmyRoles", "CryptMix" })
        {
            var mix = (Role[])computer.GetField(name, f).GetValue(null);
            w.Ints(char.ToLowerInvariant(name[0]) + name.Substring(1), Array.ConvertAll(mix, role => (int)role));
        }
        foreach (var name in new[] { "BuildOrder", "TierOrder" })
        {
            var order = ((Role role, int x, int y)[])computer.GetField(name, f).GetValue(null);
            var positions = new List<int>();
            foreach (var (role, x, y) in order) { positions.Add((int)role); positions.Add(x); positions.Add(y); }
            w.Ints(char.ToLowerInvariant(name[0]) + name.Substring(1) + "RoleXy", positions);
        }
        w.End();


        w.Obj("maps"); // grids as rows of one digit per cell (mapTiles index; first-land: 1 passable, 0 blocked)
        w.Obj(FirstMatchSettings.FirstLand);
        w.Str("name", "First Land"); w.Int("width", FirstMatchPath.Width); w.Int("height", FirstMatchPath.Height);
        var fl = new string[FirstMatchPath.Height];
        for (int y = 0; y < fl.Length; y++) { var sb = new StringBuilder(); for (int x = 0; x < FirstMatchPath.Width; x++) sb.Append(FirstMatchPath.IsPassable(x, y) ? '1' : '0'); fl[y] = sb.ToString(); }
        w.Strs("passable", fl);
        w.End();
        foreach (var id in FirstMatchMaps.Selectable)
        {
            if (id == FirstMatchSettings.FirstLand) continue;
            var t = FirstMatchMaps.Get(id); if (t == null) throw new Exception("AI220 map '" + id + "' did not load: " + FirstMatchMaps.LastError);
            var m = t.Map;
            w.Obj(id);
            w.Str("name", FirstMatchMaps.Name(id)); w.Str("checksum", m.Checksum); w.Int("width", m.Width); w.Int("height", m.Height);
            w.Int("humanX", m.HumanX); w.Int("humanY", m.HumanY); w.Int("orcX", m.OrcX); w.Int("orcY", m.OrcY);
            var rows = new string[m.Height];
            for (int y = 0; y < rows.Length; y++) { var sb = new StringBuilder(); for (int x = 0; x < m.Width; x++) sb.Append((int)m.TileAt(x, y)); rows[y] = sb.ToString(); }
            w.Strs("tiles", rows);
            var dep = new List<int>(); for (int i = 0; i < m.DepositCount; i++) { var d = m.DepositAt(i); dep.Add((int)d.Resource); dep.Add(d.X); dep.Add(d.Y); }
            w.Ints("deposits_resource_x_y", dep);
            var src = new List<int>(); for (int i = 0; i < m.SourceCount; i++) { var s = m.SourceAt(i); src.Add((int)s.Resource); src.Add((int)s.Tile); src.Add(s.PerHalf); src.Add(s.Stock); src.Add(s.Workers); }
            w.Ints("sources_resource_tile_perHalf_stock_workers", src);
            w.End();
        }
        w.End();

        // AI-282: Add profiles after the existing sections so their original bytes can be checked.
        w.Obj("rulesets");
        WriteRuleset(w, 0, FirstMatchSettings.FirstLand, FirstMatchSettings.Defaults());
        var skirmish = FirstMatchSettings.SkirmishDefaults();
        WriteRuleset(w, 1, "skirmish-legacy", skirmish);
        skirmish.progression = true;
        skirmish.workers = new[] { 5, 0, 5 };
        WriteRuleset(w, 2, "pvp1v1", skirmish);
        w.End();

        w.End();
        return w;
    }

    static void WriteRuleset(Writer w, int id, string name, MatchSettings settings)
    {
        w.Obj(name);
        w.Int("id", id);
        w.Int("progression", settings.progression ? 1 : 0);
        w.Int("maxHallLevel", FirstMatchProgression.MaxHallLevel);
        w.Int("startGold", settings.starting[(int)ResourceKind.Gold]);
        w.Int("startWood", settings.starting[(int)ResourceKind.Wood]);
        w.Int("startStone", settings.starting[(int)ResourceKind.Stone]);
        w.Int("popBase", 10); // FirstMatchSimulation.PopulationLimit
        w.Int("popFarm", 10);
        w.Int("popCap", settings.populationCap);
        w.Int("workersGold", settings.workers[(int)ResourceKind.Gold]);
        w.Int("workersWood", settings.workers[(int)ResourceKind.Wood]);
        w.Int("workersStone", settings.workers[(int)ResourceKind.Stone]);
        w.Int("stockGold", settings.stock[(int)ResourceKind.Gold]);
        w.Int("stockWood", settings.stock[(int)ResourceKind.Wood]);
        w.Int("stockStone", settings.stock[(int)ResourceKind.Stone]);
        w.Int("randomStarts", settings.randomStarts ? 1 : 0);
        w.Int("heroHallLevel", settings.progression ? FirstMatchProgression.MaxHallLevel : 1);
        // D-268-03: Every profile uses the AI-289 gathering rate, including PvP.
        w.Int("gatherTicksGold", FirstMatchSimulation.GatherWorkTicks[(int)ResourceKind.Gold]);
        w.Int("gatherTicksWood", FirstMatchSimulation.GatherWorkTicks[(int)ResourceKind.Wood]);
        w.Int("gatherTicksStone", FirstMatchSimulation.GatherWorkTicks[(int)ResourceKind.Stone]);
        w.Int("gatherLoadGold", FirstMatchSimulation.GatherAmount[(int)ResourceKind.Gold]);
        w.Int("gatherLoadWood", FirstMatchSimulation.GatherAmount[(int)ResourceKind.Wood]);
        w.Int("gatherLoadStone", FirstMatchSimulation.GatherAmount[(int)ResourceKind.Stone]);
        w.End();
    }

    static void WriteDifficulty(Writer w, string id, FirstMatchDifficulty.Knobs row)
    {
        w.Obj(id);
        w.Int("thinkTicks", row.ThinkTicks); w.Int("firstWaveTick", row.FirstWaveTick);
        w.Int("waveSize", row.WaveSize); w.Int("bladeTarget", row.BladeTarget);
        w.Int("workerPreference", row.WorkerPreference ? 1 : 0); w.Int("waveRestTicks", row.WaveRestTicks);
        w.End();
    }

    static void WritePlan(Writer w, string id, FirstMatchComputer.Plan row)
    {
        w.Obj(id);
        w.Int("workers", row.Workers); w.Int("firstWaveTick", row.FirstWaveTick); w.Int("intervalTicks", row.IntervalTicks);
        w.Int("guard", row.Guard); w.Int("wave", row.Wave); w.Int("queueDepth", row.QueueDepth); w.Int("farmSlack", row.FarmSlack);
        w.Int("advancedEconomy", row.AdvancedEconomy ? 1 : 0);
        w.End();
    }


    public static string FilePath => Path.Combine(Application.dataPath, AssetPath);

    // Writes the export; returns the builder so a fixture can compare it with what it reads back.
    public static Writer Export()
    {
        var w = Build();
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllBytes(FilePath, new UTF8Encoding(false).GetBytes(w.Text.ToString()));
        Debug.Log("[table export] wrote " + FilePath + " values=" + w.Flat.Count);
        return w;
    }

    public static string Sha16(byte[] bytes)
    {
        using (var h = SHA256.Create()) { var d = h.ComputeHash(bytes); var sb = new StringBuilder(); for (int i = 0; i < 8; i++) sb.Append(d[i].ToString("x2")); return sb.ToString(); }
    }

    // Reads the JSON back into the same flat leaf list the writer records (objects by key, arrays by index).
    public static List<KeyValuePair<string, string>> Read(string json)
    {
        var flat = new List<KeyValuePair<string, string>>(); int i = 0;
        Value(json, ref i, "", flat);
        return flat;
    }

    static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
    static string Quoted(string s, ref int i)
    {
        if (s[i] != '"') throw new Exception("AI220 json: expected string at " + i);
        i++; var sb = new StringBuilder();
        while (s[i] != '"') { if (s[i] == '\\') i++; sb.Append(s[i++]); }
        i++; return sb.ToString();
    }
    static void Value(string s, ref int i, string path, List<KeyValuePair<string, string>> flat)
    {
        Ws(s, ref i);
        if (s[i] == '{')
        {
            i++; Ws(s, ref i); if (s[i] == '}') { i++; return; }
            while (true)
            {
                Ws(s, ref i); var k = Quoted(s, ref i); Ws(s, ref i); if (s[i++] != ':') throw new Exception("AI220 json: expected ':'");
                Value(s, ref i, path.Length == 0 ? k : path + "/" + k, flat); Ws(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i++] != '}') throw new Exception("AI220 json: expected '}'"); return;
            }
        }
        if (s[i] == '[')
        {
            i++; Ws(s, ref i); if (s[i] == ']') { i++; return; }
            for (int n = 0; ; n++)
            {
                Value(s, ref i, path + "/" + n, flat); Ws(s, ref i);
                if (s[i] == ',') { i++; continue; }
                if (s[i++] != ']') throw new Exception("AI220 json: expected ']'"); return;
            }
        }
        if (s[i] == '"') { flat.Add(new KeyValuePair<string, string>(path, "\"" + Quoted(s, ref i) + "\"")); return; }
        int st = i; while (i < s.Length && (char.IsDigit(s[i]) || s[i] == '-')) i++;
        if (st == i) throw new Exception("AI220 json: bad value at " + st);
        flat.Add(new KeyValuePair<string, string>(path, s.Substring(st, i - st)));
    }
}

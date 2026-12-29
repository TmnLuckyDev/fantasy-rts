using System.IO;
using System.Text;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-301a: writes the hero/skill tables (HeroTables.Live and Draft) to one deterministic JSON in the same format and writer as rules-export.json.
// A separate file on purpose: rules-export.json (and its AI220_TABLES pin) stay byte-identical. The Quantum generator reads this file in AI-244/245.
// Batch: -executeMethod HeroTableExport.Export.
public static class HeroTableExport
{
    public const int Version = 1;
    public const string AssetPath = "AshAndIron/Data/heroes-export.json"; // under Assets/
    public static string FilePath => Path.Combine(Application.dataPath, AssetPath);

    static void Table(FirstMatchTableExport.Writer w, string key, HeroTable t)
    {
        w.Obj(key);
        w.Str("name", t.Name); w.Int("hash", t.Hash()); w.Int("budget", t.Budget); w.Int("maxSlots", HeroTable.MaxSlots);
        w.Obj("heroes");
        foreach (var h in t.Heroes)
        {
            w.Obj(h.Key); w.Int("id", h.Id); w.Str("race", h.Race); w.Str("kind", h.Kind); w.Int("role", h.Role); w.Int("signature", h.Signature);
            w.Ints("innate", h.Innate); w.Ints("pool", h.Pool); w.Ints("standard", h.Standard); w.End();
        }
        w.End();
        w.Obj("skills");
        foreach (var s in t.Skills)
        {
            w.Obj(s.Key); w.Int("id", s.Id); w.Str("name", s.Name); w.Int("kind", s.Kind); w.Int("tier", s.Tier); w.Int("prereq", s.Prereq); w.Int("maxRank", s.MaxRank);
            w.Int("cooldown", s.Cooldown); w.Int("duration", s.Duration); w.Int("radius", s.Radius); w.Int("power", s.Power); w.Int("count", s.Count); w.Int("cost", s.Cost);
            w.Str("effect", s.Effect); w.End();
        }
        w.End(); w.End();
    }

    public static FirstMatchTableExport.Writer Build()
    {
        var w = new FirstMatchTableExport.Writer();
        w.Obj(null); w.Int("version", Version);
        Table(w, "live", HeroTables.Live); Table(w, "draft", HeroTables.Draft);
        w.End(); return w;
    }

    public static FirstMatchTableExport.Writer Export()
    {
        var w = Build(); Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
        File.WriteAllBytes(FilePath, new UTF8Encoding(false).GetBytes(w.Text.ToString()));
        Debug.Log("[hero export] wrote " + FilePath + " values=" + w.Flat.Count);
        return w;
    }
}

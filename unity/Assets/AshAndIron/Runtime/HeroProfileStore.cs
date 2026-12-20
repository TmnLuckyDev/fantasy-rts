using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-301f: the player's local hero profile (device only, v1). It is READ BY MENUS AND LOADOUT SETUP, never by the sim: the sim only sees a
    // HeroLoadout that HeroLoadoutRules.Validate accepted. The save stores ids, never numbers from the tables, so a rebalance needs no migration.
    // Two axes: `schema` (file layout, migrated by a chain of pure string steps) and `tablesVersion` (informational hash of the table it was written against).
    [Serializable]
    public sealed class HeroLoadoutSave
    {
        public int hero;
        public int[] skills = new int[HeroTable.MaxSlots];
        public int[] ranks = new int[HeroTable.MaxSlots];
        public int talent, relic;
    }

    [Serializable]
    public sealed class HeroRecord
    {
        public int heroId;
        public string name = "";                 // local only, 16 chars (AI-293b: the opponent never sees it)
        public int mastery;                      // play XP: unlocks options, never stats (D-301-01)
        public bool auto = true;                 // D-301-03: true = take the Auto kit, false = the player's own lastLoadout
        public int[] unlocked = new int[0];     // skill ids earned by play (301j fills it); the pool a player may choose from is still the table's
        public HeroLoadoutSave loadout = new HeroLoadoutSave();
    }

    [Serializable]
    public sealed class HeroProfile
    {
        public int schema = HeroProfileFormat.Current;
        public int tablesVersion;
        public int flags;
        public List<HeroRecord> heroes = new List<HeroRecord>();
    }

    [Serializable] sealed class HeroProfileHeader { public int schema; }

    public enum HeroProfileStatus { Fresh, Loaded, Migrated, RestoredFromBackup, RecoveredCorrupt, ReadOnlyNewer }

    // Pure part: parsing, the migration chain and sanitising. No IO, no clock.
    public static class HeroProfileFormat
    {
        public const int Current = 1, MaxName = 16;
        public delegate string Step(string json);
        // Steps[n] migrates schema n+1 to n+2. Empty while Current == 1; the first real schema change appends one step and bumps Current.
        // det-ok: not simulation code; read-only list.
        public static readonly Step[] Steps = { };

        public static bool Balanced(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            int depth = 0; bool str = false, esc = false, started = false;
            foreach (char c in json)
            {
                if (str) { if (esc) esc = false; else if (c == '\\') esc = true; else if (c == '"') str = false; continue; }
                if (c == '"') str = true; else if (c == '{' || c == '[') { depth++; started = true; } else if (c == '}' || c == ']') { depth--; if (depth < 0) return false; }
                if (started && depth == 0 && !char.IsWhiteSpace(c) && c != '}' && c != ']') return false; // trailing junk after the root
            }
            return started && depth == 0 && !str && json.TrimStart()[0] == '{';
        }

        // Runs the steps from schema `from` up to `to`. False (and `result` = the input) when a step is missing or throws or `from` > `to`.
        public static bool Migrate(string json, int from, int to, Step[] steps, out string result)
        {
            result = json; if (from < 1 || from > to || steps == null || to - 1 > steps.Length) return false;
            try { var j = json; for (int s = from; s < to; s++) { j = steps[s - 1](j); if (!Balanced(j)) return false; } result = j; return true; }
            catch (Exception) { return false; }
        }

        public enum ParseKind { Invalid, Ok, Migrated, Newer }

        public static ParseKind Parse(string json, HeroTable table, out HeroProfile profile)
        {
            profile = null; if (!Balanced(json)) return ParseKind.Invalid;
            try
            {
                int schema = JsonUtility.FromJson<HeroProfileHeader>(json).schema;
                if (schema > Current) return ParseKind.Newer; if (schema < 1) return ParseKind.Invalid;
                bool migrated = schema < Current; if (migrated && !Migrate(json, schema, Current, Steps, out json)) return ParseKind.Invalid;
                profile = JsonUtility.FromJson<HeroProfile>(json); if (profile == null) return ParseKind.Invalid;
                Sanitize(profile, table); return migrated ? ParseKind.Migrated : ParseKind.Ok;
            }
            catch (Exception) { profile = null; return ParseKind.Invalid; }
        }

        // Makes any parsed profile safe: unknown or duplicate heroes dropped, sorted by id, names cleaned, unlocks known, last loadout re-validated
        // against the table (illegal -> the Auto kit, auto = true). Idempotent.
        public static void Sanitize(HeroProfile p, HeroTable table)
        {
            p.schema = Current; p.tablesVersion = table.Hash(); if (p.flags < 0) p.flags = 0; if (p.heroes == null) p.heroes = new List<HeroRecord>();
            var kept = new List<HeroRecord>();
            foreach (var r in p.heroes)
            {
                var def = r == null ? null : table.Hero(r.heroId); if (def == null || kept.Exists(k => k.heroId == r.heroId)) continue;
                r.name = CleanName(r.name); if (r.mastery < 0) r.mastery = 0;
                var ids = new List<int>(); if (r.unlocked != null) foreach (var id in r.unlocked) if (table.Skill(id) != null && !ids.Contains(id)) ids.Add(id);
                ids.Sort(); r.unlocked = ids.ToArray();
                var l = r.loadout ?? new HeroLoadoutSave(); var res = HeroLoadoutRules.Validate(table, def.Race, new HeroLoadout(l.hero, l.skills, l.ranks, l.talent, l.relic));
                if (!res.Legal || l.hero != r.heroId) { res = new LoadoutResult(false, res.Reason, HeroLoadoutRules.StandardKit(table, r.heroId)); r.auto = true; }
                r.loadout = new HeroLoadoutSave { hero = res.Applied.Hero, skills = res.Applied.Skills, ranks = res.Applied.Ranks, talent = res.Applied.Talent, relic = res.Applied.Relic };
                kept.Add(r);
            }
            kept.Sort((a, b) => a.heroId.CompareTo(b.heroId)); p.heroes = kept;
        }

        public static string CleanName(string s)
        {
            if (string.IsNullOrEmpty(s)) return ""; var sb = new System.Text.StringBuilder();
            foreach (char c in s) if (c >= ' ' && c != 127) sb.Append(c);
            var t = sb.ToString().Trim(); return t.Length > MaxName ? t.Substring(0, MaxName).Trim() : t;
        }

        public static string Serialize(HeroProfile p) { p.schema = Current; return JsonUtility.ToJson(p); }
    }

    // Where the bytes live. Commit must be atomic: after any crash ReadMain is the old or the new complete text (or, on a torn filesystem, garbage the store detects).
    public interface IHeroProfileMedium
    {
        string ReadMain(); string ReadBackup();
        void Commit(string text);         // new main; the previous main becomes the backup
        void RestoreMain(string text);    // replace main only (the backup stays)
        void Archive(string text);        // keep a copy of an unreadable main for support
    }

    public sealed class HeroProfileFileMedium : IHeroProfileMedium
    {
        readonly string path; public Action BeforeReplace; // fixtures: throw here to simulate a kill after the temp file was written
        public HeroProfileFileMedium(string path) { this.path = path; }
        string Temp => path + ".tmp";
        static string Read(string p) { try { return File.Exists(p) ? File.ReadAllText(p) : null; } catch (Exception) { return null; } }
        public string ReadMain() => Read(path);
        public string ReadBackup() => Read(path + ".bak");
        void Put(string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(Temp, text); BeforeReplace?.Invoke();
            if (File.Exists(path)) File.Replace(Temp, path, null); else File.Move(Temp, path);
        }
        public void Commit(string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)); File.WriteAllText(Temp, text); BeforeReplace?.Invoke();
            if (File.Exists(path)) File.Replace(Temp, path, path + ".bak"); else File.Move(Temp, path);
        }
        public void RestoreMain(string text) => Put(text);
        public void Archive(string text) { try { File.WriteAllText(path + ".corrupt", text ?? ""); } catch (Exception) { } }
    }

    // WebGL: PlayerPrefs (IndexedDB), like MatchSaveStore. PlayerPrefs.Save is one flush, so main and backup are written together.
    public sealed class HeroProfilePrefsMedium : IHeroProfileMedium
    {
        readonly string key; public HeroProfilePrefsMedium(string key) { this.key = key; }
        public string ReadMain() { var s = PlayerPrefs.GetString(key + ".main", ""); return s.Length == 0 ? null : s; }
        public string ReadBackup() { var s = PlayerPrefs.GetString(key + ".bak", ""); return s.Length == 0 ? null : s; }
        public void Commit(string text) { var cur = ReadMain(); if (cur != null) PlayerPrefs.SetString(key + ".bak", cur); PlayerPrefs.SetString(key + ".main", text); PlayerPrefs.Save(); }
        public void RestoreMain(string text) { PlayerPrefs.SetString(key + ".main", text); PlayerPrefs.Save(); }
        public void Archive(string text) { PlayerPrefs.SetString(key + ".corrupt", text ?? ""); PlayerPrefs.Save(); }
        public void Clear() { PlayerPrefs.DeleteKey(key + ".main"); PlayerPrefs.DeleteKey(key + ".bak"); PlayerPrefs.DeleteKey(key + ".corrupt"); PlayerPrefs.Save(); }
    }

    public sealed class HeroProfileStore
    {
        public const string WebKey = "AshAndIron.HeroProfile";
        readonly IHeroProfileMedium medium; readonly HeroTable table;
        public HeroProfile Profile { get; set; } = new HeroProfile();
        public HeroProfileStatus Status { get; private set; }
        public bool ReadOnly { get; private set; }     // a newer app wrote the file: show "update the app", never overwrite it

        public HeroProfileStore(IHeroProfileMedium medium, HeroTable table) { this.medium = medium; this.table = table; }

        // The platform medium: PlayerPrefs on WebGL (the existing save mechanism), a file next to first-match.json elsewhere.
        public static IHeroProfileMedium DefaultMedium()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return new HeroProfilePrefsMedium(WebKey);
#else
            return new HeroProfileFileMedium(Path.Combine(Application.persistentDataPath, "hero_profile.json"));
#endif
        }

        public void Load()
        {
            ReadOnly = false; var main = medium.ReadMain();
            if (main != null)
            {
                var kind = HeroProfileFormat.Parse(main, table, out var p);
                if (kind == HeroProfileFormat.ParseKind.Ok || kind == HeroProfileFormat.ParseKind.Migrated) { Profile = p; Status = kind == HeroProfileFormat.ParseKind.Ok ? HeroProfileStatus.Loaded : HeroProfileStatus.Migrated; return; }
                if (kind == HeroProfileFormat.ParseKind.Newer) { Profile = new HeroProfile(); ReadOnly = true; Status = HeroProfileStatus.ReadOnlyNewer; return; }
                medium.Archive(main);
            }
            var bak = medium.ReadBackup();
            if (bak != null && HeroProfileFormat.Parse(bak, table, out var b) is var bk && (bk == HeroProfileFormat.ParseKind.Ok || bk == HeroProfileFormat.ParseKind.Migrated))
            {
                Profile = b; Status = HeroProfileStatus.RestoredFromBackup; medium.RestoreMain(HeroProfileFormat.Serialize(b)); return;
            }
            Profile = new HeroProfile(); Profile.tablesVersion = table.Hash();
            if (main != null) { Status = HeroProfileStatus.RecoveredCorrupt; medium.RestoreMain(HeroProfileFormat.Serialize(Profile)); } // main is valid again, so the next Commit never copies garbage into the backup
            else Status = HeroProfileStatus.Fresh;
        }

        // False when read-only or the write failed (the previous file is still intact in both cases).
        public bool Save()
        {
            if (ReadOnly) return false;
            try { HeroProfileFormat.Sanitize(Profile, table); medium.Commit(HeroProfileFormat.Serialize(Profile)); return true; }
            catch (Exception) { return false; }
        }
    }
}

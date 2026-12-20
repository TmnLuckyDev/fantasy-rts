using System;
using System.IO;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // Frozen schema-1 file. Never edit: it is what a shipped build wrote. Hero 1 (human vanguard) with its legal own kit, hero 3 with an illegal loadout.
    const string ProfileV1Golden = "{\"schema\":1,\"tablesVersion\":0,\"flags\":0,\"heroes\":[" +
        "{\"heroId\":3,\"name\":\"  Grim\\u0007 Wolf Of The Far Northern Wastes \",\"mastery\":-5,\"auto\":false,\"unlocked\":[1,1,999,7],\"loadout\":{\"hero\":3,\"skills\":[2,0,0,0],\"ranks\":[1,0,0,0],\"talent\":0,\"relic\":0}}," +
        "{\"heroId\":1,\"name\":\"Ash\",\"mastery\":12,\"auto\":false,\"unlocked\":[],\"loadout\":{\"hero\":1,\"skills\":[1,0,0,0],\"ranks\":[1,0,0,0],\"talent\":0,\"relic\":0}}," +
        "{\"heroId\":1,\"name\":\"dup\",\"mastery\":99,\"auto\":true,\"unlocked\":[],\"loadout\":{\"hero\":1,\"skills\":[1,0,0,0],\"ranks\":[1,0,0,0],\"talent\":0,\"relic\":0}}," +
        "{\"heroId\":77,\"name\":\"ghost\",\"mastery\":1,\"auto\":true,\"unlocked\":[],\"loadout\":{\"hero\":77,\"skills\":[1,0,0,0],\"ranks\":[1,0,0,0],\"talent\":0,\"relic\":0}}]}";

    static HeroProfile OneHero(int mastery)
    {
        var p = new HeroProfile(); p.heroes.Add(new HeroRecord { heroId = 1, name = "Ash", mastery = mastery, auto = false, loadout = new HeroLoadoutSave { hero = 1, skills = new[] { 1, 0, 0, 0 }, ranks = new[] { 1, 0, 0, 0 } } });
        return p;
    }

    static void VerifyHeroProfile(System.Text.StringBuilder keys)
    {
        var T = HeroTables.Live; int checks = 0;
        // 1. Migration chain with golden text (synthetic steps; the real chain is empty while schema 1 is the only one).
        HeroProfileFormat.Step s12 = j => j.Replace("\"schema\":1", "\"schema\":2") .Replace("}", ",\"y\":2}"), s23 = j => j.Replace("\"schema\":2", "\"schema\":3").Replace("}", ",\"z\":3}");
        var steps = new[] { s12, s23 };
        True(HeroProfileFormat.Migrate("{\"schema\":1,\"x\":1}", 1, 3, steps, out var m3), "hero_profile: chain 1 to 3"); Equal("{\"schema\":3,\"x\":1,\"y\":2,\"z\":3}", m3, "hero_profile: chain golden"); checks++;
        True(HeroProfileFormat.Migrate("{\"schema\":2,\"x\":1,\"y\":2}", 2, 3, steps, out var m23), "hero_profile: chain 2 to 3"); Equal("{\"schema\":3,\"x\":1,\"y\":2,\"z\":3}", m23, "hero_profile: partial chain golden"); checks++;
        True(HeroProfileFormat.Migrate("{\"schema\":1}", 1, 1, steps, out var same) && same == "{\"schema\":1}", "hero_profile: no-op chain"); checks++;
        False(HeroProfileFormat.Migrate("{\"schema\":1}", 1, 4, steps, out var miss) || miss != "{\"schema\":1}", "hero_profile: missing step refused, input kept"); checks++;
        False(HeroProfileFormat.Migrate("{\"schema\":3}", 3, 1, steps, out _), "hero_profile: no downgrade"); checks++;
        False(HeroProfileFormat.Migrate("{\"schema\":1}", 1, 2, new HeroProfileFormat.Step[] { j => throw new InvalidOperationException("boom") }, out _), "hero_profile: throwing step refused"); checks++;
        False(HeroProfileFormat.Migrate("{\"schema\":1}", 1, 2, new HeroProfileFormat.Step[] { j => "{\"schema\":2" }, out _), "hero_profile: truncating step refused"); checks++;

        // 2. Frozen v1 golden loads and is sanitised: unknown and duplicate heroes gone, sorted, name cleaned, illegal loadout reset to Auto, unlocks known.
        Equal(HeroProfileFormat.ParseKind.Ok, HeroProfileFormat.Parse(ProfileV1Golden, T, out var g), "hero_profile: v1 golden parses"); Equal(2, g.heroes.Count, "hero_profile: golden hero count");
        Equal(1, g.heroes[0].heroId, "hero_profile: golden sorted"); Equal("Ash", g.heroes[0].name, "hero_profile: golden name"); Equal(12, g.heroes[0].mastery, "hero_profile: first duplicate wins");
        False(g.heroes[0].auto, "hero_profile: legal own kit kept"); Equal(3, g.heroes[1].heroId, "hero_profile: golden second"); Equal("Grim Wolf Of The", g.heroes[1].name, "hero_profile: name cleaned to 16"); checks++;
        Equal(0, g.heroes[1].mastery, "hero_profile: negative mastery clamped"); True(g.heroes[1].auto, "hero_profile: illegal loadout falls back to auto");
        Equal(1, g.heroes[1].loadout.skills[0], "hero_profile: auto kit is the signature of hero 3"); Equal(3, g.heroes[1].loadout.hero, "hero_profile: auto kit hero");
        Equal(2, g.heroes[1].unlocked.Length, "hero_profile: unknown unlock dropped"); Equal(1, g.heroes[1].unlocked[0], "hero_profile: unlock sorted unique"); Equal(7, g.heroes[1].unlocked[1], "hero_profile: unlock 7"); checks += 3;
        var before = HeroProfileFormat.Serialize(g); HeroProfileFormat.Sanitize(g, T); Equal(before, HeroProfileFormat.Serialize(g), "hero_profile: sanitise is idempotent"); checks++;
        var known = OneHero(12); known.tablesVersion = 0;
        Equal("{\"schema\":1,\"tablesVersion\":0,\"flags\":0,\"heroes\":[{\"heroId\":1,\"name\":\"Ash\",\"mastery\":12,\"auto\":false,\"unlocked\":[],\"loadout\":{\"hero\":1,\"skills\":[1,0,0,0],\"ranks\":[1,0,0,0],\"talent\":0,\"relic\":0}}]}", HeroProfileFormat.Serialize(known), "hero_profile: serialised layout is frozen"); checks++;
        Equal(HeroProfileFormat.ParseKind.Newer, HeroProfileFormat.Parse("{\"schema\":2,\"heroes\":[]}", T, out _), "hero_profile: newer schema detected");
        foreach (var bad in new[] { "", "   ", "{", "{\"schema\":1,\"heroes\":[", "garbage", "[]", "{\"schema\":0}", "{\"schema\":1}}", "{\"schema\":1,\"heroes\":[{\"heroId\":1" })
            Equal(HeroProfileFormat.ParseKind.Invalid, HeroProfileFormat.Parse(bad, T, out _), "hero_profile: invalid text '" + bad + "'");
        checks += 10;

        // 3. File medium: atomic write, .bak, kill during write, torn main, both bad, newer schema read-only.
        string dir = Path.Combine(Application.temporaryCachePath, "ai301f-" + Guid.NewGuid().ToString("N")); string path = Path.Combine(dir, "hero_profile.json");
        try
        {
            var med = new HeroProfileFileMedium(path); var st = new HeroProfileStore(med, T); st.Load(); Equal(HeroProfileStatus.Fresh, st.Status, "hero_profile: no file is fresh"); Equal(0, st.Profile.heroes.Count, "hero_profile: fresh is empty");
            st.Profile = OneHero(10); True(st.Save(), "hero_profile: first save"); False(File.Exists(path + ".bak"), "hero_profile: no backup after the first save");
            st.Profile.heroes[0].mastery = 20; True(st.Save(), "hero_profile: second save"); True(File.Exists(path + ".bak"), "hero_profile: backup after the second save");
            Equal(20, ReadMastery(path), "hero_profile: main is the new save"); Equal(10, ReadMastery(path + ".bak"), "hero_profile: backup is the previous save"); False(File.Exists(path + ".tmp"), "hero_profile: no temp left"); checks += 5;
            // Kill after the temp file is written, before the replace: main and backup untouched, a stale temp remains and is harmless.
            st.Profile.heroes[0].mastery = 30; med.BeforeReplace = () => throw new InvalidOperationException("kill"); False(st.Save(), "hero_profile: a killed write reports failure"); med.BeforeReplace = null;
            Equal(20, ReadMastery(path), "hero_profile: kill keeps main"); Equal(10, ReadMastery(path + ".bak"), "hero_profile: kill keeps backup"); True(File.Exists(path + ".tmp"), "hero_profile: stale temp exists");
            var st2 = new HeroProfileStore(new HeroProfileFileMedium(path), T); st2.Load(); Equal(HeroProfileStatus.Loaded, st2.Status, "hero_profile: reload after kill"); Equal(20, st2.Profile.heroes[0].mastery, "hero_profile: reload sees the last committed save");
            st2.Profile.heroes[0].mastery = 30; True(st2.Save(), "hero_profile: save after kill"); False(File.Exists(path + ".tmp"), "hero_profile: temp consumed"); Equal(30, ReadMastery(path), "hero_profile: new main"); Equal(20, ReadMastery(path + ".bak"), "hero_profile: backup rolled"); checks += 8;
            // Torn main (a filesystem that is not atomic): the backup is restored, the bad file is archived, the next save works.
            File.WriteAllText(path, File.ReadAllText(path).Substring(0, 40)); var st3 = new HeroProfileStore(new HeroProfileFileMedium(path), T); st3.Load();
            Equal(HeroProfileStatus.RestoredFromBackup, st3.Status, "hero_profile: torn main restores the backup"); Equal(20, st3.Profile.heroes[0].mastery, "hero_profile: restored value"); True(File.Exists(path + ".corrupt"), "hero_profile: torn main archived");
            Equal(20, ReadMastery(path), "hero_profile: main repaired"); st3.Profile.heroes[0].mastery = 40; True(st3.Save(), "hero_profile: save after repair"); Equal(20, ReadMastery(path + ".bak"), "hero_profile: backup after repair holds a valid file"); checks += 6;
            // Truncated temp only: ignored. Empty main: archived.
            File.WriteAllText(path + ".tmp", "{\"sch"); var st4 = new HeroProfileStore(new HeroProfileFileMedium(path), T); st4.Load(); Equal(HeroProfileStatus.Loaded, st4.Status, "hero_profile: stale partial temp ignored"); Equal(40, st4.Profile.heroes[0].mastery, "hero_profile: main wins over temp"); checks += 2;
            // Both unreadable: a fresh profile, both copies archived, no exception.
            File.WriteAllText(path, "{{{"); File.WriteAllText(path + ".bak", ""); var st5 = new HeroProfileStore(new HeroProfileFileMedium(path), T); st5.Load();
            Equal(HeroProfileStatus.RecoveredCorrupt, st5.Status, "hero_profile: both bad"); Equal(0, st5.Profile.heroes.Count, "hero_profile: both bad is empty"); Equal("{{{", File.ReadAllText(path + ".corrupt"), "hero_profile: bad main kept for support");
            Equal(HeroProfileFormat.ParseKind.Ok, HeroProfileFormat.Parse(File.ReadAllText(path), T, out _), "hero_profile: main valid again"); checks += 4;
            // Newer schema: read-only, never rewritten.
            string newer = "{\"schema\":9,\"future\":[1,2,3]}"; File.Delete(path + ".corrupt"); File.WriteAllText(path, newer); File.WriteAllText(path + ".bak", ""); var st6 = new HeroProfileStore(new HeroProfileFileMedium(path), T); st6.Load();
            Equal(HeroProfileStatus.ReadOnlyNewer, st6.Status, "hero_profile: newer schema status"); True(st6.ReadOnly, "hero_profile: newer schema is read-only"); False(st6.Save(), "hero_profile: read-only refuses to save"); Equal(newer, File.ReadAllText(path), "hero_profile: newer file untouched"); False(File.Exists(path + ".corrupt"), "hero_profile: newer is not corrupt"); checks += 5;
            // An unlocked option the table no longer has is dropped on load; a loadout the table no longer allows resets to Auto (rebalance and removal need no migration).
            var removed = OneHero(5); removed.heroes[0].unlocked = new[] { 1, 250 }; removed.heroes[0].loadout.skills = new[] { 1, 250, 0, 0 }; removed.heroes[0].loadout.ranks = new[] { 1, 1, 0, 0 };
            File.WriteAllText(path, JsonUtility.ToJson(removed)); File.Delete(path + ".bak"); var st7 = new HeroProfileStore(new HeroProfileFileMedium(path), T); st7.Load();
            Equal(HeroProfileStatus.Loaded, st7.Status, "hero_profile: removed skill loads"); Equal(1, st7.Profile.heroes[0].unlocked.Length, "hero_profile: removed unlock dropped"); True(st7.Profile.heroes[0].auto && st7.Profile.heroes[0].loadout.skills[1] == 0, "hero_profile: removed skill resets the loadout"); checks += 3;
        }
        finally { try { if (Directory.Exists(dir)) Directory.Delete(dir, true); } catch (Exception) { } }

        // 4. Prefs medium (the WebGL path) behaves the same: round trip, backup, torn main, newer schema.
        var prefs = new HeroProfilePrefsMedium("AshAndIron.Fixture.HeroProfile." + Guid.NewGuid().ToString("N"));
        try
        {
            var ps = new HeroProfileStore(prefs, T); ps.Load(); Equal(HeroProfileStatus.Fresh, ps.Status, "hero_profile: prefs fresh");
            ps.Profile = OneHero(10); True(ps.Save(), "hero_profile: prefs save 1"); ps.Profile.heroes[0].mastery = 20; True(ps.Save(), "hero_profile: prefs save 2");
            var ps2 = new HeroProfileStore(prefs, T); ps2.Load(); Equal(20, ps2.Profile.heroes[0].mastery, "hero_profile: prefs reload");
            prefs.RestoreMain("{\"schema\":1,\"heroes\":["); var ps3 = new HeroProfileStore(prefs, T); ps3.Load(); Equal(HeroProfileStatus.RestoredFromBackup, ps3.Status, "hero_profile: prefs torn main"); Equal(10, ps3.Profile.heroes[0].mastery, "hero_profile: prefs backup value");
            prefs.RestoreMain("{\"schema\":5}"); var ps4 = new HeroProfileStore(prefs, T); ps4.Load(); True(ps4.ReadOnly && !ps4.Save(), "hero_profile: prefs newer read-only"); checks += 8;
        }
        finally { prefs.Clear(); }
        Debug.Log("AI301_PROFILE checks=" + checks + " golden_sha_len=" + ProfileV1Golden.Length);
        keys.Append(" hero_profile=1");
    }

    static int ReadMastery(string file) { HeroProfileFormat.Parse(File.ReadAllText(file), HeroTables.Live, out var p); return p.heroes[0].mastery; }
}

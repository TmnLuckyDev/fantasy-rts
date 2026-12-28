using System;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static int loadoutCases;

    // One golden case: the reason code, and for a legal input the canonical (sorted, padded) applied skill ids; an illegal input applies the race default.
    static void LoadoutCase(string name, HeroTable t, string race, int hero, int[] skills, int[] ranks, int reason, int[] applied = null, int talent = 0, int relic = 0)
    {
        loadoutCases++; string tag = "hero_loadout: " + name;
        var input = new HeroLoadout(hero, skills == null ? null : (int[])skills.Clone(), ranks == null ? null : (int[])ranks.Clone(), talent, relic);
        var r = HeroLoadoutRules.Validate(t, race, input);
        Equal(HeroLoadoutRules.ReasonName(reason), HeroLoadoutRules.ReasonName(r.Reason), tag + " reason"); Equal(reason == HeroLoadoutRules.Ok, r.Legal, tag + " legal");
        if (skills != null) for (int i = 0; i < skills.Length; i++) Equal(skills[i], input.Skills[i], tag + " input untouched");
        True(r.Applied != null, tag + " applied"); var again = HeroLoadoutRules.Validate(t, race, r.Applied);
        True(again.Legal && HeroLoadoutRules.Same(again.Applied, r.Applied), tag + " applied loadout is itself legal and canonical");
        Equal(HeroLoadoutRules.Hash(r.Applied), HeroLoadoutRules.Hash(HeroLoadoutRules.Validate(t, race, input).Applied), tag + " repeatable");
        if (reason == HeroLoadoutRules.Ok)
        {
            for (int i = 0; i < HeroTable.MaxSlots; i++) Equal(applied != null && i < applied.Length ? applied[i] : 0, r.Applied.Skills[i], tag + " applied slot " + i);
        }
        else
        {
            var def = HeroLoadoutRules.RaceDefault(t, race, hero); True(HeroLoadoutRules.Same(def, r.Applied), tag + " rejected input applies the race default");
            Equal(race, t.Hero(r.Applied.Hero).Race, tag + " default is the seat's race");
        }
    }

    static void VerifyHeroLoadout(System.Text.StringBuilder keys)
    {
        loadoutCases = 0; var L = HeroTables.Live; var D = HeroTables.Draft; const int Ok = HeroLoadoutRules.Ok;
        // Standard kit and Auto kit: every hero of the Live table gets exactly its signature (today's behaviour), the Draft pools get signature + the named Standard three (AI-301i).
        foreach (var h in L.Heroes)
        {
            var kit = HeroLoadoutRules.StandardKit(L, h.Id); Equal(h.Signature, kit.Skills[0], "hero_loadout: standard signature " + h.Key); Equal(0, kit.Skills[1], "hero_loadout: standard has nothing else " + h.Key);
            True(HeroLoadoutRules.Same(kit, HeroLoadoutRules.AutoKit(L, h.Id)), "hero_loadout: auto == standard " + h.Key);
            LoadoutCase("standard kit " + h.Key, L, h.Race, h.Id, kit.Skills, kit.Ranks, Ok, new[] { h.Signature });
        }
        for (int i = 0; i < 4; i++)
        {
            var h = D.Heroes[i]; var kit = HeroLoadoutRules.AutoKit(D, h.Id); var want = new[] { h.Signature, h.Standard[0], h.Standard[1], h.Standard[2] }; Array.Sort(want);
            LoadoutCase("auto kit " + h.Key, D, h.Race, h.Id, kit.Skills, kit.Ranks, Ok, want);
        }
        string hu = HeroTables.Human, or = HeroTables.Orc;
        // Accepts (Draft: Warden id 1, human; pool 20..24, budget 3, rank cap 2).
        LoadoutCase("kit of three", D, hu, 1, new[] { 1, 21, 22, 23 }, new[] { 1, 1, 1, 1 }, Ok, new[] { 1, 21, 22, 23 });
        LoadoutCase("unsorted input is canonicalised", D, hu, 1, new[] { 23, 1, 21, 22 }, new[] { 1, 1, 1, 1 }, Ok, new[] { 1, 21, 22, 23 });
        LoadoutCase("zero padded", D, hu, 1, new[] { 1, 20, 0, 0 }, new[] { 1, 1, 0, 0 }, Ok, new[] { 1, 20 });
        LoadoutCase("zero gap", D, hu, 1, new[] { 0, 1, 0, 20 }, new[] { 0, 1, 0, 1 }, Ok, new[] { 1, 20 });
        LoadoutCase("short arrays", D, hu, 1, new[] { 1 }, new[] { 1 }, Ok, new[] { 1 });
        LoadoutCase("signature rank two is free", D, hu, 1, new[] { 1 }, new[] { 2 }, Ok, new[] { 1 });
        LoadoutCase("ranked kit exactly on budget", D, hu, 1, new[] { 1, 20, 21 }, new[] { 1, 2, 1 }, Ok, new[] { 1, 20, 21 });
        LoadoutCase("orc pathfinder kit", D, or, 4, new[] { 35, 2, 36, 39 }, new[] { 1, 0, 1, 1 }, HeroLoadoutRules.RankInvalid); // id 2 with rank 0 = illegal slot
        LoadoutCase("orc pathfinder kit ok", D, or, 4, new[] { 2, 35, 36, 39 }, new[] { 1, 1, 1, 1 }, Ok, new[] { 2, 35, 36, 39 });
        LoadoutCase("signature only on draft", D, or, 3, new[] { 1 }, new[] { 1 }, Ok, new[] { 1 });
        LoadoutCase("later race signature only", L, HeroTables.Undead, 10, new[] { 8 }, new[] { 1 }, Ok, new[] { 8 });
        // Rejects.
        LoadoutCase("null skills and ranks", D, hu, 1, null, null, HeroLoadoutRules.MissingSignature);
        LoadoutCase("hero zero", D, hu, 0, new[] { 1 }, new[] { 1 }, HeroLoadoutRules.UnknownHero);
        LoadoutCase("hero 99", D, hu, 99, new[] { 1 }, new[] { 1 }, HeroLoadoutRules.UnknownHero);
        LoadoutCase("orc hero on a human seat", D, hu, 3, new[] { 1 }, new[] { 1 }, HeroLoadoutRules.WrongRace);
        var gnome = HeroLoadoutRules.Validate(D, "gnome", new HeroLoadout(1, new[] { 1 }, new[] { 1 })); Equal(HeroLoadoutRules.WrongRace, gnome.Reason, "hero_loadout: unknown race rejects"); True(!gnome.Legal && gnome.Applied == null, "hero_loadout: unknown race has no default"); loadoutCases++;
        LoadoutCase("length mismatch", D, hu, 1, new[] { 1, 20 }, new[] { 1 }, HeroLoadoutRules.BadLength);
        LoadoutCase("five slots", D, hu, 1, new[] { 1, 20, 21, 22, 0 }, new[] { 1, 1, 1, 1, 0 }, HeroLoadoutRules.TooManySkills);
        LoadoutCase("unknown skill", D, hu, 1, new[] { 1, 200 }, new[] { 1, 1 }, HeroLoadoutRules.UnknownSkill);
        LoadoutCase("negative skill id", D, hu, 1, new[] { 1, -3 }, new[] { 1, 1 }, HeroLoadoutRules.UnknownSkill);
        LoadoutCase("other archetype pool", D, hu, 1, new[] { 1, 25 }, new[] { 1, 1 }, HeroLoadoutRules.NotInPool);
        LoadoutCase("other hero signature", D, hu, 1, new[] { 1, 2 }, new[] { 1, 1 }, HeroLoadoutRules.NotInPool);
        LoadoutCase("orc skill for human", D, hu, 1, new[] { 1, 30 }, new[] { 1, 1 }, HeroLoadoutRules.NotInPool);
        LoadoutCase("pool skill on live table", L, hu, 1, new[] { 1, 20 }, new[] { 1, 1 }, HeroLoadoutRules.UnknownSkill);
        LoadoutCase("duplicate skill", D, hu, 1, new[] { 1, 20, 20 }, new[] { 1, 1, 1 }, HeroLoadoutRules.Duplicate);
        LoadoutCase("missing signature", D, hu, 1, new[] { 20, 21 }, new[] { 1, 1 }, HeroLoadoutRules.MissingSignature);
        LoadoutCase("rank zero on a skill", D, hu, 1, new[] { 1, 20 }, new[] { 1, 0 }, HeroLoadoutRules.RankInvalid);
        LoadoutCase("rank three", D, hu, 1, new[] { 1 }, new[] { 3 }, HeroLoadoutRules.RankInvalid);
        LoadoutCase("negative rank", D, hu, 1, new[] { 1 }, new[] { -1 }, HeroLoadoutRules.RankInvalid);
        LoadoutCase("rank on an empty slot", D, hu, 1, new[] { 1, 0 }, new[] { 1, 1 }, HeroLoadoutRules.RankInvalid);
        LoadoutCase("rank two on live table", L, hu, 1, new[] { 1 }, new[] { 2 }, HeroLoadoutRules.RankInvalid);
        LoadoutCase("over budget by rank", D, hu, 1, new[] { 1, 20, 21, 22 }, new[] { 1, 2, 1, 1 }, HeroLoadoutRules.OverBudget);
        LoadoutCase("talent set", D, hu, 1, new[] { 1 }, new[] { 1 }, HeroLoadoutRules.BadTalent, null, 1, 0);
        LoadoutCase("relic set", D, hu, 1, new[] { 1 }, new[] { 1 }, HeroLoadoutRules.BadRelic, null, 0, 1);
        // Synthetic table: prerequisites and budget arithmetic (race "r", signature 1, pool 2 needs 3, costs 1/2/3, budget 5).
        var S = new HeroTable("synthetic", 5, new[] { new HeroDef(1, "r-vanguard", "r", "Test Hero", (int)Role.Vanguard, 1, null, new[] { 2, 3, 4 }) }, new[]
        {
            new SkillDef(1, "sig", "Sig", SkillKinds.Active, 0, 0, 1, 10, 0, 0, 0, 0, 0, "sig"), new SkillDef(2, "a", "A", SkillKinds.Active, 1, 3, 2, 10, 0, 0, 0, 0, 1, "a"),
            new SkillDef(3, "b", "B", SkillKinds.Active, 1, 0, 2, 10, 0, 0, 0, 0, 2, "b"), new SkillDef(4, "c", "C", SkillKinds.Active, 1, 0, 1, 10, 0, 0, 0, 0, 3, "c"),
        });
        LoadoutCase("prereq present", S, "r", 1, new[] { 1, 2, 3 }, new[] { 1, 1, 1 }, Ok, new[] { 1, 2, 3 });
        LoadoutCase("prereq missing", S, "r", 1, new[] { 1, 2 }, new[] { 1, 1 }, HeroLoadoutRules.PrereqMissing);
        LoadoutCase("budget exactly five", S, "r", 1, new[] { 1, 3, 4 }, new[] { 1, 1, 1 }, Ok, new[] { 1, 3, 4 });
        LoadoutCase("budget six", S, "r", 1, new[] { 1, 2, 3, 4 }, new[] { 1, 1, 1, 1 }, HeroLoadoutRules.OverBudget);
        LoadoutCase("prereq beats budget", S, "r", 1, new[] { 1, 2, 4 }, new[] { 1, 1, 1 }, HeroLoadoutRules.PrereqMissing);
        // Standard kit skips a skill whose prerequisite it cannot satisfy and stops at the budget.
        var sk = HeroLoadoutRules.StandardKit(S, 1); Equal(1, sk.Skills[0], "hero_loadout: synthetic standard sig"); Equal(3, sk.Skills[1], "hero_loadout: synthetic standard skips prereq skill"); Equal(4, sk.Skills[2], "hero_loadout: synthetic standard takes c");
        True(HeroLoadoutRules.Validate(S, "r", sk).Legal, "hero_loadout: synthetic standard is legal");
        // Wire form: pack, unpack, hash; a permutation hashes like its canonical form; ids above 255 do not pack.
        var a = HeroLoadoutRules.Validate(D, hu, new HeroLoadout(1, new[] { 22, 1, 20, 0 }, new[] { 1, 1, 1, 0 })).Applied;
        True(HeroLoadoutRules.TryPack(a, out var bytes) && bytes.Length == 16 && HeroLoadoutRules.TryUnpack(bytes, out var back) && HeroLoadoutRules.Same(a, back), "hero_loadout: pack round trip");
        Equal(HeroLoadoutRules.Hash(a), HeroLoadoutRules.Hash(HeroLoadoutRules.Validate(D, hu, new HeroLoadout(1, new[] { 1, 20, 22, 0 }, new[] { 1, 1, 1, 0 })).Applied), "hero_loadout: permutation hashes equal");
        False(HeroLoadoutRules.TryPack(new HeroLoadout(1, new[] { 256, 0, 0, 0 }, new[] { 1, 0, 0, 0 }), out _), "hero_loadout: id 256 does not pack");
        bytes[15] = 1; False(HeroLoadoutRules.TryUnpack(bytes, out _), "hero_loadout: stray byte rejected"); False(HeroLoadoutRules.TryUnpack(new byte[3], out _), "hero_loadout: short buffer rejected");
        True(loadoutCases >= 40, "hero_loadout: golden cases " + loadoutCases);
        Debug.Log("AI301_LOADOUT_GOLDEN cases=" + loadoutCases + " standard_hash_human_vanguard=" + HeroLoadoutRules.Hash(HeroLoadoutRules.StandardKit(L, 1)));
        keys.Append(" hero_loadout=1");
    }
}

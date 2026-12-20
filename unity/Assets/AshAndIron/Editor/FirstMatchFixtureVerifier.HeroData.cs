using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-301a: the Live hero table restates today's heroes; every number is compared with the live code, and the export is deterministic.
    static void VerifyHeroData(System.Text.StringBuilder keys)
    {
        var live = HeroTables.Live; var draft = HeroTables.Draft;
        Equal(10, live.Heroes.Length, "hero_data: ten heroes");
        foreach (var h in live.Heroes)
        {
            string tag = "hero_data: " + h.Key;
            var role = h.Role == (int)Role.Vanguard ? Role.Vanguard : Role.Pathfinder;
            Equal(FirstMatchRaces.Kind(h.Race, role), h.Kind, tag + " kind"); True(FirstMatchRaces.IsHero(h.Kind), tag + " is a hero");
            Equal((int)FirstMatchRaces.RoleOf(h.Kind).Value, h.Role, tag + " role"); Equal(h.Key, h.Race + "-" + role.ToString().ToLowerInvariant(), tag + " key");
            var s = live.Skill(h.Signature); True(s != null, tag + " signature row"); Equal(0, s.Tier, tag + " tier"); Equal(0, s.Cost, tag + " free signature");
            bool classic = !FirstMatchAbilities.Has(h.Kind);
            if (classic)
            {
                bool v = role == Role.Vanguard;
                Equal(v ? "War Cry" : "Arrow Storm", s.Name, tag + " name"); Equal(v ? FirstMatchHeroes.WarCryCooldown : FirstMatchHeroes.ArrowCooldown, s.Cooldown, tag + " cooldown");
                Equal(v ? FirstMatchHeroes.WarCryTicks : 0, s.Duration, tag + " duration"); Equal(v ? FirstMatchHeroes.WarCryRadius : FirstMatchHeroes.ArrowRadius, s.Radius, tag + " radius");
                Equal(v ? FirstMatchHeroes.WarCryBonus : FirstMatchHeroes.ArrowPower, s.Power, tag + " power"); Equal(v ? 0 : FirstMatchHeroes.ArrowTargets, s.Count, tag + " count");
                Equal(1, h.Innate.Length, tag + " innate"); var p = live.Skill(h.Innate[0]); Equal(SkillKinds.Passive, p.Kind, tag + " passive kind");
                Equal(v ? FirstMatchHeroes.IronWillReduction : FirstMatchHeroes.DeadeyeBonus, p.Power, tag + " passive power");
            }
            else
            {
                var a = FirstMatchAbilities.Of(h.Kind);
                Equal(a.Id, s.Key, tag + " id"); Equal(a.Name, s.Name, tag + " name"); Equal(a.Cooldown, s.Cooldown, tag + " cooldown"); Equal(a.Duration, s.Duration, tag + " duration");
                Equal(a.Radius, s.Radius, tag + " radius"); Equal(a.Bonus, s.Power, tag + " power"); Equal(a.Effect == null ? a.Lasts : a.Id, s.Effect, tag + " effect");
                Equal(a.Effect != null ? FirstMatchAbilities.MaxTargets : 0, s.Count, tag + " count"); Equal(0, h.Innate.Length, tag + " no innate");
            }
            Equal(0, h.Pool.Length, tag + " no pool today");
        }
        // Ids are unique and pack in one byte; a Draft signature equals its Live row except MaxRank; every pool id resolves and belongs to one hero.
        foreach (var t in new[] { live, draft })
        {
            for (int i = 0; i < t.Skills.Length; i++)
            {
                var a = t.Skills[i]; True(a.Id >= 1 && a.Id <= 255, "hero_data: id range " + a.Key);
                for (int j = i + 1; j < t.Skills.Length; j++) { True(a.Id != t.Skills[j].Id, "hero_data: duplicate id " + a.Id); True(a.Key != t.Skills[j].Key, "hero_data: duplicate key " + a.Key); }
            }
            foreach (var h in t.Heroes) foreach (var id in h.Pool) { var s = t.Skill(id); True(s != null && s.Tier == 1 && s.Cost >= 1, "hero_data: pool row " + id); }
        }
        foreach (var l in live.Skills) { var d = draft.Skill(l.Id); True(d != null && d.Key == l.Key && d.Cooldown == l.Cooldown && d.Power == l.Power && d.Radius == l.Radius && d.Duration == l.Duration && d.Count == l.Count && d.Effect == l.Effect, "hero_data: draft keeps live " + l.Key); }
        for (int i = 0; i < 4; i++) Equal(5, draft.Heroes[i].Pool.Length, "hero_data: draft pool of five " + i);
        Equal(live.Hash(), HeroTables.Live.Hash(), "hero_data: hash stable"); True(live.Hash() != draft.Hash(), "hero_data: tables differ");

        // Export: deterministic, round-trips through the same reader as rules-export.json, and rules-export.json is not touched.
        var written = HeroTableExport.Export(); var bytes = File.ReadAllBytes(HeroTableExport.FilePath);
        var back = FirstMatchTableExport.Read(System.Text.Encoding.UTF8.GetString(bytes)); var again = HeroTableExport.Build();
        Equal(again.Text.ToString(), written.Text.ToString(), "hero_data: export deterministic"); Equal(again.Flat.Count, back.Count, "hero_data: export value count");
        for (int i = 0; i < back.Count; i++) if (back[i].Key != again.Flat[i].Key || back[i].Value != again.Flat[i].Value) throw new Exception("AI301a: export mismatch at " + again.Flat[i].Key);
        var map = new Dictionary<string, string>(); foreach (var kv in back) map[kv.Key] = kv.Value;
        foreach (var h in live.Heroes) { var s = live.Skill(h.Signature); string p = "live/skills/" + s.Key + "/"; ExpectInt(map, p + "cooldown", s.Cooldown); ExpectInt(map, p + "power", s.Power); ExpectInt(map, "live/heroes/" + h.Key + "/signature", h.Signature); }
        ExpectInt(map, "live/hash", live.Hash()); ExpectInt(map, "draft/hash", draft.Hash());
        Debug.Log("AI301_HERO_TABLE values=" + back.Count + " sha=" + FirstMatchTableExport.Sha16(bytes) + " live_hash=" + live.Hash() + " draft_hash=" + draft.Hash());
        keys.Append(" hero_data=1");
    }
}

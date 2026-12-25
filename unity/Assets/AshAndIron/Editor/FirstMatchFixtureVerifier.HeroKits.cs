using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static HeroLoadout Kit(int hero, params int[] skills)
    {
        var l = new HeroLoadout { Hero = hero };
        for (int i = 0; i < skills.Length; i++) { l.Skills[i] = skills[i]; l.Ranks[i] = 1; }
        return l;
    }

    static MatchState KitMatch(HeroLoadout a, HeroLoadout b) => FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false, loadout0 = a, loadout1 = b });

    // AI-301c: a chosen loadout gives the seat's hero its skills; none, signature-only or an illegal one leaves the match as before.
    static void VerifyHeroKits(System.Text.StringBuilder keys)
    {
        string plain = MatchHash.Compute(KitMatch(null, null)).ToString("x16");
        foreach (var (name, l) in new (string, HeroLoadout)[] { ("signature only", Kit(1, 1)), ("orc hero on a human seat", Kit(3, 1, 34)), ("skill without a rule", Kit(1, 1, 22)), ("other hero's skill", Kit(1, 1, 34)), ("four skills", Kit(1, 1, 20, 21, 22)), ("no signature", Kit(1, 20, 21)) })
        {
            var x = KitMatch(l, null); Equal(0, x.kits.version, "hero_kits: no kit for " + name); Equal(plain, MatchHash.Compute(x).ToString("x16"), "hero_kits: unchanged match for " + name);
        }
        var s = KitMatch(Kit(1, 21, 1, 20), Kit(4, 2, 36));
        Equal("20,21,0,36,0,0", string.Join(",", s.kits.skill), "hero_kits: applied kit skills");
        var hero = FirstMatchSimulation.Add(s, s.nextId++, 0, FirstMatchRaces.AldrenTheWarden, 10, 8, 200);
        Equal(FirstMatchKits.CastNoPoints, KitDo(s, 0, MatchCommandKind.LearnSkill, 0, 20), "hero_kits: level 1 has no point");
        Equal(FirstMatchKits.CastNotLearned, KitDo(s, 0, MatchCommandKind.SkillCast, hero.id, 21), "hero_kits: unlearned skill");
        s.heroes.version = 1; s.heroes.xp[0] = 60;
        Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, 21), "hero_kits: level 2 learns one");
        Equal(FirstMatchKits.CastNoPoints, KitDo(s, 0, MatchCommandKind.LearnSkill, 0, 20), "hero_kits: one point per level");
        Equal(100, FirstMatchAbilities.IncomingPercent(s, hero), "hero_kits: no Brace before the cast");
        Equal("", KitDo(s, 0, MatchCommandKind.SkillCast, hero.id, 21), "hero_kits: Brace cast");
        Equal(70, FirstMatchAbilities.IncomingPercent(s, hero), "hero_kits: Brace takes 30 percent off");
        Equal(FirstMatchHeroes.CastCooldown, KitDo(s, 0, MatchCommandKind.SkillCast, hero.id, 21), "hero_kits: cooldown");
        Equal(280, FirstMatchKits.CooldownLeft(s, 0, 21), "hero_kits: Brace cooldown ticks");
        Equal(FirstMatchKits.CastNoSkill, KitDo(s, 1, MatchCommandKind.LearnSkill, 0, 21), "hero_kits: a seat learns only its own kit");

        var loaded = MatchSaveStore.Parse(MatchSaveStore.Text(s));
        Equal(MatchHash.Compute(s).ToString("x16"), MatchHash.Compute(loaded).ToString("x16"), "hero_kits: save keeps the kit");
        Equal(0, MatchSaveStore.Parse(JsonUtility.ToJson(s)).kits.version, "hero_kits: a save without the key has no kit");

        var setup = new MatchSetup { computerSeat1 = false, loadout0 = Kit(1, 1, 20, 21) };
        var recorder = new MatchRecorder(setup, FirstMatchSettings.Defaults());
        var lines = new List<string>(); Equal("", MatchReplayer.Run(recorder.ToText(1), lines, out _, out _), "hero_kits: recording with a loadout replays");
        var direct = FirstMatchSimulation.NewMatch(setup, FirstMatchSettings.Defaults()); FirstMatchSimulation.Step(direct);
        Equal("final:1:" + MatchHash.Compute(direct).ToString("x16"), lines[lines.Count - 1], "hero_kits: replay has the loadout");
        keys.Append(" hero_kits=1");
    }

    static string KitDo(MatchState s, int seat, MatchCommandKind kind, int hero, int skill)
    {
        FirstMatchCommands.Apply(s, new MatchCommand(seat, s.tick, kind, hero == 0 ? null : new[] { hero }, target: skill), out var reason);
        return reason;
    }
}

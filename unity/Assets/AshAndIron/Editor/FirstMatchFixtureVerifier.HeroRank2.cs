using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    // AI-535: rank 2 of the twelve Standard kit skills: who may take it, the approved numbers in the rules, saves, the computer and the button.
    static void VerifyAi535Rank2(StringBuilder keys)
    {
        // hero, skill, the number at rank 1 and at rank 2 (ticks for the four timed skills)
        var approved = new[]
        {
            (1, 20, 15, 20), (1, 21, 30, 35), (1, 23, 100, 105), (2, 26, 100, 110), (2, 27, 120, 140), (2, 28, 120, 140),
            (3, 30, 5, 6), (3, 32, 5, 3), (3, 34, 22, 25), (4, 35, 14, 15), (4, 36, 6, 8), (4, 37, 30, 35)
        };
        foreach (var (heroId, id, now, then) in approved)
        {
            string who = "hero_rank2 " + id;
            Equal(now, FirstMatchKits.ValueAt(id, 1), who + ": rank 1"); Equal(then, FirstMatchKits.ValueAt(id, 2), who + ": rank 2");
            var s = SkillMatch(0, heroId, new[] { id }, out var h);
            var button = new FirstMatchSkills.Button[FirstMatchKits.Slots];
            s.heroes.xp[0] = s.heroes.xp[1] = 60; // level 2: the learned point was the only one
            Equal(FirstMatchKits.CastLevelLow, Rank2Order(s, id), who + ": not at level 2");
            s.heroes.xp[0] = s.heroes.xp[1] = 140; // level 3
            True(FirstMatchKits.CanRank2(s, 0, id), who + ": offered at level 3");
            FirstMatchSkills.Buttons(s, h, button); True(button[0].CanRank && button[0].Rank == 1, who + ": the button offers it");
            int before = RankEffect(s, h, id);
            int points = FirstMatchKits.Points(s, 0);
            Equal("", Rank2Order(s, id), who + ": taken");
            Equal(2, FirstMatchKits.Rank(s, 0, id), who + ": rank"); Equal(points - 1, FirstMatchKits.Points(s, 0), who + ": costs one point");
            FirstMatchSkills.Buttons(s, h, button); True(!button[0].CanRank && button[0].Rank == 2, who + ": the button shows it");
            Equal(FirstMatchKits.CastLearned, Rank2Order(s, id), who + ": two ranks at most");
            Equal(FirstMatchKits.CastLearned, KitDo(s, 0, MatchCommandKind.LearnSkill, 0, id), who + ": a repeated learn is refused");
            int after = RankEffect(s, h, id);
            // what the rules do with it, against the same situation at rank 1
            int gain = id == 20 ? 5 : id == 21 ? -5 : id == 23 ? 5 : id == 26 ? 10 : id == 27 || id == 28 ? 20 : id == 30 ? 1 : id == 32 ? 2 : id == 34 ? 3 : id == 35 ? 1 : id == 36 ? 2 : 5;
            Equal(before + gain, after, who + ": effect");
            var back = MatchSaveStore.Parse(MatchSaveStore.Text(s));
            Equal(2, FirstMatchKits.Rank(back, 0, id), who + ": saved");
            back.kits.learned[0] &= (1 << FirstMatchKits.Slots) - 1; // a state from before rank 2
            Equal(1, FirstMatchKits.Rank(back, 0, id), who + ": an old state is rank 1");
            True(FirstMatchSkills.Rank2Line(id).StartsWith("Rank 2: ") && FirstMatchSkills.Rank2Line(id).Contains("(now ") && FirstMatchSkills.Rank2Line(id).Length <= 45, who + ": words " + FirstMatchSkills.Rank2Line(id));
        }
        Equal("Rank 2: banner lasts 5.25 s (now 5 s).", FirstMatchSkills.Rank2Line(23), "hero_rank2: quarter seconds");
        Equal("Rank 2: troops 20% faster (now 15%).", FirstMatchSkills.Rank2Line(20), "hero_rank2: numbers now and after");

        // Not learned, no point, no rank 2; a stray rank bit is dropped on load.
        var k = SkillMatch(0, 1, new[] { 20, 22 }, out var kh);
        True(!FirstMatchKits.HasRank2(22) && !FirstMatchKits.HasRank2(HeroTables.WarCry) && !FirstMatchKits.HasRank2(24), "hero_rank2: signatures and other skills have none");
        Equal(FirstMatchKits.CastNoRank2, Rank2Order(k, 22), "hero_rank2: no rank 2 for Shoulder Charge");
        k.kits.learned[0] = 1; k.heroes.xp[0] = 0;
        Equal(FirstMatchKits.CastLevelLow, Rank2Order(k, 20), "hero_rank2: level 1");
        k.heroes.xp[0] = 140; k.kits.learned[0] = 3; Equal(FirstMatchKits.CastNoPoints, Rank2Order(k, 20), "hero_rank2: no point left");
        k.kits.learned[0] = 0; Equal(FirstMatchKits.CastNotLearned, Rank2Order(k, 20), "hero_rank2: learn first");
        k.kits.learned[0] = 8 | 16 | 2; // rank bit on the unlearned first slot and on the skill without a rank 2
        Equal(2, MatchSaveStore.Parse(MatchSaveStore.Text(k)).kits.learned[0], "hero_rank2: stray bits are dropped");

        // The computer: Normal and Hard rank up after every skill is learned, Easy does not.
        foreach (var difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            var (c, _) = CkMatch(FirstMatchRaces.Orc, Role.Vanguard, difficulty);
            c.heroes.xp[Ck * 2] = FirstMatchHeroes.MaxXp;
            FirstMatchSimulation.ThinkComputer(c);
            Equal(difficulty == MatchSetup.Easy ? 0 : 2, FirstMatchKits.Rank(c, Ck, 34), "hero_rank2: computer " + difficulty);
            Equal(difficulty == MatchSetup.Easy ? 0 : 1, FirstMatchKits.Rank(c, Ck, 32), "hero_rank2: computer learns the rest " + difficulty);
        }

        // The button: a short press casts as before, a long one says what rank 2 gives, a longer one takes it.
        var hold = new FirstMatchSkills.Hold(); hold.Down(20, 10f);
        Equal(0, hold.Step(10.3f), "hero_rank2: a tap"); True(!hold.Swallows(20), "hero_rank2: a tap casts");
        Equal(1, hold.Step(10.6f), "hero_rank2: the line"); Equal(0, hold.Step(10.9f), "hero_rank2: once"); True(hold.Swallows(20), "hero_rank2: the lift casts nothing");
        Equal(2, hold.Step(11.4f), "hero_rank2: taken"); Equal(0, hold.Step(12f), "hero_rank2: taken once");
        keys.Append(" hero_rank2=1");
    }

    static string Rank2Order(MatchState s, int id) => KitDo(s, 0, MatchCommandKind.LearnSkill, 0, id + FirstMatchKits.Rank2Order);

    // The number the rules really use for the skill, measured on a copy of the match so that rank 1 and 2 start alike.
    static int RankEffect(MatchState match, MatchUnit hero, int id)
    {
        var s = MatchSaveStore.Parse(MatchSaveStore.Text(match));
        var h = FirstMatchSimulation.Find(s, hero.id);
        var foe = SkillFoe(s, 1, Role.Blade, h.x + 3, h.y);
        int slot = FirstMatchKits.SlotOf(s, 0, id);
        if (FirstMatchKits.Table.Skill(id).Kind != SkillKinds.Passive)
        {
            s.kits.ready[slot] = 0;
            Equal("", SkillCastAt(s, h, id, FirstMatchSkills.AimOf(id) == FirstMatchSkills.Aim.None ? h.x : foe.x, h.y), "hero_rank2: cast " + id);
        }
        int beats = 0;
        switch (id)
        {
            case FirstMatchKits.RallyingHorn:
            case FirstMatchKits.PaceBreaker:
            case FirstMatchKits.ThickHide:
                var mover = id == FirstMatchKits.RallyingHorn ? SkillUnit(s, 0, FirstMatchRaces.Kind(FirstMatchRaces.Human, Role.Blade), h.x, h.y + 1) : h;
                if (id != FirstMatchKits.ThickHide) s.kits.until[slot] = int.MaxValue;
                for (int t = 0; t < 100; t++) { s.tick = 2000 + t; beats += FirstMatchKits.SpeedStep(s, mover); }
                return beats; // Thick Hide counts downwards: -5 beats in 100 ticks to -3
            case FirstMatchKits.Brace: return FirstMatchKits.IncomingPercent(s, h, 100);
            case FirstMatchKits.BloodRush: return FirstMatchKits.HitBonus(s, 0, h.kind, h.id, foe);
            case FirstMatchKits.HurledAxe:
            case FirstMatchKits.FirePot: return FirstMatchRaces.SpawnHp(foe.kind) - foe.hp;
            case FirstMatchKits.Scavenger: h.hp = 10; FirstMatchKits.OnKill(s, 0, h.kind); return h.hp - 10;
            default: return s.kits.until[slot] - s.tick; // the timed four
        }
    }
}

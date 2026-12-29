using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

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
            True(FirstMatchSkills.Rank2Line(id).StartsWith("Rank 2: ") && FirstMatchSkills.Rank2Line(id).Contains(" -> ") && FirstMatchSkills.Rank2Line(id).Length <= 45, who + ": words " + FirstMatchSkills.Rank2Line(id));
        }
        Equal("Rank 2: Lasts 5 s -> 5.25 s.", FirstMatchSkills.Rank2Line(23), "hero_rank2: quarter seconds");
        Equal("Rank 2: Speed bonus 15% -> 20%.", FirstMatchSkills.Rank2Line(20), "hero_rank2: numbers now and after");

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

        VerifyRank2Row();
        VerifyRank2Campaign();
        keys.Append(" hero_rank2=1");
    }

    // SKILL + in the row: only while a point can be used, never casting, learned buttons staying put; the sheet's words and layout.
    static void VerifyRank2Row()
    {
        var s = SkillMatch(0, 3, new[] { 34, 32, 30 }, out var h);
        var row = new FirstMatchSkills.Button[FirstMatchKits.Slots + 1]; var sheet = new FirstMatchSkills.Button[FirstMatchKits.Slots];
        s.kits.learned[0] = 0; s.heroes.xp[0] = 0;
        Equal(3, FirstMatchSkills.Row(s, h, row), "hero_rank2: no point, three buttons");
        True(!FirstMatchSkills.CanSpend(s, h) && row[0].Face == FirstMatchSkills.Face.Locked, "hero_rank2: no point, no SKILL +");
        s.heroes.xp[0] = 60; FirstMatchSkills.Row(s, h, row);
        True(row[0].Face == FirstMatchSkills.Face.Spend && row[0].Seconds == 1 && row[1].Face == FirstMatchSkills.Face.Empty && row[2].Face == FirstMatchSkills.Face.Empty, "hero_rank2: SKILL + with one point");
        Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, 32), "hero_rank2: learns the second"); s.heroes.xp[0] = 140;
        Equal(3, FirstMatchSkills.Row(s, h, row), "hero_rank2: three places");
        True(row[0].Face == FirstMatchSkills.Face.Spend && row[1].Skill == 32 && row[1].Face == FirstMatchSkills.Face.Passive, "hero_rank2: the learned button stays in its place");
        FirstMatchSkills.Buttons(s, h, sheet);
        True(FirstMatchSkills.SheetWord(sheet[0]) == "LEARN" && FirstMatchSkills.SheetWord(sheet[1]) == "RANK 2" && FirstMatchSkills.SheetTakes(sheet[1]), "hero_rank2: sheet words");
        Equal("Slows the hero 5% -> 3%.", FirstMatchSkills.SheetText(sheet[1]), "hero_rank2: now and then");
        s.heroes.xp[0] = 60; FirstMatchSkills.Buttons(s, h, sheet);
        True(FirstMatchSkills.SheetWord(sheet[1]) == "Level 3" && !FirstMatchSkills.SheetTakes(sheet[1]), "hero_rank2: what needs a level says so");
        s.heroes.xp[0] = FirstMatchHeroes.MaxXp;
        foreach (int id in new[] { 30, 34 }) Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, id), "hero_rank2: learns " + id);
        Equal(4, FirstMatchSkills.Row(s, h, row), "hero_rank2: all learned, SKILL + is a fourth place");
        True(row[3].Face == FirstMatchSkills.Face.Spend, "hero_rank2: the fourth");
        Equal("", Rank2Order(s, 34), "hero_rank2: the last point");
        Equal(3, FirstMatchSkills.Row(s, h, row), "hero_rank2: SKILL + leaves with the last point");

        bool large = FirstMatchComfort.LargeText;
        foreach (var size in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915) })
            foreach (bool big in new[] { false, true })
            {
                FirstMatchComfort.LargeText = big;
                var hud = FirstMatchHud.Compute(size.x * 2, size.y * 2, new Rect(0, 0, size.x * 2, size.y * 2), 2f);
                string at = " at " + size.x + (big ? " large" : "");
                float min = 47.9f / hud.CssScale;
                for (int i = 0; i < 4; i++)
                {
                    var r = FirstMatchSkills.ButtonRect(hud, i, 4, false);
                    True(r.width >= min && r.height >= min && r.xMax <= FirstMatchSkills.Deselect(hud, true).xMin, "hero_rank2: four places" + at);
                }
                var l = FirstMatchSheet.Compute(hud, SheetKind.Skills);
                True(l.Panel.y >= hud.Top.yMax && l.Panel.yMax <= hud.Bottom.y, "hero_rank2: the sheet fits" + at);
                True(l.Close.height >= min && l.Close.yMax <= l.Panel.yMax, "hero_rank2: CLOSE" + at);
                for (int i = 0; i < 3; i++)
                {
                    True(l.Starts[i].width >= min && l.Starts[i].height >= min, "hero_rank2: LEARN target" + at);
                    True(l.Rows[i].height >= FirstMatchHud.NormalFont(hud.CssScale) * 3.4f, "hero_rank2: room for name and two lines" + at + " " + l.Rows[i].height);
                }
            }
        FirstMatchComfort.LargeText = large;
    }

    // Rank 2 goes on to the next mission through the campaign record, and a record from before it reads as rank 1.
    static void VerifyRank2Campaign()
    {
        FirstMatchMapSource.Install();
        MissionDef Make(string id) => new MissionDef
        {
            id = id, map = FirstMatchMaps.Practice, heroLevel = new[] { 3, 1 }, skills = new[] { "rallying-horn" },
            place = new[] { MissionScript.Put(0, "Aldren the Warden", 6, 11), MissionScript.Put(1, "Grunt", 24, 11, "last") },
            triggers = new[] { MissionScript.On(MissionScript.Dead("last"), MissionScript.Win()) }
        };
        var list = new System.Collections.Generic.List<MissionDef> { Make("rank-1"), Make("rank-2") };
        var before = FirstMatchMissions.Extra;
        FirstMatchMissions.Extra = id => list.Find(d => d.id == id);
        try
        {
            var record = new CampaignRecord();
            var s = FirstMatchCampaign.Start(record, "rank-1", list);
            Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, 20), "hero_rank2: mission learns");
            Equal("", Rank2Order(s, 20), "hero_rank2: mission rank 2");
            MissionKill(s, "last"); MissionSteps(s, 2);
            True(FirstMatchCampaign.Record(record, s, list) > 0, "hero_rank2: mission won");
            Equal("20,120", string.Join(",", record.Of("rank-1").heroes[0].skills), "hero_rank2: the record holds rank 2");
            Equal(2, FirstMatchKits.Rank(FirstMatchCampaign.Start(record, "rank-2", list), 0, 20), "hero_rank2: carried over");
            record.Of("rank-1").heroes[0].skills = new[] { 20 }; // a record from before rank 2
            Equal(1, FirstMatchKits.Rank(FirstMatchCampaign.Start(record, "rank-2", list), 0, 20), "hero_rank2: an old record is rank 1");
        }
        finally { FirstMatchMissions.Extra = before; }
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

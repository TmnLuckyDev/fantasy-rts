using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static MatchState KitMatch(string race, string other, int mine, int theirs)
    {
        var settings = FirstMatchSettings.Defaults(); settings.heroes = new[] { mine, theirs };
        var s = FirstMatchSetup.Start(new MatchSetup { playerRace = race, opponentRace = other, computerSeat1 = false }, settings, out var toast);
        Equal("", toast, "kit_standard: starts"); return s;
    }

    static MatchUnit KitHeroOf(MatchState s, int team) => s.units.Find(u => u.team == team && u.hp > 0 && FirstMatchRaces.IsHero(u.kind));

    static List<int> KitOf(MatchState s, int team)
    {
        var l = new List<int>(); for (int i = 0; i < FirstMatchKits.Slots; i++) if (s.kits.skill[team * FirstMatchKits.Slots + i] != 0) l.Add(s.kits.skill[team * FirstMatchKits.Slots + i]); return l;
    }

    // AI-301i: the Standard kit, learning, the skill buttons, aiming, saves and the row on a phone.
    static void VerifyAi301iHeroButtons(System.Text.StringBuilder keys)
    {
        // The approved kit (2026-12-28): in the hero's pool, inside the budget, no prerequisite, legal as a loadout.
        var approved = new[] { new[] { 20, 21, 23 }, new[] { 26, 27, 28 }, new[] { 30, 32, 34 }, new[] { 35, 36, 37 } };
        foreach (var table in new[] { FirstMatchKits.Table, HeroTables.Draft })
            for (int hero = 1; hero <= 4; hero++)
            {
                var kit = HeroLoadoutRules.StandardKit(table, hero); var row = table.Hero(hero); var ids = new List<int>(kit.Skills); ids.Remove(row.Signature); ids.RemoveAll(i => i == 0);
                Equal(string.Join(",", approved[hero - 1]), string.Join(",", ids), "kit_standard: skills of hero " + hero);
                Equal(HeroLoadoutRules.Ok, HeroLoadoutRules.Validate(table, row.Race, kit).Reason, "kit_standard: legal " + hero);
                int cost = 0; foreach (int id in ids) { cost += table.Skill(id).Cost; Equal(0, table.Skill(id).Prereq, "kit_standard: no prerequisite " + id); True(System.Array.IndexOf(row.Pool, id) >= 0, "kit_standard: in the pool " + id); }
                True(cost <= table.Budget, "kit_standard: budget " + hero);
            }
        var s = KitMatch(MatchSetup.Human, MatchSetup.Orc, 0, 1);
        Equal("20,21,23", string.Join(",", KitOf(s, 0)), "kit_standard: seat 0"); Equal("35,36,37", string.Join(",", KitOf(s, 1)), "kit_standard: seat 1");
        s = KitMatch(MatchSetup.Orc, MatchSetup.Human, 0, 1);
        Equal("30,32,34", string.Join(",", KitOf(s, 0)), "kit_standard: orc seat 0"); Equal("26,27,28", string.Join(",", KitOf(s, 1)), "kit_standard: captain seat 1");
        Equal(0, KitMatch(FirstMatchRaces.Dwarf, FirstMatchRaces.Elf, 0, 1).kits.version, "kit_standard: Dwarf and Elf keep the signature only");
        Equal(0, KitMatch(MatchSetup.Human, MatchSetup.Orc, 0, 1).kits.learned[0], "kit_standard: nothing learned at the start");
        Equal(0, FirstMatchSetup.Start(new MatchSetup(), out _).kits.version, "kit_standard: no starting hero, no kit");
        Equal(0, FirstMatchSimulation.NewPractice().kits.version, "kit_standard: the practice match keeps the signature only");
        var vs = new MatchSetup { computerSeat1 = false, standardKit = true }; var set = FirstMatchSettings.Defaults(); set.heroes = new[] { 0, 1 };
        var recorder = new MatchRecorder(vs, set, 50); var lines = new List<string>();
        Equal("", MatchReplayer.Run(recorder.ToText(50), lines, out _, out _), "kit_standard: the replay reads");
        var direct = FirstMatchSimulation.NewMatch(vs, set); for (int t = 0; t < 50; t++) FirstMatchSimulation.Step(direct);
        Equal("final:" + direct.tick + ":" + MatchHash.Compute(direct).ToString("x16"), lines[lines.Count - 1], "kit_standard: the replay carries the kit");
        keys.Append(" kit_standard=1");

        // Learning: locked at level 1, one point each at levels 2, 3 and 4, one tap per skill.
        s = KitMatch(MatchSetup.Human, MatchSetup.Orc, 0, 0);
        var hero0 = KitHeroOf(s, 0); var buttons = new FirstMatchSkills.Button[FirstMatchKits.Slots];
        Equal(3, FirstMatchSkills.Buttons(s, hero0, buttons), "kit_buttons: three");
        Equal(FirstMatchSkills.Face.Locked, buttons[0].Face, "kit_buttons: locked at level 1"); Equal(2, buttons[0].NeedsLevel, "kit_buttons: level 2");
        True(FirstMatchSkills.Reason(buttons[0]).Contains("level 2"), "kit_buttons: says why");
        Equal(FirstMatchKits.CastNoPoints, KitDo(s, 0, MatchCommandKind.LearnSkill, 0, 20), "kit_buttons: no point at level 1");
        s.heroes.version = 1; s.heroes.xp[0] = 60;
        FirstMatchSkills.Buttons(s, hero0, buttons); Equal(FirstMatchSkills.Face.Learn, buttons[1].Face, "kit_buttons: a point shows");
        Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, 21), "kit_buttons: learns");
        FirstMatchSkills.Buttons(s, hero0, buttons);
        Equal(FirstMatchSkills.Face.Ready, buttons[1].Face, "kit_buttons: ready"); Equal(FirstMatchSkills.Face.Locked, buttons[0].Face, "kit_buttons: the next waits"); Equal(3, buttons[0].NeedsLevel, "kit_buttons: level 3");
        Equal("", SkillCastAt(s, hero0, 21, hero0.x, hero0.y), "kit_buttons: casts");
        FirstMatchSkills.Buttons(s, hero0, buttons); Equal(FirstMatchSkills.Face.Cooling, buttons[1].Face, "kit_buttons: cooling"); Equal(14, buttons[1].Seconds, "kit_buttons: seconds");
        True(FirstMatchSkills.Reason(buttons[1]).Contains("14 s"), "kit_buttons: says when");
        s.heroes.xp[0] = FirstMatchHeroes.MaxXp;
        Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, 20), "kit_buttons: second"); Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, 23), "kit_buttons: third");
        Equal(0, FirstMatchSkills.Buttons(s, KitHeroOf(s, 1), buttons), "kit_buttons: none for the other seat");
        s = KitMatch(MatchSetup.Orc, MatchSetup.Human, 0, 0); hero0 = KitHeroOf(s, 0); s.heroes.version = 1; s.heroes.xp[0] = FirstMatchHeroes.MaxXp;
        foreach (int id in new[] { 30, 32, 34 }) Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, id), "kit_buttons: warchief learns " + id);
        FirstMatchSkills.Buttons(s, hero0, buttons); Equal(FirstMatchSkills.Face.Passive, buttons[1].Face, "kit_buttons: Thick Hide is learned, not pressed");
        // Every button of the four Standard kits casts in the rules, or says it works on its own.
        foreach (var k in new[] { new[] { 0, 0 }, new[] { 0, 1 }, new[] { 1, 0 }, new[] { 1, 1 } })
        {
            s = KitMatch(k[0] == 0 ? MatchSetup.Human : MatchSetup.Orc, k[0] == 0 ? MatchSetup.Orc : MatchSetup.Human, k[1], 0);
            hero0 = KitHeroOf(s, 0); s.heroes.version = 1; s.heroes.xp[k[1]] = FirstMatchHeroes.MaxXp;
            var foe = SkillFoe(s, 1, Role.Blade, hero0.x + 2, hero0.y);
            foreach (int id in KitOf(s, 0))
            {
                Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, id), "kit_buttons: learn " + id);
                if (FirstMatchKits.Table.Skill(id).Kind == SkillKinds.Passive) continue;
                Equal("", FirstMatchSkills.Snap(s, hero0, id, foe.x, foe.y, out int ax, out int ay, out _), "kit_buttons: aim " + id);
                if (FirstMatchSkills.AimOf(id) == FirstMatchSkills.Aim.None) { ax = hero0.x; ay = hero0.y; }
                Equal("", SkillCastAt(s, hero0, id, ax, ay), "kit_buttons: cast " + id);
                True(FirstMatchKits.CooldownLeft(s, 0, id) > 0, "kit_buttons: cooldown " + id);
                True(FirstMatchSkills.Line(id).Length > 10 && FirstMatchSkills.Short(id).Length <= 10, "kit_buttons: words " + id);
            }
        }
        keys.Append(" kit_buttons=1");

        // Aiming: snap to the nearest visible enemy inside the reach; a miss costs nothing; the caltrop preview is the rules' line.
        s = SkillMatch(0, 3, new[] { 34 }, out var h); int cx = h.x, cy = h.y;
        var near = SkillFoe(s, 1, Role.Blade, cx + 4, cy);
        Equal("", FirstMatchSkills.Snap(s, h, 34, cx + 6, cy + 1, out int x, out int y, out int target), "kit_aim: snaps"); Equal(near.id, target, "kit_aim: that one"); Equal(near.x, x, "kit_aim: its cell");
        Equal(FirstMatchSkills.NoTargetNotice, FirstMatchSkills.Snap(s, h, 34, cx - 5, cy, out _, out _, out _), "kit_aim: nobody under the finger");
        near.x = cx + 8; FirstMatchTerrain.RecomputeFog(s);
        Equal(FirstMatchSkills.NoTargetNotice, FirstMatchSkills.Snap(s, h, 34, cx + 8, cy, out _, out _, out _), "kit_aim: beyond 7 cells");
        near.x = cx + 7; SkillFoe(s, 0, Role.Worker, cx + 7, cy + 2);
        Equal("", FirstMatchSkills.Snap(s, h, 34, cx + 7, cy, out x, out y, out _), "kit_aim: the range edge"); Equal("", SkillCastAt(s, h, 34, x, y), "kit_aim: and the rules take it");
        s = SkillMatch(0, 2, new[] { 27, 28 }, out h); cx = h.x; cy = h.y;
        Equal(FirstMatchSkills.RangeNotice, FirstMatchSkills.Snap(s, h, 27, cx + 6, cy, out _, out _, out _), "kit_aim: flare too far");
        Equal("", FirstMatchSkills.Snap(s, h, 27, cx + 5, cy, out _, out _, out _), "kit_aim: flare at 5"); Equal("", SkillCastAt(s, h, 27, cx + 5, cy), "kit_aim: flare cast");
        var cells = new Vector2Int[4]; FirstMatchSkills.Caltrops(h, cx + 3, cy, cells, 0);
        Equal("", SkillCastAt(s, h, 28, cx + 3, cy), "kit_aim: caltrops cast");
        int data = s.kits.data[FirstMatchKits.SlotOf(s, 0, 28)];
        for (int i = -1; i <= 2; i++) Equal(new Vector2Int((data & 1023) + ((data >> 20 & 3) - 1) * i, (data >> 10 & 1023) + ((data >> 22 & 3) - 1) * i), cells[i + 1], "kit_aim: preview cell " + i);
        var finger = new FirstMatchGesture(8f); finger.Down(0, 0, 0, false); False(finger.CanTap(0, 0, 2f), "kit_aim: a long press is no tap");
        finger.Patient = true; True(finger.Up(0, 0, 2f), "kit_aim: while aiming the lift after a long look casts");
        keys.Append(" kit_aim=1");

        // Saves: an old save has no kit and loads without one; a kit and what was learned come back.
        s = KitMatch(MatchSetup.Human, MatchSetup.Orc, 0, 0); s.heroes.version = 1; s.heroes.xp[0] = 60; Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, 20), "kit_save: learns");
        var back = MatchSaveStore.Parse(MatchSaveStore.Text(s));
        Equal("20,21,23", string.Join(",", KitOf(back, 0)), "kit_save: the kit returns"); Equal(s.kits.learned[0], back.kits.learned[0], "kit_save: learned returns");
        s.kits = new MatchKits(); var old = MatchSaveStore.Text(s); True(!old.Contains("\"kits\""), "kit_save: an old save has no kit key");
        back = MatchSaveStore.Parse(old); True(back != null && back.kits.version == 0 && back.units.Count == s.units.Count, "kit_save: an old save loads");
        keys.Append(" kit_save=1");

        // The row on a phone: 48 CSS px targets, clear of DESELECT and ARMY, inside the screen.
        bool large = FirstMatchComfort.LargeText;
        foreach (var size in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915) })
            foreach (bool big in new[] { false, true })
                foreach (bool army in new[] { false, true })
                {
                    FirstMatchComfort.LargeText = big;
                    var l = FirstMatchHud.Compute(size.x, size.y, new Rect(0, 0, size.x, size.y), 1f);
                    var d = FirstMatchSkills.Deselect(l, army); var before = l.Deselect;
                    Equal(before.xMax, d.xMax, "kit_layout: DESELECT keeps its edge"); True(d.width * l.Scale >= 48f, "kit_layout: DESELECT target");
                    for (int i = 0; i < 3; i++)
                    {
                        var r = FirstMatchSkills.ButtonRect(l, i, 3, army);
                        True(r.width * l.Scale >= 47.9f && r.height * l.Scale >= 47.9f, "kit_layout: 48 px at " + size + " army=" + army + " " + r.width * l.Scale);
                        True(r.xMin >= 0 && r.xMax <= d.xMin - (army ? FirstMatchSkills.ArmyWidth : 0f), "kit_layout: clear of DESELECT at " + size);
                        if (i > 0) True(r.xMin >= FirstMatchSkills.ButtonRect(l, i - 1, 3, army).xMax, "kit_layout: no overlap");
                    }
                }
        FirstMatchComfort.LargeText = large;
        keys.Append(" kit_layout=1");
    }
}

using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;
#if UNITY_EDITOR
using AshAndIron.QuantumSim.Driver;
using AshAndIron.QuantumSpike.Editor;
using Quantum;
#endif

public static partial class FirstMatchFixtureVerifier
{
    // The HERO SKILLS page fits a phone, offers the approved choices, keeps to the budget, and saves per hero.
    static void VerifyHeroKitPicker(System.Text.StringBuilder keys)
    {
        var saved = new Dictionary<string, string>();
        for (int hero = 1; hero <= 10; hero++)
        {
            var key = "AshAndIron.RoomHeroKit." + hero;
            if (PlayerPrefs.HasKey(key)) saved[key] = PlayerPrefs.GetString(key);
            PlayerPrefs.DeleteKey(key);
        }
        try { HeroKitPickerChecks(); }
        finally
        {
            for (int hero = 1; hero <= 10; hero++) PlayerPrefs.DeleteKey("AshAndIron.RoomHeroKit." + hero);
            foreach (var kv in saved) PlayerPrefs.SetString(kv.Key, kv.Value);
            PlayerPrefs.Save();
        }
        keys.Append(" hero_kit_picker=1");
    }

    static void HeroKitPickerChecks()
    {
        const string K = "hero_kit_picker: ";
        foreach (var c in new[] { new[] { 320, 568 }, new[] { 360, 640 }, new[] { 412, 915 }, new[] { 640, 360 }, new[] { 568, 320 } })
        {
            var h = FirstMatchHud.Compute(c[0], c[1], new Rect(0, 0, c[0], c[1])); var tag = K + c[0] + "x" + c[1] + " ";
            foreach (int n in new[] { 3, 4, 5 })
            {
                var l = FirstMatchKitScreen.Compute(h, n);
                var buttons = new List<Rect>(l.Rows) { l.Standard, l.Back };
                foreach (var r in buttons) True(r.height * h.Scale >= 47.9f && r.width * h.Scale >= 47.9f, tag + "48 css to tap, " + n);
                var all = new List<Rect>(buttons) { l.Title, l.Points, l.Signature, l.Note };
                for (int i = 0; i < all.Count; i++)
                {
                    True(all[i].x >= l.Panel.x && all[i].xMax <= l.Panel.xMax + .1f && all[i].y >= l.Panel.y && all[i].yMax <= l.Panel.yMax + .1f, tag + "inside the panel " + i + ", " + n);
                    for (int j = i + 1; j < all.Count; j++) True(!all[i].Overlaps(all[j]), tag + "no overlap " + i + "," + j + ", " + n);
                }
                True(l.Panel.y >= 0 && l.Panel.yMax <= h.Height + .1f && l.Panel.x >= 0 && l.Panel.xMax <= h.Width, tag + "the page fits, " + n);
            }
            var p = FirstMatchSetupScreen.ComputeHero(h);
            for (int i = 0; i < 3; i++)
                True(p.Skills[i].width * h.Scale >= 47.9f && p.Skills[i].height * h.Scale >= 44f && p.Rows[i].xMax >= p.Skills[i].xMax - .1f && p.Rows[i].width > 2 * p.Skills[i].width, tag + "the HERO SKILLS button");
        }

        var offered = new Dictionary<string, string> { { H + "0", "20,21,22,23" }, { H + "1", "26,27,28,29" }, { O + "0", "30,32,34" }, { O + "1", "35,36,37,38,39" } };
        foreach (var race in FirstMatchRaces.AllRaceIds)
            for (int pick = 0; pick < 2; pick++)
                Equal(offered.TryGetValue(race + pick, out var ids) ? ids : "", string.Join(",", FirstMatchKitScreen.Choices(race, pick)), K + "offers " + race + " " + pick);
        Equal("Blood Rush, Thick Hide, Hurled Axe", FirstMatchKitScreen.Names(FirstMatchKitScreen.Standard(O, 0)), K + "the Warchief keeps its Standard kit");

        // Budget.
        True(FirstMatchKitScreen.Picked(O, 1).Length == 0 && FirstMatchKitScreen.PointsLeft(new int[0]) == 3, K + "Standard at first");
        foreach (int id in new[] { 39, 35, 37 }) True(FirstMatchKitScreen.Toggle(O, 1, id), K + "picks " + id);
        Equal("35,37,39", string.Join(",", FirstMatchKitScreen.Picked(O, 1)), K + "kept in order");
        Equal(0, FirstMatchKitScreen.PointsLeft(FirstMatchKitScreen.Picked(O, 1)), K + "no points left");
        Equal(FirstMatchKitScreen.NoPoints, FirstMatchKitScreen.Why(O, 1, 38), K + "says why");
        True(!FirstMatchKitScreen.Toggle(O, 1, 38) && FirstMatchKitScreen.Picked(O, 1).Length == 3, K + "a fourth is refused");
        True(!FirstMatchKitScreen.Toggle(H, 0, 24) && !FirstMatchKitScreen.Toggle(O, 0, 31), K + "unapproved pool skills are not taken");
        True(FirstMatchKitScreen.Toggle(O, 1, 37) && FirstMatchKitScreen.Why(O, 1, 38) == "", K + "dropping one frees its point");

        // Saved per hero. A compatible save keeps its picks and a corrupt save falls back to Standard.
        var code = RoomHeroKitStore.ReadCode(O, 1);
        True(code.Length > 0 && FirstMatchKitScreen.Picked(H, 1).Length == 0, K + "saved for that hero only");
        foreach (var bad in new[] { "damaged", "0" + code.Substring(1), code.Substring(0, code.Length - 2) })
        {
            PlayerPrefs.SetString("AshAndIron.RoomHeroKit.4", bad);
            True(FirstMatchKitScreen.Picked(O, 1).Length == 0 && FirstMatchKitScreen.Saved(O, 1) == null, K + "a bad save is Standard");
        }
        PlayerPrefs.SetString("AshAndIron.RoomHeroKit.4", "1" + code.Substring(1));
        Equal("35,39", string.Join(",", FirstMatchKitScreen.Picked(O, 1)), K + "previous save keeps both picks");
        Equal(code, RoomHeroKitStore.ReadCode(O, 1), K + "previous save offers the current wire version");
        True(FirstMatchKitScreen.UseStandard(O, 1) && RoomHeroKitStore.ReadCode(O, 1) == "", K + "one tap back to Standard");
        True(FirstMatchKitScreen.Toggle(H, 0, 22) && FirstMatchKitScreen.Toggle(H, 0, 22) && RoomHeroKitStore.ReadCode(H, 0) == "", K + "the last pick dropped is Standard");

        // The pages.
        var f = MakeFlow(new MemorySetupStore(), false); f.Show();
        True(!f.OpenKit(0, 1f), K + "only from the hero page");
        f.Choice.playerRace = FirstMatchRaces.Dwarf; True(f.OpenHero(10f) && !f.OpenKit(0, 11f), K + "no page without choices");
        f.Choice.playerRace = H; True(f.OpenKit(1, 12f) && f.KitVisible, K + "opens");
        True(f.ToggleKit(29, 13f) && FirstMatchKitScreen.Picked(H, 1).Length == 1 && f.StandardKit(14f) && FirstMatchKitScreen.Picked(H, 1).Length == 0, K + "picks and returns");
        True(f.Back(15f) && !f.KitVisible && f.HeroVisible && f.Back(16f) && !f.HeroVisible, K + "BACK closes one page at a time");
        Equal(FirstMatchFlow.PickForMe, f.HeroChoice(H), K + "the page does not change the chosen hero");

        // No choice: the start is the same, byte for byte. A choice: the player's hero only, and the save keeps it.
        var settings = FirstMatchSettings.Defaults(); settings.heroes = new[] { 1, 0 };
        MatchSetup Fresh() => new MatchSetup { playerRace = H, opponentRace = O };
        var plain = FirstMatchSetup.Start(Fresh(), settings, out _);
        var setup = Fresh(); f.ApplySavedKit(setup, settings);
        True(setup.loadout0 == null && setup.loadout1 == null, K + "no choice, no override");
        Equal(MatchSaveStore.Text(plain), MatchSaveStore.Text(FirstMatchSetup.Start(setup, settings, out _)), K + "the unchanged start");
        True(FirstMatchKitScreen.Toggle(H, 1, 29), K + "picks Marked Quarry");
        f.ApplySavedKit(setup, settings);
        var custom = FirstMatchSetup.Start(setup, settings, out _);
        Equal("29", string.Join(",", KitOf(custom, 0)), K + "the match starts with the pick");
        Equal(string.Join(",", KitOf(plain, 1)), string.Join(",", KitOf(custom, 1)), K + "the computer keeps its kit");
        var text = MatchSaveStore.Text(custom);
        True(FirstMatchKitScreen.UseStandard(H, 1), K + "the choice changes later");
        Equal("29", string.Join(",", KitOf(MatchSaveStore.Parse(text), 0)), K + "a saved match keeps its kit");
        f.ApplySavedKit(setup, settings);
        True(setup.loadout0 == null, K + "a new match reads the choice again");

        VerifyStandardSkillChoices(f, settings);
    }

    // Every hero: all offered skills pass from the picker to an offline start and an online room.
    static void VerifyStandardSkillChoices(FirstMatchFlow f, MatchSettings settings)
    {
        const string K = "hero_kit_picker: ";
        foreach (var definition in FirstMatchKits.Table.Heroes)
        {
            var race = definition.Race;
            int pick = definition.Role == (int)Role.Pathfinder ? 1 : 0;
            int outsider = definition.Id == 1 ? FirstMatchKits.FirePot : FirstMatchKits.RallyingHorn;
            int[] choices = FirstMatchKitScreen.Choices(race, pick);
            foreach (int id in FirstMatchKitScreen.Standard(race, pick))
                True(Array.IndexOf(choices, id) >= 0, K + "offers Standard skill " + id + " for " + definition.Id);
            var room = new RoomSetup { Map = "ashford-original", Race0 = race, Race1 = race == H ? O : H };
            settings.heroes = new[] { pick, 0 };
            True(!FirstMatchKitScreen.Toggle(race, pick, outsider), K + "reject another hero's skill " + definition.Id);
            var wrong = FirstMatchKitScreen.Loadout(definition.Id, definition.Signature, new[] { outsider });
            True(!RoomHeroKits.TryEncode(definition.Id, wrong, out _, out var reason) && reason == "not_in_pool", K + "room rejects outsider " + definition.Id);
            var rejected = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = race, opponentRace = room.Race1, loadout0 = wrong }, settings);
            Equal(FirstMatchKits.CastNoSkill, KitDo(rejected, 0, MatchCommandKind.LearnSkill, 0, outsider), K + "offline refuses outsider " + definition.Id);
            True(RoomKitStart.TryRead(RoomKitStart.Offer(pick, "") + "|0:", room, RoomHeroKits.TryDecode, out var standardRoom, out _), K + "read Standard room");
#if UNITY_EDITOR
            var wrongConfig = QuantumMatchDriver.RoomConfig(room, standardRoom);
            wrongConfig.WorldLoadout0 = FirstMatchKitScreen.Packed(wrong);
            QuantumKitCheck(wrongConfig, pick, 0, outsider);
#endif

            var pictures = new HashSet<string>();
            foreach (int id in choices)
            {
                var icon = FirstMatchRuntime.SkillIcon(id);
                True(pictures.Add(icon) && FirstMatchHudIcons.Get(icon) != null, K + "a picture of its own " + id);
                True(FirstMatchSkills.Line(id).Length > FirstMatchSkills.Name(id).Length + 5 && FirstMatchSkills.Short(id).Length <= 10, K + "words " + id);
                True(FirstMatchKitScreen.Toggle(race, pick, id), K + "choose " + id);
                Equal(id.ToString(), string.Join(",", FirstMatchKitScreen.Picked(race, pick)), K + "read saved pick " + id);
                var codeForRoom = RoomHeroKitStore.ReadCode(race, pick);
                var offer = RoomKitStart.Offer(pick, codeForRoom);
                True(RoomKitStart.TryRead(offer + "|0:", room, RoomHeroKits.TryDecode, out var agreed, out _), K + "room agrees to " + id);
#if UNITY_EDITOR
                QuantumKitCheck(QuantumMatchDriver.RoomConfig(room, agreed), pick, definition.Id, id);
#endif

                var start = new MatchSetup { playerRace = race, opponentRace = room.Race1 };
                f.ApplySavedKit(start, settings);
                var s = FirstMatchSetup.Start(start, settings, out _);
                Equal(id.ToString(), string.Join(",", KitOf(s, 0)), K + "offline starts with " + id);
                Equal(id.ToString(), string.Join(",", KitOf(MatchSaveStore.Parse(MatchSaveStore.Text(s)), 0)), K + "offline save keeps " + id);
                var unit = FirstMatchHeroes.LivingHero(s, 0);
                unit.x = 18; unit.y = 8; s.heroes.xp[pick] = FirstMatchHeroes.XpFor(2);
                Equal("", KitDo(s, 0, MatchCommandKind.LearnSkill, 0, id), K + "learn " + id);
                var buttons = new FirstMatchSkills.Button[FirstMatchKits.Slots];
                Equal(1, FirstMatchSkills.Buttons(s, unit, buttons), K + "one button " + id);
                if (FirstMatchKits.Table.Skill(id).Kind == SkillKinds.Passive)
                {
                    Equal(FirstMatchSkills.Face.Passive, buttons[0].Face, K + "passive " + id);
                    Equal(FirstMatchKits.CastPassive, SkillCastAt(s, unit, id, unit.x, unit.y), K + "never needs casting " + id);
                }
                else
                {
                    Equal(FirstMatchSkills.Face.Ready, buttons[0].Face, K + "ready " + id);
                    var foe = SkillFoe(s, 1, id == FirstMatchKits.RaidersMark ? Role.Worker : Role.Blade, unit.x + 2, unit.y);
                    var aim = FirstMatchSkills.AimOf(id);
                    int x = aim == FirstMatchSkills.Aim.None ? unit.x : foe.x, y = foe.y;
                    Equal("", FirstMatchSkills.Snap(s, unit, id, x, y, out int ax, out int ay, out int target), K + "aim " + id);
                    if (aim == FirstMatchSkills.Aim.Enemy) Equal(foe.id, target, K + "takes the enemy " + id);
                    if (aim == FirstMatchSkills.Aim.None) { ax = unit.x; ay = unit.y; }
                    Equal("", SkillCastAt(s, unit, id, ax, ay), K + "cast " + id);
                    True(FirstMatchKits.CooldownLeft(s, 0, id) > 0, K + "cooling " + id);
                }
                True(FirstMatchKitScreen.UseStandard(race, pick), K + "reset to Standard " + id);
            }
        }
        // Shoulder Charge and Raider's Mark also take a building, as the rules do; the Mark takes no soldier.
        foreach (var row in new[] { new[] { 1, 22 }, new[] { 4, 38 } })
        {
            var s = SkillMatch(0, row[0], new[] { row[1] }, out var unit);
            var hall = s.buildings.Find(b => b.team == 1 && b.hp > 0);
            if (hall == null) hall = s.units.Find(b => b.team == 1 && FirstMatchRaces.IsHeadquarters(b.kind));
            unit.x = hall.x - 3; unit.y = hall.y; FirstMatchTerrain.RecomputeFog(s);
            Equal("", FirstMatchSkills.Snap(s, unit, row[1], hall.x, hall.y, out int ax, out int ay, out int target), K + "aims at a building " + row[1]);
            Equal(hall.id, target, K + "the building " + row[1]);
            if (row[1] == 38) Equal("", SkillCastAt(s, unit, 38, ax, ay), K + "marks the building");
        }
        {
            var s = SkillMatch(0, 4, new[] { 38 }, out var unit); var soldier = SkillFoe(s, 1, Role.Blade, unit.x + 2, unit.y);
            Equal(FirstMatchSkills.NoMarkNotice, FirstMatchSkills.Snap(s, unit, 38, soldier.x, soldier.y, out _, out _, out _), K + "the Mark takes no soldier");
        }
    }

#if UNITY_EDITOR
    static unsafe void QuantumKitCheck(RuntimeConfig config, int pick, int hero, int skill)
    {
        using var emulator = WorldParity.Make(new SimScript(), config);
        var frame = emulator.Frame;
        var loaded = new int[2];
        var skills = new int[6];
        WorldSim.ReadKits(frame, loaded, new int[2], skills, new int[6], new int[6], new int[6], new int[8]);
        Equal(hero, loaded[0], "hero_kit_picker: Quantum kit hero for " + skill);
        Equal(hero == 0 ? 0 : skill, skills[0], "hero_kit_picker: Quantum kit skill " + skill);
        frame.Global->WHeroXp[pick] = FirstMatchHeroes.XpFor(2);
        Equal(hero == 0 ? "no_skill" : "", WorldSim.LearnSkill(frame, 0, skill), "hero_kit_picker: Quantum learn " + skill);
    }
#endif
}

using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-301g hero_kit_picker: the HERO SKILLS page fits a phone, offers approved skills only, keeps to the budget, saves per hero (a damaged or
    // old save is the Standard kit), leaves a match without a choice as it was, and every skill it offers works from its button in a match.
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
            foreach (int n in new[] { 1, 3, 4 })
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

        // Approved choices only; the others have no button.
        var offered = new Dictionary<string, string> { { H + "0", "22" }, { H + "1", "27,28,29" }, { O + "0", "" }, { O + "1", "35,37,38,39" } };
        foreach (var race in FirstMatchRaces.AllRaceIds)
            for (int pick = 0; pick < 2; pick++)
                Equal(offered.TryGetValue(race + pick, out var ids) ? ids : "", string.Join(",", FirstMatchKitScreen.Choices(race, pick)), K + "offers " + race + " " + pick);
        Equal("", FirstMatchKitScreen.KitNote(FirstMatchRaces.Dwarf, 0), K + "signature only says no kit");
        Equal(" Kit: Blood Rush, Thick Hide, Hurled Axe.", FirstMatchKitScreen.KitNote(O, 0), K + "the Warchief shows its Standard kit");

        // Budget.
        True(FirstMatchKitScreen.Picked(O, 1).Length == 0 && FirstMatchKitScreen.PointsLeft(new int[0]) == 3, K + "Standard at first");
        foreach (int id in new[] { 39, 35, 37 }) True(FirstMatchKitScreen.Toggle(O, 1, id), K + "picks " + id);
        Equal("35,37,39", string.Join(",", FirstMatchKitScreen.Picked(O, 1)), K + "kept in order");
        Equal(0, FirstMatchKitScreen.PointsLeft(FirstMatchKitScreen.Picked(O, 1)), K + "no points left");
        Equal(FirstMatchKitScreen.NoPoints, FirstMatchKitScreen.Why(O, 1, 38), K + "says why");
        True(!FirstMatchKitScreen.Toggle(O, 1, 38) && FirstMatchKitScreen.Picked(O, 1).Length == 3, K + "a fourth is refused");
        True(!FirstMatchKitScreen.Toggle(O, 1, 36) && !FirstMatchKitScreen.Toggle(H, 0, 20) && !FirstMatchKitScreen.Toggle(O, 0, 30), K + "unapproved skills are not taken");
        True(FirstMatchKitScreen.Toggle(O, 1, 37) && FirstMatchKitScreen.Why(O, 1, 38) == "", K + "dropping one frees its point");

        // Saved per hero; a damaged or old save is Standard; dropping the last pick or one tap returns to it.
        var code = RoomHeroKitStore.ReadCode(O, 1);
        True(code.Length > 0 && FirstMatchKitScreen.Picked(H, 1).Length == 0, K + "saved for that hero only");
        foreach (var bad in new[] { "damaged", "0" + code.Substring(1), code.Substring(0, code.Length - 2) })
        {
            PlayerPrefs.SetString("AshAndIron.RoomHeroKit.4", bad);
            True(FirstMatchKitScreen.Picked(O, 1).Length == 0 && FirstMatchKitScreen.Saved(O, 1) == null, K + "a bad save is Standard");
        }
        PlayerPrefs.SetString("AshAndIron.RoomHeroKit.4", code);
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

        // Every offered skill: a picture of its own, words, and it is learned, aimed and cast through its button.
        var pictures = new List<string>();
        foreach (var row in new[] { new[] { 1, 22 }, new[] { 2, 27 }, new[] { 2, 28 }, new[] { 2, 29 }, new[] { 4, 35 }, new[] { 4, 37 }, new[] { 4, 38 }, new[] { 4, 39 } })
        {
            int hero = row[0], id = row[1];
            var icon = FirstMatchRuntime.SkillIcon(id);
            True(!pictures.Contains(icon) && FirstMatchHudIcons.Get(icon) != null, K + "a picture of its own " + id); pictures.Add(icon);
            True(FirstMatchSkills.Line(id).Length > FirstMatchSkills.Name(id).Length + 5 && FirstMatchSkills.Short(id).Length <= 10, K + "words " + id);
            var s = SkillMatch(0, hero, new[] { id }, out var unit);
            var buttons = new FirstMatchSkills.Button[FirstMatchKits.Slots];
            Equal(1, FirstMatchSkills.Buttons(s, unit, buttons), K + "one button " + id);
            Equal(FirstMatchSkills.Face.Ready, buttons[0].Face, K + "ready " + id);
            var foe = SkillFoe(s, 1, id == 38 ? Role.Worker : Role.Blade, unit.x + 2, unit.y);
            int x = foe.x, y = foe.y;
            if (FirstMatchSkills.AimOf(id) == FirstMatchSkills.Aim.None) { x = unit.x; y = unit.y; }
            Equal("", FirstMatchSkills.Snap(s, unit, id, x, y, out int ax, out int ay, out int target), K + "aim " + id);
            if (FirstMatchSkills.AimOf(id) == FirstMatchSkills.Aim.Enemy) Equal(foe.id, target, K + "takes the enemy " + id);
            if (FirstMatchSkills.AimOf(id) == FirstMatchSkills.Aim.None) { ax = unit.x; ay = unit.y; }
            Equal("", SkillCastAt(s, unit, id, ax, ay), K + "cast " + id);
            True(FirstMatchKits.CooldownLeft(s, 0, id) > 0, K + "cooling " + id);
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
}

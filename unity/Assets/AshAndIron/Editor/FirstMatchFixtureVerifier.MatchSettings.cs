using System;
using System.IO;
using System.Reflection;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyMatchSettings()
    {
        var store = new MemorySetupStore();
        var fresh = new FirstMatchFlow(store, new FakeProbe(), () => { }, () => { }, () => null);
        Equal(FirstMatchSettings.AshfordOriginal, fresh.MapId, "AI-428: a fresh menu selects Ashford Classic");
        foreach (var map in FirstMatchSetup.Maps)
        {
            True(fresh.SelectMap(map), "select " + map);
            var baseline = map == FirstMatchSettings.FirstLand ? FirstMatchSettings.Defaults() : FirstMatchSettings.SkirmishDefaults();
            baseline.map = map;
            Equal(SettingsJson(baseline), SettingsJson(fresh.StartSettings), "unchanged start settings on " + map);
            True(!fresh.SettingsCustom, "standard settings on " + map);
        }

        var path = Path.Combine(Path.GetTempPath(), "ai428-" + Guid.NewGuid().ToString("N"), "first-match.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        try
        {
            MatchState current = null;
            FirstMatchFlow flow = null;
            flow = new FirstMatchFlow(store, new FileSaveProbe(path),
                () => current = FirstMatchSetup.Start(flow.Choice, flow.StartSettings, out _),
                () => { True(MatchSaveStore.TryLoad(path, out current, out _), "resume reads the save"); },
                () => current);
            True(flow.SelectMap(FirstMatchSettings.AshfordOriginal) && flow.OpenSettings(1f), "open Ashford settings");
            Equal("cap=500 start=300,180,120", FirstMatchFlow.Describe(flow.Form.Draft), "Ashford screen shows Ashford defaults");
            flow.Form.Step(MatchSettingsForm.Gold, -1, 300);
            flow.Form.Step(MatchSettingsForm.Cap, -1, 100);
            flow.Form.Tap(MatchSettingsForm.Stock, 1, 2f);
            flow.Form.Tap(MatchSettingsForm.Workers, 1, 2f);
            True(flow.SaveSettings(3f) && flow.Play(4f), "save and start edited Ashford");
            Equal("0,180,120,0,180,120", string.Join(",", current.bank), "both Ashford seats start with the edited bank");
            Equal(400, FirstMatchSettings.Cap(current), "Ashford uses the edited cap");
            Equal(500, FirstMatchDeposits.Stock(current, 0), "Ashford uses the edited deposit stock");
            Equal(1, FirstMatchDeposits.Limit(current, 2), "Ashford uses the edited workers per deposit");

            var reloaded = new FirstMatchFlow(store, new FakeProbe(), () => { }, () => { }, () => null);
            True(reloaded.SelectMap(FirstMatchSettings.FirstLand) && reloaded.OpenSettings(5f), "reopen saved edits on First Land");
            Equal("cap=400 start=0,110,60", FirstMatchFlow.Describe(reloaded.Form.Draft), "untouched bank rows follow First Land");
            True(reloaded.SelectMap(FirstMatchSettings.AshfordOriginal), "change map with the form open");
            Equal("cap=400 start=0,180,120", FirstMatchFlow.Describe(reloaded.Form.Draft), "an open form follows Ashford");

            MatchSaveStore.Save(path, current);
            var saved = JsonUtility.ToJson(current);
            flow.Show();
            True(flow.OpenSettings(6f) && flow.ResetSettings(7f), "reset Ashford");
            Equal("cap=500 start=300,180,120", FirstMatchFlow.Describe(flow.Form.Draft), "reset shows Ashford defaults");
            True(flow.SaveSettings(8f) && !flow.SettingsCustom, "save the reset");
            current = null;
            True(flow.Resume(9f), "resume after resetting preferences");
            Equal(saved, JsonUtility.ToJson(current), "resume leaves the saved match intact");
            current.outcome = "Victory";
            True(flow.PlayAgain(10f), "replay the ended Ashford match");
            Equal("0,180,120,0,180,120", string.Join(",", current.bank), "play again uses the ended match's bank");
            Equal(400, FirstMatchSettings.Cap(current), "play again uses the ended match's cap");
            Equal("cap=500 start=300,180,120", FirstMatchFlow.Describe(flow.StartSettings), "the menu still uses the reset preference");
        }
        finally { Directory.Delete(Path.GetDirectoryName(path), true); }

        store.Set(FirstMatchSetup.SettingsKey, SettingsJson(FirstMatchSettings.Defaults()));
        var migrated = new FirstMatchFlow(store, new FakeProbe(), () => { }, () => { }, () => null);
        True(!migrated.SettingsCustom && migrated.ToastText == "", "a legacy First Land default block is unedited");
        Equal("cap=500 start=300,180,120", FirstMatchFlow.Describe(migrated.StartSettings), "legacy default block uses Ashford defaults");
        store.Set(FirstMatchSetup.SettingsKey, SettingsJson(Custom(400, 0, 110, 60)));
        migrated = new FirstMatchFlow(store, new FakeProbe(), () => { }, () => { }, () => null);
        Equal("cap=400 start=0,180,120", FirstMatchFlow.Describe(migrated.StartSettings), "legacy changed rows keep their values");

        True(migrated.OpenSettings(1f), "open a legacy edit on Ashford");
        migrated.Form.Step(MatchSettingsForm.Gold, 1, 300);
        True(migrated.SaveSettings(2f) && migrated.SelectMap(FirstMatchSettings.FirstLand), "save gold at Ashford's default and change map");
        Equal("cap=400 start=300,110,60", FirstMatchFlow.Describe(migrated.StartSettings), "an edited value stays explicit even when it matches the former map's default");

        var room = new RoomSetup { Map = FirstMatchSettings.AshfordOriginal, Cap = 400, Gold = 0, Wood = 0, Stone = 0 };
        True(RoomSetup.TryParse(room.Encode(), out var guest, out _), "the existing room payload carries the host's bank and cap");
        var driver = typeof(AshAndIron.QuantumSim.Driver.RoomMatchView).Assembly.GetType("AshAndIron.QuantumSim.Driver.QuantumMatchDriver");
        var roomConfig = driver.GetMethod("RoomConfig", BindingFlags.Static | BindingFlags.NonPublic);
        foreach (var setup in new[] { room, guest })
        {
            var config = roomConfig.Invoke(null, new object[] { setup });
            var type = config.GetType();
            Equal(400, (int)type.GetField("WorldPopulationCap").GetValue(config), "Quantum receives the host's cap");
            Equal("0,0,0", string.Join(",", (int[])type.GetField("WorldStarting").GetValue(config)), "Quantum receives the full zero bank");
        }
    }
}

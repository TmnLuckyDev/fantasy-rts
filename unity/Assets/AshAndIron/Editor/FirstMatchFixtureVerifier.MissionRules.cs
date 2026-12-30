using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    // AI-527 / AI-528: two missions in a row. The first teaches the hero one skill; the second starts with it again, holds what
    // it has not opened closed and opens more in the middle.
    static void VerifyMissionRules(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        const string Aldren = "Aldren the Warden", Footman = "Footman", Peasant = "Peasant", Hall = "Town Hall", Range = "Archery Range", Archer = "Archer";
        var one = new MissionDef
        {
            id = "rules-1", map = FirstMatchMaps.Practice, heroLimit = new[] { 2, 0 }, skills = new[] { "shoulder-charge" },
            buildings = new string[0], units = new string[0], research = new string[0],
            place = new[] { Put(0, Aldren, 6, 11), Put(1, "Grunt", 24, 11, "last") },
            triggers = new[] { On(Dead("last"), Win()) }
        };
        var two = new MissionDef
        {
            id = "rules-2", map = FirstMatchMaps.Practice, hall0 = 1, hallLimit = 1, bank0 = new[] { 2000, 2000, 2000 },
            heroLevel = new[] { 2, 1 }, heroLimit = new[] { 3, 0 },
            skills = new[] { "rallying-horn", "brace", "shoulder-charge", "banner-plant" }, defaultKit = new[] { "rallying-horn", "brace", "banner-plant" },
            buildings = new[] { "Barracks", "Farm" }, units = new[] { Peasant, Footman }, research = new string[0],
            place = new[] { Put(0, Hall, 7, 11), Put(0, Aldren, 12, 9), Put(0, Peasant, 9, 13), Put(0, "Barracks", 12, 15), Put(0, "Blacksmith", 15, 15),
                Put(0, "Wall", 12, 5), Put(1, "Grunt", 30, 17, "camp") },
            triggers = new[] { On(Time(2 * Second), Open(Range), Open(Archer), Open(HallId(2)), Open(FirstMatchProgression.Weapons), Open(FirstMatchMissions.WallUpgrades)),
                On(Dead("camp"), Win()) }
        };
        var list = new List<MissionDef> { one, two };
        var before = FirstMatchMissions.Extra;
        FirstMatchMissions.Extra = id => list.Find(d => d.id == id);
        int tiles = FirstMatchSheet.Tiles;
        try
        {
            foreach (var d in list) Equal("", FirstMatchMissions.Check(d), "mission data " + d.id);
            var record = new CampaignRecord();
            var s = FirstMatchCampaign.Start(record, one.id, list);
            var hero = MissionHero(s);
            Equal(1, FirstMatchKits.HeroOfSeat(s, 0).Id, "the mission hero has a kit");
            True(FirstMatchKits.SlotOf(s, 0, FirstMatchKits.ShoulderCharge) == 0 && !FirstMatchKits.Learned(s, 0, FirstMatchKits.ShoulderCharge) && FirstMatchKits.Points(s, 0) == 0, "level 1: the skill waits for level 2");
            Equal("", FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _), "War Cry from the start");
            var victim = MissionTaggedUnits(s, "last")[0]; victim.x = hero.x; victim.y = hero.y;
            FirstMatchHeroes.OnKill(s, 0, victim); FirstMatchHeroes.OnKill(s, 0, victim); FirstMatchHeroes.OnKill(s, 0, victim);
            Equal("", FirstMatchKits.TryLearn(s, 0, FirstMatchKits.ShoulderCharge, out _), "learned at level 2");
            MissionKill(s, "last"); MissionSteps(s, 2);
            True(FirstMatchCampaign.Record(record, s, list) > 0, "the first mission is won");

            s = FirstMatchCampaign.Start(record, two.id, list);
            Equal("20,21,23", string.Join(",", FirstMatchMissions.Kit(two.id)), "more open than slots: the mission's default");
            Equal("20,21,22,23", string.Join(",", FirstMatchMissions.KitChoices(two.id)), "the choices of the start page");
            True(!FirstMatchKits.Learned(s, 0, FirstMatchKits.ShoulderCharge) && FirstMatchKits.Points(s, 0) == 1, "a learned skill left out frees its point");
            s = FirstMatchCampaign.Start(record, two.id, list, new[] { FirstMatchKits.ShoulderCharge, FirstMatchKits.Brace });
            True(FirstMatchKits.Learned(s, 0, FirstMatchKits.ShoulderCharge) && FirstMatchKits.Points(s, 0) == 0, "picked: the learned skill is back");

            int peasant = s.units.Find(u => u.team == 0 && u.kind == Peasant).id, hall = FirstMatchScout.Hall(s, 0).id;
            int barracks = s.buildings.Find(b => b.kind == "Barracks").id, smithy = s.buildings.Find(b => b.kind == "Blacksmith").id, wall = s.buildings.Find(b => b.kind == "Wall").id;
            const string No = FirstMatchMissions.LockedNotice;
            ulong hash = MatchHash.Compute(s);
            Equal(No, FirstMatchSimulation.TryBuild(s, 0, peasant, Range, 10, 16, out var why), "build");
            Equal(FirstMatchMissions.Locked, why, "reason code");
            Equal(No, FirstMatchWalls.TryBuildWall(s, 0, peasant, 10, 16, out _), "wall line");
            Equal(No, FirstMatchTroops.Train(s, 0, barracks, "Pikeman", out _), "train");
            Equal(No, FirstMatchScout.Train(s, 0), "scout");
            Equal(No, FirstMatchKeepTraining.Set(s, 0, "Pikeman", true, out _), "keep training");
            Equal(No, FirstMatchProgression.UpgradeHall(s, 0, out _), "hall upgrade");
            Equal(No, FirstMatchProgression.StartResearch(s, 0, smithy, FirstMatchProgression.Weapons, out _), "research");
            Equal(No, FirstMatchWalls.StartUpgrade(s, 0, wall, out _), "wall upgrade");
            Equal(hash, MatchHash.Compute(s), "a refusal changes nothing");
            True(FirstMatchMissions.BuildOpen(s, 1, Range) && FirstMatchMissions.TrainOpen(s, 1, "Spearman"), "the other seat is not limited");

            Equal("Barracks,Farm,Archery Range", string.Join(",", FirstMatchSheet.ShownKinds(s)), "open buildings and the next one");
            Equal(No, FirstMatchSheet.TileReason(s, Range), "its reason");
            var rows = FirstMatchRecruit.Rows(s, p => new string[0]);
            Equal("Footman,Archer,Peasant", string.Join(",", rows.ConvertAll(r => r.kind)), "recruit rows");
            True(rows[1].locked.Length > 0 && rows[1].producers.Count == 0, "the next unit is closed");
            CommandCard Card(int site) => FirstMatchCommandCard.Compute(s, new CardContext { Site = site, Selection = new List<int>() });
            var card = Card(barracks);
            True(card.Has("TRAIN FOOTMAN") && !card.Has("TRAIN PIKEMAN"), "barracks card: " + card.SlotList());
            var atHall = FirstMatchCommandCard.Compute(s, new CardContext { Selection = new List<int> { hall } });
            True(!atHall.Has(FirstMatchCommandCard.Upgrade) && !atHall.Has(FirstMatchCommandCard.TrainScout), "hall card: " + atHall.SlotList());
            True(!Card(smithy).Has(FirstMatchCommandCard.Research) && !Card(wall).Has(FirstMatchCommandCard.UpgradeOne), "no research or upgrade button");

            Equal("", FirstMatchTroops.Train(s, 0, barracks, Footman, out _), "an open unit trains");
            Equal("", FirstMatchKeepTraining.Set(s, 0, Footman, true, out _), "and keeps training");
            Equal("", FirstMatchSimulation.TryBuild(s, 0, peasant, "Farm", 10, 16, out _), "an open building");

            MissionSteps(s, 2 * Second);
            Equal("New: Archery Range, Archer, Town Hall level 2, Weapons research, wall and tower upgrades.", FirstMatchMissions.OpenedNotice(s, 0), "the quiet notice");
            Equal("Barracks,Farm,Archery Range", string.Join(",", FirstMatchSheet.ShownKinds(s)), "opened, nothing more to come");
            Equal(FirstMatchProgression.TierNotice(Range), FirstMatchSheet.TileReason(s, Range), "open at once: only the hall tier is left");
            Equal("Footman,Archer,Peasant", string.Join(",", FirstMatchRecruit.Rows(s, p => new string[0]).ConvertAll(r => r.kind)), "archer row");
            True(FirstMatchProgression.HallUpgrade(s, 0).Reason != No && FirstMatchMissions.HallOpen(s, 0, 2) && !FirstMatchMissions.HallOpen(s, 0, 3), "hall level 2 only");
            Equal("", FirstMatchProgression.StartResearch(s, 0, smithy, FirstMatchProgression.Weapons, out _), "research opened");
            Equal("", FirstMatchWalls.StartUpgrade(s, 0, wall, out _), "upgrades opened");
            Equal("weapons", string.Join(",", FirstMatchSheet.ShownLines(s)), "research rows");

            var loaded = MatchSaveStore.Parse(MatchSaveStore.Text(s));
            True(MatchSaveStore.IsValid(loaded) && !FirstMatchMissions.BuildOpen(loaded, 0, "Guard Tower") && FirstMatchMissions.BuildOpen(loaded, 0, Range), "a save keeps what is open");
            Equal(MatchHash.Compute(s), MatchHash.Compute(loaded), "and the hero's skills");

            // A fallen hero in a base mission is bought back at hall level 1, with its experience and skills.
            two.heroMayReturn = true;
            Equal("", FirstMatchMissions.Check(two), "a base mission may let the hero return");
            s = FirstMatchCampaign.Start(record, two.id, list, new[] { FirstMatchKits.ShoulderCharge });
            var fallen = MissionHero(s); string kind = fallen.kind; int xp = FirstMatchHeroes.Xp(s, 0, kind); hall = FirstMatchScout.Hall(s, 0).id;
            fallen.hp = 0; MissionSteps(s, 2);
            Equal("", s.outcome, "the mission goes on");
            var buy = FirstMatchCommandCard.Compute(s, new CardContext { Selection = new List<int> { hall } });
            True(buy.Has("TRAIN " + Aldren.ToUpperInvariant()) && buy.Has(FirstMatchCommandCard.Cancel), "buy back on the hall card: " + buy.SlotList());
            var heroRow = FirstMatchRecruit.Rows(s, p => new string[0]).Find(r => r.kind == Aldren);
            Equal("", heroRow.locked, "and in the recruit list");
            True(!FirstMatchMissions.TrainOpen(s, 0, "Nera the Pathfinder"), "the campaign chooses the hero");
            int gold = s.bank[0], wood = s.bank[1];
            Equal("", FirstMatchTroops.Train(s, 0, hall, Aldren, out _), "no hall level asked");
            True(s.bank[0] == gold - 460 && s.bank[1] == wood - 80, "the full price");
            for (int i = 0; i < 120 * Second && MissionHero(s) == null; i++) FirstMatchSimulation.Step(s);
            var back = s.units.Find(u => u.team == 0 && u.hp > 0 && u.kind == kind);
            True(back != null && FirstMatchHeroes.Xp(s, 0, kind) == xp && back.hp == FirstMatchRaces.SpawnHp(kind) + FirstMatchHeroes.HpBonus(s, 0, kind) &&
                FirstMatchKits.Learned(s, 0, FirstMatchKits.ShoulderCharge), "back with experience and skills");
            two.heroMayReturn = false;

            var plain = FirstMatchSimulation.NewMatch();
            True(FirstMatchMissions.BuildOpen(plain, 0, Range) && FirstMatchSheet.ShownKinds(plain).Length == FirstMatchSheet.BuildTiles && FirstMatchSheet.ShownLines(plain) == FirstMatchProgression.LineIds, "a normal match is open");
        }
        finally { FirstMatchMissions.Extra = before; FirstMatchSheet.Tiles = tiles; }
        keys.Append(" mission_rules=1");
    }
}

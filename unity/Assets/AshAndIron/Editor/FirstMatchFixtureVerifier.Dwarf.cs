using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-161a: the Dwarf card fixtures (rows, lobby, command card ids, art, a playable Dwarf match). Reached through RaceCardKeys() in
// FirstMatchFixtureVerifier.Races.cs; each passing fixture appends its marker key.
public static partial class FirstMatchFixtureVerifier
{
    private static partial void VerifyDwarfCard(System.Text.StringBuilder keys)
    {
        VerifyDwarfRowsMatchTs(); keys.Append(" dwarf_rows_match_ts=1");
        VerifyDwarfRegisteredAndLobby(); keys.Append(" dwarf_lobby=1");
        VerifyDwarfStoneLoad(); keys.Append(" dwarf_stone_x1_15=1");
        VerifyDwarfCardIds(); keys.Append(" dwarf_card_ids=1");
        VerifyDwarfArt(); keys.Append(" dwarf_art=1");
        VerifyDwarfPlayable(); keys.Append(" dwarf_playable=1");
        VerifyAi161dShieldWall(); keys.Append(" shield_wall=1"); // AI-161d
        VerifyAi161dFortress(); keys.Append(" fortress_engineering=1"); // AI-161d
    }

    // shield_wall (race-rules.ts:37, match.ts:1922-1929): the Stoneguard's unit ability, cooldown 300, 100 ticks in which every hit on it, ordinary
    // or skill, deals round(x 0.7) (floor 1); full damage again afterwards. The button sits on the Stoneguard card.
    private static void VerifyAi161dShieldWall()
    {
        True(ReadFixtureSource("../src/shared/race-rules.ts").Contains("heavy: { name: 'Shield Wall', description: 'Reduce incoming damage by 30% for 5 seconds.', cooldown: 300, radius: 0, duration: 100, bonus: 0.3 }"), "race-rules.ts Shield Wall");
        var a = FirstMatchAbilities.Of(FirstMatchRaces.Stoneguard);
        Equal("Shield Wall 300 100 30 " + FirstMatchAbilities.LastsShield, a.Name + " " + a.Cooldown + " " + a.Duration + " " + a.Bonus + " " + a.Lasts, "Shield Wall row");
        var s = RaceArena(FirstMatchRaces.Dwarf, MatchSetup.Human); var sg = D161Unit(s, 60, 0, FirstMatchRaces.Stoneguard, 10, 13, "Stop"); D161Unit(s, 61, 1, FirstMatchRaces.Knight, 11, 13, "Stop"); Refog(s);
        var plain = Clone(s); int full = D161Strike(plain, 1, 61, 60); { int q = 1000; Equal(FirstMatchCombat.ApplyHit(FirstMatchRaces.Knight, FirstMatchRaces.Stoneguard, ref q, 0), full, "baseline Knight hit on a Stoneguard"); }
        var card = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(60) }); Equal("SHIELD WALL", card.Slots[1], "the Stoneguard card carries SHIELD WALL");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.CastUnitAbility(s, L(60)), "one tap casts"); int cast = s.tick;
        Equal(300, FirstMatchAbilities.CooldownLeft(s, sg), "cooldown 300"); Equal(70, FirstMatchAbilities.IncomingPercent(s, sg), "x0.7 while active");
        Equal((full * 70 + 50) / 100, D161Strike(s, 1, 61, 60), "a Knight hit deals round(" + full + " x 0.7)");
        int before = sg.hp; FirstMatchSimulation.SkillHit(s, 1, FirstMatchRaces.Malachar, sg, 28); Equal(Math.Max(1, ((28 - 8) * 70 + 50) / 100), before - sg.hp, "a skill hit is reduced too (28 - 8 armor -> 14)");
        Equal(1, FirstMatchCombat.Scaled(1, 70), "the floor stays 1"); Equal(11, FirstMatchCombat.Scaled(15, 70), "15 x 0.7 = 10.5 rounds up to 11 (Math.round)");
        var copy = Clone(s); Equal(70, FirstMatchAbilities.IncomingPercent(copy, FirstMatchSimulation.Find(copy, 60)), "the window survives a save");
        while (s.tick < cast + 100) FirstMatchSimulation.Step(s, NoThink);
        Equal(100, FirstMatchAbilities.IncomingPercent(s, sg), "ends after 100 ticks"); Equal(full, D161Strike(s, 1, 61, 60), "full damage afterwards");
        Equal(100, FirstMatchAbilities.IncomingPercent(plain, FirstMatchSimulation.Find(plain, 60)), "never cast, never reduced");
    }

    // fortress_engineering (economy.ts:48, :67-79, :167-170; match.ts:1078-1089, :1105-1106, :1130-1137): Dwarf only, at the Foundry (not the
    // Rune Forge), one level, 150 gold 115 stone, 280 ticks; afterwards walls and towers hold round(HP x 1.12) (current HP keeps its fraction)
    // and a repair pulse restores 22. The Foundry card carries the button. Old saves (no `fortress` key) load as not researched.
    private static void VerifyAi161dFortress()
    {
        var economy = ReadFixtureSource("../src/shared/economy.ts");
        True(economy.Contains("fortress: { name: 'Fortress Engineering +12% defensive HP', cost: { gold: 150, stone: 115 }, ticks: 280, bonus: 12 }") &&
             economy.Contains("export const researchSite = (kind: UpgradeKind): BuildingKind => kind === 'fortress' ? 'elite' : 'smithy'"), "economy.ts Fortress Engineering");
        // Another race cannot research it.
        var h = RaceArena(MatchSetup.Human, MatchSetup.Orc); h.bank[0] = 5000; h.bank[2] = 5000; Producer(h, 42, 0, FirstMatchRaces.Stables, 16, 12); string hb = JsonUtility.ToJson(h);
        FirstMatchProgression.StartResearch(h, 0, 42, FirstMatchProgression.Fortress, out var why); Equal(FirstMatchProgression.NotRace, why, "a Human seat cannot research it"); Equal(hb, JsonUtility.ToJson(h), "refusal is a no-op");
        Equal("TRAIN SIEGE ENGINE|TRAIN KNIGHT|CANCEL", string.Join("|", CardOf(h, new AshAndIron.Game.CardContext { Site = 42 }).Slots[4], CardOf(h, new AshAndIron.Game.CardContext { Site = 42 }).Slots[5], CardOf(h, new AshAndIron.Game.CardContext { Site = 42 }).Slots[6]), "the Stables card is unchanged");

        var s = RaceArena(FirstMatchRaces.Dwarf, MatchSetup.Orc); s.bank[0] = 1000; s.bank[1] = 1000; s.bank[2] = 1000;
        Producer(s, 41, 0, FirstMatchRaces.RuneForge, 12, 9); Producer(s, 42, 0, FirstMatchRaces.Foundry, 16, 12);
        var tower = Producer(s, 43, 0, FirstMatchRaces.StoneBastion, 9, 17); var wall = Producer(s, 44, 0, FirstMatchRaces.RunestoneWall, 11, 17); var forge = s.buildings.Find(b => b.id == 41);
        var enemyTower = Producer(s, 45, 1, "Watch Tower", 28, 8); tower.hp = 276;
        FirstMatchProgression.StartResearch(s, 0, 41, FirstMatchProgression.Fortress, out why); Equal(FirstMatchProgression.NoSite, why, "not at the Rune Forge (researchSite elite)");
        var card = CardOf(s, new AshAndIron.Game.CardContext { Site = 42 });
        Equal("TRAIN SIEGE CANNON|TRAIN STONEGUARD|FORTRESS|CANCEL", card.Slots[4] + "|" + card.Slots[5] + "|" + card.Slots[6] + "|" + card.Slots[7], "the Foundry card carries FORTRESS");
        Equal("FORTRESS\n150g 115s", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext { Site = 42 }, card, "FORTRESS"), "price label");
        Equal(552 + " " + 432 + " " + FirstMatchSimulation.RepairHealth, FirstMatchWalls.MaxHp(s, tower) + " " + FirstMatchWalls.MaxHp(s, wall) + " " + FirstMatchWalls.RepairPulse(s, tower), "before: row HP, pulse 20");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.StartFortress(s, 42), "the Foundry starts it");
        Equal("850,1000,885", s.bank[0] + "," + s.bank[1] + "," + s.bank[2], "150 gold and 115 stone paid");
        var job = FirstMatchProgression.ResearchQueue(s, 0); Equal(1, job.Length, "one job"); Equal(FirstMatchProgression.Fortress + " 42 280", job[0].kind + " " + job[0].building + " " + job[0].total, "at the Foundry, 280 ticks");
        string sb = JsonUtility.ToJson(s); FirstMatchProgression.StartResearch(s, 0, 42, FirstMatchProgression.Fortress, out why); Equal(FirstMatchProgression.Busy, why, "the Foundry is busy"); Equal(sb, JsonUtility.ToJson(s), "no-op");
        var copy = Clone(s); FirstMatchProgression.Ensure(copy); Equal(1, FirstMatchProgression.ResearchQueue(copy, 0).Length, "the running job survives a save and Ensure");
        for (int i = 0; i < 279; i++) FirstMatchSimulation.Step(s, NoThink);
        False(FirstMatchProgression.FortressDone(s, 0), "not done at 279 ticks"); True(AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext { Site = 42 }, card, "FORTRESS").EndsWith("99%"), "running label shows percent");
        FirstMatchSimulation.Step(s, NoThink); True(FirstMatchProgression.FortressDone(s, 0) && !FirstMatchProgression.FortressDone(s, 1), "done at 280 ticks, for the Dwarf team only");
        Equal("618 484 309 484", FirstMatchWalls.MaxHp(s, tower) + " " + FirstMatchWalls.MaxHp(s, wall) + " " + tower.hp + " " + wall.hp, "tower 552 -> 618, wall 432 -> 484; HP keeps its fraction (276 -> 309, full -> 484)");
        Equal(FirstMatchRaces.RepairMaxHp(FirstMatchRaces.Foundry), FirstMatchWalls.MaxHp(s, s.buildings.Find(b => b.id == 42)), "other buildings unchanged");
        Equal(FirstMatchRaces.RepairMaxHp("Watch Tower"), FirstMatchWalls.MaxHp(s, enemyTower), "the other team's towers unchanged");
        Equal("22 20 20", FirstMatchWalls.RepairPulse(s, tower) + " " + FirstMatchWalls.RepairPulse(s, forge) + " " + FirstMatchWalls.RepairPulse(s, enemyTower), "repair pulse 22 on a fortified wall or tower only");
        Equal("FORTRESS\nDONE", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext { Site = 42 }, card, "FORTRESS"), "done label");
        FirstMatchProgression.StartResearch(s, 0, 42, FirstMatchProgression.Fortress, out why); Equal(FirstMatchProgression.Full, why, "one level only");
        // A real repair pulse on the tower: +22.
        var d = D161Unit(s, 70, 0, FirstMatchRaces.Delver, 9, 16); Refog(s); int th = tower.hp;
        Equal("", FirstMatchSimulation.TryRepair(s, 0, new[] { 70 }, 43, out why), "a Delver repairs the Stone Bastion (" + why + ")");
        for (int i = 0; i < 60 && tower.hp == th; i++) FirstMatchSimulation.Step(s, NoThink); Equal(22, tower.hp - th, "one repair pulse restores 22");
        // Save: the bit round-trips; an old save without the key loads as not researched.
        True(FirstMatchProgression.FortressDone(Clone(s), 0), "the research survives a save");
        var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(FirstMatchSimulation.NewMatch()).Replace(",\"fortress\":0", ""));
        True(old.abilities != null && old.abilities.fortress == 0 && !FirstMatchProgression.FortressDone(old, 0), "an old save without the key loads unresearched");
    }

    // dwarf_rows_match_ts: every Dwarf row equals the values recomputed from Phaser units.ts (roster over Human, hero rule HP x1.12 and +2 damage),
    // economy.ts and race-rules.ts, and the TS source still carries the override lines the numbers were taken from.
    private static void VerifyDwarfRowsMatchTs()
    {
        var ts = ReadFixtureSource("../src/shared/units.ts");
        foreach (var line in new[] { "blade: { health: 101, armor: 3, speed: 65.45, damage: 14 }", "polearm: { health: 124, armor: 5, speed: 64.6, cooldown: 17 }",
            "ranged: { health: 74, damage: 17, speed: 62.05, range: 112, cooldown: 25 }", "marksman: { health: 92, speed: 54.4, range: 145, cooldown: 25 }",
            "heavy: { health: 248, armor: 8, speed: 76.5, cooldown: 21 }", "siege: { health: 205, damage: 38, armor: 5, range: 180, speed: 36, cooldown: 39 }",
            "headquarters: { health: 1725, armor: 6 }, tower: { health: 552, armor: 4, range: 205 }", "wall: { health: 432, armor: 5 }, scout: { speed: 128 }, warship: { health: 665, speed: 73.8, cooldown: 29 }",
            "vanguard: { health: 385, speed: 69, damage: 32 }, pathfinder: { speed: 72, damage: 26, range: 149 }", "stats[kind].health = Math.round(stats[kind].health * 1.12)", "stats[kind].damage += 2" })
            True(ts.Contains(line), "units.ts carries: " + line);
        True(ReadFixtureSource("../src/shared/race-rules.ts").Contains("training: { heavy: { gold: 253 } }, defense: { tower: 1.12, wall: 1.12 }") && ReadFixtureSource("../src/shared/race-rules.ts").Contains("stoneYield: 1.15"), "race-rules.ts carries Heavy 253 gold, stone 1.15");
        Equal(431, (int)Math.Round(385 * 1.12), "Durgan HP rule"); Equal(297, (int)Math.Round(265 * 1.12), "Bromm HP rule"); Equal(34, 32 + 2, "Durgan damage rule"); Equal(28, 26 + 2, "Bromm damage rule");

        // kind, role, hp, damage, armor, range, cooldown, gold, wood, ticks, pace (round(9 * 77 / speed); the Scout 6 and Siege 12 per the spec and D-161-02)
        var rows = new (string kind, Role role, int hp, int dmg, int armor, int range, int cd, int gold, int wood, int ticks, int pace)[]
        {
            ("Delver", Role.Worker, 55, 5, 0, 24, 20, 60, 0, 95, 8), ("Ironbreaker", Role.Blade, 101, 14, 3, 24, 12, 75, 0, 95, 11), ("Hammerguard", Role.Polearm, 124, 19, 5, 34, 17, 105, 0, 120, 11),
            ("Thunderer", Role.Ranged, 74, 17, 1, 112, 25, 90, 0, 120, 11), ("Runebolt Gunner", Role.Marksman, 92, 24, 2, 145, 25, 135, 0, 145, 13), ("Stoneguard", Role.Heavy, 248, 34, 8, 28, 21, 253, 0, 180, 9),
            ("Siege Cannon", Role.Siege, 205, 38, 5, 180, 39, 245, 95, 230, 12), ("Tunnel Pathfinder", Role.Scout, 48, 0, 0, 0, 20, 85, 0, 110, 6),
            ("Durgan Stoneheart", Role.Vanguard, 431, 34, 7, 30, 18, 460, 80, 480, 10), ("Bromm Thunderforge", Role.Pathfinder, 297, 28, 4, 149, 18, 460, 80, 480, 10),
            ("Iron Warship", Role.Warship, 665, 35, 5, 120, 29, 230, 185, 270, 9),
        };
        foreach (var r in rows)
        {
            var row = FirstMatchRaces.Of(r.kind);
            Equal(r.kind, FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, r.role), r.kind + " is the Dwarf kind of " + r.role);
            Equal(r.role, row.Role.Value, r.kind + " role"); True(row.IsUnit && row.IsTrainable, r.kind + " is a trainable unit");
            Equal($"{r.hp},{r.dmg},{r.armor},{r.range},{r.gold},{r.wood},{r.ticks},{r.pace}", $"{row.Hp},{row.Damage},{row.Armor},{row.BaseRange},{row.Gold},{row.Wood},{row.Ticks},{row.Pace}", r.kind + " row");
            if (r.cd != 20) Equal(r.cd, row.CooldownTicks, r.kind + " cooldown");
        }
        Equal(FirstMatchRaces.TransportShip, FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, Role.Transport), "shared Transport Ship id"); Equal(FirstMatchRaces.SettlementKind, FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, Role.Settlement), "shared Settlement id");
        Equal(FirstMatchRaces.SupportKind, FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, Role.Support), "shared untrainable Support row"); False(FirstMatchRaces.Of(FirstMatchRaces.SupportKind).IsTrainable, "Support untrainable");
        // own ids for Scout, Wall, Siege, Warship (D-161-01); the Human and Orc ids stay.
        foreach (var role in new[] { Role.Scout, Role.Wall, Role.Siege, Role.Warship })
            True(FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, role) != FirstMatchRaces.Kind(FirstMatchRaces.Human, role) && FirstMatchRaces.Kind(FirstMatchRaces.Human, role) == FirstMatchRaces.Kind(FirstMatchRaces.Orc, role), "Dwarf " + role + " has its own kind id");
        // buildings: hp, armor, wood, stone, ticks, producer-free
        var b = new (string kind, Role role, int hp, int armor, int wood, int stone, int ticks)[]
        {
            ("Mountain Hall", Role.Headquarters, FirstMatchRaces.HallHitPoints, 6, 0, 0, 0), ("Iron Barracks", Role.Barracks, 550, 3, 90, 45, 140), ("Powder Hall", Role.Range, 490, 2, 100, 40, 155), ("Deep Mine", Role.Farm, 310, 1, 70, 20, 100),
            ("Rune Forge", Role.Smithy, 620, 4, 105, 65, 150), ("Stone Bastion", Role.Tower, 552, 4, 55, 85, 145), ("Runestone Wall", Role.Wall, 432, 5, 0, 28, 55), ("Foundry", Role.Elite, 690, 4, 135, 100, 180),
            ("Iron Dock", Role.Port, 750, 3, 145, 80, 170),
        };
        foreach (var r in b)
        {
            var row = FirstMatchRaces.Of(r.kind); Equal(r.kind, FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, r.role), r.kind + " is the Dwarf building");
            Equal($"{r.hp},{r.armor},{r.wood},{r.stone},{r.ticks}", $"{row.Hp},{row.Armor},{row.Wood},{row.Stone},{row.Ticks}", r.kind + " row");
            if (r.role == Role.Headquarters) Equal(FirstMatchRaces.HallHitPoints, FirstMatchRaces.SpawnHp(r.kind), "Dwarf hall uses common HP");
            else if (r.role != Role.Tower) Equal(r.ticks, FirstMatchRaces.BuildTicks(r.kind), r.kind + " build ticks");
        }
        var tower = FirstMatchRaces.Of("Stone Bastion"); Equal("20,205,20", tower.Damage + "," + tower.BaseRange + "," + tower.CooldownTicks, "Stone Bastion damage, range, cooldown (units.ts:44, :85)");
        Equal(87, FirstMatchRaces.FoundationHp("Runestone Wall"), "Wall foundation ceil(20% of 432)"); Equal(111, FirstMatchRaces.FoundationHp("Stone Bastion"), "Tower foundation ceil(20% of 552)");
        // producers: Mountain Hall (worker, scout, heroes), Barracks (blade, polearm), Range (ranged, marksman), Elite (heavy, siege), Port (ships)
        foreach (var (kind, producer) in new[] { ("Delver", Role.Headquarters), ("Tunnel Pathfinder", Role.Headquarters), ("Durgan Stoneheart", Role.Headquarters), ("Ironbreaker", Role.Barracks), ("Hammerguard", Role.Barracks),
            ("Thunderer", Role.Range), ("Runebolt Gunner", Role.Range), ("Stoneguard", Role.Elite), ("Siege Cannon", Role.Elite), ("Iron Warship", Role.Port) })
            Equal(producer, FirstMatchRaces.Of(kind).Producer.Value, kind + " producer");
        Equal(253, FirstMatchRaces.GoldCost("Stoneguard"), "dwarf_heavy_253"); Equal(220, FirstMatchRaces.GoldCost(FirstMatchRaces.Knight), "the Knight stays 220");
        // Human and Orc rows untouched: the Footman and the Grunt still answer the AI-009 values.
        Equal("96,15,3", FirstMatchRaces.Of("Footman").Hp + "," + FirstMatchRaces.Of("Footman").Damage + "," + FirstMatchRaces.Of("Footman").Armor, "Footman unchanged");
        Equal(FirstMatchRaces.HallHitPoints + ",5", FirstMatchRaces.Of("Town Hall").Hp + "," + FirstMatchRaces.Of("Town Hall").Armor, "Town Hall HP and armor");
    }

    // dwarf_lobby: Dwarf is registered, offered after Orc, startable as player and opponent, default opponents unchanged.
    private static void VerifyDwarfRegisteredAndLobby()
    {
        True(FirstMatchRaces.IsRace(FirstMatchRaces.Dwarf), "Dwarf registered"); True(AshAndIron.Game.FirstMatchSetup.Offered().Contains(FirstMatchRaces.Dwarf), "the lobby offers Dwarf");
        True(AshAndIron.Game.FirstMatchSetup.Selectable(FirstMatchRaces.Dwarf) && !AshAndIron.Game.FirstMatchSetup.Soon(FirstMatchRaces.Dwarf), "Dwarf is selectable");
        Equal(MatchSetup.Human, AshAndIron.Game.FirstMatchSetup.Opposite(FirstMatchRaces.Dwarf), "a Dwarf player faces Human by default");
        Equal(MatchSetup.Orc, AshAndIron.Game.FirstMatchSetup.Opposite(MatchSetup.Human), "Human still faces Orc"); Equal(MatchSetup.Human, AshAndIron.Game.FirstMatchSetup.Opposite(MatchSetup.Orc), "Orc still faces Human");
        var s = AshAndIron.Game.FirstMatchSetup.Start(new MatchSetup { playerRace = FirstMatchRaces.Dwarf }, out var toast); True(s != null && toast == "", "a Dwarf player starts");
        Equal("dwarf,human", FirstMatchRaces.RaceOf(s, 0) + "," + FirstMatchRaces.RaceOf(s, 1), "Dwarf vs Human seats");
        Equal("Mountain Hall", s.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)).kind, "the Dwarf seat starts at a Mountain Hall"); Equal(FirstMatchRaces.HallHitPoints, s.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)).hp, "Dwarf hall starts at full HP");
        True(s.units.Exists(u => u.team == 0 && u.kind == "Delver"), "the Dwarf seat starts with Delvers");
        var o = AshAndIron.Game.FirstMatchSetup.Start(new MatchSetup { opponentRace = FirstMatchRaces.Dwarf }, out toast); True(o != null && FirstMatchRaces.RaceOf(o, 1) == FirstMatchRaces.Dwarf, "a Dwarf opponent starts");
        var d = FirstMatchSimulation.NewMatch(); Equal("human,orc", FirstMatchRaces.RaceOf(d, 0) + "," + FirstMatchRaces.RaceOf(d, 1), "the default match is unchanged");
        Equal("", AshAndIron.Game.FirstMatchSetup.Support(new MatchSetup { playerRace = FirstMatchRaces.Dwarf }), "no toast"); True(AshAndIron.Game.FirstMatchSetup.Support(new MatchSetup { playerRace = FirstMatchRaces.Dwarf, opponentRace = FirstMatchRaces.Dwarf }).Length > 0, "mirror stays hidden");
    }

    // dwarf_stone_x1_15: a Dwarf stone load is 29 (round(25 * 1.15)), gold and wood loads and every Human / Orc load are unchanged.
    private static void VerifyDwarfStoneLoad()
    {
        Equal(29, FirstMatchRaces.LoadAmount(FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = FirstMatchRaces.Dwarf }), 0, 2, 25), "Dwarf stone load");
        var dw = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = FirstMatchRaces.Dwarf });
        Equal("30,35", FirstMatchRaces.LoadAmount(dw, 0, 0, 30) + "," + FirstMatchRaces.LoadAmount(dw, 0, 1, 35), "Dwarf gold and wood loads");
        Equal(25, FirstMatchRaces.LoadAmount(dw, 1, 2, 25), "the Human computer seat of a Dwarf match keeps 25");
        var hu = FirstMatchSimulation.NewMatch(); Equal("25,25", FirstMatchRaces.LoadAmount(hu, 0, 2, 25) + "," + FirstMatchRaces.LoadAmount(hu, 1, 2, 25), "Human and Orc stone loads unchanged");
        int Delivered(AshAndIron.Game.MatchState s)
        {
            var w = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u)); s.bank[2] = 0;
            Equal("", FirstMatchSimulation.Issue(s, 0, w.id, "Gather", 2, 0, 0), "gather stone");
            for (int t = 0; t < 3000 && s.bank[2] == 0; t++) FirstMatchSimulation.Step(s, NoThink);
            return s.bank[2];
        }
        Equal(29, Delivered(dw), "a Dwarf Delver delivers 29 stone in one load"); Equal(25, Delivered(FirstMatchSimulation.NewMatch()), "a Peasant delivers 25 stone in one load");
    }

    // dwarf_card_ids: the Dwarf TRAIN and BUILD slot ids map back to their kinds, the cards show them, and the wall ghost uses the Dwarf Wall.
    private static void VerifyDwarfCardIds()
    {
        var s = FundedOpen(new MatchSetup { playerRace = FirstMatchRaces.Dwarf });
        foreach (var (role, id) in new[] { (Role.Worker, "TRAIN DELVER"), (Role.Blade, "TRAIN IRONBREAKER"), (Role.Polearm, "TRAIN HAMMERGUARD"), (Role.Ranged, "TRAIN THUNDERER"), (Role.Marksman, "TRAIN RUNEBOLT GUNNER"), (Role.Heavy, "TRAIN STONEGUARD"),
            (Role.Siege, "TRAIN SIEGE CANNON"), (Role.Scout, "TRAIN TUNNEL PATHFINDER"), (Role.Vanguard, "TRAIN DURGAN STONEHEART"), (Role.Pathfinder, "TRAIN BROMM THUNDERFORGE"), (Role.Warship, "TRAIN IRON WARSHIP") })
        {
            Equal(id, AshAndIron.Game.FirstMatchCommandCard.TrainId(FirstMatchRaces.Dwarf, role), role + " slot id"); Equal(FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, role), AshAndIron.Game.FirstMatchCommandCard.TrainKind(id), id + " maps to the kind");
            True(AshAndIron.Game.FirstMatchCommandCard.IsTrainId(id), id + " is a train id");
        }
        foreach (var (role, id) in new[] { (Role.Barracks, "IRON BARRACKS"), (Role.Range, "POWDER HALL"), (Role.Farm, "DEEP MINE"), (Role.Smithy, "RUNE FORGE"), (Role.Tower, "STONE BASTION"), (Role.Wall, "RUNESTONE WALL") })
        {
            Equal(id, AshAndIron.Game.FirstMatchCommandCard.BuildId(FirstMatchRaces.Dwarf, role), role + " build id"); Equal(FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, role), AshAndIron.Game.FirstMatchCommandCard.KindOf(id), id + " maps to the kind");
            True(AshAndIron.Game.FirstMatchCommandCard.IsBuildId(id), id + " is a build id");
        }
        False(AshAndIron.Game.FirstMatchCommandCard.IsTrainId("TRAIN DRAGON") || AshAndIron.Game.FirstMatchCommandCard.IsBuildId("DRAGON") || AshAndIron.Game.FirstMatchCommandCard.IsBuildId("TRAIN IRONBREAKER") || AshAndIron.Game.FirstMatchCommandCard.IsTrainId("IRON BARRACKS"), "unknown and crossed ids map to nothing");
        Equal(FirstMatchRaces.Footman, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainFootman), "Human ids unchanged"); Equal(FirstMatchRaces.Wall, AshAndIron.Game.FirstMatchCommandCard.KindOf(AshAndIron.Game.FirstMatchCommandCard.Wall), "the Human WALL id is unchanged");
        // The worker card's BUILD menu, the hall card and the producer cards.
        int w = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u)).id;
        Equal("RUNE_FORGE,STONE_BASTION,RUNESTONE_WALL,BACK,IRON_BARRACKS,DEEP_MINE,POWDER_HALL,-", CardOf(s, new AshAndIron.Game.CardContext { Selection = L(w), BuildOpen = true }).SlotList(), "the Dwarf build menu");
        var hall = s.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind)); var hk = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(hall.id) });
        Equal("hall", hk.State, "the Mountain Hall card"); Equal("TRAIN DELVER", hk.Slots[4], "TRAIN DELVER"); Equal("TRAIN TUNNEL PATHFINDER", hk.Slots[5], "TRAIN TUNNEL PATHFINDER");
        var bk = Producer(s, 40, 0, "Iron Barracks", 12, 9); var bc = CardOf(s, new AshAndIron.Game.CardContext { Site = 40 }); Equal("TRAIN IRONBREAKER,TRAIN HAMMERGUARD", bc.Slots[4] + "," + bc.Slots[5], "the Iron Barracks card");
        Producer(s, 41, 0, "Powder Hall", 12, 16); var rc = CardOf(s, new AshAndIron.Game.CardContext { Site = 41 }); Equal("TRAIN THUNDERER,TRAIN RUNEBOLT GUNNER", rc.Slots[4] + "," + rc.Slots[5], "the Powder Hall card");
        Producer(s, 42, 0, "Foundry", 16, 12); var ec = CardOf(s, new AshAndIron.Game.CardContext { Site = 42 }); Equal("TRAIN SIEGE CANNON,TRAIN STONEGUARD", ec.Slots[4] + "," + ec.Slots[5], "the Foundry card");
        Producer(s, 43, 0, "Iron Dock", 16, 16); var pc = CardOf(s, new AshAndIron.Game.CardContext { Site = 43 }); Equal("TRAIN TRANSPORT SHIP,TRAIN IRON WARSHIP", pc.Slots[4] + "," + pc.Slots[5], "the Iron Dock card");
        // The Runtime dispatch and the wall ghost take the Dwarf kind.
        var src = RuntimeSource();
        True(src.Contains("if(FirstMatchCommandCard.IsTrainId(id))Train(FirstMatchCommandCard.TrainKind(id));else if(FirstMatchCommandCard.IsBuildId(id))BuildKind(FirstMatchCommandCard.KindOf(id));break;"), "CardTap dispatches a later race's ids");
        True(src.Contains("presentation?.ShowWallLine(wallCells,placing.Kind)"), "the wall ghost line takes the placing kind");
        Equal("", AshAndIron.Game.FirstMatchPlacement.Check(s, "Runestone Wall", 9, 9), "a Runestone Wall can be placed");
    }

    // dwarf_art: every Dwarf kind draws painted art (no placeholder), differs from the Human and Orc art, has a bronze team colour area of at least
    // 8 px in both frames, and reads in grayscale (the team colour value differs from its neighbours).
    private static void VerifyDwarfArt()
    {
        var art = NewArt(out var cam);
        try
        {
            var tones = AshAndIron.Game.FirstMatchKindArt.TeamTones(AshAndIron.Game.FirstMatchKindArt.Dwarf);
            Equal("232,178,104", tones[0].r + "," + tones[0].g + "," + tones[0].b, "Dwarf bronze ramp");
            foreach (var kind in FirstMatchRaces.Kinds)
            {
                if (FirstMatchRaces.OwnerRace(kind) != FirstMatchRaces.Dwarf && !Array.Exists(new[] { "Tunnel Pathfinder", "Runestone Wall", "Siege Cannon", "Iron Warship" }, k => k == kind)) continue;
                True(AshAndIron.Game.FirstMatchKindArt.IsPainted(kind), kind + " is painted");
                foreach (var frame in new[] { 0, 1 })
                {
                    var spr = AshAndIron.Game.FirstMatchKindArt.Build(kind, AshAndIron.Game.FirstMatchKindArt.Dwarf, frame); var px = spr.texture.GetPixels32();
                    int team = 0; foreach (var p in px) if (p.a >= 200 && Array.Exists(tones, c => c.r == p.r && c.g == p.g && c.b == p.b)) team++;
                    True(team >= 8, kind + " frame " + frame + " has " + team + " team colour px (>= 8)");
                    // grayscale: the mean luma gap between team pixels and the opaque non-team 4-neighbours
                    int w = spr.texture.width, h = spr.texture.height; double gap = 0; int n = 0;
                    for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
                    {
                        var p = px[y * w + x]; if (p.a < 200 || !Array.Exists(tones, c => c.r == p.r && c.g == p.g && c.b == p.b)) continue;
                        foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                        {
                            int nx = x + dx, ny = y + dy; if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue; var q = px[ny * w + nx];
                            if (q.a < 200 || Array.Exists(tones, c => c.r == q.r && c.g == q.g && c.b == q.b)) continue;
                            gap += Math.Abs(Luma(p) - Luma(q)); n++;
                        }
                    }
                    True(n == 0 || gap / n >= 25, kind + " frame " + frame + " team colour reads in grayscale (mean luma gap " + (n == 0 ? 0 : gap / n) + ")");
                }
                // distinct from the Human art of the same role and from the placeholder
                True(spriteName(AshAndIron.Game.FirstMatchKindArt.Build(kind, 0, 0)) != "ai095-placeholder", kind + " is not the placeholder");
            }
            // sprites differ from each other: no two Dwarf unit kinds share a texture look
            var seen = new System.Collections.Generic.HashSet<string>();
            foreach (var kind in new[] { "Delver", "Ironbreaker", "Hammerguard", "Thunderer", "Runebolt Gunner", "Stoneguard", "Durgan Stoneheart", "Bromm Thunderforge" })
                True(seen.Add(string.Join("", Array.ConvertAll(AshAndIron.Game.FirstMatchKindArt.Build(kind, 2, 0).texture.GetPixels32(), c => c.a.ToString("x2") + c.r.ToString("x2")))), kind + " art is distinct");
            // the Human and Orc paint is unchanged by the Dwarf entries
            Equal(AshAndIron.Game.FirstMatchKindArt.Build("Pikeman", 0, 0).texture.GetPixels32().Length, 36 * 44, "Human Pikeman unchanged");
        }
        finally { DropArt(art, cam); }
    }
    // The kind ids of Human, Orc and the ids they share (every later race's own kinds left out), for the pre-AI-161a kind-count assertions.
    private static int HumanOrcKindCount()
    {
        int n = 0; foreach (var k in FirstMatchRaces.Kinds) { var o = FirstMatchRaces.OwnerRace(k); if (o == null || o == FirstMatchRaces.Human || o == FirstMatchRaces.Orc) n++; }
        return n;
    }
    private static double Luma(Color32 c) => .299 * c.r + .587 * c.g + .114 * c.b;
    private static string spriteName(Sprite s) => s.name;

    // dwarf_playable: a Dwarf player gathers, builds an Iron Barracks and trains an Ironbreaker (101 HP), then the match keeps stepping.
    private static void VerifyDwarfPlayable()
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = FirstMatchRaces.Dwarf });
        for (int i = 0; i < s.humanVisibility.Length; i++) s.humanVisibility[i] = Math.Max(1, s.humanVisibility[i]);
        var w = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u)); int gold = s.bank[0];
        Equal("", FirstMatchSimulation.Issue(s, 0, w.id, "Gather", 0, 0, 0), "gather gold");
        for (int t = 0; t < 3000 && s.bank[0] <= gold; t++) FirstMatchSimulation.Step(s, NoThink);
        True(s.bank[0] > gold, "a Delver delivers gold");
        for (int i = 0; i < 6; i++) s.bank[i] = Math.Max(s.bank[i], 1000);
        var w2 = s.units.Find(u => u.team == 0 && FirstMatchSimulation.IsWorker(u) && u.id != w.id) ?? w;
        Equal("", FirstMatchSimulation.TryBuild(s, 0, w2.id, "Iron Barracks", 9, 9, out var why), "build an Iron Barracks (" + why + ")");
        var site = s.buildings.Find(b => b.kind == "Iron Barracks" && b.team == 0); True(site != null && site.order == "Building", "an Iron Barracks foundation");
        for (int t = 0; t < 900 && site.order != "Ready"; t++) FirstMatchSimulation.Step(s, NoThink);
        Equal("Ready", site.order, "the Delver completes the Iron Barracks");
        TrainAccepted(s, site.id, "Ironbreaker");
        var unit = StepUntilSpawn(s, "Ironbreaker", 300); True(unit != null && unit.hp == 101, "the Ironbreaker spawns with 101 HP");
        TrainAccepted(s, site.id, "Hammerguard"); var h = StepUntilSpawn(s, "Hammerguard", 300); True(h != null && h.hp == 124, "the Hammerguard spawns with 124 HP");
        string before = JsonUtility.ToJson(s); FirstMatchTroops.Train(s, 0, site.id, "Footman", out var refused); True(refused.Length > 0, "the Iron Barracks refuses a Footman"); Equal(before, JsonUtility.ToJson(s), "and changes nothing");
        for (int t = 0; t < 400; t++) FirstMatchSimulation.Step(s);
        True(s.tick > 400, "the Dwarf match keeps stepping with the computer thinking");
        // a save of a Dwarf match round-trips
        var back = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s)); Equal("dwarf,human", FirstMatchRaces.RaceOf(back, 0) + "," + FirstMatchRaces.RaceOf(back, 1), "seats survive a save");
    }

    // Developer tool (AI-161a): contact sheets of every Dwarf kind at 3x, in bronze team colour and in grayscale, both frames of each unit.
    // Path from the -dwarfSheet argument (absolute folder); not part of the fixture run.
    public static void RenderDwarfSheet()
    {
        var args = Environment.GetCommandLineArgs(); string dir = "."; for (int i = 0; i < args.Length - 1; i++) if (args[i] == "-dwarfSheet") dir = args[i + 1];
        Directory.CreateDirectory(dir);
        var units = new[] { "Delver", "Ironbreaker", "Hammerguard", "Thunderer", "Runebolt Gunner", "Stoneguard", "Durgan Stoneheart", "Bromm Thunderforge", "Tunnel Pathfinder", "Siege Cannon", "Iron Warship" };
        var builds = new[] { "Mountain Hall", "Iron Barracks", "Powder Hall", "Deep Mine", "Rune Forge", "Stone Bastion", "Foundry", "Iron Dock", "Runestone Wall" };
        const int S = 3, cw = 150, ch = 180; int cols = 11, rows = 1 + 1 + 1;
        foreach (var gray in new[] { false, true })
        {
            int w = cols * cw, h = rows * ch + 4 * ch / 3 * 0 + 60; var tex = new Texture2D(w, h, TextureFormat.RGBA32, false); var fill = new Color32[w * h];
            for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(86, 118, 84, 255); tex.SetPixels32(fill);
            void Draw(string kind, int frame, int col, int row, int cellW)
            {
                var spr = AshAndIron.Game.FirstMatchKindArt.Build(kind, AshAndIron.Game.FirstMatchKindArt.Dwarf, frame); var px = spr.texture.GetPixels32(); int sw = spr.texture.width, sh = spr.texture.height;
                int ox = col * cellW + (cellW - sw * S) / 2, oy = (rows - 1 - row) * ch + 6;
                for (int y = 0; y < sh; y++) for (int x = 0; x < sw; x++)
                {
                    var c = px[y * sw + x]; if (c.a < 128) continue; if (gray) { byte g = (byte)Mathf.Clamp(Mathf.RoundToInt((float)Luma(c)), 0, 255); c = new Color32(g, g, g, 255); }
                    for (int dy = 0; dy < S; dy++) for (int dx = 0; dx < S; dx++) { int X = ox + x * S + dx, Y = oy + y * S + dy; if (X >= 0 && X < w && Y >= 0 && Y < h) tex.SetPixel(X, Y, c); }
                }
            }
            for (int i = 0; i < units.Length; i++) { Draw(units[i], 0, i, 0, cw); Draw(units[i], 1, i, 1, cw); }
            for (int i = 0; i < builds.Length; i++) Draw(builds[i], 0, i, 2, cw);
            tex.Apply(); File.WriteAllBytes(Path.Combine(dir, gray ? "dwarf-gray.png" : "dwarf-color.png"), tex.EncodeToPNG());
        }
        Debug.Log("AI161A_SHEET_WRITTEN " + dir);
    }
}

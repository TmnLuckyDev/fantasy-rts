using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-161c: the Undead card fixtures (rows, a playable race, corpses, Raise the Fallen). Keys reach the marker through RaceCardKeys.
public static partial class FirstMatchFixtureVerifier
{
    private static partial void VerifyUndeadCard(System.Text.StringBuilder keys)
    {
        VerifyAi161cUndeadRows(); keys.Append(" undead_rows_match_ts=1");
        VerifyAi161cUndeadPlayable(); keys.Append(" undead_playable=1");
        VerifyAi161cCorpses(); keys.Append(" corpse_dropped_for_land_unit_expires_34s=1");
        VerifyAi161cRaise(); keys.Append(" raise_the_fallen=1");
        VerifyAi161dUndeadSummonsExcluded(); keys.Append(" undead_summons_excluded=1"); // AI-161d
        VerifyAi161dGhoulWorkerBonus(); keys.Append(" ghoul_worker_bonus=1"); // AI-161d
        RenderAi161cPreview();
    }

    const string UD = FirstMatchRaces.Undead;

    // undead_summons_excluded (Phaser match-scoring.ts:52): a raised skeleton is not part of the army score (Army count, Military gold); a trained
    // one is. (Phaser keeps hero XP for kills near the hero regardless of who killed; no Unity analogue of templates or control sites exists.)
    private static void VerifyAi161dUndeadSummonsExcluded()
    {
        True(File.ReadAllText("../src/server/match-scoring.ts").Contains("unit.kind === 'worker' || unit.summonedUntil) continue"), "match-scoring.ts skips summoned units");
        var s = RaceArena(UD, MatchSetup.Orc); FirstMatchStats.Ensure(s); var before = FirstMatchStats.Read(s, 0);
        var raised = D161Unit(s, 60, 0, FirstMatchRaces.SkeletonWarrior, 10, 13); s.corpses.version = FirstMatchCorpses.Version; s.corpses.summoned.Add(new MatchSummon { unit = 60, until = s.tick + FirstMatchCorpses.SummonTicks });
        var mid = FirstMatchStats.Read(s, 0); Equal(before.Army + " " + before.Military, mid.Army + " " + mid.Military, "a raised skeleton adds nothing to the army score");
        D161Unit(s, 61, 0, FirstMatchRaces.SkeletonWarrior, 11, 13); var after = FirstMatchStats.Read(s, 0);
        Equal((before.Army + 1) + " " + (before.Military + 60), after.Army + " " + after.Military, "a trained Skeleton Warrior counts (60 gold)");
        True(FirstMatchCorpses.IsSummoned(Clone(s), 60), "the summoned mark survives a save");
    }

    // ghoul_worker_bonus (match.ts:1959): a Ghoul's ordinary hit deals +5 to a worker, nothing extra to a soldier; other Undead units get none.
    private static void VerifyAi161dGhoulWorkerBonus()
    {
        True(File.ReadAllText("../src/server/match.ts").Contains("const ghoulBonus = race === 'undead' && attacker.kind === 'polearm' && target.kind === 'worker' ? 5 : 0"), "match.ts ghoulBonus");
        int Hit(string attacker, string victimKind)
        {
            var s = RaceArena(UD, MatchSetup.Orc); D161Unit(s, 60, 0, attacker, 10, 13, "Stop"); D161Unit(s, 61, 1, victimKind, 11, 13, "Stop"); Refog(s);
            return D161Strike(s, 0, 60, 61);
        }
        int Base(string a, string v) { int q = 1000; return FirstMatchCombat.ApplyHit(a, v, ref q, 0); }
        Equal(Base(FirstMatchRaces.Ghoul, "Peon") + 5, Hit(FirstMatchRaces.Ghoul, "Peon"), "a Ghoul hits a Peon 5 harder");
        Equal(Base(FirstMatchRaces.Ghoul, "Grunt"), Hit(FirstMatchRaces.Ghoul, "Grunt"), "a Ghoul hits a Grunt normally");
        Equal(Base(FirstMatchRaces.SkeletonWarrior, "Peon"), Hit(FirstMatchRaces.SkeletonWarrior, "Peon"), "a Skeleton Warrior gets no worker bonus");
        Equal(0, FirstMatchRaces.GhoulBonus("Pikeman", new AshAndIron.Game.MatchUnit { kind = "Peasant" }), "a Human Pikeman gets none");
    }

    // An Arena whose seat 0 is Undead (Necropolis #1) against Human; the player fog is recomputed.
    private static MatchState UndeadArena()
    {
        var s = Arena(); s.seats = new MatchSeats { version = FirstMatchRaces.SeatsVersion, races = new[] { UD, FirstMatchRaces.Human }, difficulty = MatchSetup.Normal };
        FirstMatchSimulation.Find(s, 1).kind = FirstMatchRaces.Necropolis; FirstMatchSimulation.Find(s, 7).kind = FirstMatchRaces.TownHall; s.nextId = 100; // hand-placed ids stay below 100
        Refog(s); return s;
    }

    private static MatchUnit UdUnit(MatchState s, int id, int team, string kind, int x, int y)
    { var u = FirstMatchSimulation.Add(s, id, team, kind, x, y, FirstMatchRaces.SpawnHp(kind)); Refog(s); return u; }

    // undead_rows_match_ts: every Undead row against the spec table (section 4, from units.ts / economy.ts / race-rules.ts), the TS source lines
    // they come from, own ids for Scout / Wall / Siege / Warship, shared Settlement and Transport Ship, the producer overrides and the gathering factor (race-rules.ts says 0.9; since AI-464 an Undead load in Unity is the base 25).
    private static void VerifyAi161cUndeadRows()
    {
        var units = ReadFixtureSource("../src/shared/units.ts"); var rules = ReadFixtureSource("../src/shared/race-rules.ts");
        foreach (var line in new[] { "blade: { health: 82, armor: 2, damage: 14 }, ranged: { health: 56, armor: 0, range: 115 }", "polearm: { health: 97, speed: 105, armor: 2, damage: 15 }",
            "marksman: { health: 68, armor: 1, range: 143 }", "heavy: { health: 295, speed: 57, armor: 6, damage: 36, cooldown: 23 }", "siege: { health: 135, damage: 31, armor: 1, range: 190, speed: 52, cooldown: 34 }",
            "tower: { health: 390, range: 205 }, wall: { health: 305 }, warship: { health: 615, damage: 31 }, support: { health: 94, speed: 73 }", "vanguard: { armor: 5, damage: 35 }, pathfinder: { health: 230, range: 146, damage: 26 }" })
            True(units.Contains(line), "units.ts undead roster: " + line);
        True(rules.Contains("gathering: 0.9, production: { barracks: ['blade', 'polearm', 'ranged'], range: ['marksman'], elite: ['heavy', 'siege'], smithy: ['support'] }"), "race-rules.ts undead production and gathering");
        True(rules.Contains("training: { blade: { gold: 60, ticks: 76 }, ranged: { gold: 72, ticks: 96 }, warship: { gold: 207, wood: 167 } }"), "race-rules.ts undead training");
        True(rules.Contains("support: { name: 'Raise the Fallen', description: 'Raise one nearby corpse into a temporary skeleton.', cooldown: 240, radius: 125, bonus: 1 }"), "race-rules.ts Raise the Fallen");
        // kind: hp dmg armor range radius cooldown gold wood ticks pace producer
        var want = new (Role role, string kind, int hp, int dmg, int arm, int range, int rad, int cd, int gold, int wood, int ticks, int pace, Role? producer)[]
        {
            (Role.Worker, "Thrall", 55, 5, 0, 24, 8, 12, 60, 0, 95, 8, Role.Headquarters), (Role.Blade, "Skeleton Warrior", 82, 14, 2, 24, 9, 12, 60, 0, 76, 9, Role.Barracks),
            (Role.Polearm, "Ghoul", 97, 17, 2, 34, 10, 15, 105, 0, 120, 7, Role.Barracks), (Role.Ranged, "Bone Archer", 56, 13, 0, 115, 9, 17, 72, 0, 96, 9, Role.Barracks),
            (Role.Marksman, "Grave Marksman", 68, 24, 1, 143, 10, 24, 120, 0, 145, 11, Role.Range), (Role.Heavy, "Abomination", 295, 36, 6, 28, 12, 23, 220, 0, 180, 12, Role.Elite), // AI-363: Ghoul damage 17 (row above), Grave Marksman 120 gold
            (Role.Siege, "Bone Catapult", 135, 31, 1, 190, 13, 34, 245, 95, 230, 8, Role.Elite), (Role.Scout, "Grave Wisp", 48, 0, 0, 0, 7, 12, 85, 0, 110, 5, Role.Headquarters),
            (Role.Support, "Necromancer", 94, 0, 1, 0, 9, 12, 130, 0, 155, 9, Role.Smithy), (Role.Vanguard, "Vorrak the Deathlord", 403, 37, 5, 30, 15, 18, 460, 80, 480, 8, Role.Headquarters),
            (Role.Pathfinder, "Malachar the Lich", 258, 28, 4, 146, 13, 18, 460, 80, 480, 8, Role.Headquarters), (Role.Warship, "Dread Warship", 615, 31, 5, 120, 19, 28, 207, 167, 270, 8, Role.Port),
        };
        foreach (var w in want)
        {
            Equal(w.kind, FirstMatchRaces.Kind(UD, w.role), "Undead " + w.role + " kind (protocol.ts entityNames)"); var r = FirstMatchRaces.Of(w.kind);
            Equal(w.hp + "/" + w.dmg + "/" + w.arm + "/" + w.range + "/" + w.rad + "/" + w.cd + "/" + w.gold + "/" + w.wood + "/" + w.ticks + "/" + w.pace + "/" + w.producer,
                r.Hp + "/" + r.Damage + "/" + r.Armor + "/" + r.BaseRange + "/" + r.Radius + "/" + r.CooldownTicks + "/" + r.Gold + "/" + r.Wood + "/" + r.Ticks + "/" + r.Pace + "/" + r.Producer, w.kind + " row");
            Equal(UD, FirstMatchRaces.OwnerRace(w.kind), w.kind + " is the Undead's own id");
        }
        Equal(2, FirstMatchTroops.Pop("Abomination") + FirstMatchTroops.Pop("Bone Catapult") - 2, "heavy and siege take 2 population");
        foreach (var b in new[] { (Role.Headquarters, "Necropolis", FirstMatchRaces.HallHitPoints, 5), (Role.Barracks, "Crypt", 550, 3), (Role.Range, "Bone Arsenal", 490, 2), (Role.Farm, "Graveyard", 310, 1), (Role.Smithy, "Dark Sanctum", 620, 4),
            (Role.Tower, "Bone Spire", 390, 3), (Role.Wall, "Ossuary Wall", 305, 4), (Role.Elite, "Fleshworks", 690, 4), (Role.Port, "Drowned Pier", 750, 3) })
        {
            Equal(b.Item2, FirstMatchRaces.Kind(UD, b.Item1), "Undead " + b.Item1 + " kind"); var r = FirstMatchRaces.Of(b.Item2);
            Equal(b.Item3 + "/" + b.Item4, r.Hp + "/" + r.Armor, b.Item2 + " HP / armor"); True(r.IsStructure, b.Item2 + " is a structure");
            var h = FirstMatchRaces.Of(FirstMatchRaces.Kind(FirstMatchRaces.Human, b.Item1)); Equal(h.Wood + "/" + h.Stone + "/" + h.Ticks, r.Wood + "/" + r.Stone + "/" + r.Ticks, b.Item2 + " costs and build time as Human (economy.ts)");
        }
        Equal(205, FirstMatchRaces.Of("Bone Spire").BaseRange, "Bone Spire range 205"); Equal(78, FirstMatchRaces.FoundationHp("Bone Spire"), "Bone Spire foundation ceil(20%)"); Equal(61, FirstMatchRaces.FoundationHp("Ossuary Wall"), "Ossuary Wall foundation ceil(20%)");
        foreach (var role in new[] { Role.Scout, Role.Wall, Role.Siege, Role.Warship }) True(FirstMatchRaces.Kind(UD, role) != FirstMatchRaces.Kind(FirstMatchRaces.Human, role), "D-161-01: own " + role + " id");
        foreach (var role in new[] { Role.Settlement, Role.Transport }) Equal(FirstMatchRaces.Kind(FirstMatchRaces.Human, role), FirstMatchRaces.Kind(UD, role), role + " stays the shared id");
        // AI-464 (user decision 2026-12-27): an Undead load is the base 25, not the Phaser x0.9; Human unchanged.
        var s = UndeadArena();
        Equal("25,25,25|25,25,25", FirstMatchRaces.LoadAmount(s, 0, 0, FirstMatchSimulation.GatherAmount[0]) + "," + FirstMatchRaces.LoadAmount(s, 0, 1, FirstMatchSimulation.GatherAmount[1]) + "," + FirstMatchRaces.LoadAmount(s, 0, 2, FirstMatchSimulation.GatherAmount[2]) + "|" + FirstMatchRaces.LoadAmount(s, 1, 0, FirstMatchSimulation.GatherAmount[0]) + "," + FirstMatchRaces.LoadAmount(s, 1, 1, FirstMatchSimulation.GatherAmount[1]) + "," + FirstMatchRaces.LoadAmount(s, 1, 2, FirstMatchSimulation.GatherAmount[2]), "gather loads Undead | Human");
        Equal("25,25,25", FirstMatchRaces.LoadAmount(FirstMatchSimulation.NewMatch(), 0, 0, FirstMatchSimulation.GatherAmount[0]) + "," + FirstMatchRaces.LoadAmount(FirstMatchSimulation.NewMatch(), 0, 1, FirstMatchSimulation.GatherAmount[1]) + "," + FirstMatchRaces.LoadAmount(FirstMatchSimulation.NewMatch(), 0, 2, FirstMatchSimulation.GatherAmount[2]), "default match loads unchanged");
        var ab = FirstMatchAbilities.Of("Necromancer"); True(ab != null && ab.Name == "Raise the Fallen" && ab.Cooldown == 240 && ab.Radius == 125 && ab.Duration == 0, "Necromancer ability = race-rules.ts Raise the Fallen (1:1 ticks)");
    }

    // undead_playable: offered on the lobby and starts; the opening roster; the Crypt trains Skeleton, Ghoul and Bone Archer in queue order (76 / 120 / 96
    // ticks), the Bone Arsenal refuses the Bone Archer and trains the Grave Marksman, the Dark Sanctum trains the Necromancer, the Hall a Grave Wisp;
    // the command card shows those TRAIN ids (and the Ossuary wall line uses its own art); every Undead kind has painted art with >= 8 team-colour px; a
    // seeded Undead vs Human match runs 1200 ticks and round-trips through a save.
    private static void VerifyAi161cUndeadPlayable()
    {
        True(FirstMatchRaces.IsRace(UD) && FirstMatchSetup.Selectable(UD) && !FirstMatchSetup.Soon(UD) && FirstMatchSetup.Offered().Contains(UD), "Undead is registered and offered");
        var started = FirstMatchSetup.Start(new MatchSetup { playerRace = UD }, out var toast); True(started != null && toast == "", "an Undead player starts: " + toast);
        Equal("Necropolis,Thrall,Thrall,Thrall,Skeleton Warrior,Skeleton Warrior", string.Join(",", started.units.FindAll(u => u.team == 0).ConvertAll(u => u.kind)), "the Undead opening roster");
        True(FirstMatchSetup.Start(new MatchSetup { playerRace = FirstMatchRaces.Human, opponentRace = UD }, out toast) != null, "an Undead opponent starts");

        var s = UndeadArena(); s.bank[0] = 5000; s.bank[1] = 5000;
        s.buildings.Add(new MatchUnit { id = 20, team = 0, kind = "Crypt", x = 9, y = 9, hp = 550, order = "Ready" });
        s.buildings.Add(new MatchUnit { id = 21, team = 0, kind = "Bone Arsenal", x = 9, y = 17, hp = 490, order = "Ready" });
        s.buildings.Add(new MatchUnit { id = 22, team = 0, kind = "Dark Sanctum", x = 13, y = 5, hp = 620, order = "Ready" });
        s.buildings.Add(new MatchUnit { id = 23, team = 0, kind = "Graveyard", x = 14, y = 20, hp = 310, order = "Ready" });
        s.used[0] = 0; Refog(s);
        foreach (var k in new[] { "Skeleton Warrior", "Ghoul", "Bone Archer", "Skeleton Warrior" }) Equal("", FirstMatchTroops.Train(s, 0, 20, k, out _), "the Crypt queues " + k);
        Equal(5000 - 60 - 105 - 72 - 60, s.bank[0], "Skeleton 60, Ghoul 105, Bone Archer 72 gold");
        Equal("Skeleton Warrior,Ghoul,Bone Archer,Skeleton Warrior", string.Join(",", new[] { 0, 1, 2, 3 }.Select4(i => FirstMatchTroops.KindAt(s, s.buildings[0], i))), "the Crypt queue in order");
        FirstMatchTroops.Train(s, 0, 21, "Bone Archer", out var why); Equal(FirstMatchTroops.TrainWrongProducer, why, "the Bone Arsenal refuses the Bone Archer");
        Equal("", FirstMatchTroops.Train(s, 0, 21, "Grave Marksman", out _), "the Bone Arsenal trains the Grave Marksman");
        Equal("", FirstMatchTroops.Train(s, 0, 22, "Necromancer", out _), "the Dark Sanctum trains the Necromancer");
        FirstMatchTroops.Train(s, 0, 20, "Necromancer", out why); Equal(FirstMatchTroops.TrainWrongProducer, why, "the Crypt refuses the Necromancer");
        Equal("", FirstMatchScout.Train(s, 0), "the Necropolis trains a Scout slot"); Equal("Grave Wisp", FirstMatchTroops.HeadKind(s, FirstMatchSimulation.Find(s, 1)), "the Undead Scout is the Grave Wisp");
        var seen = new List<string>(); var at = new List<int>(); int before = s.units.Count;
        for (int i = 0; i < 400; i++) { FirstMatchSimulation.Step(s, NoThink); while (s.units.Count > before) { var u = s.units[before++]; if (u.team == 0) { seen.Add(u.kind); at.Add(s.tick); } } }
        foreach (var k in new[] { "Skeleton Warrior", "Ghoul", "Bone Archer", "Grave Marksman", "Necromancer", "Grave Wisp" }) True(seen.Contains(k), k + " spawned (" + string.Join(",", seen) + ")");
        Equal(76, at[seen.IndexOf("Skeleton Warrior")], "the first Skeleton Warrior after 76 ticks");
        Equal(155, at[seen.IndexOf("Necromancer")], "the Necromancer after 155 ticks");
        Equal("Skeleton Warrior,Ghoul,Bone Archer,Skeleton Warrior", string.Join(",", seen.FindAll(k => k == "Skeleton Warrior" || k == "Ghoul" || k == "Bone Archer")), "the Crypt spawns in queue order");

        // Command card.
        CommandCard Card(int site, List<int> sel = null) => FirstMatchCommandCard.Compute(s, new CardContext { Site = site, Selection = sel ?? new List<int>() });
        var crypt = Card(20); Equal("TRAIN SKELETON WARRIOR,TRAIN GHOUL,TRAIN BONE ARCHER,CANCEL", crypt.Slots[4] + "," + crypt.Slots[5] + "," + crypt.Slots[6] + "," + crypt.Slots[7], "Crypt card");
        Equal("SKELETON\nWARRIOR|TRAIN\nGHOUL|BONE\nARCHER", FirstMatchCommandCard.Label(s, new CardContext(), crypt, crypt.Slots[4]) + "|" + FirstMatchCommandCard.Label(s, new CardContext(), crypt, crypt.Slots[5]) + "|" + FirstMatchCommandCard.Label(s, new CardContext(), crypt, crypt.Slots[6]), "Crypt labels fit two lines");
        foreach (var id in new[] { crypt.Slots[4], crypt.Slots[5], crypt.Slots[6] }) True(FirstMatchCommandCard.IsTrainId(id) && FirstMatchRaces.OwnerRace(FirstMatchCommandCard.TrainKind(id)) == UD, id + " resolves to its Undead kind");
        var arsenal = Card(21); Equal("TRAIN GRAVE MARKSMAN", arsenal.Slots[4], "the Bone Arsenal card trains the Marksman only"); True(arsenal.Slots[5] == "", "no Bone Archer slot at the Arsenal");
        var sanctum = Card(22); Equal("RESEARCH|TRAIN NECROMANCER", sanctum.Slots[4].ToUpperInvariant() + "|" + sanctum.Slots[5], "Dark Sanctum card: research and Necromancer");
        Equal("NECRO-\nMANCER", FirstMatchCommandCard.Label(s, new CardContext(), sanctum, sanctum.Slots[5]), "Necromancer label hyphenated");
        True(!FirstMatchCommandCard.IsTrainId("TRAIN FOOTMAN".Replace("FOOTMAN", "SUPPORT")) && FirstMatchCommandCard.KindOf("CRYPT") == "Crypt", "generic ids resolve the Undead kinds");
        var necro = s.units.Find(u => u.kind == "Necromancer"); Equal(FirstMatchCommandCard.TypeArmy, FirstMatchCommandCard.TypeOf(necro), "the Necromancer is commanded with the army");
        var army = Card(-1, new List<int> { necro.id }); Equal("RAISE THE FALLEN", army.Slots[1], "the Necromancer card has the ability button"); Equal("RAISE THE FALLEN", army.UnitAbility, "AI-161b: the shared button"); Equal(necro.id, FirstMatchCommandCard.AbilityCaster(s, new List<int> { necro.id }).id, "it casts for the Necromancer");
        Equal("RAISE\nFALLEN", FirstMatchCommandCard.Label(s, new CardContext(), army, army.Slots[1]), "ability label");
        True(RuntimeSource().Contains("presentation?.ShowWallLine(wallCells,placing.Kind);"), "the wall line ghost uses the placed wall kind");

        // Art: painted, no placeholder, >= 8 team-colour px, both frames distinct for units; grayscale value contrast between team cloth and bone.
        var art = NewArt(out var cam);
        try
        {
            foreach (var k in FirstMatchRaces.Kinds)
            {
                if (FirstMatchRaces.OwnerRace(k) != UD) continue;
                var sp = art.SpriteFor(new MatchUnit { kind = k, team = 0 }); True(sp != null && sp.name != "ai095-placeholder", k + " has painted art");
            }
            foreach (var stem in FirstMatchKindArt.UndeadStems)
            {
                var tex = FirstMatchKindArt.Painted(stem, FirstMatchKindArt.Undead, 0).texture; int team = TeamPixels(tex, FirstMatchKindArt.Undead);
                True(team >= 8, stem + " has " + team + " team-colour px (>= 8)");
                if (!stem.StartsWith("ud-") || Array.IndexOf(new[] { "ud-necropolis", "ud-crypt", "ud-arsenal", "ud-graveyard", "ud-sanctum", "ud-spire", "ud-ossuary", "ud-fleshworks", "ud-pier" }, stem) >= 0) continue;
                True(FirstMatchKindArt.Painted(stem, FirstMatchKindArt.Undead, 1) != FirstMatchKindArt.Painted(stem, FirstMatchKindArt.Undead, 0), stem + " has a second frame");
            }
            var tones = FirstMatchKindArt.TeamTones(FirstMatchKindArt.Undead); float Lum(Color32 c) => .299f * c.r + .587f * c.g + .114f * c.b;
            True(Lum(new Color32(214, 200, 168, 255)) - Lum(tones[1]) >= 60f, "team violet reads darker than bone in grayscale (" + Lum(tones[1]) + ")");
        }
        finally { DropArt(art, cam); }

        // A seeded Undead vs Human match with the computer on both sides runs, stays valid and round-trips through a save.
        var m = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = UD, opponentRace = FirstMatchRaces.Human });
        for (int i = 0; i < 1200; i++) FirstMatchSimulation.Step(m);
        True(MatchSaveStore.IsValid(m), "the Undead match stays valid");
        var copy = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(m)); for (int i = 0; i < 100; i++) { FirstMatchSimulation.Step(m); FirstMatchSimulation.Step(copy); }
        Equal(JsonUtility.ToJson(m), JsonUtility.ToJson(copy), "a saved Undead match continues identically");
    }

    private static int TeamPixels(Texture2D t, int race)
    {
        var tones = FirstMatchKindArt.TeamTones(race); int team = 0;
        foreach (var p in t.GetPixels32()) { if (p.a < 200) continue; foreach (var c in tones) if (Math.Abs(p.r - c.r) <= 24 && Math.Abs(p.g - c.g) <= 24 && Math.Abs(p.b - c.b) <= 24) { team++; break; } }
        return team;
    }

    // corpse_dropped_for_land_unit_expires_34s: with an Undead seat a fallen land unit of either side leaves a corpse on its cell for 680 ticks (gone at
    // death + 680), a ship and a structure leave none, at 240 the oldest goes; a Human / Orc match never writes the block (pins stable).
    private static void VerifyAi161cCorpses()
    {
        var s = UndeadArena(); UdUnit(s, 40, 0, "Skeleton Warrior", 10, 13); var f = UdUnit(s, 41, 1, "Footman", 12, 13); var w = UdUnit(s, 42, 1, FirstMatchRaces.WarshipKind, 20, 20);
        f.hp = 0; w.hp = 0; FirstMatchSimulation.Step(s, NoThink); int death = s.tick;
        Equal(1, FirstMatchCorpses.Count(s), "one corpse: the Footman, not the Warship"); var c = s.corpses.list[0];
        Equal("41@12,13 until " + (death + 680), c.id + "@" + c.x + "," + c.y + " until " + c.expiresAt, "the corpse keeps the unit id and cell for 34 s"); Equal(1, s.corpses.version, "the block is written");
        while (s.tick < death + 679) FirstMatchSimulation.Step(s, NoThink);
        Equal(1, FirstMatchCorpses.Count(s), "still there at death + 679"); FirstMatchSimulation.Step(s, NoThink); Equal(0, FirstMatchCorpses.Count(s), "gone at death + 680");
        // Cap 240: the oldest drops.
        for (int i = 0; i < 240; i++) s.corpses.list.Add(new MatchCorpse { id = 1000 + i, x = 3, y = 3, expiresAt = s.tick + 600 });
        UdUnit(s, 43, 0, "Ghoul", 11, 15).hp = 0; FirstMatchSimulation.Step(s, NoThink);
        Equal(240, FirstMatchCorpses.Count(s), "at most 240 corpses"); Equal(1001, s.corpses.list[0].id, "the oldest went"); Equal(43, s.corpses.list[239].id, "the newest is last");
        // No Undead seat: nothing is written.
        var h = Arena(); UdUnit(h, 41, 1, "Footman", 12, 13).hp = 0; FirstMatchSimulation.Step(h, NoThink);
        True(h.corpses.version == 0 && h.corpses.list.Count == 0 && JsonUtility.ToJson(h).EndsWith(Ai161cDefaultCorpses + Ai353bDefaultMemory + Ai222DefaultTwoSeats + "}"), "a Human / Orc match never writes the corpse block");
        var n = FirstMatchSimulation.NewMatch(); for (int i = 0; i < 400; i++) FirstMatchSimulation.Step(n); True(JsonUtility.ToJson(n).EndsWith(Ai161cDefaultCorpses + Ai353bDefaultMemory + Ai222DefaultTwoSeats + "}"), "the default match keeps the default block");
        // An old save without the key loads as an empty block and plays on.
        var oldJson = JsonUtility.ToJson(UndeadArena()).Replace(Ai161cDefaultCorpses, ""); True(!oldJson.Contains("\"corpses\""), "old save has no corpse key");
        var old = JsonUtility.FromJson<MatchState>(oldJson); True(MatchSaveStore.IsValid(old) && old.corpses != null && old.corpses.version == 0 && old.corpses.list.Count == 0, "an old save loads with an empty block");
        UdUnit(old, 41, 1, "Footman", 12, 13).hp = 0; FirstMatchSimulation.Step(old, NoThink); Equal(1, FirstMatchCorpses.Count(old), "and drops corpses from then on");
    }

    // raise_the_fallen: no visible corpse refuses with no cooldown; the closest seen corpse within 125 px (+35 next to a finished Graveyard) becomes a
    // Skeleton Warrior on its cell, the corpse is used up, cooldown 240; the skeleton falls at 30 s and leaves no corpse; 10 per team and population
    // limit it; the timers and the summoned list round-trip through a save.
    private static void VerifyAi161cRaise()
    {
        var s = UndeadArena(); s.tick = 1000; s.used[0] = 1; var nec = UdUnit(s, 40, 0, "Necromancer", 10, 13);
        string before = JsonUtility.ToJson(s); FirstMatchAbilities.TryCast(s, 0, 40, out var why);
        Equal(FirstMatchCorpses.NoCorpse, why, "no corpse: refused"); Equal(before, JsonUtility.ToJson(s), "a refused raise spends nothing");
        Equal("No corpse you can see within reach.", FirstMatchCommandCard.CastUnitAbility(s, 40), "the player reads why");
        // A corpse 5 cells away (160 px) is out of reach; a finished Graveyard within 150 px adds 35 (160 px).
        s.corpses.version = 1; s.corpses.list.Add(new MatchCorpse { id = 500, x = 15, y = 13, expiresAt = 2000 }); Refog(s);
        before = JsonUtility.ToJson(s); FirstMatchAbilities.TryCast(s, 0, 40, out why); Equal(FirstMatchCorpses.NoCorpse, why, "160 px is beyond 125"); Equal(before, JsonUtility.ToJson(s), "unchanged");
        var grave = new MatchUnit { id = 30, team = 0, kind = "Graveyard", x = 10, y = 9, hp = 310, order = "Building" }; s.buildings.Add(grave);
        FirstMatchAbilities.TryCast(s, 0, 40, out why); Equal(FirstMatchCorpses.NoCorpse, why, "an unfinished Graveyard does not help");
        grave.order = "Ready"; s.corpses.list.Add(new MatchCorpse { id = 501, x = 12, y = 13, expiresAt = 2000 }); s.corpses.list.Add(new MatchCorpse { id = 502, x = 30, y = 2, expiresAt = 2000 }); Refog(s);
        int used = s.used[0], next = s.nextId;
        Equal("", FirstMatchAbilities.TryCast(s, 0, 40, out why), "the raise succeeds");
        var sk = FirstMatchSimulation.Find(s, next); True(sk != null && sk.kind == "Skeleton Warrior" && sk.team == 0 && sk.x == 12 && sk.y == 13 && sk.hp == 82, "the closest corpse (#501) rises as a Skeleton Warrior on its cell");
        Equal("500,502", string.Join(",", s.corpses.list.ConvertAll(c => c.id.ToString())), "the used corpse is gone"); Equal(used + 1, s.used[0], "it takes 1 population");
        Equal(1600, FirstMatchCorpses.SummonedUntil(s, sk.id), "it lasts 30 s (600 ticks)"); Equal(1240, FirstMatchAbilities.ReadyAt(s, nec), "cooldown 240");
        s.tick = 1239; before = JsonUtility.ToJson(s); FirstMatchAbilities.TryCast(s, 0, 40, out why); Equal(FirstMatchAbilities.CastCooldown, why, "on cooldown"); Equal(before, JsonUtility.ToJson(s), "unchanged");
        s.tick = 1240; Equal("", FirstMatchAbilities.TryCast(s, 0, 40, out _), "the Graveyard reach raises the 160 px corpse (#500)");
        Equal("502", string.Join(",", s.corpses.list.ConvertAll(c => c.id.ToString())), "the far, unseen corpse stays");
        // Save round trip mid-summon, then the lifetime.
        var copy = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s));
        True(copy.corpses.version == 1 && copy.corpses.summoned.Count == 2 && FirstMatchCorpses.SummonedUntil(copy, sk.id) == 1600 && FirstMatchAbilities.ReadyAt(copy, FirstMatchSimulation.Find(copy, 40)) == 1480, "summons, corpses and the cooldown round-trip");
        while (s.tick < 1599) { FirstMatchSimulation.Step(s, NoThink); FirstMatchSimulation.Step(copy, NoThink); }
        Equal(JsonUtility.ToJson(s), JsonUtility.ToJson(copy), "the loaded copy continues identically");
        True(FirstMatchSimulation.Find(s, sk.id) != null, "alive at tick 1599"); int pop = s.used[0], lost = s.stats.unitsLost[0], corpses = FirstMatchCorpses.Count(s);
        FirstMatchSimulation.Step(s, NoThink);
        True(FirstMatchSimulation.Find(s, sk.id) == null, "falls at tick 1600"); Equal(pop - 1, s.used[0], "frees its population"); Equal(lost + 1, s.stats.unitsLost[0], "counted lost, as Phaser destroy");
        True(FirstMatchCorpses.Count(s) <= corpses && !s.corpses.list.Exists(c => c.id == sk.id), "a summoned skeleton leaves no corpse"); Equal(1, s.corpses.summoned.Count, "one summon left");
        // Limit 10 and population.
        var t = UndeadArena(); t.tick = 1000; t.used[0] = 0; UdUnit(t, 40, 0, "Necromancer", 10, 13); t.corpses.version = 1;
        for (int i = 0; i < 10; i++) { var u = UdUnit(t, 60 + i, 0, "Skeleton Warrior", 3 + i, 20); t.corpses.summoned.Add(new MatchSummon { unit = u.id, until = 1500 }); }
        t.corpses.list.Add(new MatchCorpse { id = 600, x = 12, y = 13, expiresAt = 2000 }); Refog(t);
        before = JsonUtility.ToJson(t); FirstMatchAbilities.TryCast(t, 0, 40, out why); Equal(FirstMatchCorpses.Limit, why, "ten summoned skeletons: refused"); Equal(before, JsonUtility.ToJson(t), "unchanged");
        t.corpses.summoned.RemoveAt(0); t.used[0] = 10; before = JsonUtility.ToJson(t);
        FirstMatchAbilities.TryCast(t, 0, 40, out why); Equal(FirstMatchCorpses.Population, why, "no free population: refused"); Equal(before, JsonUtility.ToJson(t), "unchanged");
    }

    // A 4x contact sheet of every Undead sprite (both frames), the shared stems in violet, the corpse and a Human Pikeman for scale, then the same in
    // grayscale. Written only when the run passes -ai161cPreview <dir>.
    private static void RenderAi161cPreview()
    {
        var args = Environment.GetCommandLineArgs(); int ai = Array.IndexOf(args, "-ai161cPreview"); if (ai < 0 || ai + 1 >= args.Length) return;
        var cells = new List<Texture2D>(); int U = FirstMatchKindArt.Undead;
        cells.Add(FirstMatchKindArt.Painted("pike", 0, 0).texture);
        foreach (var stem in FirstMatchKindArt.UndeadStems) { cells.Add(FirstMatchKindArt.Painted(stem, U, 0).texture); if (stem == "ud-thrall" || stem == "ud-skeleton" || stem == "ud-ghoul" || stem == "ud-bonearcher" || stem == "ud-marksman" || stem == "ud-abomination" || stem == "ud-necromancer" || stem == "ud-vorrak" || stem == "ud-malachar") cells.Add(FirstMatchKindArt.Painted(stem, U, 1).texture); }
        foreach (var stem in new[] { "scout", "siege", "warship" }) cells.Add(FirstMatchKindArt.Painted(stem, U, 0).texture);
        cells.Add(FirstMatchKindArt.CorpseSprite().texture);
        const int S = 4, cw = 72, ch = 62, pad = 4, perRow = 10; int rows = (cells.Count + perRow - 1) / perRow;
        int w = perRow * (cw * S + pad) + pad, h = 2 * rows * (ch * S + pad) + pad;
        var sheet = new Texture2D(w, h, TextureFormat.RGBA32, false); var fill = new Color32[w * h]; for (int i = 0; i < fill.Length; i++) fill[i] = new Color32(86, 118, 84, 255); sheet.SetPixels32(fill);
        for (int mode = 0; mode < 2; mode++)
            for (int i = 0; i < cells.Count; i++)
            {
                var t = cells[i]; var px = t.GetPixels32(); int row = i / perRow + mode * rows, col = i % perRow;
                int ox = pad + col * (cw * S + pad) + ((cw - t.width) / 2) * S, oy = h - (row + 1) * (ch * S + pad);
                for (int y = 0; y < t.height; y++) for (int x = 0; x < t.width; x++)
                {
                    var c = px[y * t.width + x]; if (c.a < 128) continue;
                    if (mode == 1) { var l = (byte)Mathf.Clamp(Mathf.RoundToInt(.299f * c.r + .587f * c.g + .114f * c.b), 0, 255); c = new Color32(l, l, l, 255); }
                    for (int dy = 0; dy < S; dy++) for (int dx = 0; dx < S; dx++) sheet.SetPixel(ox + x * S + dx, oy + y * S + dy, c);
                }
            }
        sheet.Apply(); Directory.CreateDirectory(args[ai + 1]); var path = Path.Combine(args[ai + 1], "undead-sheet-4x.png"); File.WriteAllBytes(path, sheet.EncodeToPNG());
        Debug.Log("ai161c preview written " + path); // lower case: never an ^AId+ pin line
    }
}

static class Ai161cListExt
{
    public static List<string> Select4(this int[] idx, Func<int, string> f) { var l = new List<string>(); foreach (var i in idx) l.Add(f(i)); return l; }
}

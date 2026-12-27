using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-161b: the Elf card's fixtures (FirstMatchFixtureVerifier.Races.cs calls VerifyElfCard from RaceCardKeys).
//   elf_rows_match_ts: every Elf row equals the Phaser values (units.ts:63-74 recomputed from the Human base, race-rules.ts:22-26, economy.ts).
//   elf_playable: the lobby offers Elf, a match starts, every Elf producer trains its kinds, the command card names them, every kind has art.
//   steady_aim: +3 on the Forest Sentinel's hits during the 100-tick window and not after, cooldown 300, the card button, a save round trip.
public static partial class FirstMatchFixtureVerifier
{
    static partial void VerifyElfCard(System.Text.StringBuilder keys)
    {
        VerifyElfRowsMatchTs(); VerifyElfPlayable(); VerifySteadyAim();
        keys.Append(" elf_rows_match_ts=1 elf_playable=1 steady_aim=1");
        VerifyAi161dMend(); keys.Append(" mend_heals_three_lowest_25hp=1"); // AI-161d
    }

    static int ElfRound(double v) => (int)Math.Floor(v + 0.5); // JavaScript Math.round for positive values

    private static void VerifyElfRowsMatchTs()
    {
        const string E = FirstMatchRaces.Elf;
        True(FirstMatchRaces.IsRace(E), "elf is registered");
        // The Phaser source still holds the rules the rows were computed from.
        var units = File.ReadAllText("../src/shared/units.ts"); var rules = File.ReadAllText("../src/shared/race-rules.ts"); var proto = File.ReadAllText("../src/shared/protocol.ts");
        foreach (var line in new[] { "elf[kind].speed *= 1.1", "elf[kind].health = Math.round(elf[kind].health * 0.85)", "elf[kind].range = Math.round(elf[kind].range * 1.1)",
            "for (const kind of ['tower', 'wall'] as const) elf[kind].health = Math.round(elf[kind].health * 0.9)", "siege: { health: 125, damage: 25, armor: 1, range: 205, speed: 57, cooldown: 35 }",
            "support: { health: 78, speed: 86 }", "vanguard: { health: 295, speed: 104, armor: 4 }", "pathfinder: { range: 165, health: 240, speed: 94 }", "warship: { health: 645, speed: 90.2 }",
            "blade: { armor: 1, damage: 20 }", "polearm: { armor: 2, damage: 19 }", "heavy: { armor: 4, damage: 29 }", "marksman: { damage: 27, cooldown: 21 }", "ranged: { damage: 17, cooldown: 16 }" })
            True(units.Contains(line), "units.ts elf: " + line);
        foreach (var line in new[] { "production: { elite: ['heavy', 'support', 'siege'] }, scoutSight: 1.1", "training: { heavy: { gold: 255 }, marksman: { gold: 150 } }",
            "marksman: { name: 'Steady Aim', description: '+3 attack damage for 5 seconds.', cooldown: 300, radius: 0, duration: 100, bonus: 3 }" })
            True(rules.Contains(line), "race-rules.ts elf: " + line);
        True(proto.Contains("blade: 'Bladedancer', polearm: 'Thorn Guard', ranged: 'Sylvan Archer', marksman: 'Forest Sentinel', heavy: 'Grove Warden',") &&
             proto.Contains("siege: 'Thorn Ballista', support: 'Druid', scout: 'Woodland Scout', worker: 'Grove Tender',") &&
             proto.Contains("vanguard: 'Faelar Swiftwind', pathfinder: 'Aelindra Moonwhisper', headquarters: 'Ancient Grove', settlement: 'Settlement',") &&
             proto.Contains("barracks: 'Blade Circle', range: 'Ranger Lodge', elite: 'Moon Sanctuary', farm: 'Sacred Tree', wall: 'Briar Wall',") &&
             proto.Contains("tower: 'Living Watchtower', smithy: 'Leafweave Atelier', port: 'Willow Harbor', transport: 'Leaf Ferry', warship: 'Grove Warship'"), "protocol.ts elf entityNames");

        // Recomputed from the Phaser Human base (units.ts:35-45, speed in px/s) with the elf loop; Pace = round(9 * 77 / speed).
        int Pace(double speed) => ElfRound(9 * 77 / speed);
        var derived = new (Role role, int hp, double speed)[] { (Role.Blade, 96, 77), (Role.Polearm, 120, 76), (Role.Ranged, 66, 73), (Role.Marksman, 82, 64), (Role.Scout, 48, 148), (Role.Support, 78, 86) }; // AI-363: Heavy left the x0.85 derivation; the Warden is a deliberate 240 HP / armor 5 / 240 gold deviation from units.ts (checked in the row table)
        foreach (var d in derived)
        {
            var r = FirstMatchRaces.Of(FirstMatchRaces.Kind(E, d.role));
            Equal(ElfRound(d.hp * 0.85), r.Hp, "elf " + d.role + " HP = round(" + d.hp + " x 0.85)"); Equal(Pace(d.speed * 1.1), r.Pace, "elf " + d.role + " Pace from speed " + d.speed + " x 1.1");
        }
        Equal(ElfRound(127 * 1.1), FirstMatchRaces.Of(FirstMatchRaces.SylvanArcher).BaseRange, "Sylvan Archer range 127 x 1.1"); Equal(ElfRound(151 * 1.1), FirstMatchRaces.Of(FirstMatchRaces.ForestSentinel).BaseRange, "Forest Sentinel range 151 x 1.1");
        Equal(ElfRound(460 * 0.9), FirstMatchRaces.Of(FirstMatchRaces.LivingWatchtower).Hp, "tower HP x 0.9"); Equal(ElfRound(360 * 0.9), FirstMatchRaces.Of(FirstMatchRaces.BriarWall).Hp, "wall HP x 0.9");
        Equal(ElfRound(295 * 1.12), FirstMatchRaces.Of(FirstMatchRaces.FaelarSwiftwind).Hp, "Faelar 295 x 1.12"); Equal(ElfRound(240 * 1.12), FirstMatchRaces.Of(FirstMatchRaces.AelindraMoonwhisper).Hp, "Aelindra 240 x 1.12");
        Equal(ElfRound(9 * 47 / 57.0), FirstMatchRaces.Of(FirstMatchRaces.ThornBallista).Pace, "D-161-02: Ballista Pace 9 x 47 / 57");
        Equal(ElfRound(FirstMatchScout.Sight * 1.1), FirstMatchRaces.Of(FirstMatchRaces.WoodlandScout).Sight, "scout sight x 1.1");

        // The full table: kind | role | producer | hp dmg armor range radius cd sight gold wood ticks pace.
        var rows = new[]
        {
            "Grove Tender|Worker|Headquarters|55 5 0 24 8 12 5 60 0 95 8", "Bladedancer|Blade|Barracks|82 20 1 24 9 12 5 75 0 95 8", "Thorn Guard|Polearm|Barracks|102 19 2 34 10 15 5 105 0 120 8",
            "Sylvan Archer|Ranged|Range|56 17 1 140 9 16 6 90 0 120 9", "Woodland Scout|Scout|Headquarters|41 0 0 0 7 12 10 85 0 110 4", "Thorn Ballista|Siege|Elite|125 25 1 205 13 35 6 245 95 230 7",
            "Grove Warden|Heavy|Elite|240 29 5 28 12 18 6 240 0 180 6", "Faelar Swiftwind|Vanguard|Headquarters|330 41 4 30 15 18 5 460 80 480 7", "Aelindra Dawnsong|Pathfinder|Headquarters|269 32 4 165 13 18 6 460 80 480 7", // AI-363: Warden 240 HP, armor 5, 240 gold
            "Forest Sentinel|Marksman|Range|70 27 2 166 10 21 6 150 0 145 10", "Transport Ship|Transport|Port|550 0 4 0 18 0 6 160 130 220 7", "Grove Warship|Warship|Port|645 35 5 120 19 28 6 230 185 270 8",
            "Druid|Support|Elite|66 0 1 0 9 12 6 130 0 155 7",
        };
        foreach (var line in rows)
        {
            var parts = line.Split('|'); var v = Array.ConvertAll(parts[3].Split(' '), int.Parse); var role = (Role)Enum.Parse(typeof(Role), parts[1]);
            Equal(parts[0], FirstMatchRaces.Kind(E, role), "elf " + role + " kind"); var r = FirstMatchRaces.Of(parts[0]);
            Equal(parts[3] + " " + parts[2], r.Hp + " " + r.Damage + " " + r.Armor + " " + r.BaseRange + " " + r.Radius + " " + r.CooldownTicks + " " + r.Sight + " " + r.Gold + " " + r.Wood + " " + r.Ticks + " " + r.Pace + " " + r.Producer, parts[0] + " row");
            True(r.IsTrainable, parts[0] + " is trainable");
        }
        // Buildings: kind | role | hp armor wood stone ticks foundation.
        foreach (var line in new[] { "Elder Hall|Headquarters|" + FirstMatchRaces.HallHitPoints + " 5 0 0", "Blade Circle|Barracks|550 3 90 45 140 110", "Ranger Lodge|Range|490 2 100 40 155 98", "Seed Grove|Farm|310 1 70 20 100 110",
            "Leafweave Atelier|Smithy|620 4 105 65 150 124", "Living Watchtower|Tower|414 3 55 85 145 83", "Briar Wall|Wall|324 4 0 28 55 65", "Dawn Sanctuary|Elite|690 4 135 100 180 138",
            "Settlement|Settlement|580 3 150 75 160 116", "Willow Harbor|Port|750 3 145 80 170 150" })
        {
            var parts = line.Split('|'); var role = (Role)Enum.Parse(typeof(Role), parts[1]); Equal(parts[0], FirstMatchRaces.Kind(E, role), "elf " + role + " kind"); var r = FirstMatchRaces.Of(parts[0]);
            var want = parts[2].Split(' ');
            Equal(parts[2], want.Length == 4 ? r.Hp + " " + r.Armor + " " + r.Wood + " " + r.Stone : r.Hp + " " + r.Armor + " " + r.Wood + " " + r.Stone + " " + r.Ticks + " " + r.FoundationHp, parts[0] + " row");
        }
        Equal(20 + " " + 205 + " " + 20, FirstMatchRaces.Of(FirstMatchRaces.LivingWatchtower).Damage + " " + FirstMatchRaces.Of(FirstMatchRaces.LivingWatchtower).BaseRange + " " + FirstMatchRaces.Of(FirstMatchRaces.LivingWatchtower).CooldownTicks, "Watchtower dmg 20, range 205, cd 20");
        Equal("Druid", FirstMatchRaces.OwnerRace(FirstMatchRaces.Druid) == E ? "Druid" : "?", "the Druid is Elf only");
        Equal(2 + " " + 2 + " " + 2 + " " + 1, FirstMatchTroops.Pop(FirstMatchRaces.GroveWarden) + " " + FirstMatchTroops.Pop(FirstMatchRaces.ThornBallista) + " " + FirstMatchTroops.Pop(FirstMatchRaces.GroveWarship) + " " + FirstMatchTroops.Pop(FirstMatchRaces.Druid), "population: heavy, siege, warship 2, Druid 1");
        // Human and Orc rows are untouched by the Elf block.
        True(FirstMatchRaces.Of("Footman").Hp == 96 && FirstMatchRaces.Of("Scout").Sight == FirstMatchScout.Sight && FirstMatchRaces.Of("Wall").Hp == 360 && FirstMatchRaces.Of(FirstMatchRaces.SupportKind).Producer == null, "Human / Orc rows unchanged");
    }

    private static void VerifyElfPlayable()
    {
        const string E = FirstMatchRaces.Elf; var elfSetup = new MatchSetup { playerRace = E, opponentRace = MatchSetup.Human };
        // Lobby: offered after Human and Orc, selectable, starts as player and as opponent.
        var offered = AshAndIron.Game.FirstMatchSetup.Offered(); True(offered.IndexOf(E) > offered.IndexOf(MatchSetup.Orc) && offered.IndexOf(MatchSetup.Orc) == 1, "the lobby offers Elf after Human and Orc");
        True(AshAndIron.Game.FirstMatchSetup.Selectable(E) && !AshAndIron.Game.FirstMatchSetup.Soon(E), "Elf is selectable");
        Equal("Elf", AshAndIron.Game.FirstMatchSetup.Name(E), "short name"); Equal("Sylvan Covenant", FirstMatchRaces.FactionName(E), "faction name");
        var started = AshAndIron.Game.FirstMatchSetup.Start(elfSetup, out var toast); True(started != null, "an Elf player starts (" + toast + ")");
        True(AshAndIron.Game.FirstMatchSetup.Start(new MatchSetup { opponentRace = E }, out toast) != null, "an Elf opponent starts");
        Equal("Elder Hall,Grove Tender,Grove Tender,Grove Tender,Bladedancer,Bladedancer", string.Join(",", started.units.FindAll(u => u.team == 0).ConvertAll(u => u.kind)), "the Elf seat's start names");
        Equal(82, started.units.Find(u => u.kind == FirstMatchRaces.Bladedancer).hp, "Bladedancers start at their row HP");

        // Producers: every trainable Elf kind at its own building; the others refuse.
        var s = FirstMatchSimulation.NewMatch(elfSetup); s.bank[0] = 5000; s.bank[1] = 5000; s.bank[2] = 5000; s.used[0] = 0;
        Producer(s, 41, 0, FirstMatchRaces.BladeCircle, 12, 9); Producer(s, 42, 0, FirstMatchRaces.RangerLodge, 12, 17); Producer(s, 43, 0, FirstMatchRaces.MoonSanctuary, 17, 9);
        Producer(s, 44, 0, FirstMatchRaces.SacredTree, 17, 17); Producer(s, 45, 0, FirstMatchRaces.SacredTree, 9, 21);
        var plan = new (int producer, string kind)[] { (1, FirstMatchRaces.GroveTender), (1, FirstMatchRaces.WoodlandScout), (41, FirstMatchRaces.Bladedancer), (41, FirstMatchRaces.ThornGuard),
            (42, FirstMatchRaces.SylvanArcher), (42, FirstMatchRaces.ForestSentinel), (43, FirstMatchRaces.ThornBallista), (43, FirstMatchRaces.GroveWarden), (43, FirstMatchRaces.Druid) };
        int gold = s.bank[0];
        foreach (var (producer, kind) in plan) { Equal("", FirstMatchTroops.Train(s, 0, producer, kind, out var why), kind + " trains at #" + producer + " (" + why + ")"); gold -= FirstMatchTroops.GoldCost(kind); }
        Equal(gold, s.bank[0], "Elf gold spent per row (Sentinel 150, Warden 255)");
        foreach (var (producer, kind) in new[] { (41, "Footman"), (1, "Scout"), (1, "Peasant"), (42, "Archer"), (43, "Knight"), (43, FirstMatchRaces.SupportKind) })
        { FirstMatchTroops.Train(s, 0, producer, kind, out var why); Equal(FirstMatchTroops.TrainWrongProducer, why, "#" + producer + " refuses " + kind); }
        var seen = new Dictionary<string, int>();
        for (int t = 0; t < 700; t++) { int n = s.units.Count; FirstMatchSimulation.Step(s, NoThink); for (int i = n; i < s.units.Count; i++) if (!seen.ContainsKey(s.units[i].kind)) seen[s.units[i].kind] = s.units[i].hp; }
        foreach (var (_, kind) in plan) True(seen.TryGetValue(kind, out var hp) && hp == FirstMatchRaces.MaxHp(kind), kind + " spawns with its row HP");

        // Command card: the Elf ids name their kinds; the hall, the Dawn Sanctuary (three trains) and the build menu.
        var c = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(1) });
        Equal("TRAIN GROVE TENDER|TRAIN WOODLAND SCOUT", c.Slots[4] + "|" + c.Slots[5], "the Elder Hall card");
        var elite = CardOf(s, new AshAndIron.Game.CardContext { Site = 43 });
        Equal("TRAIN THORN BALLISTA|TRAIN GROVE WARDEN|TRAIN DRUID|CANCEL", elite.Slots[4] + "|" + elite.Slots[5] + "|" + elite.Slots[6] + "|" + elite.Slots[7], "the Dawn Sanctuary trains three kinds");
        Equal("TRAIN\nDRUID", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext(), elite, "TRAIN DRUID"), "short label");
        Equal("TRAIN\nDANCER", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext(), elite, "TRAIN BLADEDANCER"), "a long single word keeps its tail");
        foreach (var (_, kind) in plan) Equal(kind, AshAndIron.Game.FirstMatchCommandCard.TrainKind(AshAndIron.Game.FirstMatchCommandCard.TrainId(E, FirstMatchRaces.RoleOf(kind).Value)), kind + " TRAIN id round-trips");
        True(CardOf(s, new AshAndIron.Game.CardContext { Site = 42 }).Hint.Contains("Sentinel 150g."), "the Ranger Lodge hint names the Sentinel");
        var build = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(2), BuildOpen = true });
        Equal("LEAFWEAVE ATELIER,LIVING WATCHTOWER,BRIAR WALL,BLADE CIRCLE,SEED GROVE,RANGER LODGE", string.Join(",", new[] { build.Slots[0], build.Slots[1], build.Slots[2], build.Slots[4], build.Slots[5], build.Slots[6] }), "the Elf build card");
        foreach (var id in new[] { build.Slots[0], build.Slots[1], build.Slots[2], build.Slots[4], build.Slots[5], build.Slots[6] }) True(AshAndIron.Game.FirstMatchCommandCard.IsBuildId(id) && FirstMatchRaces.OwnerRace(AshAndIron.Game.FirstMatchCommandCard.KindOf(id)) == E, id + " names an Elf building");
        True(RuntimeSource().Contains("presentation?.ShowWallLine(wallCells,placing.Kind)") && RuntimeSource().Contains("if(card!=null&&id.Length>0&&id==card.UnitAbility){CastUnitAbilityTap(id);"), "the Runtime places the seat's wall line and dispatches the ability button");

        // Art: every Elf kind is painted (no placeholder) in the Elf ramp, team colour >= 8 px on every frame, and at least 4 grey levels.
        var tones = new HashSet<Color32>(AshAndIron.Game.FirstMatchKindArt.TeamTones(AshAndIron.Game.FirstMatchKindArt.Elf));
        foreach (Role role in Enum.GetValues(typeof(Role)))
        {
            var kind = FirstMatchRaces.Kind(E, role); True(AshAndIron.Game.FirstMatchKindArt.TryGet(kind, out var entry) && entry.Painted, kind + " has an art entry");
            for (int frame = 0; frame < (entry.Mode == AshAndIron.Game.FirstMatchKindArt.Frames.Static ? 1 : 2); frame++)
            {
                var sp = AshAndIron.Game.FirstMatchKindArt.Build(kind, AshAndIron.Game.FirstMatchKindArt.Elf, frame); True(sp != null && sp.name != "ai095-placeholder", kind + " frame " + frame + " painted");
                int team = 0; var grey = new HashSet<int>();
                foreach (var px in sp.texture.GetPixels32()) { if (px.a == 0) continue; if (tones.Contains(new Color32(px.r, px.g, px.b, 255))) team++; grey.Add((px.r * 3 + px.g * 6 + px.b) / 10 / 16); }
                True(team >= 8, kind + " frame " + frame + " shows >= 8 team px (" + team + ")"); True(grey.Count >= 4, kind + " frame " + frame + " reads in grayscale (" + grey.Count + " grey bands)");
            }
        }
    }

    // mend_heals_three_lowest_25hp (race-rules.ts:43, match.ts:1843-1848): the Druid heals up to three wounded own land units within 112 px, lowest HP
    // fraction first (ties by id), 25 HP each capped at max HP; ships, enemies and units beyond 112 px are skipped; nobody wounded refuses with no cooldown.
    private static void VerifyAi161dMend()
    {
        True(File.ReadAllText("../src/shared/race-rules.ts").Contains("support: { name: 'Mend', description: 'Restore up to 25 HP to each of three wounded allies.', cooldown: 280, radius: 112, bonus: 25 }"), "race-rules.ts Mend");
        var a = FirstMatchAbilities.Of(FirstMatchRaces.Druid); Equal("Mend 280 0 112 25", a.Name + " " + a.Cooldown + " " + a.Duration + " " + a.Radius + " " + a.Bonus, "Mend row");
        var s = RaceArena(FirstMatchRaces.Elf, MatchSetup.Orc); var druid = D161Unit(s, 50, 0, FirstMatchRaces.Druid, 10, 13, "Stop");
        // id: kind, cell, hp -> fraction. 51 .24, 52 .29, 53 .18, 54 .85, 55 (128 px, out) .09, 56 enemy, 57 Grove Tender .55 (4th lowest), 58 full.
        var plan = new (int id, int team, string kind, int x, int y, int hp)[] { (51, 0, FirstMatchRaces.Bladedancer, 11, 13, 20), (52, 0, FirstMatchRaces.ThornGuard, 12, 13, 30), (53, 0, FirstMatchRaces.SylvanArcher, 10, 15, 10),
            (54, 0, FirstMatchRaces.Bladedancer, 11, 14, 70), (55, 0, FirstMatchRaces.SylvanArcher, 14, 13, 5), (56, 1, "Grunt", 9, 12, 5), (57, 0, FirstMatchRaces.GroveTender, 9, 14, 30), (58, 0, FirstMatchRaces.ThornGuard, 9, 13, 102) };
        foreach (var p in plan) { var u = D161Unit(s, p.id, p.team, p.kind, p.x, p.y, "Stop"); u.hp = p.hp; } Refog(s);
        var card = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(50) }); Equal("MEND", card.Slots[1], "the Druid card carries MEND"); Equal("MEND", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext { Selection = L(50) }, card, "MEND"), "one-word label");
        Equal("", AshAndIron.Game.FirstMatchCommandCard.CastUnitAbility(s, L(50)), "one tap mends"); Equal(280, FirstMatchAbilities.CooldownLeft(s, druid), "cooldown 280"); False(FirstMatchAbilities.IsActive(s, druid), "an instant: no window");
        var hp = new List<string>(); foreach (var p in plan) hp.Add(p.id + ":" + FirstMatchSimulation.Find(s, p.id).hp);
        Equal("51:45,52:55,53:35,54:70,55:5,56:5,57:30,58:102", string.Join(",", hp), "the three lowest fractions in reach (53, 51, 52) gain 25; the rest are untouched");
        // Capped at max HP; the Druid itself counts as an ally.
        var c = RaceArena(FirstMatchRaces.Elf, MatchSetup.Orc); var d2 = D161Unit(c, 50, 0, FirstMatchRaces.Druid, 10, 13, "Stop"); var bd = D161Unit(c, 51, 0, FirstMatchRaces.Bladedancer, 11, 13, "Stop"); bd.hp -= 10; d2.hp -= 4; Refog(c);
        Equal("", FirstMatchAbilities.TryCast(c, 0, 50, out _), "mend near-full allies"); Equal(FirstMatchRaces.MaxHp(FirstMatchRaces.Bladedancer) + " " + FirstMatchRaces.MaxHp(FirstMatchRaces.Druid), bd.hp + " " + d2.hp, "capped at max HP, the caster included");
        // Nobody wounded: refused, no cooldown, state unchanged, the notice names it.
        var n = RaceArena(FirstMatchRaces.Elf, MatchSetup.Orc); D161Unit(n, 50, 0, FirstMatchRaces.Druid, 10, 13, "Stop"); D161Unit(n, 51, 0, FirstMatchRaces.Bladedancer, 11, 13, "Stop"); var far = D161Unit(n, 52, 0, FirstMatchRaces.Bladedancer, 14, 13, "Stop"); far.hp = 1; Refog(n);
        string before = JsonUtility.ToJson(n); FirstMatchAbilities.TryCast(n, 0, 50, out var why); Equal(FirstMatchAbilities.NoWounded, why, "nobody wounded within 112 px"); Equal(before, JsonUtility.ToJson(n), "the refusal spends nothing");
        Equal("No wounded ally within reach.", AshAndIron.Game.FirstMatchCommandCard.CastUnitAbility(n, 50), "the refusal names it");
    }

    private static void VerifySteadyAim()
    {
        var a = FirstMatchAbilities.Of(FirstMatchRaces.ForestSentinel);
        True(a != null && a.Name == "Steady Aim" && a.Cooldown == 300 && a.Duration == 100 && a.Bonus == 3 && a.Lasts == FirstMatchAbilities.LastsOwnHits, "Steady Aim: Phaser cooldown 300, 100 ticks, +3 on own hits (1:1 ticks)");
        foreach (Role role in Enum.GetValues(typeof(Role))) { var k = FirstMatchRaces.Kind(FirstMatchRaces.Elf, role); bool has = k == FirstMatchRaces.ForestSentinel || k == FirstMatchRaces.Druid || k == FirstMatchRaces.FaelarSwiftwind || k == FirstMatchRaces.AelindraMoonwhisper; Equal(has, FirstMatchAbilities.Has(k), k + (has ? " has" : " has no") + " ability (AI-161d: Mend, Windstride, Moonshot)"); }

        // A Forest Sentinel shoots a Footman (armor 3) four cells away: 27 - 3 = 24 per arrow, 27 while Steady Aim holds.
        AshAndIron.Game.MatchState Range(out AshAndIron.Game.MatchUnit target)
        {
            var r = Arena(); r.seats = FirstMatchRaces.SeatsFor(new MatchSetup { playerRace = FirstMatchRaces.Elf, opponentRace = MatchSetup.Human });
            Troop(r, 40, 0, FirstMatchRaces.ForestSentinel, 10, 13, "Stop"); target = Troop(r, 41, 1, "Footman", 14, 13, "Stop"); target.hp = 5000;
            Accept(r, 0, 40, "Attack", 14, 13, 41); return r;
        }
        List<(int tick, int drop)> Shots(AshAndIron.Game.MatchState r, AshAndIron.Game.MatchUnit target, int ticks)
        {
            var list = new List<(int, int)>();
            for (int i = 0; i < ticks; i++) { int hp = target.hp; FirstMatchSimulation.Step(r, NoThink); if (target.hp != hp) list.Add((r.tick, hp - target.hp)); }
            return list;
        }
        var plain = Range(out var pt); var baseline = Shots(plain, pt, 120);
        True(baseline.Count >= 4 && baseline.TrueForAll(h => h.drop == 24), "without Steady Aim every arrow deals 24 (" + baseline.Count + " arrows)");

        var s = Range(out var target); string before = JsonUtility.ToJson(s);
        FirstMatchAbilities.TryCast(s, 1, 40, out var why); Equal(FirstMatchAbilities.CastNotOwn, why, "the other seat cannot cast it"); Equal(before, JsonUtility.ToJson(s), "refusal is a no-op");
        var card = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(40) });
        Equal("STEADY AIM", card.Slots[1], "steady_aim: the button takes the free upper slot 1"); Equal("STEADY AIM", card.UnitAbility, "the card names it");
        Equal("RETREAT|ATTACK|ATTACK MOVE|MOVE|STOP|", card.Slots[0] + "|" + card.Slots[4] + "|" + card.Slots[5] + "|" + card.Slots[6] + "|" + card.Slots[3] + "|" + card.Slots[7], "pinned slots (AI-453: STOP in slot 3, slot 7 empty for an army)");
        Equal("STEADY\nAIM", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext { Selection = L(40) }, card, card.Slots[1]), "ready label");
        Equal("", CardOf(s, new AshAndIron.Game.CardContext { Selection = L(41) }).UnitAbility, "a Footman has no ability button");
        int cast = s.tick; Equal("", AshAndIron.Game.FirstMatchCommandCard.CastUnitAbility(s, L(40)), "one tap casts");
        Equal(300, FirstMatchAbilities.CooldownLeft(s, FirstMatchSimulation.Find(s, 40)), "cooldown 300"); Equal(cast + 100, FirstMatchAbilities.ActiveUntil(s, FirstMatchSimulation.Find(s, 40)), "active 100 ticks");
        Equal("STEADY\nACTIVE", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext { Selection = L(40) }, card, card.Slots[1]), "active label");
        before = JsonUtility.ToJson(s); Equal("Steady Aim is on cooldown.", AshAndIron.Game.FirstMatchCommandCard.CastUnitAbility(s, L(40)), "a second tap is refused"); Equal(before, JsonUtility.ToJson(s), "cooldown refusal is a no-op");

        // Save round trip in the window: the copy continues identically.
        var early = Shots(s, target, 40); var copy = Clone(s); var copyTarget = FirstMatchSimulation.Find(copy, 41);
        Equal(cast + 100, FirstMatchAbilities.ActiveUntil(copy, FirstMatchSimulation.Find(copy, 40)), "the window survives a save");
        var late = Shots(s, target, 200); var copyLate = Shots(copy, copyTarget, 200);
        Equal(string.Join(",", late), string.Join(",", copyLate), "the loaded copy deals the same hits"); Equal(JsonUtility.ToJson(s), JsonUtility.ToJson(copy), "and ends in the same state");
        var all = new List<(int tick, int drop)>(early); all.AddRange(late);
        int boosted = 0, plainHits = 0;
        foreach (var h in all) { if (h.tick < cast + 100) { Equal(27, h.drop, "arrow at tick " + h.tick + " in the window deals 27"); boosted++; } else { Equal(24, h.drop, "arrow at tick " + h.tick + " after expiry deals 24"); plainHits++; } }
        True(boosted >= 3 && plainHits >= 3, "steady_aim: hits during (" + boosted + ") and after (" + plainHits + ") the window");
        Equal("STEADY\n" + ((cast + 300 - s.tick + 19) / 20) + "s", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext { Selection = L(40) }, card, card.Slots[1]), "cooling label shows seconds");
        while (s.tick < cast + 299) FirstMatchSimulation.Step(s, NoThink);
        FirstMatchAbilities.TryCast(s, 0, 40, out why); Equal(FirstMatchAbilities.CastCooldown, why, "still cooling at +299");
        FirstMatchSimulation.Step(s, NoThink); Equal("", FirstMatchAbilities.TryCast(s, 0, 40, out _), "ready again at +300");
        // An arrow in flight keeps its shooter's window (Phaser's missile holds the attacker); the timer goes once nothing is left.
        var sentinel = FirstMatchSimulation.Find(s, 40); s.missiles.list.Add(new MatchMissile { attacker = 40, team = 0, kind = FirstMatchRaces.ForestSentinel, target = 41, arrives = s.tick + 3 });
        sentinel.hp = 0; FirstMatchAbilities.Tick(s); Equal(1, s.abilities.timers.Count, "the timer stays while its arrow flies");
        Equal(3, FirstMatchAbilities.HitBonus(s, 40, FirstMatchRaces.ForestSentinel, target), "the arrow still lands with +3");
        s.missiles.list.Clear(); FirstMatchAbilities.Tick(s); Equal(0, s.abilities.timers.Count, "then it is dropped");
        Equal(0, FirstMatchAbilities.HitBonus(plain, 40, FirstMatchRaces.ForestSentinel, pt), "no block, no bonus");
    }

    // AI-366: render progress after a diagonal step glides over Pace + debt ticks (no stall); a straight step is the old formula.
    private static void VerifyRenderDiagonalMonotonic()
    {
        int pace = FirstMatchRaces.PaceOf(FirstMatchRaces.Footman), debt = FirstMatchSimulation.DiagonalDebt(pace);
        True(debt > 0, "diagonal debt exists");
        float prev = -1f; int stalled = 0;
        for (int m = -debt; m < pace; m++) for (int q = 0; q < 4; q++)
        {
            float f = q / 4f, p = AshAndIron.Game.FirstMatchRuntime.StepProgress(m, f, pace, debt);
            True(p > prev, "diagonal glide strictly increasing at movement " + m + " frac " + f); prev = p;
            if (Mathf.Clamp01((m + f) / pace) <= 0f) stalled++;
        }
        True(AshAndIron.Game.FirstMatchRuntime.StepProgress(-debt, 0f, pace, debt) == 0f && AshAndIron.Game.FirstMatchRuntime.StepProgress(pace, 0f, pace, debt) == 1f, "glide spans 0 to 1");
        True(stalled >= debt * 4, "the old formula stood still for the debt ticks");
        for (int m = 0; m < pace; m++) True(AshAndIron.Game.FirstMatchRuntime.StepProgress(m, .5f, pace, 0) == Mathf.Clamp01((m + .5f) / pace), "straight step unchanged");
    }

    // AI-362: the five renamed kinds are the rule names, and an older save naming them still loads under the new names.
    private static void VerifyRenamedKinds()
    {
        Equal("Durgan Stoneheart|Aelindra Dawnsong|Elder Hall|Seed Grove|Dawn Sanctuary", string.Join("|", FirstMatchRaces.ThorinStoneheart, FirstMatchRaces.AelindraMoonwhisper, FirstMatchRaces.AncientGrove, FirstMatchRaces.SacredTree, FirstMatchRaces.MoonSanctuary), "renamed kind names");
        Equal("{\"kind\":\"Elder Hall\"} Durgan Stoneheart Aelindra Dawnsong Seed Grove Dawn Sanctuary", AshAndIron.Game.MatchSaveStore.MigrateNames("{\"kind\":\"Ancient Grove\"} Thorin Stoneheart Aelindra Moonwhisper Sacred Tree Moon Sanctuary"), "old save names migrate");
    }
}

// AI-161b developer tool: a native-pixel contact sheet of every Elf kind (frames 0 and 1, 3x nearest) with a grayscale copy below,
// written to <repo>/.tmp/ai161b/elf-kinds.png. Never runs in the fixtures.
public static class FirstMatchElfArtPreview
{
    public static void Render()
    {
        var kinds = new List<string>(); foreach (Role role in Enum.GetValues(typeof(Role))) kinds.Add(FirstMatchRaces.Kind(FirstMatchRaces.Elf, role));
        kinds.AddRange(new[] { "Archer", "Knight", "Archery Range" }); // painted Human references
        var sprites = new List<Sprite>();
        foreach (var k in kinds) { AshAndIron.Game.FirstMatchKindArt.TryGet(k, out var e); int frames = e == null || e.Mode == AshAndIron.Game.FirstMatchKindArt.Frames.Static ? 1 : 2; for (int f = 0; f < frames; f++) sprites.Add(AshAndIron.Game.FirstMatchKindArt.Build(k, AshAndIron.Game.FirstMatchKindArt.Elf, f)); }
        const int S = 3, Cell = 80, Cols = 10; int rows = (sprites.Count + Cols - 1) / Cols, W = Cols * Cell * S, H = rows * Cell * S * 2;
        var px = new Color32[W * H]; var bg = new Color32(70, 96, 62, 255); for (int i = 0; i < px.Length; i++) px[i] = bg;
        for (int i = 0; i < sprites.Count; i++)
        {
            var sp = sprites[i]; if (sp == null) continue; var tex = sp.texture; var src = tex.GetPixels32(); int tw = tex.width, th = tex.height;
            for (int pass = 0; pass < 2; pass++)
            {
                int ox = (i % Cols) * Cell * S + (Cell - tw) / 2 * S, oy = H - ((i / Cols) + pass * rows + 1) * Cell * S + 2 * S; // bottom-left origin
                for (int y = 0; y < th; y++) for (int x = 0; x < tw; x++)
                {
                    var c = src[y * tw + x]; if (c.a == 0) continue;
                    if (pass == 1) { byte g = (byte)((c.r * 3 + c.g * 6 + c.b) / 10); c = new Color32(g, g, g, 255); }
                    for (int dy = 0; dy < S; dy++) for (int dx = 0; dx < S; dx++) { int X = ox + x * S + dx, Y = oy + y * S + dy; if (X >= 0 && Y >= 0 && X < W && Y < H) px[Y * W + X] = c; }
                }
            }
        }
        var outTex = new Texture2D(W, H, TextureFormat.RGBA32, false); outTex.SetPixels32(px); outTex.Apply();
        var dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".tmp", "ai161b")); Directory.CreateDirectory(dir);
        File.WriteAllBytes(Path.Combine(dir, "elf-kinds.png"), outTex.EncodeToPNG());
        Debug.Log("AI161B_ELF_PREVIEW_WRITTEN " + dir + " sprites=" + sprites.Count);
    }
}

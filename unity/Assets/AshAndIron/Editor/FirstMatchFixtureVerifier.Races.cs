using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-161p: the race foundation fixtures, and the hooks the race cards fill in their own files (FirstMatchFixtureVerifier.Dwarf.cs,
// .Elf.cs, .Undead.cs): each implements its partial method, runs its fixtures and appends its marker keys (" dwarf_rows=1 ...").
public static partial class FirstMatchFixtureVerifier
{
    private static partial void VerifyDwarfCard(System.Text.StringBuilder keys);
    private static partial void VerifyElfCard(System.Text.StringBuilder keys);
    private static partial void VerifyUndeadCard(System.Text.StringBuilder keys);

    // AI-161c: a kind the Human or the Orc table fields (shared ids included); later races' kinds are checked by their own cards.
    private static bool HumanOrcKind(string kind) { var r = FirstMatchRaces.RoleOf(kind); return r != null && (FirstMatchRaces.Kind(FirstMatchRaces.Human, r.Value) == kind || FirstMatchRaces.Kind(FirstMatchRaces.Orc, r.Value) == kind); }

    // Runs the race cards' fixtures; returns their marker keys (empty until a card lands).
    private static string RaceCardKeys(IReadOnlyDictionary<string, int> naturalScoutTicks, IReadOnlyDictionary<string, HeldTuning> heldTuning)
    {
        var keys = new System.Text.StringBuilder();
        Timed(VerifyDwarfCard, keys); Timed(VerifyElfCard, keys); Timed(VerifyUndeadCard, keys);
        Timed(VerifyAi161dRaceHeroAbilities); keys.Append(" race_hero_abilities=1"); // AI-161d
        Timed(VerifyAi161fComputer, keys); // AI-161f
        Timed(VerifyComputerHeroCasts, keys); // AI-228
        Timed(VerifyComputerPathfinder, keys); // AI-264
        Timed(VerifyStateHash, keys); // AI-217
        Timed(VerifyAi219Portable, keys); // AI-219
        Timed(VerifyTableExport, keys); // AI-220
        Timed(VerifyReplay, keys); // AI-221
        Timed(VerifyTwoSeats, keys); // AI-222
        Timed(VerifyComputerMemorySection, keys); // AI-353b
        Timed(VerifyComputerMemory, keys); // AI-353c
        Timed(VerifyComputerSoftTarget, keys); // AI-353d
        Timed(VerifyComputerScout, keys); // AI-353e
        Timed(() => VerifyComputerTuning(keys, naturalScoutTicks, heldTuning), nameof(VerifyComputerTuning)); Timed(VerifyComputerDeterminism, keys); // AI-353f
        Timed(VerifyEasyCurve, keys); // AI-390
        Timed(VerifyEasyHallGrace, keys); // AI-501
        Timed(VerifyEasyArmyCap, keys); // AI-404
        Timed(VerifyCommandQueue, keys); // AI-223
        Timed(VerifyDeterminismLint, keys); // AI-229
        Timed(VerifyHeroSpawn, keys); // AI-263
        Timed(VerifyElfAmbush, keys); // AI-261
        Timed(VerifyHudFollowups, keys); // AI-259
        Timed(VerifyMatchViewSeam, keys); // AI-249
        Timed(VerifyRuntimeOnView, keys); // AI-250a
        Timed(VerifyQuantumShadow, keys); // AI-250b
        Timed(VerifyOnlineLobby, keys); // AI-253a
        Timed(VerifyHeroData, keys); // AI-301a
        Timed(VerifyHeroLoadout, keys); // AI-301b
        Timed(VerifyHeroProfile, keys); // AI-301f
        return keys.ToString();
    }

    // ---- AI-161d helpers: an Arena whose two halls (ids 1 and 7) are the given races' headquarters, so RaceOf reads them. ----
    private static AshAndIron.Game.MatchState RaceArena(string player, string opponent)
    {
        var s = Arena(); s.seats = FirstMatchRaces.SeatsFor(new MatchSetup { playerRace = player, opponentRace = opponent });
        foreach (var u in s.units) { if (u.id == 1) u.kind = FirstMatchRaces.Kind(player, Role.Headquarters); if (u.id == 7) u.kind = FirstMatchRaces.Kind(opponent, Role.Headquarters); }
        foreach (var u in s.buildings) { if (u.id == 1) u.kind = FirstMatchRaces.Kind(player, Role.Headquarters); if (u.id == 7) u.kind = FirstMatchRaces.Kind(opponent, Role.Headquarters); }
        Equal(player + "," + opponent, FirstMatchRaces.RaceOf(s, 0) + "," + FirstMatchRaces.RaceOf(s, 1), "race arena seats"); Refog(s); return s;
    }

    // The first damage `attacker` (of `team`) deals to `victim` (set to 1000 HP) under an Attack order; 0 if none within 80 steps.
    private static int D161Strike(AshAndIron.Game.MatchState m, int team, int attacker, int victim)
    {
        AshAndIron.Game.MatchUnit v = FirstMatchSimulation.Find(m, victim) ?? m.buildings.Find(b => b.id == victim); v.hp = 1000;
        Accept(m, team, attacker, "Attack", v.x, v.y, victim); for (int i = 0; i < 80 && v.hp == 1000; i++) FirstMatchSimulation.Step(m, NoThink); return 1000 - v.hp;
    }

    private static AshAndIron.Game.MatchUnit D161Unit(AshAndIron.Game.MatchState s, int id, int team, string kind, int x, int y, string order = "Idle") => Troop(s, id, team, kind, x, y, order);

    // race_hero_abilities (Phaser race-rules.ts:35-52, match.ts:393-394, 1805-1808, 1849-1854, 1891-1896, 1955-1986, economy.ts:57): the six
    // later-race heroes cast their race skill (not War Cry / Arrow Storm) through the shared ability layer and button; Deadeye, War Cry and Iron
    // Will stay Human / Orc only; Stoneheart Aura +3 armor, Siege Command +12 vs structures, Moonshot +5 and +24 range, Windstride +20% pace,
    // Grave Chill three nearest visible enemies at 28 power, Grave Might +5 and 18 HP per kill.
    private static void VerifyAi161dRaceHeroAbilities()
    {
        var rules = ReadFixtureSource("../src/shared/race-rules.ts");
        foreach (var line in new[] { "vanguard: { name: 'Stoneheart Aura', description: '+3 armor for allies nearby for 6 seconds.', cooldown: 300, radius: 128, duration: 120, bonus: 3 }",
            "pathfinder: { name: 'Siege Command', description: 'Nearby siege cannons gain +12 building damage for 7 seconds.', cooldown: 320, radius: 152, duration: 140, bonus: 12 }",
            "pathfinder: { name: 'Moonshot', description: '+5 attack damage and +24 range for 6 seconds.', cooldown: 300, radius: 0, duration: 120, bonus: 5 }",
            "vanguard: { name: 'Windstride', description: 'Nearby troops move 20% faster for 5 seconds.', cooldown: 280, radius: 128, duration: 100, bonus: 0.2 }",
            "pathfinder: { name: 'Grave Chill', description: 'Strike up to three visible enemies with frost.', cooldown: 260, radius: 115, bonus: 28 }",
            "vanguard: { name: 'Grave Might', description: '+5 damage for 5 seconds. Kills restore 18 HP.', cooldown: 280, radius: 0, duration: 100, bonus: 5 }" })
            True(rules.Contains(line), "race-rules.ts: " + line);
        True(File.ReadAllText("../src/server/match.ts").Contains("const classic = race === 'human' || race === 'orc'"), "match.ts: Deadeye / War Cry are classic only");
        // kind | name | cooldown duration radius bonus | lasts
        foreach (var row in new[] { FirstMatchRaces.ThorinStoneheart + "|Stoneheart Aura|300 120 128 3|" + FirstMatchAbilities.LastsArmorAura, FirstMatchRaces.BrommThunderforge + "|Siege Command|320 140 152 12|" + FirstMatchAbilities.LastsSiegeAura,
            FirstMatchRaces.AelindraMoonwhisper + "|Moonshot|300 120 0 5|" + FirstMatchAbilities.LastsOwnHitsReach, FirstMatchRaces.FaelarSwiftwind + "|Windstride|280 100 128 20|" + FirstMatchAbilities.LastsSpeedAura,
            FirstMatchRaces.Malachar + "|Grave Chill|260 0 115 28|", FirstMatchRaces.Vorrak + "|Grave Might|280 100 0 5|" + FirstMatchAbilities.LastsOwnHitsKillHeal })
        {
            var p = row.Split('|'); var a = FirstMatchAbilities.Of(p[0]); True(a != null && FirstMatchRaces.IsHero(p[0]), p[0] + " is a hero with a race skill");
            Equal(p[1] + "|" + p[2] + "|" + p[3], a.Name + "|" + a.Cooldown + " " + a.Duration + " " + a.Radius + " " + a.Bonus + "|" + a.Lasts, p[0] + " skill row (Phaser ticks 1:1)");
        }
        foreach (var race in new[] { FirstMatchRaces.Human, FirstMatchRaces.Orc }) foreach (var role in new[] { Role.Vanguard, Role.Pathfinder }) False(FirstMatchAbilities.Has(FirstMatchRaces.Kind(race, role)), race + " " + role + " keeps War Cry / Arrow Storm");

        // Passives: Deadeye and War Cry for a Human / Orc attacker, Iron Will for a Human / Orc Vanguard target only.
        var x = RaceArena(FirstMatchRaces.Dwarf, MatchSetup.Orc); var grunt = D161Unit(x, 61, 1, "Grunt", 20, 20);
        Equal(0, FirstMatchHeroes.PassiveBonus(x, 0, FirstMatchRaces.BrommThunderforge, grunt), "no Deadeye for Bromm"); Equal(0, FirstMatchHeroes.PassiveBonus(x, 0, FirstMatchRaces.AelindraMoonwhisper, grunt), "no Deadeye for Aelindra");
        Equal(FirstMatchHeroes.DeadeyeBonus, FirstMatchHeroes.PassiveBonus(x, 0, "Nera the Pathfinder", grunt), "Nera keeps Deadeye");
        foreach (var v in new[] { FirstMatchRaces.ThorinStoneheart, FirstMatchRaces.FaelarSwiftwind, FirstMatchRaces.Vorrak }) Equal(0, FirstMatchHeroes.PassiveBonus(x, 1, "Grunt", new AshAndIron.Game.MatchUnit { kind = v, team = 0 }), v + " has no Iron Will");
        Equal(-FirstMatchHeroes.IronWillReduction, FirstMatchHeroes.PassiveBonus(x, 1, "Grunt", new AshAndIron.Game.MatchUnit { kind = "Aldren the Warden", team = 0 }), "Aldren keeps Iron Will");

        // Stoneheart Aura: the hero button is the race skill; FirstMatchHeroes.TryCast routes to it; allied troops within 128 px take 3 less.
        var s = RaceArena(FirstMatchRaces.Dwarf, MatchSetup.Orc); var thorin = D161Unit(s, 60, 0, FirstMatchRaces.ThorinStoneheart, 10, 13); var ib = D161Unit(s, 62, 0, FirstMatchRaces.Ironbreaker, 12, 13);
        D161Unit(s, 61, 1, "Grunt", 13, 13); var far = D161Unit(s, 63, 0, FirstMatchRaces.Ironbreaker, 15, 9); var delver = D161Unit(s, 64, 0, FirstMatchRaces.Delver, 11, 14); Refog(s);
        var card = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(60) });
        Equal("STONEHEART AURA|STONEHEART AURA|60", card.Slots[1] + "|" + card.UnitAbility + "|" + card.Hero, "Durgan's card: the race skill in slot 1, no WAR CRY");
        Equal("STONEHEART\nAURA", AshAndIron.Game.FirstMatchCommandCard.Label(s, new AshAndIron.Game.CardContext { Selection = L(60) }, card, card.Slots[1]), "ready label");
        Equal(0, FirstMatchAbilities.ArmorAura(s, ib), "no aura before the cast");
        var plain = Clone(s); int baseline = D161Strike(plain, 1, 61, 62); { int q = 1000; Equal(FirstMatchCombat.ApplyHit("Grunt", FirstMatchRaces.Ironbreaker, ref q, 0), baseline, "baseline Grunt hit on an Ironbreaker"); }
        Equal("", FirstMatchHeroes.TryCast(s, 0, 60, thorin.x, thorin.y, out var why), "Durgan casts through FirstMatchHeroes.TryCast (" + why + ")");
        Equal(300, FirstMatchAbilities.CooldownLeft(s, thorin), "cooldown 300"); Equal(s.tick + 120, FirstMatchAbilities.ActiveUntil(s, thorin), "120 ticks"); Equal(0, FirstMatchHeroes.CooldownLeft(s, 0), "no War Cry cooldown"); False(FirstMatchHeroes.WarCryActive(s, 0), "no War Cry");
        Equal(3, FirstMatchAbilities.ArmorAura(s, ib), "an Ironbreaker 64 px away gets +3"); Equal(3, FirstMatchAbilities.ArmorAura(s, thorin), "the hero itself too");
        Equal(0, FirstMatchAbilities.ArmorAura(s, far), "an Ironbreaker 160 px away does not"); Equal(0, FirstMatchAbilities.ArmorAura(s, delver), "a worker does not"); Equal(0, FirstMatchAbilities.ArmorAura(s, FirstMatchSimulation.Find(s, 61)), "an enemy does not");
        Equal(Math.Max(1, baseline - 3), D161Strike(s, 1, 61, 62), "the Grunt's hit on the aura'd Ironbreaker is 3 lower");
        Equal("ability_cooldown", Cast(s, 0, 60, thorin.x, thorin.y), "a second cast waits for the cooldown");

        // Siege Command: an allied Siege Cannon within 152 px of Bromm deals +12 to a structure, not to a unit.
        var c = RaceArena(FirstMatchRaces.Dwarf, MatchSetup.Orc); D161Unit(c, 60, 0, FirstMatchRaces.BrommThunderforge, 9, 9, "Stop"); D161Unit(c, 63, 0, FirstMatchRaces.SiegeCannon, 11, 9, "Stop");
        D161Unit(c, 64, 0, FirstMatchRaces.SiegeCannon, 14, 9, "Stop"); var barracks = Producer(c, 70, 1, "War Barracks", 15, 9); var gu = D161Unit(c, 61, 1, "Grunt", 12, 10, "Stop"); Refog(c);
        var cplain = Clone(c); int sb = D161Strike(cplain, 0, 63, 70); { int q = 1000; Equal(FirstMatchCombat.ApplyHit(FirstMatchRaces.SiegeCannon, "War Barracks", ref q, 0), sb, "baseline cannon hit on a building"); }
        Equal("", Cast(c, 0, 60, 9, 9), "Bromm casts Siege Command"); Equal(320, FirstMatchAbilities.CooldownLeft(c, FirstMatchSimulation.Find(c, 60)), "cooldown 320");
        Equal(12, FirstMatchAbilities.SiegeAura(c, 63, FirstMatchRaces.SiegeCannon, barracks), "+12 for the cannon 64 px away"); Equal(0, FirstMatchAbilities.SiegeAura(c, 64, FirstMatchRaces.SiegeCannon, barracks), "none 160 px away");
        Equal(0, FirstMatchAbilities.SiegeAura(c, 63, FirstMatchRaces.SiegeCannon, gu), "none against a unit"); Equal(0, FirstMatchAbilities.SiegeAura(c, 60, FirstMatchRaces.BrommThunderforge, barracks), "none for the hero's own shots");
        Equal(sb + 12, D161Strike(c, 0, 63, 70), "the commanded cannon's shell lands 12 harder");

        // Moonshot: +5 on Aelindra's hits and +24 range for 120 ticks; no Deadeye.
        var m = RaceArena(FirstMatchRaces.Elf, MatchSetup.Orc); var ael = D161Unit(m, 60, 0, FirstMatchRaces.AelindraMoonwhisper, 10, 13, "Stop"); var fm = D161Unit(m, 61, 1, "Grunt", 16, 13, "Stop"); Refog(m);
        int Reach(AshAndIron.Game.MatchState st, AshAndIron.Game.MatchUnit u) => FirstMatchProgression.RangeBonus(st, u.team, u.kind) + FirstMatchAbilities.ReachBonus(st, u);
        False(FirstMatchCombat.InReach(ael.kind, ael.x, ael.y, fm.kind, fm.x, fm.y, Reach(m, ael)), "192 px is beyond 165 + radius");
        Equal("", Cast(m, 0, 60, 10, 13), "Aelindra casts Moonshot"); Equal(24, FirstMatchAbilities.ReachBonus(m, ael), "+24 range"); Equal(5, FirstMatchAbilities.HitBonus(m, 60, ael.kind, fm), "+5 on her hits");
        True(FirstMatchCombat.InReach(ael.kind, ael.x, ael.y, fm.kind, fm.x, fm.y, Reach(m, ael)), "189 + radius reaches 192 px");
        { int q = 1000; int b0 = FirstMatchCombat.ApplyHit(ael.kind, "Grunt", ref q, 0); Equal(b0 + 5, D161Strike(m, 0, 60, 61), "the Moonshot arrow deals +5 (no Deadeye)"); }
        m.tick += 200; Equal(0, FirstMatchAbilities.ReachBonus(m, ael), "the range bonus ends after 120 ticks");

        // Windstride: +20% pace for allied land troops within 128 px of Faelar (the hero included), never workers.
        var w = RaceArena(FirstMatchRaces.Elf, MatchSetup.Orc); var fae = D161Unit(w, 60, 0, FirstMatchRaces.FaelarSwiftwind, 8, 9); var near = D161Unit(w, 62, 0, FirstMatchRaces.Bladedancer, 10, 9);
        var wfar = D161Unit(w, 63, 0, FirstMatchRaces.Bladedancer, 13, 9); var tender = D161Unit(w, 64, 0, FirstMatchRaces.GroveTender, 8, 10); Refog(w); w.tick = 1000; // away from tick 0, whose -1 predecessor truncates
        var wplain = Clone(w); Equal("", Cast(w, 0, 60, 8, 9), "Faelar casts Windstride"); Equal(280, FirstMatchAbilities.CooldownLeft(w, fae), "cooldown 280");
        int Sum(AshAndIron.Game.MatchState st, AshAndIron.Game.MatchUnit u) { int keep = st.tick, n = 0; for (int t = keep; t < keep + 100; t++) { st.tick = t; n += FirstMatchAbilities.SpeedStep(st, u); } st.tick = keep; return n; }
        Equal("20,20,0,0", Sum(w, fae) + "," + Sum(w, near) + "," + Sum(w, wfar) + "," + Sum(w, tender), "20 extra movement ticks in the 100-tick window for the hero and a Bladedancer 64 px away; none at 160 px or for a worker");
        Accept(w, 0, 60, "Move", 16, 9, 0); Accept(wplain, 0, 60, "Move", 16, 9, 0);
        for (int i = 0; i < 40; i++) { FirstMatchSimulation.Step(w, NoThink); FirstMatchSimulation.Step(wplain, NoThink); }
        True(FirstMatchSimulation.Find(w, 60).x > FirstMatchSimulation.Find(wplain, 60).x, "Faelar walks farther in 40 ticks with Windstride (" + FirstMatchSimulation.Find(w, 60).x + " vs " + FirstMatchSimulation.Find(wplain, 60).x + ")");

        // Grave Chill: the three nearest visible enemies within 115 px take 28 - armor; a cast with nobody in reach is refused for free.
        var g = RaceArena(FirstMatchRaces.Undead, MatchSetup.Orc); var mal = D161Unit(g, 60, 0, FirstMatchRaces.Malachar, 10, 13, "Stop");
        foreach (var (id, gx, gy) in new[] { (61, 11, 13), (62, 10, 15), (63, 12, 15), (64, 13, 13), (65, 14, 13) }) D161Unit(g, id, 1, "Grunt", gx, gy, "Stop"); Refog(g);
        var empty = RaceArena(FirstMatchRaces.Undead, MatchSetup.Orc); D161Unit(empty, 60, 0, FirstMatchRaces.Malachar, 10, 13, "Stop"); string before = JsonUtility.ToJson(empty);
        FirstMatchAbilities.TryCast(empty, 0, 60, out why); Equal(FirstMatchAbilities.NoTarget, why, "no enemy in reach refuses"); Equal(before, JsonUtility.ToJson(empty), "and changes nothing (no cooldown)");
        Equal("No visible enemy within reach.", AshAndIron.Game.FirstMatchCommandCard.CastUnitAbility(empty, 60), "the refusal names it");
        Equal("", Cast(g, 0, 60, 10, 13), "Malachar casts Grave Chill"); Equal(260, FirstMatchAbilities.CooldownLeft(g, mal), "cooldown 260");
        var hurt = new List<string>(); foreach (var id in new[] { 61, 62, 63, 64, 65 }) hurt.Add(id + ":" + (FirstMatchRaces.Of("Grunt").Hp - FirstMatchSimulation.Find(g, id).hp));
        Equal("61:25,62:25,63:25,64:0,65:0", string.Join(",", hurt), "three nearest take 28 - 3 armor; the fourth (96 px) and one beyond 115 px are spared");
        Equal(9, FirstMatchHeroes.Xp(g, 0, FirstMatchRaces.Malachar), "three skill hits give 9 XP");

        // Grave Might: +5 on Vorrak's hits for 100 ticks, and a unit he kills restores 18 HP (capped at max).
        var v2 = RaceArena(FirstMatchRaces.Undead, MatchSetup.Orc); var vor = D161Unit(v2, 60, 0, FirstMatchRaces.Vorrak, 10, 13, "Stop"); var peon = D161Unit(v2, 61, 1, "Peon", 11, 13, "Stop"); Refog(v2);
        Equal("", Cast(v2, 0, 60, 10, 13), "Vorrak casts Grave Might"); Equal(280, FirstMatchAbilities.CooldownLeft(v2, vor), "cooldown 280"); Equal(5, FirstMatchAbilities.HitBonus(v2, 60, vor.kind, peon), "+5 on his hits");
        vor.hp = 100; peon.hp = 3; Accept(v2, 0, 60, "Attack", 11, 13, 61); for (int i = 0; i < 40 && peon.hp > 0; i++) FirstMatchSimulation.Step(v2, NoThink);
        True(peon.hp <= 0, "the Peon falls"); Equal(118, vor.hp, "the kill restores 18 HP");
        var v3 = RaceArena(FirstMatchRaces.Undead, MatchSetup.Orc); var vor3 = D161Unit(v3, 60, 0, FirstMatchRaces.Vorrak, 10, 13, "Stop"); var peon3 = D161Unit(v3, 61, 1, "Peon", 11, 13, "Stop"); Refog(v3);
        Cast(v3, 0, 60, 10, 13); vor3.hp = FirstMatchProgression.MaxHp(v3, vor3) - 5; peon3.hp = 3; Accept(v3, 0, 60, "Attack", 11, 13, 61); for (int i = 0; i < 40 && peon3.hp > 0; i++) FirstMatchSimulation.Step(v3, NoThink);
        Equal(FirstMatchProgression.MaxHp(v3, vor3), vor3.hp, "the heal stops at max HP");
        // The window survives a save.
        var copy = Clone(v2); Equal(FirstMatchAbilities.ActiveUntil(v2, vor), FirstMatchAbilities.ActiveUntil(copy, FirstMatchSimulation.Find(copy, 60)), "the Grave Might window round-trips");
    }

    // race_foundation: Role.Support appended without moving any role index; the shared Support row is untrainable for Human and Orc; the
    // per-row Pace table equals the pre-AI-161p rule for every kind; Scout, Wall and Siege are role checks; five race ids are known with
    // their faction names and art ramps, but only registered races reach the lobby and a race without rows never starts.
    private static void VerifyAi161pRaceFoundation()
    {
        // Roles: append-only.
        var roles = (Role[])Enum.GetValues(typeof(Role));
        Equal(22, (int)Role.Support, "Support is appended last"); Equal(roles.Length - 1, (int)Role.Support, "nothing after Support");
        Equal("0,4,11,12,14,17,18,19,20,21", string.Join(",", new[] { (int)Role.Worker, (int)Role.Scout, (int)Role.Wall, (int)Role.Siege, (int)Role.Heavy, (int)Role.Marksman, (int)Role.Settlement, (int)Role.Port, (int)Role.Transport, (int)Role.Warship }), "existing role indices unchanged");

        // support_role_untrainable_for_human_orc
        foreach (var race in new[] { FirstMatchRaces.Human, FirstMatchRaces.Orc })
        {
            string k = FirstMatchRaces.Kind(race, Role.Support); var row = FirstMatchRaces.Of(k);
            Equal(FirstMatchRaces.SupportKind, k, race + " Support kind id");
            True(row.IsUnit && !row.IsTrainable && row.Producer == null && !row.IsStructure, race + " Support is a unit row with no producer");
            True(row.Hp == 88 && row.Damage == 0 && row.Armor == 1 && row.BaseRange == 0 && row.Radius == 9 && row.Gold == 130 && row.Ticks == 155 && row.Pace == 9, race + " Support row = Phaser support base (units.ts:16, economy.ts:86)");
            False(FirstMatchRaces.IsCombat(k), race + " Support is not a combat kind");
        }
        {
            var s = FirstMatchSimulation.NewMatch(); s.bank[0] = 5000; s.bank[1] = 5000; string before = JsonUtility.ToJson(s);
            foreach (var p in s.units) if (p.team == 0) False(FirstMatchTroops.Trains(s, p, FirstMatchRaces.SupportKind), "no Human producer trains Support (" + p.kind + ")");
            var text = FirstMatchTroops.Train(s, 0, 1, FirstMatchRaces.SupportKind, out var why);
            True(text.Length > 0 && why.Length > 0, "the Town Hall refuses Support: " + why); Equal(before, JsonUtility.ToJson(s), "a refused Support leaves the state unchanged");
            var site = new AshAndIron.Game.MatchUnit { id = 900, team = 0, kind = "Dragon Roost", hp = 100, order = "Ready" };
            False(FirstMatchTroops.Trains(s, site, FirstMatchRaces.SupportKind), "an unknown producer kind never matches the null producer");
        }

        // Per-row Pace: the pre-AI-161p expression for every kind (FirstMatchSimulation.Pace at b6e53e0).
        foreach (var kind in FirstMatchRaces.Kinds)
        {
            var r = FirstMatchRaces.RoleOf(kind); var own = FirstMatchRaces.OwnerRace(kind); if (own != null && own != FirstMatchRaces.Human && own != FirstMatchRaces.Orc) continue; // AI-161a: a later race's rows carry their own Pace
            int legacy = r == Role.Worker ? 8 : r == Role.Scout ? 5 : kind == FirstMatchRaces.Knight ? 7 : r == Role.Transport ? 7 : r == Role.Warship ? 8 : 9;
            Equal(legacy, FirstMatchRaces.PaceOf(kind), kind + " Pace from the table");
            Equal(legacy, FirstMatchSimulation.Pace(new AshAndIron.Game.MatchUnit { kind = kind }), kind + " FirstMatchSimulation.Pace reads the table");
        }
        Equal(9, FirstMatchSimulation.Pace(new AshAndIron.Game.MatchUnit { kind = "Dragon" }), "an unknown kind keeps Pace 9");

        // Role checks replace the shared-id constants.
        True(FirstMatchRaces.IsScout("Scout") && FirstMatchScout.IsScout(new AshAndIron.Game.MatchUnit { kind = "Scout" }) && !FirstMatchRaces.IsScout("Footman"), "Scout by role");
        True(FirstMatchRaces.IsWall(FirstMatchRaces.Wall) && FirstMatchWalls.IsWall(FirstMatchRaces.Wall) && !FirstMatchWalls.IsWall(FirstMatchRaces.GuardTower), "Wall by role");
        True(FirstMatchRaces.IsSiege(FirstMatchRaces.SiegeEngine) && !FirstMatchRaces.IsSiege(FirstMatchRaces.Knight), "Siege by role");
        foreach (var race in FirstMatchRaces.Races) Equal("Scout", FirstMatchRaces.Trained(null, race == FirstMatchRaces.Orc ? 1 : 0, Role.Scout), race + " seat trains the shared Scout id");

        // Five known race ids; the stubs register nothing yet.
        Equal("human,orc,dwarf,elf,undead", string.Join(",", FirstMatchRaces.AllRaceIds), "Phaser race order");
        True(string.Join(",", FirstMatchRaces.Races).StartsWith("human,orc"), "Human and Orc are registered first, a later race once its card lands");
        Equal("Valorian Crown|Bloodfang Horde|Ironbound Clans|Sylvan Covenant|Hollow Legion", string.Join("|", Array.ConvertAll(FirstMatchRaces.AllRaceIds, FirstMatchRaces.FactionName)), "protocol.ts factionNames");
        for (int i = 0; i < 5; i++) { Equal(i, FirstMatchRaces.RaceIndex(FirstMatchRaces.AllRaceIds[i]), "race index " + i); Equal(FirstMatchRaces.AllRaceIds[i], AshAndIron.Game.FirstMatchKindArt.RaceName(i), "art race name " + i); }
        Equal(0, FirstMatchRaces.RaceIndex("dragon"), "an unknown race answers Human");
        var tones = new HashSet<string>();
        for (int i = 0; i < 5; i++) tones.Add(string.Join(";", Array.ConvertAll(AshAndIron.Game.FirstMatchKindArt.TeamTones(i), c => c.ToString())));
        Equal(5, tones.Count, "five distinct team ramps");

        // Setup: five choices, Human and Orc offered; a race without rows is refused and never stored.
        True(string.Join(",", AshAndIron.Game.FirstMatchSetup.Offered()).StartsWith("human,orc"), "the lobby offers the registered races");
        foreach (var race in new[] { FirstMatchRaces.Dwarf, FirstMatchRaces.Elf, FirstMatchRaces.Undead })
        {
            if (FirstMatchRaces.IsRace(race)) continue; // AI-161a/b/c: a landed race is playable (its own card fixtures)
            True(AshAndIron.Game.FirstMatchSetup.Soon(race) && !AshAndIron.Game.FirstMatchSetup.Selectable(race), race + " is coming soon");
            True(AshAndIron.Game.FirstMatchSetup.Start(new MatchSetup { playerRace = race }, out var toast) == null && toast == AshAndIron.Game.FirstMatchSetup.RaceSoonToast, race + " player does not start");
            True(AshAndIron.Game.FirstMatchSetup.Start(new MatchSetup { opponentRace = race }, out toast) == null && toast == AshAndIron.Game.FirstMatchSetup.RaceSoonToast, race + " opponent does not start");
            var store = new AshAndIron.Game.MemorySetupStore(); AshAndIron.Game.FirstMatchSetup.Store(store, new MatchSetup { playerRace = race, opponentRace = race });
            var loaded = AshAndIron.Game.FirstMatchSetup.Load(store); True(loaded.playerRace == MatchSetup.Human && loaded.opponentRace == "", race + " stored choice loads as the default");
        }
        Equal("Human|Orc|Dwarf|Elf|Undead", string.Join("|", Array.ConvertAll(FirstMatchRaces.AllRaceIds, AshAndIron.Game.FirstMatchSetup.Name)), "short race names");
        True(AshAndIron.Game.FirstMatchSetup.Opposite(MatchSetup.Human) == MatchSetup.Orc && AshAndIron.Game.FirstMatchSetup.Opposite(MatchSetup.Orc) == MatchSetup.Human, "default opponents unchanged");
        Equal("", AshAndIron.Game.FirstMatchSetup.Support(new MatchSetup()), "the default setup still starts");
        foreach (var c in new[] { (360f, 640f, 24f, 20f), (412f, 915f, 48f, 34f), (1280f, 720f, 0f, 0f) })
        {
            var safe = new Rect(0, c.Item4, c.Item1, c.Item2 - c.Item4 - c.Item3); var h = AshAndIron.Game.FirstMatchHud.Compute(c.Item1, c.Item2, safe);
            var two = AshAndIron.Game.FirstMatchSetupScreen.Compute(h, true, true); var same = AshAndIron.Game.FirstMatchSetupScreen.Compute(h, true, true, 2);
            True(two.Panel == same.Panel && two.Cards[0] == same.Cards[0] && two.Cards[1] == same.Cards[1] && two.Play == same.Play && two.Footer == same.Footer, "two cards keep the AI-182a lobby " + c.Item1 + "x" + c.Item2);
            var five = AshAndIron.Game.FirstMatchSetupScreen.Compute(h, false, false, 5);
            Equal(5, five.Cards.Length, "five cards"); True(five.Cards[4].y > five.Cards[2].y && five.Cards[2].y > five.Cards[0].y && five.Play.y >= five.Cards[4].yMax, "three rows above PLAY");
            for (int i = 0; i < 5; i++) for (int j = i + 1; j < 5; j++) False(five.Cards[i].Overlaps(five.Cards[j]), "cards " + i + "," + j + " do not overlap");
        }
    }

    // unit_abilities: the AI-161p layer with a probe kind (removed again): cast, cooldown and active windows at Phaser ticks (D-161-04: 20 Hz
    // on both sides, 1:1), a refusing instant effect spends nothing, rejections leave the state unchanged, the block round-trips through a
    // save, an old save without the block loads and casts, a fallen unit's timer is dropped, and no Human or Orc kind has an ability.
    private static void VerifyAi161pUnitAbilities()
    {
        True(File.ReadAllText("../src/shared/match-settings.ts").Contains("export const TICKS_PER_SECOND = 20"), "D-161-04: Phaser steps at 20 Hz");
        True(RuntimeSource().Contains("const float Step=0.05f;"), "D-161-04: Unity steps at 20 Hz (0.05 s)");
        foreach (var kind in FirstMatchRaces.Kinds) if (HumanOrcKind(kind)) False(FirstMatchAbilities.Has(kind), kind + " has no unit ability (Human and Orc heroes keep FirstMatchHeroes)");
        const string Probe = "AI161p Probe", Refuser = "AI161p Refuser";
        FirstMatchAbilities.Register(Probe, new FirstMatchAbilities.Ability("probe", "Probe", 300, 100, 0, 3));
        FirstMatchAbilities.Register(Refuser, new FirstMatchAbilities.Ability("refuser", "Refuser", 280, 0, 112, 25, (st, u, a) => "no_target"));
        try
        {
            bool threw = false; try { FirstMatchAbilities.Register(Probe, new FirstMatchAbilities.Ability("again", "Again", 1)); } catch (InvalidOperationException) { threw = true; }
            True(threw, "one ability per kind");
            var s = FirstMatchSimulation.NewMatch(); s.tick = 1000;
            var p = FirstMatchSimulation.Add(s, 300, 0, Probe, 3, 3, 50); var q = FirstMatchSimulation.Add(s, 301, 0, Refuser, 3, 4, 50);
            string before = JsonUtility.ToJson(s);
            FirstMatchAbilities.TryCast(s, 0, 5, out var why); Equal(FirstMatchAbilities.CastNone, why, "a Footman has no ability"); Equal(before, JsonUtility.ToJson(s), "no-ability rejection is a no-op");
            FirstMatchAbilities.TryCast(s, 1, 300, out why); Equal(FirstMatchAbilities.CastNotOwn, why, "the other seat cannot cast it"); Equal(before, JsonUtility.ToJson(s), "not-own rejection is a no-op");
            FirstMatchAbilities.TryCast(s, 0, 301, out why); Equal("no_target", why, "a refusing effect names its reason"); Equal(before, JsonUtility.ToJson(s), "a refused cast spends no cooldown and writes no block");
            Equal("", FirstMatchAbilities.TryCast(s, 0, 300, out why), "the probe casts"); Equal(FirstMatchAbilities.CastOk, why, "reason empty");
            Equal(1, s.abilities.version, "the block is written on the first cast"); Equal(1300, FirstMatchAbilities.ReadyAt(s, p), "ready at tick + 300"); Equal(1100, FirstMatchAbilities.ActiveUntil(s, p), "active until tick + 100");
            s.tick = 1099; True(FirstMatchAbilities.IsActive(s, p) && FirstMatchAbilities.Active(s, p).Bonus == 3, "active for 100 ticks");
            s.tick = 1100; False(FirstMatchAbilities.IsActive(s, p), "inactive at tick + 100"); Equal(200, FirstMatchAbilities.CooldownLeft(s, p), "200 ticks of cooldown left");
            s.tick = 1299; before = JsonUtility.ToJson(s); FirstMatchAbilities.TryCast(s, 0, 300, out why); Equal(FirstMatchAbilities.CastCooldown, why, "on cooldown at tick + 299"); Equal(before, JsonUtility.ToJson(s), "a cooldown rejection is a no-op");
            // Save round trip and an old save without the block.
            var copy = JsonUtility.FromJson<AshAndIron.Game.MatchState>(JsonUtility.ToJson(s));
            True(copy.abilities.version == 1 && copy.abilities.timers.Count == 1 && FirstMatchAbilities.ReadyAt(copy, FirstMatchSimulation.Find(copy, 300)) == 1300, "ability_state_roundtrips_in_save");
            var oldJson = JsonUtility.ToJson(FirstMatchSimulation.NewMatch()).Replace(Ai161DefaultAbilities, "");
            True(!oldJson.Contains("\"abilities\""), "the old save has no abilities key");
            var old = JsonUtility.FromJson<AshAndIron.Game.MatchState>(oldJson); var op = FirstMatchSimulation.Add(old, 300, 0, Probe, 3, 3, 50);
            Equal(0, FirstMatchAbilities.ReadyAt(old, op), "old save: no timer"); Equal("", FirstMatchAbilities.TryCast(old, 0, 300, out _), "old save: the cast works");
            s.tick = 1300; Equal("", FirstMatchAbilities.TryCast(s, 0, 300, out _), "casts again at tick + 300"); Equal(1, s.abilities.timers.Count, "one timer per unit");
            // A fallen unit's timer is dropped by the step hook.
            p.hp = 0; FirstMatchAbilities.Tick(s); Equal(0, s.abilities.timers.Count, "a fallen unit's timer is dropped");
            // A match where no unit ability is cast never writes the block (the default JSON tail fixtures pin it).
            var n = FirstMatchSimulation.NewMatch(); for (int i = 0; i < 200; i++) FirstMatchSimulation.Step(n);
            True(JsonUtility.ToJson(n).EndsWith(Ai161DefaultAbilities + Ai161cDefaultCorpses + Ai353bDefaultMemory + Ai222DefaultTwoSeats + "}"), "an unused block stays the default, last member");
        }
        finally { FirstMatchAbilities.Unregister(Probe); FirstMatchAbilities.Unregister(Refuser); }
        False(FirstMatchAbilities.Has(Probe), "the probe is removed");
    }
}

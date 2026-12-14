using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-161p: the race foundation fixtures, and the hooks the race cards fill in their own files (FirstMatchFixtureVerifier.Dwarf.cs,
// .Elf.cs, .Undead.cs): each implements its partial method, runs its fixtures and appends its marker keys (" dwarf_rows=1 ...").
public static partial class FirstMatchFixtureVerifier
{
    static partial void VerifyDwarfCard(System.Text.StringBuilder keys);
    static partial void VerifyElfCard(System.Text.StringBuilder keys);
    static partial void VerifyUndeadCard(System.Text.StringBuilder keys);

    // AI-161c: a kind the Human or the Orc table fields (shared ids included); later races' kinds are checked by their own cards.
    private static bool HumanOrcKind(string kind) { var r = FirstMatchRaces.RoleOf(kind); return r != null && (FirstMatchRaces.Kind(FirstMatchRaces.Human, r.Value) == kind || FirstMatchRaces.Kind(FirstMatchRaces.Orc, r.Value) == kind); }

    // Runs the race cards' fixtures; returns their marker keys (empty until a card lands).
    private static string RaceCardKeys()
    {
        var keys = new System.Text.StringBuilder();
        VerifyDwarfCard(keys); VerifyElfCard(keys); VerifyUndeadCard(keys);
        return keys.ToString();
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
            True(JsonUtility.ToJson(n).EndsWith(Ai161DefaultAbilities + Ai161cDefaultCorpses + "}"), "an unused block stays the default, last member");
        }
        finally { FirstMatchAbilities.Unregister(Probe); FirstMatchAbilities.Unregister(Refuser); }
        False(FirstMatchAbilities.Has(Probe), "the probe is removed");
    }
}

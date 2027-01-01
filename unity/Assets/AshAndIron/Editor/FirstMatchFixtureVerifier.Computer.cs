using System;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;
using Vector2Int = AshAndIron.Game.Rules.Cell; // AI-219: the rules' own cell type

// AI-161f: the skirmish computer plays Dwarf, Elf and Undead (Phaser computer.ts race branches). Keys reach the marker through RaceCardKeys.
public static partial class FirstMatchFixtureVerifier
{
    private static void VerifyAi161fComputer(System.Text.StringBuilder keys)
    {
        Timed(VerifyAi161fDwarf); keys.Append(" computer_dwarf_builds_tower_first_researches_fortress=1");
        Timed(VerifyAi161fElf); keys.Append(" computer_elf_trains_scout_and_druid=1");
        Timed(VerifyAi161fUndead); keys.Append(" computer_undead_two_crypts_necromancer=1");
        Timed(VerifyAi161fCasts); keys.Append(" computer_casts_abilities=1");
        Timed(VerifyAi161fMatrix); keys.Append(" matrix_no_stall=1"); Timed(VerifyOpponentPicker); keys.Append(" opponent_picker=1"); // AI-208
    }

    private static MatchState F161Rich(string computer, string player = MatchSetup.Human)
    {
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = player, opponentRace = computer, difficulty = MatchSetup.Normal }, FirstMatchSettings.SkirmishDefaults());
        const int c = FirstMatchRaces.ComputerTeam; Equal(computer, FirstMatchRaces.RaceOf(s, c), "AI-161f: computer race");
        s.bank[c * 3] = 5000; s.bank[c * 3 + 1] = 5000; s.bank[c * 3 + 2] = 5000; return s;
    }

    private static bool F161Foundation(MatchState s, Role role) => s.buildings.Exists(b => b.team == FirstMatchRaces.ComputerTeam && b.order == "Building" && FirstMatchRaces.RoleOf(b.kind) == role);
    private static int F161Count(MatchState s, Role role) => s.buildings.FindAll(b => b.team == FirstMatchRaces.ComputerTeam && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == role).Count;

    private static MatchUnit F161Grown(MatchState s, Role role) { int n = s.units.Count; Ai187Grow(s, role, 1); return s.units[n]; }

    // An open, unoccupied cell within 1..3 cells of (x, y) (nearest ring first, then y, then x).
    private static Vector2Int F161Free(MatchState s, int x, int y)
    {
        for (int r = 1; r <= 3; r++)
        for (int yy = y - r; yy <= y + r; yy++)
        for (int xx = x - r; xx <= x + r; xx++)
            if (Math.Max(Math.Abs(xx - x), Math.Abs(yy - y)) == r && FirstMatchTerrain.IsPassable(s, xx, yy) && !s.units.Exists(u => u.hp > 0 && u.x == xx && u.y == yy) && !s.buildings.Exists(b => b.hp > 0 && b.x == xx && b.y == yy)) return new Vector2Int(xx, yy);
        True(false, "AI-161f: a free cell near " + x + "," + y); return default;
    }

    // computer.ts:252 tower first, :181-185 Fortress when affordable, :216-218 one Siege Cannon always. The Orc computer on the same board places the Range.
    private static void VerifyAi161fDwarf()
    {
        const int c = FirstMatchRaces.ComputerTeam;
        foreach (var race in new[] { FirstMatchRaces.Dwarf, MatchSetup.Orc })
        {
            var s = F161Rich(race); Ai187Grow(s, Role.Worker, 1); Ai187Site(s, Role.Barracks, 6, 2); Ai187Site(s, Role.Farm, 4, 4);
            FirstMatchSimulation.ThinkComputer(s);
            bool dwarf = race == FirstMatchRaces.Dwarf;
            True(F161Foundation(s, dwarf ? Role.Tower : Role.Range) && !F161Foundation(s, dwarf ? Role.Range : Role.Tower), "computer_dwarf_builds_tower_first: " + race + " places the " + (dwarf ? "Tower" : "Range"));
        }
        {
            var s = F161Rich(FirstMatchRaces.Dwarf); Ai187Site(s, Role.Farm, 4, 4); var foundry = Ai187Site(s, Role.Elite, 3, -2); int stone = s.bank[c * 3 + 2];
            FirstMatchSimulation.ThinkComputer(s);
            True(Array.Exists(FirstMatchProgression.ResearchQueue(s, c), j => j.kind == FirstMatchProgression.Fortress && j.building == foundry.id), "computer_researches_fortress: the Foundry researches Fortress Engineering");
            True(s.bank[c * 3 + 2] == stone - FirstMatchProgression.FortressStone, "computer_researches_fortress: 115 stone paid");
            True(foundry.queued >= 1 && FirstMatchTroops.KindAt(s, foundry, 0) == FirstMatchRaces.Kind(FirstMatchRaces.Dwarf, Role.Siege), "computer_dwarf_siege: the Foundry trains a Siege Cannon without seen towers (" + FirstMatchTroops.KindAt(s, foundry, 0) + ")");
            int pending = FirstMatchProgression.ResearchQueue(s, c).Length; FirstMatchSimulation.ThinkComputer(s);
            Equal(pending, FirstMatchProgression.ResearchQueue(s, c).Length, "computer_researches_fortress: no second Fortress job");
            for (int i = 0; i < FirstMatchProgression.FortressTicks + 1; i++) FirstMatchSimulation.Step(s, NoThink);
            True(FirstMatchProgression.FortressDone(s, c), "computer_researches_fortress: completes after 280 ticks");
            FirstMatchSimulation.ThinkComputer(s); Equal(0, FirstMatchProgression.ResearchQueue(s, c).Length, "computer_researches_fortress: once only");
        }
    }

    // computer.ts:144 an Elf computer trains a Scout with 4 workers and an idle Hall; :212-214 one Druid at the Dawn Sanctuary first. The Orc does neither.
    private static void VerifyAi161fElf()
    {
        const int c = FirstMatchRaces.ComputerTeam;
        foreach (var race in new[] { FirstMatchRaces.Elf, MatchSetup.Orc })
        {
            var s = F161Rich(race); Ai187Grow(s, Role.Worker, 1); Ai187Site(s, Role.Farm, 4, 4); var elite = Ai187Site(s, Role.Elite, 3, -2);
            FirstMatchSimulation.ThinkComputer(s); var hall = FirstMatchComputer.Hall(s);
            bool elf = race == FirstMatchRaces.Elf;
            Equal(elf ? FirstMatchRaces.Kind(FirstMatchRaces.Elf, Role.Scout) : "", hall.queued > 0 ? FirstMatchTroops.KindAt(s, hall, 0) : "", "computer_elf_trains_scout: " + race + " Hall queue");
            Equal(elf, elite.queued > 0 && FirstMatchTroops.KindAt(s, elite, 0) == FirstMatchRaces.Kind(FirstMatchRaces.Elf, Role.Support), "computer_elf_trains_druid: " + race + " Elite queue head (" + (elite.queued > 0 ? FirstMatchTroops.KindAt(s, elite, 0) : "") + ")");
            if (!elf) continue;
            FirstMatchSimulation.ThinkComputer(s); Equal(1, hall.queued, "computer_elf_trains_scout: one Scout only");
            Equal(1, Array.FindAll(new[] { 0, 1, 2 }, i => i < elite.queued && FirstMatchTroops.KindAt(s, elite, i) == FirstMatchRaces.Kind(race, Role.Support)).Length, "computer_elf_trains_druid: one Druid only");
            for (int i = 0; i < FirstMatchScout.TrainTicks + 2; i++) FirstMatchSimulation.Step(s, NoThink);
            var scout = s.units.Find(u => u.team == c && FirstMatchScout.IsScout(u)); True(scout != null, "computer_elf_trains_scout: the Scout spawns");
            FirstMatchSimulation.ThinkComputer(s); FirstMatchTerrain.Of(s).Base(FirstMatchRaces.PlayerTeam, out int bx, out int by);
            True(scout.order == "Move" && scout.targetX == bx && scout.targetY == by, "computer_elf_trains_scout: the Scout heads for the enemy start (" + scout.order + ")");
        }
    }

    // computer.ts:132 one more worker, :253 a second Crypt from 30 s, :258 the Dark Sanctum at 55 s, :212-214 the Necromancer there, :219-234 Crypt order.
    private static void VerifyAi161fUndead()
    {
        const int c = FirstMatchRaces.ComputerTeam;
        {
            var s = F161Rich(FirstMatchRaces.Undead); Ai187Grow(s, Role.Worker, 1); Ai187Site(s, Role.Barracks, 6, 2); Ai187Site(s, Role.Farm, 4, 4);
            var early = Clone(s); early.tick = FirstMatchComputer.SecondCryptTick - 1; FirstMatchSimulation.ThinkComputer(early);
            True(F161Count(early, Role.Barracks) == 1 && F161Foundation(early, Role.Range), "computer_undead_two_crypts: before 30 s the Range follows the Crypt");
            True(FirstMatchComputer.Hall(early).queued == 1, "computer_undead_workers: a fifth worker is trained");
            s.tick = FirstMatchComputer.SecondCryptTick; FirstMatchSimulation.ThinkComputer(s);
            True(F161Count(s, Role.Barracks) == 2 && F161Foundation(s, Role.Barracks), "computer_undead_two_crypts: the second Crypt at 30 s");
            var orc = F161Rich(MatchSetup.Orc); Ai187Grow(orc, Role.Worker, 1); FirstMatchSimulation.ThinkComputer(orc); Equal(0, FirstMatchComputer.Hall(orc).queued, "computer_undead_workers: the Orc stays at 4");
        }
        {
            var s = F161Rich(FirstMatchRaces.Undead); Ai187Grow(s, Role.Worker, 1); Ai187Site(s, Role.Barracks, 6, 2); Ai187Site(s, Role.Barracks, 6, 6); Ai187Site(s, Role.Farm, 4, 4); Ai187Site(s, Role.Range, 6, -3); Ai187Site(s, Role.Tower, 8, 0);
            var early = Clone(s); early.tick = FirstMatchComputer.UndeadSmithyTick - 1; FirstMatchSimulation.ThinkComputer(early); False(F161Foundation(early, Role.Smithy), "computer_undead_smithy: none before 55 s");
            s.tick = FirstMatchComputer.UndeadSmithyTick; FirstMatchSimulation.ThinkComputer(s); True(F161Foundation(s, Role.Smithy), "computer_undead_smithy: the Dark Sanctum at 55 s");
        }
        {
            var s = F161Rich(FirstMatchRaces.Undead); Ai187Site(s, Role.Farm, 4, 4); var sanctum = Ai187Site(s, Role.Smithy, 2, 5); var crypt = Ai187Site(s, Role.Barracks, 6, 2);
            FirstMatchSimulation.ThinkComputer(s);
            Equal(FirstMatchRaces.Kind(FirstMatchRaces.Undead, Role.Support), sanctum.queued > 0 ? FirstMatchTroops.KindAt(s, sanctum, 0) : "", "computer_undead_necromancer: the Dark Sanctum trains the Necromancer");
            True(crypt.queued == 1 && (FirstMatchTroops.KindAt(s, crypt, 0) == FirstMatchRaces.Kind(FirstMatchRaces.Undead, Role.Blade) || FirstMatchTroops.KindAt(s, crypt, 0) == FirstMatchRaces.Kind(FirstMatchRaces.Undead, Role.Ranged)), "computer_undead_crypt: the other Crypt trains a skeleton or archer");
            // The Crypt order blade, ranged, blade, ranged, polearm from the recruit counter (computer.ts:224).
            var kinds = new List<string>();
            for (int i = 0; i < 5; i++) { var t = F161Rich(FirstMatchRaces.Undead); Ai187Site(t, Role.Farm, 4, 4); var cr = Ai187Site(t, Role.Barracks, 6, 2); FirstMatchComputer.Hall(t).cargo = i; FirstMatchSimulation.ThinkComputer(t); kinds.Add(cr.queued > 0 ? FirstMatchTroops.KindAt(t, cr, 0) : "-"); }
            string B = FirstMatchRaces.Kind(FirstMatchRaces.Undead, Role.Blade), R = FirstMatchRaces.Kind(FirstMatchRaces.Undead, Role.Ranged), P = FirstMatchRaces.Kind(FirstMatchRaces.Undead, Role.Polearm);
            Equal(string.Join(",", B, R, B, R, P), string.Join(",", kinds), "computer_undead_crypt: blade, ranged, blade, ranged, polearm");
        }
    }

    // computer.ts:192-198: a ready ability is cast when a seen enemy is within max(radius, 144) px; a Support casts always (Mend refuses with
    // nobody wounded, no cooldown). Human and Orc casts use the legacy hero block rather than the race ability block.
    private static void VerifyAi161fCasts()
    {
        const int c = FirstMatchRaces.ComputerTeam;
        {
            var s = F161Rich(FirstMatchRaces.Dwarf); var guard = F161Grown(s, Role.Heavy);
            FirstMatchSimulation.ThinkComputer(s); Equal(0, FirstMatchAbilities.ReadyAt(s, guard), "computer_casts_abilities: no Shield Wall without an enemy near");
            var at = F161Free(s, guard.x, guard.y); var foe = Troop(s, s.nextId++, 0, FirstMatchRaces.Kind(MatchSetup.Human, Role.Blade), at.x, at.y);
            True(FirstMatchSimulation.TeamSees(s, c, foe), "computer_casts_abilities: the enemy is seen");
            FirstMatchSimulation.ThinkComputer(s);
            Equal(s.tick + 300, FirstMatchAbilities.ReadyAt(s, guard), "computer_casts_abilities: the Stoneguard casts Shield Wall");
            True(FirstMatchAbilities.IsActive(s, guard), "computer_casts_abilities: Shield Wall is active");
        }
        {
            var s = F161Rich(FirstMatchRaces.Elf); var druid = F161Grown(s, Role.Support);
            FirstMatchSimulation.ThinkComputer(s); Equal(0, FirstMatchAbilities.ReadyAt(s, druid), "computer_casts_abilities: Mend waits for a wounded ally");
            var at = F161Free(s, druid.x, druid.y); var hurt = FirstMatchSimulation.Add(s, s.nextId++, c, FirstMatchRaces.Kind(FirstMatchRaces.Elf, Role.Blade), at.x, at.y, FirstMatchTroops.MaxHp(FirstMatchRaces.Kind(FirstMatchRaces.Elf, Role.Blade)) - 40); s.used[c]++;
            int hp = hurt.hp; FirstMatchSimulation.ThinkComputer(s);
            True(hurt.hp == hp + 25 && FirstMatchAbilities.ReadyAt(s, druid) == s.tick + 280, "computer_casts_abilities: the Druid mends +25 (" + hp + " -> " + hurt.hp + ")");
        }
        {
            var s = F161Rich(FirstMatchRaces.Undead); var hero = F161Grown(s, Role.Vanguard);
            var at = F161Free(s, hero.x, hero.y); Troop(s, s.nextId++, 0, FirstMatchRaces.Kind(MatchSetup.Human, Role.Blade), at.x, at.y);
            FirstMatchSimulation.ThinkComputer(s); True(FirstMatchAbilities.ReadyAt(s, hero) > s.tick && FirstMatchAbilities.IsActive(s, hero), "computer_casts_abilities: Vorrak casts Grave Might");
        }
        {
            var s = F161Rich(MatchSetup.Orc); var hero = F161Grown(s, Role.Vanguard); var at = F161Free(s, hero.x, hero.y); Troop(s, s.nextId++, 0, FirstMatchRaces.Kind(MatchSetup.Human, Role.Blade), at.x, at.y);
            FirstMatchSimulation.ThinkComputer(s);
            True(s.abilities == null || s.abilities.version == 0, "computer_casts_abilities: no ability block for Orc");
        }
    }

    // matrix_no_stall: every player race against every computer race, Normal, default skirmish map, passive player (workers gather gold).
    // Within 20 minutes of ticks (24000) the computer trains an army, raids and ends the match without an exception. Also: every non-mirror
    // pair starts through the existing opponent rule (MatchSetup.opponentRace, the lobby has no picker yet).
    private static void VerifyAi161fMatrix()
    {
        const int c = FirstMatchRaces.ComputerTeam; const int limit = 24000;
        foreach (var player in FirstMatchRaces.AllRaceIds)
        foreach (var computer in FirstMatchRaces.AllRaceIds)
        {
            var setup = new MatchSetup { playerRace = player, opponentRace = computer, difficulty = MatchSetup.Normal };
            if (player != computer) Equal("", AshAndIron.Game.FirstMatchSetup.Support(setup), "matrix_no_stall: " + player + " vs " + computer + " starts from the setup");
            var s = FirstMatchSimulation.NewMatch(setup, FirstMatchSettings.SkirmishDefaults());
            Equal(player + "," + computer, FirstMatchRaces.RaceOf(s, 0) + "," + FirstMatchRaces.RaceOf(s, 1), "matrix_no_stall: seats");
            var workers = s.units.FindAll(u => u.team == 0 && FirstMatchSimulation.IsWorker(u)).ConvertAll(u => u.id).ToArray();
            Equal("", FirstMatchSimulation.IssueGroup(s, 0, workers, "Gather", 0, 0, out _), "matrix_no_stall: passive workers gather");
            var start = new HashSet<int>(); foreach (var u in s.units) if (u.team == c) start.Add(u.id);
            var trained = new HashSet<int>(); int raid = -1, elite = -1, support = 0, siege = 0, casts = 0;
            while (s.tick < limit && s.outcome.Length == 0)
            {
                FirstMatchSimulation.Step(s);
                foreach (var u in s.units)
                {
                    if (u.team != c || u.hp <= 0 || start.Contains(u.id)) continue;
                    if (trained.Add(u.id)) { var r = FirstMatchRaces.RoleOf(u.kind); if (r == Role.Support) support++; if (r == Role.Siege) siege++; }
                }
                if (raid < 0 && s.units.Exists(u => u.team == c && u.hp > 0 && u.order == "Raid")) raid = s.tick;
                if (elite < 0 && s.buildings.Exists(b => b.team == c && b.hp > 0 && FirstMatchRaces.RoleOf(b.kind) == Role.Elite)) elite = s.tick;
                if (s.abilities?.timers != null && s.abilities.timers.Count > casts)
                {
                    int computerCasters = 0;
                    foreach (var timer in s.abilities.timers)
                        if (FirstMatchSimulation.Find(s, timer.unit)?.team == c) computerCasters++;
                    casts = Math.Max(casts, computerCasters);
                }
            }
            Debug.Log("AI161F_MATRIX player=" + player + " computer=" + computer + " outcome=" + s.outcome + " tick=" + s.tick + " trained=" + trained.Count + " first_raid=" + raid + " elite=" + elite + " support=" + support + " siege=" + siege + " casters=" + casts);
            True(trained.Count > 0 && raid >= 0, "matrix_no_stall: " + player + " vs " + computer + " trains (" + trained.Count + ") and raids (" + raid + ")");
            Equal("Defeat", s.outcome, "matrix_no_stall: " + player + " vs " + computer + " the computer ends the match within 20 minutes");
        }
    }
}

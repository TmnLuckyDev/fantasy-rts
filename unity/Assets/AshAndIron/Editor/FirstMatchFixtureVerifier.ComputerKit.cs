using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    const int Ck = FirstMatchRaces.ComputerTeam, CkX = 20, CkY = 10; // open road between the bases on the default skirmish map

    // A normal match (Standard kits) with the computer's chosen starting hero on the open road, at hero level 4 (three points).
    static (MatchState, MatchUnit) CkMatch(string race, Role role, string difficulty)
    {
        string player = race == FirstMatchRaces.Human ? FirstMatchRaces.Orc : FirstMatchRaces.Human;
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = player, opponentRace = race, difficulty = difficulty, standardKit = true }, FirstMatchSettings.SkirmishDefaults());
        s.units.RemoveAll(u => FirstMatchRaces.IsHero(u.kind));
        s.settings.heroes = new[] { 0, role == Role.Pathfinder ? 1 : 0 };
        FirstMatchKits.Apply(s, null, null, true);
        var hero = FirstMatchSimulation.Add(s, s.nextId++, Ck, FirstMatchRaces.Kind(race, role), CkX, CkY, 200);
        hero.hp = FirstMatchProgression.MaxHp(s, hero);
        s.heroes.version = 1; s.heroes.xp[Ck * 2 + (role == Role.Pathfinder ? 1 : 0)] = 240;
        return (s, hero);
    }

    static MatchUnit CkUnit(MatchState s, int team, Role role, int x, int y) =>
        Troop(s, s.nextId++, team, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), role), x, y);

    static string CkState(MatchState s)
    {
        var def = FirstMatchKits.HeroOfSeat(s, Ck); var t = new StringBuilder();
        for (int i = 0; i < FirstMatchKits.Slots; i++)
        {
            int id = s.kits.skill[Ck * FirstMatchKits.Slots + i];
            if (id != 0) t.Append(id).Append(FirstMatchKits.Learned(s, Ck, id) ? "+" : "-").Append(FirstMatchKits.CooldownLeft(s, Ck, id) > 0 ? "cast " : "idle ");
        }
        return def == null ? "no kit" : t.ToString().TrimEnd();
    }

    // AI-486: the Normal and Hard computer learns its Standard kit and casts it; Easy does neither; nothing is cast at an enemy it cannot see.
    static void VerifyComputerKit(StringBuilder keys)
    {
        foreach (var (race, role, learned, idle) in new[]
        {
            (FirstMatchRaces.Human, Role.Vanguard, "20+idle 21+idle 23+idle", "20-idle 21-idle 23-idle"),
            (FirstMatchRaces.Human, Role.Pathfinder, "26+idle 27+idle 28+idle", "26-idle 27-idle 28-idle"),
            (FirstMatchRaces.Orc, Role.Vanguard, "30+idle 32+idle 34+idle", "30-idle 32-idle 34-idle"),
            (FirstMatchRaces.Orc, Role.Pathfinder, "35+idle 36+idle 37+idle", "35-idle 36-idle 37-idle")
        })
        {
            string who = "computer_kit " + race + " " + role;
            var (easy, eh) = CkMatch(race, role, MatchSetup.Easy);
            CkUnit(easy, 0, Role.Blade, CkX + 1, CkY); CkUnit(easy, 0, Role.Blade, CkX + 2, CkY); eh.hp = 20;
            FirstMatchSimulation.ThinkComputer(easy);
            Equal(idle, CkState(easy), who + ": Easy learns and casts nothing");

            var (hidden, hh) = CkMatch(race, role, MatchSetup.Hard); hh.hp = 20;
            var far = CkUnit(hidden, 0, Role.Blade, CkX + 7, CkY); CkUnit(hidden, 0, Role.Blade, CkX + 7, CkY + 1);
            False(FirstMatchSimulation.CanSee(hidden, hh, far), who + ": the far enemy is hidden");
            for (int i = 0; i < 3; i++) FirstMatchSimulation.ThinkComputer(hidden);
            Equal(learned, CkState(hidden), who + ": learns every point at once, casts nothing at a hidden enemy");

            var (s, hero) = CkMatch(race, role, MatchSetup.Normal);
            if (role == Role.Vanguard) for (int i = 0; i < 3; i++) CkUnit(s, Ck, Role.Blade, CkX - 1, CkY - 1 + i);
            CkUnit(s, 0, Role.Blade, CkX + 2, CkY); CkUnit(s, 0, Role.Blade, CkX + 2, CkY + 1);
            if (race == FirstMatchRaces.Human && role == Role.Vanguard) hero.hp = hero.hp / 2; // Brace: hurt in a fight
            for (int i = 0; i < 3; i++) FirstMatchSimulation.ThinkComputer(s);
            string want = race == FirstMatchRaces.Human
                ? role == Role.Vanguard ? "20+cast 21+cast 23+cast" : "26+cast 27+idle 28+cast"
                : role == Role.Vanguard ? "30+cast 32+idle 34+cast" : "35+cast 36+idle 37+idle";
            Equal(want, CkState(s), who + ": casts in a fight it sees");

            if (race == FirstMatchRaces.Orc && role == Role.Pathfinder)
            {
                hero.hp = 20; FirstMatchSimulation.ThinkComputer(s);
                Equal("35+cast 36+idle 37+cast", CkState(s), who + ": Pace Breaker when badly hurt");
                Equal("Move", hero.order, who + ": the hurt Raider runs home");
            }
            if (race == FirstMatchRaces.Human && role == Role.Pathfinder)
            {
                var (ahead, scout) = CkMatch(race, role, MatchSetup.Normal);
                FirstMatchTerrain.Of(ahead).Base(FirstMatchRaces.PlayerTeam, out int bx, out int by);
                var at = F161Free(ahead, bx + 10, by); scout.x = at.x; scout.y = at.y; scout.order = "Raid"; scout.targetX = bx; scout.targetY = by;
                ahead.units.RemoveAll(u => u.team == 0 && !FirstMatchSimulation.IsHeadquarters(u));
                FirstMatchSimulation.ThinkComputer(ahead);
                Equal("26+idle 27+idle 28+idle", CkState(ahead), who + ": no Flare toward a start the computer has not seen"); // AI-301j
                var memory = FirstMatchComputerMemory.Writable(ahead); int cols = (FirstMatchTerrain.Width(ahead) + 5) / 6, sector = by / 6 * cols + bx / 6;
                memory.sectors[3 * sector + 1] = ahead.tick; memory.sectors[3 * sector + 2] = 1;
                FirstMatchSimulation.ThinkComputer(ahead);
                Equal("26+idle 27+cast 28+idle", CkState(ahead), who + ": a Flare ahead of the wave toward a building it has seen");
            }
        }
        // AI-301j: a lone headquarters is no reason to Brace.
        var (alone, warden) = CkMatch(FirstMatchRaces.Human, Role.Vanguard, MatchSetup.Normal); warden.hp = 20;
        alone.units.RemoveAll(u => u.team == 0);
        FirstMatchSimulation.Add(alone, alone.nextId++, 0, FirstMatchRaces.Kind(FirstMatchRaces.Orc, Role.Headquarters), CkX + 3, CkY, 1500);
        FirstMatchSimulation.ThinkComputer(alone);
        Equal("20+idle 21+idle 23+idle", CkState(alone), "computer_kit: no Brace against a headquarters");
        keys.Append(" computer_kit=1");
    }
}

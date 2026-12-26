using System;
using System.Collections.Generic;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

// AI-459 hero_start: with a starting hero each side has exactly one living level 1 hero of its chosen kind beside its Hall, on open ground, both seats the same
// walk away, and the population limit starts at 14. No second hero while it lives; a replacement after its death. The computer takes the kind it would recruit
// and buys no second. Without the settings entry (old saves, replays, the Phaser reference) there is no hero and the limit is 10.
public static partial class FirstMatchFixtureVerifier
{
    static MatchSettings HeroSettings(string map, params int[] heroes)
    {
        var m = map == FirstMatchSettings.FirstLand ? FirstMatchSettings.Defaults() : FirstMatchSetup.SkirmishFor(map);
        m.heroes = heroes; return m;
    }

    // A match the game itself started carries its heroes; an expected start takes the same ones.
    static MatchSettings HeroesOfStart(MatchSettings m, MatchState s)
    {
        True(FirstMatchSettings.HeroStart(s), "hero_start: the game starts every match with heroes");
        m.heroes = (int[])s.settings.heroes.Clone(); return m;
    }

    static List<MatchUnit> HeroesOf(MatchState s, int team) => s.units.FindAll(u => u.team == team && u.hp > 0 && FirstMatchRaces.IsHero(u.kind));

    static void VerifyHeroStart(System.Text.StringBuilder keys)
    {
        string[] races = { MatchSetup.Human, MatchSetup.Orc, "dwarf", "elf", "undead" };
        foreach (var map in FirstMatchMaps.Selectable)
            for (int r = 0; r < races.Length; r++)
                for (int pick = 0; pick < 2; pick++)
                {
                    var setup = new MatchSetup { playerRace = races[r], opponentRace = races[(r + 1) % races.Length], computerSeat1 = false };
                    var s = FirstMatchSimulation.NewMatch(setup, HeroSettings(map, pick, 1 - pick));
                    var plain = FirstMatchSimulation.NewMatch(setup, HeroSettings(map));
                    var walks = new int[2];
                    for (int team = 0; team < 2; team++)
                    {
                        var h = HeroesOf(s, team); Equal(1, h.Count, "hero_start: " + map + " one hero");
                        var hero = h[0]; var hall = s.units.Find(u => u.team == team && FirstMatchRaces.IsHeadquarters(u.kind));
                        Equal(FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), (team == 0 ? pick : 1 - pick) == 1 ? Role.Pathfinder : Role.Vanguard), hero.kind, "hero_start: " + map + " the chosen kind");
                        Equal(FirstMatchRaces.SpawnHp(hero.kind), hero.hp, "hero_start: level 1 HP");
                        Equal(1, FirstMatchHeroes.LevelOf(s, team, hero.kind), "hero_start: level 1");
                        walks[team] = Math.Max(Math.Abs(hero.x - hall.x), Math.Abs(hero.y - hall.y));
                        True(walks[team] <= 4 && FirstMatchTerrain.IsPassable(s, hero.x, hero.y) && s.units.Count(u => u.x == hero.x && u.y == hero.y) == 1,
                            "hero_start: " + map + " seat " + team + " stands free beside the Hall at " + hero.x + "," + hero.y);
                        Equal(plain.used[team] + 1, s.used[team], "hero_start: the hero takes 1 population");
                        Equal(14, FirstMatchSimulation.PopulationLimit(s, team), "hero_start: the limit starts at 14");
                        Equal(10, FirstMatchSimulation.PopulationLimit(plain, team), "hero_start: the old start keeps 10");
                        Equal(0, HeroesOf(plain, team).Count, "hero_start: the old start has no hero");
                        True(14 - s.used[team] >= 4, "hero_start: at least four free places");
                        // The roster before the hero is the old start, id for id.
                        foreach (var u in plain.units) { var v = FirstMatchSimulation.Find(s, u.id); True(v != null && v.x == u.x && v.y == u.y && v.kind == u.kind, "hero_start: the roster is unchanged"); }
                    }
                    Equal(walks[0], walks[1], "hero_start: " + map + " both seats' hero is as far from the Hall");
                }

        // Settings: a value that is not 1 is the first hero; a short list fills the other seat with the first hero.
        var odd = FirstMatchSettings.Resolve(HeroSettings(FirstMatchSettings.FirstLand, 7));
        True(odd.heroes.Length == 2 && odd.heroes[0] == 0 && odd.heroes[1] == 0, "hero_start: an illegal kind is the first hero");

        // One at a time: refused while it lives, recruited again (at the same price) after it fell.
        var one = FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false }, HeroSettings(FirstMatchSettings.FirstLand, 1, 0));
        one.bank[0] = 1000; one.bank[1] = 1000;
        var hq = one.units.Find(u => u.team == 0 && FirstMatchRaces.IsHeadquarters(u.kind));
        True(FirstMatchTroops.Train(one, 0, hq.id, FirstMatchRaces.AldrenTheWarden, out var why).Length > 0, "hero_start: no second hero");
        Equal(FirstMatchTroops.TrainHeroLimit, why, "hero_start: the reason is today's");
        HeroesOf(one, 0)[0].hp = 0;
        Equal("", FirstMatchTroops.Train(one, 0, hq.id, FirstMatchRaces.AldrenTheWarden, out _), "hero_start: either hero after the death");
        Equal(540, one.bank[0], "hero_start: full price");

        // The computer: the kind it recruits, and no second while it lives.
        var vs = FirstMatchSimulation.NewMatch(new MatchSetup(), HeroSettings(FirstMatchSettings.AshfordOriginal, 0, 0));
        int most = 0; for (int t = 0; t < 2400; t++) { FirstMatchSimulation.Step(vs); most = Math.Max(most, HeroesOf(vs, 1).Count); if (vs.outcome.Length > 0) break; }
        Equal(1, most, "hero_start: the computer has one hero");

        // Saves and replays keep it; a save or recording without it loads as before.
        var text = MatchSaveStore.Text(one);
        var loaded = MatchSaveStore.Parse(text);
        True(loaded != null && FirstMatchSimulation.PopulationLimit(loaded, 0) == 14, "hero_start: a save keeps the start");
        var old = FirstMatchSimulation.NewMatch(new MatchSetup());
        var stripped = MatchSaveStore.Text(old).Replace(",\"heroes\":[]", "");
        var back = MatchSaveStore.Parse(stripped);
        True(back != null && !FirstMatchSettings.HeroStart(back) && FirstMatchSimulation.PopulationLimit(back, 0) == 10, "hero_start: an older save loads as before");
        var rec = new MatchRecorder(new MatchSetup { computerSeat1 = false }, HeroSettings(FirstMatchSettings.FirstLand, 1, 1), 10).ToText(20);
        True(rec.Contains("\nheroes 1,1\n"), "hero_start: a recording names the heroes");
        var lines = new List<string>(); Equal("", MatchReplayer.Run(rec, lines, out _, out _), "hero_start: it replays");
        var direct = FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false }, HeroSettings(FirstMatchSettings.FirstLand, 1, 1));
        for (int t = 0; t < 20; t++) FirstMatchSimulation.Step(direct);
        Equal("final:20:" + MatchHash.Compute(direct).ToString("x16"), lines[lines.Count - 1], "hero_start: the replay is the same match");

        keys.Append(" hero_start=1");
    }
}

#if MISSION_FIXTURE
using System;
using System.Collections.Generic;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

static class OpeningCampaign
{
    sealed class Director
    {
        readonly bool trace;
        readonly Dictionary<int, int> health = new Dictionary<int, int>();
        readonly HashSet<int> allies = new HashSet<int>();
        readonly HashSet<int> buildings = new HashSet<int>();
        readonly HashSet<string> skills = new HashSet<string>();
        int lines, last, gap;
        public MatchState State { get; private set; }

        public Director(bool trace) { this.trace = trace; }

        public MatchState Observe(MatchState s)
        {
            State = s;
            bool beat = false;
            foreach (var u in s.units)
            {
                if (u.hp > 0 && u.team == 0) beat |= allies.Add(u.id);
                if (health.TryGetValue(u.id, out int hp) && hp > u.hp &&
                    (u.team == 0 || FirstMatchTerrain.Fog(s, u.x, u.y) == 2)) beat = true;
                health[u.id] = u.hp;
            }
            foreach (var b in s.buildings)
                if (b.team == 0 && b.order == "Ready") beat |= buildings.Add(b.id);
            var def = FirstMatchMissions.Of(s);
            while (lines < s.mission.said.Count)
            {
                int action = s.mission.said[lines++];
                var speech = def.triggers[action / FirstMatchMissions.ActionStride].actions[action % FirstMatchMissions.ActionStride];
                if (trace) Trace(s, speech.lines == null ? speech.speaker + " / " + speech.text :
                    string.Join(" / ", speech.lines.Select(line => line.speaker + ": " + line.text)));
                beat = true;
            }
            if (FirstMatchHeroes.CooldownLeft(s, 0) > 0 && skills.Add("signature") && trace) Trace(s, "signature");
            foreach (int id in new[] { FirstMatchKits.ShoulderCharge, FirstMatchKits.PinningShot, FirstMatchKits.SpottersFlare, FirstMatchKits.RallyingHorn, FirstMatchKits.Brace,
                FirstMatchKits.BannerPlant, FirstMatchKits.CaltropLine, FirstMatchKits.Quickdraw, FirstMatchKits.MarkedQuarry })
                if (FirstMatchKits.CooldownLeft(s, 0, id) > 0 && skills.Add(id.ToString()) && trace) Trace(s, "cast " + id);
            if (beat || s.outcome.Length > 0)
            {
                if (s.tick - last > gap)
                {
                    gap = s.tick - last;
                    if (trace && gap > 40 * MissionScript.Second) Trace(s, "new longest gap " + gap / (double)MissionScript.Second);
                }
                last = s.tick;
            }
            return s;
        }

        static void Trace(MatchState s, string text) => Console.Error.WriteLine($"{s.tick}: {text}");

        public void Print(string id, string difficulty, int player, int seed)
        {
            var s = State;
            var hero = s.units.Find(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.IsHero(u.kind));
            int hp = hero == null ? 0 : hero.hp * 100 / FirstMatchProgression.MaxHp(s, hero);
            int losses = allies.Count - s.units.Count(u => u.team == 0 && u.hp > 0 && allies.Contains(u.id));
            Console.WriteLine(FormattableString.Invariant(
                $"run,{id},{difficulty},{player},{seed},{s.outcome},{s.tick},{hp},{losses},{Math.Max(gap, s.tick - last)},{MatchHash.Compute(s):x16},{string.Join("+", skills)}"));
        }
    }

    public static void Run(string[] args, bool middle = false)
    {
        int seeds = args.Length > 1 ? int.Parse(args[1]) : 30;
        if (seeds < 1) throw new ArgumentOutOfRangeException(nameof(seeds));
        string selected = args.Length > 2 ? args[2] : null;
        bool trace = args.Contains("--director-trace");
        string playerFilter = args.FirstOrDefault(arg => arg.StartsWith("--player=", StringComparison.Ordinal));
        int? selectedPlayer = playerFilter == null ? null : int.Parse(playerFilter.Substring("--player=".Length));
        var ids = middle ? new[] { Mission04.Def.id, Mission05.Def.id, Mission06.Id }
            : new[] { Mission01.Def.id, Mission02.Def.id, Mission03.Id };
        foreach (string id in ids)
        {
            if (selected != null && id != selected) continue;
            foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
            {
                Console.WriteLine($"initial,{id},{difficulty},{MatchHash.Compute(FirstMatchSimulation.NewMission(id, difficulty: difficulty)):x16}");
                for (int player = 0; player < 3; player++)
                for (int seed = 1; seed <= seeds; seed++)
                {
                    if (selectedPlayer.HasValue && selectedPlayer.Value != player) continue;
                    var director = new Director(trace);
                    if (trace) Console.Error.WriteLine($"{id} {difficulty} player {player} seed {seed}");
                    if (middle)
                        MiddleCampaign.Play(id, difficulty, player, seed, s => director.Observe(s));
                    else if (id == Mission01.Def.id)
                    {
                        var route = player == 2 ? FirstMatchFixtureVerifier.Mission01Player.Finds : FirstMatchFixtureVerifier.Mission01Player.Road;
                        FirstMatchFixtureVerifier.PlayMission01(difficulty, seed, player == 0, route,
                            s => director.Observe(s), plain: player == 1);
                    }
                    else if (id == Mission02.Def.id)
                        FirstMatchFixtureVerifier.PlayMission02(difficulty, player, seed, look: s => director.Observe(s));
                    else
                    {
                        var profile = player == 0 ? FirstMatchFixtureVerifier.Mission03Player.New(seed - 1) :
                            player == 1 ? FirstMatchFixtureVerifier.Mission03Player.Average(seed - 1) :
                            FirstMatchFixtureVerifier.Mission03Player.Good(seed - 1);
                        var run = FirstMatchFixtureVerifier.PlayMission03(difficulty, profile, each: director.Observe);
                        director.Observe(run.state);
                    }
                    director.Print(id, difficulty, player, seed);
                }
            }
        }
    }
}
#endif

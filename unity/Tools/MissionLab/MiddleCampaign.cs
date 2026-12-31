#if MISSION_FIXTURE
using System;
using System.Linq;
using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.FirstMatchRaces;
using static AshAndIron.Game.Rules.MissionScript;

static class MiddleCampaign
{
    static readonly (int x, int y)[] Road = { (32, 15), (67, 33), (101, 57) };

    public static void Play(string id, string difficulty, int player, int seed, Action<MatchState> observe)
    {
        if (id == Mission06.Id)
        {
            FirstMatchFixtureVerifier.PlayMission06(difficulty, player, seed - 1, reload: false, each: observe);
            return;
        }
        if (id == Mission05.Def.id && player == 0)
        {
            FirstMatchFixtureVerifier.PlayEmptyCamp(difficulty, seed - 1, each: observe, useSkills: false);
            return;
        }
        var state = FirstMatchSimulation.NewMission(id, difficulty: difficulty);
        var defender = new FirstMatchFixtureVerifier.Mission04Player(new[] { "new", "average", "good" }[player], seed);
        var expedition = new Expedition(player, seed);
        observe(state);
        while (state.outcome == "" && state.tick < 26 * 60 * Second)
        {
            if (id == Mission04.Def.id) defender.Tick(state);
            else expedition.Tick(state);
            FirstMatchSimulation.Step(state);
            observe(state);
        }
    }

    public static void Rehearse()
    {
        Exercise(Mission04.Def.id, FirstMatchKits.ShoulderCharge, FirstMatchKits.RallyingHorn);
        Exercise(Mission04.Def.id, FirstMatchKits.Brace);
        Exercise(Mission05.Def.id, FirstMatchKits.ShoulderCharge, FirstMatchKits.RallyingHorn, FirstMatchKits.BannerPlant);
        Exercise(Mission06.Id, FirstMatchKits.Quickdraw, FirstMatchKits.CaltropLine, FirstMatchKits.MarkedQuarry);
    }

    static void Exercise(string id, params int[] skills)
    {
        var casts = new HashSet<int>();
        bool signature = false;
        Play(id, MatchSetup.Normal, 2, 1, s =>
        {
            if (s.outcome.Length > 0) return;
            var hero = s.units.Find(u => u.team == 0 && u.hp > 0 && IsHero(u.kind));
            if (hero == null) return;
            foreach (int skill in skills) FirstMatchKits.TryLearn(s, 0, skill, out _);
            var foe = s.units.Find(u => u.team == 1 && u.hp > 0 && Math.Abs(u.x - hero.x) <= 3 &&
                Math.Abs(u.y - hero.y) <= 3 && FirstMatchTerrain.Fog(s, u.x, u.y) == 2);
            if (foe != null)
            {
                if (!signature) signature = FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _) == "";
                foreach (int skill in skills.Where(skill => !casts.Contains(skill)))
                {
                    bool aimed = skill == FirstMatchKits.ShoulderCharge || skill == FirstMatchKits.MarkedQuarry ||
                        skill == FirstMatchKits.CaltropLine;
                    if (FirstMatchKits.TryCast(s, 0, hero.id, skill, aimed ? foe.x : hero.x, aimed ? foe.y : hero.y, out _) == "")
                        casts.Add(skill);
                }
            }
            signature |= FirstMatchHeroes.CooldownLeft(s, 0) > 0;
            foreach (int skill in skills)
                if (FirstMatchKits.CooldownLeft(s, 0, skill) > 0) casts.Add(skill);
        });
        if (!signature || casts.Count != skills.Length)
            throw new InvalidOperationException($"{id} rehearsal cast {string.Join(",", casts)} of {string.Join(",", skills)}");
        Console.WriteLine($"{id} signature and {string.Join(", ", skills.Select(skill => FirstMatchKits.Table.Skill(skill).Name))}");
    }

    sealed class Expedition
    {
        readonly int player;
        uint dice;
        int next, nextEconomy, leg;

        public Expedition(int player, int seed)
        {
            this.player = player;
            dice = (uint)seed;
        }

        public void Tick(MatchState s)
        {
            if (s.tick < next) return;
            dice = unchecked(dice * 1664525u + 1013904223u);
            next = s.tick + (player == 0 ? 53 : player == 1 ? 36 : 27) + (int)(dice >> 27);
            var hero = s.units.Find(u => u.team == 0 && u.hp > 0 && IsHero(u.kind));
            var army = s.units.Where(u => u.team == 0 && u.hp > 0 && IsCombat(u.kind)).ToArray();
            if (s.tick >= nextEconomy)
            {
                nextEconomy = s.tick + (player == 0 ? 10 : 6) * Second;
                Economy(s, hero, army.Length);
            }
            if (s.mission.goals[1] == (int)MissionGoalState.Done) return;

            var target = Road[leg];
            if (player > 0 && leg == 1 && s.mission.goals[3] != (int)MissionGoalState.Done)
                target = (28, 19);
            var foe = s.units.Concat(s.buildings).Where(u => u.team == 1 && u.hp > 0 &&
                FirstMatchTerrain.Fog(s, u.x, u.y) == 2 && Gap(u, target.x, target.y) <= 10 &&
                army.Any(a => Gap(a, u.x, u.y) <= 6)).OrderBy(u => Gap(u, target.x, target.y)).FirstOrDefault();
            if (leg < Road.Length - 1 && target == Road[leg] && hero != null &&
                Gap(hero, target.x, target.y) <= 4 && foe == null)
                target = Road[++leg];

            if (hero != null && player > 0 && foe != null && Gap(hero, foe.x, foe.y) <= 4)
            {
                FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _);
                foreach (int skill in FirstMatchMissions.Kit(s.mission.id))
                {
                    FirstMatchKits.TryLearn(s, 0, skill, out _);
                    FirstMatchKits.TryCast(s, 0, hero.id, skill, foe.x, foe.y, out _);
                }
            }
            if (hero != null && (hero.targetX != target.x || hero.targetY != target.y || hero.order == "Idle"))
                FirstMatchSimulation.Issue(s, 0, hero.id, "Advance", target.x, target.y, 0);
            var followers = army.Where(u => u != hero && Gap(u, target.x, target.y) > 2 &&
                (u.order == "Idle" || Math.Abs(u.targetX - target.x) + Math.Abs(u.targetY - target.y) > 6))
                .Select(u => u.id).ToArray();
            if (followers.Length > 0) FirstMatchSimulation.IssueGroup(s, 0, followers, "Advance", target.x, target.y, out _);
        }

        void Economy(MatchState s, MatchUnit hero, int army)
        {
            var workers = s.units.Where(u => u.team == 0 && u.hp > 0 && u.kind == Peasant).ToArray();
            for (int i = 0; i < workers.Length; i++)
                if (workers[i].order == "Idle")
                    FirstMatchSimulation.Issue(s, 0, workers[i].id, "Gather", i < 3 ? 0 : 1, 0, 0);
            MatchUnit Building(string kind) => s.buildings.Find(b => b.team == 0 && b.hp > 0 && b.kind == kind);
            var hall = FirstMatchScout.Hall(s, 0);
            if (hero == null && hall != null) FirstMatchTroops.Train(s, 0, hall.id, AldrenTheWarden, out _);
            var worker = workers.FirstOrDefault(u => u.order != "Build");
            var stables = Building(Stables);
            if (player > 0 && worker != null && stables == null && s.tick >= 30 * Second)
            {
                string kind = Building(Blacksmith) == null ? Blacksmith : Stables;
                FirstMatchSimulation.TryBuild(s, 0, worker.id, kind, kind == Blacksmith ? 12 : 15, 3, out _);
            }
            if (army >= (player == 0 ? 16 : 20)) return;
            string troop = stables?.order == "Ready" ? Knight : (s.tick / Second % 3 == 0 ? Archer : Footman);
            var producer = troop == Knight ? stables : Building(troop == Archer ? ArcheryRange : Barracks);
            if (producer == null) return;
            FirstMatchTroops.Train(s, 0, producer.id, troop, out string reason);
            if (reason == FirstMatchTroops.TrainPopulation && worker != null)
                for (int x = 5; x < 17; x += 2)
                    if (FirstMatchSimulation.TryBuild(s, 0, worker.id, Farm, x, 11, out _) == "") break;
        }

        static int Gap(MatchUnit u, int x, int y) => Math.Max(Math.Abs(u.x - x), Math.Abs(u.y - y));
    }
}
#endif

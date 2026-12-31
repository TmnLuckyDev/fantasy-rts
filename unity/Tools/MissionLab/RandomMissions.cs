#if MISSION_FIXTURE
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    public static void RunRandomMissions(string[] args)
    {
        int count = args.Length > 0 ? int.Parse(args[0]) : 1000;
        int offset = args.Length > 1 ? int.Parse(args[1]) : 0;
        if (count < 1 || offset < 0 || offset > int.MaxValue - count - 568000)
            throw new ArgumentOutOfRangeException(nameof(args), "Use a positive run count and a nonnegative seed offset.");
        string folder = Path.Combine(Path.GetDirectoryName(typeof(FirstMatchFixtureVerifier).Assembly.Location), "random-save-" + offset);
        Directory.CreateDirectory(folder);
        string slot = Path.Combine(folder, $"match-{Environment.ProcessId}.json");
        var difficulties = new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard };
        int unfinished = 0;
        for (int i = offset; i < offset + count; i++)
        {
            var mission = FirstMatchMissions.All[i % 8];
            string difficulty = difficulties[i / 8 % 3];
            int seed = i + 568001;
            var random = new Random(seed);
            var saves = new Random(seed ^ 568);
            int style = random.Next(3), variant = random.Next(12);
            int nextOrder = random.Next(1, 21), orders = 0, reloads = 0;
            int observedTick = -1;
            int nextSave = saves.Next(1, 41);
            var witness = new MissionAudit(mission);
            MatchState last = null;
            MatchState Visit(MatchState state)
            {
                Equal(observedTick + 1, state.tick, "every tick is observed");
                observedTick = state.tick;
                last = state;
                witness.Check(state);
                if (state.tick >= nextSave || state.outcome != "")
                {
                    CampaignSave.Write(slot, state);
                    True(CampaignSave.TryLoad(slot, out var copy, out var info, mission.id), "campaign load: " + info.Reason);
                    Equal(MatchHash.Compute(state), MatchHash.Compute(copy), "campaign reload hash");
                    witness.Check(copy);
                    last = state = copy;
                    reloads++;
                    nextSave = state.tick + saves.Next(400, 4801);
                }

                if (state.outcome == "" && state.tick >= nextOrder)
                {
                    nextOrder += random.Next(120, 1201);
                    if (RandomMissionOrder(state, random, style)) orders++;
                }
                return state;
            }

            try
            {
                switch (mission.id)
                {
                    case "c1-01": PlayMission01(difficulty, seed, false, style == 0 ? Mission01Player.Finds : Mission01Player.Road, plain: style == 1, saveCheck: Visit); break;
                    case "c1-02": PlayMission02(difficulty, style, seed, saveCheck: Visit); break;
                    case "c1-03": PlayMission03(difficulty, style == 0 ? Mission03Player.New(variant) : style == 1 ? Mission03Player.Average(variant) : Mission03Player.Good(variant), maxTicks: 30 * 60 * MissionScript.Second, saveCheck: Visit); break;
                    case "c1-04": PlayRandomLongNight(difficulty, style, variant, Visit); break;
                    case "c1-05": PlayEmptyCamp(difficulty, variant, useSkills: style != 0, saveCheck: Visit); break;
                    case "c1-06": PlayMission06(difficulty, style, variant, reload: false, saveCheck: Visit); break;
                    case "c1-07": PlayNarrows(difficulty, style, reload: false, trace: null, seed: variant + 9, saveCheck: Visit); break;
                    case "c1-08": PlayIronbreak(difficulty, style, reload: false, seed: variant + 1, saveCheck: Visit); break;
                    default: throw new InvalidOperationException(mission.id);
                }
                True(reloads > 0, "missing reload");
                if (last.outcome == "") unfinished++;
                Console.WriteLine($"RANDOM_MISSION {i} {mission.id} {difficulty} style={style} seed={seed} {(last.outcome == "" ? "Running" : last.outcome)} {last.tick} saves={reloads} orders={orders} {MatchHash.Compute(last):x16} {last.outcomeReason}");
            }
            catch (Exception e)
            {
                throw new InvalidOperationException($"mission run {i}, {mission.id}, {difficulty}, style {style}, seed {seed}, tick {last?.tick}", e);
            }
            finally
            {
                CampaignSave.Clear(slot);
            }
        }
        Equal(0, unfinished, "runs that exhausted the driver without an outcome");
    }

    static void PlayRandomLongNight(string difficulty, int style, int variant, Func<MatchState, MatchState> visit)
    {
        var state = visit(FirstMatchSimulation.NewMission(Mission04.Def.id, difficulty: difficulty));
        var player = new Mission04Player(new[] { "new", "average", "good" }[style], variant);
        while (state.outcome == "" && state.tick < Mission04.Def.targetTicks)
        {
            player.Tick(state);
            FirstMatchSimulation.Step(state);
            state = visit(state);
        }
    }

    // Only public orders a player could issue. Pick from owned units, visible targets and public terrain.
    static bool RandomMissionOrder(MatchState s, Random random, int style)
    {
        var selection = s.units.Where(u => u.team == 0 && u.hp > 0 && !FirstMatchRaces.IsHeadquarters(u.kind)).ToArray();
        if (selection.Length == 0) return false;
        var unit = selection[random.Next(selection.Length)];
        if (FirstMatchRaces.IsWorker(unit.kind))
        {
            if (unit.order != "Idle") return false;
            return FirstMatchSimulation.Issue(s, 0, unit.id, "Gather", random.Next(3), 0, 0) == "";
        }
        if (!FirstMatchRaces.IsCombat(unit.kind) || FirstMatchRaces.IsShip(unit.kind) || FirstMatchRaces.IsHero(unit.kind))
            return false;
        var targets = s.units.Concat(s.buildings).Where(e => e.team != 0 && e.hp > 0 &&
            Math.Abs(e.x - unit.x) <= 6 && Math.Abs(e.y - unit.y) <= 6 && FirstMatchTerrain.Fog(s, e.x, e.y) == 2).ToArray();
        if (targets.Length > 0)
        {
            var enemy = targets[random.Next(targets.Length)];
            return FirstMatchSimulation.Issue(s, 0, unit.id, "Attack", enemy.x, enemy.y, enemy.id) == "";
        }
        if (style == 2 || unit.order != "Idle") return false;
        int x = unit.x + random.Next(-3, 4), y = unit.y + random.Next(-3, 4);
        return FirstMatchSimulation.Issue(s, 0, unit.id, "Move", x, y, 0) == "";
    }

    sealed class MissionAudit
    {
        readonly MissionDef mission;
        readonly int[] fired, goals, props;
        readonly List<string> opened = new List<string>();
        readonly List<int> said = new List<int>();
        readonly Dictionary<int, (string tag, string name, string portrait, int health)> people =
            new Dictionary<int, (string, string, string, int)>();
        readonly int[] watched;
        readonly HashSet<int> tagged = new HashSet<int>();
        readonly Dictionary<int, MatchUnit> entities = new Dictionary<int, MatchUnit>();

        public MissionAudit(MissionDef mission)
        {
            this.mission = mission;
            fired = Enumerable.Repeat(-1, mission.triggers.Length).ToArray();
            goals = new int[mission.goals.Length];
            props = new int[mission.areas.Length];
            watched = Enumerable.Range(0, fired.Length).Where(i =>
                mission.triggers[i].when.when == MissionWhen.Dead ||
                mission.triggers[i].when.when == MissionWhen.Lost).ToArray();
        }

        public void Check(MatchState s)
        {
            var m = s.mission;
            Equal(mission.id, m.id, "mission identity");
            for (int i = 0; i < mission.triggers.Length; i++)
            {
                int at = m.fired[i];
                var trigger = mission.triggers[i];
                if (fired[i] != -1)
                {
                    Equal(fired[i], at, "trigger fired twice");
                    continue;
                }
                if (at == -1)
                {
                    if (s.outcome == "" && trigger.when.when == MissionWhen.Time &&
                        (trigger.after < 0 || m.fired[trigger.after] >= 0) &&
                        (trigger.unless == null || !Array.Exists(trigger.unless, other => m.fired[other] >= 0)))
                    {
                        int due = trigger.when.count + (trigger.after < 0 ? 0 : m.fired[trigger.after]);
                        True(s.tick <= due, "timed trigger overdue");
                    }
                    continue;
                }

                Equal(s.tick, at, "new trigger was recorded on a different tick");
                fired[i] = at;
                True(trigger.after < 0 || fired[trigger.after] >= 0, "trigger preceded its prerequisite");
                True(trigger.requires < 0 || fired[trigger.requires] >= 0, "trigger preceded its second prerequisite");
                True(trigger.unless == null || !Array.Exists(trigger.unless, other => fired[other] >= 0),
                    "excluded trigger fired");
                if (trigger.when.when == MissionWhen.Time)
                    True(at >= trigger.when.count + (trigger.after < 0 ? 0 : fired[trigger.after]), "clock fired early");
                for (int j = 0; j < trigger.actions.Length; j++)
                {
                    var action = trigger.actions[j];
                    switch (action.act)
                    {
                        case MissionDo.Show:
                            if (goals[action.goal] == 0) goals[action.goal] = (int)MissionGoalState.Active;
                            break;
                        case MissionDo.Done: goals[action.goal] = (int)MissionGoalState.Done; break;
                        case MissionDo.Fail: goals[action.goal] = (int)MissionGoalState.Failed; break;
                        case MissionDo.Prop:
                            props[Array.FindIndex(mission.areas, a => a.name == action.area)] = (int)action.state;
                            break;
                        case MissionDo.Say:
                        case MissionDo.Talk: said.Add(i * FirstMatchMissions.ActionStride + j); break;
                        case MissionDo.Open:
                            if (!opened.Contains(action.text)) opened.Add(action.text);
                            break;
                    }
                    if (action.act == MissionDo.Win || action.act == MissionDo.Lose) break;
                }
            }

            for (int i = 0; i < goals.Length; i++)
            {
                if (s.outcome != "" && !mission.goals[i].optional && goals[i] == (int)MissionGoalState.Active)
                {
                    True(s.outcome != "Victory", "victory auto-completed an unmet main goal");
                    goals[i] = (int)MissionGoalState.Failed;
                }
                Equal(goals[i], m.goals[i], "goal disagrees with fired actions");
            }
            for (int i = 0; i < props.Length; i++) Equal(props[i], m.props[i], "prop disagrees with fired actions");
            True(said.SequenceEqual(m.said), "dialogue disagrees with fired actions");
            True(opened.SequenceEqual(m.opened), "unlocks disagree with fired actions");

            entities.Clear();
            tagged.Clear();
            foreach (var u in s.units) entities.Add(u.id, u);
            foreach (var u in s.buildings) entities.Add(u.id, u);
            if (s.ferry?.cargo != null)
                foreach (var u in s.ferry.cargo) entities.Add(u.id, u);
            foreach (var person in m.tagged)
            {
                True(tagged.Add(person.id) && person.id > 0 && person.id < s.nextId, "invalid tagged identity");
                var identity = (person.tag, person.name, person.portrait, person.health);
                if (people.TryGetValue(person.id, out var prior)) Equal(prior, identity, "tagged identity changed");
                else people.Add(person.id, identity);
                if (entities.TryGetValue(person.id, out var unit))
                    Equal(person.hero, unit.team == 0 && FirstMatchRaces.IsHero(unit.kind), "tagged hero identity");
            }
            Equal(people.Count, tagged.Count, "tagged history was lost");

            foreach (int i in watched)
            {
                var trigger = mission.triggers[i];
                if (fired[i] != s.tick && (fired[i] >= 0 || s.outcome != "" ||
                    (trigger.after >= 0 && fired[trigger.after] != -1 && fired[trigger.after] == s.tick && trigger.after > i) ||
                    (trigger.after >= 0 && fired[trigger.after] < 0) ||
                    (trigger.requires >= 0 && (fired[trigger.requires] < 0 || (fired[trigger.requires] == s.tick && trigger.requires > i))) ||
                    (trigger.unless != null && Array.Exists(trigger.unless, other => fired[other] >= 0)))) continue;
                int total = 0, dead = 0;
                foreach (var person in m.tagged)
                {
                    if (person.tag != trigger.when.who) continue;
                    total++;
                    if (!entities.ContainsKey(person.id)) dead++;
                }
                bool holds = trigger.when.when == MissionWhen.Dead ? total > 0 && dead == total :
                    dead >= Math.Max(1, trigger.when.count);
                Equal(holds, fired[i] == s.tick, "loss trigger disagrees with tagged survivors");
            }

            foreach (var job in s.progression.jobs)
                if (entities.TryGetValue(job.building, out var site) && site.team == 0)
                    True(Allowed(mission.research, job.kind), "locked research");
            if (s.settings.progression && mission.hallLimit > 0)
            {
                int level = s.progression.hall[0] + (s.progression.hallLeft[0] > 0 ? 1 : 0);
                True(level <= mission.hallLimit || opened.Contains(MissionScript.HallId(level)), "locked Hall level");
            }
            foreach (var u in s.units)
                if (u.team == 0 && u.queued > 0 && FirstMatchRaces.IsHeadquarters(u.kind)) CheckQueue(s, u);
            foreach (var b in s.buildings)
                if (b.team == 0)
                {
                    if (b.order == "Building")
                        True(Allowed(mission.buildings, b.kind), "locked construction");
                    CheckQueue(s, b);
                }
        }

        bool Allowed(string[] list, string key) => list == null || Array.IndexOf(list, key) >= 0 || opened.Contains(key);

        void CheckQueue(MatchState s, MatchUnit producer)
        {
            for (int i = 0; i < producer.queued; i++)
            {
                string kind = FirstMatchTroops.KindAt(s, producer, i);
                True(FirstMatchRaces.IsHero(kind) ? mission.heroMayReturn && FirstMatchMissions.Hero(mission)?.Kind == kind :
                    Allowed(mission.units, kind), "locked recruitment");
            }
        }
    }
}
#endif

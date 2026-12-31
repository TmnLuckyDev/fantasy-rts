#if MISSION_FIXTURE
using System;
using System.Collections.Generic;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    static readonly string[] CurvePlayers = { "new", "average", "good" };

    public static void RunCampaignCurve(string[] args)
    {
        int seeds = args.Length > 1 ? int.Parse(args[1]) : 30;
        string pick = args.Length > 2 ? args[2] : null;
        string profile = args.Length > 3 ? args[3] : null;
        int firstSeed = args.Length > 4 ? int.Parse(args[4]) : 1;
        if (profile != null && !CurvePlayers.Contains(profile))
            throw new ArgumentException("Player must be new, average or good.");
        if (firstSeed < 1 || seeds < firstSeed)
            throw new ArgumentException("Seed bounds must be positive and ordered.");
        Console.WriteLine("mission,difficulty,player,seed,attempt,sequence,outcome,ticks,startLevel,endLevel,startXp,endXp,startLearned,endLearned,losses,heroFalls,buyOrders,buyGold,buyLowGold,returns,heroAbsentTicks,stars,kit,casts,fielded,used");
        foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            if (pick != null && difficulty != pick) continue;
            for (int player = 0; player < CurvePlayers.Length; player++)
            for (int seed = firstSeed; seed <= seeds; seed++)
            {
                if (profile != null && profile != CurvePlayers[player]) continue;
                var record = new CampaignRecord();
                bool sequence = true;
                foreach (var mission in FirstMatchMissions.All)
                {
                    bool won = false;
                    for (int attempt = 1; attempt <= 3 && !won; attempt++)
                        won = CurveAttempt(record, mission, difficulty, player, seed, attempt, sequence);
                    sequence &= won;
                }
            }
        }
    }

    static bool CurveAttempt(CampaignRecord record, MissionDef mission, string difficulty,
        int player, int seed, int attempt, bool sequence)
    {
        var s = FirstMatchCampaign.Start(record, mission.id, difficulty: difficulty);
        var hero = s.units.Find(u => u.team == 0 && FirstMatchRaces.IsHero(u.kind));
        int Xp() => FirstMatchHeroes.Xp(s, 0, hero.kind);
        int startXp = Xp(), startLearned = s.kits?.learned[0] ?? 0;
        var kit = Sorted(s.kits?.skill.Take(FirstMatchKits.Slots).Where(id => id > 0) ?? Enumerable.Empty<int>());
        int variant = seed - 1 + (attempt - 1) * 31;
        int limit = 25 * 60 * Second;
        var observations = new CurveObservations();
        observations.Observe(s);
        void BeforeStep(MatchState state, int gold)
        {
            observations.Commands(state, gold);
            observations.Observe(state);
        }
        if (mission.id == Mission06.Id)
            PlayMission06(difficulty, player, variant, false, s, BeforeStep);
        else if (mission.id == Mission07.Def.id)
            PlayNarrows(difficulty, player, false, null, s, variant, BeforeStep);
        else
        {
            var act = CurvePlayer(s, player, variant);
            while (s.tick < limit && s.outcome.Length == 0)
            {
                int gold = s.bank[0];
                act();
                BeforeStep(s, gold);
                FirstMatchSimulation.Step(s);
            }
        }
        observations.Observe(s);

        int stars = FirstMatchCampaign.Record(record, s);
        int endXp = Xp();
        Console.WriteLine(string.Join(",", mission.id, difficulty, CurvePlayers[player], seed, attempt, sequence ? 1 : 0,
            s.outcome.Length == 0 ? "Timeout" : s.outcome, s.tick, FirstMatchHeroes.Level(startXp),
            FirstMatchHeroes.Level(endXp), startXp, endXp, startLearned, s.kits?.learned[0] ?? 0,
            observations.Losses, observations.Falls, observations.Buys, observations.BuyGold,
            observations.LowGoldBuys, observations.Returns, observations.AbsentTicks, stars,
            kit, Sorted(observations.Casts), Sorted(observations.Fielded), Sorted(observations.Used)));
        return stars > 0;
    }

    static string Sorted<T>(IEnumerable<T> values) => string.Join("|", values.OrderBy(x => x));

    static Action CurvePlayer(MatchState s, int player, int variant)
    {
        switch (s.mission.id)
        {
            case "c1-01":
                var road = new Mission01Player(variant + 1)
                {
                    Careless = player == 0, Plain = player == 1,
                    Route = player == 2 ? Mission01Player.Finds : Mission01Player.Road,
                };
                return () => road.Act(s);
            case "c1-02":
                var reeds = new ReedmarshPlayer(player, variant + 1);
                return () => reeds.Act(s);
            case Mission03.Id:
                var p = player == 0 ? Mission03Player.New(variant) :
                    player == 1 ? Mission03Player.Average(variant) : Mission03Player.Good(variant);
                var bot = new Mission03Bot { s = s, p = p, run = new Mission03Run { state = s } };
                return () =>
                {
                    if (s.tick >= p.start + p.variant * 7 && (s.tick + p.variant * 13) % p.think == 0)
                        bot.Think();
                    bot.TrackHero();
                };
            case "c1-04":
                var hold = new Mission04Player(CurvePlayers[player], variant + 1);
                return () => hold.Tick(s);
            case "c1-05":
                var camp = new EmptyCampPlayer(player, variant);
                return () => camp.Act(s);
            case "c1-08":
                var fort = new IronbreakPlayer(player, variant);
                return () => fort.Act(s);
            default:
                throw new InvalidOperationException("No campaign lab player for " + s.mission.id);
        }
    }

    sealed class CurveObservations
    {
        readonly HashSet<int> units = new HashSet<int>();
        readonly int[] kitReady = new int[FirstMatchKits.Slots];
        int signatureReady;
        bool heroUp, heroQueued;
        public readonly HashSet<int> Casts = new HashSet<int>();
        public readonly HashSet<string> Fielded = new HashSet<string>(StringComparer.Ordinal);
        public readonly HashSet<string> Used = new HashSet<string>(StringComparer.Ordinal);
        public int Losses, Falls, Buys, BuyGold, LowGoldBuys, Returns, AbsentTicks;

        public void Commands(MatchState s, int startGold)
        {
            bool queued = FirstMatchHeroes.LivingHero(s, 0) == null && FirstMatchTroops.HasHero(s, 0);
            if (queued && !heroQueued)
            {
                Buys++;
                BuyGold += startGold - s.bank[0];
                if (s.bank[0] < FirstMatchTroops.GoldCost("Footman")) LowGoldBuys++;
            }
            heroQueued = queued;
            int ready = s.heroes?.ready[0] ?? 0;
            if (ready > signatureReady) Casts.Add(0);
            signatureReady = ready;
            if (s.kits == null || s.kits.version == 0) return;
            for (int i = 0; i < kitReady.Length; i++)
            {
                if (s.kits.ready[i] > kitReady[i]) Casts.Add(s.kits.skill[i]);
                kitReady[i] = s.kits.ready[i];
            }
        }

        public void Observe(MatchState s)
        {
            bool up = false;
            int alive = 0;
            foreach (var u in s.units.Concat(s.ferry?.cargo ?? Enumerable.Empty<MatchUnit>()))
            {
                if (u.team != 0 || FirstMatchRaces.IsHeadquarters(u.kind)) continue;
                if (FirstMatchRaces.IsHero(u.kind)) { up |= u.hp > 0; continue; }
                if (u.hp <= 0) continue;
                alive++;
                units.Add(u.id);
                Fielded.Add(u.kind);
                if (u.order == "Attack" || u.order == "Gather" || u.order == "Build" ||
                    u.fightTarget != 0 || u.cooldown > 0 || (u.kind == "Scout" || FirstMatchRaces.IsShip(u.kind)) && u.order == "Move")
                    Used.Add(u.kind);
            }
            Losses = units.Count - alive;
            if (s.tick > 0)
            {
                if (heroUp && !up) Falls++;
                if (!heroUp && up) Returns++;
                if (!up) AbsentTicks++;
            }
            heroUp = up;
        }
    }
}

namespace AshAndIron.Game
{
    // Campaign persistence is supplied by Unity. This lab uses the in-memory campaign record.
    public interface ISetupStore
    {
        bool TrySet(string key, string value);
        string Get(string key, string fallback);
        void Set(string key, string value);
    }
}
#endif

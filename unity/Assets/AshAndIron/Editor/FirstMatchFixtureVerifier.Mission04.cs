using System;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using static AshAndIron.Game.Rules.MissionScript;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyMission04(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        Equal("", FirstMatchMissions.Check(Mission04.Def), "mission 4 data");
        foreach (var t in Mission04.Def.triggers)
            foreach (var a in t.actions)
                if (a.act == MissionDo.Say) True(a.text.Length <= 60, "mission 4 line fits");

        foreach (string difficulty in new[] { MatchSetup.Easy, MatchSetup.Normal, MatchSetup.Hard })
        {
            var start = FirstMatchSimulation.NewMission(Mission04.Def.id, difficulty: difficulty);
            True(start != null, "Twinmere loads");
            Equal(4, start.units.Count(u => u.team == 0 && u.kind == "Peasant" && u.order == "Idle"), "workers start idle");
            Equal(0, start.units.Count(u => u.team == 1), "no enemy on the opening camera");
            Equal(600 * Second, FirstMatchMissions.Goals(start).Single().TicksLeft, "town hall hold clock");

            // Advance the clock through each deployment. Remove the last cohort so
            // all bays are tested without making placement depend on combat.
            int waveSize = difficulty == MatchSetup.Easy ? 5 : difficulty == MatchSetup.Normal ? 7 : 8;
            foreach (int seconds in new[] { 75, 150, 255, 340, 430, 524, 545 })
            {
                foreach (var e in start.units.Where(u => u.team == 1)) e.hp = 0;
                if (seconds == 545)
                {
                    start.tick = 540 * Second - 1;
                    FirstMatchSimulation.Step(start);
                }
                start.tick = seconds * Second - 1;
                FirstMatchSimulation.Step(start);
                var raiders = start.units.Where(u => u.team == 1 && u.order == "Advance").ToArray();
                Equal(waveSize, raiders.Length, "deployment count at " + seconds);
                bool split = difficulty == MatchSetup.Hard && seconds >= 340;
                Equal(split, raiders.Any(u => u.x > 79) && raiders.Any(u => u.x < 78), "split deployment at " + seconds);
                Equal(difficulty == MatchSetup.Hard && seconds == 545, raiders.Any(u => u.kind == "Siege Engine"), "last Hard siege engine");
            }
        }

        // Hero-first (waits, or leaves and returns), defenders-first, and skipped.
        foreach (bool enterEarly in new[] { false, true })
        foreach (bool leave in new[] { false, true })
        {
            var s = FirstMatchSimulation.NewMission(Mission04.Def.id);
            var hero = s.units.Single(Mission04Player.OwnHero);
            int stone = s.bank[2];
            s.tick = 180 * Second - 2;
            if (enterEarly) { hero.x = 62; hero.y = 35; }
            FirstMatchSimulation.Step(s);
            Equal((int)MissionGoalState.Hidden, s.mission.goals[1], "the wagon is unavailable before three minutes");
            FirstMatchSimulation.Step(s);
            Equal((int)MissionGoalState.Active, s.mission.goals[1], "the wagon appears at three minutes");
            if (leave) { hero.x = 71; hero.y = 40; }
            foreach (var e in s.mission.tagged.Where(e => e.tag == "wagon-guard"))
                FirstMatchSimulation.Find(s, e.id).hp = 0;
            FirstMatchSimulation.Step(s);
            if (!enterEarly || leave)
            {
                Equal(stone, s.bank[2], "guard kills alone award nothing while the hero is away");
                hero.x = 62; hero.y = 35;
                FirstMatchSimulation.Step(s);
            }
            Equal((int)MissionGoalState.Done, s.mission.goals[1], "all wagon orders can finish");
            FirstMatchSimulation.Step(s);
            Equal(stone + 200, s.bank[2], "wagon stone is awarded once");
        }

        var lostBess = FirstMatchSimulation.NewMission(Mission04.Def.id);
        MissionKill(lostBess, "bess");
        lostBess.tick = 180 * Second - 1;
        FirstMatchSimulation.Step(lostBess);
        Equal((int)MissionGoalState.Active, lostBess.mission.goals[1], "the wagon appears without Bess");
        MissionKill(lostBess, "wagon-guard");
        var wagon = Mission04.Def.Area("wagon");
        var rescuer = lostBess.units.Single(Mission04Player.OwnHero);
        rescuer.x = wagon.CentreX;
        rescuer.y = wagon.CentreY;
        FirstMatchSimulation.Step(lostBess);
        Equal((int)MissionGoalState.Done, lostBess.mission.goals[1], "the wagon can be rescued without Bess");
        True(!Enumerable.Range(0, FirstMatchMissions.LineCount(lostBess))
            .Any(i => FirstMatchMissions.Line(lostBess, i).Speaker == "Bess"), "only a living Bess speaks at the wagon");

        var boundary = FirstMatchSimulation.NewMission(Mission04.Def.id);
        boundary.tick = 600 * Second - 1;
        FirstMatchSimulation.Find(boundary, boundary.mission.tagged.Single(e => e.tag == "home").id).hp = 0;
        FirstMatchSimulation.Step(boundary);
        Equal("Defeat", boundary.outcome, "hall falls on the hold tick before the win is latched");

        var late = FirstMatchSimulation.NewMission(Mission04.Def.id);
        FirstMatchSimulation.Find(late, late.mission.tagged.Single(e => e.hero).id).hp = 0;
        late.tick = 600 * Second - 1;
        FirstMatchSimulation.Step(late);
        Equal("", late.outcome, "a fallen hero does not end a base mission");
        Equal((int)MissionGoalState.Failed, late.mission.goals[1], "unclaimed wagon closes at the end of the hold");
        var lateHall = FirstMatchSimulation.Find(late, late.mission.tagged.Single(e => e.tag == "home").id);
        late.bank[0] = 460; late.bank[1] = 80;
        Equal("", FirstMatchTroops.Train(late, 0, lateHall.id, "Aldren the Warden", out _), "hero is recruitable without hall tiers");
        lateHall.hp = 0;
        late.tick = 630 * Second - 1;
        FirstMatchSimulation.Step(late);
        Equal("Victory", late.outcome, "hall loss after the hold cannot undo victory");

        // A live playthrough and a resumed copy receive identical public player commands.
        var played = FirstMatchSimulation.NewMission(Mission04.Def.id, difficulty: MatchSetup.Hard);
        var player = new Mission04Player("good", 0);
        MatchState loaded = null;
        Mission04Player replay = null;
        while (played.outcome == "" && played.tick < 640 * Second)
        {
            if (played.tick == 350 * Second)
            {
                True(played.units.Any(u => u.team == 1), "save during a two-bank assault");
                loaded = MatchSaveStore.Parse(MatchSaveStore.Text(played));
                True(MatchSaveStore.IsValid(loaded), "middle save loads");
                Equal(MatchHash.Compute(played), MatchHash.Compute(loaded), "same state at the save");
                replay = player.Copy();
            }
            player.Tick(played);
            FirstMatchSimulation.Step(played);
            if (loaded == null) continue;
            replay.Tick(loaded);
            FirstMatchSimulation.Step(loaded);
        }
        Equal("Victory", played.outcome, "good player holds Hard");
        Equal(630 * Second, played.tick, "all three closing lines precede the win");
        Equal((int)MissionGoalState.Done, played.mission.goals[1], "the sortie completes during a real defense");
        True(loaded != null && loaded.outcome == played.outcome, "resumed defense reaches the same end");
        Equal(MatchHash.Compute(played), MatchHash.Compute(loaded), "resume ends on the same hash");

        var passive = FirstMatchSimulation.NewMission(Mission04.Def.id);
        while (passive.outcome == "" && passive.tick < 630 * Second) FirstMatchSimulation.Step(passive);
        Equal("Defeat", passive.outcome, "raiders reach and raze the undefended hall");
        keys.Append(" mission_04=1");
    }

    // Balance driver: public commands only, fixed player knowledge of the local map,
    // a few seconds between looks, and ordinary aim/placement errors left in play.
    public sealed class Mission04Player
    {
        readonly string style;
        uint dice;
        int next, economy, sorties, gather;

        public Mission04Player(string style, int seed)
        {
            this.style = style;
            dice = (uint)seed * 2654435761u + 1;
        }

        public Mission04Player Copy() => (Mission04Player)MemberwiseClone();

        public void Tick(MatchState s)
        {
            if (s.tick < next) return;
            dice = unchecked(dice * 1664525u + 1013904223u);
            next = s.tick + (style == "new" ? 5 + (int)(dice >> 16) % 6 : 2 + (int)(dice >> 16) % 4) * Second;
            Act(s, s.units.Find(OwnHero));
        }
        public static bool OwnHero(MatchUnit u) => u.team == 0 && u.hp > 0 && u.kind == "Aldren the Warden";
        static bool Men(MatchUnit u) => u.team == 0 && u.hp > 0 && (OwnHero(u) || u.kind == "Footman" || u.kind == "Pikeman" || u.kind == "Archer");
        static bool Foes(MatchUnit u) => u.team == 1 && u.hp > 0;
        public static int HeroPercent(MatchState s, MatchUnit hero) => hero == null ? 0 : hero.hp * 100 / FirstMatchProgression.MaxHp(s, hero);
        static int Gap(MatchUnit u, int x, int y) => Math.Max(Math.Abs(u.x - x), Math.Abs(u.y - y));

        void Act(MatchState s, MatchUnit hero)
        {
            bool novice = style == "new", good = style == "good";
            var army = s.units.Where(Men).ToArray();
            var workers = s.units.Where(u => u.team == 0 && u.hp > 0 && u.kind == "Peasant").ToArray();
            var hall = s.units.Find(u => u.team == 0 && u.kind == "Town Hall");
            var seen = s.units.Where(u => Foes(u) && FirstMatchTerrain.Fog(s, u.x, u.y) == 2).ToArray();
            var danger = seen.Where(u => Gap(u, 70, 43) <= 11).OrderBy(u => Gap(u, 70, 43)).FirstOrDefault();
            if (hero == null && !novice && hall != null && hall.queued == 0)
                FirstMatchTroops.Train(s, 0, hall.id, "Aldren the Warden", out _);

            if (s.tick >= gather && workers.Length > 0)
            {
                gather = s.tick + (novice ? 35 : 16) * Second;
                int sent = 0;
                foreach (var w in workers)
                    if (w.order == "Idle" && ++sent <= (novice ? 1 : 3))
                        FirstMatchSimulation.Issue(s, 0, w.id, "Gather", w.id % 4 == 0 ? 1 : 0, 0, w.id % 4 == 0 ? 0 : FirstMatchDeposits.Key(67, 21) + 1);
            }

            if (s.tick >= economy)
            {
                economy = s.tick + (novice ? 32 : good ? 20 : 26) * Second;
                var worker = workers.FirstOrDefault(u => u.order != "Build" && u.order != "Repair");
                var tower = s.buildings.Find(b => b.team == 0 && b.kind == "Guard Tower");
                if (!novice && worker != null)
                {
                    var repair = hall != null && hall.hp < FirstMatchProgression.MaxHp(s, hall) * 3 / 4 ? hall :
                        tower != null && tower.hp < FirstMatchProgression.MaxHp(s, tower) / 2 ? tower : null;
                    if (repair != null) FirstMatchSimulation.TryRepair(s, 0, new[] { worker.id }, repair.id, out _);
                    else if (s.buildings.Count(b => b.team == 0 && b.kind == "Guard Tower") < (good ? 2 : 1))
                        FirstMatchSimulation.TryBuild(s, 0, worker.id, "Guard Tower", 72, 39, out _);
                }

                var range = s.buildings.Find(b => b.team == 0 && b.kind == "Archery Range");
                var barracks = s.buildings.Find(b => b.team == 0 && b.kind == "Barracks");
                if (army.Length < (novice ? 9 : good ? 14 : 11))
                {
                    bool infantry = army.Count(u => u.kind == "Footman" || u.kind == "Pikeman") <= army.Count(u => u.kind == "Archer");
                    var producer = infantry ? barracks : range;
                    if (producer != null)
                    {
                        var notice = FirstMatchTroops.Train(s, 0, producer.id, infantry ? (novice ? "Footman" : "Pikeman") : "Archer", out string reason);
                        if (notice != "" && reason == FirstMatchTroops.TrainPopulation && worker != null && worker.order != "Repair")
                            FirstMatchSimulation.TryBuild(s, 0, worker.id, "Farm", 66, 46, out _);
                    }
                }
            }

            if (hero != null && !novice)
            {
                FirstMatchKits.TryLearn(s, 0, good ? FirstMatchKits.Brace : FirstMatchKits.RallyingHorn, out _);
                FirstMatchKits.TryLearn(s, 0, good ? FirstMatchKits.RallyingHorn : FirstMatchKits.ShoulderCharge, out _);
                var foe = seen.OrderBy(u => Gap(u, hero.x, hero.y)).FirstOrDefault();
                if (foe != null && Gap(foe, hero.x, hero.y) <= 3)
                {
                    FirstMatchHeroes.TryCast(s, 0, hero.id, hero.x, hero.y, out _);
                    if (good && HeroPercent(s, hero) < 70) FirstMatchKits.TryCast(s, 0, hero.id, FirstMatchKits.Brace, hero.x, hero.y, out _);
                    FirstMatchKits.TryCast(s, 0, hero.id, FirstMatchKits.RallyingHorn, hero.x, hero.y, out _);
                }
            }

            var party = army;
            if (good && HeroPercent(s, hero) < 35 && hero != null)
            {
                FirstMatchSimulation.Issue(s, 0, hero.id, "Move", 68, 45, 0);
                party = army.Where(u => u != hero).ToArray();
            }

            if (good && danger != null)
            {
                var siege = seen.FirstOrDefault(u => u.kind == "Siege Engine" && Gap(u, hero?.x ?? 70, hero?.y ?? 43) <= 8);
                if (siege != null)
                {
                    foreach (var u in party.Where(u => u.kind != "Archer"))
                        FirstMatchSimulation.Issue(s, 0, u.id, "Attack", siege.x, siege.y, siege.id);
                    party = party.Where(u => u.kind == "Archer").ToArray();
                }
            }

            if (party.Length == 0) return;
            if (danger != null)
            {
                int x = danger.x > 74 ? 75 : 71, y = danger.x > 74 ? 44 : 39;
                if (novice)
                {
                    x = 71; y = 42;
                }
                if (party.Any(u => Gap(u, x, y) > 3 && u.order != "Advance"))
                    FirstMatchSimulation.IssueGroup(s, 0, party.Select(u => u.id).ToArray(), "Advance", x, y, out _);
            }
            else if (hero != null && !novice && sorties < 7 && s.mission.goals[1] == (int)MissionGoalState.Active && s.tick < 295 * Second)
            {
                sorties++;
                FirstMatchSimulation.IssueGroup(s, 0, party.Select(u => u.id).ToArray(), "Advance", 63, 35, out _);
                if (Gap(hero, 63, 35) <= 3 && hero.order == "Idle")
                    FirstMatchSimulation.Issue(s, 0, hero.id, "Advance", 63, 35, 0);
            }
            else if (party.Any(u => Gap(u, 71, 41) > 6 && u.order != "Advance"))
                FirstMatchSimulation.IssueGroup(s, 0, party.Select(u => u.id).ToArray(), "Advance", 71, 41, out _);
        }
    }
}

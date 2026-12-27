using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyHallAndOgre(StringBuilder keys)
    {
        VerifyHallDefense();
        keys.Append(" hall_defense=1");
        foreach (var race in new[] { "human", "orc", "dwarf", "elf", "undead" })
        {
            var s = FirstMatchSimulation.NewMatch(new MatchSetup { playerRace = race, opponentRace = race });
            foreach (var hall in s.units.FindAll(FirstMatchSimulation.IsHeadquarters))
            {
                Equal(FirstMatchRaces.HallHitPoints, hall.hp, "both halls start at full HP");
                Equal(hall.hp, FirstMatchProgression.MaxHp(s, hall), "hall max HP uses the same row");
                Equal(hall.hp, FirstMatchSimulation.RepairMaxHp(hall), "repair uses the same row");
            }
        }
        VerifyOldHallSave();
        keys.Append(" hall_hp=1");
        VerifyOgreCleave();
        keys.Append(" ogre_cleave=1");
    }

    static MatchUnit HallOgreUnit(MatchState s, int seat, string kind, int x, int y, string order = "Stop")
    {
        var unit = FirstMatchSimulation.Add(s, s.nextId++, seat, kind, x, y, FirstMatchRaces.SpawnHp(kind));
        unit.order = order;
        return unit;
    }

    static void VerifyHallDefense()
    {
        foreach (var (seat, computer) in new[] { (0, false), (1, false), (1, true) })
        {
            int foe = 1 - seat;
            var s = FirstMatchSimulation.NewMatch(new MatchSetup
            {
                playerRace = seat == 0 ? "human" : "elf", opponentRace = seat == 0 ? "elf" : "orc",
                computerSeat1 = computer
            });
            s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u));
            var hall = s.units.Find(u => u.team == seat);
            hall.x = 6; hall.y = 17;
            var blade = FirstMatchRaces.Kind("elf", Role.Blade);
            var hidden = HallOgreUnit(s, foe, blade, 3, 17);
            var tooFar = HallOgreUnit(s, foe, blade, 10, 17);
            var worker = HallOgreUnit(s, foe, FirstMatchRaces.Kind("elf", Role.Worker), 7, 17);
            FirstMatchTerrain.RecomputeFog(s);
            True(FirstMatchSimulation.Concealed(s, hidden) && !FirstMatchSimulation.TeamSees(s, seat, hidden), "the forest hides an in-range enemy");
            FirstMatchSimulation.Step(s, NoThink);
            Equal(0, s.missiles.list.Count, "the hall skips a hidden fighter, a distant fighter and a worker");
            var edge = HallOgreUnit(s, foe, blade, 9, 17);
            var tied = HallOgreUnit(s, foe, blade, 6, 20);
            int startHp = edge.hp;
            hall.fightUntil = int.MaxValue;
            FirstMatchTerrain.RecomputeFog(s);
            FirstMatchSimulation.Step(s, NoThink);
            Equal(0, s.missiles.list.Count, "a scripted passive hall can skip firing");
            hall.fightUntil = 0;
            hall.cooldown = 10;
            FirstMatchTerrain.RecomputeFog(s);
            FirstMatchSimulation.Step(s, NoThink);
            var shot = s.missiles.list[0];
            Equal((hall.id, edge.id, s.tick + 4), (shot.attacker, shot.target, shot.arrives), "the hall launches at the range edge and breaks a tie by ID");
            Equal(10, hall.cooldown, "fire does not use the hall's recruitment timer");
            int fired = s.tick;
            while (s.tick < fired + FirstMatchRaces.HallShotTicks - 1) FirstMatchSimulation.Step(s, NoThink);
            Equal(startHp - FirstMatchRaces.HallShotPower + FirstMatchCombat.Armor(edge.kind), edge.hp, "one hit after a flight of four ticks");
            Equal(startHp, tied.hp, "there is no splash");
            Equal(startHp, tooFar.hp, "the distant opponent is untouched");
            Equal(FirstMatchRaces.SpawnHp(worker.kind), worker.hp, "the worker is untouched");
            Equal(0, s.missiles.list.Count, "no early second missile");
            FirstMatchSimulation.Step(s, NoThink);
            Equal(edge.id, s.missiles.list[0].target, "the hall fires again exactly one second later");
            hall.hp = 0;
            FirstMatchSimulation.Step(s, NoThink);
            True(!s.units.Contains(hall) && s.missiles.list.Count == 1, "a destroyed hall leaves only its missile already in flight");
        }
    }

    static void VerifyOldHallSave()
    {
        var original = FirstMatchSimulation.NewMatch();
        var hall = original.units.Find(u => u.id == 1);
        hall.hp = 1187;
        original.units.Find(u => u.id == 7).hp = 1500;
        var legacy = MatchSaveStore.Text(original).Replace(",\"fightUntil\":0", "");
        var restored = MatchSaveStore.Parse(legacy);
        True(MatchSaveStore.IsValid(restored), "the old save still validates");
        FirstMatchSimulation.Step(restored, NoThink);
        Equal(1187, restored.units.Find(u => u.id == 1).hp, "the damaged hall resumes at its original HP");
        Equal(1500, restored.units.Find(u => u.id == 7).hp, "an old full hall also resumes at its original HP");
    }

    static void VerifyOgreCleave()
    {
        foreach (int seat in new[] { 0, 1 })
        {
            int foe = 1 - seat;
            const int hero = 3, cleavingSwing = 31;
            var kit = new HeroLoadout { Hero = hero };
            kit.Skills[0] = FirstMatchKits.Table.Hero(hero).Signature;
            kit.Skills[1] = cleavingSwing;
            kit.Ranks[0] = kit.Ranks[1] = 1;
            var s = FirstMatchSimulation.NewMatch(new MatchSetup
            {
                playerRace = "orc", opponentRace = "orc", computerSeat1 = false,
                loadout0 = seat == 0 ? kit : null, loadout1 = seat == 1 ? kit : null
            });
            s.heroes.version = 1;
            s.heroes.xp[seat * 2] = FirstMatchHeroes.MaxXp;
            Equal("", FirstMatchKits.TryLearn(s, seat, cleavingSwing, out _), "learn the hero's separate cleave");
            s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u));
            var ogre = HallOgreUnit(s, seat, FirstMatchRaces.Ogre, 17, 12, "Idle");
            var primary = HallOgreUnit(s, foe, FirstMatchRaces.Grunt, 18, 12);
            var own = HallOgreUnit(s, seat, FirstMatchRaces.Grunt, 18, 11);
            var extra = HallOgreUnit(s, foe, FirstMatchRaces.Grunt, 19, 13);
            var untouched = HallOgreUnit(s, foe, FirstMatchRaces.Grunt, 19, 12);
            var outside = HallOgreUnit(s, foe, FirstMatchRaces.Grunt, 20, 12);
            s.units.Remove(extra);
            s.units.Add(extra); // An unloaded unit returns at the end of the list.
            int hp = primary.hp;
            FirstMatchTerrain.RecomputeFog(s);
            Equal("", FirstMatchSimulation.Issue(s, seat, ogre.id, "Attack", primary.x, primary.y, primary.id), "order the Ogre's primary hit");
            FirstMatchSimulation.Step(s, NoThink);
            True(primary.hp < hp, "Ogre hit its primary");
            Equal(hp - FirstMatchCombat.Scaled(hp - primary.hp, FirstMatchRaces.OgreCleavePercent), extra.hp, "one adjacent enemy takes 20 percent");
            Equal((hp, hp, hp), (own.hp, untouched.hp, outside.hp), "allies, second adjacent enemies and farther enemies stay untouched");
        }
    }
}

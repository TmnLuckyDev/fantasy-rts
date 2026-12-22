using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    private static string StripDefaultElfAmbush(string json) =>
        json.Replace(",\"ambushRevealedUntil\":0,\"ambushWalking\":false", "").Replace(",\"fightTarget\":0,\"fightHome\":0,\"fightUntil\":0", ""); // AI-320: the idle fight overlay is also new state

    private static void VerifyElfAmbush(StringBuilder keys)
    {
        FirstMatchMapSource.Install();
        foreach (int elfSeat in new[] { 0, 1 }) VerifyAmbushDetection(elfSeat);

        var s = RaceArena(FirstMatchRaces.Elf, MatchSetup.Human);
        var archer = Troop(s, s.nextId++, 0, FirstMatchRaces.SylvanArcher, 3, 17);
        var enemy = Troop(s, s.nextId++, 1, FirstMatchTroops.Archer, 5, 17);
        enemy.order = "Stop";
        True(FirstMatchVisibility.Concealed(s, archer), "elf_ambush: First Land wood is forest cover");
        Refog(s);
        False(FirstMatchSimulation.CanSee(s, enemy, archer), "elf_ambush: the computer uses its own detection");
        FirstMatchSimulation.Step(s, NoThink);
        int fireTick = s.tick;
        Equal(fireTick + 60, archer.ambushRevealedUntil, "elf_ambush: a shot reveals at launch");
        True(s.missiles.list.Exists(m => m.attacker == archer.id), "elf_ambush: a concealed archer can fire");
        True(FirstMatchSimulation.CanSee(s, enemy, archer), "elf_ambush: the computer sees the revealed shooter");
        Accept(s, 0, archer.id, "Stop", 0, 0, 0);

        var restored = JsonUtility.FromJson<MatchState>(JsonUtility.ToJson(s));
        var copy = FirstMatchSimulation.Find(restored, archer.id);
        Equal(fireTick + 60, copy.ambushRevealedUntil, "elf_ambush: reveal timer survives a save");
        Equal(MatchHash.Compute(s), MatchHash.Compute(restored), "elf_ambush: save preserves deterministic state");
        copy.ambushRevealedUntil++;
        True(MatchHash.Compute(s) != MatchHash.Compute(restored), "elf_ambush: the hash covers the timer");

        while (s.tick < fireTick + 59) FirstMatchSimulation.Step(s, NoThink);
        False(FirstMatchVisibility.Concealed(s, archer), "elf_ambush: still revealed on tick 59");
        FirstMatchSimulation.Step(s, NoThink);
        True(FirstMatchVisibility.Concealed(s, archer), "elf_ambush: cover returns on tick 60");
        FirstMatchSimulation.SkillHit(s, 1, enemy.kind, archer, 1);
        Equal(s.tick + 60, archer.ambushRevealedUntil, "elf_ambush: damage reveals");
        False(FirstMatchVisibility.Concealed(s, archer), "elf_ambush: a hit immediately breaks cover");

        int sight = FirstMatchRaces.Of(FirstMatchRaces.WoodlandScout).Sight;
        Equal((FirstMatchScout.Sight * 11 + 5) / 10, sight, "elf_ambush: Woodland Scout sight is rounded from 110 percent");
        Debug.Log("AI261_ELF_AMBUSH kinds=3 seats=2 reveal_px=36 scout_reveal_px=112 reveal_ticks=" + (s.tick - fireTick) + " elf_scout_sight=" + sight);
        keys.Append(" elf_ambush=1");
    }

    private static void VerifyAmbushDetection(int elfSeat)
    {
        int enemySeat = 1 - elfSeat;
        var s = elfSeat == 0 ? RaceArena(FirstMatchRaces.Elf, MatchSetup.Human) : RaceArena(MatchSetup.Human, FirstMatchRaces.Elf);
        s.settings = FirstMatchSettings.SkirmishDefaults();
        s.settings.map = FirstMatchSettings.PinewatchVale;
        var elf = Troop(s, s.nextId++, elfSeat, FirstMatchRaces.ForestSentinel, 7, 3); // Forest at (7,2).
        var observer = Troop(s, s.nextId++, enemySeat, FirstMatchTroops.Archer, 9, 3);
        FirstMatchTwoSeats.Enable(s);
        foreach (var kind in new[] { FirstMatchRaces.Bladedancer, FirstMatchRaces.SylvanArcher, FirstMatchRaces.ForestSentinel })
        {
            elf.kind = kind;
            True(FirstMatchVisibility.Concealed(s, elf), kind + " conceals beside a cardinal forest tile");
        }
        elf.kind = FirstMatchRaces.ThornGuard;
        False(FirstMatchVisibility.Concealed(s, elf), "elf_ambush: other Elf kinds are ineligible");
        elf.kind = FirstMatchRaces.ForestSentinel;
        elf.x = 8;
        False(FirstMatchVisibility.Concealed(s, elf), "elf_ambush: a diagonal forest tile gives no cover");
        elf.x = 7;

        Equal(2, FirstMatchTerrain.Fog(s, enemySeat, elf.x, elf.y), "elf_ambush: the enemy still sees the ground");
        True(FirstMatchSimulation.TeamSees(s, elfSeat, elf), "elf_ambush: the owning seat still sees the unit");
        False(FirstMatchSimulation.TeamSees(s, enemySeat, elf), "elf_ambush: an enemy two cells away cannot see it");
        True(FirstMatchSimulation.AutoTarget(s, observer) == null, "elf_ambush: automatic strikes skip the hidden unit");
        Equal("Target is hidden by fog. Scout it again.", FirstMatchSimulation.Issue(s, enemySeat, observer.id, "Attack", elf.x, elf.y, elf.id), "elf_ambush: direct attacks on hidden targets refuse");

        observer.x = 8; observer.y = 4;
        False(FirstMatchSimulation.TeamSees(s, enemySeat, elf), "elf_ambush: a diagonal observer is outside 36 px");
        observer.y = 3;
        True(FirstMatchSimulation.TeamSees(s, enemySeat, elf), "elf_ambush: a cardinal neighbour detects");
        observer.x = 9;
        var scout = FirstMatchSimulation.Add(s, s.nextId++, enemySeat, FirstMatchScout.Kind, 11, 3, FirstMatchScout.Hp);
        False(FirstMatchSimulation.TeamSees(s, enemySeat, elf), "elf_ambush: a scout at 128 px cannot detect");
        scout.x = 10; scout.y = 4;
        True(FirstMatchSimulation.AutoTarget(s, observer) == elf, "elf_ambush: the scout shares detection in range");
        scout.hp = 0;
        False(FirstMatchSimulation.TeamSees(s, enemySeat, elf), "elf_ambush: a fallen scout cannot detect");

        Accept(s, elfSeat, elf.id, "Move", 6, 3, 0);
        True(FirstMatchSimulation.TeamSees(s, enemySeat, elf), "elf_ambush: a movement order opens cover");
        Accept(s, elfSeat, elf.id, "Attack", observer.x, observer.y, observer.id);
        False(FirstMatchVisibility.Concealed(s, elf), "elf_ambush: an attacking unit has no cover");
    }
}

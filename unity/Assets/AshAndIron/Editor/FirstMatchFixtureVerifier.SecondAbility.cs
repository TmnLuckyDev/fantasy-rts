using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;
using Card = AshAndIron.Game.FirstMatchCommandCard;

public static partial class FirstMatchFixtureVerifier
{
    // AI-485b: with two unit abilities selected, the hero's stays in its place and the support unit's takes the free last place.
    private static void VerifyAi485bSecondAbility(System.Text.StringBuilder keys)
    {
        string R(string race, int i) => FirstMatchRaces.Kind(race, i == 0 ? Role.Vanguard : Role.Pathfinder);
        var cases = new (string race, string soldier, string support, string expect)[] {
            (FirstMatchRaces.Elf, FirstMatchRaces.ForestSentinel, FirstMatchRaces.Druid, "MEND"),
            (FirstMatchRaces.Undead, "", FirstMatchRaces.Necromancer, "RAISE THE FALLEN"),
            (FirstMatchRaces.Dwarf, FirstMatchRaces.Stoneguard, "", "SHIELD WALL"),
            (FirstMatchRaces.Human, "Footman", "", ""), (FirstMatchRaces.Orc, "Grunt", "", "") };
        foreach (var c in cases)
            for (int h = 0; h < 2; h++)
            {
                var s = RaceArena(c.race, MatchSetup.Orc); var sel = new List<int>(); var hero = R(c.race, h);
                D161Unit(s, 50, 0, hero, 10, 13, "Stop"); sel.Add(50);
                if (c.soldier.Length > 0) { D161Unit(s, 51, 0, c.soldier, 11, 13, "Stop"); sel.Add(51); }
                if (c.support.Length > 0) { D161Unit(s, 52, 0, c.support, 12, 13, "Stop"); sel.Add(52); }
                Refog(s); var before = JsonUtility.ToJson(s);
                var card = CardOf(s, new AshAndIron.Game.CardContext { Selection = sel });
                string mine = Card.UnitAbilityId(hero), at = c.race + " " + hero;
                Equal(mine.Length > 0 ? mine : Card.AbilityId(hero), card.Slots[1], "second_ability: the hero's button stays, " + at);
                Equal(Card.RallyHere, card.Slots[2], "second_ability: RALLY HERE stays, " + at);
                Equal(c.expect, card.Slots[7], "second_ability: the last place, " + at); Equal(c.expect, card.SecondAbility, "second_ability: named, " + at);
                foreach (var size in new[] { new Vector2(320, 568), new Vector2(360, 640) })
                {
                    var l = AshAndIron.Game.FirstMatchHud.Compute(size.x, size.y, new Rect(0, 0, size.x, size.y), 1f); var rects = Card.Rects(l, card);
                    for (int i = 0; i < 8; i++)
                    {
                        if (card.Slots[i].Length == 0) continue;
                        True(rects[i].width * l.Scale >= 47.9f && rects[i].height * l.Scale >= 47.9f, "second_ability: 48 px " + at + " " + size + " slot " + i);
                        for (int j = 0; j < i; j++) True(!rects[i].Overlaps(rects[j]), "second_ability: apart " + at + " " + size + " " + i + "/" + j);
                    }
                }
                Equal(before, JsonUtility.ToJson(s), "second_ability: the card writes nothing, " + at);
                if (c.expect.Length == 0) continue;
                Equal(52 - (c.support.Length > 0 ? 0 : 1), card.SecondCaster, "second_ability: its caster, " + at);
                True(Card.Label(s, new AshAndIron.Game.CardContext(), card, card.Slots[7]).Length > 0, "second_ability: a label");
                // One ability only: nothing extra, and it keeps its old place.
                var alone = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(card.SecondCaster) });
                Equal(c.expect, alone.Slots[1], "second_ability: alone in the old place, " + at); Equal("", alone.Slots[7] + alone.SecondAbility, "second_ability: and nothing extra");
                // A replaced hero has the highest id and still keeps the hero place.
                var late = D161Unit(s, 90, 0, hero, 10, 14, "Stop"); FirstMatchSimulation.Find(s, 50).hp = 0; Refog(s);
                var again = CardOf(s, new AshAndIron.Game.CardContext { Selection = L(card.SecondCaster, late.id) });
                Equal(mine, again.Slots[1], "second_ability: a new hero keeps the place, " + at); Equal(c.expect, again.Slots[7], "second_ability: and the other its own");
            }
        // One tap casts the second ability for its unit alone.
        var e = RaceArena(FirstMatchRaces.Elf, MatchSetup.Orc); var moon = D161Unit(e, 50, 0, FirstMatchRaces.AelindraMoonwhisper, 10, 13, "Stop"); var druid = D161Unit(e, 52, 0, FirstMatchRaces.Druid, 12, 13, "Stop");
        var hurt = D161Unit(e, 51, 0, FirstMatchRaces.Bladedancer, 11, 13, "Stop"); hurt.hp -= 20; Refog(e);
        Equal("", Card.CastUnitAbility(e, L(50, 51, 52), "MEND"), "second_ability: MEND casts"); Equal(280, FirstMatchAbilities.CooldownLeft(e, druid), "second_ability: the Druid's"); Equal(0, FirstMatchAbilities.CooldownLeft(e, moon), "second_ability: not the hero's");
        Equal(2, Card.UnitAbilityState(e, L(50, 51, 52), "MEND"), "second_ability: cooling"); Equal(0, Card.UnitAbilityState(e, L(50, 51, 52)), "second_ability: the hero's still ready");
        // With the tab button in the last place (workers selected too) it takes the rally's; with an own Transport BOARD keeps its place and the ability the last.
        D161Unit(e, 60, 0, FirstMatchRaces.Kind(FirstMatchRaces.Elf, Role.Worker), 9, 13, "Stop"); Refog(e);
        var mixed = CardOf(e, new AshAndIron.Game.CardContext { Selection = L(50, 51, 52, 60), Tab = Card.TypeArmy });
        Equal("MEND", mixed.Slots[2], "second_ability: mixed"); Equal(Card.TabWorkers, mixed.Slots[7], "second_ability: the tab stays");
        D161Unit(e, 61, 0, FirstMatchRaces.TransportShip, 2, 2, "Stop"); Refog(e);
        var ferry = CardOf(e, new AshAndIron.Game.CardContext { Selection = L(50, 51, 52) });
        Equal(Card.BoardBtn + ",MEND", ferry.Slots[2] + "," + ferry.Slots[7], "second_ability: beside BOARD");
        keys.Append(" second_ability=1");
    }
}

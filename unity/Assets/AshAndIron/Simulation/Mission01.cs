using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    // AI-526: campaign mission 1, "The Silent Bell" (docs/team/ai-520a-human-campaign.md). Cells are those of c1-millbrook (80x48).
    // The road: the old stone, the village (two groups), the bell, the pen, the valley lookout, the ford, the camp's fires, its leader.
    // Balance is tuned here only: counts, places, easyHealth and the leader's extra health. The fixture's scripted player measures it.
    public static class Mission01
    {
        const string Oda = "Oda", Aldren = "Aldren", Hob = "Hob", Jory = "Jory", Wat = "Wat", Nera = "Nera", Villager = "Villager", Rukk = "Rukk";
        const string Footman = "Footman", Peasant = "Peasant", Grunt = "Grunt", Spearman = "Spearman", Cleaver = "Cleaver";
        public const string Leader = "Rukk Sackback";
        // trigger numbers that `after` and `unless` point at
        const int HobDown = 1, ShrineClear = 3, CartClear = 6, MillClear = 8, PenClear = 13, PenFreed = 14, FiresOut = 22, CampRouted = 24;

        static MissionPlace Foe(string kind, int x, int y, string tag, string from = null) => Put(1, kind, x, y, tag).From(from);
        static MissionAction Loot(int x, int y, string from = null) => Spawn(1, "loot", x, y, MissionOrder.Attack, "westbank", Grunt).From(from);

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-01", map = "c1-millbrook", revision = 2,
            heroLevel = new[] { 1, 1 }, heroLimit = new[] { 1, 0 }, targetTicks = 360 * Second, easyHealth = 30,
            buildings = new string[0], units = new string[0], research = new string[0], skills = new[] { "shoulder-charge" },
            place = new[]
            {
                Put(0, "Aldren the Warden", 7, 14),
                Put(0, Footman, 8, 15, "hob").Named(Hob), Put(0, Footman, 8, 13), Put(0, Footman, 6, 15), Put(0, Footman, 6, 13),
                Put(0, Peasant, 5, 11).Named(Oda),
                // the old stone
                Foe(Grunt, 26, 18, "shrine"), Foe(Grunt, 26, 17, "shrine", MatchSetup.Normal),
                // the village: on the road, and behind the southern houses
                Foe(Grunt, 33, 15, "village"), Foe(Grunt, 33, 14, "village"),
                Foe(Grunt, 37, 8, "houses"), Foe(Grunt, 38, 8, "houses", MatchSetup.Normal),
                // the pen's two guards
                Foe(Grunt, 35, 23, "pen"), Foe(Grunt, 36, 23, "pen"),
                // the drovers at the valley's mouth
                Foe(Grunt, 50, 3, "drovers"), Foe(Grunt, 51, 3, "drovers"),
                // the lookout on its rise
                Foe(Spearman, 52, 16, "lookout"), Foe(Grunt, 52, 15, "lookout"), Foe(Spearman, 53, 16, "lookout", MatchSetup.Hard),
                // the rearguard past the ford, and the two sentries at the mouth of the leader's hollow
                Foe(Grunt, 74, 13, "rear"), Foe(Grunt, 74, 12, "rear"), Foe(Spearman, 73, 14, "rear", MatchSetup.Normal),
                Foe(Grunt, 68, 34, "neck"), Foe(Grunt, 68, 33, "neck", MatchSetup.Hard),
                // the camp's outer fires
                Foe(Grunt, 68, 28, "camp"), Foe(Grunt, 68, 27, "camp"), Foe(Grunt, 67, 28, "camp"), Foe(Spearman, 69, 29, "camp", MatchSetup.Normal),
                // the leader and his two guards
                Foe(Cleaver, 70, 40, "chief").Named(Leader, health: 100), Foe(Grunt, 69, 39, "chief"), Foe(Grunt, 71, 39, "chief"),
                Foe(Spearman, 71, 41, "chief", MatchSetup.Hard),
                // off the road
                Foe(Grunt, 23, 28, "cart"), Foe(Grunt, 24, 28, "cart", MatchSetup.Normal),
                Foe(Grunt, 25, 6, "mill"), Foe(Grunt, 26, 6, "mill", MatchSetup.Normal),
            },
            areas = new[]
            {
                Area("start", 4, 12, 7, 6), Area("shrine", 20, 15, 8, 9), Area("village", 29, 10, 14, 12), Area("road", 31, 13, 5, 4),
                Area("bell", 33, 16, 7, 6), Area("pen", 34, 23, 5, 6), Area("lookout", 48, 11, 10, 11), Area("ford", 54, 10, 6, 10),
                Area("westbank", 52, 9, 14, 12), Area("well", 50, 27, 8, 6), Area("camp", 61, 22, 15, 12), Area("chief", 62, 35, 15, 11),
                Area("trail", 73, 40, 4, 4), Area("north", 19, 25, 9, 6).Shows("chest"), Area("south", 22, 4, 8, 5),
            },
            goals = new[] { Goal("Reach the bell tower"), Goal("Free the villagers"), Goal("Rout the raiders' camp"), Optional("Save the reeve's chest") },
            triggers = new[]
            {
                /* 0 */ On(Time(0), Show(0), Talk(
                    Tell(Oda, "Millbrook's bell never rang this morning.", "start"),
                    Tell(Aldren, "Then somebody stopped it.", Hero),
                    Tell(Hob, "Before breakfast, too. Wicked folk.", "hob"),
                    Tell(Oda, "Go gently, Warden. I'll mind the cart.", "start"))),
                /* 1 */ On(Dead("hob")),
                /* 2 */ On(Reach("shrine", Hero), Say(Hob, "Orcs sat on the old stone. No manners.")).Unless(HobDown, ShrineClear),
                /* 3 */ On(Dead("shrine"), Say(Aldren, "Raiders this far west? In daylight?")),
                /* 4 */ On(Reach("north", Hero), Show(3)),
                /* 5 */ On(Reach("north", Hero), Say(Hob, "That's the reeve's cart. It has visitors.")).Unless(HobDown, CartClear),
                /* 6 */ On(Dead("cart"), Done(3), Spawn(0, "jory", 22, 27, MissionOrder.Hold, null, Footman).Named(Jory),
                    SetProp("north", MissionPropState.Open), Say(Jory, "I hid under it. Tactically.")),
                /* 7 */ On(Reach("south", Hero), Say(Wat, "Don't hit me! I only grind the flour!")).Unless(MillClear),
                /* 8 */ On(Dead("mill"), Spawn(0, "wat", 27, 6, MissionOrder.Hold, null, Footman).Named(Wat),
                    Say(Wat, "I've a spear now. Which end goes first?")),
                /* 9 */ On(Reach("village", Hero), Say(Aldren, "Cold hearths. Every door left open.")),
                /* 10 */ On(Hit("village"), SendAttack("houses", "road")),
                /* 11 */ On(Reach("bell", Hero), Done(0), Show(1), Reveal("pen"), Say(Aldren, "The rope is cut. Someone wanted quiet.")),
                /* 12 */ On(Reach("bell", Hero), Say(Villager, "Up here! In the pen! Is that the Warden?")).Unless(PenFreed),
                /* 13 */ On(Dead("pen")),
                /* 14 */ After(PenClear, Reach("pen", Hero), Show(1), Done(1), Show(2),
                    Spawn(0, "freed", 35, 27, MissionOrder.Hold, null, Peasant, Peasant),
                    Spawn(0, "watch", 36, 26, MissionOrder.Hold, null, Footman, Footman), Heal("village"),
                    Spawn(1, "return", 45, 11, MissionOrder.Attack, "road", Grunt, Grunt),
                    Say(Villager, "The others went up the valley. Toward the reeds.")),
                /* 15 */ On(Reach("lookout", Hero), Say(Hob, "Uphill. With orcs it is always uphill.")).Unless(HobDown),
                /* 16 */ On(Reach("ford", Hero), LevelUp(2), Loot(67, 15), Loot(67, 16), Loot(68, 15, MatchSetup.Normal)),
                /* 17 */ On(Dead("loot"), Heal("westbank"), Say(Aldren, "Pots and spoons. They loot like movers.")),
                /* 18 */ On(Reach("well", Hero), Heal("well"), Say(Hob, "Cold water. Even my feet are grateful.")),
                /* 19 */ On(Reach("camp", Hero), Show(2)),
                /* 20 */ On(Reach("camp", Hero), Say(Hob, "Their supper's on. Smells better than ours.")).Unless(HobDown, FiresOut),
                /* 21 */ On(Reach("chief", Hero), Say(Rukk, "More porters! Good. Sacks don't carry themselves.")),
                /* 22 */ On(Dead("camp")),
                /* 23 */ After(FiresOut, Dead("chief"), Done(2)),
                /* 24 */ After(PenFreed, Dead("camp")),
                /* 25 */ After(CampRouted, Dead("chief"), Reveal("trail"), Spawn(0, "nera", 76, 42, MissionOrder.Hold, null, "Nera the Pathfinder"),
                    Talk(
                        Tell(Aldren, "Look at this axe. Not one notch in it.", Hero),
                        Tell(Nera, "New iron. Odd thing for a raider to carry.", "nera"),
                        Tell(Aldren, "And who might you be?", Hero),
                        Tell(Nera, "Nera. My brother rang that bell.", "nera"),
                        Tell(Aldren, "Then we follow them. Together.", Hero)),
                    Win()),
            }
        };
    }
}

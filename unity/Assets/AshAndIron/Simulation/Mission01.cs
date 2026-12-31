using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    // AI-526: campaign mission 1, "The Silent Bell" (docs/team/ai-520a-human-campaign.md). Cells are those of c1-millbrook (80x48).
    // The road: the old stone, the village (two groups), the bell, the pen, the valley lookout, the ford, the camp's fires, its leader.
    // Encounter timing, placement and health bonuses are local to this mission. The fixture's scripted player measures it.
    public static class Mission01
    {
        const string Oda = "Oda", Aldren = "Aldren", Hob = "Hob", Jory = "Jory", Wat = "Wat", Nera = "Nera", Villager = "Villager";
        const string Footman = "Footman", Peasant = "Peasant", Grunt = "Grunt", Spearman = "Spearman", Cleaver = "Cleaver";
        public const string Leader = "Rukk Sackback";
        // trigger numbers that `after` and `unless` point at
        const int HobDown = 1, ShrineClear = 3, CartClear = 6, MillClear = 8, BellReached = 11, PenClear = 13, PenFreed = 14, FiresOut = 22, CampRouted = 24, JoryDown = 31, WatDown = 32;

        static MissionPlace Foe(string kind, int x, int y, string tag, string from = null, int health = 0) =>
            Put(1, kind, x, y, tag).From(from).Named(null, health);
        static MissionAction Loot(int x, int y, string from = null) => Spawn(1, "loot", x, y, MissionOrder.Attack, "westbank", Grunt).From(from);

        public const int ReeveChestGoal = 3;

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-01", map = "c1-millbrook", revision = 5,
            heroLevel = new[] { 1, 1 }, heroLimit = new[] { 1, 0 }, targetTicks = 360 * Second, easyHealth = 42,
            buildings = new string[0], units = new string[0], research = new string[0], skills = new[] { "shoulder-charge" },
            place = new[]
            {
                Put(0, "Aldren the Warden", 7, 14).Named(null, health: 32),
                Put(0, Footman, 8, 15, "hob").Named(Hob), Put(0, Footman, 8, 13), Put(0, Footman, 6, 15), Put(0, Footman, 6, 13),
                Put(0, Peasant, 5, 11).Named(Oda),
                // the old stone
                Foe(Grunt, 26, 18, "shrine", health: 170), Foe(Grunt, 26, 17, "shrine", MatchSetup.Normal),
                // the village: on the road, and behind the southern houses
                Foe(Grunt, 33, 15, "village"), Foe(Grunt, 33, 14, "village"),
                Foe(Grunt, 37, 8, "houses"), Foe(Grunt, 38, 8, "houses", MatchSetup.Normal),
                // the pen's two guards
                Foe(Grunt, 35, 23, "pen", health: 100), Foe(Grunt, 36, 23, "pen"),
                // the drovers at the valley's mouth
                Foe(Grunt, 48, 6, "drovers", health: 95), Foe(Grunt, 42, 13, "drovers", health: 100),
                // the lookout on its rise
                Foe(Spearman, 52, 11, "lookout"), Foe(Grunt, 52, 15, "lookout"), Foe(Spearman, 53, 16, "lookout", MatchSetup.Hard),
                // the rearguard past the ford and the sentry at the mouth of the leader's hollow
                Foe(Grunt, 71, 7, "rear", health: 180), Foe(Grunt, 71, 20, "rear", health: 100), Foe(Spearman, 73, 14, "rear", MatchSetup.Normal),
                Foe(Grunt, 55, 29, "spring", health: 550), Foe(Grunt, 68, 32, "neck", MatchSetup.Hard),
                // the camp's outer fires
                Foe(Grunt, 70, 25, "camp", health: 210), Foe(Grunt, 68, 27, "camp", health: 150), Foe(Spearman, 69, 29, "camp", MatchSetup.Normal),
                // the leader and his two guards
                Foe(Cleaver, 70, 40, "chief").Named(Leader, health: 205), Foe(Grunt, 68, 36, "chief", health: 140), Foe(Grunt, 71, 39, "chief"), Foe(Grunt, 69, 39, "chief", health: 70),
                Foe(Spearman, 71, 41, "chief", MatchSetup.Hard, health: 220),
                // cart and mill
                Foe(Grunt, 23, 28, "cart", health: 575), Foe(Grunt, 24, 28, "cart", MatchSetup.Normal),
                Foe(Grunt, 25, 8, "mill", health: 575), Foe(Grunt, 26, 6, "mill", MatchSetup.Normal),
            },
            areas = new[]
            {
                Area("start", 4, 12, 7, 6), Area("shrine", 20, 15, 8, 9), Area("village", 29, 10, 14, 12), Area("road", 31, 13, 5, 4),
                Area("bell", 33, 16, 7, 6), Area("pen", 33, 21, 6, 8), Area("lookout", 48, 11, 10, 11), Area("ford", 54, 10, 6, 10), Area("crossing", 57, 14, 5, 3),
                Area("westbank", 52, 9, 14, 12), Area("well", 50, 27, 8, 6), Area("camp", 61, 22, 15, 12), Area("chief", 62, 35, 15, 11),
                Area("trail", 73, 40, 4, 4), Area("north", 19, 25, 9, 6).Shows("chest"), Area("south", 22, 4, 8, 5),
                Area("mill-cache", 25, 6, 4, 3).Shows("chest"),
            },
            goals = new[] { Goal("Reach the bell tower"), Goal("Free the villagers"), Goal("Rout the raiders"), Optional("Save the reeve's chest"), Optional("Help Wat at the mill") },
            triggers = new[]
            {
                /* 0 */ On(Time(0), Show(0), Talk(
                    Tell(Oda, "Millbrook's bell never rang, Warden.", "start"),
                    Tell(Aldren, "I'll see who's left in the village.", Hero),
                    Tell(Hob, "Before breakfast, too. Wicked folk.", "hob"))),
                /* 1 */ On(Dead("hob")),
                /* 2 */ On(Reach("shrine", Hero), Say(Hob, "Orcs sat on the old stone. No manners.")).Unless(HobDown, ShrineClear),
                /* 3 */ On(Dead("shrine"), Say(Aldren, "Raiders this far west? In daylight?")),
                /* 4 */ On(Reach("north", Hero), Show(ReeveChestGoal)),
                /* 5 */ On(Reach("north", Hero), Say(Hob, "That's the reeve's cart. It has visitors.")).Unless(HobDown, CartClear),
                /* 6 */ On(Dead("cart"), Heal("north"), Done(ReeveChestGoal), Spawn(0, "jory", 22, 27, MissionOrder.Hold, null, Footman).Named(Jory),
                    SetProp("north", MissionPropState.Open), Say(Jory, "I hid under it. Tactically.")),
                /* 7 */ On(Reach("south", Hero), Show(4), Say(Wat, "Don't hit me! I only grind the flour!")).Unless(MillClear),
                /* 8 */ On(Dead("mill"), Done(4), Spawn(0, "wat", 27, 6, MissionOrder.Hold, null, Footman).Named(Wat),
                    Say(Wat, "The flour sack never hit back.")),
                /* 9 */ On(Reach("village", Hero), Say(Aldren, "Cold hearths. Every door left open.")),
                /* 10 */ On(Hit("village"), SendAttack("houses", "road")),
                /* 11 */ On(Reach("bell", Hero), Done(0), Show(1), Reveal("pen"), Say(Aldren, "The rope is cut. Someone wanted quiet.")),
                /* 12 */ On(Reach("bell", Hero), Say(Villager, "Up here! In the pen! Is that the Warden?")).Unless(PenFreed),
                /* 13 */ On(Dead("pen")),
                /* 14 */ After(PenClear, Reach("pen", Hero), Show(1), Done(1), Show(2),
                    Spawn(0, "freed", 38, 27, MissionOrder.Hold, null, Peasant, Peasant),
                    Spawn(0, "watch", 39, 25, MissionOrder.Hold, null, Footman, Footman), Heal("village"), Heal("pen"),
                    Say(Villager, "The others went up the valley. Toward the reeds.")),
                /* 15 */ On(Reach("lookout", Hero), Say(Hob, "Uphill. With orcs it is always uphill.")).Unless(HobDown),
                /* 16 */ On(Reach("ford", Hero), LevelUp(2)),
                /* 17 */ On(Dead("loot"), Heal("westbank"), Say(Aldren, "Pots and spoons. They stripped the kitchens.")),
                /* 18 */ On(Reach("well", Hero), Heal("well"), SendAttack("spring", "well")),
                /* 19 */ On(Reach("camp", Hero), Show(2)),
                /* 20 */ On(Reach("camp", Hero), Say(Hob, "Their supper's on. Smells better than ours.")).Unless(HobDown, FiresOut),
                /* 21 */ On(Reach("chief", Hero), Say(Leader, "More porters! Good. Sacks don't carry themselves.")),
                /* 22 */ On(Dead("camp")),
                /* 23 */ After(FiresOut, Dead("chief"), Done(2)),
                /* 24 */ After(PenFreed, Dead("camp")),
                /* 25 */ After(CampRouted, Dead("chief"), Reveal("trail"), Spawn(0, "nera", 76, 42, MissionOrder.Hold, null, "Nera the Pathfinder"),
                    ClosingTalk(
                        Tell(Aldren, "New iron. This axe has barely seen a stump.", "chief"),
                        Tell(Nera, "Nera. My brother rang that bell.", "nera"),
                        Tell(Aldren, "The villagers saw tracks toward the reeds.", "trail")),
                    Win()).AlsoAfter(BellReached),
                /* 26 */ On(Dead("spring"), Heal("well")),
                /* 27 */ After(PenFreed, Time(7 * Second), Spawn(1, "return", 39, 16, MissionOrder.Attack, "pen", Grunt, Grunt).Named(null, health: 115)),
                /* 28 */ On(Dead("spring"), Say(Hob, "Cold water. Even my feet are grateful.")).Unless(HobDown),
                /* 29 */ On(Reach("crossing", Hero), Loot(63, 15), Loot(63, 16), Loot(64, 15, MatchSetup.Normal)),
                /* 30 */ After(MillClear, Reach("mill-cache", Hero), SetProp("mill-cache", MissionPropState.Open),
                    Heal("south"), Say(Aldren, "They missed the flour. Even the good sack.")),
                /* 31 */ On(Dead("jory")),
                /* 32 */ On(Dead("wat")),
                /* 33 */ After(CartClear, Reach("camp", "jory"),
                    Say(Jory, "This time I'm on the right side of the cart.")).Unless(JoryDown, CampRouted),
                /* 34 */ After(MillClear, Reach("camp", "wat"),
                    Say(Wat, "First time I've seen supper fight back.")).Unless(WatDown, CampRouted),
            }
        };
    }
}

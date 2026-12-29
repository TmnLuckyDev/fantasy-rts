using static AshAndIron.Game.Rules.MissionScript;

namespace AshAndIron.Game.Rules
{
    // AI-526: campaign mission 1, "The Silent Bell" (docs/team/ai-520a-human-campaign.md). Cells are those of c1-millbrook.
    // Balance is tuned here only: counts, places and easyHealth. The fixture's scripted player measures it.
    public static class Mission01
    {
        const string Oda = "Oda", Aldren = "Aldren", Hob = "Hob", Jory = "Jory", Wat = "Wat", Nera = "Nera", Villager = "Villager";
        const string Footman = "Footman", Peasant = "Peasant", Grunt = "Grunt", Spearman = "Spearman";
        // trigger numbers that `unless` points at
        const int HobDown = 1, ShrineClear = 3, CartClear = 6, MillClear = 8, PenFreed = 13, CampClear = 15;

        static MissionPlace Foe(string kind, int x, int y, string tag, string from = null) => Put(1, kind, x, y, tag).From(from);

        // det-ok: Fixed mission data, read only.
        public static readonly MissionDef Def = new MissionDef
        {
            id = "c1-01", map = "c1-millbrook",
            heroLevel = new[] { 1, 1 }, heroLimit = new[] { 2, 0 }, targetTicks = 300 * Second, easyHealth = 0,
            buildings = new string[0], units = new string[0], research = new string[0], skills = new[] { "shoulder-charge" },
            place = new[]
            {
                Put(0, "Aldren the Warden", 7, 14),
                Put(0, Footman, 8, 15, "hob").Named(Hob), Put(0, Footman, 8, 13), Put(0, Footman, 6, 15), Put(0, Footman, 6, 13),
                Put(0, Peasant, 5, 11).Named(Oda),
                Foe(Grunt, 26, 18, "shrine"), Foe(Grunt, 26, 17, "shrine", MatchSetup.Normal), Foe(Grunt, 26, 19, "shrine", MatchSetup.Hard),
                Foe(Grunt, 37, 16, "village"), Foe(Grunt, 37, 15, "village"), Foe(Grunt, 38, 16, "village", MatchSetup.Normal),
                Foe(Spearman, 39, 16, "village", MatchSetup.Hard),
                Foe(Grunt, 49, 22, "camp"), Foe(Grunt, 49, 21, "camp"), Foe(Grunt, 49, 23, "camp"), Foe(Grunt, 50, 22, "camp", MatchSetup.Normal),
                Foe(Spearman, 51, 22, "camp", MatchSetup.Hard),
                Foe(Grunt, 23, 28, "cart"), Foe(Grunt, 24, 28, "cart", MatchSetup.Normal),
                Foe(Grunt, 25, 6, "mill"), Foe(Grunt, 26, 6, "mill", MatchSetup.Normal),
            },
            areas = new[]
            {
                Area("start", 4, 12, 7, 6), Area("shrine", 20, 15, 8, 9), Area("village", 29, 10, 14, 12), Area("bell", 33, 16, 7, 6),
                Area("pen", 34, 26, 4, 3).Shows("cage"), Area("camp", 45, 18, 9, 9), Area("trail", 52, 22, 4, 4),
                Area("north", 19, 25, 9, 6).Shows("chest"), Area("south", 22, 4, 8, 5),
            },
            goals = new[] { Goal("Reach the bell tower"), Goal("Rout the raiders' camp"), Optional("Free the villagers"), Optional("Save the reeve's chest") },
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
                /* 10 */ On(Reach("village", Hero), Say(Hob, "Porridge still in the pot. Criminal.")).Unless(HobDown),
                /* 11 */ On(Reach("bell", Hero), Done(0), Show(1), Show(2), Reveal("pen"), Say(Aldren, "The rope is cut. Someone wanted quiet.")),
                /* 12 */ On(Reach("bell", Hero), Say(Villager, "Up here! In the pen! Is that the Warden?")).Unless(PenFreed),
                /* 13 */ On(Reach("pen", Hero), Done(2), Spawn(0, "freed", 35, 27, MissionOrder.Hold, null, Peasant, Peasant),
                    SetProp("pen", MissionPropState.Open), Say(Villager, "They marched the rest off to the reeds.")),
                /* 14 */ On(Reach("camp", Hero), Say(Hob, "Their supper's on. Smells better than ours.")).Unless(HobDown, CampClear),
                /* 15 */ On(Dead("camp"), Done(1), Reveal("trail"), Spawn(0, "nera", 54, 24, MissionOrder.Hold, null, "Nera the Pathfinder"),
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

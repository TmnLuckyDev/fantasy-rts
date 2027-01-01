using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-087: what the Runtime knows about the selection when it asks for the card. Presentation-only, never serialized.
    public sealed class CardContext
    {
        public List<int> Selection = new List<int>();
        public int Site = -1, Enemy = -1;
        public bool Paused, Placing, BuildOpen, SelectMode, QueueOpen, Desktop;
        public int Placed, QueuePage;
        public string PlaceKind = "", PlaceFunds = "";
        public string Confirm = ""; // AI-171c: "dismiss" or "demolish" after the first tap; presentation only
        public string Tab = "";
    }

    // One card: a state name for the log, the mixed-group tab, 8 slot ids (upper 0-3, lower 4-7; "" = not drawn), the lower row
    // grid (4 slots, 3 wide slots or 1 full-width slot) and an optional hint over the first HintSlots upper slots.
    public sealed class CommandCard
    {
        public string State = "empty", Tab = "n", Hint = "";
        public readonly string[] Slots = { "", "", "", "", "", "", "", "" };
        public bool MoreMark; public int LowerCols = 4, HintSlots, Producer = -1, Site = -1, Workers, Combat, Scouts, Hero = -1; // AI-189: Hero = the selected own live hero the ability button casts for
        public string SecondAbility = ""; public int SecondCaster = -1; // AI-485b: a second, different unit ability
        public bool IsUnitAbility(string id) => id.Length > 0 && (id == UnitAbility || id == SecondAbility);
        public string UnitAbility = ""; public int Caster = -1; // AI-161c: the unit a tap would cast for when the card was built; // AI-161b: the unit-ability slot id on this card (the ability name in capitals), "" when none
        public bool Has(string id) => Array.IndexOf(Slots, id) >= 0;
        public int IndexOf(string id) => Array.IndexOf(Slots, id);
        public string SlotList() { var parts = new string[Slots.Length]; for (int i = 0; i < Slots.Length; i++) parts[i] = Slots[i].Length > 0 ? Slots[i].Replace(' ', '_') : "-"; return string.Join(",", parts); }
    }

    // AI-087 contextual command card (docs/team/ai-087-contextual-command-card.md). Pure: which commands the bottom card shows
    // for a selection, their labels and rects, the armed one-shot command and the button-to-Simulation dispatch. Every rule
    // decision stays in Simulation; this only routes. Nothing here is serialized.
    //
    // Armed-command contract: MOVE, ATTACK, ATTACK MOVE and REPAIR arm a one-shot command (FirstMatchRuntime.armed:
    // "move" | "attack" | "advance" | "repair" | ""). The next clean world tap (FirstMatchGesture: no pan, pinch, cancel or
    // HUD start) is resolved by ArmedOrder and sent through Execute. An accepted order clears it; a miss or a Simulation
    // rejection keeps it (one wrong tap costs no re-arm). It also clears on the same button, STOP, RETREAT, EXPLORE, BUILD,
    // a tab flip, DESELECT, Escape, any selection change (SelectionKey), pause and the outcome. Placement owns the tap
    // before an armed command; an armed command owns it before site selection, SELECT-mode toggles and the default
    // tap rules, so MOVE beside a friendly unit moves instead of selecting.
    public static partial class FirstMatchCommandCard
    {
        public const int Rows = 2, Cols = 4, SlotCount = 8;
        public const string WarCry = "WAR CRY", ArrowStorm = "ARROW STORM";
        public const string FortressBtn = "FORTRESS"; // AI-161d: Fortress Engineering on the Dwarf Foundry card
        public const string Split = "SPLIT"; // AI-369: deals the selected workers over gold, wood and stone
        public const string Gold = "GOLD", Wood = "WOOD", Stone = "STONE", Build = "BUILD", Move = "MOVE", Stop = "STOP", Repair = "REPAIR",
            Select = "SELECT", Attack = "ATTACK", AttackMove = "ATTACK MOVE", Retreat = "RETREAT", Explore = "EXPLORE",
            TrainPeasant = "TRAIN PEASANT", TrainScout = "TRAIN SCOUT", TrainFootman = "TRAIN FOOTMAN", TrainPikeman = "TRAIN PIKEMAN",
            TrainArcher = "TRAIN ARCHER", Cancel = "CANCEL", Resume = "RESUME", Building = "BUILDING", Barracks = "BARRACKS", Farm = "FARM",
            Range = "RANGE", Back = "BACK", Army = "SELECT ARMY", Workers = "WORKERS", TabArmy = "ARMY>", TabWorkers = "WORKERS>",
            TabScouts = "SCOUTS>", New = "NEW";
        // AI-130j: the progression buildings (Human and Orc kinds) and the two sheet buttons.
        // AI-123: WALL in the build menu; UPGRADE WALL (one) and ALL (bulk) on a selected finished Wall or Tower.
        // AI-171c: DISMISS (worker, scout) and DEMOLISH (finished building) arm a two-step confirm.
        public const string More = "MORE", Dismiss = "DISMISS", Demolish = "DEMOLISH", ConfirmDismiss = "CONFIRM DISMISS", ConfirmDemolish = "CONFIRM DEMOLISH", Rally = "RALLY"; // AI-122b: RALLY arms; the next map tap sets the cell, a tap on the producer clears it
        public const string StopBuilding = "STOP BUILDING", AssignWorker = "ASSIGN WORKER", BuildQueue = "BUILD QUEUE", QueueNext = "MORE SITES", QueueSitePrefix = "queue-site ";
        public const string Wall = "WALL", UpgradeOne = "UPGRADE STRUCTURE", UpgradeAll = "UPGRADE ALL";
        public const string Blacksmith = "BLACKSMITH", GuardTower = "GUARD TOWER", WarForge = "WAR FORGE", WatchTower = "WATCH TOWER", Upgrade = FirstMatchSheet.Upgrade, Research = FirstMatchSheet.Research;
        // AI-093 step 4: the Orc slot ids. A slot id names its kind, so ids stay unique across races and the AI087_CARD log
        // reads the player's own kinds. The Human ids above are unchanged.
        public const string TrainPeon = "TRAIN PEON", TrainGrunt = "TRAIN GRUNT", TrainCleaver = "TRAIN CLEAVER", TrainSpearman = "TRAIN SPEARMAN",
            TrainSiegeEngine = "TRAIN SIEGE ENGINE", TrainKnight = "TRAIN KNIGHT", TrainOgre = "TRAIN OGRE", TrainAldren = "TRAIN ALDREN THE WARDEN", TrainNera = "TRAIN NERA THE PATHFINDER", TrainGorak = "TRAIN GORAK IRONHAND", TrainVesha = "TRAIN VESHA EMBERBOW", TrainCrossbowman = "TRAIN CROSSBOWMAN", TrainAxeThrower = "TRAIN AXE THROWER", TrainTransport = "TRAIN TRANSPORT SHIP", TrainWarship = "TRAIN WARSHIP", WarBarracks = "WAR BARRACKS", BoarFarm = "BOAR FARM", HuntingGrounds = "HUNTING GROUNDS";
        public const string TypeWorkers = "workers", TypeArmy = "army", TypeScouts = "scouts";
        public const string ArmMove = "move", ArmAttack = "attack", ArmAdvance = "advance", ArmRepair = "repair", ArmRally = "rally", ArmBoard = "board", ArmUnload = "unload", ArmRallyHere = "rallyhere";
        public const string Recruit = "RECRUIT", RallyHere = "RALLY HERE"; // AI-125, AI-420
        public const string BoardBtn = "BOARD", UnloadBtn = "UNLOAD"; // AI-191: transports; BOARD arms and the next tap on an own Transport boards, UNLOAD lands the cargo
        public const string EmptyHint = "Tap a unit, or pick a group.", BuildHint = "Pick a building, then tap the land.",
            EnemyHint = "Enemy. Tap your units to command them.", PlacingHint = "Tap the land to place. Tap STOP BUILDING when done.",
            FriendlyAttackNotice = "That is your unit. Tap an enemy. ATTACK stays armed.",
            PausedHint = "Paused. Tap RESUME to continue.";
        public const float NewConfirmSeconds = 3f;
        // AI-370: a purchase of 300 gold or more (a hero) needs a second tap inside ConfirmSeconds; the first shows the price.
        public const int ConfirmGold = 300; public const float ConfirmSeconds = 2f;
        public static bool NeedsConfirm(string kind) => FirstMatchTroops.GoldCost(kind) >= ConfirmGold;
        public static string ConfirmText(string kind) => "Tap again to buy " + kind + " (" + FirstMatchTroops.GoldCost(kind) + "g)";
        // AI-303: an x5 tap is one purchase, so the threshold applies to the price of all the units asked for.
        public static bool NeedsConfirm(string kind, int amount) => FirstMatchTroops.GoldCost(kind) * amount >= ConfirmGold;
        public static string ConfirmText(string kind, int amount) => amount <= 1 ? ConfirmText(kind) : "Tap again to buy " + amount + " " + FirstMatchTraining.Plural(kind) + " (" + FirstMatchTroops.GoldCost(kind) * amount + "g)";
        public static bool BuyTap(string kind, int amount, float now, ref string pending, ref float until)
        {
            if (!NeedsConfirm(kind, amount)) { pending = ""; return true; }
            string key = amount <= 1 ? kind : kind + " x" + amount;
            if (pending == key && now < until) { pending = ""; until = -1f; return true; }
            pending = key; until = now + ConfirmSeconds; return false;
        }
        // True when the purchase may go ahead now: a cheap kind, or the second tap on the same kind inside the window. A first tap arms it.
        public static bool BuyTap(string kind, float now, ref string pending, ref float until) => BuyTap(kind, 1, now, ref pending, ref until);
        // Default tab on a tie: Army, then Workers, then Scouts. The tab button flips through the present types in this order.
        public static readonly string[] TypeOrder = { TypeArmy, TypeWorkers, TypeScouts };

        public static string TypeOf(MatchUnit u) => FirstMatchSimulation.IsWorker(u) ? TypeWorkers : FirstMatchSimulation.IsCombat(u) || FirstMatchRaces.IsShip(u.kind) || FirstMatchRaces.RoleOf(u.kind) == Role.Support ? TypeArmy : FirstMatchScout.IsScout(u) ? TypeScouts : ""; // AI-161c: a Support unit (Necromancer) is commanded with the army

        // Living own units of one type in the selection, sorted. The type filter is how a mixed group sends GOLD to its workers
        // only, ATTACK and ATTACK MOVE to its combat units only and EXPLORE to its Scouts only.
        public static int[] Ids(MatchState s, IEnumerable<int> selection, string type)
        {
            var ids = new List<int>();
            foreach (var id in selection) { var u = FirstMatchSimulation.Find(s, id); if (u != null && u.team == 0 && u.hp > 0 && (type == "" ? TypeOf(u) != "" : TypeOf(u) == type) && !ids.Contains(id)) ids.Add(id); }
            ids.Sort();
            return ids.ToArray();
        }

        public static string DefaultTab(int workers, int combat, int scouts)
        {
            int best = -1; string tab = "";
            foreach (var t in TypeOrder) { int n = CountOf(t, workers, combat, scouts); if (n > best) { best = n; tab = t; } }
            return tab;
        }

        public static string NextTab(string tab, int workers, int combat, int scouts)
        {
            int at = Array.IndexOf(TypeOrder, tab);
            for (int i = 1; i <= TypeOrder.Length; i++) { var t = TypeOrder[(at + i + TypeOrder.Length) % TypeOrder.Length]; if (CountOf(t, workers, combat, scouts) > 0 && t != tab) return t; }
            return tab;
        }

        static int CountOf(string type, int workers, int combat, int scouts) => type == TypeWorkers ? workers : type == TypeArmy ? combat : scouts;
        public static string TabId(string type) => type == TypeArmy ? TabArmy : type == TypeWorkers ? TabWorkers : TabScouts;
        public static string TabType(string id) => id == TabArmy ? TypeArmy : id == TabWorkers ? TypeWorkers : id == TabScouts ? TypeScouts : "";

        // REPAIR is offered only when it can do something now: wood and stone in the bank and an own completed building or Hall
        // below its repair maximum.
        public static bool RepairRelevant(MatchState s)
        {
            if (s.bank[1] < FirstMatchSimulation.RepairWoodCost || s.bank[2] < FirstMatchSimulation.RepairStoneCost) return false;
            foreach (var b in s.buildings) if (b.team == 0 && b.hp > 0 && b.order != "Building" && b.hp < FirstMatchSimulation.RepairMaxHp(s, b)) return true;
            foreach (var u in s.units) if (u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u) && u.hp < FirstMatchSimulation.RepairMaxHp(s, u)) return true;
            return false;
        }

        public static bool CanAfford(MatchState s, string kind) => s.bank[1] >= FirstMatchTroops.BuildWood(kind) && s.bank[2] >= FirstMatchTroops.BuildStone(kind);
        public static string CostNotice(MatchState s, string kind) => FirstMatchSheet.NeedText(s, kind); // AI-369: names the missing resource and amount
        // Build slot id -> building kind, for both races (ids are unique across races; the Simulation rejects the other race's kind).
        public static string KindOf(string id) => id == Barracks ? FirstMatchRaces.Barracks : id == Farm ? FirstMatchRaces.Farm : id == Range ? FirstMatchTroops.Range :
            id == WarBarracks ? FirstMatchRaces.WarBarracks : id == BoarFarm ? FirstMatchRaces.BoarFarm : id == HuntingGrounds ? FirstMatchRaces.HuntingGrounds :
            id == Blacksmith ? FirstMatchRaces.Blacksmith : id == GuardTower ? FirstMatchRaces.GuardTower : id == WarForge ? FirstMatchRaces.WarForge : id == WatchTower ? FirstMatchRaces.WatchTower : id == Wall ? FirstMatchRaces.Wall : RaceKind(id, false);
        public static bool IsBuildId(string id) => KindOf(id).Length > 0;

        // Train slot id -> unit kind, for both races.
        public static string TrainKind(string id) => id == TrainTransport ? FirstMatchRaces.TransportShip : id == TrainWarship ? FirstMatchRaces.WarshipKind : id == TrainPeasant ? FirstMatchTroops.Peasant : id == TrainScout ? FirstMatchScout.Kind : id == TrainFootman ? FirstMatchRaces.Footman :
            id == TrainPikeman ? FirstMatchTroops.Pikeman : id == TrainArcher ? FirstMatchTroops.Archer : id == TrainPeon ? FirstMatchRaces.Peon : id == TrainGrunt ? FirstMatchRaces.Grunt :
            id == TrainCleaver ? FirstMatchRaces.Cleaver : id == TrainSpearman ? FirstMatchRaces.Spearman : id == TrainSiegeEngine ? FirstMatchRaces.SiegeEngine : id == TrainKnight ? FirstMatchRaces.Knight : id == TrainOgre ? FirstMatchRaces.Ogre : id == TrainCrossbowman ? FirstMatchRaces.Crossbowman : id == TrainAxeThrower ? FirstMatchRaces.AxeThrower : id == TrainAldren ? FirstMatchRaces.AldrenTheWarden : id == TrainNera ? FirstMatchRaces.NeraThePathfinder : id == TrainGorak ? FirstMatchRaces.GorakIronhand : id == TrainVesha ? FirstMatchRaces.VeshaEmberbow : RaceKind(id, true);
        public static bool IsTrainId(string id) => TrainKind(id).Length > 0;
        // AI-161a: the slot ids of a later race are its kind names upper-cased ("TRAIN IRONBREAKER", "IRON BARRACKS"), so one registry lookup maps
        // them back; the Human and Orc ids above are matched first and never reach it.
        static string RaceKind(string id, bool train)
        {
            if (train != id.StartsWith("TRAIN ")) return "";
            foreach (var kind in FirstMatchRaces.Kinds)
            {
                var row = FirstMatchRaces.Of(kind);
                if ((train ? row.IsTrainable : row.IsBuilding) && (train ? "TRAIN " : "") + kind.ToUpperInvariant() == id) return kind;
            }
            return "";
        }

        // AI-093 step 4: the slot id for the player's kind in a role. Human keeps the AI-087 ids ("RANGE" for the Archery Range).
        public static string TrainId(string race, Role role) => role == Role.Scout && FirstMatchRaces.Kind(race, role) == FirstMatchScout.Kind ? TrainScout : "TRAIN " + FirstMatchRaces.Kind(race, role).ToUpperInvariant();
        // AI-161b: a later race's kind (no Human or Orc row uses it) and its short button / hint word, the last word of the kind ("Forest Sentinel" -> "Sentinel"); a long single word keeps its tail.
        static bool IsLaterRaceKind(string kind) { var r = FirstMatchRaces.RoleOf(kind); return r != null && FirstMatchRaces.Kind(FirstMatchRaces.Human, r.Value) != kind && FirstMatchRaces.Kind(FirstMatchRaces.Orc, r.Value) != kind; }
        public static string ShortName(string kind) { var w = kind.Substring(kind.LastIndexOf(' ') + 1); return w.Length > 9 ? w.Substring(w.Length - 6) : w; }
        public static string BuildId(string race, Role role) { var kind = FirstMatchRaces.Kind(race, role); return kind == FirstMatchTroops.Range ? Range : kind.ToUpperInvariant(); }
        static string Price(string kind) => kind + " " + FirstMatchTroops.GoldCost(kind) + "g" + (FirstMatchTroops.UnitWood(kind) > 0 ? " " + FirstMatchTroops.UnitWood(kind) + "w" : "") + ".";

        // Own workers with no living Build order: RESUME uses them when no worker is selected (Simulation picks the nearest).
        public static int[] FreeWorkers(MatchState s)
        {
            var ids = new List<int>();
            foreach (var u in s.units) if (u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsWorker(u) && u.order != "Build") ids.Add(u.id);
            ids.Sort();
            return ids.ToArray();
        }

        public static CommandCard Compute(MatchState s, CardContext c) => MissionTrim(s, AllCommands(s, c)); // AI-527

        static CommandCard AllCommands(MatchState s, CardContext c)
        {
            var k = new CommandCard();
            if (s.outcome.Length > 0) { k.State = "terminal"; k.LowerCols = 1; k.Slots[4] = New; k.Hint = s.outcome + ". Tap NEW for another match."; k.HintSlots = 4; return k; }
            if (c.Paused) { k.State = "paused"; k.LowerCols = 1; k.Slots[4] = Resume; k.Hint = PausedHint; k.HintSlots = 4; return k; }
            if (c.Placing)
            {
                k.State = "placing"; k.HintSlots = 4; k.Site = -1;
                k.LowerCols = 1; k.Slots[4] = StopBuilding; // AI-370: every tap on the map places one building; STOP BUILDING (full width, the thumb row) ends it
                k.Hint = FirstMatchWalls.IsWall(c.PlaceKind) ? c.PlaceKind + " x" + c.Placed + " - " + (c.PlaceFunds.Length > 0 ? c.PlaceFunds : FirstMatchPlacement.WallHow(c.Desktop)) : FirstMatchPlacement.PlacementHint(c.PlaceKind, c.Placed, c.PlaceFunds, c.Desktop); // AI-416: no CONFIRM for walls; AI-432: and how to look around
                return k;
            }
            var site = c.Site > 0 ? s.buildings.Find(b => b.id == c.Site && b.team == 0 && b.hp > 0) : null;
            MatchUnit hall = null; string race = FirstMatchRaces.RaceOf(s, FirstMatchRaces.PlayerTeam);
            // AI-093 step 4 (F-093-08): any own headquarters (Town Hall or Great Hall) gets the train card.
            if (site == null && c.Selection.Count == 1) { var u = FirstMatchSimulation.Find(s, c.Selection[0]); if (u != null && u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u)) hall = u; }
            if (site != null && FirstMatchPlacement.IsFoundation(site))
            {
                var builder = s.units.Find(u => u.hp > 0 && u.team == 0 && u.order == "Build" && u.work == site.id);
                k.State = "foundation"; k.Site = site.id; k.LowerCols = 3; k.HintSlots = 4;
                int queuedBy = FirstMatchPlacement.WaitingBuilder(s, site.id);
                k.Slots[4] = builder != null ? Building : AssignWorker; k.Slots[6] = Cancel;
                string job = builder != null ? "Worker building." : queuedBy > 0 ? "Queued by a worker." : "No builder.";
                k.Hint = site.kind + " " + FirstMatchPlacement.Progress(site) + "%. " + job;
                return k;
            }
            if (site != null && c.Confirm == "demolish")
            {
                k.State = "confirm"; k.Site = site.id; k.LowerCols = 3; k.HintSlots = 4; k.Slots[4] = ConfirmDemolish; k.Slots[6] = Cancel;
                k.Hint = "Demolish " + site.kind + "? No refund. Tap CONFIRM DEMOLISH or CANCEL."; return k;
            }
            if (site != null && c.Confirm == "more")
            {
                k.State = "more"; k.Site = site.id; k.LowerCols = 3; k.HintSlots = 4;
                k.Slots[4] = Demolish; k.Slots[6] = Back; k.Hint = "Building options."; return k;
            }
            var producer = site ?? hall;
            if (producer != null)
            {
                k.Producer = producer.id; k.LowerCols = 3; k.HintSlots = 4; string queue = " Queue " + Math.Max(0, producer.queued) + "." + QueueNow(s, producer);
                // AI-093 step 4: by the producer's role; the kinds and costs are the player's race rows.
                var role = FirstMatchRaces.RoleOf(producer.kind);
                if (role == Role.Headquarters)
                {
                    k.State = "hall"; k.Slots[4] = TrainId(race, Role.Worker); k.Slots[5] = TrainId(race, Role.Scout); k.Slots[6] = Cancel; k.Hint = Price(FirstMatchRaces.Kind(race, Role.Worker)) + " " + Price(FirstMatchRaces.Kind(race, Role.Scout)) + queue;
                    var up = FirstMatchProgression.HallUpgrade(s, FirstMatchRaces.PlayerTeam); // AI-130j: with tiers on, UPGRADE sits between TRAIN and CANCEL
                    if (up.Enabled && (up.Next > 0 || up.Upgrading)) { k.LowerCols = 4; k.Slots[6] = Upgrade; k.Slots[7] = Cancel; k.Hint += " " + FirstMatchSheet.HallStatus(s) + "."; }
                    if (FirstMatchProgression.HallLevel(s, FirstMatchRaces.PlayerTeam) >= FirstMatchProgression.MaxHallLevel) // AI-186b: Hall Level 3, both heroes beside TRAIN; CANCEL moves up and the hint gives way to two slots
                    {
                        k.LowerCols = 4; k.Slots[6] = TrainId(race, Role.Vanguard); k.Slots[7] = TrainId(race, Role.Pathfinder); k.Slots[2] = Cancel; k.HintSlots = 2;
                        k.Hint = "Hero 460g 80w." + queue; // two upper slots: the unit prices give way to the hero price
                    }
                    else AddFallenHeroButtons(s, k, race, k.Has(Upgrade));
                }
                else if (role == Role.Smithy && producer.order == "Ready" && FirstMatchRaces.Of(FirstMatchRaces.Kind(race, Role.Support)).Producer == Role.Smithy) // AI-161c: the Dark Sanctum also trains the Necromancer
                { k.State = "smithy"; k.Slots[4] = Research; k.Slots[5] = TrainId(race, Role.Support); k.Slots[6] = Cancel; k.Hint = Price(FirstMatchRaces.Kind(race, Role.Support)) + queue; }
                else if (role == Role.Smithy && producer.order == "Ready") { k.State = "smithy"; k.Slots[4] = Research; k.Hint = FirstMatchSheet.QueueText(s); }
                else if (role == Role.Barracks && FirstMatchRaces.Of(FirstMatchRaces.Kind(race, Role.Ranged)).Producer == Role.Barracks) // AI-161c: the Crypt trains Blade, Polearm and Ranged
                {
                    k.State = "barracks"; k.LowerCols = 4; k.Slots[4] = TrainId(race, Role.Blade); k.Slots[5] = TrainId(race, Role.Polearm); k.Slots[6] = TrainId(race, Role.Ranged); k.Slots[7] = Cancel;
                    k.Hint = ShortName(FirstMatchRaces.Kind(race, Role.Blade)) + " " + FirstMatchTroops.GoldCost(FirstMatchRaces.Kind(race, Role.Blade)) + "g, " + ShortName(FirstMatchRaces.Kind(race, Role.Polearm)) + " " + FirstMatchTroops.GoldCost(FirstMatchRaces.Kind(race, Role.Polearm)) + "g, " + ShortName(FirstMatchRaces.Kind(race, Role.Ranged)) + " " + FirstMatchTroops.GoldCost(FirstMatchRaces.Kind(race, Role.Ranged)) + "g." + queue; // AI-369: names the units (was "60g, 105g, 72g")
                }
                else if (role == Role.Range && FirstMatchRaces.Of(FirstMatchRaces.Kind(race, Role.Ranged)).Producer != Role.Range) { k.State = "range"; k.Slots[4] = TrainId(race, Role.Marksman); k.Slots[6] = Cancel; k.Hint = Price(FirstMatchRaces.Kind(race, Role.Marksman)) + queue; } // AI-161c: the Bone Arsenal trains only the Marksman
                else if (role == Role.Barracks) { k.State = "barracks"; k.Slots[4] = TrainId(race, Role.Blade); k.Slots[5] = TrainId(race, Role.Polearm); k.Slots[6] = Cancel; k.Hint = Price(FirstMatchRaces.Kind(race, Role.Blade)) + " " + Price(FirstMatchRaces.Kind(race, Role.Polearm)) + queue; }
                else if (role == Role.Range) { k.State = "range"; k.Slots[4] = TrainId(race, Role.Ranged); k.Slots[5] = TrainId(race, Role.Marksman); k.Slots[6] = Cancel; k.Hint = Price(FirstMatchRaces.Kind(race, Role.Ranged)) + " " + (race == FirstMatchRaces.Orc ? "Thrower " : race == FirstMatchRaces.Human ? "Xbow " : ShortName(FirstMatchRaces.Kind(race, Role.Marksman)) + " ") + FirstMatchTroops.GoldCost(FirstMatchRaces.Kind(race, Role.Marksman)) + "g." + queue; } // AI-183: short name keeps the hint in 3 lines at 320 px: the Marksman slot
                else if (role == Role.Elite) { k.State = "elite"; k.Slots[4] = TrainId(race, Role.Siege); k.Slots[5] = TrainId(race, Role.Heavy); k.Slots[6] = Cancel; k.Hint = Price(FirstMatchRaces.Kind(race, Role.Siege)) + " " + Price(FirstMatchRaces.Kind(race, Role.Heavy)) + queue; // AI-185: the Siege Engine slot; queue and cancel use the recruitment path
                    if (race == FirstMatchRaces.Dwarf && producer.order == "Ready") { k.LowerCols = 4; k.Slots[6] = FortressBtn; k.Slots[7] = Cancel; } // AI-161d: the Foundry researches Fortress Engineering (economy.ts:79); CANCEL moves right
                    if (FirstMatchRaces.Of(FirstMatchRaces.Kind(race, Role.Support)).Producer == Role.Elite) // AI-161b: the Elf Dawn Sanctuary also trains the Druid; CANCEL moves right, short names keep the hint
                    {
                        string sg = FirstMatchRaces.Kind(race, Role.Siege), hv = FirstMatchRaces.Kind(race, Role.Heavy), sp = FirstMatchRaces.Kind(race, Role.Support);
                        k.LowerCols = 4; k.Slots[6] = TrainId(race, Role.Support); k.Slots[7] = Cancel;
                        k.Hint = ShortName(sg) + " " + FirstMatchTroops.GoldCost(sg) + "g " + FirstMatchTroops.UnitWood(sg) + "w. " + ShortName(hv) + " " + FirstMatchTroops.GoldCost(hv) + "g. " + ShortName(sp) + " " + FirstMatchTroops.GoldCost(sp) + "g." + queue;
                    }
                }
                else if (role == Role.Port) { k.State = "port"; k.Slots[4] = TrainId(race, Role.Transport); k.Slots[5] = TrainId(race, Role.Warship); k.Slots[6] = Cancel; k.Hint = "Boat " + FirstMatchTroops.GoldCost(FirstMatchRaces.Kind(race, Role.Transport)) + "g. War " + FirstMatchTroops.GoldCost(FirstMatchRaces.Kind(race, Role.Warship)) + "g." + queue; } // AI-163b: the prices are the race rows; RALLY (AI-195) is a water cell; the hint is short for the two upper slots
                else if (FirstMatchWalls.IsFortification(producer.kind) && producer.order == "Ready")
                {
                    k.State = "fort"; k.Producer = -1; k.Site = producer.id; k.Slots[4] = UpgradeOne; k.Slots[5] = UpgradeAll; k.Hint = FortHint(s, producer);
                }
                else { k.State = "building"; k.Producer = -1; k.Hint = producer.kind + (role == Role.Farm ? ". Raises the population limit." : role == Role.Settlement ? ". Gold, wood and stone drop-off." : "."); }
                if (role == Role.Headquarters || role == Role.Barracks || role == Role.Range || role == Role.Elite || role == Role.Port) // AI-195: the Port rallies on water; AI-122b: RALLY on every producer card
                {
                    int rs = site != null ? 2 : 3; k.Slots[rs] = Rally; k.HintSlots = Math.Min(k.HintSlots, rs); // upper row: the lower row keeps its wide TRAIN slots; TEAR DOWN keeps slot 3
                }
                if (site != null) { k.Slots[3] = More; k.HintSlots = Math.Min(k.HintSlots, 3); } // AI-171c: a finished own building (never the Hall, never a foundation)
                return k;
            }
            k.Workers = Ids(s, c.Selection, TypeWorkers).Length; k.Combat = Ids(s, c.Selection, TypeArmy).Length; k.Scouts = Ids(s, c.Selection, TypeScouts).Length;
            if (k.Workers + k.Combat + k.Scouts == 0)
            {
                var enemy = c.Enemy > 0 ? FirstMatchSimulation.Find(s, c.Enemy) : null;
                if (enemy != null && enemy.team != 0 && enemy.hp > 0) { k.State = "enemy"; k.Hint = EnemyHint; k.HintSlots = 4; return k; }
                k.State = "empty"; k.Hint = EmptyHint; k.HintSlots = 4; k.LowerCols = 3; k.Slots[4] = Army; k.Slots[5] = Workers; k.Slots[6] = Recruit; // AI-125
                return k;
            }
            int types = (k.Workers > 0 ? 1 : 0) + (k.Combat > 0 ? 1 : 0) + (k.Scouts > 0 ? 1 : 0);
            bool mixed = types > 1;
            string tab = c.Tab.Length > 0 && CountOf(c.Tab, k.Workers, k.Combat, k.Scouts) > 0 ? c.Tab : DefaultTab(k.Workers, k.Combat, k.Scouts);
            k.Tab = mixed ? tab : "n";
            if (c.Confirm == "dismiss" && !mixed && tab != TypeArmy)
            {
                int n = tab == TypeWorkers ? k.Workers : k.Scouts;
                k.State = "confirm"; k.LowerCols = 3; k.HintSlots = 4; k.Slots[4] = ConfirmDismiss; k.Slots[6] = Cancel;
                k.Hint = "Dismiss " + n + (tab == TypeWorkers ? " worker" : " scout") + (n == 1 ? "" : "s") + " for good? No refund. Tap CONFIRM DISMISS or CANCEL."; return k;
            }
            if (c.Confirm == "more" && !mixed && tab != TypeArmy)
            {
                k.State = "more"; k.LowerCols = 3; k.HintSlots = 4;
                k.Slots[4] = Dismiss; k.Slots[6] = Back; k.Hint = "Unit options.";
                if (tab == TypeWorkers) // AI-370: the contextual actions live in the first slots of this page; the hint gives way to them
                {
                    var w1 = c.Selection.Count == 1 ? FirstMatchSimulation.Find(s, c.Selection[0]) : null; var j1 = w1 == null ? null : FirstMatchPlacement.WorkSites(s, w1.id); int n1 = 0;
                    if (j1?.Count > 1) k.Slots[n1++] = BuildQueue; if (RepairRelevant(s)) k.Slots[n1++] = Repair; if (k.Workers > 1) k.Slots[n1++] = Split;
                    if (n1 > 0) k.HintSlots = 0;
                }
                return k;
            }
            if (tab == TypeWorkers && c.BuildOpen)
            {
                k.State = "build"; k.Hint = BuildHint; k.HintSlots = 3; k.Slots[3] = Back; k.LowerCols = 3;
                k.Slots[4] = BuildId(race, Role.Barracks); k.Slots[5] = BuildId(race, Role.Farm); k.Slots[6] = BuildId(race, Role.Range);
                k.HintSlots = 0; k.Slots[0] = BuildId(race, Role.Smithy); k.Slots[1] = BuildId(race, Role.Tower); k.Slots[2] = FirstMatchRaces.Kind(race, Role.Wall) == FirstMatchRaces.Wall ? Wall : BuildId(race, Role.Wall); // AI-161a: a later race's own Wall kind; AI-130j: the two upper slots carry the progression buildings; the hint is the BUILD notice
                return k;
            }
            // AI-370 fixed core slots: ATTACK is slot 4 and MOVE slot 6 on every card that has them (workers, army, mixed groups); a scout has no
            // ATTACK, so slot 4 stays empty. AI-453: STOP is slot 3 (upper right) on every order card, so it is never where RECRUIT was a moment
            // before (lower right); slot 7 there is MORE, or the mixed-group tab, which change nothing in the match. Contextual buttons (BUILD QUEUE, REPAIR, SPLIT) live on the MORE page and never take a core slot; the army's slots 0 to 2 keep RETREAT and the abilities.
            k.Slots[3] = Stop;
            if (mixed) k.Slots[7] = TabId(NextTab(tab, k.Workers, k.Combat, k.Scouts));
            else if (tab == TypeScouts) k.Slots[7] = More;
            if (tab == TypeWorkers)
            {
                var worker = c.Selection.Count == 1 ? FirstMatchSimulation.Find(s, c.Selection[0]) : null;
                var jobs = worker == null ? null : FirstMatchPlacement.WorkSites(s, worker.id);
                if (c.QueueOpen && jobs?.Count > 1) return QueueCard(s, c, worker, jobs);
                k.Slots[0] = Gold; k.Slots[1] = Wood; k.Slots[2] = Stone; k.Slots[4] = Attack; k.Slots[5] = Build; k.Slots[6] = Move; // AI-273: workers fight (AI-320)
                if (!mixed) { k.Slots[7] = More; k.MoreMark = jobs?.Count > 1 || RepairRelevant(s) || k.Workers > 1; } // AI-370: slot 7 is always MORE (and DISMISS); BUILD QUEUE, REPAIR and SPLIT sit on its page, MORE shows a mark when one applies
            }
            else if (tab == TypeArmy && ShipsOnly(s, c.Selection)) { k.Slots[6] = Move; if (HasWarship(s, c.Selection)) k.Slots[4] = Attack; if (HasCargo(s, c.Selection)) k.Slots[0] = UnloadBtn; } // AI-191: UNLOAD only with cargo; AI-163b: ships sail, never retreat or advance on land; only a Warship attacks
            else if (tab == TypeArmy)
            {
                k.Slots[0] = Retreat; k.Slots[4] = Attack; k.Slots[5] = AttackMove; k.Slots[6] = Move;
                foreach (var hid in Ids(s, c.Selection, TypeArmy)) { var hu = FirstMatchSimulation.Find(s, hid); if (FirstMatchRaces.IsHero(hu.kind)) { k.Hero = hid; if (!FirstMatchAbilities.Has(hu.kind)) k.Slots[1] = AbilityId(hu.kind); break; } } // AI-189; AI-161d: a later race's hero casts its race skill through the unit-ability button
                var au = AbilityCaster(s, c.Selection); // AI-161b: the unit-ability button takes the first free upper slot (1, then 2); the pinned slots never move
                if (au != null) foreach (int ai in new[] { 1, 2 }) if (k.Slots[ai].Length == 0) { k.Slots[ai] = k.UnitAbility = UnitAbilityId(au.kind); k.Caster = au.id; break; }
            }
            else { k.Slots[5] = Explore; k.Slots[6] = Move; }
            if ((tab == TypeArmy || tab == TypeScouts) && !ShipsOnly(s, c.Selection) && HasOwnTransport(s)) { foreach (int bi in new[] { 1, 2, 0 }) if (k.Slots[bi].Length == 0) { k.Slots[bi] = BoardBtn; break; } } // AI-191: a free slot, never a pinned one
            // AI-485b: a second ability (the support unit's beside the hero's) takes the free last place, before RALLY HERE can; where the tab button
            // of a mixed selection holds that place, it takes the rally's.
            var second = tab == TypeArmy ? AbilityIdAt(s, c.Selection, 1) : "";
            if (second.Length > 0) foreach (int si in new[] { 7, 2 }) if (k.Slots[si].Length == 0) { k.Slots[si] = k.SecondAbility = second; k.SecondCaster = AbilityCaster(s, c.Selection, second).id; break; }
            if (tab == TypeArmy && !ShipsOnly(s, c.Selection)) foreach (int ri in new[] { 2, 1, 7 }) if (k.Slots[ri].Length == 0) { k.Slots[ri] = RallyHere; break; } // AI-420: the army rally takes the first free upper slot
            k.State = mixed ? "mixed" : tab == TypeWorkers ? "worker" : tab == TypeArmy ? "combat" : "scout";
            return k;
        }

        // Two waiting sites per page; each opens its existing foundation controls and points the camera at that site.
        static CommandCard QueueCard(MatchState s, CardContext c, MatchUnit worker, List<int> jobs)
        {
            int waiting = jobs.Count - 1, pages = (waiting + 1) / 2;
            int page = c.QueuePage % pages;
            var card = new CommandCard { State = "build-queue", LowerCols = 3, HintSlots = pages > 1 ? 3 : 4 };
            card.Hint = FirstMatchPlacement.BuilderLine(s, worker) + " - " + (page + 1) + "/" + pages;
            if (pages > 1) card.Slots[3] = QueueNext;
            for (int i = 0; i < 2 && page * 2 + i < waiting; i++) card.Slots[4 + i] = QueueSitePrefix + jobs[1 + page * 2 + i];
            card.Slots[6] = Back;
            return card;
        }

        public static bool TryQueueSite(string id, out int site)
        {
            site = 0;
            return id.StartsWith(QueueSitePrefix, StringComparison.Ordinal) && int.TryParse(id.Substring(QueueSitePrefix.Length), out site);
        }

        static bool ShipsOnly(MatchState s, List<int> sel) { var ids = Ids(s, sel, TypeArmy); if (ids.Length == 0) return false; foreach (var id in ids) if (!FirstMatchRaces.IsShip(FirstMatchSimulation.Find(s, id).kind)) return false; return true; }
        public static bool HasOwnTransport(MatchState s) { foreach (var u in s.units) if (u.team == 0 && u.hp > 0 && FirstMatchFerry.IsTransport(u)) return true; return false; }
        static bool HasCargo(MatchState s, List<int> sel) { foreach (var id in Ids(s, sel, TypeArmy)) { var u = FirstMatchSimulation.Find(s, id); if (FirstMatchFerry.IsTransport(u) && FirstMatchFerry.Aboard(s, id) > 0) return true; } return false; }
        // AI-191: "Cargo n / 30" for a selected own Transport (population aboard).
        public static string CargoLine(MatchState s, MatchUnit u) => u != null && u.team == 0 && FirstMatchFerry.IsTransport(u) ? "Cargo " + FirstMatchFerry.Load(s, u.id) + " / " + FirstMatchFerry.Capacity : "";
        static bool HasWarship(MatchState s, List<int> sel) { foreach (var id in Ids(s, sel, TypeArmy)) if (FirstMatchRaces.RoleOf(FirstMatchSimulation.Find(s, id).kind) == Role.Warship) return true; return false; }

        // Button text. Two lines where a single line would clip at 14 CSS px in a 98-unit slot (AI-084 finding 1).
        public static string Label(MatchState s, CardContext c, CommandCard k, string id)
        {
            if (k.IsUnitAbility(id)) return UnitAbilityLabel(s, c.Selection.Count > 0 ? c.Selection : new List<int> { id == k.UnitAbility ? k.Caster : k.SecondCaster }, id); // AI-161b (AI-161c: a bare context reads the card caster)
            if (TryQueueSite(id, out int queued))
            {
                var site = FirstMatchPlacement.OpenSite(s, queued);
                // AI-453: the place in the worker's queue (1 is next), never the site's id
                var at = c.Selection.Count == 1 ? FirstMatchSimulation.Find(s, c.Selection[0]) : null;
                int place = at == null ? 0 : FirstMatchPlacement.WorkSites(s, at.id).IndexOf(queued);
                return (site == null ? "SITE" : ShortName(site.kind).ToUpperInvariant()) + (place > 0 ? "\nQUEUE " + place : "");
            }
            if (id == FortressBtn) return FortressLabel(s, k.Producer); // AI-161d
            if (id.StartsWith("TRAIN ") && IsLaterRaceKind(TrainKind(id)) && FirstMatchRaces.OwnerRace(TrainKind(id)) == FirstMatchRaces.Elf && !FirstMatchRaces.IsHero(TrainKind(id))) return "TRAIN\n" + ShortName(TrainKind(id)).ToUpperInvariant(); // AI-161b: one short word fits a slot at 320 px
            if (id == TrainCrossbowman) return "TRAIN\nXBOWMAN"; if (id == TrainAxeThrower) return "TRAIN\nTHROWER"; // AI-183: 11 letters overflow a slot at 360 px
            if (id == TrainTransport) return "TRAIN\nTRANSPORT"; // AI-163b: SHIP does not fit a slot at 320 px
            if (id.StartsWith("TRAIN ") && FirstMatchRaces.OwnerRace(TrainKind(id)) == FirstMatchRaces.Undead && !FirstMatchRaces.IsHero(TrainKind(id)) && id.Length > 15) return ShortTrain(id.Substring(6)); // AI-161c: a long later-race name
            if (id.StartsWith("TRAIN ")) { var hk = TrainKind(id); if (FirstMatchRaces.IsHero(hk)) return "HERO\n" + hk.Split(' ')[0].ToUpperInvariant(); return "TRAIN\n" + id.Substring(6); } // AI-186b: heroes read "HERO / ALDREN"
            if (id == Upgrade) { var up = FirstMatchProgression.HallUpgrade(s, FirstMatchRaces.PlayerTeam); return up.Upgrading ? "UPGRADING\n" + up.Percent + "%" : "UPGRADE\nLEVEL " + up.Next; }
            if (IsBuildId(id) && FirstMatchSheet.LockLabel(s, KindOf(id)).Length > 0) return FirstMatchSheet.LockLabel(s, KindOf(id));
            if (id == Blacksmith) return "BLACK\nSMITH";
            if (id == UpgradeOne) { var u = FirstMatchWalls.Upgrade(s, s.buildings.Find(b => b.id == k.Site)); return u.Running ? "UPGRADING\n" + (u.Total - u.Left) * 100 / u.Total + "%" : u.Next == 0 ? "MAX\nLEVEL" : "UPGRADE\nLEVEL " + u.Next; }
            if (id == UpgradeAll) { var site = s.buildings.Find(b => b.id == k.Site); return "UPGRADE\nALL (" + (site == null ? 0 : FirstMatchWalls.BulkUpgrade(s, FirstMatchRaces.PlayerTeam, FirstMatchRaces.RoleOf(site.kind).Value).Count) + ")"; }
            if (IsBuildId(id) && id.IndexOf(' ') > 0) return id.Replace(' ', '\n'); // AI-093 step 4: WAR / BARRACKS, BOAR / FARM, HUNTING / GROUNDS
            switch (id)
            {
                case AttackMove: return "ATTACK\nMOVE";
                case RallyHere: return "RALLY\nHERE";
                case Army: return "ARMY\n(" + FirstMatchGroup.Army(s).Length + ")";
                case Workers: return "WORKERS\n(" + FirstMatchSelection.Workers(s).Length + ")";
                case Select: return c.SelectMode ? "SELECT\nON" : FirstMatchSelection.SelectLabel;
                case TabArmy: return "ARMY\n> (" + k.Combat + ")";
                case TabWorkers: return "WORKER\n> (" + k.Workers + ")";
                case TabScouts: return "SCOUT\n> (" + k.Scouts + ")";
                case More: return k.MoreMark ? "MORE •" : More;
                case Demolish: return "TEAR\nDOWN"; // 8 letters of DEMOLISH overflow a 98-unit slot at 320 px (AI-084 finding 1)
                case ConfirmDismiss: return "CONFIRM\nDISMISS";
                case ConfirmDemolish: return "CONFIRM\nDEMOLISH";
                case StopBuilding: return k.LowerCols == 1 ? StopBuilding : "STOP\nBUILDING"; // AI-370
                case AssignWorker: return "ASSIGN\nWORKER";
                case BuildQueue: return "BUILD\nQUEUE";
                case QueueNext: return "MORE\nSITES";
                case Cancel:
                    if (k.Producer > 0) { var p = s.buildings.Find(b => b.id == k.Producer) ?? FirstMatchSimulation.Find(s, k.Producer); return "CANCEL\n(" + (p != null ? Math.Max(0, p.queued) : 0) + ")"; }
                    return Cancel;
            }
            return id;
        }

        // AI-049: what the building is training now and how far along it is (the Simulation's own head kind and work ticks).
        public static string QueueNow(MatchState s, MatchUnit p)
        {
            if (p.queued <= 0) return "";
            string kind = FirstMatchTroops.HeadKind(s, p); int ticks = Math.Max(1, FirstMatchTroops.TrainTicks(kind));
            return " Now " + kind + " " + Math.Min(100, p.cooldown * 100 / ticks) + "%.";
        }

        // The selected Wall or Tower: name, level, HP and the next level's price (the Simulation's own numbers).
        public static string FortHint(MatchState s, MatchUnit b)
        {
            var u = FirstMatchWalls.Upgrade(s, b); string head = b.kind + " L" + u.Level + ", " + b.hp + "/" + u.MaxHp + " HP. ";
            if (u.Running) return head + "Upgrading.";
            return u.Next == 0 ? head + "Top level." : head + "L" + u.Next + ": " + (u.Gold > 0 ? u.Gold + "g " : "") + (u.Wood > 0 ? u.Wood + "w " : "") + u.Stone + " stone, +" + (u.NextMaxHp - u.MaxHp) + " HP.";
        }

        public static string IdleLabel(int idle) => FirstMatchSelection.IdleLabel + "\n(" + idle + ")";

        public static string ArmOf(string id) => id == Move ? ArmMove : id == Attack ? ArmAttack : id == AttackMove ? ArmAdvance : id == Repair ? ArmRepair : id == Rally ? ArmRally : id == RallyHere ? ArmRallyHere : id == BoardBtn ? ArmBoard : id == UnloadBtn ? ArmUnload : "";

        public static string ArmNotice(string arm) => arm switch
        {
            ArmMove => "MOVE armed: tap the ground or a map. Tap MOVE again to cancel.",
            ArmAttack => "ATTACK armed: tap an enemy. Tap ATTACK again to cancel.",
            ArmAdvance => "ATTACK MOVE armed: tap the ground or a map. Tap it again to cancel.",
            ArmRepair => "REPAIR armed: tap a damaged building. Tap REPAIR again to cancel.",
            ArmRally => "RALLY armed: tap the ground to set it, or tap the building to clear it.",
            ArmRallyHere => "Tap the ground: every military building sends new soldiers there.",
            ArmBoard => "BOARD armed: tap one of your Transports. Tap BOARD again to cancel.",
            ArmUnload => "UNLOAD armed: tap the shore to land the cargo. Tap UNLOAD again to cancel.",
            _ => ""
        };

        // The one-line banner above the card while a command is armed.
        public static string ArmBanner(string arm) => arm switch
        {
            ArmMove => "MOVE ARMED: tap the ground or map",
            ArmAttack => "ATTACK ARMED: tap an enemy",
            ArmAdvance => "ATTACK MOVE ARMED: tap ground or map",
            ArmRepair => "REPAIR ARMED: tap a building",
            ArmRally => "RALLY ARMED: tap ground (building clears)",
            ArmRallyHere => "ARMY RALLY: tap the ground",
            ArmBoard => "BOARD ARMED: tap a Transport",
            ArmUnload => "UNLOAD ARMED: tap the shore",
            _ => ""
        };

        public static string ArmMissNotice(string arm) => arm == ArmAttack ? "Tap an enemy to attack. ATTACK stays armed." : arm == ArmBoard ? "Tap one of your Transports. BOARD stays armed." : arm == ArmRepair ? "Tap one of your damaged buildings. REPAIR stays armed." : "Tap open land. The command stays armed.";

        // An own building (finished or not) or the own Hall under a ground point.
        public static MatchUnit RepairSiteAt(MatchState s, int x, int y)
        {
            var b = FirstMatchPlacement.OwnBuildingAt(s, x, y);
            if (b != null) return b;
            MatchUnit best = null; float bd = 1.6f;
            foreach (var u in s.units)
            {
                if (u.team != 0 || u.hp <= 0 || !FirstMatchSimulation.IsHeadquarters(u)) continue;
                float d = Vector2.Distance(new Vector2(u.x, u.y), new Vector2(x, y));
                if (d < bd) { bd = d; best = u; }
            }
            return best;
        }

        // Resolves the tap for an armed command into one Simulation order. "" means: send `order` to `ids` at (tx,ty) with
        // `target` through Execute. Otherwise the miss notice; the command stays armed. `nearest` is the visible unit the Runtime
        // found under the tap (fog-filtered), or null.
        public static string ArmedOrder(MatchState s, string arm, List<int> selection, int x, int y, MatchUnit nearest, out string order, out int[] ids, out int tx, out int ty, out int target)
        {
            order = ""; ids = new int[0]; tx = x; ty = y; target = 0;
            switch (arm)
            {
                case ArmMove: order = "Move"; ids = Ids(s, selection, ""); break;
                case ArmAdvance: order = "Advance"; ids = Ids(s, selection, TypeArmy); break;
                case ArmAttack:
                    if (nearest != null && nearest.team == 0)
                    {
                        nearest = FirstMatchPointer.EnemyBuildingAt(s, x, y); // AI-148: own units standing on an enemy building do not hide it
                        if (nearest == null) return FriendlyAttackNotice; // AI-110: never a silent select or disarm
                    }
                    if (nearest == null) nearest = FirstMatchPointer.EnemyBuildingAt(s, x, y); // AI-148: a visible enemy building is a target too
                    if (nearest == null || nearest.hp <= 0) return ArmMissNotice(arm);
                    order = "Attack"; ids = Ids(s, selection, TypeArmy);
                    if (OnlySupport(s, ids)) { var with = new List<int>(ids); with.AddRange(Ids(s, selection, TypeWorkers)); ids = with.ToArray(); } // AI-485: a Druid never keeps the workers from attacking
                    tx = nearest.x; ty = nearest.y; target = nearest.id; break;
                case ArmBoard:
                    MatchUnit ship = null; int bd = 5;
                    foreach (var v in s.units) { int d = Math.Max(Math.Abs(v.x - x), Math.Abs(v.y - y)); if (v.team == 0 && v.hp > 0 && FirstMatchFerry.IsTransport(v) && d < bd) { bd = d; ship = v; } }
                    if (ship == null) return ArmMissNotice(arm);
                    order = FirstMatchFerry.BoardOrder; target = ship.id; tx = ship.x; ty = ship.y;
                    foreach (var id in Ids(s, selection, "")) if (!FirstMatchRaces.IsShip(FirstMatchSimulation.Find(s, id).kind)) { var l = new List<int>(ids); l.Add(id); ids = l.ToArray(); }
                    break;
                case ArmUnload:
                    var sh = new List<int>(); foreach (var id in Ids(s, selection, "")) if (FirstMatchFerry.IsTransport(FirstMatchSimulation.Find(s, id))) sh.Add(id);
                    ids = sh.ToArray(); order = FirstMatchFerry.UnloadOrder; target = 1; break; // AI-198: target 1 = unload at the tapped cell (tx, ty)
                case ArmRepair:
                    var site = RepairSiteAt(s, x, y);
                    if (site == null) return ArmMissNotice(arm);
                    order = FirstMatchSimulation.RepairOrder; ids = Ids(s, selection, TypeWorkers); tx = site.x; ty = site.y; target = site.id; break;
                default: return "Nothing is armed.";
            }
            return ids.Length == 0 ? "Select a unit that can take that order." : "";
        }

        // AI-485: support units have no attack. On ATTACK they walk to a cell SupportBack short of the target, on the attackers' side,
        // instead of being refused and staying where they were; a lone one walks on ATTACK MOVE. Ordinary Move orders: no rule is added.
        public const int SupportBack = 3;
        static bool Supports(MatchState s, int id) { var u = FirstMatchSimulation.Find(s, id); return u != null && FirstMatchGroup.IsSupport(u); }
        public static bool OnlySupport(MatchState s, int[] ids) { foreach (var id in ids) if (!Supports(s, id)) return false; return true; }

        public static MatchCommand[] Plan(MatchState s, string order, int[] ids, int x, int y, int target)
        {
            if (order == "Advance" && ids.Length == 1 && Supports(s, ids[0])) return FirstMatchOrders.Plan("Move", ids, x, y, 0);
            var cmds = FirstMatchOrders.Plan(order, ids, x, y, target);
            if (order != "Attack" || OnlySupport(s, ids) || !Behind(s, ids, x, y, out int bx, out int by)) return cmds;
            for (int i = 0; i < cmds.Length; i++) if (Supports(s, ids[i])) cmds[i] = FirstMatchOrders.Of(MatchCommandKind.Issue, new[] { ids[i] }, bx, by, 0, "Move");
            return cmds;
        }

        // The open cell nearest to the point SupportBack cells from the target toward the middle of the attackers (that middle, if closer).
        static bool Behind(MatchState s, int[] ids, int x, int y, out int bx, out int by)
        {
            int n = 0, cx = 0, cy = 0;
            foreach (var id in ids) { var u = FirstMatchSimulation.Find(s, id); if (u != null && !FirstMatchGroup.IsSupport(u)) { cx += u.x; cy += u.y; n++; } }
            bx = x; by = y;
            if (n == 0) return false;
            int dx = cx / n - x, dy = cy / n - y, far = Math.Max(Math.Abs(dx), Math.Abs(dy)), back = Math.Min(SupportBack, far);
            int px = far > 0 ? x + dx * back / far : x, py = far > 0 ? y + dy * back / far : y;
            for (int ring = 0; ring <= 4; ring++)
                for (int oy = -ring; oy <= ring; oy++)
                    for (int ox = -ring; ox <= ring; ox++)
                        if (Math.Max(Math.Abs(ox), Math.Abs(oy)) == ring && FirstMatchTerrain.IsPassable(s, px + ox, py + oy)) { bx = px + ox; by = py + oy; return true; }
            return false;
        }

        // Button to Simulation (brief section 7): one id uses Issue; two or more use IssueGroup, except Attack and Stop, which go
        // to each unit (a unit that cannot attack rejects, the rest go). Returns "" when accepted, else the first rejection text.
        public static string Execute(MatchState s, string order, int[] ids, int x, int y, int target, out int accepted)
        {
            accepted = 0;
            if (ids == null || ids.Length == 0) return "Select a unit first.";
            var cmds = Plan(s, order, ids, x, y, target); var texts = new string[cmds.Length]; // AI-223: the same plan the queue applies
            for (int i = 0; i < cmds.Length; i++) texts[i] = FirstMatchCommands.Apply(s, cmds[i]);
            return Summarize(s, order, ids, texts, out accepted);
        }

        // The accepted count and the first rejection of a planned order's results ("" when at least one unit took it).
        public static string Summarize(MatchState s, string order, int[] ids, string[] texts, out int accepted)
        {
            accepted = 0;
            if (ids.Length > 1 && order != "Attack" && order != "Stop")
            {
                var text = texts[0];
                if (text.Length == 0)
                {
                    accepted = ids.Length;
                    if (order == FirstMatchFerry.BoardOrder) foreach (var id in ids) { var u = s.units.Find(v => v.id == id); if (u != null && u.hp > 0 && u.order != FirstMatchFerry.BoardOrder) accepted--; } // AI-198: the units that did not fit stay
                }
                return text;
            }
            string rejection = "";
            bool along = order == "Attack" && !OnlySupport(s, ids); // AI-485: a support unit's walk says nothing about the attack
            for (int i = 0; i < texts.Length; i++)
            {
                if (along && Supports(s, ids[i])) continue;
                if (texts[i].Length == 0) accepted++; else if (rejection.Length == 0) rejection = texts[i];
            }
            return accepted > 0 ? "" : rejection;
        }

        public static string OrderNotice(string order, int accepted)
        {
            bool group = accepted > 1;
            switch (order)
            {
                case "Move": return group ? "Group move accepted (" + accepted + " units)." : "Move order accepted.";
                case "Advance": return group ? "Group attack-move accepted (" + accepted + " units)." : "Attack-move accepted. It fights on the way.";
                case "Attack": return group ? accepted + " units attacking." : "Attack order accepted.";
                case "Repair": return "Repair order accepted. A worker is on the way.";
                case "Return": return group ? accepted + " workers returning their loads." : "Returning the load. It will gather again after."; // AI-205
                case "Explore": return group ? accepted + " Scouts exploring." : "Scout exploring.";
                case "Board": return group ? accepted + " units boarding." : "Boarding the Transport.";
                case "Unload": return "Cargo landed.";
                case FirstMatchWorkers.Split: return accepted + " workers split over gold, wood and stone.";
                case "Gather": return group ? accepted + " workers assigned. They will gather and deliver." : "Worker assigned. It will gather and deliver.";
            }
            return order + " order accepted.";
        }

        // MENU NEW: in a live match the first tap shows NEW? for 3 s and a second tap inside that window starts a new match;
        // after the outcome one tap does.
        public static bool NewTap(bool terminal, float now, ref float until)
        {
            if (terminal || now < until) { until = -1f; return true; }
            until = now + NewConfirmSeconds;
            return false;
        }

        public static string NewLabel(float now, float until) => now < until ? "NEW?" : New;

        // Any change of this key (unit, group, building or enemy selection) clears the armed command, the BUILD sub-card and the tab.
        public static string SelectionKey(int selected, List<int> group, int site, int enemy) => selected + ":" + string.Join(",", group) + ":" + site + ":" + enemy;

        // Slot rects for a card: the upper row is always 4 slots (minus the hint span), the lower row 4, 3 wide or 1 full-width.
        public static Rect[] Rects(HudLayout h, CommandCard k)
        {
            var r = new Rect[SlotCount];
            for (int i = 0; i < 4; i++) if (i >= k.HintSlots) r[i] = h.Card4[i];
            if (k.State == "placing") r[4] = h.Stop; // AI-432: STOP BUILDING stands on the map above the bar
            else if (k.LowerCols == 1) r[4] = h.LowerRow;
            else if (k.LowerCols == 3) for (int i = 0; i < 3; i++) r[4 + i] = h.Card3[i];
            else for (int i = 0; i < 4; i++) r[4 + i] = h.Card4[4 + i];
            for (int i = 0; i < SlotCount; i++) if (k.Slots[i].Length == 0) r[i] = default;
            return r;
        }

        public static Rect HintRect(HudLayout h, CommandCard k) =>
            k.HintSlots <= 0 ? default : new Rect(h.Card4[0].x, h.Card4[0].y, h.Card4[k.HintSlots - 1].xMax - h.Card4[0].x, k.State == "placing" ? h.LowerRow.yMax - h.Card4[0].y : h.ControlH); // AI-432: both rows are free while placing

        public static string LogLine(CommandCard k, string arm, float bottomPixels, int screenW, int screenH) =>
            "AI087_CARD state=" + k.State + " tab=" + k.Tab + " armed=" + (arm.Length > 0 ? arm : "none") + " slots=" + k.SlotList() + " bottom_px=" + Mathf.RoundToInt(bottomPixels) + " screen=" + screenW + "x" + screenH;

        // Selection panel text. CARRY is shown for workers only (F-076-01: Defend borrows `cargo` on combat units).
        public static string PanelLine1(MatchUnit u) => u.kind.ToUpperInvariant();
        // AI-186b: "Lv N - XP x/y" for an own hero (y is the next level's threshold, the cap at the top level).
        public static string HeroLine(MatchState s, MatchUnit u)
        {
            if (u == null || u.team != 0 || !FirstMatchRaces.IsHero(u.kind)) return "";
            int xp = FirstMatchHeroes.Xp(s, u.team, u.kind), lv = FirstMatchHeroes.Level(xp), next = xp;
            while (next < FirstMatchHeroes.MaxXp && FirstMatchHeroes.Level(next) == lv) next++;
            return "Lv " + lv + " - XP " + xp + "/" + next;
        }

        // AI-189: the hero ability button. WAR CRY for the Vanguard, ARROW STORM for the Pathfinder; seconds left while on cooldown.
        public static string AbilityId(string kind) => FirstMatchRaces.RoleOf(kind) == Role.Vanguard ? WarCry : ArrowStorm;
        public static string AbilityLabel(MatchState s, string id)
        {
            int left = FirstMatchHeroes.CooldownLeft(s, FirstMatchRaces.PlayerTeam), secs = (left + 19) / 20;
            string head = id == WarCry ? "WAR CRY" : "ARROW\nSTORM";
            if (left > 0) return (id == WarCry ? "WAR CRY" : "ARROW") + "\n" + secs + "s";
            return id == WarCry && FirstMatchHeroes.WarCryActive(s, FirstMatchRaces.PlayerTeam) ? "WAR CRY\nACTIVE" : head;
        }
        // AI-161d: the Foundry's Fortress Engineering button: price while startable, percent while running, DONE once researched.
        public static string FortressLabel(MatchState s, int building)
        {
            var r = FirstMatchProgression.Research(s, FirstMatchRaces.PlayerTeam, FirstMatchProgression.Fortress, building);
            return r.Running ? "FORTRESS\n" + (r.Total - r.Left) * 100 / Math.Max(1, r.Total) + "%" : r.Next == 0 ? "FORTRESS\nDONE" : "FORTRESS\n" + r.Gold + "g " + r.Stone + "s";
        }
        // One tap starts it at the selected Foundry; "" on success, else the refusal text (state unchanged).
        public static string StartFortress(MatchState s, int building) => FirstMatchProgression.StartResearch(s, FirstMatchRaces.PlayerTeam, building, FirstMatchProgression.Fortress, out _);

        // AI-161c: a later-race unit name over nine letters: two words on two lines (SKELETON / WARRIOR), one long word hyphenated (NECRO- / MANCER).
        public static string ShortTrain(string name)
        {
            var w = name.Split(' ');
            if (w.Length == 2 && w[0].Length <= 9 && w[1].Length <= 9) return w[0] + "\n" + w[1];
            if (w.Length == 1 && name.Length > 9) return name.Substring(0, name.Length - 6) + "-\n" + name.Substring(name.Length - 6);
            return "TRAIN\n" + w[w.Length - 1];
        }

        // AI-161c: one cast for one caster; a refusal names its reason (Raise the Fallen without a corpse). AI-161b's selection button calls it.
        public static string CastUnitAbility(MatchState s, int casterId)
        {
            var text = FirstMatchAbilities.TryCast(s, FirstMatchRaces.PlayerTeam, casterId, out var reason);
            return AbilityText(text, reason);
        }
        public static string AbilityText(string text, string reason)
        {
            var detail = FirstMatchCorpses.Notice(reason); if (detail.Length == 0) detail = FirstMatchAbilities.Notice(reason); // AI-161d: Mend, Grave Chill
            return text.Length > 0 && detail.Length > 0 ? detail : text;
        }

        // One tap casts at the hero's own cell; "" on success, else the refusal text.
        public static string CastAbility(MatchState s, int heroId)
        {
            var h = FirstMatchSimulation.Find(s, heroId); if (h == null) return "Select your hero first.";
            return FirstMatchHeroes.TryCast(s, FirstMatchRaces.PlayerTeam, heroId, h.x, h.y, out _);
        }

        // ---- AI-161b: the unit-ability button (Phaser 'unit-ability', main.ts:1126; FirstMatchAbilities) ----
        // Shown when the army selection holds an own live unit with a registered ability (heroes keep the hero button). The slot id is the ability
        // name in capitals ("STEADY AIM"). One tap casts for one unit, as Phaser's order has one caster: the first selected unit of that ability that
        // is ready (lowest id), else the refusal. The label shows the name, "ACTIVE" while a window is open and none is ready, or the seconds left.
        public static string UnitAbilityId(string kind) { var a = FirstMatchAbilities.Of(kind); return a == null ? "" : a.Name.ToUpperInvariant(); }
        // AI-485b: the selection's abilities in the card's order. 0 is the hero's, else a soldier's, else a support unit's. 1 is a different one,
        // a support unit's before a soldier's: the hero is first in a starting army and must not hide MEND or RAISE THE FALLEN.
        public static string AbilityIdAt(MatchState s, IEnumerable<int> selection, int place)
        {
            var ids = Ids(s, selection, TypeArmy); string first = "", second = ""; int best = int.MaxValue, next = int.MaxValue;
            foreach (var uid in ids)
            {
                var u = FirstMatchSimulation.Find(s, uid); if (!FirstMatchAbilities.Has(u.kind)) continue; // AI-161d: a later race's hero too (Human / Orc heroes register none)
                int rank = FirstMatchRaces.IsHero(u.kind) ? 0 : FirstMatchRaces.RoleOf(u.kind) == Role.Support ? 2 : 1;
                if (rank < best) { best = rank; first = UnitAbilityId(u.kind); }
            }
            if (place == 0) return first;
            foreach (var uid in ids)
            {
                var u = FirstMatchSimulation.Find(s, uid); if (!FirstMatchAbilities.Has(u.kind) || UnitAbilityId(u.kind) == first) continue;
                int rank = FirstMatchRaces.RoleOf(u.kind) == Role.Support ? 0 : FirstMatchRaces.IsHero(u.kind) ? 1 : 2;
                if (rank < next) { next = rank; second = UnitAbilityId(u.kind); }
            }
            return second;
        }
        static List<MatchUnit> AbilityUnits(MatchState s, IEnumerable<int> selection, string id)
        {
            var list = new List<MatchUnit>(); if (id == null) id = AbilityIdAt(s, selection, 0);
            foreach (var uid in Ids(s, selection, TypeArmy))
            {
                var u = FirstMatchSimulation.Find(s, uid);
                if (FirstMatchAbilities.Has(u.kind) && UnitAbilityId(u.kind) == id) list.Add(u);
            }
            return list;
        }
        // The unit a tap casts for: the first ready one, else the first (its refusal names the cooldown); null when the selection has none.
        public static MatchUnit AbilityCaster(MatchState s, IEnumerable<int> selection, string id = null)
        {
            var list = AbilityUnits(s, selection, id); if (list.Count == 0) return null;
            foreach (var u in list) if (FirstMatchAbilities.CooldownLeft(s, u) == 0) return u;
            return list[0];
        }
        public static string UnitAbilityLabel(MatchState s, IEnumerable<int> selection, string id = null)
        {
            var list = AbilityUnits(s, selection, id); if (list.Count == 0) return "";
            var words = new List<string>(); foreach (var w in FirstMatchAbilities.Of(list[0].kind).Name.ToUpperInvariant().Split(' ')) if (w != "THE") words.Add(w); // AI-161c: RAISE / FALLEN
            int left = int.MaxValue; bool active = false;
            foreach (var u in list) { left = Math.Min(left, FirstMatchAbilities.CooldownLeft(s, u)); active |= FirstMatchAbilities.IsActive(s, u); }
            if (left == 0) return words.Count > 1 ? words[0] + "\n" + words[words.Count - 1] : words[0];
            return words[0] + "\n" + (active ? "ACTIVE" : (left + 19) / 20 + "s");
        }
        // 0 = a selected caster is ready, 1 = a window is open, 2 = all cooling down (the Runtime's button tier).
        public static int UnitAbilityState(MatchState s, IEnumerable<int> selection, string id = null)
        {
            var list = AbilityUnits(s, selection, id); bool active = false;
            foreach (var u in list) { if (FirstMatchAbilities.CooldownLeft(s, u) == 0) return 0; active |= FirstMatchAbilities.IsActive(s, u); }
            return active ? 1 : 2;
        }
        // One tap: "" on success, else the refusal text (state unchanged).
        public static string CastUnitAbility(MatchState s, IEnumerable<int> selection, string id = null)
        {
            var u = AbilityCaster(s, selection, id); if (u == null) return "Select a unit with an ability first.";
            return CastUnitAbility(s, u.id);
        }

        // AI-189: "DMG n" and "ARM n" from the live Simulation numbers (kind row + attack research + hero level + tower level; armor research + fort level).
        // Target-dependent bonuses (siege, Deadeye, War Cry, Iron Will) are left out. "" for a unit or building with no attack.
        public static int Damage(MatchState s, MatchUnit u)
        {
            if (FirstMatchRaces.IsHeadquarters(u.kind)) return FirstMatchRaces.HallShotPower;
            int d = FirstMatchRaces.Of(u.kind).Damage; if (d <= 0) return 0;
            int b = FirstMatchProgression.AttackBonus(s, u.team, u.kind) + FirstMatchHeroes.DamageBonus(s, u.team, u.kind);
            if (FirstMatchRaces.RoleOf(u.kind) == Role.Tower) b += FirstMatchWalls.TowerDamageBonus(s, u.id);
            return Math.Max(1, d + b);
        }
        public static int Armor(MatchState s, MatchUnit u) => FirstMatchCombat.Armor(u.kind) + FirstMatchProgression.ArmorBonus(s, u.team, u.kind) + FirstMatchWalls.ArmorBonus(s, u);
        public static string StatsLine(MatchState s, MatchUnit u)
        {
            var r = FirstMatchRaces.Of(u.kind);
            if (r.Role == Role.Headquarters) return "Fires at nearby enemies";
            if (r.Damage <= 0 && !(r.IsUnit && Armor(s, u) > 0)) return "";
            return (r.Damage > 0 ? "DMG " + Damage(s, u) : "") + (r.IsUnit ? (r.Damage > 0 ? " - " : "") + "ARM " + Armor(s, u) : ""); // AI-191: its own line under HP (AI-483: the Ogre's second hit is the unit line below it)
        }

        public static string PanelHealth(MatchUnit u, int maxHp) =>
            (u.team != 0 ? "ENEMY  " : "") + "HP " + Math.Max(0, u.hp) + " / " + maxHp;
        public static string WorkerCargo(MatchUnit u) =>
            u.team == 0 && FirstMatchSimulation.IsWorker(u) && u.cargo > 0 ? "CARRY " + u.cargo : "";
        public static string PanelLine2(MatchUnit u, int maxHp)
        {
            string cargo = WorkerCargo(u);
            return PanelHealth(u, maxHp) + (cargo.Length > 0 ? "  " + cargo : "");
        }

        // HUD max HP by kind, from the race table (AI-093 step 4, F-093-02): a structure's full HP (Hunting Grounds 490),
        // a unit's MaxHp, 96 for an unknown kind.
        public static int MaxHp(MatchUnit u) => FirstMatchRaces.SpawnHp(u.kind);
    }
}

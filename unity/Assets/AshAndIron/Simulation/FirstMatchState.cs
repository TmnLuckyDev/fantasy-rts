using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-093 step 0 (AI-086 step 0): the saved match state, moved unchanged from Runtime/FirstMatchRuntime.cs so Simulation cards
    // can add fields without touching the Runtime file. Same namespace, fields, initializers and attributes: JsonUtility output is identical.
    [Serializable]
    public sealed class MatchUnit
    {
        public int id, team, hp, x, y, targetX, targetY, cargo, cargoType, work, cooldown, movement, queued, resource;
        public int hero; // AI-186: a Hall queue's hero slot, (kind code << 6) | (slot + 1); 0 = none (old saves load as 0)
        public string kind, order;
        public bool selected;
        public int ambushRevealedUntil; // AI-261: zero on older saves; otherwise the tick when ambush becomes available again
        public bool ambushWalking; // AI-261: simulation movement for Advance and Raid, independent of the presentation's walking flag
        public int fightTarget, fightHome, fightUntil; // AI-320: auto-fight overlay on an Idle or Guard unit and on a Gather worker: target id, leash home (y * stride + x + 1) and expiry tick; zero (older saves) = none. AI-454: fightHome without a target is the chase anchor of an attack-move or a walk home
        // A headquarters uses fightUntil as its next defense shot tick, separately from its production cooldown.
        public int seen; // AI-517: on a structure, the fogged seats that have had it in sight (bit 1 << team); zero on older saves
        [NonSerialized] public bool walking;
        [NonSerialized] public int retaliationTarget;
        // Presentation read by AI-179. Encoded deposit cell for the current harvest tick, or zero.
        [NonSerialized] public int harvestSite;
    }

    [Serializable]
    public sealed class MatchState
    {
        public int revision = 1, tick, nextId = 12;
        [NonSerialized] public bool fixtureNoArrowGuard; // AI-341: fixture-only A/B switch for the arrow guard; never saved, hashed or set by the game
        [NonSerialized] internal List<(MatchUnit attacker, MatchUnit target, int damage)> strikeBatch; // AI-425: empty at tick boundaries
        [NonSerialized] internal List<(MatchUnit unit, Cell next, int stride, bool route)> combatMoves;
        [NonSerialized] internal Dictionary<Cell, MatchUnit> combatClaims;
        [NonSerialized] internal List<MatchUnit> stepUnits;
        [NonSerialized] internal List<MatchMissile> dueMissiles;
        [NonSerialized] internal FirstMatchSimulation.RouteBlocker routeBlocker;
        public int[] bank = {45,55,20,75,55,20};
        public int[] used = {5,4};
        public int[] reserved = {0,0};
        public int[] humanVisibility = new int[FirstMatchVisibility.CellCount]; // AI-093 (D2): the seat-0 (player) fog, whatever the player's race; the key name stays
        public string outcome = "", outcomeReason = "";
        [System.NonSerialized] public int surrendered; // AI-270: bit per seat that gave up this tick; the step turns it into the outcome. Not saved: online only, and saves stay as before
        public List<MatchUnit> units = new List<MatchUnit>();
        public List<MatchUnit> buildings = new List<MatchUnit>();
        [NonSerialized] public List<int> rememberedWalls; // AI-555: sorted (cell * 2 + observing seat), saved by MatchSaveStore
        public MatchStats stats = new MatchStats(); // AI-080: optional, versioned (FirstMatchStats.Ensure)
        public MatchSeats seats = new MatchSeats(); // AI-093: optional, versioned (FirstMatchRaces.Ensure)
        public MatchSettings settings = new MatchSettings(); // AI-105: optional, versioned (FirstMatchSettings.Ensure)
        public MatchMissiles missiles = new MatchMissiles(); // AI-091: optional, versioned (FirstMatchMissiles.Ensure)
        public MatchProgression progression = new MatchProgression(); // AI-130: optional, versioned (FirstMatchProgression.Ensure)
        public MatchDeposits deposits = new MatchDeposits(); // AI-118: optional, versioned (FirstMatchDeposits.Ensure); stock taken per deposit
        public MatchFortify fort = new MatchFortify(); // AI-123: optional, versioned (FirstMatchWalls.Ensure); wall and tower levels above 1 and running upgrade jobs
        public MatchBuildQueue buildQueue = new MatchBuildQueue(); // AI-170a: optional, versioned (FirstMatchBuildQueue.Ensure); version 0 = no queues
        public List<int> keep = new List<int>(); // AI-502: keep training (FirstMatchKeepTraining); empty = never used, also in older saves
        public MatchRally rally = new MatchRally(); // AI-122: optional, versioned (FirstMatchRally); producer rally cells, version 0 until first used
        [NonSerialized] public MatchArmyRally armyRally = new MatchArmyRally(); // AI-420: the player's army rally; only the HUD reads it. Not a rule field: MatchSaveStore writes it beside the state
        [NonSerialized] public MatchArmyGroups armyGroups = new MatchArmyGroups();
        public MatchHeroes heroes = new MatchHeroes(); // AI-186: optional, versioned (FirstMatchHeroes); XP per hero kind, version 0 until a hero fights
        public MatchFerry ferry = new MatchFerry(); // AI-163c: optional, versioned (FirstMatchFerry); embarked units, version 0 until first used
        public MatchAbilities abilities = new MatchAbilities(); // AI-161p: optional, versioned (FirstMatchAbilities); unit ability timers, version 0 until a unit ability is cast
        [NonSerialized] public MatchKits kits = new MatchKits(); // AI-301c: hero loadouts, version 0 without one. MatchSaveStore writes it beside the state
        [NonSerialized] public int campaignKeepsakes; // mission-start snapshot, saved beside the mission
        [NonSerialized] public MatchMission mission = new MatchMission(); // AI-522: campaign mission, version 0 without one. MatchSaveStore writes it beside the state
        public MatchCorpses corpses = new MatchCorpses(); // AI-161c: optional, versioned (FirstMatchCorpses); corpses and summoned skeletons, version 0 until an Undead match drops a corpse
        public MatchComputerMemory computerMemory = new MatchComputerMemory(); // AI-353b: optional, versioned (FirstMatchComputerMemory); version 0 = empty. Declared before twoSeats so twoSeats stays the last member
        public MatchTwoSeats twoSeats = new MatchTwoSeats(); // AI-222 (Q-P5): optional, versioned (FirstMatchTwoSeats); version 0 = the computer plays seat 1
    }
}

using System.Collections.Generic;

namespace AshAndIron.Game.View
{
    // AI-249: the read-only picture of a match that the presentation (camera, selection, HUD, FX) reads. One implementation reads the C# oracle (MatchState),
    // one reads a Quantum Frame. Plain data and plain C# only: this folder is compiled by the main project, by QuantumSim and by the OracleRunner, never copied.
    // Cells are the logical grid cells of the rules; Fx and Fy are the same position in cell units after the adapter's own smoothing (presentation only, never
    // fed back into the rules). Units are the non-structure actors, buildings are the structures including the headquarters; both are ascending by id.
    public enum ViewOutcome { None = 0, Victory = 1, Defeat = 2, Draw = 3 } // the seat 0 view, as the oracle's outcome text

    public struct ViewUnit
    {
        public int Id, Seat, X, Y, Hp, Cargo, CargoType, Cooldown, Work;
        public int Resource, Site; // AI-327: a gatherer's resource (0 gold, 1 wood, 2 stone) and the deposit cell it works as Key + 1 (0 = none/unknown), for facing and the gather clip
        public float Fx, Fy;
        public string Kind, Order; // the oracle's kind text and order label
        public int AbilityReadyAt, AbilityActiveUntil;
        public bool ClassicHeroAbility;
        public IReadOnlyList<ViewUnit> FerryPassengers;
        public int AmbushRevealedUntil, TargetX, TargetY; // AI-251: what the concealment rule reads, so a view-fed state hides an ambusher exactly as the rules do
        public bool AmbushWalking;
        public int BuildQueueActive;
        public IReadOnlyList<int> BuildQueueWaiting; // ordered foundation IDs after the active site
    }

    public struct ViewBuilding
    {
        public int Id, Seat, X, Y, Hp, Work;
        public int QueuedGold, QueuedWood; // AI-304: cost of the units in this producer's queue, for a view-fed state without queues (Quantum); 0 from the oracle
        public string Kind, Order; // Order "Building" is a foundation under construction
        public System.Collections.Generic.IReadOnlyList<string> TrainingKinds; // AI-303: the local seat's queue in order, head first; null for others and from the oracle
        public int TrainingWork, TrainingTotal; // progress of the head
        // AI-424, Quantum only: a tower's shot and a producer's training progress, a wall or tower upgrade, and the local seat's own rally cell.
        public int Cooldown, Level, UpgradeLeft, UpgradeTotal, RallyX, RallyY;
        public bool HasRally;
    }

    // AI-424: the match data the presentation draws that is neither a unit nor a building. Read from the same frame as the units; the oracle presentation
    // reads its own MatchState, so only a view-fed backend implements IMatchBlocksView.
    public struct ViewShot { public int Attacker, Seat, Target, Arrives; public string Kind; } // an arrow, stone or bolt in flight
    public struct ViewSummon { public int Unit, Until; }
    public struct ViewCorpse { public int Id, X, Y, ExpiresAt; }
    public struct ViewResearchJob { public int Building, Line, Left, Total; }

    public sealed class ViewBlocks
    {
        public const int Lines = 7; // research lines per seat in Research: the six of FirstMatchProgression.LineIds, then Fortress Engineering
        public readonly System.Collections.Generic.List<ViewShot> Shots = new System.Collections.Generic.List<ViewShot>();
        public readonly List<ViewSummon> Summons = new List<ViewSummon>();
        public readonly System.Collections.Generic.List<ViewCorpse> Corpses = new System.Collections.Generic.List<ViewCorpse>();
        public readonly System.Collections.Generic.List<ViewResearchJob> Jobs = new System.Collections.Generic.List<ViewResearchJob>();
        public readonly System.Collections.Generic.List<int> TakenKeys = new System.Collections.Generic.List<int>(), Taken = new System.Collections.Generic.List<int>(); // stock taken per deposit
        public int FallenHeroes; // bit per seat and hero role, in HeroXp order
        public readonly int[] Research = new int[2 * Lines], HeroXp = new int[4]; // [seat * Lines + line], [seat * 2 + hero]
        public const int KitSlots = 3; // AI-301i: hero kits, as the rules' MatchKits: [seat] and [seat * KitSlots + slot]; all zero without one
        public readonly int[] KitHero = new int[2], KitLearned = new int[2], KitSkill = new int[2 * KitSlots], KitReady = new int[2 * KitSlots],
            KitUntil = new int[2 * KitSlots], KitData = new int[2 * KitSlots], KitBurn = new int[8];

        public readonly System.Collections.Generic.List<int> Keep = new System.Collections.Generic.List<int>(); // AI-502: seat * 100 + role, in turn order

        public void Clear()
        {
            Keep.Clear(); Shots.Clear(); Corpses.Clear(); Summons.Clear(); Jobs.Clear(); TakenKeys.Clear(); Taken.Clear();
            FallenHeroes = 0;
            System.Array.Clear(Research, 0, Research.Length); System.Array.Clear(HeroXp, 0, HeroXp.Length);
            foreach (var a in new[] { KitHero, KitLearned, KitSkill, KitReady, KitUntil, KitData, KitBurn }) System.Array.Clear(a, 0, a.Length);
        }
    }

    public interface IMatchBlocksView
    {
        ViewBlocks Blocks { get; }
    }

    // Cumulative counters for one seat. The final army still comes from the living roster.
    public struct ViewMatchStats
    {
        public int Gold, Wood, Stone, UnitsTrained, TroopsTrained, BuildingsBuilt, BuildingsRazed, EnemiesKilled, UnitsLost, BuildingsLost;
    }

    public interface IMatchStatsView
    {
        ViewMatchStats Stats(int seat);
    }

    // FX events of one tick advance, derived from two consecutive snapshots by MatchEventDeriver (the same rule for both adapters).
    //   Shot: Id attacker, X Y its cell.   Hit: Id target, Amount hp lost.   Death: Id, Label kind, Amount 1 for a structure.   ConstructionDone: Id, Label kind.
    //   OrderRejected (Quantum only: the oracle keeps no rejection record): Seat, Id first offending id, Amount order kind, Label reason.
    public enum ViewEventKind { Shot = 0, Hit = 1, Death = 2, ConstructionDone = 3, OrderRejected = 4 }

    public struct ViewEvent
    {
        public ViewEventKind Kind;
        public int Tick, Id, Seat, X, Y, Amount;
        public string Label;
    }

    // Optional read-only Hall state for the existing upgrade and recruitment command card.
    public struct ViewHall
    {
        public bool Enabled;
        public int Level, Left, Total;
    }

    public interface IMatchHallView
    {
        ViewHall Hall(int seat);
    }

    public interface IMatchView
    {
        int Tick { get; }
        ViewOutcome Outcome { get; }
        string OutcomeReason { get; }
        int Bank(int seat, int resource); // resource 0 gold, 1 wood, 2 stone
        int Used(int seat);
        int Reserved(int seat);
        int UnitCount { get; }
        ViewUnit Unit(int index);
        int BuildingCount { get; }
        ViewBuilding Building(int index);
        // Events of the latest tick advance; valid until the next Refresh or Update.
        IReadOnlyList<ViewEvent> Events { get; }
        // AI-250a: can this rule set apply the order? kind = MatchCommandKind / SimKind value, extra = the order or building text of the MatchOrder. The command card greys
        // what is false (the oracle answers true for everything); a true answer is not a promise, the rule can still reject on the verdict (ViewEventKind.OrderRejected).
        bool Supports(int orderKind, string extra = "");
        // AI-250a/AI-251: the local seat's fog as the oracle's humanVisibility grid (index y * width + x; 0 unexplored, 1 explored, 2 visible), or null before the first frame. The array may be reused between ticks.
        int[] Visibility { get; }
        // AI-250a: true when Fx and Fy are already smoothed between ticks by the adapter (Quantum); false when they equal the cell and the presentation smooths (oracle).
        bool SmoothedPositions { get; }
    }
}

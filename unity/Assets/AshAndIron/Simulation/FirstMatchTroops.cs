using System;

namespace AshAndIron.Game.Rules
{
    // AI-081: the second troop line. Pikeman (Barracks) and Archer (Archery Range), Phaser shared/units.ts (human polearm
    // and ranged), shared/economy.ts:23,93,94 and server/match.ts:1237 (train) and 1903 (fight). Integer, fixed-tick.
    // Production state reuses existing MatchUnit fields, so MatchState gains no field and old saves load unchanged:
    // a producer's `queued` and `cooldown` work as before, and on a Barracks bit i of `resource` marks queue slot i
    // (0 = head) as a Pikeman. A save without the bits (every save before AI-081) is an all-Footman queue, as it was.
    public static class FirstMatchTroops
    {
        public const string Pikeman = "Pikeman", Archer = "Archer", Range = "Archery Range";
        public const int PikemanGold = 105, PikemanTicks = 120, PikemanHp = 120, PikemanSight = 5;
        // AI-099: Town Hall Peasant (economy.ts:91 worker 60 gold, 95 ticks, 1 population; units.ts:25 worker 55 HP).
        public const string Peasant = "Peasant", Hall = "Town Hall";
        public const int PeasantGold = 60, PeasantTicks = 95, PeasantHp = 55;
        public const int ArcherGold = 90, ArcherTicks = 120, ArcherHp = 66, ArcherSight = 6;
        public const int RangeWood = 100, RangeStone = 40, RangeBuildTicks = 155, RangeHp = 490, RangeFoundationHp = 98, RangeSight = 4;
        // Unity cap so the Pikeman bits fit one int (Phaser has no cap; population stops a queue long before this).
        public const int QueueLimit = 30;

        public const string TrainEnded = "match_ended", TrainProducer = "no_producer", TrainUnfinished = "unfinished",
            TrainWrongProducer = "wrong_producer", TrainGold = "need_gold", TrainPopulation = "population", TrainQueueFull = "queue_full",
            TrainEmpty = "empty_queue";

        public static bool IsRanged(string kind) => kind == Archer;

        public static int GoldCost(string kind) => kind == Pikeman ? PikemanGold : kind == Archer ? ArcherGold :
            kind == Peasant ? PeasantGold : kind == "Footman" || kind == "Grunt" ? FirstMatchEconomy.FootmanGoldCost : kind == FirstMatchScout.Kind ? FirstMatchScout.GoldCost : 0;

        public static int TrainTicks(string kind) => kind == Pikeman ? PikemanTicks : kind == Archer ? ArcherTicks : kind == Peasant ? PeasantTicks : kind == FirstMatchScout.Kind ? FirstMatchScout.TrainTicks : FirstMatchSimulation.ProductionTicks;

        public static int MaxHp(string kind) => kind == Pikeman ? PikemanHp : kind == Archer ? ArcherHp : kind == Peasant ? PeasantHp : kind == FirstMatchScout.Kind ? FirstMatchScout.Hp : kind == "Grunt" ? 94 : 96;

        // Building rules by kind (AI-009 for Barracks and Farm, Phaser economy.ts:23 and units.ts for the Range). The Range
        // foundation starts at 20% HP rounded up (AI-009); Barracks and Farm keep the 110 the slice has always used.
        public static int BuildTicks(string kind) => kind == "Farm" ? FirstMatchEconomy.FarmBuildTicks : kind == Range ? RangeBuildTicks : FirstMatchEconomy.BarracksBuildTicks;
        public static int BuildMaxHp(string kind) => kind == "Farm" ? 310 : kind == Range ? RangeHp : FirstMatchEconomy.BarracksMaxHitPoints;
        public static int FoundationHp(string kind) => kind == Range ? RangeFoundationHp : FirstMatchEconomy.BarracksInitialHitPoints;
        public static int BuildWood(string kind) => kind == "Farm" ? FirstMatchEconomy.FarmWoodCost : kind == Range ? RangeWood : FirstMatchEconomy.BarracksWoodCost;
        public static int BuildStone(string kind) => kind == "Farm" ? FirstMatchEconomy.FarmStoneCost : kind == Range ? RangeStone : FirstMatchEconomy.BarracksStoneCost;

        // What a producer trains (Phaser economy.ts:101 production): Barracks Footman and Pikeman, Archery Range Archer,
        // War Barracks Grunt (the Orc Cleaver is not part of AI-081).
        // AI-099: the Town Hall (a unit, not a building) trains Peasant and Scout (economy.ts:102).
        public static bool Trains(MatchUnit producer, string kind) =>
            producer.kind == Hall ? kind == Peasant || kind == FirstMatchScout.Kind : producer.kind == "Barracks" ? kind == "Footman" || kind == Pikeman : producer.kind == Range ? kind == Archer : producer.kind == "War Barracks" && kind == "Grunt";

        // The kind in queue slot `index` (0 = head) of a producer.
        public static string KindAt(MatchUnit producer, int index)
        {
            if (producer.kind == Range) return Archer;
            // AI-099: on the Town Hall bit i of `resource` marks slot i as a Peasant; a clear bit is a Scout, which is exactly
            // what every pre-AI-099 Hall queue holds.
            if (producer.kind == Hall) return index >= 0 && index < QueueLimit && ((producer.resource >> index) & 1) == 1 ? Peasant : FirstMatchScout.Kind;
            if (index >= 0 && index < QueueLimit && ((producer.resource >> index) & 1) == 1) return Pikeman;
            return producer.team == 0 ? "Footman" : "Grunt";
        }

        public static string HeadKind(MatchUnit producer) => KindAt(producer, 0);

        // Called by ProductionTick after the head spawns: the next slot becomes the head.
        internal static void PopHead(MatchUnit producer) => producer.resource = (producer.resource >> 1) & ((1 << QueueLimit) - 1);

        // F-081-02: clears every bit at or beyond `queued`, so a slot freed by a cancel that does not know the bits (the
        // legacy Runtime flat-75 path) can never turn a later Footman into a Pikeman. Run each step and on every queue change.
        public static void MaskQueue(MatchUnit producer)
        {
            int n = Math.Max(0, producer.queued);
            producer.resource &= n >= QueueLimit ? (1 << QueueLimit) - 1 : (1 << n) - 1;
        }

        static void SetSlot(MatchUnit producer, int index, bool marked)
        {
            if (index < 0 || index >= QueueLimit) return;
            if (marked) producer.resource |= 1 << index; else producer.resource &= ~(1 << index);
        }

        // Appends `kind` to a producer's queue slot bits (mask first, then mark). Shared with FirstMatchScout.Train.
        internal static void Append(MatchUnit producer, string kind)
        {
            MaskQueue(producer); SetSlot(producer, producer.queued, kind == (producer.kind == Hall ? Peasant : Pikeman)); producer.queued++;
        }

        // A Barracks, Range or War Barracks from `buildings`, or the Town Hall unit.
        static MatchUnit Producer(MatchState s, int team, int id) =>
            s.buildings.Find(b => b.id == id && b.team == team && b.hp > 0) ?? s.units.Find(u => u.id == id && u.team == team && u.hp > 0 && u.kind == Hall);

        // Queues one unit of `kind` at the owned producer `producerId`. Spends gold and reserves one population at once
        // (AI-009 recruit). Returns "" or the notice; `reason` is a stable code. A rejection leaves the state unchanged.
        public static string Train(MatchState s, int team, int producerId, string kind, out string reason)
        {
            reason = "";
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) reason = TrainEnded;
            else
            {
                var p = Producer(s, team, producerId);
                int gold = GoldCost(kind);
                if (p == null) reason = TrainProducer;
                else if (!Trains(p, kind)) reason = TrainWrongProducer;
                else if (p.kind != Hall && p.order != "Ready") reason = TrainUnfinished;
                else if (p.queued >= QueueLimit) reason = TrainQueueFull;
                else if (s.bank[team * 3] < gold) reason = TrainGold;
                else if (s.used[team] + s.reserved[team] + 1 > FirstMatchSimulation.PopulationLimit(s, team)) reason = TrainPopulation;
                else
                {
                    s.bank[team * 3] -= gold; s.reserved[team]++;
                    Append(p, kind);
                    return "";
                }
            }
            return TrainNotice(reason, kind);
        }

        // Cancels the newest queued unit at the producer and refunds its full gold and reservation (AI-009 cancel last).
        public static string CancelNewest(MatchState s, int team, int producerId, out string reason)
        {
            reason = "";
            var p = Producer(s, team, producerId);
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) reason = TrainEnded;
            else if (p == null) reason = TrainProducer;
            else
            {
                int last = p.queued - 1; string kind = KindAt(p, last);
                if (FirstMatchRecruitment.TryCancelNewest(ref p.queued, ref p.cooldown, ref s.bank[team * 3], ref s.reserved[team], GoldCost(kind)))
                { MaskQueue(p); return ""; }
                reason = TrainEmpty;
            }
            return TrainNotice(reason, "");
        }

        public static string TrainNotice(string reason, string kind) => reason switch
        {
            TrainEnded => "Match ended. Tap NEW to start another match.",
            TrainProducer => "Select one of your production buildings.",
            TrainUnfinished => "Finish building it first.",
            TrainWrongProducer => kind == Archer ? "Archers train at an Archery Range." : kind == Pikeman || kind == "Footman" ? kind + "s train at a Barracks." : kind == Peasant ? "Peasants train at the Town Hall." : "That building cannot train it.",
            TrainGold => GoldCost(kind) + " gold required.",
            TrainPopulation => "Free population required. Build a Farm.",
            TrainQueueFull => "The queue is full.",
            TrainEmpty => "Nothing queued to cancel.",
            _ => ""
        };
    }
}

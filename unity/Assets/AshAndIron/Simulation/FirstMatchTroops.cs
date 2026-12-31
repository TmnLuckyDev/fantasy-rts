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
        public const string Pikeman = FirstMatchRaces.Pikeman, Archer = FirstMatchRaces.Archer, Range = FirstMatchRaces.ArcheryRange;
        public const int PikemanGold = 105, PikemanTicks = 120, PikemanHp = 120, PikemanSight = 5;
        // AI-099: Town Hall Peasant (economy.ts:91 worker 60 gold, 95 ticks, 1 population; units.ts:25 worker 55 HP).
        public const string Peasant = FirstMatchRaces.Peasant, Hall = FirstMatchRaces.TownHall;
        public const int PeasantGold = 60, PeasantTicks = 95, PeasantHp = 55;
        // AI-320 (user 2026-12-22): every race worker can fight. Phaser worker damage is 0; Unity uses 5 (a third of the Footman 15) on the Footman 12-tick strike cooldown, melee reach 24 (range 1 cell).
        public const int WorkerDamage = 5, WorkerRange = 24;
        public const int ArcherGold = 90, ArcherTicks = 120, ArcherHp = 66, ArcherSight = 6;
        public const int RangeWood = 100, RangeStone = 40, RangeBuildTicks = 155, RangeHp = 490, RangeFoundationHp = 98, RangeSight = 4;
        // Unity cap so the Pikeman bits fit one int (Phaser has no cap; population stops a queue long before this).
        public const int QueueLimit = 30;

        public const string TrainEnded = "match_ended", TrainProducer = "no_producer", TrainUnfinished = "unfinished",
            TrainWrongProducer = "wrong_producer", TrainGold = "need_gold", TrainPopulation = "population", TrainQueueFull = "queue_full",
            TrainEmpty = "empty_queue", TrainWood = "need_wood", TrainHeroLimit = "hero_limit", TrainTier = "hall_tier";

        // AI-093: every per-kind value below is a FirstMatchRaces row lookup (Ranged role: Archer and Spearman).
        public static bool IsRanged(string kind) { var r = FirstMatchRaces.RoleOf(kind); return r == Role.Ranged || r == Role.Siege || r == Role.Pathfinder || r == Role.Marksman || r == Role.Warship; } // AI-172: the Siege Engine fires projectiles

        public static int GoldCost(string kind) => FirstMatchRaces.GoldCost(kind);

        // AI-141: wood a unit costs (the Siege Engine 95; every earlier unit 0) and the population it takes (the Siege Engine 2, economy.ts:87).
        public static int UnitWood(string kind) { var r = FirstMatchRaces.Of(kind); return r.IsUnit ? r.Wood : 0; }
        public static int Pop(string kind) => FirstMatchRaces.RoleOf(kind) == Role.Siege || FirstMatchRaces.RoleOf(kind) == Role.Heavy || FirstMatchRaces.RoleOf(kind) == Role.Warship ? 2 : 1; // AI-141: Siege Engine, Knight, Ogre; AI-163a: Warship (economy.ts:89)

        // AI-186 (match.ts:1177): one active or queued hero per team.
        public static bool HasHero(MatchState s, int team)
        {
            if (FirstMatchHeroes.LivingHero(s, team) != null) return true;
            return s.units.Exists(u => u.team == team && u.hp > 0 && FirstMatchRaces.IsHeadquarters(u.kind) && HeroSlot(u) > 0 && HeroSlot(u) <= u.queued);
        }

        // Population reserved by everything queued at a producer.
        public static int ReservedBy(MatchState s, MatchUnit producer)
        {
            if (producer.queued <= 0) return 0;
            if (FirstMatchRaces.RoleOf(producer.kind) != Role.Port) return producer.queued * Pop(KindAt(s, producer, 0));
            int sum = 0; for (int i = 0; i < producer.queued; i++) sum += Pop(KindAt(s, producer, i)); return sum; // AI-163a: a Port queue mixes 1- and 2-population ships
        }

        public static int TrainTicks(string kind) => FirstMatchRaces.TrainTicks(kind);

        public static int MaxHp(string kind) => FirstMatchRaces.MaxHp(kind);

        // Building rules by kind (AI-009 for Barracks and Farm, Phaser economy.ts:23 and units.ts for the Range). The Range
        // foundation starts at 20% HP rounded up (AI-009); Barracks and Farm keep the 110 the slice has always used.
        public static int BuildTicks(string kind) => FirstMatchRaces.BuildTicks(kind);
        public static int BuildMaxHp(string kind) => FirstMatchRaces.BuildMaxHp(kind);
        public static int FoundationHp(string kind) => FirstMatchRaces.FoundationHp(kind);
        public static int BuildWood(string kind) => FirstMatchRaces.BuildWood(kind);
        public static int BuildStone(string kind) => FirstMatchRaces.BuildStone(kind);

        // What a producer trains (Phaser economy.ts:101 production), by role and named by the producer team's race (AI-093):
        // Barracks role Blade and Polearm (Footman, Pikeman / Grunt, Cleaver), Range role Ranged (Archer / Spearman).
        // AI-099: the Headquarters (a unit, not a building) trains Worker and Scout (economy.ts:102).
        public static bool Trains(MatchUnit producer, string kind) => Trains(null, producer, kind);

        public static bool Trains(MatchState s, MatchUnit producer, string kind)
        {
            var role = FirstMatchRaces.RoleOf(kind);
            return role != null && FirstMatchRaces.Of(kind).Producer != null && FirstMatchRaces.Of(kind).Producer == FirstMatchRaces.RoleOf(producer.kind) && // AI-161p: a row without a producer (Support for Human / Orc) is never trained
                kind == FirstMatchRaces.Trained(s, producer.team, role.Value);
        }

        // The kind in queue slot `index` (0 = head) of a producer.
        public static string KindAt(MatchUnit producer, int index) => KindAt(null, producer, index);

        public static string KindAt(MatchState s, MatchUnit producer, int index)
        {
            var role = FirstMatchRaces.RoleOf(producer.kind);
            bool marked = index >= 0 && index < QueueLimit && ((producer.resource >> index) & 1) == 1;
            if (role == Role.Range) return FirstMatchRaces.Trained(s, producer.team, marked ? Role.Marksman : Role.Ranged); // AI-183: a marked Range slot is the Marksman
            if (role == Role.Port) return FirstMatchRaces.Trained(s, producer.team, marked ? Role.Warship : Role.Transport); // AI-163a: a marked slot is the Warship, a clear one the Transport
            if (role != Role.Headquarters && SupportMarked(producer, index)) return FirstMatchRaces.Trained(s, producer.team, Role.Support); // AI-161b: a third kind (the Elf Druid at the Dawn Sanctuary)
            if (role == Role.Elite) return FirstMatchRaces.Trained(s, producer.team, marked ? Role.Heavy : Role.Siege); // AI-141: a marked slot is the Knight / Ogre, a clear one the Siege Engine
            // AI-099: on the Headquarters bit i of `resource` marks slot i as a Worker; a clear bit is a Scout, which is exactly
            // what every pre-AI-099 Hall queue holds.
            if (role == Role.Headquarters)
            {
                if (HeroSlot(producer) == index + 1) return FirstMatchRaces.Trained(s, producer.team, producer.hero >> 6 == 2 ? Role.Pathfinder : Role.Vanguard); // AI-186
                return FirstMatchRaces.Trained(s, producer.team, marked ? Role.Worker : Role.Scout);
            }
            if (role == Role.Smithy) return FirstMatchRaces.Trained(s, producer.team, Role.Support); // AI-161c: the Dark Sanctum trains the Necromancer
            // AI-161c: on a Barracks bit i of `cargo` marks slot i as the Ranged (the Undead Crypt's Bone Archer); always clear for Human and Orc.
            if (role == Role.Barracks && index >= 0 && index < QueueLimit && ((producer.cargo >> index) & 1) == 1) return FirstMatchRaces.Trained(s, producer.team, Role.Ranged);
            // AI-081: on a Barracks a marked slot is the Polearm, a clear one the Blade.
            return FirstMatchRaces.Trained(s, producer.team, marked ? Role.Polearm : Role.Blade);
        }

        public static string HeadKind(MatchUnit producer) => KindAt(null, producer, 0);
        public static string HeadKind(MatchState s, MatchUnit producer) => KindAt(s, producer, 0);

        // Called by ProductionTick after the head spawns: the next slot becomes the head.
        internal static void PopHead(MatchUnit producer)
        {
            producer.resource = (producer.resource >> 1) & ((1 << QueueLimit) - 1);
            if (FirstMatchRaces.RoleOf(producer.kind) == Role.Barracks) producer.cargo = (producer.cargo >> 1) & ((1 << QueueLimit) - 1); // AI-161c
            if (!FirstMatchRaces.IsHeadquarters(producer.kind)) { producer.hero = (producer.hero >> 1) & ((1 << QueueLimit) - 1); return; } // AI-161b: the Support bits move up with the queue
            int slot = HeroSlot(producer); if (slot > 0) producer.hero = slot == 1 ? 0 : (producer.hero & ~63) | (slot - 1); // AI-186: the hero slot moves up, and clears when the hero spawns
        }

        // AI-186: the Hall queue slot (1-based) holding a hero, or 0. One hero at a time, so one field is enough.
        public static int HeroSlot(MatchUnit producer) => FirstMatchRaces.IsHeadquarters(producer.kind) ? producer.hero & 63 : 0; // AI-161b: elsewhere `hero` holds the Support slot bits

        // AI-161b: on a producer other than the Hall, bit i of `hero` marks queue slot i as the race's Support kind (the Elf Druid at the Dawn Sanctuary),
        // a third kind beside the two the `resource` bit tells apart. Every pre-AI-161b building has hero 0, so old saves read unchanged.
        static bool SupportMarked(MatchUnit producer, int index) => index >= 0 && index < QueueLimit && ((producer.hero >> index) & 1) == 1;

        // F-081-02: clears every bit at or beyond `queued`, so a slot freed by a cancel that does not know the bits (the
        // legacy Runtime flat-75 path) can never turn a later Footman into a Pikeman. Run each step and on every queue change.
        public static void MaskQueue(MatchUnit producer)
        {
            int n = Math.Max(0, producer.queued);
            producer.resource &= n >= QueueLimit ? (1 << QueueLimit) - 1 : (1 << n) - 1;
            if (FirstMatchRaces.RoleOf(producer.kind) == Role.Barracks) producer.cargo &= n >= QueueLimit ? (1 << QueueLimit) - 1 : (1 << n) - 1; // AI-161c: the Ranged bits
            if (!FirstMatchRaces.IsHeadquarters(producer.kind)) producer.hero &= n >= QueueLimit ? (1 << QueueLimit) - 1 : (1 << n) - 1; // AI-161b: the Support bits
            else if (HeroSlot(producer) > n) producer.hero = 0; // AI-186
        }

        static void SetSlot(MatchUnit producer, int index, bool marked)
        {
            if (index < 0 || index >= QueueLimit) return;
            if (marked) producer.resource |= 1 << index; else producer.resource &= ~(1 << index);
        }

        // Appends `kind` to a producer's queue slot bits (mask first, then mark). Shared with FirstMatchScout.Train.
        internal static void Append(MatchUnit producer, string kind)
        {
            // AI-093: the marked role is Worker on a Headquarters, Polearm elsewhere.
            MaskQueue(producer); if (FirstMatchRaces.IsHero(kind)) producer.hero = (FirstMatchRaces.RoleOf(kind) == Role.Pathfinder ? 2 : 1) << 6 | (producer.queued + 1); // AI-186
            SetSlot(producer, producer.queued, FirstMatchRaces.RoleOf(kind) == (FirstMatchRaces.IsHeadquarters(producer.kind) ? Role.Worker : FirstMatchRaces.RoleOf(producer.kind) == Role.Elite ? Role.Heavy : FirstMatchRaces.RoleOf(producer.kind) == Role.Range ? Role.Marksman : FirstMatchRaces.RoleOf(producer.kind) == Role.Port ? Role.Warship : Role.Polearm));
            if (FirstMatchRaces.RoleOf(producer.kind) == Role.Barracks && producer.queued >= 0 && producer.queued < QueueLimit) { if (FirstMatchRaces.RoleOf(kind) == Role.Ranged) producer.cargo |= 1 << producer.queued; else producer.cargo &= ~(1 << producer.queued); } // AI-161c
            if (!FirstMatchRaces.IsHeadquarters(producer.kind) && FirstMatchRaces.RoleOf(kind) == Role.Support && producer.queued >= 0 && producer.queued < QueueLimit) producer.hero |= 1 << producer.queued; // AI-161b
            producer.queued++;
        }

        // A Barracks, Range or War Barracks from `buildings`, or the Headquarters unit (Town Hall or Great Hall).
        static MatchUnit Producer(MatchState s, int team, int id) =>
            s.buildings.Find(b => b.id == id && b.team == team && b.hp > 0) ?? s.units.Find(u => u.id == id && u.team == team && u.hp > 0 && FirstMatchRaces.IsHeadquarters(u.kind));

        public static bool HeroTierReached(MatchState s, int team, string kind) =>
            FirstMatchProgression.HallLevel(s, team) >= FirstMatchProgression.MaxHallLevel ||
            FirstMatchMissions.HeroReturns(s, team, kind) || FirstMatchHeroes.Fallen(s, team, kind);

        // Queues one unit of `kind` at the owned producer `producerId`. Spends gold and reserves one population at once
        // (AI-009 recruit). Returns "" or the notice; `reason` is a stable code. A rejection leaves the state unchanged.
        public static string Train(MatchState s, int team, int producerId, string kind, out string reason)
        {
            reason = TrainingBlock(s, team, producerId, kind);
            if (reason.Length > 0) return TrainNotice(reason, kind, FirstMatchRaces.RaceOf(s, team));
            s.bank[team * 3] -= GoldCost(kind);
            s.bank[team * 3 + 1] -= UnitWood(kind);
            s.reserved[team] += Pop(kind);
            Append(Producer(s, team, producerId), kind);
            return "";
        }

        public static string TrainingBlock(MatchState s, int team, int producerId, string kind)
        {
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) return TrainEnded;
            var p = Producer(s, team, producerId);
            if (p == null) return TrainProducer;
            if (!Trains(s, p, kind)) return TrainWrongProducer;
            if (!FirstMatchMissions.TrainOpen(s, team, kind)) return FirstMatchMissions.Locked;
            if (!FirstMatchRaces.IsHeadquarters(p.kind) && p.order != "Ready") return TrainUnfinished;
            if (p.queued >= QueueLimit) return TrainQueueFull;
            if (FirstMatchRaces.IsHero(kind))
            {
                if (!HeroTierReached(s, team, kind)) return TrainTier;
                if (HasHero(s, team)) return TrainHeroLimit;
            }
            if (s.bank[team * 3] < GoldCost(kind)) return TrainGold;
            if (s.bank[team * 3 + 1] < UnitWood(kind)) return TrainWood;
            if (s.used[team] + s.reserved[team] + Pop(kind) > FirstMatchSimulation.PopulationLimit(s, team)) return TrainPopulation;
            return "";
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
                int last = p.queued - 1; string kind = KindAt(s, p, last);
                if (FirstMatchRecruitment.TryCancelNewest(ref p.queued, ref p.cooldown, ref s.bank[team * 3], ref s.reserved[team], GoldCost(kind), Pop(kind), ref s.bank[team * 3 + 1], UnitWood(kind)))
                { MaskQueue(p); FirstMatchKeepTraining.Cancelled(s, team, kind); return ""; }
                reason = TrainEmpty;
            }
            return TrainNotice(reason, "");
        }

        public static string TrainNotice(string reason, string kind) => TrainNotice(reason, kind, null);

        // `race` is the acting team's race (null: the kind's own race, else Human). F-093-03: the wrong-producer sentence
        // names the kind's producer in that race ("Grunts train at a War Barracks.", "Spearmen train at the Hunting Grounds.").
        public static string TrainNotice(string reason, string kind, string race) => reason switch
        {
            FirstMatchMissions.Locked => FirstMatchMissions.LockedNotice,
            TrainEnded => "Match ended. Tap NEW to start another match.",
            TrainProducer => "Select one of your production buildings.",
            TrainUnfinished => "Finish building it first.",
            TrainWrongProducer => WrongProducerNotice(kind, race),
            TrainGold => GoldCost(kind) + " gold required.",
            TrainPopulation => "Free population required. Build a " + FirstMatchRaces.Kind(race ?? FirstMatchRaces.OwnerRace(kind) ?? FirstMatchRaces.Human, Role.Farm) + ".", // F-093-07
            TrainWood => UnitWood(kind) + " wood required.",
            TrainHeroLimit => "You can only have one active or queued hero.",
            TrainTier => "Upgrade your Town Hall to level 3 to recruit a hero.",
            TrainQueueFull => "The queue is full.",
            TrainEmpty => "Nothing queued to cancel.",
            _ => ""
        };

        static string WrongProducerNotice(string kind, string race)
        {
            var row = FirstMatchRaces.Of(kind); string owner = FirstMatchRaces.OwnerRace(kind);
            race = race ?? owner ?? FirstMatchRaces.Human;
            // An unknown kind, or another race's kind (a Human seat asking for a Grunt), has no producer on this side.
            if (row.Role == null || row.Producer == null || (owner != null && owner != race)) return "That building cannot train it.";
            string producer = FirstMatchRaces.Kind(race, row.Producer.Value);
            if (FirstMatchRaces.IsHero(kind)) return kind + " trains at the " + producer + "."; // AI-186
            return Plural(kind) + " train at " + Article(producer) + producer + ".";
        }

        static string Plural(string kind) => kind.EndsWith("man") ? kind.Substring(0, kind.Length - 3) + "men" : kind + "s";

        // Halls and the Hunting Grounds are unique sites ("the"); the rest take "a" / "an".
        static string Article(string producer)
        {
            var role = FirstMatchRaces.RoleOf(producer);
            if (role == Role.Headquarters || producer.EndsWith("s") && role != Role.Barracks) return "the ";
            return "AEIOU".IndexOf(producer[0]) >= 0 ? "an " : "a ";
        }
    }
}

// AI-249 (Q-23, Q-24): a Quantum Frame behind IMatchView. Update(predicted, verified, alpha) reads the PREDICTED frame for what the player sees now (units, buildings,
// bank, population, outcome) and the VERIFIED frame for FX events, so an event is never shown and then taken back by a rollback. The rules store whole cells only;
// Fx and Fy move from the cell of the previous tick to the cell of this tick by `alpha` (the view runs one tick behind the sim, a unit that jumped more than one
// cell, a new unit or a rolled-back tick is not smoothed). The frame is re-read only when its tick number or its instance changed (unless forceRead), so a render
// frame costs one lerp per unit that is read. Presentation only: nothing here writes to a frame.
namespace AshAndIron.QuantumSim.View
{
    using System.Collections.Generic;
    using AshAndIron.Game.View;
    using Quantum;

    public sealed unsafe class QuantumMatchView : IMatchView, IMatchHallView, IMatchBlocksView, IMatchStatsView
    {
        readonly ViewSnapshot cur = new ViewSnapshot(), prev = new ViewSnapshot(), verifiedSnap = new ViewSnapshot();
        readonly MatchEventDeriver deriver = new MatchEventDeriver();
        readonly List<ViewEvent> events = new List<ViewEvent>();
        readonly ViewMatchStats[] stats = new ViewMatchStats[2];
        int[] prevIndex = new int[256];
        float alpha;
        int lastTick = int.MinValue, lastVerifiedTick = int.MinValue;
        Frame lastFrame;

        // Quantum.Game with a running session: predicted and verified frames and the engine's interpolation factor.
        public int LocalSeat; // AI-303, AI-251: the local player: the only seat whose queue contents and fog grid are projected
        int[] fog; // AI-251: the local seat's grid, reused while the map size holds; null before the first frame
        public void Update(QuantumGame game) { var f = game.Frames; Update(f.Predicted, f.Verified, game.InterpolationFactor); }

        public void Update(Frame predicted, Frame verified, float interpolation, bool forceRead = false)
        {
            alpha = interpolation < 0f ? 0f : interpolation > 1f ? 1f : interpolation;
            events.Clear();
            if (predicted != null && (forceRead || !ReferenceEquals(predicted, lastFrame) || predicted.Number != lastNumber || predicted.Global->Tick != lastTick)) ReadPredicted(predicted);
            // AI-270: the match result comes from the verified frame, so a predicted end (a surrender the server never got) is never shown.
            var end = verified ?? predicted;
            if (end != null) { outcome = (ViewOutcome)end.Global->WOutcome; outcomeReason = WorldSim.OutcomeReason(end); }
            ResultTick = verified == null ? 0 : verified.Global->WOutcomeTick;
            var totals = outcome != ViewOutcome.None ? end : predicted ?? verified;
            if (totals != null)
                for (int seat = 0; seat < stats.Length; seat++) stats[seat] = ReadStats(totals, seat);
            if (verified == null) return;
            if (ReferenceEquals(verified, predicted) && predicted != null) { Observe(cur); return; }
            if (verified.Number == lastVerifiedTick && !forceRead) return;
            Read(verified, verifiedSnap); Observe(verifiedSnap);
        }

        int lastNumber = int.MinValue;
        public int ResultTick { get; private set; }

        void Observe(ViewSnapshot snap)
        {
            if (snap.Tick == lastVerifiedTick) return;
            lastVerifiedTick = snap.Tick;
            deriver.Observe(snap, events);
            for (int i = 0; i < events.Count; i++) if (events[i].Kind == ViewEventKind.OrderRejected) { var e = events[i]; e.Label = ReasonName(snap.RejectCode); events[i] = e; }
        }

        void ReadPredicted(Frame f)
        {
            lastFrame = f; lastNumber = f.Number;
            int tick = f.Global->Tick; bool next = lastTick != int.MinValue && tick == lastTick + 1, same = tick == lastTick;
            if (next) prev.CopyFrom(cur); // the last tick becomes the smoothing baseline; the same tick again (rollback) keeps it
            lastTick = tick; Read(f, cur, LocalSeat);
            WorldFog.CopyTo(f, LocalSeat, ref fog);
            if (!next && !same) prev.CopyFrom(cur); // first read, a jump or a rollback to another tick: no smoothing
            MapPrevious();
        }

        // prevIndex[i] = index in prev of the unit cur.Units[i], or -1 (both ascending by id).
        void MapPrevious()
        {
            if (prevIndex.Length < cur.UnitCount) prevIndex = new int[cur.Units.Length];
            int j = 0;
            for (int i = 0; i < cur.UnitCount; i++)
            {
                int id = cur.Units[i].Id;
                while (j < prev.UnitCount && prev.Units[j].Id < id) j++;
                prevIndex[i] = j < prev.UnitCount && prev.Units[j].Id == id ? j : -1;
            }
        }

        // Reads a frame into a snapshot. Waiting-site IDs are copied for builders with queued work.
        public static void Read(Frame f, ViewSnapshot s, int trainingSeat = 0)
        {
            WorldUnit** ptrs = stackalloc WorldUnit*[WorldSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[WorldSim.MaxActors];
            var a = new WorldSim.Actors { A = ptrs, E = ents }; WorldSim.Collect(f, &a);
            var g = f.Global; s.Clear(); s.Tick = g->Tick; s.Outcome = (ViewOutcome)g->WOutcome; s.OutcomeReason = WorldSim.OutcomeReason(f);
            for (int i = 0; i < 6; i++) s.Bank[i] = g->Bank[i];
            for (int i = 0; i < 2; i++)
            {
                s.Used[i] = g->WUsed[i];
                s.Reserved[i] = g->WReserved[i];
                s.Halls[i] = new ViewHall
                {
                    Enabled = g->WProgression != 0, Level = WorldProgression.HallLevel(f, i),
                    Left = g->WHallLeft[i], Total = g->WHallTotal[i]
                };
            }
            s.RejectHash = g->RejectHash; s.RejectSeat = g->RejectSeat; s.RejectKind = g->RejectKind; s.RejectId = g->RejectId; s.RejectCode = g->RejectReason;
            var passengers = ReadPassengers(f);
            for (int i = 0; i < a.N; i++)
            {
                var u = a.A[i]; if (u->Hp <= 0) continue;
                if (WorldRules.IsStructure(u->Role))
                    {
                    var building = new ViewBuilding { Id = u->Id, Seat = u->Team, Kind = WorldSim.KindOf(f, u), X = u->X, Y = u->Y, Hp = u->Hp, Order = WorldSim.OrderName(u->Order), Work = u->Work, Cooldown = u->Cooldown };
                    building.Level = u->FortificationLevelOffset + 1;
                    if (u->FortificationUpgradeLeft > 0) { building.UpgradeLeft = u->FortificationUpgradeLeft; building.UpgradeTotal = 75 + (building.Level + 1) * 35; } // StructureRules.Start
                    if (u->Team == trainingSeat && BuildRules.State(f, &a, u->Id) is var own && own != null && own->HasRally != 0) { building.HasRally = true; building.RallyX = own->RallyX; building.RallyY = own->RallyY; }
                    var queued = u->Queued > 0 ? BuildRules.State(f, &a, u->Id) : null; // AI-304: what ALL IDLE TO WORK counts as queued training cost
                    for (int q = 0; queued != null && q < u->Queued; q++)
                    {
                        var row = WorldRules.Row(g->WRace[u->Team], BuildRules.QueuedRole(queued, q));
                        building.QueuedGold += row.Gold; building.QueuedWood += row.Wood;
                    }
                    if (queued != null && u->Team == trainingSeat) // AI-303: own queue only, read-only
                    {
                        var kinds = new string[u->Queued];
                        for (int q = 0; q < kinds.Length; q++) kinds[q] = WorldRules.Kind(g->WRace[u->Team], BuildRules.QueuedRole(queued, q));
                        building.TrainingKinds = kinds; building.TrainingWork = u->Cooldown;
                        building.TrainingTotal = WorldRules.Row(g->WRace[u->Team], BuildRules.QueuedRole(queued, 0)).Ticks;
                    }
                    s.Add(building);
                }
                else
                {
                    var unit = new ViewUnit
                    {
                        Id = u->Id, Seat = u->Team, Kind = WorldSim.KindOf(f, u), X = u->X, Y = u->Y, Fx = u->X, Fy = u->Y,
                        Hp = u->Hp, Order = WorldSim.OrderName(u->Order), Cargo = u->Cargo, CargoType = u->CargoType,
                        Cooldown = u->Cooldown, Work = u->Work, Resource = u->Resource, Site = WorldSim.GatherSite(f, &a, u),
                        AmbushRevealedUntil = u->AmbushRevealedUntil, AmbushWalking = u->AmbushWalking != 0, TargetX = u->TargetX, TargetY = u->TargetY
                    };
                    WorldSim.ReadAbilityTimes(f, u, out unit.AbilityReadyAt, out unit.AbilityActiveUntil, out unit.ClassicHeroAbility);
                    if (passengers != null && passengers.TryGetValue(u->Id, out var aboard)) unit.FerryPassengers = aboard;
                    var queue = u->Order == WorldSim.Build ? BuildRules.State(f, &a, u->Id) : null;
                    if (queue != null && queue->ActiveSite != 0)
                    {
                        unit.BuildQueueActive = queue->ActiveSite;
                        if (queue->WaitingSites > 0)
                        {
                            var waiting = new int[queue->WaitingSites];
                            for (int j = 0; j < waiting.Length; j++) waiting[j] = queue->Sites[j];
                            unit.BuildQueueWaiting = waiting;
                        }
                    }
                    s.Add(unit);
                }
            }
            s.Sort();
            ReadBlocks(f, s.Blocks);
        }

        // AI-424: the arrows in flight and the other lists the presentation draws. Read-only; fog is applied where they are drawn.
        static void ReadBlocks(Frame f, ViewBlocks b)
        {
            var g = f.Global;
            if (f.TryResolveList(g->WMissiles, out var missiles))
                for (int i = 0; i < missiles.Count; i++) { var m = missiles[i]; b.Shots.Add(new ViewShot { Attacker = m.Attacker, Seat = m.Team, Target = m.Target, Arrives = m.Arrives, Kind = WorldRules.Kind(g->WRace[m.Team], m.Role) }); }
            if (f.TryResolveList(g->WCorpses, out var corpses))
                for (int i = 0; i < corpses.Count; i++) { var c = corpses[i]; b.Corpses.Add(new ViewCorpse { Id = c.Id, X = c.X, Y = c.Y, ExpiresAt = c.ExpiresAt }); }
            if (f.TryResolveList(g->WSummons, out var summons))
                for (int i = 0; i < summons.Count; i++) { var m = summons[i]; b.Summons.Add(new ViewSummon { Unit = m.Unit, Until = m.Until }); }
            if (f.TryResolveList(g->WResearchJobs, out var jobs))
                for (int i = 0; i < jobs.Count; i++) { var j = jobs[i]; b.Jobs.Add(new ViewResearchJob { Building = j.Building, Line = j.Line, Left = j.Left, Total = j.Total }); }
            if (f.TryResolveDictionary(g->WTaken, out var taken))
                foreach (var kv in taken) { b.TakenKeys.Add(kv.Key); b.Taken.Add(kv.Value); }
            for (int i = 0; i < b.Research.Length; i++) b.Research[i] = g->WResearchLevel[i];
            for (int i = 0; i < 4; i++)
            {
                b.HeroXp[i] = WorldSim.HeroXpAt(f, i);
                if (WorldSim.HeroFellAt(f, i)) b.FallenHeroes |= 1 << i;
            }
            for (int i = 0; i < 2 * BuildRules.KeepSlots; i++) if (g->WKeep[i] != 0) b.Keep.Add(i / BuildRules.KeepSlots * 100 + g->WKeep[i] - 1); // AI-502
            WorldSim.ReadKits(f, b.KitHero, b.KitLearned, b.KitSkill, b.KitReady, b.KitUntil, b.KitData, b.KitBurn); // AI-301i
        }

        static ViewMatchStats ReadStats(Frame f, int seat)
        {
            var g = f.Global;
            return new ViewMatchStats
            {
                Gold = g->WGathered[seat * 3], Wood = g->WGathered[seat * 3 + 1], Stone = g->WGathered[seat * 3 + 2],
                UnitsTrained = g->WUnitsTrained[seat], TroopsTrained = g->WTroopsTrained[seat],
                BuildingsBuilt = g->WBuildingsBuilt[seat], BuildingsRazed = g->WBuildingsRazed[seat],
                EnemiesKilled = g->WEnemiesKilled[seat], UnitsLost = g->WUnitsLost[seat], BuildingsLost = g->WBuildingsLost[seat]
            };
        }

        static Dictionary<int, List<ViewUnit>> ReadPassengers(Frame f)
        {
            Dictionary<int, List<ViewUnit>> byShip = null;
            var actors = f.Filter<WorldUnit>();
            while (actors.NextUnsafe(out _, out var unit))
            {
                int ship = unit->FerryShip;
                if (ship == 0) continue;
                if (byShip == null) byShip = new Dictionary<int, List<ViewUnit>>();
                if (!byShip.TryGetValue(ship, out var passengers)) byShip.Add(ship, passengers = new List<ViewUnit>());
                passengers.Add(new ViewUnit
                {
                    Id = unit->Id, Seat = unit->Team, Kind = WorldSim.KindOf(f, unit), X = unit->X, Y = unit->Y,
                    Hp = unit->FerryHp, Order = WorldSim.OrderName(unit->Order)
                });
            }
            return byShip;
        }

        static readonly string[] Reasons = { SimCommands.Foreign, SimCommands.NotYet, SimCommands.BadSeat, SimCommands.BadKind, SimCommands.NoId, SimCommands.TooMany, SimCommands.BadCommand, "match_ended", "no_unit", "no_room", "blocked_destination", "no_headquarters", "actor",
            "queue_too_many", "team", "unknown_kind", "tier", "worker", "outside_map", "unexplored", "terrain", "coast", "too_close", "unit_in_way", "blocked_site", "need_wood", "need_stone", "unreachable", "world_full",
            "not_worker", "no_foundation", "complete", "has_builder", "queue_site_queued", "hall_tier", "hero_limit", "not_hero", "hero_dead", "not_own_unit", "unit_dead", "no_ability", "out_of_range", "ability_cooldown",
            "no_wounded", "no_target", "no_corpse", "summon_limit", "population", "not_transport", "transport_full", "no_landing", "no_cargo",
            "no_producer", "wrong_producer", "unfinished", "queue_full", "need_gold", "empty_queue" };
        public static string ReasonName(int code) { foreach (var r in Reasons) if (SimCommands.Code(r) == code) return r; return "r" + code.ToString("x8"); }

        public int Tick => cur.Tick;
        public ViewOutcome Outcome => outcome;
        public string OutcomeReason => outcomeReason;
        ViewOutcome outcome; string outcomeReason = "";
        public int Bank(int seat, int resource) => cur.Bank[seat * 3 + resource];
        public int Used(int seat) => cur.Used[seat];
        public int Reserved(int seat) => cur.Reserved[seat];
        public ViewHall Hall(int seat) => cur.Halls[seat];
        public ViewBlocks Blocks => cur.Blocks;
        public ViewMatchStats Stats(int seat) => (uint)seat < stats.Length ? stats[seat] : default;
        public int UnitCount => cur.UnitCount;
        public int BuildingCount => cur.BuildingCount;
        public ViewBuilding Building(int index) => cur.Buildings[index];
        public IReadOnlyList<ViewEvent> Events => events;
        public bool Supports(int orderKind, string extra = "") => QuantumCapabilities.Supports(orderKind, extra);
        public int[] Visibility => fog; // AI-251: the local seat's fog of the predicted frame (hiding is presentation only: every client holds the full frame)
        public bool SmoothedPositions => true;

        public ViewUnit Unit(int index)
        {
            var u = cur.Units[index]; int p = index < prevIndex.Length ? prevIndex[index] : -1;
            if (p < 0 || p >= prev.UnitCount) return u;
            var o = prev.Units[p]; int dx = u.X - o.X, dy = u.Y - o.Y;
            if (dx > 1 || dx < -1 || dy > 1 || dy < -1) return u;
            u.Fx = o.X + dx * alpha; u.Fy = o.Y + dy * alpha;
            return u;
        }
    }
}

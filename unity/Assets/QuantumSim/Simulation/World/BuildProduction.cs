namespace Quantum
{
    using System;
    using static Quantum.WorldRules;

    public static unsafe partial class BuildRules
    {
        const int TrainLimit = 30;

        static WorldUnit* Hall(WorldSim.Actors* a, int team)
        {
            for (int i = 0; i < a->N; i++)
                if (Owned(a->A[i], team) && a->A[i]->Role == Headquarters) return a->A[i];
            return null;
        }

        static WorldUnit* Producer(WorldSim.Actors* a, int team, int id)
        {
            var u = WorldSim.Find(a, id);
            return Owned(u, team) && IsStructure(u->Role) ? u : null;
        }

        public static WorldBuildState* State(Frame f, WorldSim.Actors* a, int id, bool create = false)
        {
            int low = 0, high = a->N - 1;
            while (low <= high)
            {
                int mid = (low + high) >> 1;
                int other = a->A[mid]->Id;
                if (other < id) low = mid + 1;
                else if (other > id) high = mid - 1;
                else
                {
                    var e = a->E[mid];
                    if (f.Unsafe.TryGetPointer<WorldBuildState>(e, out var state)) return state;
                    if (!create) return null;
                    f.Add<WorldBuildState>(e);
                    return f.Unsafe.GetPointer<WorldBuildState>(e);
                }
            }
            return null;
        }

        public static string Train(Frame f, WorldSim.Actors* a, int team, int id, string kind)
        {
            var p = Producer(a, team, id);
            if (p == null) return "no_producer";
            int role = RoleOf(f, team, kind);
            if (role < 0 || Row(Race(f, team), role).Producer != p->Role) return "wrong_producer";
            if (p->Role != Headquarters && p->Order != WorldSim.Ready) return "unfinished";
            if (p->Queued >= TrainLimit) return "queue_full";
            if (IsHero(role))
            {
                if (!WorldProgression.HeroTierReached(f, team) && !WorldSim.FallenHero(f, team, role)) return "hall_tier";
                if (WorldSim.HasLivingHero(f, a, team)) return "hero_limit";
                for (int n = 0; n < a->N; n++)
                {
                    var hall = a->A[n];
                    if (!Owned(hall, team) || hall->Role != Headquarters || hall->Queued == 0) continue;
                    var state = State(f, a, hall->Id);
                    for (int i = 0; i < hall->Queued; i++)
                        if (IsHero(QueuedRole(state, i))) return "hero_limit";
                }
            }

            var row = Row(Race(f, team), role);
            int bank = team * 3;
            if (f.Global->Bank[bank + Gold] < row.Gold) return "need_gold";
            if (f.Global->Bank[bank + Wood] < row.Wood) return "need_wood";
            if (f.Global->WUsed[team] + f.Global->WReserved[team] + row.Population > WorldSim.PopulationLimit(f, a, team))
                return "population";
            Enqueue(f, a, p, role, row.Gold, row.Wood, row.Population);
            return "";
        }

        public static string ScoutTrain(Frame f, WorldSim.Actors* a, int team)
        {
            const int cost = 85; // FirstMatchScout.Train takes a fixed price for all races.
            var hall = Hall(a, team);
            if (hall == null) return "no_producer";
            if (f.Global->Bank[team * 3 + Gold] < cost) return "need_gold";
            if (f.Global->WUsed[team] + f.Global->WReserved[team] + 1 > WorldSim.PopulationLimit(f, a, team))
                return "population";
            Enqueue(f, a, hall, Scout, cost, 0, 1);
            return "";
        }

        static void Enqueue(Frame f, WorldSim.Actors* a, WorldUnit* producer, int role, int gold, int wood, int population)
        {
            var state = State(f, a, producer->Id, true);
            if (producer->Queued < TrainLimit) state->TrainRoles[producer->Queued] = role;
            producer->Queued++;
            int bank = producer->Team * 3;
            f.Global->Bank[bank + Gold] -= gold;
            f.Global->Bank[bank + Wood] -= wood;
            f.Global->WReserved[producer->Team] += population;
        }

        // The legacy ScoutTrain command can exceed 30 slots. Its overflow always contains Scouts.
        public static int QueuedRole(WorldBuildState* state, int index) => index < TrainLimit ? state->TrainRoles[index] : Scout;

        public static string CancelNewest(Frame f, WorldSim.Actors* a, int team, int id, bool hallOnly)
        {
            var p = hallOnly ? Hall(a, team) : Producer(a, team, id);
            if (p == null) return "no_producer";
            if (p->Queued <= 0) return "empty_queue";
            var state = State(f, a, p->Id);
            int index = p->Queued - 1;
            int newest = QueuedRole(state, index);
            var row = Row(Race(f, team), newest);
            if (f.Global->WReserved[team] < row.Population) return "empty_queue";
            f.Global->WReserved[team] -= row.Population;
            f.Global->Bank[team * 3 + Gold] += row.Gold;
            f.Global->Bank[team * 3 + Wood] += row.Wood;
            if (index < TrainLimit) state->TrainRoles[index] = 0;
            p->Queued--;
            if (p->Queued == 0) p->Cooldown = 0;
            KeepCancelled(f, team, newest); // AI-502
            return "";
        }

        public static string Demolish(Frame f, WorldSim.Actors* a, int team, int id)
        {
            var u = Producer(a, team, id);
            if (u == null) return "not_demolishable";
            if (u->Role == Headquarters) return "demolish_hall";
            if (u->Order == WorldSim.Building) return "demolish_foundation";
            DropReservations(f, a, u);
            u->Hp = 0;
            return "";
        }

        public static void DropReservations(Frame f, WorldSim.Actors* a, WorldUnit* producer)
        {
            if (producer->Order != WorldSim.Ready || producer->Queued <= 0) return;
            var state = State(f, a, producer->Id);
            int team = producer->Team, total = 0;
            for (int i = 0; i < producer->Queued; i++)
                total += Row(Race(f, team), QueuedRole(state, i)).Population;
            f.Global->WReserved[team] = Math.Max(0, f.Global->WReserved[team] - total);
            producer->Queued = 0;
        }

        public static string Dismiss(Frame f, WorldSim.Actors* a, int team, int[] ids)
        {
            for (int i = 0; i < ids.Length; i++)
            {
                var u = WorldSim.Find(a, ids[i]);
                if (!Owned(u, team) || (u->Role != Worker && u->Role != Scout)) return "not_dismissable";
                for (int j = 0; j < i; j++) if (ids[j] == ids[i]) return "not_dismissable";
            }
            foreach (int id in ids)
            {
                var u = WorldSim.Find(a, id);
                f.Global->WUsed[team] = Math.Max(0, f.Global->WUsed[team] - Row(Race(f, team), u->Role).Population);
                u->Hp = 0;
            }
            return "";
        }

        public static string Rally(Frame f, WorldSim.Actors* a, int team, int id, int x, int y, bool clear)
        {
            var p = Producer(a, team, id);
            if (p == null) return "rally_not_producer";
            if (p->Role != Headquarters && (p->Order != WorldSim.Ready ||
                (p->Role != Barracks && p->Role != WorldRules.Range && p->Role != Elite && p->Role != Port)))
                return "rally_not_producer";
            var nav = WorldSim.Nav(f);
            if (!clear && !(p->Role == Port ? nav.Map.IsWater(x, y) : nav.Passable(x, y) || WorldSim.ResourceAt(f, p->Team, x, y, out _) >= 0)) return "rally_blocked"; // AI-369: a resource cell is a gather rally
            var state = State(f, a, id, !clear);
            if (state != null)
            {
                state->HasRally = clear ? 0 : 1;
                state->RallyX = clear ? 0 : x;
                state->RallyY = clear ? 0 : y;
            }
            return "";
        }

        public static void Produce(Frame f, WorldSim.Actors* a)
        {
            // The Oracle processes completed buildings before Halls. New spawns occupy space for later producers.
            int existing = a->N;
            for (int i = 0; i < existing; i++)
            {
                var p = a->A[i];
                if (p->Hp > 0 && p->Order == WorldSim.Ready && p->Queued > 0) ProduceOne(f, a, p);
            }
            for (int i = 0; i < existing; i++)
            {
                var p = a->A[i];
                if (p->Hp > 0 && p->Role == Headquarters && p->Queued > 0) ProduceOne(f, a, p);
            }
        }

        static void ProduceOne(Frame f, WorldSim.Actors* a, WorldUnit* p)
        {
            var state = State(f, a, p->Id);
            int role = QueuedRole(state, 0), team = p->Team;
            var row = Row(Race(f, team), role);
            if (p->Cooldown < row.Ticks) p->Cooldown++;
            if (p->Cooldown < row.Ticks || f.Global->WUsed[team] + row.Population > WorldSim.PopulationLimit(f, a, team) ||
                a->N == WorldSim.MaxActors || !SpawnCell(f, p, role, out int x, out int y)) return;

            var trained = AddActor(f, a, team, role, x, y);
            f.Global->WUnitsTrained[team]++;
            if (role != Worker) f.Global->WTroopsTrained[team]++;
            WorldSim.NoteProductionSpawn(trained);
            // AI-497: a player's soldier takes a cell of its own near the point; the computer's army is as it was
            bool soldier = trained->Role != Worker && trained->Role != Scout && trained->Role != WorldRules.Transport && trained->Role != WorldRules.Warship, move = false;
            int rx = 0, ry = 0;
            if (state->HasRally != 0)
            {
                // AI-369: a worker rallied on a resource gathers it; a deposit cell cannot be walked to, so any other unit stays where it spawned
                if (!WorldSim.GatherRally(f, trained, state->RallyX, state->RallyY) && (WorldSim.Nav(f).Passable(state->RallyX, state->RallyY) || WorldSim.ResourceAt(f, trained->Team, state->RallyX, state->RallyY, out _) < 0))
                {
                    move = true; rx = state->RallyX; ry = state->RallyY;
                }
            }
            else if (p->Role != Port && soldier) move = WorldSim.DefaultRally(f, p, out rx, out ry); // AI-378: no rally: walk to the default rally in front of the door
            if (move)
            {
                // AI-510: nowhere free: it stays by the door
                if (!soldier || !WorldFog.Human(f, trained->Team) || WorldSim.Muster(f, a, trained, state->HasRally != 0, ref rx, ref ry))
                {
                    trained->Order = WorldSim.Move;
                    trained->TargetX = rx;
                    trained->TargetY = ry;
                }
            }
            p->Cooldown = 0;
            p->Queued--;
            int held = Math.Min(TrainLimit - 1, p->Queued);
            for (int i = 0; i < held; i++) state->TrainRoles[i] = state->TrainRoles[i + 1];
            state->TrainRoles[held] = p->Queued >= TrainLimit ? Scout : 0;
            f.Global->WUsed[team] += row.Population;
            f.Global->WReserved[team] = Math.Max(0, f.Global->WReserved[team] - row.Population);
        }

        // AI-263: try the hero's fan facing the map centre before the regular nearest-cell search.
        static readonly int[] HeroSlotDx = { 2, 2, 2, 1, 1, -1, -1, -2 };
        static readonly int[] HeroSlotDy = { 0, 1, -1, 2, -2, 2, -2, 0 };

        static bool SpawnCell(Frame f, WorldUnit* p, int role, out int x, out int y)
        {
            var nav = WorldSim.Nav(f);
            if (p->Role != Port) // AI-378: every land unit takes the door cell (AI-263 hero fan: 2 cells out toward the map centre) first
            {
                int facing = p->X < nav.W / 2 ? 1 : -1;
                int turn = p->Team != 0 && nav.Index != 0 ? -1 : 1; // AI-408: the fan is the point mirror for the east seat
                for (int i = 0; i < HeroSlotDx.Length; i++)
                {
                    x = p->X + HeroSlotDx[i] * facing;
                    y = p->Y + HeroSlotDy[i] * turn;
                    if (nav.Passable(x, y) && !WorldSim.ProductionCellTaken(p, x, y)) return true;
                }
            }
            bool ship = p->Role == Port;
            int reach = ship ? 6 : 4;
            int best = int.MaxValue, order = int.MaxValue;
            x = y = 0;
            for (int cy = p->Y - reach; cy <= p->Y + reach; cy++)
            {
                for (int cx = p->X - reach; cx <= p->X + reach; cx++)
                {
                    int distance = CellDistance2(cx, cy, p->X, p->Y);
                    if (distance == 0 || distance > best || !(ship ? nav.Map.IsWater(cx, cy) : nav.Passable(cx, cy)) ||
                        WorldSim.ProductionCellTaken(p, cx, cy)) continue;
                    int o = WorldSim.SeatOrderAt(nav, p->Team, cx, cy);
                    if (distance == best && o > order) continue; // AI-408
                    best = distance;
                    order = o;
                    x = cx;
                    y = cy;
                }
            }
            return best != int.MaxValue;
        }

    }
}

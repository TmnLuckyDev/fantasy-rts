namespace Quantum
{
    using System;
    using System.Collections.Generic;

    public static unsafe partial class WorldSim
    {
        const int FerryCapacity = 30, PickupTicks = 3600, SiteScan = 16, SiteTries = 10;

        static int Chebyshev(int ax, int ay, int bx, int by) => Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by));

        static bool FerryLanding(Frame f, Actors* a, WorldUnit* unit, int wx, int wy, out int lx, out int ly)
        {
            lx = ly = 0;
            int best = int.MaxValue;
            var nav = Nav(f);
            for (int y = wy - 1; y <= wy + 1; y++)
                for (int x = wx - 1; x <= wx + 1; x++)
                {
                    if (!nav.Passable(x, y) || BuildingAt(a, x, y)) continue;
                    int distance = nav.Distance(unit->X, unit->Y, x, y);
                    if (distance < 0 || distance >= best) continue;
                    best = distance;
                    lx = x;
                    ly = y;
                }
            return best != int.MaxValue;
        }

        static bool HasFerryShore(WorldNav nav, Actors* a, int wx, int wy)
        {
            for (int y = wy - 1; y <= wy + 1; y++)
                for (int x = wx - 1; x <= wx + 1; x++)
                    if (nav.Passable(x, y) && !BuildingAt(a, x, y)) return true;
            return false;
        }

        static bool FerrySite(Frame f, Actors* a, WorldUnit* unit, WorldUnit* ship, out int wx, out int wy)
        {
            wx = wy = 0;
            var nav = Nav(f);
            var water = nav.Water;
            var candidates = new List<(int score, int x, int y)>();
            for (int y = unit->Y - SiteScan; y <= unit->Y + SiteScan; y++)
                for (int x = unit->X - SiteScan; x <= unit->X + SiteScan; x++)
                    if (water.Passable(x, y) && HasFerryShore(nav, a, x, y))
                        candidates.Add((D2(unit->X, unit->Y, x, y) + D2(ship->X, ship->Y, x, y), x, y));
            candidates.Sort(CompareFerrySites);
            for (int i = 0; i < Math.Min(SiteTries, candidates.Count); i++)
            {
                var cell = candidates[i];
                if (water.Distance(ship->X, ship->Y, cell.x, cell.y) < 0 ||
                    !FerryLanding(f, a, unit, cell.x, cell.y, out _, out _)) continue;
                wx = cell.x;
                wy = cell.y;
                return true;
            }
            return false;
        }

        static int CompareFerrySites((int score, int x, int y) a, (int score, int x, int y) b)
        {
            int score = a.score.CompareTo(b.score);
            if (score != 0) return score;
            int row = a.y.CompareTo(b.y);
            return row != 0 ? row : a.x.CompareTo(b.x);
        }

        static int FerryLoad(Frame f, int shipId)
        {
            int load = 0;
            var passengers = f.Filter<WorldUnit>();
            while (passengers.NextUnsafe(out _, out var unit))
                if (unit->FerryShip == shipId) load += PopOf(unit->Role);
            return load;
        }

        static void SetFerryIdle(WorldUnit* unit)
        {
            unit->Order = Idle;
            unit->Work = 0;
            unit->TargetX = unit->X;
            unit->TargetY = unit->Y;
        }

        static void Embark(Frame f, WorldUnit* unit, WorldUnit* ship, bool insideStep)
        {
            if (insideStep) NoteDead(unit);
            SetFerryIdle(unit);
            unit->Movement = 0;
            unit->FerryShip = ship->Id;
            unit->FerryHp = unit->Hp;
            unit->FerrySequence = ++f.Global->WFerrySequence;
            unit->Hp = 0;
        }

        static string IssueBoard(Frame f, Actors* a, int team, List<IntPtr> group, int shipId)
        {
            var ship = Find(a, shipId);
            if (ship == null || ship->Team != team || ship->Hp <= 0 || ship->Role != WorldRules.Transport) return "not_transport";
            group.RemoveAll(p => IsShip(((WorldUnit*)p)->Role));
            if (group.Count == 0) return "not_transport";
            group.Sort((p, q) => ((WorldUnit*)p)->Id.CompareTo(((WorldUnit*)q)->Id));
            int remaining = FerryCapacity - FerryLoad(f, shipId);
            for (int i = 0; i < a->N; i++)
            {
                var unit = a->A[i];
                if (unit->Hp > 0 && unit->Order == Board && unit->Work == shipId && !group.Contains((IntPtr)unit))
                    remaining -= PopOf(unit->Role);
            }
            bool accepted = false, full = false, pickup = ship->Order == Pickup;
            int sx = ship->TargetX, sy = ship->TargetY;
            foreach (var passenger in group)
            {
                var unit = (WorldUnit*)passenger;
                int size = PopOf(unit->Role);
                if (size > remaining) { full = true; continue; }
                if (!pickup && Chebyshev(unit->X, unit->Y, ship->X, ship->Y) <= 2)
                {
                    remaining -= size;
                    Embark(f, unit, ship, false);
                    accepted = true;
                    continue;
                }
                if (!pickup)
                {
                    if (!FerrySite(f, a, unit, ship, out sx, out sy)) continue;
                    ship->Order = Pickup;
                    ship->TargetX = sx;
                    ship->TargetY = sy;
                    ship->Work = 0;
                    ship->Queued = f.Global->Tick + PickupTicks;
                    ClearHold(f, ship);
                    pickup = true;
                }
                if (!FerryLanding(f, a, unit, sx, sy, out int lx, out int ly)) continue;
                remaining -= size;
                accepted = true;
                unit->Order = Board;
                unit->Work = shipId;
                unit->TargetX = lx;
                unit->TargetY = ly;
                ClearHold(f, unit);
            }
            if (accepted) return "";
            return full ? "transport_full" : "no_landing";
        }

        static void BoardTick(Frame f, Actors* a, WorldUnit* unit)
        {
            var ship = Find(a, unit->Work);
            if (ship == null || ship->Hp <= 0 || ship->Order != Pickup)
            {
                SetFerryIdle(unit);
                return;
            }
            if (ship->X == ship->TargetX && ship->Y == ship->TargetY && Chebyshev(unit->X, unit->Y, ship->X, ship->Y) <= 1)
            {
                Embark(f, unit, ship, true);
                return;
            }
            if (unit->X != unit->TargetX || unit->Y != unit->TargetY) Walk(f, a, unit);
        }

        static void PickupTick(Frame f, Actors* a, WorldUnit* ship)
        {
            if (f.Global->Tick < ship->Queued)
                for (int i = 0; i < a->N; i++)
                {
                    var unit = a->A[i];
                    if (unit->Hp <= 0 || unit->Order != Board || unit->Work != ship->Id) continue;
                    if (ship->X != ship->TargetX || ship->Y != ship->TargetY) Walk(f, a, ship);
                    return;
                }
            SetFerryIdle(ship);
            ship->Queued = 0;
        }

        static bool FerryOccupied(Actors* a, int team, int x, int y)
        {
            for (int i = 0; i < a->N; i++)
            {
                var unit = a->A[i];
                if (unit->Hp <= 0 || !IsUnitRole(unit->Role)) continue;
                if (unit->X == x && unit->Y == y) return true;
                if (unit->Team == team && (unit->Order == Move || unit->Order == Advance) && unit->TargetX == x && unit->TargetY == y) return true;
            }
            return false;
        }

        static string IssueUnload(Frame f, Actors* a, int team, List<IntPtr> ships, bool targeted, int tx, int ty)
        {
            foreach (var entry in ships)
                if (((WorldUnit*)entry)->Role != WorldRules.Transport) return "not_transport";
            var nav = Nav(f);
            bool any = false, loaded = false;
            foreach (var entry in ships)
            {
                var ship = (WorldUnit*)entry;
                var cargo = new List<IntPtr>();
                var units = f.Filter<WorldUnit>();
                while (units.NextUnsafe(out _, out var unit))
                    if (unit->FerryShip == ship->Id) cargo.Add((IntPtr)unit);
                if (cargo.Count == 0) continue;
                loaded = true;
                cargo.Sort((p, q) => ((WorldUnit*)p)->FerrySequence.CompareTo(((WorldUnit*)q)->FerrySequence));
                var sites = new List<(int score, int x, int y)>();
                for (int y = ship->Y - 7; y <= ship->Y + 7; y++)
                    for (int x = ship->X - 7; x <= ship->X + 7; x++)
                    {
                        int distance = D2(ship->X, ship->Y, x, y);
                        if (distance > 49 || !nav.Passable(x, y) || BuildingAt(a, x, y) || FerryOccupied(a, team, x, y)) continue;
                        if (targeted && (Math.Abs((long)tx - x) > 6 || Math.Abs((long)ty - y) > 6 || D2(tx, ty, x, y) > 36 || (nav.Passable(tx, ty) && nav.Distance(tx, ty, x, y) < 0))) continue;
                        sites.Add((targeted ? D2(tx, ty, x, y) : distance, x, y));
                    }
                sites.Sort(CompareFerrySites);
                int count = Math.Min(cargo.Count, sites.Count);
                for (int i = 0; i < count; i++)
                {
                    var unit = (WorldUnit*)cargo[i];
                    unit->X = sites[i].x;
                    unit->Y = sites[i].y;
                    unit->Hp = unit->FerryHp;
                    unit->FerryShip = unit->FerryHp = unit->FerrySequence = 0;
                    SetFerryIdle(unit);
                }
                if (count == 0) continue;
                any = true;
                if (ship->Order == Pickup)
                {
                    SetFerryIdle(ship);
                    ship->Queued = 0;
                }
                Collect(f, a);
            }
            return any ? "" : loaded ? "no_room" : "no_cargo";
        }

        static void SweepFerry(Frame f, Actors* a)
        {
            if (f.Global->WFerrySequence == 0) return;
            var sunk = new List<EntityRef>();
            var units = f.Filter<WorldUnit>();
            while (units.NextUnsafe(out var entity, out var unit))
            {
                if (unit->FerryShip == 0) continue;
                var ship = Find(a, unit->FerryShip);
                if (ship != null && ship->Hp > 0) continue;
                RecordHeroFall(f, unit);
                f.Global->WUnitsLost[unit->Team]++;
                if (IsUnitRole(unit->Role))
                    f.Global->WUsed[unit->Team] = Math.Max(0, f.Global->WUsed[unit->Team] - PopOf(unit->Role));
                if (f.Global->WLiveHeroId[unit->Team] == unit->Id) f.Global->WLiveHeroId[unit->Team] = 0;
                sunk.Add(entity);
            }
            if (sunk.Count == 0) return;
            foreach (var entity in sunk) f.Destroy(entity);
            Collect(f, a);
        }
    }
}

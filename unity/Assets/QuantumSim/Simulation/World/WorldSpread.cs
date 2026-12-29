// AI-378: army clutter, the Quantum port of FirstMatchSpread. A trained unit stands on the door cell (BuildProduction.SpawnCell) and, with no rally set, walks to a default rally 3 cells
// out; a Move arriving at a held cell and an Idle stack settle onto the nearest free passable cells (squared distance, then lower y, then lower x). Integer logic only.
namespace Quantum
{
    using System;
    using AshAndIron.QuantumData;

    public static unsafe partial class WorldSim
    {
        public const int SettleReach = 3, SettleRings = 4, IdleRings = 3, RallyAhead = 3;

        // AI-382: the port of FirstMatchSpread.Spaced over the sorted slot keys (x in bits 0-9, y in bits 10-19). The first `count` entries of the result are the slots.
        public const int WideGroup = 12, CheckerGroup = 24;
        static long[] Spaced(long[] keys, int slots, int count)
        {
            if (count < 2 || count > CheckerGroup) return keys;
            var picked = new long[count]; var used = new bool[slots]; int n = 0;
            for (int gap = count <= WideGroup ? 2 : 1; gap >= 0 && n < count; gap--)
                for (int i = 0; i < slots && n < count; i++)
                    if (!used[i] && Apart(picked, n, keys[i], gap)) { used[i] = true; picked[n++] = keys[i]; }
            return picked;
        }

        static bool Apart(long[] picked, int n, long key, int gap)
        {
            for (int i = 0; i < n; i++)
            {
                int dx = Math.Abs((int)(picked[i] & 1023) - (int)(key & 1023)), dy = Math.Abs((int)((picked[i] >> 10) & 1023) - (int)((key >> 10) & 1023));
                if (gap == 2 ? Math.Max(dx, dy) < 2 : gap == 1 && dx + dy < 2) return false;
            }
            return true;
        }

        static bool Leaving(WorldUnit* v) => (v->Order == Move || v->Order == Advance) && (v->X != v->TargetX || v->Y != v->TargetY);

        // AI-510: the port of FirstMatchSpread.Ours and Known: a player's unit is sent by what its seat sees; the computer's army by everything, as before.
        static bool Ours(Frame f, WorldUnit* self, WorldUnit* v) => v->Team == self->Team || !WorldFog.Human(f, self->Team);
        static bool Known(Frame f, WorldUnit* self, WorldUnit* v) => Ours(f, self, v) || WorldFog.Sees(f, self->Team, v);

        // A cell holds another live unit that is not walking away, or any structure.
        static bool HeldByOther(Frame f, Actors* a, WorldUnit* self, int x, int y)
        {
            for (int i = 0; i < a->N; i++)
            {
                var v = a->A[i];
                if (v != self && v->Hp > 0 && v->X == x && v->Y == y && (WorldRules.IsBuilding(v->Role) || !Leaving(v)) && Known(f, self, v)) return true;
            }
            return false;
        }

        static bool CandidateFree(Frame f, Actors* a, WorldUnit* self, int x, int y)
        {
            for (int i = 0; i < a->N; i++)
            {
                var v = a->A[i];
                if (v != self && v->Hp > 0 && ((v->X == x && v->Y == y && Known(f, self, v)) || ((v->Order == Move || v->Order == Advance) && v->TargetX == x && v->TargetY == y && Ours(f, self, v)))) return false;
            }
            return true;
        }

        static bool FindFreeCell(Frame f, Actors* a, WorldUnit* self, int cx, int cy, int rings, out int nx, out int ny)
        {
            var nav = Nav(f); nx = ny = 0; int best = int.MaxValue, order = int.MaxValue; bool firstLand = !nav.Route;
            bool worker = self->Role == WorldRules.Worker;
            for (int y = cy - rings; y <= cy + rings; y++)
                for (int x = cx - rings; x <= cx + rings; x++)
                {
                    int d = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    if (d == 0 || d > best || !nav.Passable(x, y) || (firstLand && !worker && (x == 17 || x == 18) && y >= 11 && y <= 14) || !CandidateFree(f, a, self, x, y) ||
                        (worker && WorkerDistance(f, a, self, x, y, refresh: false) < 0)) continue;
                    int o = SeatOrder(nav, self->Team, x, y); if (d == best && o > order) continue;
                    best = d; order = o; nx = x; ny = y;
                }
            return best != int.MaxValue;
        }

        // Called by Walk when a stride is due: a Move within SettleReach of a target another unit holds takes the nearest free cell.
        static void SettleMove(Frame f, Actors* a, WorldUnit* u)
        {
            if (u->Order != Move || IsShip(u->Role)) return;
            bool covered = u->Role == WorldRules.Worker && StructureAt(u->TargetX, u->TargetY) && KnownStructure(f, a, u, u->TargetX, u->TargetY);
            if (!covered && a->Agent != null && a->Agent->Group != 0 && f.Global->WNavRuleset == 1) return; // a Skirmish group walker owns a slot already
            if (!covered && ((u->X == u->TargetX && u->Y == u->TargetY) ||
                Math.Max(Math.Abs(u->X - u->TargetX), Math.Abs(u->Y - u->TargetY)) > SettleReach || !HeldByOther(f, a, u, u->TargetX, u->TargetY))) return;
            var nav = Nav(f);
            int limit = covered ? Math.Max(nav.W, nav.H) : SettleRings;
            for (int rings = SettleRings; rings <= limit; rings = rings == limit ? limit + 1 : Math.Min(limit, rings * 2))
                if (FindFreeCell(f, a, u, u->TargetX, u->TargetY, rings, out int nx, out int ny))
                {
                    u->TargetX = nx; u->TargetY = ny;
                    if (covered && a->Agent != null) a->Agent->Group = 0;
                    return;
                }
        }

        static bool KnownStructure(Frame f, Actors* a, WorldUnit* self, int x, int y)
        {
            for (int i = 0; i < a->N; i++)
            {
                var v = a->A[i];
                if (v->Hp > 0 && v->X == x && v->Y == y && WorldRules.IsStructure(v->Role) && Known(f, self, v)) return true;
            }
            return false;
        }

        // An Idle combat unit sharing its cell with a lower-id friendly unit steps to the nearest free cell (a plain Move).
        static void SeparateIdle(Frame f, Actors* a, WorldUnit* u)
        {
            if (u->Order != Idle || u->FightTarget != 0 || !WorldRules.IsCombat(u->Role) || IsShip(u->Role)) return;
            bool stacked = false;
            for (int i = 0; i < a->N && !stacked; i++)
            {
                var v = a->A[i];
                stacked = v != u && v->Hp > 0 && v->Team == u->Team && v->Id < u->Id && v->X == u->X && v->Y == u->Y && !Leaving(v);
            }
            if (stacked && FindFreeCell(f, a, u, u->X, u->Y, IdleRings, out int nx, out int ny)) { u->Order = Move; u->TargetX = nx; u->TargetY = ny; u->Work = 0; ClearHold(f, u); }
        }

        // AI-497: the port of FirstMatchSpread.Muster: a player's new soldier gets its own cell at spawn, the nearest one to the rally point that the player can see.
        public const int MusterReach = 8, MusterAhead = 1, MusterBelow = 2;

        static bool Covers(WorldUnit* b, int x, int y)
        {
            if (b->Hp <= 0 || !WorldRules.IsStructure(b->Role) || b->Role == WorldRules.Wall) return false;
            bool hall = b->Role == WorldRules.Headquarters;
            return Math.Abs(x - b->X) <= (hall ? 2 : 1) && y > b->Y && y - b->Y <= (hall ? 3 : 2);
        }

        static bool Hidden(Frame f, Actors* a, WorldUnit* self, int x, int y)
        {
            for (int i = 0; i < a->N; i++) if (Covers(a->A[i], x, y) && Known(f, self, a->A[i])) return true;
            var nav = Nav(f); if (!nav.Route || y <= 0) return false;
            var tile = nav.Map.TileAt(x, y - 1);
            return tile == TerrainTile.Forest || tile == TerrainTile.Rock || tile == TerrainTile.Mine || tile == TerrainTile.Quarry;
        }

        static bool OnRoad(Frame f, Actors* a, int team, int x, int y)
        {
            var nav = Nav(f);
            for (int i = 0; i < a->N; i++)
            {
                var h = a->A[i];
                if (h->Hp <= 0 || h->Team != team || h->Role != WorldRules.Headquarters) continue;
                for (int r = 0; r < 3; r++)
                {
                    nav.DepositFor(team, r, out int gx, out int gy);
                    long dx = gx - h->X, dy = gy - h->Y, px = x - h->X, py = y - h->Y, len = dx * dx + dy * dy, along = px * dx + py * dy, cross = px * dy - py * dx;
                    if (along <= 0 ? px * px + py * py <= 2 : along >= len ? (x - gx) * (x - gx) + (y - gy) * (y - gy) <= 2 : cross * cross <= 2 * len) return true;
                }
            }
            return false;
        }

        static bool SoldierBeside(Frame f, Actors* a, WorldUnit* self, int x, int y)
        {
            for (int i = 0; i < a->N; i++)
            {
                var v = a->A[i];
                if (v == self || v->Hp <= 0 || !WorldRules.IsCombat(v->Role) || IsShip(v->Role) || !Known(f, self, v)) continue;
                bool leaving = Ours(f, self, v) && Leaving(v); int vx = leaving ? v->TargetX : v->X, vy = leaving ? v->TargetY : v->Y;
                if (Math.Abs(vx - x) + Math.Abs(vy - y) == 1) return true;
            }
            return false;
        }

        // AI-510: false = no free cell at all, the soldier stays by the door. With nothing free within MusterReach the search widens, and then the distance alone decides.
        internal static bool Muster(Frame f, Actors* a, WorldUnit* self, bool set, ref int x, ref int y)
        {
            if (set && CandidateFree(f, a, self, x, y)) return true;
            for (int reach = MusterReach; reach <= MusterReach * 4; reach *= 2)
                if (Search(f, a, self, reach, ref x, ref y)) return true;
            return false;
        }

        static bool Search(Frame f, Actors* a, WorldUnit* self, int reach, ref int x, ref int y)
        {
            var nav = Nav(f); bool firstLand = !nav.Route;
            int Side = 2 * reach + 1;
            var seen = new bool[Side * Side]; var queue = new int[Side * Side]; int head = 0, tail = 0, cx = x, cy = y;
            seen[reach * Side + reach] = true; queue[tail++] = reach * Side + reach;
            int tier = 4, best = int.MaxValue, order = int.MaxValue;
            while (head < tail)
            {
                int i = queue[head++], lx = i % Side, ly = i / Side, nx = cx - reach + lx, ny = cy - reach + ly;
                if (lx > 0) Reach(i - 1, nx - 1, ny);
                if (lx < Side - 1) Reach(i + 1, nx + 1, ny);
                if (ly > 0) Reach(i - Side, nx, ny - 1);
                if (ly < Side - 1) Reach(i + Side, nx, ny + 1);
                if ((firstLand && (nx == 17 || nx == 18) && ny >= 11 && ny <= 14) || !CandidateFree(f, a, self, nx, ny)) continue;
                int d = (nx - cx) * (nx - cx) + (ny - cy) * (ny - cy);
                int t = reach > MusterReach ? 0 : Hidden(f, a, self, nx, ny) ? 3 : OnRoad(f, a, self->Team, nx, ny) ? 2 : SoldierBeside(f, a, self, nx, ny) ? 1 : 0;
                if (t > tier || (t == tier && d > best)) continue;
                int o = SeatOrder(nav, self->Team, nx, ny); if (t == tier && d == best && o > order) continue;
                tier = t; best = d; order = o; x = nx; y = ny;
            }
            return tier < 4;

            void Reach(int i, int nx, int ny) { if (!seen[i] && nav.Passable(nx, ny)) { seen[i] = true; queue[tail++] = i; } }
        }

        // The default rally of a producer: RallyAhead cells out toward the map centre, else the nearest passable cell around that point.
        // AI-497: a player's soldiers gather in front of the building instead, on the side the player sees.
        internal static bool DefaultRally(Frame f, WorldUnit* p, out int x, out int y)
        {
            bool human = WorldFog.Human(f, p->Team);
            var nav = Nav(f); int facing = p->X < nav.W / 2 ? 1 : -1, tx = p->X + (human ? MusterAhead : RallyAhead) * facing, ty = p->Y - (human ? MusterBelow : 0);
            x = tx; y = ty; if (nav.Passable(tx, ty)) return true;
            int best = int.MaxValue, order = int.MaxValue;
            for (int cy = ty - 2; cy <= ty + 2; cy++)
                for (int cx = tx - 2; cx <= tx + 2; cx++)
                {
                    int d = (cx - tx) * (cx - tx) + (cy - ty) * (cy - ty);
                    if (d > best || !nav.Passable(cx, cy)) continue;
                    int o = SeatOrder(nav, p->Team, cx, cy); if (d == best && o > order) continue;
                    best = d; order = o; x = cx; y = cy;
                }
            return best != int.MaxValue;
        }
    }
}

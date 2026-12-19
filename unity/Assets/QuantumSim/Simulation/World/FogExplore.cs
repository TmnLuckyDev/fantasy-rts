// AI-240: a Scout chooses the nearest reachable unexplored cell from its own seat's fog.
namespace Quantum
{
    using System;
    using System.Collections.Generic;

    public static unsafe partial class WorldSim
    {
        const int ScoutSpreadCells = 6;

        static string IssueExplore(Frame f, WorldUnit* u)
        {
            if (u->Role != WorldRules.Scout) return "not_scout";
            u->Order = Explore;
            u->TargetX = u->X;
            u->TargetY = u->Y;
            u->Work = 0;
            ClearHold(f, u);
            return "";
        }

        static string GroupExplore(Frame f, List<IntPtr> group)
        {
            foreach (var actor in group) if (((WorldUnit*)actor)->Role != WorldRules.Scout) return "actor";
            foreach (var actor in group) IssueExplore(f, (WorldUnit*)actor);
            return "";
        }

        static void ExploreTick(Frame f, Actors* a, WorldUnit* u)
        {
            if (!WorldFog.Human(f, u->Team)) { u->Order = Idle; return; }
            if ((u->X == u->TargetX && u->Y == u->TargetY) || WorldFog.At(f, u->Team, u->TargetX, u->TargetY) != 0)
            {
                if (!PickExploreCell(f, a, u, out int x, out int y)) { u->Order = Idle; u->Movement = 0; return; }
                u->TargetX = x;
                u->TargetY = y;
            }
            Walk(f, a, u);
        }

        static bool PickExploreCell(Frame f, Actors* a, WorldUnit* u, out int x, out int y)
        {
            var nav = Nav(f);
            var distances = nav.ExploreDistances(u->X, u->Y);
            x = y = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                int best = int.MaxValue;
                for (int cy = 1; cy < nav.H - 1; cy++)
                    for (int cx = 1; cx < nav.W - 1; cx++)
                    {
                        int cell = cy * nav.W + cx;
                        if (!nav.Passable(cx, cy) || WorldFog.AtIndex(f, u->Team, cell) != 0) continue;
                        int distance = distances[cell];
                        if (distance < 0 || distance >= best || (pass == 0 && ScoutReserves(a, u, cx, cy))) continue;
                        best = distance;
                        x = cx;
                        y = cy;
                    }
                if (best != int.MaxValue) return true;
            }
            return false;
        }

        static bool ScoutReserves(Actors* a, WorldUnit* self, int x, int y)
        {
            for (int i = 0; i < a->N; i++)
            {
                var other = a->A[i];
                if (other == self || other->Team != self->Team || other->Hp <= 0 ||
                    other->Role != WorldRules.Scout || other->Order != Explore) continue;
                if (D2(other->TargetX, other->TargetY, x, y) < ScoutSpreadCells * ScoutSpreadCells) return true;
            }
            return false;
        }
    }
}

// AI-502: the Quantum twin of FirstMatchKeepTraining.cs. WKeep[team * Slots + i] = role + 1, in turn order, 0 = empty.
namespace Quantum
{
    using static Quantum.WorldRules;

    public static unsafe partial class BuildRules
    {
        public const int KeepSlots = 12; // per seat; a race has eleven trainable kinds that are not heroes

        static int KeepFind(Frame f, int team, int role)
        {
            for (int i = 0; i < KeepSlots; i++) if (f.Global->WKeep[team * KeepSlots + i] == role + 1) return i;
            return -1;
        }

        // Takes the entry at `at` out and moves the later ones up.
        static void KeepRemove(Frame f, int team, int at)
        {
            for (int i = at; i < KeepSlots; i++) f.Global->WKeep[team * KeepSlots + i] = i + 1 < KeepSlots ? f.Global->WKeep[team * KeepSlots + i + 1] : 0;
        }

        static void KeepAdd(Frame f, int team, int role)
        {
            for (int i = 0; i < KeepSlots; i++)
                if (f.Global->WKeep[team * KeepSlots + i] == 0) { f.Global->WKeep[team * KeepSlots + i] = role + 1; return; }
        }

        static void KeepCancelled(Frame f, int team, int role)
        {
            int at = KeepFind(f, team, role);
            if (at >= 0) KeepRemove(f, team, at);
        }

        public static string Keep(Frame f, WorldSim.Actors* a, int team, string kind, bool on)
        {
            int role = RoleOf(f, team, kind);
            if (role < 0 || IsHero(role)) return "wrong_producer";
            if (!on) { KeepCancelled(f, team, role); return ""; }
            if (!KeepHasProducer(f, a, team, role)) return "no_producer";
            if (KeepFind(f, team, role) < 0) KeepAdd(f, team, role);
            return "";
        }

        static bool KeepTrains(Frame f, WorldUnit* p, int team, int role) =>
            Owned(p, team) && IsStructure(p->Role) && (p->Role == Headquarters || p->Order == WorldSim.Ready) && Row(Race(f, team), role).Producer == p->Role;

        static bool KeepHasProducer(Frame f, WorldSim.Actors* a, int team, int role)
        {
            for (int i = 0; i < a->N; i++) if (KeepTrains(f, a->A[i], team, role)) return true;
            return false;
        }

        public static void KeepTraining(Frame f, WorldSim.Actors* a)
        {
            for (int team = 0; team < 2; team++)
            {
                for (int i = KeepSlots - 1; i >= 0; i--)
                {
                    int entry = f.Global->WKeep[team * KeepSlots + i];
                    if (entry != 0 && !KeepHasProducer(f, a, team, entry - 1)) KeepRemove(f, team, i);
                }
                while (KeepNext(f, a, team)) { }
            }
        }

        static bool KeepNext(Frame f, WorldSim.Actors* a, int team)
        {
            for (int i = 0; i < KeepSlots; i++)
            {
                int role = f.Global->WKeep[team * KeepSlots + i] - 1;
                if (role < 0) return false;
                WorldUnit* idle = null;
                for (int n = 0; n < a->N && idle == null; n++) if (a->A[n]->Queued == 0 && KeepTrains(f, a->A[n], team, role)) idle = a->A[n];
                var row = Row(Race(f, team), role);
                if (idle == null || f.Global->WUsed[team] + f.Global->WReserved[team] + row.Population > WorldSim.PopulationLimit(f, a, team)
                    || f.Global->Bank[team * 3 + Wood] < row.Wood) continue;
                if (f.Global->Bank[team * 3 + Gold] < row.Gold) return false; // saved for
                if (Train(f, a, team, idle->Id, Kind(Race(f, team), role)) != "") continue;
                KeepRemove(f, team, i); KeepAdd(f, team, role);
                return true;
            }
            return false;
        }
    }
}

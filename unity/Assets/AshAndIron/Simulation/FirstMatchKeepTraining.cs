using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-502: keep training. One choice per seat and soldier kind (not per building). MatchState.keep holds team * 100 + (int)Role in turn order.
    // At the start of a step every finished producer with an empty queue takes the first chosen soldier it can train, as an ordinary Train order
    // (paid then); that soldier goes to the back of the line, so two chosen soldiers take turns. A soldier short of population or wood is passed
    // over; one that is only short of gold is saved for: nobody behind it spends that seat's gold. Quantum twin: WorldKeep.cs.
    public static class FirstMatchKeepTraining
    {
        public static int Entry(int team, Role role) => team * 100 + (int)role;

        public static bool IsOn(MatchState s, int team, string kind)
        {
            var role = FirstMatchRaces.RoleOf(kind);
            return role != null && s.keep != null && s.keep.Contains(Entry(team, role.Value));
        }

        public static string Set(MatchState s, int team, string kind, bool on, out string reason)
        {
            reason = "";
            var role = FirstMatchRaces.RoleOf(kind);
            if (!FirstMatchCombat.CanAcceptGameplay(s.outcome)) reason = FirstMatchTroops.TrainEnded;
            else if (role == null || FirstMatchRaces.IsHero(kind) || FirstMatchRaces.Trained(s, team, role.Value) != kind) reason = FirstMatchTroops.TrainWrongProducer;
            else
            {
                int entry = Entry(team, role.Value);
                if (s.keep == null) s.keep = new List<int>();
                if (!on) { s.keep.Remove(entry); return ""; }
                if (!FirstMatchMissions.TrainOpen(s, team, kind)) reason = FirstMatchMissions.Locked; // AI-527
                else if (!HasProducer(s, team, kind)) reason = FirstMatchTroops.TrainProducer;
                else { if (!s.keep.Contains(entry)) s.keep.Add(entry); return ""; }
            }
            return FirstMatchTroops.TrainNotice(reason, kind, FirstMatchRaces.RaceOf(s, team));
        }

        // A cancelled order of a chosen soldier switches it off, or it would start again in the next step.
        internal static void Cancelled(MatchState s, int team, string kind)
        {
            var role = FirstMatchRaces.RoleOf(kind);
            if (role != null && s.keep != null) s.keep.Remove(Entry(team, role.Value));
        }

        static List<MatchUnit> Producers(MatchState s, int team)
        {
            var list = s.units.FindAll(u => u.team == team && u.hp > 0 && FirstMatchRaces.IsHeadquarters(u.kind));
            list.AddRange(s.buildings.FindAll(b => b.team == team && b.hp > 0 && b.order == "Ready"));
            list.Sort((a, b) => a.id.CompareTo(b.id));
            return list;
        }

        static bool HasProducer(MatchState s, int team, string kind) => Producers(s, team).Exists(p => FirstMatchTroops.Trains(s, p, kind));

        static string KindOf(MatchState s, int entry) => FirstMatchRaces.Trained(s, entry / 100, (Role)(entry % 100));

        internal static void Step(MatchState s)
        {
            if (s.keep != null && s.keep.Count > 0) TrainKeptUnits(s);
        }

        static void TrainKeptUnits(MatchState s)
        {
            for (int team = 0; team < 2; team++)
            {
                if (!s.keep.Exists(e => e / 100 == team)) continue;
                var producers = Producers(s, team);
                // the last finished producer of a chosen soldier is gone: off
                s.keep.RemoveAll(e => e / 100 == team && !producers.Exists(p => FirstMatchTroops.Trains(s, p, KindOf(s, e))));
                while (Next(s, team, producers)) { }
            }
        }

        // Starts one unit; false = nothing more can start now.
        static bool Next(MatchState s, int team, List<MatchUnit> producers)
        {
            for (int i = 0; i < s.keep.Count; i++)
            {
                int entry = s.keep[i]; if (entry / 100 != team) continue;
                string kind = KindOf(s, entry);
                var idle = producers.Find(p => p.queued == 0 && FirstMatchTroops.Trains(s, p, kind));
                if (idle == null || s.used[team] + s.reserved[team] + FirstMatchTroops.Pop(kind) > FirstMatchSimulation.PopulationLimit(s, team)
                    || s.bank[team * 3 + 1] < FirstMatchTroops.UnitWood(kind)) continue;
                if (s.bank[team * 3] < FirstMatchTroops.GoldCost(kind)) return false; // saved for
                if (FirstMatchTroops.Train(s, team, idle.id, kind, out _).Length > 0) continue;
                s.keep.RemoveAt(i); s.keep.Add(entry);
                return true;
            }
            return false;
        }
    }
}

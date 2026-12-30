// AI-237: the parity summary of a world match, the Quantum side of the version 2 JSON Lines spec (Parity/README.md, AI-232). One JSON object per checkpoint, the same
// member names and order as Tools/OracleRunner.
namespace Quantum
{
    using System.Text;

    public static unsafe class WorldSummary
    {
        public static string Header(Frame f, int ticks, int every, bool computer)
            => "{\"format\":\"ash-and-iron-summary\",\"version\":2,\"map\":\"" + WorldNav.MapIds[f.Global->WMap] + "\",\"computer\":" + (computer ? "true" : "false")
               + ",\"soldierCounters\":\"" + AshAndIron.QuantumData.SoldierCounters.Fingerprint + "\""
               + ",\"computerSeat1\":" + (f.Global->WComputerSeat1 != 0 ? "true" : "false") + ",\"ticks\":" + ticks + ",\"every\":" + every + "}";

        // `tick` is the scheduled tick (it keeps rising after an outcome stops the simulation, as the oracle's).
        public static string Row(Frame f, int tick, bool stats = false)
        {
            WorldUnit** ptrs = stackalloc WorldUnit*[WorldSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[WorldSim.MaxActors];
            var a = new WorldSim.Actors { A = ptrs, E = ents }; WorldSim.Collect(f, &a);
            var g = f.Global; var b = new StringBuilder(4096);
            b.Append("{\"tick\":").Append(tick).Append(",\"match\":{\"stateTick\":").Append(g->Tick).Append(",\"accepted\":").Append(g->Accepted).Append(",\"rejected\":").Append(g->Rejected)
                .Append(",\"outcome\":\"").Append(WorldSim.OutcomeNames[g->WOutcome]).Append("\",\"outcomeReason\":\"").Append(WorldSim.OutcomeReason(f))
                .Append("\",\"outcomeTick\":").Append(g->WOutcome != 0 ? g->Tick.ToString() : "null").Append("},\"units\":[");
            bool first = true;
            for (int i = 0; i < a.N; i++)
            {
                var u = a.A[i]; if (u->Hp <= 0 || u->Role == WorldRules.Headquarters || WorldRules.IsBuilding(u->Role)) continue;
                if (!first) b.Append(','); first = false;
                b.Append("{\"id\":").Append(u->Id).Append(",\"team\":").Append(u->Team).Append(",\"kind\":\"").Append(WorldSim.KindOf(f, u)).Append("\",\"x\":").Append(u->X).Append(",\"y\":").Append(u->Y)
                    .Append(",\"hp\":").Append(u->Hp).Append(",\"order\":\"").Append(WorldSim.OrderName(u->Order)).Append("\",\"cargo\":").Append(u->Cargo).Append(",\"cargoType\":").Append(u->CargoType).Append('}');
            }
            b.Append("],\"bank\":{\"bank\":[");
            for (int i = 0; i < 6; i++) { if (i > 0) b.Append(','); b.Append(g->Bank[i]); }
            b.Append("],\"used\":[").Append(g->WUsed[0]).Append(',').Append(g->WUsed[1]).Append("],\"reserved\":[").Append(g->WReserved[0]).Append(',').Append(g->WReserved[1])
                .Append("]},");
            AppendQueues(b, f, &a); // AI-238
            b.Append(",\"fog\":");
            WorldFog.AppendCounts(f, b); // AI-240
            b.Append(",\"buildings\":[");
            first = true;
            for (int i = 0; i < a.N; i++)
            {
                var u = a.A[i]; if (u->Hp <= 0 || !WorldRules.IsStructure(u->Role)) continue;
                if (!first) b.Append(','); first = false;
                b.Append("{\"id\":").Append(u->Id).Append(",\"team\":").Append(u->Team).Append(",\"kind\":\"").Append(WorldSim.KindOf(f, u)).Append("\",\"x\":").Append(u->X).Append(",\"y\":").Append(u->Y)
                    .Append(",\"hp\":").Append(u->Hp).Append(",\"order\":\"").Append(WorldSim.OrderName(u->Order)).Append("\",\"work\":").Append(u->Work).Append('}');
            }
            b.Append("],");
            AppendProgression(b, f);
            AppendHeroesAndCorpses(b, f);
            if (stats) AppendStats(b, f);
            return b.Append('}').ToString();
        }

        static void AppendStats(StringBuilder text, Frame f)
        {
            var g = f.Global;
            text.Append(",\"stats\":{\"gathered\":[");
            for (int i = 0; i < 6; i++)
            {
                if (i != 0) text.Append(',');
                text.Append(g->WGathered[i]);
            }
            text.Append(']');
            AppendSeats("unitsTrained", g->WUnitsTrained[0], g->WUnitsTrained[1]);
            AppendSeats("troopsTrained", g->WTroopsTrained[0], g->WTroopsTrained[1]);
            AppendSeats("buildingsBuilt", g->WBuildingsBuilt[0], g->WBuildingsBuilt[1]);
            AppendSeats("buildingsRazed", g->WBuildingsRazed[0], g->WBuildingsRazed[1]);
            AppendSeats("enemiesKilled", g->WEnemiesKilled[0], g->WEnemiesKilled[1]);
            AppendSeats("unitsLost", g->WUnitsLost[0], g->WUnitsLost[1]);
            AppendSeats("buildingsLost", g->WBuildingsLost[0], g->WBuildingsLost[1]);
            text.Append('}');

            void AppendSeats(string name, int a, int b)
                => text.Append(",\"").Append(name).Append("\":[").Append(a).Append(',').Append(b).Append(']');
        }

        static void AppendHeroesAndCorpses(StringBuilder text, Frame f)
        {
            var g = f.Global;
            text.Append(",\"heroes\":{\"xp\":[");
            for (int i = 0; i < 4; i++)
            {
                if (i != 0) text.Append(',');
                text.Append(WorldSim.HeroXpAt(f, i));
            }
            text.Append("],\"levels\":[");
            for (int i = 0; i < 4; i++)
            {
                if (i != 0) text.Append(',');
                text.Append(WorldSim.HeroLevel(WorldSim.HeroXpAt(f, i)));
            }
            text.Append("],\"recover\":[").Append(g->WHeroRecoverAt[0]).Append(',').Append(g->WHeroRecoverAt[1]).Append(']');
            WorldSim.AppendKits(text, f); // AI-301d
            text.Append("},\"corpses\":[");
            if (WorldSim.UsesCorpses(f))
            {
                var corpses = f.ResolveList(g->WCorpses);
                for (int i = 0; i < corpses.Count; i++)
                {
                    if (i != 0) text.Append(',');
                    var c = corpses[i];
                    text.Append("{\"id\":").Append(c.Id).Append(",\"x\":").Append(c.X).Append(",\"y\":").Append(c.Y)
                        .Append(",\"expiresAt\":").Append(c.ExpiresAt).Append('}');
                }
            }
            text.Append(']');
        }

        static void AppendProgression(StringBuilder text, Frame f)
        {
            var g = f.Global;
            text.Append("\"progression\":{\"hall\":[").Append(WorldProgression.HallLevel(f, 0)).Append(',').Append(WorldProgression.HallLevel(f, 1))
                .Append("],\"hallLeft\":[").Append(g->WHallLeft[0]).Append(',').Append(g->WHallLeft[1])
                .Append("],\"hallTotal\":[").Append(g->WHallTotal[0]).Append(',').Append(g->WHallTotal[1]).Append("],\"research\":[");
            for (int team = 0; team < 2; team++)
            {
                if (team != 0) text.Append(',');
                text.Append('[');
                for (int line = 0; line < AshAndIron.QuantumData.RulesTables.Research.Lines.Count; line++)
                {
                    if (line != 0) text.Append(',');
                    text.Append(WorldProgression.Level(f, team, line));
                }
                text.Append(']');
            }

            var jobs = f.ResolveList(g->WResearchJobs);
            text.Append("],\"jobs\":[");
            for (int i = 0; i < jobs.Count; i++)
            {
                if (i != 0) text.Append(',');
                var job = jobs[i];
                text.Append("{\"building\":").Append(job.Building).Append(",\"kind\":\"").Append(AshAndIron.QuantumData.RulesTables.Research.Lines[job.Line])
                    .Append("\",\"left\":").Append(job.Left).Append(",\"total\":").Append(job.Total).Append('}');
            }
            text.Append("]}");
        }

        static void AppendQueues(StringBuilder text, Frame f, WorldSim.Actors* a)
        {
            text.Append("\"queues\":{\"producers\":[");
            bool comma = false;
            for (int i = 0; i < a->N; i++)
            {
                var producer = a->A[i];
                if (producer->Hp <= 0 || producer->Queued == 0 || !WorldRules.IsStructure(producer->Role)) continue;
                var state = BuildRules.State(f, a, producer->Id);
                if (comma) text.Append(',');
                comma = true;
                text.Append("{\"id\":").Append(producer->Id).Append(",\"remainingTicks\":").Append(producer->Cooldown)
                    .Append(",\"kinds\":[");
                for (int j = 0; j < producer->Queued; j++)
                {
                    if (j != 0) text.Append(',');
                    text.Append('"').Append(WorldRules.Kind(f.Global->WRace[producer->Team], BuildRules.QueuedRole(state, j))).Append('"');
                }
                text.Append("]}");
            }
            text.Append("],\"workers\":[");
            comma = false;
            for (int i = 0; i < a->N; i++)
            {
                var worker = a->A[i];
                if (worker->Hp <= 0 || worker->Role != WorldRules.Worker) continue;
                var state = BuildRules.State(f, a, worker->Id);
                if (state == null || state->ActiveSite == 0) continue;
                if (comma) text.Append(',');
                comma = true;
                text.Append("{\"worker\":").Append(worker->Id).Append(",\"active\":").Append(state->ActiveSite)
                    .Append(",\"sites\":[");
                for (int j = 0; j < state->WaitingSites; j++)
                {
                    if (j != 0) text.Append(',');
                    text.Append(state->Sites[j]);
                }
                text.Append("]}");
            }
            text.Append("]}");
        }
    }
}

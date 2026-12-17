// AI-237: the parity summary of a world match, the Quantum side of the version 2 JSON Lines spec (Parity/README.md, AI-232). One JSON object per checkpoint, the same
// member names and order as Tools/OracleRunner. Areas with no Quantum rules yet are written empty: `queues` (AI-238) and `fog` (AI-240) are placeholders, so a compare
// must not select them until those cards land.
namespace Quantum
{
    using System.Text;

    public static unsafe class WorldSummary
    {
        public static string Header(Frame f, int ticks, int every, bool computer)
            => "{\"format\":\"ash-and-iron-summary\",\"version\":2,\"map\":\"" + WorldNav.MapIds[f.Global->WMap] + "\",\"computer\":" + (computer ? "true" : "false")
               + ",\"computerSeat1\":" + (f.Global->WComputerSeat1 != 0 ? "true" : "false") + ",\"ticks\":" + ticks + ",\"every\":" + every + "}";

        // `tick` is the scheduled tick (it keeps rising after an outcome stops the simulation, as the oracle's).
        public static string Row(Frame f, int tick)
        {
            WorldUnit** ptrs = stackalloc WorldUnit*[WorldSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[WorldSim.MaxActors];
            var a = new WorldSim.Actors { A = ptrs, E = ents }; WorldSim.Collect(f, &a);
            var g = f.Global; var b = new StringBuilder(4096);
            b.Append("{\"tick\":").Append(tick).Append(",\"match\":{\"stateTick\":").Append(g->Tick).Append(",\"accepted\":").Append(g->Accepted).Append(",\"rejected\":").Append(g->Rejected)
                .Append(",\"outcome\":\"").Append(WorldSim.OutcomeNames[g->WOutcome]).Append("\",\"outcomeReason\":\"").Append(g->WOutcome != 0 ? "headquarters" : "")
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
                .Append("]},\"queues\":{\"producers\":[],\"workers\":[]},\"fog\":[[0,0,0],[0,0,0]],\"buildings\":[");
            first = true;
            for (int i = 0; i < a.N; i++)
            {
                var u = a.A[i]; if (u->Hp <= 0 || !WorldRules.IsStructure(u->Role)) continue;
                if (!first) b.Append(','); first = false;
                b.Append("{\"id\":").Append(u->Id).Append(",\"team\":").Append(u->Team).Append(",\"kind\":\"").Append(WorldSim.KindOf(f, u)).Append("\",\"x\":").Append(u->X).Append(",\"y\":").Append(u->Y)
                    .Append(",\"hp\":").Append(u->Hp).Append(",\"order\":\"").Append(WorldSim.OrderName(u->Order)).Append("\",\"work\":").Append(u->Work).Append('}');
            }
            return b.Append("]}").ToString();
        }
    }
}

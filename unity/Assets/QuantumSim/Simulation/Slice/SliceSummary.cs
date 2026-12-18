// AI-224 (Q-2): the parity summary, the same text shape as Tools/OracleRunner (SUMMARY / team / U / B lines), read from the Frame.
namespace Quantum
{
    using System.Text;

    public static unsafe class SliceSummary
    {
        public static string Format(Frame f)
        {
            var b = new StringBuilder();
            SliceUnit** ptrs = stackalloc SliceUnit*[SliceSim.MaxActors]; EntityRef* ents = stackalloc EntityRef[SliceSim.MaxActors];
            var a = new SliceSim.Actors { A = ptrs, E = ents };
            SliceSim.Collect(f, &a);
            b.Append("SUMMARY tick=").Append(f.Global->Tick).Append(" accepted=").Append(f.Global->Accepted).Append(" rejected=").Append(f.Global->Rejected).Append('\n');
            for (int team = 0; team < 2; team++)
            {
                int units = 0, blds = 0, ready = 0;
                for (int i = 0; i < a.N; i++)
                {
                    var u = a.A[i]; if (u->Team != team || u->Hp <= 0) continue;
                    if (u->Role == SliceSim.Barracks) { blds++; if (u->State == SliceSim.Ready) ready++; } else units++;
                }
                b.Append("team").Append(team).Append(" units=").Append(units).Append(" buildings=").Append(blds).Append(" ready=").Append(ready)
                    .Append(" gold=").Append(f.Global->Bank[team * 3]).Append(" wood=").Append(f.Global->Bank[team * 3 + 1]).Append(" stone=").Append(f.Global->Bank[team * 3 + 2]).Append('\n');
            }
            for (int i = 0; i < a.N; i++)
            {
                var u = a.A[i]; if (u->Hp <= 0 || u->Role == SliceSim.Barracks) continue;
                b.Append("U ").Append(u->Id).Append(" t").Append(u->Team).Append(' ').Append(SliceSim.RoleName(u->Role)).Append(" hp=").Append(u->Hp).Append(" at=").Append(u->X).Append(',').Append(u->Y)
                    .Append(" order=").Append(SliceSim.OrderName(u->Order)).Append(" cargo=").Append(u->Cargo).Append('\n');
            }
            for (int i = 0; i < a.N; i++)
            {
                var u = a.A[i]; if (u->Hp <= 0 || u->Role != SliceSim.Barracks) continue;
                b.Append("B ").Append(u->Id).Append(" t").Append(u->Team).Append(' ').Append(SliceSim.RoleName(u->Role)).Append(" hp=").Append(u->Hp).Append(" at=").Append(u->X).Append(',').Append(u->Y)
                    .Append(" state=").Append(u->State == SliceSim.Ready ? "Ready" : "Building").Append(" work=").Append(u->Work).Append('\n');
            }
            return b.ToString();
        }
    }
}

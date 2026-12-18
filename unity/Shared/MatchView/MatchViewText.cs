using System.Text;

namespace AshAndIron.Game.View
{
    // AI-249: the canonical one-line text of a view, the compared form of the A/B gate (oracle adapter against Quantum adapter, every tick). Logical fields only:
    // Fx and Fy (smoothing) are not part of it.
    //   <tick> <outcome> bank=6 ints used=2 reserved=2 | U id,seat,kind,x,y,hp,order,cargo,cargoType,cooldown;... | B id,seat,kind,x,y,hp,order,work;... | E kind,id,seat,x,y,amount;...
    public static class MatchViewText
    {
        public static string Line(IMatchView v, StringBuilder b = null)
        {
            b = b ?? new StringBuilder(4096); b.Length = 0;
            b.Append(v.Tick).Append(' ').Append((int)v.Outcome).Append(" bank=");
            for (int s = 0; s < 2; s++) for (int r = 0; r < 3; r++) { if (s + r > 0) b.Append(','); b.Append(v.Bank(s, r)); }
            b.Append(" used=").Append(v.Used(0)).Append(',').Append(v.Used(1)).Append(" reserved=").Append(v.Reserved(0)).Append(',').Append(v.Reserved(1)).Append(" | U");
            for (int i = 0; i < v.UnitCount; i++)
            {
                var u = v.Unit(i);
                b.Append(' ').Append(u.Id).Append(',').Append(u.Seat).Append(',').Append(u.Kind).Append(',').Append(u.X).Append(',').Append(u.Y).Append(',').Append(u.Hp).Append(',').Append(u.Order)
                    .Append(',').Append(u.Cargo).Append(',').Append(u.CargoType).Append(',').Append(u.Cooldown);
            }
            b.Append(" | B");
            for (int i = 0; i < v.BuildingCount; i++)
            {
                var u = v.Building(i);
                b.Append(' ').Append(u.Id).Append(',').Append(u.Seat).Append(',').Append(u.Kind).Append(',').Append(u.X).Append(',').Append(u.Y).Append(',').Append(u.Hp).Append(',').Append(u.Order).Append(',').Append(u.Work);
            }
            b.Append(" | E");
            var ev = v.Events;
            for (int i = 0; i < ev.Count; i++)
            {
                var e = ev[i]; if (e.Kind == ViewEventKind.OrderRejected) continue; // Quantum only (the oracle keeps no rejection record): not compared
                b.Append(' ').Append(e.Kind).Append(',').Append(e.Id).Append(',').Append(e.Seat).Append(',').Append(e.X).Append(',').Append(e.Y).Append(',').Append(e.Amount);
            }
            return b.ToString();
        }
    }
}

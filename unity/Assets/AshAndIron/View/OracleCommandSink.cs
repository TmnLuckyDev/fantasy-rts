using System;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;

namespace AshAndIron.Game
{
    // AI-249: FirstMatchCommandQueue (AI-223) behind IMatchCommandSink. A MatchOrder is the same data as a MatchCommand (Kind = MatchCommandKind), so this only converts;
    // queueing, push-order drain, seat stamping, recording and callbacks stay in the queue.
    public sealed class OracleCommandSink : IMatchCommandSink
    {
        readonly FirstMatchCommandQueue queue;
        public OracleCommandSink(FirstMatchCommandQueue queue) { this.queue = queue; }
        public int LocalSeat => queue.LocalSeat;
        public int Pending => queue.Pending;

        public void Submit(MatchOrder order, Action<string, string> done = null) => queue.Submit(Of(order), done);

        public void SubmitBatch(MatchOrder[] orders, Action<OrderResult[]> done = null)
        {
            var cmds = new MatchCommand[orders == null ? 0 : orders.Length];
            for (int i = 0; i < cmds.Length; i++) cmds[i] = Of(orders[i]);
            queue.SubmitBatch(cmds, done == null ? (Action<CommandResult[]>)null : rs =>
            {
                var o = new OrderResult[rs.Length];
                for (int i = 0; i < rs.Length; i++) o[i] = new OrderResult { Text = rs[i].text, Reason = rs[i].reason, Gold = rs[i].gold, Wood = rs[i].wood, Stone = rs[i].stone, Buildings = rs[i].buildings };
                done(o);
            });
        }

        public static MatchCommand Of(MatchOrder o) => new MatchCommand(0, 0, (MatchCommandKind)o.Kind, o.Ids, o.X, o.Y, o.Target, o.Extra, o.X2, o.Y2);
    }
}

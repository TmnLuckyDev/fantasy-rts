// AI-249: IMatchCommandSink on Quantum. Same queue semantics as the oracle's FirstMatchCommandQueue (AI-223): Submit queues, Flush (once per frame or tick boundary,
// called by the owner) sends every queued order in push order, each exactly once, and the callback of a batch runs once after its last order. An order is never
// re-sent, even when the session refuses it, so a refusal cannot double an order. A callback may Submit a follow-up: it goes out in the same Flush.
// The result text is "" when the order was handed to the session ("sent"), "send_failed" when the session refused it (FailedTooBig after the split of
// SimCommandSender, a closed command stream). The rule's own verdict arrives later, identical on every client, as ViewEventKind.OrderRejected from QuantumMatchView.
namespace AshAndIron.QuantumSim.View
{
    using System;
    using System.Collections.Generic;
    using AshAndIron.Game.View;
    using Photon.Deterministic;
    using Quantum;

    public sealed class QuantumCommandSink : IMatchCommandSink
    {
        struct Item { public MatchOrder[] Orders; public Action<OrderResult[]> Done; }
        readonly Queue<Item> items = new Queue<Item>();
        readonly Func<DeterministicCommand, DeterministicCommandSendResult> send;
        readonly int budget;
        bool flushing;
        public int LocalSeat { get; }
        public int Pending => items.Count;
        public int Submitted { get; private set; }
        public int Sent { get; private set; }
        public int Failed { get; private set; }

        // `send` is the session's AddCommand for the local player (or an emulator wrapper); `budget` the usable bytes of one command (8,190 in SDK 3.1).
        public QuantumCommandSink(int localSeat, Func<DeterministicCommand, DeterministicCommandSendResult> send, int budget = 8190) { LocalSeat = localSeat; this.send = send; this.budget = budget; }

        public void Submit(MatchOrder order, Action<string, string> done = null) => SubmitBatch(new[] { order }, done == null ? (Action<OrderResult[]>)null : r => done(r[0].Text, r[0].Reason));

        public void SubmitBatch(MatchOrder[] orders, Action<OrderResult[]> done = null)
        {
            if (orders == null || orders.Length == 0) return;
            var copy = new MatchOrder[orders.Length];
            for (int i = 0; i < copy.Length; i++) { copy[i] = orders[i]; copy[i].Ids = orders[i].Ids == null ? new int[0] : (int[])orders[i].Ids.Clone(); }
            items.Enqueue(new Item { Orders = copy, Done = done }); Submitted += copy.Length;
        }

        public void Clear() { items.Clear(); }

        // Returns the number of orders sent to the session.
        public int Flush()
        {
            if (flushing) return 0;
            flushing = true; int n = 0;
            try
            {
                while (items.Count > 0)
                {
                    var it = items.Dequeue(); var rs = new OrderResult[it.Orders.Length];
                    for (int i = 0; i < rs.Length; i++)
                    {
                        var o = it.Orders[i];
                        int parts = SimCommandSender.Send(new SimOrder(o.Kind, o.Ids, o.X, o.Y, o.Target, o.Extra, o.X2, o.Y2), budget, send);
                        if (parts > 0) { rs[i].Text = ""; rs[i].Reason = "sent"; Sent++; n++; } else { rs[i].Text = "send_failed"; rs[i].Reason = "send_failed"; Failed++; }
                    }
                    it.Done?.Invoke(rs);
                }
            }
            finally { flushing = false; }
            return n;
        }
    }
}

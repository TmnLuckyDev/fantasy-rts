using System;

namespace AshAndIron.Game.View
{
    // AI-249: a player order as plain data. Kind is the oracle's MatchCommandKind value and the Quantum SimKind value (same names, same order, 0..19), so an
    // AI-221 script row reads the same on both sides and the HUD builds one order for either rule set.
    public struct MatchOrder
    {
        public int Kind, X, Y, X2, Y2, Target;
        public int[] Ids;
        public string Extra;
        public MatchOrder(int kind, int[] ids = null, int x = 0, int y = 0, int target = 0, string extra = "", int x2 = 0, int y2 = 0)
        { Kind = kind; Ids = ids ?? new int[0]; X = x; Y = y; X2 = x2; Y2 = y2; Target = target; Extra = extra ?? ""; }
    }

    // What the sink reports back for one order. Text "" = accepted by the rule (oracle) or handed to the session (Quantum: a later rejection arrives as a
    // ViewEventKind.OrderRejected event). Gold, Wood, Stone and Buildings are the oracle's values just before the order (a refund is the difference), 0 on Quantum.
    public struct OrderResult
    {
        public string Text, Reason;
        public int Gold, Wood, Stone, Buildings;
    }

    // The single writer of orders (AI-223 semantics): Submit queues, the owner applies the queue once per tick boundary in push order, each order exactly once,
    // and the callback of a batch runs once after its last order. An order is never retried, so a refused order cannot be doubled.
    public interface IMatchCommandSink
    {
        int LocalSeat { get; }
        int Pending { get; }
        void Submit(MatchOrder order, Action<string, string> done = null);
        void SubmitBatch(MatchOrder[] orders, Action<OrderResult[]> done = null);
    }
}

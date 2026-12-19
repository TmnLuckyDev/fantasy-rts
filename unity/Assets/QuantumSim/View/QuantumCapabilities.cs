// AI-250a: which MatchOrder kinds the Quantum world applies today, for IMatchView.Supports (the command card greys the rest). Mirror of the rule bodies in SimCommands.ApplyWorld
// and WorldSim.Issue/IssueGroup: Issue (Gather, Return, Stop, Move, Advance, Attack) and IssueGroup (Gather, Return, Move, Advance, Retreat). Every other kind is answered "not_yet"
// by the command layer. Each family card (AI-238 construction and production, AI-239 passages, AI-243 research, AI-244 heroes, AI-245 ferry) adds its row here in the same
// commit as its rule body; a false answer only greys the button, a true one is still checked by the rule. Plain C#, no engine types.
namespace AshAndIron.QuantumSim.View
{
    public static class QuantumCapabilities
    {
        // SimKind / MatchCommandKind values (same names, same order).
        const int Issue = 0, IssueGroup = 1;
        static readonly string[] SingleOrders = { "Gather", "Return", "Stop", "Move", "Advance", "Attack", "Explore" }; // AI-240
        static readonly string[] GroupOrders = { "Gather", "Return", "Move", "Advance", "Retreat", "Explore" }; // AI-240

        public static bool Supports(int kind, string extra)
        {
            if (kind == Issue) return Has(SingleOrders, extra);
            if (kind == IssueGroup) return Has(GroupOrders, extra);
            return false;
        }

        static bool Has(string[] list, string s) { for (int i = 0; i < list.Length; i++) if (list[i] == s) return true; return false; }
    }
}

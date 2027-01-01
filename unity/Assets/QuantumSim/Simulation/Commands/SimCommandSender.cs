// AI-236: sender side of the FailedTooBig budget. The session accepts a command only if its encoded size fits the command stream (8,192 bytes in SDK 3.1 with the
// default setup; 1,000 consecutive ids encode in 15 bytes, 1,000 descending ids in about 2 KB). If a command is still too big (a smaller configured stream, or
// FailedTooBig from AddCommand) the id list is split in halves and every part is sent in the same tick; the sim applies them in send order. Only the group
// kinds (IssueGroup, Dismiss) may be split: a split group forms its slots per part, which is acceptable for a selection larger than the budget.
namespace Quantum
{
    using System;
    using Photon.Deterministic;

    public static class SimCommandSender
    {
        // `budget` = usable bytes per command (stream capacity minus the wrapper id); `send` is game.AddCommand or an emulator wrapper. Returns the number of commands sent,
        // or -1 when a part that cannot be split is still refused.
        public static int Send(SimOrder o, int budget, Func<DeterministicCommand, DeterministicCommandSendResult> send)
        {
            var c = OrderCommand.Of(o);
            if ((o.Ids == null || o.Ids.Length <= OrderCommand.MaxIds) && c.WireBytes() <= budget)
            {
                var r = send(c);
                if (r == DeterministicCommandSendResult.Success) return 1;
                if (r != DeterministicCommandSendResult.FailedTooBig) return -1;
            }
            bool splittable = (o.Kind == SimKind.IssueGroup || o.Kind == SimKind.Dismiss) && o.Ids != null && o.Ids.Length > 1;
            if (!splittable) return -1;
            int half = o.Ids.Length / 2; var a = new int[half]; var b = new int[o.Ids.Length - half];
            Array.Copy(o.Ids, 0, a, 0, half); Array.Copy(o.Ids, half, b, 0, b.Length);
            var oa = o; oa.Ids = a; var ob = o; ob.Ids = b;
            int na = Send(oa, budget, send), nb = Send(ob, budget, send);
            return na < 0 || nb < 0 ? -1 : na + nb;
        }
    }
}

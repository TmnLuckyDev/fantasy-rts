// AI-226 (Q-3): the scale bot's order plan, shared by the cloud client and the editor bench. `n` units per team (40% workers, then blades), ids ScaleBase(team) + i.
// Every phase is 5 s (100 sim ticks): workers gather, blades in thirds move to different places, attack paired enemy workers or blades, stop, retreat.
// Every second phase a top-up refills the dead so the unit count stays near n.
using System;
using Quantum;

namespace AshAndIron.QuantumSpike
{
    public static class ScalePlan
    {
        public static void Phase(int phase, int slot, int n, Action<SliceCommand> send)
        {
            int nw = n * 2 / 5, nb = n - nw, third = Math.Max(1, nb / 3), me = SliceSim.ScaleBase(slot), foe = SliceSim.ScaleBase(1 - slot), k = phase % 4;
            int ownX = slot == 0 ? 10 : 26, foeX = slot == 0 ? 26 : 10, blade = me + nw;
            void Send(int op, int id, int x, int y, int target, int count) => send(SliceCommand.Of(op, id, x, y, target, count));
            if (phase % 2 == 0) { Send(SliceCommand.OpScale, 0, n, 0, 0, 0); Send(SliceCommand.OpGather, me, 0, 0, 0, nw); }
            if (k == 0) { Send(SliceCommand.OpMove, blade, 17, 12, 0, third); Send(SliceCommand.OpMove, blade + third, foeX, 5, 0, third); Send(SliceCommand.OpMove, blade + 2 * third, ownX, 20, 0, nb - 2 * third); }
            if (k == 1) { Send(SliceCommand.OpAttack, blade, 0, 0, foe + nw, third); Send(SliceCommand.OpAttack, blade + third, 0, 0, foe, Math.Min(third, nw)); }
            if (k == 2) { Send(SliceCommand.OpAttack, blade + 2 * third, 0, 0, foe + nw + third, nb - 2 * third); Send(SliceCommand.OpGather, me, 0, 0, 0, nw); }
            if (k == 3) { Send(SliceCommand.OpStop, blade, 0, 0, 0, third); Send(SliceCommand.OpMove, blade + third, ownX, 13, 0, third); Send(SliceCommand.OpMove, blade + 2 * third, foeX, 13, 0, nb - 2 * third); }
        }
    }
}

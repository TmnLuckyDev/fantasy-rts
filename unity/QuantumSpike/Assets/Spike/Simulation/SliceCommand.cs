// AI-224 (Q-2): the player order as a Quantum DeterministicCommand (SDK 3.1). One command is one order of the oracle's MatchCommand set
// (Issue Move/Attack/Gather/Stop, Build) plus Spawn, which only the scale scenario uses. The seat is the sender's player index, never a field.
namespace Quantum
{
    using Photon.Deterministic;

    public class SliceCommand : DeterministicCommand
    {
        public const int OpMove = SliceSim.Move, OpAttack = SliceSim.Attack, OpGather = SliceSim.Gather, OpBuild = SliceSim.Build, OpStop = SliceSim.Stop, OpSpawn = 9, OpScale = 10;
        public int Op, Id, X, Y, Target, Count; // AI-226: Count > 1 orders the id range [Id, Id + Count) in one command (Attack pairs Target + j); OpScale tops a team up to X units

        public override void Serialize(BitStream stream)
        {
            stream.Serialize(ref Op); stream.Serialize(ref Id); stream.Serialize(ref X); stream.Serialize(ref Y); stream.Serialize(ref Target); stream.Serialize(ref Count);
        }

        public static SliceCommand Of(int op, int id, int x, int y, int target, int count = 0) => new SliceCommand { Op = op, Id = id, X = x, Y = y, Target = target, Count = count };
    }
}

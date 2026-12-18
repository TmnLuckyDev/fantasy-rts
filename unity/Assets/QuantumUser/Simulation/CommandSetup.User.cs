namespace Quantum
{
    using System.Collections.Generic;
    using Photon.Deterministic;

    public static partial class DeterministicCommandSetup
    {
        static partial void AddCommandFactoriesUser(ICollection<IDeterministicCommandFactory> factories, RuntimeConfig gameConfig, SimulationConfig simulationConfig)
        {
            // Add or remove commands to the collection.
            // AI-224 (Q-2): the slice order.
            factories.Add(new SliceCommand());
            // AI-236: the command layer (all order families in one DeterministicCommand).
            factories.Add(new OrderCommand());
        }
    }
}
namespace Quantum
{
    using System;
    using System.Collections.Generic;

    public static partial class DeterministicSystemSetup
    {
        static partial void AddSystemsUser(ICollection<SystemBase> systems, RuntimeConfig gameConfig, SimulationConfig simulationConfig, SystemsConfig systemsConfig)
        {
            // The system collection is already filled with systems coming from the SystemsConfig. 
            // Add or remove systems to the collection: systems.Add(new SystemFoo());
            // AI-224 (Q-2): the spike sim slice (commands, then the 20 Hz step).
            // AI-237: the command dispatch (CommandSystem) runs first for both rule sets, then the slice step or the world step, whichever the RuntimeConfig selects.
            systems.Add(new CommandSystem());
            systems.Add(new SliceSystem());
            systems.Add(new WorldSystem()); // AI-237
        }
    }
}
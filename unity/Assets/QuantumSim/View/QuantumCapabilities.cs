// AI-250a: mirrors the orders with rule bodies in SimCommands.ApplyWorld and WorldSim.Issue/IssueGroup.
// The command card uses this for availability. The simulation still validates each order.
namespace AshAndIron.QuantumSim.View
{
    using Quantum;

    public static class QuantumCapabilities
    {
        static readonly string[] SingleOrders = { "Gather", "Return", "Stop", "Move", "Advance", "Attack", "Repair", "Explore" }; // AI-240
        static readonly string[] GroupOrders = { "Gather", "Return", "Move", "Advance", "Retreat", "Build", "Repair", "Explore", "Board", "Unload", "Split" }; // AI-369: Split

        public static bool Supports(int kind, string extra)
        {
            if (kind == SimKind.Issue) return Has(SingleOrders, extra);
            if (kind == SimKind.IssueGroup) return Has(GroupOrders, extra);
            // AI-238: the same construction order families that SimCommands dispatches.
            switch (kind)
            {
                case SimKind.Build:
                case SimKind.BuildQueued:
                case SimKind.BuildWallLine:
                case SimKind.QueueBuild:
                case SimKind.CancelFoundation:
                case SimKind.Demolish:
                case SimKind.Dismiss:
                case SimKind.CancelNewest:
                case SimKind.ScoutTrain:
                case SimKind.ScoutCancel:
                case SimKind.RallySet:
                case SimKind.RallyClear:
                // AI-242
                case SimKind.UpgradeStructure:
                case SimKind.UpgradeAll:
                case SimKind.UpgradeHall:
                case SimKind.Research:
                case SimKind.Train:
                case SimKind.HeroCast:
                case SimKind.AbilityCast:
                case SimKind.LearnSkill: // AI-301c
                case SimKind.SkillCast:
                case SimKind.KeepTraining: // AI-502
                case SimKind.Surrender: // AI-270
                    return true;
                default:
                    return false;
            }
        }

        static bool Has(string[] list, string s) { for (int i = 0; i < list.Length; i++) if (list[i] == s) return true; return false; }
    }
}

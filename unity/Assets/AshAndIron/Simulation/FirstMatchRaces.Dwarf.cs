namespace AshAndIron.Game.Rules
{
    // AI-161p stub for AI-161a: the Dwarf (Ironbound Clans) Define block, called once from the FirstMatchRaces static constructor after Orc.
    // Empty until AI-161a lands the rows of docs/team/ai-161-races-spec.md section 2: one Define(Dwarf, ...) with one kind per Role in Role order
    // (Mountain Hall, Iron Barracks, Tunnel Pathfinder, Runestone Wall, Siege Cannon, Iron Warship; Heavy 253 gold, Hall 1725 HP armor 6; the shared Support row). Use the Unit(role, producer, ...) override and the pace argument (round(9 * 77 / Phaser speed); siege per D-161-02).
    // While this is empty the race is unregistered: IsRace("dwarf") is false and the lobby does not offer it.
    public static partial class FirstMatchRaces
    {
        static partial void DefineDwarf() { }
    }
}

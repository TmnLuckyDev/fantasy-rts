namespace AshAndIron.Game.Rules
{
    // AI-161p stub for AI-161b: the Elf (Sylvan Covenant) Define block, called once from the FirstMatchRaces static constructor after Orc.
    // Empty until AI-161b lands the rows of docs/team/ai-161-races-spec.md section 3: one Define(Elf, ...) with one kind per Role in Role order
    // (Woodland Scout, Briar Wall, Thorn Ballista, Grove Warship, the Druid (Support) at the Moon Sanctuary (Elite); Heavy 255, Marksman 150; Steady Aim via FirstMatchAbilities.Register). Use the Unit(role, producer, ...) override and the pace argument (round(9 * 77 / Phaser speed); siege per D-161-02).
    // While this is empty the race is unregistered: IsRace("elf") is false and the lobby does not offer it.
    public static partial class FirstMatchRaces
    {
        static partial void DefineElf() { }
    }
}

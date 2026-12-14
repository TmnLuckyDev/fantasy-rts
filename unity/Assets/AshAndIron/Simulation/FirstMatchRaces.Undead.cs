namespace AshAndIron.Game.Rules
{
    // AI-161p stub for AI-161c: the Undead (Hollow Legion) Define block, called once from the FirstMatchRaces static constructor after Orc.
    // Empty until AI-161c lands the rows of docs/team/ai-161-races-spec.md section 4: one Define(Undead, ...) with one kind per Role in Role order
    // (Grave Wisp, Ossuary Wall, Bone Catapult, Dread Warship; Bone Archer at the Crypt (Unit(Role.Ranged, Role.Barracks, ...)), the Necromancer (Support) at the Dark Sanctum (Smithy)). Use the Unit(role, producer, ...) override and the pace argument (round(9 * 77 / Phaser speed); siege per D-161-02).
    // While this is empty the race is unregistered: IsRace("undead") is false and the lobby does not offer it.
    public static partial class FirstMatchRaces
    {
        static partial void DefineUndead() { }
    }
}

using AshAndIron.Game.Rules;
using UnityEngine;

// AI-263 (ruling 3, D-263-01): a trained hero spawns on the first free TS slot cell 2 cells out toward the map centre; workers and soldiers keep the AI-009 search.
//   hero_spawn: each race's hero on both sides lands on (hx +/- 2, hy); a blocked first slot falls to the next; all eight blocked falls back to the nearest free cell.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyHeroSpawn(System.Text.StringBuilder keys)
    {
        string line = "";
        foreach (var race in new[] { FirstMatchRaces.Human, FirstMatchRaces.Orc, FirstMatchRaces.Dwarf, FirstMatchRaces.Elf, FirstMatchRaces.Undead })
        foreach (int side in new[] { 0, 1 })
        {
            var s = RaceArena(side == 0 ? race : FirstMatchRaces.Human, side == 0 ? FirstMatchRaces.Orc : race);
            for (int i = 0; i < 6; i++) s.bank[i] = 5000;
            int hallId = side == 0 ? 1 : 7; var hall = FirstMatchSimulation.Find(s, hallId) ?? s.buildings.Find(b => b.id == hallId);
            string hero = FirstMatchRaces.Kind(race, Role.Vanguard);
            Equal("", FirstMatchTroops.Train(s, side, hallId, hero, out var why), "hero_spawn: " + race + " queues " + why);
            True(FirstMatchSimulation.TrySpawnCell(s, hall, out var cell), "hero_spawn: a cell");
            int f = side == 0 ? 1 : -1; Equal(hall.x + 2 * f, cell.x, "hero_spawn: " + race + " side " + side + " x"); Equal(hall.y, cell.y, "hero_spawn: " + race + " side " + side + " y");
            line += " " + race + side + "=" + (cell.x - hall.x) + "," + (cell.y - hall.y);
            if (race == FirstMatchRaces.Human)
            {
                var b = FirstMatchSimulation.Add(s, 90, 1 - side, "Footman", hall.x + 2 * f, hall.y, 96); True(FirstMatchSimulation.TrySpawnCell(s, hall, out cell), "hero_spawn: second slot");
                Equal(hall.x + 2 * f, cell.x, "hero_spawn: second slot x"); Equal(hall.y + 1, cell.y, "hero_spawn: second slot y");
                int[] dx = { 2, 2, 1, 1, -1, -1, -2 }, dy = { 1, -1, 2, -2, 2, -2, 0 };
                for (int i = 0; i < 7; i++) FirstMatchSimulation.Add(s, 91 + i, 1 - side, "Footman", hall.x + dx[i] * f, hall.y + dy[i], 96);
                True(FirstMatchSimulation.TrySpawnCell(s, hall, out cell), "hero_spawn: fallback cell");
                True(System.Math.Abs(cell.x - hall.x) <= 1 && System.Math.Abs(cell.y - hall.y) <= 1, "hero_spawn: the nearest-free search takes over, " + cell.x + "," + cell.y);
                line += " fallback" + side + "=" + (cell.x - hall.x) + "," + (cell.y - hall.y);
            }
        }
        Debug.Log("AI263_HERO_SPAWN offsets_from_hall:" + line);
        keys.Append(" hero_spawn=1");
    }
}

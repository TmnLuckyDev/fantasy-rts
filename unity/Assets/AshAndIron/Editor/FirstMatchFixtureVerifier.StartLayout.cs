using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-393 start_layout: on every map, both seats and all five races the start units stand where the player can see and tap them: none under the Hall's drawing (atlas or
// default art), soldiers with a free cell between them, everyone on open ground, the door and default rally cells free, both seats the same walk to gold, wood and
// stone, the first gold delivery as before, and the Quantum world (WorldSim) places the same units on the same cells.
public static partial class FirstMatchFixtureVerifier
{
    // The workers' cells before AI-393 (worker number, offset from the own Hall), for the delivery timing comparison.
    static readonly int[] OldSkirmishWorkers = { 2, -1, 1, 3, 0, 2, 4, 1, 2 }, OldFirstLandWorkers = { 2, -1, -3, 3, -1, 3, 4, 2, 2 };

    static void VerifyStartLayout(System.Text.StringBuilder keys)
    {
        string[] races = { MatchSetup.Human, MatchSetup.Orc, "dwarf", "elf", "undead" };
        var worldType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Quantum.WorldSim")).FirstOrDefault(t => t != null);
        var navType = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("Quantum.WorldNav")).FirstOrDefault(t => t != null);
        True(worldType != null && navType != null, "start_layout: the Quantum world rules are loaded");
        var timing = new System.Text.StringBuilder("AI393_TIMING first gold delivery ticks old>new");
        foreach (var map in FirstMatchMaps.Selectable)
        {
            bool firstLand = map == FirstMatchSettings.FirstLand;
            for (int r = 0; r < races.Length; r++)
            {
                var setup = new MatchSetup { playerRace = races[r], opponentRace = races[(r + 1) % races.Length] };
                var s = FirstMatchSimulation.NewMatch(setup, firstLand ? null : FirstMatchSetup.SkirmishFor(map));
                Equal(map, s.settings.map, "start_layout: the map starts");
                StartSeat(s, 0, map); StartSeat(s, 1, map);
                // Both seats walk the same distances (within one cell), matched in id order of the workers.
                for (int res = 0; res < 3; res++)
                {
                    var a = StartWalks(s, 0, res); var b = StartWalks(s, 1, res);
                    Equal(a.Count, b.Count, "start_layout: " + map + " worker count");
                    for (int i = 0; i < a.Count; i++) True(a[i] >= 0 && Math.Abs(a[i] - b[i]) <= 1, "start_layout: " + map + " resource " + res + " walk seat 0 " + a[i] + " seat 1 " + b[i]);
                }
                // Offline equals WorldSim.
                var rows = (List<int[]>)(firstLand ? worldType.GetMethod("FirstLandStart").Invoke(null, null)
                    : worldType.GetMethod("SkirmishStart").Invoke(null, new[] { navType.GetMethod("Get").Invoke(null, new[] { navType.GetMethod("IndexOf").Invoke(null, new object[] { map }) }) }));
                Equal(string.Join(" ", s.units.OrderBy(u => u.id).Select(u => u.id + ":" + u.team + ":" + (int)FirstMatchRaces.RoleOf(u.kind) + "@" + u.x + "," + u.y)),
                    string.Join(" ", rows.Select(v => v[0] + ":" + v[1] + ":" + v[2] + "@" + v[3] + "," + v[4])), "start_layout: " + map + " offline equals WorldSim");
            }
            // The first gold delivery, three workers sent to gold, from the old cells and from the new ones. One order per worker keeps its ticks. A group
            // gather's standing cells broke ties the same way for both seats until AI-408 (the seats differed by up to 17 ticks), so against the old cells the
            // two seats together stay close to the old cells and no seat moves more than two cells' walk. With AI-408's shorter-haul stands the old cells would pay
            // Ashford's first group load at 148 for both seats against 157 now (157 on both seats before AI-408 too), hence the 18. seat_fairness compares the seats.
            int oldSum = 0, nowSum = 0;
            for (int team = 0; team < 2; team++)
            {
                int old = FirstGold(map, team, true, false), now = FirstGold(map, team, false, false), oldGroup = FirstGold(map, team, true, true), nowGroup = FirstGold(map, team, false, true);
                timing.Append(" " + map + "/" + team + " single=" + old + ">" + now + " group=" + oldGroup + ">" + nowGroup); oldSum += oldGroup; nowSum += nowGroup;
                True(Math.Abs(now - old) <= 4, "start_layout: " + map + " seat " + team + " first gold delivery " + old + " before, " + now + " now");
                True(Math.Abs(nowGroup - oldGroup) <= 17, "start_layout: " + map + " seat " + team + " first group delivery " + oldGroup + " before, " + nowGroup + " now");
            }
            True(Math.Abs(nowSum - oldSum) <= 18, "start_layout: " + map + " both seats' group delivery " + oldSum + " before, " + nowSum + " now");
        }
        Debug.Log(timing.ToString());
        keys.Append(" start_layout=1");
    }

    static MatchUnit StartHall(MatchState s, int team) => s.units.Find(u => u.team == team && FirstMatchSimulation.IsHeadquarters(u));

    static List<int> StartWalks(MatchState s, int team, int resource)
    {
        FirstMatchSimulation.DepositFor(s, team, resource, out int gx, out int gy);
        return s.units.Where(u => u.team == team && FirstMatchSimulation.IsWorker(u)).OrderBy(u => u.id).Select(u => FirstMatchTerrain.Distance(s, u.x, u.y, gx, gy)).ToList();
    }

    static void StartSeat(MatchState s, int team, string map)
    {
        var hall = StartHall(s, team); string at = "start_layout: " + map + " " + FirstMatchRaces.RaceOf(s, team) + " seat " + team + " ";
        var own = s.units.Where(u => u.team == team && u != hall).ToList();
        var drawn = new[] { HallRect(s, hall, true), HallRect(s, hall, false) };
        float sin = Mathf.Sin(68f * Mathf.Deg2Rad), cos = Mathf.Cos(68f * Mathf.Deg2Rad);
        foreach (var u in own)
        {
            float feet = (u.y - hall.y) * sin + .18f * cos;
            var body = Rect.MinMaxRect(u.x - hall.x - .4f, feet, u.x - hall.x + .4f, feet + 1.2f);
            foreach (var d in drawn) False(d.Overlaps(body), at + u.kind + " #" + u.id + " at " + (u.x - hall.x) + "," + (u.y - hall.y) + " is under the Hall's drawing " + d);
            True(FirstMatchTerrain.IsPassable(s, u.x, u.y) && FirstMatchDeposits.TileResource(s, u.x, u.y) < 0 && !s.units.Exists(v => v != u && v.x == u.x && v.y == u.y), at + "#" + u.id + " stands on open ground alone");
            Equal("Idle", u.order, at + "#" + u.id + " is idle");
        }
        var soldiers = own.Where(u => !FirstMatchSimulation.IsWorker(u)).ToList();
        foreach (var a in soldiers) foreach (var b in soldiers)
            True(a == b || Math.Max(Math.Abs(a.x - b.x), Math.Abs(a.y - b.y)) >= 2, at + "soldiers #" + a.id + " and #" + b.id + " have a free cell between them");
        int facing = hall.x < FirstMatchTerrain.Width(s) / 2 ? 1 : -1;
        True(FirstMatchSimulation.TryHeroSlot(s, hall, out var door) && door.x == hall.x + 2 * facing && door.y == hall.y, at + "the door cell is free");
        bool human = FirstMatchTwoSeats.HumanSeat(s, team); // AI-497: a player's soldiers gather in front of the Hall
        True(FirstMatchSpread.DefaultRally(s, hall, out int rx, out int ry) && rx == hall.x + (human ? FirstMatchSpread.MusterAhead : FirstMatchSpread.RallyAhead) * facing && ry == hall.y - (human ? FirstMatchSpread.MusterBelow : 0) && !own.Exists(u => u.x == rx && u.y == ry), at + "the default rally cell is free");
        if (map == FirstMatchSettings.FirstLand) return; // the tutorial layout keeps each worker by its own resource
        FirstMatchSimulation.DepositFor(s, team, 0, out int gx, out _);
        var workers = own.Where(FirstMatchSimulation.IsWorker).ToList();
        foreach (var w in workers)
        {
            Equal(Math.Sign(gx - hall.x), Math.Sign(w.x - hall.x), at + "worker #" + w.id + " stands on the gold side");
            True(workers.Exists(o => o != w && Math.Max(Math.Abs(o.x - w.x), Math.Abs(o.y - w.y)) <= 1), at + "worker #" + w.id + " stands with the others");
        }
    }

    // The Hall's drawn rect in camera-plane units around its cell (camera pitched 68 degrees, looking north): the atlas sprite or the default art.
    static Rect HallRect(MatchState s, MatchUnit hall, bool atlas)
    {
        float cos = Mathf.Cos(68f * Mathf.Deg2Rad), scale, lift; Sprite sprite;
        if (atlas) { var race = FirstMatchRaces.RaceOf(s, hall.team); sprite = FirstMatchAtlasArt.BuildingIdle(hall.kind, race); scale = FirstMatchAtlasArt.BuildingSc(hall.kind, race); lift = FirstMatchAtlasArt.FootHeight; }
        else { sprite = FirstMatchKindArt.Build(hall.kind, FirstMatchKindArt.RaceOf(hall, s), 0, hall.team, hall.team); scale = 1.8f; lift = 1.35f; }
        True(sprite != null, "start_layout: " + hall.kind + " has its " + (atlas ? "atlas" : "default") + " sprite");
        var b = sprite.bounds; float y = (.18f + lift) * cos;
        return Rect.MinMaxRect(b.min.x * scale, y + b.min.y * scale, b.max.x * scale, y + b.max.y * scale);
    }

    static int FirstGold(string map, int team, bool old, bool group)
    {
        bool firstLand = map == FirstMatchSettings.FirstLand;
        var s = FirstMatchSimulation.NewMatch(new MatchSetup { computerSeat1 = false }, firstLand ? null : FirstMatchSetup.SkirmishFor(map));
        var hall = StartHall(s, team); var cells = firstLand ? OldFirstLandWorkers : OldSkirmishWorkers;
        var ids = s.units.Where(u => u.team == team && FirstMatchSimulation.IsWorker(u)).OrderBy(u => u.id).Select(u => u.id).ToArray();
        if (old)
            for (int i = 0; i < 3; i++)
            {   // seat 1 was the point mirror on a map and the x mirror on First Land
                var u = FirstMatchSimulation.Find(s, ids[i]); int dir = team == 0 ? 1 : -1;
                u.x = hall.x + cells[i * 3 + 1] * dir; u.y = hall.y + cells[i * 3 + 2] * (firstLand ? 1 : dir); u.targetX = u.x; u.targetY = u.y;
            }
        FirstMatchSimulation.DepositFor(s, team, 0, out int gx, out int gy);
        int tapped = FirstMatchDeposits.Key(gx, gy) + 1;
        if (group) Equal("", FirstMatchSimulation.IssueGroup(s, team, ids, "Gather", 0, 0, out _, tapped), "start_layout: the group gather is taken");
        else foreach (var id in ids) Equal("", FirstMatchSimulation.Issue(s, team, id, "Gather", 0, 0, tapped), "start_layout: the gather order is taken");
        int start = s.bank[team * 3];
        for (int t = 1; t <= 600; t++) { FirstMatchSimulation.Step(s, NoThink); if (s.bank[team * 3] > start) return t; }
        return -1000;
    }
}

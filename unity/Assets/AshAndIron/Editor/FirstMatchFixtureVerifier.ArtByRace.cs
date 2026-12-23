using System.Collections;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-400b art_by_race: building art is chosen by (kind, race of the owning seat). Every race resolves a Settlement and a wall of its own (and the Human its
// Stables), in both seats, through the ghost, construction, damage, rubble and portrait; a missing atlas and ?art=classic keep the classic art.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyArtByRace(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // load timings must not reach the pins
        var loaded = (IDictionary)typeof(FirstMatchAtlasArt).GetField("loaded", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetValue(null);
        try
        {
            FirstMatchAtlasArt.Force(true); ArtByRaceTable();
            var races = FirstMatchRaces.AllRaceIds;
            for (var i = 0; i < races.Length; i++) ArtByRaceSeats(races[i], races[(i + 1) % races.Length]);
            ArtByRaceMissing(loaded);
            FirstMatchAtlasArt.Force(false);
            foreach (var race in races) True(!FirstMatchAtlasArt.HasBuilding("Settlement", race), "art_by_race: classic draws no painted Settlement for " + race);
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" art_by_race=1");
    }

    static string ArtPiece(string race, string piece) => (race == "human" ? "" : race + "_") + piece;

    static void ArtByRaceTable()
    {
        var seen = new HashSet<Texture>();
        foreach (var race in FirstMatchRaces.AllRaceIds)
            foreach (var (role, piece) in new[] { (Role.Settlement, "settlement"), (Role.Wall, "wall") })
            {
                var kind = FirstMatchRaces.Kind(race, role);
                True(FirstMatchAtlasArt.HasBuilding(kind, race), "art_by_race: " + race + " " + kind + " is painted");
                var sprite = FirstMatchAtlasArt.BuildingIdle(kind, race);
                Equal(ArtPiece(race, piece) + "_atlas", sprite.texture.name, "art_by_race: the atlas of " + race + " " + kind);
                True(seen.Add(sprite.texture), "art_by_race: " + race + " " + kind + " is its own");
            }
        Equal("stables_atlas", FirstMatchAtlasArt.BuildingIdle("Stables", "human").texture.name, "art_by_race: Stables");
        True(!FirstMatchAtlasArt.HasBuilding("Stables", "orc") && !FirstMatchAtlasArt.HasBuilding("Town Hall", "orc") && !FirstMatchAtlasArt.HasBuilding("Runestone Wall", "human"), "art_by_race: another race's kind has no atlas");
    }

    // A wall and a Settlement for each seat (and Human Stables), in a real view pass: the atlas follows the owner, never the local seat.
    static void ArtByRaceSeats(string player, string opponent)
    {
        var s = ArtMatch(player, opponent);
        var hall = ArtHall(s);
        var added = new List<(MatchUnit unit, string piece)>();
        for (var team = 0; team < 2; team++)
        {
            var race = FirstMatchRaces.RaceOf(s, team); var dy = team == 0 ? 3 : -3;
            void Add(string kind, string piece, int dx) { var u = new MatchUnit { id = s.nextId++, kind = kind, team = team, x = hall.x + dx, y = hall.y + dy, hp = 100, order = "Idle" }; s.buildings.Add(u); added.Add((u, piece)); }
            Add(FirstMatchRaces.Kind(race, Role.Wall), "wall", -3);
            Add(FirstMatchRaces.Kind(race, Role.Settlement), "settlement", 1);
            if (race == "human") Add("Stables", "stables", 5);
        }
        using (var stage = new TouchStage(s))
        {
            foreach (var order in new[] { "Idle", "Building" })
            {
                foreach (var (u, _) in added) u.order = order;
                stage.Frame(hall, 25f);
                var views = stage.P.Get<Dictionary<int, GameObject>>("views");
                var art = stage.P.Get<AshAndIronPresentation>("presentation");
                foreach (var (u, piece) in added)
                {
                    var race = FirstMatchRaces.RaceOf(s, u.team); var want = ArtPiece(race, piece) + "_atlas";
                    if (!views.TryGetValue(u.id, out var view) || !view.activeSelf) { True(u.team != 0, "art_by_race: the own " + u.kind + " is drawn"); continue; }
                    var sprite = view.transform.Find("painted sprite").GetComponent<SpriteRenderer>().sprite;
                    Equal(want, sprite.texture.name, "art_by_race: " + order + " " + u.kind + " of seat " + u.team);
                    True(sprite.name.StartsWith(order == "Building" ? "c" : "d") || sprite.name.StartsWith("idle"), "art_by_race: state of " + u.kind + ", got " + sprite.name);
                    True(art.Portrait(u) != null && art.Portrait(u).name == "ai302f-portrait " + ArtPiece(race, piece), "art_by_race: portrait of " + race + " " + u.kind);
                }
            }
            // The death ghost: the last damage state, then the rubble, both from the owner's atlas.
            var ghost = new GameObject("art_by_race ghost"); var sr = ghost.AddComponent<SpriteRenderer>();
            try
            {
                foreach (var (u, piece) in added)
                {
                    if (!FirstMatchAtlasArt.TryBuildingDeath(u.id, u.kind, out var index, out var scale)) { True(u.team != 0, "art_by_race: the own " + u.kind + " leaves a painted ghost"); continue; }
                    var want = ArtPiece(FirstMatchRaces.RaceOf(s, u.team), piece) + "_atlas";
                    foreach (var rubble in new[] { false, true })
                    {
                        FirstMatchAtlasArt.PaintBuildingGhost(sr, index, u.team, rubble);
                        True(scale > 0f && sr.sprite.texture.name == want && sr.sprite.name.StartsWith(rubble ? "rubble" : "d"), "art_by_race: ghost of " + u.kind + ", got " + sr.sprite.texture.name + " " + sr.sprite.name);
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(ghost); }
        }
    }

    static void ArtByRaceMissing(IDictionary loaded)
    {
        var had = loaded.Contains("orc_wall") ? loaded["orc_wall"] : null; var was = loaded.Contains("orc_wall");
        try
        {
            loaded["orc_wall"] = null; // what Load leaves behind for a missing file
            True(!FirstMatchAtlasArt.HasBuilding("Wall", "orc") && FirstMatchAtlasArt.BuildingIdle("Wall", "orc") == null, "art_by_race: a missing atlas keeps the classic art");
            True(FirstMatchAtlasArt.HasBuilding("Wall", "human"), "art_by_race: the Human wall is unaffected");
        }
        finally { if (was) loaded["orc_wall"] = had; else loaded.Remove("orc_wall"); }
    }
}

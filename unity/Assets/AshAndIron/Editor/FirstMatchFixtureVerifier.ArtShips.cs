using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-400d art_ships: the Orc scout and siege engine, the Dwarf cannon and pathfinder, every ship and harbour and the build-list icons wear the painted art of
// the owning seat's race; a ship lies on its own ripple; a painted harbour burns no flames; a gold worker leaving the mine fades as the painted worker (AI-421).
public static partial class FirstMatchFixtureVerifier
{
    public static void RunArtShips() { var k = new StringBuilder(); VerifyArtShips(k); Debug.Log("AI400D_ART_SHIPS_SUCCEEDED" + k); } // quick entry for this card alone

    static void VerifyArtShips(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // load timings must not reach the pins
        try
        {
            FirstMatchAtlasArt.Force(true);
            ArtShipPreload();
            ArtShipViews(MatchSetup.Orc, "dwarf");
            ArtShipViews("elf", MatchSetup.Human);
            ArtShipViews("undead", MatchSetup.Orc);
            ArtBuildIcons();
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" art_ships=1");
    }

    // The atlas prefix of each new unit, by the race that owns it.
    static readonly (string race, string kind, string prefix)[] ArtShipUnits = {
        ("human", "Scout", "scout"), ("human", "Siege Engine", "siege"), ("human", "Transport Ship", "hu_transport"), ("human", "Warship", "hu_warship"),
        ("orc", "Scout", "orc_scout"), ("orc", "Siege Engine", "orc_siege"), ("orc", "Transport Ship", "orc_transport"), ("orc", "Warship", "orc_warship"),
        ("dwarf", "Siege Cannon", "dw_cannon"), ("dwarf", "Tunnel Pathfinder", "dw_pathfinder"), ("dwarf", "Transport Ship", "dw_transport"), ("dwarf", "Iron Warship", "dw_warship"),
        ("elf", "Transport Ship", "el_transport"), ("elf", "Grove Warship", "el_warship"),
        ("undead", "Transport Ship", "un_transport"), ("undead", "Dread Warship", "un_warship") };

    static IDictionary ArtLoaded => (IDictionary)typeof(FirstMatchAtlasArt).GetField("loaded", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);

    // Harbours, ships and the Orc siege engine are not read ahead: the first harbour queues its race's three atlases, a match that already holds one reads
    // them at once, and the next match without one lets them go. The build list's harbour picture is there all along.
    static void ArtShipPreload()
    {
        var loaded = ArtLoaded; loaded.Clear();
        FirstMatchAtlasArt.Force(true); FirstMatchSeatColour.Observe(ArtMatch(MatchSetup.Human, MatchSetup.Orc)); FirstMatchAtlasArt.Preload("human", "orc");
        bool None() => !loaded.Contains("harbor") && !loaded.Contains("orc_harbor") && !loaded.Contains("hu_transport") && !loaded.Contains("orc_warship") && !loaded.Contains("orc_siege");
        True(loaded.Contains("orc_scout") && None(), "art_ships: nothing for the sea or the siege engine is read ahead");
        var icon = FirstMatchRuntime.PaintedBuildIcon("human", "Harbor");
        True(icon != null && None(), "art_ships: the build list shows the harbour without its atlas");
        var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc); FirstMatchAtlasArt.Demand(s); True(None(), "art_ships: a match without a harbour");
        var port = new MatchUnit { id = s.nextId++, kind = "Harbor", team = 0, x = 4, y = 4, hp = 100, order = "Building" };
        s.buildings.Add(port); FirstMatchAtlasArt.Demand(s); True(None(), "art_ships: placing only queues");
        for (var i = 0; i < 3; i++) FirstMatchAtlasArt.Frame();
        True(loaded.Contains("harbor") && loaded.Contains("hu_transport") && loaded.Contains("hu_warship") && !loaded.Contains("orc_harbor") && !loaded.Contains("orc_siege"), "art_ships: the first harbour reads its race's sea atlases");
        var next = ArtMatch(MatchSetup.Human, MatchSetup.Orc); FirstMatchAtlasArt.Demand(next);
        True(None() && ReferenceEquals(icon, FirstMatchRuntime.PaintedBuildIcon("human", "Harbor")), "art_ships: the next match lets them go and keeps the picture");
        var saved = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
        saved.units.Add(new MatchUnit { id = saved.nextId++, kind = "Warship", team = 1, x = 4, y = 4, hp = 100, order = "Idle" });
        saved.units.Add(new MatchUnit { id = saved.nextId++, kind = "Siege Engine", team = 1, x = 5, y = 4, hp = 100, order = "Idle" });
        FirstMatchAtlasArt.Demand(saved);
        True(loaded.Contains("orc_harbor") && loaded.Contains("orc_transport") && loaded.Contains("orc_warship") && loaded.Contains("orc_siege") && !loaded.Contains("harbor"), "art_ships: a loaded match reads what it holds at once");

        // The water strip is drawn only with water toward the camera.
        int wx = -1, wy = -1;
        for (var y = 1; y < FirstMatchTerrain.Height(saved) && wx < 0; y++) for (var x = 0; x < FirstMatchTerrain.Width(saved) && wx < 0; x++)
            if (FirstMatchTerrain.IsWater(saved, x, y - 1) && !FirstMatchTerrain.IsWater(saved, x, y)) { wx = x; wy = y; }
        True(wx >= 0 && !FirstMatchAtlasArt.DryPort(saved, "War Port", wx, wy) && FirstMatchAtlasArt.DryPort(saved, "War Port", 4, 4) && !FirstMatchAtlasArt.DryPort(saved, "War Barracks", 4, 4), "art_ships: which harbours are dry");
        foreach (var race in FirstMatchRaces.AllRaceIds)
        {
            var kind = FirstMatchRaces.Kind(race, Role.Port);
            var wet = FirstMatchAtlasArt.BuildingIdle(kind, race); var dry = FirstMatchAtlasArt.BuildingIdle(kind, race, true);
            True(!wet.name.EndsWith("-dry") && dry.name.EndsWith("-dry") && dry.rect.height == wet.rect.height - (wet.bounds.min.y < 0 ? 15 : 0) && dry.bounds.min.y > wet.bounds.min.y, "art_ships: the dry " + kind + " is cut above the strip");
        }
    }

    static void ArtShipViews(string player, string opponent)
    {
        var s = ArtMatch(player, opponent);
        var hall = ArtHall(s);
        var units = new List<(MatchUnit unit, string prefix)>(); var ports = new List<MatchUnit>();
        for (var team = 0; team < 2; team++)
        {
            var race = FirstMatchRaces.RaceOf(s, team); var dx = -5;
            foreach (var row in ArtShipUnits)
            {
                if (row.race != race) continue;
                var u = new MatchUnit { id = s.nextId++, kind = row.kind, team = team, x = hall.x + (dx += 2), y = hall.y + (team == 0 ? 3 : -3), hp = FirstMatchRaces.Of(row.kind).Hp, order = "Idle" };
                s.units.Add(u); units.Add((u, row.prefix));
            }
            var port = new MatchUnit { id = s.nextId++, kind = FirstMatchRaces.Kind(race, Role.Port), team = team, x = hall.x + 6, y = hall.y + (team == 0 ? 2 : -2), hp = 100, order = "Ready" };
            s.buildings.Add(port); ports.Add(port);
        }
        using (var stage = new TouchStage(s))
        {
            stage.Frame(hall, 25f);
            var views = stage.P.Get<Dictionary<int, GameObject>>("views");
            var art = stage.P.Get<AshAndIronPresentation>("presentation");
            foreach (var (u, prefix) in units)
            {
                if (!views.TryGetValue(u.id, out var view) || !view.activeSelf) { True(u.team != 0, "art_ships: the own " + u.kind + " is drawn"); continue; }
                var what = "art_ships: " + FirstMatchRaces.RaceOf(s, u.team) + " " + u.kind;
                var body = view.transform.Find("painted sprite");
                Equal(prefix + "_atlas", body.GetComponent<SpriteRenderer>().sprite.texture.name, what);
                var ripple = body.Find("water shadow");
                if (FirstMatchRaces.IsShip(u.kind))
                {
                    var shown = body.GetComponent<SpriteRenderer>(); var across = shown.sprite.bounds.size.x * body.localScale.x;
                    True(across > 1.2f && across <= 2.2f, what + " is about two cells wide at most, got " + across.ToString("0.00"));
                    True(ripple != null && ripple.GetComponent<SpriteRenderer>().sprite.texture.name == prefix + "_shadow" && view.transform.Find("contact shadow") == null, what + " lies on its own ripple, no land ellipse");
                    Equal(FirstMatchAtlasArt.ShipRingWidth, view.transform.Find("selection ring").localScale.x, what + " ring round the hull");
                }
                else True(ripple == null && view.transform.Find("contact shadow") != null, what + " stands on the ground");
                True(art.Portrait(u) != null && art.Portrait(u).name == "ai302f-portrait " + prefix, what + " portrait");
            }
            foreach (var port in ports)
                if (views.TryGetValue(port.id, out var view) && view.activeSelf)
                    Equal((FirstMatchRaces.RaceOf(s, port.team) == "human" ? "" : FirstMatchRaces.RaceOf(s, port.team) + "_") + "harbor_atlas", view.transform.Find("painted sprite").GetComponent<SpriteRenderer>().sprite.texture.name, "art_ships: " + port.kind);
            // A damaged painted harbour burns no flames; the Hall beside it, as damaged, still does.
            var fx = (FirstMatchCombatFx)typeof(AshAndIronPresentation).GetField("fx", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(art);
            art.ObserveCombat(s); art.UpdateTransient(); Equal(0, fx.ActiveFlames, "art_ships: a damaged painted harbour has no flames");
            var full = hall.hp; hall.hp = 100; s.tick++; art.ObserveCombat(s); art.UpdateTransient(); Equal(3, fx.ActiveFlames, "art_ships: a damaged Hall still burns"); hall.hp = full;
            // A dead unit plays the death clip of the atlas it was drawn from.
            var (gone, from) = units[0];
            True(FirstMatchAtlasArt.TryDeath(gone.id, gone.kind, out var face, out var index, out var scale) && scale > 0f, "art_ships: death of " + gone.kind);
            var ghost = new GameObject("art_ships ghost");
            try { var sr = ghost.AddComponent<SpriteRenderer>(); FirstMatchAtlasArt.PaintDeath(sr, index, face, gone.team, .1f); Equal(from + "_atlas", sr.sprite.texture.name, "art_ships: death clip of " + gone.kind); }
            finally { UnityEngine.Object.DestroyImmediate(ghost); }
            ArtMineExit(s, stage, art, views);
        }
    }

    // AI-421: the first ticks out of the mine draw the painted worker, faded, not the classic sprite.
    static void ArtMineExit(MatchState s, TouchStage stage, AshAndIronPresentation art, Dictionary<int, GameObject> views)
    {
        var worker = s.units.Find(u => u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsWorker(u));
        worker.order = "Gather"; worker.resource = 0; worker.cargoType = 0; worker.cargo = 10; worker.harvestSite = FirstMatchDeposits.Key(worker.x + 1, worker.y) + 1;
        var view = views[worker.id];
        art.UpdateEntity(view, worker, false, true, new Vector2(worker.x, worker.y), 0f, false, 20.9f);
        var renderer = view.transform.Find("painted sprite").GetComponent<SpriteRenderer>();
        True(renderer.enabled && renderer.color.a > .025f && renderer.color.a < .35f, "art_ships: the worker is mid-fade, alpha " + renderer.color.a);
        True(renderer.sprite.texture.name.EndsWith("_atlas") && renderer.sharedMaterial.name.StartsWith("TeamSprite "), "art_ships: the fading worker is painted, got " + renderer.sprite.texture.name);
    }

    static void ArtBuildIcons()
    {
        foreach (var race in FirstMatchRaces.AllRaceIds)
            foreach (var kind in FirstMatchSheet.BuildKinds(race))
            {
                FirstMatchAtlasArt.Force(true);
                var icon = FirstMatchRuntime.PaintedBuildIcon(race, kind);
                True(icon != null && icon.name.StartsWith("ai302f-portrait "), "art_ships: build icon of " + race + " " + kind);
                True(ReferenceEquals(icon, FirstMatchRuntime.PaintedBuildIcon(race, kind)), "art_ships: the icon of " + race + " " + kind + " is cached");
                FirstMatchAtlasArt.Force(false);
                True(FirstMatchRuntime.PaintedBuildIcon(race, kind) == null, "art_ships: classic keeps the classic icon of " + race + " " + kind);
            }
        FirstMatchAtlasArt.Force(true);
    }
}

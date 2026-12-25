using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-410 builder_visible: in the painted art a worker who builds or repairs at its own site is seen from every side. The measure is the uncovered share of
// the worker's drawn pixels: the opaque texels of its sprite that no building drawn after it covers with an opaque texel. Required: at least 0.99, for every
// race, at a Farm and a Barracks (building from N, S, E and W, repairing from the four corners) and at the Hall (repairing). A building nearer the camera still
// covers the worker, a tap on the drawn worker selects it, the construction bar crosses neither, and the classic art is not touched.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunBuilderView() { var k = new StringBuilder(); VerifyBuilderView(k); Debug.Log("AI410_BUILDER_VIEW_SUCCEEDED" + k); } // quick entry for this card alone

    static void VerifyBuilderView(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // runtime lines must not reach the pins
        var measured = new List<string>();
        try
        {
            FirstMatchAtlasArt.Force(true);
            foreach (var race in FirstMatchRaces.AllRaceIds) BuilderViewRace(race, measured);
            FirstMatchAtlasArt.Force(false);
            BuilderViewClassic();
        }
        finally { FirstMatchBuilderView.Off = false; FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        foreach (var line in measured) Debug.Log("ART410 " + line);
        keys.Append(" builder_visible=1");
    }

    static MatchUnit ViewUnit(MatchState s, string kind, int x, int y, string order)
    {
        var u = new MatchUnit { id = s.nextId++, team = 0, kind = kind, x = x, y = y, targetX = x, targetY = y, order = order };
        u.hp = FirstMatchCombatFx.MaxHp(u); return u;
    }

    static SpriteRenderer ViewSprite(TouchStage stage, int id) => stage.P.Get<Dictionary<int, GameObject>>("views")[id].transform.Find("painted sprite").GetComponent<SpriteRenderer>();

    // The opaque texel of a drawn sprite under a screen point, by the runtime's own test.
    static bool ViewOpaque(TouchStage stage, SpriteRenderer sr, Vector2 screen)
    {
        var args = new object[] { sr, screen, 0, 0 };
        return (bool)stage.P.Ret("TexelAt", args) && FirstMatchSpriteAlpha.Opaque(sr.sprite, (int)args[2], (int)args[3]);
    }

    static bool ViewOver(SpriteRenderer a, SpriteRenderer b) => a.sortingOrder != b.sortingOrder ? a.sortingOrder > b.sortingOrder : a.transform.position.z < b.transform.position.z;

    // Uncovered share of the worker against these buildings; `spot` is an uncovered opaque point nearest the middle of the body.
    static float ViewShare(TouchStage stage, MatchUnit worker, out Vector2 spot, params MatchUnit[] buildings)
    {
        var body = ViewSprite(stage, worker.id); var area = FirstMatchTapPick.DrawnRect(stage.Cam, body);
        var covers = new List<SpriteRenderer>();
        foreach (var b in buildings) { var sr = ViewSprite(stage, b.id); if (ViewOver(sr, body)) covers.Add(sr); }
        int drawn = 0, free = 0; spot = area.center; float near = float.MaxValue;
        for (var y = area.yMin + 1f; y < area.yMax; y += 2f) for (var x = area.xMin + 1f; x < area.xMax; x += 2f)
        {
            var p = new Vector2(x, y);
            if (!ViewOpaque(stage, body, p)) continue;
            drawn++;
            if (covers.Exists(c => ViewOpaque(stage, c, p))) continue;
            free++;
            if ((p - area.center).sqrMagnitude < near) { near = (p - area.center).sqrMagnitude; spot = p; }
        }
        True(drawn > 100, "builder_visible: the " + worker.kind + " body is drawn (" + drawn + " samples)");
        return free / (float)drawn;
    }

    static void BuilderViewRace(string race, List<string> measured)
    {
        var s = ArtMatch(race, race == MatchSetup.Orc ? MatchSetup.Human : MatchSetup.Orc);
        var hall = ArtHall(s);
        s.units.RemoveAll(u => u != hall); s.buildings.Clear();
        var workerKind = FirstMatchRaces.Kind(race, Role.Worker);
        using (var stage = new TouchStage(s))
        {
            float worst = 1f, covered = 1f;
            foreach (var role in new[] { Role.Farm, Role.Barracks, Role.Headquarters })
            {
                bool atHall = role == Role.Headquarters;
                var site = atHall ? hall : ViewUnit(s, FirstMatchRaces.Kind(race, role), hall.x + 9, hall.y, "Ready");
                if (!atHall) s.buildings.Add(site);
                var cases = new List<(string order, int dx, int dy)>();
                if (atHall)
                {
                    foreach (var (dx, dy) in new[] { (0, 2), (0, -2), (2, 0), (-2, 0), (1, 1), (-1, 1), (1, -1), (-1, -1) }) cases.Add(("Repair", dx, dy));
                }
                else
                {
                    foreach (var (dx, dy) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) }) cases.Add(("Build", dx, dy));
                    foreach (var (dx, dy) in new[] { (1, 1), (-1, 1), (1, -1), (-1, -1) }) cases.Add(("Repair", dx, dy));
                }
                foreach (var (order, dx, dy) in cases)
                {
                    var label = race + " " + site.kind + " " + order + " (" + dx + "," + dy + ")";
                    var max = FirstMatchCombatFx.MaxHp(site);
                    if (!atHall) { site.order = order == "Build" ? "Building" : "Ready"; site.work = order == "Build" ? FirstMatchTroops.BuildTicks(site.kind) * 3 / 4 : 0; }
                    site.hp = order == "Build" ? max : max * 3 / 4;
                    var worker = ViewUnit(s, workerKind, site.x + dx, site.y + dy, order); worker.work = site.id; worker.targetX = site.x; worker.targetY = site.y;
                    s.units.Add(worker);

                    FirstMatchBuilderView.Off = true; stage.Frame(site, 12.8f);
                    covered = Mathf.Min(covered, ViewShare(stage, worker, out _, site));
                    var flat = stage.Cam.WorldToScreenPoint(ViewSprite(stage, worker.id).transform.position);
                    FirstMatchBuilderView.Off = false; stage.Frame(site, 12.8f);
                    var body = ViewSprite(stage, worker.id);
                    var shift = (Vector2)(stage.Cam.WorldToScreenPoint(body.transform.position) - flat);
                    True(shift.magnitude < .5f, "builder_visible: " + label + " stays on its spot on screen, moved " + shift.magnitude + " px");

                    var share = ViewShare(stage, worker, out var spot, atHall ? new[] { site } : new[] { site, hall });
                    worst = Mathf.Min(worst, share);
                    True(share >= .99f, "builder_visible: " + label + " uncovered share " + share.ToString("0.00"));
                    stage.TapScreen(spot);
                    Equal(worker.id, stage.P.Selected, "builder_visible: a tap on the drawn worker selects it, " + label);
                    stage.Frame(site, 12.8f);
                    var ring = stage.P.Get<Dictionary<int, GameObject>>("views")[worker.id].transform.Find("selection ring").GetChild(0).GetComponent<SpriteRenderer>();
                    True(ring.gameObject.activeInHierarchy && ViewOver(ring, ViewSprite(stage, site.id)) && ViewOver(body, ring), "builder_visible: the selection ring lies between site and worker, " + label);
                    if (order == "Build") BuilderViewBar(stage, site, worker, label);

                    worker.order = "Idle"; worker.work = 0; stage.Frame(site, 12.8f);
                    True(Mathf.Abs(ViewSprite(stage, worker.id).transform.position.z - worker.y) < .05f && ring.sortingOrder == AshAndIronPresentation.RingBackOrder
                        && ring.transform.localPosition == Vector3.zero, "builder_visible: an idle worker is sorted by its feet again, " + label);
                    s.units.Remove(worker); stage.P.Call("Deselect");
                }
                if (role == Role.Farm)
                {   // a building nearer the camera than the worker's own site still covers the worker
                    site.order = "Building"; site.work = FirstMatchTroops.BuildTicks(site.kind) / 2; site.hp = FirstMatchCombatFx.MaxHp(site);
                    var worker = ViewUnit(s, workerKind, site.x, site.y + 1, "Build"); worker.work = site.id; s.units.Add(worker);
                    var other = ViewUnit(s, FirstMatchRaces.Kind(race, Role.Barracks), site.x, site.y - 1, "Ready"); s.buildings.Add(other);
                    stage.Frame(site, 12.8f);
                    True(ViewOver(ViewSprite(stage, worker.id), ViewSprite(stage, site.id)) && ViewOver(ViewSprite(stage, other.id), ViewSprite(stage, worker.id)),
                        "builder_visible: " + race + " sort order is own site, worker, nearer building");
                    var hidden = ViewShare(stage, worker, out _, other);
                    // The share follows the clip frame on show: 0.66 with the Elf worker's arms raised, less in the others. The sort order above is the exact check.
                    True(hidden < .75f, "builder_visible: " + race + " a nearer building covers the worker, share " + hidden.ToString("0.00"));
                    s.units.Remove(worker); s.buildings.Remove(other);
                }
                if (!atHall) s.buildings.Remove(site);
            }
            var wallWorst = BuilderViewWall(stage, s, hall, race, workerKind);
            measured.Add("race=" + race + " wall_uncovered=" + wallWorst.ToString("0.00") + " worst_uncovered=" + worst.ToString("0.00") + " worst_without_fix=" + covered.ToString("0.00"));
            True(covered < .5f, "builder_visible: without the move some side of " + race + " is hidden, the measure sees it");
        }
    }

    // A wall segment inside its line: built from north and south of a line across the screen, from east and west of a line up it. The bar stays
    // within the segment's one cell, and a segment nobody has worked on yet has none.
    static float BuilderViewWall(TouchStage stage, MatchState s, MatchUnit hall, string race, string workerKind)
    {
        float worst = 1f;
        foreach (var (dx, dy) in new[] { (0, 1), (0, -1), (1, 0), (-1, 0) })
        {
            var label = race + " wall (" + dx + "," + dy + ")";
            var line = new List<MatchUnit>();
            for (var i = -1; i <= 1; i++)
            {
                var w = ViewUnit(s, FirstMatchRaces.Kind(race, Role.Wall), hall.x + 9 + (dx == 0 ? i : 0), hall.y + (dx == 0 ? 0 : i), "Building");
                line.Add(w); s.buildings.Add(w);
            }
            var site = line[1]; site.work = FirstMatchTroops.BuildTicks(site.kind) * 3 / 4;
            var worker = ViewUnit(s, workerKind, site.x + dx, site.y + dy, "Build"); worker.work = site.id; s.units.Add(worker);
            stage.Frame(site, 12.8f);
            var share = ViewShare(stage, worker, out var spot, line.ToArray());
            worst = Mathf.Min(worst, share);
            True(share >= .9f, "builder_visible: " + label + " uncovered share " + share.ToString("0.00"));
            stage.TapScreen(spot);
            Equal(worker.id, stage.P.Selected, "builder_visible: a tap on the drawn worker selects it, " + label);
            var bar = stage.P.Get<Dictionary<int, GameObject>>("views")[site.id].transform.Find("hp bar");
            True(bar.gameObject.activeSelf && bar.GetChild(0).localScale.x <= 1f, "builder_visible: the wall bar is no wider than its cell, " + label);
            True(!stage.P.Get<Dictionary<int, GameObject>>("views")[line[0].id].transform.Find("hp bar").gameObject.activeSelf, "builder_visible: a queued segment has no bar, " + label);
            s.units.Remove(worker); foreach (var w in line) s.buildings.Remove(w); stage.P.Call("Deselect");
        }
        return worst;
    }

    // The construction bar (its dark backing) crosses neither the site's drawing nor the worker's.
    static void BuilderViewBar(TouchStage stage, MatchUnit site, MatchUnit worker, string label)
    {
        var bar = stage.P.Get<Dictionary<int, GameObject>>("views")[site.id].transform.Find("hp bar");
        True(bar.gameObject.activeSelf, "builder_visible: the construction bar shows, " + label);
        var back = bar.GetChild(0);
        var a = (Vector2)stage.Cam.WorldToScreenPoint(back.position - back.right * back.localScale.x * .5f - back.up * back.localScale.y * .5f);
        var b = (Vector2)stage.Cam.WorldToScreenPoint(back.position + back.right * back.localScale.x * .5f + back.up * back.localScale.y * .5f);
        True(b.y - a.y >= 10f && b.y - a.y <= 14f, "builder_visible: the bar is 5 to 7 CSS px thick at DPR 2 and this zoom, got " + (b.y - a.y).ToString("0.0") + " px");
        var siteSprite = ViewSprite(stage, site.id); var body = ViewSprite(stage, worker.id);
        for (var y = a.y; y <= b.y; y += 2f) for (var x = a.x; x <= b.x; x += 3f)
        {
            var p = new Vector2(x, y); bool onSite = ViewOpaque(stage, siteSprite, p), onWorker = ViewOpaque(stage, body, p);
            True(!onSite && !onWorker, "builder_visible: the bar is clear of site and worker, " + label + " site=" + onSite + " worker=" + onWorker + " bar=" + a.y + ".." + b.y + " at=" + y
                + " siteTop=" + FirstMatchTapPick.DrawnRect(stage.Cam, siteSprite).yMax + " workerTop=" + FirstMatchTapPick.DrawnRect(stage.Cam, body).yMax + " sprite=" + body.sprite.name);
        }
    }

    static void BuilderViewClassic()
    {
        var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
        var hall = ArtHall(s); s.units.RemoveAll(u => u != hall); s.buildings.Clear();
        var site = ViewUnit(s, FirstMatchRaces.Kind(MatchSetup.Human, Role.Barracks), hall.x + 9, hall.y, "Building"); site.work = 40; s.buildings.Add(site);
        var worker = ViewUnit(s, FirstMatchRaces.Kind(MatchSetup.Human, Role.Worker), site.x, site.y + 1, "Build"); worker.work = site.id; s.units.Add(worker);
        using (var stage = new TouchStage(s))
        {
            stage.Frame(site, 12.8f);
            var views = stage.P.Get<Dictionary<int, GameObject>>("views");
            True(Mathf.Abs(ViewSprite(stage, worker.id).transform.position.z - worker.y) < .05f, "builder_visible: classic art is not moved");
            Equal(new Vector3(0, 2.5f, 0), views[site.id].transform.Find("hp bar").localPosition, "builder_visible: classic construction bar unchanged");
        }
    }
}

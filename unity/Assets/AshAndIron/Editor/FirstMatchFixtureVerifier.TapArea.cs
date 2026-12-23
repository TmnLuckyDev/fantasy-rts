using System;
using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-411 tap_area: a tap on any drawn (opaque) pixel of a soldier or building hits it, for every race, painted and classic, zoomed in, at normal zoom and
// zoomed out. Measured through the real tap path (WorldTapAt on a staged camera at 824x1678, the 412x839 phone at DPR 2), not from the rects alone:
// `old` is the height of the rect the pick used before (the world box of a tilted sprite) against the drawn opaque height. A dense group measures both error
// types: a tap on a soldier's visible pixel that gives another soldier or none, and a tap on bare ground beside the group that selects a soldier.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunTapArea() { var k = new StringBuilder(); VerifyTapArea(k); Debug.Log("AI411_TAP_AREA_SUCCEEDED" + k); } // quick entry for this card alone
    public static void RunTapAreaMeasure() { TapAreaRun(false); Debug.Log("AI411_TAP_AREA_MEASURED"); } // numbers only, no requirement

    static void VerifyTapArea(StringBuilder keys) { TapAreaRun(true); keys.Append(" tap_area=1"); }

    sealed class TapSum
    {
        public int n, hit, headN, head, feetN, feet; public float oldMin = 9f, oldSum; public int things; public string worst = ""; public float worstShare = 2f;
        public string Line() => "drawn_px_taps=" + n + " hit=" + Share(hit, n) + " head=" + Share(head, headN) + " feet=" + Share(feet, feetN)
            + " old_rect_height/drawn=" + (oldSum / Mathf.Max(1, things)).ToString("0.00") + " (min " + oldMin.ToString("0.00") + ") worst=" + worst + " " + worstShare.ToString("0.00");
    }

    static string Share(int a, int b) => (b == 0 ? 1f : a / (float)b).ToString("0.000");

    static void TapAreaRun(bool require)
    {
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // runtime lines must not reach the pins
        var lines = new List<string>(); var failed = new List<string>();
        try
        {
            foreach (var painted in new[] { true, false })
            {
                FirstMatchAtlasArt.Force(painted);
                var sums = new SortedDictionary<string, TapSum>();
                var dense = new int[6]; var armedSum = new int[4]; var pairs = new int[4];
                foreach (var race in FirstMatchRaces.AllRaceIds) { TapAreaRace(race, painted, sums, require ? failed : null); TapAreaDense(race, painted, dense, require ? failed : null); TapAreaArmed(race, painted, armedSum, require ? failed : null); TapAreaPairs(race, painted, pairs, require ? failed : null); }
                string art = painted ? "painted" : "classic";
                lines.Add("art=" + art + " armed_attack enemy_soldier_taps=" + armedSum[0] + " hit=" + armedSum[1] + " enemy_building_taps=" + armedSum[2] + " hit=" + armedSum[3]);
                lines.Add("art=" + art + " two_buildings front_taps=" + pairs[0] + " hit=" + pairs[1] + " back_taps=" + pairs[2] + " hit=" + pairs[3]);
                foreach (var pair in sums) lines.Add("art=" + art + " " + pair.Key + " " + pair.Value.Line());
                lines.Add("art=" + art + " dense soldier_taps=" + dense[0] + " wrong_or_none=" + dense[1] + " ground_taps=" + dense[2] + " selected_a_soldier=" + dense[3] + " of_those_off_every_frame=" + dense[4] + " other_of_a_same_row_tie=" + dense[5]);
            }
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        foreach (var line in lines) Debug.Log("ART411 " + line);
        True(failed.Count == 0, "tap_area: " + failed.Count + " shortfalls: " + string.Join("; ", failed.GetRange(0, Math.Min(12, failed.Count))));
    }

    static float[] TapZooms(Camera cam)
    {
        float close = Mathf.Max(12.8f, 7f / cam.aspect);
        return new[] { close, FirstMatchRuntime.ZoomNormal(close), FirstMatchRuntime.ZoomFar(close) };
    }
    static readonly string[] TapZoomNames = { "zoom=in", "zoom=normal", "zoom=out" };

    // The frame of the drawn sprite on screen, computed here and not by the code under test.
    static Rect TapFrameRect(TouchStage stage, SpriteRenderer r)
    {
        var b = r.sprite.bounds; float x0 = r.flipX ? -b.max.x : b.min.x, x1 = r.flipX ? -b.min.x : b.max.x;
        var p = (Vector2)stage.Cam.WorldToScreenPoint(r.transform.TransformPoint(new Vector3(x0, b.min.y, 0)));
        var q = (Vector2)stage.Cam.WorldToScreenPoint(r.transform.TransformPoint(new Vector3(x1, b.max.y, 0)));
        return Rect.MinMaxRect(Mathf.Min(p.x, q.x), Mathf.Min(p.y, q.y), Mathf.Max(p.x, q.x), Mathf.Max(p.y, q.y));
    }

    static List<Vector2> TapOpaquePoints(TouchStage stage, SpriteRenderer sr, out Rect drawn)
    {
        var frame = TapFrameRect(stage, sr); var points = new List<Vector2>(); drawn = default; bool any = false;
        for (int j = 0; j < 16; j++) for (int i = 0; i < 10; i++)
        {
            var p = new Vector2(frame.x + frame.width * (i + .5f) / 10f, frame.y + frame.height * (j + .5f) / 16f);
            if (!ViewOpaque(stage, sr, p)) continue;
            points.Add(p);
            var one = new Rect(p.x, p.y, 0, 0); drawn = any ? FirstMatchTapPick.Join(drawn, one) : one; any = true;
        }
        return points;
    }

    static bool TapGot(TouchStage stage, MatchUnit u) => stage.P.Selected == u.id || stage.P.Get<int>("siteSel") == u.id;

    static void TapAreaRace(string race, bool painted, SortedDictionary<string, TapSum> sums, List<string> failed)
    {
        var s = ArtMatch(race, race == MatchSetup.Orc ? MatchSetup.Human : MatchSetup.Orc);
        var hall = ArtHall(s); s.units.RemoveAll(u => u != hall); s.buildings.Clear();
        var seen = new HashSet<string>();
        using (var stage = new TouchStage(s))
        {
            foreach (Role role in Enum.GetValues(typeof(Role)))
            {
                var kind = FirstMatchRaces.Kind(race, role);
                if (string.IsNullOrEmpty(kind) || !seen.Add(kind)) continue;
                bool atHall = role == Role.Headquarters, structure = FirstMatchRaces.Of(kind).IsStructure || atHall;
                var u = atHall ? hall : ViewUnit(s, kind, hall.x + 9, hall.y, structure ? "Ready" : "Idle");
                if (!atHall) (structure ? s.buildings : s.units).Add(u);
                var zooms = TapZooms(stage.Cam);
                for (int z = 0; z < zooms.Length; z++)
                {
                    stage.P.Call("Deselect"); stage.Frame(u, zooms[z]);
                    var sr = ViewSprite(stage, u.id); var points = TapOpaquePoints(stage, sr, out var drawn);
                    True(points.Count > 5 && drawn.height > 4f, "tap_area: " + race + " " + kind + " is drawn (" + points.Count + " samples)");
                    var key = TapZoomNames[z] + (structure ? " buildings" : " units");
                    if (!sums.TryGetValue(key, out var sum)) sums[key] = sum = new TapSum();
                    float old = stage.Body(u).height / drawn.height;
                    sum.things++; sum.oldSum += old; sum.oldMin = Mathf.Min(sum.oldMin, old);
                    int hit = 0;
                    foreach (var p in points)
                    {
                        stage.TapScreen(p); bool got = TapGot(stage, u);
                        float up = (p.y - drawn.yMin) / drawn.height;
                        sum.n++; if (got) { sum.hit++; hit++; }
                        if (up > .667f) { sum.headN++; if (got) sum.head++; }
                        if (up < .333f) { sum.feetN++; if (got) sum.feet++; }
                    }
                    float share = hit / (float)points.Count;
                    if (share < sum.worstShare) { sum.worstShare = share; sum.worst = race + "/" + kind; }
                    if (failed != null && hit != points.Count) failed.Add((painted ? "painted " : "classic ") + race + " " + kind + " " + TapZoomNames[z] + " " + hit + "/" + points.Count);
                }
                stage.P.Call("Deselect");
                if (!atHall) (structure ? s.buildings : s.units).Remove(u);
            }
        }
    }

    // Twelve soldiers in a block, neighbours one cell apart (so their drawings overlap), at normal zoom. sum: soldier taps, wrong or none, ground taps,
    // ground taps that selected a soldier, and of those the ones outside every soldier's drawn frame (the foot radius, unchanged by the drawn area).
    static void TapAreaDense(string race, bool painted, int[] sum, List<string> failed)
    {
        var s = ArtMatch(race, race == MatchSetup.Orc ? MatchSetup.Human : MatchSetup.Orc);
        var hall = ArtHall(s); s.units.RemoveAll(u => u != hall); s.buildings.Clear();
        var block = new List<MatchUnit>();
        var kinds = new[] { Role.Blade, Role.Ranged, Role.Worker };
        for (int row = 0; row < 3; row++) for (int col = 0; col < 4; col++)
        {
            var u = ViewUnit(s, FirstMatchRaces.Kind(race, kinds[row]), hall.x + 8 + col, hall.y - 1 + row, "Idle"); s.units.Add(u); block.Add(u);
        }
        using (var stage = new TouchStage(s))
        {
            stage.Frame(block[5], TapZooms(stage.Cam)[1]);
            var sprites = block.ConvertAll(u => ViewSprite(stage, u.id));
            var frames = sprites.ConvertAll(sr => TapFrameRect(stage, sr));
            var area = frames[0]; foreach (var f in frames) area = FirstMatchTapPick.Join(area, f);
            area = Rect.MinMaxRect(area.xMin - 60, area.yMin - 60, area.xMax + 60, area.yMax + 60);
            int wrong = 0, tied = 0, taps = 0, ground = 0, grabbed = 0, far = 0, added = 0;
            for (float y = area.yMin; y <= area.yMax; y += 12f) for (float x = area.xMin; x <= area.xMax; x += 12f)
            {
                var p = new Vector2(x, y); int top = -1;
                for (int i = 0; i < block.Count; i++) if (ViewOpaque(stage, sprites[i], p) && (top < 0 || ViewOver(sprites[i], sprites[top]))) top = i;
                stage.TapScreen(p);
                if (top >= 0)
                {   // two soldiers of one row are drawn at one depth, so either of them is a right answer for a pixel both cover
                    int got = block.FindIndex(u => u.id == stage.P.Selected); taps++;
                    if (got < 0 || !ViewOpaque(stage, sprites[got], p) || ViewOver(sprites[top], sprites[got])) wrong++;
                    if (got != top) tied++;
                }
                else
                {
                    ground++; if (!block.Exists(u => u.id == stage.P.Selected)) continue;
                    grabbed++; if (!frames.Exists(f => f.Contains(p))) far++;
                    // the drawn area adds visible pixels only: bare ground selects through the foot radius or the finger-sized body rect, as before
                    var ray = stage.Cam.ScreenPointToRay(p); var hitAt = ray.GetPoint(-ray.origin.y / ray.direction.y); var cell = new Vector2(Mathf.RoundToInt(hitAt.x), Mathf.RoundToInt(hitAt.z));
                    float margin = FirstMatchTouchFlow.TouchMarginPixels(Screen.dpi);
                    if (!block.Exists(u => { var r = stage.Body(u); r.xMin -= margin; r.yMin -= margin; r.xMax += margin; r.yMax += margin; return r.Contains(p) || Vector2.Distance(new Vector2(u.x, u.y), cell) < FirstMatchTapPick.FootRadiusCells; })) added++;
                }
            }
            sum[0] += taps; sum[1] += wrong; sum[2] += ground; sum[3] += grabbed; sum[4] += far; sum[5] += tied;
            if (failed != null && wrong > 0) failed.Add((painted ? "painted " : "classic ") + race + " dense group: " + wrong + "/" + taps + " soldier taps gave another or none");

            if (failed != null && added > 0) failed.Add((painted ? "painted " : "classic ") + race + " dense group: " + added + " bare ground taps select a soldier only because of the drawn area");

            // double tap: a head tap then a feet tap on the same soldier selects every soldier of its kind on screen
            var one = block[1]; var points = TapOpaquePoints(stage, sprites[1], out var drawn);
            points = points.FindAll(p => { for (int i = 0; i < block.Count; i++) if (i != 1 && ViewOpaque(stage, sprites[i], p) && ViewOver(sprites[i], sprites[1])) return false; return true; });
            points.Sort((a, b) => b.y.CompareTo(a.y));
            stage.TapScreen(points[0]); float clock = stage.P.Clock;
            var head = stage.Cam.ScreenPointToRay(points[0]); var g = head.GetPoint(-head.origin.y / head.direction.y); // the head again
            stage.P.Set("tapScreen", points[0]); stage.P.TouchAt(clock + .2f, Mathf.RoundToInt(g.x), Mathf.RoundToInt(g.z));
            // The double tap took the same-kind path ("4 Footman selected.", never "Footman #7 selected."). Which of them count as on screen is read from
            // Screen.width/height, which batch mode does not tie to the staged camera, so the count itself is not required here (touch_box/double tap own it).
            var said = stage.P.Get<string>("notice");
            if (failed != null && (said.Contains("#") || !said.Contains(one.kind))) failed.Add(race + " double tap on a head did not select the kind: " + said);
        }
    }

    // ATTACK armed: a tap on any drawn pixel of an enemy soldier or building orders the attack on it. sum: soldier taps, hits, building taps, hits.
    static void TapAreaArmed(string race, bool painted, int[] sum, List<string> failed)
    {
        var s = ArtMatch(race == MatchSetup.Orc ? MatchSetup.Human : MatchSetup.Orc, race);
        var hall = ArtHall(s); s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
        var fog = FirstMatchTwoSeats.FogOf(s, 0); for (int i = 0; i < fog.Length; i++) fog[i] = 2;
        var mine = ViewUnit(s, FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, 0), Role.Blade), hall.x + 3, hall.y, "Idle"); s.units.Add(mine);
        using (var stage = new TouchStage(s))
            foreach (var role in new[] { Role.Blade, Role.Ranged, Role.Heavy, Role.Barracks, Role.Farm, Role.Tower })
            {
                var kind = FirstMatchRaces.Kind(race, role); bool structure = FirstMatchRaces.Of(kind).IsStructure;
                var e = ViewUnit(s, kind, hall.x + 9, hall.y, structure ? "Ready" : "Idle"); e.team = 1; (structure ? s.buildings : s.units).Add(e);
                stage.P.Call("Deselect"); stage.Frame(e, TapZooms(stage.Cam)[1]);
                var points = TapOpaquePoints(stage, ViewSprite(stage, e.id), out _); int hit = 0;
                foreach (var p in points)
                {
                    mine.order = "Idle"; mine.work = 0; mine.x = hall.x + 3; mine.y = hall.y; mine.targetX = mine.x; mine.targetY = mine.y;
                    stage.P.Select(mine.id); stage.P.Set("armed", FirstMatchCommandCard.ArmAttack); stage.P.Set("tapScreen", p);
                    var ray = stage.Cam.ScreenPointToRay(p); var g = ray.GetPoint(-ray.origin.y / ray.direction.y);
                    stage.P.Touch(Mathf.RoundToInt(g.x), Mathf.RoundToInt(g.z));
                    if (mine.order == "Attack" && mine.work == e.id) hit++;
                }
                stage.P.Set("armed", "");
                sum[structure ? 2 : 0] += points.Count; sum[structure ? 3 : 1] += hit;
                if (failed != null && hit != points.Count) failed.Add((painted ? "painted " : "classic ") + race + " " + kind + " armed attack " + hit + "/" + points.Count);
                (structure ? s.buildings : s.units).Remove(e);
            }
    }

    // Two buildings, one three cells in front of the other (its roof over the back one's ground): each visible pixel gives the building it shows.
    static void TapAreaPairs(string race, bool painted, int[] sum, List<string> failed)
    {
        var s = ArtMatch(race, race == MatchSetup.Orc ? MatchSetup.Human : MatchSetup.Orc);
        var hall = ArtHall(s); s.units.RemoveAll(u => u != hall); s.buildings.Clear();
        using (var stage = new TouchStage(s))
        {
            var front = ViewUnit(s, FirstMatchRaces.Kind(race, Role.Barracks), hall.x + 10, hall.y - 2, "Ready"); s.buildings.Add(front);
            var back = ViewUnit(s, FirstMatchRaces.Kind(race, Role.Farm), hall.x + 10, hall.y + 1, "Ready"); s.buildings.Add(back);
            stage.Frame(front, TapZooms(stage.Cam)[1]);
            var a = ViewSprite(stage, front.id); var b = ViewSprite(stage, back.id);
            foreach (var (u, sr, other, slot) in new[] { (front, a, b, 0), (back, b, a, 2) })
            {
                var points = TapOpaquePoints(stage, sr, out _).FindAll(p => !(ViewOver(other, sr) && ViewOpaque(stage, other, p)));
                int hit = 0; foreach (var p in points) { stage.TapScreen(p); if (TapGot(stage, u)) hit++; }
                sum[slot] += points.Count; sum[slot + 1] += hit;
                if (failed != null && hit != points.Count) failed.Add((painted ? "painted " : "classic ") + race + " " + (slot == 0 ? "front" : "back") + " building " + hit + "/" + points.Count);
            }
        }
    }
}

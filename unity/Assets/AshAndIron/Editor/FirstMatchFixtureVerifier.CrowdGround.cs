using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-413 crowd_ground: with a unit selected, a tap on bare ground beside a dense group of own soldiers orders a move; a tap on a drawing still selects.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunCrowdGround() { var k = new StringBuilder(); VerifyCrowdGround(k); Debug.Log("AI413_CROWD_GROUND_SUCCEEDED" + k); }

    static void VerifyCrowdGround(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // runtime lines must not reach the pins
        var lines = new List<string>(); var failed = new List<string>();
        try
        {
            foreach (var painted in new[] { true, false })
            {
                FirstMatchAtlasArt.Force(painted);
                var sum = new int[5];
                foreach (var race in FirstMatchRaces.AllRaceIds) CrowdGroundRace(race, painted, sum, failed);
                lines.Add("art=" + (painted ? "painted" : "classic") + " ground_taps=" + sum[0] + " took_a_soldier_nothing_selected=" + sum[1] + " with_selection=" + sum[2]
                    + " soldier_taps=" + sum[3] + " selected_one=" + sum[4]);
                True(sum[2] * 2 < sum[1], "crowd_ground: beside a crowd a selection turns most grabbing taps into orders, " + sum[2] + " of " + sum[1]);
            }
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        foreach (var line in lines) Debug.Log("ART413 " + line);
        True(failed.Count == 0, "crowd_ground: " + failed.Count + " shortfalls: " + string.Join("; ", failed.GetRange(0, System.Math.Min(8, failed.Count))));
        keys.Append(" crowd_ground=1");
    }

    static void CrowdGroundRace(string race, bool painted, int[] sum, List<string> failed)
    {
        var s = ArtMatch(race, race == MatchSetup.Orc ? MatchSetup.Human : MatchSetup.Orc);
        var hall = ArtHall(s); s.units.RemoveAll(u => u != hall); s.buildings.Clear();
        var block = new List<MatchUnit>();
        var kinds = new[] { Role.Blade, Role.Ranged, Role.Worker };
        for (int row = 0; row < 3; row++) for (int col = 0; col < 4; col++)
        {
            var u = ViewUnit(s, FirstMatchRaces.Kind(race, kinds[row]), hall.x + 8 + col, hall.y - 1 + row, "Idle"); s.units.Add(u); block.Add(u);
        }
        var sent = ViewUnit(s, FirstMatchRaces.Kind(race, Role.Blade), hall.x + 3, hall.y, "Idle"); s.units.Add(sent);
        var spots = block.ConvertAll(u => new Vector2Int(u.x, u.y));
        using (var stage = new TouchStage(s))
        {
            stage.Frame(block[5], TapZooms(stage.Cam)[1]);
            var sprites = block.ConvertAll(u => ViewSprite(stage, u.id));
            var area = TapFrameRect(stage, sprites[0]); foreach (var sr in sprites) area = FirstMatchTapPick.Join(area, TapFrameRect(stage, sr));
            area = Rect.MinMaxRect(area.xMin - 60, area.yMin - 60, area.xMax + 60, area.yMax + 60);
            for (float y = area.yMin; y <= area.yMax; y += 12f) for (float x = area.xMin; x <= area.xMax; x += 12f)
            {
                var p = new Vector2(x, y); bool drawn = sprites.Exists(sr => ViewOpaque(stage, sr, p));
                var ray = stage.Cam.ScreenPointToRay(p); var g = ray.GetPoint(-ray.origin.y / ray.direction.y);
                var cell = new Vector2Int(Mathf.RoundToInt(g.x), Mathf.RoundToInt(g.z));
                stage.P.Call("Deselect"); stage.P.Select(sent.id); stage.P.Set("tapScreen", p);
                sent.order = "Idle"; sent.work = 0; sent.x = hall.x + 3; sent.y = hall.y; sent.targetX = sent.x; sent.targetY = sent.y;
                stage.P.Touch(cell.x, cell.y);
                bool took = block.Exists(u => u.id == stage.P.Selected);
                if (drawn) { sum[3]++; if (took) sum[4]++; else if (failed.Count < 40) failed.Add((painted ? "painted " : "classic ") + race + " a tap on a drawing at " + p + " did not select"); continue; }
                sum[0]++;
                if (took)
                {
                    sum[2]++;
                    float margin = FirstMatchTouchFlow.TouchMarginPixels(Screen.dpi);
                    if (!block.Exists(u => { var r = stage.Body(u); r.xMin -= margin; r.yMin -= margin; r.xMax += margin; r.yMax += margin; return r.Contains(p) || new Vector2Int(u.x, u.y) == cell; }))
                        failed.Add((painted ? "painted " : "classic ") + race + " bare ground at " + p + " still selects through the foot radius");
                }
                stage.TapScreen(p); if (block.Exists(u => u.id == stage.P.Selected)) sum[1]++; // nothing selected: the old forgiving pick
            }
        }
    }
}

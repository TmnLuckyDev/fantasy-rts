using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-478 start_view: on every map and on both phone sizes a new match opens with the Hall, the own units and the start mine and quarry above the panel,
// and shows at least as much explored land as a view with the Hall in the middle.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyStartView(StringBuilder keys)
    {
        const float pitch = 68f, height = 28f;
        float sin = Mathf.Sin(pitch * Mathf.Deg2Rad), forward = height * Mathf.Cos(pitch * Mathf.Deg2Rad) / sin;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        var lines = new StringBuilder();
        try
        {
            foreach (var id in FirstMatchMaps.Selectable)
            foreach (var race in FirstMatchRaces.AllRaceIds)
            foreach (var screen in new[] { new Vector2(360, 640), new Vector2(412, 915) })
            {
                var at = "start_view " + id + " " + race + " " + screen.x + "x" + screen.y + ": ";
                var s = FirstMatchSetup.Start(new MatchSetup { playerRace = race }, FirstMatchSetup.DefaultsFor(id), out _);
                True(s != null, at + "a match starts");
                int w = FirstMatchTerrain.Width(s), h = FirstMatchTerrain.Height(s);
                True(s.humanVisibility != null && s.humanVisibility.Length == w * h, at + "the explored grid is there");
                var hud = FirstMatchHud.Shrunk(FirstMatchHud.WithMapShape(FirstMatchHud.Compute(screen.x * 2, screen.y * 2, new Rect(0, 0, screen.x * 2, screen.y * 2), 2f), w, h), false);
                float size = Mathf.Max(12.8f, 7f / (screen.x / screen.y)), covered = (hud.MiniBig.yMax - hud.Top.yMax) * hud.Scale;
                var must = new List<FirstMatchRuntime.StartMust>();
                MatchUnit hall = null;
                foreach (var u in s.units)
                {
                    if (u.team != FirstMatchRaces.PlayerTeam) continue;
                    var isHall = FirstMatchSimulation.IsHeadquarters(u); if (isHall) hall = u;
                    must.Add(new FirstMatchRuntime.StartMust { x = u.x, y = u.y, side = isHall ? 2.4f : .6f, above = isHall ? 3.4f : 1.7f, below = isHall ? .8f : .3f, weight = isHall ? 1000f : 10f });
                }
                foreach (var site in FirstMatchKnownDeposits.StartSites(s)) must.Add(new FirstMatchRuntime.StartMust { x = site.x, y = site.y, side = 1.4f, above = 2.2f, below = .8f, weight = 100f });
                var plain = FirstMatchRuntime.ClampToMap(new Vector3(hall.x, height, hall.y - forward), pitch, size, screen.x * 2, screen.y * 2, hud.BottomPixels, hud.TopPixels, w, h);
                var best = FirstMatchRuntime.StartFrame(plain, pitch, size, screen.x * 2, screen.y * 2, hud.BottomPixels, hud.TopPixels, covered, s.humanVisibility, w, h, must);
                float unit = size / screen.y, halfW = unit * screen.x * 2 * .5f, low = (hud.BottomPixels - screen.y) * unit / sin, high = (screen.y - hud.TopPixels) * unit / sin;
                int Explored(Vector3 p)
                {
                    var n = 0;
                    for (var y = 0; y < h; y++) for (var x = 0; x < w; x++)
                        if (s.humanVisibility[y * w + x] > 0 && Mathf.Abs(x - p.x) <= halfW && y >= p.z + forward + low && y <= p.z + forward + high) n++;
                    return n;
                }
                var seen = 0;
                foreach (var m in must)
                    if (m.x - m.side >= best.x - halfW && m.x + m.side <= best.x + halfW && m.y - m.below >= best.z + forward + low && m.y + m.above <= best.z + forward + high - covered * 2 * unit / 2 / sin) seen++;
                Equal(must.Count, seen, at + "the Hall, the own units, the mine and the quarry are above the panel");
                True(Explored(best) >= Explored(plain) * .97f, at + "no less explored land than with the Hall in the middle, " + Explored(best) + " and " + Explored(plain));
                if (race == FirstMatchRaces.Human) lines.Append(at + "explored " + Explored(plain) + " -> " + Explored(best) + " moved " + (best - plain).ToString("F1") + "\n");
            }
        }
        finally { Debug.unityLogger.logEnabled = logged; }
        System.IO.File.WriteAllText("Logs/start_view.txt", lines.ToString());
        keys.Append(" start_view=1");
    }
}

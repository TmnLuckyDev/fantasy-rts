using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-513 clear_fights: team coloured trails shared by both sides, and land past the map edge. Drawing only.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyClearFights(System.Text.StringBuilder keys)
    {
        for (var seat = 0; seat < FirstMatchSeatColour.Slots; seat++)
            True(Mathf.Abs(FirstMatchCombatFx.Light(FirstMatchCombatFx.TrailColour(FirstMatchAtlasArt.SeatColour(seat))) - FirstMatchCombatFx.TrailLight) < .02f, "clear_fights: every side's trail is equally light, seat " + seat);

        foreach (var (w, h) in new[] { (36, 26), (64, 48) })
        {
            var mesh = FirstMatchApron.Mesh(w, h, FirstMatchApron.Shade);
            True(Mathf.Abs(mesh.bounds.extents.x * w - (w * .5f + FirstMatchApron.Cells)) < .01f && Mathf.Abs(mesh.bounds.extents.y * h - (h * .5f + FirstMatchApron.Cells)) < .01f, "clear_fights: the ground reaches past every edge of " + w + "x" + h);
            var points = mesh.vertices; var uv = mesh.uv; var light = mesh.colors;
            for (var i = 0; i < points.Length; i++)
            {
                True(uv[i].x >= 0f && uv[i].x <= 1f && uv[i].y >= 0f && uv[i].y <= 1f, "clear_fights: only the map's own picture is used");
                if (Mathf.Abs(points[i].x) <= .5f && Mathf.Abs(points[i].y) <= .5f)
                    True((uv[i] - new Vector2(points[i].x + .5f, points[i].y + .5f)).sqrMagnitude < .000001f && light[i].r == 1f, "clear_fights: the map itself is drawn as before");
            }
            Object.DestroyImmediate(mesh);
        }

        var was = FirstMatchAtlasArt.Forced; var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try
        {
            FirstMatchAtlasArt.Force(true);
            var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
            s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
            var hall = ArtHall(s);
            MatchUnit Put(int team, int x, int y) { var u = new MatchUnit { id = s.nextId++, team = team, kind = FirstMatchRaces.Kind(team == 0 ? MatchSetup.Human : MatchSetup.Orc, Role.Blade), x = x, y = y, targetX = x, targetY = y, hp = 5000, order = "Idle" }; s.units.Add(u); return u; }
            // all of the own side stands first in the list, as it may in a match
            for (var i = 0; i < 20; i++) Put(0, hall.x - 9 + i, hall.y - 6);
            for (var i = 0; i < 20; i++) Put(1, hall.x - 9 + i, hall.y - 5);
            using (var stage = new TouchStage(s))
            {
                var art = stage.P.Get<AshAndIronPresentation>("presentation"); var fx = art.CombatFx;
                stage.Frame(hall, 17.3f); art.ObserveCombat(s);
                FirstMatchSimulation.Step(s, NoThink); art.ObserveCombat(s);
                var half = FirstMatchCombatFx.ArcSlots / 2;
                True(fx.ActiveArcsOf(false) == half && fx.ActiveArcsOf(true) == half, "clear_fights: the trails are shared, " + fx.ActiveArcsOf(false) + " against " + fx.ActiveArcsOf(true));
            }
        }
        finally { FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" clear_fights=1");
    }
}

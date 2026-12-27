using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-477 troop_shapes: a resting soldier faces the camera, and a long weapon does not carry the bar away. Drawing only.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyTroopShapes(System.Text.StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced; var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try
        {
            FirstMatchAtlasArt.Force(true); True(FirstMatchAtlasArt.Enabled, "troop_shapes: the painted art is on");
            var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
            s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
            var hall = ArtHall(s);
            MatchUnit Put(int team, string kind, int x, int y) { var u = new MatchUnit { id = s.nextId++, team = team, kind = kind, x = x, y = y, targetX = x, targetY = y, hp = 5000, order = "Idle" }; s.units.Add(u); return u; }
            var spear = Put(0, FirstMatchRaces.Kind(MatchSetup.Human, Role.Polearm), hall.x - 6, hall.y - 5);
            var worker = Put(0, FirstMatchRaces.Kind(MatchSetup.Human, Role.Worker), hall.x - 4, hall.y - 5);
            // the bar sits over the head, far under the tip of the spear; a sword barely reaches over its own head
            var tall = FirstMatchAtlasArt.BarTop(spear.kind, MatchSetup.Human); var low = FirstMatchAtlasArt.BarTop(FirstMatchRaces.Kind(MatchSetup.Human, Role.Blade), MatchSetup.Human);
            True(tall > .8f && tall < low * 1.4f, "troop_shapes: the spearman's bar is over his head, " + tall + " against " + low);
            using (var stage = new TouchStage(s))
            {
                var art = stage.P.Get<AshAndIronPresentation>("presentation");
                FirstMatchMotion.FixedFrame = 1f / 60f;
                stage.Frame(hall, 17.3f);
                var sprite = ViewSprite(stage, spear.id);
                True(sprite.sprite.bounds.max.y * sprite.transform.localScale.y > tall * 1.4f, "troop_shapes: the spear stands well above the bar");
                // both look east at a target, then have nothing to do
                foreach (var u in new[] { spear, worker }) { u.order = "Attack"; u.targetX = u.x + 3; }
                stage.Frame(hall, 17.3f);
                var side = sprite.sprite.name;
                True(!side.Contains("-S-") && !ViewSprite(stage, worker.id).sprite.name.Contains("-S-"), "troop_shapes: they look sideways, " + side);
                foreach (var u in new[] { spear, worker }) { u.order = "Idle"; u.targetX = u.x; }
                var rules = JsonUtility.ToJson(s);
                stage.Frame(hall, 17.3f); True(!sprite.sprite.name.Contains("-S-"), "troop_shapes: not at once");
                for (var i = 0; i < 90; i++) stage.Frame(hall, 17.3f); // a second and a half of frames
                True(sprite.sprite.name.Contains("-S-"), "troop_shapes: the resting soldier faces the camera, " + sprite.sprite.name);
                True(!ViewSprite(stage, worker.id).sprite.name.Contains("-S-"), "troop_shapes: the worker keeps his facing");
                Equal(rules, JsonUtility.ToJson(s), "troop_shapes: drawing writes nothing into the match");
            }
        }
        finally { FirstMatchMotion.FixedFrame = 0f; FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" troop_shapes=1");
    }
}

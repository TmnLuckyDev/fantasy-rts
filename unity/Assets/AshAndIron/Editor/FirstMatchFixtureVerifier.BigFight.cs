using System.Collections.Generic;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-469 big_fight: who is who in a heap. Drawing only: smaller bodies, own light outline, darker enemy, hero in front with a mark.
public static partial class FirstMatchFixtureVerifier
{
    static void VerifyBigFight(System.Text.StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced; var logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false;
        try
        {
            FirstMatchAtlasArt.Force(true);
            var s = ArtMatch(MatchSetup.Human, MatchSetup.Orc);
            s.units.RemoveAll(u => !FirstMatchSimulation.IsHeadquarters(u)); s.buildings.Clear();
            var hall = ArtHall(s);
            MatchUnit Put(int team, Role role, int x, int y) { var u = new MatchUnit { id = s.nextId++, team = team, kind = FirstMatchRaces.Kind(team == 0 ? MatchSetup.Human : MatchSetup.Orc, role), x = x, y = y, targetX = x, targetY = y, hp = 5000, order = "Idle" }; s.units.Add(u); return u; }
            var lone = Put(0, Role.Blade, hall.x - 8, hall.y - 6); var foe = Put(1, Role.Blade, hall.x - 7, hall.y - 6);
            using (var stage = new TouchStage(s))
            {
                var art = stage.P.Get<AshAndIronPresentation>("presentation");
                FirstMatchMotion.FixedFrame = 1f / 60f;
                void Frames(int n) { for (var i = 0; i < n; i++) { FirstMatchSimulation.Step(s, NoThink); art.ObserveCombat(s); stage.Frame(hall, 17.3f); } }
                Frames(10);
                True(art.BodyScale(lone) == 1f && ViewSprite(stage, foe.id).color.r == 1f && ViewSprite(stage, lone.id).sharedMaterial.GetFloat("_Rim") == 0f, "big_fight: a duel is drawn as before");
                var full = ViewSprite(stage, lone.id).transform.localScale.x;
                var hero = Put(0, Role.Vanguard, hall.x, hall.y - 6); var mine = new List<MatchUnit>(); var theirs = new List<MatchUnit>();
                for (var i = 0; i < 8; i++) { mine.Add(Put(0, Role.Blade, hall.x - i / 4, hall.y - 7 + i % 4)); theirs.Add(Put(1, Role.Blade, hall.x + 1 + i / 4, hall.y - 7 + i % 4)); }
                Frames(1);
                var first = art.BodyScale(mine[1]);
                True(first > .97f, "big_fight: the size eases in, " + first);
                Frames(120);
                var small = art.BodyScale(mine[1]); var sprite = ViewSprite(stage, mine[1].id);
                True(small < .95f && small >= FirstMatchFightRead.SmallWide, "big_fight: a body in the heap is smaller, " + small);
                True(Mathf.Abs(sprite.transform.localScale.x - full * small) < .001f, "big_fight: and drawn at that size");
                True(sprite.sharedMaterial.GetFloat("_Rim") == 1f && ViewSprite(stage, theirs[1].id).sharedMaterial.GetFloat("_Rim") == 0f, "big_fight: only the own side has the light outline");
                True(ViewSprite(stage, theirs[1].id).color.r < .9f && sprite.color.r == 1f, "big_fight: the enemy is a shade darker");
                var washed = ViewSprite(stage, theirs[1].id).color; var seatOf = FirstMatchAtlasArt.SeatColour(FirstMatchSeatColour.Of(1));
                True(washed.g < washed.r * .9f && seatOf.r > seatOf.g && FirstMatchFightRead.Wash(seatOf, 0f) == Color.white, "big_fight: and leans to its seat colour in the heap, " + washed);
                // The touch area keeps its full size.
                var about = (Vector2)stage.Cam.WorldToScreenPoint(sprite.transform.position);
                var now = FirstMatchTapPick.BoundsRect(stage.Cam, sprite); var grown = FirstMatchTapPick.Grow(now, about, 1f / small);
                sprite.transform.localScale /= small; var whole = FirstMatchTapPick.BoundsRect(stage.Cam, sprite); sprite.transform.localScale *= small;
                True(Vector2.Distance(grown.min, whole.min) < .5f && Vector2.Distance(grown.max, whole.max) < .5f && grown.height > now.height, "big_fight: the tap rect does not shrink");
                // The hero: full size, sorted in front of its row, marked.
                var h = ViewSprite(stage, hero.id); var root = h.transform.parent;
                Equal(1f, art.BodyScale(hero), "big_fight: the hero keeps its size");
                True(h.transform.position.z < root.position.z - .9f && art.SortDepth(hero.id, 10f) == 10f - FirstMatchFightRead.HeroLift, "big_fight: the hero sorts and taps in front");
                var seenFrom = (Vector2)stage.Cam.WorldToScreenPoint(h.transform.position); var stood = (Vector2)stage.Cam.WorldToScreenPoint(root.position + new Vector3(0, FirstMatchAtlasArt.FootY, 0));
                True(Mathf.Abs(seenFrom.x - stood.x) < 30f && Mathf.Abs(seenFrom.y - stood.y) < 30f, "big_fight: the raised picture stays on its spot, " + (seenFrom - stood));
                var mark = root.Find(AshAndIronPresentation.HeroMarkName);
                True(mark != null && mark.gameObject.activeSelf, "big_fight: and carries its mark");
                // AI-478: the tap is ranked by where each body is drawn: a recoiling raised hero behind a soldier loses the tap to it.
                var soldier = ViewSprite(stage, mine[1].id); var heroAt = h.transform.position; var soldierAt = soldier.transform.position;
                h.transform.position = new Vector3(heroAt.x, heroAt.y, 10f - FirstMatchFightRead.HeroLift + .1f); soldier.transform.position = new Vector3(soldierAt.x, soldierAt.y, 9.05f);
                var spot = new Vector2(100, 100);
                var bodies = new List<TapBody> {
                    new TapBody { id = hero.id, order = h.sortingOrder, rect = new Rect(50, 50, 100, 100), feetY = FirstMatchTapPick.Depth(h, 9f), feetScreen = spot, painted = true, opaque = true },
                    new TapBody { id = mine[1].id, order = h.sortingOrder, rect = new Rect(50, 50, 100, 100), feetY = FirstMatchTapPick.Depth(soldier, 9.05f), feetScreen = spot, painted = true, opaque = true } };
                Equal(mine[1].id, FirstMatchTapPick.Unit(bodies, spot), "tap_drawn: the soldier drawn in front takes the tap");
                h.transform.position = heroAt; soldier.transform.position = soldierAt;
            }
        }
        finally { FirstMatchMotion.FixedFrame = 0f; FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged; }
        keys.Append(" big_fight=1 tap_drawn=1 crowd_wash=1");
    }
}

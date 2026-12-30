using AshAndIron.Game;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyEdgeScroll(System.Text.StringBuilder keys)
    {
        var window = new Rect(0, 0, 800, 600);
        Vector2 At(float x, float y) => FirstMatchEdgeScroll.Direction(new Vector2(x, y), window, FirstMatchEdgeScroll.Band);
        True(At(0, 300) == Vector2.left && At(799, 300) == Vector2.right &&
            At(400, 599) == Vector2.up && At(400, 0) == Vector2.down, "edge scroll: all four edges are reachable");
        True(At(400, 300) == Vector2.zero && At(-1, 300) == Vector2.zero && At(800, 300) == Vector2.zero &&
            At(400, -1) == Vector2.zero && At(400, 600) == Vector2.zero, "edge scroll: the middle and outside are inactive");

        var corner = At(799, 599);
        float start = 1f, ready = start + FirstMatchEdgeScroll.Delay;
        var waiting = FirstMatchEdgeScroll.Decide(corner, start, default, 0f, true, true, true, false);
        var early = FirstMatchEdgeScroll.Decide(corner, ready - .01f, waiting.Edge, waiting.Since, true, true, true, false);
        var moving = FirstMatchEdgeScroll.Decide(corner, ready, early.Edge, early.Since, true, true, true, false);
        True(waiting.Pan == Vector2.zero && early.Pan == Vector2.zero && moving.Pan == new Vector2(1, 1).normalized,
            "edge scroll: hold to pan, with the same speed at a corner");
        var changed = FirstMatchEdgeScroll.Decide(Vector2.up, ready + 1f, moving.Edge, moving.Since, true, true, true, false);
        True(changed.Pan == Vector2.zero, "edge scroll: changing edges starts a new delay");

        void CheckReset(Vector2 edge, bool enabled, bool mouse, bool focus, bool blocked)
        {
            var reset = FirstMatchEdgeScroll.Decide(edge, ready, moving.Edge, moving.Since, enabled, mouse, focus, blocked);
            var resumed = FirstMatchEdgeScroll.Decide(corner, ready + 1f, reset.Edge, reset.Since, true, true, true, false);
            True(reset.Edge == Vector2.zero && reset.Pan == Vector2.zero && resumed.Pan == Vector2.zero,
                "edge scroll: an invalid hover stops and must wait again");
        }
        CheckReset(corner, false, true, true, false);
        CheckReset(corner, true, false, true, false);
        CheckReset(corner, true, true, false, false);
        CheckReset(corner, true, true, true, true);
        CheckReset(At(800, 599), true, true, true, false);

        string key = FirstMatchEdgeScroll.PreferenceKey;
        bool had = PlayerPrefs.HasKey(key);
        int saved = PlayerPrefs.GetInt(key);
        try
        {
            PlayerPrefs.DeleteKey(key);
            True(FirstMatchEdgeScroll.Enabled, "edge scroll: enabled by default");
            FirstMatchEdgeScroll.Enabled = false;
            True(!FirstMatchEdgeScroll.Enabled && PlayerPrefs.GetInt(key, 1) == 0, "edge scroll: the off switch is saved");
            FirstMatchEdgeScroll.Enabled = true;
            True(FirstMatchEdgeScroll.Enabled && PlayerPrefs.GetInt(key, 0) == 1, "edge scroll: the on switch is saved");
        }
        finally
        {
            if (had) PlayerPrefs.SetInt(key, saved); else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
        }

        foreach (var size in new[] { new Vector2(360, 640), new Vector2(800, 400) })
        {
            var hud = FirstMatchHud.Compute(size.x, size.y, new Rect(0, 0, size.x, size.y));
            var desktop = FirstMatchComfortScreen.Compute(hud, true);
            var touch = FirstMatchComfortScreen.Compute(hud);
            True(touch.EdgeScroll.width == 0 && desktop.EdgeScroll.width > 0 &&
                desktop.EdgeScroll.xMax <= desktop.Back.xMin && desktop.Back.xMax <= desktop.Panel.xMax &&
                desktop.EdgeScroll.yMax <= desktop.Panel.yMax, "edge scroll: the mouse setting fits beside BACK");
        }
        keys.Append(" edgeScroll=1");
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

// AI-489 match_start: what is prepared behind the menu is what a start would have made itself (the same world, the same atlases), and only the tap
// lock, never a screen, lets the match be drawn while it holds input.
public static partial class FirstMatchFixtureVerifier
{
    public static void RunMatchStart() { var k = new StringBuilder(); VerifyMatchStart(k); Debug.Log("AI489_MATCH_START_SUCCEEDED" + k); }

    static void VerifyMatchStart(StringBuilder keys)
    {
        var was = FirstMatchAtlasArt.Forced;
        bool logged = Debug.unityLogger.logEnabled; Debug.unityLogger.logEnabled = false; // load timings must not reach the pins
        var camera = new GameObject("AI-489 camera").AddComponent<Camera>();
        try
        {
            camera.transform.rotation = Quaternion.Euler(68, 0, 0);
            FirstMatchAtlasArt.Force(true);
            CampaignGroundTint(MatchStartWorld(camera));
            MatchStartArt();
            MatchStartLock();
        }
        finally
        {
            var world = GameObject.Find("world"); if (world != null) UnityEngine.Object.DestroyImmediate(world);
            UnityEngine.Object.DestroyImmediate(camera.gameObject); FirstMatchAtlasArt.Force(was); Debug.unityLogger.logEnabled = logged;
        }
        MatchStartLogEnds();
        keys.Append(" match_start=1 campaign_ground_tint=1");
    }

    // AI-510: the start log is off unless the developer option asks for it, and it ends a few frames after the start, not with the match.
    static void MatchStartLogEnds()
    {
        var watch = FirstMatchStartCost.Watch; bool asked = FirstMatchStartCost.Asked;
        try
        {
            int started = 0; FirstMatchStartCost.Reset(); FirstMatchStartCost.Watch = () => started++;
            FirstMatchStartCost.Asked = false; FirstMatchStartCost.Begin("launch"); True(!FirstMatchStartCost.Active && started == 0, "match_start: without the developer option nothing is watched");
            FirstMatchStartCost.Asked = true; FirstMatchStartCost.Begin("launch"); True(FirstMatchStartCost.Active && started == 1, "match_start: a launch is watched");
            for (int i = 0; i < 20; i++) True(FirstMatchStartCost.Drawn(), "match_start: the frames of the tap lock are not counted");
            FirstMatchStartCost.Mark("accepts_orders"); int after = 0; while (after < 100 && FirstMatchStartCost.Drawn()) after++;
            True(after == 5 && !FirstMatchStartCost.Active, "match_start: the log ends six frames after the first order can be given, got " + (after + 1));
            FirstMatchStartCost.Begin("launch"); True(started == 2, "match_start: the next launch is watched again");
            int drawn = 0; while (drawn < 10000 && FirstMatchStartCost.Drawn()) drawn++;
            True(drawn < 600 && !FirstMatchStartCost.Active, "match_start: a launch that never takes orders ends too");
        }
        finally { FirstMatchStartCost.Reset(); FirstMatchStartCost.Watch = watch; FirstMatchStartCost.Asked = asked; }
    }

    static List<string> MatchStartScene() => GameObject.Find("world").GetComponentsInChildren<Transform>(true)
        .Select(t => { var s = t.GetComponent<SpriteRenderer>(); return t.name + " " + t.position.ToString("F3") + " " + t.localScale.ToString("F3") + (s != null && s.sprite != null ? " " + s.sprite.name + " " + s.enabled : ""); }).ToList();

    static AshAndIronPresentation MatchStartWorld(Camera camera)
    {
        var id = FirstMatchSettings.AshfordOriginal;
        var direct = new AshAndIronPresentation(camera, new Dictionary<string, Material>()); direct.BuildWorld(id);
        var expected = MatchStartScene(); True(!direct.TakeUnused(), "match_start: a world built for a match is framed once, by its build");
        UnityEngine.Object.DestroyImmediate(GameObject.Find("world"));

        var menu = new AshAndIronPresentation(camera, new Dictionary<string, Material>());
        for (var i = 0; i < 2000; i++) True(!menu.PrepareMap(id) && menu.WorldMap == "", "match_start: without build the menu only paints");
        var frames = 0; while (!menu.PrepareMap(id, true) && frames < 2000) frames++;
        Equal(id, menu.WorldMap, "match_start: the menu builds the chosen map's world");
        var made = MatchStartScene();
        True(made.SequenceEqual(expected), "match_start: and it is the world a start builds itself (" + made.Count + "/" + expected.Count + ")");
        True(menu.TakeUnused() && !menu.TakeUnused(), "match_start: its first match is framed as a newly built world, once");
        return menu;
    }

    static void CampaignGroundTint(AshAndIronPresentation presentation)
    {
        var state = new MatchState();
        presentation.SetCampaignGroundTint(state);
        True(GameObject.Find("campaign ground tint") == null, "campaign_ground_tint: a normal match starts without the overlay");
        state.mission = new MatchMission { version = 1, id = "c1-04" };
        try
        {
            presentation.SetCampaignGroundTint(state);
            var plane = GameObject.Find("campaign ground tint");
            True(plane != null, "campaign_ground_tint: The Long Night tints a prepared world");
            var tint = plane.GetComponent<MeshRenderer>();
            var fog = plane.transform.parent.GetComponent<MeshRenderer>();
            var color = (Color32)tint.sharedMaterial.color;
            True(color.b > color.r && color.a > 0, "campaign_ground_tint: the night ground is cool");
            True(tint.sharedMaterial.renderQueue > 1991 && tint.sharedMaterial.renderQueue < fog.sharedMaterial.renderQueue
                && tint.sharedMaterial.passCount == 1
                && tint.sharedMaterial.mainTexture == Texture2D.whiteTexture
                && plane.GetComponent<MeshFilter>().sharedMesh == fog.GetComponent<MeshFilter>().sharedMesh,
                "campaign_ground_tint: one renderer shares the fog mesh, above ground detail and below fog");

            state.mission.id = "c1-06";
            presentation.SetCampaignGroundTint(state);
            True(GameObject.Find("campaign ground tint") == plane && !color.Equals((Color32)tint.sharedMaterial.color),
                "campaign_ground_tint: Under the Hill changes the palette on the same renderer");

            state.mission = null;
            presentation.SetCampaignGroundTint(state);
            True(GameObject.Find("campaign ground tint") == null,
                "campaign_ground_tint: switching to a normal match on the same world removes the overlay");
        }
        finally { presentation.SetCampaignGroundTint(null); }
    }

    static void MatchStartArt()
    {
        var loaded = ArtLoaded;
        List<string> Held() => loaded.Keys.Cast<string>().OrderBy(n => n).ToList();
        FirstMatchAtlasArt.Preload("dwarf", "elf"); FirstMatchAtlasArt.Preload("human", "orc"); var expected = Held();
        FirstMatchAtlasArt.Preload("dwarf", "elf");
        var calls = 0; var most = 0; var before = Held().Count;
        for (; calls < 100; calls++)
        {
            FirstMatchAtlasArt.PreloadStep("human", "orc");
            var now = Held(); if (now.SequenceEqual(expected)) break;
            now = now.Where(n => !n.StartsWith("dw") && !n.StartsWith("el")).ToList();
            most = Mathf.Max(most, now.Count - (calls == 0 ? 0 : before)); before = now.Count;
        }
        for (var i = 0; i < 40; i++) FirstMatchAtlasArt.PreloadStep("human", "orc");
        True(calls > 5 && most <= 1, "match_start: the art is read one atlas a frame (" + calls + " frames, at most " + most + ")");
        True(Held().SequenceEqual(expected), "match_start: and a match then holds exactly what it would have read itself");
    }

    static void MatchStartLock()
    {
        var f = new FirstMatchFlow(new MemorySetupStore(), new FakeProbe(), () => { }, () => { }, () => null);
        True(!f.OnlyTapLock, "match_start: a menu is more than the tap lock");
        var rt = RuntimeSource();
        True(rt.Contains("if(flow.OnlyTapLock&&state!=null){SyncWorld();ClampCamera();RenderUnits();}"), "match_start: the match is drawn while the lock holds input, without a tick");
        True(rt.Contains("if(density||!FirstMatchFlow.Enabled)presentation.BuildWorld();"), "match_start: with a menu no world is built before it is needed");
    }
}

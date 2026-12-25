using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-451: the review findings F-01 to F-04, through the runtime's own handlers. Logging is off: these probes add no pin lines.
    static void VerifyHudReview(StringBuilder keys)
    {
        var h = FirstMatchHud.WithExitRow(FirstMatchHud.Compute(720, 1280, new Rect(0, 0, 720, 1280), 2f));
        var root = new GameObject("AI-451 camera probe");
        bool logging = Debug.unityLogger.logEnabled;
        Debug.unityLogger.logEnabled = false;
        try
        {
            var camera = root.AddComponent<Camera>();
            camera.orthographic = true;
            camera.orthographicSize = 10f;
            VerifyInstructionAtOnce(h, camera);
            VerifyAnswerUnderAttack(h, camera);
            VerifyPanelCamera(camera);
            VerifyResourceTargetsWide();
        }
        finally { Debug.unityLogger.logEnabled = logging; Object.DestroyImmediate(root); }
        keys.Append(" hud_review=1");
    }

    static void VerifyInstructionAtOnce(HudLayout h, Camera camera)
    {
        using var p = new InputProbe(CardArena());
        p.Set("gameCamera", camera);
        string Header() => (string)p.Ret("HeaderText", h);
        void Refused() => p.Call("RefuseTraining", "Population full");
        Refused(); p.Call("ToggleSelectMode");
        Equal(FirstMatchSelection.SelectOnNotice, Header(), "hud_review: SELECT explains itself at once");
        p.Call("ToggleSelectMode");
        p.Select(5, 6); Refused(); p.Call("ToggleArm", FirstMatchCommandCard.ArmAdvance);
        Equal(FirstMatchCommandCard.ArmNotice(FirstMatchCommandCard.ArmAdvance), Header(), "hud_review: an armed order prompts at once");
        p.Call("Disarm");
        p.Select(2); Refused(); p.Call("BeginPlacement", "Farm");
        Equal(FirstMatchPlacement.StartNotice("Farm"), Header(), "hud_review: placement guides at once");
        p.Get<FirstMatchPlacement>("placing").Cancel();
        p.Call("RefreshCard"); Refused(); p.Call("CardTap", FirstMatchCommandCard.Build);
        Equal(FirstMatchSheet.InfoHint, Header(), "hud_review: the build sheet hints at once");
        p.Call("CloseSheet");
        Refused(); p.Call("TogglePause");
        Equal(FirstMatchCommandCard.PausedHint, Header(), "hud_review: pause explains itself at once");
    }

    static void VerifyAnswerUnderAttack(HudLayout h, Camera camera)
    {
        var s = BuildArena(500, 500);
        s.bank[0] = 2000;
        var hall = FirstMatchSimulation.Find(s, 1);
        hall.order = "Ready";
        using var p = new InputProbe(s);
        p.Set("gameCamera", camera);
        p.Set("selected", 1);
        p.Call("RefreshCard");
        p.Set("sheet", SheetKind.Recruit);
        var alert = p.Get<FirstMatchAttackAlert>("attackAlert");
        alert.Observe(s);
        s.tick++; hall.hp -= 5; alert.Observe(s);
        True((bool)p.Ret("AttackOwnsHeader"), "hud_review: the attack words hold the top line");
        string Bottom() => (string)p.Ret("BottomLine", h);
        p.Call("RefuseTraining", "Population full");
        Equal("Population full", Bottom(), "hud_review: a refusal is still seen during an attack");
        p.Get<HudToast>("toast").Clear();
        p.Call("Reject", "No units in the box. Selection kept.", 0, 0, false);
        Equal("No units in the box. Selection kept.", Bottom(), "hud_review: a refusal without its own toast is seen too");

        string hero = FirstMatchRaces.AldrenTheWarden, ask = FirstMatchCommandCard.ConfirmText(hero);
        p.Call("Train", hero);
        Equal(ask, Bottom(), "hud_review: the hero question is seen during an attack");
        var toast = p.Get<HudToast>("toast");
        True(toast.Active(p.Get<float>("buyUntil") - .01f), "hud_review: the question lasts as long as the second tap counts");
        toast.Clear();
        p.Call("Train", hero);
        Equal(hero, p.Get<string>("buyPending"), "hud_review: a tap after the question is gone only asks again");
        Equal(ask, Bottom(), "hud_review: and shows it again");
        p.Call("Train", hero);
        Equal("", p.Get<string>("buyPending"), "hud_review: the answer to a visible question goes to the rules");
        False(Bottom() == ask, "hud_review: the question leaves once it is answered");
    }

    static void VerifyPanelCamera(Camera camera)
    {
        using var p = new InputProbe(CardArena());
        p.Set("gameCamera", camera);
        p.Set("economyOpen", true);
        p.Set("touch", new FirstMatchTouch()); // built in Start, which the probe never runs
        p.Select(5, 6);
        Vector2 a = default, b = default;
        bool found = false;
        for (int y = 1; y < 20 && !found; y++)
            for (int x = 1; x < 20 && !found; x++)
            {
                a = new Vector2(Screen.width * x / 20f, Screen.height * y / 20f);
                b = a + new Vector2(60, 0);
                found = !(bool)p.Ret("IsHud", a) && !(bool)p.Ret("IsHud", b) && !(bool)p.Ret("IsHud", b + new Vector2(40, 0));
            }
        True(found, "hud_review: there is land beside the open panel");
        var samples = p.Get<List<TouchSample>>("touchFrame");
        void Frame(params TouchSample[] frame)
        {
            samples.Clear();
            samples.AddRange(frame);
            p.Call("TouchFrame");
        }
        False((bool)p.Ret("BeginCardTouch", a), "hud_review: a press on land is not held by the panel");
        var before = camera.transform.position;
        Frame(new TouchSample(1, TouchPhase.Began, a));
        Frame(new TouchSample(1, TouchPhase.Moved, b));
        Frame(new TouchSample(1, TouchPhase.Ended, b));
        True(camera.transform.position != before && p.Get<bool>("economyOpen"), "hud_review: a drag moves the map past the open panel");
        float size = camera.orthographicSize = 16f; // above the closest zoom, so a pinch has room
        Frame(new TouchSample(2, TouchPhase.Began, a), new TouchSample(3, TouchPhase.Began, b));
        Frame(new TouchSample(2, TouchPhase.Moved, a), new TouchSample(3, TouchPhase.Moved, b + new Vector2(40, 0)));
        Frame(new TouchSample(2, TouchPhase.Ended, a), new TouchSample(3, TouchPhase.Ended, b + new Vector2(40, 0)));
        True(camera.orthographicSize < size && p.Get<bool>("economyOpen"), "hud_review: a pinch zooms past the open panel");
        Frame(new TouchSample(4, TouchPhase.Began, a));
        Frame(new TouchSample(4, TouchPhase.Ended, a));
        False(p.Get<bool>("economyOpen"), "hud_review: a tap on land closes the panel");
        Equal("5,6", Sel(p), "hud_review: and leaves the selection alone");
        p.Set("economyOpen", true);
        var hud = (HudLayout)p.Ret("Hud");
        True((bool)p.Ret("BeginCardTouch", hud.ToPixels((Rect)p.Ret("EconomyPanel", hud)).center), "hud_review: a press on the panel stays with it");
        p.Call("EndCardTouch", hud.ToPixels((Rect)p.Ret("EconomyPanel", hud)).center);
        True(p.Get<bool>("economyOpen"), "hud_review: and keeps it open");
    }

    static void VerifyResourceTargetsWide()
    {
        foreach (var (w, ht, dpr) in new[] { (844f, 390f, 3f), (1920f, 1080f, 1f) })
        {
            var safe = new Rect(0, 0, w * dpr, ht * dpr);
            var hud = FirstMatchHud.Compute(safe.width, safe.height, safe, dpr);
            var chip = FirstMatchRuntime.LastAttackChip(hud);
            for (int i = 0; i < hud.Resources.Length; i++)
            {
                var target = FirstMatchEconomyInfo.ResourceTarget(hud, i);
                True(!target.Overlaps(hud.Notice) && !target.Overlaps(chip), "hud_review: wide resource targets leave the top line and LAST ATTACK clear");
            }
        }
    }
}

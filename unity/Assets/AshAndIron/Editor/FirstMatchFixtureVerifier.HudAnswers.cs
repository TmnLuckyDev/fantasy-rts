using System.Collections.Generic;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    static void VerifyHudAnswers(StringBuilder keys)
    {
        var h = FirstMatchHud.Compute(720, 1280, new Rect(0, 0, 720, 1280), 2f);
        VerifyHintPress(h);
        VerifyNoticeLifetime(h);
        VerifyStopAnswer(h);
        keys.Append(" hud_answers=1");
    }

    static void VerifyHintPress(HudLayout h)
    {
        var s = CardArena();
        using var p = new InputProbe(s);
        p.Select(FirstMatchGroup.Army(s)); // AI-306: with only part of the army selected, ARMY has the place of the hint
        p.Set("holdHintSeen", true);
        p.Set("holdHintUntil", Time.unscaledTime + FirstMatchHudTidy.HintSeconds);
        var hint = h.ToPixels(FirstMatchHudTidy.HintRect(h));
        var inside = hint.center;
        var outside = inside + new Vector2(0, 50);
        True(!hint.Contains(outside), "hud_answers: the drag can reach land outside the hint");
        var samples = p.Get<List<TouchSample>>("touchFrame");
        var touch = new FirstMatchTouch();
        float now = 0f;
        void Frame(params TouchSample[] frame)
        {
            samples.Clear();
            samples.AddRange(frame);
            p.Call("FilterHoldHintTouches", h);
            touch.Frame(samples, now += .05f, _ => false, _ => false); // no box mode: a drag on land pans
        }

        // A world finger already down can pan across the hint even when a second finger dismisses it.
        Frame(new TouchSample(1, TouchPhase.Began, outside));
        Frame(new TouchSample(1, TouchPhase.Moved, inside), new TouchSample(2, TouchPhase.Began, inside));
        Equal(0f, p.Get<float>("holdHintUntil"), "hud_answers: touching the hint closes it immediately");
        True(!touch.Multi && touch.PanPixels != Vector2.zero, "hud_answers: the existing world drag still pans");
        Frame(new TouchSample(1, TouchPhase.Ended, inside), new TouchSample(2, TouchPhase.Moved, outside));
        True(samples.Count == 1 && samples[0].Id == 1, "hud_answers: no movement from the captured finger reaches the arbiter");
        Frame(new TouchSample(2, TouchPhase.Ended, outside));
        True(samples.Count == 0 && !touch.Tapped && !touch.Boxed && touch.PanPixels == Vector2.zero && touch.ZoomRatio == 1f,
            "hud_answers: the captured release cannot become a world action");

        Frame(new TouchSample(3, TouchPhase.Began, inside));
        Frame(new TouchSample(3, TouchPhase.Ended, inside));
        True(touch.Tapped, "hud_answers: the same rectangle is land again on the next press");

        p.Set("holdHintUntil", Time.unscaledTime + FirstMatchHudTidy.HintSeconds);
        var mouse = new FirstMatchGesture(FirstMatchGesture.MouseSlopPixels);
        mouse.Down(inside.x, inside.y, 0f, (bool)p.Ret("ConsumeHoldHint", inside, h), boxMode: true);
        False(mouse.Move(outside.x, outside.y, out _, out _) || mouse.BoxDragging || mouse.UpBox(outside.x, outside.y, out _) ||
            mouse.Up(inside.x, inside.y, .1f), "hud_answers: a claimed mouse press has no pan, box or click");
        False((bool)p.Ret("ConsumeHoldHint", inside, h), "hud_answers: a later mouse press is free");
    }

    static void VerifyNoticeLifetime(HudLayout h)
    {
        var s = CardArena();
        using var p = new InputProbe(s);
        string At(float time) => (string)p.Ret("NoticeAt", time);
        p.Call("RefuseTraining", "Population full");
        float expiry = p.Get<float>("noticeUntil");
        Equal("Population full", At(expiry - .01f), "hud_answers: a refusal has time to be read");
        Equal("", At(expiry), "hud_answers: a population refusal expires");

        p.Select(5, 6);
        p.Call("ToggleArm", FirstMatchCommandCard.ArmAdvance);
        Equal(FirstMatchCommandCard.ArmNotice(FirstMatchCommandCard.ArmAdvance), At(expiry + 30f),
            "hud_answers: a target prompt lasts as long as it is armed");
        p.Call("Disarm");
        Equal("", At(expiry + 30f), "hud_answers: disarming removes the prompt");

        var placing = p.Get<FirstMatchPlacement>("placing");
        placing.Begin("Farm", 12, 12);
        Equal(FirstMatchPlacement.StartNotice("Farm"), At(expiry + 30f), "hud_answers: build guidance survives the ordinary deadline");
        placing.Cancel();
        Equal("", At(expiry + 30f), "hud_answers: ending placement removes the prompt");

        var cameraRoot = new GameObject("AI-447 attack header probe");
        try
        {
            p.Set("gameCamera", cameraRoot.AddComponent<Camera>());
            p.Set("sheet", SheetKind.Recruit);
            p.Call("RefuseTraining", "Population full");
            var alert = p.Get<FirstMatchAttackAlert>("attackAlert");
            var hall = FirstMatchSimulation.Find(s, 1);
            alert.Observe(s);
            True(p.Ret("OffScreenAlert") == null, "hud_answers: no alert before damage");
            s.tick++; hall.hp -= 5; alert.Observe(s);
            var hit = (FirstMatchAttackAlert.Entry)p.Ret("OffScreenAlert");
            Equal(FirstMatchAttackAlert.BaseText, (string)p.Ret("AttackHeaderText", h, hit),
                "hud_answers: a real hit replaces a fresh refusal while Recruit covers the fight");
            p.Set("sheet", SheetKind.None);
            p.Set("overviewOpen", true);
            Equal(FirstMatchAttackAlert.BaseText, (string)p.Ret("AttackHeaderText", h, hit),
                "hud_answers: a real hit also owns the header over the large map");
        }
        finally { Object.DestroyImmediate(cameraRoot); }
    }

    static void VerifyStopAnswer(HudLayout h)
    {
        var s = Arena();
        var footman = Unit(s, 12, 0, "Footman", 10, 10);
        var grunt = Unit(s, 13, 1, "Grunt", 11, 10);
        using var p = new InputProbe(s);
        p.Select(footman.id);
        Accept(s, 1, grunt.id, "Attack", 0, 0, footman.id);
        int before = footman.hp, enemyBefore = grunt.hp;
        p.Call("Issue", "Stop", 0, 0, 0);
        const string answer = "Holding. Won't fight back until ordered.";
        Equal(answer, (string)p.Ret("HeaderText", h), "hud_answers: STOP explains its effect");
        True(LabelFits(answer, h.Notice, FirstMatchHud.FontUnits(h.CssScale)), "hud_answers: STOP fits one line at 360 CSS px");
        for (int i = 0; i < 20; i++) FirstMatchSimulation.Step(s, NoThink);
        True(footman.hp < before, "hud_answers: the enemy really struck");
        Equal((10, 10, "Stop", enemyBefore), (footman.x, footman.y, footman.order, grunt.hp),
            "hud_answers: the stopped soldier holds and does not fight back");
        Accept(s, 0, footman.id, "Attack", 0, 0, grunt.id);
        for (int i = 0; i < 12; i++) FirstMatchSimulation.Step(s, NoThink);
        True(grunt.hp < enemyBefore, "hud_answers: a new attack order restores fighting");
    }
}

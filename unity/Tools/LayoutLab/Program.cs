using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using AshAndIron.Game;
using AshAndIron.Game.View;
using UnityEngine;

static class Program
{
    const float Epsilon = .012f;
    static readonly Dictionary<string, (int Count, string First)> Failures = new();
    static readonly Dictionary<string, long> PeakTicks = new();
    static readonly Dictionary<Type, FieldInfo[]> Fields = new();
    static readonly (string Name, Rect Rect)[] Rects = new (string, Rect)[80];
    static readonly RematchStatus[] Rematches = (RematchStatus[])Enum.GetValues(typeof(RematchStatus));
    static HudLayout hud;
    static string size;
    static int evaluations;
    static int deferredTalk;
    static (int Width, int Height, float Sharpness, bool Large) sample;
    static int slot;
    static readonly List<((int Width, int Height, float Sharpness, bool Large) Sample, int Slot, string Page)> Slow = new();
    static long[] retryTicks;
    static int retrySlot, retryRun;

    static int Main(string[] args)
    {
        try { return Run(args); }
        catch (Exception error) { Console.Error.WriteLine(error); return 1; }
    }

    static int Run(string[] args)
    {
        Sweep(true);
        GC.Collect();
        Sweep(false);
        int timingFailures = 0;
        double worstRetry = 0;
        retryTicks = new long[7];
        foreach (var slow in Slow)
        {
            retrySlot = slow.Slot;
            for (retryRun = 0; retryRun < retryTicks.Length; retryRun++)
                CheckSize(slow.Sample.Width, slow.Sample.Height, slow.Sample.Sharpness, slow.Sample.Large, false);
            Array.Sort(retryTicks);
            double median = 1000d * retryTicks[retryTicks.Length / 2] / Stopwatch.Frequency;
            worstRetry = Math.Max(worstRetry, median);
            if (median >= 1)
            {
                timingFailures++;
                Console.WriteLine($"{slow.Page} {slow.Sample}: {median:F3} ms retry median");
            }
        }
        foreach (var failure in Failures)
            Console.WriteLine($"{failure.Key}: {failure.Value.Count} ({failure.Value.First})");
        Console.WriteLine($"{deferredTalk:N0} dialogue cases deferred behind occupied HUD slots");
        foreach (var peak in PeakTicks)
            Console.WriteLine($"{peak.Key}: {peak.Value * 1000d / Stopwatch.Frequency:F3} ms peak sampled");
        Console.WriteLine($"{evaluations:N0} timed layout calls, {Failures.Count} distinct geometry failure groups, {Slow.Count} wall-clock samples at or above 1 ms");
        Console.WriteLine($"{timingFailures} repeatable timing failures, {worstRetry:F3} ms worst median of seven retries");
        return Failures.Count == 0 && timingFailures == 0 ? 0 : 1;
    }

    static void Sweep(bool warm)
    {
        foreach (bool large in new[] { false, true })
        foreach (float dpr in new[] { 1f, 1.5f, 2f, 2.625f, 3f, 3.5f })
        for (int w = 300; w <= 1000; w += warm ? 350 : 7)
        for (int h = 480; h <= 1100; h = Math.Min(1100, h + (warm ? 310 : 11)))
        {
            CheckSize(w, h, dpr, large, warm);
            if (h == 1100) break;
        }
        if (warm) Failures.Clear();
    }

    static void CheckSize(int w, int h, float dpr, bool large, bool warm)
    {
        sample = (w, h, dpr, large);
        slot = 0;
        FirstMatchComfort.LargeText = large;
        size = $"{w}x{h} @{dpr} large={large}";
        float pxW = w * dpr, pxH = h * dpr;
        long start = Stopwatch.GetTimestamp();
        hud = FirstMatchHud.Compute(pxW, pxH, new Rect(0, 0, pxW, pxH), dpr);
        if (!warm) Time("hud", start);
        Check("hud", hud, "|Menu|Base|Stop|Card4|", "|Menu|Base|Stop|Toast|AlertBtn|MiniBig|Card4|");
        if (Math.Abs(hud.Stop.yMax - (hud.Bottom.y - FirstMatchHud.VGap)) * hud.CssScale > Epsilon)
            Fail("hud", "STOP BUILDING anchor");
        start = Stopwatch.GetTimestamp();
        var resources = new Rect[6] { hud.Menu, hud.Base, default, default, default, default };
        for (int i = 0; i < 4; i++) resources[i + 2] = FirstMatchEconomyInfo.ResourceTarget(hud, i);
        CheckButtons("resources", start, warm, resources);
        start = Stopwatch.GetTimestamp();
        var shrunk = FirstMatchHud.Shrunk(hud, false);
        Check("shrunk", shrunk, "|Idle|SelectMode|Card3|", "|Idle|SelectMode|Card3|", false, warm, start);
        foreach (int skills in new[] { 3, 4 })
        {
            bool army = skills == 3;
            start = Stopwatch.GetTimestamp();
            var skillHud = hud;
            skillHud.Deselect = FirstMatchSkills.Deselect(hud, skills, army);
            var strip = new Rect[5];
            for (int i = 0; i < skills; i++) strip[i] = FirstMatchSkills.ButtonRect(skillHud, i, skills, army);
            if (army)
            {
                float width = FirstMatchSkills.ArmyWidthFor(skillHud, skills);
                strip[3] = new Rect(skillHud.Deselect.x - hud.GapX - width, hud.Deselect.y, width, hud.ControlH);
            }
            strip[4] = skillHud.Deselect;
            CheckButtons("skill strip", start, warm, strip);
        }
        float font = FirstMatchHud.FontUnits(hud.CssScale);
        start = Stopwatch.GetTimestamp();
        Check("talk scene", FirstMatchDialogueLayout.Scene(hud, font * 1.4f, font * 2.7f), "|Menu|Skip|", null, false, warm, start);
        start = Stopwatch.GetTimestamp();
        float goal = hud.Top.yMax + 48 * hud.UnitsPerCss;
        float messageTop = Math.Max(goal, hud.MiniBig.yMax);
        var message = new Rect(hud.Menu.x, messageTop, 230 * hud.UnitsPerCss, hud.Toast.height);
        var dialogue = FirstMatchDialogueLayout.Talk(hud, font * 1.22f, font * 2.44f, message, hud.MiniBig.yMax, goal);
        Check("talk", dialogue, "|Panel|", null, false, warm, start);
        if (dialogue.Panel.width > 0) Pair("talk", "panel", dialogue.Panel, "message", message);
        else if (!warm && retryTicks == null) deferredTalk++;
        start = Stopwatch.GetTimestamp();
        Check("talk alone", FirstMatchDialogueLayout.Talk(hud, font * 1.22f, font * 2.44f, default, 0, 0), "|Panel|", null, false, warm, start);
        start = Stopwatch.GetTimestamp();
        var hero = FirstMatchSetupScreen.ComputeHero(hud);
        for (int i = 0; i < hero.Rows.Length; i++) hero.Rows[i].xMax = hero.Skills[i].x - 6;
        Check("hero", hero, "|Rows|Skills|Back|", null, false, warm, start);
        start = Stopwatch.GetTimestamp();
        Check("match menu", FirstMatchOnlineMenu.Compute(hud), "|Top|Bottom|Comfort|", null, false, warm, start);
        foreach (var sheet in new[] { SheetKind.Skills, SheetKind.Build, SheetKind.Research, SheetKind.Hall, SheetKind.Recruit })
        {
            start = Stopwatch.GetTimestamp();
            var layout = FirstMatchSheet.Compute(hud, sheet);
            if (!warm) Time("match sheets", start);
            if (sheet == SheetKind.Skills || sheet == SheetKind.Build)
            {
                if (sheet == SheetKind.Skills)
                    for (int i = 0; i < layout.Rows.Length; i++)
                    {
                        if (layout.Rows[i].height < layout.Starts[i].height - Epsilon)
                            Fail("skill sheet", "row shorter than its button");
                        layout.Rows[i].xMax = layout.Starts[i].x;
                    }
                Check(sheet == SheetKind.Skills ? "skill sheet" : "build sheet", layout,
                    "|Starts|Build|Close|" + (sheet == SheetKind.Build ? "Rows|" : ""),
                    "|Title|Rows|Starts|InfoText|Build|Close|");
            }
            else Check("match sheets", layout, "|Starts|Confirm|Close|");
        }
        start = Stopwatch.GetTimestamp();
        var awareness = FirstMatchHud.AwarenessRow(hud);
        var buttons = new Rect[6];
        for (int i = 0; i < 2; i++) buttons[i] = FirstMatchHud.AwarenessSlot(awareness, i);
        for (int i = 0; i < 4; i++) buttons[i + 2] = FirstMatchHud.GroupSlot(awareness, i);
        CheckButtons("awareness", start, warm, buttons);

        foreach (bool online in new[] { false, true })
        foreach (int state in new[] { 0, 1, 2 })
        {
            bool saved = state == 1, back = state == 2;
            start = Stopwatch.GetTimestamp();
            var menu = FirstMatchSetupScreen.Compute(hud, saved, back, 5, online, true);
            if (!warm) Time("menu", start);
            Check("menu", menu, "|Help|Medals|Campaign|Practice|Skip|Cards|Hero|Play|Resume|Difficulty|Map|Settings|Opponent|Online|Back|",
                "|Help|Medals|Campaign|Practice|Skip|Cards|Hero|Play|Resume|Difficulty|Map|Settings|Opponent|Online|Back|", true);
            start = Stopwatch.GetTimestamp();
            var quiet = FirstMatchSetupScreen.Compute(hud, saved, back, 5, online);
            if (!warm) Time("menu", start);
            Check("menu", quiet, "|Help|Medals|Campaign|Cards|Hero|Play|Resume|Difficulty|Map|Settings|Opponent|Online|Back|",
                MenuSlots(quiet), true);
            if (Math.Abs(menu.Play.y - quiet.Play.y) * hud.CssScale > Epsilon ||
                Math.Abs(menu.Play.x - quiet.Play.x) * hud.CssScale > Epsilon)
                Fail("menu", "PLAY moves with practice");
        }

        start = Stopwatch.GetTimestamp(); Check("campaign list", CampaignLayouts.List(hud), "|Rows|Back|Go|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("brief", CampaignLayouts.Brief(hud, 2, 4, true, 6), "|Skills|Difficulty|Primary|Back|Restart|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("brief", CampaignLayouts.Brief(hud, 2, 1, false), "|Skills|Difficulty|Primary|Back|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("campaign end", CampaignLayouts.End(hud, 3, 2, true), "|Primary|Again|Campaign|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("campaign loss", CampaignLayouts.End(hud, 3, 0, false), "|Primary|Campaign|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("kit", FirstMatchKitScreen.Compute(hud, 6), "|Standard|Rows|Back|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("how", FirstMatchSetupScreen.ComputeHow(hud, true), "|Practice|Back|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("pick map", FirstMatchPick.Compute(hud, PickKind.Map, 6, false), "|Rows|Styles|Back|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("pick opponent", FirstMatchPick.Compute(hud, PickKind.Opponent, 5, false, 5), "|Rows|Styles|Back|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("pick first land", FirstMatchPick.Compute(hud, PickKind.Opponent, 5, true), "|Rows|Back|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("pick race", FirstMatchPick.Compute(hud, PickKind.Player, 5, true), "|Rows|Back|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("medals", FirstMatchMedals.ComputeList(hud), "|Back|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("confirm", FirstMatchSetupScreen.ComputeConfirm(hud), "|Keep|Replace|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("settings", FirstMatchSettingsScreen.Compute(hud), "|Minus|Plus|Tiers|Sound|Reset|Save|Close|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("comfort", FirstMatchComfortScreen.Compute(hud, true), "|Buttons|Back|EdgeScroll|", null, false, warm, start);
        foreach (var step in new[] { OnlineStep.Menu, OnlineStep.Join, OnlineStep.Room })
        {
            start = Stopwatch.GetTimestamp();
            var layout = FirstMatchOnlineScreen.Compute(hud, step);
            Check(step == OnlineStep.Menu ? "online menu" : step == OnlineStep.Join ? "join" : "room", layout, "|Primary|Secondary|Map|Tertiary|Del|Go|Cancel|Race|Hero|Keys|Copy|", null, false, warm, start);
        }
        start = Stopwatch.GetTimestamp(); Check("invite", FirstMatchOnlineScreen.Compute(hud, OnlineStep.Join, true), "|Go|Cancel|", null, false, warm, start);
        start = Stopwatch.GetTimestamp(); Check("result", FirstMatchResultScreen.Compute(hud, easier: true, medals: 3, goalLine: true), "|PlayAgain|Menu|Easier|", null, false, warm, start);
        foreach (RematchStatus rematch in Rematches)
        {
            start = Stopwatch.GetTimestamp();
            Check("online result", FirstMatchResultScreen.Compute(hud, true, rematch),
                "|Menu|Rematch|CancelRematch|", null, false, warm, start);
        }
    }

    static string MenuSlots(SetupLayout menu) =>
        "|Help|Medals|Campaign|Practice|Skip|Cards|Hero|Play|Resume|Difficulty|Map|Settings|Opponent|Online|Back|Info|" +
        (menu.ShowTitle ? "Tag|TitleA|TitleB|Ornament|" : menu.OneLine ? "TitleA|" : "");

    static void CheckButtons(string page, long start, bool warm, Rect[] buttons)
    {
        if (!warm) Time(page, start);
        for (int i = 0; i < buttons.Length; i++)
        {
            Bounds(page, "button " + i, buttons[i], true);
            for (int j = 0; j < i; j++) Pair(page, "button " + i, buttons[i], "button " + j, buttons[j]);
        }
    }

    static void Check<T>(string page, T layout, string targets, string only = null,
        bool setup = false, bool warm = false, long start = 0) where T : struct
    {
        if (!warm && start != 0) Time(page, start);
        if (!Fields.TryGetValue(typeof(T), out var fields)) Fields[typeof(T)] = fields = typeof(T).GetFields();
        int count = 0;
        object boxed = layout;
        foreach (var field in fields)
        {
            string key = "|" + field.Name + "|";
            if (only != null && !only.Contains(key) && field.Name != "Panel") continue;
            bool target = targets.Contains(key);
            if (field.GetValue(boxed) is Rect rect) Add(field.Name, rect, target);
            else if (field.GetValue(boxed) is Rect[] row)
                foreach (var cell in row) Add(field.Name, cell, target);
        }
        for (int i = 0; i < count; i++)
        for (int j = 0; j < i; j++)
            Pair(page, Rects[i].Name, Rects[i].Rect, Rects[j].Name, Rects[j].Rect);

        void Add(string name, Rect rect, bool target)
        {
            if (rect.width == 0 && rect.height == 0) return;
            if (setup && name == "Hero" && rect.height == 0) return;
            Bounds(page, name, rect, target);
            if (name != "Panel" && rect.width > 0 && rect.height > 0)
                Rects[count++] = (name, rect);
        }
    }

    static void Time(string page, long start)
    {
        long elapsed = Stopwatch.GetTimestamp() - start;
        int currentSlot = slot++;
        if (retryTicks != null)
        {
            if (currentSlot == retrySlot) retryTicks[retryRun] = elapsed;
            return;
        }
        if (!PeakTicks.TryGetValue(page, out var peak) || elapsed > peak) PeakTicks[page] = elapsed;
        evaluations++;
        if (elapsed >= Stopwatch.Frequency / 1000d) Slow.Add((sample, currentSlot, page));
    }

    static void Bounds(string page, string name, Rect r, bool target)
    {
        float s = hud.CssScale;
        if (!float.IsFinite(r.xMax) || !float.IsFinite(r.yMax) ||
            Math.Min(Math.Min(r.x, r.y), Math.Min(r.width, r.height)) * s < -Epsilon ||
            Math.Max(r.xMax - hud.Width, r.yMax - hud.Height) * s > Epsilon)
            Fail(page, name + " bounds", $"{r.x*s:F1},{r.y*s:F1} {r.width*s:F1}x{r.height*s:F1}");
        if (target && Math.Min(r.width, r.height) * s < 48 - Epsilon)
            Fail(page, name + " touch", $"{r.width*s:F1}x{r.height*s:F1}");
    }

    static void Pair(string page, string name, Rect a, string other, Rect b)
    {
        float overlap = Math.Min(Math.Min(a.xMax, b.xMax) - Math.Max(a.x, b.x),
            Math.Min(a.yMax, b.yMax) - Math.Max(a.y, b.y));
        if (overlap * hud.CssScale > Epsilon) Fail(page, name + " overlaps " + other);
    }

    static void Fail(string page, string problem, string detail = "")
    {
        if (retryTicks != null) return;
        string key = page + " " + problem;
        Failures.TryGetValue(key, out var item);
        Failures[key] = (item.Count + 1, item.First ?? (size + " " + detail));
    }
}

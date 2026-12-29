using AshAndIron.Game;
using AshAndIron.Game.Rules;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-301j: the findings of the independent review of the hero skills (the computer's Flare and Brace are in VerifyComputerKit).
    static void VerifyAi301jReview(System.Text.StringBuilder keys)
    {
        // MENU and a page over the match put the armed order down; MOVE and ATTACK MOVE stay for the maps that take them.
        True(FirstMatchTouchFlow.Disarms(true, false, false) && FirstMatchTouchFlow.Disarms(true, false, true), "review_menu: MENU disarms everything");
        True(FirstMatchTouchFlow.Disarms(false, true, false), "review_menu: a page disarms a skill");
        False(FirstMatchTouchFlow.Disarms(false, true, true) || FirstMatchTouchFlow.Disarms(false, false, false), "review_menu: a map order and an open field keep it");
        var runtime = System.IO.File.ReadAllText(Application.dataPath + "/AshAndIron/Runtime/FirstMatchRuntime.cs");
        int at = runtime.IndexOf("FirstMatchTouchFlow.Disarms(menuOpen", System.StringComparison.Ordinal);
        True(at > 0 && at < runtime.IndexOf("if(flow!=null&&flow.Blocking)", System.StringComparison.Ordinal), "review_menu: the Runtime disarms before any early return");
        keys.Append(" review_menu=1");

        // The axe lands at most 2.5 cells from where it was aimed, and no coordinate wraps into range.
        var s = SkillMatch(0, 3, new[] { 34 }, out var h); int cx = h.x, cy = h.y;
        var foe = SkillFoe(s, 1, Role.Blade, cx + 4, cy);
        foreach (var aim in new[] { new Vector2Int(cx - 1, cy), new Vector2Int(cx + 1, cy), new Vector2Int(int.MaxValue, cy), new Vector2Int(int.MinValue + cx, cy), new Vector2Int(cx, int.MaxValue) })
        {
            True(SkillCastAt(s, h, 34, aim.x, aim.y) != "", "review_axe: refused at " + aim);
            Equal(0, FirstMatchKits.CooldownLeft(s, 0, 34), "review_axe: nothing spent at " + aim);
        }
        Equal("", SkillCastAt(s, h, 34, cx + 2, cy), "review_axe: two cells from the enemy");
        keys.Append(" review_axe=1");

        // A Fire Pot with nobody under it is refused by the preview as by the rules.
        s = SkillMatch(0, 4, new[] { 35 }, out h); cx = h.x; cy = h.y;
        Equal(FirstMatchSkills.EmptyBlastNotice, FirstMatchSkills.Snap(s, h, 35, cx + 3, cy, out _, out _, out _), "review_pot: preview");
        True(SkillCastAt(s, h, 35, cx + 3, cy) != "" && FirstMatchKits.CooldownLeft(s, 0, 35) == 0, "review_pot: rules");
        SkillFoe(s, 1, Role.Blade, cx + 3, cy);
        Equal("", FirstMatchSkills.Snap(s, h, 35, cx + 3, cy, out int x, out int y, out _), "review_pot: somebody there"); Equal("", SkillCastAt(s, h, 35, x, y), "review_pot: and it casts");
        keys.Append(" review_pot=1");

        // The drawn caltrop line is the rules' line for both seats and every heading, also aimed at the hero's own cell.
        for (int seat = 0; seat < 2; seat++)
        {
            s = SkillMatch(seat, 2, new[] { 28 }, out h); var cells = new Vector2Int[4]; int slot = seat * FirstMatchKits.Slots + FirstMatchKits.SlotOf(s, seat, 28);
            int drawn = 0;
            for (int dx = -2; dx <= 2; dx += 2)
                for (int dy = -2; dy <= 2; dy += 2)
                {
                    if (!FirstMatchTerrain.IsPassable(s, h.x + dx, h.y + dy))
                    { s.kits.ready[slot] = 0; Equal(FirstMatchSkills.BlockedNotice, FirstMatchSkills.Snap(s, h, 28, h.x + dx, h.y + dy, out _, out _, out _), "review_caltrops: blocked " + seat + " " + dx + "," + dy); continue; }
                    drawn++;
                    s.kits.ready[slot] = 0; FirstMatchSkills.Caltrops(h, h.x + dx, h.y + dy, cells, seat);
                    Equal("", SkillCastAt(s, h, 28, h.x + dx, h.y + dy), "review_caltrops: cast " + seat + " " + dx + "," + dy);
                    int data = s.kits.data[slot];
                    for (int i = -1; i <= 2; i++) Equal(new Vector2Int((data & 1023) + ((data >> 20 & 3) - 1) * i, (data >> 10 & 1023) + ((data >> 22 & 3) - 1) * i), cells[i + 1], "review_caltrops: seat " + seat + " aim " + dx + "," + dy + " cell " + i);
                }
            True(drawn >= 6, "review_caltrops: headings tried " + drawn);
        }
        keys.Append(" review_caltrops=1");
    }
}

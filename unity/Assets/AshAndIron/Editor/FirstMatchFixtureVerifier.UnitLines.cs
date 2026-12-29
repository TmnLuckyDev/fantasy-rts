using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using AshAndIron.Game;
using AshAndIron.Game.Rules;
using AshAndIron.QuantumData;
using UnityEngine;

public static partial class FirstMatchFixtureVerifier
{
    // AI-483 unit_lines: every phrase of every soldier's line is true in the live rule tables (compared within the race's own
    // soldiers), and the list's rows keep their height.
    static void VerifyUnitLines(StringBuilder keys)
    {
        var large = FirstMatchComfort.LargeText;
        try { UnitLineClaims(); UnitLineGeometry(); SoldierCounterClaims(); }
        finally { FirstMatchComfort.LargeText = large; }
        keys.Append(" unit_lines=1");
    }

    static void SoldierCounterClaims()
    {
        Equal("bdc7d753", SoldierCounters.Fingerprint, "soldier counter table fingerprint");
        string room = new AshAndIron.Game.View.RoomSetup().Encode(SoldierCounters.Fingerprint);
        True(AshAndIron.Game.View.RoomSetup.TryParse(room, out _, out _, SoldierCounters.Fingerprint), "matching soldier table joins");
        True(!AshAndIron.Game.View.RoomSetup.TryParse(room, out _, out _, "00000000"), "different soldier table cannot join");
        Equal(23, FirstMatchSimulation.CounterDamage(FirstMatchRaces.Pikeman, FirstMatchRaces.Grunt, 20), "guard hits close troop harder");
        Equal(20, FirstMatchSimulation.CounterDamage(FirstMatchRaces.Grunt, FirstMatchRaces.Pikeman, 20), "reverse edge is neutral");
        foreach (var race in FirstMatchRaces.AllRaceIds)
        {
            var soldiers = LineRoles.Select(role => FirstMatchRaces.Kind(race, role)).Where(k => FirstMatchRaces.Of(k).IsTrainable);
            foreach (var target in LineRoles)
                True(soldiers.Any(k => SoldierCounters.Bonus((int)FirstMatchRaces.Of(k).Role, (int)target) > 0), race + " answers " + target);
            foreach (var role in new[] { Role.Worker, Role.Vanguard, Role.Pathfinder, Role.Headquarters, Role.Barracks })
                foreach (var kind in soldiers)
                {
                    string other = FirstMatchRaces.Kind(race, role);
                    Equal(20, FirstMatchSimulation.CounterDamage(kind, other, 20), "protected target " + role);
                    Equal(20, FirstMatchSimulation.CounterDamage(other, kind, 20), "protected attacker " + role);
                }
        }
    }

    static readonly Role[] LineRoles = { Role.Blade, Role.Polearm, Role.Ranged, Role.Marksman, Role.Heavy, Role.Siege, Role.Support };

    static void UnitLineClaims()
    {
        foreach (var race in FirstMatchRaces.AllRaceIds)
        {
            var soldiers = LineRoles.Select(role => FirstMatchRaces.Kind(race, role)).Where(k => FirstMatchRaces.Of(k).IsTrainable).ToList();
            foreach (var bonus in new[] { 0, 12, 24, 36 }) // Ranged Reach research, levels 0 to 3
            {
                foreach (var kind in soldiers)
                {
                    var role = FirstMatchRaces.RoleOf(kind).Value;
                    var line = FirstMatchUnitLines.Of(kind, role == Role.Ranged || role == Role.Marksman ? bonus : 0);
                    string at = "unit_lines: " + kind + " \"" + line + "\"";
                    True(line.Length > 0 && line.Length <= FirstMatchUnitLines.MaxLength, at + " is short");
                    Claims(race, soldiers, kind, bonus, line, at);
                }
            }
            foreach (var role in new[] { Role.Worker, Role.Scout, Role.Vanguard, Role.Pathfinder, Role.Transport, Role.Warship, Role.Barracks })
                Equal("", FirstMatchUnitLines.Of(FirstMatchRaces.Kind(race, role)), "unit_lines: no line for the " + race + " " + role);
        }
    }

    // Each known phrase is struck from the line as it is proved; anything left over is a claim nobody checks.
    static void Claims(string race, List<string> soldiers, string kind, int bonus, string line, string at)
    {
        var r = FirstMatchRaces.Of(kind);
        var others = soldiers.Where(k => k != kind).Select(FirstMatchRaces.Of).ToList();
        var blade = FirstMatchRaces.Of(FirstMatchRaces.Kind(race, Role.Blade));
        var rest = line.ToLowerInvariant();
        void Claim(string phrase, Func<bool> holds)
        {
            int i = rest.IndexOf(phrase, StringComparison.Ordinal);
            if (i < 0) return;
            True(holds(), at + ": \"" + phrase + "\" is true");
            rest = rest.Remove(i, phrase.Length);
        }
        int Cost(FirstMatchRaces.Stats x) => x.Gold + x.Wood;
        int reach = r.Role == Role.Ranged || r.Role == Role.Marksman ? bonus : 0;
        bool Shoots(int cells) => FirstMatchCombat.InReach(kind, 0, 0, FirstMatchRaces.Footman, cells, 0, reach);
        for (int n = 1; n <= 9; n++)
        {
            int cells = n;
            Claim("range " + n + " cells", () => Shoots(cells) && !Shoots(cells + 1));
            Claim("range " + n + ",", () => Shoots(cells) && !Shoots(cells + 1));
        }
        int Hits(Role target) => SoldierCounters.Bonus((int)r.Role, (int)target);
        Claim("close + vs backline", () => Hits(Role.Ranged) > 0 && Hits(Role.Marksman) > 0 && Hits(Role.Siege) > 0 && Hits(Role.Support) > 0);
        Claim("guard + vs close", () => Hits(Role.Blade) > 0 && Hits(Role.Heavy) > 0);
        Claim("shooter + vs guards", () => Hits(Role.Polearm) > 0);
        Claim("rear weak vs close", () => SoldierCounters.Bonus((int)Role.Blade, (int)r.Role) > 0 && SoldierCounters.Bonus((int)Role.Heavy, (int)r.Role) > 0);
        Claim("very cheap", () => others.All(o => Cost(r) < Cost(o)));
        Claim("cheap", () => others.All(o => Cost(r) <= Cost(o)));
        Claim("close fighter", () => r.Damage > 0 && r.BaseRange < 2 * FirstMatchCombat.UnitsPerCell);
        Claim("tougher than bladedancer", () => kind != FirstMatchRaces.Bladedancer && r.Hp > FirstMatchRaces.Of(FirstMatchRaces.Bladedancer).Hp);
        Claim("very tough", () => others.All(o => r.Hp > o.Hp));
        Claim("tough", () => r.Hp > blade.Hp);
        Claim("good armor", () => r.Armor > blade.Armor);
        Claim("heavy armor", () => others.All(o => r.Armor >= o.Armor));
        Claim("no armor", () => r.Armor == 0);
        Claim("frail", () => others.Where(o => o.Damage > 0).All(o => r.Hp <= o.Hp));
        Claim("fast", () => others.All(o => r.Pace <= o.Pace) && r.Pace < blade.Pace); // pace = ticks per step: lower is faster
        Claim("slow", () => others.All(o => r.Pace >= o.Pace) && r.Pace > blade.Pace);
        Claim("hard hits", () => r.Damage > blade.Damage && r.Damage > FirstMatchRaces.Of(FirstMatchRaces.Kind(race, Role.Ranged)).Damage);
        Claim("hides by trees", () => (bool)typeof(FirstMatchRaces).GetMethod("HasElfAmbush", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { kind }));
        Claim("hits two at once", () => kind == FirstMatchRaces.Ogre && FirstMatchRaces.OgreCleavePercent > 0);
        Claim("hurts workers more", () => FirstMatchRaces.GhoulBonus(kind, new MatchUnit { kind = FirstMatchRaces.Kind(race, Role.Worker) }) > 0);
        Claim("shield wall", () => FirstMatchAbilities.Of(kind)?.Name == "Shield Wall");
        Claim("heals allies", () => FirstMatchAbilities.Of(kind)?.Name == "Mend");
        Claim("raises dead", () => FirstMatchAbilities.Of(kind)?.Name == "Raise the Fallen");
        Claim("no attack", () => r.Damage == 0);
        Claim("wrecks far-off buildings", () => FirstMatchCombat.SiegeAdjust(kind, FirstMatchRaces.TownHall) > 0 &&
            others.Where(o => o.Role != Role.Ranged && o.Role != Role.Marksman).All(o => o.BaseRange < FirstMatchCombat.SiegeStructureRange) &&
            others.All(o => o.BaseRange < Math.Max(r.BaseRange, FirstMatchCombat.SiegeStructureRange)));
        Claim(" and ", () => true); // the one joining word
        Equal("", new string(rest.Where(char.IsLetterOrDigit).ToArray()), at + ": every word is checked");
    }

    static void UnitLineGeometry()
    {
        Equal("2,3,3,3", FirstMatchRecruit.Lines(false, false) + "," + FirstMatchRecruit.Lines(true, false) + "," + FirstMatchRecruit.Lines(true, true) + "," + FirstMatchRecruit.Lines(false, true), "unit_lines: never a fourth line");
        foreach (var big in new[] { false, true })
        {
            FirstMatchComfort.LargeText = big;
            foreach (var px in new[] { new Vector2(320, 568), new Vector2(360, 640), new Vector2(412, 915) })
            {
                var h = FirstMatchHud.Compute(px.x, px.y, new Rect(0, 0, px.x, px.y));
                string at = "unit_lines: " + px + (big ? " large" : "");
                float font = FirstMatchHud.FontUnits(h.Scale);
                var row = FirstMatchRecruit.Row(h, 0, 0);
                Equal(Mathf.Max(h.ControlH, font * 3.6f), row.height, at + ": the row is as high as before");
                True(3 * font * 1.18f <= row.height + .01f, at + ": three lines fit the row");
                var plus = h.ToPixels(FirstMatchRecruit.Plus(h, row, false));
                True(plus.height >= FirstMatchGesture.MinTargetDp - .01f && plus.width >= FirstMatchGesture.MinTargetDp - .01f, at + ": 48 dp buttons");
                // the narrow column beside +1 and +5 holds the longest line at about .43 em a letter
                True(FirstMatchRecruit.Plus(h, row, false).x - 4 - row.x - 52 >= FirstMatchUnitLines.MaxLength * .4f * font, at + ": room for the words");
            }
        }
    }
}

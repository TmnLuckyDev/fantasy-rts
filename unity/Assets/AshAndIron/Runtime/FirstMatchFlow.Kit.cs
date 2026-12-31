using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-301g: HERO SKILLS, opened from the hero page of a hero with approved choices: the Standard kit, the signature and the pool skills the
    // player may pick instead. Every answer about what is legal comes from RoomHeroKits (AI-301e); this page only asks and stores through
    // RoomHeroKitStore, per hero, for offline and online matches. No choice is the Standard kit and leaves a match start as it was.
    public static class FirstMatchKitScreen
    {
        public const string Title = "HERO SKILLS", StandardTitle = "STANDARD KIT", NoPoints = "No points left",
            Always = "Always", NoChoices = "Signature skill only.";

        static HeroDef Hero(string race, int pick) => pick == 0 || pick == 1 ? RoomHeroKits.HeroFor(race, pick) : null;

        public static int[] Choices(string race, int pick) => RoomHeroKits.Choices(Hero(race, pick));
        public static bool HasChoices(string race, int pick) => Choices(race, pick).Length > 0;

        // The Standard kit's skills beside the signature.
        public static int[] Standard(string race, int pick)
        {
            var hero = Hero(race, pick); if (hero == null) return Array.Empty<int>();
            return Array.FindAll(HeroLoadoutRules.StandardKit(FirstMatchKits.Table, hero.Id).Skills, id => id != 0 && id != hero.Signature);
        }
        public static string Names(int[] skills) => string.Join(", ", Array.ConvertAll(skills, FirstMatchSkills.Name));

        // The saved choice's pool skills; none = Standard (also for a stale or damaged save).
        public static int[] Picked(string race, int pick)
        {
            var hero = Hero(race, pick); var own = Saved(race, pick);
            return own == null ? Array.Empty<int>() : Array.FindAll(own.Skills, id => id != 0 && id != hero.Signature);
        }

        // The saved choice as the loadout a match starts with; null = Standard.
        public static HeroLoadout Saved(string race, int pick)
        {
            if (Hero(race, pick) == null || !RoomHeroKits.TryDecode(race, pick, RoomHeroKitStore.ReadCode(race, pick), out var p, out _) || p == null) return null;
            return new HeroLoadout(p[0], new[] { p[1], p[2], p[3], p[4] }, new[] { p[5], p[6], p[7], p[8] }, p[9], p[10]);
        }

        // RuntimeConfig.WorldLoadout0's row order; null stays null.
        public static int[] Packed(HeroLoadout l)
        {
            if (!HeroLoadoutRules.TryPack(l, out var b)) return null;
            var row = new int[11]; for (int i = 0; i < row.Length; i++) row[i] = b[i]; return row;
        }

        public static HeroLoadout Loadout(int heroId, int signature, IReadOnlyList<int> extras)
        {
            var skills = new int[extras.Count + 1]; var ranks = new int[skills.Length];
            skills[0] = signature; for (int i = 0; i < extras.Count; i++) skills[i + 1] = extras[i];
            for (int i = 0; i < ranks.Length; i++) ranks[i] = 1;
            return new HeroLoadout(heroId, skills, ranks);
        }

        public static int Cost(int skill) => FirstMatchKits.Table.Skill(skill).Cost;
        public static int PointsLeft(int[] picked) { int left = FirstMatchKits.Table.Budget; foreach (int id in picked) left -= Cost(id); return left; }

        // "" when the skill is picked or can be added; else the few words why not.
        public static string Why(string race, int pick, int skill)
        {
            var hero = Hero(race, pick); var picked = Picked(race, pick);
            if (hero == null || Array.IndexOf(picked, skill) >= 0) return "";
            var next = new List<int>(picked) { skill };
            if (RoomHeroKits.TryEncode(hero.Id, Loadout(hero.Id, hero.Signature, next), out _, out var error)) return "";
            return error == HeroLoadoutRules.ReasonName(HeroLoadoutRules.OverBudget) || error == HeroLoadoutRules.ReasonName(HeroLoadoutRules.TooManySkills) ? NoPoints : "Not allowed";
        }

        // Adds or drops one skill and stores the result; with none left the hero is on the Standard kit again. False = refused, nothing changed.
        public static bool Toggle(string race, int pick, int skill)
        {
            var hero = Hero(race, pick); if (hero == null || Array.IndexOf(Choices(race, pick), skill) < 0 || Why(race, pick, skill).Length > 0) return false;
            var next = new List<int>(Picked(race, pick)); if (!next.Remove(skill)) next.Add(skill);
            return RoomHeroKitStore.TrySave(hero.Id, next.Count == 0 ? null : Loadout(hero.Id, hero.Signature, next), out _);
        }
        public static bool UseStandard(string race, int pick)
        {
            var hero = Hero(race, pick); return hero != null && RoomHeroKitStore.TrySave(hero.Id, null, out _);
        }

        public struct KitLayout { public Rect Panel, Title, Points, Standard, Signature, Note, Back; public Rect[] Rows; }

        // One column held upright; on a wide screen the Standard kit and the signature stand left of the picks. No row or button under 48 CSS px.
        public static KitLayout Compute(HudLayout h, int choices)
        {
            var l = new KitLayout(); l.Rows = new Rect[choices];
            float fu = FirstMatchHud.FontUnits(h.CssScale), min = 48f * Mathf.Max(1f, h.PxPerCss) / h.Scale, ctl = Mathf.Max(h.ControlH, min), pad = 12, g = 8;
            float inner = h.Width - h.InsetL - h.InsetR, room = h.Height - h.InsetT - h.InsetB - 16;
            float line = fu * 1.4f, pref = Mathf.Max(min, fu * 1.2f * 3.4f + 10), note = fu * 2.6f;
            int stackedRows = choices + 2;
            float stackedMin = 2 * pad + 2 * ctl + 2 + line + note + stackedRows * min + (stackedRows + 2) * 2;
            bool wide = h.Width > h.Height || stackedMin > room;
            float pw = Mathf.Min(inner - 24, wide ? h.Wide(960) : h.Wide(420)), x = h.InsetL + (inner - pw) * .5f, w = pw - 2 * pad;
            if (!wide)
            {
                int n = choices + 2;
                float minimumH = 2 * pad + 2 * ctl + 2 + line + note + n * min;
                g = Mathf.Clamp((room - minimumH) / (n + 2), 2f, g);
                float fixedH = pad + ctl + 2 + line + g + g + note + g + ctl + pad, row = Mathf.Clamp((room - fixedH - (n - 1) * g) / n, min, pref);
                float ph = fixedH + n * row + (n - 1) * g, y = h.InsetT + 8 + Mathf.Max(0, (room - ph) * .5f);
                l.Panel = new Rect(x, y, pw, ph); y += pad;
                l.Title = new Rect(x + pad, y, w, ctl); y += ctl + 2;
                l.Points = new Rect(x + pad, y, w, line); y += line + g;
                l.Standard = new Rect(x + pad, y, w, row); y += row + g;
                l.Signature = new Rect(x + pad, y, w, row); y += row + g;
                for (int i = 0; i < choices; i++) { l.Rows[i] = new Rect(x + pad, y, w, row); y += row + g; }
                l.Note = new Rect(x + pad, y, w, note); y += note + g;
                l.Back = new Rect(x + pad, y, w, ctl);
            }
            else
            {
                float fixedH = 2 * pad, leftH = 2 * ctl + line + note + 5 * g;
                int rows = Mathf.Max(1, choices);
                float row = Mathf.Clamp(Mathf.Min((room - fixedH - leftH) / 2, (room - fixedH - (rows - 1) * g) / rows), min, pref);
                float ph = fixedH + Mathf.Max(leftH + 2 * row, choices * row + (choices - 1) * g);
                float y = h.InsetT + 8 + Mathf.Max(0, (room - ph) * .5f), col = (w - pad) * .5f, left = x + pad;
                l.Panel = new Rect(x, y, pw, ph); y += pad;
                for (int i = 0; i < choices; i++) l.Rows[i] = new Rect(left + col + pad, y + i * (row + g), col, row);
                l.Title = new Rect(left, y, col, ctl); y += ctl + g;
                l.Points = new Rect(left, y, col, line); y += line + g;
                l.Standard = new Rect(left, y, col, row); y += row + g;
                l.Signature = new Rect(left, y, col, row); y += row + g;
                l.Note = new Rect(left, y, col, note); y += note + g;
                l.Back = new Rect(left, y, Mathf.Min(col, ctl * 2.2f), ctl);
            }
            return l;
        }
    }

    public sealed partial class FirstMatchFlow
    {
        public const int NoKit = -1;
        public int KitHero = NoKit; // the pick (0 or 1) whose HERO SKILLS page is open
        public bool KitVisible => HeroVisible && KitHero != NoKit;

        public bool OpenKit(int pick, float now)
        {
            if (!HeroVisible || KitVisible || !FirstMatchKitScreen.HasChoices(Choice.playerRace, pick) || !Accept(now)) return false;
            KitHero = pick; lockUntil = now + .06f; return true;
        }
        public bool ToggleKit(int skill, float now)
        {
            if (!KitVisible || !Accept(now)) return false;
            lockUntil = now + .06f;
            bool done = FirstMatchKitScreen.Toggle(Choice.playerRace, KitHero, skill);
            Debug.Log("AI301G_KIT action=toggle skill=" + skill + " done=" + (done ? 1 : 0) + " kit=" + string.Join(",", FirstMatchKitScreen.Picked(Choice.playerRace, KitHero)));
            return done;
        }
        public bool StandardKit(float now)
        {
            if (!KitVisible || !Accept(now)) return false;
            lockUntil = now + .06f;
            Debug.Log("AI301G_KIT action=standard");
            return FirstMatchKitScreen.UseStandard(Choice.playerRace, KitHero);
        }
        public bool CloseKit(float now) { if (!KitVisible || !Accept(now)) return false; KitHero = NoKit; lockUntil = now + .06f; return true; }

        // The offline match start: the saved kit of the hero the match really starts with. A room match carries its own kits (AI-301e), and the
        // computer keeps its Standard kit.
        public void ApplySavedKit(MatchSetup setup, MatchSettings settings)
        {
            setup.loadout0 = PendingRoom == null && settings?.heroes != null && settings.heroes.Length == 2 ? FirstMatchKitScreen.Saved(setup.playerRace, settings.heroes[0] == 1 ? 1 : 0) : null;
        }

        void DrawKit(HudLayout h, float now)
        {
            var race = Choice.playerRace; int pick = KitHero; var choices = FirstMatchKitScreen.Choices(race, pick);
            Backdrop(h); var l = FirstMatchKitScreen.Compute(h, choices.Length); var p = l.Panel; var e = Event.current;
            if (e.type == EventType.MouseDown && !p.Contains(e.mousePosition)) { CloseKit(now); e.Use(); return; }
            GUI.DrawTexture(p, Grad("#263237", "#182326", .97f), ScaleMode.StretchToFill); Outline(p, Hex("#C69B68"), 1);
            var picked = FirstMatchKitScreen.Picked(race, pick); var hero = RoomHeroKits.HeroFor(race, pick); var name = FirstMatchSetupScreen.HeroShortName(race, pick);
            Fit(l.Title, FirstMatchKitScreen.Title + "  ·  " + name, lobbyHeader);
            int budget = FirstMatchKits.Table.Budget;
            Fit(l.Points, FirstMatchKitScreen.PointsLeft(picked) + " of " + budget + " points left", label);

            if (KitRow(h, l.Standard, null, FirstMatchKitScreen.StandardTitle, FirstMatchKitScreen.Names(FirstMatchKitScreen.Standard(race, pick)), "", picked.Length == 0, false)) StandardKit(now);
            KitRow(h, l.Signature, hero.Signature == HeroTables.WarCry ? FirstMatchHudIcons.Cry : FirstMatchHudIcons.Volley, FirstMatchKits.Table.Skill(hero.Signature).Name,
                FirstMatchSetupScreen.HeroLine(race, pick), FirstMatchKitScreen.Always, false, false);
            for (int i = 0; i < choices.Length; i++)
            {
                int id = choices[i]; bool on = Array.IndexOf(picked, id) >= 0; var why = FirstMatchKitScreen.Why(race, pick, id);
                int cost = FirstMatchKitScreen.Cost(id);
                if (KitRow(h, l.Rows[i], FirstMatchRuntime.SkillIcon(id), FirstMatchSkills.Name(id), FirstMatchSkills.Line(id) + (FirstMatchKits.HasRank2(id) ? " " + FirstMatchSkills.Rank2Line(id) : ""), why.Length > 0 ? why : cost + (cost == 1 ? " point" : " points"), on, why.Length > 0)) ToggleKit(id, now);
            }
            var note = picked.Length == 0 ? "Pick skills to replace the Standard kit." : "Your picks are available to learn in battle.";
            int was = ShrinkToHeight(l.Note, note, info2); GUI.Label(l.Note, note, info2); info2.fontSize = was;
            if (Btn(l.Back, FirstMatchSetupScreen.HowBack, lobbySecondary)) CloseKit(now);
        }

        bool KitRow(HudLayout h, Rect r, string icon, string name, string text, string tag, bool on, bool grey)
        {
            GUI.DrawTexture(r, Grad(on ? "#2A3A3E" : DarkFill, "#1D282B"), ScaleMode.StretchToFill);
            Outline(r, on ? Hex("#EFBD71") : Hex("#886E4D"), on ? 2 : 1);
            var old = GUI.color; if (grey) GUI.color = new Color(1, 1, 1, .5f);
            float x = r.x + 8;
            var picture = icon == null ? null : FirstMatchHudIcons.Get(icon);
            if (picture != null) { float side = Mathf.Min(40f * Mathf.Max(1f, h.PxPerCss) / h.Scale, r.height - 16); GUI.DrawTexture(new Rect(x, r.center.y - side * .5f, side, side), picture, ScaleMode.ScaleToFit); x += side + 8; }
            float fu = FirstMatchHud.FontUnits(h.CssScale), lh = Mathf.Min(fu * 1.25f, (r.height - 6) / 3f), top = r.y + Mathf.Max(2, (r.height - 3 * lh) * .5f - 1), w = r.xMax - x - 8;
            float tagW = 0;
            if (tag.Length > 0) { tagW = Mathf.Min(headRight.CalcSize(new GUIContent(tag)).x + 4, w * .55f); GUI.color = old; Fit(new Rect(r.xMax - 8 - tagW, top, tagW, lh * 1.2f), tag, headRight); if (grey) GUI.color = new Color(1, 1, 1, .5f); }
            Fit(new Rect(x, top, w - tagW - 4, lh * 1.2f), name, label);
            var body = new Rect(x, top + lh * 1.1f, w, r.yMax - top - lh * 1.1f - 1);
            int was = ShrinkToHeight(body, text, cardBlurb); GUI.Label(body, text, cardBlurb); cardBlurb.fontSize = was;
            GUI.color = old;
            if (on) Check(new Rect(r.xMax - 13, r.y - 4, 17, 17));
            return GUI.Button(r, GUIContent.none, plain);
        }
    }
}

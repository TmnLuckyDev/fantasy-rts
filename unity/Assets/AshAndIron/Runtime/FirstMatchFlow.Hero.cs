using System;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-459: the starting hero is chosen on the lobby page. The free sixth card place shows the choice for the picked race and opens three equal rows:
    // PICK FOR ME and the race's two heroes (three readable rows with name and skill do not fit that place at 360x640, and a new row would move PLAY NOW).
    // PICK FOR ME is the start value; it is turned into a real hero here, once per new match, so the rules, saves and the room only ever see 0 or 1.
    public sealed partial class FirstMatchFlow
    {
        public const string HeroKeyPrefix = "AshAndIron.Setup.Hero.";
        public const int PickForMe = -1;
        public bool HeroVisible;
        readonly System.Random heroRandom = new System.Random();
        public Func<int> RandomHero; // tests replace the dice
        int launchHero = PickForMe;

        public int HeroChoice(string race) { var v = store.Get(HeroKeyPrefix + race, ""); return v == "0" ? 0 : v == "1" ? 1 : PickForMe; }
        public void SelectHero(int pick)
        {
            var race = Choice.playerRace; store.Set(HeroKeyPrefix + race, pick == 0 ? "0" : pick == 1 ? "1" : "");
            Debug.Log("AI459_SETUP action=hero race=" + race + " value=" + HeroChoice(race));
        }
        // The hero a new match of this race starts with: always 0 or 1.
        public int ResolveHero(string race)
        {
            int pick = HeroChoice(race);
            return pick != PickForMe ? pick : (RandomHero != null ? RandomHero() : heroRandom.Next(2)) == 1 ? 1 : 0;
        }

        // The settings a match really starts with: StartSettings plus the resolved hero (seat 1's entry is the computer's own choice). A room match
        // already carries both players' heroes.
        public MatchSettings LaunchSettings
        {
            get
            {
                var m = StartSettings; if (m == null || PendingRoom != null) return m;
                if (launchHero == PickForMe) launchHero = ResolveHero(Choice.playerRace);
                var c = FirstMatchSettings.Resolve(m); c.heroes = new[] { launchHero, 0 }; return c;
            }
        }

        public bool OpenHero(float now)
        {
            if (!SetupVisible || ConfirmVisible || HeroVisible || !Accept(now)) return false;
            HeroVisible = true; ToastText = ""; return true;
        }
        public bool PickHero(int pick, float now)
        {
            if (!HeroVisible || !Accept(now)) return false;
            SelectHero(pick); HeroVisible = false; lockUntil = now + .06f; return true; // AI-459: a quick PLAY NOW after the choice counts
        }

        static Texture HeroPicture(string race, int pick)
        {
            var kind = FirstMatchRaces.Kind(race, pick == 1 ? Role.Pathfinder : Role.Vanguard);
            var painted = FirstMatchAtlasArt.MenuHero(race, kind); if (painted != null) return painted;
            var art = FirstMatchKindArt.Build(kind, FirstMatchRaces.RaceIndex(race), 0); return art != null ? art.texture : null;
        }

        void DrawHeroIcon(Rect r, string race, int pick)
        {
            if (pick == PickForMe) { GUI.DrawTexture(r, Grad("#2A3A3E", "#1D282B"), ScaleMode.StretchToFill); Outline(r, Hex("#E8BD76"), 1); var was = lobbyName.alignment; lobbyName.alignment = TextAnchor.MiddleCenter; GUI.Label(r, "?", lobbyName); lobbyName.alignment = was; return; }
            var t = HeroPicture(race, pick); if (t != null) GUI.DrawTexture(r, t, ScaleMode.ScaleToFit);
        }

        // The card in the sixth place. Returns true when it was tapped.
        bool DrawHeroCard(Rect r)
        {
            var race = Choice.playerRace; int pick = HeroChoice(race);
            GUI.DrawTexture(r, Grad(DarkFill, "#1D282B"), ScaleMode.StretchToFill); Outline(r, Hex("#EFBD71"), 1);
            float ic = Mathf.Min(40, r.height - 8); DrawHeroIcon(new Rect(r.x + 6, r.center.y - ic * .5f, ic, ic), race, pick);
            float x = r.x + ic + 10, w = r.xMax - x - 4, half = (r.height - 4) * .5f;
            { int size = Fitting(w, "YOUR HERO", cardState); GUI.Label(new Rect(x, r.y + 2, w, half), "YOUR HERO", cardState); cardState.fontSize = size; } // AI-488
            var name = new GUIContent(pick == PickForMe ? "Pick for me" : FirstMatchSetupScreen.HeroShortName(race, pick));
            int was = lobbySecondary.fontSize; float need = lobbySecondary.CalcSize(name).x; // never cut on a narrow phone
            if (need > w) lobbySecondary.fontSize = Mathf.Max(10, Mathf.FloorToInt((was > 0 ? was : 14) * w / need));
            GUI.Label(new Rect(x, r.y + 2 + half, w, half), name, lobbySecondary); lobbySecondary.fontSize = was;
            return GUI.Button(r, GUIContent.none, plain);
        }

        // The picker: three rows of the same size. A tap on a row chooses it; BACK or a tap outside keeps the choice.
        void DrawHeroPick(HudLayout h, float now)
        {
            if (KitVisible) { DrawKit(h, now); return; } // AI-301g
            Backdrop(h); var l = FirstMatchSetupScreen.ComputeHero(h); var p = l.Panel; var e = Event.current;
            if (e.type == EventType.MouseDown && !p.Contains(e.mousePosition)) { HeroVisible = false; e.Use(); return; }
            GUI.DrawTexture(p, Grad("#263237", "#182326", .97f), ScaleMode.StretchToFill); Outline(p, Hex("#C69B68"), 1);
            var race = Choice.playerRace; int chosen = HeroChoice(race);
            GUI.Label(l.Title, "Your " + FirstMatchSetup.Name(race) + " hero", lobbyHeader);
            for (int i = 0; i < 3; i++)
            {
                int pick = i - 1; var r = l.Rows[i];
                int choices = FirstMatchKitScreen.Choices(race, pick).Length;
                bool skills = choices > 0;
                if (skills) r.width = l.Skills[i].x - 6 - r.x;
                GUI.DrawTexture(r, Grad(pick == chosen ? "#2A3A3E" : DarkFill, "#1D282B"), ScaleMode.StretchToFill);
                Outline(r, pick == chosen ? Hex("#EFBD71") : Hex("#886E4D"), pick == chosen ? 2 : 1);
                float ic = Mathf.Min(skills ? 36 : 56, r.height - 12); DrawHeroIcon(new Rect(r.x + 8, r.center.y - ic * .5f, ic, ic), race, pick);
                float x = r.x + ic + 16, w = r.xMax - x - 30, lh = FirstMatchHud.FontUnits(h.CssScale) * 1.25f;
                Fit(new Rect(x, r.y + 4, w + 6, lh * 1.3f), pick == PickForMe ? "PICK FOR ME" : FirstMatchRaces.Kind(race, pick == 1 ? Role.Pathfinder : Role.Vanguard), cardBlurb);
                var text = new Rect(x, r.y + 4 + lh * 1.3f, w + 22, r.height - 6 - lh * 1.3f);
                var line = FirstMatchSetupScreen.HeroLine(race, pick) + (pick >= 0 && !skills ? " " + FirstMatchKitScreen.NoChoices : "");
                int was = ShrinkToHeight(text, line, cardBlurb); GUI.Label(text, line, cardBlurb); cardBlurb.fontSize = was;
                if (pick == chosen) Check(new Rect(r.xMax - 26, r.y + 4, 20, 20));
                if (GUI.Button(r, GUIContent.none, plain)) PickHero(pick, now);
                if (skills)
                {
                    int picked = FirstMatchKitScreen.Picked(race, pick).Length;
                    var label2 = "HERO\nSKILLS\n" + (picked > 0 ? picked + " picked" : choices + " choices");
                    int full = ShrinkToHeight(l.Skills[i], label2, lobbyWrap); if (Btn(l.Skills[i], label2, lobbyWrap)) OpenKit(pick, now); lobbyWrap.fontSize = full;
                }
            }
            if (Btn(l.Back, FirstMatchSetupScreen.HowBack, lobbySecondary)) HeroVisible = false;
        }
    }
}

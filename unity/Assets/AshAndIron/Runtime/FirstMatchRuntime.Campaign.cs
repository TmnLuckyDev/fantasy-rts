using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-525: what the match screen shows in a campaign mission. Pure and presentation only: it reads the match and writes nothing.
    // Nothing here does anything outside a mission.
    public static class FirstMatchCampaignHud
    {
        // What the player has. A button without use is left out; in a mission that starts without a base it comes back with the base.
        public struct Have { public bool Hall, Workers, Producer, Army, Economy; }

        // `economyBefore`: the resource bar, once shown, stays for the rest of this match.
        public static Have Read(MatchState s, bool economyBefore)
        {
            var h = new Have();
            foreach (var u in s.units)
            {
                if (u.team != FirstMatchRaces.PlayerTeam || u.hp <= 0) continue;
                if (FirstMatchSimulation.IsHeadquarters(u)) h.Hall = true;
                else if (FirstMatchSimulation.IsWorker(u)) h.Workers = true;
                if (FirstMatchGroup.InArmy(u)) h.Army = true;
            }
            h.Producer = h.Hall || s.buildings.Exists(b => b.team == FirstMatchRaces.PlayerTeam && b.hp > 0 && !FirstMatchWalls.IsWall(b.kind));
            h.Economy = economyBefore || h.Producer || s.bank[0] > 0 || s.bank[1] > 0 || s.bank[2] > 0;
            return h;
        }

        public static bool Hidden(string id, Have h)
        {
            switch (id)
            {
                case FirstMatchCommandCard.Workers: return !h.Workers && !h.Hall;
                case FirstMatchCommandCard.Army: return !h.Army && !h.Producer;
                case FirstMatchCommandCard.Recruit: case FirstMatchCommandCard.RallyHere: return !h.Producer;
                case FirstMatchCommandCard.Retreat: return !h.Hall;
                case FirstMatchCommandCard.Gold: case FirstMatchCommandCard.Wood: case FirstMatchCommandCard.Stone: case FirstMatchCommandCard.Build:
                case FirstMatchCommandCard.Repair: case FirstMatchCommandCard.Split: return !h.Economy;
                // behind MORE there is only DISMISS then, and the people of such a mission are not the player's to send home
                case FirstMatchCommandCard.More: return !h.Economy;
                default: return false;
            }
        }

        // Far outside the screen, so nothing is drawn or pressed there.
        public static readonly Rect Off = new Rect(-4000, -4000, 1, 1);

        public static HudLayout Strip(HudLayout l, Have h)
        {
            if (!h.Hall) l.Base = Off;
            if (!h.Economy)
            {
                l.Resources = new[] { Off, Off, Off, Off }; // a new array: the cached layout shares its own
                l.Idle = Rect.zero;
            }
            return l;
        }

        // "6:05"; "" without a clock.
        public static string Clock(int ticksLeft)
        {
            if (ticksLeft <= 0) return "";
            int seconds = (ticksLeft + TicksPerSecond - 1) / TicksPerSecond;
            return seconds / 60 + ":" + (seconds % 60).ToString("00");
        }
        const int TicksPerSecond = MissionScript.Second;

        // The goal line: the current main goal (else the optional one), with its own count down.
        public static string Line(IReadOnlyList<MissionGoalView> goals)
        {
            int optional = -1;
            for (int i = 0; i < goals.Count; i++)
            {
                if (goals[i].State != MissionGoalState.Active) continue;
                if (!goals[i].Optional) return Words(goals[i]);
                if (optional < 0) optional = i;
            }
            return optional < 0 ? "" : Words(goals[optional]);
        }
        static string Words(MissionGoalView g) => g.TicksLeft > 0 ? g.Text + "  " + Clock(g.TicksLeft) : g.Text;

        // One row of the list a tap on the goal line opens.
        public static string Row(MissionGoalView g) =>
            (g.State == MissionGoalState.Done ? "Done: " : g.State == MissionGoalState.Failed ? "Failed: " : g.Optional ? "Optional: " : "") + Words(g);

        public static string News(bool optional, MissionGoalState state) =>
            state == MissionGoalState.Done ? "Goal done" : state == MissionGoalState.Failed ? "Goal failed" : optional ? "Optional goal" : "New goal";

        // Lines are cut into pages of at most `fits` words each, so a long line is read in two taps instead of being clipped.
        public static List<string> Pages(string text, Func<string, bool> fits)
        {
            var pages = new List<string>(); string page = "";
            foreach (var word in text.Split(' '))
            {
                var next = page.Length == 0 ? word : page + " " + word;
                if (page.Length > 0 && !fits(next)) { pages.Add(page); page = word; }
                else page = next;
            }
            if (page.Length > 0) pages.Add(page);
            return pages;
        }

        // Which dialogue line and page is on screen. The match's list only grows; this keeps its own place in it, so lines that come
        // together wait their turn. A match that is loaded shows its last line again and nothing older.
        public sealed class Talk
        {
            MatchState match;
            public int At { get; private set; }
            public int Page { get; private set; }

            public void Follow(MatchState s)
            {
                if (ReferenceEquals(match, s)) return;
                match = s; Page = 0;
                At = s.tick > 0 ? Math.Max(0, FirstMatchMissions.LineCount(s) - 1) : 0;
            }
            public bool Up => match != null && At < FirstMatchMissions.LineCount(match);
            public MissionLine Line => FirstMatchMissions.Line(match, At);
            public int Waiting => Up ? FirstMatchMissions.LineCount(match) - At - 1 : 0;
            public void Next(int pages) { if (++Page >= pages) { Page = 0; At++; } }
        }

        // Which goals have just appeared or ended. The first look at a match that is already running reports nothing.
        public sealed class Watch
        {
            MatchState match;
            int[] seen;
            public readonly Queue<(int goal, MissionGoalState state)> News = new Queue<(int, MissionGoalState)>();

            public void Look(MatchState s)
            {
                if (!ReferenceEquals(match, s))
                {
                    match = s; News.Clear(); seen = new int[s.mission.goals.Length];
                    if (s.tick > 0) Array.Copy(s.mission.goals, seen, seen.Length);
                }
                for (int i = 0; i < seen.Length; i++)
                {
                    if (seen[i] == s.mission.goals[i]) continue;
                    seen[i] = s.mission.goals[i];
                    if (seen[i] != (int)MissionGoalState.Hidden) News.Enqueue((i, (MissionGoalState)seen[i]));
                }
            }
        }

        // The portrait of a speaker: the unit that stands for them. Null for a name without one.
        public static MatchUnit Face(MatchState s, string speaker)
        {
            Role? role = null; int team = FirstMatchRaces.PlayerTeam;
            if (speaker.StartsWith("Aldren", StringComparison.Ordinal)) role = Role.Vanguard;
            else if (speaker.StartsWith("Nera", StringComparison.Ordinal)) role = Role.Pathfinder;
            else if (speaker.StartsWith("Oda", StringComparison.Ordinal) || speaker == "Tam") role = Role.Worker;
            else if (speaker.StartsWith("Gorak", StringComparison.Ordinal)) { role = Role.Vanguard; team = 1; }
            else if (speaker.Contains("Corven")) role = Role.Heavy;
            return role == null ? null : new MatchUnit { kind = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, team), role.Value), team = team };
        }
    }

    public sealed partial class FirstMatchRuntime
    {
        const string RestartMission = "RESTART MISSION", LeaveMission = "LEAVE TO CAMPAIGN", SureRestart = "TAP AGAIN TO RESTART";
        static readonly string[] MissionMenuItems = { "RESUME", "COMFORT", "HOW", RestartMission, LeaveMission };
        const float NewsSeconds = 3.5f, SureSeconds = 3f;

        // AI-524 sets this to show its campaign page. Without it LEAVE goes to the main menu. The match is kept either way.
        Action campaignPage;

        bool InMission => FirstMatchMissions.Is(state);

        MatchState haveMatch; int haveTick = -1; FirstMatchCampaignHud.Have have;
        FirstMatchCampaignHud.Have Have()
        {
            if (!ReferenceEquals(haveMatch, state)) { haveMatch = state; haveTick = -1; have = default; }
            if (haveTick != state.tick) { haveTick = state.tick; have = FirstMatchCampaignHud.Read(state, have.Economy); }
            return have;
        }

        HudLayout MissionLayout(HudLayout h) => InMission ? FirstMatchCampaignHud.Strip(h, Have()) : h;
        bool MissionHides(string id) => InMission && FirstMatchCampaignHud.Hidden(id, Have());

        // Where a mission looks first: the hall, else a hero, else any own unit.
        MatchUnit MissionHome() =>
            state.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u)) ??
            state.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchRaces.IsHero(u.kind)) ??
            state.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0);

        // Puts a prepared mission on the screen, as the lesson is put: offline, on the old simulation, whatever the address asks for.
        public bool ShowMission(MatchState mission)
        {
            if (flow == null || session != null || density || !FirstMatchMissions.Is(mission)) return false;
            ResetPracticeRuntime();
            state = mission;
            talk.Follow(state); watch.Look(state); // AI-524: before the first tick, so a slow first frame skips no line
            AdoptPractice();
            ObserveIncome();
            CentreOnHome();
            flow.Show();
            flow.SetupVisible = false;
            paused = false;
            notice = "";
            return true;
        }

        // A mission from its start, with the heroes the campaign record gives it.
        public bool StartMission(string id)
        {
            var next = FirstMatchCampaign.Start(FirstMatchCampaign.Load(new PlayerPrefsSetupStore()), id);
            if (next == null) return false;
            if (flow != null) next.seats.difficulty = flow.CampaignDifficulty; // AI-524: a restart keeps the chosen difficulty
            CampaignSave.Clear(SavePath);
            if (!ShowMission(next)) return false;
            Save(); return true;
        }

        float restartUntil = -1f;
        bool MissionMenuItem(string it)
        {
            if (!InMission) return false;
            if (it == RestartMission)
            {
                if (Time.unscaledTime >= restartUntil) { restartUntil = Time.unscaledTime + SureSeconds; return true; } // one stray tap loses nothing
                restartUntil = -1f;
                StartMission(state.mission.id);
                return true;
            }
            if (it != LeaveMission) return false;
            menuOpen = false; MenuPauseUpkeep(); Save();
            if (campaignPage != null) campaignPage(); else flow?.Show();
            return true;
        }
        string MissionMenuLabel(string it) => it == RestartMission && Time.unscaledTime < restartUntil ? SureRestart : it;

        // ---- the goal line, its list and the dialogue ----
        readonly FirstMatchCampaignHud.Talk talk = new FirstMatchCampaignHud.Talk();
        readonly FirstMatchCampaignHud.Watch watch = new FirstMatchCampaignHud.Watch();
        readonly Dictionary<string, MatchUnit> faces = new Dictionary<string, MatchUnit>();
        MatchState missionSeen;
        List<string> talkPages; int talkPagesAt = -1; float talkPagesWidth; float talkShown; int talkPageSeen = -1;
        float newsAge; bool goalsOpen;
        Rect goalRect, talkRect; // layout units; zero while not on screen
        Rect talkGone; float talkGoneUntil; // screen pixels
        GUIStyle missionGoalStyle, missionRowStyle, talkNameStyle, talkStyle, talkMoreStyle;
        Texture2D missionShade;

        bool MissionHudUp => InMission && state.outcome.Length == 0 && !menuOpen && sheet == SheetKind.None && !overviewOpen && !EconomyShown && (flow == null || !flow.Blocking);

        // Once a frame, after the match moved.
        void MissionFrame()
        {
            if (!InMission) { missionSeen = null; goalsOpen = false; return; }
            if (!ReferenceEquals(missionSeen, state)) { missionSeen = state; goalsOpen = false; faces.Clear(); talkPagesAt = -1; newsAge = 0; restartUntil = -1f; }
            // the outcome line of a skirmish names a headquarters
            if (state.outcome.Length > 0) { if (noticeText.EndsWith("Headquarters destroyed.", StringComparison.Ordinal)) notice = ""; return; }
            talk.Follow(state); watch.Look(state);
            bool counting = !paused && MissionHudUp;
            if (!counting) return;
            if (watch.News.Count > 0 && (newsAge += Time.unscaledDeltaTime) >= NewsSeconds) { watch.News.Dequeue(); newsAge = 0; }
            // A line left alone goes on by itself, after longer than it takes to read.
            if (talkRect.width <= 0 || talkPages == null || !talk.Up) return;
            if (talkPageSeen != talk.At * 64 + talk.Page) { talkPageSeen = talk.At * 64 + talk.Page; talkShown = 0; }
            talkShown += Time.unscaledDeltaTime;
            if (talkShown > 4f + .07f * talkPages[Mathf.Min(talk.Page, talkPages.Count - 1)].Length) NextTalk();
        }

        // When the last line goes, its place stays dead for half a second: a tap meant for the box gives no order.
        void NextTalk()
        {
            talk.Next(talkPages.Count); talkShown = 0;
            if (talk.Up) return;
            talkGone = Hud().ToPixels(talkRect); talkGoneUntil = Time.unscaledTime + VanishedSeconds; talkRect = Rect.zero;
        }

        // The pixel is on the mission's own HUD: no order goes to the land under it.
        bool MissionHit(Vector2 pixel)
        {
            if (!MissionHudUp) return false;
            if (goalsOpen) return true; // the next tap anywhere only closes the list
            if (Time.unscaledTime < talkGoneUntil && talkGone.Contains(pixel)) return true;
            var h = Hud();
            return goalRect.width > 0 && h.ToPixels(goalRect).Contains(pixel) || talkRect.width > 0 && h.ToPixels(talkRect).Contains(pixel);
        }

        void DrawMissionHud(HudLayout h)
        {
            if (!MissionHudUp || watch == null || missionSeen != state) { goalRect = talkRect = Rect.zero; goalsOpen = false; return; }
            MissionStyles(h);
            DrawMissionGoal(h); // first: the dialogue stands under it
            if (placing.Active || goalsOpen || MapWide) talkRect = Rect.zero; else DrawTalk(h);
        }

        // Sizes in CSS px are N * h.UnitsPerCss; text follows the CSS size of a unit, so it is 14 CSS px on any screen.
        void MissionStyles(HudLayout h)
        {
            int font = FirstMatchHud.FontUnits(h.Scale / Mathf.Max(1f, h.PxPerCss));
            if (missionGoalStyle == null)
            {
                missionGoalStyle = new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true, richText = false, clipping = TextClipping.Overflow, padding = new RectOffset(), normal = { textColor = new Color(.98f, .86f, .5f) } };
                missionRowStyle = new GUIStyle(missionGoalStyle) { alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Normal };
                talkNameStyle = new GUIStyle(missionRowStyle) { fontStyle = FontStyle.Bold, wordWrap = false };
                talkStyle = new GUIStyle(missionRowStyle) { alignment = TextAnchor.UpperLeft, normal = { textColor = new Color(.97f, .95f, .89f) } };
                talkMoreStyle = new GUIStyle(talkNameStyle) { alignment = TextAnchor.MiddleRight, fontStyle = FontStyle.Normal };
                missionShade = Solid(new Color(.06f, .08f, .09f, .82f));
            }
            missionGoalStyle.fontSize = missionRowStyle.fontSize = talkNameStyle.fontSize = talkStyle.fontSize = talkMoreStyle.fontSize = font;
        }

        // Without a base and its resources the top bar is empty beside MENU, so the goal stands there and the land stays free.
        // With them it stands under the bar, beside the small map.
        void DrawMissionGoal(HudLayout h)
        {
            goalRect = Rect.zero;
            var goals = FirstMatchMissions.Goals(state);
            var line = FirstMatchCampaignHud.Line(goals);
            var head = ""; MissionGoalState news = MissionGoalState.Hidden;
            if (watch.News.Count > 0)
            {
                var n = watch.News.Peek(); var d = FirstMatchMissions.Of(state); news = n.state;
                head = FirstMatchCampaignHud.News(d.goals[n.goal].optional, n.state);
                line = head + ": " + d.goals[n.goal].text;
            }
            if (line.Length == 0) { goalsOpen = false; return; }
            float u = h.UnitsPerCss, pad = 8 * u, font = missionGoalStyle.fontSize, right = h.Width - h.InsetR - FirstMatchHud.Margin;
            bool inBar = !Have().Economy && !Have().Hall;
            Rect slot;
            if (inBar) { float x = h.Menu.xMax + 6; slot = new Rect(x, h.Menu.y, right - x, h.Menu.height); }
            else slot = FirstMatchGoal.Slot(h, BigMinimapShown(h), OnlineMatch, font * 1.35f + 8, lowChip.width > 0 ? lowChip.yMax + 2 : 0);
            var words = new GUIContent(line);
            missionGoalStyle.wordWrap = false; // a wrapping style measures narrower than its words
            float width = Mathf.Min(slot.width, missionGoalStyle.CalcSize(words).x * 1.1f + 2 * pad); // AI-524: slack, the line wrapped in the Web build
            missionGoalStyle.wordWrap = true;
            float high = missionGoalStyle.CalcHeight(words, width - 2 * pad);
            var r = inBar ? new Rect(slot.x, slot.y, width, Mathf.Max(slot.height, high + 4 * u)) : new Rect(slot.x + (slot.width - width) * .5f, slot.y, width, high + 8 * u);
            goalRect = r; if (!inBar) practiceLineBottom = r.yMax; // messages go under it
            GUI.DrawTexture(r, missionShade);
            var colour = missionGoalStyle.normal.textColor;
            if (news == MissionGoalState.Done) missionGoalStyle.normal.textColor = new Color(.62f, .9f, .55f);
            else if (news == MissionGoalState.Failed) missionGoalStyle.normal.textColor = new Color(1f, .65f, .55f);
            else if (head.Length > 0) missionGoalStyle.normal.textColor = Color.white;
            GUI.Label(new Rect(r.x + pad, r.y, r.width - 2 * pad, r.height), words, missionGoalStyle);
            missionGoalStyle.normal.textColor = colour;
            bool tapped = GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (goalsOpen) DrawGoalList(h, r, goals);
            if (tapped) { goalsOpen = !goalsOpen; sound?.Play(SoundCue.UiTap); }
        }

        void DrawGoalList(HudLayout h, Rect under, List<MissionGoalView> goals)
        {
            float u = h.UnitsPerCss, pad = 8 * u, left = h.InsetL + FirstMatchHud.Margin, width = Mathf.Min(300 * u, h.Width - h.InsetR - FirstMatchHud.Margin - left);
            float x = Mathf.Clamp(under.center.x - width * .5f, left, h.Width - h.InsetR - FirstMatchHud.Margin - width);
            float total = pad;
            foreach (var g in goals) total += missionRowStyle.CalcHeight(new GUIContent(FirstMatchCampaignHud.Row(g)), width - 2 * pad) + pad;
            var panel = new Rect(x, under.yMax + 2 * u, width, total);
            DrawFrame(panel);
            float y = panel.y + pad;
            var colour = missionRowStyle.normal.textColor;
            foreach (var g in goals)
            {
                var words = new GUIContent(FirstMatchCampaignHud.Row(g));
                float high = missionRowStyle.CalcHeight(words, width - 2 * pad);
                missionRowStyle.normal.textColor = g.State == MissionGoalState.Done ? new Color(.6f, .72f, .55f) : g.State == MissionGoalState.Failed ? new Color(.85f, .55f, .48f) : g.Optional ? new Color(.85f, .83f, .77f) : colour;
                GUI.Label(new Rect(x + pad, y, width - 2 * pad, high), words, missionRowStyle);
                y += high + pad;
            }
            missionRowStyle.normal.textColor = colour;
            // a tap anywhere closes it
            var e = Event.current;
            if (e.type == EventType.MouseDown && !under.Contains(e.mousePosition)) { goalsOpen = false; e.Use(); }
        }

        // One line at a time, high on the land under the small map and the message place: the fight in the middle of the screen and the
        // order, skill and DESELECT buttons below stay clear.
        void DrawTalk(HudLayout h)
        {
            talkRect = Rect.zero;
            if (!talk.Up) return;
            var said = talk.Line;
            float u = h.UnitsPerCss, pad = 6 * u, face = 44 * u, left = h.InsetL + FirstMatchHud.Margin, inner = h.Width - h.InsetL - h.InsetR - 2 * FirstMatchHud.Margin;
            float width = Mathf.Min(inner, 440 * u), textX = pad + face + pad, textW = width - textX - pad, line = talkStyle.fontSize * 1.22f;
            if (talkPagesAt != talk.At || talkPagesWidth != textW)
            {
                talkPagesAt = talk.At; talkPagesWidth = textW;
                float two = talkStyle.CalcHeight(new GUIContent("Ag\nAg"), textW) + 1;
                talkPages = FirstMatchCampaignHud.Pages(said.Text, t => talkStyle.CalcHeight(new GUIContent(t), textW) <= two);
            }
            float high = Mathf.Max(face, line + talkStyle.CalcHeight(new GUIContent("Ag\nAg"), textW)) + 2 * pad;
            float under = Mathf.Max(MessageRect(h, 0f).yMax, BigMinimapShown(h) ? h.MiniBig.yMax : 0f) + 4 * u;
            var r = new Rect(left + (inner - width) * .5f, under, width, high);
            talkRect = r;
            DrawPiece(r);
            var picture = new Rect(r.x + pad, r.y + (r.height - face) * .5f, face, face);
            DrawFace(picture, said.Speaker);
            float top = r.y + (r.height - line - talkStyle.CalcHeight(new GUIContent("Ag\nAg"), textW)) * .5f;
            GUI.Label(new Rect(r.x + textX, top, textW, line), said.Speaker, talkNameStyle);
            int page = Mathf.Min(talk.Page, talkPages.Count - 1), more = talk.Waiting + talkPages.Count - 1 - page;
            GUI.Label(new Rect(r.x + textX, top, textW, line), more > 0 ? "+" + more + "  >" : ">", talkMoreStyle);
            GUI.Label(new Rect(r.x + textX, top + line, textW, r.yMax - top - line), talkPages[page], talkStyle);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) { NextTalk(); sound?.Play(SoundCue.UiTap); }
        }

        void DrawFace(Rect rect, string speaker)
        {
            if (!faces.TryGetValue(speaker, out var unit)) faces[speaker] = unit = FirstMatchCampaignHud.Face(state, speaker);
            if (unit != null) { DrawPortraitWell(rect, unit); return; }
            GUI.DrawTexture(rect, missionShade);
            GUI.Label(rect, speaker.Length > 0 ? speaker.Substring(0, 1) : "", missionGoalStyle);
        }
    }
}

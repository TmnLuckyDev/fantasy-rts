using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public static class CampaignPageText
    {
        public const string ComingLater = "Coming later";

        static Color32 Tint(uint rgba) => new Color32((byte)(rgba >> 24), (byte)(rgba >> 16), (byte)(rgba >> 8), (byte)rgba);

        public static Color32 GroundTint(string missionId) =>
            Tint(FirstMatchCampaigns.ForMission(missionId)?.Chapter(missionId)?.GroundTint ?? 0);

        public static Color32 SceneTint(MatchState state)
        {
            if (!FirstMatchMissions.Is(state)) return default;
            string id = state.mission.id;
            var chapter = FirstMatchCampaigns.ForMission(id)?.Chapter(id);
            return chapter == null ? default : Tint(chapter.SceneTint?.Invoke(state) ?? chapter.GroundTint);
        }

        // Named speakers can have hero art even if they belong to the opposing seat.
        public static HeroDef SpeakerHero(CampaignDef campaign, string speaker)
        {
            foreach (var hero in campaign.Heroes)
                if (hero.Speaker == speaker) return Array.Find(FirstMatchKits.Table.Heroes, h => h.Kind == hero.Kind);
            return null;
        }

        // The briefing: the first two lines the mission says at its start.
        public static List<string[]> BriefLines(MissionDef d)
        {
            var lines = new List<string[]>();
            foreach (var t in d.triggers)
            {
                if (t.when.when != MissionWhen.Time || t.when.count != 0 || t.after >= 0) continue;
                foreach (var a in t.actions)
                    if (a.act == MissionDo.Say) lines.Add(new[] { a.speaker, a.text });
                    else if (a.act == MissionDo.Talk) foreach (var l in a.lines) lines.Add(new[] { l.speaker, l.text });
            }
            if (lines.Count > 2) lines.RemoveRange(2, lines.Count - 2);
            return lines;
        }

        public static List<MissionGoal> BriefGoals(MissionDef d)
        {
            var goals = new List<MissionGoal>();
            foreach (var t in d.triggers)
            {
                if (t.when.when != MissionWhen.Time || t.when.count != 0 || t.after >= 0) continue;
                foreach (var a in t.actions)
                    if (a.act == MissionDo.Show && !goals.Contains(d.goals[a.goal])) goals.Add(d.goals[a.goal]);
            }
            return goals;
        }

        public static string ListSubtitle(CampaignRecord progress)
        {
            var campaign = FirstMatchCampaigns.Get(progress.CampaignId);
            if (campaign == null || campaign.Chapters.Count == 0) return "";
            return progress.Stars(campaign.Chapters[campaign.Chapters.Count - 1].Id) > 0
                ? "Campaign won. " + FirstMatchCampaign.TotalStars(progress) + " stars."
                : campaign.Subtitle;
        }

        public static string Clock(int ticks) { int s = ticks / 20; return s / 60 + ":" + (s % 60).ToString("00"); }

        // The stars a mission can really give (FirstMatchCampaign.StarsFor): one without an optional goal.
        public static int MaxStars(MissionDef d) { foreach (var g in d.goals) if (g.optional) return 3; return 1; }

        public static string[] StarReasons(MissionDef d, MatchMission progress = null)
        {
            int count = 0;
            string known = null;
            for (int i = 0; i < d.goals.Length; i++)
            {
                if (!d.goals[i].optional) continue;
                count++;
                if (progress != null && progress.goals[i] != (int)MissionGoalState.Hidden) known = d.goals[i].text;
            }
            if (count == 0) return new[] { "Win the mission" };
            string optional = count > 1 ? "All optional goals" : known == null ? "Complete the optional goal" : "Optional: " + known;
            return new[] { "Win the mission", optional,
                d.targetTicks > 0 ? "Meet both requirements within " + Clock(d.targetTicks) : "Meet both requirements in one mission" };
        }
    }

    // Layouts in HUD units. Sizes follow CSS px: Css is CSS px per unit (the same before and after AI-511).
    public struct CampaignChoiceLayout { public Rect Panel, Title, View, Back; public float Row; }
    public struct CampaignListLayout { public Rect Panel, Title, Subtitle, Back, Go; public Rect[] Rows; public float Bottom; public int Columns; }
    public struct CampaignBriefLayout { public Rect Panel, Number, Title, Hero, GoalHead, Note, Primary, Back, Restart; public Rect[] Skills, Lines, Goals, Difficulty, Keepsakes; public float Bottom; }
    public struct CampaignEndLayout { public Rect Panel, Title, Verdict, Stars, Primary, Again, Campaign, Keepsake; public Rect[] Reasons, Lines; public float Bottom; }

    public static class CampaignLayouts
    {
        public static float Css(HudLayout h) => h.CssScale;
        public static int Font(HudLayout h) => FirstMatchHud.FontUnits(Css(h));

        static void Frame(HudLayout h, out float x, out float w, out float top, out float room, out float u)
        {
            u = 1f / Css(h);
            float inner = h.Width - h.InsetL - h.InsetR;
            w = Mathf.Min(inner - 16 * u, 440 * u); x = h.InsetL + (inner - w) * .5f;
            top = h.InsetT + 6 * u; room = h.Height - h.InsetT - h.InsetB - 12 * u;
        }

        public static CampaignChoiceLayout Choice(HudLayout h, int count)
        {
            Frame(h, out var x, out var w, out var top, out var room, out var u);
            float pad = 8 * u, title = Font(h) * 1.9f, row = 56 * u, back = 48 * u;
            float view = Mathf.Min(row * count, room - title - back - 4 * pad);
            float height = title + view + back + 4 * pad;
            float y = top + Mathf.Max(0, (room - height) * .5f);
            return new CampaignChoiceLayout
            {
                Panel = new Rect(x, y, w, height),
                Title = new Rect(x + pad, y + pad, w - 2 * pad, title),
                View = new Rect(x + pad, y + title + 2 * pad, w - 2 * pad, view),
                Back = new Rect(x + pad, y + height - back - pad, w - 2 * pad, back),
                Row = row,
            };
        }

        public static CampaignListLayout List(HudLayout h, int count = 8)
        {
            var l = new CampaignListLayout();
            Frame(h, out var x, out var w, out var top, out var room, out var u);
            float fu = Font(h), pad = 8 * u, gap = 3 * u, titleH = fu * 1.9f, subH = fu * 1.4f, touch = 48 * u, goH = 52 * u;
            float fixedH = pad + titleH + subH + 6 * u + 6 * u + goH + pad;
            l.Columns = fixedH + count * touch + (count - 1) * gap > room ? 2 : 1;
            int rows = (count + l.Columns - 1) / l.Columns;
            float row = Mathf.Max(touch, Mathf.Min(58 * u, (room - fixedH - (rows - 1) * gap) / rows));
            float ph = fixedH + rows * row + (rows - 1) * gap, y = top + Mathf.Max(0, (room - ph) * .5f);
            l.Panel = new Rect(x, y, w, ph);
            float x0 = x + pad, w0 = w - 2 * pad;
            y += pad; l.Title = new Rect(x0, y, w0, titleH); y += titleH; l.Subtitle = new Rect(x0, y, w0, subH); y += subH + 6 * u;
            l.Rows = new Rect[count];
            float cw = (w0 - (l.Columns - 1) * gap) / l.Columns;
            for (int i = 0; i < count; i++) l.Rows[i] = new Rect(x0 + (i / rows) * (cw + gap), y + (i % rows) * (row + gap), cw, row);
            y += rows * row + (rows - 1) * gap + 6 * u;
            float back = Mathf.Max(touch * 1.6f, w0 * .3f);
            l.Back = new Rect(x0, y, back, goH); l.Go = new Rect(x0 + back + 6 * u, y, w0 - back - 6 * u, goH);
            l.Bottom = l.Panel.yMax;
            return l;
        }

        // `choices`: the skill buttons under the hero (0 when the mission leaves nothing to choose). A short screen shows fewer
        // briefing lines rather than smaller buttons: the talk in the mission says them anyway.
        public static CampaignBriefLayout Brief(HudLayout h, int lines, int goals, bool resume, int choices = 0, bool note = true, int keepsakes = 0)
        {
            var l = new CampaignBriefLayout();
            Frame(h, out var x, out var w, out var top, out var room, out var u);
            float fu = Font(h), pad = 8 * u, g = 4 * u, numberH = fu * 1.25f, titleH = fu * 1.8f, headH = fu * 1.3f, noteH = note ? fu * 2.5f : 0;
            float goalH = fu * (goals > 2 ? 1.35f : 2.5f), heroH = Mathf.Max(48 * u, fu * 3f), touch = 48 * u, primary = 54 * u, line = Mathf.Max(46 * u, fu * 3.6f);
            int columns = choices <= 4 ? Mathf.Max(1, choices) : (choices + 1) / 2, rows = choices == 0 ? 0 : (choices + columns - 1) / columns;
            float itemH = Mathf.Max(30 * u, fu * 2.4f);
            int itemRows = (keepsakes + 1) / 2;
            float Fixed() => pad + numberH + titleH + g + heroH + rows * (touch + g) + itemRows * (itemH + g) + g + headH + goals * goalH + g + noteH + touch + g + primary + g + touch + pad;
            if (Fixed() > room) goalH = fu * 1.3f;
            if (Fixed() > room) { goalH = fu * 1.15f; noteH = note ? fu * 1.3f : 0; headH = fu * 1.15f; titleH = fu * 1.6f; }
            if (Fixed() > room)
            {
                pad = 4 * u; g = 2 * u; heroH = 48 * u;
                if (goals > 0) goalH = Mathf.Max(fu, goalH - Mathf.Max(0, Fixed() - room) / goals);
            }
            float available = Mathf.Max(0, room - Fixed()), minLine = 42 * u;
            lines = Mathf.Min(lines, Mathf.FloorToInt(available / (minLine + g)));
            if (lines > 0) line = Mathf.Clamp(available / lines - g, minLine, line);
            float ph = Fixed() + lines * (line + g), y = top + Mathf.Max(0, (room - ph) * .5f);
            l.Panel = new Rect(x, y, w, ph);
            float x0 = x + pad, w0 = w - 2 * pad;
            y += pad; l.Number = new Rect(x0, y, w0, numberH); y += numberH; l.Title = new Rect(x0, y, w0, titleH); y += titleH + g;
            l.Lines = new Rect[lines];
            for (int i = 0; i < lines; i++) { l.Lines[i] = new Rect(x0, y, w0, line); y += line + g; }
            l.Hero = new Rect(x0, y, w0, heroH); y += heroH;
            l.Skills = new Rect[choices];
            float sw = (w0 - (columns - 1) * g) / columns;
            for (int i = 0; i < choices; i++) l.Skills[i] = new Rect(x0 + (i % columns) * (sw + g), y + g + (i / columns) * (touch + g), sw, touch);
            y += rows * (touch + g);
            l.Keepsakes = new Rect[keepsakes];
            float itemW = keepsakes == 1 ? w0 : (w0 - g) * .5f;
            for (int i = 0; i < keepsakes; i++)
                l.Keepsakes[i] = new Rect(x0 + (i % 2) * (itemW + g), y + g + (i / 2) * (itemH + g), itemW, itemH);
            y += itemRows * (itemH + g) + g;
            l.GoalHead = new Rect(x0, y, w0, headH); y += headH;
            l.Goals = new Rect[goals];
            for (int i = 0; i < goals; i++) { l.Goals[i] = new Rect(x0, y, w0, goalH); y += goalH; }
            y += g; l.Note = new Rect(x0, y, w0, noteH); y += noteH;
            float dw = (w0 - 2 * g) / 3f; l.Difficulty = new Rect[3];
            for (int i = 0; i < 3; i++) l.Difficulty[i] = new Rect(x0 + i * (dw + g), y, dw, touch);
            y += touch + g; l.Primary = new Rect(x0, y, w0, primary); y += primary + g;
            if (resume) { float half = (w0 - g) * .5f; l.Back = new Rect(x0, y, half, touch); l.Restart = new Rect(x0 + half + g, y, half, touch); }
            else l.Back = new Rect(x0, y, w0, touch);
            l.Bottom = l.Panel.yMax;
            return l;
        }

        public static CampaignEndLayout End(HudLayout h, int reasons, int lines, bool again, bool keepsake = false)
        {
            var l = new CampaignEndLayout();
            Frame(h, out var x, out var w, out var top, out var room, out var u);
            float fu = Font(h), pad = 10 * u, g = 6 * u, titleH = fu * 1.5f, verdictH = fu * 2.8f, starsH = 52 * u, reasonH = fu * 2.5f;
            float touch = 48 * u, primary = 56 * u, line = Mathf.Max(44 * u, fu * 3.7f);
            float itemH = keepsake ? Mathf.Max(50 * u, fu * 3.8f) : 0;
            float fixedH = pad + titleH + verdictH + starsH + g + reasons * reasonH + g + itemH + g + primary + g + touch + pad;
            if (lines > 0 && fixedH + lines * (line + g) > room)
            {
                float shorter = Mathf.Max(32 * u, starsH - (fixedH + lines * (line + g) - room));
                fixedH -= starsH - shorter;
                starsH = shorter;
                line = Mathf.Min(line, (room - fixedH) / lines - g);
            }
            float ph = fixedH + lines * (line + g), y = top + Mathf.Max(0, (room - ph) * .5f);
            l.Panel = new Rect(x, y, w, ph);
            float x0 = x + pad, w0 = w - 2 * pad;
            y += pad; l.Title = new Rect(x0, y, w0, titleH); y += titleH; l.Verdict = new Rect(x0, y, w0, verdictH); y += verdictH;
            l.Stars = new Rect(x0, y, w0, starsH); y += starsH + g;
            l.Reasons = new Rect[reasons];
            for (int i = 0; i < reasons; i++) { l.Reasons[i] = new Rect(x0, y, w0, reasonH); y += reasonH; }
            y += g;
            if (keepsake) { l.Keepsake = new Rect(x0, y, w0, itemH); y += itemH; }
            l.Lines = new Rect[lines];
            for (int i = 0; i < lines; i++) { l.Lines[i] = new Rect(x0, y, w0, line); y += line + g; }
            y += g; l.Primary = new Rect(x0, y, w0, primary); y += primary + g;
            if (again) { float half = (w0 - g) * .5f; l.Again = new Rect(x0, y, half, touch); l.Campaign = new Rect(x0 + half + g, y, half, touch); }
            else l.Campaign = new Rect(x0, y, w0, touch);
            l.Bottom = l.Panel.yMax;
            return l;
        }
    }

    public enum CampaignPageKind { None, List, Brief, Choice }

    public sealed partial class FirstMatchFlow
    {
        public const string CampaignDifficultyKey = "AshAndIron.Campaign.Difficulty", CampaignButtonText = "CAMPAIGN";
        public CampaignPageKind CampaignPage { get; private set; }
        public int CampaignPick { get; private set; }
        public int CampaignEarned { get; private set; } // the stars of the mission that just ended
        string campaignPath; Action<MatchState, bool> campaignLaunch;
        CampaignRecord campaignRecord; CampaignSaveInfo campaignSave; bool campaignStale = true;
        MatchState campaignEnded;
        CampaignDef campaign = FirstMatchCampaigns.Human;
        readonly List<CampaignDef> playableCampaigns = new List<CampaignDef>();
        Vector2 campaignScroll;
        public string SelectedCampaignId => campaign.Id;

        string CampaignDifficultySlot => campaign.Id == FirstMatchCampaigns.HumanId
            ? CampaignDifficultyKey : CampaignDifficultyKey + "." + campaign.Id;

        // The runtime's part: where the skirmish save is, and how a mission's match is put on the screen (true: resumed).
        public void AttachCampaign(string skirmishPath, Action<MatchState, bool> launch) { campaignPath = skirmishPath; campaignLaunch = launch; campaignStale = true; }

        public bool CampaignEndVisible { get { var s = getState(); return !SetupVisible && s != null && FirstMatchMissions.Is(s) && s.outcome.Length > 0 && !FirstMatchTalkScenes.Shared.Holds(s, Time.unscaledTime); } }
        public CampaignRecord CampaignProgress { get { CampaignRefresh(); return campaignRecord; } }
        public CampaignSaveInfo CampaignSaved { get { CampaignRefresh(); return campaignSave; } }
        public string CampaignDifficulty
        {
            get { var d = store.Get(CampaignDifficultySlot, MatchSetup.Easy); return FirstMatchRaces.IsDifficulty(d) ? d : MatchSetup.Easy; } // a new player starts on Easy
        }
        public bool SelectCampaignDifficulty(string difficulty)
        {
            if (!FirstMatchRaces.IsDifficulty(difficulty)) return false;
            store.Set(CampaignDifficultySlot, difficulty); return true;
        }

        void CampaignRefresh()
        {
            if (!campaignStale && campaignRecord != null) return;
            campaignStale = false;
            campaignRecord = FirstMatchCampaign.Load(store, campaign.Id);
            campaignSave = campaignPath == null ? new CampaignSaveInfo(CampaignSaveState.None) : CampaignSave.Read(campaignPath, campaign.Id);
        }

        public int CampaignIndex(string id) => campaign.IndexOf(id);
        public bool CampaignBuilt(int i) => i >= 0 && i < campaign.Chapters.Count && FirstMatchMaps.Get(campaign.Missions[i].map) != null;
        public bool CampaignOpen(int i) => CampaignBuilt(i) && FirstMatchCampaign.Unlocked(CampaignProgress, campaign.Chapters[i].Id);

        void RefreshPlayableCampaigns()
        {
            playableCampaigns.Clear();
            foreach (var candidate in FirstMatchCampaigns.All())
                foreach (var mission in candidate.Missions)
                    if (FirstMatchMaps.Get(mission.map) != null)
                    {
                        playableCampaigns.Add(candidate);
                        break;
                    }
        }

        void CampaignFromMission(MatchState mission)
        {
            campaign = FirstMatchCampaigns.ForMission(mission.mission.id) ?? FirstMatchCampaigns.Human;
            campaignStale = true;
        }

        public bool ChooseCampaign(string id, float now)
        {
            if (CampaignPage != CampaignPageKind.Choice) return false;
            var chosen = playableCampaigns.Find(option => option.Id == id);
            if (chosen == null || !Accept(now)) return false;
            campaign = chosen;
            CampaignShowList();
            return true;
        }

        bool CampaignSaveLost => !CampaignSaved.CanResume && CampaignSaved.Reason.Length > 0;

        // The mission the page points at: the first open one without a star, else the last one that exists.
        public int CampaignNext
        {
            get
            {
                var id = FirstMatchCampaign.Next(CampaignProgress);
                if (id != null) return CampaignIndex(id);
                return Math.Max(0, campaign.Chapters.Count - 1);
            }
        }

        public bool OpenCampaign(float now)
        {
            if (!SetupVisible || ConfirmVisible || !Accept(now)) return false;
            RefreshPlayableCampaigns();
            if (playableCampaigns.Count == 0) return false;
            ToastText = "";
            if (playableCampaigns.Count == 1) { campaign = playableCampaigns[0]; CampaignShowList(); }
            else { campaignScroll = Vector2.zero; CampaignPage = CampaignPageKind.Choice; }
            return true;
        }

        void CampaignShowList()
        {
            campaignStale = true; CampaignPage = CampaignPageKind.List; CampaignPick = CampaignNext;
            if (CampaignSaved.Reason.Length > 0) Toast(campaignSave.Reason);
        }

        public bool PickMission(int i, float now)
        {
            if (CampaignPage != CampaignPageKind.List || i < 0 || i >= campaign.Chapters.Count) return false;
            if (!CampaignBuilt(i)) { Toast(CampaignPageText.ComingLater); return false; }
            if (!CampaignOpen(i)) { Toast("Win mission " + i + " first."); return false; }
            if (!Accept(now)) return false;
            CampaignPick = i; CampaignPage = CampaignPageKind.Brief; ToastText = ""; return true;
        }

        public bool CampaignCanResume(int i) => CampaignBuilt(i) && CampaignSaved.CanResume && CampaignSaved.MissionId == campaign.Chapters[i].Id;

        // ---- the hero of a mission (AI-527) ----

        const string CampaignKitKey = "AshAndIron.Campaign.Kit.";
        // The skills the player chose for this mission, the latest choice first; null = the mission's own.
        public int[] CampaignPicks(string id)
        {
            var picks = new List<int>();
            foreach (var part in store.Get(CampaignKitKey + id, "").Split(',')) if (int.TryParse(part, out var skill)) picks.Add(skill);
            return picks.Count == 0 ? null : picks.ToArray();
        }

        // A tap on a skill that is not taken: it comes in and the oldest choice drops out.
        public bool ChooseCampaignSkill(string id, int skill)
        {
            var open = FirstMatchMissions.KitChoices(id); var kit = FirstMatchMissions.Kit(id, CampaignPicks(id));
            if (Array.IndexOf(open, skill) < 0 || Array.IndexOf(kit, skill) >= 0) return false;
            var picks = new List<int> { skill };
            foreach (var old in CampaignPicks(id) ?? kit) if (picks.Count < FirstMatchKits.Slots && !picks.Contains(old) && Array.IndexOf(kit, old) >= 0) picks.Add(old);
            foreach (var old in kit) if (picks.Count < FirstMatchKits.Slots && !picks.Contains(old)) picks.Add(old);
            if (Array.IndexOf(FirstMatchMissions.Kit(id, picks.ToArray()), skill) < 0) { Toast("That skill costs too much with these."); return false; }
            store.Set(CampaignKitKey + id, string.Join(",", picks)); return true;
        }

        public int CampaignHeroLevel(MissionDef d, HeroDef hero)
        {
            int slot = hero.Role == (int)Role.Pathfinder ? 1 : 0;
            int xp = Math.Max(FirstMatchCampaign.StartHeroes(CampaignProgress, d.id)[slot].xp, FirstMatchHeroes.XpFor(d.heroLevel[slot]));
            int level = FirstMatchHeroes.Level(xp);
            return d.heroLimit[slot] > 0 ? Math.Min(level, d.heroLimit[slot]) : level;
        }

        // What the briefing says above the difficulty row.
        public string CampaignNote(int i)
        {
            var id = campaign.Chapters[i].Id; var save = CampaignSaved;
            if (CampaignCanResume(i)) return save.Reason;
            if (save.CanResume) return "Starting here ends your saved mission " + (CampaignIndex(save.MissionId) + 1) + ".";
            if (CampaignSaveLost && (save.MissionId == id || save.MissionId.Length == 0)) return save.Reason;
            var d = FirstMatchMissions.Get(id);
            return d != null && d.targetTicks > 0 && CampaignPageText.MaxStars(d) > 1 ? "Third star: every goal within " + CampaignPageText.Clock(d.targetTicks) + "." : "";
        }

        public bool CampaignBack(float now)
        {
            if (CampaignPage == CampaignPageKind.None || !Accept(now)) return false;
            ToastText = "";
            if (CampaignPage == CampaignPageKind.Brief) CampaignPage = CampaignPageKind.List;
            else if (CampaignPage == CampaignPageKind.List)
            {
                RefreshPlayableCampaigns();
                CampaignPage = playableCampaigns.Count > 1 ? CampaignPageKind.Choice : CampaignPageKind.None;
            }
            else CampaignPage = CampaignPageKind.None;
            return true;
        }

        public bool StartMission(float now)
        {
            if (CampaignPage != CampaignPageKind.Brief || !CampaignOpen(CampaignPick) || !Accept(now)) return false;
            return LaunchMission(CampaignPick);
        }

        bool LaunchMission(int i, MatchState previous = null)
        {
            var id = campaign.Chapters[i].Id;
            var s = previous == null
                ? FirstMatchCampaign.Start(CampaignProgress, id, picks: CampaignPicks(id), difficulty: CampaignDifficulty)
                : FirstMatchCampaign.Restart(CampaignProgress, previous);
            if (s == null || campaignLaunch == null) { Toast("Could not start the mission."); return false; }
            if (campaignPath != null && !CampaignSave.Clear(campaignPath, campaign.Id)) { Toast("Could not preserve the previous mission save."); return false; }
            Debug.Log("AI524_MISSION action=start id=" + id + " difficulty=" + s.seats.difficulty);
            EnterMission(s, false); return true;
        }

        public bool ResumeMission(float now)
        {
            if ((CampaignPage != CampaignPageKind.Brief && CampaignPage != CampaignPageKind.List) || campaignLaunch == null || !Accept(now)) return false;
            var expected = CampaignPage == CampaignPageKind.Brief ? campaign.Chapters[CampaignPick].Id : CampaignSaved.MissionId;
            if (!CampaignSave.TryLoad(campaignPath, out var s, out var info, expected, campaign.Id)) { campaignStale = true; Toast(info.Reason.Length > 0 ? info.Reason : "There is no saved mission."); return false; }
            Debug.Log("AI524_MISSION action=resume id=" + s.mission.id + " tick=" + s.tick);
            EnterMission(s, true); return true;
        }

        void EnterMission(MatchState s, bool resumed)
        {
            CampaignFromMission(s);
            SetupVisible = false; CampaignPage = CampaignPageKind.None; campaignStale = true; campaignEnded = null; campaignAcknowledged = false; ToastText = "";
            DismissPracticeOffer();
            campaignLaunch(s, resumed);
        }

        // Keep the result and closing talk resumable until the player leaves the result screen.
        public void CampaignAutosave(MatchState s)
        {
            if (campaignAcknowledged) return;
            if (campaignPath != null) { CampaignSave.Write(campaignPath, s); campaignStale = true; }
            if (s.outcome.Length > 0) CampaignFinished(s);
        }

        MatchState campaignPendingVictory;
        bool campaignAcknowledged;
        float campaignRetryAt;

        // The progress record can retry independently of the resumable result.
        public void CampaignFinished(MatchState s)
        {
            if (!FirstMatchMissions.Is(s) || s.outcome.Length == 0 || ReferenceEquals(campaignEnded, s)) return;
            if (!ReferenceEquals(campaignPendingVictory, s))
            {
                campaignPendingVictory = s;
                campaignRetryAt = 0;
            }
            if (Time.unscaledTime < campaignRetryAt) return;
            var record = FirstMatchCampaign.Load(store, CampaignSave.IdForMission(s.mission.id));
            CampaignEarned = FirstMatchCampaign.Record(record, s);
            if (CampaignEarned > 0 && !FirstMatchCampaign.Save(store, record))
            {
                campaignStale = true;
                campaignRetryAt = Time.unscaledTime + 2f;
                return;
            }
            campaignEnded = s;
            campaignPendingVictory = null;
            campaignStale = true;
            Debug.Log("AI524_MISSION action=end id=" + s.mission.id + " outcome=" + s.outcome + " stars=" + CampaignEarned);
        }

        // The mission after a won one, if it can be played; else -1.
        public int CampaignAfter(MatchState s)
        {
            int current = CampaignIndex(s.mission.id);
            if (s.outcome != "Victory" || current < 0) return -1;
            for (int i = current + 1; i < campaign.Chapters.Count; i++)
                if (CampaignOpen(i)) return i;
            return -1;
        }
        public bool NextMission(float now)
        {
            if (!CampaignEndVisible) return false;
            int i = CampaignAfter(getState()); if (i < 0 || !Accept(now)) return false;
            if (!AcknowledgeCampaignResult()) return false;
            Show(); CampaignPick = i; CampaignPage = CampaignPageKind.Brief; return true; // its briefing first
        }
        public bool TryMissionAgain(float now)
        {
            if (!CampaignEndVisible || !Accept(now)) return false;
            var previous = getState();
            int i = CampaignIndex(previous.mission.id);
            return i >= 0 && AcknowledgeCampaignResult() && LaunchMission(i, previous);
        }
        public bool ToCampaign(float now)
        {
            if (!CampaignEndVisible || !Accept(now)) return false;
            bool saved = AcknowledgeCampaignResult();
            if (!saved) campaignAcknowledged = true; // Keep the result save available through Resume.
            Show(); // Show() lands on the campaign page after a mission.
            if (!saved) Toast("Could not save your victory. Resume to retry.");
            return true;
        }

        bool AcknowledgeCampaignResult()
        {
            var s = getState();
            CampaignFinished(s);
            if (!ReferenceEquals(campaignEnded, s)) return false;
            if (campaignPath != null && !CampaignSave.Clear(campaignPath, CampaignSave.IdForMission(s.mission.id))) return false;
            campaignAcknowledged = true;
            campaignStale = true;
            return true;
        }

        // What the menu should have ready for a start from this page.
        public bool CampaignArtWanted(out string map, out string race0, out string race1)
        {
            var d = CampaignPage == CampaignPageKind.Brief ? FirstMatchMissions.Get(campaign.Chapters[CampaignPick].Id) : null;
            map = d?.map; race0 = d == null ? null : campaign.Race; race1 = d?.race1; return d != null;
        }

        // ---- drawing ----
        GUIStyle cTitle, cHead, cBody, cSmall, cSpeaker, cButton, cPrimary, cVerdict, cInitial;
        int campaignUnits = -1;
        static Texture2D starOn, starOff, discTex, lockTex;

        void CampaignStyles(HudLayout h)
        {
            int fu = CampaignLayouts.Font(h);
            if (cTitle != null && fu == campaignUnits) return;
            campaignUnits = fu;
            int small = Mathf.Max(fu - 2, Mathf.CeilToInt(12f / CampaignLayouts.Css(h)));
            GUIStyle L(int size, FontStyle f, string c, TextAnchor a, bool wrap = false) => new GUIStyle(GUI.skin.label) { fontSize = size, fontStyle = f, alignment = a, wordWrap = wrap, clipping = TextClipping.Clip, padding = new RectOffset(), normal = { textColor = Hex(c) } };
            cTitle = L(fu + 8, FontStyle.Bold, "#FFF0CC", TextAnchor.MiddleCenter);
            cHead = L(fu + 2, FontStyle.Bold, "#FFF0CC", TextAnchor.MiddleLeft);
            cBody = L(fu, FontStyle.Normal, "#F3E6C8", TextAnchor.UpperLeft, true);
            cSmall = L(small, FontStyle.Normal, "#D4C7AF", TextAnchor.MiddleLeft, true);
            cSpeaker = L(small, FontStyle.Bold, "#EFBD71", TextAnchor.MiddleLeft);
            cButton = L(fu + 1, FontStyle.Bold, "#FCF0D3", TextAnchor.MiddleCenter);
            cPrimary = L(fu + 4, FontStyle.Bold, "#20190F", TextAnchor.MiddleCenter);
            cVerdict = L(fu + 18, FontStyle.Bold, "#F7D15C", TextAnchor.MiddleCenter);
            cVerdict.clipping = TextClipping.Overflow;
            cInitial = L(fu + 8, FontStyle.Bold, "#FFF0CC", TextAnchor.MiddleCenter);
        }

        static Texture2D Shape(int n, Func<Vector2, bool> inside, Func<float, Color> colour)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < 3; sy++)
                for (int sx = 0; sx < 3; sx++) if (inside(new Vector2((x + (sx + .5f) / 3f) / n, (y + (sy + .5f) / 3f) / n))) hits++;
                var c = colour((y + .5f) / n); c.a *= hits / 9f; t.SetPixel(x, y, c);
            }
            t.Apply(); return t;
        }

        static void CampaignPictures()
        {
            if (starOn != null) return;
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5, r = i % 2 == 0 ? .5f : .22f; points[i] = new Vector2(.5f + r * Mathf.Cos(a), .47f + r * Mathf.Sin(a)); }
            bool Star(Vector2 p)
            {
                bool odd = false;
                for (int i = 0, j = 9; i < 10; j = i++)
                    if ((points[i].y > p.y) != (points[j].y > p.y) && p.x < (points[j].x - points[i].x) * (p.y - points[i].y) / (points[j].y - points[i].y) + points[i].x) odd = !odd;
                return odd;
            }
            starOn = Shape(48, Star, v => Color.Lerp(Hex("#D9932F"), Hex("#FFE9A0"), v));
            starOff = Shape(48, Star, v => Hex("#4A5A5C"));
            discTex = Shape(48, p => (p - new Vector2(.5f, .5f)).magnitude <= .5f, v => Color.white);
            lockTex = Shape(48, p =>
            {
                if (p.x > .2f && p.x < .8f && p.y > .12f && p.y < .56f) return (p - new Vector2(.5f, .34f)).magnitude > .08f;
                float d = (p - new Vector2(.5f, .58f)).magnitude; return p.y >= .56f && d < .25f && d > .15f;
            }, v => Hex("#8E8572"));
        }

        public static Texture2D CampaignPadlock()
        {
            CampaignPictures();
            return lockTex;
        }

        static Rect Square(Rect r, float side) => new Rect(r.center.x - side * .5f, r.center.y - side * .5f, side, side);

        void Disc(Rect r, Color edge, Color fill)
        {
            var old = GUI.color;
            GUI.color = edge * old; GUI.DrawTexture(r, discTex);
            GUI.color = fill * old; GUI.DrawTexture(new Rect(r.x + 2, r.y + 2, r.width - 4, r.height - 4), discTex);
            GUI.color = old;
        }

        void CampaignPanel(HudLayout h, Rect p)
        {
            Backdrop(h); Tint(new Rect(0, 0, h.Width, h.Height), new Color(0, 0, 0, .25f));
            for (int i = 3; i >= 1; i--) Tint(new Rect(p.x - i * 5, p.y - i * 3, p.width + i * 10, p.height + i * 10), new Color(0, 0, 0, .12f));
            GUI.DrawTexture(p, Grad("#263237", "#182326", .97f), ScaleMode.StretchToFill);
            Outline(p, Hex("#C69B68"), 1); Outline(new Rect(p.x + 4, p.y + 4, p.width - 8, p.height - 8), Hex("#64543C"), 1);
        }

        void FitLine(Rect r, string text, GUIStyle style)
        {
            int was = Fitting(r.width, text, style); GUI.Label(r, text, style); style.fontSize = was;
        }

        void Centred(Rect r, string text, GUIStyle style)
        {
            var was = style.alignment; style.alignment = TextAnchor.MiddleCenter;
            if (style.wordWrap) GUI.Label(r, text, style); else FitLine(r, text, style);
            style.alignment = was;
        }

        void DrawPortrait(Rect p, string speaker, HeroDef hero = null)
        {
            Texture picture = null;
            hero ??= CampaignPageText.SpeakerHero(campaign, speaker);
            if (hero != null)
            {
                string race = hero.Race, kind = hero.Kind;
                picture = FirstMatchAtlasArt.MenuHero(race, kind);
                if (picture == null && !FirstMatchAtlasArt.Enabled) { var art = FirstMatchKindArt.Build(kind, FirstMatchRaces.RaceIndex(race), 0); if (art != null) picture = art.texture; }
            }
            GUI.DrawTexture(p, Grad("#2D547B", "#232F41"), ScaleMode.StretchToFill);
            if (picture != null) GUI.DrawTexture(new Rect(p.x + 1, p.y + 1, p.width - 2, p.height - 2), picture, ScaleMode.ScaleToFit);
            else { Disc(Square(p, p.height * .72f), Hex("#C69B68"), Hex("#3B2E22")); GUI.Label(p, string.IsNullOrEmpty(speaker) ? "" : speaker.Substring(0, 1), cInitial); }
            Outline(p, Hex("#C69B68"), 1);
        }

        // The mission's hero: picture, name, level and skills; with more open skills than slots, a button for each.
        void DrawCampaignHero(CampaignBriefLayout l, MissionDef d, HeroDef hero, float u)
        {
            var r = l.Hero; var p = new Rect(r.x, r.y + (r.height - Mathf.Min(44 * u, r.height)) * .5f, Mathf.Min(44 * u, r.height), Mathf.Min(44 * u, r.height));
            var shortName = hero.Kind.Split(' ')[0];
            DrawPortrait(p, shortName, hero);
            int level = CampaignHeroLevel(d, hero);
            bool choosing = l.Skills.Length > 0;
            float x = p.xMax + 8 * u, nameW = choosing ? r.xMax - x : 74 * u, nameH = cHead.fontSize * 1.25f, subH = cSmall.fontSize * 1.3f, y = r.center.y - (nameH + subH) * .5f;
            FitLine(new Rect(x, y, nameW, nameH), shortName, cHead);
            var sub = "Level " + level + (choosing ? "  ·  " + FirstMatchSkills.Name(hero.Signature) + "  ·  choose " + FirstMatchKits.Slots + " skills" : "");
            var wrap = cSmall.wordWrap; cSmall.wordWrap = false; FitLine(new Rect(x, y + nameH, nameW, subH), sub, cSmall); cSmall.wordWrap = wrap;
            var kit = FirstMatchMissions.Kit(d.id, CampaignPicks(d.id));
            var carried = FirstMatchCampaign.StartHeroes(CampaignProgress, d.id);
            var learnedBefore = new List<int>(carried[0].skills);
            learnedBefore.AddRange(carried[1].skills);
            int learned = FirstMatchSkills.BriefingLearned(level, kit, learnedBefore.ToArray(), out int spent);
            int LockedLevel(int skill)
            {
                if (skill == hero.Signature) return 0;
                int index = Array.IndexOf(kit, skill);
                if (index >= 0 && (learned & (1 << index)) != 0) return 0;
                return spent >= level - 1 ? level + 1 : 0;
            }

            if (!choosing)
            {
                int count = kit.Length + 1;
                float left = x + nameW + 4 * u, chip = Mathf.Min(78 * u, (r.xMax - left) / count);
                for (int i = 0; i < count; i++)
                {
                    int skill = i == 0 ? hero.Signature : kit[i - 1];
                    DrawSkill(new Rect(r.xMax - (count - i) * chip, r.y, chip - 3 * u, r.height), skill, true, u, LockedLevel(skill));
                }
                return;
            }
            var open = FirstMatchMissions.KitChoices(d.id);
            for (int i = 0; i < l.Skills.Length && i < open.Length; i++)
            {
                DrawSkill(l.Skills[i], open[i], Array.IndexOf(kit, open[i]) >= 0, u, LockedLevel(open[i]));
                if (GUI.Button(l.Skills[i], GUIContent.none, plain)) ChooseCampaignSkill(d.id, open[i]);
            }
        }

        void DrawSkill(Rect r, int skill, bool taken, float u, int level)
        {
            bool locked = level > 0;
            if (locked) Tint(r, FirstMatchRuntime.LockedSkillFill);
            else GUI.DrawTexture(r, Grad(taken ? "#5A4526" : "#2A3A3E", taken ? "#3A2E1E" : "#1D282B"), ScaleMode.StretchToFill);
            Outline(r, Hex(taken ? "#EFBD71" : "#59666A"), taken ? 2 : 1);
            float nameH = Mathf.Min(cSmall.fontSize * 1.3f, r.height * .31f);
            float side = Mathf.Min(28 * u, r.height - nameH - 2);
            var old = GUI.color;
            var wrap = cSmall.wordWrap;
            var ink = cSmall.normal.textColor;
            cSmall.wordWrap = false;
            if (locked)
            {
                side = Mathf.Min(Mathf.Min(side, r.width * .40f), r.height - 2 * nameH - 4f);
                var art = new Rect(r.center.x - side, r.y + 2, side, side);
                FirstMatchRuntime.DrawSkillIcon(art, skill, true);
                FirstMatchRuntime.DrawSkillPadlock(new Rect(art.xMax, art.y, art.width, art.height));
                cSmall.normal.textColor = FirstMatchRuntime.LockedSkillInk;
                Centred(new Rect(r.x + 2, r.yMax - 2 * nameH - 1, r.width - 4, nameH), FirstMatchSkills.Short(skill), cSmall);
                cSmall.normal.textColor = ink;
                Centred(new Rect(r.x + 2, r.yMax - nameH - 1, r.width - 4, nameH), "Level " + level, cSmall);
            }
            else
            {
                if (!taken) GUI.color = new Color(old.r, old.g, old.b, old.a * .5f);
                FirstMatchRuntime.DrawSkillIcon(new Rect(r.center.x - side * .5f, r.y + 2, side, side), skill, false);
                GUI.color = old;
                Centred(new Rect(r.x + 2, r.yMax - nameH - 1, r.width - 4, nameH), FirstMatchSkills.Short(skill), cSmall);
            }
            cSmall.wordWrap = wrap;
        }

        // A speaker's picture in a frame: the hero's art where there is one, else an emblem with the initial.
        void DrawSpeakerLine(Rect r, string speaker, string text, float u)
        {
            float side = Mathf.Min(44 * u, r.height);
            var p = new Rect(r.x, r.y + (r.height - side) * .5f, side, side);
            DrawPortrait(p, speaker);
            float x = p.xMax + 8 * u, w = r.xMax - x, nameH = cSpeaker.fontSize * 1.25f;
            var content = new GUIContent(text);
            int was = cBody.fontSize;
            while (cBody.fontSize > cSmall.fontSize && nameH + cBody.CalcHeight(content, w) > r.height) cBody.fontSize--;
            float bodyH = cBody.CalcHeight(content, w), y = r.y + Mathf.Max(0, (r.height - nameH - bodyH) * .5f);
            GUI.Label(new Rect(x, y, w, nameH), speaker, cSpeaker);
            GUI.Label(new Rect(x, y + nameH, w, bodyH + 2), content, cBody);
            cBody.fontSize = was;
        }

        // The lobby's way in: where the page heading stood, quieter than PLAY.
        bool CampaignButton(HudLayout h, Rect r)
        {
            CampaignStyles(h);
            GUI.DrawTexture(r, Grad("#7A3A30", "#4A2320"), ScaleMode.StretchToFill);
            Outline(r, Hex("#EFBD71"), 2);
            FitLine(new Rect(r.x + 4, r.y, r.width - 8, r.height), CampaignButtonText, cButton);
            return GUI.Button(r, GUIContent.none, plain);
        }

        void DrawCampaign(HudLayout h, float now)
        {
            CampaignStyles(h); CampaignPictures();
            if (CampaignPage == CampaignPageKind.Choice) { DrawCampaignChoice(h, now); return; }
            CampaignRefresh();
            if (CampaignPage == CampaignPageKind.Brief) DrawCampaignBrief(h, now); else DrawCampaignList(h, now);
        }

        void DrawCampaignChoice(HudLayout h, float now)
        {
            var l = CampaignLayouts.Choice(h, playableCampaigns.Count);
            CampaignPanel(h, l.Panel);
            FitLine(l.Title, "Campaigns", cTitle);
            float height = l.Row * playableCampaigns.Count;
            float width = l.View.width - (height > l.View.height ? 18 / CampaignLayouts.Css(h) : 0);
            campaignScroll = GUI.BeginScrollView(l.View, campaignScroll, new Rect(0, 0, width, height));
            string chosen = null;
            for (int i = 0; i < playableCampaigns.Count; i++)
            {
                var option = playableCampaigns[i];
                var row = new Rect(0, i * l.Row, width, l.Row - 4 / CampaignLayouts.Css(h));
                if (Btn(row, option.Title, cButton)) chosen = option.Id;
            }
            GUI.EndScrollView();
            if (chosen != null) ChooseCampaign(chosen, now);
            else if (Btn(l.Back, "BACK", cButton)) CampaignBack(now);
        }

        void CampaignToast(HudLayout h, Rect panel)
        {
            if (!ToastActive) return;
            float u = 1f / CampaignLayouts.Css(h);
            var r = new Rect(panel.x + 16 * u, panel.center.y - 30 * u, panel.width - 32 * u, 60 * u);
            GUI.DrawTexture(r, redTex); Outline(r, Hex("#EFBD71"), 1);
            var was = cButton.wordWrap; cButton.wordWrap = true; GUI.Label(new Rect(r.x + 6, r.y, r.width - 12, r.height), ToastText, cButton); cButton.wordWrap = was;
        }

        void DrawCampaignList(HudLayout h, float now)
        {
            var l = CampaignLayouts.List(h, campaign.Chapters.Count); float u = 1f / CampaignLayouts.Css(h);
            CampaignPanel(h, l.Panel);
            FitLine(l.Title, campaign.Title, cTitle);
            FitLine(l.Subtitle, CampaignPageText.ListSubtitle(CampaignProgress), cSmall);
            int next = CampaignNext;
            // The road: a line from number to number, gold as far as the missions are open.
            for (int i = 0; i + 1 < l.Rows.Length; i++)
                if (l.Rows[i].x == l.Rows[i + 1].x)
                    Tint(new Rect(l.Rows[i].x + 24 * u - u, l.Rows[i].center.y, 2 * u, l.Rows[i + 1].center.y - l.Rows[i].center.y), Hex(CampaignOpen(i + 1) ? "#C69B68" : "#3F4A4B"));
            int tapped = -1;
            for (int i = 0; i < l.Rows.Length; i++)
            {
                var r = l.Rows[i]; var m = campaign.Chapters[i];
                bool built = CampaignBuilt(i), open = CampaignOpen(i), chosen = open && i == next;
                if (chosen) { GUI.DrawTexture(r, Grad("#5A4526", "#3A2E1E"), ScaleMode.StretchToFill); Outline(r, Hex("#EFBD71"), 2); }
                else if (open) { GUI.DrawTexture(r, Grad("#2A3A3E", "#1D282B"), ScaleMode.StretchToFill); Outline(r, Hex("#886E4D"), 1); }
                var disc = new Rect(r.x + 7 * u, r.center.y - 17 * u, 34 * u, 34 * u);
                Disc(disc, Hex(open ? "#EFBD71" : "#5A6263"), Hex(chosen ? "#8A5A22" : open ? "#2D547B" : "#263033"));
                var nc = cButton.normal.textColor; cButton.normal.textColor = Hex(open ? "#FFF0CC" : "#9BA3A0"); GUI.Label(disc, (i + 1).ToString(), cButton); cButton.normal.textColor = nc;
                float x = disc.xMax + 10 * u, right = 68 * u, w = r.xMax - x - right;
                var hc = cHead.normal.textColor; cHead.normal.textColor = Hex(open ? "#FFF0CC" : "#9BA3A0");
                if (!built)
                {
                    float nameH = cHead.fontSize * 1.3f, laterH = cSmall.fontSize * 1.3f, y = r.center.y - (nameH + laterH) * .5f;
                    FitLine(new Rect(x, y, w + right - 4 * u, nameH), m.Name, cHead);
                    var sc = cSmall.normal.textColor; cSmall.normal.textColor = Hex("#9BA3A0"); GUI.Label(new Rect(x, y + nameH, w + right, laterH), CampaignPageText.ComingLater, cSmall); cSmall.normal.textColor = sc;
                }
                else
                {
                    FitLine(new Rect(x, r.y, w, r.height), m.Name, cHead);
                    if (!open) GUI.DrawTexture(new Rect(r.xMax - 42 * u, r.center.y - 13 * u, 26 * u, 26 * u), CampaignPadlock());
                    else
                    {
                        int stars = campaignRecord.Stars(m.Id), most = CampaignPageText.MaxStars(FirstMatchMissions.Get(m.Id));
                        for (int k = 0; k < most; k++) GUI.DrawTexture(new Rect(r.xMax - 3 * u - (most - k) * 21 * u, r.center.y - 11 * u, 21 * u, 21 * u), k < stars ? starOn : starOff);
                    }
                }
                cHead.normal.textColor = hc;
                if (GUI.Button(r, GUIContent.none, plain)) tapped = i;
            }
            int saved = campaignSave.CanResume ? CampaignIndex(campaignSave.MissionId) : -1;
            if (Btn(l.Back, "BACK", cButton)) { CampaignBack(now); return; }
            if (CampaignBuilt(next))
            {
                var text = saved >= 0 ? "RESUME MISSION " + (saved + 1) : "MISSION " + (next + 1);
                if (Btn(l.Go, text, cPrimary, true)) { if (saved >= 0) ResumeMission(now); else PickMission(next, now); return; }
            }
            else { GUI.DrawTexture(l.Go, Grad(DarkFill, "#1D282B"), ScaleMode.StretchToFill); Outline(l.Go, Hex("#886E4D"), 1); GUI.Label(l.Go, CampaignPageText.ComingLater, cButton); }
            CampaignToast(h, l.Panel);
            if (tapped >= 0) PickMission(tapped, now);
        }

        void DrawKeepsake(Rect r, CampaignKeepsake item, float u, bool found = false)
        {
            GUI.DrawTexture(r, Grad("#5A4526", "#3A2E1E"), ScaleMode.StretchToFill);
            Outline(r, Hex("#886E4D"), 1);
            float side = Mathf.Min(24 * u, r.height - 4 * u);
            var icon = FirstMatchHudIcons.Get(item.Icon);
            if (icon != null) GUI.DrawTexture(new Rect(r.x + 4 * u, r.center.y - side * .5f, side, side), icon, ScaleMode.ScaleToFit);
            float x = r.x + side + 8 * u, w = r.xMax - x - 4 * u, row = r.height / (found ? 3 : 2);
            FitLine(new Rect(x, r.y, w, row), found ? "Found " + item.Name : item.Name, cSpeaker);
            var wrap = cSmall.wordWrap; cSmall.wordWrap = false;
            FitLine(new Rect(x, r.y + row, w, row), item.Effect, cSmall);
            if (found) FitLine(new Rect(x, r.y + 2 * row, w, row), item.Description, cSmall);
            cSmall.wordWrap = wrap;
        }

        void DrawCampaignBrief(HudLayout h, float now)
        {
            var m = campaign.Chapters[CampaignPick]; var d = FirstMatchMissions.Get(m.Id);
            if (d == null) { CampaignPage = CampaignPageKind.List; return; }
            bool resume = CampaignCanResume(CampaignPick);
            var lines = CampaignPageText.BriefLines(d);
            var memory = FirstMatchCampaign.BriefMemory(campaignRecord, d.id);
            if (memory != null) lines.Add(memory);
            var goals = CampaignPageText.BriefGoals(d);
            var hero = FirstMatchMissions.Hero(d); var note = CampaignNote(CampaignPick);
            int choices = FirstMatchMissions.KitChoices(m.Id).Length;
            int keepsakes = resume ? campaignSave.Keepsakes : FirstMatchCampaign.KeepsakesFor(campaignRecord, d.id);
            var items = new List<CampaignKeepsake>();
            if (keepsakes != 0)
                foreach (var item in campaign.Keepsakes)
                    if ((keepsakes & item.Bit) != 0) items.Add(item);
            var l = CampaignLayouts.Brief(h, lines.Count, goals.Count, resume, choices > FirstMatchKits.Slots ? choices : 0, note.Length > 0, items.Count); float u = 1f / CampaignLayouts.Css(h);
            CampaignPanel(h, l.Panel);
            Centred(l.Number, "MISSION " + (CampaignPick + 1), cSpeaker);
            FitLine(l.Title, m.Name, cTitle);
            for (int i = 0; i < l.Lines.Length; i++) DrawSpeakerLine(l.Lines[i], lines[i][0], lines[i][1], u);
            if (hero != null) DrawCampaignHero(l, d, hero, u);
            for (int i = 0; i < items.Count; i++) DrawKeepsake(l.Keepsakes[i], items[i], u);
            Tint(new Rect(l.GoalHead.x, l.GoalHead.y - 3 * u, l.GoalHead.width, 1), Hex("#64543C"));
            GUI.Label(l.GoalHead, "GOALS", cSpeaker);
            for (int i = 0; i < goals.Count; i++)
                DrawStarLine(l.Goals[i], !goals[i].optional, (goals[i].optional ? "Optional: " : "") + goals[i].text, u);
            if (note.Length > 0) Centred(l.Note, note, cSmall);
            var chosen = CampaignDifficulty;
            for (int i = 0; i < 3; i++)
            {
                var name = FirstMatchSetupScreen.Difficulties[i]; bool on = chosen == name;
                var was = cButton.normal.textColor; if (on) cButton.normal.textColor = Hex("#EFBD71");
                if (Btn(l.Difficulty[i], name.ToUpperInvariant(), cButton, false, on)) SelectCampaignDifficulty(name);
                cButton.normal.textColor = was;
            }
            bool again = CampaignSaveLost && (campaignSave.MissionId == m.Id || campaignSave.MissionId.Length == 0);
            if (Btn(l.Primary, resume ? "RESUME" : again ? "START AGAIN" : "START", cPrimary, true)) { if (resume) ResumeMission(now); else StartMission(now); return; }
            if (Btn(l.Back, "BACK", cButton)) { CampaignBack(now); return; }
            if (resume && Btn(l.Restart, "START OVER", cButton)) { StartMission(now); return; }
            CampaignToast(h, l.Panel);
        }

        // A goal or a star's reason: a star (lit or not) and up to two lines.
        void DrawStarLine(Rect r, bool lit, string text, float u)
        {
            GUI.DrawTexture(new Rect(r.x + 2 * u, r.center.y - 9 * u, 18 * u, 18 * u), lit ? starOn : starOff);
            var c = cBody.alignment; cBody.alignment = TextAnchor.MiddleLeft;
            var box = new Rect(r.x + 28 * u, r.y, r.width - 28 * u, r.height);
            int was = ShrinkToHeight(box, text, cBody); GUI.Label(box, text, cBody); cBody.fontSize = was; cBody.alignment = c;
        }

        void DrawCampaignEnd(HudLayout h, MatchState s, float now)
        {
            CampaignFinished(s); // normally done by the last autosave already
            CampaignStyles(h); CampaignPictures();
            var d = FirstMatchMissions.Of(s); int i = CampaignIndex(s.mission.id);
            if (d == null || i < 0) { Show(); return; }
            var m = campaign.Chapters[i]; bool won = s.outcome == "Victory"; int next = CampaignAfter(s);
            var explanation = FirstMatchMissions.DefeatExplanation(s);
            var lines = won ? new string[0][] : m.Lost;
            if (!won && explanation.Length > 0)
            {
                Array.Resize(ref lines, lines.Length + 1);
                lines[lines.Length - 1] = new[] { "Mission", explanation };
            }
            var reasons = CampaignPageText.StarReasons(d, s.mission);
            var keepsake = FirstMatchCampaign.KeepsakeFound(s);
            var l = CampaignLayouts.End(h, reasons.Length, lines.Length, won, keepsake != null); float u = 1f / CampaignLayouts.Css(h);
            CampaignPanel(h, l.Panel);
            Centred(l.Title, "MISSION " + (i + 1) + "  ·  " + m.Name, cSpeaker);
            cVerdict.normal.textColor = won ? Hex("#F7D15C") : Hex("#E56B52");
            GUI.Label(l.Verdict, won ? "Victory" : "Defeat", cVerdict);
            float side = l.Stars.height;
            for (int k = 0; k < reasons.Length; k++)
            {
                float big = k == reasons.Length / 2 ? side : side * .82f, x = l.Stars.center.x + (k - (reasons.Length - 1) * .5f) * side * 1.15f;
                GUI.DrawTexture(new Rect(x - big * .5f, l.Stars.center.y - big * .5f, big, big), k < CampaignEarned ? starOn : starOff);
            }
            for (int k = 0; k < reasons.Length; k++) DrawStarLine(l.Reasons[k], k < CampaignEarned, reasons[k], u);
            if (keepsake != null) DrawKeepsake(l.Keepsake, keepsake, u, found: true);
            for (int k = 0; k < l.Lines.Length; k++) DrawSpeakerLine(l.Lines[k], lines[k][0], lines[k][1], u);
            bool savePending = ReferenceEquals(campaignPendingVictory, s);
            if (savePending) Centred(l.Primary, "Could not save your victory. Retrying.", cButton);
            else if (next >= 0) { if (Btn(l.Primary, "NEXT MISSION", cPrimary, true)) { NextMission(now); return; } }
            else if (!won) { if (Btn(l.Primary, "TRY AGAIN", cPrimary, true)) { TryMissionAgain(now); return; } }
            else Centred(l.Primary, i + 1 < campaign.Chapters.Count ? "The next mission is coming later." : "The campaign is won.", cButton);
            if (won && !savePending && Btn(l.Again, "TRY AGAIN", cButton)) { TryMissionAgain(now); return; }
            if (Btn(l.Campaign, "CAMPAIGN", cButton)) ToCampaign(now);
        }
    }

    public sealed partial class FirstMatchRuntime
    {
        // AI-524: a mission's match, new or loaded, takes the place of whatever was there.
        void CampaignAdopt(MatchState mission, bool resumed)
        {
            StopSession();
            if (resumed) { FirstMatchTerrain.EnsureFog(mission); FirstMatchTerrain.RecomputeFog(mission); }
            if (ShowMission(mission) && !resumed) Save();
        }
    }
}

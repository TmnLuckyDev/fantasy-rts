using System;
using System.Collections.Generic;

namespace AshAndIron.Game.Rules
{
    // AI-522: a campaign mission as data. Write one with the MissionScript helpers, add it to its campaign.
    // Cells are map cells; lists that are null allow everything. Triggers are checked in list order, each fires once,
    // and nothing is checked after a Win or Lose: put lose triggers before win triggers. Seat 0 is the player.
    public sealed class MissionDef
    {
        public string id, map;
        public int revision = 1;                 // raise it when place, triggers or goals change: an older save then restarts
        public string race0 = MatchSetup.Human, race1 = MatchSetup.DefaultOpponent, difficulty = MatchSetup.Normal;
        public bool computer;                    // false: seat 1 only does what the triggers order
        public MissionEnemy enemyEasy, enemyNormal, enemyHard; // null uses the existing computer plan
        public int hall0, hall1;                 // both 0 = hall tiers off (everything open); else each seat's starting hall level 1..3
        public int[] bank0 = { 0, 0, 0 }, bank1 = { 0, 0, 0 }; // gold, wood, stone
        public int[] heroLevel = { 1, 1 };       // the player's hero start level (floor): [0] Vanguard, [1] Pathfinder
        public int[] heroLimit = { 0, 0 };       // highest level in this mission, 0 = none; equal to heroLevel = fixed level
        public int targetTicks;                  // the third star: main and optional goal within this time; 0 = no time limit
        public int hallLimit;                    // AI-527: highest hall level the player may upgrade to, 0 = no limit; Open(HallId(n)) lifts it
        public string[] defaultKit;              // AI-528: skill keys taken when more are open than the hero has slots (null: the Standard kit)
        public int easyHealth;                   // AI-526: extra health in percent for the player's units on Easy
        public bool heroMayReturn;               // false (no base): a fallen hero loses the mission; true (a base): it is bought back at the hall for the full price, at any hall level
        public int recoveryUntil = -1;          // once this trigger fires, the scripted win can finish without units
        public int heroNeededUntil = -1;        // a main goal still needs the campaign hero until this trigger fires
        public string defensiveWinTarget;       // a tower or projectile can win by destroying this tagged objective
        public MissionPlace[] place = new MissionPlace[0];
        public string[] buildings, units, research; // kinds and research lines (and WallUpgrades) allowed; an empty list allows none
        public string[] skills;                  // SkillDef.Key of the hero kit skills allowed
        public MissionArea[] areas = new MissionArea[0];
        public MissionGoal[] goals = new MissionGoal[0];
        public MissionTrigger[] triggers = new MissionTrigger[0];

        public MissionArea Area(string name)
        {
            foreach (var a in areas) if (a.name == name) return a;
            return null;
        }
    }

    public sealed class MissionEnemy
    {
        public string[] buildings, units; // null allows all; empty allows none
        public int firstWaveTick = -1, waveSize, waveIntervalTicks; // -1 / 0 inherit the skirmish plan
        public bool attacks = true, rebuild = true;
    }

    public enum MissionOrder { Hold, Patrol, Attack, Free, Land }
    public enum MissionWhen { Time, Reach, Stands, Dead, Lost, Hit, NoRecovery, CampaignChoice, HallLevel, AllReach }
    public enum MissionDo { Spawn, Say, Reveal, Show, Done, Fail, Give, Open, Win, Lose, Talk, Prop, Release, SendAttack, Heal, LevelUp }
    public enum MissionPropState { Closed, Open, Lit }
    public enum MissionGoalState { Hidden, Active, Done, Failed }

    // A start unit, building or wall piece. `tag` names it for conditions; `area` is the far end of a patrol or the target of an attack.
    public sealed class MissionPlace
    {
        public int team, x, y;
        public string kind, tag, area;
        public MissionOrder order;
        // AI-537: a named person, and the lowest difficulty the unit is there on
        public string name, portrait, from;
        public int health;                       // extra health in percent of the kind's own
        public MissionPlace Named(string who, int health = 0, string portrait = null) { name = who; this.health = health; this.portrait = portrait; return this; }
        public MissionPlace From(string difficulty) { from = difficulty; return this; }
    }

    // AI-537: one line of a talk scene. `look`: an area name, a unit tag or MissionScript.Hero; null keeps the camera where it is.
    public sealed class MissionSpoken
    {
        public string speaker, text, look, lightProp;
    }

    public sealed class MissionArea
    {
        public string name;
        public int x, y, width, height;
        public string prop;                       // AI-537: a find that is drawn on the area's centre: one of FirstMatchMissions.Props
        public MissionArea Shows(string key) { prop = key; return this; }
        public bool Contains(int cx, int cy) => cx >= x && cy >= y && cx < x + width && cy < y + height;
        public int CentreX => x + width / 2;
        public int CentreY => y + height / 2;
    }

    public sealed class MissionGoal
    {
        public MissionCondition missing;
        public MissionGoal CountMissing(MissionCondition condition) { missing = condition; return this; }
        public string text;
        public bool optional;
        public int clock = -1; // a trigger with a Time condition: the goal shows its count down
    }

    public sealed class MissionCondition
    {
        public MissionWhen when;
        public string who, area;  // who: a tag, a unit or building kind, or MissionScript.Hero
        public string[] tags;     // AllReach: registered groups of units
        public int count, team;   // count: ticks (Time), buildings (Stands) or losses (Lost)
    }

    public sealed class MissionAction
    {
        public MissionDo act;
        public string text, speaker, tag, area; // text: dialogue line, or the kind / research line / skill key to open
        public string[] kinds;                  // Spawn
        public string transport;                // Spawn aboard a tagged Transport
        public MissionOrder order;
        public int team, x, y, goal, gold, wood, stone;
        // AI-537
        public MissionSpoken[] lines;            // Talk
        public bool keepCamera;                 // Talk: keep its framing when it ends
        public MissionPropState state;           // Prop
        public string name, portrait, from;      // Spawn: as on MissionPlace
        public int health;
        public MissionAction Named(string who, int health = 0, string portrait = null) { name = who; this.health = health; this.portrait = portrait; return this; }
        public MissionAction From(string difficulty) { from = difficulty; return this; }
    }

    public sealed class MissionTrigger
    {
        public int after = -1;    // only once that trigger has fired; a Time condition counts from then
        public int requires = -1; // another prerequisite; it does not start the clock
        public MissionTrigger AlsoAfter(int trigger) { requires = trigger; return this; }
        public int[] unless;      // AI-526: never once one of these triggers has fired (a line that is stale by then)
        public MissionTrigger Unless(params int[] triggers) { unless = triggers; return this; }
        public MissionCondition when, whileTrue;
        public MissionTrigger While(MissionCondition condition) { whileTrue = condition; return this; }
        public MissionAction[] actions;
    }

    // Short forms for writing missions: `using static AshAndIron.Game.Rules.MissionScript;`
    public static class MissionScript
    {
        public const string Hero = "hero";
        public const int Second = 20;
        public static string HallId(int level) => "hall-" + level;

        public static MissionPlace Put(int team, string kind, int x, int y, string tag = null, MissionOrder order = MissionOrder.Hold, string area = null) =>
            new MissionPlace { team = team, kind = kind, x = x, y = y, tag = tag, order = order, area = area };
        public static MissionArea Area(string name, int x, int y, int width, int height) => new MissionArea { name = name, x = x, y = y, width = width, height = height };
        public static MissionGoal Goal(string text, int clock = -1) => new MissionGoal { text = text, clock = clock };
        public static MissionGoal Optional(string text) => new MissionGoal { text = text, optional = true };

        public static MissionTrigger On(MissionCondition when, params MissionAction[] actions) => new MissionTrigger { when = when, actions = actions };
        public static MissionTrigger After(int trigger, MissionCondition when, params MissionAction[] actions) => new MissionTrigger { after = trigger, when = when, actions = actions };

        public static MissionCondition Time(int ticks) => new MissionCondition { when = MissionWhen.Time, count = ticks };
        public static MissionCondition Reach(string area, string who, int team = 0) => new MissionCondition { when = MissionWhen.Reach, area = area, who = who, team = team };
        public static MissionCondition AllReach(string area, params string[] tags) => new MissionCondition { when = MissionWhen.AllReach, area = area, tags = tags };
        public static MissionCondition Stands(string kind, int count = 1, int team = 0) => new MissionCondition { when = MissionWhen.Stands, who = kind, count = count, team = team };
        public static MissionCondition Dead(string tag) => new MissionCondition { when = MissionWhen.Dead, who = tag };   // every one of them
        public static MissionCondition Lost(string tag, int count = 1) => new MissionCondition { when = MissionWhen.Lost, who = tag, count = count }; // at least `count` of them

        public static MissionAction Spawn(int team, string tag, int x, int y, MissionOrder order, string area, params string[] kinds) =>
            new MissionAction { act = MissionDo.Spawn, team = team, tag = tag, x = x, y = y, order = order, area = area, kinds = kinds };
        public static MissionAction SpawnAboard(int team, string transport, string tag, params string[] kinds) =>
            new MissionAction { act = MissionDo.Spawn, team = team, transport = transport, tag = tag, kinds = kinds };
        public static MissionSpoken Tell(string speaker, string text, string look = null, string lightProp = null) =>
            new MissionSpoken { speaker = speaker, text = text, look = look, lightProp = lightProp };
        public static MissionAction Talk(params MissionSpoken[] lines) => new MissionAction { act = MissionDo.Talk, lines = lines };
        public static MissionAction ClosingTalk(params MissionSpoken[] lines) =>
            new MissionAction { act = MissionDo.Talk, lines = lines, keepCamera = true };
        public static MissionCondition HallLevel(int level, int team = 0) => new MissionCondition { when = MissionWhen.HallLevel, count = level, team = team };
        public static MissionCondition EarlierChoice(CampaignChoice choice) => new MissionCondition { when = MissionWhen.CampaignChoice, count = (int)choice };
        public static MissionCondition NoRecovery() => new MissionCondition { when = MissionWhen.NoRecovery };
        public static MissionAction SetProp(string area, MissionPropState state) => new MissionAction { act = MissionDo.Prop, area = area, state = state };
        public static MissionCondition Hit(string tag) => new MissionCondition { when = MissionWhen.Hit, who = tag }; // AI-526: one of them is hurt or gone
        public static MissionAction Heal(string area) => new MissionAction { act = MissionDo.Heal, area = area };   // AI-526: the player's units in it, to full health
        public static MissionAction LevelUp(int level) => new MissionAction { act = MissionDo.LevelUp, goal = level }; // AI-526: the player's hero is at least this level
        public static MissionAction Release(string tag) => new MissionAction { act = MissionDo.Release, tag = tag };
        public static MissionAction SendAttack(string tag, string area) => new MissionAction { act = MissionDo.SendAttack, tag = tag, area = area };
        public static MissionAction Say(string speaker, string text, string livingSpeakerTag = null) =>
            new MissionAction { act = MissionDo.Say, speaker = speaker, text = text, tag = livingSpeakerTag };
        public static MissionAction Reveal(string area) => new MissionAction { act = MissionDo.Reveal, area = area };
        public static MissionAction Show(int goal) => new MissionAction { act = MissionDo.Show, goal = goal };
        public static MissionAction Done(int goal) => new MissionAction { act = MissionDo.Done, goal = goal };
        public static MissionAction Fail(int goal) => new MissionAction { act = MissionDo.Fail, goal = goal };
        public static MissionAction Give(int gold, int wood = 0, int stone = 0, int team = 0) => new MissionAction { act = MissionDo.Give, team = team, gold = gold, wood = wood, stone = stone };
        public static MissionAction Open(string id) => new MissionAction { act = MissionDo.Open, text = id };
        public static MissionAction Win() => new MissionAction { act = MissionDo.Win };
        public static MissionAction Lose() => new MissionAction { act = MissionDo.Lose };
    }

    // The mission block of a match. version 0 = not a mission. Written beside the state by MatchSaveStore, hashed only when present.
    [Serializable]
    public sealed class MatchMission
    {
        public int version, revision;
        public string id = "";
        public int[] fired = new int[0];   // by trigger: the tick it fired, -1 = not yet
        public int[] goals = new int[0];   // by goal: MissionGoalState
        public List<MissionUnit> tagged = new List<MissionUnit>(); // tagged, ordered and hero units; kept after death
        public List<string> opened = new List<string>();
        public List<int> said = new List<int>(); // dialogue lines and talk scenes in order: trigger * FirstMatchMissions.ActionStride + action
        public int sceneCursor, sceneLine, scenePage; // queue index plus one (zero in older saves), and first unread scene line
        public int dialogueRead, dialoguePage;           // first unread line in said, saved for the campaign HUD
        public int sceneOffset, dialogueOffset;         // first unread character within the current line
        public int[] props = new int[0];         // AI-537: by area: MissionPropState
        public List<string> lostEnemyBuildings = new List<string>();

        [NonSerialized] internal FirstMatchSimulation.MissionActors actors;
        [NonSerialized] Dictionary<int, MissionUnit> entries;

        internal MissionUnit Entry(int id)
        {
            if (entries == null)
            {
                entries = new Dictionary<int, MissionUnit>();
                foreach (var entry in tagged) entries.TryAdd(entry.id, entry);
            }
            return entries.TryGetValue(id, out var found) ? found : null;
        }

        internal void AddEntry(MissionUnit entry)
        {
            tagged.Add(entry);
            entries?.TryAdd(entry.id, entry);
        }
    }

    [Serializable]
    public sealed class MissionUnit
    {
        public int id, order, ax, ay, bx, by; // order: MissionOrder; a = where it was placed, b = the patrol end or attack target
        public bool hero;                     // a hero of the player
        public string tag;
        public string name, portrait;         // AI-537: a named person
        public int health;                    // AI-537: extra health in percent
    }

    // What the screen reads.
    public readonly struct MissionGoalView
    {
        public readonly string Text;
        public readonly bool Optional;
        public readonly MissionGoalState State;
        public readonly int TicksLeft; // 0 without a clock
        public MissionGoalView(string text, bool optional, MissionGoalState state, int ticksLeft) { Text = text; Optional = optional; State = state; TicksLeft = ticksLeft; }
    }

    public readonly struct MissionLine
    {
        public readonly string Speaker, Text;
        public readonly int Tick;
        public MissionLine(string speaker, string text, int tick) { Speaker = speaker; Text = text; Tick = tick; }
    }

    public static partial class FirstMatchMissions
    {
        public const int Version = 1, ActionStride = 64;
        public const string NoArmy = "mission_no_army", NoRequiredHero = "mission_no_hero";

        public static string DefeatExplanation(MatchState s) => s.outcomeReason switch
        {
            NoArmy => "No troops or workers remain, and you cannot recruit replacements.",
            NoRequiredHero => RequiredHeroName(s) + " has fallen and cannot be recruited again.",
            _ => ""
        };
        static string RequiredHeroName(MatchState state)
        {
            var mission = Of(state);
            var hero = mission == null ? null : Hero(mission);
            return hero?.Kind == FirstMatchRaces.AldrenTheWarden ? "The Warden" : hero?.Kind ?? "The hero";
        }

        // det-ok: Human chapter order for existing fixtures and headless tools.
        public static readonly MissionDef[] All = new List<MissionDef>(FirstMatchCampaigns.Human.Missions).ToArray();
        // det-ok: Editor fixtures install their test missions here before use; the game leaves it null. A fixed lookup by id.
        public static Func<string, MissionDef> Extra;

        // det-ok: the prop keys a mission may name. Read only.
        public static readonly string[] Props = { "chest", "cart", "shrine", "cage", "bell" };

        // AI-537: the extra health of a named unit; 0 outside missions.
        public static int ExtraHp(MatchState s, MatchUnit u)
        {
            var p = Person(s, u.id);
            return p == null ? 0 : FirstMatchRaces.SpawnHp(u.kind) * p.health / 100;
        }

        // The mission's note on a named or healthier unit, else null.
        public static MissionUnit Person(MatchState s, int id)
        {
            if (!Is(s)) return null;
            foreach (var e in s.mission.tagged)
                if (e.id == id && (e.health != 0 || !string.IsNullOrEmpty(e.name) || !string.IsNullOrEmpty(e.portrait))) return e;
            return null;
        }

        // The lines of the talk scene at `index` of the dialogue queue, or null for a single line.
        public static MissionSpoken[] SceneAt(MatchState s, int index)
        {
            var a = SaidAt(s, index);
            return a.act == MissionDo.Talk ? a.lines : null;
        }

        public static bool SceneKeepsCamera(MatchState s, int index) => SaidAt(s, index).keepCamera;

        static MissionAction SaidAt(MatchState s, int index)
        {
            int at = s.mission.said[index];
            return Of(s).triggers[at / ActionStride].actions[at % ActionStride];
        }

        static int Rank(string difficulty) => difficulty == MatchSetup.Hard ? 2 : difficulty == MatchSetup.Normal ? 1 : 0;
        // Whether something with this lowest difficulty is there in this match.
        public static bool There(MatchState s, string from) => Rank(s.seats?.difficulty ?? MatchSetup.Normal) >= Rank(from);

        public static MissionDef Get(string id)
        {
            var chapter = FirstMatchCampaigns.FindChapter(id, out _);
            if (chapter != null) return chapter.Definition;
            return Extra?.Invoke(id);
        }

        public static bool Is(MatchState s) => s?.mission != null && s.mission.version != 0;
        public static MissionDef Of(MatchState s) => Is(s) ? Get(s.mission.id) : null;

        internal static MissionEnemy Enemy(MatchState s)
        {
            var d = Of(s);
            return s.seats?.difficulty == MatchSetup.Easy ? d?.enemyEasy :
                s.seats?.difficulty == MatchSetup.Hard ? d?.enemyHard : d?.enemyNormal;
        }

        internal static MissionUnit EnemyOrder(MatchState s, MatchUnit u)
        {
            if (u.team != FirstMatchRaces.ComputerTeam || !Is(s) || !FirstMatchRaces.Of(u.kind).IsUnit) return null;
            var entry = s.mission.Entry(u.id);
            return entry != null && entry.order != (int)MissionOrder.Free ? entry : null;
        }

        internal static bool ScriptedEnemy(MatchState s, MatchUnit u) => EnemyOrder(s, u) != null;
        internal static bool HeldEnemy(MatchState s, MatchUnit u) => EnemyOrder(s, u)?.order == (int)MissionOrder.Hold;

        // False for a loaded block whose mission is gone or has changed: restart the mission instead of resuming.
        public static bool Fits(MatchMission m)
        {
            if (m == null || m.version == 0) return true;
            var d = m.version == Version ? Get(m.id) : null;
            return d != null && d.revision == m.revision && m.fired != null && m.fired.Length == d.triggers.Length &&
                m.goals != null && m.goals.Length == d.goals.Length && m.tagged != null && m.opened != null && m.said != null;
        }

        // Shown goals only, in the mission's order.
        public static List<MissionGoalView> Goals(MatchState s)
        {
            var list = new List<MissionGoalView>(); var d = Of(s);
            if (d == null) return list;
            for (int i = 0; i < d.goals.Length; i++)
            {
                var g = d.goals[i]; var state = (MissionGoalState)s.mission.goals[i];
                if (state == MissionGoalState.Hidden) continue;
                int left = 0;
                if (g.clock >= 0 && state == MissionGoalState.Active)
                {
                    var t = d.triggers[g.clock];
                    int from = t.after < 0 ? 0 : s.mission.fired[t.after] < 0 ? s.tick : s.mission.fired[t.after];
                    left = Math.Max(0, from + t.when.count - s.tick);
                }
                string text = g.text;
                if (g.missing != null && state == MissionGoalState.Active)
                {
                    int missing = UnitsOutside(s, d, g.missing);
                    if (missing >= 0) text += $" ({missing} missing)";
                }
                list.Add(new MissionGoalView(text, g.optional, state, left));
            }
            return list;
        }

        // Unregistered groups return -1. Dead units are ignored, and embarked units are not standing in the area.
        internal static int UnitsOutside(MatchState s, MissionDef d, MissionCondition condition)
        {
            var area = d.Area(condition.area);
            int missing = 0;
            foreach (string tag in condition.tags)
            {
                bool registered = false;
                foreach (var entry in s.mission.tagged)
                {
                    if (entry.tag != tag) continue;
                    registered = true;
                    var unit = FirstMatchSimulation.Find(s, entry.id);
                    if (unit != null)
                    {
                        if (unit.hp > 0 && !area.Contains(unit.x, unit.y)) missing++;
                    }
                    else if (s.ferry?.cargo?.Exists(u => u.id == entry.id && u.hp > 0) == true) missing++;
                }
                if (!registered) return -1;
            }
            return missing;
        }

        // The first active main goal, else the first active optional one, else "".
        public static string CurrentGoal(MatchState s)
        {
            string optional = "";
            foreach (var g in Goals(s))
            {
                if (g.State != MissionGoalState.Active) continue;
                if (!g.Optional) return g.Text;
                if (optional == "") optional = g.Text;
            }
            return optional;
        }

        // The dialogue queue only grows: the screen keeps its own read index.
        public static int LineCount(MatchState s) => Is(s) ? s.mission.said.Count : 0;

        public static MissionLine Line(MatchState s, int index)
        {
            int at = s.mission.said[index], trigger = at / ActionStride;
            var a = Of(s).triggers[trigger].actions[at % ActionStride];
            return new MissionLine(a.speaker, a.text, s.mission.fired[trigger]);
        }

        // "" while the mission runs, else "Victory" or "Defeat".
        public static string Result(MatchState s) => Is(s) ? s.outcome : "";

        // Whether `id` of one of the mission's lists (buildings, units, research, skills) is available. True outside missions.
        public static bool Allows(MatchState s, Func<MissionDef, string[]> list, string id)
        {
            var d = Of(s); var allowed = d == null ? null : list(d);
            return allowed == null || Array.IndexOf(allowed, id) >= 0 || s.mission.opened.Contains(id);
        }

        // The XP at which a player's hero stops in this match.
        public static int XpCap(MatchState s, int team, int slot)
        {
            var d = team == FirstMatchRaces.PlayerTeam ? Of(s) : null;
            return d == null || d.heroLimit[slot] <= 0 ? FirstMatchHeroes.MaxXp : FirstMatchHeroes.XpFor(d.heroLimit[slot]);
        }

        static bool Tagged(MissionDef d, string tag)
        {
            foreach (var p in d.place) if (p.tag == tag) return true;
            foreach (var t in d.triggers)
                foreach (var a in t.actions)
                    if (a.act == MissionDo.Spawn && a.tag == tag) return true;
            return false;
        }

        static bool ValidAllReach(MissionDef d, MissionCondition c) =>
            c.when == MissionWhen.AllReach && d.Area(c.area) != null && c.tags != null && c.tags.Length > 0 &&
            !Array.Exists(c.tags, tag => string.IsNullOrEmpty(tag) || !Tagged(d, tag));

        // "" or the first authoring mistake (cells on open ground are the map tool's job).
        public static string Check(MissionDef d)
        {
            foreach (var enemy in new[] { d.enemyEasy, d.enemyNormal, d.enemyHard })
            {
                if (enemy == null) continue;
                if (enemy.firstWaveTick < -1 || enemy.waveSize < 0 || enemy.waveIntervalTicks < 0) return "bad enemy wave settings";
                if (enemy.buildings != null)
                    foreach (var k in enemy.buildings) if (!FirstMatchRaces.Of(k).IsStructure) return "unknown enemy building " + k;
                if (enemy.units != null)
                    foreach (var k in enemy.units) if (!FirstMatchRaces.Of(k).IsUnit) return "unknown enemy unit " + k;
            }
            foreach (var p in d.place)
            {
                if (FirstMatchRaces.RoleOf(p.kind) == null) return "unknown kind " + p.kind;
                if (NeedsArea(p.order) && d.Area(p.area) == null) return "order without an area: " + p.kind;
                if (p.from != null && !FirstMatchRaces.IsDifficulty(p.from)) return "unknown difficulty " + p.from;
                if (p.health < 0) return "negative health: " + p.kind;
            }
            if (d.heroMayReturn && !Array.Exists(d.place, p => p.team == FirstMatchRaces.PlayerTeam && FirstMatchRaces.IsHeadquarters(p.kind))) return "heroMayReturn without a headquarters";
            foreach (var a in d.areas)
                if (a.prop != null && Array.IndexOf(Props, a.prop) < 0) return "unknown prop " + a.prop;
            foreach (var g in d.goals)
            {
                if (g.missing != null && !ValidAllReach(d, g.missing)) return "invalid goal count: " + g.text;
                if (g.clock >= 0 && (g.clock >= d.triggers.Length || d.triggers[g.clock].when.when != MissionWhen.Time)) return "goal clock is not a Time trigger: " + g.text;
            }
            foreach (var list in new[] { d.skills, d.defaultKit })
                foreach (var key in list ?? new string[0])
                    if (!Array.Exists(FirstMatchKits.Table.Skills, k => k.Key == key)) return "unknown skill " + key;
            for (int i = 0; i < d.triggers.Length; i++)
            {
                var t = d.triggers[i]; string at = "trigger " + i + ": ";
                if (t.after >= d.triggers.Length || t.after == i) return at + "bad after";
                if (t.requires < -1 || t.requires >= d.triggers.Length || t.requires == i) return at + "bad second prerequisite";
                if (t.unless != null && Array.Exists(t.unless, u => u < 0 || u >= d.triggers.Length || u == i)) return at + "bad unless";
                if (t.actions.Length >= ActionStride) return at + "too many actions";
                if (t.when.when == MissionWhen.Reach && d.Area(t.when.area) == null) return at + "unknown area " + t.when.area;
                if (t.when.when == MissionWhen.AllReach && !ValidAllReach(d, t.when)) return at + "invalid AllReach";
                if (t.whileTrue?.when == MissionWhen.AllReach && !ValidAllReach(d, t.whileTrue)) return at + "invalid AllReach guard";
                bool over = false;
                foreach (var a in t.actions)
                {
                    if (over) return at + "nothing runs after Win or Lose";
                    over = a.act == MissionDo.Win || a.act == MissionDo.Lose;
                    if (a.act == MissionDo.Prop && d.Area(a.area)?.prop == null) return at + "area without a prop " + a.area;
                    if (a.act == MissionDo.Spawn && a.from != null && !FirstMatchRaces.IsDifficulty(a.from)) return at + "unknown difficulty " + a.from;
                    if (a.act == MissionDo.Talk)
                    {
                        if (a.lines == null || a.lines.Length == 0) return at + "empty talk";
                        foreach (var l in a.lines)
                        {
                            if (l.look != null && l.look != MissionScript.Hero && d.Area(l.look) == null && !Tagged(d, l.look)) return at + "nothing to look at: " + l.look;
                            if (l.lightProp != null && d.Area(l.lightProp)?.prop == null) return at + "area without a prop " + l.lightProp;
                        }
                    }
                    if ((a.act == MissionDo.Reveal || a.act == MissionDo.Heal) && d.Area(a.area) == null) return at + "unknown area " + a.area;
                    if (a.act == MissionDo.LevelUp && (a.goal < 2 || a.goal > 5)) return at + "bad level " + a.goal;
                    if ((a.act == MissionDo.Release || a.act == MissionDo.SendAttack) && string.IsNullOrEmpty(a.tag)) return at + "order without a tag";
                    if (a.act == MissionDo.SendAttack && d.Area(a.area) == null) return at + "unknown area " + a.area;
                    if ((a.act == MissionDo.Show || a.act == MissionDo.Done || a.act == MissionDo.Fail) && (a.goal < 0 || a.goal >= d.goals.Length)) return at + "unknown goal " + a.goal;
                    if (a.act != MissionDo.Spawn) continue;
                    if (NeedsArea(a.order) && d.Area(a.area) == null) return at + "order without an area";
                    if (a.order == MissionOrder.Land && (a.kinds.Length != 1 || FirstMatchRaces.RoleOf(a.kinds[0]) != Role.Transport || a.team != 0))
                        return at + "landing order needs a player Transport";
                    if (a.transport != null && (!Tagged(d, a.transport) || a.order != MissionOrder.Hold ||
                        Array.Exists(a.kinds, k => !FirstMatchRaces.Of(k).IsUnit || FirstMatchRaces.IsShip(k) || FirstMatchRaces.IsHeadquarters(k))))
                        return at + "invalid passengers or transport";
                    foreach (var k in a.kinds) if (FirstMatchRaces.RoleOf(k) == null) return at + "unknown kind " + k;
                }
            }
            return "";
        }

        static bool NeedsArea(MissionOrder order) => order == MissionOrder.Patrol || order == MissionOrder.Attack || order == MissionOrder.Land;
    }
}

using System;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-419: the goal and the direction. Presentation only, never serialized: the goal line fades after a few seconds or at the first order
    // and comes back for a new state object (a new match, or a match loaded from a save); the enemy headquarters bar lives while our units hit it.
    public sealed class FirstMatchGoal
    {
        public const float ShowSeconds = 7f, FadeSeconds = 1.2f;
        public const int HitLinger = 80; // ticks at 20 Hz: 4 s after the last hit
        public const string HowLine = "Goal: destroy the enemy headquarters.";
        MatchState owner; float age; int lastTick, lastHp = -1, hitUntil; bool hallSeen; bool? found;
        public int HallId { get; private set; }

        public enum PracticeStep { Gather, Build, Recruit, WarCry, Camp, Complete }

        // A lesson belongs to one local match. Sample the applied state at the end of each tick,
        // including milestones the player reaches before their instruction is shown.
        public sealed class Practice
        {
            public const int FootmenNeeded = 5;
            readonly MatchState state;
            readonly int startingGold, startingCry, campId;
            bool delivered, barracksReady, built, trained, cried, destroyed;

            public bool GatheringGold { get; private set; }
            public bool HasBarracks { get; private set; }
            public int FootmenCommitted { get; private set; }
            public bool Complete => Step == PracticeStep.Complete;
            public PracticeStep Step => !delivered ? PracticeStep.Gather : !built ? PracticeStep.Build :
                !trained ? PracticeStep.Recruit : !cried ? PracticeStep.WarCry : !destroyed ? PracticeStep.Camp : PracticeStep.Complete;

            public static bool Applies(MatchState s) => s?.settings?.map == FirstMatchMaps.Practice && !FirstMatchMissions.Is(s); // AI-525: a mission may play on the lesson map

            public Practice(MatchState s)
            {
                state = s;
                startingGold = s.stats.gathered[0];
                startingCry = CryExpiry;
                campId = EnemyHall(s).id;
            }

            int CryExpiry => state.heroes?.cry?[0] ?? 0;

            public MatchUnit VisibleCamp
            {
                get
                {
                    var camp = FirstMatchSimulation.Find(state, campId);
                    return camp != null && camp.hp > 0 && FirstMatchSimulation.TeamSees(state, 0, camp) ? camp : null;
                }
            }

            public void AfterTick(bool placing)
            {
                delivered |= state.stats.gathered[0] > startingGold;
                GatheringGold = false;
                int liveFootmen = 0, queuedFootmen = 0;
                foreach (var u in state.units)
                {
                    if (u.team != 0 || u.hp <= 0) continue;
                    if (u.kind == FirstMatchRaces.Footman) liveFootmen++;
                    if (FirstMatchSimulation.IsWorker(u) && u.order == "Gather" && u.resource == 0) GatheringGold = true;
                }

                HasBarracks = false;
                foreach (var b in state.buildings)
                {
                    if (b.team != 0 || b.hp <= 0 || b.kind != FirstMatchRaces.Barracks) continue;
                    HasBarracks = true;
                    if (b.order != "Ready") continue;
                    barracksReady = true;
                    for (int i = 0; i < b.queued; i++)
                        if (FirstMatchTroops.KindAt(state, b, i) == FirstMatchRaces.Footman) queuedFootmen++;
                }
                built |= barracksReady && !placing;
                FootmenCommitted = liveFootmen + queuedFootmen;
                trained |= liveFootmen >= FootmenNeeded;
                cried |= CryExpiry > startingCry;
                destroyed |= (FirstMatchSimulation.Find(state, campId)?.hp ?? 0) <= 0;
            }
        }

        void Adopt(MatchState s)
        {
            if (ReferenceEquals(owner, s) && s.tick >= lastTick) return;
            owner = s; age = 0; lastTick = s.tick; lastHp = -1; hitUntil = 0; hallSeen = false; found = null;
        }

        // The goal line and the arrow: 1 full, 0 gone.
        public float Alpha => Mathf.Clamp01((ShowSeconds - age) / FadeSeconds);

        public void Ordered(MatchState s) { if (s == null) return; Adopt(s); age = Mathf.Max(age, ShowSeconds - FadeSeconds); }

        // Once a frame. counting: the match is on screen and running (the clock of the fade stands still under a menu or a pause).
        public void Frame(MatchState s, float dt, bool counting)
        {
            Adopt(s); lastTick = s.tick;
            if (counting) age += Mathf.Clamp(dt, 0f, .1f);
            bool now = EnemyFound(s);
            if (found == false && now) age = 0; // AI-431: the base is found: the goal line and its arrow come once more
            found = now;
            var hall = EnemyHall(s);
            // Fog: hit points are read only while this seat sees the headquarters; a loss that happened out of sight is never a hit.
            hallSeen = hall != null && FirstMatchSimulation.TeamSees(s, FirstMatchRaces.PlayerTeam, hall);
            if (!hallSeen) { lastHp = -1; return; }
            if (lastHp > 0 && hall.hp < lastHp) hitUntil = s.tick + HitLinger;
            lastHp = hall.hp; HallId = hall.id;
        }

        public bool Hitting(MatchState s) => ReferenceEquals(owner, s) && hallSeen && s.tick < hitUntil;

        public static MatchUnit EnemyHall(MatchState s) => s.units.Find(u => u.team != FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));

        public static string EnemyHallName(MatchState s)
        {
            string theirs = FirstMatchRaces.RaceOf(s, FirstMatchRaces.ComputerTeam), mine = FirstMatchRaces.RaceOf(s, FirstMatchRaces.PlayerTeam);
            return (theirs == mine ? "enemy " : "") + FirstMatchRaces.Kind(theirs, Role.Headquarters);
        }
        public static string Line(MatchState s) => "Destroy the " + EnemyHallName(s);
        public static string FindLine(MatchState s) => "Find and destroy the " + EnemyHallName(s);

        // AI-431: this seat has explored the enemy headquarters' cell (kept in the save and, online, in the seat's own grid). A session does not
        // list a headquarters out of sight, so the map start stands in for it.
        public static bool EnemyFound(MatchState s)
        {
            var hall = EnemyHall(s); int x, y;
            if (hall != null) { x = hall.x; y = hall.y; }
            else if (!EnemyStart(s, FirstMatchTerrain.Of(s)?.Map.Width ?? FirstMatchVisibility.Width, out x, out y)) return false;
            return FirstMatchTerrain.Fog(s, x, y) > 0;
        }

        // AI-376, AI-431: where the minimaps mark the enemy headquarters and the arrow points once it is found: the map start farther from the own one.
        public static bool EnemyStart(MatchState s, int width, out int x, out int y)
        {
            // AI-525: a mission has no map start to guess from; only a real enemy headquarters is marked
            if (FirstMatchMissions.Is(s)) { var hall = EnemyHall(s); x = hall?.x ?? 0; y = hall?.y ?? 0; return hall != null; }
            var t = FirstMatchTerrain.Of(s);
            var own = s.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));
            x = y = 0;
            if (t == null) { if (own == null) return false; x = width - 1 - own.x; y = own.y; return true; } // First Land: mirrored across the map
            var m = t.Map;
            int ox = own != null ? own.x : m.HumanX, oy = own != null ? own.y : m.HumanY;
            bool humanOwn = (m.HumanX - ox) * (m.HumanX - ox) + (m.HumanY - oy) * (m.HumanY - oy) <= (m.OrcX - ox) * (m.OrcX - ox) + (m.OrcY - oy) * (m.OrcY - oy);
            x = humanOwn ? m.OrcX : m.HumanX; y = humanOwn ? m.OrcY : m.HumanY; return true;
        }

        // The slot under the top bar for the goal line or the headquarters bar: beside the big minimap, and below the opponent line of an online match.
        public static float SlotTop(HudLayout h, bool online) => h.Top.yMax + 2 + (online ? FirstMatchHud.FontUnits(h.CssScale) * 1.35f + 6 : 0);
        public const float BesideMin = 200f;
        public static Rect Slot(HudLayout h, bool minimapShown, bool online, float height, float under = 0f)
        {
            float y = Mathf.Max(SlotTop(h, online), under);
            float left = h.InsetL + FirstMatchHud.Margin, right = minimapShown && h.MiniBig.width > 0 ? h.MiniBig.x - FirstMatchHud.Gap : h.Width - h.InsetR - FirstMatchHud.Margin;
            if (right - left < BesideMin) { right = h.Width - h.InsetR - FirstMatchHud.Margin; y = Mathf.Max(y, h.MiniBig.yMax + 2); } // AI-427: under the widened minimap
            float w = Mathf.Min(260f, right - left);
            return new Rect(left + (right - left - w) * .5f, y, w, height);
        }

        // The goal arrow: the same band as the attack alert, but below the goal line and smaller. False when the point is inside it.
        public static bool Arrow(Vector2 point, HudLayout h, bool minimapShown, Rect line, out Rect rect, out float angle)
        {
            var below = h; below.Top = Rect.MinMaxRect(h.Top.xMin, h.Top.yMin, h.Top.xMax, line.yMax);
            if (!FirstMatchCombatHud.PlaceEdgeArrow(point, below, minimapShown, out rect, out angle)) return false;
            float size = h.ControlH * .8f; rect = new Rect(rect.center.x - size / 2, rect.center.y - size / 2, size, size);
            return true;
        }

        // Two pale chevrons with a dark rim: no disc and no red, so it is not the attack arrow. angle in degrees, GUI space.
        public static readonly Color32 ChevronFill = new Color32(236, 244, 255, 255);
        public static Color32[] ChevronPixels(float angle)
        {
            float a = FirstMatchCombatHud.ArrowStep(angle) * 2f * Mathf.PI / FirstMatchCombatHud.ArrowSteps, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return FirstMatchCombatHud.Raster(FirstMatchCombatHud.ArrowTextureSize, (dx, dy) =>
            {
                float x = dx * c + dy * s, y = -dx * s + dy * c;
                if (InChevron(x, y)) return ChevronFill;
                const float o = .045f;
                return InChevron(x - o, y) || InChevron(x + o, y) || InChevron(x, y - o) || InChevron(x, y + o) ? new Color32(16, 26, 44, 255) : new Color32(16, 26, 44, 0);
            });
        }
        static bool InChevron(float x, float y)
        {
            if (Mathf.Abs(y) > .3f) return false;
            float k = x + Mathf.Abs(y) * .8f; // constant along one arm of a ">"
            return k >= -.1f && k <= .04f || k >= .22f && k <= .36f;
        }

        // The attack mark of the minimaps: a hollow ring, so its shape differs from the enemy headquarters' square.
        public const int MarkTextureSize = 32;
        public static Color32[] MarkPixels() => FirstMatchCombatHud.Raster(MarkTextureSize, (dx, dy) =>
        {
            float r = 2f * Mathf.Sqrt(dx * dx + dy * dy);
            if (r > 1f || r < .4f) return new Color32(30, 14, 6, 0);
            return r > .86f || r < .52f ? new Color32(30, 14, 6, 255) : new Color32(255, 222, 40, 255);
        });
    }

    // AI-419: every player order goes through the sink, so this is where "the first order" is seen.
    public sealed class FirstMatchOrderWatch : IMatchCommandSink
    {
        public readonly IMatchCommandSink Inner; readonly Action ordered;
        public FirstMatchOrderWatch(IMatchCommandSink inner, Action ordered) { Inner = inner; this.ordered = ordered; }
        public int LocalSeat => Inner.LocalSeat;
        public int Pending => Inner.Pending;
        public void Submit(MatchOrder order, Action<string, string> done = null) { ordered(); Inner.Submit(order, done); }
        public void SubmitBatch(MatchOrder[] orders, Action<OrderResult[]> done = null) { ordered(); Inner.SubmitBatch(orders, done); }
    }
}

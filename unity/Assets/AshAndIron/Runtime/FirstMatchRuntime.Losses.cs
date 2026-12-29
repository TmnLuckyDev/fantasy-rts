using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-514: says once that the own hero fell and how to get it back. Presentation only: it compares what the match shows from frame
    // to frame, so a match that is loaded or joined without its hero has nothing to report.
    public sealed class HeroLossWatch
    {
        public const int ConfirmTicks = 10; // an online frame is predicted: a death has to stay for half a second
        MatchState match;
        int hero, goneAt = -1;
        string kind = "";
        readonly HashSet<int> silent = new HashSet<int>();

        public void Reset() { match = null; hero = 0; goneAt = -1; silent.Clear(); }
        // Units the player dismisses do not fall.
        public void Silence(IEnumerable<int> ids) { foreach (var id in ids) silent.Add(id); }

        // The message of a death seen since the last call, else "".
        public string Observe(MatchState s)
        {
            if (s != match) { Reset(); match = s; }
            if (s == null || s.tick <= 0 || s.outcome.Length > 0) return "";
            var alive = OwnHero(s);
            if (alive != null) { hero = alive.id; kind = alive.kind; goneAt = -1; return ""; }
            if (hero == 0) return "";
            if (goneAt < 0 || s.tick < goneAt) goneAt = s.tick;
            if (s.tick - goneAt < ConfirmTicks) return "";
            bool dismissed = silent.Contains(hero); hero = 0; goneAt = -1;
            return dismissed ? "" : Message(s, kind);
        }

        // On the land or aboard a Transport.
        static MatchUnit OwnHero(MatchState s)
        {
            foreach (var u in s.units) if (u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchRaces.IsHero(u.kind)) return u;
            if (s.ferry?.cargo != null) foreach (var u in s.ferry.cargo) if (u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchRaces.IsHero(u.kind)) return u;
            return null;
        }

        // FirstMatchTroops.Train's own conditions: the headquarters recruits it, at Hall level 3, for its gold and wood.
        public static string Message(MatchState s, string kind)
        {
            int space = kind.IndexOf(' '); var name = space > 0 ? kind.Substring(0, space) : kind;
            var hall = FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s, FirstMatchRaces.PlayerTeam), Role.Headquarters);
            // AI-525: a mission without a headquarters has nothing to recruit at
            if (FirstMatchMissions.Is(s) && !s.units.Exists(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u))) return name + " has fallen.";
            var cost = FirstMatchTroops.GoldCost(kind) + " gold, " + FirstMatchTroops.UnitWood(kind) + " wood.";
            return name + " has fallen. " + (!FirstMatchMissions.HeroReturns(s, FirstMatchRaces.PlayerTeam, kind) && FirstMatchProgression.HallLevel(s, FirstMatchRaces.PlayerTeam) < FirstMatchProgression.MaxHallLevel
                ? "Recruiting again needs " + hall + " level " + FirstMatchProgression.MaxHallLevel + " and " + cost
                : "Recruit again at the " + hall + " for " + cost);
        }
    }

    public sealed partial class FirstMatchRuntime
    {
        const float HeroLossSeconds = 6f, VanishedSeconds = .5f;
        readonly HeroLossWatch heroLoss = new HeroLossWatch();
        readonly Rect[] skillShown = new Rect[FirstMatchKits.Slots], skillGone = new Rect[FirstMatchKits.Slots];
        int skillShownCount, skillGoneCount;
        float skillGoneUntil;

        // Once a frame, after the match moved and the card was rebuilt.
        void LossFrame()
        {
            if (Rejoining) heroLoss.Reset(); // what happened while away is old news
            else
            {
                var fallen = heroLoss.Observe(state);
                if (fallen.Length > 0) { toast.Ask(fallen, Time.unscaledTime + HeroLossSeconds); Debug.Log("AI514_HERO_FALLEN tick=" + state.tick + " text=" + fallen); }
            }
            WatchSkillButtons(Time.unscaledTime);
        }

        // Where the skill buttons stand; when some of them go, their places stay dead for half a second.
        void WatchSkillButtons(float now)
        {
            int n = ReadSkills(); var h = n > 0 ? Hud() : default;
            if (n < skillShownCount)
            {
                System.Array.Copy(skillShown, skillGone, skillShownCount);
                skillGoneCount = skillShownCount; skillGoneUntil = now + VanishedSeconds;
            }
            for (int i = 0; i < n; i++) skillShown[i] = h.ToPixels(SkillRect(h, i, n));
            skillShownCount = n;
        }

        // A tap on such a place was meant for the button: it gives no order.
        bool VanishedSkillHit(Vector2 pixel, float now)
        {
            if (now >= skillGoneUntil) return false;
            for (int i = 0; i < skillGoneCount; i++) if (skillGone[i].Contains(pixel)) return true;
            return false;
        }

        // AI-514: the first words of a rematch that put the player in the other colour.
        int roomColour = -1;
        static readonly string[] ColourWords = { "blue", "red", "purple", "gold", "green", "teal" };
        public static string ColourText(int before, int now, int round) =>
            round > 0 && before >= 0 && before != now && now >= 0 && now < ColourWords.Length ? "You are " + ColourWords[now] + " this time. " : "";

        string ColourNews()
        {
            if (!(roomMatch && state != null && session is AshAndIron.Game.View.IRematchSession rematch)) return "";
            FirstMatchSeatColour.Observe(state);
            int now = FirstMatchSeatColour.Of(FirstMatchRaces.PlayerTeam), before = roomColour;
            roomColour = now;
            return ColourText(before, now, rematch.RoundNumber);
        }
    }
}

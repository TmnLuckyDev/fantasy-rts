using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-527: one quiet line when a mission opens something. The panels read the rule themselves and need nothing here.
    public sealed partial class FirstMatchRuntime
    {
        MatchMission openedOf; int openedSeen;

        void MissionOpenedNotice()
        {
            var mission = state.mission;
            if (mission == null || mission.version == 0) { openedOf = null; return; }
            if (mission != openedOf) { openedOf = mission; openedSeen = mission.opened.Count; return; } // a start or a load is not news
            if (mission.opened.Count == openedSeen) return;
            var text = FirstMatchMissions.OpenedNotice(state, openedSeen); openedSeen = mission.opened.Count;
            notice = text; toast.Show(text, Time.unscaledTime);
        }
    }
}

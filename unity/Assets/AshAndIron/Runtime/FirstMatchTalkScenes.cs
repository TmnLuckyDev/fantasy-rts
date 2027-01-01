using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-537: which line of which talk scene is up. Presentation only: its saved cursor is outside the simulation hash, so the hash
    // is the same whether a talk is watched or skipped. The match stands still while a scene is due.
    public sealed class FirstMatchTalkScenes
    {
        public static readonly FirstMatchTalkScenes Shared = new FirstMatchTalkScenes();
        public const float ResultHold = .45f; // the end page waits this long after the last line, so the tap that ended the talk presses nothing on it

        MatchState match;
        int next;
        float heldUntil;
        public int Line { get; private set; }

        // Older saves have no cursor. Recover any talk queued on their saved tick.
        public void Follow(MatchState s)
        {
            if (ReferenceEquals(match, s)) return;
            match = s; Line = 0; heldUntil = 0;
            int count = FirstMatchMissions.LineCount(s);
            if (s.mission.sceneCursor > 0)
            {
                next = s.mission.sceneCursor - 1;
                Line = s.mission.sceneLine;
                return;
            }
            next = count;
            for (int i = count - 1; i >= 0 && FirstMatchMissions.Line(s, i).Tick == s.tick; i--)
                if (FirstMatchMissions.SceneAt(s, i) != null) next = i;
        }

        public bool Pending(MatchState s)
        {
            if (!FirstMatchMissions.Is(s) || FirstMatchMissions.Of(s) == null) return false;
            Follow(s);
            int count = FirstMatchMissions.LineCount(s);
            while (next < count && FirstMatchMissions.SceneAt(s, next) == null) next++;
            if (next >= count) return false;
            Remember();
            return true;
        }

        public MissionSpoken Current => FirstMatchMissions.SceneAt(match, next)[Line];
        public string CurrentLook
        {
            get
            {
                var lines = FirstMatchMissions.SceneAt(match, next);
                for (int i = Line; i >= 0; i--)
                    if (!string.IsNullOrEmpty(lines[i].look)) return lines[i].look;
                return null;
            }
        }

        public bool KeepsCamera => FirstMatchMissions.SceneKeepsCamera(match, next);

        // A prop action is saved when the talk is queued. Hold its old look until the line revealing it.
        public bool BeforePropLight(MatchState s, string area)
        {
            if (!Pending(s)) return false;
            var lines = FirstMatchMissions.SceneAt(s, next);
            for (int i = Line + 1; i < lines.Length; i++)
                if (lines[i].lightProp == area) return true;
            return false;
        }

        public int Key => next * 64 + Line; // changes with every line

        public void Advance(float now)
        {
            match.mission.scenePage = match.mission.sceneOffset = 0;
            if (++Line >= FirstMatchMissions.SceneAt(match, next).Length) { Line = 0; next++; }
            if (!Pending(match)) heldUntil = now + ResultHold;
            Remember();
        }

        // Ends the whole talk, every scene that waits.
        public void Skip(float now)
        {
            match.mission.scenePage = match.mission.sceneOffset = 0;
            next = FirstMatchMissions.LineCount(match); Line = 0; heldUntil = now + ResultHold;
            Remember();
        }

        void Remember()
        {
            match.mission.sceneCursor = next + 1;
            match.mission.sceneLine = Line;
        }

        // The end page waits for the closing talk.
        public bool Holds(MatchState s, float now) => Pending(s) || ReferenceEquals(s, match) && now < heldUntil;
    }
}

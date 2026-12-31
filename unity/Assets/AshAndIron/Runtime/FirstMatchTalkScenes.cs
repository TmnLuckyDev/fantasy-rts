using AshAndIron.Game.Rules;

namespace AshAndIron.Game
{
    // AI-537: which line of which talk scene is up. Presentation only: it reads the match and writes nothing, so the state hash
    // is the same whether a talk is watched or skipped. The match stands still while a scene is due.
    public sealed class FirstMatchTalkScenes
    {
        public static readonly FirstMatchTalkScenes Shared = new FirstMatchTalkScenes();
        public const float ResultHold = .45f; // the end page waits this long after the last line, so the tap that ended the talk presses nothing on it

        MatchState match;
        int next;
        float heldUntil;
        public int Line { get; private set; }

        // A match seen for the first time. One that was saved during a talk (nothing has moved since it began) starts that talk
        // over; anything older is past.
        public void Follow(MatchState s)
        {
            if (ReferenceEquals(match, s)) return;
            match = s; Line = 0; heldUntil = 0;
            int count = FirstMatchMissions.LineCount(s); next = count;
            for (int i = count - 1; i >= 0 && FirstMatchMissions.Line(s, i).Tick == s.tick; i--)
                if (FirstMatchMissions.SceneAt(s, i) != null) next = i;
        }

        public bool Pending(MatchState s)
        {
            if (!FirstMatchMissions.Is(s) || FirstMatchMissions.Of(s) == null) return false;
            Follow(s);
            int count = FirstMatchMissions.LineCount(s);
            while (next < count && FirstMatchMissions.SceneAt(s, next) == null) next++;
            return next < count;
        }

        public MissionSpoken Current => FirstMatchMissions.SceneAt(match, next)[Line];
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
            if (++Line >= FirstMatchMissions.SceneAt(match, next).Length) { Line = 0; next++; }
            if (!Pending(match)) heldUntil = now + ResultHold;
        }

        // Ends the whole talk, every scene that waits.
        public void Skip(float now) { next = FirstMatchMissions.LineCount(match); Line = 0; heldUntil = now + ResultHold; }

        // The end page waits for the closing talk.
        public bool Holds(MatchState s, float now) => Pending(s) || ReferenceEquals(s, match) && now < heldUntil;
    }
}

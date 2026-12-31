using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
#if !MISSION_FIXTURE
    public struct DialogueLayout
    {
        public Rect Panel, Picture, Name, Text, Hint, Menu, Skip;
    }

    public static class FirstMatchDialogueLayout
    {
        public static float SceneTop(HudLayout h) => h.InsetT + 60 * h.UnitsPerCss;
        public static float SceneFace(HudLayout h) => (h.Width < 340 * h.UnitsPerCss ? 64 : 76) * h.UnitsPerCss;

        public static DialogueLayout Scene(HudLayout h, float line, float twoLines)
        {
            float u = h.UnitsPerCss, left = h.InsetL + 8 * u, right = h.Width - h.InsetR - 8 * u;
            float face = SceneFace(h), width = Mathf.Min(right - left, 560 * u);
            float x = left + (right - left - width) * .5f, textX = x + face + 10 * u;
            float textWidth = x + width - textX;
            float body = Mathf.Max(face, line + twoLines + 6 * u);
            float barHeight = body + 44 * u + h.InsetB;
            float top = h.Height - barHeight, y = top + 14 * u;
            return new DialogueLayout
            {
                Panel = new Rect(0, top, h.Width, barHeight),
                Picture = new Rect(x, y, face, face),
                Name = new Rect(textX, y, textWidth, line),
                Text = new Rect(textX, y + line + 2 * u, textWidth, twoLines),
                Hint = new Rect(textX, y + body + 2 * u, textWidth, 22 * u),
                Menu = new Rect(left, h.InsetT + 6 * u, 84 * u, 48 * u),
                Skip = new Rect(right - 96 * u, h.InsetT + 6 * u, 96 * u, 48 * u)
            };
        }

        public static DialogueLayout Talk(HudLayout h, float line, float twoLines, Rect message, float mapBottom, float goalBottom)
        {
            float u = h.UnitsPerCss, pad = 6 * u, face = 44 * u;
            float left = h.InsetL + FirstMatchHud.Margin, inner = h.Width - h.InsetL - h.InsetR - 2 * FirstMatchHud.Margin;
            float width = Mathf.Min(inner, 440 * u), x = left + (inner - width) * .5f;
            float height = Mathf.Max(face, line + twoLines) + 2 * pad;
            float clearTop = Mathf.Max(h.Top.yMax, Mathf.Max(mapBottom, goalBottom));
            float y = Mathf.Max(clearTop, message.yMax) + 4 * u;
            if (y + height > h.Deselect.y && clearTop + height + 8 * u <= message.y) y = clearTop + 4 * u;
            if (y + height > h.Deselect.y) return default; // wait until the land has room
            float textX = x + 2 * pad + face, textWidth = x + width - textX - pad, top = y + (height - line - twoLines) * .5f;
            return new DialogueLayout
            {
                Panel = new Rect(x, y, width, height),
                Picture = new Rect(x + pad, y + (height - face) * .5f, face, face),
                Name = new Rect(textX, top, textWidth, line),
                Text = new Rect(textX, top + line, textWidth, twoLines)
            };
        }
    }

    // AI-537: which line of which talk scene is up. Presentation only: its saved cursor is outside the simulation hash, so the hash
    // is the same whether a talk is watched or skipped. The match stands still while a scene is due.
#endif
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
            match.mission.scenePage = 0;
            if (++Line >= FirstMatchMissions.SceneAt(match, next).Length) { Line = 0; next++; }
            if (!Pending(match)) heldUntil = now + ResultHold;
            Remember();
        }

        // Ends the whole talk, every scene that waits.
        public void Skip(float now)
        {
            match.mission.scenePage = 0;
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

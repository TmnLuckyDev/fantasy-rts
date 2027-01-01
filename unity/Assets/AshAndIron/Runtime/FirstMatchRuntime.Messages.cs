using UnityEngine;

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchRuntime
    {
        bool goalWaits;
        Rect messageShown;

        public enum GameplayMessage { None, Refusal, Attack, News, Answer, Talk, Notice }

        public static GameplayMessage PickGameplayMessage(bool refusal, bool attack, bool news, bool answer, bool talk, bool notice)
        {
            if (refusal) return GameplayMessage.Refusal;
            if (attack) return GameplayMessage.Attack;
            if (news) return GameplayMessage.News;
            if (answer) return GameplayMessage.Answer;
            if (talk) return GameplayMessage.Talk;
            return notice ? GameplayMessage.Notice : GameplayMessage.None;
        }

        Rect MessageRect(HudLayout h, float height) => FirstMatchDialogueLayout.MessageRow(h);

        GameplayMessage MessageKind(HudLayout h)
        {
            bool mission = MissionHudUp && missionSeen == state;
            bool answering = ToastShown(h);
            return PickGameplayMessage(answering && (toast.Bad || buyPending.Length > 0), OffScreenAlert().HasValue,
                mission && watch.News.Count > 0, answering, mission && !goalsOpen && talk.Up,
                BottomLine(h).Length > 0 || !IsPractice && HeaderText(h).Length > 0);
        }

        bool MessageUp(HudLayout h) => MessageKind(h) != GameplayMessage.None;

        void DrawGameplayMessage(HudLayout h, GameplayMessage kind)
        {
            messageShown = kind == GameplayMessage.None ? Rect.zero : MessageRect(h, 0f);
            if (kind != GameplayMessage.Talk) talkRect = Rect.zero;
            if (kind != GameplayMessage.Attack) attackWords = Rect.zero;
            switch (kind)
            {
                case GameplayMessage.Refusal:
                case GameplayMessage.Answer: DrawToast(h); break;
                case GameplayMessage.Attack: DrawAttackAlert(h); break;
                case GameplayMessage.News: MissionStyles(h); DrawMissionNews(h); break;
                case GameplayMessage.Talk: MissionStyles(h); DrawTalk(h); break;
                case GameplayMessage.Notice:
                    var banner = BottomLine(h);
                    if (banner.Length > 0) DrawToast(h, banner, bannerStyle);
                    else DrawMessage(h, HeaderText(h));
                    break;
            }
        }

        void FitMessage(Rect rect, string words, GUIStyle style, HudLayout h, bool button, System.Action action = null)
        {
            int font = style.fontSize;
            int minimum = Mathf.CeilToInt(11 * h.UnitsPerCss);
            var content = new GUIContent(words);
            while (style.fontSize > minimum && style.CalcHeight(content, rect.width) > rect.height) style.fontSize--;
            if (button)
            {
                if (Btn(rect, words, style)) action?.Invoke();
            }
            else GUI.Box(rect, words, style);
            style.fontSize = font;
        }
    }
}

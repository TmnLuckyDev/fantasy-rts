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

        // AI-591 (user, 1 January 2027): only what the characters say may cover gold, wood, stone and population. Every other message is a thin
        // line under them, beside the small map. Without resources in the bar, or while something else lies under it, the bar itself is the place.
        bool BarHoldsResources => !InMission || Have().Economy || Have().Hall;
        bool MessageInBar(HudLayout h) => !BarHoldsResources || menuOpen || EconomyShown || sheet != SheetKind.None && UnderBar(h, 0f).Overlaps(FirstMatchSheet.Compute(h, sheet).Panel);

        Rect UnderBar(HudLayout h, float height)
        {
            float under = lowChip.width > 0 ? lowChip.yMax + 2 : 0;
            if (IsPractice) under = Mathf.Max(under, PracticeLine(h).yMax + 2); // the lesson line keeps its place
            return FirstMatchGoal.Slot(h, BigMinimapShown(h), OnlineMatch, Mathf.Max(FirstMatchHud.FontUnits(h.CssScale) * 1.35f + 8, height), under);
        }

        Rect MessageRect(HudLayout h, float height) => MessageInBar(h) ? FirstMatchDialogueLayout.MessageRow(h) : UnderBar(h, height);

        // The browser draws letters a little wider than CalcHeight measures them under the scaled GUI, so words that just fit two lines were drawn on
        // three and clipped. Measure with a little less room than the words get.
        static float Snug(float width) => width * .96f;

        // As high as the words need: two lines where smaller letters make that possible.
        Rect MessageRectFor(HudLayout h, string words, GUIStyle style)
        {
            if (MessageInBar(h)) return MessageRect(h, 0f);
            int font = style.fontSize, minimum = Mathf.CeilToInt(12 * h.UnitsPerCss);
            float width = UnderBar(h, 0f).width;
            var content = new GUIContent(words);
            while (style.fontSize > minimum && style.CalcHeight(content, Snug(width)) > style.fontSize * 2.5f + style.padding.vertical) style.fontSize--;
            float high = style.CalcHeight(content, Snug(width)) + 2 * h.UnitsPerCss;
            style.fontSize = font;
            return UnderBar(h, high);
        }

        bool MessageHidesResources(HudLayout h, GameplayMessage kind) => kind == GameplayMessage.Talk || kind != GameplayMessage.None && MessageInBar(h);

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
            messageShown = kind == GameplayMessage.Talk ? FirstMatchDialogueLayout.MessageRow(h) : Rect.zero; // the others set it when they draw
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
            messageShown = rect;
            int font = style.fontSize;
            int minimum = Mathf.CeilToInt(11 * h.UnitsPerCss);
            var content = new GUIContent(words);
            while (style.fontSize > minimum && style.CalcHeight(content, Snug(rect.width)) > rect.height) style.fontSize--;
            if (button)
            {
                if (Btn(rect, words, style)) action?.Invoke();
            }
            else GUI.Box(rect, words, style);
            style.fontSize = font;
        }
    }
}

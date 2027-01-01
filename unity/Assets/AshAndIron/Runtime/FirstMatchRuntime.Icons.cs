using System;
using System.Collections.Generic;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-463: a button that shows a painted icon with its word. The word keeps today's font and lines; where both do not fit, only the word is drawn.
    // One way of writing on the match HUD: Title Case. With ?art=classic nothing here changes a button.
    public sealed partial class FirstMatchRuntime
    {
        static readonly Dictionary<string, string> titled = new Dictionary<string, string>();
        static readonly Dictionary<string, string[]> wordLines = new Dictionary<string, string[]>();
        static readonly Dictionary<string, (string word, string number)> counts = new Dictionary<string, (string, string)>();
        static readonly Dictionary<string, string> wrapped = new Dictionary<string, string>();
        readonly GUIContent measured = new GUIContent();
        GUIStyle wordStyle;

        static bool Painted => FirstMatchAtlasArt.Enabled;

        static string Cased(string label)
        {
            if (!Painted) return label;
            if (!titled.TryGetValue(label, out var t)) titled[label] = t = Title(label);
            return t;
        }

        // AI-488: a word wider than its button (WORKERS in large text at 320) gets smaller letters instead of losing its ends.
        bool IconBtn(Rect rect, string text, GUIStyle style, string key, string pressId = null, Action tap = null)
        {
            int was = style.fontSize, size = was;
            if (size > 0)
                foreach (var word in text.Split(' ', '\n'))
                {
                    measured.text = word;
                    for (style.fontSize = size; size > MinFit && style.CalcSize(measured).x - style.padding.horizontal > rect.width - 4f;) style.fontSize = --size;
                }
            style.fontSize = size;
            bool hit = FittedIconBtn(rect, text, style, key, pressId, tap);
            style.fontSize = was;
            return hit;
        }

        bool FittedIconBtn(Rect rect, string text, GUIStyle style, string key, string pressId = null, Action tap = null)
        {
            var icon = Painted ? FirstMatchHudIcons.Get(key) : null;
            if (icon == null) return Btn(rect, text, style, pressId, tap);
            if (!counts.TryGetValue(text, out var counted)) counts[text] = counted = FirstMatchHudIcons.SplitCount(text, out var w, out var n) ? (w, n) : (null, null);
            if (counted.word != null)
            {
                measured.text = counted.word; float wordWide = style.CalcSize(measured).x - style.padding.horizontal;
                measured.text = counted.number; float numberWide = style.CalcSize(measured).x - style.padding.horizontal;
                if (FirstMatchHudIcons.PlaceCounted(rect, wordWide, numberWide, style.fontSize, out var picture, out var below, out var beside, FirstMatchComfort.LargeText))
                {
                    bool hit = Btn(rect, "", style, pressId, tap);
                    DrawIcon(picture, icon, style);
                    WordStyle(style);
                    GUI.Label(below, counted.word, wordStyle); GUI.Label(beside, counted.number, wordStyle);
                    return hit;
                }
            }
            measured.text = text;
            if (FirstMatchHudIcons.Wraps(text, style.CalcSize(measured).x - style.padding.horizontal, rect.width))
            {
                if (!wrapped.TryGetValue(text, out var two)) wrapped[text] = two = text.Replace(' ', '\n');
                text = two;
            }
            if (!wordLines.TryGetValue(text, out var lines)) wordLines[text] = lines = text.Split('\n');
            float widest = 0f;
            for (int i = 0; i < lines.Length; i++) { measured.text = lines[i]; widest = Mathf.Max(widest, style.CalcSize(measured).x - style.padding.horizontal); }
            int size = style.fontSize;
            // AI-473: large text on a narrow screen: one word keeps the picture at its size (the IDLE count stands right above)
            if (FirstMatchComfort.LargeText && key == FirstMatchHudIcons.SendIdle && lines.Length == 2 && rect.height - 2 * size - 4f < 22f && rect.width < widest + 30f)
            { lines = wordLines[lines[0]] = new[] { lines[0] }; text = lines[0]; measured.text = text; widest = style.CalcSize(measured).x - style.padding.horizontal; }
            int how = FirstMatchHudIcons.Place(rect, widest, lines.Length, size, out var at, out var words);
            if (how == 0) return Btn(rect, text, style, pressId, tap);
            bool tapped = Btn(rect, "", style, pressId, tap);
            DrawIcon(at, icon, style);
            WordStyle(style);
            float line = words.height / lines.Length;
            for (int i = 0; i < lines.Length; i++) GUI.Label(new Rect(words.x, words.y + i * line, words.width, line), lines[i], wordStyle);
            return tapped;
        }

        void DrawIcon(Rect at, Texture icon, GUIStyle style)
        {
            var colour = GUI.color;
            if (style == systemButtonStyle) GUI.color = new Color(colour.r, colour.g, colour.b, colour.a * .45f); // a button that cannot act now
            GUI.DrawTexture(at, icon, ScaleMode.ScaleToFit);
            GUI.color = colour;
        }

        void WordStyle(GUIStyle style)
        {
            if (wordStyle == null) wordStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = false, richText = true, clipping = TextClipping.Overflow, padding = new RectOffset() };
            wordStyle.font = style.font; wordStyle.fontStyle = style.fontStyle; wordStyle.fontSize = style.fontSize; wordStyle.normal.textColor = style.normal.textColor;
        }
    }
}

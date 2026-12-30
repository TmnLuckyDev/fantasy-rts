using UnityEngine;

namespace AshAndIron.Game
{
    // AI-473: the COMFORT page, from MATCH SETTINGS in the main menu and from the in-match MENU. Every tap applies and saves at once.
    // Over a running match the menu stays open underneath, so a solo match stays paused; an online match runs on.
    public sealed partial class FirstMatchFlow
    {
        public bool ComfortVisible;
        public bool OpenComfort(float now)
        {
            if (ComfortVisible || !Accept(now)) return false;
            ComfortVisible = true; ToastText = ""; Form.Cancel();
            Debug.Log("AI473_COMFORT open=1"); return true;
        }
        public bool CloseComfort(float now)
        {
            if (!ComfortVisible || !Accept(now)) return false;
            ComfortVisible = false; return true; // the lock keeps the closing tap off the land
        }
        public void ComfortTap(int row)
        {
            if (row == 0) FirstMatchComfort.LargeText = !FirstMatchComfort.LargeText;
            else if (row == 1) FirstMatchComfort.ClearColours = !FirstMatchComfort.ClearColours;
            else if (row == 2) FirstMatchComfort.Calm = !FirstMatchComfort.Calm;
            else FirstMatchSoundRules.Level = FirstMatchSoundRules.Next(FirstMatchSoundRules.Level);
            Debug.Log("AI473_COMFORT large=" + (FirstMatchComfort.LargeText ? 1 : 0) + " clear=" + (FirstMatchComfort.ClearColours ? 1 : 0) + " calm=" + (FirstMatchComfort.Calm ? 1 : 0) + " sound=" + FirstMatchSoundRules.Level);
        }

        void DrawComfort(HudLayout h, float now)
        {
            if (SetupVisible) Backdrop(h); else Tint(new Rect(0, 0, h.Width, h.Height), new Color(0, 0, 0, .45f));
            bool edgeScroll = FirstMatchRuntime.EdgeScrollAvailable;
            var l = FirstMatchComfortScreen.Compute(h, edgeScroll);
            Frame(l.Panel, brassTex, panelFill);
            GUI.Label(l.Title, FirstMatchComfort.Title, dialogTitle);
            for (int i = 0; i < l.Buttons.Length; i++)
            {
                string text = i == 0 ? FirstMatchComfort.TextLabel : i == 1 ? FirstMatchComfort.ColoursLabel : i == 2 ? FirstMatchComfort.CalmLabel : FirstMatchComfort.SoundLabel;
                if (GUI.Button(l.Buttons[i], text, button)) ComfortTap(i);
                GUI.Label(l.Notes[i], FirstMatchComfort.Notes[i], info2);
            }
            if (edgeScroll && GUI.Button(l.EdgeScroll, FirstMatchEdgeScroll.Enabled ? "EDGE SCROLL: ON" : "EDGE SCROLL: OFF", button))
                FirstMatchEdgeScroll.Enabled = !FirstMatchEdgeScroll.Enabled;
            if (GUI.Button(l.Back, FirstMatchComfort.BackText, buttonOn)) CloseComfort(now);
        }
    }
}

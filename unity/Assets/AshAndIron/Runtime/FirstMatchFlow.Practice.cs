using System;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchFlow
    {
        internal const string PracticeOfferKey = "AshAndIron.Setup.PracticeDismissed";
        readonly Func<bool> startPractice;
        public bool PracticeOffered { get; private set; }

        bool IsNewPlayer()
        {
            if (store.Has(PracticeOfferKey) || Info.Valid || Info.Corrupt) return false;
            foreach (var key in new[] { FirstMatchSetup.Key, FirstMatchSetup.MapKey, FirstMatchSetup.SettingsKey,
                FirstMatchMedals.Key, FirstMatchMedals.CorruptKey, FirstMatchComfort.TextKey,
                FirstMatchComfort.ColoursKey, FirstMatchComfort.CalmKey, FirstMatchSoundRules.PrefsKey })
                if (store.Has(key)) return false;
            foreach (var race in FirstMatchRaces.AllRaceIds)
                if (store.Has(HeroKeyPrefix + race)) return false;
            foreach (var map in FirstMatchSetup.Maps)
                foreach (var difficulty in FirstMatchSetupScreen.Difficulties)
                    if (store.Has(FirstMatchResultScreen.BestKey(map, difficulty))) return false;
            return true;
        }

        public void SkipPractice()
        {
            if (SetupVisible && PracticeOffered && !ConfirmVisible) DismissPracticeOffer();
        }

        internal void DismissPracticeOffer()
        {
            PracticeOffered = false;
            if (!store.Has(PracticeOfferKey)) store.Set(PracticeOfferKey, "1");
        }

        public bool EnterPractice(float now)
        {
            if (!SetupVisible || ConfirmVisible || startPractice == null || !Accept(now) || !startPractice()) return false;
            DismissPracticeOffer();
            return true;
        }

        Action leaveCompletedPractice;
        MatchSetup practiceLaunchChoice;

        public bool PracticeCompleteVisible => leaveCompletedPractice != null;
        internal MatchSetup LaunchChoice => practiceLaunchChoice ?? Choice;
        internal MatchState PracticeLaunchState { get; private set; }

        internal void CompletePractice(Action leave)
        {
            leaveCompletedPractice = leave;
            MatchHowVisible = ComfortVisible = false;
            ConfirmVisible = false;
            ToastText = "";
            dirty = true;
        }

        bool LeaveCompletedPractice(float now)
        {
            if (Accept(now)) leaveCompletedPractice();
            return true;
        }

        public bool PlayPracticeEasy(float now)
        {
            if (!PracticeCompleteVisible || ConfirmVisible || !Accept(now)) return false;
            ToastText = "";
            dirty = true;
            if (HasSave) { ConfirmVisible = true; return true; }
            return LaunchPracticeEasy();
        }

        bool LaunchPracticeEasy()
        {
            practiceLaunchChoice = new MatchSetup
            {
                playerRace = Choice.playerRace,
                opponentRace = Choice.opponentRace,
                difficulty = MatchSetup.Easy
            };
            launchHero = PickForMe;
            try
            {
                var settings = LaunchSettings;
                var error = FirstMatchSettings.Validate(settings, out _);
                if (error.Length > 0) { Toast(error); return false; }
                try
                {
                    ApplySavedKit(LaunchChoice, settings); // AI-301g
                    PracticeLaunchState = FirstMatchSetup.Start(LaunchChoice, settings, out error);
                }
                catch (Exception e)
                {
                    Debug.LogWarning("AI107C_START " + e.Message);
                }
                if (PracticeLaunchState == null)
                {
                    Toast(error.Length > 0 ? error : "Could not start a new match.");
                    return false;
                }
                if (!PrepareSoloReplacement() || !StartPreparedMatch()) return false;
                leaveCompletedPractice = null;
                return true;
            }
            finally
            {
                ConfirmVisible = false;
                PracticeLaunchState = null;
                practiceLaunchChoice = null;
            }
        }

        // Probing the lobby and the confirmation dialog is read-only. Recover or archive only
        // once a replacement has been accepted.
        bool PrepareSoloReplacement()
        {
            var save = Info;
            if (save.Corrupt)
            {
                if (probe.Preserve()) return true;
                Toast("Could not preserve invalid saves.");
            }
            else
            {
                if (!save.FromPrevious || !(probe is FileSaveProbe file) || file.RestorePreviousForReplacement()) return true;
                Toast("Could not recover the previous save.");
            }
            ConfirmVisible = false;
            return false;
        }

        public const string PracticeLearned = "You can now gather gold, build a Barracks, train Footmen, use War Cry and destroy a base.\nNext: your first match, on Easy.";

        void DrawPracticeComplete(HudLayout h, float now)
        {
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(h.Scale, h.Scale, 1));
            EnsureStyles(h.CssScale);
            Tint(new Rect(0, 0, h.Width, h.Height), new Color(0, 0, 0, .66f));

            float width = Mathf.Min(320, h.Width - h.InsetL - h.InsetR - 24);
            float x = h.InsetL + (h.Width - h.InsetL - h.InsetR - width) * .5f;
            // AI-498: the card says what the player can now do, and where to go with it
            float learned = dialogBody.CalcHeight(new GUIContent(PracticeLearned), width - 24), height = 210 + learned + 10;
            float y = h.InsetT + (h.Height - h.InsetT - h.InsetB - height) * .5f;
            Frame(new Rect(x, y, width, height), brassTex, panelFill);
            GUI.Label(new Rect(x + 10, y + 10, width - 20, 44), "Practice complete", dialogTitle);
            GUI.Label(new Rect(x + 12, y + 56, width - 24, learned), PracticeLearned, dialogBody);
            y += learned + 10;
            var easy = new Rect(x + 12, y + 59, width - 24, 44);
            var menu = new Rect(x + 12, y + 109, width - 24, 44);
            if (ConfirmVisible)
            {
                GUI.Label(easy, "PLAY EASY", buttonOn);
                GUI.Label(menu, "MENU", button);
                DrawConfirm(h, now);
            }
            else
            {
                if (GUI.Button(easy, "PLAY EASY", buttonOn)) PlayPracticeEasy(now);
                if (GUI.Button(menu, "MENU", button)) LeaveCompletedPractice(now);
                if (ToastActive) GUI.Box(new Rect(x + 12, y + 160, width - 24, 40), ToastText, toastStyle);
            }
            GUI.matrix = saved;
        }
    }
}

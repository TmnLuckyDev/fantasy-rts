using AshAndIron.Game.Rules;
using UnityEngine;
using UnityEngine.Scripting;

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchRuntime
    {
        const string RestartPractice = "RESTART PRACTICE", LeavePractice = "LEAVE PRACTICE";
        static readonly string[] PracticeMenuItems = { "RESUME", "COMFORT", "HOW", RestartPractice, LeavePractice };

        bool practicePageHidden, practiceAppPaused;
        bool IsPractice => FirstMatchGoal.Practice.Applies(state);
        bool PracticeInBackground => IsPractice && (practicePageHidden || practiceAppPaused);

        // Entry for the lobby offer. Practice always uses the offline Human lesson.
        public bool StartPractice()
        {
            if (flow == null || !flow.SetupVisible || flow.Launching || session != null || density) return false;
            BeginPractice();
            return true;
        }

        void BeginPractice()
        {
            var lesson = FirstMatchSetup.StartPractice();
            ResetPracticeRuntime();
            state = lesson;
            AdoptPractice();
            ObserveIncome();
            CentreOnHome();
            flow.Show();
            flow.SetupVisible = false;
            paused = false;
            if (PracticeInBackground) PausePracticeForBackground();
        }

        void ResetPracticeRuntime()
        {
            queue.Clear();
            queue.Recorder = null;
            saveDue = hallUpgradePending = placeBusy = false;
            pendingPlacementUpdate = null;
            placementSession++;
            ResetNewMatchInput();
            ResetMatchFeedback();
            ResetPresentationViews();
            presentation?.HideGhost();
            ResetPracticeGestures();
            overviewOpen = economyOpen = workerQueueOpen = false;
            confirm = "";
            card = null;
            accumulator = 0;
            InvalidateView();
        }

        void ResetNewMatchInput()
        {
            selected = -1;
            selectedGroup.Clear();
            lastIdle = 0;
            selectMode = false;
            placing.Cancel();
            siteSel = -1;
            CancelMouseGestures();
            armed = cardTab = "";
            buildOpen = menuOpen = menuHeld = false;
            enemySel = -1;
            newUntil = -1f;
            selWhy = "replaced";
            doubleTap.Clear();
            sheet = SheetKind.None;
            sheetSite = -1;
            wallDrag.Reset();
            placePress.Reset();
        }

        void ResetPracticeGestures()
        {
            targetPreview = default;
            holdHintTouches.Clear();
            touch?.Cancel();
            ClearCardTouches();
            CancelMouseGestures();
            wallDrag.Reset();
            placePress.Reset();
            recruitFinger = false;
        }

        // AI-107e: the recruit list closes by itself when the fifth Footman is ordered; reopening it stays possible.
        void PracticeAfterTick()
        {
            if (practice == null) return;
            int before = practice.FootmenCommitted;
            practice.AfterTick(placing.Active);
            if (sheet == SheetKind.Recruit && practice.Step == FirstMatchGoal.PracticeStep.Recruit &&
                before < FirstMatchGoal.Practice.FootmenNeeded && practice.FootmenCommitted >= FirstMatchGoal.Practice.FootmenNeeded)
                CloseSheet();
        }

        void FinishPractice()
        {
            paused = true;
            menuOpen = menuHeld = false;
            accumulator = 0;
            ResetPracticeGestures();
            flow.CompletePractice(ReturnFromPractice);
        }

        void ReturnFromPractice()
        {
            ResetPracticeRuntime();
            state = null;
            AdoptPractice();
            paused = true;
            flow.Show();
        }

        bool PracticeMenuItem(string item)
        {
            if (MissionMenuItem(item)) return true; // AI-525
            if (!IsPractice) return false;
            if (item == RestartPractice) { BeginPractice(); return true; }
            if (item == LeavePractice) { ReturnFromPractice(); return true; }
            return false;
        }

        bool SetPracticeBackground(bool value)
        {
            practiceAppPaused = value;
            if (!IsPractice) return false;
            if (value) PausePracticeForBackground();
            return true;
        }

        // The WebGL template also reports page visibility, including pagehide on navigation.
        [Preserve]
        void PracticePageVisibility(string visibility)
        {
            practicePageHidden = visibility == "hidden";
            if (PracticeInBackground) PausePracticeForBackground();
            if (practicePageHidden && FirstMatchMissions.Is(state)) Save();
        }

        void PausePracticeForBackground()
        {
            paused = true;
            accumulator = 0;
            ResetPracticeGestures();
            if (PracticeLessonComplete) return;
            menuHeld = false;
            menuOpen = true;
        }
    }
}

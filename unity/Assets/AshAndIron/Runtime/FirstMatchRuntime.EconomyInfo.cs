using System;
using System.Globalization;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchRuntime
    {
        const string EconomyCacheKey = "AshAndIron.Hud.Income.v1";
        const float EconomyRefreshSeconds = .25f;
        readonly FirstMatchEconomyInfo.IncomeWindow incomeWindow = new FirstMatchEconomyInfo.IncomeWindow();
        readonly string[] economyLines = new string[5];
        MatchState incomeState;
        bool economyOpen, economyOwned, economyMoved, economyNativeTouch;
        int economyPress = EconomyNoPress;
        const int EconomyNoPress = -3, EconomyOutside = -2, EconomyInside = -1;
        Vector2 economyDown;
        float economyRefresh, repairRefresh;
        int repairSelection = -1;
        FirstMatchEconomyInfo.Repair repairInfo;
        string repairCost, repairHealth, repairName;
        string incomeGold, incomeWood, incomeStone;

        void ObserveIncome()
        {
            if (incomeState != state)
            {
                incomeState = state;
                incomeWindow.Reset();
                economyOpen = false;
                economyRefresh = 0;
                repairSelection = -1;
            }
            if (session == null)
                incomeWindow.Observe(state.tick, FirstMatchEconomyInfo.Deliveries.From(state));
            else if (MatchView is IMatchStatsView stats)
                incomeWindow.Observe(MatchView.Tick, FirstMatchEconomyInfo.Deliveries.From(stats));
        }

        // A disposable, local HUD preference bound to the current save's timestamp and own totals.
        // Legacy saves or a missing cache start collecting a fresh window.
        void CacheIncome()
        {
            try
            {
                ObserveIncome();
                PlayerPrefs.SetString(EconomyCacheKey, incomeWindow.ToCache(MatchSaveStore.SavedAtTicks(SavePath)));
                PlayerPrefs.Save();
            }
            catch (Exception e) { Debug.LogWarning("AI078_INCOME_CACHE " + e.GetType().Name); }
        }

        void ResumeIncome(MatchSaveLoadResult result)
        {
            ObserveIncome();
            if (result != MatchSaveLoadResult.Current) return;
            try
            {
                incomeWindow.RestoreCache(PlayerPrefs.GetString(EconomyCacheKey, ""), MatchSaveStore.SavedAtTicks(SavePath),
                    state.tick, FirstMatchEconomyInfo.Deliveries.From(state));
            }
            catch (Exception e) { Debug.LogWarning("AI078_INCOME_CACHE " + e.GetType().Name); }
            ObserveIncome();
        }

        Rect EconomyPanel(HudLayout hud) => FirstMatchEconomyInfo.Panel(hud, OnlineMatch);
        bool EconomyAvailable => state != null && state.outcome.Length == 0 && (flow == null || !flow.Blocking);
        bool EconomyShown => economyOpen && EconomyAvailable && !menuOpen && !overviewOpen && sheet == SheetKind.None;
        bool EconomyHit(Vector2 point)
        {
            if (!EconomyShown) return false;
            var hud = Hud();
            return hud.ToPixels(EconomyPanel(hud)).Contains(point);
        }

        int EconomyTarget(HudLayout hud, Vector2 point)
        {
            for (int i = 0; i < hud.Resources.Length; i++)
                if (hud.ToPixels(FirstMatchEconomyInfo.ResourceTarget(hud, i)).Contains(point)) return i;
            return EconomyOutside;
        }

        bool BeginEconomyPress(Vector2 point)
        {
            CancelEconomyPress();
            if (!EconomyAvailable) return false;
            var hud = Hud();
            economyPress = EconomyTarget(hud, point);
            if (economyPress == EconomyOutside)
            {
                if (!EconomyShown) { economyPress = EconomyNoPress; return false; }
                if (hud.ToPixels(EconomyPanel(hud)).Contains(point)) economyPress = EconomyInside;
            }
            economyDown = point;
            economyOwned = economyPress != EconomyOutside || !IsHud(point);
            return economyOwned;
        }

        void MoveEconomyPress(Vector2 point)
        {
            if (economyPress == EconomyNoPress) return;
            float slop = FirstMatchGesture.TouchSlopFromDpi(Screen.dpi);
            economyMoved |= (point - economyDown).sqrMagnitude > slop * slop;
        }

        bool EndEconomyPress(Vector2 point)
        {
            bool owned = economyOwned;
            MoveEconomyPress(point);
            if (!economyMoved && EconomyAvailable)
            {
                if (economyPress == EconomyOutside) economyOpen = false;
                else if (economyPress >= 0 && EconomyTarget(Hud(), point) == economyPress)
                {
                    if (EconomyShown) economyOpen = false;
                    else
                    {
                        CloseSheet();
                        menuOpen = overviewOpen = false;
                        var hud = Hud();
                        economyOpen = EconomyPanel(hud).height >= FirstMatchEconomyInfo.ContentHeight(hud) - .01f;
                        economyRefresh = 0;
                    }
                }
            }
            CancelEconomyPress();
            return owned;
        }

        void CancelEconomyPress()
        {
            economyPress = EconomyNoPress;
            economyOwned = economyMoved = false;
        }

        bool EconomyTouchInput()
        {
            var finger = Input.GetTouch(0);
            if (Input.touchCount != 1 || finger.phase == TouchPhase.Canceled)
            {
                CancelEconomyPress();
                return economyNativeTouch;
            }
            switch (finger.phase)
            {
                case TouchPhase.Began:
                    economyNativeTouch = BeginEconomyPress(finger.position);
                    break;
                case TouchPhase.Ended:
                    bool owned = economyNativeTouch;
                    EndEconomyPress(finger.position);
                    economyNativeTouch = false;
                    return owned;
                default:
                    MoveEconomyPress(finger.position);
                    break;
            }
            return economyNativeTouch;
        }

        bool EconomyMouseInput(Vector2 point)
        {
            if (Input.GetMouseButtonDown(FirstMatchPointer.Left)) return BeginEconomyPress(point);
            if (Input.GetMouseButtonUp(FirstMatchPointer.Left)) return EndEconomyPress(point);
            if (Input.GetMouseButton(FirstMatchPointer.Left)) MoveEconomyPress(point);
            return economyOwned;
        }

        void GuardEconomyGui(HudLayout hud)
        {
            if (!EconomyAvailable) return;
            var evt = Event.current;
            if (evt.type != EventType.MouseDown && evt.type != EventType.MouseUp && evt.type != EventType.MouseDrag) return;
            var point = evt.mousePosition;
            if (EconomyShown && EconomyPanel(hud).Contains(point)) { evt.Use(); return; }
            for (int i = 0; i < hud.Resources.Length; i++)
                if (FirstMatchEconomyInfo.ResourceTarget(hud, i).Contains(point)) { evt.Use(); return; }
        }

        void DrawEconomyInfo(HudLayout hud)
        {
            if (!EconomyShown) { economyOpen = false; return; }
            if (Event.current.type != EventType.Repaint) return;
            var panel = EconomyPanel(hud);
            if (panel.height < FirstMatchEconomyInfo.ContentHeight(hud) - .01f) { economyOpen = false; return; }
            if (Time.unscaledTime >= economyRefresh)
            {
                economyRefresh = Time.unscaledTime + EconomyRefreshSeconds;
                var workers = FirstMatchEconomyInfo.CountWorkers(state);
                bool known = incomeWindow.TryIncome(out var income);
                economyLines[0] = "Gold  " + workers.Gold;
                economyLines[1] = "Wood  " + workers.Wood;
                economyLines[2] = "Stone  " + workers.Stone;
                economyLines[3] = "Build " + workers.Building + "    Repair " + workers.Repairing + "    Idle " + workers.Idle;
                economyLines[4] = "Pop " + MatchView.Used(0) + " used  ·  " + MatchView.Reserved(0) + " queued  ·  " + PopulationLimit(0) + " cap";
                incomeGold = known ? income.Gold.ToString() : "—";
                incomeWood = known ? income.Wood.ToString() : "—";
                incomeStone = known ? income.Stone.ToString() : "—";
            }
            DrawPiece(panel);
            float line = FirstMatchEconomyInfo.LineHeight(hud);
            var left = new Rect(panel.x + 7, panel.y + 6, panel.width * .49f - 7, line);
            var right = new Rect(left.xMax, left.y, panel.xMax - left.xMax - 7, line);
            GUI.Label(left, "Workers", statusStyle);
            GUI.Label(right, "Income / min", statusStyle);
            left.y += line; right.y += line;
            GUI.Label(left, economyLines[0], statusStyle); GUI.Label(right, incomeGold, statusStyle);
            left.y += line; right.y += line;
            GUI.Label(left, economyLines[1], statusStyle); GUI.Label(right, incomeWood, statusStyle);
            left.y += line; right.y += line;
            GUI.Label(left, economyLines[2], statusStyle); GUI.Label(right, incomeStone, statusStyle);
            left.y += line; left.width = panel.width - 14;
            GUI.Label(left, economyLines[3], statusStyle);
            left.y += line;
            GUI.Label(left, economyLines[4], statusStyle);
        }
        bool DrawRepairInfo(HudLayout hud, MatchUnit unit)
        {
            if (unit.team != FirstMatchRaces.PlayerTeam || !FirstMatchRaces.Of(unit.kind).IsStructure) return false;
            if (repairSelection != unit.id || Time.unscaledTime >= repairRefresh)
            {
                repairSelection = unit.id;
                repairRefresh = Time.unscaledTime + EconomyRefreshSeconds;
                repairInfo = FirstMatchEconomyInfo.EstimateRepair(state, unit);
                if (repairInfo.Ticks > 0)
                {
                    repairCost = "Repair left: " + (repairInfo.Wood > 0 ? repairInfo.Wood + " wood, " : "") + repairInfo.Stone + " stone";
                    string repairTime = (repairInfo.Ticks / (float)FirstMatchEconomyInfo.TicksPerSecond).ToString("0.#", CultureInfo.InvariantCulture);
                    repairHealth = unit.hp + "/" + repairInfo.MaxHp + " HP  ·  ~" + repairTime + "s repair";
                    repairName = FirstMatchCommandCard.PanelLine1(unit);
                }
            }
            if (repairInfo.Ticks == 0) return false;

            var cost = hud.SelLine3;
            cost.xMin = hud.SelWide2.x;
            GUI.Label(hud.SelWide1, repairName, statusStyle);
            GUI.Label(hud.SelWide2, repairHealth, statusStyle);
            GUI.Label(cost, repairCost, statusStyle);
            var bar = hud.SelBar;
            bar.xMin = cost.xMin;
            GUI.DrawTexture(bar, blackTexture);
            float health = Mathf.Clamp01(unit.hp / (float)repairInfo.MaxHp);
            bar.width *= health;
            GUI.DrawTexture(bar, HpTex(health));
            return true;
        }
    }
}

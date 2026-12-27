using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-419: draws the goal line with its arrow, and the enemy headquarters' name and HP while our units hit it. Nothing here takes a tap.
    public sealed partial class FirstMatchRuntime
    {
        readonly FirstMatchGoal goal = new FirstMatchGoal();
        FirstMatchOrderWatch orderWatch;
        readonly Texture2D[] chevronArt = new Texture2D[FirstMatchCombatHud.ArrowSteps];
        Texture2D attackMarkArt;
        GUIStyle goalStyle, practiceStyle;
        MatchState practiceOwner;
        FirstMatchGoal.Practice practice;

        public bool PracticeLessonComplete => ReferenceEquals(practiceOwner, state) && practice?.Complete == true;

        void AdoptPractice()
        {
            if (ReferenceEquals(practiceOwner, state)) return;
            practiceOwner = state;
            practice = FirstMatchGoal.Practice.Applies(state) && session == null ? new FirstMatchGoal.Practice(state) : null;
        }

        IMatchCommandSink Watched(IMatchCommandSink inner)
        {
            if (orderWatch == null || !ReferenceEquals(orderWatch.Inner, inner))
                orderWatch = new FirstMatchOrderWatch(inner, () =>
                {
                    if (FirstMatchGoal.Practice.Applies(state)) return;
                    goal.Ordered(state);
                    CountOrder();
                });
            return orderWatch;
        }

        // AI-460: what the player has done a few times needs no more teaching lines.
        void CountOrder()
        {
            if (!Application.isPlaying) return;
            FirstMatchHudTidy.Did(placing.Active ? "place" : "order");
            if (armed.Length > 0) FirstMatchHudTidy.Did("arm");
        }

        void GoalFrame()
        {
            AdoptPractice();
            if (practice == null) goal.Frame(state, Time.unscaledDeltaTime, !paused && !menuOpen && sheet == SheetKind.None && !overviewOpen && !goalWaits);
        }

        Texture2D AttackMarkArt()
        {
            if (attackMarkArt == null) attackMarkArt = FirstMatchCombatHud.MakeTexture(FirstMatchGoal.MarkPixels(), FirstMatchGoal.MarkTextureSize);
            return attackMarkArt;
        }

        // What is drawn now. line: the goal line, or zero. arrow: zero while the headquarters is on screen or the attack alert is up (it gives way).
        void GoalLayout(HudLayout h, out Rect line, out Rect arrow, out float angle, out Rect bar)
        {
            line = arrow = bar = default; angle = 0;
            if (state == null || gameCamera == null || MatchView.Outcome != ViewOutcome.None || state.outcome.Length > 0 || menuOpen || sheet != SheetKind.None || overviewOpen) return;
            bool map = BigMinimapShown(h) || placing.Active && h.MiniBig.width > 0, online = OnlineMatch; // AI-453: the goal line does not move into the hidden minimap's place
            float text = FirstMatchHud.FontUnits(h.Scale) * 1.35f + 8, under = lowChip.width > 0 ? lowChip.yMax + 2 : 0; // AI-427
            if (goal.Hitting(state)) { bar = FirstMatchGoal.Slot(h, map, online, text + 12, under); return; } // the bar names the target; it takes the line's place
            if (goal.Alpha <= 0f) return;
            line = FirstMatchGoal.Slot(h, map, online, text, under);
            bool found = FirstMatchGoal.EnemyFound(state);
            string words = found ? FirstMatchGoal.Line(state) : FirstMatchGoal.FindLine(state);
            if (words.Length * FirstMatchHud.FontUnits(h.Scale) * .56f > line.width - 12) line.height += FirstMatchHud.FontUnits(h.Scale) * 1.25f; // two lines
            if (!found || OffScreenAlert().HasValue || !FirstMatchGoal.EnemyStart(state, W, out int x, out int y) || OnScreen(x, y)) return;
            var p = CombatPoint(h, x, y, .4f);
            if (p.z <= 0 || !FirstMatchGoal.Arrow(new Vector2(p.x, p.y), h, map, line, out arrow, out angle)) arrow = default;
        }

        void DrawGoal(HudLayout h)
        {
            if (Event.current.type != EventType.Repaint) return;
            goalWaits = MessageUp(h); // AI-475: one place, and a message comes before the goal
            if (practice != null && ReferenceEquals(practiceOwner, state)) { DrawPracticeGoal(h); return; }
            GoalLayout(h, out var line, out var arrow, out float angle, out var bar);
            if (line.width <= 0 && bar.width <= 0) return;
            goalStyle ??= new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = true, clipping = TextClipping.Overflow, normal = { textColor = new Color(.98f, .86f, .5f) } };
            var before = GUI.color;
            if (goalWaits) { line.width = 0; bar = default; }
            if (bar.width > 0)
            {
                var hall = FirstMatchGoal.EnemyHall(state);
                if (hall == null) return;
                float f = Mathf.Clamp01(hall.hp / (float)MaxHp(hall));
                DrawPiece(bar);
                string name = FirstMatchGoal.EnemyHallName(state);
                GUI.Label(new Rect(bar.x, bar.y + 1, bar.width, bar.height - 13), char.ToUpperInvariant(name[0]) + name.Substring(1), goalStyle);
                var hp = new Rect(bar.x + 8, bar.yMax - 11, bar.width - 16, 7);
                GUI.DrawTexture(hp, blackTexture); var fill = hp; fill.width *= f; GUI.DrawTexture(fill, HpTex(f));
                return;
            }
            GUI.color = new Color(1f, 1f, 1f, goal.Alpha);
            if (line.width > 0) { DrawPiece(line); GUI.Label(line, FirstMatchGoal.EnemyFound(state) ? FirstMatchGoal.Line(state) : FirstMatchGoal.FindLine(state), goalStyle); }
            if (arrow.width > 0)
            {
                int step = FirstMatchCombatHud.ArrowStep(angle);
                if (chevronArt[step] == null) chevronArt[step] = FirstMatchCombatHud.MakeTexture(FirstMatchGoal.ChevronPixels(angle), FirstMatchCombatHud.ArrowTextureSize);
                float nudge = FirstMatchComfort.Calm ? 0f : 4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)), rad = angle * Mathf.Deg2Rad;
                GUI.DrawTexture(new Rect(arrow.x + Mathf.Cos(rad) * nudge, arrow.y + Mathf.Sin(rad) * nudge, arrow.width, arrow.height), chevronArt[step]);
            }
            GUI.color = before;
        }

        void DrawPracticeGoal(HudLayout h)
        {
            if (practice.Complete || gameCamera == null || menuOpen || paused) return;
            var step = practice.Step;
            string words = step switch
            {
                FirstMatchGoal.PracticeStep.Gather => "Send a worker to the mine.",
                FirstMatchGoal.PracticeStep.Build => "Build a Barracks.",
                FirstMatchGoal.PracticeStep.Recruit => "Train five Footmen.",
                FirstMatchGoal.PracticeStep.WarCry => "Use your hero's War Cry.",
                _ => "Find and destroy the camp."
            };
            practiceStyle ??= new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip, normal = { textColor = new Color(.98f, .86f, .5f) } };
            practiceStyle.fontSize = FirstMatchHud.FontUnits(h.Scale);
            var line = FirstMatchGoal.Slot(h, BigMinimapShown(h), false, practiceStyle.fontSize * 1.35f + 8,
                lowChip.width > 0 ? lowChip.yMax + 2 : 0);
            if (!goalWaits) DrawPiece(line);
            if (!goalWaits) FitLabel(new Rect(line.x + 6, line.y, line.width - 12, line.height), words, practiceStyle);

            var mark = PracticeMark(h, step);
            if (mark.width < 5 || mark.height < 5) return;
            var old = GUI.color;
            GUI.color = new Color(1f, .9f, .46f);
            const float edge = 2f;
            GUI.DrawTexture(new Rect(mark.x, mark.y, mark.width, edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(mark.x, mark.yMax - edge, mark.width, edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(mark.x, mark.y + edge, edge, mark.height - 2 * edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(mark.xMax - edge, mark.y + edge, edge, mark.height - 2 * edge), Texture2D.whiteTexture);
            GUI.color = old;
        }

        Rect PracticeMark(HudLayout h, FirstMatchGoal.PracticeStep step)
        {
            if (step == FirstMatchGoal.PracticeStep.Gather && practice.GatheringGold ||
                step == FirstMatchGoal.PracticeStep.Recruit && practice.FootmenCommitted >= FirstMatchGoal.Practice.FootmenNeeded)
                return default;
            if (overviewOpen) return PracticeMapButton(h);
            if (placing.Active)
            {
                if (step != FirstMatchGoal.PracticeStep.Build || placing.Kind != FirstMatchRaces.Barracks || practice.HasBarracks)
                    return PracticeCardButton(h, FirstMatchCommandCard.StopBuilding);
                return PracticeBuildGround(h);
            }
            if (sheet != SheetKind.None) return PracticeSheetMark(h, step);
            if (EconomyShown) return default;

            switch (step)
            {
                case FirstMatchGoal.PracticeStep.Gather:
                    if (SelectedWorkers().Length == 0) return PracticeWorker(h);
                    FirstMatchSimulation.DepositFor(state, 0, 0, out int mineX, out int mineY);
                    return PracticeWorldTarget(h, mineX, mineY, 48);
                case FirstMatchGoal.PracticeStep.Build:
                    if (practice.HasBarracks) return default;
                    var build = PracticeCardButton(h, FirstMatchCommandCard.Build);
                    return build.width > 0 ? build : PracticeWorker(h);
                case FirstMatchGoal.PracticeStep.Recruit:
                    return PracticeCardOrDeselect(h, FirstMatchCommandCard.Recruit);
                case FirstMatchGoal.PracticeStep.WarCry:
                    var cry = PracticeCardButton(h, FirstMatchCommandCard.WarCry);
                    if (cry.width > 0) return cry;
                    var hero = state.units.Find(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Vanguard);
                    return hero == null ? default : PracticeWorldTarget(h, hero.x, hero.y, 48);
                default:
                    return PracticeCampMark(h);
            }
        }

        Rect PracticeSheetMark(HudLayout h, FirstMatchGoal.PracticeStep step)
        {
            if (sheet == SheetKind.Build)
            {
                if (step != FirstMatchGoal.PracticeStep.Build || practice.HasBarracks)
                    return PracticeCardButton(h, FirstMatchCommandCard.Build);
                var layout = FirstMatchSheet.Compute(h, sheet);
                if (buildInfoKind == FirstMatchRaces.Barracks)
                    return FirstMatchSheet.TileReason(state, buildInfoKind).Length == 0 ? layout.Build : default;
                var kinds = FirstMatchSheet.BuildKinds(FirstMatchRaces.RaceOf(state, 0));
                int index = System.Array.IndexOf(kinds, FirstMatchRaces.Barracks);
                return index >= 0 ? layout.Rows[index] : default;
            }

            if (sheet != SheetKind.Recruit) return FirstMatchSheet.Compute(h, sheet).Close;
            if (step != FirstMatchGoal.PracticeStep.Recruit) return PracticeCardButton(h, FirstMatchCommandCard.Recruit);
            int footman = RecruitRows().FindIndex(r => r.kind == FirstMatchRaces.Footman && r.locked.Length == 0);
            if (footman < 0) return default;
            var row = FirstMatchRecruit.Row(h, footman, recruitScroll);
            var body = FirstMatchRecruit.Layout(h).Body;
            return Rect.MinMaxRect(row.xMin, Mathf.Max(row.yMin, body.yMin), row.xMax, Mathf.Min(row.yMax, body.yMax));
        }

        Rect PracticeCardButton(HudLayout h, string id)
        {
            int slot = card == null ? -1 : System.Array.IndexOf(card.Slots, id);
            return slot >= 0 && !CardSlotHidden(id) ? FirstMatchCommandCard.Rects(h, card)[slot] : default;
        }

        Rect PracticeCardOrDeselect(HudLayout h, string id)
        {
            var button = PracticeCardButton(h, id);
            return button.width > 0 ? button : DeselectShown ? h.Deselect : default;
        }

        Rect PracticeMapButton(HudLayout h) => FirstMatchHud.AwarenessSlot(AwarenessButtons(h), 1);
        Rect PracticeCamera(HudLayout h) => BigMinimapShown(h) ? h.MiniBig : placing.Active && StopInRow ? default : PracticeMapButton(h);

        Rect PracticeGround(HudLayout h, int x, int y, float size)
        {
            var p = CombatPoint(h, x, y, .4f);
            if (p.z <= 0 || IsHud(new Vector2(p.x * h.Scale, (h.Height - p.y) * h.Scale))) return default;
            var rect = new Rect(p.x - size / 2, p.y - size / 2, size, size);
            return rect.xMin >= h.InsetL && rect.xMax <= h.Width - h.InsetR &&
                rect.yMin >= h.Top.yMax && rect.yMax <= h.Bottom.y ? rect : default;
        }

        Rect PracticeWorldTarget(HudLayout h, int x, int y, float size)
        {
            var mark = PracticeGround(h, x, y, size);
            return mark.width > 0 ? mark : PracticeCamera(h);
        }

        Rect PracticeWorker(HudLayout h)
        {
            foreach (var u in state.units)
            {
                if (u.team != 0 || u.hp <= 0 || !FirstMatchSimulation.IsWorker(u)) continue;
                var mark = PracticeGround(h, u.x, u.y, 38);
                if (mark.width > 0) return mark;
            }
            return h.Idle.width > 0 && FirstMatchViewBridge.IdleWorkers(MatchView).Length > 0 ? h.Idle : PracticeCamera(h);
        }

        Rect PracticeBuildGround(HudLayout h)
        {
            // The practice map starts with a clear pad at (11, 14). Find a nearby alternative if it is occupied.
            var workers = SelectedWorkers();
            if (workers.Length == 0) return default;
            for (int ring = 0; ring <= 3; ring++)
                for (int y = 14 - ring; y <= 14 + ring; y++)
                    for (int x = 11 - ring; x <= 11 + ring; x++)
                    {
                        if (Mathf.Max(Mathf.Abs(x - 11), Mathf.Abs(y - 14)) != ring ||
                            !FirstMatchSimulation.TeamSeesCell(state, 0, x, y) ||
                            FirstMatchPlacement.Check(state, placing.Kind, x, y).Length != 0) continue;
                        var mark = PracticeGround(h, x, y, 42);
                        if (mark.width == 0) continue;
                        var worker = Find(FirstMatchPlacement.PickWorker(state, workers, x, y));
                        if (worker != null && FirstMatchTerrain.WorkerDistance(state, worker, x, y) >= 0) return mark;
                    }
            return PracticeCamera(h);
        }

        Rect PracticeCampMark(HudLayout h)
        {
            MatchUnit lead = null;
            foreach (int id in FirstMatchSelection.Current(selectedGroup, selected))
            {
                var u = Find(id);
                if (u != null && u.team == 0 && u.hp > 0 && u.kind == FirstMatchRaces.Footman && (lead == null || u.x > lead.x)) lead = u;
            }
            if (lead == null) return PracticeCardOrDeselect(h, FirstMatchCommandCard.Army);
            var camp = practice.VisibleCamp;
            if (camp != null) return PracticeWorldTarget(h, camp.x, camp.y, 62);

            // Lead along the eastbound practice road, using only ground the player can currently see.
            const int roadY = 11, approachX = 25;
            int forward = System.Math.Sign(approachX - lead.x), towardLead = System.Math.Sign(lead.y - roadY);
            for (int dx = Mathf.Min(6, Mathf.Abs(approachX - lead.x)); dx >= 0; dx--)
                for (int dy = 0; dy <= Mathf.Abs(lead.y - roadY); dy++)
                {
                    int x = lead.x + forward * dx, y = roadY + towardLead * dy;
                    if ((x != lead.x || y != lead.y) && FirstMatchSimulation.TeamSeesCell(state, 0, x, y) &&
                        FirstMatchTerrain.IsPassable(state, x, y))
                    {
                        var mark = PracticeGround(h, x, y, 38);
                        if (mark.width > 0) return mark;
                    }
                }
            return PracticeCamera(h);
        }
    }
}

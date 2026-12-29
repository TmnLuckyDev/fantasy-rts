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
            MissionFrame(); // AI-525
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
            float text = FirstMatchHud.FontUnits(h.CssScale) * 1.35f + 8, under = lowChip.width > 0 ? lowChip.yMax + 2 : 0; // AI-427
            if (goal.Hitting(state)) { bar = FirstMatchGoal.Slot(h, map, online, text + 12, under); return; } // the bar names the target; it takes the line's place
            if (goal.Alpha <= 0f) return;
            line = FirstMatchGoal.Slot(h, map, online, text, under);
            bool found = FirstMatchGoal.EnemyFound(state);
            string words = found ? FirstMatchGoal.Line(state) : FirstMatchGoal.FindLine(state);
            if (words.Length * FirstMatchHud.FontUnits(h.CssScale) * .56f > line.width - 12) line.height += FirstMatchHud.FontUnits(h.CssScale) * 1.25f; // two lines
            if (!found || OffScreenAlert().HasValue || !FirstMatchGoal.EnemyStart(state, W, out int x, out int y) || OnScreen(x, y)) return;
            var p = CombatPoint(h, x, y, .4f);
            if (p.z <= 0 || !FirstMatchGoal.Arrow(new Vector2(p.x, p.y), h, map, line, out arrow, out angle)) arrow = default;
        }

        void DrawGoal(HudLayout h)
        {
            if (InMission) { practiceLineBottom = 0; goalWaits = false; DrawMissionHud(h); return; } // AI-525: a mission has its own goals
            if (Event.current.type != EventType.Repaint) return;
            goalWaits = MessageUp(h); // AI-475: one place, and a message comes before the goal
            practiceLineBottom = 0;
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

        // AI-107e: the lesson line and its one mark follow what is on the field now, in whatever order the player did things.
        enum PracticeSpot { Plain, SmallMap, MapButton, Restart }
        PracticeSpot practiceSpot;
        int practiceMarkUnit;          // the unit the mark stands on: a tap inside the mark picks it
        float practiceLineBottom;      // messages go under the lesson line
        const float PracticeHome = 11, PracticePad = 14;

        void DrawPracticeGoal(HudLayout h)
        {
            practiceLineBottom = 0;
            if (practice.Complete || gameCamera == null || menuOpen || paused) return;
            practiceStyle ??= new GUIStyle(statusStyle) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Clip, normal = { textColor = new Color(.98f, .86f, .5f) } };
            practiceStyle.fontSize = FirstMatchHud.FontUnits(h.CssScale);
            var mark = PracticeMark(h);
            var line = PracticeLine(h);
            if (line.width > 0)
            {
                practiceLineBottom = line.yMax;
                DrawPiece(line);
                FitLabel(new Rect(line.x + 6, line.y, line.width - 12, line.height), PracticeWords(), practiceStyle);
            }

            if (mark.width < 5 || mark.height < 5) return;
            var old = GUI.color;
            var gold = new Color(1f, .9f, .46f);
            if (practiceSpot == PracticeSpot.SmallMap)
            {
                // The small map has a gold rim of its own, so this mark is thick, dark-edged and pulses.
                float beat = FirstMatchComfort.Calm ? 1f : .5f + .5f * Mathf.Sin(Time.unscaledTime * 6f), grow = 2f + 4f * beat;
                var outer = new Rect(mark.x - grow, mark.y - grow, mark.width + 2 * grow, mark.height + 2 * grow);
                GUI.color = new Color(.05f, .03f, .02f); PracticeFrame(new Rect(outer.x - 2, outer.y - 2, outer.width + 4, outer.height + 4), 8f);
                GUI.color = Color.Lerp(Color.white, gold, beat); PracticeFrame(outer, 4f);
            }
            else { GUI.color = gold; PracticeFrame(mark, 2f); }
            GUI.color = old;
        }

        static void PracticeFrame(Rect mark, float edge)
        {
            GUI.DrawTexture(new Rect(mark.x, mark.y, mark.width, edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(mark.x, mark.yMax - edge, mark.width, edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(mark.x, mark.y + edge, edge, mark.height - 2 * edge), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(mark.xMax - edge, mark.y + edge, edge, mark.height - 2 * edge), Texture2D.whiteTexture);
        }

        // Zero while it would cover an open list's words: those matter more than the lesson's. The empty rim of the building
        // information may lie under it.
        Rect PracticeLine(HudLayout h)
        {
            var line = FirstMatchGoal.Slot(h, BigMinimapShown(h), false, FirstMatchHud.FontUnits(h.CssScale) * 1.35f + 8,
                lowChip.width > 0 ? lowChip.yMax + 2 : 0);
            if (sheet == SheetKind.None) return line;
            var layout = FirstMatchSheet.Compute(h, sheet);
            if (line.Overlaps(layout.Panel)) return default;
            if (sheet != SheetKind.Build) return line;
            if (buildInfoKind.Length == 0) return line.Overlaps(FirstMatchSheet.InfoShown(h, layout, false)) ? default : line;
            var style = TileCostStyle();
            bool wrap = style.wordWrap;
            style.wordWrap = true;
            var words = layout.InfoText;
            float tall = Mathf.Min(words.height, style.CalcHeight(new GUIContent(FirstMatchSheet.PickInfo(state, buildInfoKind)), words.width));
            style.wordWrap = wrap;
            words = new Rect(words.x, words.center.y - tall / 2, words.width, tall);
            return line.Overlaps(words) || line.Overlaps(layout.Build) ? default : line;
        }

        // What the player has to do now. A lesson already earned can need an earlier action again (no gold left, the Barracks gone).
        FirstMatchGoal.PracticeStep PracticeTask()
        {
            var step = practice.Step;
            if (step != FirstMatchGoal.PracticeStep.Recruit || practice.FootmenCommitted >= FirstMatchGoal.Practice.FootmenNeeded) return step;
            if (!practice.HasBarracks) return FirstMatchGoal.PracticeStep.Build;
            return MatchView.Bank(0, 0) < FirstMatchTroops.GoldCost(FirstMatchRaces.Footman) ? FirstMatchGoal.PracticeStep.Gather : step;
        }

        // Spending or building something else can leave no way on: RESTART PRACTICE in the menu is the way out.
        string PracticeStuck()
        {
            var task = PracticeTask();
            if (task == FirstMatchGoal.PracticeStep.Build && !practice.HasBarracks)
            {
                if (MatchView.Bank(0, 1) < FirstMatchPlacement.WoodCost(FirstMatchRaces.Barracks)) return "Not enough wood. Tap MENU to restart.";
                if (MatchView.Bank(0, 2) < FirstMatchPlacement.StoneCost(FirstMatchRaces.Barracks)) return "Not enough stone. Tap MENU to restart.";
            }
            if (task == FirstMatchGoal.PracticeStep.Recruit && practice.FootmenCommitted < FirstMatchGoal.Practice.FootmenNeeded &&
                PopulationLimit(0) - MatchView.Used(0) - MatchView.Reserved(0) < FirstMatchTroops.Pop(FirstMatchRaces.Footman))
                return "No room left. Tap MENU to restart.";
            return null;
        }

        MatchUnit UnattendedBarracks()
        {
            var site = state.buildings.Find(b => b.team == 0 && b.hp > 0 && b.kind == FirstMatchRaces.Barracks);
            if (site == null || site.order == "Ready") return null;
            foreach (var u in state.units)
                if (u.team == 0 && u.hp > 0 && FirstMatchSimulation.IsWorker(u) && FirstMatchPlacement.WorkSites(state, u.id).Contains(site.id))
                    return null;
            return site;
        }

        bool PracticeArmySelected()
        {
            var chosen = FirstMatchSelection.Current(selectedGroup, selected);
            foreach (int id in FirstMatchGroup.Army(state))
                if (!chosen.Contains(id)) return false;
            return true;
        }

        string PracticeWords()
        {
            if (practiceSpot == PracticeSpot.SmallMap) return desktopInput ? "Click the small map." : "Tap the small map.";
            if (practiceSpot == PracticeSpot.MapButton) return overviewOpen ? "Close the map." : "Tap MAP.";
            var stuck = PracticeStuck();
            if (stuck != null) return stuck;
            var task = PracticeTask();
            if (placing.Active)
                return task == FirstMatchGoal.PracticeStep.Build && placing.Kind == FirstMatchRaces.Barracks && !practice.HasBarracks
                    ? desktopInput ? "Click the mark to build." : "Press the mark, lift to build." : "Tap STOP BUILDING.";
            if (sheet != SheetKind.None && sheet != (task == FirstMatchGoal.PracticeStep.Recruit ? SheetKind.Recruit : task == FirstMatchGoal.PracticeStep.Build ? SheetKind.Build : SheetKind.None))
                return "Close this list.";
            switch (task)
            {
                case FirstMatchGoal.PracticeStep.Gather:
                    return practice.Step != FirstMatchGoal.PracticeStep.Recruit ? "Send a worker to the mine."
                        : practice.GatheringGold ? "Wait for more gold." : "Send a worker to the mine.";
                case FirstMatchGoal.PracticeStep.Build:
                    if (!practice.HasBarracks) return "Build a Barracks.";
                    return UnattendedBarracks() != null ? "Send a Peasant to the Barracks." : "Your Barracks is being built.";
                case FirstMatchGoal.PracticeStep.Recruit:
                    return practice.FootmenCommitted >= FirstMatchGoal.Practice.FootmenNeeded ? "Wait for your Footmen." : "Train five Footmen.";
                case FirstMatchGoal.PracticeStep.WarCry:
                    return "Use your hero's War Cry.";
                default:
                    return PracticeArmySelected() ? "Find and destroy the camp." : "Select your army.";
            }
        }

        Rect PracticeMark(HudLayout h)
        {
            practiceSpot = PracticeSpot.Plain;
            practiceMarkUnit = 0;
            var task = PracticeTask();
            if (task == FirstMatchGoal.PracticeStep.Gather && practice.GatheringGold && sheet == SheetKind.None && !placing.Active && !overviewOpen ||
                task == FirstMatchGoal.PracticeStep.Recruit && practice.FootmenCommitted >= FirstMatchGoal.Practice.FootmenNeeded && sheet == SheetKind.None && !placing.Active && !overviewOpen)
                return default;
            if (overviewOpen) return PracticeMapButton(h);
            if (placing.Active)
            {
                if (task != FirstMatchGoal.PracticeStep.Build || placing.Kind != FirstMatchRaces.Barracks || practice.HasBarracks || PracticeStuck() != null)
                    return PracticeCardButton(h, FirstMatchCommandCard.StopBuilding);
                return PracticeBuildGround(h);
            }
            if (PracticeStuck() != null)
            {
                practiceSpot = PracticeSpot.Restart;
                return h.Menu;
            }
            if (sheet != SheetKind.None) return PracticeSheetMark(h, task);
            if (EconomyShown) return default;

            switch (task)
            {
                case FirstMatchGoal.PracticeStep.Gather:
                    if (!FreeWorkerSelected()) return PracticeWorker(h);
                    FirstMatchSimulation.DepositFor(state, 0, 0, out int mineX, out int mineY);
                    return PracticeWorldTarget(h, mineX, mineY, 48);
                case FirstMatchGoal.PracticeStep.Build:
                    if (practice.HasBarracks)
                    {
                        var site = UnattendedBarracks();
                        return site == null ? default : SelectedWorkers().Length > 0 ? PracticeWorldTarget(h, site.x, site.y, 56) : PracticeWorker(h);
                    }
                    var build = PracticeCardButton(h, FirstMatchCommandCard.Build);
                    return build.width > 0 ? build : PracticeWorker(h);
                case FirstMatchGoal.PracticeStep.Recruit:
                    return PracticeCardOrDeselect(h, FirstMatchCommandCard.Recruit);
                case FirstMatchGoal.PracticeStep.WarCry:
                    var cry = PracticeCardButton(h, FirstMatchCommandCard.WarCry);
                    if (cry.width > 0) return cry;
                    var hero = state.units.Find(u => u.team == 0 && u.hp > 0 && FirstMatchRaces.RoleOf(u.kind) == Role.Vanguard);
                    if (hero == null) return default;
                    var mark = PracticeUnit(h, hero, 48);
                    return mark.width > 0 ? mark : PracticeCamera(h, hero.x, hero.y);
                default:
                    return PracticeCampMark(h);
            }
        }

        bool FreeWorkerSelected()
        {
            foreach (int id in SelectedWorkers())
                if (Find(id)?.order != "Build") return true;
            return false;
        }

        // AI-107e: the hero may stand behind a Footman, so a tap inside the mark picks the marked unit. Practice only.
        MatchUnit PracticeTapUnit(Vector2 screen)
        {
            if (practice == null || !ReferenceEquals(practiceOwner, state) || practice.Complete || gameCamera == null) return null;
            var h = Hud();
            var mark = PracticeMark(h);
            return practiceMarkUnit > 0 && h.ToPixels(mark).Contains(screen) ? Find(practiceMarkUnit) : null;
        }

        Rect PracticeSheetMark(HudLayout h, FirstMatchGoal.PracticeStep task)
        {
            if (sheet == SheetKind.Build)
            {
                if (task != FirstMatchGoal.PracticeStep.Build || practice.HasBarracks)
                    return PracticeCardButton(h, FirstMatchCommandCard.Build);
                var layout = FirstMatchSheet.Compute(h, sheet);
                if (buildInfoKind == FirstMatchRaces.Barracks)
                    return FirstMatchSheet.TileReason(state, buildInfoKind).Length == 0 ? layout.Build : default;
                var kinds = FirstMatchSheet.BuildKinds(FirstMatchRaces.RaceOf(state, 0));
                int index = System.Array.IndexOf(kinds, FirstMatchRaces.Barracks);
                return index >= 0 ? layout.Rows[index] : default;
            }

            if (sheet != SheetKind.Recruit) return FirstMatchSheet.Compute(h, sheet).Close;
            if (task != FirstMatchGoal.PracticeStep.Recruit || practice.FootmenCommitted >= FirstMatchGoal.Practice.FootmenNeeded)
                return PracticeCardButton(h, FirstMatchCommandCard.Recruit);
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

        Rect PracticeMapButton(HudLayout h)
        {
            practiceSpot = PracticeSpot.MapButton;
            return FirstMatchHud.AwarenessSlot(AwarenessButtons(h), 1);
        }

        // The thing to reach is off the screen: mark its spot on the small map, or the MAP button where there is none.
        Rect PracticeCamera(HudLayout h, int x, int y)
        {
            if (BigMinimapShown(h))
            {
                var map = MiniRect(MiniInner(h.MiniBig));
                var view = miniView.width > 0 ? miniView : new Rect(0, 0, W, H);
                const float size = 24f;
                float px = map.x + (x + .5f - view.x) / view.width * map.width, py = map.yMax - (y + .5f - view.y) / view.height * map.height;
                practiceSpot = PracticeSpot.SmallMap;
                return new Rect(Mathf.Clamp(px - size / 2, map.x, map.xMax - size), Mathf.Clamp(py - size / 2, map.y, map.yMax - size), size, size);
            }
            return placing.Active && StopInRow ? default : PracticeMapButton(h);
        }

        Rect PracticeSquare(HudLayout h, Vector2 pixel, float size)
        {
            if (IsHud(pixel)) return default;
            float x = pixel.x / h.Scale, y = h.Height - pixel.y / h.Scale;
            if (x < h.InsetL || x > h.Width - h.InsetR || y < h.Top.yMax || y > h.Bottom.y) return default;
            // A target partly past the edge of the land keeps its mark, moved in.
            return new Rect(Mathf.Clamp(x - size / 2, h.InsetL, h.Width - h.InsetR - size), Mathf.Clamp(y - size / 2, h.Top.yMax, h.Bottom.y - size), size, size);
        }

        Rect PracticeGround(HudLayout h, int x, int y, float size)
        {
            var p = gameCamera.WorldToScreenPoint(new Vector3(x, .4f, y));
            return p.z <= 0 ? default : PracticeSquare(h, p, size);
        }

        // A unit's mark stands on the middle of its drawing, and a tap inside it picks that unit.
        Rect PracticeUnit(HudLayout h, MatchUnit u, float size)
        {
            Rect mark = default;
            if (views.TryGetValue(u.id, out var v) && v != null && v.activeInHierarchy)
            {
                var art = v.transform.Find("painted sprite");
                var sr = art != null ? art.GetComponent<SpriteRenderer>() : null;
                if (sr != null && sr.sprite != null) mark = PracticeSquare(h, FirstMatchTapPick.BoundsRect(gameCamera, sr).center, size);
            }
            if (mark.width <= 0) mark = PracticeGround(h, u.x, u.y, size);
            if (mark.width > 0) practiceMarkUnit = u.id;
            return mark;
        }

        Rect PracticeWorldTarget(HudLayout h, int x, int y, float size)
        {
            var mark = PracticeGround(h, x, y, size);
            return mark.width > 0 ? mark : PracticeCamera(h, x, y);
        }

        // An idle worker first, so the one already mining is left alone; a builder last.
        Rect PracticeWorker(HudLayout h)
        {
            MatchUnit any = null;
            for (int pass = 0; pass < 3; pass++)
                foreach (var u in state.units)
                {
                    if (u.team != 0 || u.hp <= 0 || !FirstMatchSimulation.IsWorker(u)) continue;
                    if ((u.order == "Idle" ? 0 : u.order != "Build" ? 1 : 2) != pass) continue;
                    any ??= u;
                    var mark = PracticeUnit(h, u, 38);
                    if (mark.width > 0) return mark;
                }
            if (h.Idle.width > 0 && FirstMatchViewBridge.IdleWorkers(MatchView).Length > 0) return h.Idle;
            return any == null ? default : PracticeCamera(h, any.x, any.y);
        }

        // Where to press so the Barracks is accepted. On a touch screen the silhouette stands above the finger (AI-432), so the mark
        // is the finger's place and the building goes above it. The spot with the most room around the press wins, also for a player
        // who drags the silhouette onto the mark itself.
        Rect PracticeBuildGround(HudLayout h)
        {
            var workers = SelectedWorkers();
            if (workers.Length == 0) return default;
            float lift = desktopInput ? 0f : FingerLift * h.Scale, slack = 14f * h.Scale;
            Rect best = default;
            int bestScore = -1;
            for (int ring = 0; ring <= 5 && bestScore < 5; ring++)
                for (int y = (int)PracticePad - ring; y <= PracticePad + ring && bestScore < 5; y++)
                    for (int x = (int)PracticeHome - ring; x <= PracticeHome + ring && bestScore < 5; x++)
                    {
                        if (Mathf.Max(Mathf.Abs(x - PracticeHome), Mathf.Abs(y - PracticePad)) != ring ||
                            FirstMatchPlacement.Check(state, FirstMatchRaces.Barracks, x, y).Length != 0) continue;
                        var p = gameCamera.WorldToScreenPoint(new Vector3(x, 0, y));
                        var finger = new Vector2(p.x, p.y - lift);
                        var mark = p.z <= 0 ? default : PracticeSquare(h, finger, 42);
                        // The press is judged at the middle of the mark, so a mark moved in from the edge does not count.
                        if (mark.width == 0 || (h.ToPixels(mark).center - finger).sqrMagnitude > 4f || !PracticePress(finger, out int cx, out int cy) || cx != x || cy != y) continue;
                        var worker = Find(FirstMatchPlacement.PickWorker(state, workers, x, y));
                        if (worker == null || FirstMatchTerrain.WorkerDistance(state, worker, x, y) < 0) continue;
                        int score = 0;
                        if (PracticeLegal(finger)) score++;
                        foreach (var off in new[] { Vector2.left, Vector2.right, Vector2.up, Vector2.down })
                            if (PracticePress(finger + off * slack, out int ox, out int oy) && FirstMatchPlacement.Check(state, FirstMatchRaces.Barracks, ox, oy).Length == 0) score++;
                        if (score > bestScore) { best = mark; bestScore = score; }
                    }
            return bestScore >= 0 ? best : PracticeCamera(h, (int)PracticeHome, (int)PracticePad);
        }

        // The cell a press at this screen point builds on: the same lift and ground ray as PlaceFinger and the world tap.
        bool PracticePress(Vector2 finger, out int x, out int y)
        {
            x = y = 0;
            var at = desktopInput ? finger : PlaceSpot(finger);
            if (IsHud(finger) || IsHud(at) || !GroundHit(gameCamera.ScreenPointToRay(at), out var hit)) return false;
            x = Mathf.RoundToInt(hit.point.x); y = Mathf.RoundToInt(hit.point.z);
            return true;
        }

        bool PracticeLegal(Vector2 pixel) => GroundHit(gameCamera.ScreenPointToRay(pixel), out var hit) &&
            FirstMatchPlacement.Check(state, FirstMatchRaces.Barracks, Mathf.RoundToInt(hit.point.x), Mathf.RoundToInt(hit.point.z)).Length == 0;

        Rect PracticeCampMark(HudLayout h)
        {
            // Anything less than the whole army goes back to the ARMY button, so one soldier is never sent alone.
            if (!PracticeArmySelected())
                return ArmyShortcutCount() > 0 ? ArmyShortcutRect(h) : PracticeCardOrDeselect(h, FirstMatchCommandCard.Army);
            MatchUnit lead = null;
            foreach (int id in FirstMatchSelection.Current(selectedGroup, selected))
            {
                var u = Find(id);
                if (u != null && u.team == 0 && u.hp > 0 && (lead == null || u.x > lead.x)) lead = u;
            }
            if (lead == null) return default;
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
                        FirstMatchTerrain.IsPassable(state, x, y) && !OwnUnitBeside(x, y))
                    {
                        var mark = PracticeGround(h, x, y, 38);
                        if (mark.width > 0) return mark;
                    }
                }
            return PracticeGround(h, lead.x, lead.y, 38).width > 0
                ? PracticeCamera(h, Mathf.Min(lead.x + 6, approachX), roadY) : PracticeCamera(h, lead.x, lead.y);
        }

        // A mark on the ground never stands on a soldier: a tap there would select that one instead of walking the army.
        bool OwnUnitBeside(int x, int y) =>
            state.units.Exists(u => u.team == 0 && u.hp > 0 && Mathf.Abs(u.x - x) <= 1 && Mathf.Abs(u.y - y) <= 1);
    }
}

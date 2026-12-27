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
        GUIStyle goalStyle;

        IMatchCommandSink Watched(IMatchCommandSink inner)
        {
            if (orderWatch == null || !ReferenceEquals(orderWatch.Inner, inner)) orderWatch = new FirstMatchOrderWatch(inner, () => { goal.Ordered(state); CountOrder(); });
            return orderWatch;
        }

        // AI-460: what the player has done a few times needs no more teaching lines.
        void CountOrder()
        {
            if (!Application.isPlaying) return;
            FirstMatchHudTidy.Did(placing.Active ? "place" : "order");
            if (armed.Length > 0) FirstMatchHudTidy.Did("arm");
        }

        void GoalFrame() => goal.Frame(state, Time.unscaledDeltaTime, !paused && !menuOpen && sheet == SheetKind.None && !overviewOpen && !goalWaits);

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
                float nudge = 4f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)), rad = angle * Mathf.Deg2Rad;
                GUI.DrawTexture(new Rect(arrow.x + Mathf.Cos(rad) * nudge, arrow.y + Mathf.Sin(rad) * nudge, arrow.width, arrow.height), chevronArt[step]);
            }
            GUI.color = before;
        }
    }
}

using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public struct RecruitRow
    {
        public string kind, locked; // locked: "" or the reason in few words
        public int waiting;
        public List<int> producers; // the finished own producers that can train the kind, ascending id
    }

    // AI-125: the one production sheet (Phaser client/global-production.ts). Pure parts: the rows, the lock reasons, the spread and the layout.
    public static class FirstMatchRecruit
    {
        public const int Batch = 5;
        public const float LockedTone = .5f;
        // AI-457: soldiers (cheapest first), then siege, then workers, scout and ships, heroes last. Within a group after price: this order.
        static readonly Role[] Order = { Role.Blade, Role.Polearm, Role.Ranged, Role.Marksman, Role.Heavy, Role.Support, Role.Siege, Role.Worker, Role.Scout, Role.Transport, Role.Warship, Role.Vanguard, Role.Pathfinder };
        static int Group(Role role) => role == Role.Vanguard || role == Role.Pathfinder ? 3 : role == Role.Worker || role == Role.Scout || role == Role.Transport || role == Role.Warship ? 2 : role == Role.Siege ? 1 : 0;

        // Every unit the player's race can train, in a fixed order; a row that cannot be trained now carries its one-line reason. `queue`: a producer's queued kinds.
        public static List<RecruitRow> Rows(MatchState s, System.Func<MatchUnit, string[]> queue)
        {
            var race = FirstMatchRaces.RaceOf(s, FirstMatchRaces.PlayerTeam);
            var own = Own(s);
            var queues = new Dictionary<int, string[]>();
            foreach (var p in own) queues[p.id] = queue(p);
            bool hero = s.units.Exists(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchRaces.IsHero(u.kind));
            foreach (var q in queues.Values) foreach (var k in q) hero |= FirstMatchRaces.IsHero(k);
            var rows = new List<RecruitRow>(); var rank = new List<int>();
            int team = FirstMatchRaces.PlayerTeam, free = FirstMatchSimulation.PopulationLimit(s, team) - s.used[team] - s.reserved[team];
            string next = null; // AI-527: a mission shows one closed unit, the next to open
            if (FirstMatchMissions.Is(s))
            {
                var panel = new List<string>();
                foreach (var role in Order) { var k = FirstMatchRaces.Kind(race, role); if (!string.IsNullOrEmpty(k) && !FirstMatchRaces.IsHero(k)) panel.Add(k); } // the campaign chooses the hero
                next = FirstMatchMissions.NextToOpen(s, d => d.units, panel);
            }
            for (int n = 0; n < Order.Length; n++)
            {
                var role = Order[n];
                var kind = FirstMatchRaces.Kind(race, role);
                if (string.IsNullOrEmpty(kind)) continue;
                var stats = FirstMatchRaces.Of(kind);
                if (!stats.IsTrainable || stats.Producer == null) continue;
                var row = new RecruitRow { kind = kind, locked = "", producers = new List<int>() };
                bool closed = !FirstMatchMissions.TrainOpen(s, team, kind);
                if (closed && kind != next) continue;
                if (closed) row.locked = "Opens later in the campaign";
                else foreach (var p in own)
                {
                    foreach (var k in queues[p.id]) if (k == kind) row.waiting++;
                    if (Ready(p) && FirstMatchTroops.Trains(s, p, kind)) row.producers.Add(p.id);
                }
                var building = FirstMatchRaces.Kind(race, stats.Producer.Value);
                if (closed) { }
                else if (row.producers.Count == 0) row.locked = own.Exists(p => p.kind == building) ? "Finish the " + building : "Needs " + building;
                else if (FirstMatchRaces.IsHero(kind) && !FirstMatchMissions.HeroReturns(s, team, kind) && FirstMatchProgression.HallLevel(s, FirstMatchRaces.PlayerTeam) < FirstMatchProgression.MaxHallLevel) row.locked = "Needs Hall level " + FirstMatchProgression.MaxHallLevel;
                else if (FirstMatchRaces.IsHero(kind) && hero) row.locked = "One hero at a time";
                else if (row.producers.TrueForAll(id => queues[id].Length >= FirstMatchTroops.QueueLimit)) row.locked = "Queue full";
                else if (s.bank[team * 3] < FirstMatchTroops.GoldCost(kind)) row.locked = "Not enough gold";
                else if (s.bank[team * 3 + 1] < FirstMatchTroops.UnitWood(kind)) row.locked = "Not enough wood";
                else if (FirstMatchTroops.Pop(kind) > free) row.locked = "Population full";
                // group, then price (gold and wood), then role order
                int key = (Group(role) * 100000 + FirstMatchTroops.GoldCost(kind) + FirstMatchTroops.UnitWood(kind)) * 100 + n, at = 0;
                while (at < rank.Count && rank[at] < key) at++;
                rank.Insert(at, key); rows.Insert(at, row);
            }
            return rows;
        }

        static bool Ready(MatchUnit p) => FirstMatchSimulation.IsHeadquarters(p) || p.order == "Ready";
        static List<MatchUnit> Own(MatchState s)
        {
            var list = s.units.FindAll(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));
            list.AddRange(s.buildings.FindAll(b => b.team == FirstMatchRaces.PlayerTeam && b.hp > 0));
            list.Sort((a, b) => a.id.CompareTo(b.id));
            return list;
        }

        // One producer id per ordered unit: always the shortest queue (ties: lower id), counting the orders already planned. A full set still
        // gets the order, so the rules refuse it with their own reason.
        public static int[] Spread(IList<int> producers, IList<int> queued, int amount)
        {
            var count = new List<int>(queued); var plan = new int[producers.Count == 0 ? 0 : amount];
            for (int n = 0; n < plan.Length; n++)
            {
                int best = 0;
                for (int i = 1; i < producers.Count; i++) if (count[i] < count[best]) best = i;
                plan[n] = producers[best]; count[best]++;
            }
            return plan;
        }

        // Docked on the command bar, at most half the screen high. Title = the heading, Body = the scrolling list.
        public static SheetLayout Layout(HudLayout h)
        {
            var l = new SheetLayout();
            float fu = FirstMatchHud.FontUnits(h.CssScale), inner = h.Width - h.InsetL - h.InsetR, w = Mathf.Min(inner - 12, h.Wide(420));
            float high = Mathf.Min(h.Height * (h.ShortWide ? 1f : .5f), h.Bottom.y - h.Top.yMax - 4), title = fu * 1.6f;
            l.Panel = new Rect(h.InsetL + (inner - w) * .5f, h.Bottom.y - high, w, high);
            l.Title = new Rect(l.Panel.x + 8, l.Panel.y + 3, w - 16, title);
            l.Body = new Rect(l.Panel.x + 4, l.Title.yMax + 2, w - 8, l.Panel.yMax - l.Title.yMax - 5);
            return l;
        }
        public static int Lines(bool does, bool locked) => does || locked ? 3 : 2; // AI-483: name, what it does, price (and why not)
        public const float RowGap = 4f, PlusInset = 2f; // AI-488: +5 flush with the row lost its right edge in large text
        public static float RowHeight(HudLayout h) => Mathf.Max(h.ControlH, FirstMatchHud.FontUnits(h.CssScale) * 3.6f);
        public static float MaxScroll(HudLayout h, int rows) => Mathf.Max(0f, rows * (RowHeight(h) + RowGap) - RowGap - Layout(h).Body.height);
        public static Rect Row(HudLayout h, int n, float scroll) { var b = Layout(h).Body; return new Rect(b.x, b.y + n * (RowHeight(h) + RowGap) - scroll, b.width - 6, RowHeight(h)); }
        // AI-502: the keep training switch is the picture at the left of the row, a full button. A third button beside +1 and +5 would leave
        // the words about 100 px on a 320 px phone; the picture's place costs them about 15.
        public static Rect Switch(HudLayout h, Rect row) => new Rect(row.x + PlusInset, row.y + (row.height - h.ControlH) * .5f, h.ControlH, h.ControlH);
        // AI-475: a tap anywhere on a row trains one; +5 trains five (never a hero). `row` must hold the point.
        public static int TapAmount(HudLayout h, Rect row, Vector2 at, bool hero) => !hero && Plus(h, row, true).Contains(at) ? Batch : 1;
        public static Rect Plus(HudLayout h, Rect row, bool five) => new Rect(row.xMax - PlusInset - (five ? h.ControlH : h.ControlH * 2 + RowGap), row.y + (row.height - h.ControlH) * .5f, h.ControlH, h.ControlH);
    }

    public sealed partial class FirstMatchRuntime
    {
        float recruitScroll; bool recruitFinger, recruitDragged; Vector2 recruitStart, recruitLast; // presentation only
        int trainFit = 14; // the font of the unit button being drawn

        List<RecruitRow> RecruitRows() => FirstMatchRecruit.Rows(state, p => QueueOf(p, out _));

        // Editor, Android and desktop input; a Web touch arrives through the card's browser bridge (BeginCardTouch).
        void RecruitInput()
        {
            MissionOpenedNotice(); // AI-527: called every frame
            if (sheet != SheetKind.Recruit) { recruitFinger = false; return; }
            if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began) RecruitDown(t.position);
                else if (t.phase == TouchPhase.Canceled || Input.touchCount > 1) recruitFinger = false;
                else if (t.phase == TouchPhase.Ended) RecruitUp(t.position);
                else RecruitMove(t.position);
                return;
            }
            if (Time.unscaledTime - lastTouch <= TouchMouseQuiet) return;
            var point = (Vector2)Input.mousePosition;
            if (Input.GetMouseButtonDown(0)) RecruitDown(point);
            else if (Input.GetMouseButtonUp(0)) RecruitUp(point);
            else if (Input.GetMouseButton(0)) RecruitMove(point);
            var h = Hud();
            if (Input.mouseScrollDelta.y != 0 && h.ToPixels(FirstMatchRecruit.Layout(h).Panel).Contains(point))
                recruitScroll = Mathf.Clamp(recruitScroll - Input.mouseScrollDelta.y * FirstMatchRecruit.RowHeight(h), 0f, FirstMatchRecruit.MaxScroll(h, RecruitRows().Count));
        }

        bool RecruitDown(Vector2 pixel)
        {
            if (sheet != SheetKind.Recruit || state == null) return false;
            var h = Hud();
            if (!h.ToPixels(FirstMatchRecruit.Layout(h).Panel).Contains(pixel)) return false;
            recruitFinger = true; recruitDragged = false; recruitStart = recruitLast = pixel;
            return true;
        }

        void RecruitMove(Vector2 pixel)
        {
            if (!recruitFinger) return;
            var h = Hud();
            float slop = FirstMatchGesture.TouchSlopFromDpi(Screen.dpi);
            if (!recruitDragged && (pixel - recruitStart).sqrMagnitude <= slop * slop) return;
            recruitDragged = true;
            recruitScroll = Mathf.Clamp(recruitScroll + (pixel.y - recruitLast.y) / h.Scale, 0f, FirstMatchRecruit.MaxScroll(h, RecruitRows().Count));
            recruitLast = pixel;
        }

        void RecruitUp(Vector2 pixel)
        {
            if (!recruitFinger) return;
            RecruitMove(pixel); recruitFinger = false;
            if (recruitDragged || sheet != SheetKind.Recruit) return;
            var h = Hud();
            var at = new Vector2(pixel.x / h.Scale, h.Height - pixel.y / h.Scale);
            if (!FirstMatchRecruit.Layout(h).Body.Contains(at)) return;
            var rows = RecruitRows();
            for (int i = 0; i < rows.Count; i++)
            {
                var row = FirstMatchRecruit.Row(h, i, recruitScroll);
                if (KeepSwitchShown(rows[i]) && FirstMatchRecruit.Switch(h, row).Contains(at)) { ToggleKeep(rows[i].kind); return; } // AI-502: also on a greyed row
                if (rows[i].locked.Length > 0) continue;
                if (row.Contains(at)) { Recruit(rows[i].kind, FirstMatchRecruit.TapAmount(h, row, at, FirstMatchRaces.IsHero(rows[i].kind))); return; }
            }
        }

        // The ordinary Train orders, spread over the producers. One tap is enough, also at 300 g or more; only a hero keeps the second-tap confirm.
        void Recruit(string kind, int amount)
        {
            if (!SelectGate()) return;
            if (!MatchView.Supports((int)MatchCommandKind.Train)) { notice = FirstMatchViewBridge.NotAvailableNotice; toast.Show(notice, Time.unscaledTime); return; }
            var row = RecruitRows().Find(r => r.kind == kind);
            if (row.kind == null || row.locked.Length > 0) return;
            if (FirstMatchRaces.IsHero(kind) && !BuyConfirmed(kind, amount)) return;
            var queued = new List<int>();
            foreach (var id in row.producers) queued.Add(QueueOf(RecruitProducer(id), out _).Length);
            var plan = FirstMatchRecruit.Spread(row.producers, queued, amount);
            Debug.Log("AI125_RECRUIT kind=" + kind.Replace(' ', '_') + " amount=" + amount + " producers=" + string.Join(",", plan) + " tick=" + state.tick);
            SubmitTraining(plan, kind);
        }

        MatchUnit RecruitProducer(int id) => state.buildings.Find(b => b.id == id) ?? Find(id);

        // AI-483: the recruit list's line in the panel of a selected own soldier; left out when it does not fit at full size.
        void DrawUnitLine(HudLayout h, MatchUnit unit)
        {
            string does = FirstMatchUnitLines.Of(state, unit.team, unit.kind);
            if (does.Length == 0) return;
            var style = TileCostStyle(); int size = style.fontSize; var color = style.normal.textColor;
            style.fontSize = statusStyle.fontSize; style.normal.textColor = new Color(.945f, .765f, .46f);
            if (style.CalcSize(new GUIContent(does)).x <= h.SelLine3.width) GUI.Label(new Rect(h.SelLine3.x, h.SelLine2.y, h.SelLine3.width, h.SelLine2.height), does, style);
            style.fontSize = size; style.normal.textColor = color;
        }

        void DrawRecruitSheet(HudLayout h, SheetLayout l)
        {
            DrawFrame(l.Panel);
            var rows = RecruitRows();
            recruitScroll = Mathf.Clamp(recruitScroll, 0f, FirstMatchRecruit.MaxScroll(h, rows.Count));
            int queued = 0; foreach (var r in rows) queued += r.waiting;
            GUI.Label(l.Title, "RECRUIT" + (queued > 0 ? "  -  " + queued + " queued" : ""), titleStyle);
            GUI.BeginGroup(l.Body);
            float line = FirstMatchHud.FontUnits(h.CssScale) * 1.18f;
            for (int i = 0; i < rows.Count; i++)
            {
                var item = rows[i];
                var row = FirstMatchRecruit.Row(h, i, recruitScroll); row.x -= l.Body.x; row.y -= l.Body.y;
                if (row.yMax < 0 || row.y > l.Body.height) continue;
                bool locked = item.locked.Length > 0, hero = FirstMatchRaces.IsHero(item.kind);
                DrawPiece(row);
                var tone = GUI.color; if (locked) GUI.color = new Color(tone.r, tone.g, tone.b, tone.a * FirstMatchRecruit.LockedTone); // AI-457: greyed; the reason stays at full strength
                float icon = Mathf.Min(40f, row.height - 8);
                bool keeps = FirstMatchKeepTraining.IsOn(state, FirstMatchRaces.PlayerTeam, item.kind);
                if (KeepSwitchShown(item)) DrawKeepSwitch(h, FirstMatchRecruit.Switch(h, row), item.kind, keeps, tone);
                else DrawQueuePortrait(new Rect(row.x + (h.ControlH - icon - 4) * .5f, row.y + (row.height - icon - 12) * .5f, icon + 4, icon + 12), item.kind);
                int gold = FirstMatchTroops.GoldCost(item.kind), wood = FirstMatchTroops.UnitWood(item.kind);
                string cost = gold + "g" + (wood > 0 ? " " + wood + "w" : "");
                if (MatchView.Bank(0, 0) < gold || MatchView.Bank(0, 1) < wood) cost = "<color=#FFA78C>" + cost + "</color>";
                float x = row.x + h.ControlH + 6, width = (locked ? row.xMax - 4 : FirstMatchRecruit.Plus(h, row, false).x - 4) - x;
                string does = hero ? "" : FirstMatchUnitLines.Of(state, FirstMatchRaces.PlayerTeam, item.kind); // AI-483
                int lines = FirstMatchRecruit.Lines(does.Length > 0, locked); float y = row.y + (row.height - lines * line) * .5f;
                var nameStyle = TileNameStyle(); var costStyle = TileCostStyle(); int size = nameStyle.fontSize, small = costStyle.fontSize;
                nameStyle.fontSize = costStyle.fontSize = FirstMatchHud.FontUnits(h.CssScale); nameStyle.normal.textColor = new Color(1f, .941f, .8f);
                if (keeps) FitLabel(new Rect(x, y, width, line), item.kind + "  <color=#9BE37A>\u00b7  AUTO</color>", nameStyle);
                else GUI.Label(new Rect(x, y, width, line), item.kind, nameStyle);
                if (does.Length > 0) { y += line; costStyle.normal.textColor = new Color(.945f, .765f, .46f); FitLabel(new Rect(x, y, width, line), does, costStyle); }
                costStyle.normal.textColor = new Color(.831f, .78f, .686f);
                string price = cost + (item.waiting > 0 ? "  -  " + item.waiting + " queued" : "");
                y += line;
                GUI.Label(new Rect(x, y, width, line), price, costStyle);
                GUI.color = tone;
                if (locked)
                {
                    var why = TileLockStyle(); int lockSize = why.fontSize;
                    if (does.Length > 0) // a soldier's reason follows the price, so the row keeps its height
                    {
                        float after = costStyle.CalcSize(new GUIContent(price)).x;
                        why.fontSize = costStyle.fontSize;
                        FitLabel(new Rect(x + after, y, row.xMax - 4 - x - after, line), "  \u00b7  " + item.locked, why);
                    }
                    else GUI.Label(new Rect(x, y + line, width, line), item.locked, why);
                    why.fontSize = lockSize;
                }
                nameStyle.fontSize = size; costStyle.fontSize = small;
                if (locked) continue;
                GUI.Box(FirstMatchRecruit.Plus(h, row, false), "+1", buttonStyle);
                if (!hero) GUI.Box(FirstMatchRecruit.Plus(h, row, true), "+" + FirstMatchRecruit.Batch, buttonStyle);
            }
            GUI.EndGroup();
            float max = FirstMatchRecruit.MaxScroll(h, rows.Count);
            if (max <= 0) return; // the thumb of the list: there is more below or above
            float thumb = l.Body.height * l.Body.height / (l.Body.height + max);
            GUI.DrawTexture(new Rect(l.Body.xMax - 4, l.Body.y + (l.Body.height - thumb) * recruitScroll / max, 3, thumb), brassTexture);
        }
    }
}

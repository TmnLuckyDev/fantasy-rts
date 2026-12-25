using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-078: with nothing selected, a tap on a gold mine, quarry or forest the seat knows shows it in the selection panel.
    // Pure and presentation-only: reads the state, writes nothing, nothing is saved. An unknown deposit answers like empty ground.
    public static class FirstMatchDepositInfo
    {
        public const string Unlimited = "Does not run out", UnknownAmount = "Amount unknown", Gone = "Nothing left";

        public readonly struct Pick
        {
            public readonly int X, Y, Resource;
            public Pick(int x, int y, int resource) { X = x; Y = y; Resource = resource; }
        }

        public static string Name(int resource) => resource == 0 ? "GOLD MINE" : resource == 1 ? "FOREST" : "QUARRY";
        static string Word(int resource) => resource == 0 ? "gold" : resource == 1 ? "wood" : "stone";

        // Every deposit cell of the map; First Land has its six fixed ones.
        public static List<Pick> Sites(MatchState s)
        {
            var sites = new List<Pick>();
            if (FirstMatchTerrain.Of(s) == null)
            {
                sites.Add(new Pick(2, 9, 0)); sites.Add(new Pick(33, 9, 0)); sites.Add(new Pick(9, 18, 2));
                sites.Add(new Pick(26, 18, 2)); sites.Add(new Pick(2, 17, 1)); sites.Add(new Pick(33, 17, 1));
                return sites;
            }
            for (int y = 0; y < FirstMatchTerrain.Height(s); y++)
            for (int x = 0; x < FirstMatchTerrain.Width(s); x++)
            { int r = FirstMatchDeposits.TileResource(s, x, y); if (r >= 0) sites.Add(new Pick(x, y, r)); }
            return sites;
        }

        // A mine or quarry as AI-446 knows it (explored, or the own start one); a forest once explored.
        public static bool Known(MatchState s, Pick p) => p.Resource == 1 ? FirstMatchKnownDeposits.Explored(s, p.X, p.Y) : FirstMatchKnownDeposits.Known(s, p.X, p.Y);

        public static bool ClassicArt => !FirstMatchEnvArt.Available;

        // AI-450: does the drawing of a deposit dx, dy cells from the tapped cell (deposit minus tap) lie under the finger? The one hit
        // test of the info tap and of the gather tap. The drawings stand tall (higher y is up the screen): the deposit is at most two
        // cells below the tap. The classic mine and quarry are about four cells wide and reach two cells below their cell too.
        public static bool Covers(int dx, int dy, bool classicSite) =>
            classicSite ? dx >= -2 && dx <= 2 && dy >= -2 && dy <= 2 : dx >= -1 && dx <= 1 && dy >= -2 && dy <= 1;

        // The known deposit under a tap. The nearest wins; a forest below the tapped cell, which a gather tap never takes, yields to a
        // mine or quarry drawn under the finger.
        public static bool TryPick(MatchState s, IReadOnlyList<Pick> sites, int x, int y, out Pick pick, bool? classic = null)
        {
            bool old = classic ?? ClassicArt;
            pick = default; int best = int.MaxValue;
            foreach (var p in sites)
            {
                int dx = p.X - x, dy = p.Y - y;
                if (!Covers(dx, dy, old && p.Resource != 1)) continue;
                int d = dx * dx + dy * dy + (p.Resource == 1 && dy < 0 ? 100 : 0);
                if (d < best && Known(s, p)) { best = d; pick = p; }
            }
            return best != int.MaxValue;
        }

        // The amounts the seat has had in sight, for a deposit it can no longer see. Not saved: after a load there is no number.
        public sealed class Memory
        {
            readonly Dictionary<int, int> seen = new Dictionary<int, int>();
            public void Reset() => seen.Clear();
            public void Observe(MatchState s, IReadOnlyList<Pick> sites)
            {
                foreach (var p in sites)
                    if (FirstMatchDeposits.Inspect(s, p.Resource, p.X, p.Y, out int left)) seen[FirstMatchDeposits.Key(p.X, p.Y)] = left;
            }
            public bool TryGet(Pick p, out int left) => seen.TryGetValue(FirstMatchDeposits.Key(p.X, p.Y), out left);
        }

        // The amount line and its shorter wording. The number is the live one only while the cell is in sight.
        public static (string full, string compact) Amount(MatchState s, Pick p, Memory memory)
        {
            if (FirstMatchDeposits.Stock(s, p.Resource) == 0) return (Unlimited, "No limit");
            if (FirstMatchDeposits.Inspect(s, p.Resource, p.X, p.Y, out int now))
                return now == 0 ? (Gone, Gone) : (now + " " + Word(p.Resource) + " left", now + " left");
            return memory.TryGet(p, out int old) ? (old + " left when seen", old + " when seen") : (UnknownAmount, "Unknown");
        }

        // Own living workers on a gather order for this deposit (walking, working or carrying). A forest is many cells and the
        // workers sent there share the trees next to each other, so the touching cells count with the tapped one.
        public static int Gatherers(MatchState s, Pick p)
        {
            int count = 0, seat = FirstMatchKnownDeposits.SeatOf(s);
            foreach (var u in s.units)
            {
                if (u.hp <= 0 || u.team != FirstMatchRaces.PlayerTeam || u.order != "Gather" || u.resource != p.Resource || !FirstMatchSimulation.IsWorker(u)) continue;
                int x, y;
                if (u.harvestSite > 0) FirstMatchDeposits.Decode(u.harvestSite, out x, out y);
                else if (!FirstMatchDeposits.Tapped(s, u, out x, out y) &&
                    !(seat == u.team && u.cargo == 0 && FirstMatchDeposits.Limited(s, u.resource) && FirstMatchDeposits.Choose(s, u, out x, out y)))
                    FirstMatchSimulation.DepositFor(s, seat, u.resource, out x, out y); // the second player of a room starts in the other corner
                int reach = p.Resource == 1 ? 1 : 0;
                if (Math.Abs(x - p.X) <= reach && Math.Abs(y - p.Y) <= reach) count++;
            }
            return count;
        }

        public static (string full, string compact) Workers(int count) =>
            count == 0 ? ("No workers gathering", "0 gathering") : (count + (count == 1 ? " worker gathering" : " workers gathering"), count + " gathering");
    }

    public sealed partial class FirstMatchRuntime
    {
        const int DepositObserveTicks = 10;
        readonly FirstMatchDepositInfo.Memory depositMemory = new FirstMatchDepositInfo.Memory();
        List<FirstMatchDepositInfo.Pick> depositSites;
        MatchState depositState; // the match the sites, the memory and the pick belong to
        FirstMatchDepositInfo.Pick depositPick;
        bool depositPicked;
        int depositObserved;

        bool DepositShown => depositPicked && state != null && depositState == state && state.outcome.Length == 0
            && !FirstMatchSelection.Has(state, selectedGroup, selected) && siteSel <= 0 && enemySel <= 0;

        void ForgetDeposit()
        {
            depositPicked = false;
            presentation?.HideDepositMark();
        }

        // Once a frame, after SelectionUpkeep: any selection ends the deposit panel; the amounts in sight are remembered.
        void DepositUpkeep()
        {
            if (depositState != state)
            {
                depositState = state; depositSites = FirstMatchDepositInfo.Sites(state); depositMemory.Reset();
                depositObserved = -DepositObserveTicks; ForgetDeposit();
            }
            if (Math.Abs(state.tick - depositObserved) >= DepositObserveTicks)
            {
                depositObserved = state.tick;
                depositMemory.Observe(state, depositSites);
            }
            if (depositPicked && !DepositShown) ForgetDeposit();
            else if (depositPicked) presentation?.ShowDepositMark(depositPick.X, depositPick.Y, depositPick.Resource == 1);
        }

        // A tap or left click with nothing selected and no unit or building under it.
        bool TryShowDeposit(int x, int y)
        {
            DepositUpkeep();
            if (!FirstMatchDepositInfo.TryPick(state, depositSites, x, y, out var pick)) return false;
            depositPick = pick; depositPicked = true;
            depositMemory.Observe(state, depositSites);
            presentation?.ShowDepositMark(pick.X, pick.Y, pick.Resource == 1);
            notice = DepositName(pick.Resource) + ".";
            Debug.Log("AI078_DEPOSIT x=" + pick.X + " y=" + pick.Y + " resource=" + pick.Resource + " tick=" + state.tick);
            return true;
        }

        // A worker inside a gold mine is not drawn: it is not "under the finger", so the mine takes the tap.
        bool HiddenWorker(MatchUnit u) => u != null && u.team == FirstMatchRaces.PlayerTeam && views.TryGetValue(u.id, out var v) && v != null
            && v.transform.Find("painted sprite") is Transform art && art.TryGetComponent<SpriteRenderer>(out var r) && !r.enabled;

        bool DrawDepositInfo(HudLayout h)
        {
            if (!DepositShown) return false;
            var p = depositPick;
            if (h.Portrait.width > 0 && Event.current.type == EventType.Repaint)
            {
                bool orc = FirstMatchRaces.RaceOf(state, FirstMatchRaces.PlayerTeam) == FirstMatchRaces.Orc;
                GUI.DrawTexture(h.Portrait, orc ? orcPortraitWell : humanPortraitWell);
                DrawDepositPicture(new Rect(h.Portrait.x + 3, h.Portrait.y + 3, h.Portrait.width - 6, h.Portrait.height - 6), p.Resource);
            }
            string name = FirstMatchDepositInfo.Name(p.Resource);
            var amount = FirstMatchDepositInfo.Amount(state, p, depositMemory);
            var workers = FirstMatchDepositInfo.Workers(FirstMatchDepositInfo.Gatherers(state, p));
            FitFixed(h.SelLine1, statusStyle, name);
            FitFixed(h.SelLine2, statusStyle, amount.full, amount.compact);
            FitFixed(h.SelLine3, statusStyle, workers.full, workers.compact);
            return true;
        }

        void DrawDepositPicture(Rect r, int resource)
        {
            Texture texture; Rect uv;
            if (!FirstMatchEnvArt.Available || !FirstMatchEnvArt.Icon(resource, out texture, out uv))
            {
                var sprite = AshAndIronPresentation.Landmark(resource == 0 ? "mine-0" : resource == 1 ? "forest-0" : "quarry-0");
                if (sprite == null) return;
                texture = sprite.texture; var t = sprite.textureRect;
                uv = new Rect(t.x / texture.width, t.y / texture.height, t.width / texture.width, t.height / texture.height);
            }
            float w = uv.width * texture.width, hi = uv.height * texture.height, scale = Mathf.Min(r.width / w, r.height / hi);
            GUI.DrawTextureWithTexCoords(new Rect(r.center.x - w * scale * .5f, r.center.y - hi * scale * .5f, w * scale, hi * scale), texture, uv);
        }
    }
}

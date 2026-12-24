using System;
using System.Collections.Generic;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;

namespace AshAndIron.Game
{
    // AI-250a: the Runtime's side of the view seam. Everything here reads an IMatchView or writes an IMatchCommandSink and nothing else, so the same code serves the oracle
    // and the Quantum driver. Presentation only; no rule decision is made here. New file on purpose (the graphic overhaul edits the other Runtime files).
    public static class FirstMatchViewBridge
    {
        // ---- orders: the HUD still builds MatchCommand values with FirstMatchOrders.Of / Plan; the sink takes the plain MatchOrder of the same data ----
        public static MatchOrder OrderOf(MatchCommand c) => new MatchOrder((int)c.kind, c.ids, c.x, c.y, c.target, c.extra, c.x2, c.y2);

        public static void Submit(this IMatchCommandSink sink, MatchCommand c, Action<string, string> done = null) => sink.Submit(OrderOf(c), done);

        public static void SubmitBatch(this IMatchCommandSink sink, MatchCommand[] cmds, Action<OrderResult[]> done = null)
        {
            if (cmds == null || cmds.Length == 0) return;
            var orders = new MatchOrder[cmds.Length];
            for (int i = 0; i < orders.Length; i++) orders[i] = OrderOf(cmds[i]);
            sink.SubmitBatch(orders, done);
        }

        // ---- selection reads (the id lists of FirstMatchSelection, from the view) ----
        public static int[] IdleWorkers(IMatchView v) => Own(v, true);
        public static int[] Workers(IMatchView v) => Own(v, false);

        // Own living workers by ascending id; idleOnly keeps those with no job (a stopped worker holds still, so it counts as idle).
        static int[] Own(IMatchView v, bool idleOnly)
        {
            var ids = new List<int>();
            for (int i = 0; i < v.UnitCount; i++)
            {
                var u = v.Unit(i);
                if (u.Seat != FirstMatchRaces.PlayerTeam || u.Hp <= 0 || !FirstMatchRaces.IsWorker(u.Kind)) continue;
                if (idleOnly && u.Order != "Idle" && u.Order != "Stop") continue;
                ids.Add(u.Id);
            }
            ids.Sort();
            return ids.ToArray();
        }

        // ---- entity feed: what the entity views need from the view ----
        // Binary search of the id-ascending unit list.
        public static bool TryUnit(IMatchView v, int id, out ViewUnit unit)
        {
            int lo = 0, hi = v.UnitCount - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1; var u = v.Unit(mid);
                if (u.Id == id) { unit = u; return true; }
                if (u.Id < id) lo = mid + 1; else hi = mid - 1;
            }
            unit = default; return false;
        }

        // The render position of a unit whose adapter already smooths (Quantum): (Fx, Fy) in cell units. False for the oracle, whose presentation smooths (FirstMatchMotion).
        public static bool TrySmoothedPosition(IMatchView v, int id, out float x, out float y)
        {
            if (v.SmoothedPositions && TryUnit(v, id, out var u)) { x = u.Fx; y = u.Fy; return true; }
            x = y = 0f; return false;
        }

        // A MatchUnit shell for the entity views of a rule set with no MatchState: the fields the view carries, the rest at their defaults. AI-250b feeds it to
        // MakeEntity/UpdateEntity with next = (Fx, Fy) and progress 1 so no logical coordinate is ever written.
        public static MatchUnit Shell(ViewUnit v)
        {
            var u = new MatchUnit { id = v.Id, team = v.Seat, kind = v.Kind, x = v.X, y = v.Y, hp = v.Hp, order = v.Order, cargo = v.Cargo, cargoType = v.CargoType, cooldown = v.Cooldown, work = v.Work, resource = v.Resource, harvestSite = v.Site, targetX = v.TargetX, targetY = v.TargetY }; // AI-424: every unit keeps its target (a builder faces its site)
            if (FirstMatchRaces.HasElfAmbush(u.kind)) { u.ambushRevealedUntil = v.AmbushRevealedUntil; u.ambushWalking = v.AmbushWalking; } // AI-251: concealment on a view-fed state
            return u;
        }
        public static MatchUnit Shell(ViewBuilding v) => new MatchUnit { id = v.Id, team = v.Seat, kind = v.Kind, x = v.X, y = v.Y, hp = v.Hp, order = v.Order, work = v.Work, cooldown = v.Cooldown, queued = v.TrainingKinds?.Count ?? 0 };

        // ---- command card: grey what the active rule set cannot apply yet ----
        // The order a card button sends, as (MatchCommandKind, extra). False for buttons that send nothing (tabs, arming-only is handled by its order, selection, sheets that
        // only open). A button that arms (MOVE, ATTACK) is judged by the order the armed tap will send.
        public static bool OrderOfCard(string id, string unitAbility, out MatchCommandKind kind, out string extra)
        {
            kind = MatchCommandKind.Issue; extra = "";
            if (string.IsNullOrEmpty(id)) return false;
            if (unitAbility != null && unitAbility.Length > 0 && id == unitAbility) { kind = MatchCommandKind.AbilityCast; return true; }
            switch (id)
            {
                case FirstMatchCommandCard.Move: extra = "Move"; return true;
                case FirstMatchCommandCard.AttackMove: extra = "Advance"; return true;
                case FirstMatchCommandCard.Attack: extra = "Attack"; return true;
                case FirstMatchCommandCard.Stop: extra = "Stop"; return true;
                case FirstMatchCommandCard.Retreat: kind = MatchCommandKind.IssueGroup; extra = "Retreat"; return true;
                case FirstMatchCommandCard.Explore: extra = FirstMatchScout.ExploreOrder; return true;
                case FirstMatchCommandCard.Repair: extra = "Repair"; return true;
                case FirstMatchCommandCard.Gold: case FirstMatchCommandCard.Wood: case FirstMatchCommandCard.Stone: extra = "Gather"; return true;
                case FirstMatchCommandCard.Split: kind = MatchCommandKind.IssueGroup; extra = FirstMatchWorkers.Split; return true; // AI-369
                case FirstMatchCommandCard.BoardBtn: extra = FirstMatchFerry.BoardOrder; return true;
                case FirstMatchCommandCard.UnloadBtn: extra = FirstMatchFerry.UnloadOrder; return true;
                case FirstMatchCommandCard.RallyHere: case FirstMatchCommandCard.Rally: kind = MatchCommandKind.RallySet; return true;
                case FirstMatchCommandCard.Dismiss: case FirstMatchCommandCard.ConfirmDismiss: kind = MatchCommandKind.Dismiss; return true;
                case FirstMatchCommandCard.Demolish: case FirstMatchCommandCard.ConfirmDemolish: kind = MatchCommandKind.Demolish; return true;
                case FirstMatchCommandCard.AssignWorker: kind = MatchCommandKind.QueueBuild; return true;
                case FirstMatchCommandCard.Build: kind = MatchCommandKind.Build; return true;
                case FirstMatchCommandCard.Wall: kind = MatchCommandKind.BuildWallLine; return true;
                case FirstMatchCommandCard.Upgrade: kind = MatchCommandKind.UpgradeHall; return true;
                case FirstMatchCommandCard.Research: kind = MatchCommandKind.Research; return true;
                case FirstMatchCommandCard.FortressBtn: kind = MatchCommandKind.Research; extra = FirstMatchProgression.Fortress; return true;
                case FirstMatchCommandCard.UpgradeOne: kind = MatchCommandKind.UpgradeStructure; return true;
                case FirstMatchCommandCard.UpgradeAll: kind = MatchCommandKind.UpgradeAll; return true;
                case FirstMatchCommandCard.WarCry: case FirstMatchCommandCard.ArrowStorm: kind = MatchCommandKind.HeroCast; return true;
            }
            if (FirstMatchCommandCard.IsTrainId(id)) { kind = MatchCommandKind.Train; extra = FirstMatchCommandCard.TrainKind(id); return true; }
            if (FirstMatchCommandCard.IsBuildId(id)) { kind = MatchCommandKind.Build; extra = FirstMatchCommandCard.KindOf(id); return true; }
            return false;
        }

        // False only when the button sends an order the view reports as unsupported. The oracle answers true for everything, so its card is unchanged.
        public static bool CardAllowed(IMatchView v, string id, string unitAbility)
        {
            if (v == null || !OrderOfCard(id, unitAbility, out var kind, out var extra)) return true;
            return v.Supports((int)kind, extra);
        }

        public const string NotAvailableNotice = "That order is not available in this match yet.";

        // ---- OrderRejected events as HUD text; "" when the events hold none for this seat ----
        public static string RejectionNotice(IReadOnlyList<ViewEvent> events, int seat)
        {
            string text = "";
            if (events == null) return text;
            for (int i = 0; i < events.Count; i++)
            {
                var e = events[i];
                if (e.Kind == ViewEventKind.OrderRejected && e.Seat == seat) text = ReasonText(e.Label);
            }
            return text;
        }

        public static string ReasonText(string reason)
        {
            switch (reason)
            {
                case "not_yet": return NotAvailableNotice;
                case "foreign_id": return "That is not your unit.";
                case FirstMatchTroops.TrainTier: return "Reach Town Hall level 3 to train a hero.";
                case FirstMatchTroops.TrainHeroLimit: return "You can have one hero at a time.";
                case "match_ended": return FirstMatchHud.EndedNotice;
                case "ability_cooldown": return "Ability is on cooldown.";
                case "out_of_range": return "Out of range.";
                case "not_hero": return "Select your hero first.";
                case "hero_dead": return "The hero has fallen.";
                case "not_own_unit": return "Select your own unit first.";
                case "unit_dead": return "That unit has fallen.";
                case "no_ability": return "That unit has no ability.";
                case FirstMatchAbilities.NoWounded:
                case FirstMatchAbilities.NoTarget: return FirstMatchAbilities.Notice(reason);
                case FirstMatchCorpses.NoCorpse:
                case FirstMatchCorpses.Limit: return FirstMatchCorpses.Notice(reason);
                case "no_unit": case "no_id": case "actor": case "empty": return "Select a unit first.";
                case "unknown_order": case "bad_kind": case "bad_command": return "The rules do not know that order.";
                case "too_many_ids": return "Too many units in one order.";
                case FirstMatchBuildQueue.TooMany: return "A worker can queue at most 8 buildings.";
                case FirstMatchBuildQueue.Queued: return "That building is in another worker's queue.";
                case "worker": case "not_worker": return "Select a living worker to build.";
                case "no_foundation": return "Tap an unfinished building.";
                case "complete": return "That building is already complete.";
                case "has_builder": return "That building already has a builder.";
                case "unknown_kind": case "outside_map": case "unexplored": case "terrain": case "coast": case "too_close":
                case "unit_in_way": case "blocked_site": case "need_wood": case "need_stone": case "unreachable":
                    return FirstMatchSimulation.PlacementNotice(reason);
                default: return "Order refused" + (string.IsNullOrEmpty(reason) ? "." : " (" + reason + ").");
            }
        }
    }
}

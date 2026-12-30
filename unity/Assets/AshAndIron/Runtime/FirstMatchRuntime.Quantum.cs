using System;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    // AI-250b: a match whose rules run in an IMatchSession (the Quantum driver, "quantum") instead of FirstMatchSimulation. The Runtime keeps its MatchState as a SHADOW:
    // the map, races and settings of a normal start (terrain, minimap, card gating) with the units, buildings, bank, population and outcome refilled from the view each tick.
    // Step is never called on it and every order goes to the session's sink, so a cost or progression check read from the shadow is advisory; the rule validates and
    // answers with an OrderRejected event. The oracle path never touches this file's state (session stays null). Save, load and the autosave are oracle-only.
    public sealed partial class FirstMatchRuntime
    {
        IMatchSession session;
        int shadowTick = int.MinValue;
        bool centerOnBase; // AI-253a: a room match opens on the local player's own headquarters (the base of seat 1 is the far corner)

        // The backend the page asked for: ?backend=quantum in the URL, or -backend quantum on a desktop command line. "" = the oracle.
        public static string RequestedBackend()
        {
            try
            {
                var url = Application.absoluteURL; var q = string.IsNullOrEmpty(url) ? -1 : url.IndexOf('?');
                if (q >= 0) foreach (var kv in url.Substring(q + 1).Split('&')) { var p = kv.Split('='); if (p.Length == 2 && p[0] == "backend") return Uri.UnescapeDataString(p[1]).ToLowerInvariant(); }
                var a = Environment.GetCommandLineArgs();
                for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-backend") return a[i + 1].ToLowerInvariant();
            }
            catch { }
            return "";
        }

        void StopSession()
        {
            if (session == null) return;
            try { session.Stop(); } catch (Exception e) { Debug.LogWarning("AI250B_STOP " + e.Message); }
            session = null; matchView = null; sink = null; shadowTick = int.MinValue; InvalidateView(); stall.Reset();
            surrenderAsk = surrenderSent = roomMatch = false; if (flow != null) { flow.OnlineMatch = false; flow.SetRematchSession(null); }
        }

        // Called right after a normal start built `state`: when a registered backend was asked for, hand the match to it. False = stay on the oracle.
        bool StartSessionIfRequested(MatchSetup choice, MatchSettings settings)
        {
            if (flow != null && flow.PendingRoom != null) return AdoptRoom(flow.PendingRoom); // AI-253a: the lobby already holds a running room session
            var name = RequestedBackend(); if (name.Length == 0 || name == "oracle") return false;
            var s = MatchBackends.Create(name);
            if (s == null) { notice="Backend \""+name+"\" is not available in this build."; Debug.LogWarning("AI250B_BACKEND_MISSING "+name); return false; }
            var req = new MatchSessionRequest
            {
                Mode = MatchSessionMode.Local, Map = settings != null ? settings.map : "first-land", Race = choice.playerRace, Opponent = choice.opponentRace.Length > 0 ? choice.opponentRace : "",
                Difficulty = choice.difficulty, Progression = settings != null && settings.progression, PopulationCap = settings != null ? settings.populationCap : 0, Starting = settings != null ? settings.starting : null, Heroes = settings?.heroes, LocalSeat = 0, Loadout0 = FirstMatchKitScreen.Packed(choice.loadout0) // AI-301g
            };
            if (!s.Start(req)) { notice = s.Status.Length > 0 ? s.Status : "The match could not start."; return false; }
            session = s; matchView = s.View; sink = s.Sink; shadowTick = int.MinValue;
            state.units.Clear(); state.buildings.Clear(); // the oracle's opening units are not this match's: the first frame of the session fills them
            Array.Clear(state.humanVisibility, 0, state.humanVisibility.Length); // AI-251: unexplored until the session's first frame brings this seat's grid
            Debug.Log("AI250B_SESSION_STARTED backend=" + name + " map=" + req.Map + " race=" + req.Race);
            return true;
        }

        // AI-253a: the room session the lobby started (both players ready, a seat assigned) becomes the match. The shadow was built from the choice for this seat and the
        // view is already seen from this seat (seat 0 = me), so everything after this is the Local path.
        bool AdoptRoom(IRoomSession room)
        {
            session = room; matchView = room.View; sink = room.Sink; shadowTick = int.MinValue; centerOnBase = true; stall.Reset();
            state.units.Clear(); state.buildings.Clear();
            roomMatch = true; if (flow != null) { flow.OnlineMatch = true; flow.SetRematchSession(room as IRematchSession); }
            if (room is IRematchSession rematch)
            {
                FirstMatchSeatColour.SetRoomSeats(state, room.Setup, room.Slot, rematch.RoundNumber);
                if (rematch.RoundNumber > 0) presentation?.BuildWorld(room.Setup.Map);
            } // AI-270: the result screen of an online match
            FirstMatchKnownDeposits.SetSeat(state, room.Slot); // AI-446
            Array.Clear(state.humanVisibility, 0, state.humanVisibility.Length); // AI-251: unexplored until the first frame; nothing of the oracle start of the other corner stays lit
            Debug.Log("AI253A_SESSION_ADOPTED tag=" + RoomCodes.LogTag(room.RoomCode) + " slot=" + room.Slot + " host=" + (room.IsHost ? 1 : 0));
            return true;
        }

        // The result screen is over and the menu is back: leave the room (the other player sees it as a departure only after their own match has ended).
        void LeaveEndedSession() { if (session != null && flow != null && flow.SetupVisible && state != null && state.outcome.Length > 0) StopSession(); }

        void UpdateRematch()
        {
            if (flow == null || !flow.ResultVisible || !roomMatch || !(session is IRematchSession rematch)) return;
            session.Update(Time.unscaledDeltaTime);
            var next = rematch.TakeRematch();
            if (next == null) return;
            if (flow.LaunchRoom(next)) return;
            next.Stop();
            flow.Show();
        }

        // One rendered frame of a session match: the session clock, then the shadow, then the per-tick presentation hooks the oracle runs inside Tick().
        void SessionFrame()
        {
            session.Paused = paused && !OnlineMatch; // AI-270: an online match is never paused
            session.Update(Time.deltaTime);
            var v = MatchView;
            ConnectionFrame(Time.unscaledDeltaTime); // AI-470
            if (!session.Running) { LatchOutcome(v); if (state.outcome.Length == 0 && session.Status.Length > 0 && session.Status != "running" && session.Status != "starting" && session.Status != "ended") notice = session.Status; return; }
            if (v.Tick == shadowTick) { LatchOutcome(v); return; } // AI-270: a lost connection stops the ticks; the verified result can follow the predicted last tick
            shadowTick = v.Tick;
            FillShadow(state, v);
            StopStrayGatherers(); // AI-446
            if (centerOnBase)
            {
                var hall = state.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u));
                if (hall != null)
                {
                    CentreOnHome();
                    centerOnBase = false;
                    if (session is IRoomSession room && session is IRematchSession rematch)
                    {
                        FirstMatchSeatColour.Observe(state);
                        var id = rematch.MatchId == Guid.Empty ? "opening" : rematch.MatchId.ToString("N");
                        Debug.Log($"AI272_MATCH round={rematch.RoundNumber} id={id} seed={rematch.Seed} slot={room.Slot} race={room.Setup.RaceFor(room.Slot)} opponent={room.Setup.OtherRaceFor(room.Slot)} map={room.Setup.Map} hall={hall.x},{hall.y} colour={FirstMatchSeatColour.Of(0)} tick={v.Tick}");
                    }
                }
            }
            OnlineShowcaseTick();
            presentation?.ObserveCombat(state, true); // AI-251: true: unseen enemy buildings do not move decor
            attackAlert.Observe(state);
            ShowViewRejections();
            LatchOutcome(v);
        }

        // The shadow's lists and counters from the view. Pure copy; nothing is written back to the session.
        public static void FillShadow(MatchState s, IMatchView v)
        {
            s.tick = v.Tick;
            if (v is IMatchStatsView stats) CopyStats(s, stats);
            else CountDeliveries(s, v);
            RememberGone(s, v);
            for (int r = 0; r < 3; r++) { s.bank[r] = v.Bank(0, r); s.bank[3 + r] = v.Bank(1, r); }
            s.used[0] = v.Used(0); s.used[1] = v.Used(1); s.reserved[0] = v.Reserved(0); s.reserved[1] = v.Reserved(1);
            s.units.Clear(); s.buildings.Clear();
            s.buildQueue?.entries?.Clear();
            s.abilities?.timers?.Clear();
            if (s.heroes != null)
            {
                Array.Clear(s.heroes.ready, 0, s.heroes.ready.Length);
                Array.Clear(s.heroes.cry, 0, s.heroes.cry.Length);
            }
            s.ferry?.cargo?.Clear();
            s.ferry?.ship?.Clear();
            for (int i = 0; i < v.UnitCount; i++)
            {
                var unit = v.Unit(i);
                s.units.Add(FirstMatchViewBridge.Shell(unit));
                if (unit.ClassicHeroAbility && s.heroes != null)
                {
                    s.heroes.ready[unit.Seat] = unit.AbilityReadyAt;
                    s.heroes.cry[unit.Seat] = unit.AbilityActiveUntil;
                }
                else if (unit.AbilityReadyAt > 0)
                {
                    var abilities = s.abilities ?? (s.abilities = new MatchAbilities());
                    abilities.version = FirstMatchAbilities.Version;
                    abilities.timers.Add(new MatchAbilityTimer { unit = unit.Id, readyAt = unit.AbilityReadyAt, activeUntil = unit.AbilityActiveUntil });
                }
                if (unit.FerryPassengers != null)
                {
                    FirstMatchFerry.Ensure(s);
                    s.ferry.version = FirstMatchFerry.Version;
                    foreach (var passenger in unit.FerryPassengers)
                    {
                        var shell = FirstMatchViewBridge.Shell(passenger);
                        shell.team = unit.Seat;
                        s.ferry.cargo.Add(shell);
                        s.ferry.ship.Add(unit.Id);
                    }
                }
                if (unit.BuildQueueActive == 0) continue;
                var entry = new BuildQueueEntry { worker = unit.Id, active = unit.BuildQueueActive };
                if (unit.BuildQueueWaiting != null) entry.sites.AddRange(unit.BuildQueueWaiting);
                FirstMatchBuildQueue.Ensure(s).entries.Add(entry);
            }
            for (int i = 0; i < v.BuildingCount; i++) { var b = v.Building(i); (FirstMatchRaces.IsHeadquarters(b.Kind) ? s.units : s.buildings).Add(FirstMatchViewBridge.Shell(b)); } // the oracle keeps the headquarters in units
            s.units.Sort((x, y) => x.id.CompareTo(y.id));
            if (v is IMatchHallView halls)
            {
                var ours = halls.Hall(0);
                if (ours.Level > 0)
                {
                    s.settings.progression = ours.Enabled;
                    var progression = s.progression ?? FirstMatchProgression.Start(s);
                    for (int team = 0; team < 2; team++)
                    {
                        var hall = team == 0 ? ours : halls.Hall(team);
                        progression.hall[team] = hall.Level;
                        progression.hallLeft[team] = hall.Left;
                        progression.hallTotal[team] = hall.Total;
                    }
                }
            }
            if (v is IMatchBlocksView extra && extra.Blocks != null) FillBlocks(s, v, extra.Blocks);
            var fog = v.Visibility;
            if (fog != null && fog.Length == s.humanVisibility.Length) Array.Copy(fog, s.humanVisibility, fog.Length);
        }

        static void CopyStats(MatchState s, IMatchStatsView view)
        {
            var totals = FirstMatchStats.Ensure(s);
            totals.sinceTick = 0;
            for (int seat = 0; seat < 2; seat++)
            {
                var stats = view.Stats(seat);
                totals.gathered[seat * 3] = Math.Max(0, stats.Gold);
                totals.gathered[seat * 3 + 1] = Math.Max(0, stats.Wood);
                totals.gathered[seat * 3 + 2] = Math.Max(0, stats.Stone);
                totals.unitsTrained[seat] = Math.Max(0, stats.UnitsTrained);
                totals.troopsTrained[seat] = Math.Max(0, stats.TroopsTrained);
                totals.buildingsBuilt[seat] = Math.Max(0, stats.BuildingsBuilt);
                totals.buildingsRazed[seat] = Math.Max(0, stats.BuildingsRazed);
                totals.enemiesKilled[seat] = Math.Max(0, stats.EnemiesKilled);
                totals.unitsLost[seat] = Math.Max(0, stats.UnitsLost);
                totals.buildingsLost[seat] = Math.Max(0, stats.BuildingsLost);
            }
        }

        // AI-424: fallback for views without cumulative stats. A delivery needs a cleared load and a rising bank.
        static void CountDeliveries(MatchState s, IMatchView v)
        {
            if (s.stats?.gathered == null || s.stats.gathered.Length < 6) return;
            foreach (var was in s.units)
            {
                if (was.cargo <= 0 || was.team < 0 || was.team > 1 || was.cargoType < 0 || was.cargoType > 2) continue;
                if (v.Bank(was.team, was.cargoType) <= s.bank[was.team * 3 + was.cargoType]) continue;
                if (FirstMatchViewBridge.TryUnit(v, was.id, out var now) && now.Cargo == 0) s.stats.gathered[was.team * 3 + was.cargoType] += was.cargo;
            }
        }

        // AI-424: a session drops a destroyed building from its lists, while the combat effects (which still hold the last shell) tell a collapse from
        // a cancelled foundation by its hit points.
        static void RememberGone(MatchState s, IMatchView v)
        {
            var alive = new System.Collections.Generic.HashSet<int>();
            for (int i = 0; i < v.BuildingCount; i++) alive.Add(v.Building(i).Id);
            foreach (var b in s.buildings) if (b.order != "Building" && !alive.Contains(b.id)) b.hp = 0;
            foreach (var u in s.units) if (FirstMatchRaces.IsHeadquarters(u.kind) && !alive.Contains(u.id)) u.hp = 0;
        }

        // AI-424: the state blocks the presentation reads besides the two lists: arrows in flight, corpses, deposits, research, heroes, walls and rally
        // flags. Pure copy; the fog is applied where each of them is drawn.
        static void FillKits(MatchState s, ViewBlocks b)
        {
            var kits = s.kits ?? (s.kits = new MatchKits());
            kits.version = b.KitHero[0] != 0 || b.KitHero[1] != 0 ? FirstMatchKits.Version : 0;
            Array.Copy(b.KitHero, kits.hero, 2); Array.Copy(b.KitLearned, kits.learned, 2); Array.Copy(b.KitSkill, kits.skill, kits.skill.Length);
            Array.Copy(b.KitReady, kits.ready, kits.ready.Length); Array.Copy(b.KitUntil, kits.until, kits.until.Length); Array.Copy(b.KitData, kits.data, kits.data.Length);
            kits.burn = Array.IndexOf(kits.skill, FirstMatchKits.FirePot) >= 0 ? (int[])b.KitBurn.Clone() : null;
        }

        static void FillBlocks(MatchState s, IMatchView v, ViewBlocks b)
        {
            var missiles = FirstMatchMissiles.Ensure(s); missiles.list.Clear();
            s.keep.Clear(); s.keep.AddRange(b.Keep); // AI-502
            foreach (var m in b.Shots) missiles.list.Add(new MatchMissile { attacker = m.Attacker, team = m.Seat, target = m.Target, arrives = m.Arrives, kind = m.Kind });

            var corpses = s.corpses ?? (s.corpses = new MatchCorpses());
            corpses.version = FirstMatchCorpses.Version; corpses.list.Clear();
            foreach (var c in b.Corpses) corpses.list.Add(new MatchCorpse { id = c.Id, x = c.X, y = c.Y, expiresAt = c.ExpiresAt });

            corpses.summoned ??= new System.Collections.Generic.List<MatchSummon>();
            corpses.summoned.Clear();
            foreach (var m in b.Summons) corpses.summoned.Add(new MatchSummon { unit = m.Unit, until = m.Until });

            var deposits = FirstMatchDeposits.Ensure(s);
            if (deposits.keys.Length != b.TakenKeys.Count) { deposits.keys = new int[b.TakenKeys.Count]; deposits.taken = new int[b.TakenKeys.Count]; }
            b.TakenKeys.CopyTo(deposits.keys); b.Taken.CopyTo(deposits.taken);

            var progression = s.progression ?? FirstMatchProgression.Start(s);
            for (int team = 0; team < 2; team++)
                for (int line = 0; line < FirstMatchProgression.Lines; line++) progression.research[team * FirstMatchProgression.Lines + line] = b.Research[team * ViewBlocks.Lines + line];
            int fortress = (b.Research[ViewBlocks.Lines - 1] > 0 ? 1 : 0) | (b.Research[2 * ViewBlocks.Lines - 1] > 0 ? 2 : 0);
            if (fortress != 0 || s.abilities != null) (s.abilities ?? (s.abilities = new MatchAbilities { version = FirstMatchAbilities.Version })).fortress = fortress;
            progression.jobs.Clear();
            foreach (var j in b.Jobs) progression.jobs.Add(new ResearchJob { building = j.Building, kind = j.Line < FirstMatchProgression.Lines ? FirstMatchProgression.LineIds[j.Line] : FirstMatchProgression.Fortress, left = j.Left, total = j.Total });
            progression.jobs.Sort((x, y) => x.building.CompareTo(y.building));

            var heroes = s.heroes ?? (s.heroes = new MatchHeroes());
            heroes.version = FirstMatchHeroes.Version; Array.Copy(b.HeroXp, heroes.xp, heroes.xp.Length);
            heroes.fallen = b.FallenHeroes;
            FillKits(s, b); // AI-301i

            var fort = s.fort ?? (s.fort = new MatchFortify());
            fort.version = FirstMatchWalls.Version; fort.levels.Clear(); fort.jobs.Clear();
            var rally = s.rally ?? (s.rally = new MatchRally());
            rally.version = FirstMatchRally.Version; rally.entries.Clear();
            for (int i = 0; i < v.BuildingCount; i++) // ascending id, as both lists are kept
            {
                var building = v.Building(i);
                if (building.Level > 1) fort.levels.Add(new StructureLevel { building = building.Id, level = building.Level });
                if (building.UpgradeLeft > 0) fort.jobs.Add(new StructureJob { building = building.Id, left = building.UpgradeLeft, total = building.UpgradeTotal });
                if (building.HasRally && building.Seat == FirstMatchRaces.PlayerTeam) rally.entries.Add(new RallyEntry { building = building.Id, x = building.RallyX, y = building.RallyY });
            }
        }
    }
}

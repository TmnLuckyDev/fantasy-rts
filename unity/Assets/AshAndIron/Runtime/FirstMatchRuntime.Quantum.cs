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
            session = null; matchView = null; sink = null; shadowTick = int.MinValue; InvalidateView();
            surrenderAsk = surrenderSent = roomMatch = false; if (flow != null) flow.OnlineMatch = false;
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
                Difficulty = choice.difficulty, Progression = settings != null && settings.progression, PopulationCap = settings != null ? settings.populationCap : 0, Starting = settings != null ? settings.starting : null, LocalSeat = 0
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
            session = room; matchView = room.View; sink = room.Sink; shadowTick = int.MinValue; centerOnBase = true;
            state.units.Clear(); state.buildings.Clear();
            roomMatch = true; if (flow != null) flow.OnlineMatch = true; // AI-270: the result screen of an online match
            Array.Clear(state.humanVisibility, 0, state.humanVisibility.Length); // AI-251: unexplored until the first frame; nothing of the oracle start of the other corner stays lit
            Debug.Log("AI253A_SESSION_ADOPTED code=" + room.RoomCode + " slot=" + room.Slot + " host=" + (room.IsHost ? 1 : 0));
            return true;
        }

        // The result screen is over and the menu is back: leave the room (the other player sees it as a departure only after their own match has ended).
        void LeaveEndedSession() { if (session != null && flow != null && flow.SetupVisible && state != null && state.outcome.Length > 0) StopSession(); }

        // One rendered frame of a session match: the session clock, then the shadow, then the per-tick presentation hooks the oracle runs inside Tick().
        void SessionFrame()
        {
            session.Paused = paused && !OnlineMatch; // AI-270: an online match is never paused
            session.Update(Time.deltaTime);
            var v = MatchView;
            if (!session.Running) { LatchOutcome(v); if (state.outcome.Length == 0 && session.Status.Length > 0 && session.Status != "running" && session.Status != "starting" && session.Status != "ended") notice = session.Status; return; }
            if (v.Tick == shadowTick) { LatchOutcome(v); return; } // AI-270: a lost connection stops the ticks; the verified result can follow the predicted last tick
            shadowTick = v.Tick;
            FillShadow(state, v);
            if (centerOnBase) { var hall = state.units.Find(u => u.team == FirstMatchRaces.PlayerTeam && u.hp > 0 && FirstMatchSimulation.IsHeadquarters(u)); if (hall != null) { gameCamera.transform.position = new Vector3(hall.x, gameCamera.transform.position.y, hall.y - CameraGroundForward); centerOnBase = false; } }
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
            var fog = v.Visibility;
            if (fog != null && fog.Length == s.humanVisibility.Length) Array.Copy(fog, s.humanVisibility, fog.Length);
        }
    }
}

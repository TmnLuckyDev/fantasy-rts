// AI-481: coming back into a running room match, and the seat of a player who is away. The seat lasts MatchRejoin.SeatReservationSeconds; a returning client
// is a new runner under the same UserId / ClientId that starts from the other client's snapshot. No authority: whoever holds the record could take the seat.
namespace AshAndIron.QuantumSim.Driver
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using AshAndIron.Game.View;
    using Photon.Client;
    using Photon.Deterministic;
    using Photon.Realtime;
    using Quantum;
    using UnityEngine;

    public sealed partial class QuantumMatchDriver : IRejoinSession
    {
        const string RoundProperty = "rid", RoundNumberProperty = "rn", SyncedProperty = "back", ForfeitProperty = "forfeit";
        const float RejoinWindowSeconds = 70f, SyncSeconds = 25f; // the window outlasts the seat: 10 s to notice the drop + 60 s
        const string Over = "That match is over or no longer open. It has no result.", Unreachable = "Could not get back into the match. Check your connection.";

        Guid roundId;
        Guid userId = Guid.NewGuid(); // per round; also the Quantum ClientId. Never a device or account id.
        readonly RejoinKeeper keeper = new RejoinKeeper();
        readonly PeerSeat peerSeat = new PeerSeat();
        RejoinPhase rejoin = RejoinPhase.Playing;
        CancellationTokenSource rejoinLifetime;
        string record = "", lostReason = MatchRejoin.Lost;
        double interruptedAt;
        bool attempting, gaveUp;
        int attempts, rejoinSeat;
        float nextAttempt, giveUpAt, syncDeadline;

        public RejoinPhase Rejoin => rejoin;
        public int PeerSecondsLeft => rejoin == RejoinPhase.Playing && phase == RoomPhase.Running && !opponentLeft ? peerSeat.SecondsLeft : -1;

        static double Now => Time.realtimeSinceStartupAsDouble;

        bool ReadRoomIdentity(out Guid id, out int number)
        {
            id = Guid.Empty; number = -1;
            if (!(RoomValue(RoundNumberProperty) is int n) || n < 0 ||
                !Guid.TryParseExact(RoomText(RoundProperty), "N", out id) || id == Guid.Empty ||
                !UnfinishedMatch.ValidRoom(client.CurrentRoom.Name, id, out bool rematch) || rematch != (n > 0))
                return false;
            number = n;
            return true;
        }

        // The cold start: nothing of the match is left but the record.
        bool StartRejoin(MatchSessionRequest r)
        {
            record = r.Rejoin;
            if (UnfinishedMatch.Read(record, Application.version, DateTimeOffset.UtcNow, out var match) != RejoinRecordStatus.Usable) { keeper.Final(); Fail(Over); return false; }
            code = match.Room.Length == RoomCodes.Length + 4 ? match.Room.Substring(4) : ""; // "ash-XXXXX"; a rematch room has no code
            SetPhase(RoomPhase.Connecting);
            BeginRejoin();
            return true;
        }

        void BeginRejoin()
        {
            rejoin = RejoinPhase.Interrupted; interruptedAt = Now; attempts = 0; attempting = false; nextAttempt = 0f;
            giveUpAt = Time.realtimeSinceStartup + RejoinWindowSeconds;
            rejoinLifetime?.Cancel(); rejoinLifetime = new CancellationTokenSource();
        }

        // A living page lost its connection during a running, unresolved round.
        void Interrupt()
        {
            Debug.LogWarning("AI481_INTERRUPTED slot=" + slot + " tick=" + view.Tick);
            record = RejoinStore.Text;
            DropLink(false);
            connLost = false;
            BeginRejoin();
        }

        // The runner and the connection go; the seat stays unless `leave` says the player is done with it.
        void DropLink(bool leave)
        {
            ReleaseSubscriptions();
            if (runner != null) { try { runner.Shutdown(); } catch (Exception e) { Debug.LogWarning("AI250B_SHUTDOWN " + e.GetType().Name); } runner = null; }
            if (client != null) { if (leave) Depart(client); else client.Disconnect(); client = null; }
        }

        // With a seat time, a plain disconnect keeps the actor in the room, so a player who means to go has to leave first.
        static async void Depart(RealtimeClient c)
        {
            try { if (c.IsConnected && c.InRoom) await c.LeaveRoomAsync(false, false); }
            catch (Exception e) { Debug.LogWarning("AI481_LEAVE " + e.GetType().Name); }
            try { c.Disconnect(); } catch (Exception e) { Debug.LogWarning("AI253A_DISCONNECT " + e.GetType().Name); }
        }

        void RejoinUpdate()
        {
            sink.Flush(); // Send refuses them: no order from before or during the gap reaches the match
            float now = Time.realtimeSinceStartup;
            if (runner != null)
            {
                var local = runner.Game?.Frames.Verified != null && runner.Game.Frames.Predicted != null ? runner.Game.Session.LocalPlayers : null;
                if (local != null && local.Count > 0) Rejoined((int)local[0]);
                else if (now >= syncDeadline) Retry("sync timed out");
                return;
            }
            if (attempting) return;
            if (attempts > 0 && now >= giveUpAt) { GiveUp(Unreachable, "window"); return; }
            var status = UnfinishedMatch.Read(record, Application.version, DateTimeOffset.UtcNow, out _);
            var action = MatchRejoin.Decide(RejoinPhase.Interrupted, status, mayRetry: now >= nextAttempt);
            if (action == RejoinAction.StartRejoin) { rejoin = RejoinPhase.Joining; Attempt(rejoinLifetime.Token); }
            else if (action == RejoinAction.ClearAndShowUnavailable) GiveUp(Over, "record " + status);
        }

        void Retry(string why)
        {
            attempts++;
            Debug.LogWarning("AI481_REJOIN_RETRY attempt=" + attempts + " " + why);
            DropLink(false);
            rejoin = RejoinPhase.Interrupted; attempting = false;
            nextAttempt = Time.realtimeSinceStartup + Mathf.Min(attempts, 3);
        }

        // A living page shows NO RESULT (connection lost); a cold start shows the sentence in the lobby.
        void GiveUp(string why, string detail, bool seatRefused = false)
        {
            // AI-482: say so when the seat was lost by staying away; nothing about who won.
            lostReason = MatchRejoin.LostReason(seatRefused, Math.Max(UnfinishedMatch.SecondsSinceVerified(record, DateTimeOffset.UtcNow), Now - interruptedAt));
            why = lostReason == MatchRejoin.Missed ? MatchRejoin.MissedText : lostReason == MatchRejoin.Away ? MatchRejoin.AwayText : why;
            Debug.LogWarning("AI481_REJOIN_FAILED " + detail + " reason=" + lostReason);
            rejoinLifetime?.Cancel();
            DropLink(true);
            rejoin = RejoinPhase.Playing; attempting = false; gaveUp = true;
            keeper.Final();
            if (roomView != null) connLost = true; else Fail(why);
        }

        async void Attempt(CancellationToken token)
        {
            attempting = true;
            try
            {
                var photon = await RoomSettings();
                if (token.IsCancellationRequested) return;
                if (photon == null) { GiveUp("Online play is not configured on this build.", "no settings"); return; }
                if (UnfinishedMatch.Read(record, Application.version, DateTimeOffset.UtcNow, out var match) != RejoinRecordStatus.Usable) { GiveUp(Over, "record expired"); return; }
                photon.FixedRegion = match.Region;
                userId = match.AnonymousUserId;
                var defaults = AsyncConfig.Global;
                var config = new AsyncConfig { CancellationToken = token, TaskFactory = defaults.TaskFactory, ServiceIntervalMs = defaults.ServiceIntervalMs, OperationTimeoutSec = 8 };
                var c = new RealtimeClient { AuthValues = new AuthenticationValues(userId.ToString("N")) };
                short result;
                try
                {
                    await c.ConnectUsingSettingsAsync(photon, config);
                    result = await c.RejoinRoomAsync(match.Room, throwOnError: false, config: config);
                }
                catch { c.Disconnect(); throw; }
                if (token.IsCancellationRequested) { Depart(c); return; }
                if (result == ErrorCode.GameDoesNotExist || result == ErrorCode.JoinFailedWithRejoinerNotFound) { c.Disconnect(); GiveUp(Over, "gone " + result, result == ErrorCode.JoinFailedWithRejoinerNotFound); return; }
                if (result != ErrorCode.Ok) { c.Disconnect(); Retry("join " + result); return; } // e.g. the old connection is still counted as active
                client = c;

                var peer = RoomPeer();
                if (!ReadRoomIdentity(out var joinedRound, out int joinedNumber) || joinedRound != match.RoundId ||
                    (roundId != Guid.Empty && (joinedRound != roundId || joinedNumber != RoundNumber))) { GiveUp(Over, "other round"); return; }
                if (PlayerText(peer, ForfeitProperty) == match.RoundId.ToString("N")) { GiveUp(Over, "forfeited", true); return; }
                if (peer == null) { GiveUp(Over, "nobody to sync from"); return; } // both away = no result
                if (!RoomSetup.TryParse(RoomText("cfg"), out var joined, out var bad, AshAndIron.QuantumData.SoldierCounters.Fingerprint)) { GiveUp(bad, "setup"); return; }
                opponentActor = peer.ActorNumber;
                if (roundId != Guid.Empty && (joined.Map != setup.Map || joined.Cap != setup.Cap ||
                    joined.Gold != setup.Gold || joined.Wood != setup.Wood || joined.Stone != setup.Stone))
                { GiveUp(Over, "setup changed"); return; }
                setup = joined;
                openingSetup = RoomText("cfg");
                roundId = joinedRound;
                bool returningHost = c.LocalPlayer.ActorNumber == RoomHost.CreatorActor;
                rejoinSeat = returningHost ? 0 : 1;
                if ((slot >= 0 && slot != rejoinSeat) || (peer.ActorNumber == RoomHost.CreatorActor) == returningHost)
                { GiveUp(Over, "seat changed"); return; }
                if (!ReadRejoinKits(peer, returningHost, out var kitError)) { GiveUp(Over, kitError); return; }
                int? expectedSeed = roomView == null ? (int?)null : Seed;
                RoundNumber = joinedNumber;
                MatchId = RoundNumber > 0 ? match.RoundId : Guid.Empty;

                rejoin = RejoinPhase.Syncing;
                Subscribe();
                c.EventReceived += ObserveRoomEvent;
                ReadRematchRound();
                var args = new SessionRunner.Arguments();
                args.InitForMultiplayer(RoomConfig(setup, kitStart), c, c.UserId, ShutdownConnectionOptions.None);
                args.StartGameTimeoutInSeconds = SyncSeconds;
                args.CancellationToken = token;
                var started = (QuantumRunner)await SessionRunner.StartAsync(args); // returns once the other client's snapshot is in
                if (token.IsCancellationRequested) { started.Shutdown(); return; }
                if (!AgreedConfig(started.Game.Configurations.Runtime, expectedSeed)) { started.Shutdown(); GiveUp(Over, KitChanged); return; }
                runner = started;
                syncDeadline = Time.realtimeSinceStartup + SyncSeconds;
                runner.Game.AddPlayer(new RuntimePlayer());
            }
            catch (Exception e) { if (!token.IsCancellationRequested) Retry(e.GetType().Name); }
        }

        void Rejoined(int seat)
        {
            if (seat != rejoinSeat) { GiveUp(Over, "unexpected seat"); return; }
            slot = seat; isHost = seat == 0;
            Seed = runner.Game.Configurations.Runtime.Seed;
            if (roomView == null) // cold start: the lobby launches the match from the setup
            {
                roomView = new RoomMatchView(view, slot, () => opponentLeft, () => connLost, () => mismatch, () => lostReason);
                SetPhase(RoomPhase.Running);
            }
            rejoin = RejoinPhase.Playing; attempting = false; connLost = false;
            view.LocalSeat = slot; view.Update(runner.Game);
            client.LocalPlayer.SetCustomProperties(new PhotonHashtable { { SyncedProperty, Guid.NewGuid().ToString("N") } }); // the other side ends its wait on this
            Debug.Log("AI481_REJOINED slot=" + slot + " tick=" + view.Tick);
        }

        // One frame of the other seat in a running round.
        void PresenceStep()
        {
            var r = client.CurrentRoom;
            if (r == null) return;
            Player peer = null;
            r.Players.TryGetValue(opponentActor, out peer);
            string stamp = PlayerText(peer, SyncedProperty);
            if (stamp == null || stamp.Length != 32 || !Guid.TryParseExact(stamp, "N", out var sync) || sync == Guid.Empty)
                stamp = null;
            peerSeat.Step(peer != null, peer != null && !peer.IsInactive, stamp, Now);
            if (!peerSeat.Forfeited || opponentLeft) return;
            opponentLeft = true;
            Debug.Log("AI253A_OPPONENT_LEFT tick=" + view.Tick);
            if (peer != null && view.Outcome == ViewOutcome.None) client.LocalPlayer.SetCustomProperties(new PhotonHashtable { { ForfeitProperty, roundId.ToString("N") } });
        }

        // The record follows verified play and ends with the round, whatever ended it.
        void RememberRound()
        {
            if (roomView == null || client?.CurrentRoom == null) return;
            if (roomView.Outcome != ViewOutcome.None) { keeper.Final(); return; }
            if (!client.IsConnected || roundId == Guid.Empty) return;
            keeper.Running(ConfirmedTick, Now, () => UnfinishedMatch.FromVerifiedPlay(client.CurrentRoom.Name, roundId, userId, "eu", Application.version, DateTimeOffset.UtcNow).Encode());
        }
    }
}

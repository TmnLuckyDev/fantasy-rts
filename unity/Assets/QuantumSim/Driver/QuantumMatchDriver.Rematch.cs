namespace AshAndIron.QuantumSim.Driver
{
    using System;
    using System.Threading;
    using System.Threading.Tasks;
    using AshAndIron.Game.View;
    using Photon.Client;
    using Photon.Realtime;
    using UnityEngine;

    public sealed partial class QuantumMatchDriver
    {
        const string RematchCommitProperty = "rematch-commit", RematchVoteProperty = "rematch-vote";
        const string RematchSeatProperty = "rematch-seat";
        const string RematchFailure = "Could not start the rematch";
        const float PeerWaitSeconds = 20f, RetrySeconds = .5f;

        RematchRound acceptedRematch;
        string proposedCommit;
        bool localRematchVote;
        int opponentActor = -1;
        float retryCommitAt;
        bool startingRematch, rematchFailed;
        QuantumMatchDriver nextRound;

        CancellationTokenSource rematchLifetime;
        AppSettings retryJoinSettings;
        float retryJoinAt, launchDeadline;
        float handoffDeadline; // AI-470: leaving the finished room has a time limit
        RealtimeClient leaving;
        bool paired;

        public int RoundNumber { get; private set; }
        public Guid MatchId { get; private set; }
        public int Seed { get; private set; }
        public int ResultTick => view.ResultTick;

        bool VoteConnected => !stopped && !connLost && client != null && client.InRoom;
        bool OpponentPresent => !opponentLeft && client?.CurrentRoom != null &&
            client.CurrentRoom.Players.TryGetValue(opponentActor, out var peer) && !peer.IsInactive;
        bool GuestSeated => client.CurrentRoom.Players.TryGetValue(opponentActor, out var guest) &&
            !guest.IsInactive && guest.CustomProperties.ContainsKey(RematchSeatProperty) &&
            guest.CustomProperties[RematchSeatProperty] is int seat && seat == 1;

        Player RematchPeer => client?.CurrentRoom != null &&
            client.CurrentRoom.Players.TryGetValue(opponentActor, out var peer) ? peer : null;

        bool PeerVoted => roundId != Guid.Empty && PlayerText(RematchPeer, RematchVoteProperty) == roundId.ToString("N");

        public RematchStatus RematchStatus => rematchFailed ? RematchStatus.Failed :
            acceptedRematch != null ? RematchStatus.Starting :
            RematchRound.StatusFor(localRematchVote, PeerVoted, ResultTick > 0 && RoundNumber < int.MaxValue,
                VoteConnected, OpponentPresent);

        object RoomValue(string key)
        {
            var properties = client?.CurrentRoom?.CustomProperties;
            return properties != null && properties.ContainsKey(key) ? properties[key] : null;
        }

        string RoomText(string key) => RoomValue(key) as string;

        void ObserveRoomEvent(EventData _) => ReadRematchRound();

        void ReadRematchRound()
        {
            // Retain a valid commit if the host leaves after its property update.
            if (acceptedRematch != null || phase != RoomPhase.Running || RoundNumber == int.MaxValue || !PeerVoted) return;
            if (slot == 0 && proposedCommit == null) return;
            var author = slot == 0 ? client?.LocalPlayer : RematchPeer;
            if (RematchRound.TryReadCommit(PlayerText(author, RematchCommitProperty), roundId, Seed,
                ResultTick > 0, localRematchVote, slot == 0 ? proposedCommit : null, out var accepted))
                acceptedRematch = accepted;
        }
        public void VoteRematch(bool vote)
        {
            var status = RematchStatus;
            if (vote ? status != RematchStatus.Ready && status != RematchStatus.Requested : status != RematchStatus.Waiting) return;
            if (proposedCommit != null) return;
            if (client.LocalPlayer.SetCustomProperties(new PhotonHashtable
            {
                { RematchVoteProperty, vote ? roundId.ToString("N") : "" }
            })) localRematchVote = vote;
        }

        bool UpdateRematchTransport(float dt)
        {
            if (startingRematch)
            {
                if (nextRound != null)
                {
                    nextRound.Update(dt);
                    if (nextRound.Phase == RoomPhase.Failed)
                    {
                        nextRound.Stop();
                        nextRound = null;
                        rematchFailed = true;
                    }
                }
                else if (!rematchFailed && Time.realtimeSinceStartup >= handoffDeadline) AbandonHandoff();
                return true;
            }

            if (RoundNumber > 0 && phase != RoomPhase.Running && phase != RoomPhase.Failed)
            {
                float now = Time.realtimeSinceStartup;
                if (connLost || (paired && Players < 2))
                {
                    FailRoomStart("connection lost during start");
                    return true;
                }
                if (now >= launchDeadline)
                {
                    FailRoomStart("peer or session start timed out");
                    return true;
                }
                if (!paired && Players == 2)
                {
                    paired = true;
                    launchDeadline = now + PeerWaitSeconds;
                }
                if (retryJoinSettings != null && now >= retryJoinAt)
                {
                    var settings = retryJoinSettings;
                    retryJoinSettings = null;
                    _ = ConnectRoom(settings);
                }
            }

            if (phase != RoomPhase.Running) return false;
            ReadRematchRound();
            if (acceptedRematch != null)
            {
                startingRematch = true;
                handoffDeadline = Time.realtimeSinceStartup + PeerWaitSeconds;
                _ = MoveToRematch(acceptedRematch);
                return true;
            }
            if (slot == 0 && ResultTick > 0 && RoundNumber < int.MaxValue && VoteConnected && OpponentPresent &&
                localRematchVote && PeerVoted) PublishRematchCommit();
            return false;
        }

        void PublishRematchCommit()
        {
            float now = Time.realtimeSinceStartup;
            if (now < retryCommitAt) return;
            if (proposedCommit == null)
            {
                var id = Guid.NewGuid();
                int seed = id.GetHashCode() & int.MaxValue;
                if (seed == 0 || seed == Seed) seed = Seed == 1 ? 2 : 1;
                var commit = RematchRound.Empty.Vote(0, true, true, true, true).Vote(1, true, true, true, true)
                    .Commit(0, id, seed, true, true, true);
                proposedCommit = commit.EncodeFor(roundId);
            }
            retryCommitAt = now + RetrySeconds;
            client.LocalPlayer.SetCustomProperties(new PhotonHashtable { { RematchCommitProperty, proposedCommit } });
        }

        async Task MoveToRematch(RematchRound commit)
        {
            var oldRunner = runner;
            var oldClient = client;
            leaving = client;
            try
            {
                ReleaseSubscriptions();
                runner = null;
                client = null;
                try
                {
                    if (oldRunner != null) await oldRunner.ShutdownAsync();
                }
                finally
                {
                    if (oldClient != null && oldClient.InRoom) await oldClient.LeaveRoomAsync(false, false); // AI-481: give the seat up
                    if (oldClient != null && oldClient.State != ClientState.Disconnected)
                        await oldClient.DisconnectAsync();
                }
                if (stopped || rematchFailed) return; // AI-470: given up on; too late to start
                if (oldClient != null && oldClient.State != ClientState.Disconnected)
                    throw new InvalidOperationException("The finished room is still connected.");

                nextRound = new QuantumMatchDriver
                {
                    room = true, slot = -1, isHost = slot == 1, setup = setup.SwapSeats(), heroFor = heroFor,
                    kitRules = kitRules, decodeKit = decodeKit, previousKits = kitStart,
                    RoundNumber = RoundNumber + 1, MatchId = commit.MatchId, Seed = commit.Seed,
                    launchDeadline = Time.realtimeSinceStartup + PeerWaitSeconds,
                    rematchLifetime = new CancellationTokenSource()
                };
                nextRound.SetPhase(RoomPhase.Connecting);
                nextRound.RunRoom();
            }
            catch (Exception e)
            {
                if (stopped) return;
                rematchFailed = true;
                Debug.LogWarning("AI272_HANDOFF_FAILED " + e.GetType().Name);
            }
        }

        // AI-470: the shutdown of the finished room has not returned. The result screen says so and keeps its menu exit.
        void AbandonHandoff()
        {
            rematchFailed = true;
            Debug.LogWarning("AI470_HANDOFF_TIMEOUT");
            try { leaving?.Disconnect(); } catch (Exception e) { Debug.LogWarning("AI253A_DISCONNECT " + e.GetType().Name); }
        }

        void ConfigureRematchConnection(ref MatchmakingArguments args)
        {
            var defaults = AsyncConfig.Global;
            args.AsyncConfig = new AsyncConfig
            {
                CancellationToken = rematchLifetime.Token,
                TaskFactory = defaults.TaskFactory,
                ServiceIntervalMs = defaults.ServiceIntervalMs,
                OperationTimeoutSec = PeerWaitSeconds
            };
            client = new RealtimeClient();
        }

        async Task RetryRematchJoin(AppSettings settings)
        {
            try
            {
                if (client.State != ClientState.Disconnected) await client.DisconnectAsync();
                if (stopped) return;
                client = null;
                retryJoinSettings = settings;
                retryJoinAt = Time.realtimeSinceStartup + RetrySeconds;
            }
            catch (Exception e) { if (!stopped) FailRoomStart(e.GetType().Name); }
        }

        void FailRoomStart(string detail)
        {
            if (RoundNumber == 0) { Fail(detail); return; }
            Debug.LogWarning("AI272_START_FAILED " + detail);
            Stop();
            Fail(RematchFailure);
        }

        public IRoomSession TakeRematch()
        {
            if (nextRound?.Phase != RoomPhase.Running) return null;
            var ready = nextRound;
            nextRound = null;
            return ready;
        }
    }
}

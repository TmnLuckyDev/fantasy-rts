// AI-250b: the Quantum match behind IMatchSession. GameMode.Local: one machine, no Photon connection and no AppId; seat 1 is the in-sim computer (WorldComputerSeat1).
// The Runtime owns the frame loop and calls Update(dt) once per rendered frame; the QuantumRunner behaves as the SDK's own Update drives the session clock.
// Registered as "quantum" from this assembly at load, so the Runtime never references Quantum.
// AI-253a: Mode Room is the room-code match (D-256-01, unranked): ConnectToRoomAsync with the code as the room name (2 players, EU), the creator's RuntimeConfig in the room properties
// (the joiner reads it, so both clients start the same config), READY flags as player properties, the host starts first and the guest follows, so the host is slot 0.
namespace AshAndIron.QuantumSim.Driver
{
    using System;
    using AshAndIron.Game.View;
    using AshAndIron.QuantumSim.View;
    using Photon.Client;
    using Photon.Deterministic;
    using Photon.Realtime;
    using Quantum;
    using UnityEngine;
    using UnityEngine.Networking;

    public sealed partial class QuantumMatchDriver : IRoomSession, IRematchSession, IRoomHealth, IRoomChoice
    {
        public const string BackendName = "quantum";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => MatchBackends.Register(BackendName, () => new QuantumMatchDriver());

        readonly QuantumMatchView view = new QuantumMatchView();
        readonly QuantumCommandSink sink;
        QuantumRunner runner;
        string status = "";
        bool paused, stopped;
        int slot;
        GameObject host;
        // AI-253a room state
        bool room, isHost, starting, localReady, opponentLeft, connLost, announced;
        string code = "", error = "";
        RoomPhase phase;
        RoomSetup setup;
        Func<string, int> heroFor; // AI-459
        string localRace; // AI-515
        RealtimeClient client;
        ConnectionServiceScope scope;
        IMatchView roomView;
        bool mismatch; // AI-470: the two simulations differ, so the match has no result
        const string MismatchProperty = "desync";
        const string BegunProperty = "on"; // AI-470: the creator writes it once both seats are in the simulation; only then has the match begun
        float startDeadline;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        bool fakeMismatch; // AI-470: development builds only, ?fakemismatch=1 reports one after 10 s of a room match
#endif

        public QuantumMatchDriver() { sink = new QuantumCommandSink(0, Send); }

        public string Name => BackendName;
        public IMatchView View => roomView ?? view;
        public IMatchCommandSink Sink => sink;
        public bool Running => runner != null && runner.Game != null && runner.Game.Frames.Predicted != null && !stopped && (!room || phase == RoomPhase.Running && rejoin == RejoinPhase.Playing);
        public string Status => room ? RoomStatus() : status;

        // A room match never pauses: the session clock is shared, so the HUD's pause is not applied.
        public bool Paused
        {
            get => !room && paused;
            set { if (room || paused == value) return; paused = value; if (runner != null) runner.IsSessionUpdateDisabled = value; }
        }

        public RoomPhase Phase => phase;
        public string RoomCode => code;
        public bool IsHost => isHost;
        // AI-481: connected players only; a player who dropped keeps a seat in the room but is not here.
        public int Players { get { var r = client?.CurrentRoom; if (r == null) return 0; int n = 0; foreach (var p in r.Players.Values) if (!p.IsInactive) n++; return n; } }
        public bool LocalReady => localReady;
        public bool OpponentReady { get { var r = client?.CurrentRoom; if (r == null) return false; foreach (var p in r.Players.Values) if (!p.IsLocal && !p.IsInactive && ReadyOf(p)) return true; return false; } }
        public RoomSetup Setup => setup;
        // AI-515
        public string LocalRace => localRace ?? setup?.RaceFor(LocalRoomSeat);
        public string OpponentRace { get { if (client?.CurrentRoom == null) return null; var peer = RoomPeer(); return peer == null ? null : PlayerText(peer, RaceProperty); } }
        public void SetRace(string race)
        {
            if (!room || localReady || starting || phase == RoomPhase.Running || phase == RoomPhase.Failed || string.IsNullOrEmpty(race) || race == localRace) return;
            localRace = race;
            if (client != null && client.InRoom) client.LocalPlayer.SetCustomProperties(new PhotonHashtable { { RaceProperty, race } });
            Debug.Log("AI515_RACE value=" + race);
        }
        public int Slot => slot;
        public string Error => error;
        public bool OpponentLeft => opponentLeft;
        public int ConfirmedTick => runner?.Game?.Frames.Verified?.Number ?? -1;
        public bool Connected => !connLost && rejoin == RejoinPhase.Playing && (client == null || client.IsConnected);

        // AI-470: called by the SDK's checksum report, or when the other player has written theirs into the room. The room property tells the
        // other client even if it got no report of its own, so this player's leaving does not read as their victory.
        void MarkMismatch(string source)
        {
            if (mismatch) return;
            mismatch = true; Debug.LogWarning("AI470_MISMATCH slot=" + slot + " source=" + source + " tick=" + view.Tick);
            if (client != null && client.InRoom && source != "peer") client.CurrentRoom.SetCustomProperties(new PhotonHashtable { { MismatchProperty, 1 } });
        }

        string RoomStatus() => phase == RoomPhase.Connecting ? "connecting" : phase == RoomPhase.Failed ? error : phase == RoomPhase.Running ? (view.Outcome != ViewOutcome.None || opponentLeft || mismatch ? "ended" : "running") : phase == RoomPhase.None ? "" : "waiting for room";
        static bool ReadyOf(Player p) { var c = p.CustomProperties; return c != null && c.ContainsKey("rdy") && c["rdy"] is int ready && ready == 1; }

        DeterministicCommandSendResult Send(DeterministicCommand c)
        {
            var g = runner?.Game;
            return g == null || stopped || slot < 0 || rejoin != RejoinPhase.Playing ? DeterministicCommandSendResult.FailedTooBig : g.AddCommand(0, c) /* AI-253a: the index among the LOCAL players, not the seat: slot 1 sent as player 1 and the plugin answered Player not found */;
        }

        public bool Start(MatchSessionRequest r)
        {
            if (r.Mode == MatchSessionMode.Room) return StartRoom(r);
            status = "starting"; stopped = false;
            string map = string.IsNullOrEmpty(r.Map) ? "first-land" : r.Map;
            var cfg = new RuntimeConfig
            {
                World = true,
                WorldMap = map,
                WorldRuleset = WorldNav.IndexOf(map) != WorldNav.IndexOf("first-land") ? "pvp1v1" : "",
                WorldRace0 = string.IsNullOrEmpty(r.Race) ? "human" : r.Race,
                WorldRace1 = string.IsNullOrEmpty(r.Opponent) ? ((string.IsNullOrEmpty(r.Race) || r.Race == "human") ? "orc" : "human") : r.Opponent,
                WorldDifficulty = string.IsNullOrEmpty(r.Difficulty) ? "normal" : r.Difficulty,
                WorldComputerSeat1 = true,
                WorldProgression = r.Progression
            };
            cfg.WorldHeroes = r.Heroes; // AI-459
            cfg.WorldStandardKit = true; // AI-301i: a normal match
            if (r.Loadout0 != null) cfg.WorldLoadout0 = r.Loadout0; // AI-301g
            if (r.PopulationCap > 0) cfg.WorldPopulationCap = r.PopulationCap;
            if (r.Starting != null && r.Starting.Length >= 3) cfg.WorldStarting = new[] { r.Starting[0], r.Starting[1], r.Starting[2] };
            Run(cfg);
            return true;
        }

        async void Run(RuntimeConfig cfg)
        {
            try
            {
                host = new GameObject("AshAndIron Quantum match"); host.hideFlags = HideFlags.HideAndDontSave;
                QuantumCallback.Subscribe(host, (CallbackPollInput c) => { }); // the game takes commands only (the listener must be a UnityEngine.Object)
                var args = new SessionRunner.Arguments();
                args.InitForLocal(cfg);
                var started = (QuantumRunner)await SessionRunner.StartAsync(args);
                if (stopped) { started.Shutdown(); return; }
               runner = started;
                runner.Game.AddPlayer(new RuntimePlayer());
                if (paused) runner.IsSessionUpdateDisabled = true;
                status = "running";
            }
            catch (Exception e) { status = "Quantum match failed: " + e.Message; Debug.LogError("AI250B_SESSION_FAILED " + e); }
        }


        // ---- AI-253a: the room-code match ------------------------------------------------------------------------------------------------
        bool StartRoom(MatchSessionRequest r)
        {
            Application.runInBackground = true; // the shared session clock must not stall in a background tab
            stopped = false; room = true; slot = -1; error = ""; opponentLeft = false; connLost = false; mismatch = false; starting = false; localReady = false; announced = false;
            heroFor = r.HeroFor;
            localRace = string.IsNullOrEmpty(r.Race) ? null : r.Race; // AI-515: a guest brings their own too
            kitRules = r.HeroKitRuleVersion; kitFor = r.HeroKitFor; decodeKit = r.DecodeHeroKit;
            kitStart = previousKits = null;
            ownKitOffer = guestKitAck = null;
            if (string.IsNullOrEmpty(kitRules) || decodeKit == null) { Fail(KitRulesMismatch); return false; }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            fakeMismatch = (Application.absoluteURL ?? "").Contains("fakemismatch=1");
#endif
            if (!string.IsNullOrEmpty(r.Rejoin)) return StartRejoin(r);
            isHost = string.IsNullOrEmpty(r.RoomCode);
            code = isHost ? RoomCodes.New() : RoomCodes.Normalize(r.RoomCode);
            if (!RoomCodes.Valid(code)) { Fail("That is not a room code. It has 5 letters or digits."); return false; }
            if (isHost)
            {
                setup = new RoomSetup { Map = string.IsNullOrEmpty(r.Map) ? "first-land" : r.Map, Race0 = string.IsNullOrEmpty(r.Race) ? "human" : r.Race, Race1 = string.IsNullOrEmpty(r.Opponent) ? ((string.IsNullOrEmpty(r.Race) || r.Race == "human") ? "orc" : "human") : r.Opponent, Cap = r.PopulationCap };
                if (r.Starting != null && r.Starting.Length >= 3) { setup.Gold = r.Starting[0]; setup.Wood = r.Starting[1]; setup.Stone = r.Starting[2]; }
                else if (setup.Cap > 0) // A positive cap makes the bank explicit in the room config.
                {
                    var defaults = new RuntimeConfig().WorldStarting;
                    setup.Gold = defaults[0]; setup.Wood = defaults[1]; setup.Stone = defaults[2];
                }
            }
            SetPhase(RoomPhase.Connecting);
            RunRoom();
            return true;
        }

        void SetPhase(RoomPhase p) { if (phase == p) return; phase = p; if (p == RoomPhase.Starting) startDeadline = Time.realtimeSinceStartup + OpeningStart.Seconds; Debug.Log("AI253A_ROOM_PHASE phase=" + p + " tag=" + RoomCodes.LogTag(code) + " host=" + (isHost ? 1 : 0)); }
        void Fail(string text) { error = text; SetPhase(RoomPhase.Failed); status = text; Debug.LogWarning("AI253A_ROOM_FAILED " + text); }

        static string Friendly(Exception e)
        {
            if (e is OperationException oe)
                return oe.ErrorCode == ErrorCode.GameDoesNotExist ? "No room with that code. Check it and try again." : oe.ErrorCode == ErrorCode.GameFull ? "That room is full." : oe.ErrorCode == ErrorCode.GameClosed ? "That room is closed." : "Could not join the room (" + oe.ErrorCode + ").";
            if (e is DisconnectException || e is OperationTimeoutException) return "Could not reach the game servers. Check your connection.";
            if (e is AuthenticationFailedException) return "The game servers refused the connection.";
            return "Could not open the room. Please try again.";
        }

        void Subscribe()
        {
            host = new GameObject("AshAndIron Quantum match"); host.hideFlags = HideFlags.HideAndDontSave;
            QuantumCallback.Subscribe(host, (CallbackPollInput c) => { }); // the game takes commands only (the listener must be a UnityEngine.Object)
            QuantumCallback.Subscribe(host, (CallbackChecksumComputed c) => { if (c.Frame % 60 == 0) Debug.Log("AI253A_CHECKSUM slot=" + slot + " tick=" + c.Frame + " value=" + ((uint)c.Checksum).ToString("X8") + " round=" + RoundNumber); });
            QuantumCallback.Subscribe(host, (CallbackChecksumError c) => { Debug.LogWarning("AI253A_CHECKSUM_ERROR slot=" + slot + " tick=" + c.Error.Tick); MarkMismatch("checksum"); });
            QuantumCallback.Subscribe(host, (CallbackPluginDisconnect c) => { Debug.LogWarning("AI253A_PLUGIN_DISCONNECT " + c.Reason); connLost = true; });
        }

        // AI-292: runtime AppId from photon-config.json next to the page (WebGL only), cached; the value is never logged.
        [Serializable] class PhotonConfig { public string appIdQuantum; }
        static string cachedAppId;
        static async System.Threading.Tasks.Task<string> FetchAppId()
        {
            if (!string.IsNullOrEmpty(cachedAppId)) return cachedAppId;
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                var url = new Uri(new Uri(Application.absoluteURL), "photon-config.json").ToString();
                using (var req = UnityWebRequest.Get(url))
                {
                    var done = new System.Threading.Tasks.TaskCompletionSource<bool>();
                    req.SendWebRequest().completed += _ => done.TrySetResult(true);
                    await done.Task;
                    if (req.result != UnityWebRequest.Result.Success) { Debug.LogWarning("AI292_CONFIG_FETCH_FAILED " + req.responseCode); return null; }
                    var cfg = JsonUtility.FromJson<PhotonConfig>(req.downloadHandler.text);
                    cachedAppId = cfg != null ? cfg.appIdQuantum : null;
                }
            }
            catch (Exception) { Debug.LogWarning("AI292_CONFIG_FETCH_FAILED"); return null; }
#else
            await System.Threading.Tasks.Task.CompletedTask;
#endif
            return cachedAppId;
        }

        async void RunRoom()
        {
            try
            {
                Subscribe();
                var photon = await RoomSettings();
                if (stopped) return;
                if (photon == null) { Fail("Online play is not configured on this build."); return; }
                await ConnectRoom(photon);
            }
            catch (Exception e) { if (!stopped) FailRoomStart(RoundNumber == 0 ? Friendly(e) : e.GetType().Name); }
        }

        // null = this build has no online setting.
        static async System.Threading.Tasks.Task<AppSettings> RoomSettings()
        {
            var photon = new AppSettings(PhotonServerSettings.Global.AppSettings); photon.FixedRegion = "eu";
            if (string.IsNullOrEmpty(photon.AppIdQuantum)) // AI-292: the public web build carries no AppId; it is served next to the page as photon-config.json
            {
                var id = await FetchAppId();
                if (string.IsNullOrEmpty(id)) return null;
                photon.AppIdQuantum = id;
            }
            return photon;
        }

        async System.Threading.Tasks.Task ConnectRoom(AppSettings photon)
        {
            try
            {
                var name = RoundNumber == 0 ? RoomCodes.RoomName(code) : RoomCodes.RematchRoomName(MatchId);
                var a = new MatchmakingArguments { PhotonSettings = photon, PluginName = "QuantumPlugin", MaxPlayers = 2, RoomName = name, UserId = userId.ToString("N"), CanOnlyJoin = !isHost };
                if (isHost) a.CustomProperties = new PhotonHashtable { { "cfg", setup.Encode(AshAndIron.QuantumData.SoldierCounters.Fingerprint) }, { KitRulesProperty, kitRules }, { RematchProperty, RematchRound.Empty.Encode() }, { RoundProperty, (RoundNumber > 0 ? MatchId : Guid.NewGuid()).ToString("N") }, { RoundNumberProperty, RoundNumber }, { RoomHost.Property, RoomHost.CreatorActor } };
                a.CustomRoomOptions = RoomOptionsFor(RoundNumber > 0, a.CustomProperties); // AI-482
                if (RoundNumber > 0) ConfigureRematchConnection(ref a);
                var c = RoundNumber == 0 ? await MatchmakingExtensions.ConnectToRoomAsync(a)
                    : await MatchmakingExtensions.ConnectToRoomAsync(a, client);
                if (stopped) { c.Disconnect(); return; }
                client = c;
                scope = new ConnectionServiceScope(client);
                var encodedSetup = RoomText("cfg");
                if (RoundNumber > 0)
                {
                    if (encodedSetup != setup.Encode(AshAndIron.QuantumData.SoldierCounters.Fingerprint)) { FailRoomStart("setup mismatch"); return; }
                }
                else if (!isHost && !RoomSetup.TryParse(encodedSetup, out setup, out var why, AshAndIron.QuantumData.SoldierCounters.Fingerprint))
                {
                    // Release the guest seat even if the player leaves the error open.
                    Stop();
                    Fail(why);
                    return;
                }

                if (RoomText(KitRulesProperty) != kitRules) { AbandonStart(KitRulesMismatch); return; }
                if (RoundNumber > 0 || localRace == null) localRace = setup.RaceFor(LocalRoomSeat); // AI-515: a rematch keeps each player's race
                client.LocalPlayer.SetCustomProperties(new PhotonHashtable { { RaceProperty, localRace } });
                client.EventReceived += ObserveRoomEvent;
                ReadRematchRound();
                Debug.Log("AI253A_ROOM joined tag=" + RoomCodes.LogTag(code) + " host=" + (isHost ? 1 : 0) + " players=" + client.CurrentRoom.PlayerCount + " region=" + client.CurrentRegion + " map=" + setup.Map + " races=" + setup.Race0 + "," + setup.Race1
                    + " round=" + RoundNumber + " visible=" + (client.CurrentRoom.IsVisible ? 1 : 0));
                SetPhase(RoomPhase.Waiting);
            }
            catch (OperationException e) when (RoundNumber > 0 && !isHost && e.ErrorCode == ErrorCode.GameDoesNotExist)
            {
                if (!stopped) await RetryRematchJoin(photon);
            }
            catch (Exception e) { if (!stopped) FailRoomStart(RoundNumber == 0 ? Friendly(e) : e.GetType().Name); }
        }

        // AI-482: both kinds of room. UserIds are not published: a UserId reclaims a seat, and rejoin needs only the server's own check of it on joining
        // (CheckUserOnJoin, always set by this client), not the other player knowing it. Nobody has a seat time until a match starts (HoldSeats), so a
        // tab closed in the lobby frees its place at once. The default options would publish the ids.
        public static RoomOptions RoomOptionsFor(bool rematch, PhotonHashtable properties) => new RoomOptions
        {
            IsVisible = false, IsOpen = true, MaxPlayers = 2, Plugins = new[] { "QuantumPlugin" }, CustomRoomProperties = properties,
            PublishUserId = false, PlayerTtl = 0, DeleteNullProperties = !rematch, BroadcastPropsChangeToAll = true
        };

        // AI-481: from the start of a match a player who drops keeps the seat; AI-482: not before it.
        void HoldSeats() => client.CurrentRoom.PlayerTtl = MatchRejoin.SeatReservationSeconds * 1000;

        public void SetReady(bool ready)
        {
            if (!room || client == null || phase == RoomPhase.Starting || phase == RoomPhase.Running || phase == RoomPhase.Failed) return;
            if (ready && Players < 2) return;
            localReady = ready; SetKitReady(ready);
            Debug.Log("AI253A_READY " + (ready ? 1 : 0));
        }

        // AI-470: the room is left (which tells the other player) and the lobby shows one sentence with its way back to Play Online.
        void AbandonStart(string why)
        {
            Debug.LogWarning("AI470_START_ABANDONED " + why);
            Stop();
            Fail(why);
        }

        bool GoSeen { get { var p = client?.CurrentRoom?.CustomProperties; return p != null && p.ContainsKey("go"); } }

        // One frame of the lobby and of a running room: who is in, who is ready, start the simulation when both are, notice an opponent who left.
        void RoomUpdate(float dt)
        {
            if (client == null || gaveUp || phase == RoomPhase.Failed || phase == RoomPhase.Connecting) return;
            int n = Players;
            if (RoundNumber == 0 && phase == RoomPhase.Starting) // AI-470: a start that cannot finish is given up
            {
                var why = client.IsConnected ? OpeningStart.Failure(n, Time.realtimeSinceStartup, startDeadline) : "The connection to the game servers was lost.";
                if (why != null) { AbandonStart(why); return; }
            }
            if (!client.IsConnected && phase != RoomPhase.Running) { FailRoomStart("The connection to the game servers was lost."); return; }
            if (phase == RoomPhase.Running)
            {
                if (client.CurrentRoom != null && client.CurrentRoom.CustomProperties.ContainsKey(MismatchProperty)) MarkMismatch("peer"); // AI-470
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (fakeMismatch && view.Tick >= 200) MarkMismatch("development");
#endif
                // AI-270: our own lost connection also empties the room as seen from here; it must not count as the opponent leaving (a win).
                if (!client.IsConnected && !connLost) { connLost = true; Debug.Log("AI270_CONNECTION_LOST tick=" + view.Tick); }
                // AI-481: our own drop is not the end while the round is open: go back into the seat.
                if (connLost) { if (!mismatch && !opponentLeft && view.Outcome == ViewOutcome.None) Interrupt(); return; }
                PresenceStep(); // AI-481: was "fewer than two players for a second"
                return;
            }
            if (CreatorGone()) { AbandonStart(RoomHost.Left); return; } // AI-478
            if (starting) return;
            if (n < 2) { SetPhase(RoomPhase.Waiting); if (localReady) { localReady = false; SetKitReady(false); } return; }
            // The host can consume an earlier acknowledgement while NOT READY is in flight.
            // Leave explicitly so its opening runner sees the missing guest and exits too.
            if (!isHost && GoSeen && (!localReady || !OpponentReady))
            {
                AbandonStart("Readiness changed before the match started.");
                return;
            }
            if (RoundNumber > 0 && !localReady) SetReady(true);
            if (localReady && OpponentReady) { SetPhase(RoomPhase.Starting); AgreeAndStart(); }
            else
            {
                // AI-515: the host may take READY back and change; the guest then acknowledges the new pair, not the old one.
                if (!isHost && !OpponentReady && !GoSeen) guestKitAck = null;
                SetPhase(RoomPhase.Lobby);
            }
        }

        bool CreatorGone()
        {
            var r = client.CurrentRoom;
            if (r == null) return false;
            object by = r.CustomProperties.ContainsKey(RoomHost.Property) ? r.CustomProperties[RoomHost.Property] : null;
            return RoomHost.Gone(isHost, RoundNumber, phase, by != null, by != null && r.Players.ContainsKey(Convert.ToInt32(by)));
        }

        async void StartSim()
        {
            starting = true; SetPhase(RoomPhase.Starting);
            try
            {
                foreach (var player in client.CurrentRoom.Players.Values)
                    if (!player.IsLocal) opponentActor = player.ActorNumber;
                if (isHost) { client.CurrentRoom.IsOpen = false; HoldSeats(); }

                var cfg = RoomConfig(setup, kitStart);
                if (RoundNumber == 0) Seed = cfg.Seed;
                else cfg.Seed = Seed;
                var args = new SessionRunner.Arguments(); args.InitForMultiplayer(cfg, client, client.UserId, ShutdownConnectionOptions.None); // AI-481: the driver decides whether the seat is kept
                if (rematchLifetime != null) args.CancellationToken = rematchLifetime.Token;
                var started = (QuantumRunner)await SessionRunner.StartAsync(args);
                if (stopped) { started.Shutdown(); return; }
                if (!AgreedConfig(started.Game.Configurations.Runtime)) { started.Shutdown(); AbandonStart(KitChanged); return; }
                runner = started;
                runner.Game.AddPlayer(new RuntimePlayer());
                scope?.Dispose(); scope = null; // from here the runner services the connection
                Debug.Log("AI253A_SESSION_STARTED host=" + (isHost ? 1 : 0));
            }
            catch (Exception e) { if (!stopped) FailRoomStart(RoundNumber == 0 ? "Could not start the match: " + e.Message : e.GetType().Name); }
        }

        public static RuntimeConfig RoomConfig(RoomSetup s, RoomKitStart kits)
        {
            var cfg = new RuntimeConfig { World = true, WorldMap = s.Map, WorldRace0 = s.Race0, WorldRace1 = s.Race1, WorldComputerSeat1 = false, WorldNavRuleset = RoomSetup.Nav, WorldRuleset = "pvp1v1", WorldHeroes = kits.Heroes, WorldStandardKit = true };
            if (kits.Loadouts[0] != null) cfg.WorldLoadout0 = kits.Loadouts[0];
            if (kits.Loadouts[1] != null) cfg.WorldLoadout1 = kits.Loadouts[1];
            if (s.Cap > 0) cfg.WorldPopulationCap = s.Cap;
            if (s.Cap > 0 || s.Gold > 0 || s.Wood > 0 || s.Stone > 0) cfg.WorldStarting = new[] { s.Gold, s.Wood, s.Stone };
            return cfg;
        }

        // The slot appears once the server has seated the local player; the view is then made relative to it and the host tells the guest to follow.
        bool ResolveSlot()
        {
            if (phase == RoomPhase.Running) return true;
            if (slot < 0)
            {
                var local = runner.Game.Session.LocalPlayers;
                if (local == null || local.Count == 0) return false;
                int resolved = (int)local[0];
                if (resolved != LocalRoomSeat) { FailRoomStart("unexpected seat " + resolved); return false; }
                slot = resolved;
                if (isHost) client.CurrentRoom.SetCustomProperties(new PhotonHashtable { { "go", 1 }, { KitStartProperty, kitStart.Text } });
                else client.LocalPlayer.SetCustomProperties(new PhotonHashtable { { RematchSeatProperty, slot } });
            }
            // AI-470: neither side enters the match alone, so nobody can win one the other never reached.
            if (isHost)
            {
                if (!GuestSeated) return false;
                client.CurrentRoom.SetCustomProperties(new PhotonHashtable { { BegunProperty, 1 } });
            }
            else if (!client.CurrentRoom.CustomProperties.ContainsKey(BegunProperty)) return false;
            roomView = new RoomMatchView(view, slot, () => opponentLeft, () => connLost, () => mismatch, () => lostReason);
            SetPhase(RoomPhase.Running); Debug.Log("AI253A_SESSION slot=" + slot + " players=" + Players + " tag=" + RoomCodes.LogTag(code));
            return true;
        }

        public void Update(float dt)
        {
            if (stopped) return;
            if (rejoin != RejoinPhase.Playing) { RejoinUpdate(); return; } // AI-481
            if (room && UpdateRematchTransport(dt)) return;
            if (room) RoomUpdate(dt);
            if (runner == null || runner.Game == null || runner.Game.Frames.Predicted == null) return;
            if (room && !ResolveSlot()) return;
            sink.Flush(); // orders reach the next sim step, in push order, each once
            view.LocalSeat = room ? slot : 0;
            view.Update(runner.Game);
            if (room) RememberRound(); // AI-481
            if (!room && view.Outcome != ViewOutcome.None && status == "running") status = "ended";
        }

        public void Stop()
        {
            if (stopped) return; stopped = true; status = "";
            if (room && phase != RoomPhase.Failed) keeper.Final(); // AI-481: a leave or a finished round; a failed rejoin has already decided about its record
            rejoinLifetime?.Cancel(); rejoin = RejoinPhase.Playing;
            nextRound?.Stop(); nextRound = null;
            rematchLifetime?.Cancel(); rematchLifetime?.Dispose(); rematchLifetime = null;
            ReleaseSubscriptions();
            if (runner != null) { try { runner.Shutdown(); } catch (Exception e) { Debug.LogWarning("AI250B_SHUTDOWN " + e.GetType().Name); } runner = null; }
            if (client != null) { Depart(client); client = null; } // leaving the room is what tells the other player
            if (room) { phase = RoomPhase.None; roomView = null; }
        }

        void ReleaseSubscriptions()
        {
            if (client != null) client.EventReceived -= ObserveRoomEvent;
            if (host != null)
            {
                QuantumCallback.UnsubscribeListener(host);
                UnityEngine.Object.Destroy(host);
                host = null;
            }
            sink.Clear();
            scope?.Dispose();
            scope = null;
        }
    }
}

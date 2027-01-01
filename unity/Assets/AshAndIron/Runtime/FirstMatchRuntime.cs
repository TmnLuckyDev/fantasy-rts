using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using AshAndIron.Game.View;
using UnityEngine;

namespace AshAndIron.Game
{
    public sealed partial class FirstMatchRuntime : MonoBehaviour
    {
        int W=>state==null?FirstMatchPath.Width:FirstMatchTerrain.Width(state);int H=>state==null?FirstMatchPath.Height:FirstMatchTerrain.Height(state); // AI-144: the match map's size
        Texture2D miniTexture;string miniMap=""; // AI-144: presentation-only terrain colours of a map minimap
        const float Step=0.05f;
        const float CameraGroundForward=11.3f;
        readonly FirstMatchAttackAlert attackAlert=new FirstMatchAttackAlert(); // AI-209: transient, read-only view of own hp losses
        string savePathOverride = null; // isolated save path for the editor fixture
        string SavePath => savePathOverride ?? Path.Combine(Application.persistentDataPath,"first-match.json");
        MatchState state;
        AshAndIron.Game.View.IMatchView matchView; AshAndIron.Game.View.IMatchView MatchView=>matchView??=new OracleMatchView(()=>state); // AI-249: HUD reads of bank, population and outcome go through the view seam
        readonly Dictionary<int,GameObject> views = new Dictionary<int,GameObject>();
        readonly Dictionary<string,Material> materials = new Dictionary<string,Material>();
        float accumulator;
        bool pausedState=true;
        bool paused{get=>pausedState;set{if(pausedState==value)return;pausedState=value;telemetry?.Marker(value?"PAUSE":"RESUME");}}
        MeasurementTelemetry telemetry;
        bool density;
        bool saveRecoveryRequired;
        int selected = -1;
        readonly List<int> selectedGroup=new List<int>(); // AI-029: presentation-only, never saved
        readonly FirstMatchGesture mouseGesture=new FirstMatchGesture(FirstMatchGesture.MouseSlopPixels);
        // AI-110 touch (FirstMatchTouch): one finger taps, boxes or pans. Two fingers pan and pinch. Double-tap and the selection watch
        // (AI110_SELECTION_EMPTIED) are presentation-only and never saved.
        FirstMatchTouch touch;
        readonly List<TouchSample> touchFrame=new List<TouchSample>();readonly FirstMatchDoubleTap doubleTap=new FirstMatchDoubleTap();
        Vector2 tapScreen;float tapClock,tapSlack,tapPixels=FirstMatchDoubleTap.Pixels,orderGuardUntil=-1f,lastTouch=-9f,menuPress=-9f;bool selHad;string selWhy="",selEmptied="";
        const float TouchMouseQuiet=.5f;
        // AI-127 PC mouse (FirstMatchPointer): right button orders on a clean release, middle button pans. Never saved.
        readonly FirstMatchGesture mouseOrderGesture=new FirstMatchGesture(FirstMatchGesture.MouseSlopPixels), mousePanGesture=new FirstMatchGesture(FirstMatchGesture.MouseSlopPixels);
        readonly FirstMatchCommandQueue queue=new FirstMatchCommandQueue();IMatchCommandSink sink;IMatchCommandSink Sink=>Watched(sink??=new OracleCommandSink(queue)); /* AI-419 */ bool saveDue,placeBusy; // AI-223: every order is a MatchCommand applied at the start of the next tick; never saved
        int orderSeq, rejectSeq, lastIdle;
        bool selectMode, mouseAppend, desktopInput; // AI-070, AI-127: presentation-only, never saved
        readonly FirstMatchPlacement placing=new FirstMatchPlacement(); // AI-075: presentation-only, never saved
        WallCell[] wallCells; int siteSel=-1; string ghostReason=""; Vector2 lastHover;
        (int ax,int ay,int x,int y)? wallDragPreview;
        // AI-087 command card. `armed`: the one-shot command the next world tap targets ("move", "attack", "advance", "repair"
        // or ""). `buildOpen`: the worker BUILD sub-card. `cardTab`: the mixed-group tab. `enemySel`: an enemy shown for
        // information only. `menuOpen`: the MENU sheet. All presentation-only, never saved. See FirstMatchCommandCard.
        string confirm=""; // AI-171c confirm ("dismiss"/"demolish")
        int placementWorker, placedCount, placementSession, workerQueuePage;
        bool workerQueueOpen;
        Action pendingPlacementUpdate;
        string armed="",cardTab="",selKey="",cardLog="";bool buildOpen,menuOpen,menuHeld;int enemySel=-1;float newUntil=-1f;CommandCard card;CardContext cardCtx=new CardContext();
        // AI-130j: the Town Hall upgrade sheet and the Blacksmith research sheet. `sheetSite` is the Blacksmith the research sheet is for.
        SheetKind sheet=SheetKind.None;int sheetSite=-1;float sheetShut=-1f;bool hallUpgradePending;
        const float NoticeSeconds = 3f;
        const string StopNotice = "Holding. Won't fight back until ordered.";
        const string NewMatchPrompt = "Tap NEW? again within 3 s to abandon this match.";
        string noticeText = FirstMatchHud.StartNotice;
        float noticeUntil;
        string notice
        {
            get => noticeText;
            set => ShowNotice(value, value.Length == 0 ? 0f : Time.unscaledTime + NoticeSeconds); // AI-451: an emptied notice holds no line, the mode's instruction shows at once
        }

        void ShowNotice(string text, float until) { noticeText = text; noticeUntil = until; }
        readonly HudToast toast=new HudToast();
        // AI-113: a gather order on a finite, visible deposit shows the remaining stock.
        static string DepositName(int r)=>r==0?"Gold mine":r==1?"Forest":"Quarry";
        Camera gameCamera;
        AshAndIronPresentation presentation;FirstMatchFlow flow; // AI-092 hook 1
        GUIStyle infoToastStyle, hintStyle, armedStyle, bannerStyle, ghostOkStyle, ghostBadStyle, modeOnStyle, systemButtonStyle, stopButtonStyle, toastStyle, panelStyle, buttonStyle, titleStyle, noticeStyle, resourceStyle, statusStyle, miniLabelStyle;
        Texture2D boxFillTexture, brassTexture, insetTexture, goldIconTexture, woodIconTexture, stoneIconTexture, foodIconTexture, greenTexture, blackTexture, humanDotTexture, orcDotTexture, armTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartMatchRuntime()
        {
            if (FindAnyObjectByType<FirstMatchRuntime>() != null) return;
            new GameObject("Ash & Iron First Match").AddComponent<FirstMatchRuntime>();
        }

        void Start()
        {
            Application.targetFrameRate=30;FirstMatchStartCost.Reset();FirstMatchStartCost.ReadOption();FirstMatchStartCost.Watch=()=>StartCoroutine(WatchStart());FirstMatchStartCost.Begin("boot app_ms="+(Time.realtimeSinceStartup*1000f).ToString("F0"));
            Screen.orientation=ScreenOrientation.Portrait;
            touch=new FirstMatchTouch(FirstMatchGesture.TouchSlopFromDpi(Screen.dpi));
            StartWebCardTouch();
            desktopInput=!Application.isMobilePlatform&&Input.mousePresent&&!Input.touchSupported;
            telemetry=MeasurementTelemetry.TryCreate(Application.persistentDataPath,out density);
            telemetry?.Marker("LAUNCH");
            telemetry?.Header(density?1:0);
            telemetry?.Marker("LOAD_START");
            BuildWorld();FirstMatchStartCost.Mark("boot_world");StartSound(); // AI-054
            FirstMatchComfort.Load(); // AI-473
            if(density)StartDensityFixture();
            else if(FirstMatchFlow.Enabled)flow=new FirstMatchFlow(new PlayerPrefsSetupStore(),new FileSaveProbe(SavePath),NewMatch,()=>{if(LoadSave()){flow.DismissPracticeOffer();paused=saveRecoveryRequired;accumulator=0;notice=saveRecoveryRequired||state.outcome.Length>0?FirstMatchHud.LoadedNotice(state.outcome):"Match resumed.";}else{NewStateWithoutSaving();paused=true;saveRecoveryRequired=true;notice="Saved match unavailable or invalid. Tap NEW to preserve any saved data and restart.";}},()=>state,StartPractice); // AI-092 hook 2
            if(flow!=null){flow.AttachCampaign(SavePath,CampaignAdopt);campaignPage=()=>flow.Show();} // AI-524
            else if (MatchSaveStore.HasAny(SavePath))
            {
                if(LoadSave()){paused=true;notice=FirstMatchHud.LoadedNotice(state.outcome);}
                else {NewStateWithoutSaving();paused=true;saveRecoveryRequired=true;notice="Saved match unavailable or invalid. Tap NEW to preserve any saved data and restart.";}
            }
            else NewMatch();
            telemetry?.Marker("LOAD_END");
            telemetry?.Marker("MATCH_READY");
            FirstMatchStartCost.Mark("boot_done");
        }

        // AI-489: the first frames of a start, as they are drawn.
        System.Collections.IEnumerator WatchStart(){var end=new WaitForEndOfFrame();do{yield return end;}while(FirstMatchStartCost.Drawn());}

        // AI-025: developer-only D20 dense passage entry. Never saves, never reads the player save.
        void StartDensityFixture()
        {
            NewStateWithoutSaving();
            FirstMatchDensityFixture.Populate(state);
            FirstMatchTerrain.EnsureFog(state);
            FirstMatchTerrain.RecomputeFog(state);
            gameCamera.transform.position=new Vector3(FirstMatchDensityFixture.CameraTargetX,28,FirstMatchDensityFixture.CameraTargetZ-CameraGroundForward);
            paused=false;notice="D20 dense passage fixture.";
        }

        // AI-025: Web SendMessage target ("start", "end", "cycle").
        public void MeasureCommand(string command){telemetry?.Command(command);}
        void OnApplicationQuit(){if(FirstMatchMissions.Is(state))Save();telemetry?.Flush();}

        void BuildWorld()
        {
            gameCamera=Camera.main;
            if(gameCamera==null){var c=new GameObject("Portrait Camera"); gameCamera=c.AddComponent<Camera>(); c.tag="MainCamera";}
            gameCamera.orthographic=true; gameCamera.orthographicSize=AwarenessMinZoom(); gameCamera.transform.position=new Vector3(5,28,2.1f); gameCamera.transform.rotation=Quaternion.Euler(68,0,0);
            gameCamera.clearFlags=CameraClearFlags.SolidColor;
            gameCamera.backgroundColor=FirstMatchTerrainArt.Horizon;
            var light=FindAnyObjectByType<Light>(); if(light==null){var l=new GameObject("Painted key light").AddComponent<Light>();l.type=LightType.Directional;l.intensity=1.35f;l.transform.rotation=Quaternion.Euler(48,-32,0);}
            PrepareTargetPreview();
            presentation=new AshAndIronPresentation(gameCamera,materials);
            if(density||!FirstMatchFlow.Enabled)presentation.BuildWorld();else presentation.WarmUp(); // AI-489: with a menu, the world of the chosen map is made behind it
        }

        // AI-489: while the menu is up, what a start needs: the map's ground, then its world, then the two races' art. A match that can be returned to
        // keeps its world and its art. Pictures only: nothing here reads or changes a match.
        void PrepareStart()
        {
            if(presentation==null)return;
            if(flow.CanReturn){presentation.PrepareMap(flow.MapId);return;}
            if(flow.CampaignArtWanted(out var map,out var race0,out var race1)){if(presentation.PrepareMap(map,true))FirstMatchAtlasArt.PreloadStep(race0,race1);return;} // AI-524
            if(!presentation.PrepareMap(flow.MapId,true))return;
            var setup=flow.HasSave&&flow.Info.Setup!=null?flow.Info.Setup:flow.Choice;
            FirstMatchAtlasArt.PreloadStep(setup.playerRace,FirstMatchSetup.Opponent(setup));
        }

        // AI-144: the ground, props and fog follow the match's map. A map match opens on the player's Hall; First Land keeps its camera.
        void SyncWorld()
        {
            if(presentation==null||gameCamera==null)return;
            var terrain=FirstMatchTerrain.Of(state);var id=terrain==null?FirstMatchSettings.FirstLand:state.settings.map;
            if(presentation.WorldMap==id){if(presentation.TakeUnused())CentreOnHome();return;}
            presentation.BuildWorld(id);
            var p=gameCamera.transform.position;
            CentreOnHome(); // AI-392
        }
        // AI-392: the land between the bars never shows past the map edge, at any zoom; the dense fixture keeps its measured framing.
        void ClampCamera()
        {
            if(density||gameCamera==null||state==null)return;
            var h=Hud();
            float edge=h.TopPixels+TopSlack(hud,gameCamera.pixelHeight); /* AI-498: a town in a corner of the map can stand in the middle */
            gameCamera.transform.position=ClampToMap(gameCamera.transform.position,gameCamera.transform.eulerAngles.x,gameCamera.orthographicSize,gameCamera.pixelWidth,gameCamera.pixelHeight,hud.BottomPixels,edge,W,H); /* AI-460: the tall panel, so selecting never moves the camera */
            gameCamera.transform.position=ClampToMap(KeepExplored(gameCamera.transform.position,gameCamera.transform.eulerAngles.x,gameCamera.orthographicSize,gameCamera.pixelWidth,gameCamera.pixelHeight,hud.BottomPixels,h.TopPixels,state.humanVisibility,W,H),gameCamera.transform.eulerAngles.x,gameCamera.orthographicSize,gameCamera.pixelWidth,gameCamera.pixelHeight,hud.BottomPixels,edge,W,H); // AI-462: never only black
        }

        void NewMatch()
        {
            if(density){telemetry?.Marker("LOAD_START");StartDensityFixture();telemetry?.Marker("LOAD_END");return;}
            if(flow?.PracticeLaunchState==null&&saveRecoveryRequired&&!PreserveRecoveryFiles())return;
            telemetry?.Marker("LOAD_START");
            NewStateWithoutSaving();paused=false;Save();
            telemetry?.Marker("LOAD_END");
        }

        void NewStateWithoutSaving()
        {
            StopSession();ResetPresentationViews();queue.Clear();queue.Recorder=null;hallUpgradePending=false;placeBusy=false;pendingPlacementUpdate=null;placementSession++;workerQueueOpen=false;ClearCardTouches();
            if(flow!=null&&!flow.Launching){flow.Show();return;}ResetMatchFeedback();
            var handoff=flow?.PracticeLaunchState;
            var choice=flow?.LaunchChoice??new MatchSetup();
            if(handoff==null)flow?.ApplySavedKit(choice,flow.LaunchSettings); // AI-301g
            state=handoff??FirstMatchSetup.Start(choice,flow?.LaunchSettings,out _);
            if(handoff!=null)saveRecoveryRequired=false;
            if(state!=null&&handoff==null)StartSessionIfRequested(choice,state.settings); // AI-250b: ?backend=quantum hands the match to the session
            if(RecordSession&&state!=null)queue.Recorder=new MatchRecorder(choice,handoff!=null?state.settings:flow?.LaunchSettings); // AI-092 hook 5; AI-106: the settings preference (PLAY AGAIN: the ended match's own)
            if(state!=null&&session==null&&FirstMatchFxShowcase.On)FirstMatchFxShowcase.Add(state); // AI-400f: ?fxshow=1..4 developer captures
            if(state!=null&&session==null&&FirstMatchBuildingShowcase.On)FirstMatchBuildingShowcase.Add(state); // AI-309b: ?bshow=1 developer showcase
            if(state!=null&&session==null&&FirstMatchOrcShowcase.CoverOn)FirstMatchOrcShowcase.AddCover(state); // AI-319: ?cshow=1 occlusion captures
            if(state!=null&&session==null&&FirstMatchOrcShowcase.BaseOn)FirstMatchOrcShowcase.AddBase(state,(Application.absoluteURL??"").Contains("base448=100")?100:0); // AI-448: ?base448= crowded base captures
            if(state!=null&&session==null&&FirstMatchOrcShowcase.DwarfOn)FirstMatchOrcShowcase.AddDwarf(state); // AI-326: ?dshow=1 developer showcase (Dwarf atlas units)
            if(state!=null&&session==null&&FirstMatchOrcShowcase.ElfOn)FirstMatchOrcShowcase.AddElf(state); // AI-336: ?eshow=1 developer showcase (Elf atlas units)
            if(state!=null&&session==null&&FirstMatchOrcShowcase.UndeadOn)FirstMatchOrcShowcase.AddUndead(state); // AI-364: ?ushow=1 developer showcase (Undead atlas units and buildings)
            if(state!=null&&session==null&&FirstMatchOrcShowcase.On)FirstMatchOrcShowcase.Add(state); // AI-313e: ?oshow=1 developer showcase (Orc atlas units)
            ResetNewMatchInput();
            if(state!=null)ObserveIncome();
            var lead=ColourNews()+HeroNotice(state);if(lead.Length>0)ShowNotice(lead,Time.unscaledTime+HeroNoticeSeconds); // AI-459
            CentreOnHome(); // AI-392: PLAY AGAIN and every new match
            if(state!=null&&session==null&&FirstMatchFxShowcase.On&&gameCamera!=null){var v=FirstMatchFxShowcase.View(state);gameCamera.transform.position=new Vector3(v.x,gameCamera.transform.position.y,v.y-CameraGroundForward);} // AI-400f: captures look at the stage
        }

        // AI-459: the match's first line names the player's hero.
        const float HeroNoticeSeconds=6f;
        public static string HeroNotice(MatchState s)
        {
            if(FirstMatchGoal.Practice.Applies(s)||!FirstMatchSettings.HeroStart(s))return "";
            return FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(s,FirstMatchRaces.PlayerTeam),s.settings.heroes[0]==1?Role.Pathfinder:Role.Vanguard)+" leads your army. Tap a unit to select it.";
        }

        void Update()
        {
            targetPreview = default;
            if(graphicsLost||PracticeInBackground){ResetEdgeScroll();return;} // AI-406
            wallDragPreview=null;
            telemetry?.Frame(state?.tick??0);
            SoundFrame(); // AI-054
            DrainCardTouches();
            ForgetReleasedPresses(Input.touchCount>0||Input.GetMouseButton(0)||Input.GetMouseButtonUp(0)); // AI-496
            FirstMatchAtlasArt.PumpMenuHalls(); // AI-452: does nothing unless a race card asked
            flow?.OnlineUpdate(Time.unscaledDeltaTime); LeaveEndedSession(); UpdateRematch(); // AI-253a: the room lobby runs while the menu blocks the match; a finished session is left on the way back to the menu
            if(Input.GetKeyDown(KeyCode.Escape) && (flow == null || !flow.Back(Time.unscaledTime)) && state != null) EscapeKey();
            MenuPauseUpkeep(); // AI-457
            if(armed.Length>0&&FirstMatchTouchFlow.Disarms(menuOpen||(flow!=null&&(flow.ComfortVisible||flow.MatchHowVisible)),overviewOpen||EconomyShown,MapOrderArmed))Disarm(); // AI-301j
            ConfirmSkillCast(); // AI-301j
            MapLookHook(); // AI-521
            if(flow!=null&&flow.SetupVisible)PrepareStart(); // AI-468, AI-489
            if(flow!=null&&flow.Blocking)
            {
                accumulator=0;CloseEndedHud();CancelMouseGestures();wallDrag.Reset();
                if(flow.OnlyTapLock&&state!=null){SyncWorld();ClampCamera();RenderUnits();} // AI-489: the match is drawn while the tap lock runs; no input, no tick
                return;
            } // AI-092 hook 3
            if(SceneUpdate())return; // AI-537: a mission's talk scene holds the match
            bool locked=Rejoining;if(locked)LockOrders(); // AI-482
            if(Input.touchCount>0)
            {
                desktopInput=false;CancelMouseGestures();lastTouch=Time.unscaledTime;touchFrame.Clear();
                for(int i=0;i<Input.touchCount;i++){var t=Input.GetTouch(i);touchFrame.Add(new TouchSample(t.fingerId,t.phase,t.position));if(Hud().ToPixels(Hud().Menu).Contains(t.position))menuPress=Time.unscaledTime;}
                if(NativeLowerInput())touch.Cancel();
                else if(!locked&&EconomyTouchInput())touch.Cancel();
                else{AwarenessTouch();TouchFrame();}
            }
            else
            {
                NativeLowerInput();
                holdHintTouches.Clear();
                if(touch.Active)touch.Cancel();
                if(economyNativeTouch){economyNativeTouch=false;CancelEconomyPress();}
                if(state!=null&&Time.unscaledTime-lastTouch>TouchMouseQuiet)UpdateMouse((Vector2)Input.mousePosition); // the browser's mouse copy of a touch is not a click
            }
            WallDragLost(); // AI-416: a second finger, a system cancel or a right click took the drag away
            if(state==null){ResetEdgeScroll();return;}
            FirstMatchStartCost.Mark("update");SyncWorld();presentation?.DropPrepared(); // AI-468: a match holds nothing that was prepared for another map
            if(!locked&&Input.GetKeyDown(KeyCode.I))SelectIdleWorker();
            if(Input.GetKeyDown(KeyCode.A))CardKey(FirstMatchCommandCard.AttackMove); // AI-087: desktop A = ATTACK MOVE, S = STOP
            if(Input.GetKeyDown(KeyCode.S))CardKey(FirstMatchCommandCard.Stop);
            if(Input.touchCount==0)DesktopCamera();else EdgeCamera(false);
            if(!locked)ArmyGroupKeyboard();
            SelectionUpkeep();
            DepositUpkeep(); // AI-078
            if(presentation!=null){int mark=FirstMatchPointer.AttackTargetOf(state,FirstMatchSelection.Current(selectedGroup,selected));if(mark>0)presentation.CombatFx.SetAttackTarget(mark,FirstMatchCombatFx.Clock(Time.unscaledTime));else presentation.CombatFx.ClearAttackTarget();}
            if(placing.Active)PlacementUpkeep();
            if(!locked&&!nativeLower){RecruitInput();GroupInput();} // AI-125
            GroupFrame();ArmyTileFrame(); // AI-434, AI-306
            if(session!=null){SessionFrame();ObserveIncome();ArmyRallyUpkeep();} // AI-250b: the session owns the clock, Tick() never runs
            else if(!paused&&state.outcome.Length==0)
            {
                accumulator+=Mathf.Min(Time.deltaTime,.2f);ArmyRallyUpkeep();
                while(accumulator>=Step&&!paused&&!SceneDue){accumulator-=Step;Tick();}
            }
            PruneArmyGroups();
            pendingPlacementUpdate?.Invoke();
            if(paused)accumulator=0;
            if(armed.Length>0&&(paused||state.outcome.Length>0))Disarm();
            RefreshCard();
            LossFrame(); // AI-514
            if(placing.Active&&GhostShown){presentation?.ShowGhost(placing.Kind,wallDragPreview?.x??placing.X,wallDragPreview?.y??placing.Y,ghostReason.Length==0);if(FirstMatchWalls.IsWall(placing.Kind)&&wallCells!=null&&wallCells.Length>1)presentation?.ShowWallLine(wallCells,placing.Kind);else presentation?.ShowWallLine(null);}else{wallCells=null;presentation?.HideGhost();}
            ZoomDevHooks();ClampCamera();RenderUnits();FirstMatchStartCost.Mark("accepts_orders");presentation?.UpdateTransient();
            GoalFrame(); // AI-419
            if(Input.touchCount == 1) UpdateTargetPreview();
        }

        // AI-127 PC mouse (contract in FirstMatchPointer). One button gesture at a time: left selects (click) or box-selects
        // (drag; during placement a left drag pans), right orders on a clean release and a right drag does nothing, middle pans.
        void UpdateMouse(Vector2 point)
        {
            if(!Rejoining&&EconomyMouseInput(point))return;
            if(!mouseGesture.Active&&!mouseOrderGesture.Active&&!mousePanGesture.Active)
            {
                int button=Input.GetMouseButtonDown(FirstMatchPointer.Left)?FirstMatchPointer.Left:Input.GetMouseButtonDown(FirstMatchPointer.Right)?FirstMatchPointer.Right:Input.GetMouseButtonDown(FirstMatchPointer.Middle)?FirstMatchPointer.Middle:-1;
                if(button<0)return;
                if(Hud().ToPixels(Hud().Menu).Contains(point))menuPress=Time.unscaledTime;
                bool onHud=ConsumeHoldHint(point, Hud())||IsHud(point);desktopInput=true;
                if(button==FirstMatchPointer.Left){mouseAppend=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);mouseGesture.Down(point.x,point.y,Time.unscaledTime,onHud,boxMode:!Rejoining&&!EconomyShown&&(!placing.Active||PlacingWall));} // AI-416: a left drag draws the wall line
                else if(button==FirstMatchPointer.Right)mouseOrderGesture.Down(point.x,point.y,Time.unscaledTime,onHud);
                else mousePanGesture.Down(point.x,point.y,Time.unscaledTime,onHud);
            }
            if(mouseGesture.Active)
            {
                if(PlacingWall&&Input.GetMouseButtonDown(FirstMatchPointer.Right)){mouseGesture.Cancel();return;} // AI-416: right click abandons the drag
                if(Input.GetMouseButton(FirstMatchPointer.Left)&&mouseGesture.Move(point.x,point.y,out var mx,out var my))Pan(new Vector2(mx,my));
                if(PlacingWall&&mouseGesture.BoxDragging&&Input.GetMouseButton(FirstMatchPointer.Left))UpdateWallDrag(mouseGesture.BoxStart,point,false);
                if(Input.GetMouseButtonUp(FirstMatchPointer.Left)){if(mouseGesture.UpBox(point.x,point.y,out var mbox)){if(PlacingWall)UpdateWallDrag(mouseGesture.BoxStart,point,true);else CommitBox(mbox,mouseAppend||selectMode);}else if(mouseGesture.Up(point.x,point.y,Time.unscaledTime)&&!DismissEconomy())TryWorldTap(point,mouseAppend||selectMode,true);}
                else if(!Input.GetMouseButton(FirstMatchPointer.Left))mouseGesture.Cancel();
            }
            else if(mouseOrderGesture.Active)
            {
                if(Input.GetMouseButton(FirstMatchPointer.Right))mouseOrderGesture.Move(point.x,point.y,out _,out _);
                if(Input.GetMouseButtonUp(FirstMatchPointer.Right)){if(mouseOrderGesture.Up(point.x,point.y,Time.unscaledTime))TryMouseOrder(point);else Debug.Log("AI127_RIGHT kind=Drag units=0 reason=drag tick="+state.tick);}
                else if(!Input.GetMouseButton(FirstMatchPointer.Right))mouseOrderGesture.Cancel();
            }
            else if(mousePanGesture.Active)
            {
                if(Input.GetMouseButton(FirstMatchPointer.Middle)&&mousePanGesture.Move(point.x,point.y,out var px,out var py))Pan(new Vector2(px,py));
                if(!Input.GetMouseButton(FirstMatchPointer.Middle))mousePanGesture.Cancel();
            }
        }

        void CancelMouseGestures(){mouseGesture.Cancel();mouseOrderGesture.Cancel();mousePanGesture.Cancel();ResetEdgeScroll();}
        void OnApplicationFocus(bool focus){if(focus)return;targetPreview=default;holdHintTouches.Clear();touch?.Cancel();ClearCardTouches();CancelMouseGestures();}

        // AI-110 touch (contract in FirstMatchTouch): one finger taps, drags a box or pans; two fingers pan and pinch
        // and never select or order. SELECT on makes a tap toggle and a box add.
        void TouchFrame()
        {
            FilterHoldHintTouches(Hud());
            touch.Gesture.Patient=FirstMatchSkills.Arm(armed)!=0;touch.Frame(touchFrame,Time.unscaledTime,IsHud,TouchBoxStart,HoldAllowed);
            if(state==null)return;
            if(touch.PanPixels!=Vector2.zero)Pan(touch.PanPixels);
            if(touch.ZoomRatio!=1f){gameCamera.orthographicSize=ClampAwarenessZoom(gameCamera.orthographicSize*touch.ZoomRatio);}
            if(EconomyShown){placePress.Reset();if(touch.Tapped)DismissEconomy();return;} // AI-451: with the panel open the land only moves the map or closes it
            if(placing.Active&&!PlacingWall&&!menuOpen&&!paused&&state.outcome.Length==0){PlaceFinger();return;} // AI-432: press, drag, lift
            placePress.Reset();
            if(PlacingWall&&(touch.Boxed||touch.BoxDragging))
            {
                if(!touch.Multi&&!menuOpen&&!paused&&!placeBusy)
                    UpdateWallDrag(touch.Boxed?touch.ReleasedBoxStart:touch.Gesture.BoxStart,
                        touch.Boxed?touch.ReleasedBoxEnd:touch.Gesture.BoxEnd,touch.Boxed);
            }
            else if(touch.Boxed)TouchBox(touch.BoxPixels);
            else if(touch.Tapped)TryWorldTap(touch.TapPoint,selectMode);
        }

        // AI-212: a one-finger drag begins as a box only in SELECT mode, with the placement ghost up, or on an own unit or building;
        // on empty ground (or an enemy) it pans the camera, like the Phaser touch drag. Presentation only.
        bool TouchBoxStart(Vector2 p)
        {
            if(EconomyShown||Rejoining)return false; // AI-482: a drag only looks around
            if(state==null||selectMode||placing.Active)return true;
            if(!GroundHit(gameCamera.ScreenPointToRay(p),out var hit))return false;
            int x=Mathf.RoundToInt(hit.point.x),y=Mathf.RoundToInt(hit.point.z);
            var u=NearestAt(x,y,out _);
            return (u!=null&&u.team==0)||FirstMatchPlacement.OwnBuildingAt(state,x,y)!=null;
        }

        // AI-418: hold-then-drag boxes only when a finger on the land could not mean something else (placing, an armed order,
        // an open menu or sheet). HUD starts, pans and second fingers are already out in FirstMatchTouch.
        bool HoldAllowed()=>state!=null&&!Rejoining&&!EconomyShown&&!placing.Active&&armed.Length==0&&sheet==SheetKind.None&&!menuOpen&&!paused&&state.outcome.Length==0;

        // AI-212: BASE centres the camera on the player's Town Hall (the first live own headquarters).
        void DrawBase(Rect rect)
        {
            var hall=state.units.Find(u=>u.team==FirstMatchRaces.PlayerTeam&&u.hp>0&&FirstMatchSimulation.IsHeadquarters(u));
            bool wasEnabled=GUI.enabled;
            GUI.enabled=wasEnabled&&hall!=null;
            bool pressed=IconBtn(rect,Cased("BASE"),p2Style,FirstMatchHudIcons.Base);
            GUI.enabled=wasEnabled;
            if(!pressed)return;
            gameCamera.transform.position=new Vector3(hall.x,gameCamera.transform.position.y,hall.y-CameraGroundForward);
            presentation?.ShowMarker(hall.x,hall.y,MarkerKind.Select);
            Debug.Log("AI212_BASE_JUMP x="+hall.x+" y="+hall.y+" tick="+state.tick);
        }

        // A one-finger selection drag outside placement.
        void TouchBox(Rect box)
        {if(Rejoining)return;
            if(SheetTap())return;
            if(menuOpen){menuOpen=false;newUntil=-1f;return;}
            if(placing.Active)return;
            CommitBox(box,selectMode);
        }

        // Prunes the dead and hidden from the selection. A group losing a unit to death keeps its armed command, sub-card and tab;
        // any other change clears them (AI-087). AI110_SELECTION_EMPTIED says why a unit selection became empty.
        void SelectionUpkeep()
        {
            var before=FirstMatchCommandCard.SelectionKey(selected,selectedGroup,siteSel,enemySel);var was=FirstMatchSelection.Current(selectedGroup,selected);
            FirstMatchGroup.Prune(state,selectedGroup);
            if(FirstMatchGroup.IsGroup(selectedGroup)&&!Alive(selected))selected=selectedGroup[0];
            else if(!FirstMatchGroup.IsGroup(selectedGroup)&&was.Count>0&&!Alive(selected)){int live=was.Find(Alive);selected=live>0?live:-1;}
            if(siteSel>0&&state.buildings.Find(b=>b.id==siteSel&&b.hp>0)==null)siteSel=-1;
            if(enemySel>0){var e=Find(enemySel);if(e==null||e.hp<=0||e.team==0||!FirstMatchSimulation.TeamSees(state,0,e)||FirstMatchSelection.Has(state,selectedGroup,selected)||siteSel>0)enemySel=-1;}
            var sk=FirstMatchCommandCard.SelectionKey(selected,selectedGroup,siteSel,enemySel);
            bool has=selected>0&&Alive(selected);
            if(sk!=before&&before==selKey&&has)selKey=sk; // only deaths changed it
            if(sk!=selKey)confirm="";
            if(sk!=selKey){selKey=sk;Disarm();buildOpen=false;cardTab="";workerQueueOpen=false;CloseSheet();armyPage=0;}
            if(sheet!=SheetKind.None&&(paused||state.outcome.Length>0))CloseSheet();
            if(selHad&&!has){selEmptied=selWhy.Length>0?selWhy:"died";Debug.Log("AI110_SELECTION_EMPTIED reason="+selEmptied+" tick="+state.tick);}
            selHad=has;selWhy="";
        }
        bool Alive(int id){var u=id>0?Find(id):null;return u!=null&&u.hp>0;}

        // AI-127: arrow keys pan and the wheel zooms (same 6..19 range as the pinch) while the pointer is over the land.
        void DesktopCamera()
        {
            float kx=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0),ky=(Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0);
            bool keyPan=kx!=0||ky!=0;
            if(keyPan)Pan(new Vector2(kx,ky)*Screen.height*.9f*Time.unscaledDeltaTime);
            EdgeCamera(keyPan);
            float wheel=Input.mouseScrollDelta.y;
            if(wheel!=0&&!IsHud(Input.mousePosition)){gameCamera.orthographicSize=ClampAwarenessZoom(gameCamera.orthographicSize*Mathf.Pow(.9f,wheel));}
        }

        HudLayout hud;int hudW=-1,hudH=-1;Rect hudSafe;
        // AI-438: screen pixels per CSS px on the Web page; 1 elsewhere.
        float hudRatio=1f;
#if UNITY_WEBGL && !UNITY_EDITOR
        [System.Runtime.InteropServices.DllImport("__Internal")] static extern float AshAndIronPixelRatio();
        static float PagePixelRatio()=>AshAndIronPixelRatio();
#else
        static float PagePixelRatio()=>1f;
#endif
        bool hudLarge; // AI-473
        HudLayout Hud(){var safe=Screen.safeArea;var ratio=PagePixelRatio();if(hudW!=Screen.width||hudH!=Screen.height||hudSafe!=safe||hudRatio!=ratio||hudLarge!=FirstMatchComfort.LargeText){hudLarge=FirstMatchComfort.LargeText;hudW=Screen.width;hudH=Screen.height;hudSafe=safe;hudRatio=ratio;hud=FirstMatchHud.Compute(Screen.width,Screen.height,safe,ratio);}var m=state==null?hud:FirstMatchHud.WithMapShape(hud,W,H); // AI-443
            if(state!=null){bool up=PanelUp;TrackPanel(up);if(placing.Active)m=FirstMatchHud.Shrunk(m,true);else if(!up)m=FirstMatchHud.Shrunk(m,false);} // AI-460: nothing selected takes only what it uses
            if(placing.Active&&StopInRow){m.Stop=m.StopRow;return m;} // AI-432
            return WithSkills(OrderMap(m));}
        // The sheet stays HUD for a moment after an item closes it: a fast tap reaches OnGUI before Update sees the press.
        // AI-110: also for a moment after a press on MENU, so a second tap in the same frame cannot reach the land under the sheet.
        bool IsHud(Vector2 p)=>IsHud(p,includeBars:true);
        bool IsHud(Vector2 p,bool includeBars)=>AwarenessIsHud(p)||ExitHit(p)||(includeBars&&Hud().IsHud(p.y,Screen.height))||EconomyHit(p)||TrainStripHit(p)||CombatHudHit(p,Hud())||(FirstMatchHud.SheetGuard(menuOpen,Time.unscaledTime,menuShut,menuPress,MenuGrace)&&Hud().ToPixels(MenuArea()).Contains(p))||(FirstMatchHud.SheetGuard(sheet!=SheetKind.None,Time.unscaledTime,sheetShut,-1f,MenuGrace)&&Hud().ToPixels(FirstMatchSheet.Compute(Hud(),sheet!=SheetKind.None?sheet:sheetLast).Panel).Contains(p))||(sheet==SheetKind.Build&&Hud().ToPixels(FirstMatchSheet.InfoShown(Hud(),FirstMatchSheet.Compute(Hud(),SheetKind.Build),buildInfoKind.Length>0)).Contains(p)); // AI-207: the strip is HUD too; AI-130j: a press on the sheet is HUD
        SheetKind sheetLast=SheetKind.Hall;
        // AI-130j: a world tap, right click or box drag while a sheet is open only closes it. No order reaches a unit.
        // AI-370: a tap on an own unit closes the sheet and goes on to select it (placement started from the build sheet ends); any other world tap only closes the sheet.
        bool tapOnOwnUnit;
        bool SheetTap(){bool unit=tapOnOwnUnit;tapOnOwnUnit=false;if(!FirstMatchSheet.ConsumesWorldTap(sheet))return false;if(unit){CloseSheet();if(placing.Active)CancelPlacement();return false;}CloseSheet();return true;}
        bool OwnUnitAtPoint(Vector2 point)
        {
            if(state==null||gameCamera==null||!GroundHit(gameCamera.ScreenPointToRay(point),out var hit))return false;
            int x=Mathf.RoundToInt(hit.point.x),y=Mathf.RoundToInt(hit.point.z);
            var cover=CoverAt(point); // AI-392
            var u=BodyAt(point,0f,cover);
            if(u==null){u=NearestAt(x,y,out var d,false,cover);if(FirstMatchTouchFlow.BesideIsGround(FirstMatchSelection.Has(state,selectedGroup,selected),false,u,d))u=null;} // AI-413
            return u!=null&&u.team==0&&u.hp>0;
        }
        // AI-370: any menu state a unit tap leaves behind (MORE page, queue page, BUILD sub-card, sheet) closes with the selection.
        void CloseUnitMenus(){confirm="";buildOpen=false;workerQueueOpen=false;CloseSheet();}
        void OpenSheet(SheetKind kind,int site){if(kind==SheetKind.Build)FirstMatchSheet.Tiles=FirstMatchSheet.ShownKinds(state).Length; // AI-527
            economyOpen=false;sheet=kind;sheetLast=kind;sheetSite=site;Disarm();buildOpen=false;menuOpen=false;Debug.Log("AI130J_SHEET open="+kind+" site="+site+" tick="+state.tick);}
        // AI-441: the result page is up and this frame never reaches RefreshCard, so whatever still lies over the match is closed here.
        void CloseEndedHud(){if(state==null||state.outcome.Length==0)return;CloseSheet();economyOpen=overviewOpen=menuOpen=false;recruitFinger=false;if(placing.Active)FinishPlacement(true);}
        void CloseSheet(){if(sheet==SheetKind.None)return;Debug.Log("AI130J_SHEET close="+sheet+" tick="+state.tick);sheet=SheetKind.None;sheetSite=-1;sheetShut=Time.unscaledTime;buildInfoKind="";}
        const float MenuGrace=.3f;float menuShut=-1f;
        public static bool GroundHit(Ray ray,out RaycastHit hit)=>Physics.Raycast(ray,out hit,100);
        // Screen point to ground cell; a miss outside the map shows the reject toast.
        bool WorldCell(Vector2 point,bool mouse,out int x,out int y)
        {
            x=y=0;var ray=gameCamera.ScreenPointToRay(point);
            if(!GroundHit(ray,out var hit)){var m=mouse?FirstMatchHud.DesktopMissNotice:FirstMatchHud.MissNotice;Reject(m,0,0,false);toast.Show(m,Time.unscaledTime);return false;}
            x=Mathf.RoundToInt(hit.point.x);y=Mathf.RoundToInt(hit.point.z);return true;
        }

        // The visible unit nearest the cell within 1.6 cells, by its rendered feet; enemies in fog are skipped. With attackReach
        // (ATTACK armed, AI-110) a visible enemy within FirstMatchSelection.AttackTapCells wins over anything else.
        MatchUnit NearestAt(int x,int y,out float d,bool attackReach=false,MatchUnit cover=null)
        {
            MatchUnit nearest=null,foe=null;d=1.6f;float fd=FirstMatchSelection.AttackTapCells;
            foreach(var u in state.units){if(u.team!=0&&!FirstMatchSimulation.TeamSees(state,0,u))continue;if(Covered(u,cover))continue;var feet=new Vector2(u.x,u.y);if(presentation!=null&&presentation.TryGetRenderedPosition(u.id,out var renderedFeet))feet=renderedFeet;float n=Vector2.Distance(feet,new Vector2(x,y));if(n<d){nearest=u;d=n;}if(attackReach&&u.team!=0&&u.hp>0&&n<fd){foe=u;fd=n;}}
            if(foe!=null){d=fd;return foe;}
            return nearest;
        }

        // AI-308, AI-411: the visible unit under the touch point: any opaque pixel of its drawing (head to feet), or the finger-sized body rect around its
        // middle. Several: FirstMatchTapPick.Unit. None: null, and the foot-radius pick of NearestAt stays. Presentation only; reads views, writes nothing.
        // AI-389: with margin > 0 only real units (never a structure) count, by the body rect grown by the margin. enemies: the pick of an ATTACK order.
        MatchUnit BodyAt(Vector2 screen,float margin=0f,MatchUnit cover=null,bool enemies=false)
        {
            if(gameCamera==null||presentation==null)return null;
            var bodies=tapBodies; bodies.Clear(); MatchUnit hit=null;
            foreach(var u in state.units)
            {
                if(u.hp<=0||(u.team!=0&&!FirstMatchSimulation.TeamSees(state,0,u))||(margin>0f&&FirstMatchSimulation.IsHeadquarters(u))||(enemies&&(u.team==0||FirstMatchSimulation.IsHeadquarters(u))))continue;
                if(!views.TryGetValue(u.id,out var v)||v==null||!v.activeInHierarchy)continue;
                var art=v.transform.Find("painted sprite");var sr=art!=null?art.GetComponent<SpriteRenderer>():null;if(sr==null||sr.sprite==null)continue;
                var drawn=FirstMatchTapPick.DrawnRect(gameCamera,sr);
                var rect=presentation.DrawnOverSite(u.id)?drawn:FirstMatchTapPick.BoundsRect(gameCamera,sr); // AI-410: a builder over its site is hit by its whole drawing, else the building takes the tap
                var body=presentation.BodyScale(u);
                var troop=Rect.zero;bool armed=!presentation.DrawnOverSite(u.id)&&FirstMatchTapPick.Troop(gameCamera,sr,u.kind,ref rect,out troop); // AI-477: body and shield, not the weapon
                if(body<1f)rect=FirstMatchTapPick.Grow(rect,gameCamera.WorldToScreenPoint(art.position),1f/body); // AI-469: a smaller drawing keeps the full-size touch area
                if(margin>0f){rect.xMin-=margin;rect.yMin-=margin;rect.xMax+=margin;rect.yMax+=margin;}
                bool opaque=!FirstMatchSimulation.IsHeadquarters(u)&&drawn.Contains(screen)&&OpaqueAt(sr,screen); // a Hall is a building: its roof goes to BuildingBodyAt, which snaps the order to it
                if(opaque&&armed&&screen.y>troop.yMax&&FirstMatchRaces.RoleOf(u.kind)==Role.Polearm){opaque=false;rect=FirstMatchTapPick.Join(rect,drawn);} // AI-477: a spear over its owner's head gives way to the body it crosses
                if((!opaque&&!rect.Contains(screen))||Covered(u,cover))continue; // AI-392
                var feet=new Vector2(u.x,u.y);if(presentation.TryGetRenderedPosition(u.id,out var rf))feet=rf;
                bodies.Add(new TapBody{id=u.id,order=sr.sortingOrder,rect=opaque?FirstMatchTapPick.Join(rect,drawn):rect,feetY=FirstMatchTapPick.Depth(sr,presentation.SortDepth(u.id,feet.y)),feetScreen=gameCamera.WorldToScreenPoint(new Vector3(feet.x,.4f,feet.y)),painted=true,opaque=opaque});
            }
            var id=FirstMatchTapPick.Unit(bodies,screen);
            if(id>=0)foreach(var u in state.units)if(u.id==id){hit=u;break;}
            return hit;
        }

        // AI-371: the visible building (finished or foundation, either team, Halls included) whose drawn sprite bounds or footprint rectangle covers the touch point.
        // Several: the same tie-break as BodyAt. Presentation only; the caller reads its anchor cell, nothing is written.
        MatchUnit BuildingBodyAt(Vector2 screen)
        {
            if(gameCamera==null||presentation==null)return null;
            var bodies=tapBodies; bodies.Clear(); var lookup=tapBuildingLookup; lookup.Clear();
            void Add(MatchUnit b)
            {
                if(b.hp<=0||!views.TryGetValue(b.id,out var v)||v==null||!v.activeInHierarchy)return;
                if(b.team!=0&&!(FirstMatchSimulation.IsHeadquarters(b)?FirstMatchSimulation.TeamSees(state,0,b):FirstMatchTerrain.Fog(state,b.x,b.y)==2))return;
                var art=v.transform.Find("painted sprite");var sr=art!=null?art.GetComponent<SpriteRenderer>():null;
                float hf=FirstMatchTapPick.FootHalf(b.kind);var c0=(Vector2)gameCamera.WorldToScreenPoint(new Vector3(b.x-hf,0,b.y-hf));var c1=(Vector2)gameCamera.WorldToScreenPoint(new Vector3(b.x+hf,0,b.y+hf));
                var rect=Rect.MinMaxRect(Mathf.Min(c0.x,c1.x),Mathf.Min(c0.y,c1.y),Mathf.Max(c0.x,c1.x),Mathf.Max(c0.y,c1.y));
                var joined=sr!=null?sr.sprite:null;if(sr!=null)sr.sprite=FirstMatchAtlasArt.PlainWall(joined); // AI-400g: the tap area is the whole piece's
                try{
                if(sr!=null&&sr.sprite!=null)rect=FirstMatchTapPick.Join(rect,FirstMatchTapPick.BoundsRect(gameCamera,sr));
                if(!rect.Contains(screen))
                {   // AI-411: or on a drawn pixel outside that area (a roof, a tower top)
                    if(sr==null||sr.sprite==null)return;
                    var drawn=FirstMatchTapPick.DrawnRect(gameCamera,sr);if(!drawn.Contains(screen)||!OpaqueAt(sr,screen))return;
                    rect=drawn;
                }
                lookup[b.id]=b;
                bodies.Add(new TapBody{id=b.id,order=sr==null?0:FirstMatchRaces.IsWall(b.kind)?6:sr.sortingOrder,rect=rect,feetY=b.y,feetScreen=gameCamera.WorldToScreenPoint(new Vector3(b.x,.4f,b.y)),painted=true});
                }finally{if(sr!=null)sr.sprite=joined;}
            }
            foreach(var b in state.buildings)Add(b);
            foreach(var u in state.units)if(FirstMatchSimulation.IsHeadquarters(u))Add(u);
            var id=FirstMatchTapPick.Body(bodies,screen);
            return id>=0&&lookup.TryGetValue(id,out var hit)?hit:null;
        }

        // AI-411: the drawn pixel under the point. An atlas is not readable: FirstMatchSpriteAlpha reads it back.
        bool OpaqueAt(SpriteRenderer sr,Vector2 screen)=>TexelAt(sr,screen,out int px,out int py)&&FirstMatchSpriteAlpha.Opaque(sr.sprite,px,py);

        // A clean tap (touch) or left click (mouse). The touch tap selects or orders (AI-110); the PC left click only selects (AI-127).
        void TryWorldTap(Vector2 point,bool append=false,bool mouse=false)
        {
            if(IsHud(point)||VanishedSkillHit(point,Time.unscaledTime))return; // AI-514
            if(Rejoining){menuOpen=false;return;} // AI-482
            bool ownTap=OwnUnitAtPoint(point);tapOnOwnUnit=ownTap; // AI-370: a tap on an own unit selects it even with a building menu or sheet open
            if(SheetTap())return;
            if(MenuTapConsumed(ownTap))return; // AI-380: the MENU sheet does the same
            if(!WorldCell(point,mouse,out int x,out int y))return;
            markScreen=point;markScreenAt=Time.unscaledTime;
            tapScreen=point;tapClock=Time.unscaledTime;tapSlack=FirstMatchTouchFlow.Slack(Time.unscaledDeltaTime);tapPixels=FirstMatchTouchFlow.DoubleTapPixels(Screen.dpi); // AI-380: real time and dp, not per frame
            WorldTapAt(x,y,append,mouse);
        }

        // AI-380: a world tap with the MENU open only closes it (never an order; the guard also blocks a move for a moment); on an own unit it closes
        // the menu and goes on to select that unit. A sheet does the same in SheetTap. True = the tap is used up.
        bool MenuTapConsumed(bool ownUnit)
        {
            var act=FirstMatchTouchFlow.Menu(menuOpen,ownUnit);
            if(act==MenuTap.Pass)return false;
            menuOpen=false;newUntil=-1f;
            if(act==MenuTap.CloseAndSelect)return false;
            orderGuardUntil=Time.unscaledTime+FirstMatchTouchFlow.OrderGuardSeconds;Debug.Log("AI380_MENU_TAP swallowed=1");return true;
        }

        void WorldTapAt(int x,int y,bool append,bool mouse)
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,x,y,true);return;}
            if(paused){Reject("Paused. Tap Resume to select or command.",x,y,true);return;}
            if(placing.Active){PlacementTap(x,y);return;}
            var pick=PickWorldTap(x,y,tapScreen,append,mouse,true);
            x=pick.X;y=pick.Y;
            tapCover=pick.Cover;
            var nearest=pick.Nearest;
            if(nearest==null||nearest.team!=0||append||armed.Length>0)doubleTap.Clear();
            if(armed.Length>0){ArmedTap(x,y,nearest);return;}
            if(mouse)
            {
                if(!append&&TrySelectFoundation(x,y,pick.Distance,pick.ForcedSite))return;
                if(!append&&TrySelectSite(x,y,nearest!=null?pick.Distance:9f,pick.ForcedSite))return;
                LeftClick(x,y,nearest,append);return;
            }
            if(append){if(nearest!=null&&nearest.team==0)ToggleUnit(nearest);else Reject(FirstMatchSelection.SelectOnNotice,x,y,true);return;}
            TouchTap(pick);
        }

        TapPick PickWorldTap(int x,int y,Vector2 tapScreen,bool append,bool mouse,bool report)
        {
            var cover=armed==FirstMatchCommandCard.ArmAttack?null:CoverAt(tapScreen); // AI-392: a unit hidden here cannot win; an armed ATTACK still reaches it
            var nearest=NearestAt(x,y,out var d,armed==FirstMatchCommandCard.ArmAttack,cover);
            var body=BodyAt(tapScreen,0f,cover,armed==FirstMatchCommandCard.ArmAttack);
            var marked=armed.Length==0&&!append&&IsPractice?PracticeTapUnit(tapScreen):null;if(marked!=null){body=marked;cover=null;} // AI-107e
            var contest=armed.Length==0&&!append?(cover!=null&&cover.team==0?cover:BuildingUnder(x,y,tapScreen)):null; // AI-389: the own building whose hit area holds the tap
            if(armed.Length==0&&(contest!=null||nearest==null)&&(body==null||FirstMatchSimulation.IsHeadquarters(body)))body=BodyAt(tapScreen,FirstMatchTouchFlow.TouchMarginPixels(Screen.dpi),cover)??body;
            if(body!=null){nearest=body;var bf=new Vector2(body.x,body.y);if(presentation!=null&&presentation.TryGetRenderedPosition(body.id,out var bfr))bf=bfr;d=FirstMatchSimulation.IsHeadquarters(body)?Mathf.Min(1.6f,Vector2.Distance(bf,new Vector2(x,y))):-1f;} // AI-389: -1 = the finger is on the unit, no building takes the tap
            if(!mouse&&!append&&armed.Length==0&&FirstMatchTouchFlow.BesideIsGround(FirstMatchSelection.Has(state,selectedGroup,selected),body!=null,nearest,d)){nearest=null;d=1.6f;} // AI-413
            if(body==null&&armed.Length==0&&!append&&HiddenWorker(nearest)&&!FirstMatchSelection.Has(state,selectedGroup,selected)&&siteSel<=0&&enemySel<=0&&FirstMatchDepositInfo.TryPick(state,depositSites??FirstMatchDepositInfo.Sites(state),x,y,out _)){nearest=null;d=1.6f;} // AI-078
            if(nearest!=null&&armed==FirstMatchCommandCard.ArmRepair&&nearest.team==0&&FirstMatchSimulation.IsHeadquarters(nearest)){x=nearest.x;y=nearest.y;} // the body pick found the Hall; Repair reads the cell
            else if(nearest==null&&FirstMatchTapPick.SnapsTo(armed)) // AI-371: no unit under the finger, so the drawn building (roof, walls or footprint corner) is the target
            {
                var bld=BuildingBodyAt(tapScreen);if(cover!=null)bld=cover; // AI-392: the painted building first
                if(bld!=null){x=bld.x;y=bld.y;if(FirstMatchSimulation.IsHeadquarters(bld)){nearest=bld;d=0;}}
            }
            MatchUnit forcedSite=null;
            if(contest!=null&&body==null&&nearest!=null&&nearest.team==0&&!FirstMatchSimulation.IsHeadquarters(nearest)) // AI-380, AI-389: a tap in a building's hit area that misses every unit body selects the building, not the unit nearby
            {
                if(report)Debug.Log("AI389_BUILDING_TAP unit="+nearest.id+" building="+contest.id);x=contest.x;y=contest.y;
                if(FirstMatchSimulation.IsHeadquarters(contest)){nearest=contest;d=0;}else{nearest=null;d=9f;forcedSite=contest;}
            }
            return new TapPick { X=x, Y=y, Nearest=nearest, Distance=d, ForcedSite=forcedSite, Cover=cover };
        }

        MatchUnit BuildingUnder(int x,int y,Vector2 screen)
        {
            if(gameCamera==null||presentation==null)return FirstMatchTouchFlow.BuildingAtCell(state,x,y);
            var b=BuildingBodyAt(screen);return b!=null&&b.team==0?b:null;
        }

        // AI-110 one-finger tap (Phaser battle.ts click with touch): an own unit is selected (a double-tap selects its kind in
        // view); with nothing selected a visible enemy is shown for information; otherwise the selection is ordered through the
        // PC right-click resolver (FirstMatchPointer): enemy = Attack by the combat units, ground = Move.
        // AI-148: the visible living enemy unit within 1.6 cells of the tap (rendered feet), for the crowded-tap rule.
        MatchUnit EnemyUnitAt(int x,int y,MatchUnit cover)
        {
            MatchUnit best=null;float bd=1.6f;
            foreach(var u in state.units){if(u.team==0||u.hp<=0||!FirstMatchSimulation.TeamSees(state,0,u)||Covered(u,cover))continue;var feet=new Vector2(u.x,u.y);if(presentation!=null&&presentation.TryGetRenderedPosition(u.id,out var rf))feet=rf;float n=Vector2.Distance(feet,new Vector2(x,y));if(n<bd){bd=n;best=u;}}
            return best;
        }
        MatchUnit CrowdedTarget(int x,int y,MatchUnit nearest)=>FirstMatchPointer.CrowdedEnemy(state,FirstMatchSelection.Current(selectedGroup,selected),nearest,EnemyUnitAt(x,y,tapCover),x,y);

        void TouchTap(TapPick pick)
        {
            var ids = TapSelection();
            var tap = ResolveTouch(pick, ids, FirstMatchPointer.Actors(state, ids), tapScreen, tapClock, tapPixels, tapSlack);
            int x = pick.X, y = pick.Y;
            if(tap.Foundation!=null){ApplyFoundationTap(tap.Foundation,tap.Order.Kind==PointerOrderKind.Resume,x,y);return;}
            if(tap.Site!=null){SelectSite(tap.Site);return;}
            if(tap.Crowded)Debug.Log("AI148_CROWDED_TAP target="+tap.Nearest.id+" tick="+state.tick);
            if(tap.OwnUnit){PickOwn(tap.Nearest);return;}
            if(tap.Guarded){Debug.Log("AI380_ORDER_GUARD");return;}
            if(!tap.Work&&!FirstMatchSelection.Has(state,selectedGroup,selected))
            {
                if(tap.Nearest!=null){SelectEnemy(tap.Nearest);return;}
                if(siteSel>0||enemySel>0){Deselect();return;}
                if(TryShowDeposit(x,y))return; // AI-078
                if(DepositShown){Deselect();return;}
                Reject("Select a unit first, then tap the ground.",x,y,true);return;
            }
            var o=FirstMatchPointer.WithActors(state,ids,tap.Order);
            Debug.Log("AI110_TAP kind="+o.Kind+" x="+x+" y="+y+" units="+o.Ids.Length+" target="+o.Target+" tick="+state.tick);
            if(o.Kind==PointerOrderKind.None){Deselect();return;}
            if(o.Kind!=PointerOrderKind.Move){ExecutePointer(o);return;}
            switch(FirstMatchGroup.Route(selectedGroup,selected))
            {
                case GroundRoute.Group:IssueGroupOrder("Move",x,y);break;
                case GroundRoute.Single:Issue("Move",x,y,0);break;
                default:Reject("Select a unit first, then tap the ground.",x,y,true);break;
            }
        }

        // An own unit under a tap or left click: a second one on the same unit within FirstMatchDoubleTap.Seconds selects every
        // own unit of that kind in view (Phaser selectSameKind); the Hall never counts.
        void PickOwn(MatchUnit u)
        {
            if(!FirstMatchSimulation.IsHeadquarters(u)&&doubleTap.Check(u.id,tapScreen,tapClock,u.kind,tapPixels,tapSlack)){SelectSameKind(u);return;}
            SelectUnit(u);
        }

        void SelectSameKind(MatchUnit u)
        {
            var ids=FirstMatchSelection.SameKind(state,u,v=>gameCamera==null||LandPixels().Contains(ScreenPoint(v)));
            FirstMatchSelection.Commit(new List<int>(ids),ref selected,selectedGroup);siteSel=-1;enemySel=-1;CloseUnitMenus();
            notice=FirstMatchSelection.Counts(state,ids)+" selected.";
            Debug.Log("AI110_SELECT mode=same-kind kind="+u.kind+" units="+ids.Length+" tick="+state.tick);
        }
        Rect LandPixels(){var h=Hud();return new Rect(0,h.BottomPixels,Screen.width,Screen.height-h.BottomPixels-h.TopPixels);}

        // AI-127 left click: an own unit is selected (Shift or SELECT toggles it; a double-click selects its kind in view, AI-110),
        // a visible enemy is shown for information, empty ground clears the selection as Phaser battle.ts click does. It never orders.
        void LeftClick(int x,int y,MatchUnit nearest,bool append)
        {
            if(nearest!=null&&nearest.team==0){if(append&&!FirstMatchSimulation.IsHeadquarters(nearest))ToggleUnit(nearest);else PickOwn(nearest);return;}
            if(append)return;
            if(nearest!=null){SelectEnemy(nearest);return;}
            if(FirstMatchSelection.Has(state,selectedGroup,selected)||siteSel>0||enemySel>0){Deselect();return;}
            if(!TryShowDeposit(x,y)&&DepositShown)Deselect(); // AI-078
        }

        void SelectUnit(MatchUnit unit)
        {
            selected=unit.id;siteSel=-1;enemySel=-1;selectedGroup.Clear();CloseUnitMenus();notice=unit.kind+" selected.";
            presentation?.ShowMarker(unit.x,unit.y,MarkerKind.Select);
            Debug.Log("AI023_SELECT unit="+unit.id+" kind="+unit.kind);
        }

        // AI-127 right click (release without a drag). The menu sheet and the placement ghost take it first, as a tap does.
        void TryMouseOrder(Vector2 point)
        {if(Rejoining)return;
            if(IsHud(point)||VanishedSkillHit(point,Time.unscaledTime))return; // AI-514
            if(SheetTap())return;
            if(menuOpen){menuOpen=false;newUntil=-1f;return;}
            if(placing.Active){CancelPlacement();return;} // Phaser orderAt: a right click drops the ghost
            if(WorldCell(point,true,out int x,out int y)){markScreen=point;markScreenAt=Time.unscaledTime;aimed=BodyAt(point,0f,null,true);MouseOrderAt(x,y);aimed=null;} // AI-411
        }

        MatchUnit aimed; // AI-411: the enemy drawn under a right click
        MatchUnit CrowdedOrNearest(int x,int y){tapCover=null;if(aimed!=null)return aimed;var n=NearestAt(x,y,out _);return CrowdedTarget(x,y,n)??n;}

        void MouseOrderAt(int x,int y)
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,x,y,true);return;}
            if(paused){Reject("Paused. Tap Resume to select or command.",x,y,true);return;}
            bool advance=armed==FirstMatchCommandCard.ArmAdvance;
            var o=FirstMatchPointer.Resolve(state,FirstMatchSelection.Current(selectedGroup,selected),x,y,CrowdedOrNearest(x,y),advance);
            Debug.Log("AI127_RIGHT kind="+o.Kind+" x="+x+" y="+y+" units="+o.Ids.Length+" target="+o.Target+" reason="+(o.Reason.Length>0?o.Reason:"ok")+" tick="+state.tick);
            if(o.Kind==PointerOrderKind.None){notice="Select units first, then right-click to order.";return;}
            ExecutePointer(o);
        }

        // The resolved order of a PC right click or a touch tap (AI-110: one resolver for both devices).
        void ExecutePointer(PointerOrder o)
        {
            Disarm();
            if(o.Kind==PointerOrderKind.Resume){AssignSite(state.buildings.Find(b=>b.id==o.Target),true);return;}
            Order(o.Order,o.Ids,o.X,o.Y,o.Target,o.Kind==PointerOrderKind.Gather?(Action)(()=>{var at=FirstMatchPointer.GatherCell(state,o);AddOrderMark(at.x,at.y,false);if(FirstMatchDeposits.Inspect(state,o.X,at.x,at.y,out var left))toast.Info(DepositName(o.X)+": "+left+" left.",Time.unscaledTime);}):null);
        }

        static bool Walks(string order)=>order=="Move"||order=="Advance"||order==FirstMatchFerry.UnloadOrder; // AI-446

        void Reject(string message,int x,int y,bool world)
        {
            notice=message;if(message==FirstMatchSimulation.ShipWaterNotice||message==FirstMatchSimulation.ShipMixedNotice||message==FirstMatchSimulation.HarborCoastNotice)toast.Show(message,Time.unscaledTime); // AI-163b: the ship and coast notices also toast
            if(AttackOwnsHeader())toast.Show(message,Time.unscaledTime); // AI-451: the top line is taken, so the refusal is a toast
            rejectSeq++;telemetry?.Intent(world?"world":"hud",false,"reason="+rejectSeq);
            Debug.Log("AI023_REJECT seq="+rejectSeq+" reason="+message);
            if(world&&!MarkBlocked(message,x,y))presentation?.ShowMarker(x,y,MarkerKind.Reject);
            if(IsPractice)toast.Show(message,Time.unscaledTime); // AI-107e: the lesson line has the top line, so a refusal is a toast under it
        }

        void Issue(string order,int x,int y,int target)
        {
            bool world=order!="Gather"&&order!="Stop";
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject("Match ended. Tap NEW to start another match.",x,y,world);return;}
            if(paused){Reject("Resume before issuing orders.",x,y,world);return;}
            var ids=FirstMatchSelection.OrderIds(state,order,selectedGroup,selected);
            if(ids.Length==0){Reject(selected>0||FirstMatchGroup.IsGroup(selectedGroup)?FirstMatchSelection.NoWorkersInGroup(state):"Select a unit first.",x,y,world);return;}
            if(order=="Gather"&&target==0&&FirstMatchKnownDeposits.Blind(state,x))
            {   // AI-446: GOLD and STONE never pick a deposit the seat has not explored
                target=FirstMatchWorkers.KnownDeposit(state,FirstMatchRaces.PlayerTeam,FirstMatchKnownDeposits.SeatOf(state),x,Find(ids[0]));
                if(target==0){var none=FirstMatchKnownDeposits.NoneKnown(x);Reject(none,0,0,false);toast.Show(none,Time.unscaledTime);return;}
            }
            if(order=="Gather"&&ids.Length>1)
            {
                Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.IssueGroup,ids,x,0,target,"Gather"),(gtext,greason)=>
                {
                    Debug.Log("AI077_GROUP_GATHER reason="+(greason.Length>0?greason:"ok")+" units="+ids.Length+" resource="+x+" tick="+state.tick);
                    if(gtext.Length>0){Reject(gtext,x,y,world);return;}
                    foreach(var gid in ids){var gw=Find(gid);gw.walking=FirstMatchSimulation.WillWalk(state,gw);}
                    notice=ids.Length+" workers assigned. They will gather and deliver.";orderSeq++;telemetry?.Intent("hud",true,"order=GroupGather units="+ids.Length);Save();
                });
                return;
            }
            int sx=x,sy=y;if(Walks(order))FirstMatchKnownDeposits.Walk(state,ids,ref sx,ref sy); // AI-446
            var cmds=new MatchCommand[ids.Length];for(int i=0;i<ids.Length;i++)cmds[i]=FirstMatchOrders.Of(MatchCommandKind.Issue,new[]{ids[i]},sx,sy,target,order);
            Sink.SubmitBatch(cmds,rs=>
            {
                string rejection="";int accepted=0,first=0;
                for(int i=0;i<ids.Length;i++){var r=rs[i].Text;if(r.Length==0){accepted++;if(first==0)first=ids[i];var w=Find(ids[i]);w.walking=FirstMatchSimulation.WillWalk(state,w);}else if(rejection.Length==0)rejection=r;}
                if(accepted==0){Reject(rejection,x,y,world);return;}
                var u=Find(first);
                notice=order=="Gather"?(accepted>1?accepted+" workers assigned. They will gather and deliver.":"Worker assigned. It will gather and deliver."):order=="Stop"?StopNotice:order+" order accepted.";
                if(world)MarkOrder(order,ids,x,y,sx,sy); // AI-439, AI-443
                orderSeq++;telemetry?.Intent(world?"world":"hud",true,"order="+order+" unit="+u.id);
                Debug.Log("AI023_ORDER seq="+orderSeq+" order="+order+" unit="+u.id+" x="+x+" y="+y+" target="+target+" tick="+state.tick);
                Save();
            });
        }

        // AI-029: group Move and RETREAT. Rejections show the reason notice and the red marker; acceptance marks each
        // unit's assigned cell and saves.
        void IssueGroupOrder(string order,int x,int y)
        {
            bool world=order=="Move";
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject("Match ended. Tap NEW to start another match.",x,y,world);return;}
            if(paused){Reject("Resume before issuing orders.",x,y,world);return;}
            var ids=FirstMatchGroup.OrderIds(selectedGroup,selected);
            int tapX=x,tapY=y;if(Walks(order))FirstMatchKnownDeposits.Walk(state,ids,ref x,ref y); // AI-446: x,y is where the order goes, tapX,tapY where it is shown
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.IssueGroup,ids,x,y,0,order),(rejection,reason)=>
            {
                Debug.Log("AI029_GROUP_ORDER reason="+(reason.Length>0?reason:"ok")+" units="+ids.Length+" at="+x+","+y+" order="+order+" tick="+state.tick);
                if(rejection.Length>0){Reject(rejection,tapX,tapY,world);return;}
                foreach(var id in ids){var u=Find(id);u.walking=FirstMatchSimulation.WillWalk(state,u);if(!world)presentation?.ShowMarker(u.targetX,u.targetY,MarkerKind.Move);}
                if(world)MarkOrder(order,ids,tapX,tapY,x,y); // AI-439: one marker on the tapped spot, not on a formation place
                notice=order=="Retreat"?"Retreating to the "+OwnKind(Role.Headquarters)+".":"Group move accepted ("+ids.Length+" units).";
                orderSeq++;telemetry?.Intent(world?"world":"hud",true,"order=Group"+order+" units="+ids.Length);
                Save();
            });
        }

        bool SelectGate()
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject("Match ended. Tap NEW to start another match.",0,0,false);return false;}
            if(paused){Reject("Paused. Tap Resume to select or command.",0,0,false);return false;}
            return true;
        }

        void SelectArmy()
        {
            if(!SelectGate())return;
            var ids=FirstMatchGroup.Army(state);
            Debug.Log("AI029_GROUP_SELECT units="+ids.Length+" tick="+state.tick);
            if(ids.Length==0){Reject(NoArmyNotice(state),0,0,false);return;}
            CancelMouseGestures();
            Disarm();
            CloseUnitMenus();
            ForgetDeposit();
            cardTab="";
            siteSel=enemySel=-1;
            FirstMatchSelection.Commit(new List<int>(ids),ref selected,selectedGroup);
            notice=ids.Length==1?"Only one "+Find(ids[0]).kind+". Selected it.":"Army selected: "+ids.Length+" units. Tap the ground to move.";
        }

        // AI-070: WORKERS selects every own worker. Mixed selections come from the box or from SELECT-mode taps.
        void SelectWorkers()
        {
            if(!SelectGate())return;
            var ids=FirstMatchViewBridge.Workers(MatchView);
            Debug.Log("AI070_SELECT mode=workers units="+ids.Length+" tick="+state.tick);
            if(ids.Length==0){Reject(FirstMatchSelection.NoWorkersNotice,0,0,false);return;}
            FirstMatchSelection.Commit(new List<int>(ids),ref selected,selectedGroup);
            notice=ids.Length==1?"Only one worker. Selected it.":"Workers selected: "+ids.Length+(FirstMatchHudTidy.Learned("order")?".":". Pick GOLD, WOOD or STONE.");
        }

        // AI-048: next idle own worker by id (wraps), selected and centred. No idle worker keeps selection and camera.
        void SelectIdleWorker()
        {if(Rejoining)return;
            if(!SelectGate())return;
            var idle=FirstMatchViewBridge.IdleWorkers(MatchView);int id=FirstMatchSelection.NextIdle(idle,lastIdle);
            Debug.Log("AI070_SELECT mode=idle idle="+idle.Length+" pick="+id+" tick="+state.tick);
            if(id<0){Reject(FirstMatchSelection.NoIdleNotice,0,0,false);toast.Show(FirstMatchSelection.NoIdleNotice,Time.unscaledTime);return;}
            var w=Find(id);lastIdle=id;selected=id;selectedGroup.Clear();
            gameCamera.transform.position=new Vector3(w.x,gameCamera.transform.position.y,w.y-CameraGroundForward);
            presentation?.ShowMarker(w.x,w.y,MarkerKind.Select);
            notice="Idle "+w.kind+" selected. "+idle.Length+" idle.";
        }

        // AI-070: DESELECT button and Escape.
        void Deselect()
        {
            if(placing.Active){CancelPlacement();return;}
            Debug.Log("AI070_SELECT mode=deselect tick="+state.tick);
            Disarm();buildOpen=false;
            if(DepositShown){ForgetDeposit();notice="Selection cleared.";return;} // AI-078
            if(!FirstMatchSelection.Has(state,selectedGroup,selected)&&siteSel<=0&&enemySel<=0)return;
            selected=-1;selectedGroup.Clear();siteSel=-1;enemySel=-1;notice="Selection cleared.";selWhy="deselected";
        }

        void ToggleSelectMode()
        {
            selectMode=!selectMode;
            Debug.Log("AI070_SELECT mode=toggle on="+(selectMode?1:0));
            notice=selectMode?"":FirstMatchSelection.SelectOffNotice;
        }

        void ToggleUnit(MatchUnit u)
        {
            var current=FirstMatchSelection.Current(selectedGroup,selected);
            bool choseUnit=!current.Contains(u.id)&&!FirstMatchSimulation.IsHeadquarters(u);
            var next=FirstMatchSelection.Toggle(current,u.id);
            FirstMatchSelection.Commit(next,ref selected,selectedGroup);
            Debug.Log("AI070_SELECT mode=toggle-unit unit="+u.id+" units="+next.Count);
            presentation?.ShowMarker(u.x,u.y,MarkerKind.Select);
            notice=next.Count==0?"Selection cleared.":FirstMatchSelection.Counts(state,next)+" selected.";if(next.Count==0)selWhy="deselected";
            FinishSelectGesture(choseUnit ? 1 : 0);
        }

        Vector2 ScreenPoint(MatchUnit u)
        {
            var feet=new Vector2(u.x,u.y);if(presentation!=null&&presentation.TryGetRenderedPosition(u.id,out var rendered))feet=rendered;
            return gameCamera.WorldToScreenPoint(new Vector3(feet.x,.4f,feet.y));
        }

        void CommitBox(Rect box,bool append)
        {if(Rejoining)return;
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,0,0,false);return;}
            if(paused){Reject("Paused. Tap Resume to select or command.",0,0,false);return;}
            box=Hud().ClipWorldBox(box,Screen.height);
            var ids=FirstMatchSelection.InBox(state,box,ScreenPoint);
            Debug.Log("AI070_SELECT mode=box units="+ids.Length+" append="+(append?1:0)+" tick="+state.tick);
            if(ids.Length==0){Reject(FirstMatchSelection.EmptyBoxNotice,0,0,false);return;}
            var next=append?FirstMatchSelection.Union(FirstMatchSelection.Current(selectedGroup,selected),ids):new List<int>(ids);
            FirstMatchSelection.Commit(next,ref selected,selectedGroup);
            notice=FirstMatchHudTidy.Learned("order")?FirstMatchSelection.Counts(state,next)+" selected.":FirstMatchSelection.BoxNotice(next.Count,FirstMatchSelection.Counts(state,next));
            FinishSelectGesture(ids.Length);
        }

        void FinishSelectGesture(int chosen)
        {
            if (!selectMode || FirstMatchSelection.ModeAfterGesture(selectMode, chosen)) return;
            selectMode = false;
            notice = "";
            noticeUntil = 0f;
            if (toast.Text == FirstMatchSelection.SelectOnNotice || toast.Text == FirstMatchSelection.EmptyBoxNotice) toast.Clear();
            Debug.Log("AI070_SELECT mode=complete on=0");
        }

        // Every clean ground tap (or wall drag) places. STOP BUILDING and Escape exit placement; accepted sites remain in the worker's queue.
        int[] SelectedWorkers()=>FirstMatchPlacement.Workers(state,FirstMatchSelection.Current(selectedGroup,selected));

        void BeginPlacement(string kind)
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,0,0,false);return;}
            if(paused){Reject("Resume before building.",0,0,false);return;}
            var workers=SelectedWorkers();
            if(workers.Length==0){var m="Select a "+FirstMatchPlacement.WorkerName(state)+" first, then tap "+FirstMatchPlacement.Label(kind)+".";Reject(m,0,0,false);toast.Show(m,Time.unscaledTime);return;}
            var w=Find(workers[0]);int cx=w.x,cy=w.y;var h=Hud();
            var centre=new Vector2(Screen.width*.5f,(h.BottomPixels+Screen.height-h.TopPixels)*.5f);
            if(GroundHit(gameCamera.ScreenPointToRay(centre),out var hit)){cx=Mathf.RoundToInt(hit.point.x);cy=Mathf.RoundToInt(hit.point.z);}
            placementSession++;placementWorker=0;placedCount=0;placing.Begin(kind,cx,cy);
            wallDragPreview=null;wallDrag.Reset();LiftPlacement();placePress.Reset();siteSel=-1;lastHover=Input.mousePosition;ghostReason="";wallCells=null;
            notice="";
            Debug.Log("AI075_PLACE_BEGIN kind="+kind+" x="+cx+" y="+cy+" tick="+state.tick);
        }

        // AI-389: no ghost and no verdict until the player has tapped or dragged to a spot (or hovered one with the mouse).
        bool GhostShown=>placing.Set||wallDragPreview.HasValue;

        void PlacementUpkeep()
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)||SelectedWorkers().Length==0){CancelPlacement();return;}
            if(Input.touchCount==0)
            {
                var m=(Vector2)Input.mousePosition;
                if(m!=lastHover&&desktopInput){lastHover=m;if(!IsHud(m)&&!mouseGesture.Dragging&&!mousePanGesture.Dragging&&GroundHit(gameCamera.ScreenPointToRay(m),out var hit))placing.MoveTo(Mathf.RoundToInt(hit.point.x),Mathf.RoundToInt(hit.point.z));}
            }
            if(!GhostShown){ghostReason="";wallCells=null;return;} // AI-389
            if(PlacingWall){WallUpkeep();return;} // AI-123: the preview of the line (or of the one hovered cell) drives the ghost
            ghostReason=FirstMatchPlacement.Check(state,placing.Kind,placing.X,placing.Y);
        }

        // AI-370, AI-416: every tap places one building (a wall: one piece), with no ghost-move step and no confirm tap.
        void PlacementTap(int x,int y)
        {
            if(placeBusy)return;
            placing.MoveTo(x,y);ConfirmPlacement();
        }

        void ConfirmPlacement()
        {
            if(!placing.Active)return;
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,0,0,false);return;}
            if(paused){Reject("Resume before building.",0,0,false);return;}
            if(placeBusy)return; // AI-223: the last placement is still queued
            if(!GhostShown)return; // AI-389: nothing is built before a spot was chosen
            var workers=SelectedWorkers();if(workers.Length==0){CancelPlacement();return;}
            int x=placing.X,y=placing.Y,wid=FirstMatchPlacement.PickWorker(state,workers,x,y);string kind=placing.Kind;
            if(FirstMatchWalls.IsWall(kind)){BuildWall(wid,x,y,x,y);return;} // AI-416
            ConfirmQueued(workers,wid,x,y,kind);
        }

        void ConfirmQueued(int[] workers,int pick,int x,int y,string kind)
        {
            var check=FirstMatchPlacement.Affordability(state,kind);
            if(check.Length>0){EndPlacementShort(kind);return;} // AI-370: out of a resource ends placement with the AI-369 hint
            check=FirstMatchPlacement.Check(state,kind,x,y);
            if(check.Length>0)
            {
                var message=FirstMatchPlacement.GhostNotice(state,kind,check);
                Reject(message,x,y,true);toast.Show(message,Time.unscaledTime);return;
            }
            int wid=System.Array.IndexOf(workers,placementWorker)>=0?placementWorker:pick;
            int waiting=FirstMatchPlacement.WorkSites(state,wid).Count;
            int request=placementSession;
            placeBusy=true;
            FirstMatchPlacement.BuildNextVia(Sink,MatchView,state,wid,kind,x,y,(message,reason)=>
            {
                if(reason!="sent"){Complete(message);return;}
                float deadline=Time.unscaledTime+5f;
                pendingPlacementUpdate=()=>
                {
                    if(state.buildings.Exists(b=>b.team==0 && b.hp>0 && b.kind==kind && b.x==x && b.y==y)) Complete("");
                    else if(Time.unscaledTime>=deadline)Complete("The build order did not place a foundation.");
                };
            });

            void Complete(string message)
            {
                pendingPlacementUpdate=null;
                placeBusy=false;
                if(message.Length>0){Reject(message,x,y,true);toast.Show(message,Time.unscaledTime);return;}
                if(request==placementSession && placing.Active)
                {
                    placementWorker=wid;
                    placedCount++;
                    ghostReason="";placing.Set=false; // AI-389: the foundation now marks the spot; no "too close" verdict on it
                }
                Debug.Log("AI287_PLACE kind="+kind+" x="+x+" y="+y+" worker="+wid+" placed="+placedCount+" waiting="+waiting+" tick="+state.tick);
                presentation?.ShowMarker(x,y,MarkerKind.Move);
                notice=FirstMatchPlacement.AssignedNotice(FirstMatchPlacement.WorkerName(state),kind,waiting);
                if(!placing.Active)toast.Info(notice,Time.unscaledTime); // AI-370: while placing, the status line counts them and a toast would cover the ghost
                orderSeq++;telemetry?.Intent("world",true,"order=Build kind="+kind+" unit="+wid);Save();
                if(placing.Active&&FirstMatchPlacement.Affordability(state,kind).Length>0)EndPlacementShort(kind); // AI-370: the next one is unaffordable, so placement ends now
            }
        }

        // AI-171c step 2: the second tap. The Simulation validates; a refusal toasts its reason and keeps the card.
        void DoDismiss()
        {
            if(!SelectGate())return;
            var sel=FirstMatchSelection.Current(selectedGroup,selected);var ids=new List<int>(FirstMatchCommandCard.Ids(state,sel,FirstMatchCommandCard.TypeWorkers));ids.AddRange(FirstMatchCommandCard.Ids(state,sel,FirstMatchCommandCard.TypeScouts));
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.Dismiss,ids.ToArray()),(text,reason)=>
            {
                Debug.Log("AI171_DISMISS units="+ids.Count+" reason="+(reason.Length>0?reason:"ok")+" tick="+state.tick);
                if(text.Length>0){Reject(text,0,0,false);toast.Show(text,Time.unscaledTime);return;}
                heroLoss.Silence(ids);confirm="";Deselect();notice="Dismissed "+ids.Count+(ids.Count==1?" unit.":" units.");orderSeq++;telemetry?.Intent("hud",true,"order=Dismiss units="+ids.Count);Save();
            });
        }

        void DoDemolish()
        {
            if(!SelectGate())return;
            var site=CardSite();int id=site!=null?site.id:-1;string kind=site!=null?site.kind:"";
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.Demolish,new[]{id}),(text,reason)=>
            {
                Debug.Log("AI171_DEMOLISH building="+id+" reason="+(reason.Length>0?reason:"ok")+" tick="+state.tick);
                if(text.Length>0){Reject(text,0,0,false);toast.Show(text,Time.unscaledTime);return;}
                confirm="";Deselect();notice=kind+" demolished.";orderSeq++;telemetry?.Intent("hud",true,"order=Demolish building="+id);Save();
            });
        }

        void CancelPlacement() => FinishPlacement(false);

        // AI-370: placement ends because a resource ran out; the hint names it ("Need 15 wood.") and how many were placed.
        void EndPlacementShort(string kind)
        {
            var need=FirstMatchCommandCard.CostNotice(state,kind);int n=placedCount;
            FinishPlacement(true);notice=(n>0?kind+" x"+n+" placed. ":"")+need;
            if(n>0&&IsPractice){notice=kind+" started.";toast.Info(notice,Time.unscaledTime);} // AI-107e: what is left over is no shortage
            else if(n>0)toast.Mixed(notice,kind+" x"+n+" placed",need,Time.unscaledTime);else toast.Show(notice,Time.unscaledTime); // AI-405
            Debug.Log("AI370_PLACE_SHORT kind="+kind.Replace(' ','_')+" placed="+n+" tick="+state.tick);
        }

        void FinishPlacement(bool done)
        {
            if(!placing.Active)return;
            string summary=placing.Kind+" x"+placedCount;
            notice=placedCount==0?"Nothing was built.":done?summary+" placed.":summary+" placed. Placement closed.";
            placing.Cancel();wallDrag.Reset();LiftPlacement();placePress.Reset();presentation?.HideGhost();placementSession++;
            if(!done && placedCount==0)Debug.Log("AI075_PLACE_CANCEL tick="+state.tick);
            if(!density)Debug.Log("AI287_PLACE_EXIT done="+done+" count="+placedCount+" tick="+state.tick);
        }

        bool TrySelectFoundation(int x,int y,float unitDist,MatchUnit forced=null)
        {
            var site=SiteAtTap(x,y,unitDist,forced);
            if(!FirstMatchPlacement.IsFoundation(site))return false;
            SelectFoundation(site);
            return true;
        }

        void ApplyFoundationTap(MatchUnit site,bool shortcut,int x,int y)
        {
            SelectFoundation(site,!shortcut);
            if(shortcut)
            {
                Debug.Log("AI110_TAP kind=Resume x="+x+" y="+y+" units="+SelectedWorkers().Length+" target="+site.id+" tick="+state.tick);
                AssignSite(site,true);
            }
        }

        void SelectFoundation(MatchUnit site,bool logSelection=true)
        {
            siteSel=site.id;
            workerQueueOpen=false;
            notice=FirstMatchPlacement.SiteNotice(state,site,SelectedWorkers().Length);
            presentation?.ShowMarker(site.x,site.y,MarkerKind.Select);
            if(logSelection)Debug.Log("AI075_SELECT site="+site.id+" kind="+site.kind+" order="+site.order);
        }

        bool TrySelectSite(int x,int y,float unitDist,MatchUnit forced=null)
        {
            var b=SiteAtTap(x,y,unitDist,forced);
            if(b==null)return false;
            SelectSite(b);
            return true;
        }

        void SelectSite(MatchUnit b)
        {
            siteSel=b.id;selected=-1;selectedGroup.Clear();selWhy="replaced";
            notice=FirstMatchPlacement.Label(b.kind)+" selected.";
            presentation?.ShowMarker(b.x,b.y,MarkerKind.Select);
            Debug.Log("AI075_SELECT site="+b.id+" kind="+b.kind+" order="+b.order);
        }

        void InspectQueuedSite(int id)
        {
            var site=FirstMatchPlacement.OpenSite(state,id);
            if(site==null)return;
            SelectFoundation(site);
            gameCamera.transform.position=new Vector3(site.x,gameCamera.transform.position.y,site.y-CameraGroundForward);
        }

        void AssignSite(MatchUnit site,bool shortcut)
        {
            if(!SelectGate()||!FirstMatchPlacement.CanResume(state,site,1))return;
            if(!MatchView.Supports((int)MatchCommandKind.QueueBuild))
            {
                notice=FirstMatchViewBridge.NotAvailableNotice;toast.Show(notice,Time.unscaledTime);return;
            }
            int worker=FirstMatchPlacement.AssignBuilder(state,site,SelectedWorkers(),out string reason);
            if(worker<=0){Reject(reason,site.x,site.y,false);toast.Show(reason,Time.unscaledTime);return;}
            var jobs=FirstMatchPlacement.WorkSites(state,worker);
            if(jobs.Contains(site.id))
            {
                notice=site.kind+" is already in this worker's queue.";toast.Info(notice,Time.unscaledTime);return;
            }
            int previous=FirstMatchPlacement.WaitingBuilder(state,site.id);
            jobs.Add(site.id);
            var assign=FirstMatchPlacement.QueueOrder(worker,jobs);
            if(previous<=0){Sink.Submit(assign,Done);return;}

            // Move a waiting site between queues while keeping the previous worker on their active foundation.
            var remaining=FirstMatchPlacement.WorkSites(state,previous);
            remaining.Remove(site.id);
            Sink.Submit(FirstMatchPlacement.QueueOrder(previous,remaining),(message,result)=>
            {
                if(message.Length>0){Done(message,result);return;}
                Sink.Submit(assign,Done);
            });

            void Done(string message,string result)
            {
                if(shortcut)Debug.Log("AI077_RESUME reason="+(result.Length>0?result:"ok")+" site="+site.id+" tick="+state.tick);
                if(!density)Debug.Log("AI287_ASSIGN site="+site.id+" worker="+worker+" former="+previous+" waiting="+(jobs.Count-1)+" reason="+(result.Length>0?result:"ok")+" tick="+state.tick);
                if(message.Length>0){Reject(message,site.x,site.y,false);toast.Show(message,Time.unscaledTime);return;}
                notice=FirstMatchPlacement.AssignedNotice(FirstMatchPlacement.WorkerName(state),site.kind,jobs.Count-1);
                toast.Info(notice,Time.unscaledTime);
                AddOrderMark(site.x,site.y,false);orderSeq++;Save();
            }
        }

        void CancelSite(MatchUnit site)
        {
            if(!SelectGate()||site==null)return;
            if(!MatchView.Supports((int)MatchCommandKind.CancelFoundation))
            {
                notice=FirstMatchViewBridge.NotAvailableNotice;toast.Show(notice,Time.unscaledTime);return;
            }
            string label=FirstMatchPlacement.Label(site.kind);
            Sink.SubmitBatch(new[]{FirstMatchOrders.Of(MatchCommandKind.CancelFoundation,new[]{site.id})},rs=>
            {
                var text=rs[0].Text;var reason=rs[0].Reason;
                Debug.Log("AI077_CANCEL reason="+(reason.Length>0?reason:"ok")+" site="+site.id+" tick="+state.tick);
                if(text.Length>0){Reject(text,site.x,site.y,false);return;}
                siteSel=-1;
                notice=reason=="sent"?"Cancellation ordered for "+site.kind+".":label+" foundation canceled. Refunded "+(state.bank[1]-rs[0].Wood)+" wood and "+(state.bank[2]-rs[0].Stone)+" stone.";
                toast.Info(notice,Time.unscaledTime);Save();
            });
        }

        void Tick()
        {
            AdoptPractice();
            queue.Drain(state);InvalidateView(); // AI-223: the queued orders apply at the start of the tick, before Step
            if(saveDue){saveDue=false;Save();}
            FirstMatchSimulation.Step(state,density?(Action<MatchState>)FirstMatchDensityFixture.Drive:null,(id,t)=>telemetry?.Strike(id,t),ObserveSimulationNotice);
            PracticeAfterTick();
            if(PracticeLessonComplete){FinishPractice();return;}
            ObserveIncome();
            if(FirstMatchFxShowcase.On){FirstMatchFxShowcase.Tick(state);FirstMatchFxShowcase.LateTick(state);} // AI-400f: developer ability captures
            presentation?.ObserveCombat(state); // AI-089: presentation-only, reads the state
            attackAlert.Observe(state); // AI-209
            ShowViewRejections(); // AI-250a: OrderRejected events of the active rule set become HUD text
            StopStrayGatherers(); // AI-446
            if(state.outcome.Length>0){paused=true;telemetry?.Marker("OUTCOME","result="+state.outcome);notice=state.outcome+". Headquarters destroyed.";}
            telemetry?.AfterTick(state,gameCamera);
            if(state.tick%20==0||state.outcome.Length>0||SceneDue)Save();
        }

        // AI-250a: the oracle view snapshots lazily by tick; an order applied outside a Step (a Save drain) changes the units without moving the tick, so drop the snapshot.
        void InvalidateView(){(matchView as OracleMatchView)?.Invalidate();}
        int lastRejectTick=-1;
        void ShowViewRejections()
        {
            ObserveCombatHud(); // AI-305
            if(MatchView.Tick==lastRejectTick)return;lastRejectTick=MatchView.Tick;
            if(ShowTrainingRejections())return; // AI-303
            var text=FirstMatchViewBridge.RejectionNotice(MatchView.Events,queue.LocalSeat);
            if(text.Length>0){combatHud.ClearMarks();notice=text;toast.Show(text,Time.unscaledTime);sound?.Play(SoundCue.OrderNo);} // AI-439: a refused order keeps no marker
        }
        MatchUnit Find(int id)=>state.units.Find(u=>u.id==id);
        static bool IsWorker(MatchUnit u)=>FirstMatchSimulation.IsWorker(u);
        static bool IsCombat(MatchUnit u)=>FirstMatchSimulation.IsCombat(u);
        void Save()
        {
            if(state==null||session!=null||IsPractice)return; // AI-250b, AI-107c: session and practice states are never saved
            if(queue.Draining){saveDue=true;return;} // AI-223: a callback inside a drain; the drain saves once at its end
            if(queue.Pending>0){queue.Drain(state);InvalidateView();saveDue=false;} // AI-223: no queued order is lost to a save: they apply first
            if(FirstMatchMissions.Is(state)){try{flow?.CampaignAutosave(state);}catch(Exception e){notice="Save failed: "+e.Message;}return;} // AI-524: its own slot and record
            if(saveRecoveryRequired||density)return;
            try{MatchSaveStore.Save(SavePath,state,CacheIncome);WriteSession();}
            catch(Exception e){notice="Save failed: "+e.Message;}
        }
        // AI-223 debug flag: PlayerPrefs "ai.recordSession"=1 records a new match through MatchRecorder and writes session-replay.txt next to the save on every save.
        static bool RecordSession=>PlayerPrefs.GetInt("ai.recordSession",0)==1;
        void WriteSession(){if(queue.Recorder==null||state==null)return;try{File.WriteAllText(Path.Combine(Application.persistentDataPath,"session-replay.txt"),queue.Recorder.ToText(state.tick));}catch(Exception){}}
        bool LoadSave()
        {
            StopSession();
            if(!MatchSaveStore.TryLoad(SavePath,out state,out var result))return false;
            ResumeIncome(result);
            queue.Clear();queue.Recorder=null;hallUpgradePending=false;placeBusy=false;pendingPlacementUpdate=null;placementSession++;workerQueueOpen=false;ClearCardTouches(); // AI-223: a loaded match is not recorded from tick 0
            ResetMatchFeedback();ResetPresentationViews();selectedGroup.Clear();selected=-1;lastIdle=0;placing.Cancel();siteSel=-1;armed="";buildOpen=false;enemySel=-1;selWhy="replaced";
            FirstMatchTerrain.EnsureFog(state);
            FirstMatchTerrain.RecomputeFog(state);
            if(result==MatchSaveLoadResult.PreviousReadOnly){saveRecoveryRequired=true;notice="Previous save loaded read-only; invalid files were retained.";}
            else if(result==MatchSaveLoadResult.PreviousRestored)notice="Restored previous save. Invalid current copy retained.";
            CentreOnHome(); // AI-392
            return true;
        }
        static void PreserveFile(string path)
        {if(File.Exists(path))File.Copy(path,path+".invalid-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),false);}
        bool PreserveRecoveryFiles()
        {
            if(MatchSaveStore.PreserveRecovery(SavePath)){saveRecoveryRequired=false;return true;}
            notice="Could not preserve invalid saves. They have not been replaced.";return false;
        }
        void OnApplicationPause(bool value){telemetry?.Marker(value?"BACKGROUND":"FOREGROUND");if(SetPracticeBackground(value))return;if(value)Save();else if(!paused)accumulator=0;}

        // AI-366 (presentation only): after a diagonal step the rules hold movement at -debt. The glide spans Pace + debt ticks so it never stalls.
        readonly Dictionary<int,(int x,int y,int d)> stepDebt = new Dictionary<int,(int x,int y,int d)>();
        int StepDebt(MatchUnit u)
        {
            stepDebt.TryGetValue(u.id, out var last);
            if (!stepDebt.ContainsKey(u.id)) last = (u.x, u.y, 0);
            int d = last.d;
            if (u.x != last.x || u.y != last.y) d = u.x != last.x && u.y != last.y ? FirstMatchSimulation.DiagonalDebt(FirstMatchSimulation.Pace(u)) : 0;
            stepDebt[u.id] = (u.x, u.y, d); return d;
        }
        public static float StepProgress(int movement, float frac, int pace, int debt) => Mathf.Clamp01((movement + debt + frac) / (pace + debt));
        void RenderUnits()
        {
            presentation?.UpdateFog(state.humanVisibility,FirstMatchKnownDeposits.StartSites(state)); // AI-446: the own start mine and quarry show on the land; AI-251: the local seat's grid; in a session FillShadow copies it from the view
            var alive = new HashSet<int>();
            float renderTick = state.tick + Mathf.Clamp01(accumulator / Step);
            FirstMatchStartCost.Mark("fog_ground_props");presentation?.BeginViews(state);FirstMatchStartCost.Mark("art"); // AI-402
            presentation?.SpreadCrowd(state.units);
            foreach (var u in state.units)
            {
                alive.Add(u.id);
                if (!views.TryGetValue(u.id, out var obj)) { obj = presentation.MakeEntity(u); views[u.id] = obj; }
                var nc = u.walking ? FirstMatchSimulation.NextCell(state, u) : new Cell(u.x, u.y); var next = new Vector2(nc.x, nc.y); // AI-219: the rules' Cell becomes a render vector here
                float progress = u.walking ? StepProgress(u.movement, accumulator / Step, FirstMatchSimulation.Pace(u), StepDebt(u)) : 0f;
                if (FirstMatchViewBridge.TrySmoothedPosition(MatchView, u.id, out var sx, out var sy)) { next = new Vector2(sx, sy); progress = 1f; } // AI-250a: a rule set whose view already smooths (Quantum) is drawn at (Fx, Fy)
                bool selectedUnit = u.id == selected || selectedGroup.Contains(u.id) || u.id == enemySel;
                bool visible = u.team == 0 || FirstMatchSimulation.TeamSees(state, 0, u) || SceneShows(u); // AI-537
                bool concealed = u.team == 0 && FirstMatchSimulation.Concealed(state, u);
                presentation.UpdateEntity(obj, u, selectedUnit, visible, next, progress, !paused, renderTick, concealed);
            }
            FirstMatchWallPieces.Rebuild(state); // AI-400g
            foreach(var b in state.buildings){alive.Add(b.id);if(!views.TryGetValue(b.id,out var obj)){obj=presentation.MakeEntity(b);views[b.id]=obj;}presentation.UpdateEntity(obj,b,b.id==siteSel,b.team==0||FirstMatchTerrain.Fog(state,b.x,b.y)==2||SceneShows(b),new Vector2(b.x,b.y),0f,!paused);}
            foreach(var id in new List<int>(views.Keys))if(!alive.Contains(id)){Destroy(views[id]);views.Remove(id);stepDebt.Remove(id);presentation.RemoveEntity(id);}
        }
        void ResetPresentationViews()
        {
            foreach(var view in views.Values)if(view!=null)Destroy(view);
            views.Clear();stepDebt.Clear();
            presentation?.ResetEntityMotion();
        }
        GameObject MakeUnit(MatchUnit u)
        {
            // AI-093 step 4 (D-093-04): colour and material follow the race of the entity's seat, size its role.
            var race=FirstMatchRaces.RaceOf(state,u.team);bool human=race==FirstMatchRaces.Human;var role=FirstMatchRaces.RoleOf(u.kind);bool hq=role==Role.Headquarters;
            var root=new GameObject(u.kind+" #"+u.id);var col=human?new Color(.28f,.42f,.57f):new Color(.62f,.25f,.15f);
            var body=GameObject.CreatePrimitive(PrimitiveType.Cube);body.transform.SetParent(root.transform,false);body.transform.localScale=new Vector3(hq?2.3f:role==Role.Barracks?1.8f:.72f,hq?1.1f:.8f,hq?2f:.72f);body.GetComponent<Renderer>().sharedMaterial=Mat(human?"human":"orc",col);
            if(IsCombat(u)||IsWorker(u))
            {
                var mark=Part(root.transform,PrimitiveType.Cube,new Vector3(0,.62f,.2f),new Vector3(.15f,.7f,.06f),human?new Color(.58f,.72f,.82f):new Color(.86f,.38f,.17f),"faction pennant");
                Part(root.transform,PrimitiveType.Sphere,new Vector3(0,.45f,0),new Vector3(.34f,.3f,.34f),human?new Color(.73f,.6f,.43f):new Color(.34f,.21f,.16f),"painted face");
                if(role==Role.Blade&&human)
                {
                    Part(root.transform,PrimitiveType.Cube,new Vector3(-.48f,.05f,.12f),new Vector3(.2f,.58f,.5f),new Color(.25f,.37f,.49f),"slate shield");
                    Part(root.transform,PrimitiveType.Capsule,new Vector3(.46f,.1f,.1f),new Vector3(.12f,.52f,.12f),new Color(.75f,.74f,.66f),"iron sword");
                    mark.transform.localScale=new Vector3(.13f,.64f,.05f);
                }
                else if(role==Role.Blade)
                {
                    body.transform.localRotation=Quaternion.Euler(0,0,-12);
                    Part(root.transform,PrimitiveType.Capsule,new Vector3(.48f,.1f,.05f),new Vector3(.15f,.6f,.15f),new Color(.38f,.28f,.2f),"chipped axe").transform.localRotation=Quaternion.Euler(0,0,-38);
                    Part(root.transform,PrimitiveType.Capsule,new Vector3(-.12f,.32f,.22f),new Vector3(.11f,.22f,.11f),new Color(.84f,.72f,.52f),"left tusk");
                    Part(root.transform,PrimitiveType.Capsule,new Vector3(.12f,.32f,.22f),new Vector3(.11f,.22f,.11f),new Color(.84f,.72f,.52f),"right tusk");
                    mark.transform.localScale=new Vector3(.18f,.76f,.06f);
                }
                Part(root.transform,PrimitiveType.Cylinder,new Vector3(0,-.34f,0),new Vector3(1.05f,.04f,1.05f),new Color(.42f,.48f,.4f),"selection ring "+u.id);
            }
            return root;
        }
        GameObject Part(Transform parent,PrimitiveType shape,Vector3 position,Vector3 scale,Color color,string label)
        {var o=GameObject.CreatePrimitive(shape);o.name=label;o.transform.SetParent(parent,false);o.transform.localPosition=position;o.transform.localScale=scale;o.GetComponent<Renderer>().sharedMaterial=Mat(label,color);return o;}
        void UpdateSelectionRing(GameObject root,bool isSelected)
        {var ring=root.transform.Find("selection ring "+root.name.Substring(root.name.LastIndexOf('#')+1));if(ring!=null)ring.GetComponent<Renderer>().material.color=isSelected?new Color(.95f,.8f,.3f):new Color(.42f,.48f,.4f);}
        void Tile(int x,int y,string key,Color color,float height){var o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=key+" terrain";o.transform.position=new Vector3(x,height*.5f,y);o.transform.localScale=new Vector3(1,height,1);o.GetComponent<Renderer>().sharedMaterial=Mat(key,color);}
        Material Mat(string key,Color color){if(!materials.TryGetValue(key,out var m)){m=new Material(Shader.Find("Standard"));m.color=color;m.SetFloat("_Glossiness",.12f);materials.Add(key,m);}return m;}

        void DrawGui() // AI-054: OnGUI (Sound partial) calls this and hears which presses the buttons took
        {
            if(PracticeInBackground)return;
            if(Event.current.isMouse&&Event.current.button!=FirstMatchPointer.Left){Event.current.Use();return;} // AI-127: only the left button presses HUD and menu buttons
            if(flow!=null&&flow.Draw(Hud(),state,Time.unscaledTime))return; // AI-092 hook 4
            if(state==null)return;
            EnsureHudStyles();
            var h=Hud();GUI.matrix=Matrix4x4.Scale(new Vector3(h.Scale,h.Scale,1));ApplyFont(h.CssScale);
            if(DrawScene(h))return; // AI-537
            // A hint press can arrive at IMGUI before or after Update has dismissed it.
            if(Event.current.type==EventType.MouseDown&&HoldHintGuiHit(h,Event.current.mousePosition))Event.current.Use();
            LowerGui(h);
            GuardEconomyGui(h);
            if(card==null)RefreshCard();
            DrawBuildBars(h);
            DrawOpponentLine(h); // AI-270
            DrawCombatHud(h); // AI-305
            DrawHudFrame(h.Top, true);
            int humanLimit=PopulationLimit(0);
            HudLog(humanLimit);
            if(IconBtn(h.Menu,Cased("MENU"),menuOpen?modeOnStyle:p2Style,FirstMatchHudIcons.Menu)){menuOpen=!menuOpen;MenuPauseUpkeep();surrenderAsk=false;newUntil=-1f;Debug.Log("AI087_MENU open="+(menuOpen?1:0));}
            DrawResource(h.Resources[0],goldIconTexture,Cased("GOLD"),MatchView.Bank(0,0),-1,FirstMatchHudIcons.Gold);
            DrawResource(h.Resources[1],woodIconTexture,Cased("WOOD"),MatchView.Bank(0,1),-1,FirstMatchHudIcons.Wood);
            DrawResource(h.Resources[2],stoneIconTexture,Cased("STONE"),MatchView.Bank(0,2),-1,FirstMatchHudIcons.Stone);
            DrawResource(h.Resources[3],PopSwatchTexture(),Cased("POP"),MatchView.Used(0)+MatchView.Reserved(0),humanLimit,FirstMatchHudIcons.Pop);
            DrawAttackAlert(h);
            DrawHqHp(h);
            DrawBase(h.Base);
            if (!menuOpen && sheet != SheetKind.None && FirstMatchSheet.Compute(h, sheet).CoversCommands)
            {
                DrawSheet(h);
                GUI.matrix = Matrix4x4.identity;
                return;
            }
            DrawHudFrame(h.Bottom, false);
            bool live=state.outcome.Length==0,locked=Rejoining; // AI-482
            Locked(locked);
            int idleCount=FirstMatchViewBridge.IdleWorkers(MatchView).Length;
            var idleText=FirstMatchCommandCard.IdleLabel(idleCount); // AI-196: the chip draws a big count over a small IDLE caption (the pinned label text stays in the card model)
            if(h.Idle.width>0){ // AI-460: the IDLE chip is in the order row while nothing is selected
            if(live)Btn(h.Idle,"",idleCount>0?null:systemButtonStyle,"idle",SelectIdleWorker);
            DrawIdleChip(h.Idle,idleCount);}
            if(SelectShown(h)) IconBtn(h.SelectMode,Cased(FirstMatchHud.SelectLabel(selectMode,h.CssScale)),selectMode?modeOnStyle:p2Style,FirstMatchHudIcons.Select,"select-mode",()=>{Disarm();ToggleSelectMode();});
            if(!h.Short)DrawSelection(h);
            Locked(false);
            DrawMinimap(h);
            DrawBigMinimap(h);
            DrawAwarenessControls(h);
            Locked(locked);
            DrawCard(h);
            DrawTrainStrip(h); // AI-303
            DrawDeselect(h); // AI-433
            DrawSkills(h); // AI-301i
            DrawGroups(h); // AI-434
            DrawRally(h);
            Locked(false);
            DrawTrouble(h); // AI-470
            if(sheet!=SheetKind.None)DrawSheet(h);
            if(!stall.Show)DrawGoal(h); // practice marks can outline controls in the open sheet
            if(menuOpen){if(OnlineMatch)DrawOnlineMenu(h);else DrawMenu(h);}
            if(placing.Active&&placing.Set&&!FirstMatchWalls.IsWall(placing.Kind)&&GhostLabelText().Length>0)DrawGhostLabel(h);
            DrawWallDrag(h); // AI-416
            DrawPlaceCancel(h); // AI-432
            DrawSelectBox(h);
            DrawHold(h); // AI-418
            DrawEconomyInfo(h);
            DrawTargetPreview(h);
            var bottomLine=BottomLine(h); // AI-451, AI-460: an answer or the armed banner has the one message place before any other words
            if(bottomLine.Length>0){if(toast.Active(Time.unscaledTime))DrawToast(h); // AI-475: the top place is above every sheet
                else DrawToast(h,bottomLine,bannerStyle);}
            GUI.matrix=Matrix4x4.identity;
        }

        // AI-087: the card for the current selection, recomputed every frame; the AI087_CARD line is logged on every change.
        void RefreshCard()
        {
            string funds=placing.Active?FirstMatchPlacement.Affordability(state,placing.Kind):"";
            cardCtx=new CardContext{Selection=FirstMatchSelection.Current(selectedGroup,selected),Site=siteSel,Enemy=enemySel,Paused=paused&&!menuHeld,Placing=placing.Active,BuildOpen=buildOpen,SelectMode=selectMode,Tab=cardTab,Confirm=confirm,Desktop=desktopInput,PlaceKind=placing.Kind,Placed=placedCount,PlaceFunds=funds.Length>0?FirstMatchPlacement.GhostNotice(state,placing.Kind,funds):"",QueueOpen=workerQueueOpen,QueuePage=workerQueuePage};
            card=FirstMatchCommandCard.Compute(state,cardCtx);
            var line=FirstMatchCommandCard.LogLine(card,armed,Hud().BottomPixels,Screen.width,Screen.height);
            if(line!=cardLog){cardLog=line;Debug.Log(line);}
        }

        void DrawCard(HudLayout h)
        {
            var k=card;var rects=FirstMatchCommandCard.Rects(h,k);
            for(int i=0;i<FirstMatchCommandCard.SlotCount;i++)if(CardSlotHidden(k.Slots[i]))rects[i]=default; // AI-392
            DrawCardTrays(rects, 0);
            DrawCardTrays(rects, FirstMatchCommandCard.Cols);
            if(k.State=="placing"){var o=rects[4];GUI.DrawTexture(new Rect(o.x-4,o.y-4,o.width+8,o.height+8),brassTexture);GUI.DrawTexture(new Rect(o.x-2,o.y-2,o.width+4,o.height+4),armTexture);} // AI-432: STOP BUILDING is framed bright on the map
            if(k.HintSlots>0&&k.State=="fort")GUI.Label(FirstMatchCommandCard.HintRect(h,k),Say(CardHint()),hintStyle); // AI-460: only what no button, panel or message says (the upgrade price)
            for(int i=0;i<FirstMatchCommandCard.SlotCount;i++)
            {
                var id=k.Slots[i];if(id.Length==0||CardSlotHidden(id))continue;
                var label=FirstMatchCommandCard.Label(state,cardCtx,k,id);
                if(!IsCardButton(id)){GUI.Box(rects[i],label,systemButtonStyle);continue;}
                bool isArmed=armed.Length>0&&FirstMatchCommandCard.ArmOf(id)==armed;
                var cardStyle=isArmed?armedStyle:NarrowStop(id)?StopIconStyle():SlotStyle(id)??buttonStyle;
                var text=CardText(id,label,rects[i],cardStyle);int size=cardStyle.fontSize;
                if(FirstMatchCommandCard.IsTrainId(id))cardStyle.fontSize=trainFit; // AI-125: every unit name fits its button
                if(id==FirstMatchCommandCard.RallyHere&&isArmed&&state.armyRally.on)text="Clear\nRally";
                bool stacked=FirstMatchCommandCard.IsTrainId(id)&&FirstMatchUnitNames.Stacked(text,rects[i],cardStyle); // AI-125: two name lines and the price
                Action tap = () => TapCapturedCard(id, k);
                if (NarrowStop(id) || FirstMatchCommandCard.IsTrainId(id))
                    Btn(rects[i], stacked ? "" : text, cardStyle, "card:" + id, tap);
                else IconBtn(rects[i], text, cardStyle, FirstMatchHudIcons.ForCommand(id), "card:" + id, tap);
                if(stacked)DrawStacked(rects[i],text,cardStyle);
                cardStyle.fontSize=size;
                if(id==FirstMatchCommandCard.StopBuilding&&placing.Active)DrawKindIcon(StopIconRect(rects[i],NarrowStop(id)),placing.Kind); // AI-370: the building being placed
            }
        }

        void DrawKindIcon(Rect ir,string kind)=>DrawBuildIcon(ir,FirstMatchRaces.RaceOf(state,FirstMatchRaces.PlayerTeam),kind);
        // AI-400d: the painted building, from the atlas art's portrait cache (made once per building and seat colour); null under ?art=classic or without an atlas.
        public static Texture PaintedBuildIcon(string race,string kind)=>FirstMatchAtlasArt.Enabled?FirstMatchAtlasArt.BuildingPortrait(kind,race,FirstMatchRaces.PlayerTeam):null;
        void DrawBuildIcon(Rect ir,string race,string kind)
        {
            var painted=PaintedBuildIcon(race,kind);if(painted!=null){GUI.DrawTexture(ir,painted,ScaleMode.ScaleToFit);return;}
            var sp=FirstMatchKindArt.Build(FirstMatchSheet.ArtKind(race,kind),FirstMatchRaces.RaceIndex(race),0);
            if(sp==null||sp.texture==null)return;
            var tr=sp.textureRect;var t=sp.texture;float sc=Mathf.Min(ir.width/tr.width,ir.height/tr.height);
            var dr=new Rect(ir.center.x-tr.width*sc*.5f,ir.center.y-tr.height*sc*.5f,tr.width*sc,tr.height*sc);
            GUI.DrawTextureWithTexCoords(dr,t,new Rect(tr.x/t.width,tr.y/t.height,tr.width/t.width,tr.height/t.height));
        }

        bool SupportsCardOrder(string id)
        {
            if(card?.State=="foundation"&&id==FirstMatchCommandCard.Cancel)
                return MatchView.Supports((int)MatchCommandKind.CancelFoundation);
            return FirstMatchViewBridge.CardAllowed(MatchView,id,card!=null&&card.IsUnitAbility(id)?id:card?.UnitAbility);
        }

        GUIStyle SlotStyle(string id)
        {
            if(!SupportsCardOrder(id)&&IsCardButton(id))return systemButtonStyle; // AI-250a: the active rule set cannot apply this order yet
            if(card!=null&&card.IsUnitAbility(id)){int ua=FirstMatchCommandCard.UnitAbilityState(state,FirstMatchSelection.Current(selectedGroup,selected),id);return ua==2?systemButtonStyle:ua==1?modeOnStyle:null;} // AI-161b: the unit-ability button, tiers as the hero button
            switch(id)
            {
                case FirstMatchCommandCard.Stop:case FirstMatchCommandCard.Retreat:case FirstMatchCommandCard.Cancel:return stopButtonStyle;
                case FirstMatchCommandCard.Dismiss:case FirstMatchCommandCard.Demolish:return stopButtonStyle;
                case FirstMatchCommandCard.ConfirmDismiss:case FirstMatchCommandCard.ConfirmDemolish:return confirmStyle; // AI-190: strong red only while a destroy is one tap away
                case FirstMatchCommandCard.Build:return sheet==SheetKind.Build?modeOnStyle:null;
                case FirstMatchCommandCard.StopBuilding:return stopBuildingStyle; // AI-370: its own colour, apart from the order buttons
                case FirstMatchCommandCard.AssignWorker:return modeOnStyle;
                case FirstMatchCommandCard.BuildQueue:case FirstMatchCommandCard.QueueNext:return p2Style;
                case FirstMatchCommandCard.Select:return selectMode?modeOnStyle:p2Style;
                case FirstMatchCommandCard.RallyHere:case FirstMatchCommandCard.Recruit:case FirstMatchCommandCard.Move:case FirstMatchCommandCard.AttackMove:case FirstMatchCommandCard.Rally:case FirstMatchCommandCard.Explore:case FirstMatchCommandCard.TabArmy:case FirstMatchCommandCard.TabWorkers:case FirstMatchCommandCard.TabScouts:return p2Style; // AI-190: secondary tier
                case FirstMatchCommandCard.Barracks:case FirstMatchCommandCard.Farm:case FirstMatchCommandCard.Range:return FirstMatchCommandCard.CanAfford(state,FirstMatchCommandCard.KindOf(id))?null:systemButtonStyle;
                case FirstMatchCommandCard.WarBarracks:case FirstMatchCommandCard.BoarFarm:case FirstMatchCommandCard.HuntingGrounds:return FirstMatchCommandCard.CanAfford(state,FirstMatchCommandCard.KindOf(id))?null:systemButtonStyle;
                case FirstMatchCommandCard.Blacksmith:case FirstMatchCommandCard.GuardTower:case FirstMatchCommandCard.WarForge:case FirstMatchCommandCard.WatchTower:return FirstMatchProgression.BuildError(state,0,FirstMatchCommandCard.KindOf(id)).Length==0&&FirstMatchCommandCard.CanAfford(state,FirstMatchCommandCard.KindOf(id))?null:systemButtonStyle; // AI-130j
                case FirstMatchCommandCard.Upgrade:return FirstMatchProgression.HallUpgrade(state,0).CanStart?modeOnStyle:null;
                case FirstMatchCommandCard.Wall:return FirstMatchCommandCard.CanAfford(state,FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state,FirstMatchRaces.PlayerTeam),Role.Wall))?null:systemButtonStyle; // AI-161p: the seat's own wall row
                case FirstMatchCommandCard.UpgradeOne:{var f=state.buildings.Find(v=>v.id==card.Site);return f!=null&&FirstMatchWalls.Upgrade(state,f).CanStart?modeOnStyle:systemButtonStyle;}
                case FirstMatchCommandCard.WarCry:case FirstMatchCommandCard.ArrowStorm:return FirstMatchHeroes.CooldownLeft(state,0)>0?systemButtonStyle:FirstMatchHeroes.WarCryActive(state,0)?modeOnStyle:null; // AI-189
                case FirstMatchCommandCard.FortressBtn:return FirstMatchProgression.Research(state,0,FirstMatchProgression.Fortress,card.Producer).CanStart?modeOnStyle:systemButtonStyle; // AI-161d
                case FirstMatchCommandCard.Army:return FirstMatchGroup.Army(state).Length>0?null:systemButtonStyle;
                case FirstMatchCommandCard.Workers:return FirstMatchViewBridge.Workers(MatchView).Length>0?null:systemButtonStyle;
                default:if(FirstMatchCommandCard.IsBuildId(id))return FirstMatchProgression.BuildError(state,0,FirstMatchCommandCard.KindOf(id)).Length==0&&FirstMatchCommandCard.CanAfford(state,FirstMatchCommandCard.KindOf(id))?null:systemButtonStyle;break; // AI-161a
            }
            return null;
        }

        // Every card button. Orders go through the same Simulation calls as before (brief section 7); nothing here writes state.
        void CardTap(string id) => DispatchCardTap(id, captured: false);

        void DispatchCardTap(string id, bool captured)
        {if(Rejoining)return;
            string st=card.State;
            if(!captured&&JustGrewUnder(id))return; // AI-460
            if(!SupportsCardOrder(id)){notice=FirstMatchViewBridge.NotAvailableNotice;toast.Show(notice,Time.unscaledTime);Debug.Log("AI250A_CARD_GREY id="+id.Replace(' ','_')+" tick="+state.tick);return;} // AI-250a
            Debug.Log("AI087_TAP id="+id.Replace(' ','_')+" state="+st+" tick="+state.tick);
            bool wasBuildSheet=sheet==SheetKind.Build,wasRecruit=sheet==SheetKind.Recruit; // AI-182b: BUILD toggles its panel; AI-125: so does RECRUIT
            if(id!=FirstMatchCommandCard.Upgrade&&id!=FirstMatchCommandCard.Research)CloseSheet();
            if(card!=null&&card.IsUnitAbility(id)){CastUnitAbilityTap(id);RefreshCard();return;} // AI-161b
            switch(id)
            {
                case FirstMatchCommandCard.Upgrade:if(!hallUpgradePending&&!FirstMatchProgression.HallUpgrade(state,0).Upgrading&&SelectGate())OpenSheet(SheetKind.Hall,card.Producer);break;
                case FirstMatchCommandCard.Research:if(SelectGate())OpenSheet(SheetKind.Research,card.Producer);break;
                case FirstMatchCommandCard.Blacksmith:case FirstMatchCommandCard.GuardTower:case FirstMatchCommandCard.WarForge:case FirstMatchCommandCard.WatchTower:BuildKind(FirstMatchCommandCard.KindOf(id));break; // AI-130j
                case FirstMatchCommandCard.Wall:BuildKind(FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state,FirstMatchRaces.PlayerTeam),Role.Wall));break; // AI-123; AI-161c: the seat's own wall kind
                case FirstMatchCommandCard.UpgradeOne:case FirstMatchCommandCard.UpgradeAll:UpgradeFort(id==FirstMatchCommandCard.UpgradeAll);break;
                case FirstMatchCommandCard.WarCry:case FirstMatchCommandCard.ArrowStorm:CastHeroTap(id);break; // AI-189
                case FirstMatchCommandCard.FortressBtn:StartFortressTap();break; // AI-161d
                case FirstMatchCommandCard.Split:confirm="";Disarm();SplitWorkers();break; // AI-369, AI-304
                case FirstMatchCommandCard.Gold:Issue("Gather",0,1,0);break;
                case FirstMatchCommandCard.Wood:Issue("Gather",1,1,0);break;
                case FirstMatchCommandCard.Stone:Issue("Gather",2,1,0);break;
                case FirstMatchCommandCard.Build:if(wasBuildSheet)break;Disarm();buildInfoKind="";OpenSheet(SheetKind.Build,-1);notice="";break; // AI-181: the build sheet with pictures
                case FirstMatchCommandCard.Recruit:if(!wasRecruit&&SelectGate()){recruitScroll=0f;recruitFinger=false;OpenSheet(SheetKind.Recruit,-1);}break; // AI-125
                case FirstMatchCommandCard.RallyHere:RallyHereTap();break; // AI-420
                case FirstMatchCommandCard.Back:if(st=="more")confirm="";else if(st=="build-queue")workerQueueOpen=false;else buildOpen=false;break;
                case FirstMatchCommandCard.More:Disarm();confirm="more";break;
                case FirstMatchCommandCard.Dismiss:case FirstMatchCommandCard.Demolish:if(SelectGate()){confirm=id==FirstMatchCommandCard.Dismiss?"dismiss":"demolish";notice="";}break; // AI-171c step 1
                case FirstMatchCommandCard.ConfirmDismiss:DoDismiss();break;
                case FirstMatchCommandCard.ConfirmDemolish:DoDemolish();break;
                case FirstMatchCommandCard.BuildQueue:confirm="";workerQueueOpen=true;workerQueuePage=0;break;
                case FirstMatchCommandCard.QueueNext:workerQueuePage++;break;
                case FirstMatchCommandCard.StopBuilding:FinishPlacement(true);break; // AI-370
                case FirstMatchCommandCard.AssignWorker:AssignSite(CardSite(),false);break;
                case FirstMatchCommandCard.Barracks:case FirstMatchCommandCard.Farm:case FirstMatchCommandCard.Range:BuildKind(FirstMatchCommandCard.KindOf(id));break;
                case FirstMatchCommandCard.WarBarracks:case FirstMatchCommandCard.BoarFarm:case FirstMatchCommandCard.HuntingGrounds:BuildKind(FirstMatchCommandCard.KindOf(id));break; // AI-093 step 4: the Orc build menu
                case FirstMatchCommandCard.Move:case FirstMatchCommandCard.Attack:case FirstMatchCommandCard.AttackMove:case FirstMatchCommandCard.Repair:case FirstMatchCommandCard.Rally:if(id==FirstMatchCommandCard.Repair)confirm="";ToggleArm(FirstMatchCommandCard.ArmOf(id));break;
                case FirstMatchCommandCard.BoardBtn:ToggleArm(FirstMatchCommandCard.ArmBoard);break; // AI-191: the next tap on an own Transport boards the selected land units
                case FirstMatchCommandCard.UnloadBtn:ToggleArm(FirstMatchCommandCard.ArmUnload);break; // AI-198: UNLOAD arms; the next tap picks the shore cell (Phaser unload at)
                case FirstMatchCommandCard.Stop:Disarm();Issue("Stop",0,0,0);break;
                case FirstMatchCommandCard.Retreat:Disarm();IssueGroupOrder("Retreat",0,0);break;
                case FirstMatchCommandCard.Explore:Disarm();Order(FirstMatchScout.ExploreOrder,FirstMatchCommandCard.Ids(state,FirstMatchSelection.Current(selectedGroup,selected),FirstMatchCommandCard.TypeScouts),0,0,0);break;
                case FirstMatchCommandCard.TrainPeasant:case FirstMatchCommandCard.TrainScout:case FirstMatchCommandCard.TrainFootman:case FirstMatchCommandCard.TrainPikeman:case FirstMatchCommandCard.TrainArcher:Train(FirstMatchCommandCard.TrainKind(id));break;
                case FirstMatchCommandCard.TrainPeon:case FirstMatchCommandCard.TrainGrunt:case FirstMatchCommandCard.TrainCleaver:case FirstMatchCommandCard.TrainSpearman:Train(FirstMatchCommandCard.TrainKind(id));break;
                case FirstMatchCommandCard.TrainCrossbowman:case FirstMatchCommandCard.TrainAxeThrower:case FirstMatchCommandCard.TrainSiegeEngine:case FirstMatchCommandCard.TrainKnight:case FirstMatchCommandCard.TrainOgre:Train(FirstMatchCommandCard.TrainKind(id));break; // AI-185 // AI-093 step 4
                case FirstMatchCommandCard.TrainTransport:case FirstMatchCommandCard.TrainWarship:Train(FirstMatchCommandCard.TrainKind(id));break; // AI-163b
                case FirstMatchCommandCard.TrainAldren:case FirstMatchCommandCard.TrainNera:case FirstMatchCommandCard.TrainGorak:case FirstMatchCommandCard.TrainVesha:Train(FirstMatchCommandCard.TrainKind(id));break; // AI-186b
                case FirstMatchCommandCard.Cancel:if(st=="placing")CancelPlacement();else if(st=="foundation")CancelSite(CardSite());else if(st=="confirm"){confirm="";notice="Canceled. Nothing changed.";}else CancelQueue();break;
                case FirstMatchCommandCard.Resume:if(st=="paused")TogglePause();break;
                case FirstMatchCommandCard.Select:ToggleSelectMode();break;
                case FirstMatchCommandCard.Army:SelectArmy();break;
                case FirstMatchCommandCard.Workers:SelectWorkers();break;
                case FirstMatchCommandCard.TabArmy:case FirstMatchCommandCard.TabWorkers:case FirstMatchCommandCard.TabScouts:Disarm();buildOpen=false;cardTab=FirstMatchCommandCard.TabType(id);Debug.Log("AI087_TAB tab="+cardTab);break;
                case FirstMatchCommandCard.New:RequestNewMatch();break;
                default:if(FirstMatchCommandCard.TryQueueSite(id,out var queuedSite))InspectQueuedSite(queuedSite);else if(FirstMatchCommandCard.IsTrainId(id))Train(FirstMatchCommandCard.TrainKind(id));else if(FirstMatchCommandCard.IsBuildId(id))BuildKind(FirstMatchCommandCard.KindOf(id));break; // AI-161a: a later race's TRAIN / BUILD slot ids are its kind names
            }
            RefreshCard();
        }

        // AI-161b: one tap casts the selection's unit ability (FirstMatchCommandCard.CastUnitAbility); a refusal toasts, as the hero button does.
        void CastUnitAbilityTap(string id)
        {
            if(!SelectGate())return;
            var caster=FirstMatchCommandCard.AbilityCaster(state,FirstMatchSelection.Current(selectedGroup,selected),id);
            if(caster==null){var none="Select a unit with an ability first.";Reject(none,0,0,false);toast.Show(none,Time.unscaledTime);return;}
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.AbilityCast,new[]{caster.id}),(raw,reason)=>
            {
                var text=FirstMatchCommandCard.AbilityText(raw,reason);Debug.Log("AI161B_CAST id="+id.Replace(' ','_')+" reason="+(text.Length>0?"refused":"ok")+" tick="+state.tick);
                if(text.Length>0){Reject(text,0,0,false);toast.Show(text,Time.unscaledTime);}else{notice=id+" cast.";presentation?.ShowMarker(caster.x,caster.y,MarkerKind.Cast);orderSeq++;Save();}
            });
        }
        void CastHeroTap(string id)
        {
            if(!SelectGate())return;
            int hid=card.Hero;var h=Find(hid);if(h==null){var none="Select your hero first.";Reject(none,0,0,false);toast.Show(none,Time.unscaledTime);return;}
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.HeroCast,new[]{hid},h.x,h.y),(text,reason)=>
            {
                Debug.Log("AI189_CAST id="+id.Replace(' ','_')+" reason="+(text.Length>0?"refused":"ok")+" tick="+state.tick);
                if(text.Length>0){Reject(text,0,0,false);toast.Show(text,Time.unscaledTime);}else{notice=id+" cast.";presentation?.ShowMarker(h.x,h.y,MarkerKind.Cast);orderSeq++;Save();}
            });
        }
        void StartFortressTap()
        {
            if(!SelectGate())return;
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.Research,new[]{card.Producer},0,0,0,FirstMatchProgression.Fortress),(text,reason)=>
            {
                if(text.Length>0){Reject(text,0,0,false);toast.Show(text,Time.unscaledTime);}else{notice="Fortress Engineering started.";orderSeq++;Save();}
            });
        }

        // Desktop shortcut: acts only when the current card shows the command.
        void CardKey(string id){if(card!=null&&card.Has(id)&&state.outcome.Length==0&&!paused)CardTap(id);}

        void ToggleArm(string arm)
        {
            if(!SelectGate())return;
            if(armed==arm){Disarm();notice="Command canceled.";return;}
            armed=arm;notice="";
            Debug.Log("AI087_ARM armed="+arm+" tick="+state.tick);
        }

        void Disarm(){if(armed.Length==0)return;Debug.Log("AI087_ARM armed=none was="+armed);armed="";}

        // The armed command consumes the clean world tap: an accepted order disarms, a miss or a rejection keeps it armed.
        void ArmedTap(int x,int y,MatchUnit nearest)
        {
            if(FirstMatchSkills.Arm(armed)>0){SkillAimTap(FirstMatchSkills.Arm(armed),x,y);return;} // AI-301i
            if(armed==FirstMatchCommandCard.ArmRally){RallyTap(x,y);return;}
            if(armed==FirstMatchCommandCard.ArmRallyHere){SetArmyRally(x,y);return;} // AI-420
            var miss=FirstMatchCommandCard.ArmedOrder(state,armed,FirstMatchSelection.Current(selectedGroup,selected),x,y,nearest,out var order,out var ids,out var tx,out var ty,out var target);
            Debug.Log("AI087_ARMED_TAP armed="+armed+" x="+x+" y="+y+" order="+(order.Length>0?order:"-")+" miss="+(miss.Length>0?1:0)+" tick="+state.tick);
            if(miss.Length>0){Reject(miss,x,y,true);toast.Show(miss,Time.unscaledTime);return;}
            Order(order,ids,tx,ty,target,Disarm);
        }

        // AI-122b: the armed RALLY tap: on the producer clears, elsewhere sets; the Simulation validates (FirstMatchRally). A refusal toasts and stays armed.
        void RallyTap(int x,int y)
        {
            var p=CardProducer();if(p==null){Disarm();return;}
            bool onProducer=Mathf.Abs(x-(int)Mathf.Round(p.x))<=1&&Mathf.Abs(y-(int)Mathf.Round(p.y))<=1;
            int sx=x,sy=y;
            if(!onProducer)
            {   // AI-446: no rally may answer for what lies unexplored
                if(FirstMatchSimulation.IsHeadquarters(p)){if(FirstMatchKnownDeposits.WorkerRallyRefused(state,x,y)){Reject(FirstMatchKnownDeposits.Unexplored,x,y,true);toast.Show(FirstMatchKnownDeposits.Unexplored,Time.unscaledTime);return;}}
                else FirstMatchKnownDeposits.Walk(state,new[]{p.id},ref sx,ref sy);
            }
            // AI-420: with an army rally on, clearing a building's own rally gives it the army rally again
            var army=state.armyRally;bool back=onProducer&&army.on&&FirstMatchArmyRally.Military(state,p);
            if(back){x=army.x;y=army.y;sx=x;sy=y;FirstMatchKnownDeposits.Walk(state,new[]{p.id},ref sx,ref sy);}
            Sink.Submit(onProducer&&!back?FirstMatchOrders.Of(MatchCommandKind.RallyClear,new[]{p.id}):FirstMatchOrders.Of(MatchCommandKind.RallySet,new[]{p.id},sx,sy),(text,why)=>
            {
                Debug.Log("AI122B_RALLY producer="+p.id+" "+(onProducer?"clear":"set")+" x="+x+" y="+y+" reason="+(why.Length>0?why:"ok")+" tick="+state.tick);
                if(text.Length>0){Reject(text,x,y,true);toast.Show(text,Time.unscaledTime);return;}
                notice=back?"Back to the army rally.":onProducer?"Rally cleared.":"Rally set. New units walk there.";if(army.on&&FirstMatchArmyRally.Military(state,p))FirstMatchArmyRally.Note(army,p.id,!back);Disarm();orderSeq++;Save();
            });
        }

        // AI-122b: a small flag at the rally cell and a thin line from the selected producer; presentation only.
        void DrawRally(HudLayout h)
        {
            DrawArmyFlag(h);
            var p=CardProducer();if(p==null||gameCamera==null)return;
            if(!FirstMatchRally.TryGet(state,p.id,out int rx,out int ry)){if(!FirstMatchArmyRally.Follows(state,p))return;rx=state.armyRally.x;ry=state.armyRally.y;} // AI-420: a session does not mirror the rally cells
            var a=gameCamera.WorldToScreenPoint(new Vector3(p.x+.5f,.4f,p.y+.5f));var b=gameCamera.WorldToScreenPoint(new Vector3(rx+.5f,.4f,ry+.5f));if(a.z<0||b.z<0)return;
            // AI-392: drawn in screen pixels (a pivot under the scaled matrix rotated the line into the header) and cut to the land.
            var pa=new Vector2(a.x,Screen.height-a.y);var pb=new Vector2(b.x,Screen.height-b.y);float top=h.TopPixels,bottom=Screen.height-h.BottomPixels,s=h.Scale;
            var keep=GUI.matrix;GUI.matrix=Matrix4x4.identity;
            var from=pa;var to=pb;
            if(ClipToBand(ref from,ref to,top,bottom)&&(to-from).magnitude>2*s){var d=to-from;GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg,from);GUI.DrawTexture(new Rect(from.x,from.y-s,d.magnitude,2*s),armTexture);GUI.matrix=Matrix4x4.identity;}
            var pole=ClipRectToBand(new Rect(pb.x-s,pb.y-22*s,3*s,22*s),top,bottom);if(pole.width>0)GUI.DrawTexture(pole,blackTexture);
            var cloth=ClipRectToBand(new Rect(pb.x+2*s,pb.y-22*s,14*s,9*s),top,bottom);if(cloth.width>0)GUI.DrawTexture(cloth,armTexture);
            GUI.matrix=keep;
        }

        // AI-087 order path for ATTACK MOVE, armed ATTACK and MOVE, REPAIR and EXPLORE (FirstMatchCommandCard.Execute).
        void Order(string order,int[] ids,int x,int y,int target,Action accepted=null)
        {
            bool world=order!=FirstMatchScout.ExploreOrder&&order!="Gather"&&!(order==FirstMatchFerry.UnloadOrder&&target==0); // AI-127: a right-click Gather marks the deposit itself
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,x,y,world);return;}
            if(paused){Reject("Resume before issuing orders.",x,y,world);return;}
            int tapX=x,tapY=y;if(Walks(order))FirstMatchKnownDeposits.Walk(state,ids,ref x,ref y); // AI-446: x,y is where the order goes, tapX,tapY where it is shown
            var cmds=FirstMatchCommandCard.Plan(state,order,ids,x,y,target); // AI-485: support units come along
            if(cmds.Length==0){Reject("Select a unit first.",x,y,world);toast.Show("Select a unit first.",Time.unscaledTime);return;}
            Sink.SubmitBatch(cmds,rs=>
            {
                var texts=new string[rs.Length];for(int i=0;i<rs.Length;i++)texts[i]=rs[i].Text;
                var text=FirstMatchCommandCard.Summarize(state,order,ids,texts,out int accepted_);
                Debug.Log("AI087_ORDER order="+order+" units="+ids.Length+" accepted="+accepted_+" x="+x+" y="+y+" target="+target+" reason="+(text.Length>0?text:"ok")+" tick="+state.tick);
                if(text.Length>0){Reject(text,tapX,tapY,world);toast.Show(text,Time.unscaledTime);return;}
                foreach(var id in ids){var u=Find(id);if(u!=null)u.walking=FirstMatchSimulation.WillWalk(state,u);}
                if(world)MarkOrder(order,ids,tapX,tapY,x,y); // AI-439, AI-443
                if(order=="Attack"&&target>0)presentation?.CombatFx.SetAttackTarget(target,FirstMatchCombatFx.Clock(Time.unscaledTime),true);
                notice=FirstMatchCommandCard.OrderNotice(order,accepted_);
                if(order==FirstMatchFerry.BoardOrder&&accepted_<ids.Length){notice=accepted_+" boarding. "+(ids.Length-accepted_)+" stay: the Transport is full.";toast.Mixed(notice,accepted_+" boarding",(ids.Length-accepted_)+" stay: the Transport is full.",Time.unscaledTime);} // AI-198
                orderSeq++;telemetry?.Intent(world?"world":"hud",true,"order="+order+" units="+accepted_);
                Debug.Log("AI023_ORDER seq="+orderSeq+" order="+order+" unit="+ids[0]+" x="+x+" y="+y+" target="+target+" tick="+state.tick);
                Save();accepted?.Invoke();
            });
        }

        // AI-123: UPGRADE on the selected Wall or Tower, or ALL for every eligible one of its kind (the 120% bulk price). Rules are the Simulation's.
        void UpgradeFort(bool all)
        {
            if(!SelectGate())return;
            var b=state.buildings.Find(v=>v.id==card.Site&&v.hp>0);if(b==null)return;
            var cmd=all?FirstMatchOrders.Of(MatchCommandKind.UpgradeAll,null,0,0,(int)FirstMatchRaces.RoleOf(b.kind).Value):FirstMatchOrders.Of(MatchCommandKind.UpgradeStructure,new[]{b.id});
            Sink.Submit(cmd,(text,reason)=>
            {
                Debug.Log("AI123_UPGRADE all="+(all?1:0)+" building="+b.id+" reason="+(reason.Length>0?reason:"ok")+" tick="+state.tick);
                if(text.Length>0){Reject(text,0,0,false);toast.Show(text,Time.unscaledTime);return;}
                notice=all?"Bulk upgrade started.":b.kind+" upgrade started.";orderSeq++;telemetry?.Intent("hud",true,"order=UpgradeFort");Save();
            });
        }

        void BuildKind(string kind)
        {
            var tier=FirstMatchProgression.BuildError(state,0,kind); // AI-130j: "Requires Town Hall Level 2."
            if(tier.Length>0){var t=FirstMatchProgression.TierNotice(kind);Reject(t,0,0,false);toast.Show(t,Time.unscaledTime);return;}
            if(!FirstMatchCommandCard.CanAfford(state,kind)){var m=FirstMatchCommandCard.CostNotice(state,kind);Reject(m,0,0,false);toast.Show(m,Time.unscaledTime);return;}
            buildOpen=false;BeginPlacement(kind);
        }

        // AI-085 hooks 1 and 2 (AI-081, AI-099): every TRAIN and queue CANCEL goes through FirstMatchTroops; the Runtime never
        // writes `queued` (closes R-1, the flat-75 refund).
        MatchUnit CardProducer()=>card!=null&&card.Producer>0?(state.buildings.Find(b=>b.id==card.Producer&&b.hp>0)??Find(card.Producer)):null;
        MatchUnit CardSite()=>card!=null&&card.Site>0?state.buildings.Find(b=>b.id==card.Site&&b.hp>0):null;

        string buyPending="";float buyUntil=-1f; // AI-370: presentation only
        void Train(string kind)
        {
            if(!SelectGate())return;
            var p=CardProducer();int id=p!=null?p.id:-1;
            if(FirstMatchRaces.IsScout(kind))kind=FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state,FirstMatchRaces.PlayerTeam),Role.Scout); // AI-161c: TRAIN SCOUT trains the seat's own Scout kind
            int amount=FirstMatchTraining.Amount(kind,trainBatch);
            if(FirstMatchRaces.IsHero(kind))
            {
                string block=HeroTrainingBlock(kind);
                if(block.Length>0)
                {
                    RefuseTraining(FirstMatchTraining.Refusal(block,kind,state.bank[0],state.bank[1],FirstMatchTroops.TrainNotice(block,kind)));
                    return;
                }
            }
            if(!BuyConfirmed(kind,amount)){Debug.Log("AI370_BUY_CONFIRM kind="+kind.Replace(' ','_')+" tick="+state.tick);return;} // AI-370: 300 g or more needs a second tap within 2 s
            SubmitTraining(p,id,kind,amount);
        }

        void CancelQueue()
        {
            if(!SelectGate())return;
            var p=CardProducer();int id=p!=null?p.id:-1;
            string newest="";if(p!=null){var line=QueueOf(p,out _);if(line.Length>0&&FirstMatchKeepTraining.IsOn(state,FirstMatchRaces.PlayerTeam,line[line.Length-1]))newest=line[line.Length-1];} // AI-502: cancelling it switches it off
            Sink.SubmitBatch(new[]{FirstMatchOrders.Of(MatchCommandKind.CancelNewest,new[]{id})},rs=>
            {
                var text=rs[0].Text;var reason=rs[0].Reason;int refund=reason=="sent"?0:state.bank[0]-rs[0].Gold; // AI-303: a session has no result yet
                Debug.Log("AI087_CANCEL producer="+id+" reason="+(reason.Length>0?reason:"ok")+" refund="+refund+" tick="+state.tick);
                if(text.Length>0){Reject(text,0,0,false);return;}
                notice=reason=="sent"?"Cancel ordered.":"Newest unit canceled. Refunded "+refund+" gold and 1 population.";if(newest.Length>0)toast.Show("Keep training "+newest+": off",Time.unscaledTime);Save();
            });
        }

        void TogglePause()
        {
            if(OnlineMatch)return; // AI-270: nobody pauses the opponent
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){paused=true;notice=FirstMatchHud.EndedNotice;return;}
            paused=!paused;accumulator=0;Disarm();confirm="";notice=paused?"":"Resumed.";Save();
        }

        // AI-092 hook: NEW from the card or the MENU sheet. Starts a new match today; the setup screen replaces this call.
        void RequestNewMatch(){menuOpen=false;newUntil=-1f;Disarm();NewMatch();}

        void EscapeKey()
        {
            if(EconomyShown){economyOpen=false;return;}
            if(sheet!=SheetKind.None){CloseSheet();return;}
            if(wallDrag.Live){mouseGesture.Cancel();touch?.Cancel();return;} // AI-416: Escape abandons the drag, the next one still builds
            if(armed.Length>0){Disarm();notice="Command canceled.";return;}
            if(menuOpen&&surrenderAsk){surrenderAsk=false;return;}
            if(menuOpen){menuOpen=false;newUntil=-1f;return;}
            if(overviewOpen){overviewOpen=false;return;} // AI-104
            if(buildOpen&&!placing.Active){buildOpen=false;return;}
            if(workerQueueOpen){workerQueueOpen=false;return;}
            Deselect();
        }

        void SelectEnemy(MatchUnit e)
        {
            selected=-1;selectedGroup.Clear();siteSel=-1;enemySel=e.id;selWhy="replaced";
            notice=e.kind+". "+FirstMatchCommandCard.EnemyHint;
            presentation?.ShowMarker(e.x,e.y,MarkerKind.Select);
            Debug.Log("AI087_SELECT enemy="+e.id+" kind="+e.kind+" tick="+state.tick);
        }

        void DrawMenu(HudLayout h)
        {
            DrawFrame(h.SheetRect);
            var items=MenuItems();
            for(int i=0;i<items.Length;i++)
            {
                var it=items[i];
                var style=it=="NEW"&&flow==null?stopButtonStyle:p2Style;var label=MenuLabel(it);int size=style.fontSize,fit=size>0?FitSize(label,style,size,h.Sheet[i].width-6):-1;
                if(fit>0)style.fontSize=fit; // AI-488: HOW TO PLAY is whole at 320
                bool tap=Btn(h.Sheet[i],label,style);style.fontSize=size;
                if(tap)MenuItem(it);
            }
        }

        // AI-457: the solo MENU. SAVE is not offered for a session match (AI-250b), HOW TO PLAY needs the main menu's screens.
        public const string MenuPausedNotice="Paused.";
        string[] MenuItems(){if(InMission&&MatchView.Outcome==ViewOutcome.None)return MissionMenuItems;if(IsPractice)return PracticeMenuItems;var items=FirstMatchHud.SystemButtons(MatchView.Outcome!=ViewOutcome.None);if(session!=null)items=Array.FindAll(items,x=>x!="SAVE");if(flow==null)items=Array.FindAll(items,x=>x!="HOW"&&x!="COMFORT");return items;}
        string MenuLabel(string it)=>it==RestartMission?MissionMenuLabel(it):it=="SOUND"?FirstMatchSoundRules.SwitchLabel:it=="COMFORT"?FirstMatchComfort.ButtonText:it=="HOW"?FirstMatchHud.HowLabel:it=="NEW"?(flow!=null?FirstMatchHud.MainMenuLabel:FirstMatchCommandCard.NewLabel(Time.unscaledTime,newUntil)):it;
        // A solo match stands still while MENU is open and runs on when it closes, however it closes. A match that was already paused
        // stays paused; an online match is never paused.
        void MenuPauseUpkeep()
        {
            if(menuOpen&&!OnlineMatch&&state!=null&&state.outcome.Length==0){if(!paused){paused=true;menuHeld=true;accumulator=0;}}
            else if(menuHeld){menuHeld=false;paused=false;}
        }

        // AI-130j: the compact Town Hall upgrade sheet and the Blacksmith research sheet. Drawn over the land between the bars; every
        // rule decision (cost, requirements, reason, payment) is the Simulation's through FirstMatchSheet.
        void DrawSheet(HudLayout h)
        {
            if(sheet==SheetKind.Build)FirstMatchSheet.Tiles=FirstMatchSheet.ShownKinds(state).Length; // AI-527: a building may open while the sheet is up
            var l=FirstMatchSheet.Compute(h,sheet);
            if(sheet==SheetKind.Recruit){DrawRecruitSheet(h,l);return;} // AI-125
            if(sheet==SheetKind.Build){DrawBuildSheet(h,l);return;} // AI-182b: the compact panel has its own frame and no CLOSE bar
            if(sheet==SheetKind.Skills){DrawSkillSheet(h,l);return;} // AI-535
            DrawFrame(l.Panel);
            if(sheet==SheetKind.Hall)
            {
                var i=FirstMatchProgression.HallUpgrade(state,0);var reason=FirstMatchSheet.HallReason(i);
                GUI.Label(l.Title,FirstMatchSheet.HallTitle(i),titleStyle);
                GUI.Label(l.Body,Say(FirstMatchSheet.HallBody(i)+(reason.Length>0?"\nCannot start: "+reason:"")),hintStyle);
                if(i.Upgrading){GUI.DrawTexture(l.Bar,blackTexture);GUI.DrawTexture(new Rect(l.Bar.x,l.Bar.y,l.Bar.width*i.Percent/100f,l.Bar.height),greenTexture);}
                bool can=FirstMatchSheet.ConfirmEnabled(i)&&!paused&&!hallUpgradePending; // AI-473: no GUI.enabled: its half alpha read at 2.2:1
                if(Btn(l.Confirm,FirstMatchSheet.ConfirmLabel(i),can?modeOnStyle:systemButtonStyle)&&can)ConfirmHallTap();
            }
            else
            {
                GUI.Label(l.Title,Say("BLACKSMITH RESEARCH"),titleStyle);GUI.Label(l.Body,Say(FirstMatchSheet.QueueText(state)),hintStyle);
                int full=hintStyle.fontSize;hintStyle.fontSize=Mathf.Max(MinFit,full-3);var lines=FirstMatchSheet.ShownLines(state); // AI-527
                for(int i=0;i<lines.Length;i++)
                {
                    var r=FirstMatchProgression.Research(state,0,lines[i],sheetSite);
                    GUI.Label(l.Rows[i],Say(FirstMatchSheet.ResearchLine1(r)+"\n"+FirstMatchSheet.ResearchLine2(r)),hintStyle);
                    if(Btn(l.Starts[i],FirstMatchSheet.StartLabel(r),r.CanStart?modeOnStyle:systemButtonStyle))ResearchTap(r.Line);
                }
                hintStyle.fontSize=full;
            }
            if(Btn(l.Close,"CLOSE",stopButtonStyle))CloseSheet();
        }

        // AI-182b: the compact build panel. One tile per building: 32 dp picture, bold name, "90 wood · 45 stone" (a missing resource tinted), a locked
        // tile greyed with "Requires Town Hall Level N". A tap on any tile is the old slot tap (BuildKind toasts the need); no CLOSE bar.
        Texture2D panelFillTex,panelEdgeTex,tileFillTex,tileEdgeTex;
        void DrawBuildSheet(HudLayout h,SheetLayout l)
        {
            if(panelFillTex==null){panelFillTex=Solid(new Color(.106f,.153f,.169f,.96f));panelEdgeTex=Solid(new Color(.776f,.608f,.408f));tileFillTex=Solid(new Color(.145f,.2f,.215f));tileEdgeTex=Solid(new Color(.533f,.431f,.302f));}
            var pr=l.Panel;GUI.DrawTexture(pr,panelEdgeTex);GUI.DrawTexture(new Rect(pr.x+1,pr.y+1,pr.width-2,pr.height-2),panelFillTex);
            var race=FirstMatchRaces.RaceOf(state,FirstMatchRaces.PlayerTeam);var kinds=FirstMatchSheet.ShownKinds(state);var prev=GUI.color;
            if(l.Info.height>0){var ir0=FirstMatchSheet.InfoShown(h,l,buildInfoKind.Length>0);GUI.DrawTexture(ir0,panelEdgeTex);GUI.DrawTexture(new Rect(ir0.x+1,ir0.y+1,ir0.width-2,ir0.height-2),panelFillTex);var st=TileCostStyle();bool wrap=st.wordWrap;st.wordWrap=true;st.normal.textColor=new Color(1f,.941f,.8f);
                if(buildInfoKind.Length==0)GUI.Label(new Rect(ir0.x+6,ir0.y,ir0.width-12,ir0.height),FirstMatchSheet.InfoHint,st);
                else
                {
                    var info=FirstMatchSheet.PickInfo(state,buildInfoKind);int size=st.fontSize;if(FirstMatchComfort.LargeText){var c=new GUIContent(info);while(st.fontSize>FirstMatchHud.NormalFont(h.CssScale)&&st.CalcHeight(c,l.InfoText.width)>l.InfoText.height)st.fontSize--;}
                    GUI.Label(l.InfoText,info,st);st.fontSize=size;
                    bool can=!paused&&FirstMatchSheet.TileReason(state,buildInfoKind).Length==0;
                    if(Btn(l.Build,FirstMatchSheet.BuildLabel,can?modeOnStyle:systemButtonStyle)&&can)BuildButtonTap(); // AI-432
                }
                st.wordWrap=wrap;}
            for(int i=0;i<kinds.Length;i++)
            {
                var kind=kinds[i];var r=l.Rows[i];var lockText=FirstMatchSheet.TileLock(state,kind);bool locked=lockText.Length>0;
                GUI.color=prev;int edge=kind==buildInfoKind?2:1;GUI.DrawTexture(r,edge==2?panelEdgeTex:tileEdgeTex);GUI.DrawTexture(new Rect(r.x+edge,r.y+edge,r.width-2*edge,r.height-2*edge),tileFillTex);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none)&&!paused)BuildTileTap(kind);
                GUI.color=locked?new Color(1,1,1,.55f):Color.white;
                bool large=FirstMatchComfort.LargeText;float pic=large?26:32;
                var ir=new Rect(r.x+(large?4:6),r.y+(r.height-pic)*.5f,pic,pic);
                DrawBuildIcon(ir,race,kind);
                GUI.color=prev;
                float tx=ir.xMax+(large?4:6),tw=r.xMax-tx-(large?2:4),lh=Mathf.Min(large?fontUnits*1.1f:18,(r.height-4)/3f);var costs=large?FirstMatchSheet.TileCostLine(state,kind,!locked).Split(new[]{FirstMatchSheet.CostJoin},StringSplitOptions.None):null;int lines=large?(locked?2:1+costs.Length):locked?3:2;float y0=r.y+(r.height-lines*lh)*.5f;
                var ns=TileNameStyle();ns.normal.textColor=locked?new Color(.663f,.635f,.561f):new Color(1f,.941f,.8f);
                var cs=TileCostStyle();cs.normal.textColor=locked?new Color(.663f,.635f,.561f):new Color(.831f,.78f,.686f);
                FitLabel(new Rect(tx,y0,tw,lh),kind,ns);
                if(!large)FitLabel(new Rect(tx,y0+lh,tw,lh),FirstMatchSheet.TileCostLine(state,kind,!locked),cs);
                else if(!locked)for(int c=0;c<costs.Length;c++)FitLabel(new Rect(tx,y0+lh*(1+c),tw,lh),costs[c],cs);
                if(locked)FitLabel(new Rect(tx,y0+lh*(large?1:2),tw,lh),large&&FirstMatchMissions.BuildOpen(state,0,kind)?"Needs level "+FirstMatchProgression.BuildingTier(kind):lockText,TileLockStyle()); // AI-473: large text keeps the price for the information above
            }
        }
        GUIStyle tileName,tileCost,tileLock;
        GUIStyle TileNameStyle(){tileName??=new GUIStyle(resourceStyle);tileName.fontSize=FirstMatchComfort.LargeText?fontUnits:15;tileName.clipping=FirstMatchComfort.LargeText?TextClipping.Overflow:resourceStyle.clipping;return tileName;}
        GUIStyle TileCostStyle(){tileCost??=new GUIStyle(resourceStyle){fontStyle=FontStyle.Normal,richText=true};tileCost.fontSize=FirstMatchComfort.LargeText?fontUnits:14;return tileCost;}
        GUIStyle TileLockStyle(){tileLock??=new GUIStyle(resourceStyle){fontStyle=FontStyle.Normal,normal={textColor=new Color(.663f,.635f,.561f)}};tileLock.fontSize=FirstMatchComfort.LargeText?fontUnits:14;return tileLock;}
        // AI-432: a tile tap only shows what the building is; BUILD starts placing it (and closes the sheet), or stays disabled with the reason.
        string buildInfoKind=""; // AI-207: the tile whose information is shown
        void BuildTileTap(string kind){Debug.Log("AI181_BUILD_TILE kind="+kind.Replace(' ','_')+" tick="+state.tick);if(FirstMatchRaces.RoleOf(kind)==Role.Port&&FirstMatchSheet.TileReason(state,kind).Length==0)FirstMatchAtlasArt.Want(FirstMatchRaces.RaceOf(state,FirstMatchRaces.PlayerTeam)); // AI-400d: read the harbour before its ghost
            buildInfoKind=kind;Debug.Log("AI207_BUILD_INFO kind="+kind.Replace(' ','_'));}
        void BuildButtonTap(){if(buildInfoKind.Length==0)return;BuildKind(buildInfoKind);if(placing.Active)CloseSheet();}

        void ConfirmHallTap()
        {
            if(sheet!=SheetKind.Hall||hallUpgradePending||!FirstMatchSheet.ConfirmEnabled(FirstMatchProgression.HallUpgrade(state,0))||!SelectGate())return;
            hallUpgradePending=true;
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.UpgradeHall),(raw,reason)=>
            {
                hallUpgradePending=false;
                bool ok=raw.Length==0;var text=ok?"Town Hall upgrade started.":raw;
                Debug.Log("AI130J_UPGRADE accepted="+(ok?1:0)+" reason="+(ok?"ok":text)+" tick="+state.tick);
                if(!ok){Reject(text,0,0,false);toast.Show(text,Time.unscaledTime);return;}
                if(sheet==SheetKind.Hall)CloseSheet();
                notice=text;orderSeq++;telemetry?.Intent("hud",true,"order=UpgradeHall");Save();
            });
        }

        void ResearchTap(string line)
        {
            if(!SelectGate())return;
            Sink.Submit(FirstMatchOrders.Of(MatchCommandKind.Research,new[]{sheetSite},0,0,0,line),(raw,reason)=>
            {
                bool ok=raw.Length==0;var text=ok?FirstMatchProgression.Short(line)+" research started.":raw;
                Debug.Log("AI130J_RESEARCH line="+line+" accepted="+(ok?1:0)+" reason="+(ok?"ok":text)+" tick="+state.tick);
                if(!ok){Reject(text,0,0,false);toast.Show(text,Time.unscaledTime);return;}
                notice=text;orderSeq++;telemetry?.Intent("hud",true,"order=Research line="+line);Save();
            });
        }

        void MenuItem(string it)
        {
            Debug.Log("AI087_MENU item="+it+" tick="+state.tick);menuShut=Time.unscaledTime;
            if(PracticeMenuItem(it))return;
            if(it=="SOUND"){FirstMatchSoundRules.Toggle();return;}
            if(it=="COMFORT"){flow?.OpenComfort(Time.unscaledTime);return;} // AI-473: the menu stays open and the match paused underneath
            if(it=="HOW"){flow?.OpenMatchHow(Time.unscaledTime);return;} // the menu stays open and the match paused underneath
            // Leaving for the main menu loses nothing (the match is saved), so it needs one tap; without a main menu NEW replaces the match and asks twice.
            if(it=="NEW"){if(flow!=null||FirstMatchCommandCard.NewTap(MatchView.Outcome!=ViewOutcome.None,Time.unscaledTime,ref newUntil)){menuOpen=false;MenuPauseUpkeep();RequestNewMatch();}else notice="";return;}
            menuOpen=false;MenuPauseUpkeep();
            if(it=="SAVE"){notice="Match saved.";Save();}
            else if(paused)TogglePause(); // RESUME of a match that was paused before MENU opened
        }

        int fontUnits=14;
        void ApplyFont(float scale){int u=FirstMatchHud.FontUnits(scale);if(u==fontUnits)return;fontUnits=u;foreach(var st in new[]{hintStyle,armedStyle,bannerStyle,ghostOkStyle,ghostBadStyle,modeOnStyle,buttonStyle,systemButtonStyle,stopButtonStyle,toastStyle,infoToastStyle,noticeStyle,resourceStyle,statusStyle,miniLabelStyle,p2Style,confirmStyle})if(st!=null)st.fontSize=u;if(buttonStyle!=null)buttonStyle.fontSize=u+1;
            if(titleStyle!=null)titleStyle.fontSize=FirstMatchComfort.LargeText?u+2:16;goalStyle=null;hqHpStyle=null;stopIconStyle=null;} // AI-473: copies are made anew
        // AI-196: IDLE chip = large count numeral over a small IDLE caption; both dim to grey at 0. Fonts stay >= 14.
        void DrawIdleChip(Rect r,int count)
        {
            bool on=count>0;idleNumStyle.fontSize=Mathf.Min(fontUnits+10,Mathf.Max(24,fontUnits+4));idleCapStyle.fontSize=fontUnits;
            idleNumStyle.normal.textColor=on?Hex(0xEFBD71):Hex(0x8A8470);idleCapStyle.normal.textColor=on?Hex(0xD4C7AF):Hex(0x8A8470);
            float capH=fontUnits+4;
            GUI.Label(new Rect(r.x,r.y+2,r.width,r.height-capH-4),count.ToString(),idleNumStyle);
            GUI.Label(new Rect(r.x,r.yMax-capH-2,r.width,capH),Cased(FirstMatchSelection.IdleLabel),idleCapStyle);
        }
        // AI-265: the cast frame keeps the silhouette inside the circular well.
        void DrawPortraitWell(Rect rect, MatchUnit unit)
        {
            if (Event.current.type != EventType.Repaint) return;
            bool orc = FirstMatchRaces.RaceOf(state, unit.team) == FirstMatchRaces.Orc;
            var well = orc ? orcPortraitWell : humanPortraitWell;
            GUI.DrawTexture(rect, well);
            if (DrawPersonPortrait(rect, unit)) return; // AI-537
            var portrait = presentation?.Portrait(unit);
            if (portrait == null) return;
            float size = Mathf.Min(rect.width, rect.height) * .70f;
            var image = new Rect(rect.center.x - size * .5f, rect.center.y - size * .5f, size, size);
            GUI.DrawTexture(image, portrait, ScaleMode.ScaleToFit, true);
        }

        static Texture2D PortraitWell(int team)
        {
            const int size = 48;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "Forged HUD portrait well", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + .5f) / size * 2 - 1;
                float dy = (y + .5f) / size * 2 - 1;
                float radius = Mathf.Sqrt(dx * dx + dy * dy);
                float light = Mathf.Clamp01(.5f + .5f * (dy - dx * .45f));
                Color color = Color.Lerp(Hex(0x101A1C), Hex(0x304B50), light);
                if (radius >= .74f) color = Hex(0x18272A);
                if (radius >= .79f) color = dy < -.56f ? Hex(team) : Color.Lerp(Hex(0x483021), Hex(0xC39359), light);
                if (radius >= .91f) color = Color.Lerp(Hex(0x382820), Hex(0xE2B477), light);
                if (radius >= .96f) color = Hex(0x211915);
                color.a = Mathf.Clamp01((1 - radius) * size * .5f);
                pixels[y * size + x] = color;
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        void DrawCardTrays(Rect[] rects, int start)
        {
            if (Event.current.type != EventType.Repaint) return;
            int end = start + FirstMatchCommandCard.Cols;
            while (start < end)
            {
                if (rects[start].width <= 0)
                {
                    start++;
                    continue;
                }
                int last = start;
                while (last + 1 < end && rects[last + 1].width > 0) last++;
                Rect left = rects[start], right = rects[last];
                var tray = Rect.MinMaxRect(left.xMin - 2, left.yMin - 1.5f, right.xMax + 2, right.yMax + 1.5f);
                cardTrayStyle.Draw(tray, GUIContent.none, false, false, false, false);
                start = last + 1;
            }
        }

        bool Btn(Rect rect,string text,GUIStyle style=null,string pressId=null,Action tap=null)
        {
            if (pressId == null) return GUI.Button(rect,text,style??buttonStyle);
            DrawLowerButton(rect,text,style??buttonStyle,pressId,tap);
            return false;
        }

        bool ToastCoversGhost(HudLayout h)
        {
            if(!placing.Active||!GhostShown||gameCamera==null)return false;
            var sp=gameCamera.WorldToScreenPoint(new Vector3(placing.X,.4f,placing.Y));var g=new Vector2(sp.x/h.Scale,(Screen.height-sp.y)/h.Scale);
            var m=MessageRect(h,0f);var zone=Rect.MinMaxRect(m.x-24,m.y-24,m.xMax+24,m.yMax+72);return zone.Contains(g); // AI-475: the message place
        }
        void DrawToast(HudLayout h)
        {
            if(toast.Refused.Length==0){DrawToast(h,Say(toast.Text),toast.Bad?toastStyle:infoToastStyle);return;}
            DrawToast(h,Say(toast.Done)+"\n"+Say(toast.Refused),toastStyle); // AI-405, AI-475: what worked and what did not, in one box
        }
        Rect DrawToast(HudLayout h,string text,GUIStyle style)
        {
            var rect=MessageRectFor(h,text,style); // AI-475
            GUI.Box(rect,text,style);return rect;
        }
        string Say(string text)=>FirstMatchHud.Say(text,false); // AI-418: one finger drags the ground, so the start text is true as written
        void EnsureHudStyles()
        {
            if(panelStyle!=null)return;
            panelStyle=new GUIStyle(GUI.skin.box){normal={background=Solid(new Color(.07f,.13f,.14f,.97f)),textColor=new Color(.94f,.78f,.48f)},fontSize=22,alignment=TextAnchor.MiddleCenter,border=new RectOffset(3,3,3,3)};
            BuildButtonStyles(); // AI-190: rounded 9-slice tiers (primary, secondary, armed, destructive, confirm, disabled)
            ghostOkStyle=new GUIStyle(GUI.skin.box){normal={background=Solid(new Color(.1f,.34f,.16f,.95f)),textColor=Color.white},fontSize=14,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            ghostBadStyle=new GUIStyle(ghostOkStyle){normal={background=Solid(new Color(.4f,.09f,.08f,.95f)),textColor=Color.white}};
            toastStyle=new GUIStyle(GUI.skin.box){normal={background=Solid(new Color(.3f,.09f,.08f,.95f)),textColor=Color.white},fontSize=14,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true,padding=new RectOffset(8,8,6,6)};
            infoToastStyle=new GUIStyle(toastStyle){normal={background=Solid(new Color(.13f,.2f,.22f,.95f)),textColor=Color.white}}; // AI-392: information and success are neutral; red is for refusals
            titleStyle=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold,normal={textColor=new Color(.94f,.74f,.42f)}};
            noticeStyle=new GUIStyle(GUI.skin.label){fontSize=14,alignment=TextAnchor.MiddleCenter,padding=new RectOffset(6,6,2,2),normal={textColor=new Color(.88f,.92f,.86f)},wordWrap=true};
            resourceStyle=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=false,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0),fontStyle=FontStyle.Bold,normal={textColor=new Color(.96f,.89f,.72f)},alignment=TextAnchor.MiddleLeft};
            statusStyle=new GUIStyle(GUI.skin.label){fontSize=14,clipping=TextClipping.Clip,wordWrap=false,fontStyle=FontStyle.Bold,normal={textColor=new Color(.95f,.86f,.68f)},alignment=TextAnchor.UpperLeft,padding=new RectOffset(0,0,0,0)};
            miniLabelStyle=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=false,padding=new RectOffset(0,0,0,0),fontStyle=FontStyle.Bold,normal={textColor=new Color(.94f,.78f,.48f)},alignment=TextAnchor.UpperCenter};
            brassTexture=Solid(new Color(.67f,.43f,.18f));boxFillTexture=Solid(new Color(.95f,.78f,.3f,.22f));insetTexture=Solid(new Color(.055f,.105f,.115f,.98f));
            goldIconTexture=Solid(new Color(.93f,.68f,.18f));woodIconTexture=Solid(new Color(.42f,.27f,.12f));stoneIconTexture=Solid(new Color(.58f,.63f,.60f));foodIconTexture=Solid(new Color(.35f,.57f,.72f));
            greenTexture=Solid(new Color(.25f,.68f,.32f));blackTexture=Solid(Color.black);humanDotTexture=Solid(new Color(.25f,.62f,.9f));orcDotTexture=Solid(new Color(.85f,.25f,.12f));
            hintStyle=new GUIStyle(statusStyle){wordWrap=true,alignment=TextAnchor.MiddleLeft,normal={textColor=new Color(.88f,.92f,.86f)}};
            bannerStyle=new GUIStyle(toastStyle){normal={background=Solid(new Color(.55f,.36f,.12f,.95f)),textColor=Color.white}};
            armTexture=Solid(new Color(1f,.93f,.62f));
        }
        // AI-075: the verdict next to the ghost, valid or the PlacementNotice, clamped to the land between the bars.
        void DrawGhostLabel(HudLayout h)
        {
            var sp=gameCamera.WorldToScreenPoint(new Vector3(placing.X,.4f,placing.Y));
            float inner=h.Width-h.InsetL-h.InsetR,tw=Mathf.Min(inner-16,340),th=44;
            float x=Mathf.Clamp(sp.x/h.Scale-tw*.5f,h.InsetL+8,h.Width-h.InsetR-8-tw);
            float y=Mathf.Clamp((Screen.height-sp.y)/h.Scale-th-56,h.Top.yMax+4,h.Stop.y-th-4); // AI-432: never over STOP BUILDING
            GUI.Box(new Rect(x,y,tw,th),GhostLabelText(),ghostReason.Length==0?ghostOkStyle:ghostBadStyle);
        }
        // AI-070: the live selection box, in HUD layout units (screen pixels are bottom-left, GUI is top-left).
        void DrawSelectBox(HudLayout h)
        {
            var g=touch.BoxDragging&&!placing.Active?touch.Gesture:mouseGesture.BoxDragging&&!placing.Active?mouseGesture:null;if(g==null)return; // AI-110: a drag over the ghost cancels, so it draws no box
            var px=h.ClipWorldBox(g.BoxRect,Screen.height);var r=new Rect(px.x/h.Scale,(Screen.height-px.yMax)/h.Scale,px.width/h.Scale,px.height/h.Scale);
            GUI.DrawTexture(r,boxFillTexture);
            GUI.DrawTexture(new Rect(r.x,r.y,r.width,2),brassTexture);GUI.DrawTexture(new Rect(r.x,r.yMax-2,r.width,2),brassTexture);
            GUI.DrawTexture(new Rect(r.x,r.y,2,r.height),brassTexture);GUI.DrawTexture(new Rect(r.xMax-2,r.y,2,r.height),brassTexture);
        }

        // AI-418: the moment the hold registers, a frame appears around the finger until it moves or lifts.
        void DrawHold(HudLayout h)
        {
            var g=touch?.Gesture;if(g==null||!g.Held)return;
            float side=72,cx=g.BoxStart.x/h.Scale,cy=(Screen.height-g.BoxStart.y)/h.Scale;var r=new Rect(cx-side*.5f,cy-side*.5f,side,side);
            GUI.DrawTexture(r,boxFillTexture);
            GUI.DrawTexture(new Rect(r.x,r.y,r.width,3),brassTexture);GUI.DrawTexture(new Rect(r.x,r.yMax-3,r.width,3),brassTexture);
            GUI.DrawTexture(new Rect(r.x,r.y,3,r.height),brassTexture);GUI.DrawTexture(new Rect(r.xMax-3,r.y,3,r.height),brassTexture);
            const float w=160,th=30;float x=Mathf.Clamp(cx-w*.5f,h.InsetL+8,h.Width-h.InsetR-8-w),y=Mathf.Max(r.y-th-36,h.Top.yMax+4); // above the thumb
            GUI.Box(new Rect(x,y,w,th),"DRAG TO SELECT",bannerStyle);
        }

        // AI-190: the bottom HUD tiers. Every tile is a generated 16x16 texture used as a 9-slice (1 px border, vertical gradient, top highlight, 2 px corner cut).
        GUIStyle stopBuildingStyle,p2Style,confirmStyle,chipStyle,idleNumStyle,idleCapStyle,cardTrayStyle;
        Texture2D barSlate, bronzeHighlight, bronzeFace, bronzeShadow, pieceFillTex, humanPortraitWell, orcPortraitWell;
        static Color Hex(int rgb,float a=1f)=>new Color(((rgb>>16)&255)/255f,((rgb>>8)&255)/255f,(rgb&255)/255f,a);
        static Texture2D Tile(int top,int bottom,int border,float lift=0f)
        {
            var t=new Texture2D(16,16,TextureFormat.RGBA32,false){filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                bool cut=(x<2&&y<2&&x+y<1)||(x>13&&y<2&&(15-x)+y<1)||(x<2&&y>13&&x+(15-y)<1)||(x>13&&y>13&&(15-x)+(15-y)<1);
                bool edge=x==0||y==0||x==15||y==15;
                var c=Color.Lerp(Hex(top),Hex(bottom),y/15f);if(lift>0)c=Color.Lerp(c,Color.white,lift);
                if(edge)c=Hex(border);else if(y==1||x==1)c=Color.Lerp(c,Hex(0x4A5E62),.55f);else if(y==14||x==14)c=Color.Lerp(c,Color.black,.28f); // AI-200: inner bevel, light top-left and dark bottom-right
                if(cut)c=new Color(0,0,0,0);
                t.SetPixel(x,15-y,c);
            }
            t.Apply();return t;
        }
        GUIStyle TierStyle(int top,int bottom,int border,int text,int size,float liftHover=.08f,int activeBorder=0xEFBD71)
        {
            var n=Tile(top,bottom,border);var h=Tile(top,bottom,border,liftHover);var a=Tile(top,bottom,activeBorder,.04f);
            var st=new GUIStyle(GUI.skin.button){fontSize=size,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,border=new RectOffset(4,4,4,4),padding=new RectOffset(2,2,0,0),richText=true};
            st.normal.background=n;st.focused.background=n;st.hover.background=h;st.active.background=a;st.onNormal.background=n;st.onHover.background=h;st.onActive.background=a;st.onFocused.background=n;
            var col=Hex(text);st.normal.textColor=col;st.focused.textColor=col;st.onNormal.textColor=col;st.onFocused.textColor=col;st.hover.textColor=Color.white;st.onHover.textColor=Color.white;st.active.textColor=Color.white;st.onActive.textColor=Color.white;
            return st;
        }
        void BuildButtonStyles()
        {
            buttonStyle=TierStyle(0x2A383C,0x1D282B,0xC69B68,0xFFF0CC,15); // AI-200: primary tier = gold trim, same gold as the panel rules
            p2Style=TierStyle(0x222F33,0x192326,0x7C6644,0xFFF0CC,14,.08f,0xC69B68); // AI-200: secondary tier = darker fill and dim trim, SAME label brightness as primary
            modeOnStyle=TierStyle(0xA06A32,0x7A4A1F,0xEFBD71,0xFFF0CC,14,.06f,0xFFF0CC);
            armedStyle=TierStyle(0xA06A32,0x7A4A1F,0xEFBD71,0xFFF0CC,14,.06f,0xFFF0CC);
            systemButtonStyle=TierStyle(0x182326,0x182326,0x3B3326,0x8A8470,14,.04f,0x886E4D);
            stopButtonStyle=TierStyle(0x241F21,0x241F21,0x7A4036,0xFFF0CC,14,.05f,0xD9705F);
            confirmStyle=TierStyle(0x7A2E27,0x5A211C,0xD9705F,0xFFF0CC,14,.08f,0xFFF0CC);
            stopBuildingStyle=TierStyle(0x2D6A5A,0x1F4B40,0x7FD1B5,0xF2FFF8,14,.06f,0xF2FFF8); // AI-370: teal, distinct from the brass orders and the red stops
            idleNumStyle=new GUIStyle(GUI.skin.label){fontSize=24,fontStyle=FontStyle.Bold,alignment=TextAnchor.LowerCenter,clipping=TextClipping.Clip,normal={textColor=Hex(0xEFBD71)},padding=new RectOffset(0,0,0,0)};
            idleCapStyle=new GUIStyle(GUI.skin.label){fontSize=14,fontStyle=FontStyle.Bold,alignment=TextAnchor.UpperCenter,clipping=TextClipping.Clip,normal={textColor=Hex(0xD4C7AF)},padding=new RectOffset(0,0,0,0)};
            barSlate = new Texture2D(1, 16, TextureFormat.RGBA32, false)
            {
                name = "HUD slate wash", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < barSlate.height; y++)
                barSlate.SetPixel(0, y, Color.Lerp(Hex(0x152125, .98f), Hex(0x25383B, .98f), y / 15f));
            barSlate.Apply(false, true);
            bronzeHighlight = Solid(Hex(0xD4A56B));
            bronzeFace = Solid(Hex(0xA57245));
            bronzeShadow = Solid(Hex(0x4C392D));
            pieceFillTex = Tile(0x2B4144, 0x182629, 0xB18453);
            cardTrayStyle = new GUIStyle { border = new RectOffset(4, 4, 4, 4) };
            cardTrayStyle.normal.background = Tile(0x253638, 0x101E21, 0x705038);
            humanPortraitWell = PortraitWell(0x567D9D);
            orcPortraitWell = PortraitWell(0x9E5546);
        }

        // AI-265: a two-tone bronze lip and inner shadow share the same profile at both battlefield edges.
        void DrawHudFrame(Rect r, bool top)
        {
            GUI.DrawTexture(r, barSlate);
            float y = top ? r.yMax - 3 : r.y;
            GUI.DrawTexture(new Rect(r.x, y + (top ? 2 : 0), r.width, 1), bronzeHighlight);
            GUI.DrawTexture(new Rect(r.x, y + 1, r.width, 1), bronzeFace);
            GUI.DrawTexture(new Rect(r.x, y + (top ? 0 : 2), r.width, 1), bronzeShadow);
        }
        void DrawPiece(Rect r){GUI.Box(r,GUIContent.none,pieceBox());}
        GUIStyle pieceStyle;GUIStyle pieceBox(){if(pieceStyle==null){pieceStyle=new GUIStyle(){border=new RectOffset(4,4,4,4)};pieceStyle.normal.background=pieceFillTex;}return pieceStyle;}
        // AI-190: title case at draw time only (the Label and the AI087_CARD log stay upper case). Two words that fit on one line are joined.
        static string Title(string s){var sb=new System.Text.StringBuilder(s.Length);bool start=true;foreach(var ch in s){sb.Append(start?char.ToUpperInvariant(ch):char.ToLowerInvariant(ch));start=ch==' '||ch=='\n'||ch=='(';}return sb.ToString();}
        string CardText(string id,string label,Rect r,GUIStyle style)
        {
            if(FirstMatchCommandCard.IsTrainId(id))
            {
                var kind=FirstMatchCommandCard.TrainKind(id);int g=FirstMatchTroops.GoldCost(kind),w=FirstMatchTroops.UnitWood(kind);
                string name=FirstMatchUnitNames.Fit(FirstMatchUnitNames.ButtonName(kind),r.width,style,FirstMatchHud.FontUnits(Hud().CssScale),out trainFit); // AI-125
                if(FirstMatchRaces.IsHero(kind))
                {
                    string why=HeroTrainingBlock(kind) switch
                    {
                        FirstMatchTroops.TrainHeroLimit => "One hero\nat a time",
                        FirstMatchTroops.TrainTier => "Needs Hall 3",
                        FirstMatchTroops.TrainGold => "Need "+(g-state.bank[0])+"g",
                        FirstMatchTroops.TrainWood => "Need "+(w-state.bank[1])+"w",
                        FirstMatchTroops.TrainPopulation => "Population full",
                        FirstMatchTroops.TrainQueueFull => "Queue full",
                        _ => ""
                    };
                    if(why.Length>0)return name+"\n<color=#FFA78C>"+why+"</color>";
                    if(FirstMatchHeroes.Fallen(state,FirstMatchRaces.PlayerTeam,kind))name+="\nBuy back";
                }
                string cost=g+"g"+(w>0?" "+w+"w":"");bool short1=MatchView.Bank(0,0)<g||MatchView.Bank(0,1)<w;
                return name+"\n"+(short1?"<color=#FFA78C>"+cost+"</color>":"<color=#D4C7AF>"+cost+"</color>");
            }
            var t=Title(label);
            if(t.Contains("\n")&&!t.Contains("<")){var one=t.Replace("\n"," ");if(style.CalcSize(new GUIContent(one)).x<=r.width-8-(NarrowStop(id)?StopIconColumn:0))return one;}
            return t;
        }
        string HeroTrainingBlock(string kind)
        {
            const int team = FirstMatchRaces.PlayerTeam;
            string reason = FirstMatchTroops.TrainingBlock(state, team, card.Producer, kind);
            if (reason == FirstMatchTroops.TrainTier || reason == FirstMatchTroops.TrainQueueFull) return reason;
            return HeroTaken() ? FirstMatchTroops.TrainHeroLimit : reason;
        }

        // The online shadow takes training queues from the view.
        bool HeroTaken()
        {
            int team = FirstMatchRaces.PlayerTeam;
            if (session == null) return FirstMatchTroops.HasHero(state, team);
            if (FirstMatchHeroes.LivingHero(state, team) != null) return true;
            foreach (var hall in state.units)
                if (hall.team == team && hall.hp > 0 && FirstMatchSimulation.IsHeadquarters(hall))
                    foreach (var kind in QueueOf(hall, out _))
                        if (FirstMatchRaces.IsHero(kind)) return true;
            return false;
        }
        // AI-125: the lines of a button drawn closer together than the font's own spacing, so all three stay inside the 48 dp button.
        GUIStyle stackStyle;
        void DrawStacked(Rect r,string text,GUIStyle style)
        {
            if(stackStyle==null)stackStyle=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,richText=true,wordWrap=false,clipping=TextClipping.Overflow,padding=new RectOffset()};
            stackStyle.font=style.font;stackStyle.fontStyle=style.fontStyle;stackStyle.fontSize=style.fontSize;stackStyle.normal.textColor=style.normal.textColor;
            var lines=text.Split('\n');
            for(int i=0;i<lines.Length;i++)GUI.Label(FirstMatchUnitNames.Line(r,i,lines.Length,style.fontSize),lines[i],stackStyle);
        }
        void DrawFrame(Rect rect)
        {GUI.DrawTexture(rect,brassTexture);GUI.DrawTexture(new Rect(rect.x+3,rect.y+3,rect.width-6,rect.height-6),insetTexture);}
        void DrawResource(Rect rect,Texture2D icon,string label,int value,int limit=-1,string key=null)
        {
            var title = new GUIContent(label);
            var amount = new GUIContent(limit < 0 ? value.ToString() : value + "/" + limit);
            float titleWidth = resourceStyle.CalcSize(title).x;
            float amountWidth = resourceStyle.CalcSize(amount).x;
            float lineHeight = Mathf.Max(17f, resourceStyle.fontSize * 1.15f);
            float iconSize = resourceStyle.fontSize;
            float iconColumn = iconSize + 3;
            var painted = Painted ? FirstMatchHudIcons.Get(key) : null; // AI-463: the painted icon is as large as the tile leaves room for, the square's size at least
            if (FirstMatchComfort.LargeText && painted != null) // AI-473: the word has the whole tile, the icon stands before the number
            {
                GUI.Label(new Rect(rect.x, rect.y, rect.width, lineHeight), title, resourceStyle);
                var numberAt = new Rect(rect.x, rect.y + lineHeight, rect.width, lineHeight);
                if (amountWidth + iconSize + 2 <= rect.width)
                {
                    var tint = GUI.color;
                    if (key == FirstMatchHudIcons.Pop) GUI.color = PopSwatch();
                    GUI.DrawTexture(new Rect(rect.x, numberAt.y + (lineHeight - iconSize) * .5f, iconSize, iconSize), painted);
                    GUI.color = tint; numberAt.xMin += iconSize + 2;
                }
                GUI.Label(numberAt, amount, resourceStyle);
                return;
            }
            // AI-524: where the longest word does not fit beside its icon (360 and 320 wide), all four tiles drop the words and look alike
            if (painted != null && resourceStyle.CalcSize(new GUIContent(Cased("STONE"))).x + iconSize + 4 > rect.width)
            {
                iconSize += 3;
                var tinted = GUI.color;
                if (key == FirstMatchHudIcons.Pop) GUI.color = PopSwatch();
                GUI.DrawTexture(new Rect(rect.x, rect.y + lineHeight - iconSize * .5f, iconSize, iconSize), painted);
                GUI.color = tinted;
                var beside = new Rect(rect.x + iconSize + 2, rect.y + lineHeight * .5f, rect.width - iconSize - 2, lineHeight);
                if (limit >= 0 && amountWidth > beside.width + .5f)
                {
                    GUI.Label(new Rect(beside.x, rect.y, beside.width, lineHeight), value + "/", resourceStyle);
                    GUI.Label(new Rect(beside.x, rect.y + lineHeight, beside.width, lineHeight), limit.ToString(), resourceStyle);
                }
                else GUI.Label(beside, amount, resourceStyle);
                return;
            }
            if (painted != null) { iconSize = Mathf.Clamp(rect.width - Mathf.Max(titleWidth, amountWidth) - 1f, iconSize, 26f); iconColumn = iconSize + 1; }
            if (Mathf.Max(titleWidth, amountWidth) <= rect.width - iconColumn)
            {
                float iconY = rect.y + lineHeight - iconSize * .5f;
                if (painted == null)
                {
                    GUI.DrawTexture(new Rect(rect.x, iconY, iconSize, iconSize), brassTexture);
                    GUI.DrawTexture(new Rect(rect.x + 2, iconY + 2, iconSize - 4, iconSize - 4), icon);
                }
                else
                {
                    var colour = GUI.color;
                    if (key == FirstMatchHudIcons.Pop) GUI.color = PopSwatch(); // AI-377b: population wears the seat colour
                    GUI.DrawTexture(new Rect(rect.x, iconY, iconSize, iconSize), painted);
                    GUI.color = colour;
                }
                rect.xMin += iconColumn;
            }
            else if (titleWidth > rect.width)
            {
                title.text = label.Substring(0, 3);
            }

            GUI.Label(new Rect(rect.x, rect.y, rect.width, lineHeight), title, resourceStyle);
            if (limit >= 0 && amountWidth > rect.width + .5f) // AI-511: the tile is often cut to the amount's exact width; rounding must not split it
            {
                GUI.Label(new Rect(rect.x, rect.y + lineHeight, rect.width, lineHeight), value + "/", resourceStyle);
                GUI.Label(new Rect(rect.x, rect.y + 2 * lineHeight, rect.width, lineHeight), limit.ToString(), resourceStyle);
            }
            else
            {
                GUI.Label(new Rect(rect.x, rect.y + lineHeight, rect.width, lineHeight), amount, resourceStyle);
            }
        }
        // AI-087 panel: kind and id, HP (CARRY for workers only), HP bar (AI-433: DESELECT is its own button, DrawDeselect). A group shows its combat
        // kinds on line 1 and the rest on line 2. An enemy selected for information shows its kind and HP.
        // AI-146: a one-line label that shrinks (down to MinFit pt) until it fits the rect; if it still does not, `shorter` is
        // tried the same way, so narrow phones (360 and 412 wide) show the kind and the HP instead of a clipped stub.
        const int MinFit=9;
        void FitLabel(Rect r,string text,GUIStyle style,string shorter=null)
        {
            int full=style.fontSize;var use=text;
            int size=FitSize(text,style,full,r.width);
            if(size<0&&shorter!=null&&shorter.Length>0){use=shorter;size=FitSize(shorter,style,full,r.width);}
            style.fontSize=size<0?MinFit:size;GUI.Label(r,use,style);style.fontSize=full;
        }
        // AI-200: the first wording that fits at the full (>= 14 px) size; if none does, the last one, clipped. No shrinking below the policy font.
        static string FirstWord(string t){int i=t.IndexOf(' ');return i>0?t.Substring(0,i):t;}
        static string LastWord(string t){int i=t.LastIndexOf(' ');return i>0?t.Substring(i+1):t;}
        static string Initial(string t){int i=t.IndexOf(' ');return i>0?t.Substring(0,1)+". "+t.Substring(i+1):t;}
        void FitFixed(Rect r,GUIStyle style,params string[] options)
        {
            string use=options[options.Length-1];
            foreach(var o in options){if(!string.IsNullOrEmpty(o)&&style.CalcSize(new GUIContent(o)).x<=r.width){use=o;break;}}
            GUI.Label(r,use,style);
        }
        static int FitSize(string text,GUIStyle style,int from,float width)
        {
            int keep=style.fontSize;var c=new GUIContent(text);
            for(int s=from;s>=MinFit;s--){style.fontSize=s;if(style.CalcSize(c).x<=width){style.fontSize=keep;return s;}}
            style.fontSize=keep;return -1;
        }

        void DrawSelection(HudLayout h)
        {
            var rect=h.Selection;DrawPiece(rect);var group=selectedGroup;
            var unit=enemySel>0?Find(enemySel):Find(selected)??(siteSel>0?state.buildings.Find(b=>b.id==siteSel):null);
            if(unit==null&&DrawDepositInfo(h))return; // AI-078
            if(unit==null){GUI.Label(h.SelEmpty,FirstMatchHud.EmptySelection(false,selectMode),statusStyle);return;}
            if(FirstMatchGroup.IsGroup(group)&&enemySel<=0)
            {
                string combat=FirstMatchSelection.Counts(state,group,FirstMatchGroup.InArmy),rest=FirstMatchSelection.Counts(state,group,v=>!FirstMatchGroup.InArmy(v));
                string w1=combat.Length>0?combat:rest;
                bool mixed=combat.Length>0&&rest.Length>0;
                string w2=mixed?rest:FirstMatchHudTidy.Learned("order")?"":FirstMatchGroup.Panel2(false);
                MatchUnit rep=null;var tally=new Dictionary<string,int>();foreach(var gid in group){var gu=Find(gid);if(gu==null)continue;tally[gu.kind]=tally.TryGetValue(gu.kind,out var c0)?c0+1:1;}
                foreach(var gid in group){var gu=Find(gid);if(gu==null)continue;if(rep==null||tally[gu.kind]>tally[rep.kind]||(tally[gu.kind]==tally[rep.kind]&&FirstMatchGroup.InArmy(gu)&&!FirstMatchGroup.InArmy(rep)))rep=gu;} // AI-198: ties prefer a combat kind over a Worker
                if(rep!=null&&tally.Count==1&&h.Portrait.width>0&&statusStyle.CalcSize(new GUIContent(w1)).x<=h.SelLine1.width&&statusStyle.CalcSize(new GUIContent(w2)).x<=h.SelLine2.width)
                {
                    DrawPortraitWell(h.Portrait, rep);
                    GUI.Label(h.SelLine1, w1, statusStyle);
                    GUI.Label(h.SelLine2, w2, statusStyle);
                    // AI-460: the count is already in line 1
                    return;
                }
                if(tally.Count>1){DrawArmyTiles(h,group);return;} // AI-443: two or more kinds are portraits, so none is cut off
                var groupRect=Rect.MinMaxRect(h.SelWide1.x,h.SelWide1.y,h.SelWide1.xMax,h.SelLine2.yMax+4);
                statusStyle.wordWrap=true;
                var composition=new GUIContent(w1+"\n"+w2);
                if(!mixed&&statusStyle.CalcHeight(composition,groupRect.width)>groupRect.height)composition.text=w1;
                if(statusStyle.CalcHeight(composition,groupRect.width)>groupRect.height)
                    composition.text=group.Count+" units";
                GUI.Label(groupRect,composition,statusStyle);
                statusStyle.wordWrap=false;
                return;
            }
            if (DrawRepairInfo(h, unit)) { DrawKeepLine(h, unit); return; } // AI-502: a damaged building keeps its line
            if (h.Portrait.width > 0) DrawPortraitWell(h.Portrait, unit);
            int max=FirstMatchRaces.Of(unit.kind).IsUnit?FirstMatchProgression.MaxHp(state,unit):MaxHp(unit); // AI-130j: Vitality raises the panel maximum
            var line1=PersonName(unit)??FirstMatchCommandCard.PanelLine1(unit); // AI-537
            FitFixed(h.SelLine1,statusStyle,line1,Initial(line1),LastWord(line1),FirstWord(line1)); // AI-213: "ELDER HALL" -> "E. HALL" -> "HALL", not just "ELDER" // AI-200: the panel never shrinks below 14, it picks a shorter wording
            string hp=FirstMatchCommandCard.PanelHealth(unit,max);
            FitFixed(h.SelLine2,statusStyle,hp,hp.Replace(" / ","/"),Mathf.Max(0,unit.hp)+"/"+max);
            string hall=unit.team==0&&FirstMatchSimulation.IsHeadquarters(unit)?FirstMatchSheet.HallStatus(state):"";
            string builder=FirstMatchPlacement.BuilderLine(state,unit);
            string cargo=FirstMatchCommandCard.WorkerCargo(unit);
            if(cargo.Length==0)cargo=FirstMatchCommandCard.CargoLine(state,unit);
            string stats=FirstMatchCommandCard.StatsLine(state,unit);
            string hero=FirstMatchCommandCard.HeroLine(state,unit);
            string primary=hall.Length>0?hall:builder.Length>0&&builder!="IDLE"?builder:cargo.Length>0?cargo:builder.Length>0?builder:stats;
            string secondary=cargo.Length>0&&primary!=cargo?cargo:hero.Length>0?hero:primary==cargo?stats:"";
            string full=primary.Length>0&&secondary.Length>0?primary+"  "+secondary:primary+secondary;
            if(full.Length>0)
            {
                string compact=hall.Length>0&&hall.Contains(", ")?hall.Substring(hall.IndexOf(", ",StringComparison.Ordinal)+2):primary.Replace("DMG ","D").Replace("ARM ","A").Replace(" - "," ").Replace("Fires at nearby enemies","Shoots enemies"); // AI-488: whole in large text
                FitFixed(h.SelLine3,statusStyle,full,primary,compact,secondary.Length>0?secondary:compact);
            }
            if(unit.team==FirstMatchRaces.PlayerTeam&&full==stats)DrawUnitLine(h,unit); // AI-483: the right column's second row is free
            DrawKeepLine(h,unit); // AI-502: buildings only
            var health=h.SelBar;GUI.DrawTexture(health,blackTexture);health.width*=Mathf.Clamp01(unit.hp/(float)Mathf.Max(1,max));GUI.DrawTexture(health,HpTex(unit.hp/(float)Mathf.Max(1,max)));
        }
        Texture2D hpAmber,hpRed;
        Texture2D HpTex(float f){if(hpAmber==null){hpAmber=Solid(Hex(0xE0B040));hpRed=Solid(Hex(0xD9705F));}return f>.5f?greenTexture:f>.25f?hpAmber:hpRed;}
        // AI-209: while an alert lives (5 s) the top line is a tap target that jumps to it; afterwards LAST ATTACK stays at the right of the line.
        bool DrawAttackAlert(HudLayout h)
        {
            var n=h.Notice;var off=OffScreenAlert();lowChip=default;attackWords=default;
            // AI-405: one alert at a time. The arrow with its words is it; the top line stands in only where the arrow cannot be drawn (a sheet, a pause or the large map).
            if(off.HasValue)
            {
                var attackText=AttackHeaderText(h,off.Value);
                if(attackText.Length>0&&BottomLine(h).Length==0)
                {
                    n=attackWords=MessageRectFor(h,attackText,toastStyle); // AI-460: the words stand over the land, so their place is HUD
                    if(Btn(n,attackText,toastStyle))JumpToAttack(off.Value.X,off.Value.Y);
                    return true;
                }
            }
            else if(ShowLastAttack(h)) // AI-392: inside the header, not greyed, only while the spot is off screen
            {
                var text=HeaderText(h);
                // AI-427/460: the chip stands just under the top bar; the words have the message place.
                if(!menuOpen&&sheet==SheetKind.None&&!overviewOpen)
                {
                    var chip=LowAttackChip(h,false,OnlineMatch);lowChip=chip;
                    GUI.Box(chip,FirstMatchAttackAlert.JumpLabel,p2Style);
                    if(GUI.Button(chip,GUIContent.none,GUIStyle.none))JumpToAttack(attackAlert.LastX,attackAlert.LastY);
                }
                DrawMessage(h,text);
                return false;
            }
            DrawMessage(h,HeaderText(h));
            return false;
        }

        // AI-460: the one place for messages. A sheet, the menu and the large map say their own; an answer (BottomLine) takes the place first.
        void DrawMessage(HudLayout h,string line)
        {
            // AI-107e: in practice the lesson line keeps this place; "Peasant selected" and the like are not shown.
            if(IsPractice||line.Length==0||menuOpen||sheet!=SheetKind.None||overviewOpen||BottomLine(h).Length>0||HoldHintVisible)return;
            h.Notice=MessageRectFor(h,HeaderText(h),noticeStyle); // AI-475
            DrawPiece(h.Notice);
            GUI.Label(h.Notice,HeaderText(h),noticeStyle);
        }

        // AI-475: the words are always in the message place; at the land's edge only the arrow stands.
        string AttackHeaderText(HudLayout h, FirstMatchAttackAlert.Entry attack) => FirstMatchAttackAlert.Text(attack.Kind);
        // AI-405: one message is on screen once: the label at the ghost comes first, then the toast, then the top line.
        string GhostLabelText()=>placing.Active&&placing.Set&&!FirstMatchWalls.IsWall(placing.Kind)&&(ghostReason.Length>0||!FirstMatchHudTidy.Learned("place"))?Say(FirstMatchPlacement.GhostNotice(state,placing.Kind,ghostReason).Replace("Lift to",desktopInput?"Click to":"Lift to")):"";
        bool ToastShown(HudLayout h)=>toast.Active(Time.unscaledTime)&&!ToastCoversGhost(h)&&Say(toast.Text)!=GhostLabelText(); // AI-370: while placing, a toast that would sit on the ghost is not drawn (the ghost label says why)
        string BottomLine(HudLayout h)=>toast.Active(Time.unscaledTime)?(ToastShown(h)?toast.Text:""):armed.Length>0&&!FirstMatchHudTidy.Learned("arm")?Say(FirstMatchSkills.Arm(armed)>0?FirstMatchSkills.Banner(FirstMatchSkills.Arm(armed)):FirstMatchCommandCard.ArmBanner(armed)):"";
        bool AttackOwnsHeader()=>OffScreenAlert() is { } a&&AttackHeaderText(Hud(),a).Length>0;
        // AI-451: a second tap buys only while the question is still on screen; the question stays as long as the tap counts.
        bool BuyConfirmed(string kind,int amount)
        {
            var ask=FirstMatchCommandCard.ConfirmText(kind,amount);
            if(!(toast.Active(Time.unscaledTime)&&toast.Text==ask))buyPending="";
            if(FirstMatchCommandCard.BuyTap(kind,amount,Time.unscaledTime,ref buyPending,ref buyUntil)){if(toast.Text==ask)toast.Clear();return true;}
            ShowNotice(ask,buyUntil);toast.Ask(ask,buyUntil);return false;
        }
        string HeaderText(HudLayout h)
        {
            var text=Say(NoticeAt(Time.unscaledTime));
            return Repeats(text,GhostLabelText(),ToastShown(h)?Say(toast.Text):"")?"":text;
        }

        // Ordinary feedback has a deadline. Instructions follow the current mode.
        string NoticeAt(float now)
        {
            if(menuOpen&&now<newUntil)return NewMatchPrompt;
            if(now<noticeUntil)return notice;
            if(saveRecoveryRequired)return "Saved match needs recovery. Tap NEW to preserve the saved data and restart.";
            if(state!=null&&state.outcome.Length>0)return FirstMatchHud.LoadedNotice(state.outcome);
            if(menuHeld)return MenuPausedNotice;
            if(paused)return FirstMatchCommandCard.PausedHint;
            if(placing.Active)
            {
                if(PlacingWall&&GhostShown&&desktopInput)
                    return wallCount+(wallDragPreview.HasValue?". Release to build it.":". Click to build it.");
                if(placing.Set&&!PlacingWall)return GhostLabelText();
                return FirstMatchHudTidy.Learned("place")?"":FirstMatchPlacement.StartNotice(placing.Kind,desktopInput);
            }
            if(armed.Length>0)return FirstMatchHudTidy.Learned("arm")?"":FirstMatchCommandCard.ArmNotice(armed);
            if(sheet==SheetKind.Build&&buildInfoKind.Length==0)return FirstMatchSheet.InfoHint;
            if(confirm=="dismiss"||confirm=="demolish")
                return "Tap CONFIRM "+(confirm=="dismiss"?FirstMatchCommandCard.Dismiss:FirstMatchCommandCard.Demolish)+", or CANCEL. Nothing changes until you confirm.";
            return selectMode?FirstMatchSelection.SelectOnNotice:"";
        }
        public static bool Repeats(string line,string label,string shownToast)=>!string.IsNullOrEmpty(line)&&(line==label||line==shownToast);
        void JumpToAttack(int x,int y)
        {
            CloseSheet();overviewOpen=false; // AI-441: the spot must be in sight
            gameCamera.transform.position=new Vector3(x,gameCamera.transform.position.y,y-CameraGroundForward);
            presentation?.ShowMarker(x,y,MarkerKind.Select);
            Debug.Log("AI209_JUMP x="+x+" y="+y+" tick="+state.tick);
        }
        void DrawMinimap(HudLayout h)
        {
            if(!overviewOpen)return; // AI-443: the bottom bar has no minimap; this is the large MAP view
            var rect=AwarenessOverviewRect(h);DrawPiece(rect);var map=MiniInner(rect);var picture=MiniTexture();miniView=LargeWindow(h); // AI-475: my land, or the whole map
            GUI.DrawTextureWithTexCoords(map,picture,new Rect(miniView.x/W,miniView.y/H,miniView.width/W,miniView.height/H));
            DrawMiniLandmarks(map);foreach(var b in state.buildings)DrawMiniActor(map,b);
            foreach(var u in state.units)DrawMiniActor(map,u); // AI-439: the army on top of the buildings
            DrawMiniAlerts(map); // AI-209/405: a pulsing red mark at each live attack off screen
            DrawMinimapCamera(map,h);
            DrawMiniPing(map);
            if(MapMouse(rect,map))return; // AI-417: an armed order takes the tap
            if(Event.current.type==EventType.MouseDown&&Event.current.button==FirstMatchPointer.Left&&rect.Contains(Event.current.mousePosition)) miniMouseDrag=true;
            if(miniMouseDrag&&(Event.current.type==EventType.MouseDown||Event.current.type==EventType.MouseDrag))
            {
                MiniPan(map,Event.current.mousePosition);
                Event.current.Use();
            }
            if(Event.current.type==EventType.MouseUp)miniMouseDrag=false;
        }
        // AI-144: a map minimap keeps the map's aspect inside the HUD rect and shows the terrain (water, road, forest, rock) from the map data.
        Rect MiniRect(Rect r)
        {
            float aspect=W/(float)H,w=r.width,hh=w/aspect;if(hh>r.height){hh=r.height;w=hh*aspect;}
            return new Rect(r.x+(r.width-w)*.5f,r.y+(r.height-hh)*.5f,w,hh);
        }
        // AI-431: one picture of terrain and the seat's own fog, repainted only when the fog changes.
        Texture2D MiniTexture()
        {
            int w=W,height=H;var t=FirstMatchTerrain.Of(state);string id=t==null?"first-land":t.Map.Id;
            bool fresh=miniTexture==null||miniMap!=id;
            if(fresh)
            {
                if(miniTexture!=null)Destroy(miniTexture);
                miniTexture=new Texture2D(w,height,TextureFormat.RGBA32,false){name="minimap "+id,filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
                miniLand=FirstMatchMiniMap.Terrain(state,w,height);miniPixels=new Color32[w*height];miniSeen=new int[w*height];miniMap=id;
            }
            var fog=state.humanVisibility;bool known=fog!=null&&fog.Length==miniSeen.Length;
            if(!fresh&&ReferenceEquals(miniState,state)&&miniTick==state.tick)return miniTexture;
            bool same=!fresh&&ReferenceEquals(miniState,state);
            miniState=state;miniTick=state.tick;
            int seenCells=0;for(int i=0;i<miniSeen.Length;i++){int v=known?fog[i]:0;if(v>0)seenCells++;if(miniSeen[i]!=v){miniSeen[i]=v;same=false;}}miniKnownCells=seenCells;
            if(same)return miniTexture;
            FirstMatchMiniMap.Compose(miniLand,miniSeen,w,miniPixels);miniTexture.SetPixels32(miniPixels);miniTexture.Apply(false,false);return miniTexture;
        }
        Color32[] miniLand,miniPixels;int[] miniSeen;MatchState miniState;int miniTick,miniKnownCells;
        Texture2D miniEdge;
        readonly Texture2D[] seatDots=new Texture2D[FirstMatchSeatColour.Slots];
        Color PopSwatch()=>Color.Lerp(FirstMatchAtlasArt.SeatColour(FirstMatchSeatColour.Of(FirstMatchRaces.PlayerTeam)),Color.white,.35f);
        Texture2D PopSwatchTexture(){FirstMatchSeatColour.Observe(state);return SeatDot(FirstMatchSeatColour.Of(FirstMatchRaces.PlayerTeam));} // AI-377b
        Texture2D SeatDot(int c){var t=seatDots[c];if(t==null){var k=FirstMatchAtlasArt.SeatColour(c);t=seatDots[c]=Solid(Color.Lerp(k,Color.white,.15f));}return t;}
        void DrawMiniActor(Rect map,MatchUnit unit)
        {
            if(unit.hp<=0||(unit.team!=0&&!AwarenessVisible(unit)))return;
            float size=MiniSize(unit.kind);
            var at=FirstMatchMiniMap.ToMap(map,miniView,unit.x,unit.y);if(!MiniOn(map,at))return;var dot=new Rect(at.x-size*.5f,at.y-size*.5f,size,size);
            miniEdge??=Solid(new Color(.05f,.04f,.03f,1f));
            bool light=unit.team!=0&&FirstMatchComfort.ClearColours; // AI-473: a dark enemy mark has a white edge, a light own one a dark edge
            var edge=new Rect(dot.x-1,dot.y-1,dot.width+2,dot.height+2);var fill=SeatDot(FirstMatchSeatColour.Of(unit.team)); // AI-319: the dot wears the seat colour (race default, a mirror seat takes the next one)
            if(FirstMatchRaces.Of(unit.kind).IsUnit){miniDot??=DotTexture();var tint=GUI.color;GUI.color=light?Color.white:new Color(.05f,.04f,.03f,1f);GUI.DrawTexture(edge,miniDot);GUI.color=SeatColour(FirstMatchSeatColour.Of(unit.team));GUI.DrawTexture(dot,miniDot);GUI.color=tint;return;} // AI-439: units are round, buildings square
            GUI.DrawTexture(edge,light?Texture2D.whiteTexture:miniEdge); // AI-330: a dark edge keeps a Marigold dot apart from the gold tiles
            GUI.DrawTexture(dot,fill);
        }
        static Color SeatColour(int c)=>Color.Lerp(FirstMatchAtlasArt.SeatColour(c),Color.white,.15f);
        Texture2D miniDot,miniDiamondGold,miniDiamondStone;
        static Texture2D DotTexture()=>FirstMatchCombatHud.MakeTexture(FirstMatchCombatHud.Raster(16,(dx,dy)=>new Color32(255,255,255,(byte)(dx*dx+dy*dy<=.25f?255:0))),16);
        static Texture2D DiamondTexture(Color32 face)=>FirstMatchCombatHud.MakeTexture(FirstMatchCombatHud.Raster(16,(dx,dy)=>{float d=Mathf.Abs(dx)+Mathf.Abs(dy);return d>.5f?new Color32(30,24,14,0):d>.36f?new Color32(30,24,14,255):face;}),16);
        // AI-093 step 4: minimap marker size by role (a Boar Farm and the Hunting Grounds are buildings too).
        public static float MiniSize(string kind){var r=FirstMatchRaces.Of(kind);return r.Role==Role.Headquarters?7:r.IsBuilding?6:4;} // AI-439
        string OwnKind(Role role)=>FirstMatchRaces.Kind(FirstMatchRaces.RaceOf(state,FirstMatchRaces.PlayerTeam),role);
        // SELECT ARMY with no army: the Blade plural and the Barracks kind of the player race (Footmen / Barracks, Grunts / War Barracks).
        public static string NoArmyNotice(MatchState s){var race=FirstMatchRaces.RaceOf(s,FirstMatchRaces.PlayerTeam);return "No "+FirstMatchSelection.Plural(FirstMatchRaces.Kind(race,Role.Blade))+" yet. Train some at the "+FirstMatchRaces.Kind(race,Role.Barracks)+".";}
        static int MaxHp(MatchUnit unit)=>FirstMatchCommandCard.MaxHp(unit);
        static Texture2D Solid(Color color){var texture=new Texture2D(1,1);texture.SetPixel(0,0,color);texture.Apply();return texture;}
        int PopulationLimit(int team)=>FirstMatchSimulation.PopulationLimit(state,team);
        // AI-106: the drawn POP limit, cap and bank, logged when the match, the limit or the cap changes (played checks read it).
        MatchState hudLogState;int hudLogLimit=-1;
        void HudLog(int limit)
        {
            if(ReferenceEquals(hudLogState,state)&&hudLogLimit==limit)return;
            hudLogState=state;hudLogLimit=limit;
            Debug.Log("AI106_HUD tick="+state.tick+" pop="+(state.used[0]+state.reserved[0])+"/"+limit+" cap="+FirstMatchSettings.Cap(state)+" bank="+state.bank[0]+","+state.bank[1]+","+state.bank[2]);
        }
        void Pan(Vector2 pixelDelta){var right=gameCamera.transform.right;var forward=gameCamera.transform.up;Vector3 move=(right*pixelDelta.x+forward*pixelDelta.y)*(gameCamera.orthographicSize/Screen.height);move.y=0;gameCamera.transform.position+=move;}
    }
}

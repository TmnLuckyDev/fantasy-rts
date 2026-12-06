using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    public sealed class FirstMatchRuntime : MonoBehaviour
    {
        const int W=36, H=26;
        const float Step=0.05f;
        const float CameraGroundForward=11.3f;
        static string SavePath => Path.Combine(Application.persistentDataPath,"first-match.json");
        MatchState state;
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
        readonly FirstMatchGesture touchGesture=new FirstMatchGesture(FirstMatchGesture.TouchSlopPixels), mouseGesture=new FirstMatchGesture(FirstMatchGesture.MouseSlopPixels);
        // AI-127 PC mouse (FirstMatchPointer): right button orders on a clean release, middle button pans. Never saved.
        readonly FirstMatchGesture mouseOrderGesture=new FirstMatchGesture(FirstMatchGesture.MouseSlopPixels), mousePanGesture=new FirstMatchGesture(FirstMatchGesture.MouseSlopPixels);
        int touchPrimary=-1, orderSeq, rejectSeq, lastIdle;
        bool selectMode, mouseAppend, desktopInput; // AI-070, AI-127: presentation-only, never saved
        readonly FirstMatchPlacement placing=new FirstMatchPlacement(); // AI-075: presentation-only, never saved
        int siteSel=-1; string ghostReason="", ghostKey=""; Vector2 lastHover;
        // AI-087 command card. `armed`: the one-shot command the next world tap targets ("move", "attack", "advance", "repair"
        // or ""). `buildOpen`: the worker BUILD sub-card. `cardTab`: the mixed-group tab. `enemySel`: an enemy shown for
        // information only. `menuOpen`: the MENU sheet. All presentation-only, never saved. See FirstMatchCommandCard.
        string armed="",cardTab="",selKey="",cardLog="";bool buildOpen,menuOpen;int enemySel=-1;float newUntil=-1f;CommandCard card;CardContext cardCtx=new CardContext();
        string notice = "Select a unit. Drag open land to pan.";
        readonly HudToast toast=new HudToast();
        Camera gameCamera;
        AshAndIronPresentation presentation;FirstMatchFlow flow; // AI-092 hook 1
        GUIStyle hintStyle, armedStyle, bannerStyle, ghostOkStyle, ghostBadStyle, modeOnStyle, systemButtonStyle, stopButtonStyle, toastStyle, panelStyle, buttonStyle, titleStyle, noticeStyle, resourceStyle, statusStyle, miniLabelStyle;
        Texture2D boxFillTexture, brassTexture, insetTexture, goldIconTexture, woodIconTexture, stoneIconTexture, foodIconTexture, greenTexture, blackTexture, humanDotTexture, orcDotTexture, armTexture;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void StartMatchRuntime()
        {
            if (FindAnyObjectByType<FirstMatchRuntime>() != null) return;
            new GameObject("Ash & Iron First Match").AddComponent<FirstMatchRuntime>();
        }

        void Start()
        {
            Application.targetFrameRate=30;
            Screen.orientation=ScreenOrientation.Portrait;
            desktopInput=!Application.isMobilePlatform&&Input.mousePresent&&!Input.touchSupported;
            telemetry=MeasurementTelemetry.TryCreate(Application.persistentDataPath,out density);
            telemetry?.Marker("LAUNCH");
            telemetry?.Header(density?1:0);
            telemetry?.Marker("LOAD_START");
            BuildWorld();
            if(density)StartDensityFixture();
            else if(FirstMatchFlow.Enabled)flow=new FirstMatchFlow(new PlayerPrefsSetupStore(),new FileSaveProbe(SavePath),NewMatch,()=>{if(LoadSave()){paused=saveRecoveryRequired;accumulator=0;notice=saveRecoveryRequired||state.outcome.Length>0?FirstMatchHud.LoadedNotice(state.outcome):"Match resumed.";}else{NewStateWithoutSaving();paused=true;saveRecoveryRequired=true;notice="Saved match unavailable or invalid. Tap NEW to preserve any saved data and restart.";}},()=>state); // AI-092 hook 2
            else if (MatchSaveStore.HasAny(SavePath))
            {
                if(LoadSave()){paused=true;notice=FirstMatchHud.LoadedNotice(state.outcome);}
                else {NewStateWithoutSaving();paused=true;saveRecoveryRequired=true;notice="Saved match unavailable or invalid. Tap NEW to preserve any saved data and restart.";}
            }
            else NewMatch();
            telemetry?.Marker("LOAD_END");
            telemetry?.Marker("MATCH_READY");
        }

        // AI-025: developer-only D20 dense passage entry. Never saves, never reads the player save.
        void StartDensityFixture()
        {
            NewStateWithoutSaving();
            FirstMatchDensityFixture.Populate(state);
            state.humanVisibility=FirstMatchVisibility.Ensure(state.humanVisibility);
            FirstMatchVisibility.Recompute(state.humanVisibility,0,state.units,state.buildings);
            gameCamera.transform.position=new Vector3(FirstMatchDensityFixture.CameraTargetX,28,FirstMatchDensityFixture.CameraTargetZ-CameraGroundForward);
            paused=false;notice="D20 dense passage fixture.";
        }

        // AI-025: Web SendMessage target ("start", "end", "cycle").
        public void MeasureCommand(string command){telemetry?.Command(command);}
        void OnApplicationQuit(){telemetry?.Flush();}

        void BuildWorld()
        {
            gameCamera=Camera.main;
            if(gameCamera==null){var c=new GameObject("Portrait Camera"); gameCamera=c.AddComponent<Camera>(); c.tag="MainCamera";}
            gameCamera.orthographic=true; gameCamera.orthographicSize=12.8f; gameCamera.transform.position=new Vector3(5,28,2.1f); gameCamera.transform.rotation=Quaternion.Euler(68,0,0); gameCamera.backgroundColor=new Color(.13f,.16f,.15f);
            var light=FindAnyObjectByType<Light>(); if(light==null){var l=new GameObject("Painted key light").AddComponent<Light>();l.type=LightType.Directional;l.intensity=1.35f;l.transform.rotation=Quaternion.Euler(48,-32,0);}
            presentation=new AshAndIronPresentation(gameCamera,materials);
            presentation.BuildWorld();
        }

        void NewMatch()
        {
            if(density){telemetry?.Marker("LOAD_START");StartDensityFixture();telemetry?.Marker("LOAD_END");return;}
            if(saveRecoveryRequired&&!PreserveRecoveryFiles())return;
            telemetry?.Marker("LOAD_START");
            NewStateWithoutSaving();paused=false;Save();
            telemetry?.Marker("LOAD_END");
        }

        void NewStateWithoutSaving()
        {
            ResetPresentationViews();
            if(flow!=null&&!flow.Launching){flow.Show();return;}state=FirstMatchSetup.Start(flow!=null?flow.Choice:new AshAndIron.Game.Rules.MatchSetup(),out _); // AI-092 hook 5
            selected=-1;selectedGroup.Clear();lastIdle=0;selectMode=false;placing.Cancel();siteSel=-1;CancelMouseGestures();
            armed="";buildOpen=false;menuOpen=false;cardTab="";enemySel=-1;newUntil=-1f;
        }

        void Update()
        {
            telemetry?.Frame(state?.tick??0);
            if(flow!=null&&flow.Blocking){accumulator=0;CancelMouseGestures();return;} // AI-092 hook 3
            if(Input.touchCount>0)
            {
                desktopInput=false;CancelMouseGestures();
                bool extra=Input.touchCount>1;
                for(int i=0;i<Input.touchCount;i++)
                {
                    var touch=Input.GetTouch(i);
                    if(touch.phase==TouchPhase.Began&&!extra){touchPrimary=touch.fingerId;touchGesture.Down(touch.position.x,touch.position.y,Time.unscaledTime,IsHud(touch.position),selectMode);}
                    else if(extra||touch.phase==TouchPhase.Canceled)touchGesture.Invalidate();
                    if(touch.fingerId!=touchPrimary)continue;
                    if(touch.phase==TouchPhase.Moved){if(touchGesture.Move(touch.position.x,touch.position.y,out var px,out var py))Pan(new Vector2(px,py));}
                    else if(touch.phase==TouchPhase.Ended){if(touchGesture.UpBox(touch.position.x,touch.position.y,out var tbox))CommitBox(tbox,false);else if(touchGesture.Up(touch.position.x,touch.position.y,Time.unscaledTime))TryWorldTap(touch.position,touchGesture.Box);}
                    else if(touch.phase==TouchPhase.Canceled)touchGesture.Cancel();
                }
            }
            else
            {
                if(touchGesture.Active)touchGesture.Cancel();
                if(state!=null)UpdateMouse((Vector2)Input.mousePosition);
            }
            if(Input.touchCount==2)
            {
                touchGesture.Invalidate();
                var a=Input.GetTouch(0);var b=Input.GetTouch(1);
                float current=Vector2.Distance(a.position,b.position);
                float prior=Vector2.Distance(a.position-a.deltaPosition,b.position-b.deltaPosition);
                if(prior>1)gameCamera.orthographicSize=Mathf.Clamp(gameCamera.orthographicSize*prior/current,6f,19f);
            }
            if(state==null)return;
            if(Input.GetKeyDown(KeyCode.Escape))EscapeKey();
            if(Input.GetKeyDown(KeyCode.I))SelectIdleWorker();
            if(Input.GetKeyDown(KeyCode.A))CardKey(FirstMatchCommandCard.AttackMove); // AI-087: desktop A = ATTACK MOVE, S = STOP
            if(Input.GetKeyDown(KeyCode.S))CardKey(FirstMatchCommandCard.Stop);
            if(Input.touchCount==0)DesktopCamera();
            FirstMatchGroup.Prune(state,selectedGroup);
            if(FirstMatchGroup.IsGroup(selectedGroup)&&Find(selected)==null)selected=selectedGroup[0];
            if(siteSel>0&&state.buildings.Find(b=>b.id==siteSel&&b.hp>0)==null)siteSel=-1;
            if(enemySel>0){var e=Find(enemySel);if(e==null||e.hp<=0||e.team==0||FirstMatchVisibility.At(state.humanVisibility,e.x,e.y)!=2||FirstMatchSelection.Has(state,selectedGroup,selected)||siteSel>0)enemySel=-1;}
            var sk=FirstMatchCommandCard.SelectionKey(selected,selectedGroup,siteSel,enemySel);if(sk!=selKey){selKey=sk;Disarm();buildOpen=false;cardTab="";}
            if(placing.Active)PlacementUpkeep();
            if(!paused&&state.outcome.Length==0)
            {
                accumulator+=Mathf.Min(Time.deltaTime,.2f);
                while(accumulator>=Step&&!paused){accumulator-=Step;Tick();}
            }
            if(paused)accumulator=0;
            if(armed.Length>0&&(paused||state.outcome.Length>0))Disarm();
            RefreshCard();
            if(placing.Active)presentation?.ShowGhost(placing.Kind,placing.X,placing.Y,ghostReason.Length==0);else presentation?.HideGhost();
            RenderUnits();presentation?.UpdateTransient();
        }

        // AI-127 PC mouse (contract in FirstMatchPointer). One button gesture at a time: left selects (click) or box-selects
        // (drag; during placement a left drag pans), right orders on a clean release and a right drag does nothing, middle pans.
        void UpdateMouse(Vector2 point)
        {
            if(!mouseGesture.Active&&!mouseOrderGesture.Active&&!mousePanGesture.Active)
            {
                int button=Input.GetMouseButtonDown(FirstMatchPointer.Left)?FirstMatchPointer.Left:Input.GetMouseButtonDown(FirstMatchPointer.Right)?FirstMatchPointer.Right:Input.GetMouseButtonDown(FirstMatchPointer.Middle)?FirstMatchPointer.Middle:-1;
                if(button<0)return;
                bool onHud=IsHud(point);desktopInput=true;
                if(button==FirstMatchPointer.Left){mouseAppend=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);mouseGesture.Down(point.x,point.y,Time.unscaledTime,onHud,boxMode:!placing.Active);}
                else if(button==FirstMatchPointer.Right)mouseOrderGesture.Down(point.x,point.y,Time.unscaledTime,onHud);
                else mousePanGesture.Down(point.x,point.y,Time.unscaledTime,onHud);
            }
            if(mouseGesture.Active)
            {
                if(Input.GetMouseButton(FirstMatchPointer.Left)&&mouseGesture.Move(point.x,point.y,out var mx,out var my))Pan(new Vector2(mx,my));
                if(Input.GetMouseButtonUp(FirstMatchPointer.Left)){if(mouseGesture.UpBox(point.x,point.y,out var mbox))CommitBox(mbox,mouseAppend);else if(mouseGesture.Up(point.x,point.y,Time.unscaledTime))TryWorldTap(point,mouseAppend||selectMode,true);}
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

        void CancelMouseGestures(){mouseGesture.Cancel();mouseOrderGesture.Cancel();mousePanGesture.Cancel();}
        void OnApplicationFocus(bool focus){if(focus)return;touchGesture.Cancel();CancelMouseGestures();}

        // AI-127: arrow keys pan and the wheel zooms (same 6..19 range as the pinch) while the pointer is over the land.
        void DesktopCamera()
        {
            float kx=(Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.LeftArrow)?1:0),ky=(Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.DownArrow)?1:0);
            if(kx!=0||ky!=0)Pan(new Vector2(kx,ky)*Screen.height*.9f*Time.unscaledDeltaTime);
            float wheel=Input.mouseScrollDelta.y;
            if(wheel!=0&&!IsHud(Input.mousePosition))gameCamera.orthographicSize=Mathf.Clamp(gameCamera.orthographicSize*Mathf.Pow(.9f,wheel),6f,19f);
        }

        HudLayout hud;int hudW=-1,hudH=-1;Rect hudSafe;
        HudLayout Hud(){var safe=Screen.safeArea;if(hudW!=Screen.width||hudH!=Screen.height||hudSafe!=safe){hudW=Screen.width;hudH=Screen.height;hudSafe=safe;hud=FirstMatchHud.Compute(Screen.width,Screen.height,safe);}return hud;}
        // The sheet stays HUD for a moment after an item closes it: a fast tap reaches OnGUI before Update sees the press.
        bool IsHud(Vector2 p)=>Hud().IsHud(p.y,Screen.height)||((menuOpen||Time.unscaledTime-menuShut<MenuGrace)&&Hud().ToPixels(Hud().SheetRect).Contains(p));
        const float MenuGrace=.3f;float menuShut=-1f;
        public static bool GroundHit(Ray ray,out RaycastHit hit)=>Physics.Raycast(ray,out hit,100);
        // Screen point to ground cell; a miss outside the map shows the reject toast.
        bool WorldCell(Vector2 point,bool mouse,out int x,out int y)
        {
            x=y=0;var ray=gameCamera.ScreenPointToRay(point);
            if(!GroundHit(ray,out var hit)){var m=mouse?FirstMatchHud.DesktopMissNotice:FirstMatchHud.MissNotice;Reject(m,0,0,false);toast.Show(m,Time.unscaledTime);return false;}
            x=Mathf.RoundToInt(hit.point.x);y=Mathf.RoundToInt(hit.point.z);return true;
        }

        // The visible unit nearest the cell within 1.6 cells, by its rendered feet; enemies in fog are skipped.
        MatchUnit NearestAt(int x,int y,out float d)
        {
            MatchUnit nearest=null;d=1.6f;
            foreach(var u in state.units){if(u.team!=0&&FirstMatchVisibility.At(state.humanVisibility,u.x,u.y)!=2)continue;var feet=new Vector2(u.x,u.y);if(presentation!=null&&presentation.TryGetRenderedPosition(u.id,out var renderedFeet))feet=renderedFeet;float n=Vector2.Distance(feet,new Vector2(x,y));if(n<d){nearest=u;d=n;}}
            return nearest;
        }

        // A clean tap (touch) or left click (mouse). Touch keeps the AI-087 rules; the PC left click only selects (AI-127).
        void TryWorldTap(Vector2 point,bool append=false,bool mouse=false)
        {
            if(IsHud(point))return;
            if(menuOpen){menuOpen=false;newUntil=-1f;return;}
            if(!WorldCell(point,mouse,out int x,out int y))return;
            WorldTapAt(x,y,append,mouse);
        }

        void WorldTapAt(int x,int y,bool append,bool mouse)
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,x,y,true);return;}
            if(paused){Reject("Paused. Tap Resume to select or command.",x,y,true);return;}
            if(placing.Active){PlacementTap(x,y);return;}
            var nearest=NearestAt(x,y,out var d);
            if(armed.Length>0){ArmedTap(x,y,nearest);return;}
            if(!append&&TrySelectSite(x,y,nearest!=null?d:9f))return;
            if(mouse){LeftClick(x,y,nearest,append);return;}
            if(append){if(nearest!=null&&nearest.team==0)ToggleUnit(nearest);else Reject(FirstMatchSelection.SelectOnNotice,x,y,true);return;}
            if(nearest!=null){if(nearest.team==0&&FirstMatchGroup.IsGroup(selectedGroup))IssueGroupOrder("Move",x,y);else if(nearest.team==0)SelectUnit(nearest);else if(selected>0){Issue("Attack",nearest.x,nearest.y,nearest.id);}else SelectEnemy(nearest);}
            else switch(FirstMatchGroup.Route(selectedGroup,selected))
            {
                case GroundRoute.Group:IssueGroupOrder("Move",x,y);break;
                case GroundRoute.Single:Issue("Move",x,y,0);break;
                default:Reject("Select a unit first, then tap the ground.",x,y,true);break;
            }
        }

        // AI-127 left click: an own unit is selected (Shift or SELECT toggles it), a visible enemy is shown for information,
        // empty ground clears the selection as Phaser battle.ts click does. It never orders.
        void LeftClick(int x,int y,MatchUnit nearest,bool append)
        {
            if(nearest!=null&&nearest.team==0){if(append&&!FirstMatchSimulation.IsHeadquarters(nearest))ToggleUnit(nearest);else SelectUnit(nearest);return;}
            if(append)return;
            if(nearest!=null){SelectEnemy(nearest);return;}
            if(FirstMatchSelection.Has(state,selectedGroup,selected)||siteSel>0||enemySel>0)Deselect();
        }

        void SelectUnit(MatchUnit unit)
        {
            selected=unit.id;siteSel=-1;enemySel=-1;selectedGroup.Clear();notice=unit.kind+" #"+unit.id+" selected.";
            presentation?.ShowMarker(unit.x,unit.y,MarkerKind.Select);
            Debug.Log("AI023_SELECT unit="+unit.id+" kind="+unit.kind);
        }

        // AI-127 right click (release without a drag). The menu sheet and the placement ghost take it first, as a tap does.
        void TryMouseOrder(Vector2 point)
        {
            if(IsHud(point))return;
            if(menuOpen){menuOpen=false;newUntil=-1f;return;}
            if(placing.Active){CancelPlacement();return;} // Phaser orderAt: a right click drops the ghost
            if(WorldCell(point,true,out int x,out int y))MouseOrderAt(x,y);
        }

        void MouseOrderAt(int x,int y)
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,x,y,true);return;}
            if(paused){Reject("Paused. Tap Resume to select or command.",x,y,true);return;}
            bool advance=armed==FirstMatchCommandCard.ArmAdvance;
            var o=FirstMatchPointer.Resolve(state,FirstMatchSelection.Current(selectedGroup,selected),x,y,NearestAt(x,y,out _),advance);
            Debug.Log("AI127_RIGHT kind="+o.Kind+" x="+x+" y="+y+" units="+o.Ids.Length+" target="+o.Target+" reason="+(o.Reason.Length>0?o.Reason:"ok")+" tick="+state.tick);
            if(o.Kind==PointerOrderKind.None){notice="Select units first, then right-click to order.";return;}
            Disarm();
            if(o.Kind==PointerOrderKind.Resume){ResumeSite(state.buildings.Find(b=>b.id==o.Target));return;}
            if(Order(o.Order,o.Ids,o.X,o.Y,o.Target)&&o.Kind==PointerOrderKind.Gather){var at=FirstMatchPointer.OwnDeposit(o.X);presentation?.ShowMarker(at.x,at.y,MarkerKind.Move);}
        }

        void Reject(string message,int x,int y,bool world)
        {
            notice=message;rejectSeq++;telemetry?.Intent(world?"world":"hud",false,"reason="+rejectSeq);
            Debug.Log("AI023_REJECT seq="+rejectSeq+" reason="+message);
            if(world)presentation?.ShowMarker(x,y,MarkerKind.Reject);
        }

        void Issue(string order,int x,int y,int target)
        {
            bool world=order!="Gather"&&order!="Stop";
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject("Match ended. Tap NEW to start another match.",x,y,world);return;}
            if(paused){Reject("Resume before issuing orders.",x,y,world);return;}
            var ids=FirstMatchSelection.OrderIds(state,order,selectedGroup,selected);
            if(ids.Length==0){Reject(selected>0||FirstMatchGroup.IsGroup(selectedGroup)?FirstMatchSelection.NoWorkersInGroupNotice:"Select a unit first.",x,y,world);return;}
            if(order=="Gather"&&ids.Length>1)
            {
                var gtext=FirstMatchPlacement.GatherGroup(state,ids,x,out var greason);
                Debug.Log("AI077_GROUP_GATHER reason="+(greason.Length>0?greason:"ok")+" units="+ids.Length+" resource="+x+" tick="+state.tick);
                if(gtext.Length>0){Reject(gtext,x,y,world);return;}
                foreach(var gid in ids){var gw=Find(gid);gw.walking=FirstMatchSimulation.WillWalk(state,gw);}
                notice=ids.Length+" workers assigned. They will gather and deliver.";orderSeq++;telemetry?.Intent("hud",true,"order=GroupGather units="+ids.Length);Save();return;
            }
            string rejection="";int accepted=0,first=0;
            foreach(var id in ids){var r=FirstMatchSimulation.Issue(state,0,id,order,x,y,target);if(r.Length==0){accepted++;if(first==0)first=id;var w=Find(id);w.walking=FirstMatchSimulation.WillWalk(state,w);}else if(rejection.Length==0)rejection=r;}
            if(accepted==0){Reject(rejection,x,y,world);return;}
            var u=Find(first);
            notice=order=="Gather"?(accepted>1?accepted+" workers assigned. They will gather and deliver.":"Worker assigned. It will gather and deliver."):order=="Stop"?"Stopped. Holds until the next order.":order+" order accepted.";
            if(world)presentation?.ShowMarker(x,y,order=="Attack"?MarkerKind.Attack:MarkerKind.Move);
            orderSeq++;telemetry?.Intent(world?"world":"hud",true,"order="+order+" unit="+u.id);
            Debug.Log("AI023_ORDER seq="+orderSeq+" order="+order+" unit="+u.id+" x="+x+" y="+y+" target="+target+" tick="+state.tick);
            Save();
        }

        // AI-029: group Move and RETREAT. Rejections show the reason notice and the red marker; acceptance marks each
        // unit's assigned cell and saves.
        void IssueGroupOrder(string order,int x,int y)
        {
            bool world=order=="Move";
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject("Match ended. Tap NEW to start another match.",x,y,world);return;}
            if(paused){Reject("Resume before issuing orders.",x,y,world);return;}
            var ids=FirstMatchGroup.OrderIds(selectedGroup,selected);
            var rejection=FirstMatchSimulation.IssueGroup(state,0,ids,order,x,y,out var reason);
            Debug.Log("AI029_GROUP_ORDER reason="+(reason.Length>0?reason:"ok")+" units="+ids.Length+" at="+x+","+y+" order="+order+" tick="+state.tick);
            if(rejection.Length>0){Reject(rejection,x,y,world);return;}
            foreach(var id in ids){var u=Find(id);u.walking=FirstMatchSimulation.WillWalk(state,u);presentation?.ShowMarker(u.targetX,u.targetY,MarkerKind.Move);}
            notice=order=="Retreat"?"Retreating to the Town Hall.":"Group move accepted ("+ids.Length+" units).";
            orderSeq++;telemetry?.Intent(world?"world":"hud",true,"order=Group"+order+" units="+ids.Length);
            Save();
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
            if(ids.Length==0){Reject("No Footmen yet. Train some at the Barracks.",0,0,false);return;}
            FirstMatchSelection.Commit(new List<int>(ids),ref selected,selectedGroup);
            notice=ids.Length==1?"Only one Footman. Selected it.":"Army selected: "+ids.Length+" units. Tap the ground to move.";
        }

        // AI-070: WORKERS selects every own worker. Mixed selections come from the box or from SELECT-mode taps.
        void SelectWorkers()
        {
            if(!SelectGate())return;
            var ids=FirstMatchSelection.Workers(state);
            Debug.Log("AI070_SELECT mode=workers units="+ids.Length+" tick="+state.tick);
            if(ids.Length==0){Reject(FirstMatchSelection.NoWorkersNotice,0,0,false);return;}
            FirstMatchSelection.Commit(new List<int>(ids),ref selected,selectedGroup);
            notice=ids.Length==1?"Only one worker. Selected it.":"Workers selected: "+ids.Length+". Pick GOLD, WOOD or STONE.";
        }

        // AI-048: next idle own worker by id (wraps), selected and centred. No idle worker keeps selection and camera.
        void SelectIdleWorker()
        {
            if(!SelectGate())return;
            var idle=FirstMatchSelection.IdleWorkers(state);int id=FirstMatchSelection.NextIdle(idle,lastIdle);
            Debug.Log("AI070_SELECT mode=idle idle="+idle.Length+" pick="+id+" tick="+state.tick);
            if(id<0){Reject(FirstMatchSelection.NoIdleNotice,0,0,false);toast.Show(FirstMatchSelection.NoIdleNotice,Time.unscaledTime);return;}
            var w=Find(id);lastIdle=id;selected=id;selectedGroup.Clear();
            gameCamera.transform.position=new Vector3(w.x,gameCamera.transform.position.y,w.y-CameraGroundForward);
            presentation?.ShowMarker(w.x,w.y,MarkerKind.Select);
            notice="Idle "+w.kind+" #"+id+" selected. "+idle.Length+" idle.";
        }

        // AI-070: DESELECT button and Escape.
        void Deselect()
        {
            if(placing.Active){CancelPlacement();return;}
            Debug.Log("AI070_SELECT mode=deselect tick="+state.tick);
            Disarm();buildOpen=false;
            if(!FirstMatchSelection.Has(state,selectedGroup,selected)&&siteSel<=0&&enemySel<=0)return;
            selected=-1;selectedGroup.Clear();siteSel=-1;enemySel=-1;notice="Selection cleared.";
        }

        void ToggleSelectMode()
        {
            selectMode=!selectMode;
            Debug.Log("AI070_SELECT mode=toggle on="+(selectMode?1:0));
            notice=selectMode?FirstMatchSelection.SelectOnNotice:"SELECT off. Drag pans. Tap to select or order.";
        }

        void ToggleUnit(MatchUnit u)
        {
            var next=FirstMatchSelection.Toggle(FirstMatchSelection.Current(selectedGroup,selected),u.id);
            FirstMatchSelection.Commit(next,ref selected,selectedGroup);
            Debug.Log("AI070_SELECT mode=toggle-unit unit="+u.id+" units="+next.Count);
            presentation?.ShowMarker(u.x,u.y,MarkerKind.Select);
            notice=next.Count==0?"Selection cleared.":FirstMatchSelection.Counts(state,next)+" selected.";
        }

        Vector2 ScreenPoint(MatchUnit u)
        {
            var feet=new Vector2(u.x,u.y);if(presentation!=null&&presentation.TryGetRenderedPosition(u.id,out var rendered))feet=rendered;
            return gameCamera.WorldToScreenPoint(new Vector3(feet.x,.4f,feet.y));
        }

        void CommitBox(Rect box,bool append)
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,0,0,false);return;}
            if(paused){Reject("Paused. Tap Resume to select or command.",0,0,false);return;}
            box=Hud().ClipWorldBox(box,Screen.height);
            var ids=FirstMatchSelection.InBox(state,box,ScreenPoint);
            Debug.Log("AI070_SELECT mode=box units="+ids.Length+" append="+(append?1:0)+" tick="+state.tick);
            if(ids.Length==0){Reject("No units in the box. Selection kept.",0,0,false);return;}
            var next=append?FirstMatchSelection.Union(FirstMatchSelection.Current(selectedGroup,selected),ids):new List<int>(ids);
            FirstMatchSelection.Commit(next,ref selected,selectedGroup);
            notice=FirstMatchSelection.BoxNotice(next.Count,FirstMatchSelection.Counts(state,next));
        }

        // AI-075 placement. A ghost follows the mouse or the last tap; CONFIRM or a second tap on the ghost builds through
        // TryBuild; CANCEL, Escape and DESELECT abort at no cost. Only a clean tap (FirstMatchGesture) reaches PlacementTap.
        int[] SelectedWorkers()=>FirstMatchPlacement.Workers(state,FirstMatchSelection.Current(selectedGroup,selected));

        void BeginPlacement(string kind)
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,0,0,false);return;}
            if(paused){Reject("Resume before building.",0,0,false);return;}
            var workers=SelectedWorkers();
            if(workers.Length==0){var m="Select a Peasant first, then tap "+FirstMatchPlacement.Label(kind)+".";Reject(m,0,0,false);toast.Show(m,Time.unscaledTime);return;}
            var w=Find(workers[0]);int cx=w.x,cy=w.y;var h=Hud();
            var centre=new Vector2(Screen.width*.5f,(h.BottomPixels+Screen.height-h.TopPixels)*.5f);
            if(GroundHit(gameCamera.ScreenPointToRay(centre),out var hit)){cx=Mathf.RoundToInt(hit.point.x);cy=Mathf.RoundToInt(hit.point.z);}
            placing.Begin(kind,cx,cy);siteSel=-1;lastHover=Input.mousePosition;ghostKey="";
            notice=FirstMatchPlacement.StartNotice(kind);
            Debug.Log("AI075_PLACE_BEGIN kind="+kind+" x="+cx+" y="+cy+" tick="+state.tick);
        }

        void PlacementUpkeep()
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)||SelectedWorkers().Length==0){CancelPlacement();return;}
            if(Input.touchCount==0)
            {
                var m=(Vector2)Input.mousePosition;
                if(m!=lastHover){lastHover=m;if(!IsHud(m)&&!mouseGesture.Dragging&&!mousePanGesture.Dragging&&GroundHit(gameCamera.ScreenPointToRay(m),out var hit))placing.MoveTo(Mathf.RoundToInt(hit.point.x),Mathf.RoundToInt(hit.point.z));}
            }
            ghostReason=FirstMatchPlacement.Check(state,placing.Kind,placing.X,placing.Y);
            var key=placing.Kind+placing.X+","+placing.Y+ghostReason;
            if(key!=ghostKey){ghostKey=key;notice=FirstMatchPlacement.GhostNotice(placing.Kind,ghostReason);}
        }

        void PlacementTap(int x,int y)
        {
            if(placing.Tap(x,y)==PlaceTap.Confirm)ConfirmPlacement();
            else{presentation?.ShowMarker(x,y,MarkerKind.Select);Debug.Log("AI075_PLACE_MOVE x="+x+" y="+y);}
        }

        void ConfirmPlacement()
        {
            if(!placing.Active)return;
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,0,0,false);return;}
            if(paused){Reject("Resume before building.",0,0,false);return;}
            var workers=SelectedWorkers();if(workers.Length==0){CancelPlacement();return;}
            int x=placing.X,y=placing.Y,wid=FirstMatchPlacement.PickWorker(state,workers,x,y);string kind=placing.Kind;
            var text=FirstMatchSimulation.TryBuild(state,0,wid,kind,x,y,out var reason);
            Debug.Log("AI075_PLACE kind="+kind+" x="+x+" y="+y+" reason="+(reason.Length>0?reason:"ok")+" worker="+wid+" tick="+state.tick);
            if(text.Length>0){Reject(text,x,y,true);toast.Show(text,Time.unscaledTime);return;}
            var builder=Find(wid);builder.walking=FirstMatchSimulation.WillWalk(state,builder);
            placing.Cancel();presentation?.HideGhost();presentation?.ShowMarker(x,y,MarkerKind.Move);
            notice=FirstMatchPlacement.Label(kind)+" foundation placed. The Peasant is on the way.";
            orderSeq++;telemetry?.Intent("world",true,"order=Build kind="+kind+" unit="+wid);
            Save();
        }

        void CancelPlacement()
        {
            if(!placing.Active)return;
            placing.Cancel();presentation?.HideGhost();notice="Placement canceled. Nothing was spent.";
            Debug.Log("AI075_PLACE_CANCEL tick="+state.tick);
        }

        // AI-077: a tap on an own Barracks or Farm selects it. An unfinished one keeps the selected workers so RESUME can use them.
        // A building under the tap wins over a unit at least as far from the tap, so a builder standing on its foundation does not hide it.
        bool TrySelectSite(int x,int y,float unitDist)
        {
            var b=FirstMatchPlacement.OwnBuildingAt(state,x,y);if(b==null)return false;
            if(unitDist<Vector2.Distance(new Vector2(b.x,b.y),new Vector2(x,y)))return false;
            siteSel=b.id;
            if(FirstMatchPlacement.IsFoundation(b))notice=FirstMatchPlacement.SiteNotice(state,b,SelectedWorkers().Length);
            else{selected=-1;selectedGroup.Clear();notice=FirstMatchPlacement.Label(b.kind)+" #"+b.id+" selected.";}
            presentation?.ShowMarker(b.x,b.y,MarkerKind.Select);
            Debug.Log("AI075_SELECT site="+b.id+" kind="+b.kind+" order="+b.order);
            return true;
        }

        void ResumeSite(MatchUnit site)
        {
            if(!SelectGate()||site==null)return;
            var ids=SelectedWorkers();if(ids.Length==0)ids=FirstMatchCommandCard.FreeWorkers(state);
            var text=FirstMatchPlacement.Resume(state,ids,site,out var reason);
            Debug.Log("AI077_RESUME reason="+(reason.Length>0?reason:"ok")+" site="+site.id+" tick="+state.tick);
            if(text.Length>0){Reject(text,site.x,site.y,false);return;}
            foreach(var id in ids){var u=Find(id);if(u!=null&&u.order=="Build"&&u.work==site.id)u.walking=FirstMatchSimulation.WillWalk(state,u);}
            notice=FirstMatchPlacement.Label(site.kind)+" resumed. A Peasant is on the way. No second charge.";
            presentation?.ShowMarker(site.x,site.y,MarkerKind.Move);orderSeq++;Save();
        }

        void CancelSite(MatchUnit site)
        {
            if(!SelectGate()||site==null)return;
            int wood=state.bank[1],stone=state.bank[2];string label=FirstMatchPlacement.Label(site.kind);
            var text=FirstMatchSimulation.CancelFoundation(state,0,site.id,out var reason);
            Debug.Log("AI077_CANCEL reason="+(reason.Length>0?reason:"ok")+" site="+site.id+" tick="+state.tick);
            if(text.Length>0){Reject(text,site.x,site.y,false);return;}
            siteSel=-1;notice=label+" foundation canceled. Refunded "+(state.bank[1]-wood)+" wood and "+(state.bank[2]-stone)+" stone.";Save();
        }

        void Tick()
        {
            FirstMatchSimulation.Step(state,density?(Action<MatchState>)FirstMatchDensityFixture.Drive:null,(id,t)=>telemetry?.Strike(id,t),text=>notice=text);
            presentation?.ObserveCombat(state); // AI-089: presentation-only, reads the state
            if(state.outcome.Length>0){paused=true;telemetry?.Marker("OUTCOME","result="+state.outcome);notice=state.outcome+". Headquarters destroyed.";}
            telemetry?.AfterTick(state,gameCamera);
            if(state.tick%20==0||state.outcome.Length>0)Save();
        }

        MatchUnit Find(int id)=>state.units.Find(u=>u.id==id);
        static bool IsWorker(MatchUnit u)=>FirstMatchSimulation.IsWorker(u);
        static bool IsCombat(MatchUnit u)=>FirstMatchSimulation.IsCombat(u);
        void Save()
        {
            if(state==null||saveRecoveryRequired||density)return;
            try{MatchSaveStore.Save(SavePath,state);}
            catch(Exception e){notice="Save failed: "+e.Message;}
        }
        bool LoadSave()
        {
            if(!MatchSaveStore.TryLoad(SavePath,out state,out var result))return false;
            ResetPresentationViews();selectedGroup.Clear();selected=-1;lastIdle=0;placing.Cancel();siteSel=-1;armed="";buildOpen=false;enemySel=-1;
            state.humanVisibility=FirstMatchVisibility.Ensure(state.humanVisibility);
            FirstMatchVisibility.Recompute(state.humanVisibility,0,state.units,state.buildings);
            if(result==MatchSaveLoadResult.PreviousReadOnly){saveRecoveryRequired=true;notice="Previous save loaded read-only; invalid files were retained.";}
            else if(result==MatchSaveLoadResult.PreviousRestored)notice="Restored previous save. Invalid current copy retained.";
            return true;
        }
        static void PreserveFile(string path)
        {if(File.Exists(path))File.Copy(path,path+".invalid-"+DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"),false);}
        bool PreserveRecoveryFiles()
        {
            if(MatchSaveStore.PreserveRecovery(SavePath)){saveRecoveryRequired=false;return true;}
            notice="Could not preserve invalid saves. They have not been replaced.";return false;
        }
        void OnApplicationPause(bool value){telemetry?.Marker(value?"BACKGROUND":"FOREGROUND");if(value)Save();else if(!paused)accumulator=0;}

        void RenderUnits()
        {
            presentation?.UpdateFog(state.humanVisibility);
            var alive=new HashSet<int>();foreach(var u in state.units){alive.Add(u.id);if(!views.TryGetValue(u.id,out var obj)){obj=presentation.MakeEntity(u);views[u.id]=obj;}var next=u.walking?FirstMatchSimulation.NextCell(state,u):new Vector2Int(u.x,u.y);int pace=FirstMatchSimulation.Pace(u);float progress=u.walking?Mathf.Clamp01((u.movement+accumulator/Step)/pace):0f;presentation.UpdateEntity(obj,u,u.id==selected||selectedGroup.Contains(u.id)||u.id==enemySel,u.team==0||FirstMatchVisibility.At(state.humanVisibility,u.x,u.y)==2,next,progress,!paused);}
            foreach(var b in state.buildings){alive.Add(b.id);if(!views.TryGetValue(b.id,out var obj)){obj=presentation.MakeEntity(b);views[b.id]=obj;}presentation.UpdateEntity(obj,b,b.id==siteSel,b.team==0||FirstMatchVisibility.At(state.humanVisibility,b.x,b.y)==2,new Vector2(b.x,b.y),0f,!paused);}
            foreach(var id in new List<int>(views.Keys))if(!alive.Contains(id)){Destroy(views[id]);views.Remove(id);presentation.RemoveEntity(id);}
        }
        void ResetPresentationViews()
        {
            foreach(var view in views.Values)if(view!=null)Destroy(view);
            views.Clear();
            presentation?.ResetEntityMotion();
        }
        GameObject MakeUnit(MatchUnit u)
        {
            var root=new GameObject(u.kind+" #"+u.id);var col=u.team==0?new Color(.28f,.42f,.57f):new Color(.62f,.25f,.15f);
            var body=GameObject.CreatePrimitive(PrimitiveType.Cube);body.transform.SetParent(root.transform,false);body.transform.localScale=new Vector3(u.kind.Contains("Hall")?2.3f: u.kind.Contains("Barracks")?1.8f:.72f,u.kind.Contains("Hall")?1.1f:.8f,u.kind.Contains("Hall")?2f:.72f);body.GetComponent<Renderer>().sharedMaterial=Mat(u.team==0?"human":"orc",col);
            if(IsCombat(u)||IsWorker(u))
            {
                var mark=Part(root.transform,PrimitiveType.Cube,new Vector3(0,.62f,.2f),new Vector3(.15f,.7f,.06f),u.team==0?new Color(.58f,.72f,.82f):new Color(.86f,.38f,.17f),"faction pennant");
                Part(root.transform,PrimitiveType.Sphere,new Vector3(0,.45f,0),new Vector3(.34f,.3f,.34f),u.team==0?new Color(.73f,.6f,.43f):new Color(.34f,.21f,.16f),"painted face");
                if(u.kind=="Footman")
                {
                    Part(root.transform,PrimitiveType.Cube,new Vector3(-.48f,.05f,.12f),new Vector3(.2f,.58f,.5f),new Color(.25f,.37f,.49f),"slate shield");
                    Part(root.transform,PrimitiveType.Capsule,new Vector3(.46f,.1f,.1f),new Vector3(.12f,.52f,.12f),new Color(.75f,.74f,.66f),"iron sword");
                    mark.transform.localScale=new Vector3(.13f,.64f,.05f);
                }
                else if(u.kind=="Grunt")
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

        void OnGUI()
        {
            if(Event.current.isMouse&&Event.current.button!=FirstMatchPointer.Left){Event.current.Use();return;} // AI-127: only the left button presses HUD and menu buttons
            if(flow!=null&&flow.Draw(Hud(),state,Time.unscaledTime))return; // AI-092 hook 4
            if(state==null)return;
            EnsureHudStyles();
            var h=Hud();GUI.matrix=Matrix4x4.Scale(new Vector3(h.Scale,h.Scale,1));ApplyFont(h.Scale);
            if(card==null)RefreshCard();
            DrawFrame(h.Top);
            int humanLimit=PopulationLimit(0);
            if(Btn(h.Menu,"MENU",menuOpen?modeOnStyle:systemButtonStyle)){menuOpen=!menuOpen;newUntil=-1f;Debug.Log("AI087_MENU open="+(menuOpen?1:0));}
            DrawResource(h.Resources[0],goldIconTexture,"GOLD",state.bank[0]);
            DrawResource(h.Resources[1],woodIconTexture,"WOOD",state.bank[1]);
            DrawResource(h.Resources[2],stoneIconTexture,"STONE",state.bank[2]);
            DrawResource(h.Resources[3],foodIconTexture,"POP",state.used[0]+state.reserved[0],humanLimit);
            GUI.Label(h.Notice,notice,noticeStyle);
            DrawFrame(h.Bottom);
            bool live=state.outcome.Length==0;
            int idleCount=FirstMatchSelection.IdleWorkers(state).Length;
            if(live&&Btn(h.Idle,FirstMatchCommandCard.IdleLabel(idleCount),idleCount>0?null:systemButtonStyle))SelectIdleWorker();
            DrawSelection(h);
            DrawMinimap(h);
            DrawCard(h);
            if(menuOpen)DrawMenu(h);
            if(placing.Active)DrawGhostLabel(h);
            DrawSelectBox(h);
            if(toast.Active(Time.unscaledTime))GUI.Box(h.Toast,toast.Text,toastStyle);
            else if(armed.Length>0)GUI.Box(h.Toast,FirstMatchCommandCard.ArmBanner(armed),bannerStyle);
            GUI.matrix=Matrix4x4.identity;
        }

        // AI-087: the card for the current selection, recomputed every frame; the AI087_CARD line is logged on every change.
        void RefreshCard()
        {
            cardCtx=new CardContext{Selection=FirstMatchSelection.Current(selectedGroup,selected),Site=siteSel,Enemy=enemySel,Paused=paused,Placing=placing.Active,BuildOpen=buildOpen,SelectMode=selectMode,Tab=cardTab};
            card=FirstMatchCommandCard.Compute(state,cardCtx);
            var line=FirstMatchCommandCard.LogLine(card,armed,Hud().BottomPixels,Screen.width,Screen.height);
            if(line!=cardLog){cardLog=line;Debug.Log(line);}
        }

        void DrawCard(HudLayout h)
        {
            var k=card;var rects=FirstMatchCommandCard.Rects(h,k);
            if(k.HintSlots>0)GUI.Label(FirstMatchCommandCard.HintRect(h,k),k.Hint,hintStyle);
            for(int i=0;i<FirstMatchCommandCard.SlotCount;i++)
            {
                var id=k.Slots[i];if(id.Length==0)continue;
                var label=FirstMatchCommandCard.Label(state,cardCtx,k,id);
                if(id==FirstMatchCommandCard.Building){GUI.Box(rects[i],label,systemButtonStyle);continue;}
                bool isArmed=armed.Length>0&&FirstMatchCommandCard.ArmOf(id)==armed;
                if(Btn(rects[i],label,isArmed?armedStyle:SlotStyle(id)))CardTap(id);
                if(isArmed){var r=rects[i];GUI.DrawTexture(new Rect(r.x,r.y,r.width,3),armTexture);GUI.DrawTexture(new Rect(r.x,r.yMax-3,r.width,3),armTexture);GUI.DrawTexture(new Rect(r.x,r.y,3,r.height),armTexture);GUI.DrawTexture(new Rect(r.xMax-3,r.y,3,r.height),armTexture);}
            }
        }

        GUIStyle SlotStyle(string id)
        {
            switch(id)
            {
                case FirstMatchCommandCard.Stop:case FirstMatchCommandCard.Retreat:case FirstMatchCommandCard.Cancel:return stopButtonStyle;
                case FirstMatchCommandCard.Select:return selectMode?modeOnStyle:null;
                case FirstMatchCommandCard.Confirm:return ghostReason.Length==0?modeOnStyle:systemButtonStyle;
                case FirstMatchCommandCard.Barracks:case FirstMatchCommandCard.Farm:case FirstMatchCommandCard.Range:return FirstMatchCommandCard.CanAfford(state,FirstMatchCommandCard.KindOf(id))?null:systemButtonStyle;
                case FirstMatchCommandCard.Army:return FirstMatchGroup.Army(state).Length>0?null:systemButtonStyle;
                case FirstMatchCommandCard.Workers:return FirstMatchSelection.Workers(state).Length>0?null:systemButtonStyle;
            }
            return null;
        }

        // Every card button. Orders go through the same Simulation calls as before (brief section 7); nothing here writes state.
        void CardTap(string id)
        {
            string st=card.State;
            Debug.Log("AI087_TAP id="+id.Replace(' ','_')+" state="+st+" tick="+state.tick);
            switch(id)
            {
                case FirstMatchCommandCard.Gold:Issue("Gather",0,1,0);break;
                case FirstMatchCommandCard.Wood:Issue("Gather",1,1,0);break;
                case FirstMatchCommandCard.Stone:Issue("Gather",2,1,0);break;
                case FirstMatchCommandCard.Build:Disarm();buildOpen=true;notice="Pick a building, then tap the land to place it.";break;
                case FirstMatchCommandCard.Back:buildOpen=false;break;
                case FirstMatchCommandCard.Barracks:case FirstMatchCommandCard.Farm:case FirstMatchCommandCard.Range:BuildKind(FirstMatchCommandCard.KindOf(id));break;
                case FirstMatchCommandCard.Move:case FirstMatchCommandCard.Attack:case FirstMatchCommandCard.AttackMove:case FirstMatchCommandCard.Repair:ToggleArm(FirstMatchCommandCard.ArmOf(id));break;
                case FirstMatchCommandCard.Stop:Disarm();Issue("Stop",0,0,0);break;
                case FirstMatchCommandCard.Retreat:Disarm();IssueGroupOrder("Retreat",0,0);break;
                case FirstMatchCommandCard.Explore:Disarm();Order(FirstMatchScout.ExploreOrder,FirstMatchCommandCard.Ids(state,FirstMatchSelection.Current(selectedGroup,selected),FirstMatchCommandCard.TypeScouts),0,0,0);break;
                case FirstMatchCommandCard.TrainPeasant:case FirstMatchCommandCard.TrainScout:case FirstMatchCommandCard.TrainFootman:case FirstMatchCommandCard.TrainPikeman:case FirstMatchCommandCard.TrainArcher:Train(FirstMatchCommandCard.TrainKind(id));break;
                case FirstMatchCommandCard.Cancel:if(st=="placing")CancelPlacement();else if(st=="foundation")CancelSite(CardSite());else CancelQueue();break;
                case FirstMatchCommandCard.Resume:if(st=="paused")TogglePause();else ResumeSite(CardSite());break;
                case FirstMatchCommandCard.Confirm:ConfirmPlacement();break;
                case FirstMatchCommandCard.Select:ToggleSelectMode();break;
                case FirstMatchCommandCard.Army:SelectArmy();break;
                case FirstMatchCommandCard.Workers:SelectWorkers();break;
                case FirstMatchCommandCard.TabArmy:case FirstMatchCommandCard.TabWorkers:case FirstMatchCommandCard.TabScouts:Disarm();buildOpen=false;cardTab=FirstMatchCommandCard.TabType(id);Debug.Log("AI087_TAB tab="+cardTab);break;
                case FirstMatchCommandCard.New:RequestNewMatch();break;
            }
            RefreshCard();
        }

        // Desktop shortcut: acts only when the current card shows the command.
        void CardKey(string id){if(card!=null&&card.Has(id)&&state.outcome.Length==0&&!paused)CardTap(id);}

        void ToggleArm(string arm)
        {
            if(!SelectGate())return;
            if(armed==arm){Disarm();notice="Command canceled.";return;}
            armed=arm;notice=FirstMatchCommandCard.ArmNotice(arm);
            Debug.Log("AI087_ARM armed="+arm+" tick="+state.tick);
        }

        void Disarm(){if(armed.Length==0)return;Debug.Log("AI087_ARM armed=none was="+armed);armed="";}

        // The armed command consumes the clean world tap: an accepted order disarms, a miss or a rejection keeps it armed.
        void ArmedTap(int x,int y,MatchUnit nearest)
        {
            var miss=FirstMatchCommandCard.ArmedOrder(state,armed,FirstMatchSelection.Current(selectedGroup,selected),x,y,nearest,out var order,out var ids,out var tx,out var ty,out var target);
            Debug.Log("AI087_ARMED_TAP armed="+armed+" x="+x+" y="+y+" order="+(order.Length>0?order:"-")+" miss="+(miss.Length>0?1:0)+" tick="+state.tick);
            if(miss.Length>0){Reject(miss,x,y,true);toast.Show(miss,Time.unscaledTime);return;}
            if(Order(order,ids,tx,ty,target))Disarm();
        }

        // AI-087 order path for ATTACK MOVE, armed ATTACK and MOVE, REPAIR and EXPLORE (FirstMatchCommandCard.Execute).
        bool Order(string order,int[] ids,int x,int y,int target)
        {
            bool world=order!=FirstMatchScout.ExploreOrder&&order!="Gather"; // AI-127: a right-click Gather marks the deposit itself
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,x,y,world);return false;}
            if(paused){Reject("Resume before issuing orders.",x,y,world);return false;}
            var text=FirstMatchCommandCard.Execute(state,order,ids,x,y,target,out int accepted);
            Debug.Log("AI087_ORDER order="+order+" units="+ids.Length+" accepted="+accepted+" x="+x+" y="+y+" target="+target+" reason="+(text.Length>0?text:"ok")+" tick="+state.tick);
            if(text.Length>0){Reject(text,x,y,world);toast.Show(text,Time.unscaledTime);return false;}
            foreach(var id in ids){var u=Find(id);if(u!=null)u.walking=FirstMatchSimulation.WillWalk(state,u);}
            if(world)presentation?.ShowMarker(x,y,order=="Attack"?MarkerKind.Attack:MarkerKind.Move);
            notice=FirstMatchCommandCard.OrderNotice(order,accepted);
            orderSeq++;telemetry?.Intent(world?"world":"hud",true,"order="+order+" units="+accepted);
            Debug.Log("AI023_ORDER seq="+orderSeq+" order="+order+" unit="+ids[0]+" x="+x+" y="+y+" target="+target+" tick="+state.tick);
            Save();return true;
        }

        void BuildKind(string kind)
        {
            if(!FirstMatchCommandCard.CanAfford(state,kind)){var m=FirstMatchCommandCard.CostNotice(kind);Reject(m,0,0,false);toast.Show(m,Time.unscaledTime);return;}
            buildOpen=false;BeginPlacement(kind);
        }

        // AI-085 hooks 1 and 2 (AI-081, AI-099): every TRAIN and queue CANCEL goes through FirstMatchTroops; the Runtime never
        // writes `queued` (closes R-1, the flat-75 refund).
        MatchUnit CardProducer()=>card!=null&&card.Producer>0?(state.buildings.Find(b=>b.id==card.Producer&&b.hp>0)??Find(card.Producer)):null;
        MatchUnit CardSite()=>card!=null&&card.Site>0?state.buildings.Find(b=>b.id==card.Site&&b.hp>0):null;

        void Train(string kind)
        {
            if(!SelectGate())return;
            var p=CardProducer();int id=p!=null?p.id:-1;
            var text=FirstMatchTroops.Train(state,0,id,kind,out var reason);
            Debug.Log("AI087_TRAIN kind="+kind+" producer="+id+" reason="+(reason.Length>0?reason:"ok")+" tick="+state.tick);
            if(text.Length>0){Reject(text,0,0,false);toast.Show(text,Time.unscaledTime);return;}
            notice=kind+" queued at "+p.kind+" #"+p.id+". Queue "+p.queued+".";orderSeq++;telemetry?.Intent("hud",true,"order=Train kind="+kind);Save();
        }

        void CancelQueue()
        {
            if(!SelectGate())return;
            var p=CardProducer();int id=p!=null?p.id:-1,gold=state.bank[0];
            var text=FirstMatchTroops.CancelNewest(state,0,id,out var reason);
            Debug.Log("AI087_CANCEL producer="+id+" reason="+(reason.Length>0?reason:"ok")+" refund="+(state.bank[0]-gold)+" tick="+state.tick);
            if(text.Length>0){Reject(text,0,0,false);return;}
            notice="Newest unit canceled. Refunded "+(state.bank[0]-gold)+" gold and 1 population.";Save();
        }

        void TogglePause()
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){paused=true;notice=FirstMatchHud.EndedNotice;return;}
            paused=!paused;accumulator=0;Disarm();notice=paused?FirstMatchCommandCard.PausedHint:"Resumed.";Save();
        }

        // AI-092 hook: NEW from the card or the MENU sheet. Starts a new match today; the setup screen replaces this call.
        void RequestNewMatch(){menuOpen=false;newUntil=-1f;Disarm();NewMatch();}

        void EscapeKey()
        {
            if(armed.Length>0){Disarm();notice="Command canceled.";return;}
            if(menuOpen){menuOpen=false;newUntil=-1f;return;}
            if(buildOpen&&!placing.Active){buildOpen=false;return;}
            Deselect();
        }

        void SelectEnemy(MatchUnit e)
        {
            selected=-1;selectedGroup.Clear();siteSel=-1;enemySel=e.id;
            notice=e.kind+" #"+e.id+". "+FirstMatchCommandCard.EnemyHint;
            presentation?.ShowMarker(e.x,e.y,MarkerKind.Select);
            Debug.Log("AI087_SELECT enemy="+e.id+" kind="+e.kind+" tick="+state.tick);
        }

        void DrawMenu(HudLayout h)
        {
            DrawFrame(h.SheetRect);
            var items=FirstMatchHud.SystemButtons(state.outcome.Length>0,paused);
            for(int i=0;i<items.Length;i++)
            {
                var it=items[i];var label=it=="NEW"?FirstMatchCommandCard.NewLabel(Time.unscaledTime,newUntil):it;
                if(Btn(h.Sheet[i],label,it=="NEW"?stopButtonStyle:systemButtonStyle))MenuItem(it);
            }
        }

        void MenuItem(string it)
        {
            Debug.Log("AI087_MENU item="+it+" tick="+state.tick);menuShut=Time.unscaledTime;
            if(it=="NEW"){if(FirstMatchCommandCard.NewTap(state.outcome.Length>0,Time.unscaledTime,ref newUntil))RequestNewMatch();else notice="Tap NEW? again within 3 s to abandon this match.";return;}
            menuOpen=false;
            if(it=="SAVE"){notice="Match saved.";Save();}
            else TogglePause();
        }

        int fontUnits=14;
        void ApplyFont(float scale){int u=FirstMatchHud.FontUnits(scale);if(u==fontUnits)return;fontUnits=u;foreach(var st in new[]{hintStyle,armedStyle,bannerStyle,ghostOkStyle,ghostBadStyle,modeOnStyle,buttonStyle,systemButtonStyle,stopButtonStyle,toastStyle,noticeStyle,resourceStyle,statusStyle,miniLabelStyle})if(st!=null)st.fontSize=u;}
        bool Btn(Rect rect,string text,GUIStyle style=null)=>GUI.Button(rect,text,style??buttonStyle);
        void EnsureHudStyles()
        {
            if(panelStyle!=null)return;
            panelStyle=new GUIStyle(GUI.skin.box){normal={background=Solid(new Color(.07f,.13f,.14f,.97f)),textColor=new Color(.94f,.78f,.48f)},fontSize=22,alignment=TextAnchor.MiddleCenter,border=new RectOffset(3,3,3,3)};
            buttonStyle=new GUIStyle(GUI.skin.button){normal={background=Solid(new Color(.12f,.21f,.22f,1)),textColor=new Color(.96f,.86f,.68f)},hover={background=Solid(new Color(.19f,.31f,.31f,1)),textColor=Color.white},active={background=Solid(new Color(.72f,.48f,.19f,1)),textColor=Color.white},fontSize=14,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,border=new RectOffset(3,3,3,3),padding=new RectOffset(2,2,0,0)};
            ghostOkStyle=new GUIStyle(GUI.skin.box){normal={background=Solid(new Color(.1f,.34f,.16f,.95f)),textColor=Color.white},fontSize=14,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            ghostBadStyle=new GUIStyle(ghostOkStyle){normal={background=Solid(new Color(.4f,.09f,.08f,.95f)),textColor=Color.white}};
            modeOnStyle=new GUIStyle(buttonStyle){normal={background=Solid(new Color(.72f,.48f,.19f,1)),textColor=Color.white}};
            systemButtonStyle=new GUIStyle(buttonStyle){normal={background=Solid(new Color(.09f,.15f,.16f,1)),textColor=new Color(.72f,.68f,.58f)}};
            stopButtonStyle=new GUIStyle(buttonStyle){normal={background=Solid(new Color(.33f,.14f,.11f,1)),textColor=new Color(1f,.84f,.72f)}};
            toastStyle=new GUIStyle(GUI.skin.box){normal={background=Solid(new Color(.3f,.09f,.08f,.95f)),textColor=Color.white},fontSize=14,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            titleStyle=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold,normal={textColor=new Color(.94f,.74f,.42f)}};
            noticeStyle=new GUIStyle(GUI.skin.label){fontSize=14,normal={textColor=new Color(.88f,.92f,.86f)},wordWrap=true};
            resourceStyle=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=false,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0),fontStyle=FontStyle.Bold,normal={textColor=new Color(.96f,.89f,.72f)},alignment=TextAnchor.MiddleLeft};
            statusStyle=new GUIStyle(GUI.skin.label){fontSize=14,clipping=TextClipping.Clip,wordWrap=false,fontStyle=FontStyle.Bold,normal={textColor=new Color(.95f,.86f,.68f)},alignment=TextAnchor.UpperLeft};
            miniLabelStyle=new GUIStyle(GUI.skin.label){fontSize=14,wordWrap=false,padding=new RectOffset(0,0,0,0),fontStyle=FontStyle.Bold,normal={textColor=new Color(.94f,.78f,.48f)},alignment=TextAnchor.UpperCenter};
            brassTexture=Solid(new Color(.67f,.43f,.18f));boxFillTexture=Solid(new Color(.95f,.78f,.3f,.22f));insetTexture=Solid(new Color(.055f,.105f,.115f,.98f));
            goldIconTexture=Solid(new Color(.93f,.68f,.18f));woodIconTexture=Solid(new Color(.42f,.27f,.12f));stoneIconTexture=Solid(new Color(.58f,.63f,.60f));foodIconTexture=Solid(new Color(.35f,.57f,.72f));
            greenTexture=Solid(new Color(.25f,.68f,.32f));blackTexture=Solid(Color.black);humanDotTexture=Solid(new Color(.25f,.62f,.9f));orcDotTexture=Solid(new Color(.85f,.25f,.12f));
            hintStyle=new GUIStyle(statusStyle){wordWrap=true,alignment=TextAnchor.MiddleLeft,normal={textColor=new Color(.88f,.92f,.86f)}};
            armedStyle=new GUIStyle(buttonStyle){normal={background=Solid(new Color(.85f,.6f,.2f,1)),textColor=Color.white},hover={background=Solid(new Color(.9f,.66f,.25f,1)),textColor=Color.white}};
            bannerStyle=new GUIStyle(toastStyle){normal={background=Solid(new Color(.55f,.36f,.12f,.95f)),textColor=Color.white}};
            armTexture=Solid(new Color(1f,.93f,.62f));
        }
        // AI-075: the verdict next to the ghost, valid or the PlacementNotice, clamped to the land between the bars.
        void DrawGhostLabel(HudLayout h)
        {
            var sp=gameCamera.WorldToScreenPoint(new Vector3(placing.X,.4f,placing.Y));
            float inner=h.Width-h.InsetL-h.InsetR,tw=Mathf.Min(inner-16,340),th=44;
            float x=Mathf.Clamp(sp.x/h.Scale-tw*.5f,h.InsetL+8,h.Width-h.InsetR-8-tw);
            float y=Mathf.Clamp((Screen.height-sp.y)/h.Scale-th-56,h.Top.yMax+4,h.Bottom.y-th-4);
            GUI.Box(new Rect(x,y,tw,th),FirstMatchPlacement.GhostNotice(placing.Kind,ghostReason),ghostReason.Length==0?ghostOkStyle:ghostBadStyle);
        }
        // AI-070: the live selection box, in HUD layout units (screen pixels are bottom-left, GUI is top-left).
        void DrawSelectBox(HudLayout h)
        {
            var g=touchGesture.BoxDragging?touchGesture:mouseGesture.BoxDragging?mouseGesture:null;if(g==null)return;
            var px=h.ClipWorldBox(g.BoxRect,Screen.height);var r=new Rect(px.x/h.Scale,(Screen.height-px.yMax)/h.Scale,px.width/h.Scale,px.height/h.Scale);
            GUI.DrawTexture(r,boxFillTexture);
            GUI.DrawTexture(new Rect(r.x,r.y,r.width,2),brassTexture);GUI.DrawTexture(new Rect(r.x,r.yMax-2,r.width,2),brassTexture);
            GUI.DrawTexture(new Rect(r.x,r.y,2,r.height),brassTexture);GUI.DrawTexture(new Rect(r.xMax-2,r.y,2,r.height),brassTexture);
        }
        void DrawFrame(Rect rect)
        {GUI.DrawTexture(rect,brassTexture);GUI.DrawTexture(new Rect(rect.x+3,rect.y+3,rect.width-6,rect.height-6),insetTexture);}
        void DrawResource(Rect rect,Texture2D icon,string label,int value,int limit=-1)
        {
            GUI.DrawTexture(new Rect(rect.x,rect.y+10,14,14),brassTexture);GUI.DrawTexture(new Rect(rect.x+2,rect.y+12,10,10),icon);
            GUI.Label(new Rect(rect.x+17,rect.y,rect.width-17,17),label,resourceStyle);
            GUI.Label(new Rect(rect.x+17,rect.y+16,rect.width-17,17),limit<0?value.ToString():value+"/"+limit,resourceStyle);
        }
        // AI-087 panel: kind and id, HP (CARRY for workers only), HP bar, and the 48 dp X that deselects. A group shows its combat
        // kinds on line 1 and the rest on line 2. An enemy selected for information shows its kind and HP.
        void DrawSelection(HudLayout h)
        {
            var rect=h.Selection;DrawFrame(rect);var group=selectedGroup;
            var unit=enemySel>0?Find(enemySel):Find(selected)??(siteSel>0?state.buildings.Find(b=>b.id==siteSel):null);
            if(unit==null){GUI.Label(h.SelEmpty,FirstMatchHud.EmptySelection(desktopInput,selectMode),statusStyle);return;}
            if(Btn(h.Deselect,"X",stopButtonStyle))Deselect();
            if(FirstMatchGroup.IsGroup(group)&&enemySel<=0)
            {
                string combat=FirstMatchSelection.Counts(state,group,FirstMatchSimulation.IsCombat),rest=FirstMatchSelection.Counts(state,group,v=>!FirstMatchSimulation.IsCombat(v));
                GUI.Label(h.SelWide1,combat.Length>0?combat:rest,statusStyle);GUI.Label(h.SelWide2,combat.Length>0&&rest.Length>0?rest:FirstMatchGroup.Panel2,statusStyle);return;
            }
            if(h.Portrait.width>0){GUI.DrawTexture(h.Portrait,insetTexture);var portrait=presentation?.Portrait(unit);if(portrait!=null)GUI.DrawTexture(h.Portrait,portrait,ScaleMode.ScaleToFit,true);}
            int max=MaxHp(unit);
            GUI.Label(h.SelLine1,FirstMatchCommandCard.PanelLine1(unit),statusStyle);
            GUI.Label(h.SelLine2,FirstMatchCommandCard.PanelLine2(unit,max),statusStyle);
            var health=h.SelBar;GUI.DrawTexture(health,blackTexture);health.width*=Mathf.Clamp01(unit.hp/(float)Mathf.Max(1,max));GUI.DrawTexture(health,greenTexture);
        }
        void DrawMinimap(HudLayout h)
        {
            var rect=h.Minimap;DrawFrame(rect);var map=h.MinimapMap;GUI.DrawTexture(map,greenTexture);
            foreach(var u in state.units)DrawMiniActor(map,u);
            foreach(var b in state.buildings)DrawMiniActor(map,b);
            var cameraTarget=new Vector2(gameCamera.transform.position.x,gameCamera.transform.position.z+CameraGroundForward);
            var cameraDot=new Rect(map.x+cameraTarget.x/W*map.width-2,map.y+(1-cameraTarget.y/H)*map.height-2,4,4);GUI.DrawTexture(cameraDot,brassTexture);
            GUI.Label(h.MinimapLabel,"MAP",miniLabelStyle);
            if(Event.current.type==EventType.MouseDown&&Event.current.button==FirstMatchPointer.Left&&map.Contains(Event.current.mousePosition))
            {
                float targetX=Mathf.Clamp((Event.current.mousePosition.x-map.x)/map.width*W,0,W-1);
                float targetZ=Mathf.Clamp((1-(Event.current.mousePosition.y-map.y)/map.height)*H,0,H-1);
                gameCamera.transform.position=new Vector3(targetX,gameCamera.transform.position.y,targetZ-CameraGroundForward);
                Event.current.Use();
            }
        }
        void DrawMiniActor(Rect map,MatchUnit unit)
        {
            if(unit.hp<=0||(unit.team==1&&FirstMatchVisibility.At(state.humanVisibility,unit.x,unit.y)!=2))return;
            float size=unit.kind.Contains("Hall")?6:unit.kind.Contains("Barracks")||unit.kind=="Farm"||unit.kind==FirstMatchTroops.Range?5:3;
            var dot=new Rect(map.x+unit.x/(float)W*map.width-size*.5f,map.y+(1-unit.y/(float)H)*map.height-size*.5f,size,size);
            GUI.DrawTexture(dot,unit.team==0?humanDotTexture:orcDotTexture);
        }
        static int MaxHp(MatchUnit unit)=>FirstMatchCommandCard.MaxHp(unit);
        static Texture2D Solid(Color color){var texture=new Texture2D(1,1);texture.SetPixel(0,0,color);texture.Apply();return texture;}
        int PopulationLimit(int team)=>FirstMatchSimulation.PopulationLimit(state,team);
        void Pan(Vector2 pixelDelta){var right=gameCamera.transform.right;var forward=gameCamera.transform.up;Vector3 move=(right*pixelDelta.x+forward*pixelDelta.y)*(gameCamera.orthographicSize/Screen.height);move.y=0;gameCamera.transform.position+=move;}
    }
}

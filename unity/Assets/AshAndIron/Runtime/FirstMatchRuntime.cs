using System;
using System.Collections.Generic;
using System.IO;
using AshAndIron.Game.Rules;
using UnityEngine;

namespace AshAndIron.Game
{
    [Serializable]
    public sealed class MatchUnit
    {
        public int id, team, hp, x, y, targetX, targetY, cargo, cargoType, work, cooldown, movement, queued, resource;
        public string kind, order;
        public bool selected;
        [NonSerialized] public bool walking;
    }

    [Serializable]
    public sealed class MatchState
    {
        public int revision = 1, tick, nextId = 12;
        public int[] bank = {45,55,20,75,55,20};
        public int[] used = {5,4};
        public int[] reserved = {0,0};
        public int[] humanVisibility = new int[FirstMatchVisibility.CellCount];
        public string outcome = "", outcomeReason = "";
        public List<MatchUnit> units = new List<MatchUnit>();
        public List<MatchUnit> buildings = new List<MatchUnit>();
        public MatchStats stats = new MatchStats(); // AI-080: optional, versioned (FirstMatchStats.Ensure)
    }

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
        int touchPrimary=-1, orderSeq, rejectSeq, lastIdle;
        bool selectMode, mouseAppend; // AI-070: presentation-only, never saved
        readonly FirstMatchPlacement placing=new FirstMatchPlacement(); // AI-075: presentation-only, never saved
        int siteSel=-1; string ghostReason="", ghostKey=""; Vector2 lastHover;
        string notice = "Select a unit. Drag open land to pan.";
        readonly HudToast toast=new HudToast();
        Camera gameCamera;
        AshAndIronPresentation presentation;
        GUIStyle ghostOkStyle, ghostBadStyle, modeOnStyle, systemButtonStyle, stopButtonStyle, toastStyle, panelStyle, buttonStyle, titleStyle, noticeStyle, resourceStyle, statusStyle, miniLabelStyle;
        Texture2D boxFillTexture, brassTexture, insetTexture, goldIconTexture, woodIconTexture, stoneIconTexture, foodIconTexture, greenTexture, blackTexture, humanDotTexture, orcDotTexture;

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
            telemetry=MeasurementTelemetry.TryCreate(Application.persistentDataPath,out density);
            telemetry?.Marker("LAUNCH");
            telemetry?.Header(density?1:0);
            telemetry?.Marker("LOAD_START");
            BuildWorld();
            if(density)StartDensityFixture();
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
            state=FirstMatchSimulation.NewMatch();
            selected=-1;selectedGroup.Clear();lastIdle=0;selectMode=false;placing.Cancel();siteSel=-1;
        }

        void Update()
        {
            telemetry?.Frame(state?.tick??0);
            if(Input.touchCount>0)
            {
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
                var mouse=(Vector2)Input.mousePosition;
                if(Input.GetMouseButtonDown(0)){mouseAppend=Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift);mouseGesture.Down(mouse.x,mouse.y,Time.unscaledTime,IsHud(mouse),selectMode||mouseAppend);}
                if(Input.GetMouseButton(0)&&mouseGesture.Move(mouse.x,mouse.y,out var mx,out var my))Pan(new Vector2(mx,my));
                if(Input.GetMouseButtonUp(0)){if(mouseGesture.UpBox(mouse.x,mouse.y,out var mbox))CommitBox(mbox,mouseAppend);else if(mouseGesture.Up(mouse.x,mouse.y,Time.unscaledTime))TryWorldTap(mouse,mouseGesture.Box);}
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
            if(Input.GetKeyDown(KeyCode.Escape))Deselect();
            if(Input.GetKeyDown(KeyCode.I))SelectIdleWorker();
            FirstMatchGroup.Prune(state,selectedGroup);
            if(FirstMatchGroup.IsGroup(selectedGroup)&&Find(selected)==null)selected=selectedGroup[0];
            if(siteSel>0&&state.buildings.Find(b=>b.id==siteSel&&b.hp>0)==null)siteSel=-1;
            if(placing.Active)PlacementUpkeep();
            if(!paused&&state.outcome.Length==0)
            {
                accumulator+=Mathf.Min(Time.deltaTime,.2f);
                while(accumulator>=Step&&!paused){accumulator-=Step;Tick();}
            }
            if(paused)accumulator=0;
            if(placing.Active)presentation?.ShowGhost(placing.Kind,placing.X,placing.Y,ghostReason.Length==0);else presentation?.HideGhost();
            RenderUnits();presentation?.UpdateTransient();
        }

        HudLayout hud;int hudW=-1,hudH=-1;Rect hudSafe;
        HudLayout Hud(){var safe=Screen.safeArea;if(hudW!=Screen.width||hudH!=Screen.height||hudSafe!=safe){hudW=Screen.width;hudH=Screen.height;hudSafe=safe;hud=FirstMatchHud.Compute(Screen.width,Screen.height,safe);}return hud;}
        bool IsHud(Vector2 p)=>Hud().IsHud(p.y,Screen.height);
        public static bool GroundHit(Ray ray,out RaycastHit hit)=>Physics.Raycast(ray,out hit,100);
        void TryWorldTap(Vector2 point,bool append=false)
        {
            if(IsHud(point))return;
            var ray=gameCamera.ScreenPointToRay(point); if(!GroundHit(ray,out var hit)){Reject(FirstMatchHud.MissNotice,0,0,false);toast.Show(FirstMatchHud.MissNotice,Time.unscaledTime);return;}
            int x=Mathf.RoundToInt(hit.point.x), y=Mathf.RoundToInt(hit.point.z);
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject(FirstMatchHud.EndedNotice,x,y,true);return;}
            if(paused){Reject("Paused. Tap Resume to select or command.",x,y,true);return;}
            if(placing.Active){PlacementTap(x,y);return;}
            MatchUnit nearest=null;float d=1.6f;
            foreach(var u in state.units){if(u.team!=0&&FirstMatchVisibility.At(state.humanVisibility,u.x,u.y)!=2)continue;var feet=new Vector2(u.x,u.y);if(presentation!=null&&presentation.TryGetRenderedPosition(u.id,out var renderedFeet))feet=renderedFeet;float n=Vector2.Distance(feet,new Vector2(x,y));if(n<d){nearest=u;d=n;}}
            if(!append&&TrySelectSite(x,y,nearest!=null?d:9f))return;
            if(append){if(nearest!=null&&nearest.team==0)ToggleUnit(nearest);else Reject(FirstMatchSelection.SelectOnNotice,x,y,true);return;}
            if(nearest!=null){if(nearest.team==0&&FirstMatchGroup.IsGroup(selectedGroup))IssueGroupOrder("Move",x,y);else if(nearest.team==0){selected=nearest.id;siteSel=-1;selectedGroup.Clear();notice=nearest.kind+" #"+nearest.id+" selected.";presentation?.ShowMarker(nearest.x,nearest.y,MarkerKind.Select);Debug.Log("AI023_SELECT unit="+nearest.id+" kind="+nearest.kind);}else if(selected>0){Issue("Attack",nearest.x,nearest.y,nearest.id);}else Reject("Select a Footman or worker first.",x,y,true);}
            else switch(FirstMatchGroup.Route(selectedGroup,selected))
            {
                case GroundRoute.Group:IssueGroupOrder("Move",x,y);break;
                case GroundRoute.Single:Issue("Move",x,y,0);break;
                default:Reject("Select a unit first, then tap the ground.",x,y,true);break;
            }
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
            if(!FirstMatchSelection.Has(state,selectedGroup,selected)&&siteSel<=0)return;
            selected=-1;selectedGroup.Clear();siteSel=-1;notice="Selection cleared.";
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
            var h=Hud();float lo=h.BottomPixels,hi=Screen.height-h.TopPixels;
            box=Rect.MinMaxRect(box.xMin,Mathf.Max(box.yMin,lo),box.xMax,Mathf.Min(box.yMax,hi));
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
                if(m!=lastHover){lastHover=m;if(!IsHud(m)&&!mouseGesture.Dragging&&GroundHit(gameCamera.ScreenPointToRay(m),out var hit))placing.MoveTo(Mathf.RoundToInt(hit.point.x),Mathf.RoundToInt(hit.point.z));}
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
            else{selected=-1;selectedGroup.Clear();notice=FirstMatchPlacement.Label(b.kind)+" #"+b.id+" selected."+(b.kind=="Barracks"?" TRAIN FOOTMAN uses it.":"");}
            presentation?.ShowMarker(b.x,b.y,MarkerKind.Select);
            Debug.Log("AI075_SELECT site="+b.id+" kind="+b.kind+" order="+b.order);
            return true;
        }

        void ResumeSite(MatchUnit site)
        {
            if(!SelectGate())return;
            var ids=SelectedWorkers();
            var text=FirstMatchPlacement.Resume(state,ids,site,out var reason);
            Debug.Log("AI077_RESUME reason="+(reason.Length>0?reason:"ok")+" site="+site.id+" tick="+state.tick);
            if(text.Length>0){Reject(text,site.x,site.y,false);return;}
            foreach(var id in ids){var u=Find(id);if(u!=null&&u.order=="Build"&&u.work==site.id)u.walking=FirstMatchSimulation.WillWalk(state,u);}
            notice=FirstMatchPlacement.Label(site.kind)+" resumed. A Peasant is on the way. No second charge.";
            presentation?.ShowMarker(site.x,site.y,MarkerKind.Move);orderSeq++;Save();
        }

        void CancelSite(MatchUnit site)
        {
            if(!SelectGate())return;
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
            ResetPresentationViews();selectedGroup.Clear();selected=-1;lastIdle=0;placing.Cancel();siteSel=-1;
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
            var alive=new HashSet<int>();foreach(var u in state.units){alive.Add(u.id);if(!views.TryGetValue(u.id,out var obj)){obj=presentation.MakeEntity(u);views[u.id]=obj;}var next=u.walking?FirstMatchSimulation.NextCell(state,u):new Vector2Int(u.x,u.y);int pace=FirstMatchSimulation.Pace(u);float progress=u.walking?Mathf.Clamp01((u.movement+accumulator/Step)/pace):0f;presentation.UpdateEntity(obj,u,u.id==selected||selectedGroup.Contains(u.id),u.team==0||FirstMatchVisibility.At(state.humanVisibility,u.x,u.y)==2,next,progress,!paused);}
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
            if(state==null)return;
            EnsureHudStyles();
            var h=Hud();GUI.matrix=Matrix4x4.Scale(new Vector3(h.Scale,h.Scale,1));ApplyFont(h.Scale);
            DrawFrame(h.Top);
            int humanLimit=PopulationLimit(0);
            GUI.Label(h.Title,"ASH & IRON",titleStyle);
            DrawResource(h.Resources[0],goldIconTexture,"GOLD",state.bank[0]);
            DrawResource(h.Resources[1],woodIconTexture,"WOOD",state.bank[1]);
            DrawResource(h.Resources[2],stoneIconTexture,"STONE",state.bank[2]);
            DrawResource(h.Resources[3],foodIconTexture,"POP",state.used[0]+state.reserved[0],humanLimit);
            GUI.Label(h.Notice,notice,noticeStyle);
            DrawFrame(h.Bottom);
            DrawSelection(h,Find(selected)??(siteSel>0?state.buildings.Find(b=>b.id==siteSel):null),selectedGroup);
            DrawMinimap(h);
            var r0=h.Rows[0];
            bool live=state.outcome.Length==0;
            if(live){if(Btn(r0[0],"GOLD"))Issue("Gather",0,1,0);if(Btn(r0[1],"WOOD"))Issue("Gather",1,1,0);if(Btn(r0[2],"STONE"))Issue("Gather",2,1,0);if(Btn(r0[3],"MOVE")){notice="Tap a walkable destination.";}if(Btn(r0[4],"ATTACK")){notice="Tap an enemy unit or the Orc Hall.";}if(Btn(r0[5],"STOP",stopButtonStyle))Issue("Stop",0,0,0);}
            var rs=h.Rows[FirstMatchHud.SelectRow];
            if(live){int idleCount=FirstMatchSelection.IdleWorkers(state).Length;if(Btn(rs[0],FirstMatchSelection.IdleLabel+" ("+idleCount+")",idleCount>0?null:systemButtonStyle))SelectIdleWorker();if(Btn(rs[1],selectMode?FirstMatchSelection.SelectOnLabel:FirstMatchSelection.SelectLabel,selectMode?modeOnStyle:null))ToggleSelectMode();if((FirstMatchSelection.Has(state,selectedGroup,selected)||siteSel>0)&&Btn(rs[2],FirstMatchSelection.DeselectLabel))Deselect();}
            var rg=h.Rows[FirstMatchHud.GroupRow];
            if(live){if(Btn(rg[0],FirstMatchGroup.ArmyLabel+" ("+FirstMatchGroup.Army(state).Length+")"))SelectArmy();if(Btn(rg[1],FirstMatchSelection.WorkersLabel+" ("+FirstMatchSelection.Workers(state).Length+")"))SelectWorkers();if(Btn(rg[2],FirstMatchGroup.RetreatLabel,stopButtonStyle))IssueGroupOrder("Retreat",0,0);}
            var r1=h.Rows[FirstMatchHud.BuildRow];
            var site=siteSel>0?state.buildings.Find(b=>b.id==siteSel):null;int workerCount=SelectedWorkers().Length;
            switch(FirstMatchPlacement.Mode(placing.Active,FirstMatchPlacement.IsFoundation(site),workerCount))
            {
                case FirstMatchPlacement.RowMode.Placing:
                    if(Btn(FirstMatchHud.Span(r1,0,1),FirstMatchPlacement.ConfirmLabel,ghostReason.Length==0?modeOnStyle:systemButtonStyle))ConfirmPlacement();
                    if(Btn(FirstMatchHud.Span(r1,2,3),FirstMatchPlacement.CancelLabel,stopButtonStyle))CancelPlacement();
                    break;
                case FirstMatchPlacement.RowMode.Site:
                    if(FirstMatchPlacement.CanResume(state,site,workerCount)&&Btn(FirstMatchHud.Span(r1,0,2),FirstMatchPlacement.ResumeLabel))ResumeSite(site);
                    if(Btn(r1[3],FirstMatchPlacement.SiteCancelLabel,stopButtonStyle))CancelSite(site);
                    break;
                case FirstMatchPlacement.RowMode.Build:
                    for(int k=0;k<FirstMatchPlacement.BuildKinds.Length;k++)if(Btn(r1[k],FirstMatchPlacement.ButtonLabel(FirstMatchPlacement.BuildKinds[k])))BeginPlacement(FirstMatchPlacement.BuildKinds[k]);
                    break;
                default:
                    if(Btn(FirstMatchHud.Span(r1,0,2),"TRAIN FOOTMAN"))TrainHuman();if(Btn(r1[3],"CANCEL ("+HumanRecruitCount()+")"))CancelLastHumanRecruit();
                    break;
            }
            var r2=h.Rows[FirstMatchHud.SystemRow];
            if(state.outcome.Length>0){if(GUI.Button(FirstMatchHud.SystemRowRect(r2,1),FirstMatchHud.SystemButtons(true,paused)[0],systemButtonStyle))NewMatch();}
            else{
            if(Btn(r2[0],paused?"RESUME":"PAUSE",systemButtonStyle)){if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){paused=true;notice="Match ended. Tap NEW to start another match.";}else{paused=!paused;accumulator=0;Save();}}if(Btn(r2[1],"SAVE",systemButtonStyle))Save();if(Btn(r2[2],"NEW",systemButtonStyle)){NewMatch();}
            }
            if(placing.Active)DrawGhostLabel(h);
            DrawSelectBox(h);
            if(state.outcome.Length>0)GUI.Box(new Rect(20,h.Height*.42f,h.Width-40,100),state.outcome+"  ·  HQ destroyed");
            if(toast.Active(Time.unscaledTime))GUI.Box(h.Toast,toast.Text,toastStyle);
            GUI.matrix=Matrix4x4.identity;
        }
        int fontUnits=14;
        void ApplyFont(float scale){int u=FirstMatchHud.FontUnits(scale);if(u==fontUnits)return;fontUnits=u;foreach(var st in new[]{ghostOkStyle,ghostBadStyle,modeOnStyle,buttonStyle,systemButtonStyle,stopButtonStyle,toastStyle,noticeStyle,resourceStyle,statusStyle,miniLabelStyle})if(st!=null)st.fontSize=u;}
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
            var px=g.BoxRect;var r=new Rect(px.x/h.Scale,(Screen.height-px.yMax)/h.Scale,px.width/h.Scale,px.height/h.Scale);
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
        void DrawSelection(HudLayout h,MatchUnit unit,List<int> group)
        {
            var rect=h.Selection;DrawFrame(rect);var portraitRect=new Rect(rect.x+5,rect.y+5,52,52);GUI.DrawTexture(portraitRect,insetTexture);
            if(unit==null){GUI.Label(new Rect(rect.x+65,rect.y+8,rect.width-70,42),selectMode?"SELECT ON\nDrag a box or tap units":"NO UNIT SELECTED\nTap a friendly actor",statusStyle);return;}
            var portrait=presentation?.Portrait(unit);if(portrait!=null)GUI.DrawTexture(portraitRect,portrait,ScaleMode.ScaleToFit,true);
            int max=MaxHp(unit);string detail=unit.order;
            if(unit.order=="Building")detail="Building "+FirstMatchPlacement.Progress(unit)+"%";else if(unit.kind=="Barracks"&&unit.queued>0)detail="Ready  ·  QUEUE "+unit.queued;
            if(unit.cargo>0)detail+="  ·  CARRY "+unit.cargo;
            if(FirstMatchGroup.IsGroup(group)){GUI.Label(h.SelLine1,FirstMatchSelection.Counts(state,group),statusStyle);GUI.Label(h.SelLine2,FirstMatchGroup.Panel2,statusStyle);}
            else{GUI.Label(h.SelLine1,unit.kind.ToUpperInvariant()+"  HP "+Mathf.Max(0,unit.hp)+" / "+max,statusStyle);
            GUI.Label(h.SelLine2,detail,statusStyle);}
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
            if(Event.current.type==EventType.MouseDown&&map.Contains(Event.current.mousePosition))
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
        static int MaxHp(MatchUnit unit)
        {if(unit.kind.Contains("Hall"))return 1500;if(unit.kind=="Footman")return 96;if(unit.kind=="Grunt")return 94;if(unit.kind=="Peasant"||unit.kind=="Peon")return 55;if(unit.kind=="Barracks"||unit.kind=="Farm"||unit.kind==FirstMatchTroops.Range)return FirstMatchTroops.BuildMaxHp(unit.kind);return 110;}
        static Texture2D Solid(Color color){var texture=new Texture2D(1,1);texture.SetPixel(0,0,color);texture.Apply();return texture;}
        int PopulationLimit(int team)=>FirstMatchSimulation.PopulationLimit(state,team);
        int HumanRecruitCount()=>FirstMatchPlacement.CancelBarracks(state,siteSel)?.queued??0;
        void TrainHuman(){if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){notice="Match ended. Tap NEW to start another match.";return;}if(paused){notice="Resume before recruiting.";return;}var b=FirstMatchPlacement.TrainBarracks(state,siteSel);if(b==null||state.bank[0]<FirstMatchEconomy.FootmanGoldCost||state.used[0]+state.reserved[0]>=PopulationLimit(0)){notice="Barracks, 75 gold and free population required.";return;}state.bank[0]-=FirstMatchEconomy.FootmanGoldCost;state.reserved[0]++;b.queued++;if(state.buildings.FindAll(v=>v.team==0&&v.kind=="Barracks"&&v.order=="Ready").Count>1)notice="Footman queued at Barracks #"+b.id+".";Save();}
        void CancelLastHumanRecruit()
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){notice="Match ended. Tap NEW to start another match.";return;}
            if(paused){notice="Resume before canceling recruitment.";return;}
            var b=FirstMatchPlacement.CancelBarracks(state,siteSel);
            if(b==null){notice="No queued Footman to cancel.";return;}
            if(!FirstMatchRecruitment.TryCancelNewest(ref b.queued,ref b.cooldown,ref state.bank[0],ref state.reserved[0],FirstMatchEconomy.FootmanGoldCost))
            {notice="Recruitment queue could not be reconciled.";return;}
            notice="Newest Footman canceled. 75 gold and 1 population refunded.";
            Save();
        }
        void Pan(Vector2 pixelDelta){var right=gameCamera.transform.right;var forward=gameCamera.transform.up;Vector3 move=(right*pixelDelta.x+forward*pixelDelta.y)*(gameCamera.orthographicSize/Screen.height);move.y=0;gameCamera.transform.position+=move;}
    }
}

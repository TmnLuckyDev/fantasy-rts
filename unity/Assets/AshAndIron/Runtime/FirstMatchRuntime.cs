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
        readonly FirstMatchGesture touchGesture=new FirstMatchGesture(FirstMatchGesture.TouchSlopPixels), mouseGesture=new FirstMatchGesture(FirstMatchGesture.MouseSlopPixels);
        int touchPrimary=-1, orderSeq, rejectSeq;
        string notice = "Select a unit. Drag open land to pan.";
        Camera gameCamera;
        AshAndIronPresentation presentation;
        GUIStyle panelStyle, buttonStyle, titleStyle, noticeStyle, resourceStyle, statusStyle, miniLabelStyle;
        Texture2D brassTexture, insetTexture, goldIconTexture, woodIconTexture, stoneIconTexture, foodIconTexture, greenTexture, blackTexture, humanDotTexture, orcDotTexture;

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
                if(LoadSave()){paused=true;notice="Saved match ready. Tap Resume.";}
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
            state=new MatchState(); state.units.Clear(); state.buildings.Clear();
            Add(1,0,"Town Hall",5,13,1500); Add(2,0,"Peasant",4,10,55); Add(3,0,"Peasant",4,16,55); Add(4,0,"Peasant",7,15,55); Add(5,0,"Footman",8,12,96); Add(6,0,"Footman",8,14,96);
            Add(7,1,"Great Hall",30,13,1500); Add(8,1,"Peon",31,10,55); Add(9,1,"Peon",31,16,55); Add(10,1,"Peon",28,15,55); Add(11,1,"Grunt",27,12,94);
            state.humanVisibility=FirstMatchVisibility.Ensure(state.humanVisibility);
            FirstMatchVisibility.Recompute(state.humanVisibility,0,state.units,state.buildings);
            selected=-1;
        }

        void Add(int id,int team,string kind,int x,int y,int hp)
        { state.units.Add(new MatchUnit{id=id,team=team,kind=kind,x=x,y=y,hp=hp,targetX=x,targetY=y,order="Idle"}); }

        void Update()
        {
            telemetry?.Frame(state?.tick??0);
            if(Input.touchCount>0)
            {
                bool extra=Input.touchCount>1;
                for(int i=0;i<Input.touchCount;i++)
                {
                    var touch=Input.GetTouch(i);
                    if(touch.phase==TouchPhase.Began&&!extra){touchPrimary=touch.fingerId;touchGesture.Down(touch.position.x,touch.position.y,Time.unscaledTime,IsHud(touch.position));}
                    else if(extra||touch.phase==TouchPhase.Canceled)touchGesture.Invalidate();
                    if(touch.fingerId!=touchPrimary)continue;
                    if(touch.phase==TouchPhase.Moved){if(touchGesture.Move(touch.position.x,touch.position.y,out var px,out var py))Pan(new Vector2(px,py));}
                    else if(touch.phase==TouchPhase.Ended){if(touchGesture.Up(touch.position.x,touch.position.y,Time.unscaledTime))TryWorldTap(touch.position);}
                    else if(touch.phase==TouchPhase.Canceled)touchGesture.Cancel();
                }
            }
            else
            {
                if(touchGesture.Active)touchGesture.Cancel();
                var mouse=(Vector2)Input.mousePosition;
                if(Input.GetMouseButtonDown(0))mouseGesture.Down(mouse.x,mouse.y,Time.unscaledTime,IsHud(mouse));
                if(Input.GetMouseButton(0)&&mouseGesture.Move(mouse.x,mouse.y,out var mx,out var my))Pan(new Vector2(mx,my));
                if(Input.GetMouseButtonUp(0)&&mouseGesture.Up(mouse.x,mouse.y,Time.unscaledTime))TryWorldTap(mouse);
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
            if(!paused&&state.outcome.Length==0)
            {
                accumulator+=Mathf.Min(Time.deltaTime,.2f);
                while(accumulator>=Step&&!paused){accumulator-=Step;Tick();}
            }
            if(paused)accumulator=0;
            RenderUnits();presentation?.UpdateTransient();
        }

        float ControlH=>FirstMatchGesture.ControlHeight(HudScale);
        float PanelH=>82f+3f*ControlH+16f;
        bool IsHud(Vector2 p)=>p.y<PanelH*HudScale||p.y>Screen.height-96f*HudScale;
        float HudScale=>Mathf.Min(Screen.width/420f,Screen.height/740f);
        void TryWorldTap(Vector2 point)
        {
            if(IsHud(point))return;
            var ray=gameCamera.ScreenPointToRay(point); if(!Physics.Raycast(ray,out var hit,100))return;
            int x=Mathf.RoundToInt(hit.point.x), y=Mathf.RoundToInt(hit.point.z);
            if(paused){Reject("Paused. Tap Resume to select or command.",x,y,true);return;}
            MatchUnit nearest=null;float d=1.6f;
            foreach(var u in state.units){if(u.team!=0&&FirstMatchVisibility.At(state.humanVisibility,u.x,u.y)!=2)continue;var feet=new Vector2(u.x,u.y);if(presentation!=null&&presentation.TryGetRenderedPosition(u.id,out var renderedFeet))feet=renderedFeet;float n=Vector2.Distance(feet,new Vector2(x,y));if(n<d){nearest=u;d=n;}}
            if(nearest!=null){if(nearest.team==0){selected=nearest.id;notice=nearest.kind+" #"+nearest.id+" selected.";presentation?.ShowMarker(nearest.x,nearest.y,MarkerKind.Select);Debug.Log("AI023_SELECT unit="+nearest.id+" kind="+nearest.kind);}else if(selected>0){Issue("Attack",nearest.x,nearest.y,nearest.id);}else Reject("Select a Footman or worker first.",x,y,true);}
            else if(selected>0)Issue("Move",x,y,0);
            else Reject("Select a unit first, then tap the ground.",x,y,true);
        }

        void Reject(string message,int x,int y,bool world)
        {
            notice=message;rejectSeq++;telemetry?.Intent(world?"world":"hud",false,"reason="+rejectSeq);
            Debug.Log("AI023_REJECT seq="+rejectSeq+" reason="+message);
            if(world)presentation?.ShowMarker(x,y,MarkerKind.Reject);
        }

        void Issue(string order,int x,int y,int target)
        {
            bool world=order!="Gather";
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){Reject("Match ended. Tap NEW to start another match.",x,y,world);return;}
            if(paused){Reject("Resume before issuing orders.",x,y,world);return;}
            var u=Find(selected);if(u==null||u.team!=0){Reject("Select a unit first.",x,y,world);return;}
            if(order=="Gather")
            {
                if(!IsWorker(u)){Reject("Only Peasants and Peons can gather.",x,y,false);return;}
                u.order="Gather";u.resource=Mathf.Clamp(x,0,2);u.work=0;notice="Worker assigned. It will gather and deliver.";
            }
            else
            {
                if(order=="Attack"&&!IsCombat(u)){Reject("Only Footmen and Grunts can attack.",x,y,true);return;}
                var enemy=state.units.Find(e=>e.id==target&&e.team!=u.team);
                if(order=="Attack"&&(enemy==null||(!IsCombat(enemy)&&enemy.kind!="Town Hall"&&enemy.kind!="Great Hall"))){Reject("That target cannot be attacked.",x,y,true);return;}
                if(order=="Attack"&&!FirstMatchVisibility.CanTarget(u,enemy,state.humanVisibility)){Reject("Target is hidden by fog. Scout it again.",x,y,true);return;}
                x=Mathf.Clamp(x,1,34);y=Mathf.Clamp(y,1,24);u.order=order;u.targetX=x;u.targetY=y;u.work=target;notice=order+" order accepted.";
                u.walking=WillWalkContinuously(u);
                presentation?.ShowMarker(x,y,order=="Attack"?MarkerKind.Attack:MarkerKind.Move);
            }
            orderSeq++;telemetry?.Intent(world?"world":"hud",true,"order="+order+" unit="+u.id);
            Debug.Log("AI023_ORDER seq="+orderSeq+" order="+order+" unit="+u.id+" x="+x+" y="+y+" target="+target+" tick="+state.tick);
            Save();
        }

        void Tick()
        {
            state.tick++;
            if(density){if(state.tick%20==0)FirstMatchDensityFixture.Drive(state);}
            else if(state.tick%20==0) ThinkOrcs();
            foreach(var u in state.units)u.walking=false;
            foreach(var u in state.units.ToArray())
            {
                if(u.hp<=0)continue;
                if(u.order=="Gather") GatherTick(u);
                else if(u.order=="Build") BuildTick(u);
                else if(u.order=="Recruit") RecruitTick(u);
                else if(u.order=="Move"||u.order=="Attack") MoveTick(u);
                else if(u.order=="Raid"||u.order=="Guard") CombatTick(u);
            }
            state.units.RemoveAll(u=>u.hp<=0);
            foreach(var b in state.buildings) if(b.hp>0&&b.order=="Build") b.work++;
            foreach(var b in state.buildings) if(b.hp>0&&b.queued>0&&b.order=="Ready") ProductionTick(b);
            foreach(var u in state.units)if(u.order!="Raid"&&u.order!="Guard")u.walking=WillWalkContinuously(u);
            state.humanVisibility=FirstMatchVisibility.Ensure(state.humanVisibility);
            FirstMatchVisibility.Recompute(state.humanVisibility,0,state.units,state.buildings);
            CheckResult();
            telemetry?.AfterTick(state,gameCamera);
            if(state.tick%20==0||state.outcome.Length>0)Save();
        }

        void GatherTick(MatchUnit u)
        {
            int gx=u.team==0?(u.resource==0?2:u.resource==1?2:9):(u.resource==0?33:u.resource==1?33:26);
            int gy=u.team==0?(u.resource==0?9:u.resource==1?17:18):(u.resource==0?9:u.resource==1?17:18);
            if(u.cargo==0){if(Math.Abs(u.x-gx)>1||Math.Abs(u.y-gy)>1){u.targetX=gx;u.targetY=gy;Walk(u);return;}u.work++;if(u.work<30)return;u.cargo=u.resource==0?30:u.resource==1?35:25;u.cargoType=u.resource;u.work=0;}
            var hq=state.units.Find(v=>v.team==u.team&&(v.kind=="Town Hall"||v.kind=="Great Hall"));
            if(hq!=null&&Distance(u,hq)<=2){state.bank[u.team*3+u.cargoType]+=u.cargo;u.cargo=0;u.work=0;notice=u.team==0?"Resource delivered.":notice;}
            else if(hq!=null){u.targetX=hq.x;u.targetY=hq.y;Walk(u);}
        }

        void BuildTick(MatchUnit u)
        {
            var b=state.buildings.Find(v=>v.id==u.work&&v.team==u.team&&v.order=="Building"); if(b==null)return;
            int duration=b.kind=="Farm"?100:140,maxHp=b.kind=="Farm"?310:550;
            if(Distance(u,b)<=1){b.work++;b.hp=110+(maxHp-110)*b.work/duration;if(b.work>=duration){b.work=duration;b.order="Ready";u.order="Gather";notice=b.kind+" complete.";}}
            else {u.targetX=b.x;u.targetY=b.y;Walk(u);}
        }
        void RecruitTick(MatchUnit u)
        {
            u.work++;if(u.work<95)return;
            int team=u.team;var barr=state.buildings.Find(b=>b.team==team&&b.order=="Ready");if(barr==null){u.order="Idle";return;}
            Add(state.nextId++,team,team==0?"Footman":"Grunt",barr.x+(team==0?1:-1),barr.y,team==0?96:94);state.used[team]++;state.reserved[team]=Math.Max(0,state.reserved[team]-1);u.order="Idle";u.work=0;
        }
        void ProductionTick(MatchUnit building)
        {
            building.cooldown++;
            if(building.cooldown<95)return;
            int team=building.team;
            Add(state.nextId++,team,team==0?"Footman":"Grunt",building.x+(team==0?1:-1),building.y,team==0?96:94);
            building.cooldown=0;building.queued--;state.used[team]++;state.reserved[team]=Math.Max(0,state.reserved[team]-1);
        }
        void Walk(MatchUnit u)
        {
            u.walking=true;
            u.movement++;int pace=IsWorker(u)?8:9;if(u.movement<pace)return;u.movement=0;
            if(u.x==u.targetX&&u.y==u.targetY){u.order="Idle";u.walking=false;return;}
            var next=FirstMatchPath.NextStep(u.x,u.y,u.targetX,u.targetY);
            u.x=next.x;u.y=next.y;
        }
        void MoveTick(MatchUnit u)
        {
            if(u.order=="Attack") {var target=state.units.Find(v=>v.id==u.work);if(target==null||target.hp<=0){u.order="Idle";return;}if(Distance(u,target)<=1){if(FirstMatchCombat.AdvanceCooldown(ref u.cooldown))Strike(u,target);return;}u.targetX=target.x;u.targetY=target.y;}
            Walk(u);
        }
        void CombatTick(MatchUnit u)
        {
            if(!FirstMatchCombat.AdvanceCooldown(ref u.cooldown))return;
            MatchUnit target=null;float best=3.1f;
            foreach(var e in state.units) if(e.team!=u.team&&e.hp>0&&(e.kind=="Footman"||e.kind=="Grunt")){float d=Distance(u,e);if(d<best){best=d;target=e;}}
            if(target!=null){Strike(u,target);return;}
            if(u.team==1&&u.order=="Raid")
            {
                if(u.work<4){int[] wx={24,19,14,9};u.targetX=wx[u.work];u.targetY=13;if(u.x==u.targetX&&u.y==u.targetY)u.work++;else Walk(u);return;}
                var h=state.units.Find(e=>e.team==0&&e.kind=="Town Hall");if(h!=null){if(Distance(u,h)<=1)Strike(u,h);else {u.targetX=h.x;u.targetY=h.y;Walk(u);}}
            }
        }
        void Strike(MatchUnit a,MatchUnit b){telemetry?.Strike(a.id,state.tick);FirstMatchCombat.ApplyHit(a.kind,b.kind,ref b.hp);a.cooldown=FirstMatchCombat.StrikeCooldownTicks;if(b.hp<=0&&FirstMatchCombat.UsesPopulation(b.kind))state.used[b.team]=Math.Max(0,state.used[b.team]-1);}

        void ThinkOrcs()
        {
            foreach(var id in new[]{8,9,10}){var u=Find(id);if(u==null||u.order!="Idle")continue;u.order="Gather";u.resource=id==8?0:id==9?1:2;u.targetY=1;}
            var barr=state.buildings.Find(b=>b.team==1);
            if(barr==null&&state.bank[4]>=90&&state.bank[5]>=45){state.bank[4]-=90;state.bank[5]-=45;barr=new MatchUnit{id=state.nextId++,team=1,kind="War Barracks",x=26,y=9,hp=110,order="Building"};state.buildings.Add(barr);var builder=Find(10);if(builder!=null){builder.order="Build";builder.work=barr.id;}}
            int gruntCount=0;foreach(var unit in state.units)if(unit.team==1&&unit.kind=="Grunt")gruntCount++;
            if(barr!=null&&barr.order=="Ready"&&gruntCount+state.reserved[1]<3&&state.bank[3]>=75){state.bank[3]-=75;state.reserved[1]++;barr.queued++;}
            if(barr!=null&&barr.order=="Ready")
            {
                var guard=Find(11);if(guard!=null&&guard.order=="Idle")guard.order="Guard";
                if(state.tick>=1600)foreach(var raider in state.units)if(raider.team==1&&raider.kind=="Grunt"&&raider.id!=11&&raider.order=="Idle")raider.order="Raid";
            }
        }

        void CheckResult()
        {
            var human=Find(1);var orc=Find(7);
            if(state.outcome.Length>0)return;
            state.outcome=FirstMatchCombat.ResolveOutcome(human!=null&&human.hp>0,orc!=null&&orc.hp>0);
            if(state.outcome.Length>0){state.outcomeReason="headquarters";paused=true;telemetry?.Marker("OUTCOME","result="+state.outcome);notice=state.outcome+". Headquarters destroyed.";}
        }
        MatchUnit Find(int id)=>state.units.Find(u=>u.id==id);
        static bool IsWorker(MatchUnit u)=>u.kind=="Peasant"||u.kind=="Peon";
        static bool IsCombat(MatchUnit u)=>u.kind=="Footman"||u.kind=="Grunt";
        bool WillWalkContinuously(MatchUnit u)
        {
            if(u.order=="Move")return u.x!=u.targetX||u.y!=u.targetY;
            if(u.order=="Attack")
            {var target=state.units.Find(v=>v.id==u.work&&v.hp>0);return target!=null&&Distance(u,target)>1;}
            if(u.order=="Gather")
            {
                int gx=u.team==0?(u.resource==0?2:u.resource==1?2:9):(u.resource==0?33:u.resource==1?33:26);
                int gy=u.team==0?(u.resource==0?9:u.resource==1?17:18):(u.resource==0?9:u.resource==1?17:18);
                if(u.cargo==0)return Math.Abs(u.x-gx)>1||Math.Abs(u.y-gy)>1;
                var hq=state.units.Find(v=>v.team==u.team&&(v.kind=="Town Hall"||v.kind=="Great Hall"));
                return hq!=null&&Distance(u,hq)>2;
            }
            if(u.order=="Build")
            {var building=state.buildings.Find(v=>v.id==u.work&&v.team==u.team&&v.order=="Building");return building!=null&&Distance(u,building)>1;}
            return false;
        }
        static float Distance(MatchUnit a,MatchUnit b)=>Vector2.Distance(new Vector2(a.x,a.y),new Vector2(b.x,b.y));
        void Save()
        {
            if(state==null||saveRecoveryRequired||density)return;
            try{MatchSaveStore.Save(SavePath,state);}
            catch(Exception e){notice="Save failed: "+e.Message;}
        }
        bool LoadSave()
        {
            if(!MatchSaveStore.TryLoad(SavePath,out state,out var result))return false;
            ResetPresentationViews();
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
            var alive=new HashSet<int>();foreach(var u in state.units){alive.Add(u.id);if(!views.TryGetValue(u.id,out var obj)){obj=presentation.MakeEntity(u);views[u.id]=obj;}var next=u.walking?FirstMatchPath.NextStep(u.x,u.y,u.targetX,u.targetY):new Vector2Int(u.x,u.y);int pace=IsWorker(u)?8:9;float progress=u.walking?Mathf.Clamp01((u.movement+accumulator/Step)/pace):0f;presentation.UpdateEntity(obj,u,u.id==selected,u.team==0||FirstMatchVisibility.At(state.humanVisibility,u.x,u.y)==2,next,progress,!paused);}
            foreach(var b in state.buildings){alive.Add(b.id);if(!views.TryGetValue(b.id,out var obj)){obj=presentation.MakeEntity(b);views[b.id]=obj;}presentation.UpdateEntity(obj,b,b.id==selected,b.team==0||FirstMatchVisibility.At(state.humanVisibility,b.x,b.y)==2,new Vector2(b.x,b.y),0f,!paused);}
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
            float scale=HudScale;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));GUI.skin.label.fontSize=14;GUI.skin.button.fontSize=13;
            float width=Screen.width/scale,height=Screen.height/scale;var bar=new Rect(0,0,width,96);DrawFrame(bar);
            int humanLimit=PopulationLimit(0);
            GUI.Label(new Rect(12,7,width-24,24),"ASH & IRON",titleStyle);
            float resourceX=Mathf.Max(116,width-292);DrawResource(new Rect(resourceX,7,70,25),goldIconTexture,"GOLD",state.bank[0]);
            DrawResource(new Rect(resourceX+72,7,70,25),woodIconTexture,"WOOD",state.bank[1]);
            DrawResource(new Rect(resourceX+144,7,70,25),stoneIconTexture,"STONE",state.bank[2]);
            DrawResource(new Rect(resourceX+216,7,70,25),foodIconTexture,"POP",state.used[0]+state.reserved[0],humanLimit);
            GUI.Label(new Rect(12,39,width-24,49),notice,noticeStyle);
            var panel=new Rect(0,height-PanelH,width,PanelH);DrawFrame(panel);
            var selectedUnit=Find(selected);
            DrawSelection(new Rect(8,panel.y+8,width-118,62),selectedUnit);
            DrawMinimap(new Rect(width-104,panel.y+8,96,62));
            GUILayout.BeginArea(new Rect(8,panel.y+76,width-16,panel.height-82));
            GUILayout.BeginHorizontal();if(Button("GOLD",68))Issue("Gather",0,1,0);if(Button("WOOD",68))Issue("Gather",1,1,0);if(Button("STONE",68))Issue("Gather",2,1,0);if(Button("MOVE",68)){notice="Tap a walkable destination.";}if(Button("ATTACK",68)){notice="Tap an enemy unit or the Orc Hall.";}GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();if(Button("BARRACKS",96))BuildHuman();if(Button("FARM",68))BuildFarm();if(Button("TRAIN FOOTMAN",120))TrainHuman();if(Button("CANCEL ("+HumanRecruitCount()+")",92))CancelLastHumanRecruit();GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();if(Button(paused?"RESUME":"PAUSE",104)){if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){paused=true;notice="Match ended. Tap NEW to start another match.";}else{paused=!paused;accumulator=0;Save();}}if(Button("SAVE",82))Save();if(Button("NEW",76)){NewMatch();}GUILayout.EndHorizontal();GUILayout.EndArea();
            if(state.outcome.Length>0)GUI.Box(new Rect(20,height*.42f,width-40,100),state.outcome+"  ·  HQ destroyed");
            GUI.matrix=Matrix4x4.identity;
        }
        bool Button(string text,int width)=>GUILayout.Button(text,buttonStyle,GUILayout.Width(width),GUILayout.Height(ControlH));
        void EnsureHudStyles()
        {
            if(panelStyle!=null)return;
            panelStyle=new GUIStyle(GUI.skin.box){normal={background=Solid(new Color(.07f,.13f,.14f,.97f)),textColor=new Color(.94f,.78f,.48f)},fontSize=22,alignment=TextAnchor.MiddleCenter,border=new RectOffset(3,3,3,3)};
            buttonStyle=new GUIStyle(GUI.skin.button){normal={background=Solid(new Color(.12f,.21f,.22f,1)),textColor=new Color(.96f,.86f,.68f)},hover={background=Solid(new Color(.19f,.31f,.31f,1)),textColor=Color.white},active={background=Solid(new Color(.72f,.48f,.19f,1)),textColor=Color.white},fontSize=12,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,border=new RectOffset(3,3,3,3)};
            titleStyle=new GUIStyle(GUI.skin.label){fontSize=16,fontStyle=FontStyle.Bold,normal={textColor=new Color(.94f,.74f,.42f)}};
            noticeStyle=new GUIStyle(GUI.skin.label){fontSize=13,normal={textColor=new Color(.88f,.92f,.86f)},wordWrap=true};
            resourceStyle=new GUIStyle(GUI.skin.label){fontSize=10,fontStyle=FontStyle.Bold,normal={textColor=new Color(.96f,.89f,.72f)},alignment=TextAnchor.MiddleLeft};
            statusStyle=new GUIStyle(GUI.skin.label){fontSize=12,fontStyle=FontStyle.Bold,normal={textColor=new Color(.95f,.86f,.68f)},alignment=TextAnchor.UpperLeft};
            miniLabelStyle=new GUIStyle(GUI.skin.label){fontSize=9,fontStyle=FontStyle.Bold,normal={textColor=new Color(.94f,.78f,.48f)},alignment=TextAnchor.UpperCenter};
            brassTexture=Solid(new Color(.67f,.43f,.18f));insetTexture=Solid(new Color(.055f,.105f,.115f,.98f));
            goldIconTexture=Solid(new Color(.93f,.68f,.18f));woodIconTexture=Solid(new Color(.42f,.27f,.12f));stoneIconTexture=Solid(new Color(.58f,.63f,.60f));foodIconTexture=Solid(new Color(.35f,.57f,.72f));
            greenTexture=Solid(new Color(.25f,.68f,.32f));blackTexture=Solid(Color.black);humanDotTexture=Solid(new Color(.25f,.62f,.9f));orcDotTexture=Solid(new Color(.85f,.25f,.12f));
        }
        void DrawFrame(Rect rect)
        {GUI.DrawTexture(rect,brassTexture);GUI.DrawTexture(new Rect(rect.x+3,rect.y+3,rect.width-6,rect.height-6),insetTexture);}
        void DrawResource(Rect rect,Texture2D icon,string label,int value,int limit=-1)
        {
            GUI.DrawTexture(new Rect(rect.x,rect.y+4,16,16),brassTexture);GUI.DrawTexture(new Rect(rect.x+2,rect.y+6,12,12),icon);
            GUI.Label(new Rect(rect.x+20,rect.y,rect.width-20,12),label,resourceStyle);
            GUI.Label(new Rect(rect.x+20,rect.y+11,rect.width-20,14),limit<0?value.ToString():value+"/"+limit,resourceStyle);
        }
        void DrawSelection(Rect rect,MatchUnit unit)
        {
            DrawFrame(rect);var portraitRect=new Rect(rect.x+5,rect.y+5,52,52);GUI.DrawTexture(portraitRect,insetTexture);
            if(unit==null){GUI.Label(new Rect(rect.x+65,rect.y+12,rect.width-70,42),"NO UNIT SELECTED\nTap a friendly actor",statusStyle);return;}
            var portrait=presentation?.Portrait(unit);if(portrait!=null)GUI.DrawTexture(portraitRect,portrait,ScaleMode.ScaleToFit,true);
            int max=MaxHp(unit);string detail="HP "+Mathf.Max(0,unit.hp)+" / "+max+"\n"+unit.order;
            if(unit.cargo>0)detail+="  ·  CARRY "+unit.cargo;
            GUI.Label(new Rect(rect.x+65,rect.y+7,rect.width-70,42),unit.kind.ToUpperInvariant()+"\n"+detail,statusStyle);
            var health=new Rect(rect.x+65,rect.y+50,Mathf.Max(20,rect.width-73),7);GUI.DrawTexture(health,blackTexture);health.width*=Mathf.Clamp01(unit.hp/(float)Mathf.Max(1,max));GUI.DrawTexture(health,greenTexture);
        }
        void DrawMinimap(Rect rect)
        {
            DrawFrame(rect);var map=new Rect(rect.x+4,rect.y+13,rect.width-8,rect.height-17);GUI.DrawTexture(map,greenTexture);
            foreach(var u in state.units)DrawMiniActor(map,u);
            foreach(var b in state.buildings)DrawMiniActor(map,b);
            var cameraTarget=new Vector2(gameCamera.transform.position.x,gameCamera.transform.position.z+CameraGroundForward);
            var cameraDot=new Rect(map.x+cameraTarget.x/W*map.width-2,map.y+(1-cameraTarget.y/H)*map.height-2,4,4);GUI.DrawTexture(cameraDot,brassTexture);
            GUI.Label(new Rect(rect.x,rect.y,rect.width,13),"FIRST LAND",miniLabelStyle);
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
            float size=unit.kind.Contains("Hall")?6:unit.kind.Contains("Barracks")||unit.kind=="Farm"?5:3;
            var dot=new Rect(map.x+unit.x/(float)W*map.width-size*.5f,map.y+(1-unit.y/(float)H)*map.height-size*.5f,size,size);
            GUI.DrawTexture(dot,unit.team==0?humanDotTexture:orcDotTexture);
        }
        static int MaxHp(MatchUnit unit)
        {if(unit.kind.Contains("Hall"))return 1500;if(unit.kind=="Footman")return 96;if(unit.kind=="Grunt")return 94;if(unit.kind=="Peasant"||unit.kind=="Peon")return 55;return 110;}
        static Texture2D Solid(Color color){var texture=new Texture2D(1,1);texture.SetPixel(0,0,color);texture.Apply();return texture;}
        void BuildHuman(){if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){notice="Match ended. Tap NEW to start another match.";return;}if(paused){notice="Resume before building.";return;}if(state.bank[1]<90||state.bank[2]<45||state.buildings.Exists(b=>b.team==0&&b.kind=="Barracks")){notice="Need 90 wood, 45 stone and no existing Barracks.";return;}state.bank[1]-=90;state.bank[2]-=45;var b=new MatchUnit{id=state.nextId++,team=0,kind="Barracks",x=9,y=9,hp=110,order="Building"};state.buildings.Add(b);var w=Find(2);if(w!=null){w.order="Build";w.work=b.id;}Save();}
        void BuildFarm(){if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){notice="Match ended. Tap NEW to start another match.";return;}if(paused){notice="Resume before building.";return;}if(state.buildings.Exists(b=>b.team==0&&b.kind=="Farm")){notice="A Farm already exists.";return;}if(state.bank[1]<70||state.bank[2]<20){notice="Farm needs 70 wood and 20 stone.";return;}state.bank[1]-=70;state.bank[2]-=20;var b=new MatchUnit{id=state.nextId++,team=0,kind="Farm",x=9,y=16,hp=110,order="Building"};state.buildings.Add(b);var w=Find(3);if(w!=null){w.order="Build";w.work=b.id;}Save();}
        int PopulationLimit(int team){int cap=10;foreach(var b in state.buildings)if(b.team==team&&b.kind=="Farm"&&b.order=="Ready")cap+=10;return cap;}
        int HumanRecruitCount(){var b=state.buildings.Find(v=>v.team==0&&v.order=="Ready"&&v.kind=="Barracks");return b?.queued??0;}
        void TrainHuman(){if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){notice="Match ended. Tap NEW to start another match.";return;}if(paused){notice="Resume before recruiting.";return;}var b=state.buildings.Find(v=>v.team==0&&v.order=="Ready"&&v.kind=="Barracks");if(b==null||state.bank[0]<FirstMatchEconomy.FootmanGoldCost||state.used[0]+state.reserved[0]>=PopulationLimit(0)){notice="Barracks, 75 gold and free population required.";return;}state.bank[0]-=FirstMatchEconomy.FootmanGoldCost;state.reserved[0]++;b.queued++;Save();}
        void CancelLastHumanRecruit()
        {
            if(!FirstMatchCombat.CanAcceptGameplay(state.outcome)){notice="Match ended. Tap NEW to start another match.";return;}
            if(paused){notice="Resume before canceling recruitment.";return;}
            var b=state.buildings.Find(v=>v.team==0&&v.order=="Ready"&&v.kind=="Barracks"&&v.queued>0);
            if(b==null){notice="No queued Footman to cancel.";return;}
            if(!FirstMatchRecruitment.TryCancelNewest(ref b.queued,ref b.cooldown,ref state.bank[0],ref state.reserved[0],FirstMatchEconomy.FootmanGoldCost))
            {notice="Recruitment queue could not be reconciled.";return;}
            notice="Newest Footman canceled. 75 gold and 1 population refunded.";
            Save();
        }
        void Pan(Vector2 pixelDelta){var right=gameCamera.transform.right;var forward=gameCamera.transform.up;Vector3 move=(right*pixelDelta.x+forward*pixelDelta.y)*(gameCamera.orthographicSize/Screen.height);move.y=0;gameCamera.transform.position+=move;}
    }
}

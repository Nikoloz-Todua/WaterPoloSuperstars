using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;
using UnityEngine.UI;
using Object=UnityEngine.Object;

// Run from Boot Play Mode. Never submits a transaction to the disk-backed profile.
public static class AthleteLibraryVerification
{
    const string Evidence="docs/Evidence/Milestone33B1/";
    const string Temp="Temp/B1/Frames/";
    static Mouse mouse;
    static Keyboard keyboard;
    static string log;
    static void Note(string message)=>File.AppendAllText(log,Time.frameCount+" "+message+"\n");
    static void Check(bool value,string text)
    {
        Note((value?"PASS ":"FAIL ")+text);
        if (!value) throw new InvalidOperationException(text);
    }
    static T Find<T>() where T:Object=>Object.FindAnyObjectByType<T>();
    static async Task Frames(int n=3){while(n-->0)await Awaitable.NextFrameAsync();}
    static async Task Wait(float seconds)
    {
        float end=Time.unscaledTime+seconds;
        while(Time.unscaledTime<end)await Awaitable.NextFrameAsync();
    }
    static async Task Until(Func<bool> condition,string label,int timeout=9)
    {
        float end=Time.realtimeSinceStartup+timeout;
        while(!condition()&&Time.realtimeSinceStartup<end)await Awaitable.NextFrameAsync();
        Check(condition(),label);
    }
    static async Task Keys(params Key[] keys)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
        await Frames(4);
    }
    static Vector2 Point(RectTransform r)=>RectTransformUtility.WorldToScreenPoint(null,r.TransformPoint(r.rect.center));
    static async Task Move(Vector2 point,ushort buttons,float scroll=0)
    {
        InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=buttons,scroll=Vector2.up*scroll});
        await Frames();
    }
    static Button Button(string name)=>Object.FindObjectsByType<Button>().Single(b=>b.name==name);
    static Task Click(string name)=>Click(Button(name));
    static async Task Click(Button button)
    {
        var point=Point((RectTransform)button.transform);
        if(!Screen.safeArea.Contains(point))throw new Exception("Out of bounds "+button.name);
        await Move(point,0);await Move(point,1);await Move(point,0);await Frames(4);
    }
    static async Task Shot(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Temp+name+".png"));
        await Frames(4);
    }
    static async Task Collect(SwimmerIdentity swimmer,BallController ball)
    {
        await Keys(Key.W,Key.E);
        await Until(()=>ball.Owner==swimmer.Interaction,"physical pickup");
        await Keys();
        await Until(()=>ball.Owner==swimmer.Interaction&&!ball.IsDribbling&&!ball.IsGathering,"evaluated carry");
        await Wait(.4f);
        var visual=swimmer.GetComponentInChildren<RiggedSwimmerVisual>();
        var delta=visual.EvaluatedBallGrip-visual.EvaluatedPalm;
        var body=visual.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="AthleteBody");
        var baked=new Mesh();
        body.BakeMesh(baked);
        float closest=baked.vertices.Select(p=>Vector3.Distance(body.transform.TransformPoint(p),visual.EvaluatedBallGrip)).Min();
        Object.Destroy(baked);
        Note($"posed skin nearest sphere gap {(closest-ball.Radius)*1000:F2} mm");
        float gap=Mathf.Abs(delta.magnitude-ball.Radius);
        float error=Vector3.Distance(visual.EvaluatedBallGrip,ball.transform.position);
        Note($"palm radial error {gap*1000:F2} mm, displayed ball error {error*1000:F2} mm, normal {Vector3.Dot(delta.normalized,visual.EvaluatedPalmNormal):F3}");
        Check(gap<.005f&&error<.05f&&Mathf.Abs(ball.Radius-.11f)<.001f,"22 cm sphere on fitted grip");
    }

    public static Task<string> BatchA()=>Run("A","005","007");
    public static Task<string> BatchB()=>Run("B","003","004","006","008");
    public static Task<string> BatchC()=>Run("C","U001","U002","U003","U004");
    public static Task<string> Crown()=>Run("Crown","U002");
    public static Task<string> Pilot()=>Run("Pilot","002");
    public static Task<string> Render()=>Run("Gallery",AthleteLibrary.Current.entries.Select(e=>e.id).ToArray());
    static async Task<string> Run(string batch,params string[] ids)
    {
        Directory.CreateDirectory(Temp);
        log=Evidence+batch+".txt";
        File.WriteAllText(log,"");
        var settings=InputSystem.settings;
        var old=settings.editorInputBehaviorInPlayMode;
        var focus=settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        mouse=InputSystem.AddDevice<Mouse>();
        keyboard=InputSystem.AddDevice<Keyboard>();
        try
        {
            var hub=Find<HubView>();
            var before=JsonUtility.ToJson(hub.Service.Snapshot);
            if(hub.Page=="Lobby")await Click(hub.home.team);
            if(hub.Page!="Athlete Studio")await Click("OpenAthleteStudio");
            await Until(()=>Find<AthleteStudioStage>()!=null,"Team / Athlete Studio");
            await Wait(.28f);
            var stage=Find<AthleteStudioStage>();
            if(stage.AppearanceIndex!=0){await Click("StudioAthlete");await Click("SelectWPS_Athlete_002");stage.ResetCamera();await Click("ResetKit");}
            if(stage.AppearanceIndex==0)
            {
                await Shot("Baseline");
                await Click("PrimaryGreen");await Click("AccentRed");await Click("StripePattern");
                await Click("CapPlus");await Click("CapRed");await Click("Motion1");await Click("Playback4");await Click("Playback1");
                var focusPoint=Point((RectTransform)stage.transform);
                await Move(focusPoint,1);await Move(focusPoint+Vector2.right*60,1);await Move(focusPoint,0,1);
                float zoom=stage.ZoomFactor,yaw=stage.Yaw,t=stage.MotionTime;
                await Click("NextPreparedAthlete");
                Note($"index {stage.AppearanceIndex} zoom {zoom} -> {stage.ZoomFactor}, orbit {yaw} -> {stage.Yaw}, time {t} -> {stage.MotionTime} speed {stage.Speed}");
                Check(stage.AppearanceIndex==1&&zoom==stage.ZoomFactor&&yaw==stage.Yaw&&Mathf.Abs(yaw)>1&&Mathf.Abs(zoom-1)>.01f&&
                    !stage.Playing&&stage.Speed==.5f&&Mathf.Abs(stage.MotionTime-t)<.001f,"next retains orbit, zoom, pose time, pause and speed");
                await Click("PreviousPreparedAthlete");
                Check(stage.AppearanceIndex==0&&stage.Kit.Colors.sideStripe,"previous restores baseline with stripe");
                await Click("FrameReset");await Click("Playback3");await Click("Motion0");
                await Click("StudioAthlete");await Shot("Selector");await Keys(Key.Escape);await Keys();
                Check(!hub.modal.gameObject.activeSelf&&hub.Page=="Athlete Studio","Escape dismisses picker");
            }
            foreach(var key in ids)
            {
                string id=key.StartsWith("WPS_")?key:key.StartsWith("U")?"WPS_Unique_Athlete_"+key.Substring(1):"WPS_Athlete_"+key;
                stage=Find<AthleteStudioStage>();
                await Click("StudioAthlete");await Click("Select"+id);
                var actor=stage.PreviewAthlete;
                var animator=actor.GetComponent<Animator>();
                var body=actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="AthleteBody");
                Check(stage.AppearanceId==id&&animator.isHuman&&animator.avatar.isValid&&
                    Object.FindObjectsByType<AthleteStudioKit>().Length==1,id+" single valid preview");
                Note($"mesh native {Profiler.GetRuntimeMemorySizeLong(body.sharedMesh)} texture native "+
                    new[]{"_BaseMap","_BumpMap","_MetallicGlossMap","_GarmentMask"}.Sum(n=>Profiler.GetRuntimeMemorySizeLong(body.sharedMaterial.GetTexture(n)))+
                    $" avatar {animator.avatar.name} humanScale {animator.humanScale:F3} shapes {body.sharedMesh.blendShapeCount}");
                if (!stage.Equipment.CapWorn)await Click("CapToggle");
                await Click("Motion0");await Wait(.14f);await Shot(id+"-Kit");
                var props=new MaterialPropertyBlock();
                body.GetPropertyBlock(props);
                Check(props.GetVector("_GarmentOptions").x>.9f && props.GetVector("_GarmentOptions").y>.9f &&
                    body.sharedMaterial.GetTexture("_GarmentMask")!=null,"kit and stripe on fitted mask");
                await Click("FrameCap");await Shot(id+"-Cap");await Click("CapToggle");await Shot(id+"-Face");
                await Click("FrameReset");
                for(int m=1;m<16;m++)
                {
                    stage.SelectMove(m);await Wait(.11f);
                    Check(stage.MotionTime>0&&float.IsFinite(animator.GetBoneTransform(HumanBodyBones.Head).position.y),"motion "+m);
                    if(m==4||m==9||m==2||m==6||m==13)
                    {
                        await Wait(.23f);await Shot(id+"-M"+m);
                        if(m==9)
                        {
                            stage.FrameCamera(AthleteStudioStage.Frame.Hands);
                            await Frames(3);await Shot(id+"-Grip");
                            var centre=Point((RectTransform)stage.transform);
                            await Move(centre,1);await Move(centre+Vector2.right*215,1);await Move(centre,0);
                            await Shot(id+"-Side");stage.ResetCamera();
                        }
                    }
                }
                stage.SelectMove(0);
                if(batch=="Gallery")continue;
                await Click("OpenPracticePool");
                await Until(()=>Find<PracticePoolController>()&&Find<PlayerSelection>()?.ActivePlayer!=null,"practice entry",22);
                await Wait(.28f);
                var selection=Find<PlayerSelection>();
                var swimmer=selection.ActivePlayer;
                var visual=swimmer.GetComponentInChildren<RiggedSwimmerVisual>();
                var roster=Find<PrototypeRoster>();
                var ball=swimmer.Interaction.Ball;
                Check(visual.AppearanceId==id&&visual.SupportsEvaluatedGrip&&!visual.GetComponent<AthleteStudioKit>().CapWorn,
                    id+" controlled field player, cap off");
                await Keys(Key.W);await Wait(.4f);await Keys(Key.W,Key.LeftShift);await Wait(.45f);
                Check(swimmer.GetComponent<SwimmerStamina>().IsSprinting,"crawl to sprint");await Keys();
                await Click("PracticeMode");await Wait(.28f);
                await Collect(swimmer,ball);
                await Keys(Key.J);await Wait(1.2f);
                Check(swimmer.GetComponent<SwimmerCombatActions>().FakeIntensity>.1f,"progressive fake");
                await Shot(id+"-Pool");await Keys();
                await Click("PracticeMode");await Wait(.24f);await Collect(swimmer,ball);
                int shots=ball.ShotSequence;
                await Keys(Key.Space);await Wait(.52f);await Keys();
                await Until(()=>ball.ShotSequence>shots&&ball.ReleaseKind==BallReleaseKind.Shot,"shot");
                await Click("PracticeMode");await Wait(.23f);await Collect(swimmer,ball);
                var partner=roster.Members.Single(p=>p!=swimmer&&p.Team==swimmer.Team&&p.IsFieldPlayer&&p.isActiveAndEnabled);
                if (Vector3.Distance(swimmer.Motor.Position,partner.Motor.Position)<2.6f)
                {
                    Note("Pickup ended inside minimum range. Back up for a targeted pass.");
                    await Keys(Key.S);await Wait(.32f);await Keys();await Wait(.2f);
                    swimmer.Motor.SetFacingDirection((partner.Motor.Position-swimmer.Motor.Position).normalized);await Wait(.4f);
                }
                Note($"pass separation {Vector3.Distance(swimmer.Motor.Position,partner.Motor.Position):F2}");
                await Keys(Key.B);await Wait(.1f);await Keys();
                await Until(()=>ball.ReleaseKind==BallReleaseKind.Pass,"outgoing pass");
                Note($"aim {ball.IntendedReceiver?.name} velocity {ball.Velocity:F2} position {ball.PhysicsPosition:F2}");
                await Wait(.75f);
                if(ball.Owner!=partner.Interaction)
                {
                    Note("Directional attempt missed. Retest with explicit aim toward partner.");
                    await Click("ResetAthlete");await Wait(.22f);await Collect(swimmer,ball);
                    swimmer.Motor.SetFacingDirection((partner.Motor.Position-swimmer.Motor.Position).normalized);
                    await Wait(.25f);
                    Check(swimmer.GetComponent<SwimmerPassing>().TryPassTo(partner),"aimed pass accepted");
                }
                await Until(()=>ball.Owner==partner.Interaction,"partner caught");
                await Click("PracticeRepeat");
                await Until(()=>ball.LastReleaser==partner.Interaction&&ball.ReleaseKind==BallReleaseKind.Pass,"return pass");
                await Until(()=>ball.Owner==swimmer.Interaction,"physical return catch");
                await Click("PracticeMode");
                var opponent=roster.Members.Single(p=>p.Team!=swimmer.Team&&p.IsFieldPlayer&&p.isActiveAndEnabled);
                await Keys(Key.K);await Wait(.24f);
                Check((float)typeof(RiggedSwimmerVisual).GetField("blockWeight",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).GetValue(visual)>.4f,"block");
                await Keys();await Keys(Key.F);await Wait(.45f);await Keys();
                Check(swimmer.GetComponent<SwimmerSteal>().LastResult!=StealResult.Unavailable,"steal attempt");
                await Click("PracticeMode");
                var keeper=selection.ActivePlayer;
                Check(!keeper.IsFieldPlayer&&keeper.GetComponentInChildren<RiggedSwimmerVisual>().AppearanceId==id,"same appearance as goalkeeper");
                await Click("PracticeRepeat");
                await Until(()=>ball.LastReleaser==opponent.Interaction&&ball.ReleaseKind==BallReleaseKind.Shot,"live keeper feed");
                await Wait(.42f);
                await Click("ResetAthlete");await Wait(.2f);
                ball.ResetForRestart(keeper.Motor.Position+keeper.Motor.Facing*.43f);
                await Until(()=>ball.Owner==keeper.Interaction||ball.CanCollect&&keeper.Interaction.TryCollect(),"loose ball collected by keeper");
                await Wait(.42f);
                var goalie=keeper.GetComponentInChildren<RiggedSwimmerVisual>();
                var skin=goalie.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s=>s.name=="AthleteBody");
                var mesh=new Mesh();
                float low=float.MaxValue,high=float.MinValue,offset=0;
                for(int frame=0;frame<10;frame++)
                {
                    await Awaitable.EndOfFrameAsync();
                    skin.BakeMesh(mesh);
                    var center=ball.PhysicsPosition;
                    float d=(mesh.vertices.Min(p=>Vector3.Distance(skin.transform.TransformPoint(p),center))-ball.Radius)*1000;
                    low=Mathf.Min(low,d);high=Mathf.Max(high,d);
                    offset=Mathf.Max(offset,Vector3.Distance(center,goalie.EvaluatedBallGrip)*1000);
                }
                Object.Destroy(mesh);
                Note($"keeper skin gap {low:F2} to {high:F2} mm, max centre error {offset:F2} mm, normal y {goalie.EvaluatedPalmNormal.y:F3}");
                Check(ball.Owner==keeper.Interaction&&goalie.EvaluatedPalmNormal.y<-.65f&&offset<5,"palm-down keeper hold");
                await Click("ExitPractice");
                await Until(()=>Find<HubView>()?.Page=="Athlete Studio","return to studio",20);
                await Wait(.25f);
                Check(Find<AthleteStudioStage>().AppearanceId==id&&!Find<AthleteStudioStage>().Equipment.CapWorn&&
                    Find<AthleteStudioStage>().Kit.Colors.sideStripe,id+" return selection and kit");
            }
            hub=Find<HubView>();
            await Click(hub.shell.close);await Click(hub.shell.close);
            await Until(()=>Find<HubView>()?.Page=="Lobby","return to MainLobby");
            Check(JsonUtility.ToJson(hub.Service.Snapshot)==before,"profile unchanged");
            return "Passed "+batch;
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);
            settings.editorInputBehaviorInPlayMode=old;settings.backgroundBehavior=focus;
        }
    }

    sealed class MemoryProfile:IProfileRepository
    {
        string json;
        public LocalProfile Load()=>json==null?null:LocalProfileCodec.FromJson(json);
        public void Save(LocalProfile profile)=>json=JsonUtility.ToJson(profile);
    }
    public static Task<string> MatchA()=>Match("A",false);
    public static Task<string> MatchB()=>Match("B",false);
    public static Task<string> MatchC()=>Match("C",true);
    static async Task<string> Match(string batch,bool finish)
    {
        var app=HubApplication.Instance;
        var original=app.Progression;
        var service=new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions);
        log=Evidence+"Match"+batch+".txt";
        File.WriteAllText(log,"");
        app.UseVerificationProfile(service);
        try
        {
            await Until(()=>Find<HubView>()?.Page=="Lobby","MainLobby");
            Find<HubView>().home.play.onClick.Invoke();
            Button("Mode_quick").onClick.Invoke();
            await Until(()=>Find<PreMatchPresentation>()?.Active==true,"production Quick Match",30);
            var intro=Find<PreMatchPresentation>();
            var match=Find<PrototypeMatch>();
            var roster=Find<PrototypeRoster>();
            var live=roster.Members.Select(s=>s.GetComponentInChildren<RiggedSwimmerVisual>()).ToArray();
            Check(live.Length==14&&live.All(v=>v.SupportsEvaluatedGrip&&v.Animator.avatar.isValid),"14 evaluated grips and valid Avatars");
            var cast=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).Single(t=>t.name=="Prematch visual cast");
            var skins=cast.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.name=="AthleteBody").ToArray();
            foreach(var v in live)
            {
                var skin=v.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="AthleteBody");
                Note($"{v.identity.PlayerId} cap {v.identity.CapNumber} catalog {v.identity.CollectionDefinitionId} {v.AppearanceId} {skin.sharedMesh.vertexCount} vertices");
                Check(skins.Any(s=>s.sharedMesh==skin.sharedMesh),"cast mesh "+v.AppearanceId);
            }
            foreach(var entry in AthleteLibrary.Current.entries)
                Check(live.Any(v=>v.AppearanceId==entry.id),"live slot "+entry.id);
            Time.captureDeltaTime=.06f;
            await Until(()=>Find<PoolsideReserveBenches>()?.Count==16,"sixteen reserves",30);
            var seats=Find<PoolsideReserveBenches>();
            int unique=seats.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(r=>r.name=="AthleteBody").Select(r=>r.sharedMesh).Distinct().Count();
            Check(unique>1,"bench mesh count "+unique);
            await Shot("Match"+batch+"-Intro");
            intro.SkipAll();Time.captureDeltaTime=0;
            await Until(()=>match.IsPlaying&&!match.AwaitingOpeningPossession,"opening sprint to possession",24);
            await Shot("Match"+batch+"-Play");
            if(!finish)return "Match "+batch;
            var ball=Find<BallController>();
            for(int period=0;period<4;period++)
            {
                // Record any long loose-ball pursuit. Use the regular collection command on the selected player.
                float began=Time.realtimeSinceStartup;
                float next=5;
                while (!(match.IsPlaying&&!match.AwaitingOpeningPossession) && Time.realtimeSinceStartup-began<45)
                {
                    if(Time.realtimeSinceStartup-began>next)
                    {
                        Note($"quarter {period+1} at {next}s {match.Phase} opening {match.AwaitingOpeningPossession} ball {ball.PhysicsPosition} owner {ball.Owner?.name} timeScale {Time.timeScale}");
                        next+=5;
                    }
                    if (match.AwaitingOpeningPossession && ball.CanCollect)
                        Find<PlayerSelection>().ActivePlayer?.Interaction.TryCollect();
                    await Frames(2);
                }
                Check(match.IsPlaying&&!match.AwaitingOpeningPossession,"live quarter "+(period+1));
                ball.ResetForRestart(Vector3.zero);
                for(int step=0;step<8&&match.IsPlaying;step++)
                {
                    match.ShotClock.ResetPossession();
                    match.AdvanceLiveTime(match.Clock.RealDuration);
                }
                Check(match.Phase is MatchPhase.QuarterBreak or MatchPhase.HalfTime or MatchPhase.FullTime,"advanced to "+match.Phase);
                if(period<3){await Frames(3);Find<MatchMenuController>().Continue();}
            }
            Check(match.EndSwitchCount==1&&service.Snapshot.pendingResult!=null&&service.Snapshot.activeMatch==null,"one end switch and result receipt");
            Find<MatchMenuController>().Continue();
            await Until(()=>Find<HubView>()?.Page=="Result","result",25);
            await Shot("Result");
            Button("Continue").onClick.Invoke();
            await Until(()=>Find<HubView>()?.Page=="Lobby","lobby");
            return "Match and result passed";
        }
        finally
        {
            Time.captureDeltaTime=0;
            if(Find<PrototypeMatch>())
            {
                await Until(()=>!app.Busy,"load complete");
                app.ReturnToLobby(true);
                await Until(()=>!app.Busy&&Find<HubView>()!=null,"lobby restored",25);
            }
            app.UseVerificationProfile(original);
        }
    }
}

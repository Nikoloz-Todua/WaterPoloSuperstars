using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object=UnityEngine.Object;

public static class Milestone30K3BVerification
{
    const string Output="docs/Evidence/Milestone30K3B/";
    const BindingFlags Hidden=BindingFlags.NonPublic|BindingFlags.Instance;
    static T One<T>() where T:Object=>Object.FindAnyObjectByType<T>();

    static async Task Until(Func<bool> condition,string message,float timeout=12f)
    {
        float end=Time.realtimeSinceStartup+timeout;
        while(!condition())
        {
            if(!Application.isPlaying || Time.realtimeSinceStartup>end) throw new InvalidOperationException(message);
            await Awaitable.NextFrameAsync();
        }
    }

    static async Task Shot(string name)
    {
        Directory.CreateDirectory(Output);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output+name+".png"));
        int frame=Time.frameCount;
        await Until(()=>Time.frameCount>=frame+3,"Advancing Game View frame");
    }

    static Transform Actor(PreMatchPresentation intro,string field)
    {
        var athlete=typeof(PreMatchPresentation).GetField(field,Hidden).GetValue(intro);
        return (Transform)athlete.GetType().GetField("Root").GetValue(athlete);
    }

    static async Task Capture(PreMatchPresentation intro,PreMatchStage stage,float at,string label)
    {
        await Until(()=>intro.Stage==stage && intro.StageElapsed>=at,"Missed "+label,20f);
        await Shot(label);
    }

    public static Task<object> Ceremony() => ObserveCeremony(false);

    public static async Task<object> Full()
    {
        var ceremony=await ObserveCeremony(true);
        return new { ceremony, aquatic=await Aquatic() };
    }

    static async Task<object> ObserveCeremony(bool continueNatural)
    {
        var intro=One<PreMatchPresentation>();
        var match=One<PrototypeMatch>();
        await Until(()=>intro!=null && intro.Active && !HubMatchBridge.Active,"Start the production Test Lab");
        float clock=match.Clock.Remaining;
        await Capture(intro,PreMatchStage.TeamWalkout,.55f,"01-Both-Lanes-A");
        var a=Actor(intro,"humanEntrance");
        var b=Actor(intro,"opponentEntrance");
        var left=a.position;
        var right=b.position;
        await Capture(intro,PreMatchStage.TeamWalkout,1.52f,"02-Both-Lanes-B");
        bool simultaneously=Vector3.Distance(left,a.position)>.15f && Vector3.Distance(right,b.position)>.15f;
        await Capture(intro,PreMatchStage.TeamWalkout,3.98f,"03-Human-Focus");
        await Capture(intro,PreMatchStage.TeamWalkout,7.15f,"04-Opposition-Focus");
        await Capture(intro,PreMatchStage.CaptainExchange,.48f,"05-Captains-Approach");
        await Capture(intro,PreMatchStage.CaptainExchange,1.83f,"06-Pennants-Before");
        await Capture(intro,PreMatchStage.CaptainExchange,2.73f,"07-Pennants-Contact");
        await Capture(intro,PreMatchStage.CaptainExchange,3.64f,"08-Pennants-Received");
        await Capture(intro,PreMatchStage.CaptainExchange,4.74f,"09-Captain-High-Five");
        int transfers=intro.PennantTransfers;
        await Capture(intro,PreMatchStage.CaptainGreetings,.75f,"10-Captains-Crossing");
        await Capture(intro,PreMatchStage.CaptainGreetings,2.58f,"11-Visiting-High-Five");
        await Capture(intro,PreMatchStage.CaptainGreetings,5.81f,"12-Reciprocal-High-Five");
        await Capture(intro,PreMatchStage.CaptainGreetings,8.92f,"13-Return-to-Teams");
        int greetings=intro.Greetings;
        bool clocksHeld=clock==match.Clock.Remaining;
        if(!continueNatural)
        {
            intro.SkipAll();
            await Until(()=>match.IsPeriodSprint && intro.CastCount==0 && GameObject.Find("Blue pennant")==null,
                "Clean ceremony cancellation");
        }
        return new { simultaneously,transfers,greetings,clocksHeld,staff=One<PoolsideCoaches>().transform.childCount,
            athletes=One<PrototypeRoster>().Members.Count };
    }

    static Transform EntryBone(PreMatchPresentation intro,string property)
    {
        object actor=typeof(PreMatchPresentation).GetField("humanEntrance",Hidden).GetValue(intro);
        return (Transform)actor.GetType().GetProperty(property).GetValue(actor);
    }

    public static async Task<object> Aquatic()
    {
        var intro=One<PreMatchPresentation>();
        var match=One<PrototypeMatch>();
        await Until(()=>intro!=null && intro.Stage==PreMatchStage.PoolEntry,"Start an Aquatic Transitions fixture");
        var lens=match.GameplayView;
        lens.SetView(MatchCameraView.SidelineBroadcast);
        float clock=match.Clock.Remaining;
        await Capture(intro,PreMatchStage.PoolEntry,1.11f,"14-Deck-Approach");
        await Capture(intro,PreMatchStage.PoolEntry,2.96f,"15-Edge-Preparation");
        await Capture(intro,PreMatchStage.PoolEntry,3.53f,"16-Airborne");
        await Capture(intro,PreMatchStage.PoolEntry,3.86f,"17-Water-Impact");
        bool contact=intro.FeaturedWaterContact;
        int effects=One<WaterInteractionEffects>().ActiveEffects;
        var hips=EntryBone(intro,"Hips");
        var head=EntryBone(intro,"Head");
        float submergedAt=hips.position.z;
        await Capture(intro,PreMatchStage.PoolEntry,4.28f,"18-Underwater");
        float underwaterHip=hips.position.y, underwaterHead=head.position.y, submergedTravel=hips.position.z-submergedAt;
        await Capture(intro,PreMatchStage.PoolEntry,4.97f,"19-Resurfacing");
        await Capture(intro,PreMatchStage.PoolEntry,5.91f,"20-Freestyle");
        float freestyleHead=head.position.y;
        await Capture(intro,PreMatchStage.PoolEntry,6.92f,"21-Both-Teams-Entered");
        int entries=intro.PoolEntryContacts;
        bool clockHeld=match.Clock.Remaining==clock;
        await Capture(intro,PreMatchStage.MatchStartTransition,.80f,"22-Handoff");
        await Until(()=>match.IsPeriodSprint && !intro.Active,"Opening sprint setup");
        await Shot("23-Opening-Sprint");
        await Until(()=>match.IsPlaying && !match.AwaitingOpeningPossession,"One physical opening pickup",20f);
        await Shot("24-Live-Gameplay");
        return new { contact,entries,effects,underwaterHip,underwaterHead,submergedTravel,freestyleHead,clockHeld,
            sprintStarts=match.SprintOff.Starts,pickups=match.SprintOff.Acquisitions,view=lens.View.ToString(),
            castClean=intro.CastCount==0 && GameObject.Find("Prematch visual cast")==null };
    }

    public static async Task<object> Thrust()
    {
        var intro=One<PreMatchPresentation>();
        await Until(()=>intro!=null && intro.Stage==PreMatchStage.VerticalThrust,"Launch the vertical thrust fixture");
        var hip=EntryBone(intro,"Hips");
        var chest=EntryBone(intro,"Chest");
        var head=EntryBone(intro,"Head");
        var hand=EntryBone(intro,"Hand");
        var featured=typeof(PreMatchPresentation).GetField("humanEntrance",Hidden).GetValue(intro);
        var palm=featured.GetType().GetProperty("RightPalm").GetValue(featured);
        var shoulder=(Transform)palm.GetType().GetField("upper",Hidden).GetValue(palm);
        await Capture(intro,PreMatchStage.VerticalThrust,.24f,"25-Ordinary-Tread");
        float start=chest.position.y,hipStart=hip.position.y,headStart=head.position.y,shoulderStart=shoulder.position.y;
        await Capture(intro,PreMatchStage.VerticalThrust,.65f,"26-Thrust-Preparation");
        await Capture(intro,PreMatchStage.VerticalThrust,1.05f,"27-Thrust-Peak");
        float lift=chest.position.y-start, hipLift=hip.position.y-hipStart,headLift=head.position.y-headStart;
        float handBelowShoulder=shoulder.position.y-hand.position.y, shoulderLift=shoulder.position.y-shoulderStart;
        await Capture(intro,PreMatchStage.VerticalThrust,1.47f,"28-Thrust-Descent");
        await Capture(intro,PreMatchStage.VerticalThrust,2.45f,"29-Thrust-Recovery");
        return new { lift,hipLift,headLift,shoulderLift,handBelowShoulder,recovery=chest.position.y-start };
    }

    public static async Task<object> PoolClearance()
    {
        var intro=One<PreMatchPresentation>();
        await Until(()=>intro.Stage==PreMatchStage.PoolEntry,"Pool entry fixture");
        var cast=typeof(PreMatchPresentation).GetField("cast",Hidden).GetValue(intro);
        var teams=(Array)cast.GetType().GetField("teams",Hidden).GetValue(cast);
        var athletes=teams.Cast<Array>().SelectMany(side=>side.Cast<object>()).ToArray();
        var ankles=athletes.SelectMany(a=>new[]{ "LeftFoot","RightFoot" }.Select(name=>
            (Transform)a.GetType().GetProperty(name).GetValue(a))).ToArray();
        var roots=athletes.Select(a=>(Transform)a.GetType().GetField("Root").GetValue(a)).ToArray();
        float edge=(float)typeof(PreMatchPresentation).GetField("entryEdge",Hidden).GetValue(intro);
        float deck=(float)typeof(PreMatchPresentation).GetField("entryDeck",Hidden).GetValue(intro);
        float floor=One<PoolBounds>().Waterline-(float)typeof(PreMatchPresentation).GetField("entryDepth",Hidden).GetValue(intro);
        var previous=ankles.Select(a=>a.position).ToArray();
        float lowest=float.PositiveInfinity,lip=float.PositiveInfinity,lane=float.PositiveInfinity;
        int crossings=0;
        while(intro.Stage==PreMatchStage.PoolEntry)
        {
            for(int i=0;i<ankles.Length;i++)
            {
                var point=ankles[i].position;
                if(point.z>=edge)
                {
                    lowest=Mathf.Min(lowest,point.y-.066f-floor);
                    if(previous[i].z<edge)
                    {
                        float height=Mathf.Lerp(previous[i].y,point.y,Mathf.InverseLerp(previous[i].z,point.z,edge));
                        lip=Mathf.Min(lip,height-.066f-deck);
                        crossings++;
                    }
                }
                previous[i]=point;
            }
            for(int i=1;i<roots.Length;i++)
                lane=Mathf.Min(lane,Mathf.Abs(roots[i-1].position.x-roots[i].position.x));
            await Awaitable.NextFrameAsync();
        }
        return new { sampledSoles=ankles.Length,crossings,minimumEstimatedSoleClearance=lowest,
            minimumEstimatedLipHeight=lip,minimumWithinOrderLaneSpacing=lane };
    }

    public static Task<object> SkipAirborne()=>Cancel(PreMatchStage.PoolEntry,3.47f,false);
    public static Task<object> SkipSubmerged()=>Cancel(PreMatchStage.PoolEntry,4.16f,true);
    public static Task<object> SkipGrip()=>Cancel(PreMatchStage.CaptainExchange,2.69f,false);

    static async Task<object> Cancel(PreMatchStage stage,float at,bool pause)
    {
        var intro=One<PreMatchPresentation>();
        var match=One<PrototypeMatch>();
        var settings=InputSystem.settings;
        var originalInput=settings.editorInputBehaviorInPlayMode;
        var originalBackground=settings.backgroundBehavior;
        var keyboard=InputSystem.AddDevice<Keyboard>();
        var mouse=InputSystem.AddDevice<Mouse>();
        try
        {
            EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
            settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            await Until(()=>intro!=null && intro.Stage==stage && intro.StageElapsed>=at,"Ready for cancellation");
            string window=stage==PreMatchStage.PoolEntry?intro.AquaticPhase:"Pennant contact";
            float clock=match.Clock.Remaining;
            bool frozen=true;
            if(pause)
            {
                match.SetPaused(true);
                int events=intro.PoolEntryContacts;
                float sample=intro.StageElapsed;
                var pose=match.GameplayView.transform.position;
                await Task.Delay(260);
                frozen=events==intro.PoolEntryContacts && sample==intro.StageElapsed && pose==match.GameplayView.transform.position;
                match.SetPaused(false);
                await Awaitable.NextFrameAsync();
            }
            if(stage==PreMatchStage.CaptainExchange)
            {
                var rect=(RectTransform)One<Canvas>().transform.Find("MatchSafeArea/PreMatchPresentation/SkipIntro");
                Vector2 point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
                var hits=new System.Collections.Generic.List<RaycastResult>();
                EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current){position=point},hits);
                if(!hits.Any() || !hits[0].gameObject.transform.IsChildOf(rect))
                    throw new InvalidOperationException("Skip button receives the pointer");
                for(int i=0;i<3;i++)
                {
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=(ushort)(i==1?1:0)});
                    await Task.Delay(50);
                }
            }
            else InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Backspace));
            await Until(()=>!intro.Active && match.IsPeriodSprint,"Immediate skip while the action is active",.75f);
            bool clockHeld=clock==match.Clock.Remaining;
            await Until(()=>match.SprintOff.Starts==1,"A single sprint starts",7f);
            return new { window,pause,frozen,clockHeld,passes=match.SprintOff.Starts,
                castClean=intro.CastCount==0 && GameObject.Find("Blue pennant")==null,
                coaches=One<PoolsideCoaches>().transform.childCount,
                restored=!match.GameplayView.CinematicOverride };
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            settings.editorInputBehaviorInPlayMode=originalInput;
            settings.backgroundBehavior=originalBackground;
        }
    }

    public static async Task<object> RestartWet()
    {
        var intro=One<PreMatchPresentation>();
        var match=One<PrototypeMatch>();
        await Until(()=>intro.Stage==PreMatchStage.PoolEntry && intro.StageElapsed>=4.18f,"Ready for wet restart");
        var menu=One<MatchMenuController>();
        menu.OpenPause();
        menu.AskRestart();
        menu.Confirm();
        await Until(()=>match.IsPeriodSprint && intro.CastCount==0 && !match.GameplayView.CinematicOverride,"Restart cleanup");
        await Until(()=>match.SprintOff.Starts==1,"One restarted sprint",8f);
        return new { restarted=true,starts=match.SprintOff.Starts,coaches=One<PoolsideCoaches>().transform.childCount };
    }

    sealed class MemoryProfile : IProfileRepository
    {
        string json;
        public LocalProfile Load()=>json==null?null:LocalProfileCodec.FromJson(json);
        public void Save(LocalProfile profile)=>json=JsonUtility.ToJson(profile);
    }

    public static async Task<object> OfficialExit()
    {
        await Until(()=>One<HubView>()!=null && HubApplication.Instance?.Progression!=null,"Boot to MainLobby");
        var app=HubApplication.Instance;
        var original=app.Progression;
        var isolated=new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions);
        app.UseVerificationProfile(isolated);
        try
        {
            var before=isolated.Snapshot;
            app.LaunchDivision("division_1");
            await Until(()=>One<PreMatchPresentation>()?.Active==true,"Open official introduction");
            var intro=One<PreMatchPresentation>();
            typeof(PreMatchPresentation).GetMethod("Enter",Hidden).Invoke(intro,new object[]{PreMatchStage.PoolEntry});
            await Until(()=>intro.Stage==PreMatchStage.PoolEntry && intro.StageElapsed>=4.12f && intro.FeaturedWaterContact,"Actual wet stage");
            var menu=One<MatchMenuController>();
            menu.OpenPause();
            menu.AskExit();
            menu.Confirm();
            await Until(()=>One<HubView>()!=null && !app.Busy,"Exit to lobby");
            var after=isolated.Snapshot;
            return new { castClean=GameObject.Find("Prematch visual cast")==null && One<PoolsideCoaches>()==null &&
                    One<WaterInteractionEffects>()==null,abandons=after.activeMatch==null,
                games=after.played-before.played,coins=after.coins-before.coins,gems=after.gems-before.gems };
        }
        finally { app.UseVerificationProfile(original); }
    }

    public static async Task<object> LiveMotion()
    {
        var match=One<PrototypeMatch>();
        var ball=One<BallController>();
        var selection=One<PlayerSelection>();
        var camera=One<ArenaDeveloperCamera>();
        await Until(()=>match.IsPlaying && camera.ViewIndex>=0 && selection.ActivePlayer!=null &&
            ball.Owner==selection.ActivePlayer.Interaction,"Ready power-shot Test Lab");
        var player=selection.ActivePlayer;
        var stamina=player.GetComponent<SwimmerStamina>();
        var input=player.GetComponent<SwimmerInput>();
        var charge=player.GetComponent<ShotCharge>();
        var rig=player.GetComponentInChildren<RiggedSwimmerVisual>();
        float before=rig.HeadPosition.y;
        bool enabled=input.enabled;
        input.enabled=false;
        try
        {
            if(!charge.BeginCharge()) throw new InvalidOperationException("Authoritative power-shot charge");
            await Until(()=>charge.NormalizedCharge>=.80f,"Physical loaded charge",3f);
            if(!charge.ReleaseCharge()) throw new InvalidOperationException("Authoritative power-shot release");
            float peak=before;
            float until=Time.time+.33f;
            while(Time.time<until)
            {
                peak=Mathf.Max(peak,rig.HeadPosition.y);
                await Awaitable.NextFrameAsync();
            }
            bool powered=ball.ReleaseKind==BallReleaseKind.Shot && ball.CurrentShot==ShotType.Powerful;
            float shotRise=peak-before;
            if(!match.IsPlaying) return new {powered,shotRise,phase=match.Phase.ToString()};
            ball.ResetForRestart(new Vector3(8f,0f,8f));
            player.Motor.ResetPose(Vector3.back*3f,Quaternion.identity);
            var modes=new System.Collections.Generic.List<object>();
            foreach(string mode in new[]{"Crawl","Sprint","Eggbeater"})
            {
                bool stand=mode=="Eggbeater";
                stamina.ResetStamina();
                stamina.RequestSprint(mode=="Sprint");
                player.Motor.SetMoveInput(stand?Vector2.zero:Vector2.up);
                await Awaitable.WaitForSecondsAsync(stand?1f:.77f);
                modes.Add(new { mode,speed=player.Motor.Velocity.magnitude,rig.Locomotion,
                    clips=rig.Animator.GetCurrentAnimatorClipInfo(0).Select(c=>c.clip.name).ToArray() });
            }
            return new { powered,shotRise,modes=modes.ToArray(),wakeStamps=One<WaterInteractionEffects>().WakeEmissions };
        }
        finally
        {
            stamina.RequestSprint(false);
            player.Motor.StopMotion();
            input.enabled=enabled;
        }
    }
}

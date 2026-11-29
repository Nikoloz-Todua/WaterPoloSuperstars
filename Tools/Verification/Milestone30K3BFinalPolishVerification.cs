using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class Milestone30K3BFinalPolishVerification
{
    const string Folder="docs/Evidence/Milestone30K3BFinalPolish/";
    const string Lab="Tools/Water Polo/Test Lab/";
    const BindingFlags Members=BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public;
    static object Prop(object obj,string name)=>obj.GetType().GetProperty(name,Members).GetValue(obj);
    static object Field(object obj,string name)=>obj.GetType().GetField(name,Members).GetValue(obj);
    static object Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,Members).Invoke(obj,args);
    public static bool Start()=>UnityEditor.EditorApplication.ExecuteMenuItem(Lab+"Prematch Presentation/Full Current Prematch Presentation");
    public static bool StartApproach()=>UnityEditor.EditorApplication.ExecuteMenuItem(Lab+"Prematch Presentation/Independent Team Progression");

    static async Task Until(Func<bool> condition,string label,float timeout=25f)
    {
        float limit=Time.realtimeSinceStartup+timeout;
        while(!condition())
        {
            if(!Application.isPlaying || Time.realtimeSinceStartup>limit) throw new InvalidOperationException(label);
            await Awaitable.NextFrameAsync();
        }
    }

    static async Task Shot(string name)
    {
        Directory.CreateDirectory(Folder);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Folder+name+".png"));
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
    }

    static async Task<bool> CheckPause(PrototypeMatch match,PreMatchPresentation intro)
    {
        float stage=intro.StageElapsed;
        match.SetPaused(true);
        float resumedAt=Time.realtimeSinceStartup+.23f;
        await Until(()=>Time.realtimeSinceStartup>resumedAt,"Pause render",2f);
        bool stayed=Mathf.Abs(intro.StageElapsed-stage)<.003f;
        match.SetPaused(false);
        await Until(()=>intro.StageElapsed>stage+.045f,"Resume presentation",2f);
        return stayed;
    }

    public static async Task<object> RunA()
    {
        var intro=Object.FindAnyObjectByType<PreMatchPresentation>();
        var match=Object.FindAnyObjectByType<PrototypeMatch>();
        if(HubMatchBridge.Active) throw new InvalidOperationException("Use the isolated production Test Lab.");
        await Until(()=>intro.Stage==PreMatchStage.TeamWalkout && intro.StageElapsed>7.40f,"Opponent walkout frame");
        await Shot("01-Opponent-Walkout");
        var ids=new HashSet<SwimmerIdentity>();
        var order=new List<string>();
        bool paused=false;
        for(int i=0;i<7;i++)
        {
            float at=.85f+i*.79f+.23f;
            await Until(()=>intro.Stage==PreMatchStage.FormalLineup && intro.StageElapsed>at,"Moving lineup close-up");
            var athlete=intro.FeaturedLineupPlayer;
            if(athlete==null || !ids.Add(athlete)) throw new InvalidOperationException("Missing or repeated featured starter.");
            order.Add($"{athlete.PlayerId} | cap {athlete.CapNumber} | {(athlete.IsFieldPlayer?athlete.FieldPosition.ToString():"Goalkeeper")}");
            await Shot($"Face-{i+1:00}-Cap-{athlete.CapNumber:00}");
            if(i==2) paused=await CheckPause(match,intro);
        }
        var human=Object.FindAnyObjectByType<PlayerSelection>().HumanTeam;
        if(ids.Any(a=>a.Team!=human)) throw new InvalidOperationException("A featured athlete belongs to the wrong side.");
        await Until(()=>intro.Stage==PreMatchStage.CaptainGreetings && intro.StageElapsed>6.87f,"Full procession");
        await Shot("02-Full-Team-High-Fives");
        int expected=0, attempts=0, validated=0, transfers=0;
        while(intro.Stage==PreMatchStage.CaptainGreetings)
        {
            expected=intro.ExpectedMovingGreetings;
            attempts=intro.AttemptedMovingGreetings;
            validated=intro.MovingGreetings;
            transfers=intro.PennantTransfers;
            await Awaitable.NextFrameAsync();
        }
        if(intro.Stage!=PreMatchStage.PoolEntry) throw new InvalidOperationException("Opening the facility stage.");
        object aquatic=Prop(Field(intro,"cast"),"Aquatic");
        float first=(float)Call(aquatic,"EntryStart",(int)human), rival=(float)Call(aquatic,"EntryStart",1-(int)human);
        if(rival<=first) throw new InvalidOperationException("This fixture needs the opposition's longer deck route.");
        await Until(()=>intro.StageElapsed>.56f,"Uncut procession departure");
        await Shot("03-Procession-Departure");
        await Until(()=>intro.StageElapsed>1.40f,"Edited facility approach");
        await Shot("04-Human-Bench-Approach");
        await Until(()=>intro.StageElapsed>first+.28f && intro.StageElapsed<rival,"Human entry approach while opponent is still walking");
        await Shot("05-Independent-Approach");
        bool independentPaused=await CheckPause(match,intro);
        await Until(()=>intro.StageElapsed>first+2.88f,"Human takeoff preparation while opponent is still approaching");
        await Shot("06-Human-Preparation");
        intro.SkipAll();
        await Until(()=>match.IsPeriodSprint && intro.CastCount==0,"Approach skip",2f);
        await Until(()=>match.SprintOff.Starts==1,"Q1 sprint",7f);
        return new { human=human.ToString(), faces=ids.Count,order,paused,independentPaused,expected,attempts,validated,transfers,
            humanEntryClock=first, opponentEntryClock=rival, sprint=match.SprintOff.Starts,
            cameraRestored=!match.GameplayView.CinematicOverride };
    }

    public static async Task<object> RunB()
    {
        var intro=Object.FindAnyObjectByType<PreMatchPresentation>();
        var match=Object.FindAnyObjectByType<PrototypeMatch>();
        var human=Object.FindAnyObjectByType<PlayerSelection>().HumanTeam;
        if(HubMatchBridge.Active) throw new InvalidOperationException("Use the isolated production Test Lab.");
        await Until(()=>intro.Stage==PreMatchStage.PoolEntry,"Normal progression from the procession");
        var cast=Field(intro,"cast");
        var aquatic=Prop(cast,"Aquatic");
        var venue=Prop(aquatic,"Venue");
        float home=(float)Call(aquatic,"EntryStart",(int)human), away=(float)Call(aquatic,"EntryStart",1-(int)human);
        float later=Mathf.Max(home,away);
        var lanes=((Array)Field(aquatic,"lanes")).Cast<Array>().ToArray();
        var humans=lanes[(int)human];
        var rivals=lanes[1-(int)human];
        Transform Root(object lane)=>(Transform)Field(Field(lane,"Athlete"),"Root");
        Vector2 Local(Vector3 point,int side)=>(Vector2)Call(venue,"FieldLocal",point,side);
        float width=(float)Field(venue,"FieldHalfWidth"), length=(float)Field(venue,"FieldHalfLength");
        float clock=match.Clock.Remaining;
        var ball=Object.FindAnyObjectByType<BallController>();
        bool quietBall=ball.Owner==null;
        await Until(()=>intro.StageElapsed>1.39f,"Departure cut to both facility approaches");
        await Shot("04-Human-Bench-Approach");
        await Until(()=>intro.StageElapsed>home+.27f,"Earlier pool approach");
        Vector3 rivalFirst=Root(rivals.GetValue(0)).position;
        await Shot("05-Independent-Approach");
        await Until(()=>intro.StageElapsed>home+.82f,"Opposition still walking its own route");
        float rivalProgress=Vector3.Distance(rivalFirst,Root(rivals.GetValue(0)).position);
        bool early=home+.82f<away && rivalProgress>.35f;
        await Until(()=>intro.StageElapsed>home+2.91f,"Human preparation");
        await Shot("06-Human-Preparation");
        await Until(()=>intro.StageElapsed>home+3.49f,"Human airborne");
        await Shot("07-Long-Side-Human");
        await Until(()=>intro.FeaturedWaterContact,"Human feet contact");
        await Shot("08-Human-Impact");
        await Until(()=>intro.StageElapsed>home+4.25f,"Human submerged travel");
        await Shot("09-Human-Underwater");
        await Until(()=>intro.StageElapsed>away+3.58f,"Opposition airborne");
        await Shot("10-Long-Side-Opposition");
        await Until(()=>intro.StageElapsed>later+4.73f,"Overhead launch geometry");
        await Shot("11-Long-Side-Overhead");
        await Until(()=>intro.StageElapsed>later+6.23f,"Initial surfaced swimming");
        await Shot("12-Surfaced-Freestyle");
        await Until(()=>intro.StageElapsed>later+7.0f,"Both staggered groups have passed the physical side margin");

        float minLong=99f,maxLong=0f,minWide=99f,maxWide=-99f,nearest=99f;
        int outside=0,samples=0;
        while(intro.Stage==PreMatchStage.PoolEntry)
        {
            bool evidence=intro.StageElapsed>later+12.50f && intro.StageElapsed<later+12.64f;
            for(int side=0;side<2;side++)
            {
                var team=lanes[side];
                for(int i=0;i<team.Length;i++)
                {
                    var p=Root(team.GetValue(i)).position;
                    var f=Local(p,side);
                    minLong=Mathf.Min(minLong,f.y);
                    maxLong=Mathf.Max(maxLong,f.y);
                    minWide=Mathf.Min(minWide,f.x);
                    maxWide=Mathf.Max(maxWide,f.x);
                    if(Mathf.Abs(f.x)>width || f.y<=0f || f.y>=length) outside++;
                    for(int j=i+1;j<team.Length;j++)
                        nearest=Mathf.Min(nearest,Vector2.Distance(f,Local(Root(team.GetValue(j)).position,side)));
                    samples++;
                }
            }
            if(evidence)
            {
                await Shot("13-Competition-Halves-Overhead");
                await Until(()=>intro.StageElapsed>later+12.65f,"One overhead capture");
            }
            await Awaitable.NextFrameAsync();
        }
        var allLanes=lanes.SelectMany(team=>team.Cast<object>()).ToArray();
        var underwater=allLanes.Count(lane=>(bool)Field(lane,"Bubbles"));
        var surfaced=allLanes.Count(lane=>(bool)Field(lane,"Surfaced"));
        var entries=allLanes.Count(lane=>(bool)Field(lane,"Splashed"));
        var lipDistances=lanes.Select((team,side)=>team.Cast<object>().Select(l=>Local((Vector3)Field(l,"Lip"),side).y).ToArray()).ToArray();
        var impactLateral=lanes.Select((team,side)=>team.Cast<object>().Select(l=>Local((Vector3)Field(l,"Impact"),side).x).ToArray()).ToArray();
        var plannedTargets=lanes.Select((team,side)=>team.Cast<object>().Select(l=>Local((Vector3)Field(l,"SwimTarget"),side).x).ToArray()).ToArray();
        var surfacedInside=lanes.SelectMany((team,side)=>team.Cast<object>().Select(l=>(bool)Field(l,"Surfaced") &&
            (bool)Call(venue,"Contains",(Vector3)Field(l,"SurfacePoint"),side))).Count(valid=>valid);
        var launchLateral=Local((Vector3)Field(humans.GetValue(0),"Lip"),(int)human).x;
        bool timeClean=match.Clock.Remaining==clock && quietBall && ball.Owner==null;
        await Until(()=>match.IsPeriodSprint && intro.CastCount==0,"Natural Q1 handoff",3f);
        await Until(()=>match.SprintOff.Starts==1,"One Q1 sprint",7f);
        await Until(()=>match.IsPlaying && ball.Owner!=null,"Physical opening pickup",13f);
        return new { home,away,early,rivalProgress,width,length,entries,underwater,surfaced,surfacedInside,samples,outside,minLong,maxLong,minWide,maxWide,nearest,
            lipDistances,launchLateral,impactLateral,plannedTargets,timeClean,sprint=match.SprintOff.Starts,opening=ball.Owner.name,
            cameraRestored=!match.GameplayView.CinematicOverride };
    }

    public static async Task<object> RunLifecycle()
    {
        var windows=new (PreMatchStage stage,float elapsed,string label)[]
        {
            (PreMatchStage.FormalLineup,.39f,"Formal lineup"),
            (PreMatchStage.FormalLineup,1.75f,"Individual athlete"),
            (PreMatchStage.CaptainGreetings,6.88f,"Moving greetings"),
            (PreMatchStage.PoolEntry,1.40f,"Edited bench walk"),
            (PreMatchStage.PoolEntry,3.08f,"Independent approach"),
            (PreMatchStage.PoolEntry,2.90f,"Entry preparation"),
            (PreMatchStage.PoolEntry,3.56f,"Airborne"),
            (PreMatchStage.PoolEntry,4.20f,"Submerged"),
            (PreMatchStage.PoolEntry,12.7f,"Warm-up dispersal")
        };
        var passed=new List<string>();
        foreach(var window in windows)
        {
            var intro=await FreshArena();
            var match=Object.FindAnyObjectByType<PrototypeMatch>();
            var clock=match.Clock.Remaining;
            bool editedWalk=window.label=="Edited bench walk" || window.label=="Independent approach";
            if(editedWalk)
            {
                Call(intro,"Enter",PreMatchStage.CaptainGreetings);
                await Until(()=>intro.StageElapsed>.29f,"Procession preview start",3f);
                intro.Advance();
            }
            else Call(intro,"Enter",window.stage);
            await Until(()=>intro.Stage==window.stage && intro.StageElapsed>=window.elapsed,window.label,16f);
            var skip=GameObject.Find("SkipIntro");
            if(skip?.GetComponent<Button>() is not { interactable:true } || EventSystem.current==null)
                throw new InvalidOperationException("Skip Intro must be available during "+window.label);
            ExecuteEvents.Execute(skip,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},
                ExecuteEvents.pointerClickHandler);
            await Until(()=>!intro.Active && match.IsPeriodSprint,"Skip Intro during "+window.label,1.3f);
            await Until(()=>match.SprintOff.Starts==1,"Single sprint after "+window.label,7f);
            if(match.Clock.Remaining!=clock || match.GameplayView.CinematicOverride || intro.CastCount!=0 ||
                GameObject.Find("Blue pennant")!=null || Object.FindAnyObjectByType<PoolsideCoaches>().transform.childCount!=2)
                throw new InvalidOperationException("Lifecycle changed during "+window.label);
            passed.Add(window.label);
        }

        var wet=await FreshArena();
        var live=Object.FindAnyObjectByType<PrototypeMatch>();
        var menu=Object.FindAnyObjectByType<MatchMenuController>();
        Call(wet,"Enter",PreMatchStage.PoolEntry);
        await Until(()=>wet.FeaturedWaterContact,"Wet restart fixture");
        menu.OpenPause();
        menu.AskRestart();
        menu.Confirm();
        await Until(()=>!wet.Active && live.IsPeriodSprint && !live.GameplayView.CinematicOverride,"Wet restart cleanup");
        await Until(()=>live.SprintOff.Starts==1,"One restarted sprint");

        var exiting=await FreshArena();
        var exitMatch=Object.FindAnyObjectByType<PrototypeMatch>();
        var exitMenu=Object.FindAnyObjectByType<MatchMenuController>();
        Call(exiting,"Enter",PreMatchStage.PoolEntry);
        await Until(()=>exiting.FeaturedWaterContact,"Wet exit fixture");
        exitMenu.OpenPause();
        exitMenu.AskExit();
        exitMenu.Confirm();
        await Until(()=>!exiting.Active && exitMatch.Phase==MatchPhase.PreMatch && !exitMatch.GameplayView.CinematicOverride,"Isolated exit cleanup");

        var boost=await FreshArena();
        Call(boost,"Enter",PreMatchStage.VerticalThrust);
        var focus=(Transform)Prop(Prop(Field(boost,"cast"),"Aquatic"),"Focus");
        await Until(()=>boost.StageElapsed>.28f,"Thrust at waterline");
        float baseline=focus.position.y;
        await Until(()=>boost.StageElapsed>1.08f,"Thrust peak");
        float rise=focus.position.y-baseline;
        await Until(()=>boost.StageElapsed>2.38f,"Thrust recovery");
        return new { passed,restart=true,isolatedExit=true,thrustRise=rise,thrustRecovery=focus.position.y-baseline };
    }

    static async Task<PreMatchPresentation> FreshArena()
    {
        if(HubMatchBridge.Active) throw new InvalidOperationException("Use the isolated production Test Lab.");
        var previous=SceneManager.GetActiveScene().handle;
        SceneManager.LoadScene("OlympicMatchArena");
        await Until(()=>SceneManager.GetActiveScene().handle!=previous &&
            Object.FindAnyObjectByType<PreMatchPresentation>()?.Active==true,"Reload the isolated production arena",8f);
        return Object.FindAnyObjectByType<PreMatchPresentation>();
    }
}


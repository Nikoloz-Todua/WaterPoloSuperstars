using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class Milestone30K3CVerification
{

    const string ProductionEvidence="docs/Evidence/Milestone33A4D/Warmup/";
    static string Evidence="docs/Evidence/Milestone30K3C/";
    const BindingFlags Flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
    public static void Start()=>ToduStudios.WaterPolo.Editor.Milestone30BPreview.LaunchPrematch("PoolEntry");
    static T Find<T>() where T:Object => Object.FindAnyObjectByType<T>();
    static object Field(object obj,string name)=>obj.GetType().GetField(name,Flags).GetValue(obj);
    static T Read<T>(object obj,string name)=>(T)obj.GetType().GetProperty(name,Flags).GetValue(obj);
    static async Task Until(Func<bool> ready,string name,float timeout=25f)
    {
        float until=Time.realtimeSinceStartup+timeout;
        while(!ready())
        {
            if(!Application.isPlaying || Time.realtimeSinceStartup>until) throw new InvalidOperationException(name);
            await Awaitable.NextFrameAsync();
        }
    }
    static void Shot(string name)
    {
        if(Evidence==ProductionEvidence && name is not ("Warmup-Water-level-freestyle" or "Warmup-First-Passes" or "Warmup-First-Saves")) return;
        Directory.CreateDirectory(Evidence);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Evidence+name+".png"));
    }

    public static async Task<object> ProductionWarmup()
    {
        var previous=Evidence;
        Evidence=ProductionEvidence;
        try { return await Practice(); }
        finally { Evidence=previous; }
    }

    public static async Task<object> Practice()
    {
        var intro=Find<PreMatchPresentation>();
        var match=Find<PrototypeMatch>();
        var ball=Find<BallController>();
        if(HubMatchBridge.Active) throw new InvalidOperationException("Use the isolated production arena.");
        await Until(()=>intro.Stage==PreMatchStage.Warmup,"Reach physical warm-up");
        float clock=match.Clock.Remaining;
        var warm=Field(intro,"warmup");
        int maximum=intro.PracticeBallCount;
        var captured=new HashSet<string>();
        var counters=new[]{"Collections","Passes","Catches","KeeperCatches","Shots","Saves","Goals","Recoveries","Frames"};
        int frame=0, duplicates=0, illegal=0;
        bool pauseChecked=false, frozen=false;
        while(intro.Stage==PreMatchStage.Warmup)
        {
            string view=intro.CurrentShot;
            float t=intro.StageElapsed;
            string save=null;
            if(t>.16f && view!=null && captured.Add(view)) save="Warmup-"+view.Replace(' ','-');
            if(save==null && view=="Coach instruction" && t>11.18f && captured.Add("Coach gesture")) save="Warmup-Coach-Gesture";
            foreach(var counter in counters)
                if(save==null && Read<int>(warm,counter)>0 && captured.Add(counter)) save="Warmup-First-"+counter;
            if(save!=null) Shot(save);
            if(frame++%8==0)
            {
                foreach(var team in ((Array)Field(warm,"drills")).Cast<object>())
                {
                    var seen=new HashSet<object>();
                    foreach(var practice in ((Array)Field(team,"Balls")).Cast<object>())
                        if(Field(practice,"Owner") is object owner && !seen.Add(owner)) duplicates++;
                    var venue=Field(warm,"field");
                    foreach(var player in ((Array)Field(team,"Players")).Cast<object>())
                    {
                        var root=(Transform)Field(Field(player,"Actor"),"Root");
                        if(!(bool)venue.GetType().GetMethod("Contains",Flags).Invoke(venue,new object[]{root.position,Field(team,"Side")})) illegal++;
                    }
                }
            }
            if(!pauseChecked && view=="Keeper and incoming ball" && captured.Contains("Warmup flight seen"))
            {
                pauseChecked=true;
                var position=Read<Vector3>(warm,"ShotPoint");
                match.SetPaused(true);
                float resume=Time.realtimeSinceStartup+.24f;
                await Until(()=>Time.realtimeSinceStartup>=resume,"Pause in practice flight",2f);
                frozen=position==Read<Vector3>(warm,"ShotPoint") && t==intro.StageElapsed;
                match.SetPaused(false);
            }
            if(view=="Keeper and incoming ball") captured.Add("Warmup flight seen");
            await Awaitable.NextFrameAsync();
        }
        bool clean=intro.PracticeBallCount==0 && GameObject.Find("Prematch practice balls")==null;
        bool official=Object.FindObjectsByType<BallController>().Length==1 && ball.Owner==null &&
            match.BlueScore==0 && match.WhiteScore==0 && match.Clock.Remaining==clock;
        if(intro.Active) intro.SkipAll();
        await Until(()=>match.SprintOff.Starts==1,"One sprint after warm-up",8f);
        return new { maximum,counts=counters.ToDictionary(c=>c,c=>Read<int>(warm,c)),frames=frame,duplicates,illegal,pauseChecked,frozen,clean,official,
            oneSprint=match.SprintOff.Starts,restored=!match.GameplayView.CinematicOverride };
    }

    public static async Task<object> Ceremony()
    {
        var intro=Find<PreMatchPresentation>();
        var match=Find<PrototypeMatch>();
        var ball=Find<BallController>();
        var human=Find<PlayerSelection>().HumanTeam;
        await Until(()=>intro.Stage==PreMatchStage.Warmup,"Opening the warm-up");
        float clock=match.Clock.Remaining;
        var warm=Field(intro,"warmup");
        await Until(()=>intro.Stage==PreMatchStage.Warmup && Read<bool>(warm,"ShotInFlight"),"A human-team shot in flight");
        Shot("Warmup-Goalkeeper-Trajectory");
        await Until(()=>intro.Stage==PreMatchStage.Warmup && Read<bool>(warm,"ShowingSave"),"A physical keeper contact");
        Shot("Warmup-Goalkeeper-Parry");
        await Until(()=>intro.Stage==PreMatchStage.WaterHuddle,"Natural warm-up to huddle");
        var gathering=Field(intro,"huddles");
        var groups=((Array)Field(gathering,"groups")).Cast<object>().ToArray();
        var members=groups.Select(group=>((Array)Field(group,"Members")).Cast<object>().ToArray()).ToArray();
        Transform Root(object m)=>(Transform)Field(Field(m,"Actor"),"Root");
        var wave=groups.Select(g=>(float)Field(g,"Cheer")).ToArray();
        var speech=groups.Select(g=>(float)Field(g,"Speech")).ToArray();
        var captions=groups.Select(g=>((PrematchTeamIdentity)Field(g,"Identity")).displayName).ToArray();
        var captains=groups.Select(g=>((SwimmerIdentity)Field(Field(g,"Captain"),"Identity")).CapNumber).ToArray();
        float duration=Read<float>(gathering,"Duration");
        bool ballsCleared=intro.PracticeBallCount==0 && GameObject.Find("Prematch practice balls")==null;
        var peaks=new[]{new float[7],new float[7]};
        var crossed=new[]{new float[7],new float[7]};
        var seen=new HashSet<string>();
        float minSpacing=20f;
        int invalid=0;
        var venue=Read<object>(Read<object>(Field(intro,"cast"),"Aquatic"),"Venue");
        while(intro.Stage==PreMatchStage.WaterHuddle)
        {
            float t=intro.StageElapsed;
            int home=(int)human;
            int away=1-home;
            if(t>.7f && seen.Add("gather")) Shot("Huddle-Both-Teams-Gathering");
            if(t>speech[home]+.55f && seen.Add("speech")) Shot("Huddle-Human-Captain");
            if(t>wave[home]+.59f && seen.Add("load")) Shot("Huddle-Human-Load");
            if(t>wave[home]+1.04f && seen.Add("home")) Shot("Huddle-Human-Thrust");
            if(t>wave[away]+1.04f && seen.Add("away")) Shot("Huddle-Opponent-Thrust");
            if(t>wave[away]+1.65f && seen.Add("settle")) Shot("Huddle-Recovery");
            for(int side=0;side<2;side++)
                for(int i=0;i<members[side].Length;i++)
                {
                    Vector3 p=Root(members[side][i]).position;
                    if(!(bool)venue.GetType().GetMethod("Contains",Flags).Invoke(venue,new object[]{p,side})) invalid++;
                    if(t>=wave[side])
                    {
                        float rise=p.y+1.39f;
                        peaks[side][i]=Mathf.Max(peaks[side][i],rise);
                        if(rise>.32f && crossed[side][i]==0f) crossed[side][i]=t;
                    }
                    if(t>speech[side])
                        for(int j=i+1;j<members[side].Length;j++)
                        {
                            var diff=Root(members[side][j]).position-p;
                            diff.y=0f;
                            minSpacing=Mathf.Min(minSpacing,diff.magnitude);
                        }
                }
            await Awaitable.NextFrameAsync();
        }
        int[][] numbers=new int[2][];
        bool formationValid=true;
        for(int i=0;i<2;i++)
        {
            var expect=i==0?PreMatchStage.HumanFormation:PreMatchStage.OpponentFormation;
            var side=i==0?human:human==PrototypeTeam.Blue?PrototypeTeam.White:PrototypeTeam.Blue;
            await Until(()=>intro.Stage==expect && intro.StageElapsed>.34f,"Animated formation entry");
            if(i==0) Shot("Formation-Human-Stagger-In");
            await Until(()=>intro.Stage==expect && intro.StageElapsed>1.17f,"Settled starting cards");
            Shot(i==0?"Formation-Human":"Formation-Opponent");
            var cards=((Array)Field(Field(intro,"formation"),"cards")).Cast<object>().ToArray();
            var identities=cards.Select(c=>(SwimmerIdentity)Field(c,"Identity")).ToArray();
            numbers[i]=identities.Select(a=>a.CapNumber).ToArray();
            formationValid &= identities.Length==7 && identities.Distinct().Count()==7 && identities.All(a=>a.Team==side);
        }
        bool quiet=match.BlueScore==0 && match.WhiteScore==0 && match.Clock.Remaining==clock && ball.Owner==null;
        await Until(()=>!intro.Active && match.IsPeriodSprint,"Formation cleanup and normal handoff",9f);
        await Until(()=>match.SprintOff.Starts==1,"One official sprint",8f);
        await Until(()=>match.IsPlaying && ball.Owner!=null,"Physical opening acquisition",16f);
        Shot("Official-Match-Handoff");
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
        return new {duration,wave,speech,captains,captions,peaks,spread=crossed.Select(times=>times.Max()-times.Min()).ToArray(),
            minSpacing,invalid,chanted=Read<int>(gathering,"Chants"),splashes=Read<int>(gathering,"BoostSplashes"),ballsCleared,
            formationValid,numbers,quiet,clean=intro.CastCount==0 && GameObject.Find("Prematch formation cards")==null,
            official=Object.FindObjectsByType<BallController>().Length,oneSprint=match.SprintOff.Starts,pickup=match.SprintOff.Acquisitions,
            warmup=new[]{"Collections","Passes","Catches","KeeperCatches","Shots","Saves","Goals","Recoveries"}.ToDictionary(c=>c,c=>Read<int>(warm,c)),
            restored=!match.GameplayView.CinematicOverride };
    }

    static void Enter(PreMatchPresentation intro,PreMatchStage stage)=>
        typeof(PreMatchPresentation).GetMethod("Enter",Flags).Invoke(intro,new object[]{stage});

    static async Task<PreMatchPresentation> ReloadArena()
    {
        if(HubMatchBridge.Active) throw new InvalidOperationException("Isolated production arena required.");
        var previous=SceneManager.GetActiveScene().handle;
        SceneManager.LoadScene("OlympicMatchArena");
        await Until(()=>SceneManager.GetActiveScene().handle!=previous && Find<PreMatchPresentation>()?.Active==true,"Load isolated arena",8f);
        return Find<PreMatchPresentation>();
    }

    static void SkipButton()
    {
        var skip=GameObject.Find("SkipIntro");
        if(skip==null || EventSystem.current==null) throw new InvalidOperationException("Skip Intro available");
        ExecuteEvents.Execute(skip,new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left},ExecuteEvents.pointerClickHandler);
    }

    static void SeedSwimmers(PreMatchPresentation intro,PrototypeMatch match)
    {
        var aquatic=Read<object>(Field(intro,"cast"),"Aquatic");
        aquatic.GetType().GetMethod("SampleEntry").Invoke(aquatic,new object[]{13f,match.PresentationTime,0f});
    }

    public static async Task<object> CancelStages()
    {
        var runs=new[] {"Pass flight","Goalkeeper flight","Coach","Gather","Speech","Rise","Formation entry","Formation display","Restart in flight"};
        var passed=new List<string>();
        foreach(var run in runs)
        {
            var intro=await ReloadArena();
            var match=Find<PrototypeMatch>();
            var ball=Find<BallController>();
            float clock=match.Clock.Remaining;
            if(run.StartsWith("Formation"))
            {
                Enter(intro,PreMatchStage.HumanFormation);
                await Until(()=>intro.StageElapsed>(run.EndsWith("entry")?.31f:1.15f),run,3f);
                if(run.EndsWith("display"))
                {
                    Shot("Formation-Human");
                    await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();
                }
            }
            else if(run is "Gather" or "Speech" or "Rise")
            {
                SeedSwimmers(intro,match);
                Enter(intro,PreMatchStage.WaterHuddle);
                var group=((Array)Field(Field(intro,"huddles"),"groups")).GetValue((int)Find<PlayerSelection>().HumanTeam);
                float at=run=="Gather"?.66f:run=="Speech"?(float)Field(group,"Speech")+.55f:(float)Field(group,"Cheer")+1f;
                await Until(()=>intro.StageElapsed>at,run,12f);
            }
            else
            {
                SeedSwimmers(intro,match);
                Enter(intro,PreMatchStage.Warmup);
                var warm=Field(intro,"warmup");
                await Until(()=>run=="Coach"?intro.CurrentShot=="Coach instruction":run=="Goalkeeper flight"?
                    Read<bool>(warm,"ShotInFlight"):Read<int>(warm,"Passes")>0,run,14f);
            }
            if(run=="Restart in flight")
            {
                var menu=Find<MatchMenuController>();
                menu.OpenPause();menu.AskRestart();menu.Confirm();
            }
            else SkipButton();
            await Until(()=>!intro.Active && match.IsPeriodSprint,run+" cleanup",3f);
            await Until(()=>match.SprintOff.Starts==1,"Single restart or sprint",8f);
            if(match.Clock.Remaining!=clock || match.BlueScore!=0 || match.WhiteScore!=0 || ball.Owner!=null ||
                intro.CastCount!=0 || intro.PracticeBallCount!=0 || match.GameplayView.CinematicOverride ||
                GameObject.Find("Prematch formation cards")!=null || Object.FindObjectsByType<BallController>().Length!=1)
                throw new InvalidOperationException(run+" left authoritative or cinematic state behind");
            passed.Add(run);
        }
        var opponent=await ReloadArena();
        Enter(opponent,PreMatchStage.OpponentFormation);
        await Until(()=>opponent.StageElapsed>1.16f,"Settled opposition cards");
        Shot("Formation-Opponent");
        await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();
        return passed.ToArray();
    }

    sealed class MemoryProfile : IProfileRepository
    {
        LocalProfile state;
        public LocalProfile Load()=>state;
        public void Save(LocalProfile profile)=>state=profile;
    }

    public static async Task<object> OfficialExit()
    {
        await Until(()=>Find<HubView>()!=null && HubApplication.Instance?.Progression!=null,"Boot to lobby");
        var app=HubApplication.Instance;
        var original=app.Progression;
        var sandbox=new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions);
        app.UseVerificationProfile(sandbox);
        try
        {
            var before=sandbox.Snapshot;
            app.LaunchDivision("division_1");
            await Until(()=>Find<PreMatchPresentation>()?.Active==true,"Official match ceremony");
            var intro=Find<PreMatchPresentation>();
            Enter(intro,PreMatchStage.PoolEntry);
            await Until(()=>intro.Stage==PreMatchStage.Warmup && intro.PracticeBallCount>0,"Official practice stage");
            var menu=Find<MatchMenuController>();
            menu.OpenPause();menu.AskExit();menu.Confirm();
            await Until(()=>Find<HubView>()!=null && !app.Busy,"Exit to lobby");
            bool clean=Find<PreMatchPresentation>()==null && GameObject.Find("Prematch practice balls")==null;

            app.LaunchDivision("division_1");
            await Until(()=>Find<PreMatchPresentation>()?.Active==true,"Reload official roster for formation");
            intro=Find<PreMatchPresentation>();
            Enter(intro,PreMatchStage.HumanFormation);
            var formation=((Array)Field(Field(intro,"formation"),"cards")).Cast<object>().ToArray();
            var names=formation.Select(c=>((TMPro.TMP_Text)Field(c,"Name")).text).ToArray();
            var rated=formation.Count(c=>((TMPro.TMP_Text)Field(c,"Rating")).text.Length>0);
            var formats=await CheckCardFormats(formation);
            menu=Find<MatchMenuController>();
            menu.OpenPause();menu.AskExit();menu.Confirm();
            await Until(()=>Find<HubView>()!=null && !app.Busy,"Exit from official formation");
            var after=sandbox.Snapshot;
            return new { clean=clean && Find<PreMatchPresentation>()==null && GameObject.Find("Prematch formation cards")==null,
                abandoned=after.activeMatch==null,games=after.played-before.played,coins=after.coins-before.coins,gems=after.gems-before.gems,
                names,rated,formats };
        }
        finally { app.UseVerificationProfile(original); }
    }

    static async Task<string[]> CheckCardFormats(object[] cards)
    {
        // Use temporary Game View size entries and restore the user's previous size.
        const BindingFlags editorFlags=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance|BindingFlags.Static;
        var assembly=typeof(UnityEditor.Editor).Assembly;
        var type=assembly.GetType("UnityEditor.GameView");
        var window=UnityEditor.EditorWindow.GetWindow(type);
        window.Focus();
        var selected=type.GetProperty("selectedSizeIndex",editorFlags);
        var sizes=assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance",editorFlags).GetValue(null);
        var group=sizes.GetMethod("GetGroup",editorFlags).Invoke(singleton,new[]{type.GetProperty("currentSizeGroupType",editorFlags).GetValue(window)});
        var groupType=group.GetType();
        int original=(int)selected.GetValue(window), added=-1;
        var results=new List<string>();
        try
        {
            foreach(var size in new[]{(1280,960),(1560,720)})
            {
                var data=Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),new object[]{
                    Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),size.Item1,size.Item2,"Temporary 30K.3C"});
                groupType.GetMethod("AddCustomSize").Invoke(group,new[]{data});
                added=(int)groupType.GetMethod("GetTotalCount").Invoke(group,null)-1;
                selected.SetValue(window,added);
                window.Repaint();
                await Until(()=>Screen.width==size.Item1 && Screen.height==size.Item2 && Find<PreMatchPresentation>().StageElapsed>1.05f,"Formation aspect ratio",3f);
                await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();
                Canvas.ForceUpdateCanvases();
                var bounds=new List<Rect>();
                foreach(var card in cards)
                {
                    var corners=new Vector3[4];
                    ((RectTransform)Field(card,"Rect")).GetWorldCorners(corners);
                    var low=RectTransformUtility.WorldToScreenPoint(null,corners[0]);
                    var high=RectTransformUtility.WorldToScreenPoint(null,corners[2]);
                    bounds.Add(Rect.MinMaxRect(low.x,low.y,high.x,high.y));
                }
                bool safe=bounds.All(b=>Screen.safeArea.Contains(b.min) && Screen.safeArea.Contains(b.max));
                int overlaps=0;
                for(int a=0;a<bounds.Count;a++) for(int b=a+1;b<bounds.Count;b++) if(bounds[a].Overlaps(bounds[b])) overlaps++;
                string label=$"{Screen.width}x{Screen.height}";
                Shot("Formation-Catalog-"+label);
                await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();
                results.Add($"{label} safe={safe} card overlaps={overlaps}");
                selected.SetValue(window,original);
                groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[]{added});
                added=-1;
            }
        }
        finally
        {
            selected.SetValue(window,original);
            if(added>=0) groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[]{added});
        }
        return results.ToArray();
    }
}


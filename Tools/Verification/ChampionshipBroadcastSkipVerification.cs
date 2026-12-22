using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using Object=UnityEngine.Object;
public static class ChampionshipBroadcastSkipVerification
{
    const string Out="docs/Evidence/Milestone33B2B/Skip-runtime.txt";
    static T Find<T>() where T:Object=>Object.FindAnyObjectByType<T>();
    static async Task Wait(Func<bool> condition,string label,double timeout=60){double end=EditorApplication.timeSinceStartup+timeout;while(!condition()){if(EditorApplication.timeSinceStartup>end)throw new Exception(label);await Awaitable.NextFrameAsync();}}
    static async Task Frames(int n){while(n-->0)await Awaitable.NextFrameAsync();}
    static async Task WaitSeconds(float seconds){float end=Time.realtimeSinceStartup+seconds;while(Time.realtimeSinceStartup<end)await Awaitable.NextFrameAsync();}
    static async Task StartMatch(HubApplication app)
    {
        await Wait(()=>!app.Busy&&Find<HubView>()!=null,"Lobby");var hub=Find<HubView>();if(hub.Page!="Lobby")hub.Show("Lobby");
        await WaitSeconds(.35f);hub.home.play.onClick.Invoke();await Wait(()=>Object.FindObjectsByType<Button>().Any(b=>b.name=="Mode_quick"),"Quick Match");
        await WaitSeconds(.35f);Object.FindObjectsByType<Button>().Single(b=>b.name=="Mode_quick").onClick.Invoke();
        await Wait(()=>Find<PreMatchPresentation>()?.Active==true,"Active Grand Opening");
    }
    public static async Task<string> Run()
    {
        if(!Application.isPlaying||HubApplication.Instance==null)throw new InvalidOperationException("Start Boot in advancing Play Mode before the skip fixture.");
        var app=HubApplication.Instance;await Wait(()=>app!=null&&!app.Busy&&Find<HubView>()!=null,"Boot");
        var original=app.Progression;var overrideVariant=PrematchVariantOverride.RequestedVariant;int seed=PrematchVariantOverride.RequestedSeed;var log=new List<string>();
        var settings=InputSystem.settings;var input=settings.editorInputBehaviorInPlayMode;var background=settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        var mouse=InputSystem.AddDevice<Mouse>();var keyboard=InputSystem.AddDevice<Keyboard>();
        app.UseVerificationProfile(new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions));
        try
        {
            PrematchVariantOverride.Force(0);PrematchVariantOverride.SetSeed(4871);
            var stages=new[]{PreMatchStage.ArenaIntro,PreMatchStage.TeamWalkout,PreMatchStage.FormalLineup,PreMatchStage.CaptainExchange,PreMatchStage.CaptainGreetings,PreMatchStage.PoolEntry,PreMatchStage.Warmup,PreMatchStage.HumanFormation};
            for(int i=0;i<stages.Length;i++)
            {
                var target=stages[i];await StartMatch(app);var intro=Find<PreMatchPresentation>();var match=Find<PrototypeMatch>();float clock=match.Clock.Remaining;
                for(int guard=0;intro.Stage!=target&&guard<15;guard++)
                {
                    if(target==PreMatchStage.Warmup&&intro.Stage==PreMatchStage.PoolEntry){await Wait(()=>intro.Stage==PreMatchStage.Warmup,"Existing pool-entry contacts before warm-up");break;}
                    await Wait(()=>intro.StageElapsed>.25f,"Advance available");intro.Advance();await Frames(3);
                }
                if(intro.Stage!=target)throw new Exception("Target stage not reached: "+target);
                await WaitSeconds(target==PreMatchStage.TeamWalkout?3.8f:target==PreMatchStage.ArenaIntro?2.9f:target==PreMatchStage.FormalLineup?3.4f:.4f);
                if(i==0)
                {
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));await Frames(3);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Frames(3);
                    float stopped= intro.StageElapsed;
                    await WaitSeconds(.45f);
                    if(!match.IsPaused||Mathf.Abs(intro.StageElapsed-stopped)>.001f)throw new Exception("Prematch pause did not freeze the director");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Escape));await Frames(3);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Frames(3);
                    if(match.IsPaused)throw new Exception("Resume failed");log.Add("Escape pause/resume froze the overview clock.");
                }
                if(i<3)
                {
                    var intervals=new List<double>();double previous=EditorApplication.timeSinceStartup;
                    for(int frame=0;frame<45&&intro.Stage==target;frame++)
                    {await Awaitable.NextFrameAsync();double now=EditorApplication.timeSinceStartup;if(frame>=5)intervals.Add((now-previous)*1000);previous=now;}
                    intervals.Sort();if(intervals.Count>0)log.Add($"{target}: actual Editor no-capture median {intervals[intervals.Count/2]:F2}ms, {Screen.width}x{Screen.height}, {intervals.Count} samples.");
                }
                if(i%2==0)
                {InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Backspace));await Frames(4);InputSystem.QueueStateEvent(keyboard,new KeyboardState());}
                else
                {
                    var button=Object.FindObjectsByType<Button>().Single(b=>b.name=="SkipIntro");var rect=(RectTransform)button.transform;
                    var p=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));if(!Screen.safeArea.Contains(p))throw new Exception("Skip pointer outside safe area");
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=p});await Frames(3);InputSystem.QueueStateEvent(mouse,new MouseState{position=p,buttons=1});await Frames(3);InputSystem.QueueStateEvent(mouse,new MouseState{position=p});
                }
                await Wait(()=>!intro.Active,"Skip "+target,15);await Frames(4);
                bool clean=Object.FindObjectsByType<BallController>().Length==1&&!GameObject.Find("Prematch visual cast")&&!GameObject.Find("Broadcast visual ball 0")&&!GameObject.Find("Presentation jacket and slides")&&Find<PoolsideReserveBenches>().Count==16;
                if(!clean||match.Clock.Remaining!=clock||!match.IsPeriodSprint)throw new Exception("Invalid cleanup: "+target);
                log.Add($"{target}: {(i%2==0?"Backspace":"Skip Intro pointer")} -> period sprint, clock frozen, 1 ball, 16 reserves, cast/clothes/props removed");File.WriteAllLines(Out,log);
                if(i==0){await Wait(()=>match.IsPlaying&&!match.AwaitingOpeningPossession,"Skip reaches actual live possession",60);var intervals=new List<double>();double previous=EditorApplication.timeSinceStartup;for(int frame=0;frame<90;frame++){await Awaitable.NextFrameAsync();double now=EditorApplication.timeSinceStartup;if(frame>=20)intervals.Add((now-previous)*1000);previous=now;}intervals.Sort();log.Add($"Orbit skip completed authoritative opening sprint and live possession; actual Editor median {intervals[intervals.Count/2]:F2}ms, {Screen.width}x{Screen.height}.");}
                app.ReturnToLobby(true);await Wait(()=>!app.Busy&&Find<HubView>()!=null,"Return from skipped match");
            }
            return string.Join("\n",log);
        }
        finally
        {
            settings.editorInputBehaviorInPlayMode=input;settings.backgroundBehavior=background;InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);
            PrematchVariantOverride.Force(overrideVariant);PrematchVariantOverride.SetSeed(seed);
            if(SceneManager.GetActiveScene().name=="OlympicMatchArena")app.ReturnToLobby(true);await Wait(()=>!app.Busy,"Arena closed");app.UseVerificationProfile(original);app.OpenLobby();await Wait(()=>!app.Busy&&Find<HubView>()?.Service==original,"Original profile restored");File.WriteAllLines(Out,log);
        }
    }
    sealed class MemoryProfile:IProfileRepository{string content;public LocalProfile Load()=>content==null?null:LocalProfileCodec.FromJson(content);public void Save(LocalProfile profile)=>content=JsonUtility.ToJson(profile);}
}

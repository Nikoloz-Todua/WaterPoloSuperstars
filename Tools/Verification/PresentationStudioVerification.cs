using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEditor;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using Object=UnityEngine.Object;

public static class PresentationStudioVerification
{
    const string Output="docs/Evidence/Milestone33A7C3/";
    const string Film="Temp/C3Review/";
    static Mouse mouse;
    static Keyboard keyboard;
    static int frame;
    static readonly List<string> log=new();
    static T Find<T>() where T:Object=>Object.FindAnyObjectByType<T>();
    static Button B(string key)=>Object.FindObjectsByType<Button>().FirstOrDefault(b=>b.name==key);
    static void Check(bool ok,string message)
    {
        if(!ok) throw new InvalidOperationException(message);
        log.Add(message);
        File.WriteAllLines(Output+"Studio.txt",log);
    }
    static async Task Wait(Func<bool> test,string label)
    {
        double end=EditorApplication.timeSinceStartup+30;
        while(!test() && EditorApplication.timeSinceStartup<end) await Awaitable.NextFrameAsync();
        if(!test()) throw new InvalidOperationException(label);
        await Frames(4);
    }
    static async Task Frames(int n)
    {
        while(n-->0) await Awaitable.NextFrameAsync();
    }
    static async Task Move(Vector2 p,int buttons)
    {
        InputSystem.QueueStateEvent(mouse,new MouseState{position=p,buttons=(ushort)buttons});
        await Frames(3);
    }
    static async Task Press(Key key)
    {
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));
        await Frames(4);
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        await Frames(4);
    }
    static async Task Click(string key)
    {
        var b=B(key);
        if(!b) throw new Exception("Missing "+key);
        await ClickAt((RectTransform)b.transform);
    }
    static async Task ClickAt(RectTransform rect,float fraction=.5f)
    {
        var local=rect.rect.center+Vector2.right*((fraction-.5f)*rect.rect.width);
        var point=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(local));
        if(!Screen.safeArea.Contains(point)) throw new Exception("Control outside safe area "+rect.name);
        await Move(point,0);await Move(point,1);await Move(point,0);await Frames(5);
    }
    static async Task Record(string name,float seconds=.64f)
    {
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Film+name+".png"));
        await Frames(3);
        float end=Time.realtimeSinceStartup+seconds, next=0;
        while(Time.realtimeSinceStartup<end)
        {
            await Awaitable.NextFrameAsync();
            if(Time.realtimeSinceStartup<next) continue;
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(Film+$"frame-{frame++:0000}.png"));
            next=Time.realtimeSinceStartup+.1f;
        }
    }

    static (string label,Vector3 position,Quaternion rotation)[] Snapshot(PreMatchPresentation director)
    {
        var result=new List<(string,Vector3,Quaternion)>();
        void Add(Transform t) => result.Add((t.name,t.position,t.rotation));
        Add(Find<Camera>().transform);
        var cast=typeof(PreMatchPresentation).GetField("cast",System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance).GetValue(director);
        var teams=(Array)cast.GetType().GetField("teams",System.Reflection.BindingFlags.NonPublic |
            System.Reflection.BindingFlags.Instance).GetValue(cast);
        foreach(Array team in teams)
            foreach(var actor in team)
            {
                Add((Transform)actor.GetType().GetField("Root").GetValue(actor));
                Add((Transform)actor.GetType().GetProperty("Hand").GetValue(actor));
            }
        foreach(string name in new[]{"Blue pennant","White pennant","Practice ball 1","Practice ball 2",
            "Practice ball 3","Practice ball 4","Ceremonial competition ball"})
            if(GameObject.Find(name) is GameObject prop) Add(prop.transform);
        return result.ToArray();
    }

    static async Task CheckRebuild(PreMatchPresentation d)
    {
        var before=Snapshot(d);
        int passes=d.WarmupPasses,catches=d.WarmupCatches,greetings=d.MovingGreetings;
        await Click("StudioStep");
        await Click("StudioBack");
        await Wait(()=>!d.StudioSeeking,"Rebuild "+d.StudioShot);
        var after=Snapshot(d);
        Check(before.Select(x=>x.label).SequenceEqual(after.Select(x=>x.label)) && passes==d.WarmupPasses &&
            catches==d.WarmupCatches && greetings==d.MovingGreetings,"Restored visible cast and interaction counts");
        float distance=0,angle=0;
        for(int i=0;i<before.Length;i++)
        {
            distance=Mathf.Max(distance,Vector3.Distance(before[i].position,after[i].position));
            angle=Mathf.Max(angle,Quaternion.Angle(before[i].rotation,after[i].rotation));
        }
        string note=$"{d.StudioShot} reconstructed {before.Length} transforms with max {distance*1000:F2} mm and {angle:F2} degrees";
        File.AppendAllText(Output+"Studio.txt",note+Environment.NewLine);
        Check(distance<.01f && angle<1f,note);
    }

    static string Hashes()=>string.Join("/",new[]{HubApplication.SavePath,HubApplication.SavePath+".bak"}
        .Select(p=>File.Exists(p)?Convert.ToBase64String(SHA256.Create().ComputeHash(File.ReadAllBytes(p))):"absent"));

    public static async Task<string> Run()
    {
        Directory.CreateDirectory(Output);
        Directory.CreateDirectory(Film);
        var app=HubApplication.Instance;
        var before=JsonUtility.ToJson(app.Progression.Snapshot);
        string prefs=PlayerPrefs.GetString(PrematchVariantSelection.StorageKey),hash=Hashes();
        var settings=InputSystem.settings;
        var behavior=settings.editorInputBehaviorInPlayMode;
        var background=settings.backgroundBehavior;
        float fixedStep=Time.fixedDeltaTime;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        mouse=InputSystem.AddDevice<Mouse>();
        keyboard=InputSystem.AddDevice<Keyboard>();
        try
        {
            var hub=Find<HubView>();
            Check(hub!=null,"MainLobby loaded");
            if(hub.Page!="Lobby") hub.Show("Lobby");
            await Frames(10);
            await ClickAt((RectTransform)hub.home.team.transform);
            await Record("Team");
            await Click("OpenPresentationStudio");
            await Wait(()=>B("Preview3"),"Film library");
            await Record("Films",1.4f);
            Check(Enumerable.Range(0,4).All(i=>B("Preview"+i)),"All four Play targets visible");
            int firstSeed=-1;
            foreach(var id in new[]{3,1,2,0,3})
            {
                await Click("Preview"+id);
                await Wait(()=>Find<PreMatchPresentation>()?.IsStudio==true && !app.Busy,"Preview initialized");
                var d=Find<PreMatchPresentation>();
                var match=Find<PrototypeMatch>();
                float clock=match.Clock.Remaining;
                Check(d.CurrentVariantId==PrematchVariantCatalog.Get(id).key && d.CastCount==14 &&
                    match.IsPreMatchPresentation && Camera.allCamerasCount==1 &&
                    Object.FindObjectsByType<AudioListener>().Length==1 && Object.FindObjectsByType<BallController>().Length==1,
                    d.CurrentVariantName+" · 14 actors, one camera, listener and official ball");
                await Record("Film"+id,.52f);
                await Click("StudioPlay");
                float t=d.StudioSeconds;
                await Frames(15);
                Check(t>0 && d.StudioSeconds==t,"Playback paused at "+t);
                async Task Cue(string suffix)
                {
                    await Click("StudioShots");
                    string key="v"+(id+1)+"."+suffix;
                    if(suffix=="official") await Record("Shots",.8f);
                    await Click("Cue."+key);
                    await Wait(()=>!d.StudioSeeking && d.StudioShot==key,key);
                    Check(d.StudioShot==key,"Reconstructed "+key);
                }
                if(id==3 && firstSeed<0)
                {
                    firstSeed=d.PresentationSeed;
                    await Cue("official");
                    await Press(Key.Space);
                    await Record("Approach",2.03f);
                    await Press(Key.Space);
                    Check(d.OfficialCollected,"Official palm collected ball");
                    await Record("Grip");
                    var eye=Find<Camera>().transform;
                    var directed=eye.position;
                    var orientation=eye.rotation;
                    await Click("StudioCamera");
                    await Click("StudioGraphics");
                    var point=new Vector2(Screen.width*.5f,Screen.height*.45f);
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=2,delta=new Vector2(42,-8)});
                    await Frames(3);
                    Check(Quaternion.Angle(orientation,eye.rotation)>1f,"Right drag orbits");
                    var orbit=eye.position;
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=point,scroll=new Vector2(0,180)});
                    await Frames(3);
                    Check(Vector3.Distance(orbit,eye.position)>.02f,"Mouse wheel zooms");
                    var zoom=eye.position;
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=point,buttons=4,delta=new Vector2(10,6)});
                    await Frames(3);
                    Check(Vector3.Distance(zoom,eye.position)>.005f,"Middle drag pans");
                    await Move(point,0);
                    await Record("Inspect");
                    await Click("StudioCamera");
                    Check(Vector3.Distance(directed,eye.position)<.001f && Quaternion.Angle(eye.rotation,orientation)<.05f,
                        "Restored original directed pose");
                    await Click("StudioGraphics");
                    t=d.StudioSeconds;
                    await Click("StudioStep");
                    Check(Mathf.Abs(d.StudioSeconds-t-1f/30)<.001f,"Step forward");
                    await Click("StudioBack");
                    await Wait(()=>!d.StudioSeeking,"Step back");
                    Check(Mathf.Abs(d.StudioSeconds-t)<.001f && d.OfficialCollected,"Step back reconstructed ball");
                    await Click("StudioNext");
                    await Wait(()=>!d.StudioSeeking,"Next");
                    Check(d.Stage==PreMatchStage.TeamWalkout,"Next shot");
                    await Click("StudioPrevious");
                    await Wait(()=>!d.StudioSeeking,"Previous");
                    Check(d.StudioShot=="v4.official" && !d.OfficialCollected,"Previous shot resets ownership");
                    await Click("StudioReplay");
                    await Wait(()=>!d.StudioSeeking,"Retake");
                    foreach(string value in new[]{"2x","0.25x","0.5x","1x"})
                    {
                        await Click("StudioSpeed");
                        Check(B("StudioSpeed").GetComponentInChildren<TMPro.TMP_Text>().text==value,"Selected "+value);
                        await Press(Key.Space);
                        var at=d.StudioSeconds;
                        float dt=0;
                        while(dt<.60f)
                        {
                            dt+=Mathf.Min(Time.unscaledDeltaTime,.1f);
                            await Awaitable.NextFrameAsync();
                        }
                        float ratio=(d.StudioSeconds-at)/dt;
                        await Press(Key.Space);
                        float selected=float.Parse(value.TrimEnd('x'),System.Globalization.CultureInfo.InvariantCulture);
                        Check(Mathf.Abs(ratio-selected)<.13f,$"Measured {ratio:F2}x on presentation clock");
                    }
                    await Click("StudioRestart");
                    await Wait(()=>!d.StudioSeeking,"Restart");
                    Check(d.Stage==PreMatchStage.ArenaIntro && d.StudioSeconds<1 && !d.OfficialCollected,"Restart resets cast");
                }
                else if(id==1)
                {
                    await Click("StudioShots");
                    Check(B("Cue.v2.practice")==null,"No invisible practice chapter");
                    await Click("StudioShots");
                    await Cue("cross");
                    Check(d.PennantTransfers==2,"Both pennants transferred before high-fives");
                    await Press(Key.Space);
                    await Record("Greetings",2.5f);
                    await Press(Key.Space);
                    Check(d.MovingGreetings>0,"Moving palm contacts");
                    await CheckRebuild(d);
                    await Cue("entry.water");
                    await Record("Entry");
                }
                else if(id==2)
                {
                    await Cue("practice.pass");
                    Check(d.PracticeBallCount==4,"Four practice balls");
                    await Press(Key.Space);
                    await Record("Pass",2.6f);
                    await Press(Key.Space);
                    Check(d.WarmupCatches>0,"Physical reception after direct seek");
                    await CheckRebuild(d);
                    await Cue("human.seven");
                    await Press(Key.H);
                    Check(!B("StudioPlay") && !GameObject.Find("NextHint") && !GameObject.Find("ProgressTrack"),
                        "Clean frame hides transport and match hints");
                    await Record("Seven");
                    await Press(Key.H);
                    Check(B("StudioPlay"),"Transport restored");
                    Check(d.VisibleCards==7 && d.PracticeBallCount==0,"Seven human cards, no practice host");
                    await Cue("opponent.seven");
                    Check(d.VisibleCards==7,"Seven opponent cards");
                    await Record("Rivals");
                    await Cue("sprint");
                    await Press(Key.Space);
                    await Frames(5);
                    await Wait(()=>d.StudioSeconds>=d.StudioDuration,"End hold");
                    Check(match.IsPreMatchPresentation && match.SprintOff.Starts==0,"Final frame stays outside race");
                }
                else if(id==0)
                {
                    await ClickAt((RectTransform)GameObject.Find("StudioScrub").transform,.29f);
                    await Wait(()=>!d.StudioSeeking,"Scrub forward");
                    Check(Mathf.Abs(d.StudioSeconds/d.StudioDuration-.29f)<.01f,"Rail seek");
                    await Cue("walkout.rear");
                    await Press(Key.Space);
                    await Record("Rear",1.4f);
                    await Press(Key.Space);
                }
                else Check(firstSeed==d.PresentationSeed,"Same seed after repeated entry");
                Check(match.IsPreMatchPresentation && match.Clock.Remaining==clock && Time.timeScale==1 &&
                    Time.fixedDeltaTime==fixedStep,"Stopped match and unchanged global time");
                if(id==0) await Press(Key.Escape);
                else await Click(id==3 && frame>90?"StudioTeam":"StudioLibrary");
                await Wait(()=>Find<HubView>()!=null && !app.Busy,"Lobby restored");
                Check(!Find<PreMatchPresentation>() && !Find<BallController>() && !GameObject.Find("Prematch practice balls") &&
                    !GameObject.Find("Championship entrance"),"Arena unloaded");
                if(Find<HubView>().Page=="Tactics") await Click("OpenPresentationStudio");
            }
            string ReadSeed()=>GameObject.Find("StudioSeed").GetComponent<TMPro.TMP_InputField>().text;
            string seedText=ReadSeed();
            await Click("NewStudioSeed");
            Check(ReadSeed()!=seedText,"Generated fresh preview seed");
            var input=GameObject.Find("StudioSeed").GetComponent<TMPro.TMP_InputField>();
            await ClickAt((RectTransform)input.transform);
            input.text=seedText;
            await Press(Key.Enter);
            Check(ReadSeed()==seedText,"Re-entered the previous seed");
            await Press(Key.Escape);
            await Wait(()=>Find<HubView>()?.Page=="Tactics","Back to Team");
            await Press(Key.Escape);
            Check(Find<HubView>().Page=="Lobby","Team returns to Lobby");
            Check(hash==Hashes() && before==JsonUtility.ToJson(app.Progression.Snapshot) &&
                prefs==PlayerPrefs.GetString(PrematchVariantSelection.StorageKey),"Unchanged profile, backup, memory and rotation");
            return string.Join("\n",log);
        }
        finally
        {
            File.WriteAllText(Film+"count.txt",frame.ToString());
            settings.editorInputBehaviorInPlayMode=behavior;
            settings.backgroundBehavior=background;
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
        }
    }
}
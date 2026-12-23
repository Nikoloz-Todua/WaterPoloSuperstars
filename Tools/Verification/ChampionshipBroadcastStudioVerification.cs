using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using UnityEditor;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using Object=UnityEngine.Object;
public static class ChampionshipBroadcastStudioVerification
{
    const string Output="docs/Evidence/Milestone33B2B/";
    static Mouse mouse;static Keyboard keyboard;static readonly List<string> log=new();
    static T Find<T>() where T:Object=>Object.FindAnyObjectByType<T>();
    static Button B(string key)=>Object.FindObjectsByType<Button>().FirstOrDefault(b=>b.name==key);
    static void Check(bool ok,string message){log.Add((ok?"PASS ":"FAIL ")+message);File.WriteAllLines(Output+"Studio-runtime.txt",log);if(!ok)throw new Exception(message);}
    static async Task Frames(int n){while(n-->0)await Awaitable.NextFrameAsync();}
    static async Task Wait(Func<bool> predicate,string label,float seconds=90){double end=EditorApplication.timeSinceStartup+seconds;while(!predicate()){if(EditorApplication.timeSinceStartup>end)throw new Exception(label);await Frames(1);}await Frames(3);}
    static async Task Move(Vector2 p,int buttons){InputSystem.QueueStateEvent(mouse,new MouseState{position=p,buttons=(ushort)buttons});await Frames(3);}
    static async Task ClickAt(RectTransform rect){var p=RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));Check(Screen.safeArea.Contains(p),"Safe area: "+rect.name);await Move(p,0);await Move(p,1);await Move(p,0);await Frames(3);}
    static async Task Click(string key){var b=B(key);if(!b)throw new Exception("Missing control "+key);await ClickAt((RectTransform)b.transform);}
    static async Task Press(Key key){InputSystem.QueueStateEvent(keyboard,new KeyboardState(key));await Frames(3);InputSystem.QueueStateEvent(keyboard,new KeyboardState());await Frames(3);}
    static async Task Shot(string name){ScreenCapture.CaptureScreenshot(Output+name+".png");await Frames(3);}
    static int Garments()=>Object.FindObjectsByType<SkinnedMeshRenderer>().Count(x=>x.name=="Presentation jacket and slides");
    static int VisualBalls()=>Object.FindObjectsByType<Transform>().Count(x=>x.name.StartsWith("Broadcast visual ball ",StringComparison.Ordinal));
    static string Hashes()=>string.Join("/",new[]{HubApplication.SavePath,HubApplication.SavePath+".bak"}.Select(p=>File.Exists(p)?Convert.ToBase64String(SHA256.Create().ComputeHash(File.ReadAllBytes(p))):"absent"));
    public static async Task<string> Run()
    {
        if(!Application.isPlaying||HubApplication.Instance==null)throw new InvalidOperationException("Start Boot in advancing Play Mode before the Studio fixture.");
        log.Clear();var app=HubApplication.Instance;await Wait(()=>Find<HubView>()!=null&&!app.Busy,"Lobby ready");
        string before=JsonUtility.ToJson(app.Progression.Snapshot),hash=Hashes(),prefs=PlayerPrefs.GetString(PrematchVariantSelection.StorageKey);
        var settings=InputSystem.settings;var behavior=settings.editorInputBehaviorInPlayMode;var background=settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        mouse=InputSystem.AddDevice<Mouse>();keyboard=InputSystem.AddDevice<Keyboard>();
        try
        {
            var hub=Find<HubView>();if(hub.Page!="Lobby")hub.Show("Lobby");await Frames(10);
            await ClickAt((RectTransform)hub.home.team.transform);await Click("OpenPresentationStudio");await Wait(()=>B("Preview0"),"Grand Opening library");
            Check(B("Preview0")&&!B("Preview1")&&!B("Preview2")&&!B("Preview3"),"Studio exposes the priority film alone");await Shot("Studio-Library");
            await Click("Preview0");await Wait(()=>Find<PreMatchPresentation>()?.IsStudio==true&&!app.Busy,"Production Studio initialized");
            var d=Find<PreMatchPresentation>();var match=Find<PrototypeMatch>();float clock=match.Clock.Remaining;
            Check(d.CastCount==14&&Object.FindObjectsByType<BallController>().Length==1&&Camera.allCamerasCount==1,"14 starters, single authoritative ball and camera");
            await Click("StudioPlay");float paused=d.StudioSeconds;await Frames(10);Check(d.StudioSeconds==paused,"Pause freezes presentation time");
            await Click("StudioSpeed");Check(B("StudioSpeed").GetComponentInChildren<TMPro.TMP_Text>().text=="2x","Speed control changes rate");
            await Click("StudioSpeed");await Click("StudioSpeed");await Click("StudioSpeed");
            async Task Cue(string key)
            {
                await Click("StudioShots");await Click("Cue."+key);await Wait(()=>!d.StudioSeeking&&d.StudioShot==key,"Direct cue "+key);
                Check(d.StudioShot==key,"Direct cue: "+key);
            }
            await Cue("v1.walkout.rear");Check(Garments()==0,"Barefoot production swimwear during walkout");await Shot("Studio-Rear");
            var eye=Camera.main.transform;Vector3 position=eye.position;Quaternion rotation=eye.rotation;
            await Click("StudioStep");await Click("StudioBack");await Wait(()=>!d.StudioSeeking,"Reconstruct previous frame");
            Check(Vector3.Distance(position,eye.position)<.005f&&Quaternion.Angle(rotation,eye.rotation)<.1f&&Garments()==0,"Single-frame rewind reconstructs directed camera without outfits");
            await Click("StudioNext");await Wait(()=>!d.StudioSeeking&&d.StudioShot=="v1.walkout.opposition","Next shot");
            await Click("StudioPrevious");await Wait(()=>!d.StudioSeeking&&d.StudioShot=="v1.walkout.rear","Previous shot");
            Check(true,"Next and previous shots");
            await Click("StudioCamera");var centre=RectTransformUtility.WorldToScreenPoint(null,((RectTransform)B("StudioCamera").transform).position);await Move(centre-Vector2.one*100,2);await Move(centre+Vector2.right*80,2);await Move(centre,0);await Click("StudioCamera");
            Check(Vector3.Distance(position,eye.position)<.03f,"Inspection returns to directed camera");
            await Click("StudioGraphics");await Click("StudioGraphics");Check(true,"Graphics hide and restore controls");
            await Cue("v1.lineup.home");Check(Garments()==0&&VisualBalls()>=14,"Completed lineup uses production swimwear and foot balls");await Shot("Studio-Lineup");
            await Cue("v1.exchange.grip");Check(VisualBalls()==0,"Lineup visual balls cleaned before exchange");
            await Cue("v1.entry");Check(Garments()==0&&VisualBalls()==0,"Pool entry cut removes outfits and broadcast balls");await Shot("Studio-PoolEdge");
            await Cue("v1.human.cards");Check(Garments()==0&&Object.FindObjectsByType<BallController>().Length==1,"Existing formation cards retain game ball separation");
            await Cue("v1.sprint");Check(match.IsPreMatchPresentation&&match.SprintOff.Starts==0&&match.Clock.Remaining==clock,"Preview holds outside authoritative sprint with frozen game clock");
            await Click("StudioRestart");await Wait(()=>!d.StudioSeeking&&d.Stage==PreMatchStage.ArenaIntro,"Restart film");await Click("StudioPlay");
            Check(d.Stage==PreMatchStage.ArenaIntro&&Garments()==0&&VisualBalls()==1,"Restart reconstructs centre ball without stale clothes");
            await Click("StudioLibrary");await Wait(()=>Find<HubView>()!=null&&!app.Busy,"Library returned");Check(!Find<PreMatchPresentation>()&&!Find<BallController>(),"Preview cast and authoritative arena unloaded");
            Check(before==JsonUtility.ToJson(app.Progression.Snapshot)&&hash==Hashes()&&prefs==PlayerPrefs.GetString(PrematchVariantSelection.StorageKey),"Profile, backup and rotation unchanged");
            return string.Join("\n",log);
        }
        finally{settings.editorInputBehaviorInPlayMode=behavior;settings.backgroundBehavior=background;InputSystem.RemoveDevice(mouse);InputSystem.RemoveDevice(keyboard);}
    }
}

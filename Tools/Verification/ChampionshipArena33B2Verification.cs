using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object=UnityEngine.Object;
public static class ChampionshipArena33B2Verification {
const string Output="Temp/33B2/Repeat/";
const string Temp="Temp/33B2/";
static T Find<T>() where T:Object=>Object.FindAnyObjectByType<T>();
static void Need(bool yes,string msg){if(!yes)throw new Exception(msg);}
static async Task Until(Func<bool> condition,string msg,double seconds=60){double end=EditorApplication.timeSinceStartup+seconds;while(!condition()){Need(EditorApplication.timeSinceStartup<end,msg);await Awaitable.NextFrameAsync();}}
static async Task Shot(string file){ScreenCapture.CaptureScreenshot(Output+file+".png");await Awaitable.NextFrameAsync();await Awaitable.NextFrameAsync();}
static async Task StartMatch(int variant){
PrematchVariantOverride.Force(variant);PrematchVariantOverride.SetSeed(4871);
await Until(()=>Find<HubView>()!=null&&!HubApplication.Instance.Busy,"lobby"); await Task.Delay(350);
Find<HubView>().home.play.onClick.Invoke();
await Until(()=>Object.FindObjectsByType<Button>().Any(b=>b.name=="Mode_quick"),"quick button");
await Task.Delay(350); Object.FindObjectsByType<Button>().Single(b=>b.name=="Mode_quick").onClick.Invoke();
await Until(()=>SceneManager.GetActiveScene().name=="OlympicMatchArena"&&Find<PreMatchPresentation>()?.Active==true,"production prematch");
}
static async Task<string> Observe(string label,int variant,bool full){
await StartMatch(variant);var intro=Find<PreMatchPresentation>(); var match=Find<PrototypeMatch>();
Need(intro.CastCount==14,"14 starter cast");
int transfers=0,greetings=0,entries=0,contacts=0;var stages=new HashSet<string>();var shots=new HashSet<string>();
bool first=true,second=true,third=true;int frame=0;
float next=0; var start=EditorApplication.timeSinceStartup;
while(intro.Active){
stages.Add(intro.Stage.ToString());shots.Add(intro.CurrentShot??"");
transfers=Math.Max(transfers,intro.PennantTransfers);greetings=Math.Max(greetings,intro.Greetings-intro.MovingGreetings);entries=Math.Max(entries,intro.PoolEntryContacts);contacts=Math.Max(contacts,intro.MovingGreetings);
if(intro.Stage==PreMatchStage.TeamWalkout){
if(first&&intro.StageElapsed>.35f){first=false;await Shot(label+"-V"+variant+"-WalkoutA");}
if(second&&intro.StageElapsed>1.35f){second=false;await Shot(label+"-V"+variant+"-WalkoutB");}
if(third&&intro.StageElapsed>2.30f){third=false;await Shot(label+"-V"+variant+"-WalkoutC");}
if((label=="After"||label=="Final")&&variant==0&&intro.StageElapsed>=next){next+=.10f;ScreenCapture.CaptureScreenshot(Temp+(label=="Final"?"final-walkout-":"walkout-")+(frame++).ToString("0000")+".png");}
if(!full && intro.StageElapsed>2.7f) intro.SkipAll();
}
Need(EditorApplication.timeSinceStartup-start<400,"prematch deadline");
await Awaitable.NextFrameAsync();
}
await Until(()=>match.IsPlaying&&!match.AwaitingOpeningPossession,"live after opening sprint",80);
Time.captureDeltaTime=0;
await Shot(label+"-V"+variant+"-Gameplay");
var readings=new List<double>();double now=EditorApplication.timeSinceStartup;
for(int i=0;i<90;i++){await Awaitable.NextFrameAsync();double t=EditorApplication.timeSinceStartup; if(i>=20)readings.Add((t-now)*1000);now=t;}
readings.Sort();
string result=$"{label} variant={variant} stages={string.Join(",",stages)} shots={string.Join("|",shots)} starter=14 pennants={transfers} captainGreeting={greetings} movingHighFives={contacts} entries={entries} live={match.IsPlaying} wallMedianMs={readings[readings.Count/2]:F2} resolution={Screen.width}x{Screen.height}";
if(variant==0){if(label=="Final")result+=await Inspect(match);result+=await Replay(label,match);}
return result;
}
static async Task<string> Inspect(PrototypeMatch match)
{
    var camera=Find<ArenaDeveloperCamera>();var lens=Camera.main;var view=camera.viewpoints[0];
    var originalPosition=view.position; var originalRotation=view.rotation;float fov=lens.fieldOfView;
    var reserves=Find<PoolsideReserveBenches>();Need(reserves.Count==16,"16 actual reserves");
    var referees=Object.FindObjectsByType<PoolsideReferee>();var previous=referees.Select(r=>r.transform.position).ToArray();
    float movement=0;
    for(int frame=0;frame<100;frame++){await Awaitable.NextFrameAsync();for(int i=0;i<referees.Length;i++)movement=Mathf.Max(movement,Vector3.Distance(previous[i],referees[i].transform.position));}
    async Task View(string name,Vector3 eye,Vector3 target,float angle){
        view.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));camera.SetView(0);lens.fieldOfView=angle;
        for(int i=0;i<4;i++)await Awaitable.NextFrameAsync();await Shot("Final-"+name);
    }
    try{
        await View("High-Aerial",new Vector3(32,27,-42),new Vector3(0,3,0),65);
        await View("Full-Spectator",new Vector3(29,12,39),new Vector3(0,3,-2),65);
        await View("Entrance-Front",new Vector3(-5,3.2f,-21),new Vector3(-5,3.6f,-32),60);
        await View("Poolside",new Vector3(-11.9f,1.9f,-17),new Vector3(20,3,13),62);
        await View("Packed-Stands",new Vector3(9.8f,1.8f,7),new Vector3(-24,4,8),56);
        await View("Elevated-Perimeter",new Vector3(13,9,-11),new Vector3(-13,1,1),52);
        await View("Spectator-Eye",new Vector3(26,5.5f,-14),new Vector3(-24,3,8),62);
    }
    finally{view.SetPositionAndRotation(originalPosition,originalRotation);lens.fieldOfView=fov;camera.SetView(-1);}
    return $" live inspections=7 reserves={reserves.Count} officialTravel={movement:F2}m";
}
static async Task<string> VerifySkip()
{
    await StartMatch(0);
    var intro=Find<PreMatchPresentation>();var match=Find<PrototypeMatch>();
    var old=InputSystem.settings.backgroundBehavior;
    var oldInput=InputSystem.settings.editorInputBehaviorInPlayMode;
    var keyboard=InputSystem.AddDevice<Keyboard>();
    try
    {
        InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
        InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        for(int i=0;i<12;i++)await Awaitable.NextFrameAsync();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Backspace));
        for(int i=0;i<5;i++)await Awaitable.NextFrameAsync();
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        await Until(()=>!intro.Active,"keyboard skip",15);
    }
    finally
    {
        InputSystem.RemoveDevice(keyboard);
        InputSystem.settings.backgroundBehavior=old;
        InputSystem.settings.editorInputBehaviorInPlayMode=oldInput;
    }
    await Until(()=>match.IsPlaying&&!match.AwaitingOpeningPossession,"skip reaches live",35);
    Need(Find<PoolsideReserveBenches>().Count==16,"skip reserve benches");
    return "Backspace cinematic skip reached live match and 16 reserve benches.";
}
static async Task<string> Replay(string label,PrototypeMatch match){
var replay=Find<GoalReplayDirector>();var ball=Find<BallController>();var roster=Find<PrototypeRoster>();
var prefs=Find<GamePreferences>();var values=(GamePreferences.Values)typeof(GamePreferences).GetField("values",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(prefs);
values.automaticGoalReplays=true;
foreach(var brain in Object.FindObjectsByType<PrototypeSwimmerAI>().Cast<Behaviour>().Concat(Object.FindObjectsByType<PrototypeGoalkeeper>()))brain.enabled=false;
foreach(var athlete in roster.Members)athlete.Motor.ResetPose(new Vector3(athlete.Team==PrototypeTeam.Blue?-8:8,0,-10+athlete.CapNumber*2),Quaternion.identity);
var shooter=roster.FieldPlayers.First(p=>p.Team==PrototypeTeam.Blue);
var goal=shooter.GetComponent<PrototypeSwimmerAI>().TacticalTeam.AttackingGoal;
var origin=goal.transform.position-goal.transform.forward*5+goal.transform.right*.55f;
shooter.Motor.ResetPose(origin,Quaternion.LookRotation(goal.transform.forward));ball.ResetForRestart(origin);Need(shooter.Interaction.TryCollect(),"physical goal pickup");
await Task.Delay(520);Need(shooter.Interaction.TryShoot(22,ShotType.Normal),"physical goal shot");
await Until(()=>replay.Phase==GoalPresentationPhase.Celebration,"goal confirmation",20);
await Until(()=>replay.Phase==GoalPresentationPhase.Broadcast,"broadcast replay",20);await Task.Delay(650);await Shot(label+"-Replay-Broadcast");
await Until(()=>replay.Phase==GoalPresentationPhase.BehindGoal,"goal line replay",20);await Task.Delay(650);await Shot(label+"-Replay-BehindGoal");
replay.SkipAll();return " physical replay both cameras, score="+match.BlueScore;
}
public static Task<string> Verify()=>Run("Final",new[]{0,1,2,3},true);
public static async Task<string> Run(string label,int[] variants,bool full){
await Until(()=>HubApplication.Instance!=null&&Find<HubView>()!=null,"Boot ready");
var app=HubApplication.Instance;var original=app.Progression;var old=PrematchVariantOverride.RequestedVariant;int seed=PrematchVariantOverride.RequestedSeed;
Directory.CreateDirectory(Output);
var lines=new List<string>();
app.UseVerificationProfile(new HubProgression(original.Catalog,new MemoryProfile(), divisions:original.Divisions));
try{
foreach(int id in variants){Time.captureDeltaTime=.075f;lines.Add(await Observe(label,id,full));File.WriteAllLines(Output+label+"-runtime.txt",lines);app.ReturnToLobby(true);await Until(()=>!app.Busy&&Find<HubView>()!=null,"returned to lobby");}
if(label=="Final"){lines.Add(await VerifySkip());app.ReturnToLobby(true);await Until(()=>!app.Busy&&Find<HubView>()!=null,"skip exit");File.WriteAllLines(Output+label+"-runtime.txt",lines);}
return string.Join("\n",lines);
}finally{Time.captureDeltaTime=0;PrematchVariantOverride.Force(old);PrematchVariantOverride.SetSeed(seed);if(SceneManager.GetActiveScene().name=="OlympicMatchArena")app.ReturnToLobby(true);app.UseVerificationProfile(original);await Until(()=>!app.Busy,"match closed");if(Find<HubView>()?.Service!=original)app.OpenLobby();await Until(()=>Find<HubView>()?.Service==original,"original lobby restored");}
}
sealed class MemoryProfile:IProfileRepository{string content;public LocalProfile Load()=>content==null?null:LocalProfileCodec.FromJson(content);public void Save(LocalProfile profile)=>content=JsonUtility.ToJson(profile);}
}



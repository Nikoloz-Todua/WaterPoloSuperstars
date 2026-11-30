using System;
using System.IO;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using ToduStudios.WaterPolo.Hub;
using UnityEditor;
using System.Linq;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using Object=UnityEngine.Object;

public static class Milestone30K4AVerification
{
 static T Find<T>() where T:Object => Object.FindAnyObjectByType<T>();
 static void Shot(string name) => ScreenCapture.CaptureScreenshot(Path.GetFullPath("docs/Evidence/Milestone30K4A/"+name+".png"));
 static async Task Wait(float seconds)
 {
  float until=Time.realtimeSinceStartup+seconds;
  while(Application.isPlaying && Time.realtimeSinceStartup<until) await Awaitable.NextFrameAsync();
 }
 public static async Task<object> Both()
 {
  var b=Find<PoolsideReserveBenches>();
  var camera=Find<ArenaDeveloperCamera>();
  var human=Find<PlayerSelection>().HumanTeam;
  int shot=camera.ViewIndex;
  if(shot<0) throw new InvalidOperationException("Bench fixture did not set a view");
  Shot("Bench-Human");
  await Wait(.45f);
  camera.SetView(shot+1);
  await Wait(.42f);
  Shot("Bench-Opponent");
  var skinned=b.GetComponentsInChildren<SkinnedMeshRenderer>();
  var animators=b.GetComponentsInChildren<Animator>();
  var first=animators[0];
  var numbers=new MaterialPropertyBlock();
  var members=b.Members.ToArray();
  var facilities=Object.FindObjectsByType<VenueTeamFacility>();
  for(int i=0;i<members.Length;i++)
  {
   var chairActor=b.transform.GetChild(i);
   var row=facilities.Single(f=>f.Serves(members[i].Team));
   if(!row.seats.Any(s=>s.name.StartsWith("Reserve Seat ",StringComparison.Ordinal) && s.position==chairActor.position))
    throw new InvalidOperationException("Wrong bench seat for "+members[i].MatchAthleteId);
   var surface=chairActor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="CapNumber");
   surface.GetPropertyBlock(numbers);
   var atlas=numbers.GetVector("_BaseMap_ST");
   int printed=Mathf.RoundToInt(atlas.z*8)+(7-Mathf.RoundToInt(atlas.w*8))*8;
   if(printed!=members[i].CapNumber) throw new InvalidOperationException("Wrong printed cap for "+members[i].MatchAthleteId);
  }
  if(members.Select(x=>x.MatchAthleteId).Distinct().Count()!=16 ||
     members.GroupBy(x=>x.Team).Any(g=>g.Count()!=8 || g.Count(x=>x.Goalkeeper)!=1 || g.Select(x=>x.CapNumber).Distinct().Count()!=8))
   throw new InvalidOperationException("Wrong default bench membership");
  return new {
    b.Count, active=Find<PrototypeRoster>().Members.GroupBy(x=>x.Team).Select(x=>new {team=x.Key.ToString(), count=x.Count()}).ToArray(),
    members=b.Members.Select(x=>new {x.MatchAthleteId, x.CapNumber, x.Name, x.Goalkeeper, x.IsTemporary}).ToArray(), printedAndSeated=true,
    renderers=skinned.Length, triangles=skinned.Sum(x=>Enumerable.Range(0,x.sharedMesh.subMeshCount).Sum(i=>(int)x.sharedMesh.GetIndexCount(i)/3)),
    animators=animators.Length,
    colliders=b.GetComponentsInChildren<Collider>().Length,
    motors=b.GetComponentsInChildren<SwimmerMotor>().Length,
    interactions=b.GetComponentsInChildren<SwimmerBallInteraction>().Length,
    usingMaterials=skinned.SelectMany(r=>r.sharedMaterials).Distinct().Count(),
    meshes=skinned.Select(r=>r.sharedMesh).Distinct().Count(),
    firstFoot=first.GetBoneTransform(HumanBodyBones.LeftFoot).position.ToString("F3"),
    firstHip=first.GetBoneTransform(HumanBodyBones.Hips).position.ToString("F3"),
    firstHead=first.GetBoneTransform(HumanBodyBones.Head).position.ToString("F3"),
    firstChair=first.transform.parent.parent.position.ToString("F3")
  };
 }
 public static async Task<object> Transition()
 {
  var b=Find<PoolsideReserveBenches>();
  var human=Find<PlayerSelection>().HumanTeam;
  var actor=b.transform.GetChild(human==PrototypeTeam.Blue ? 0:8).GetComponentInChildren<Animator>();
  var hips=actor.GetBoneTransform(HumanBodyBones.Hips);
  b.PreviewFirst(human);
  var t=new[]{.31f,.82f,1.42f,2.1f,3.47f,4.47f};
  var positions=new string[t.Length];
  float start=Time.realtimeSinceStartup;
  for(int i=0;i<t.Length;i++)
  {
    await Wait(Mathf.Max(0,start+t[i]-Time.realtimeSinceStartup));
    positions[i]=hips.position.ToString("F3");
    Shot("Transition-"+i);
  }
  return positions;
 }

 public static async Task<object> SmallerAndRestart()
 {
  var benches=Find<PoolsideReserveBenches>();
  var match=Find<PrototypeMatch>();
  var settings=new SerializedObject(benches);
  settings.FindProperty("blue.field").intValue=3;
  settings.FindProperty("white.field").intValue=2;
  settings.FindProperty("white.goalkeepers").intValue=0;
  settings.ApplyModifiedPropertiesWithoutUndo();
  var id=match.MatchReplayId;
  match.RestartMatch();
  await Until(()=>benches.Count==6,"smaller bench population");
  var roster=Find<PrototypeRoster>();
  var actors=benches.Members.ToArray();
  if (actors.Select(x=>x.MatchAthleteId).Distinct().Count()!=6 ||
      actors.GroupBy(x=>x.Team).Any(g=>g.Select(x=>x.CapNumber).Distinct().Count()!=g.Count()) ||
      actors.Count(x=>x.Goalkeeper)!=1 || roster.Members.Count!=14 ||
      match.MatchReplayId==id || Object.FindObjectsByType<BallController>().Length!=1 ||
      Object.FindObjectsByType<PoolsideCoaches>().Length!=1)
   throw new InvalidOperationException("Restart, seat occupancy or gameplay isolation failed.");
  return new { benches.Count, blue=actors.Count(a=>a.Team==PrototypeTeam.Blue), white=actors.Count(a=>a.Team==PrototypeTeam.White),
    unique=actors.Select(x=>x.MatchAthleteId).Distinct().Count(), active=roster.Members.Count, match.SprintOff.Starts };
 }

 sealed class MemoryProfile : IProfileRepository
 {
  LocalProfile state;
  public LocalProfile Load()=>state;
  public void Save(LocalProfile profile)=>state=profile;
 }

 static async Task Until(Func<bool> ready,string step,float timeout=20f)
 {
  float end=Time.realtimeSinceStartup+timeout;
  while(!ready())
  {
   if(!Application.isPlaying || Time.realtimeSinceStartup>end) throw new InvalidOperationException(step);
   await Awaitable.NextFrameAsync();
  }
 }

 public static async Task<object> OfficialBenchAndExit()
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
   await Until(()=>Find<PoolsideReserveBenches>()?.Count==16 && Find<PreMatchPresentation>()?.Active==true,"Official reserve roster");
   var benches=Find<PoolsideReserveBenches>();
   var match=Find<PrototypeMatch>();
   var reserves=benches.Members.ToArray();
   bool pauseFrozen;
   match.SetPaused(true);
   float frozen=match.PresentationTime;
   await Wait(.25f);
   pauseFrozen=match.PresentationTime==frozen;
   match.SetPaused(false);
   var menu=Find<MatchMenuController>();
   menu.OpenPause();
   menu.AskExit();
   menu.Confirm();
   await Until(()=>Find<HubView>()!=null && !app.Busy,"Official Exit to lobby");
   var after=sandbox.Snapshot;
   if(!pauseFrozen || Find<PoolsideReserveBenches>()!=null || Find<PoolsideCoaches>()!=null ||
      after.activeMatch!=null || after.played!=before.played || after.coins!=before.coins || after.gems!=before.gems ||
      reserves.Count(x=>x.IsOwned)!=2)
    throw new InvalidOperationException("Owned reserve binding, pause or official Exit failed.");
   return new { pauseFrozen, before=before.collection.Count, after=after.collection.Count,
     owned=reserves.Where(a=>a.IsOwned).Select(a=>new {a.MatchAthleteId,a.Goalkeeper,a.CapNumber,a.Overall}).ToArray(),
     guests=reserves.Count(a=>a.IsTemporary), cleaned=Find<PoolsideReserveBenches>()==null, abandoned=after.activeMatch==null };
  }
  finally { app.UseVerificationProfile(original); }
 }

 const BindingFlags Lookup=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
 const string Lab="Tools/Water Polo/Test Lab/";
 public static bool LaunchFull()=>EditorApplication.ExecuteMenuItem(Lab+"Team Huddles and Formation/Complete Professional Prematch");
 public static bool LaunchHumanGoal()=>EditorApplication.ExecuteMenuItem(Lab+"Reserve Athletes and Benches/Human Team Goal Reaction");
 public static bool LaunchOpponentGoal()=>EditorApplication.ExecuteMenuItem(Lab+"Reserve Athletes and Benches/Opponent Team Goal Reaction");

 public static async Task<object> NormalOpeningPractice()
 {
  var intro=Find<PreMatchPresentation>();
  var match=Find<PrototypeMatch>();
  var benches=Find<PoolsideReserveBenches>();
  await Until(()=>intro.Stage==PreMatchStage.Warmup,"Natural warm-up",95f);
  float clock=match.Clock.Remaining;
  var routine=intro.GetType().GetField("warmup",Lookup).GetValue(intro);
  var counter=routine.GetType().GetProperty("Goals",Lookup);
  int practiceGoals=0;
  while(intro.Stage==PreMatchStage.Warmup)
  {
   practiceGoals=Mathf.Max(practiceGoals,(int)counter.GetValue(routine));
   if(benches.ObservedGoals!=0 || match.BlueScore!=0 || match.WhiteScore!=0 || match.Clock.Remaining!=clock)
    throw new InvalidOperationException("Practice leaked into official goal or clock authority.");
   await Awaitable.NextFrameAsync();
  }
  await Until(()=>match.IsPlaying && !match.AwaitingOpeningPossession,"Normal Q1 opening",35f);
  var roster=Find<PrototypeRoster>();
  var ball=Find<BallController>();
  bool cleared=GameObject.Find("Starting-seven world cards")==null && !match.GameplayView.CinematicOverride;
  if(practiceGoals<=0 || benches.Count!=16 || roster.Members.Count!=14 || !cleared || match.SprintOff.Starts!=1)
   throw new InvalidOperationException("Practice goal or normal Q1 startup verification failed.");
  return new {practiceGoals,officialGoals=benches.ObservedGoals,benches.Count,active=roster.Members.Count,
   balls=Object.FindObjectsByType<BallController>().Length,match.SprintOff.Starts,cleared,
   selected=Find<PlayerSelection>().ActivePlayer.PlayerId, openingOwner=ball.Owner!=null};
 }

 public static async Task<object> OfficialFormation()
 {
  await Until(()=>Find<HubView>()!=null && HubApplication.Instance?.Progression!=null,"Boot to lobby");
  var app=HubApplication.Instance;
  var original=app.Progression;
  var sandbox=new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions);
  app.UseVerificationProfile(sandbox);
  try
  {
   app.LaunchDivision("division_1");
   await Until(()=>Find<PreMatchPresentation>()?.Active==true,"Official introduction");
   var intro=Find<PreMatchPresentation>();
   var enter=intro.GetType().GetMethod("Enter",Lookup);
   enter.Invoke(intro,new object[]{PreMatchStage.HumanFormation});
   await Until(()=>intro.StageElapsed>1.03f,"Settle the upright cards");
   var match=Find<PrototypeMatch>();
   var lens=match.GameplayView.GetComponent<Camera>();
   var human=Find<PlayerSelection>().HumanTeam;
   var official=FormationInfo(intro,lens,human,true);

   var layouts=new List<object>();
   const BindingFlags flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
   var assembly=typeof(UnityEditor.Editor).Assembly;
   var game=assembly.GetType("UnityEditor.GameView");
   var window=EditorWindow.GetWindow(game);
   window.Focus();
   var selection=game.GetProperty("selectedSizeIndex",flags);
   int originalSize=(int)selection.GetValue(window);
   var sizes=assembly.GetType("UnityEditor.GameViewSizes");
   var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance",flags).GetValue(null);
   var group=sizes.GetMethod("GetGroup",flags).Invoke(singleton,new[]{game.GetProperty("currentSizeGroupType",flags).GetValue(window)});
   var groupType=group.GetType();
   int added=-1;
   try
   {
    foreach(var size in new[]{(1280,960),(1560,720)})
    {
     var entry=Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),new object[]{
      Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),size.Item1,size.Item2,"Temporary 30K.4A"});
     groupType.GetMethod("AddCustomSize").Invoke(group,new[]{entry});
     added=(int)groupType.GetMethod("GetTotalCount").Invoke(group,null)-1;
     selection.SetValue(window,added);
     window.Repaint();
     enter.Invoke(intro,new object[]{PreMatchStage.HumanFormation});
     await Until(()=>Screen.width==size.Item1 && Screen.height==size.Item2 && intro.StageElapsed>1.02f,"Landscape framing",4f);
     Canvas.ForceUpdateCanvases();
     layouts.Add(FormationInfo(intro,lens,human,true));
     Shot($"Formation-Catalog-{size.Item1}x{size.Item2}");
     await Awaitable.NextFrameAsync();
     await Awaitable.NextFrameAsync();
     selection.SetValue(window,originalSize);
     groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[]{added});
     added=-1;
    }
   }
   finally
   {
    selection.SetValue(window,originalSize);
    if(added>=0) groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[]{added});
   }

   var opponent=human==PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue;
   enter.Invoke(intro,new object[]{PreMatchStage.OpponentFormation});
   await Until(()=>intro.StageElapsed>1f,"Opposing upright cards");
   var away=FormationInfo(intro,lens,opponent,false);
   Shot("Formation-Opponent");
   await Awaitable.NextFrameAsync();
   await Awaitable.NextFrameAsync();

   match.SetPaused(true);
   var frozen=intro.StageElapsed;
   await Wait(.18f);
   if(GameObject.Find("Starting-seven world cards")!=null || intro.StageElapsed!=frozen)
    throw new InvalidOperationException("Formation pause visibility or time");
   match.SetPaused(false);

   var skip=GameObject.Find("SkipIntro").GetComponent<RectTransform>();
   var canvas=skip.GetComponentInParent<Canvas>();
   var center=RectTransformUtility.WorldToScreenPoint(canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,
    skip.TransformPoint(skip.rect.center));
   var mouse=InputSystem.AddDevice<Mouse>();
   try
   {
    InputSystem.QueueStateEvent(mouse,new MouseState{position=center});
    await Wait(.055f);
    InputSystem.QueueStateEvent(mouse,new MouseState{position=center,buttons=1});
    await Wait(.055f);
    InputSystem.QueueStateEvent(mouse,new MouseState{position=center});
    await Until(()=>!intro.Active,"Game View Skip Intro pointer",3f);
   }
   finally { InputSystem.RemoveDevice(mouse); }
   await Until(()=>match.IsPlaying && !match.AwaitingOpeningPossession,"Q1 after formation skip",12f);
   var menu=Find<MatchMenuController>();
   var pass=await CheckActivePass(match);
   menu.OpenPause();
   menu.AskExit();
   menu.Confirm();
   await Until(()=>Find<HubView>()!=null && !app.Busy,"Official formation Exit");
   return new {official,layouts,away,pointer=true,sprint=1,pass,clean=GameObject.Find("Starting-seven world cards")==null};
  }
  finally { app.UseVerificationProfile(original); }
 }

 static object FormationInfo(PreMatchPresentation intro,Camera camera,PrototypeTeam team,bool catalog)
 {
  var formation=intro.GetType().GetField("formation",Lookup).GetValue(intro);
  var cards=((Array)formation.GetType().GetField("cards",Lookup).GetValue(formation)).Cast<object>().ToArray();
  var bounds=new List<Rect>();
  var ids=new HashSet<string>();
  var names=new List<string>();
  int rated=0, portraits=0;
  foreach(var card in cards)
  {
   var type=card.GetType();
   var player=(SwimmerIdentity)type.GetField("Identity",Lookup).GetValue(card);
   var rect=(RectTransform)type.GetField("Rect",Lookup).GetValue(card);
   if(player.Team!=team || !ids.Add(player.PlayerId) || rect.GetComponent<Canvas>().renderMode!=RenderMode.WorldSpace ||
      Vector3.Dot(rect.up,Vector3.up)<.999f)
    throw new InvalidOperationException("Formation identity or orientation");
   var graphics=rect.GetComponentsInChildren<UnityEngine.UI.Graphic>().Where(g=>g.enabled).ToArray();
   if(graphics.Any(g=>g.canvasRenderer==null)) throw new InvalidOperationException("Missing world CanvasRenderer");
   var corners=new Vector3[4];
   rect.GetWorldCorners(corners);
   var projected=corners.Select(camera.WorldToScreenPoint).ToArray();
   bounds.Add(Rect.MinMaxRect(projected.Min(p=>p.x),projected.Min(p=>p.y),projected.Max(p=>p.x),projected.Max(p=>p.y)));
   names.Add(((TMP_Text)type.GetField("Name",Lookup).GetValue(card)).text);
   if(!string.IsNullOrEmpty(((TMP_Text)type.GetField("Rating",Lookup).GetValue(card)).text)) rated++;
   if(((UnityEngine.UI.Image)type.GetField("Portrait",Lookup).GetValue(card)).enabled) portraits++;
  }
  int overlaps=0;
  for(int a=0;a<bounds.Count;a++) for(int b=a+1;b<bounds.Count;b++)
   if(bounds[a].Overlaps(bounds[b])) overlaps++;
  if(ids.Count!=7 || camera.orthographic || overlaps!=0 ||
     bounds.Any(r=>!Screen.safeArea.Contains(r.min)||!Screen.safeArea.Contains(r.max)) || catalog && rated!=7)
   throw new InvalidOperationException($"Wrong layout: {ids.Count} cards, {overlaps} overlaps at {Screen.width}×{Screen.height}, {rated} rated");
  return new {team=team.ToString(),size=$"{Screen.width}×{Screen.height}",cards=ids.Count,rated,portraits,names,overlaps,
   nearestRatio=bounds.Max(b=>b.height)/bounds.Min(b=>b.height),pitch=camera.transform.rotation.eulerAngles.x};
 }

 static async Task<bool> CheckActivePass(PrototypeMatch match)
 {
  var roster=Find<PrototypeRoster>();
  var selection=Find<PlayerSelection>();
  var reserves=Find<PoolsideReserveBenches>();
  var ball=Find<BallController>();
  if(roster.Members.Count!=14 || reserves.Count!=16 || match.SprintOff.Starts!=1 || match.GameplayView.CinematicOverride)
   throw new InvalidOperationException("Q1 authority after pointer skip");
  foreach(var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled=false;
  int index=0;
  foreach(var player in roster.FieldPlayers)
   player.Motor.ResetPose(new Vector3(player.Team==PrototypeTeam.Blue?-8f:8f,0f,-10f+4f*(index++%6)),Quaternion.identity);
  var teammates=roster.FieldPlayers.Where(p=>p.Team==selection.HumanTeam).ToArray();
  var passer=teammates[0];
  var receiver=teammates[1];
  var direction=Vector3.forward;
  passer.Motor.ResetPose(Vector3.zero,Quaternion.LookRotation(direction));
  receiver.Motor.ResetPose(direction*5f,Quaternion.LookRotation(direction));
  ball.ResetForRestart(passer.Motor.Position);
  var passing=passer.GetComponent<SwimmerPassing>();
  var reserve=reserves.GetComponentInChildren<Animator>().GetComponentInParent<SwimmerIdentity>();
  if(!passer.Interaction.TryCollect() || !selection.Select(passer) || selection.Select(reserve) || passing.TryPassTo(reserve))
   throw new InvalidOperationException("Active pickup, selection or reserve isolation");
  await Wait(.4f);
  if(!passing.TryPassTo(receiver))
   throw new InvalidOperationException("Active pass request");
  await Until(()=>ball.ReleaseKind==BallReleaseKind.Pass,"Active physical pass release",2f);
  return true;
 }
 public static async Task<object> HumanGoal()=>await Reaction(false);
 public static async Task<object> OpponentGoal()=>await Reaction(true);
 static async Task<object> Reaction(bool opponent)
 {
  await Until(()=>Find<PoolsideReserveBenches>()?.Count==16,"populated production benches");
  var benches=Find<PoolsideReserveBenches>();
  var match=Find<PrototypeMatch>();
  var presenter=match.GoalPresentation;
  var human=Find<PlayerSelection>().HumanTeam;
  var other=human==PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue;
  await Until(()=>presenter.ShowingBenchCutaway,"goal-triggered cutaway");
  var expected=opponent?other:human;
  if (presenter.CurrentGoal.Team!=expected || benches.ObservedGoals!=1 ||
      (match.BlueScore+match.WhiteScore)!=1) throw new InvalidOperationException("Wrong scoring event");
  match.SetPaused(true);
  float pausedAt=match.PresentationTime;
  await Wait(.16f);
  bool froze=match.PresentationTime==pausedAt;
  match.SetPaused(false);
  if(!froze) throw new InvalidOperationException("Goal reaction pause clock");
  int goalId=presenter.CurrentGoal.Id;
  var prefix=opponent?"AI-Goal":"Human-Goal";
  await Wait(.48f);
  Shot(prefix+"-Cutaway");
  await Wait(.12f);
  presenter.Advance();
  await Until(()=>presenter.Phase==GoalPresentationPhase.Broadcast,"replay following bench cutaway",4f);
  await Wait(.14f);
  bool replayOnce=benches.ObservedGoals==1;
  var keyboard=InputSystem.AddDevice<Keyboard>();
  try
  {
   InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Backspace));
   await Wait(.08f);
   InputSystem.QueueStateEvent(keyboard,new KeyboardState());
   await Until(()=>!presenter.Active,"Input System replay skip",3f);
  }
  finally { InputSystem.RemoveDevice(keyboard); }
  await Until(()=>!presenter.Active && !match.GameplayView.CinematicOverride,"broadcast restoration");
  var view=Find<ArenaDeveloperCamera>();
  var side=other;
  if (!benches.TryFrame(side,false,out var eye,out var target,out var fov)) throw new InvalidOperationException("Bench framing");
  var marker=new GameObject("Verification bench framing").transform;
  marker.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
  int index=view.viewpoints.Length;
  view.viewpoints=view.viewpoints.Append(marker).ToArray();
  view.SetView(index);
  match.GameplayView.GetComponent<Camera>().fieldOfView=fov;
  await Wait(.22f);
  Shot(prefix+(opponent?"-Opposing-Scorers":"-Opposing-Conceding"));
  await Wait(2.6f);
  Shot(prefix+"-Recovery");
  await Wait(.10f);
  view.SetView(-1);
  return new {team=expected.ToString(),goalId,match.BlueScore,match.WhiteScore,replayOnce,froze,
    benches.ObservedGoals,restored=!match.GameplayView.CinematicOverride,phase=match.Phase.ToString(),
    active=Find<PrototypeRoster>().Members.Count,balls=Object.FindObjectsByType<BallController>().Length};
 }
}

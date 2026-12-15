using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CanonicalPrematchVerification
{
    const string Evidence = "docs/Evidence/Milestone33A7C1/";
    const string Frames = "Temp/CanonicalPrematchVerification/";

    public static Task<string> Full() => Run(new[] { PreMatchStage.Complete });
    public static async Task<string> WalkTrace()
    {
        var app=HubApplication.Instance;
        var original=app.Progression;
        var hashes=Hashes();
        app.UseVerificationProfile(new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions));
        try
        {
            Find<HubView>().home.play.onClick.Invoke();
            await Until(() => FindButton("Mode_quick") != null,"Quick Match");
            FindButton("Mode_quick").onClick.Invoke();
            await Until(() => Find<PreMatchPresentation>()?.Stage==PreMatchStage.TeamWalkout,"Walkout",25);
            var intro=Find<PreMatchPresentation>();
            var match=Find<PrototypeMatch>();
            var trace=new DeckTrace();
            var previous=new DeckTrace();
            var revised=new DeckTrace();
            var comparison=new GameObject("Isolated deck contact comparison");
            var cast=DeckTrace.Field(intro,"cast");
            var teams=(Array)DeckTrace.Field(cast,"teams");
            var examples=new List<(object Source,object Previous,object Revised,MethodInfo Pose)>();
            foreach(var team in teams)
            {
                var source=((Array)team).GetValue(0);
                var identity=(SwimmerIdentity)DeckTrace.Field(source,"Identity");
                var entry=(Vector3)DeckTrace.Field(source,"Entry");
                var mark=new GameObject("Comparison mark").transform;
                mark.SetParent(comparison.transform);
                mark.position=entry+Vector3.up*4f;
                var type=source.GetType();
                object[] args={identity,comparison.transform,mark,mark.position,false,null,true,0,null};
                var a=Activator.CreateInstance(type,args);
                var b=Activator.CreateInstance(type,args);
                previous.Add(a);
                revised.Add(b);
                examples.Add((source,a,b,type.GetMethod("Pose")));
            }
            try
            {
                while(intro.Stage==PreMatchStage.TeamWalkout)
                {
                    trace.Sample(intro,match.PresentationTime);
                    foreach (var sample in examples)
                    {
                        var point=(Vector3)DeckTrace.Field(sample.Source,"previousFeet")+Vector3.up*4f;
                        var direction=((Transform)DeckTrace.Field(sample.Source,"Root")).forward;
                        var time=(float)DeckTrace.Field(sample.Source,"previousTime");
                        object[] pose={point,direction,time,1f,0f,true,false};
                        sample.Pose.Invoke(sample.Previous,pose);
                        pose[6]=true;
                        sample.Pose.Invoke(sample.Revised,pose);
                    }
                    previous.SampleCurrent(match.PresentationTime);
                    revised.SampleCurrent(match.PresentationTime);
                    await Awaitable.NextFrameAsync();
                }
            }
            finally
            {
                foreach(var sample in examples)
                {
                    var dispose=sample.Source.GetType().GetMethod("Dispose");
                    dispose.Invoke(sample.Previous,null);
                    dispose.Invoke(sample.Revised,null);
                }
                Object.Destroy(comparison);
            }
            string result=trace.Report()+"\nControlled comparison on the same two lead starter routes and rigs."+
                "\nPrevious contact mode: "+previous.Report()+"\nRevised contact mode: "+revised.Report();
            File.WriteAllText(Evidence+"Walk-contact.txt",result);
            Require(trace.HasSamples,"The walkout produced advancing support data");
            return result;
        }
        finally
        {
            if (SceneManager.GetActiveScene().name=="OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            await Until(() => !app.Busy,"Isolated match closed",20);
            if (Find<HubView>()?.Service!=original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service==original,"Original lobby restored",20);
            Require(Hashes()==hashes,"Profile and backup hash equality");
        }
    }

    public static Task<string> Skips() => Run(new[] { PreMatchStage.ArenaIntro, PreMatchStage.TeamWalkout,
        PreMatchStage.FormalLineup, PreMatchStage.CaptainExchange, PreMatchStage.PoolEntry, PreMatchStage.Warmup });

    static async Task<string> Run(PreMatchStage[] skipAt)
    {
        await Until(() => HubApplication.Instance != null && Find<HubView>() != null, "Boot lobby ready", 20);
        var app = HubApplication.Instance;
        var original = app.Progression;
        var hashes = Hashes();
        var log = new List<string>();
        Directory.CreateDirectory(Evidence);
        Directory.CreateDirectory(Frames);
        app.UseVerificationProfile(new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions));
        try
        {
            foreach (var skip in skipAt)
            {
                await Until(() => Find<HubView>() != null, "Lobby");
                Find<HubView>().home.play.onClick.Invoke();
                await Until(() => FindButton("Mode_quick") != null, "Quick Match button");
                FindButton("Mode_quick").onClick.Invoke();
                await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "Production arena", 25);
                await Until(() => Find<PreMatchPresentation>()?.Active == true, "Prematch begins");
                var intro = Find<PreMatchPresentation>();
                var seats = Find<PoolsideReserveBenches>();
                var match = Find<PrototypeMatch>();
                var roster = Find<PrototypeRoster>();
                float start = match.PresentationTime - intro.StageElapsed;
                Require(intro.CastCount == 14 && roster.Members.Count == 14, "Fourteen starter presentation slots");
                Require(seats.Count == 0, "Empty overview seats");
                if (skip == PreMatchStage.Complete) await Observe(intro, seats, match, log);
                else
                {
                    await Until(() => intro.Stage == skip, skip.ToString(), 65);
                    if (skip == PreMatchStage.ArenaIntro) await SkipWithKeyboard(intro);
                    else intro.SkipAll();
                }
                Require(!intro.Active, "Prematch released");
                await Until(() => seats.Count == 16, "Both reserve benches filled after handoff");
                RequireSeats(seats);
                Require(FindNamed("Prematch practice balls") == null, "Practice balls cleared");
                Require(Object.FindObjectsByType<BallController>().Length == 1, "One official ball");
                await Until(() => match.IsPeriodSprint, "Opening sprint starts", 12);
                log.Add($"{skip}: presentation elapsed {match.PresentationTime-start:F2}s through opening staging; " +
                    $"seats={seats.Count}; cameras={Camera.allCamerasCount}; scale={Time.timeScale:F3}.");
                if (skip == PreMatchStage.Complete)
                {
                    float next=0f;
                    float end=Time.unscaledTime+19f;
                    float minimumScale=Time.timeScale;
                    int frame=Directory.GetFiles(Frames,"*.png").Length;
                    do
                    {
                        minimumScale=Mathf.Min(minimumScale,Time.timeScale);
                        if(Time.unscaledTime>=next)
                        {
                            next=Time.unscaledTime+.1f;
                            ScreenCapture.CaptureScreenshot(Frames+$"{frame++:0000}.png");
                        }
                        await Awaitable.NextFrameAsync();
                    } while ((!match.IsPlaying || match.AwaitingOpeningPossession || Time.timeScale<.99f) && Time.unscaledTime<end);
                    Require(match.IsPlaying && !match.AwaitingOpeningPossession && Time.timeScale>=.99f,
                        "Opening race reaches live possession and restores ordinary time");
                    log.Add($"Natural start reached live play. Minimum scale {minimumScale:F3}, restored scale {Time.timeScale:F3}.");
                }
                app.ReturnToLobby(true);
                await Until(() => !app.Busy && Find<HubView>() != null, "Exit to lobby", 20);
            }
            return string.Join(Environment.NewLine, log);
        }
        finally
        {
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            await Until(() => !app.Busy, "Isolated match closed", 20);
            if (Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original, "Original lobby restored", 20);
            Require(Hashes() == hashes, "Profile and backup hash equality");
            log.Add("Profile and backup hashes matched.");
            File.WriteAllLines(Evidence + (skipAt.Length == 1 ? "Canonical-telemetry.txt" : "Skip-telemetry.txt"),log);
        }
    }

    static async Task Observe(PreMatchPresentation intro,PoolsideReserveBenches seats,PrototypeMatch match,List<string> log)
    {
        var stage = PreMatchStage.Complete;
        var frameTimes = new List<float>();
        var shots = new HashSet<string>();
        float start=match.PresentationTime-intro.StageElapsed;
        float next=0f;
        int frame=0, passes=0, catches=0, shotsTaken=0;
        while (intro.Active)
        {
            if (intro.Stage != stage)
            {
                if (frameTimes.Count > 0)
                {
                    frameTimes.Sort();
                    log.Add($"{stage} sampled Windows frame interval median {frameTimes[frameTimes.Count/2]:F2} ms.");
                    frameTimes.Clear();
                }
                stage=intro.Stage;
                log.Add($"{match.PresentationTime-start:F2}s {stage}; cast={intro.CastCount}; seats={seats.Count}.");
            }
            if (intro.Stage != PreMatchStage.ArenaIntro && intro.StageElapsed > .4f) RequireSeats(seats);
            if (intro.Stage == PreMatchStage.Warmup)
            {
                Require(intro.WarmupAthletes == 14 && intro.PracticeBallCount == 4, "Starter-only practice");
                Require(intro.PoolEntryContacts == 14 && intro.ReserveEntryContacts == 0, "Starter-only water entry");
                passes=intro.WarmupPasses;
                catches=intro.WarmupCatches;
                shotsTaken=intro.WarmupShots;
            }
            var shot=intro.CurrentShot;
            if (!string.IsNullOrEmpty(shot) && shots.Add(shot)) log.Add($"{match.PresentationTime-start:F2}s shot {shot}");
            if(match.PresentationTime >= next)
            {
                next=match.PresentationTime+.10f;
                ScreenCapture.CaptureScreenshot(Frames+$"{frame++:0000}.png");
            }
            else frameTimes.Add(Time.unscaledDeltaTime*1000f);
            await Awaitable.NextFrameAsync();
        }
        log.Add($"Natural presentation {match.PresentationTime-start:F2}s. Passes {passes}, catches {catches}, shots {shotsTaken}. Frames {frame}.");
        Require(passes > 0 && catches > 0 && shotsTaken > 0, "At least one pass, catch and shot");
    }

    sealed class DeckTrace
    {
        const BindingFlags Fields=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        sealed class SampleState
        {
            internal object Actor, Solver;
            internal FieldInfo Left, Right;
            internal Transform Root;
            internal Vector3 PreviousRoot, LeftStart, RightStart;
            internal bool LeftFlat, RightFlat;
        }

        readonly List<SampleState> athletes=new();
        readonly List<float> support=new(), speeds=new();
        FieldInfo planted, phase, ankle, heel, ball;
        float lastTime;
        float maxPenetration, maxSupportGap;

        internal void Sample(PreMatchPresentation intro,float now)
        {
            if (athletes.Count==0)
            {
                var cast=Field(intro,"cast");
                foreach (var team in (Array)Field(cast,"teams"))
                foreach (var actor in (Array)team)
                    Add(actor);
            }
            SampleCurrent(now);
        }

        internal void Add(object actor)
        {
            object solver=Field(actor,"footPlacement");
            if (solver==null) return;
            var left=solver.GetType().GetField("left",Fields);
            var right=solver.GetType().GetField("right",Fields);
            var foot=left.FieldType;
            planted=foot.GetField("Planted",Fields);
            phase=foot.GetField("PreviousPhase",Fields);
            ankle=foot.GetField("Ankle",Fields);
            heel=foot.GetField("Heel",Fields);
            ball=foot.GetField("Ball",Fields);
            var root=(Transform)Field(actor,"Root");
            athletes.Add(new SampleState {Actor=actor,Solver=solver,Left=left,Right=right,Root=root,PreviousRoot=root.position});
        }

        internal void SampleCurrent(float now)
        {
            float dt=now-lastTime;
            foreach (var item in athletes)
            {
                float speed=Vector3.ProjectOnPlane(item.Root.position-item.PreviousRoot,Vector3.up).magnitude/Mathf.Max(.001f,dt);
                item.PreviousRoot=item.Root.position;
                bool moving=dt>.001f && dt<.12f && speed>.18f && speed<4f;
                if (moving) speeds.Add(speed);
                float deckY=((Vector3)Field(item.Actor,"previousFeet")).y;
                ReadFoot(item.Left.GetValue(item.Solver),ref item.LeftFlat,ref item.LeftStart,moving,deckY);
                ReadFoot(item.Right.GetValue(item.Solver),ref item.RightFlat,ref item.RightStart,moving,deckY);
            }
            lastTime=now;
        }

        void ReadFoot(object foot,ref bool wasFlat,ref Vector3 origin,bool moving,float deckY)
        {
            var joint=(Transform)ankle.GetValue(foot);
            if (joint==null) return;
            float cycle=(float)phase.GetValue(foot);
            bool supportNow=(bool)planted.GetValue(foot) && cycle>.14f && cycle<.41f && moving;
            if (supportNow)
            {
                Vector3 point=joint.position+joint.rotation*(Vector3)heel.GetValue(foot);
                Vector3 forefoot=joint.position+joint.rotation*(Vector3)ball.GetValue(foot);
                float clearance=Mathf.Min(point.y,forefoot.y)-deckY;
                maxPenetration=Mathf.Max(maxPenetration,-clearance);
                maxSupportGap=Mathf.Max(maxSupportGap,clearance);
                if (!wasFlat) origin=point;
                else support.Add(Vector3.ProjectOnPlane(point-origin,Vector3.up).magnitude);
            }
            wasFlat=supportNow;
        }

        internal bool HasSamples => support.Count>0 && speeds.Count>0;

        internal string Report()
        {
            support.Sort();
            speeds.Sort();
            if(!HasSamples) return $"Walk trace unavailable. Rigs {athletes.Count}, moving frames {speeds.Count}, support intervals {support.Count}.";
            return $"Walk trace: {athletes.Count} rigs. Mean active planar root speed {speeds.Average():F2} m/s. " +
                $"{support.Count} flat-support samples from start of each sampled support window, " +
                $"median {support[support.Count/2]*1000f:F2} mm, p95 {support[(int)(support.Count*.95f)]*1000f:F2} mm, maximum {support[^1]*1000f:F1} mm. " +
                $"Maximum proxy heel/ball penetration {maxPenetration*1000f:F1} mm and clearance {maxSupportGap*1000f:F1} mm.";
        }

        internal static object Field(object target,string name) => target.GetType().GetField(name,Fields).GetValue(target);
    }

    static async Task SkipWithKeyboard(PreMatchPresentation intro)
    {
        var keyboard=InputSystem.AddDevice<Keyboard>();
        try
        {
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Backspace));
            await Until(() => !intro.Active,"Backspace skips the establishing shot");
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }
    static void RequireSeats(PoolsideReserveBenches seats)
    {
        foreach (var team in new[] { PrototypeTeam.Blue, PrototypeTeam.White })
        {
            var members=seats.Members.Where(x => x.Team == team).ToArray();
            Require(members.Length == 8 && members.Count(x => x.Goalkeeper) == 1 &&
                members.Select(x => x.MatchAthleteId).Distinct().Count() == 8, "Eight unique reserve identities and one reserve keeper per team");
        }
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static GameObject FindNamed(string name) => GameObject.Find(name);
    static Button FindButton(string name) => Object.FindObjectsByType<Button>().FirstOrDefault(button => button.name == name);
    static void Require(bool condition,string message) { if (!condition) throw new InvalidOperationException(message); }

    static async Task Until(Func<bool> condition,string label,float seconds=10)
    {
        double end=EditorApplication.timeSinceStartup+seconds;
        while (!condition())
        {
            Require(EditorApplication.timeSinceStartup < end,label);
            await Awaitable.NextFrameAsync();
        }
    }

    static string Hashes() => string.Join(" ",new[] { HubApplication.SavePath, HubApplication.SavePath+".bak" }
        .Select(path => File.Exists(path) ? Convert.ToBase64String(SHA256.Create().ComputeHash(File.ReadAllBytes(path))) : "absent"));

    sealed class MemoryProfile : IProfileRepository
    {
        string content;
        public LocalProfile Load() => content == null ? null : LocalProfileCodec.FromJson(content);
        public void Save(LocalProfile profile) => content=JsonUtility.ToJson(profile);
    }
}


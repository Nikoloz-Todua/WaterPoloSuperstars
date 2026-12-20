using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Profiling;
using UnityEditor;
using UnityEngine.UI;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using Object = UnityEngine.Object;

// Run from a fresh Boot Play session. Only the temporary match receives test commands.
public static class PoolSurfaceVerification
{
    sealed class MemoryProfile : IProfileRepository
    {
        string json;
        public LocalProfile Load() => json == null ? null : LocalProfileCodec.FromJson(json);
        public void Save(LocalProfile value) => json = JsonUtility.ToJson(value);
    }

    const string Evidence = "docs/Evidence/Milestone33B12/";
    static string frames;
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static async Task Until(Func<bool> ready)
    {
        float end = Time.realtimeSinceStartup + 35;
        while (!ready() && Time.realtimeSinceStartup < end) await Awaitable.NextFrameAsync();
        if (!ready()) throw new TimeoutException("Waiting for scene or opening possession");
    }
    static void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.GetFullPath(frames + name + ".png"));

    public static Task<string> Before() => Run("Before");
    public static Task<string> After() => Run("After");
    public static Task<string> Refined() => Run("Refined");
    public static Task<string> Final() => Run("Final");
    public static Task<string> Optimized() => Run("Optimized");
    public static Task<string> Review() => Run("Review");
    public static Task<string> FullQuality() => Run("FullQuality");
    public static Task<string> GoalImpact() => Run("GoalImpact");
    public static Task<string> Transitions() => Run("Transitions");
    public static Task<string> Entry() => Run("Entry");
    static async Task<string> Run(string label)
    {
        string outputLabel=label;
        if(Directory.Exists("Temp/B12/"+label) && Directory.EnumerateFiles("Temp/B12/"+label).Any())
            outputLabel=label+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        frames = "Temp/B12/" + outputLabel + "/";
        Directory.CreateDirectory(frames);
        Directory.CreateDirectory(Evidence);
        var app = HubApplication.Instance;
        var original = app.Progression;
        var variant = PrematchVariantOverride.RequestedVariant;
        var seed = PrematchVariantOverride.RequestedSeed;
        float step = Time.captureDeltaTime;
        var csv = new List<string>{"case,screen,frames,median_ms,p95_ms,cpu_ms,gpu_ms,render_ms,anim_ms,sample_ms,mesh_ms,draws,triangles,allocated_MB,managed_MB,gc_bytes,patch_peak,sprite_peak,left,right,wakes"};
        try
        {
            app.UseVerificationProfile(new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions));
            PrematchVariantOverride.Force(2);
            PrematchVariantOverride.SetSeed(3311);
            Find<HubView>().home.play.onClick.Invoke();
            Object.FindObjectsByType<Button>().Single(b=>b.name=="Mode_quick").onClick.Invoke();
            await Until(()=>Find<PreMatchPresentation>()?.Active==true);
            var intro=Find<PreMatchPresentation>();
            var match=Find<PrototypeMatch>();
            var water=Find<PoolWaterVisuals>();
            var fx=Find<WaterInteractionEffects>();
            var view=Find<ArenaDeveloperCamera>();
            var roster=Find<PrototypeRoster>().Members.ToArray();
            float line=Find<PoolBounds>().Waterline;
            Time.captureDeltaTime=.025f;
            if((label=="Optimized" || label=="Review"))
            {
                for(int f=0;f<12;f++) await Awaitable.NextFrameAsync();
                Capture("PreEntry"); await Awaitable.NextFrameAsync();
            }
            if(label=="Entry")
            {
                while(intro.Active && intro.Stage!=PreMatchStage.PoolEntry)
                {
                    intro.Advance();
                    await Awaitable.NextFrameAsync();
                }
                int samples=0;
                while(intro.Active && intro.Stage==PreMatchStage.PoolEntry && samples<500)
                {
                    if(samples%20==0) Capture("Entry-"+samples);
                    samples++;
                    await Awaitable.NextFrameAsync();
                }
                int contacts= intro.PoolEntryContacts;
                for(int i=0;i<50;i++) await Awaitable.NextFrameAsync();
                Capture("Warmup"); await Awaitable.NextFrameAsync();
                return $"Entry contacts {contacts}; frames {samples}; warmup stage {intro.Stage}; history {fx.RecordedContacts}; left {fx.LeftHandEntries}; right {fx.RightHandEntries}";
            }
            intro.SkipAll();
            await Until(()=>match.IsPlaying && !match.AwaitingOpeningPossession);
            if(label=="Transitions")
            {
                var log=new List<string>();
                log.Add("Q1 live possession");
                for(int quarter=2;quarter<=4;quarter++)
                {
                    match.Clock.Tick(match.Clock.Remaining-.03f);
                    await Until(()=>match.Phase==MatchPhase.QuarterBreak || match.Phase==MatchPhase.HalfTime);
                    match.ContinueMatch();
                    await Until(()=>match.IsPlaying && !match.AwaitingOpeningPossession);
                    if(match.Clock.Quarter!=quarter || match.EndsSwitched!=(quarter>=3))
                        throw new Exception("Period/side transition");
                    log.Add($"Q{quarter} possession, ends switched={match.EndsSwitched}, starts={match.SprintOff.Starts}");
                    if(quarter==3) { Capture("Halftime"); await Awaitable.NextFrameAsync(); }
                }
                return string.Join("\n",log);
            }
            Capture("Broadcast");
            await Awaitable.NextFrameAsync();
            Find<PlayerSelection>().enabled=false;
            foreach(var b in Object.FindObjectsByType<SwimmerInput>().Cast<Behaviour>().Concat(Object.FindObjectsByType<PrototypeSwimmerAI>()).Concat(Object.FindObjectsByType<PrototypeGoalkeeper>()).Concat(Object.FindObjectsByType<Canvas>())) b.enabled=false;
            Find<BallController>().ResetForRestart(new Vector3(9,line,10));
            var lens=view.viewpoints[2];
            view.SetView(2);
            void Drive(int i,float x,float z,Vector2 move,bool sprint)
            {
                var p=roster[i];
                p.SetSelected(false);
                p.Motor.ResetPose(new Vector3(x,line,z),move==Vector2.down?Quaternion.Euler(0,180,0):Quaternion.identity);
                var stamina=p.GetComponent<SwimmerStamina>();
                stamina.ResetStamina(); stamina.RequestSprint(sprint);
                p.Motor.SetMoveInput(move);
            }
            void Aim(Vector3 focus,Vector3 offset) { lens.position=focus+offset; lens.LookAt(focus); }
            var prefs=Find<GamePreferences>();
            var priorGraphics=prefs.Current.graphics;
            var flags=System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic;
            var prefValues=(GamePreferences.Values)typeof(GamePreferences).GetField("values",flags).GetValue(prefs);
            void ApplyGraphics(MatchGraphicsQuality graphics)
            {
                // Exercise production Apply and Changed without saving the user's preferences.
                prefValues.graphics=graphics;
                typeof(GamePreferences).GetMethod("Apply",flags).Invoke(prefs,null);
                ((Action)typeof(GamePreferences).GetField("Changed",flags).GetValue(prefs))?.Invoke();
                view.SetView(2);
            }
            if(label!="GoalImpact")
            {
                for(int q=0;q<3;q++)
                {
                    if(label=="FullQuality") ApplyGraphics((MatchGraphicsQuality)q);
                    else { water.ApplyQuality(q); fx.Quality=(WaterEffectsQuality)(q+1); }
                    Aim(Vector3.zero,new Vector3(10,13,-15));
                    for(int i=0;i<14;i++) Drive(i,-7.5f+(i%7)*2.4f+(i<7?0:1.15f),i<7?-8:8,i<7?Vector2.up:Vector2.down,i%2==0);
                    await Profile("crossing-"+q,fx,csv,78);
                    Capture("Crossing"+q); await Awaitable.NextFrameAsync();
                }
                if(label=="FullQuality") { ApplyGraphics(priorGraphics); return string.Join("\n",csv); }
                for(int i=0;i<14;i++) Drive(i,i<7?8:-8,(i%7)*2-6,Vector2.zero,false);
                Aim(Vector3.zero,new Vector3(10,13,-15));
                for(int f=0;f<160;f++) await Awaitable.NextFrameAsync();
                Capture("Calm"); await Awaitable.NextFrameAsync();
                if((label=="Optimized" || label=="Review"))
                {
                    var visible=roster.SelectMany(p=>p.GetComponentsInChildren<Renderer>()).Where(r=>r.enabled).ToArray();
                    foreach(var renderer in visible) renderer.enabled=false;
                    fx.Quality=WaterEffectsQuality.Off;
                    await Awaitable.NextFrameAsync(); Capture("Empty"); await Awaitable.NextFrameAsync();
                    foreach(var renderer in visible) renderer.enabled=true;
                    fx.Quality=WaterEffectsQuality.High;
                }
                int hero=0;
                foreach(var mode in (label=="Review"?new[]{"Idle","Normal","Sprint","Turn","Underwater"}:new[]{"Idle","Normal","Sprint","Underwater"}))
                {
                    Drive(hero,0,-8,mode=="Idle"?Vector2.zero:Vector2.up,mode=="Sprint");
                    float peak=0f;
                    for(int f=0;f<100;f++)
                    {
                        if(mode=="Turn" && f==50) roster[hero].Motor.SetMoveInput(Vector2.right);
                        Aim(roster[hero].Motor.Position+Vector3.back*.35f,mode=="Underwater"?new Vector3(2,-.52f,-1.2f):new Vector3(2,.83f,-1.48f));
                        var center=roster[hero].Motor.Position;
                        for(int x=-6;x<=6;x++)
                        for(int z=-8;z<=4;z++)
                            peak=Mathf.Max(peak,Mathf.Abs(fx.VisualSurfaceHeight(center+new Vector3(x*.2f,0,z*.2f))-line));
                        if(f>=40 && ((label!="Optimized" && label!="Review") || f<=80)) Capture(mode+"-"+f);
                        await Awaitable.NextFrameAsync();
                    }
                    File.AppendAllText(frames+"speed.txt",mode+" "+roster[hero].Motor.Velocity.magnitude+" peak="+peak+"\n");
                }
            }
            if(label=="Final" || label=="Optimized" || label=="Review" || label=="GoalImpact")
            {
                // A physical shot with the keeper parked clear, then both replay angles.
                var ball=Find<BallController>();
                var shooter=roster.First(p=>p.Team==PrototypeTeam.Blue && p.IsFieldPlayer);
                var target=Object.FindObjectsByType<GoalMouth>().First(g=>g.ScoringTeam==PrototypeTeam.Blue);
                var net=target.transform.Find("Competition Goal Visual/Enclosing Woven Net").GetComponent<MeshFilter>();
                var initial=net.sharedMesh.vertices;
                foreach(var p in roster) Drive(Array.IndexOf(roster,p),p.Team==PrototypeTeam.Blue?-8:8,-8+p.CapNumber,Vector2.zero,false);
                Aim(target.transform.TransformPoint(new Vector3(0,.42f,.50f)),target.transform.TransformDirection(new Vector3(2.8f,1.1f,-2.8f)));
                await Awaitable.NextFrameAsync(); Capture("Goal-rest"); await Awaitable.NextFrameAsync();
                Aim(new Vector3(10,.2f,13.5f),new Vector3(2.1f,2.8f,2.2f));
                await Awaitable.NextFrameAsync(); Capture("Exclusion"); await Awaitable.NextFrameAsync();
                Vector3 origin=target.transform.position-target.transform.forward*4f+target.transform.right*.58f;
                origin.y=line;
                shooter.Motor.ResetPose(origin,Quaternion.LookRotation(target.transform.forward));
                ball.ResetForRestart(origin);
                if(!shooter.Interaction.TryCollect()) throw new Exception("Goal fixture collect failed");
                for(int f=0;f<25;f++) await Awaitable.NextFrameAsync();
                if(!shooter.Interaction.TryShoot(22f,ShotType.Normal)) throw new Exception("Goal fixture shot failed");
                var replay=Find<GoalReplayDirector>();
                await Until(()=>replay.Active);
                float peakLive=0,peakReplay=0;
                int fcount=0, videoFrame=0;
                while(replay.Active && fcount<800)
                {
                    await Awaitable.EndOfFrameAsync();
                    var vertices=net.sharedMesh.vertices;
                    float peak=0;
                    for(int i=0;i<vertices.Length;i++) peak=Mathf.Max(peak,(vertices[i]-initial[i]).magnitude);
                    if(replay.Phase==GoalPresentationPhase.Celebration)
                    {
                        if(peak>peakLive+.005f) { peakLive=peak; Capture("Goal-live-"+fcount); }
                    }
                    else
                    {
                        if(peak>peakReplay+.005f) { peakReplay=peak; Capture("Goal-replay-"+fcount); }
                        if(replay.Phase==GoalPresentationPhase.BehindGoal && peak>.015f && fcount%4==0) Capture("Net-"+fcount);
                        if(label=="GoalImpact" && replay.Phase==GoalPresentationPhase.BehindGoal && replay.PlaybackTime>replay.GoalTime-.3f)
                            Capture($"NetVideo-{videoFrame++:000}");
                    }
                    fcount++;
                    await Awaitable.NextFrameAsync();
                }
                File.WriteAllText(Evidence+outputLabel+"-Net-impact.txt",$"Score blue={match.BlueScore}, white={match.WhiteScore}; maximum live vertex displacement={peakLive:F3} m; replay={peakReplay:F3} m; frames={fcount}; active={replay.Active}");
                if(replay.Active) replay.SkipAll();
                if(label=="GoalImpact") return File.ReadAllText(Evidence+outputLabel+"-Net-impact.txt");
            }
            return string.Join("\n",csv);
        }
        finally
        {
            if(csv.Count>1) File.WriteAllLines(Evidence+outputLabel+"-Performance.csv",csv);
            Time.captureDeltaTime=step;
            PrematchVariantOverride.Force(variant); PrematchVariantOverride.SetSeed(seed);
            if(Find<PrototypeMatch>()) { app.ReturnToLobby(true); await Until(()=>!app.Busy && Find<HubView>()!=null); }
            app.UseVerificationProfile(original);
        }
    }
    static async Task Profile(string name,WaterInteractionEffects fx,List<string> rows,int n)
    {
        using var main=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Main Thread",1);
        using var render=ProfilerRecorder.StartNew(ProfilerCategory.Internal,"Render Thread",1);
        using var anim=ProfilerRecorder.StartNew(ProfilerCategory.Animation,"Animators.Update",1);
        using var contacts=ProfilerRecorder.StartNew(ProfilerCategory.Scripts,"WPS.Water.SampleContacts",1);
        using var mesh=ProfilerRecorder.StartNew(ProfilerCategory.Scripts,"WPS.Water.BuildContactMesh",1);
        using var gc=ProfilerRecorder.StartNew(ProfilerCategory.Memory,"GC Allocated In Frame",1);
        var timings=new FrameTiming[1];
        var intervals=new double[n];
        double previous=0,cpu=0,gpu=0,draw=0,animate=0,sample=0,build=0,gcBytes=0,calls=0,tris=0;
        int hits=0,surfaces=0,sprites=0,l=fx.LeftHandEntries,r=fx.RightHandEntries,w=fx.WakeEmissions;
        for(int i=-12;i<n;i++)
        {
            FrameTimingManager.CaptureFrameTimings();
            await Awaitable.EndOfFrameAsync();
            double now=Time.realtimeSinceStartupAsDouble;
            if(i>=0)
            {
                intervals[i]=(now-previous)*1000;
                if(main.Valid)cpu+=main.LastValue;
                if(render.Valid)draw+=render.LastValue;
                if(anim.Valid)animate+=anim.LastValue;
                if(contacts.Valid)sample+=contacts.LastValue;
                if(mesh.Valid)build+=mesh.LastValue;
                if(gc.Valid)gcBytes+=gc.LastValue;
                calls+=UnityStats.drawCalls;
                tris+=UnityStats.triangles;
                surfaces=Math.Max(surfaces,fx.ActiveEffects);
                sprites=Math.Max(sprites,fx.BubbleCount);
                if(FrameTimingManager.GetLatestTimings(1,timings)>0 && timings[0].gpuFrameTime>0) {gpu+=timings[0].gpuFrameTime;hits++;}
            }
            previous=now;
            await Awaitable.NextFrameAsync();
        }
        Array.Sort(intervals);
        string Ms(double total)=>total>0?(total/n/1e6).ToString("F4",System.Globalization.CultureInfo.InvariantCulture):"";
        var native=UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()/1048576d;
        var managed=UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong()/1048576d;
        rows.Add(FormattableString.Invariant($"{name},{Screen.width}x{Screen.height},{n},{intervals[n/2]:F2},{intervals[(int)Math.Ceiling(.95*n)-1]:F2},{Ms(cpu)},{(hits==0?"":(gpu/hits).ToString("F3"))},{Ms(draw)},{Ms(animate)},{Ms(sample)},{Ms(build)},{calls/n:F1},{tris/n:F0},{native:F1},{managed:F1},{gcBytes/n:F0},{surfaces},{sprites},{fx.LeftHandEntries-l},{fx.RightHandEntries-r},{fx.WakeEmissions-w}"));
    }
}









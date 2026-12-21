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
public static class PoolRefinementVerification
{
    sealed class MemoryProfile : IProfileRepository
    {
        string json;
        public LocalProfile Load() => json == null ? null : LocalProfileCodec.FromJson(json);
        public void Save(LocalProfile value) => json = JsonUtility.ToJson(value);
    }

    const string Evidence = "docs/Evidence/Milestone33B13/";
    static string frames;
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static async Task Until(Func<bool> ready)
    {
        float end = Time.realtimeSinceStartup + 35;
        while (!ready() && Time.realtimeSinceStartup < end) await Awaitable.NextFrameAsync();
        if (!ready()) throw new TimeoutException("Waiting for scene or opening possession");
    }
    static void Capture(string name) => ScreenCapture.CaptureScreenshot(Path.GetFullPath(frames + name + ".png"));

    public static Task<string> Compare() => Run("Review");
    public static Task<string> FullQuality() => Run("FullQuality");
    public static Task<string> GoalImpact() => Run("GoalImpact");
    public static Task<string> Transitions() => Run("Transitions");
    public static Task<string> Entry() => Run("Entry");
    public static Task<string> Turbulence() => Run("Turbulence");
    static async Task<string> Run(string label)
    {
        string outputLabel=label=="Review"?"FinalCandidate":label;
        if(Directory.Exists("Temp/B13/"+outputLabel) && Directory.EnumerateFiles("Temp/B13/"+outputLabel).Any())
            outputLabel=outputLabel+"-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
        frames = "Temp/B13/" + outputLabel + "/";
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
            if(label=="Review")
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
                float deadline=Time.realtimeSinceStartup+45f, nextCapture=0;
                while(intro.Active && intro.Stage==PreMatchStage.PoolEntry && Time.realtimeSinceStartup<deadline)
                {
                    if(Time.realtimeSinceStartup>=nextCapture)
                    {
                        Capture("Entry-"+samples);
                        nextCapture=Time.realtimeSinceStartup+.12f;
                    }
                    samples++;
                    await Awaitable.NextFrameAsync();
                }
                int contacts= intro.PoolEntryContacts;
                for(int i=0;i<50;i++) await Awaitable.NextFrameAsync();
                Capture("Warmup"); await Awaitable.NextFrameAsync();
                if(contacts!=14)throw new Exception($"Expected fourteen entries, observed {contacts}");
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
            if (label == "Turbulence")
            {
                Time.captureDeltaTime = 0f;
                water.ApplyQuality(2);
                fx.Quality = WaterEffectsQuality.High;
                Aim(Vector3.zero,new Vector3(10,13,-15));
                for(int i=0;i<14;i++) Drive(i,-6f+(i%7)*2f,i<7?-4f:4f,i<7?Vector2.up:Vector2.down,i%3==0);
                async Task WaitReal(float seconds)
                {
                    float deadline=Time.realtimeSinceStartup+seconds;
                    while(Time.realtimeSinceStartup<deadline) await Awaitable.NextFrameAsync();
                }
                (float rms,float peak) Region(float x0,float x1,float z0,float z1)
                {
                    float squares=0f, peak=0f; int n=0;
                    for(float x=x0;x<=x1;x+=.35f)
                    for(float z=z0;z<=z1;z+=.35f)
                    {
                        float h=fx.VisualSurfaceHeight(new Vector3(x,line,z))-line;
                        squares+=h*h; peak=Mathf.Max(peak,Mathf.Abs(h)); n++;
                    }
                    return (Mathf.Sqrt(squares/n),peak);
                }
                var rows=new List<string>{"stage,centre_rms_m,centre_peak_m,unused_rms_m,unused_peak_m,tread_events,wake_events"};
                void Observe(string label)
                {
                    var centre=Region(-8,8,-7,7);
                    var outer=Region(-8,8,17,23);
                    rows.Add(FormattableString.Invariant($"{label},{centre.rms:F6},{centre.peak:F6},{outer.rms:F6},{outer.peak:F6},{fx.TreadEmissions},{fx.WakeEmissions}"));
                }
                await WaitReal(1.2f);
                Observe("fourteen moving");
                Capture("Shared-moving");
                await Awaitable.NextFrameAsync();
                foreach(var player in roster)
                {
                    player.Motor.SetMoveInput(Vector2.zero);
                    player.GetComponent<SwimmerStamina>().RequestSprint(false);
                }
                await WaitReal(.30f); Observe("0.3 s after stopping"); Capture("Shared-stopped");
                await WaitReal(1.0f); Observe("1.3 s after stopping");
                await WaitReal(2.0f); Observe("3.3 s after stopping"); Capture("Shared-treading");
                await Awaitable.NextFrameAsync();
                File.WriteAllLines(Evidence+"Shared-turbulence.csv",rows);
                return string.Join("\n",rows);
            }
            if(label!="GoalImpact")
            {
                for(int q=0;q<3;q++)
                {
                    if(label=="FullQuality") ApplyGraphics((MatchGraphicsQuality)q);
                    else { water.ApplyQuality(q); fx.Quality=(WaterEffectsQuality)(q+1); }
                    match.SetPaused(true);
                    float warm=Time.realtimeSinceStartup+1.2f, limit=warm+35f;
                    while(Time.realtimeSinceStartup<warm || (ShaderUtil.anythingCompiling && Time.realtimeSinceStartup<limit))
                        await Awaitable.NextFrameAsync();
                    match.SetPaused(false);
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
                if(label=="Review")
                {
                    var visible=roster.SelectMany(p=>p.GetComponentsInChildren<Renderer>()).Where(r=>r.enabled).ToArray();
                    foreach(var renderer in visible) renderer.enabled=false;
                    fx.Quality=WaterEffectsQuality.Off;
                    await Awaitable.NextFrameAsync(); Capture("Empty"); await Awaitable.NextFrameAsync(); var refraction=water.RuntimeMaterial.GetFloat("_Refraction_Strength"); water.RuntimeMaterial.SetFloat("_Refraction_Strength",0f); await Awaitable.NextFrameAsync(); Capture("Refraction-disabled"); await Awaitable.NextFrameAsync(); water.RuntimeMaterial.SetFloat("_Refraction_Strength",refraction);
                    foreach(var renderer in visible) renderer.enabled=true;
                    fx.Quality=WaterEffectsQuality.High;
                }
                int hero=0;
                foreach(var mode in (label=="Review"?new[]{"Idle","Normal","Sprint","Stop","Turn","Underwater"}:new[]{"Idle","Normal","Sprint","Underwater"}))
                {
                    Drive(hero,0,-8,mode=="Idle"?Vector2.zero:Vector2.up,mode=="Sprint" || mode=="Stop");
                    float peak=0f, postStop=0f;
                    for(int f=0;f<100;f++)
                    {
                        if(mode=="Stop" && f==50) roster[hero].Motor.SetMoveInput(Vector2.zero); if(mode=="Turn" && f==50) roster[hero].Motor.SetMoveInput(Vector2.right);
                        Aim(roster[hero].Motor.Position+Vector3.back*.35f,mode=="Underwater"?new Vector3(2,-.52f,-1.2f):new Vector3(2,.83f,-1.48f));
                        var center=roster[hero].Motor.Position;
                        for(int x=-6;x<=6;x++)
                        for(int z=-8;z<=4;z++)
                            { float height=Mathf.Abs(fx.VisualSurfaceHeight(center+new Vector3(x*.2f,0,z*.2f))-line); peak=Mathf.Max(peak,height); if(mode=="Stop" && f>=65) postStop=Mathf.Max(postStop,height); }
                        if(f%2==0 && f>=40 && ((label!="Optimized" && label!="Review") || f<=80)) Capture(mode+"-"+f);
                        await Awaitable.NextFrameAsync();
                    }
                    File.AppendAllText(frames+"speed.txt",mode+" "+roster[hero].Motor.Velocity.magnitude+" peak="+peak+" postStop="+postStop+"\n");
                    if(mode=="Normal" && (roster[hero].Motor.Velocity.magnitude<3.5f || peak>.065f))
                        throw new Exception("Normal wake or motor speed outside bound");
                    if(mode=="Sprint" && (roster[hero].Motor.Velocity.magnitude<5.0f || peak>.065f))
                        throw new Exception("Sprint wake or motor speed outside bound");
                }
            }
            // Track the actual entry stamp using an advancing close camera
            // from the front quarter. The saved clip contains genuine contact
            // frames from the production rig and simulation.
            async Task CloseContacts()
            {
                int hero=0;
                Drive(hero,0,-8,Vector2.up,false);
                int previous=fx.LeftHandEntries+fx.RightHandEntries, takes=0, remaining=0, video=0;
                for (int f=0;f<150;f++)
                {
                    Vector3 position=roster[hero].Motor.Position;
                    Aim(position+Vector3.forward*.20f,new Vector3(2.15f,.95f,2.2f));
                    int current=fx.LeftHandEntries+fx.RightHandEntries;
                    if(current>previous && (fx.LastHandEntryPoint-position).sqrMagnitude<4f)
                    {
                        takes++;
                        remaining=12;
                    }
                    previous=current;
                    if(remaining>0)
                    {
                        Capture($"HandContact-{video++:000}");
                        remaining--;
                    }
                    await Awaitable.NextFrameAsync();
                    if(position.z>8f) Drive(hero,0,-8,Vector2.up,false);
                }
                File.WriteAllText(frames+"hand-contact.txt",$"Close hero entry triggers={takes}; captured advancing frames={video}");
                roster[hero].Motor.SetMoveInput(Vector2.zero);
            }
            async Task BallContacts()
            {
                var ball=Find<BallController>();
                var begin=typeof(BallController).GetMethod("BeginFlight",flags);
                Vector3 start=new Vector3(0,line+.48f,1f);
                Aim(new Vector3(0,line,1.55f),new Vector3(2.4f,1.1f,-1.8f));
                foreach(var action in new[]{"Gentle","Power"})
                {
                    int before=fx.WaterImpacts;
                    ball.ResetForRestart(start);
                    begin.Invoke(ball,new object[]{start,action=="Gentle"?new Vector3(.2f,-.3f,.35f):new Vector3(1.2f,-10f,7f)});
                    await Until(()=>fx.WaterImpacts>before);
                    float strength=fx.LastWaterImpactStrength;
                    for(int f=0;f<20;f++)
                    {
                        Capture(action+"-impact-"+f); await Awaitable.NextFrameAsync();
                    }
                    File.AppendAllText(frames+"impact.txt",action+" "+strength+"\n");
                    for(int f=0;f<45;f++)await Awaitable.NextFrameAsync();
                }
                // A real Skip release from the existing swimmer action API.
                var shooter=roster.First(p=>p.Team==PrototypeTeam.Blue&&p.IsFieldPlayer);
                shooter.Motor.ResetPose(new Vector3(0,line,-4),Quaternion.identity);
                shooter.Motor.SetMoveInput(Vector2.zero);
                ball.ResetForRestart(shooter.Motor.Position);
                if(shooter.Interaction.TryCollect())
                {
                    for(int f=0;f<25;f++)await Awaitable.NextFrameAsync();
                    int before=fx.WaterImpacts;
                    bool shot=shooter.Interaction.TryShoot(20f,ShotType.Skip);
                    for(int f=0;f<38;f++){ Aim(ball.PhysicsPosition,new Vector3(2.0f,1.3f,-2.1f)); if(f%2==0)Capture("Skip-"+f);await Awaitable.NextFrameAsync(); }
                    File.AppendAllText(frames+"impact.txt",$"Skip release={shot} contacts={fx.WaterImpacts-before} bounces={ball.WaterBounces}\n");
                }
            }
            if(label=="Review") { await CloseContacts(); await BallContacts(); } if(label=="Review" || label=="GoalImpact")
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
                float replayDeadline=Time.realtimeSinceStartup+28f; while(replay.Active && Time.realtimeSinceStartup<replayDeadline)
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
                        if(label=="Review" && fcount%4==0 && replay.Phase==GoalPresentationPhase.BehindGoal && replay.PlaybackTime>replay.GoalTime-.3f)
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
            if(Find<PrototypeMatch>()) { Find<PrototypeMatch>().SetPaused(false); app.ReturnToLobby(true); await Until(()=>!app.Busy && Find<HubView>()!=null); }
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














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
public static class AquaticMotionVerification
{
    sealed class MemoryProfile : IProfileRepository
    {
        string json;
        public LocalProfile Load() => json == null ? null : LocalProfileCodec.FromJson(json);
        public void Save(LocalProfile value) => json = JsonUtility.ToJson(value);
    }

    const string Evidence = "docs/Evidence/Milestone33B11/";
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
    public static Task<string> Final() => Run("Final");
    public static Task<string> Clearance() => Run("Clearance");
    public static Task<string> Surface() => Run("Surface");
    static async Task<string> Run(string label)
    {
        frames = "Temp/B11/" + label + "/";
        Directory.CreateDirectory(frames);
        Directory.CreateDirectory(Evidence);
        var app = HubApplication.Instance;
        var original = app.Progression;
        var variant = PrematchVariantOverride.RequestedVariant;
        var seed = PrematchVariantOverride.RequestedSeed;
        float step = Time.captureDeltaTime;
        var csv = new List<string>{"case,screen,frames,median_ms,p95_ms,cpu_ms,gpu_ms,render_ms,anim_ms,sample_ms,mesh_ms,draws,triangles,allocated_MB,managed_MB,gc_bytes,patch_peak,sprite_peak,left,right,wakes"};
        var motion = new List<string>{"id,effort,frames,speed,neck_world_deg,head_world_deg,clavicle_local_deg,chest_world_deg,shoulder_y_mm,head_y_mm,elbow_step_deg,wrist_step_deg,ankle_span_mm,shape_count,max_surface_mm"};
        try
        {
            app.UseVerificationProfile(new HubProgression(original.Catalog,new MemoryProfile(),divisions:original.Divisions));
            PrematchVariantOverride.Force(2);
            PrematchVariantOverride.SetSeed(3311);
            Find<HubView>().home.play.onClick.Invoke();
            Object.FindObjectsByType<Button>().Single(b => b.name == "Mode_quick").onClick.Invoke();
            await Until(()=>Find<PreMatchPresentation>()?.Active==true);
            var intro = Find<PreMatchPresentation>();
            var match = Find<PrototypeMatch>();
            var water = Find<PoolWaterVisuals>();
            var fx = Find<WaterInteractionEffects>();
            var view = Find<ArenaDeveloperCamera>();
            var roster = Find<PrototypeRoster>().Members.ToArray();
            var skins = roster.Select(p=>p.GetComponentInChildren<RiggedSwimmerVisual>()).ToArray();
            if (skins.Select(s=>s.AppearanceId).Distinct().Count()!=11) throw new Exception("Mixed cast");
            var line = Find<PoolBounds>().Waterline;
            water.ApplyQuality(2);
            fx.Quality = WaterEffectsQuality.High;
            if(label=="Surface")
            {
                intro.SkipAll();
                await Until(()=>match.IsPlaying && !match.AwaitingOpeningPossession);
                Find<PlayerSelection>().enabled=false;
                foreach(var input in Object.FindObjectsByType<SwimmerInput>()) input.enabled=false;
                foreach(var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled=false;
                foreach(var keeper in Object.FindObjectsByType<PrototypeGoalkeeper>()) keeper.enabled=false;
                Find<BallController>().ResetForRestart(new Vector3(9,line,10));
                Time.captureDeltaTime=.025f;
                return await InspectSurface(skins,line);
            }
            Time.captureDeltaTime = .05f;
            if(label=="Clearance")
            {
                while(intro.Stage!=PreMatchStage.PoolEntry && intro.Active)
                {
                    intro.Advance();
                    await Awaitable.NextFrameAsync();
                }
                using var check = new EntryProbe(intro);
                check.SampleRoute();
                check.Report(label);
                return File.ReadAllText(Evidence+label+"-Entry.csv");
            }
            await Until(()=>intro.Stage == PreMatchStage.TeamWalkout);
            await Profile("walkout",fx,csv,42);
            int entry = 0;
            using var clearance = new EntryProbe(intro);
            File.WriteAllText(frames+"entry.csv","");
            File.WriteAllText(frames+"contacts.txt","");
            while(intro.Active)
            {
                if(intro.Stage==PreMatchStage.PoolEntry && intro.AquaticPhase!="Approach" && !string.IsNullOrEmpty(intro.AquaticPhase))
                {
                    Capture($"Entry-{entry++:000}");
                    File.AppendAllText(frames+"entry.csv",$"{entry-1},{intro.AquaticPhase},{intro.PoolEntryContacts}\n");
                    clearance.Measure();
                }
                if(intro.Stage==PreMatchStage.Warmup) { await Profile("warmup",fx,csv,42); Capture("Warmup"); break; }
                await Awaitable.NextFrameAsync();
            }
            await Awaitable.NextFrameAsync();
            clearance.Report(label);
            if(intro.Active) intro.SkipAll();
            Time.captureDeltaTime = step;
            await Until(()=>match.IsPlaying && !match.AwaitingOpeningPossession);
            Capture("Broadcast");
            await Awaitable.NextFrameAsync();
            Find<PlayerSelection>().enabled = false;
            foreach(var b in Object.FindObjectsByType<SwimmerInput>().Cast<Behaviour>().Concat(Object.FindObjectsByType<PrototypeSwimmerAI>())
                .Concat(Object.FindObjectsByType<PrototypeGoalkeeper>()).Concat(Object.FindObjectsByType<Canvas>())) b.enabled=false;
            var ball=Find<BallController>();
            ball.ResetForRestart(new Vector3(9,line,9));
            var lens = view.viewpoints[2];
            view.SetView(2);
            void Drive(int i, float x, float z, Vector2 move, bool sprint)
            {
                var p = roster[i];
                var stamina = p.GetComponent<SwimmerStamina>();
                p.SetSelected(false);
                p.Motor.ResetPose(new Vector3(x,line,z),move==Vector2.down ? Quaternion.Euler(0,180,0):Quaternion.identity);
                stamina.ResetStamina();
                stamina.RequestSprint(sprint);
                p.Motor.SetMoveInput(move);
            }
            void Aim(Vector3 focus,Vector3 offset)
            {
                lens.position=focus+offset;
                lens.LookAt(focus);
            }
            for(int q=0;q<3;q++)
            {
                water.ApplyQuality(q);
                fx.Quality=(WaterEffectsQuality)(q+1);
                Aim(Vector3.zero,new Vector3(10,13,-15));
                for(int i=0;i<14;i++)
                    Drive(i,-7.5f+(i%7)*2.4f+(i<7?0:1.15f),i<7?-8:8,i<7?Vector2.up:Vector2.down,i%2==0);
                await Profile("crossing-"+q,fx,csv,78);
                Capture("Crossing"+q);
                await Awaitable.NextFrameAsync();
            }
            int hero=Array.FindIndex(skins,s=>s.AppearanceId==AthleteLibrary.Baseline);
            for(int i=0;i<14;i++) Drive(i,i<7?8:-8,(i%7)*2-6,Vector2.zero,false);
            Aim(Vector3.zero,new Vector3(2,1,-2));
            Time.captureDeltaTime=1f/40f;
            for(int f=0;f<64;f++) await Awaitable.NextFrameAsync();
            Capture("ClearLane");
            await Awaitable.NextFrameAsync();
            if(label=="Final")
            {
                foreach(var scene in new[]{"Stationary","Swim","Fast","BrakeTurn","Settle"})
                {
                    if(scene!="Settle" && scene!="BrakeTurn") Drive(hero,0,-8,scene=="Stationary"?Vector2.zero:Vector2.up,scene=="Fast");
                    else roster[hero].Motor.SetMoveInput(Vector2.zero);
                    if(scene=="BrakeTurn") roster[hero].Motor.SetMoveInput(Vector2.down);
                    Aim(Vector3.zero,new Vector3(6,8,-11));
                    await Profile(scene,fx,csv,84);
                }
            }
            foreach(var scene in new[]{"Idle","Normal","Sprint","Turn"})
            {
                Drive(hero,0,-6,scene=="Idle"?Vector2.zero:Vector2.up,scene=="Sprint");
                int wakes=fx.WakeEmissions, l=fx.LeftHandEntries, r=fx.RightHandEntries;
                for(int f=0;f<86;f++)
                {
                    if(scene=="Turn" && f==42) roster[hero].Motor.SetMoveInput(Vector2.right);
                    Aim(roster[hero].transform.position+Vector3.back*.35f,new Vector3(2,.83f,-1.48f));
                    if(f>=22 && f%2==0) Capture($"{scene}-{(f-22)/2:00}");
                    await Awaitable.NextFrameAsync();
                }
                File.AppendAllText(frames+"contacts.txt",$"{scene} speed {roster[hero].Motor.Velocity.magnitude:F2} wakes {fx.WakeEmissions-wakes} entries {fx.LeftHandEntries-l}/{fx.RightHandEntries-r}\n");
            }
            var views=new[]{new Vector3(0,.43f,1.97f),new Vector3(2,.49f,0),new Vector3(.1f,.68f,-2),new Vector3(1.42f,1.56f,-1),new Vector3(-1.65f,.18f,.81f),new Vector3(.55f,.69f,-.73f)};
            var ids=Enumerable.Range(0,14).GroupBy(i=>skins[i].AppearanceId).Select(g=>g.First()).ToArray();
            foreach(bool sprint in new[]{false,true})
            {
                // Single file across the pool keeps this measurement clear of contact.
                for(int i=0;i<14;i++)
                {
                    int lane=Array.IndexOf(ids,i);
                    if(lane<0) Drive(i,9f,i-6,Vector2.zero,false);
                    else Drive(i,(lane-5)*1.53f,-9f,Vector2.up,sprint);
                }
                var probes=ids.Select(i=>new Probe(skins[i])).ToArray();
                for(int f=0;f<98;f++)
                {
                    int n=f-27;
                    if(n>=0 && n<66)
                    {
                        int i=ids[n%11];
                        Vector3 focus=skins[i].HeadPosition-Vector3.forward*(n>=55?.15f:.36f);
                        Aim(focus,views[n/11]);
                        Capture($"View-{(sprint?1:0)}-{n:00}");
                    }
                    await Awaitable.EndOfFrameAsync();
                    if(f>=26) foreach(var p in probes) p.Track(fx,line);
                    await Awaitable.NextFrameAsync();
                }
                foreach(var p in probes) motion.Add(p.Summary(sprint));
            }
            if(!match.IsPlaying) throw new Exception("Sample interrupted by "+match.Phase);
            if(label=="Final") await SkipShot(roster,fx,ball,view,line);
            return string.Join("\n",csv);
        }
        finally
        {
            if (csv.Count>1) File.WriteAllLines(Evidence+label+"-Performance.csv",csv);
            if (motion.Count>1) File.WriteAllLines(Evidence+label+"-Motion.csv",motion);
            Time.captureDeltaTime=step;
            PrematchVariantOverride.Force(variant);
            PrematchVariantOverride.SetSeed(seed);
            if(Find<PrototypeMatch>()) { app.ReturnToLobby(true); await Until(()=>!app.Busy && Find<HubView>()!=null); }
            app.UseVerificationProfile(original);
        }
    }
    // Observe a fixed patch of the actual deformed back. Express its motion
    // relative to UpperChest, so a rigid rotation of the body contributes zero.
    sealed class ShoulderPatch
    {
        readonly SkinnedMeshRenderer skin;
        readonly Transform reference;
        readonly int[] indices;
        readonly List<Vector3> samples = new();
        public ShoulderPatch(RiggedSwimmerVisual visual, bool left, Mesh mesh, List<Vector3> points)
        {
            var animator=visual.Animator;
            skin=visual.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s=>s.name=="AthleteBody");
            reference=animator.GetBoneTransform(HumanBodyBones.UpperChest)??animator.GetBoneTransform(HumanBodyBones.Chest);
            var shoulder=animator.GetBoneTransform(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
            var neck=animator.GetBoneTransform(HumanBodyBones.Neck);
            skin.BakeMesh(mesh);
            mesh.GetVertices(points);
            // Dorsal midpoint of neck base and shoulder in an established prone stroke.
            var target=(neck.position+shoulder.position)*.5f+Vector3.up*.072f;
            var matrix=skin.transform.localToWorldMatrix;
            indices=Enumerable.Range(0,points.Count).OrderBy(i=>(matrix.MultiplyPoint3x4(points[i])-target).sqrMagnitude).Take(16).ToArray();
        }
        public void Track(Mesh mesh,List<Vector3> points)
        {
            skin.BakeMesh(mesh);
            mesh.GetVertices(points);
            Vector3 centre=Vector3.zero;
            foreach(int i in indices) centre+=points[i];
            Vector3 world=skin.transform.TransformPoint(centre/indices.Length);
            samples.Add(Quaternion.Inverse(reference.rotation)*(world-reference.position));
        }
        public float Span()
        {
            float largest=0;
            foreach(var a in samples) foreach(var b in samples) largest=Mathf.Max(largest,(a-b).sqrMagnitude);
            return Mathf.Sqrt(largest)*1000;
        }
    }

    static async Task<string> InspectSurface(RiggedSwimmerVisual[] skins,float line)
    {
        var mesh=new Mesh();
        var points=new List<Vector3>(20000);
        var rows=new List<string>{"id,mode,samples,speed,left_patch_mm,right_patch_mm,shoulder_high_on_recovery_mm"};
        var actors=skins.GroupBy(s=>s.AppearanceId).Select(g=>g.First()).ToArray();
        var poses=new ShoulderPatch[actors.Length,2];
        try
        {
            foreach(bool sprint in new[]{false,true})
            {
                foreach(var skin in skins)
                {
                    int i=Array.IndexOf(actors,skin);
                    skin.motor.ResetPose(i>=0?new Vector3((i-5)*1.53f,line,-9):new Vector3(9,line,Array.IndexOf(skins,skin)-6),Quaternion.identity);
                    var stamina=skin.identity.GetComponent<SwimmerStamina>();
                    stamina.ResetStamina();
                    stamina.RequestSprint(sprint);
                    skin.motor.SetMoveInput(i>=0?Vector2.up:Vector2.zero);
                }
                var load=new float[actors.Length];
                var recovery=new int[actors.Length];
                for(int f=0;f<102;f++)
                {
                    await Awaitable.EndOfFrameAsync();
                    if(f>=30)
                    for(int i=0;i<actors.Length;i++)
                    {
                        for(int k=0;k<2;k++)
                        {
                            if(f==30) poses[i,k]=new ShoulderPatch(actors[i],k==0,mesh,points);
                            poses[i,k].Track(mesh,points);
                        }
                        float Y(HumanBodyBones bone)=>actors[i].Animator.GetBoneTransform(bone).position.y;
                        float arms=Y(HumanBodyBones.RightUpperArm)-Y(HumanBodyBones.LeftUpperArm);
                        float elbows=Y(HumanBodyBones.RightLowerArm)-Y(HumanBodyBones.LeftLowerArm);
                        if(Mathf.Abs(elbows)>.20f){load[i]+=Mathf.Sign(elbows)*arms;recovery[i]++;}
                    }
                    await Awaitable.NextFrameAsync();
                }
                for(int i=0;i<actors.Length;i++)
                    rows.Add(FormattableString.Invariant($"{actors[i].AppearanceId},{(sprint?"sprint":"normal")},72,{actors[i].motor.Velocity.magnitude:F2},{poses[i,0].Span():F2},{poses[i,1].Span():F2},{1000*load[i]/Mathf.Max(1,recovery[i]):F2}"));
            }
        }
        finally {Object.Destroy(mesh);}
        File.WriteAllLines(Evidence+"BackSurface.csv",rows);
        return string.Join("\n",rows);
    }

    static async Task SkipShot(SwimmerIdentity[] roster, WaterInteractionEffects fx, BallController ball, ArenaDeveloperCamera view, float line)
    {
        for(int i=0;i<14;i++)
        {
            roster[i].Motor.ResetPose(new Vector3(i<7?8:-8,line,i%7*2-6), Quaternion.identity);
            roster[i].Motor.SetMoveInput(Vector2.zero);
        }
        var shooter=roster.First(p=>p.IsFieldPlayer && p.Team==PrototypeTeam.Blue);
        var goal=Object.FindObjectsByType<GoalMouth>().Single(g=>g.ScoringTeam==shooter.Team).transform;
        Vector3 origin=goal.position-goal.forward*8.6f;
        origin.y=line;
        shooter.Motor.ResetPose(origin,Quaternion.LookRotation(goal.forward));
        ball.ResetForRestart(origin);
        if(!shooter.Interaction.TryCollect() && ball.Owner!=shooter.Interaction) throw new Exception("Skip pickup");
        await Awaitable.WaitForSecondsAsync(.63f);
        int count=fx.WaterImpacts;
        bool skip=false;
        BallImpactEvent impact=default;
        void Observe(BallImpactEvent value) { if(value.Kind==BallImpactKind.Skip){skip=true;impact=value;} }
        ball.Contact+=Observe;
        try
        {
            if(!shooter.Interaction.TryShoot(21f,ShotType.Skip)) throw new Exception("Skip release");
            await Until(()=>skip);
            var lens=view.viewpoints[2];
            lens.position=impact.Position+goal.right*3f+Vector3.up*1.1f;
            lens.LookAt(impact.Position+goal.forward*.5f);
            await Awaitable.WaitForSecondsAsync(.075f);
            Capture("Skip");
            var gap=Vector3.Distance(fx.LastWaterImpactPoint,impact.Position);
            var message=$"Water event delta {fx.WaterImpacts-count}, incoming {impact.Incoming:F3}, outgoing {impact.Outgoing:F3}, effect gap {gap:F4}m, visible {fx.VisibleBallImpacts}";
            File.WriteAllText(Evidence+"Skip.txt",message);
            if(impact.Outgoing.y<=0 || gap>.02f || fx.WaterImpacts<=count || fx.VisibleBallImpacts==0)
                throw new Exception(message);
            await Awaitable.NextFrameAsync();
        }
        finally { ball.Contact-=Observe; }
    }

    sealed class EntryProbe : IDisposable
    {
        readonly Mesh baked = new Mesh();
        readonly List<Vector3> points = new List<Vector3>(15000);
        readonly Bounds[] decks;
        readonly PoolBounds pool = Find<PoolBounds>();
        readonly List<(object lane,SkinnedMeshRenderer skin)> lanes = new();
        readonly float[] deckMin = Enumerable.Repeat(100f,14).ToArray();
        readonly float[] ropeMin = Enumerable.Repeat(100f,14).ToArray();
        readonly float[] floorMin = Enumerable.Repeat(100f,14).ToArray();
        readonly string[] ropeDetails = new string[14];
        readonly string[] deckDetails = new string[14];
        readonly object aquatic;
        readonly float floor;
        float elapsed;
        int samples;
        public EntryProbe(PreMatchPresentation intro)
        {
            const System.Reflection.BindingFlags all = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var cast=intro.GetType().GetField("cast",all).GetValue(intro);
            aquatic=cast.GetType().GetProperty("Aquatic",all).GetValue(cast);
            floor=pool.Waterline-(float)aquatic.GetType().GetField("entryDepth",all).GetValue(aquatic);
            foreach(Array side in (Array)aquatic.GetType().GetField("lanes",all).GetValue(aquatic))
            foreach(var lane in side)
            {
                var actor=lane.GetType().GetField("Athlete").GetValue(lane);
                var root=(Transform)actor.GetType().GetField("Root").GetValue(actor);
                lanes.Add((lane,root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="AthleteBody")));
            }
            decks=Object.FindObjectsByType<MeshRenderer>().Where(r=>r.name.EndsWith("Non Slip Walking Deck")).Select(r=>r.bounds).ToArray();
        }
        public void SampleRoute()
        {
            // Fixed increments over the live cast remove screenshot and Editor frame jitter.
            var sample=aquatic.GetType().GetMethod("SampleEntry");
            float transit=(float)aquatic.GetType().GetProperty("TransitSeconds").GetValue(aquatic);
            for(int f=0;f<=426;f++)
            {
                elapsed=f/60f;
                sample.Invoke(aquatic,new object[]{elapsed+transit,elapsed+transit,1f/60f});
                Measure();
            }
            File.WriteAllLines(frames+"closest.txt",ropeDetails);
            File.WriteAllLines(frames+"deck.txt",deckDetails);
        }
        public void Measure()
        {
            samples++;
            Vector3 center=pool.transform.position;
            float width=pool.Width*.5f, height=pool.Waterline+.025f;
            for(int i=0;i<lanes.Count;i++)
            {
                var skin=lanes[i].skin;
                skin.BakeMesh(baked);
                baked.GetVertices(points);
                var matrix=skin.transform.localToWorldMatrix;
                foreach(var p in points)
                {
                    var world=matrix.MultiplyPoint3x4(p);
                    foreach(var deck in decks)
                        if(world.x>=deck.min.x && world.x<=deck.max.x && world.z>=deck.min.z && world.z<=deck.max.z)
                            if(world.y-deck.max.y<deckMin[i])
                            {
                                deckMin[i]=world.y-deck.max.y;
                                deckDetails[i]=$"{i} t={elapsed:F3} xyz={world:F3} lip={deck.min.x:F3}";
                            }
                    if(Mathf.Abs(world.z-center.z)>pool.Length*.5f) continue;
                    float side=Mathf.Abs(world.x-center.x)-width, up=world.y-height;
                    floorMin[i]=Mathf.Min(floorMin[i],world.y-floor);
                    float gap=Mathf.Sqrt(side*side+up*up)-.055f;
                    if(gap<ropeMin[i])
                    {
                        ropeMin[i]=gap;
                        ropeDetails[i]=$"{i} t={elapsed:F3} xyz={world:F3} offset={side:F3},{up:F3}";
                    }
                }
            }
        }
        public void Report(string label)
        {
            var rows=new List<string>{"slot,style,samples,deck_gap_m,rope_gap_m,impact,submerged,resurfaced,floor_gap_m"};
            for(int i=0;i<lanes.Count;i++)
            {
                var lane=lanes[i].lane;
                object Field(string key)=>lane.GetType().GetField(key)?.GetValue(lane);
                rows.Add(FormattableString.Invariant($"{i},{Field("Style")},{samples},{deckMin[i]:F4},{ropeMin[i]:F4},{Field("Splashed")},{Field("Bubbles")},{Field("Surfaced")},{floorMin[i]:F4}"));
            }
            File.WriteAllLines(Evidence+label+"-Entry.csv",rows);
        }
        public void Dispose()=>Object.Destroy(baked);
    }

    sealed class Probe
    {
        readonly RiggedSwimmerVisual visual;
        readonly Transform neck,head,collar,chest,arm,elbow,wrist,left,right;
        readonly Quaternion[] first=new Quaternion[6], last=new Quaternion[6];
        readonly float[] spread=new float[6], peak=new float[6];
        float low=100,high=-100,minHead=100,maxHead=-100,span,rise;
        int count;
        public Probe(RiggedSwimmerVisual skin)
        {
            visual=skin;
            Transform B(HumanBodyBones bone)=>skin.Animator.GetBoneTransform(bone);
            neck=B(HumanBodyBones.Neck);head=B(HumanBodyBones.Head);
            collar=B(HumanBodyBones.RightShoulder);chest=B(HumanBodyBones.UpperChest)??B(HumanBodyBones.Chest);
            arm=B(HumanBodyBones.RightUpperArm);elbow=B(HumanBodyBones.RightLowerArm);wrist=B(HumanBodyBones.RightHand);
            left=B(HumanBodyBones.LeftFoot);right=B(HumanBodyBones.RightFoot);
        }
        void Record(int i,Quaternion q)
        {
            if(count==0) first[i]=last[i]=q;
            spread[i]=Mathf.Max(spread[i],Quaternion.Angle(first[i],q));
            peak[i]=Mathf.Max(peak[i],Quaternion.Angle(last[i],q));
            last[i]=q;
        }
        public void Track(WaterInteractionEffects fx,float line)
        {
            Record(0,neck.rotation);Record(1,head.rotation);Record(2,collar.localRotation);
            Record(3,chest.rotation);Record(4,elbow.localRotation);Record(5,wrist.localRotation);
            float y=arm.position.y;
            low=Mathf.Min(low,y);high=Mathf.Max(high,y);
            minHead=Mathf.Min(minHead,head.position.y);maxHead=Mathf.Max(maxHead,head.position.y);
            span=Mathf.Max(span,Mathf.Abs(left.position.x-right.position.x));
            rise=Mathf.Max(rise,fx.VisualSurfaceHeight(arm.position)-line);
            count++;
        }
        public string Summary(bool sprint)
        {
            int shapes=visual.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r=>r.name=="AthleteBody").sharedMesh.blendShapeCount;
            return FormattableString.Invariant($"{visual.AppearanceId},{(sprint?"sprint":"normal")},{count},{visual.motor.Velocity.magnitude:F2},{spread[0]:F2},{spread[1]:F2},{spread[2]:F2},{spread[3]:F2},{(high-low)*1000:F2},{(maxHead-minHead)*1000:F2},{peak[4]:F2},{peak[5]:F2},{span*1000:F2},{shapes},{rise*1000:F2}");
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

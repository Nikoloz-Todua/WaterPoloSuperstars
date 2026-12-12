using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ProductionMotionVerification
{
    const string Evidence = "docs/Evidence/Milestone33A7A2/";
    const string Scratch = "Temp/Wps33A7A2/";
    sealed class MemoryProfile : IProfileRepository
    {
        string saved;
        public LocalProfile Load() => saved == null ? null : LocalProfileCodec.FromJson(saved);
        public void Save(LocalProfile profile) => saved = JsonUtility.ToJson(profile);
    }

    public static Task<string> Before() => Run("Before");
    public static Task<string> After() => Run("After");
    public static Task<string> MovingRecovery() => Run("MovingRecovery", true);
    public static Task<string> SwimCycles() => Run("SwimCycles", swimCycles: true);

    static async Task Until(Func<bool> ready, string label, float seconds = 25)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!ready() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
        if (!ready()) throw new InvalidOperationException(label);
    }

    static string Hash(string path)
    {
        if (!File.Exists(path)) return "";
        using var sha = SHA256.Create();
        using var stream = File.OpenRead(path);
        return Convert.ToBase64String(sha.ComputeHash(stream));
    }

    static async Task<string> Run(string label, bool movingRecovery = false, bool swimCycles = false)
    {
        Directory.CreateDirectory(Evidence);
        Directory.CreateDirectory(Scratch);
        await Until(() => Object.FindAnyObjectByType<HubView>()?.Page == "Lobby", "Boot reached lobby");
        var app = HubApplication.Instance;
        var original = app.Progression;
        string profile = Hash(HubApplication.SavePath), backup = Hash(HubApplication.SavePath + ".bak");
        var hub = Object.FindAnyObjectByType<HubView>();
        int frameRate = Application.targetFrameRate, vsync = QualitySettings.vSyncCount;
        var log = new List<string>();
        Camera camera = null;
        RenderTexture target = null;
        Texture2D image = null;
        try
        {
            app.UseVerificationProfile(new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions));
            hub.home.play.onClick.Invoke();
            await Until(() => hub.Page == "Play", "Play page");
            Object.FindObjectsByType<Button>().Single(b => b.name == "Mode_quick").onClick.Invoke();
            await Until(() => Object.FindAnyObjectByType<PreMatchPresentation>()?.Active == true, "Quick Match intro");
            var intro = Object.FindAnyObjectByType<PreMatchPresentation>();
            var arena = intro.gameObject.scene.name;
            if (arena != "OlympicMatchArena") throw new InvalidOperationException(arena);
            intro.SkipAll();
            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            var opening = new List<string>();
            float start = Time.realtimeSinceStartup;
            while ((!match.IsPlaying || match.AwaitingOpeningPossession) && Time.realtimeSinceStartup - start < 32f)
            {
                var competitionBall = Object.FindAnyObjectByType<BallController>();
                var activeRoster = Object.FindAnyObjectByType<PrototypeRoster>();
                string nearest = string.Join(" | ", activeRoster.FieldPlayers.OrderBy(p=>Vector3.Distance(p.Motor.Position, competitionBall.PhysicsPosition)).Take(2)
                    .Select(p=>$"{p.Team}/{p.CapNumber} at {p.Motor.Position:F2}, facing {p.Motor.Facing:F2}"));
                opening.Add($"{Time.time:F3} {match.Phase} loose {competitionBall.CanCollect} at {competitionBall.PhysicsPosition:F2} | {nearest}");
                await Awaitable.WaitForSecondsAsync(.25f);
            }
            File.WriteAllLines(Evidence+label+"-opening.txt",opening);
            if (!match.IsPlaying || match.AwaitingOpeningPossession) throw new InvalidOperationException($"Match ready, phase {match.Phase}");
            var roster = Object.FindAnyObjectByType<PrototypeRoster>();
            var ball = Object.FindAnyObjectByType<BallController>();
            var selection = Object.FindAnyObjectByType<PlayerSelection>();
            var player = roster.FieldPlayers.First(p => p.Team == selection.HumanTeam);
            var ai = roster.FieldPlayers.First(p => p.Team != player.Team);
            selection.Select(player);
            var rigs = roster.Members.Select(p => p.GetComponentInChildren<RiggedSwimmerVisual>()).ToArray();
            if (rigs.Length != 14 || roster.Members.Count(p => !p.IsFieldPlayer) != 2) throw new InvalidOperationException("Starter roster");
            var rig = player.GetComponentInChildren<RiggedSwimmerVisual>();
            var animator = rig.GetComponent<Animator>();
            log.Add($"Arena {arena}, {rigs.Length} rigs, {rigs.Count(r=>r.SupportsEvaluatedGrip)} evaluated grips, controller {animator.runtimeAnimatorController.name}, radius {ball.Radius:F3}, mass {ball.GetComponent<Rigidbody>().mass:F3}");
            using (var alloc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 1))
            using (var arm = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Animation, "Water Polo Arm Contact", 1))
            using (var anim = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Animation, "Animators.Update", 1))
            {
                var performance = new List<string>{"frame_ms,gc_bytes,arm_ns,animation_ns"};
                for (int i=0;i<180;i++)
                {
                    await Awaitable.NextFrameAsync();
                    performance.Add(FormattableString.Invariant($"{Time.unscaledDeltaTime*1000:F4},{alloc.LastValue},{(arm.Valid?arm.LastValue:-1)},{(anim.Valid?anim.LastValue:-1)}"));
                }
                File.WriteAllLines(Evidence+label+"-performance.csv",performance);
            }

            foreach (var p in roster.Members)
            {
                if (p.TryGetComponent<PrototypeSwimmerAI>(out var brain)) brain.enabled=false;
                if (p.TryGetComponent<SwimmerInput>(out var input)) input.enabled=false;
                p.Motor.ResetPose(new Vector3(p.Team==player.Team ? -6f : 6f,0f,p.CapNumber%7*2f-9f),Quaternion.identity);
            }

            Vector3 fixture = new Vector3(0f,0f,-5f);
            var samples = new List<string>{"scenario,frame,time,dt,rx,rz,facing_x,facing_z,ball_x,ball_y,ball_z,upper_step_deg,elbow_step_m,wrist_step_m,palm_gap_m,is_owner,neck_step_deg,head_step_deg,back_step_deg,collar_step_deg,knee_width_m,ankle_width_m,kick_height_delta_m"};
            QualitySettings.vSyncCount=0;
            Application.targetFrameRate=60;
            camera=new GameObject("Production motion evidence").AddComponent<Camera>();
            camera.CopyFrom(Camera.main);
            camera.enabled=false;
            camera.orthographic=true;
            camera.aspect=1.6f;
            camera.cullingMask &= ~(1<<5);
            target=new RenderTexture(480,300,24);
            camera.targetTexture=target;
            image=new Texture2D(480,300,TextureFormat.RGB24,false);
            var charge=player.GetComponent<ShotCharge>();
            var combat=player.GetComponent<SwimmerCombatActions>();
            var stamina=player.GetComponent<SwimmerStamina>();
            if (swimCycles)
            {
                ball.ResetForRestart(new Vector3(5,0,6));
                player.Motor.ResetPose(new Vector3(-2,0,-10),Quaternion.identity);
                stamina.ResetStamina();
                player.Motor.SetMoveInput(Vector2.up);
                await Sample(player,"crawl",95,true);
                float normalSpeed = player.Motor.Velocity.magnitude;
                stamina.RequestSprint(true);
                await Sample(player,"sprint",85,true);
                float sprintSpeed = player.Motor.Velocity.magnitude;
                if (!stamina.IsSprinting || sprintSpeed <= normalSpeed)
                    throw new InvalidOperationException("Expected a sustained sprint during the recorded cycle.");
                stamina.RequestSprint(false);
                player.Motor.SetMoveInput(Vector2.zero);
                await Sample(player,"tread",84,false);
                File.WriteAllLines(Evidence+label+"-motion.csv",samples);
                log.Add(FormattableString.Invariant($"Production crawl {normalSpeed:F2} m/s, sprint {sprintSpeed:F2} m/s, advancing crawl, sprint and upright cycles."));
                return string.Join("\n",log);
            }
            if (movingRecovery)
            {
                await Overshoot(false);
                await Overshoot(true);
                File.WriteAllLines(Evidence+label+"-motion.csv",samples);
                return string.Join("\n", log);
            }
            var pickupScenarios = new[] {("rear", Vector3.back, .47f), ("rear_diagonal", new Vector3(.5f,0f,-1f).normalized, .50f),
                ("left",Vector3.left,.42f), ("right",Vector3.right,.42f), ("front",Vector3.forward,.60f)};
            foreach(var (name,direction,distance) in pickupScenarios)
            {
                player.Motor.ResetPose(fixture,Quaternion.identity);
                ball.ResetForRestart(fixture+direction*distance);
                Vector3 originalPosition=ball.PhysicsPosition;
                bool claimed=player.Interaction.TryCollect();
                log.Add(FormattableString.Invariant($"Human {name} command {claimed}, immediate move {Vector3.Distance(originalPosition,ball.PhysicsPosition):F5} m"));
                await Sample(player, "pickup_"+name, 30, name=="rear" || name=="front");
                log.Add($"Human {name} owner after sequence {ball.Owner == player.Interaction}");
            }
            ai.Motor.ResetPose(fixture+Vector3.right*3,Quaternion.identity);
            ball.ResetForRestart(ai.Motor.Position-Vector3.forward*.45f);
            await Sample(ai,"ai_rear",24,false);
            log.Add($"Opponent automatic behind owner {ball.Owner==ai.Interaction}");
            ball.ResetForRestart(ai.Motor.Position+Vector3.forward*.55f);
            await Sample(ai,"ai_front",24,false);
            log.Add($"Opponent automatic front owner {ball.Owner==ai.Interaction}");
            ai.Motor.ResetPose(new Vector3(7,0,-7),Quaternion.identity);

            player.Motor.ResetPose(fixture,Quaternion.identity);
            ball.ResetForRestart(fixture+Vector3.forward*.6f);
            await Until(()=>ball.Owner==player.Interaction && !ball.IsGathering,"Field pickup settles");
            foreach(int rate in new[]{30,60,-1})
            {
                Application.targetFrameRate=rate;
                await Sample(player,"hold_"+rate,48,false);
                player.Motor.SetFacingDirection(Quaternion.AngleAxis(75,Vector3.up)*player.Motor.Facing);
                await Sample(player,"turn_"+rate,55,rate==60);
                player.Motor.ClearFacingDirection();
                if (!combat.BeginFake(camera)) throw new InvalidOperationException("Fake refused");
                await Sample(player,"fake_"+rate,rate<0?160:rate,rate==60);
                combat.EndFake(camera,true);
                await Sample(player,"settle_"+rate,12,false);
            }
            Application.targetFrameRate=60;
            if (!charge.BeginCharge()) throw new InvalidOperationException("Charge refused");
            await Sample(player,"charge",46,false);
            if (!charge.ReleaseCharge()) throw new InvalidOperationException("Release refused");
            await Sample(player,"shoot",60,false);
            log.Add($"Physical shot {ball.LastReleaser==player.Interaction && ball.ReleaseKind==BallReleaseKind.Shot}");
            ball.ResetForRestart(new Vector3(5,0,6));
            player.Motor.ResetPose(new Vector3(-2,0,-9),Quaternion.identity);
            player.Motor.SetMoveInput(Vector2.up);
            await Sample(player,"crawl",100,true);
            stamina.RequestSprint(true);
            await Sample(player,"sprint",75,true);
            stamina.RequestSprint(false);
            player.Motor.SetMoveInput(Vector2.zero);
            await Sample(player,"tread",80,false);
            File.WriteAllLines(Evidence+label+"-motion.csv",samples);

            async Task Overshoot(bool sprint)
            {
                player.Motor.ResetPose(fixture,Quaternion.identity);
                ball.ResetForRestart(new Vector3(5,0,6));
                player.Motor.SetMoveInput(Vector2.up);
                stamina.RequestSprint(sprint);
                string mode = sprint ? "sprint" : "swim";
                await Sample(player,"approach_"+mode,32,false);
                float speed = player.Motor.Velocity.magnitude;
                Vector3 behind = player.Motor.Position - player.Motor.Facing*.54f;
                ball.ResetForRestart(behind);
                if (player.Interaction.TryCollect()) throw new InvalidOperationException("Rear claim at "+mode+" speed.");
                await Sample(player,"overshoot_"+mode,12,false);
                if (ball.Owner != null) throw new InvalidOperationException("Rear ball acquired during "+mode+" overshoot.");

                stamina.RequestSprint(false);
                player.Motor.SetMoveInput(Vector2.zero);
                player.Motor.SetFacingDirection(behind-player.Motor.Position);
                await Sample(player,"turn_after_"+mode,38,false);
                if (ball.Owner == null)
                {
                    Vector3 steer=(ball.PhysicsPosition-player.Motor.Position).normalized;
                    player.Motor.SetMoveInput(new Vector2(steer.x,steer.z)*.65f);
                }
                await Until(()=>ball.Owner==player.Interaction,"Player regained the ball after turning",8f);
                player.Motor.StopMotion();
                await Sample(player,"secure_after_"+mode,30,false);
                log.Add(FormattableString.Invariant($"{mode} at {speed:F2} m/s rejected the rear claim, kept the sphere loose during forward motion and acquired after turning back."));
            }

            async Task Sample(SwimmerIdentity athlete, string scenario, int frames, bool capture)
            {
                var visual=athlete.GetComponentInChildren<RiggedSwimmerVisual>();
                var avatar=visual.GetComponent<Animator>();
                Transform Bone(HumanBodyBones bone)=>avatar.GetBoneTransform(bone);
                var chest=Bone(HumanBodyBones.UpperChest);
                var upper=Bone(HumanBodyBones.RightUpperArm);
                var elbow=Bone(HumanBodyBones.RightLowerArm);
                var wrist=Bone(HumanBodyBones.RightHand);
                var head=Bone(HumanBodyBones.Head);
                var neck=Bone(HumanBodyBones.Neck);
                var collar=Bone(HumanBodyBones.RightShoulder);
                var kneeA=Bone(HumanBodyBones.LeftLowerLeg);
                var kneeB=Bone(HumanBodyBones.RightLowerLeg);
                var ankleA=Bone(HumanBodyBones.LeftFoot);
                var ankleB=Bone(HumanBodyBones.RightFoot);
                Quaternion upperPrior=Quaternion.identity, neckPrior=Quaternion.identity, headPrior=Quaternion.identity, backPrior=Quaternion.identity, collarPrior=Quaternion.identity;
                Vector3 elbowPrior=default,wristPrior=default;
                string folder=Scratch+label+"-"+scenario;
                if(capture) Directory.CreateDirectory(folder);
                for(int i=0;i<frames;i++)
                {
                    await Awaitable.EndOfFrameAsync();
                    var root=athlete.transform;
                    Vector3 e=chest.InverseTransformPoint(elbow.position), w=chest.InverseTransformPoint(wrist.position);
                    Quaternion u=Quaternion.Inverse(chest.rotation)*upper.rotation;
                    Quaternion h=Quaternion.Inverse(root.rotation)*head.rotation, n=neck.localRotation, b=Quaternion.Inverse(root.rotation)*chest.rotation, c=collar.localRotation;
                    Vector3 pos=athlete.Motor.Position, facing=athlete.Motor.Facing, center=ball.PhysicsPosition;
                    if(i>0)
                        samples.Add(FormattableString.Invariant($"{scenario},{Time.frameCount},{Time.time:F5},{Time.unscaledDeltaTime:F5},{pos.x:F4},{pos.z:F4},{facing.x:F5},{facing.z:F5},{center.x:F4},{center.y:F4},{center.z:F4},{Quaternion.Angle(upperPrior,u):F4},{Vector3.Distance(elbowPrior,e):F5},{Vector3.Distance(wristPrior,w):F5},{Vector3.Distance(visual.EvaluatedPalm,center)-ball.Radius:F5},{ball.Owner==athlete.Interaction},{Quaternion.Angle(neckPrior,n):F4},{Quaternion.Angle(headPrior,h):F4},{Quaternion.Angle(backPrior,b):F4},{Quaternion.Angle(collarPrior,c):F4},{Mathf.Abs(Vector3.Dot(root.right,kneeA.position-kneeB.position)):F4},{Mathf.Abs(Vector3.Dot(root.right,ankleA.position-ankleB.position)):F4},{ankleA.position.y-ankleB.position.y:F4}"));
                    (upperPrior,neckPrior,headPrior,backPrior,collarPrior,elbowPrior,wristPrior)=(u,n,h,b,c,e,w);
                    if (capture)
                    {
                        bool swimming = scenario=="crawl" || scenario=="sprint";
                        Vector3 aim = swimming ? Vector3.Lerp(chest.position,(ankleA.position+ankleB.position)*.5f,.45f) :
                            Vector3.Lerp(upper.position,center,.48f);
                        Vector3 view = (root.right + root.forward*(swimming ? -1.25f : .45f)+Vector3.up*.45f).normalized;
                        camera.orthographicSize = swimming ? .82f : .53f;
                        camera.transform.SetPositionAndRotation(aim+view*3f,Quaternion.LookRotation(-view));
                        camera.Render();
                        var active=RenderTexture.active;
                        RenderTexture.active=target;
                        image.ReadPixels(new Rect(0,0,480,300),0,0,false);
                        RenderTexture.active=active;
                        File.WriteAllBytes($"{folder}/{i:D3}.jpg",image.EncodeToJPG(83));
                    }
                    await Awaitable.NextFrameAsync();
                }
            }
        }
        finally
        {
            Application.targetFrameRate=frameRate;
            QualitySettings.vSyncCount=vsync;
            if(camera!=null) Object.Destroy(camera.gameObject);
            if(image!=null) Object.Destroy(image);
            if(target!=null) {target.Release(); Object.Destroy(target);}
            if(Object.FindAnyObjectByType<PrototypeMatch>()!=null)
            {
                app.ReturnToLobby(true);
                await Until(()=> Object.FindAnyObjectByType<HubView>()?.Page=="Lobby","Return to lobby");
            }
            app.UseVerificationProfile(original);
            log.Add($"Profile and backup preserved {profile==Hash(HubApplication.SavePath) && backup==Hash(HubApplication.SavePath+".bak")}");
            File.WriteAllLines(Evidence+label+"-verification.txt",log);
        }
        return string.Join("\n",log);
    }
}

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using Unity.Profiling;
using Object = UnityEngine.Object;

public static class AthleteStudioGameplayVerification
{
    const string HistoricalEvidence = "docs/Evidence/Milestone33A4/";
    const string DynamicEvidence = "docs/Evidence/Milestone33A4B/";
    const string ArticulationEvidence = "docs/Evidence/Milestone33A4C/";
    static string Evidence = DynamicEvidence;
    const string Menu = "Tools/Water Polo/Test Lab/";
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    public static bool StartGripFixture() => EditorApplication.ExecuteMenuItem(
        NextGenerationAthleteSetup.Menu + "Pilot Ball Grip and Throwing");
    public static bool StartStealFixture() => EditorApplication.ExecuteMenuItem(Menu + "Fake and Steal/Practice Fake and Steal");
    public static bool StartKeeperFixture() => EditorApplication.ExecuteMenuItem(Menu + "Goalkeeper and Penalties/Keeper Save High");
    public static bool StartThrustFixture() => EditorApplication.ExecuteMenuItem(Menu + "Aquatic Transitions/Explosive Vertical Thrust");
    public static string MountSelected() => Mount(Find<PlayerSelection>().ActivePlayer).name;
    public static string MountOpposingKeeper()
    {
        var team = Find<PlayerSelection>().HumanTeam;
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team != team);
        return Mount(keeper.Identity).name;
    }
    public static Task<string> MovementBefore() => SwimTransitions("Before", true, HistoricalEvidence);
    public static Task<string> MovementAfter() => SwimTransitions("After", false);
    public static Task<string> DynamicMovementBefore() => SwimTransitions("Before", false, DynamicEvidence,
        AthleteStudioSetup.Folder + "/Studio Athlete 33A4.prefab");

    public static async Task<string> Articulation(int scenario)
    {
        var original = Evidence;
        Evidence = ArticulationEvidence;
        try
        {
            return await (scenario switch
            {
                0 => SwimTransitions("After", false, Evidence),
                1 => GripAndMovement(),
                2 => FakeAndSteal(),
                3 => Block(),
                4 => Keeper(),
                5 => Thrust(),
                _ => throw new ArgumentOutOfRangeException(nameof(scenario))
            });
        }
        finally { Evidence = original; }
    }

    static async Task<string> SwimTransitions(string label, bool baseline, string evidence = DynamicEvidence, string prefabPath = null)
    {
        var match = Find<PrototypeMatch>();
        var ball = Find<BallController>();
        var selection = Find<PlayerSelection>();
        await Until(() => match.IsPlaying && selection.ActivePlayer != null &&
            ball.Owner == selection.ActivePlayer.Interaction && !ball.IsGathering, 28f, "Grip fixture settle");
        var player = selection.ActivePlayer;
        var visual = Mount(player, baseline, prefabPath);
        var input = player.GetComponent<SwimmerInput>();
        var stamina = player.GetComponent<SwimmerStamina>();
        var origin = player.Motor.Position;
        Vector3 facing = player.Motor.Facing;
        var forward = new Vector2(facing.x, facing.z);
        var rows = new List<string>
        {
            "section,frame,time,frame_ms,locomotion,state,anim_phase,motor_speed,heading_deg,head_y,chest_y,hips_y,left_foot_y,right_foot_y,legs_us,flutter_us,GC_bytes,correctives_us,animator_us"
        };
        bool prior = input.enabled;
        var chest = visual.Animator.GetBoneTransform(HumanBodyBones.Chest);
        var hips = visual.Animator.GetBoneTransform(HumanBodyBones.Hips);
        using var leg = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Athlete Aquatic Legs");
        using var flutter = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "WaterPolo.AuthoredFlutter");
        using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        using var corrective = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Athlete Dynamic Correctives");
        using var animatorCost = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Animators.Update");
        string sequencePath = evidence + label + "-Live-Swim-Perf.csv";
        var data = new List<MovementSample>(1000);
        try
        {
            if (!baseline)
                Check(visual.Animator.runtimeAnimatorController.name == "Studio Swim", "Live candidate stroke override is active");
            input.enabled = false;
            stamina.RequestSprint(false);
            player.Motor.SetMoveInput(Vector2.zero);
            ball.ResetForRestart(origin - facing * 3.2f);
            await Sample("tread", .35f);
            player.Motor.SetMoveInput(forward);
            await Sample("tread-to-swim", .48f);
            Check(player.Motor.Velocity.magnitude > 2f && !player.Interaction.HasBall, "Free normal swimming advanced");
            await Sample("swim", .80f);
            await Screen(label + "-Live-Normal-Camera", evidence);
            stamina.RequestSprint(true);
            await Sample("swim-to-sprint", .46f);
            Check(visual.Locomotion > 1f && stamina.IsSprinting, "Sprint transition reached the sprint blend");
            await Sample("sprint", .62f);
            await Screen(label + "-Live-Sprint-Camera", evidence);
            stamina.RequestSprint(false);
            await Sample("sprint-to-swim", .45f);
            Check(!stamina.IsSprinting && visual.Locomotion <= 1.01f, "Sprint returns to normal swim");
            Vector3 side = Vector3.Cross(Vector3.up, facing).normalized;
            player.Motor.SetMoveInput(new Vector2(side.x, side.z));
            await Sample("directional-turn", .56f);
            float turn = Vector3.Angle(facing, player.Motor.Facing);
            Check(turn > 18f, $"Candidate turned with the motor ({turn:F1}°).");
            player.Motor.SetMoveInput(Vector2.zero);
            await Sample("decelerate", .42f);
            player.Motor.ResetPose(origin, Quaternion.LookRotation(facing));
            await Collect(player, ball);
            player.Motor.SetMoveInput(forward);
            stamina.RequestSprint(true);
            await Until(() => ball.IsDribbling && ball.Owner == player.Interaction, 2f, "Authoritative sprint dribble engaged");
            await Sample("sprint-dribble", .30f);
            Check(ball.IsDribbling && ball.Owner == player.Interaction, "Physical sprint dribble retains ownership");
            float lead = Vector3.Dot(ball.transform.position - visual.HeadPosition, player.Motor.Facing);
            Check(lead > 0f, $"Ball leads candidate head by {lead:F3} m.");
            stamina.RequestSprint(false);
            player.Motor.SetMoveInput(Vector2.zero);
            await Sample("dribble-to-gather", .72f);
            await Until(() => ball.Owner == player.Interaction && !ball.IsDribbling && !ball.IsGathering, 2f, "Automatic gather-to-hand");
            float grip = Vector3.Distance(ball.transform.position, visual.EvaluatedBallGrip);
            Check(grip < .035f, $"Gather returned to evaluated grip ({grip:F4} m).");
            string result = FormattableString.Invariant(
                $"{label}: upright tread, normal and sprint swimming, both blend directions, {turn:F1}° turn, deceleration, automatic pickup, physical sprint dribble with {lead:F3} m head clearance, and automatic gather with {grip:F4} m grip gap. {Find<PrototypeRoster>().Members.Count} arena athletes. Controller {visual.Animator.runtimeAnimatorController.name}.");
            File.WriteAllText(evidence + label + "-live-swim.txt", result);
            return result;
        }
        finally
        {
            foreach (var sample in data) rows.Add(sample.ToString());
            File.WriteAllLines(sequencePath, rows);
            stamina.RequestSprint(false);
            player.Motor.SetMoveInput(Vector2.zero);
            input.enabled = prior;
        }

        async Task Sample(string section, float duration)
        {
            float start = Time.realtimeSinceStartup;
            long priorFrame = Stopwatch.GetTimestamp();
            while (Time.realtimeSinceStartup < start + duration)
            {
                await Awaitable.EndOfFrameAsync();
                long stamp = Stopwatch.GetTimestamp();
                var state = visual.Animator.GetCurrentAnimatorStateInfo(0);
                float surface = visual.pool.Waterline;
                data.Add(new MovementSample
                {
                    Section = section, Frame = Time.frameCount, Time = Time.realtimeSinceStartup - start,
                    FrameMs = (stamp - priorFrame) * 1000d / Stopwatch.Frequency,
                    Move = visual.Locomotion, State = state.shortNameHash, Phase = state.normalizedTime,
                    Speed = player.Motor.Velocity.magnitude, Heading = Vector3.SignedAngle(facing, player.Motor.Facing, Vector3.up),
                    Head = visual.HeadPosition.y - surface, Chest = chest.position.y - surface, Hips = hips.position.y - surface,
                    LeftFoot = visual.LeftFoot.position.y - surface, RightFoot = visual.RightFoot.position.y - surface,
                    Legs = leg.Valid ? leg.LastValue / 1000f : 0f, Flutter = flutter.Valid ? flutter.LastValue / 1000f : 0f,
                    Gc = gc.Valid ? gc.LastValue : 0,
                    Correctives = corrective.Valid ? corrective.LastValue / 1000f : 0f,
                    Animator = animatorCost.Valid ? animatorCost.LastValue / 1000f : -1f
                });
                priorFrame = stamp;
                await Awaitable.NextFrameAsync();
            }
        }
    }

    public static async Task<string> WaterEvidence()
    {
        var match = Find<PrototypeMatch>();
        var selection = Find<PlayerSelection>();
        var ball = Find<BallController>();
        await Until(() => match.IsPlaying && selection.ActivePlayer != null &&
            ball.Owner == selection.ActivePlayer.Interaction, 20f, "Carry fixture ready");
        var player = selection.ActivePlayer;
        var visual = Mount(player);
        var input = player.GetComponent<SwimmerInput>();
        var stamina = player.GetComponent<SwimmerStamina>();
        var developerCamera = Find<ArenaDeveloperCamera>();
        int priorView = developerCamera.ViewIndex;
        bool priorInput = input.enabled;
        var origin = player.Motor.Position;
        var facing = player.Motor.Facing;
        var forward = new Vector2(facing.x, facing.z);
        try
        {
            input.enabled = false;
            ball.ResetForRestart(origin - facing * 3.2f);
            developerCamera.SetView(-1);
            player.Motor.SetMoveInput(forward);
            await Until(() => visual.Locomotion >= .98f, 2f, "Normal broadcast swim");
            await Seconds(.25f);
            Check(developerCamera.ViewIndex == -1 && developerCamera.broadcast.enabled, "Standard broadcast is running");
            await Screen("After-Live-Broadcast-Swim");
            await WaterViews(visual, player, "After-Live-Swim", .18f, false);
            player.Motor.ResetPose(origin, Quaternion.LookRotation(facing));
            player.Motor.SetMoveInput(forward);
            await Until(() => visual.Locomotion >= .98f, 2f, "Normal before blend sequence");
            await WaterViews(visual, player, "After-Live-Swim-To-Sprint", .135f, false,
                () => stamina.RequestSprint(true));
            await Until(() => stamina.IsSprinting && visual.Locomotion > 1.2f, 1f, "Sprint before underwater capture");
            await WaterViews(visual, player, "After-Live-Sprint", .13f, true);
            await Screen("After-Live-Broadcast-Sprint");
            return "Captured broadcast, above-water, side and rear underwater views while normal and sprint poses were advancing.";
        }
        finally
        {
            stamina.RequestSprint(false);
            player.Motor.SetMoveInput(Vector2.zero);
            input.enabled = priorInput;
            developerCamera.SetView(priorView);
        }
    }

    struct MovementSample
    {
        public string Section;
        public int Frame, State;
        public float Time, Move, Phase, Speed, Heading, Head, Chest, Hips, LeftFoot, RightFoot, Legs, Flutter, Correctives, Animator;
        public double FrameMs;
        public long Gc;

        public override string ToString() => FormattableString.Invariant(
            $"{Section},{Frame},{Time:F4},{FrameMs:F3},{Move:F3},{State},{Phase:F5},{Speed:F3},{Heading:F2},{Head:F4},{Chest:F4},{Hips:F4},{LeftFoot:F4},{RightFoot:F4},{Legs:F2},{Flutter:F2},{Gc},{Correctives:F2},{Animator:F2}");
    }

    static async Task WaterViews(RiggedSwimmerVisual visual, SwimmerIdentity player, string name,
        float sampleSeconds, bool sprint, Action afterFirstSample = null)
    {
        const int width = 384, height = 232, samples = 5;
        var camera = new GameObject("Swim evidence camera").AddComponent<Camera>();
        camera.CopyFrom(Camera.main);
        camera.enabled = false;
        var target = new RenderTexture(width, height, 24);
        camera.targetTexture = target;
        camera.aspect = (float)width / height;
        camera.orthographic = true;
        camera.orthographicSize = 1.08f;
        var image = new Texture2D(width * samples, height * 2, TextureFormat.RGB24, false);
        try
        {
            for (int sample = 0; sample < samples; sample++)
            {
                await Seconds(sampleSeconds);
                await Awaitable.EndOfFrameAsync();
                if (sprint) Check(visual.Locomotion > 1.10f, "Candidate is sprinting at every underwater capture.");
                var swimmer = player.transform;
                var aim = visual.Animator.GetBoneTransform(HumanBodyBones.Hips).position + swimmer.forward * .15f;
                for (int row = 0; row < 2; row++)
                {
                    Vector3 offset = row == 0 ? swimmer.right * 3f + Vector3.up * .32f
                        : sprint ? -swimmer.forward * 2.4f + swimmer.right * .5f - Vector3.up * .65f
                        : swimmer.right * 1.4f + Vector3.up * 3.4f;
                    camera.transform.SetPositionAndRotation(aim + offset, Quaternion.LookRotation(-offset));
                    camera.Render();
                    var active = RenderTexture.active;
                    RenderTexture.active = target;
                    image.ReadPixels(new Rect(0, 0, width, height), sample * width, (1 - row) * height, false);
                    RenderTexture.active = active;
                }
                if (sample == 0) afterFirstSample?.Invoke();
            }
            File.WriteAllBytes(Evidence + name + "-Water-Sequence.png", image.EncodeToPNG());
        }
        finally
        {
            Object.Destroy(image);
            Object.Destroy(camera.gameObject);
            target.Release();
            Object.Destroy(target);
        }
    }

    public static async Task<string> GripAndMovement()
    {
        var ball = Find<BallController>();
        var match = Find<PrototypeMatch>();
        var selection = Find<PlayerSelection>();
        await Until(() => match.IsPlaying && selection.ActivePlayer != null &&
            ball.Owner == selection.ActivePlayer.Interaction && !ball.IsGathering, 28f, "Grip fixture settle");
        var player = selection.ActivePlayer;
        var visual = Mount(player);
        var origin = player.Motor.Position;
        var facing = player.Motor.Facing;
        await Collect(player, ball);
        var report = "";
        int shots = 0, passes = 0;
        float releaseError = float.NaN;
        void Released(SwimmerBallInteraction source, BallReleaseKind kind)
        {
            if (source != player.Interaction) return;
            if (kind == BallReleaseKind.Pass) passes++;
            if (kind != BallReleaseKind.Shot) return;
            releaseError = Vector3.Distance(ball.ShotOrigin, visual.EvaluatedBallGrip);
            shots++;
        }
        ball.Released += Released;
        try
        {
            var charge = player.GetComponent<ShotCharge>();
            Check(charge.BeginCharge(), "Production charge");
            await Seconds(.46f);
            Check(ball.Owner == player.Interaction, "Physical possession maintained during charge");
            float gap = Vector3.Distance(visual.EvaluatedBallGrip, ball.transform.position);
            Check(gap < .035f, $"Evaluated grip gap {gap:F4} m");
            await Screen("Live-Candidate-Possession");
            Check(charge.ReleaseCharge(), "Production release accepted");
            await Until(() => shots == 1, 2f, "Authoritative physical shot");
            Check(releaseError < .025f, $"Release origin gap {releaseError:F4} m");
            player.Motor.ResetPose(origin, Quaternion.LookRotation(facing));
            await Collect(player, ball);
            Check(player.GetComponent<SwimmerPassing>().TryPass(), "Production pass");
            await Until(() => passes == 1, 2f, "Authoritative physical pass");
            report = FormattableString.Invariant($"Candidate pickup and settled ownership. Charged grip gap {gap:F4} m. One physical shot, release origin delta {releaseError:F4} m. One physical pass.");
            File.WriteAllText(Evidence + "live-grip-and-movement.txt", report);
        }
        finally { ball.Released -= Released; }

        var input = player.GetComponent<SwimmerInput>();
        var stamina = player.GetComponent<SwimmerStamina>();
        bool prior = input.enabled;
        try
        {
            input.enabled = false;
            player.Motor.SetMoveInput(new Vector2(facing.x, facing.z));
            await Seconds(.37f);
            float swimSpeed = player.Motor.Velocity.magnitude;
            Check(swimSpeed > .5f, "Normal physical movement");
            stamina.RequestSprint(true);
            await Until(() => visual.Locomotion > 1f, 2f, "Production sprint visual blend");
            float sprintBlend = visual.Locomotion;
            await Until(() => Vector3.Distance(origin, player.Motor.Position) > .8f, 1.2f,
                "Sprint advanced the original motor");
            float distance = Vector3.Distance(origin, player.Motor.Position);
            await Screen("Live-Candidate-Sprint");
            report += FormattableString.Invariant($" Normal swim {swimSpeed:F2} m/s, sprint locomotion {sprintBlend:F2}, travel {distance:F2} m.");
            File.WriteAllText(Evidence + "live-grip-and-movement.txt", report);
        }
        finally
        {
            player.Motor.SetMoveInput(Vector2.zero);
            stamina.RequestSprint(false);
            input.enabled = prior;
        }
        return report;
    }

    public static async Task<string> FakeAndSteal()
    {
        await Until(() => Milestone30BPreview.Active30KFixture == "FakeStealPractice", 28f, "Fake/steal fixture settle");
        var selection = Find<PlayerSelection>();
        var player = selection.ActivePlayer;
        var ball = Find<BallController>();
        var combat = player.GetComponent<SwimmerCombatActions>();
        var steal = player.GetComponent<SwimmerSteal>();
        Mount(player);
        await Collect(player, ball);
        var pump = typeof(SwimmerCombatActions).GetProperty("Pump", Private);
        var side = pump.PropertyType.GetField("Lateral", Private);
        float Lateral() => (float)side.GetValue(pump.GetValue(combat));
        var trigger = new object();
        float outward;
        try
        {
            Check(combat.BeginFake(trigger), "Candidate production fake");
            await Until(() => Lateral() > .94f, 1.2f, "Lateral fake reached outward apex");
            outward = player.transform.InverseTransformPoint(ball.transform.position).x;
            await Screen("Live-Candidate-Fake");
            Check(ball.Owner == player.Interaction, "Fake retains authoritative ball ownership");
        }
        finally { combat.EndFake(trigger, true); }
        var rival = Find<PrototypeRoster>().FieldPlayers.First(p =>
            p.Team != player.Team && p.FieldPosition == FieldPositionRole.CentreForward);
        var forward = player.Motor.Facing;
        var position = player.Motor.Position + forward * .90f + Vector3.Cross(Vector3.up, forward) * .22f;
        rival.Motor.ResetPose(position, Quaternion.LookRotation(-forward));
        ball.ResetForRestart(position - forward * .57f);
        Check(rival.Interaction.TryCollect(), "Opponent staged pickup");
        await Seconds(.54f);
        Check(combat.BeginChallenge(false), "Candidate production steal");
        await Until(() => steal.LastResult is StealResult.Success or StealResult.Dislodged, 1f, "Swept physical steal contact");
        Check(ball.Owner != rival.Interaction, "Physical steal changes ownership");
        await Screen("Live-Candidate-Steal");
        var result = FormattableString.Invariant($"Lateral fake outward position {outward:F3} m with unchanged ownership. Swept steal {steal.LastResult} changed ball ownership.");
        File.WriteAllText(Evidence + "live-fake-and-steal.txt", result);
        return result;
    }

    public static async Task<string> Keeper()
    {
        var selection = Find<PlayerSelection>();
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team != selection.HumanTeam);
        var visual = Mount(keeper.Identity);
        var match = Find<PrototypeMatch>();
        await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession && keeper.enabled, 30f, "Keeper fixture settle");
        var pool = Find<PoolBounds>();
        await Until(() => keeper.ThreateningShot || keeper.SaveAttempts > 0, 8f, "Incoming keeper threat");
        await ElevationSheet("Live-Keeper-Elevation", keeper.Identity.transform, visual.Animator, pool, .09f, 12);
        await Until(() => keeper.Deflections > 0 || keeper.Catches > 0, 8f, "Physical keeper contact");
        await Screen("Live-Candidate-Keeper");
        await Seconds(.45f);
        var result = $"Candidate keeper rig {visual.SupportsEvaluatedGrip}, save attempts {keeper.SaveAttempts}, catches {keeper.Catches}, deflections {keeper.Deflections}, score {match.BlueScore}-{match.WhiteScore}.";
        File.WriteAllText(Evidence + "live-keeper.txt", result);
        return result;
    }

    public static async Task<string> Block()
    {
        await Until(() => Milestone30BPreview.Active30KFixture == "FakeStealPractice", 25f, "Defense fixture");
        var player = Find<PlayerSelection>().ActivePlayer;
        var ball = Find<BallController>();
        var visual = Mount(player);
        var combat = player.GetComponent<SwimmerCombatActions>();
        var opponent = Find<PrototypeRoster>().FieldPlayers.First(p => p.Team != player.Team && p.EligibleForPlay);
        var forward = player.Motor.Facing;
        opponent.Motor.ResetPose(player.Motor.Position + forward * 2.7f, Quaternion.LookRotation(-forward));
        await Collect(opponent, ball);
        var trigger = new object();
        var pose = typeof(SwimmerCombatActions).GetMethod("BlockPose", Private);
        float Weight() => (float)pose.Invoke(combat, new object[] { Vector3.zero });
        Check(combat.BeginBlock(trigger), "Existing manual block command");
        var sheet = ElevationSheet("Live-Block-Elevation", player.transform, visual.Animator, Find<PoolBounds>(), .09f, 12);
        try
        {
            await Until(() => Weight() > .85f, .45f, "Existing high block weight");
            Check(ball.Owner == opponent.Interaction, "Block leaves the carrier's possession intact");
            await Seconds(.33f);
        }
        finally { combat.EndBlock(trigger); }
        await sheet;
        Check(Weight() < .01f, "Block recovered to ordinary tread");
        string result = "The manual block command reached full presentation weight, ownership remained with the opposing carrier, and block recovered to tread after release.";
        File.WriteAllText(Evidence + "live-block.txt", result);
        return result;
    }

    public static async Task<string> Thrust()
    {
        PreMatchPresentation intro = null;
        await Until(() => (intro = Find<PreMatchPresentation>()) != null && intro.Active && intro.CastCount > 0,
            14f, "Existing pool thrust fixture");
        var cast = typeof(PreMatchPresentation).GetField("cast", Private).GetValue(intro);
        var aquatic = cast.GetType().GetProperty("Aquatic").GetValue(cast);
        var feature = aquatic.GetType().GetField("feature", Private);
        var original = feature.GetValue(aquatic);
        var type = original.GetType();
        var player = (SwimmerIdentity)type.GetField("Identity").GetValue(original);
        var root = (Transform)type.GetField("Root").GetValue(original);
        var visual = Mount(player);
        var staging = new GameObject("Temporary fitted ceremony setup");
        staging.SetActive(false);
        staging.transform.SetParent(root.parent, false);
        staging.transform.position = (Vector3)type.GetField("Mark").GetValue(original);
        var candidate = Activator.CreateInstance(type, player, staging.transform, staging.transform,
            type.GetField("Entry").GetValue(original), false, null, true, 0);
        var candidateRoot = (Transform)type.GetField("Root").GetValue(candidate);
        foreach (var renderer in visual.GetComponentsInChildren<Renderer>()) renderer.forceRenderingOff = true;
        root.gameObject.SetActive(false);
        feature.SetValue(aquatic, candidate);
        staging.SetActive(true);
        var animator = candidateRoot.GetComponentInChildren<Animator>();
        Check(animator.GetComponent<AthleteLegPresentation>() != null, "Fitted ceremony cast uses the shared aquatic legs");
        var enter = typeof(PreMatchPresentation).GetMethod("Enter", Private);
        enter.Invoke(intro, new object[] { PreMatchStage.VerticalThrust });
        await Awaitable.EndOfFrameAsync();
        float baseline = candidateRoot.position.y;
        var capture = ElevationSheet("Live-Aquatic-Thrust", candidateRoot, animator, Find<PoolBounds>(), .16f, 12);
        float peak = baseline;
        try
        {
            while (!capture.IsCompleted)
            {
                await Awaitable.NextFrameAsync();
                peak = Mathf.Max(peak, candidateRoot.position.y);
            }
            await capture;
            Check(peak - baseline > .30f && Mathf.Abs(candidateRoot.position.y - baseline) < .10f,
                "Existing in-water elevation rose and recovered");
            string result = FormattableString.Invariant($"Fitted ceremony cast rose {peak - baseline:F3} m and recovered in the production pool. The original fixture drove the rise and timing.");
            File.WriteAllText(Evidence + "live-aquatic-thrust.txt", result);
            return result;
        }
        finally
        {
            feature.SetValue(aquatic, original);
            root.gameObject.SetActive(true);
            type.GetMethod("Dispose").Invoke(candidate, null);
            Object.Destroy(staging);
        }
    }

    static async Task ElevationSheet(string name, Transform root, Animator animator, PoolBounds pool, float interval, int samples)
    {
        const int width = 260, height = 228, columns = 6;
        int rows = Mathf.CeilToInt(samples / (float)columns);
        var camera = new GameObject("Aquatic evidence camera").AddComponent<Camera>();
        camera.CopyFrom(Camera.main);
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = 1.16f;
        camera.aspect = width / (float)height;
        var target = new RenderTexture(width, height, 24);
        camera.targetTexture = target;
        var image = new Texture2D(width * columns, height * rows, TextureFormat.RGB24, false);
        var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        var head = animator.GetBoneTransform(HumanBodyBones.Head);
        var left = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        var right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
        var trace = new List<string> { "frame,time,head_above_water,hips_above_water,foot_separation" };
        float start = Time.realtimeSinceStartup;
        try
        {
            for (int i = 0; i < samples; i++)
            {
                while (Time.realtimeSinceStartup - start < i * interval) await Awaitable.NextFrameAsync();
                await Awaitable.EndOfFrameAsync();
                float water = pool.Waterline;
                Vector3 aim = new Vector3(hips.position.x, water - .22f, hips.position.z);
                Vector3 offset = root.right * (i < columns ? 2.9f : -2.9f) + root.forward * 1.95f - Vector3.up * .38f;
                camera.transform.SetPositionAndRotation(aim + offset, Quaternion.LookRotation(-offset));
                camera.Render();
                var active = RenderTexture.active;
                RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, width, height), i % columns * width, (rows - 1 - i / columns) * height, false);
                RenderTexture.active = active;
                trace.Add(FormattableString.Invariant($"{Time.frameCount},{Time.realtimeSinceStartup - start:F3},{head.position.y - water:F3},{hips.position.y - water:F3},{Vector3.Distance(left.position, right.position):F3}"));
            }
            File.WriteAllBytes(Evidence + name + ".png", image.EncodeToPNG());
            File.WriteAllLines(Evidence + name + ".csv", trace);
        }
        finally
        {
            Object.Destroy(image);
            Object.Destroy(camera.gameObject);
            target.Release();
            Object.Destroy(target);
        }
    }

    static RiggedSwimmerVisual Mount(SwimmerIdentity player, bool baseline = false, string prefabPath = null)
    {
        Check(!HubMatchBridge.Active, "The candidate can only be mounted in the profile-free fixture.");
        var old = player.GetComponentInChildren<RiggedSwimmerVisual>();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath ?? (baseline
            ? AthleteStudioSetup.Folder + "/Studio Athlete.prefab" : AthleteStudioSetup.PrefabPath));
        var staging = new GameObject("Temporary rig setup");
        staging.SetActive(false);
        var candidate = Object.Instantiate(prefab, staging.transform);
        candidate.name = "Studio Candidate Live Fixture";
        var animator = candidate.GetComponent<Animator>();
        animator.runtimeAnimatorController = old.GetComponent<Animator>().runtimeAnimatorController;
        var visual = candidate.AddComponent<RiggedSwimmerVisual>();
        visual.identity = player;
        visual.motor = old.motor;
        visual.ball = old.ball;
        visual.match = old.match;
        visual.pool = old.pool;
        visual.water = old.water;
        visual.alignmentRoot = old.alignmentRoot == old.transform ? candidate.transform : old.alignmentRoot;
        visual.headHeight = old.headHeight;
        visual.useAuthoredWaterline = old.useAuthoredWaterline;
        visual.deckWalk = old.deckWalk;
        visual.UseRearLoadedGrip(true);
        visual.UsePilotSwimPose(true);
        candidate.GetComponent<AthleteStudioKit>().Bind(new AthleteTeamKit(AthleteKitColors.Source), !player.IsFieldPlayer, player.CapNumber);

        // Rebind only the existing presentation endpoint of this live instance.
        // The arena, motor, collider, swimmer identity, match and ball are unmodified.
        candidate.SetActive(false);
        candidate.transform.SetParent(old.transform.parent, false);
        candidate.transform.SetLocalPositionAndRotation(old.transform.localPosition, old.transform.localRotation);
        candidate.transform.localScale = old.transform.localScale;
        old.gameObject.SetActive(false);
        candidate.SetActive(true);
        Object.Destroy(staging);
        typeof(SwimmerBallInteraction).GetProperty("Visual", Private).SetValue(player.Interaction, visual);
        Check(visual.SupportsEvaluatedGrip, "The candidate uses the existing evaluated gameplay grip path");
        return visual;
    }

    static async Task Collect(SwimmerIdentity player, BallController ball)
    {
        ball.ResetForRestart(player.Motor.Position + player.Motor.Facing * .52f);
        Check(player.Interaction.TryCollect(), "Original physical pickup on native rig");
        await Until(() => ball.Owner == player.Interaction && !ball.IsGathering, 2f, "Ownership settled");
        await Seconds(.17f);
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static async Task Seconds(float time)
    {
        float until = Time.realtimeSinceStartup + time;
        while (Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
    }
    static async Task Until(Func<bool> test, float seconds, string description)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!test() && Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
        Check(test(), description);
    }
    static async Task Screen(string name, string evidence = null)
    {
        await Awaitable.EndOfFrameAsync();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes((evidence ?? Evidence) + name + ".png", image.EncodeToPNG());
        Object.Destroy(image);
    }
    static void Check(bool value, string description)
    {
        if (!value) throw new InvalidOperationException(description);
    }
}

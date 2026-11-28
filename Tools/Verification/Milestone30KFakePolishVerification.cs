using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public static class Milestone30KFakePolishVerification
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private static readonly PropertyInfo Pump = typeof(SwimmerCombatActions).GetProperty("Pump", Hidden);
    private static readonly FieldInfo Started = typeof(SwimmerCombatActions).GetField("fakeAt", Hidden);
    private static readonly FieldInfo Load = Pump.PropertyType.GetField("Load", Hidden);
    private static readonly FieldInfo Lateral = Pump.PropertyType.GetField("Lateral", Hidden);

    public static async Task<string> Run()
    {
        await Until(() => Milestone30BPreview.Active30KFixture == "Pump", 10f, "Pump lab did not stage.");
        Check(!HubMatchBridge.Active, "Hub sessions are outside this fixture.");
        var ball = Object.FindAnyObjectByType<BallController>();
        var selection = Object.FindAnyObjectByType<PlayerSelection>();
        var actor = selection.ActivePlayer;
        var visual = actor.GetComponentInChildren<RiggedSwimmerVisual>();
        var combat = actor.GetComponent<SwimmerCombatActions>();
        var time = ball.Match;
        var metrics = new Measurements(actor, visual, ball);
        Vector3 start = actor.Motor.Position;
        Quaternion facing = Quaternion.LookRotation(actor.Motor.Facing);
        int shots = ball.ShotSequence;
        await For(.23f);

        await Keys(Key.J);
        await For(.04f);
        await Keys();
        await Until(() => Pose(combat).load > .97f, .45f, "Short J tap did not lift the ball.");
        await WithPose(combat, metrics, .24f);
        await Until(() => Pose(combat).lateral > .93f, .29f, "Short tap missed the outward phase.");
        Capture("Tap-Out");
        await Until(() => Pose(combat).load > .97f && Pose(combat).lateral < .10f, .40f, "Short tap did not come inward.");
        metrics.Sample();
        Capture("Tap-In");
        await For(.66f);
        Check(Pose(combat).load == 0f && ball.ShotSequence == shots, "Tap continued or created a shot.");

        await Keys(Key.J);
        await Until(() => Pose(combat).load > .98f, .50f, "Held J did not lift.");
        float liveStart = Time.unscaledTime;
        float actionStart = (float)Started.GetValue(combat);
        string[] moves = new string[5];
        Vector2[] inputs = { Vector2.up, Vector2.down, Vector2.left, Vector2.right, Vector2.one.normalized };
        Key[][] movementKeys = { new[]{Key.W,Key.LeftShift}, new[]{Key.S}, new[]{Key.A}, new[]{Key.D}, new[]{Key.W,Key.D} };
        for (int i = 0; i < inputs.Length; i++)
        {
            Vector3 before = actor.Motor.Position;
            await Keys(new[] { Key.J }.Concat(movementKeys[i]).ToArray());
            await WithPose(combat, metrics, .84f);
            Vector2 world = time.GameplayView.ScreenToWorldMovement(inputs[i]);
            float progress = Vector3.Dot(actor.Motor.Position - before,new Vector3(world.x,0f,world.y).normalized);
            Check(progress > .32f, $"Movement {inputs[i]} only advanced {progress:F2} m.");
            moves[i] = progress.ToString("F2");
        }
        float clockwise = 0f, counterclockwise = 0f;
        foreach (var key in new[] { Key.W, Key.A, Key.S, Key.A, Key.W })
        {
            Vector3 forward = actor.transform.forward;
            await Keys(Key.J, Key.LeftAlt, key);
            await WithPose(combat, metrics, .47f);
            float yaw = Vector3.SignedAngle(forward, actor.transform.forward,Vector3.up);
            if (yaw > 0f) clockwise += yaw;
            else counterclockwise -= yaw;
        }
        Check(clockwise > 105f && counterclockwise > 105f, $"Turn totals were {clockwise:F0}° / {counterclockwise:F0}°.");
        float heldFor = Time.unscaledTime - liveStart;
        Check(heldFor >= 5f && (float)Started.GetValue(combat) == actionStart, "J did not keep one live gesture across the hold.");
        await Until(() => Pose(combat).lateral > .86f, .66f, "Outward phase vanished after turning.");
        Capture("Turn-Out");
        await Until(() => Pose(combat).lateral < .11f, .49f, "Inward phase vanished after turning.");
        Capture("Turn-In");
        await Keys();
        await For(.44f);
        Check(Pose(combat).load == 0f && ball.Owner == actor.Interaction, "Release did not end the held action.");
        Check(metrics.RealTravel > .20f && metrics.ForeAftTravel < metrics.RealTravel * .79f &&
            metrics.MaxGap < .012f && metrics.ForwardEdge < -.02f && metrics.HeadEdge < -.015f &&
            metrics.MaxElbow - metrics.MinElbow > 14f && metrics.MaxElbow < 166f && metrics.Peaks >= 6,
            metrics.ToString());

        var fake = Object.FindObjectsByType<GameplayActionButton>().Single(b => b.Action == MobileMatchAction.Fake);
        var stick = Object.FindAnyObjectByType<VirtualSwimJoystick>();
        var touchscreen = InputSystem.AddDevice<Touchscreen>();
        try
        {
            Vector2 fakePoint = RectTransformUtility.WorldToScreenPoint(null, fake.transform.position);
            Vector2 stickPoint = RectTransformUtility.WorldToScreenPoint(null, stick.transform.position) + Vector2.right * 24f;
            Vector3 before = actor.Motor.Position;
            Touch(touchscreen, 21, fakePoint, TouchPhase.Began);
            await Frame();
            await Until(() => Pose(combat).load == 1f, .65f, "Input System touch did not start FAKE.");
            Touch(touchscreen, 22, stickPoint, TouchPhase.Began);
            await WithPose(combat, metrics, .78f);
            Check(stick.Value.sqrMagnitude > .06f && Vector3.Distance(before,actor.Motor.Position) > .55f,
                "The second touch did not move the joystick and athlete during FAKE.");
            Touch(touchscreen,21,fakePoint,TouchPhase.Ended);
            Touch(touchscreen,22,stickPoint,TouchPhase.Ended);
            await For(.38f);
            Check(Pose(combat).load == 0f, "Touch Ended left FAKE active.");
            Touch(touchscreen, 23, fakePoint, TouchPhase.Began);
            await Until(() => Pose(combat).load > .35f,.45f,"Fresh touch did not rearm FAKE.");
            Touch(touchscreen,23,fakePoint,TouchPhase.Canceled);
            await For(.13f);
            Check(Pose(combat).load == 0f, "Touch Canceled continued the fake.");
        }
        finally { InputSystem.RemoveDevice(touchscreen); }

        StageOwner(ball, actor, start, facing);
        await For(.22f);
        int forwardKey = Enumerable.Range(0,4).OrderByDescending(i =>
        {
            Vector2 world = time.GameplayView.ScreenToWorldMovement(inputs[i]);
            return Vector3.Dot(new Vector3(world.x,0f,world.y),actor.Motor.Facing);
        }).First();
        Key travelKey = movementKeys[forwardKey][0];
        await Keys(travelKey,Key.LeftShift);
        await Until(() => ball.IsDribbling,.95f,"Ordinary sprint did not reach ball-leading carry.");
        await Keys(Key.J,travelKey,Key.LeftShift);
        await Until(() => !ball.IsDribbling && Pose(combat).load == 1f,.65f,"Fake did not gather an existing dribble.");
        await WithPose(combat,metrics,.66f);
        await Keys();

        StageOwner(ball, actor, start, facing);
        await For(.18f);
        await Keys(Key.J);
        await Until(() => Pose(combat).lateral > .65f,.76f,"Could not stage lateral phase before the shot.");
        await Keys(Key.J,Key.Space);
        await For(.04f);
        await Keys(Key.J);
        await Until(() => ball.HasPendingThrow,.16f,"Deliberate Space did not queue a throw.");
        var throwSeed = typeof(BallController).GetProperty("ThrowPump",Hidden).GetValue(ball);
        Check((float)Lateral.GetValue(throwSeed) > .22f,"The shot did not inherit the active lateral phase.");
        await Until(() => ball.LastReleaser == actor.Interaction && ball.ReleaseKind == BallReleaseKind.Shot,.65f,"No human shot followed the fake.");
        Check(ball.ShotSequence == shots + 1 && ball.LastReleaseSource == BallActionSource.HumanInput,"Shot authority or release count differed.");
        await Keys();
        StageOwner(ball, actor, start, facing);
        await For(.20f);
        await Keys(Key.J);
        await Until(() => Pose(combat).lateral > .65f,.75f,"Could not stage lateral phase before the pass.");
        await Keys(Key.J,Key.B);
        await Until(() => ball.LastReleaser == actor.Interaction && ball.ReleaseKind == BallReleaseKind.Pass,.96f,"No human pass followed the fake.");
        Check(ball.LastReleaseSource == BallActionSource.HumanInput,"The pass lost its human authority.");
        await Keys();
        StageOwner(ball, actor, start, facing);
        await For(.18f);
        await Keys(Key.J);
        await Until(() => Pose(combat).lateral > .65f,.75f,"Could not stage possession loss during the fake.");
        var opponent = Object.FindAnyObjectByType<PrototypeRoster>().FieldPlayers.First(p => p.Team != actor.Team);
        StageOwner(ball, opponent, opponent.Motor.Position,Quaternion.LookRotation(opponent.Motor.Facing));
        Check(Pose(combat).load == 0f && ball.Owner == opponent.Interaction,"Possession loss did not clear the fake immediately.");
        StageOwner(ball, actor, start, facing);
        await For(.25f);
        Check(Pose(combat).load == 0f, "The old key hold restarted the fake after possession returned.");
        await Keys();
        return $"Hold {heldFor:F2}s, signed turns {clockwise:F0}°/{counterclockwise:F0}°, movement {string.Join("/",moves)} m. {metrics} Tap, release, concurrent Input System touches, touch cancel, moving dribble gather, fake-to-shot/pass and possession loss passed.";
    }

    private sealed class Measurements
    {
        private readonly SwimmerIdentity actor;
        private readonly RiggedSwimmerVisual visual;
        private readonly BallController ball;
        private readonly Transform upper, elbow, wrist, head;
        private readonly Quaternion headFrame;
        private float minX = 10f, maxX = -10f, minZ = 10f, maxZ = -10f;
        private float priorX = float.NaN, turnSign;
        public float MaxGap, ForwardEdge = -10f, HeadEdge = -10f, MinElbow = 180f, MaxElbow;
        public int Peaks;
        public float RealTravel => maxX - minX;
        public float ForeAftTravel => maxZ - minZ;
        public Measurements(SwimmerIdentity actor, RiggedSwimmerVisual visual, BallController ball)
        {
            this.actor = actor; this.visual = visual; this.ball = ball;
            upper = visual.Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            elbow = visual.Animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            wrist = visual.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            head = visual.Animator.GetBoneTransform(HumanBodyBones.Head);
            var pose = typeof(RiggedSwimmerVisual).GetField("evaluatedPose",Hidden).GetValue(visual);
            headFrame = (Quaternion)pose.GetType().GetField("headFrame",Hidden).GetValue(pose);
        }
        public void Sample()
        {
            Check(ball.Owner == actor.Interaction && !ball.IsDribbling &&
                !actor.GetComponent<SwimmerStamina>().IsSprinting, "Fake lost possession or entered freestyle/sprint.");
            Vector3 origin = ball.transform.position - visual.HeadPosition;
            Vector3 facing = actor.transform.forward;
            float x = Vector3.Dot(origin,actor.transform.right);
            float z = Vector3.Dot(origin,facing);
            if (!float.IsNaN(priorX) && Mathf.Abs(x - priorX) > .002f)
            {
                float travel = Mathf.Sign(x - priorX);
                if (travel < 0f && turnSign > 0f && priorX > .60f) Peaks++;
                turnSign = travel;
            }
            priorX = x;
            minX = Mathf.Min(minX,x); maxX = Mathf.Max(maxX,x);
            minZ = Mathf.Min(minZ,z); maxZ = Mathf.Max(maxZ,z);
            MaxGap = Mathf.Max(MaxGap,Vector3.Distance(ball.transform.position,visual.EvaluatedBallGrip));
            ForwardEdge = Mathf.Max(ForwardEdge,z + ball.Radius);
            HeadEdge = Mathf.Max(HeadEdge,Vector3.Dot(origin,head.rotation * headFrame * Vector3.forward) + ball.Radius);
            float angle = Vector3.Angle(upper.position - elbow.position,wrist.position - elbow.position);
            MinElbow = Mathf.Min(MinElbow,angle);
            MaxElbow = Mathf.Max(MaxElbow,angle);
        }
        public override string ToString() =>
            $"Lateral {RealTravel:F3} m, fore/aft {ForeAftTravel:F3} m, forward sphere edges {ForwardEdge:F3}/{HeadEdge:F3} m, grip {MaxGap:F3} m, elbow {MinElbow:F0}–{MaxElbow:F0}°, motion peaks {Peaks}.";
    }

    private static (float load, float lateral) Pose(SwimmerCombatActions combat)
    {
        object pose = Pump.GetValue(combat);
        return ((float)Load.GetValue(pose),(float)Lateral.GetValue(pose));
    }
    private static void StageOwner(BallController ball, SwimmerIdentity actor, Vector3 position, Quaternion facing)
    {
        actor.Motor.ResetPose(position,facing);
        ball.ResetForRestart(position + (facing * Vector3.forward) * .57f);
        Check(actor.Interaction.TryCollect(), "Could not stage real ball acquisition.");
    }
    private static void Touch(Touchscreen screen, int id, Vector2 point, TouchPhase phase) =>
        InputSystem.QueueStateEvent(screen,new TouchState { touchId = id, position = point, phase = phase, pressure = 1f });
    private static async Task Keys(params Key[] keys)
    {
        InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(keys));
        await Frame();
    }
    private static async Task Frame() { await Awaitable.NextFrameAsync(); await Awaitable.EndOfFrameAsync(); }
    private static async Task For(float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end) await Frame();
    }
    private static async Task WithPose(SwimmerCombatActions combat, Measurements metrics, float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end)
        {
            Check(Pose(combat).load > .97f,"The rear load dropped during a held input.");
            metrics.Sample();
            await Frame();
        }
    }
    private static async Task Until(Func<bool> ready, float seconds, string error)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!ready())
        {
            Check(Application.isPlaying && Time.realtimeSinceStartup < end,error);
            await Frame();
        }
    }
    private static void Capture(string name)
    {
        Directory.CreateDirectory("Logs/Milestone30KFakePolish");
        var view = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes($"Logs/Milestone30KFakePolish/{name}.jpg",view.EncodeToJPG(90)); }
        finally { Object.Destroy(view); }
    }
    private static void Check(bool value,string error) { if (!value) throw new InvalidOperationException(error); }
}

using System;
using System.Collections.Generic;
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
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

public static class Milestone30KVerification
{
    private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    private static BallController Ball => Object.FindAnyObjectByType<BallController>();
    private static PlayerSelection Selection => Object.FindAnyObjectByType<PlayerSelection>();

    public static async Task<string> Run(string fixture)
    {
        Require(Application.isPlaying && !HubMatchBridge.Active, "Start an isolated 30K Test Lab fixture first.");
        await Wait(() => Milestone30BPreview.Active30KFixture != null, 12f);
        await Frame();
        return fixture switch
        {
            "Controls" => await Controls(),
            "Pump" => await Pump(false),
            "PumpPass" => await Pump(true),
            "Keeper" => await Keeper(),
            "Steal" => await Challenge(false, false),
            "Protected" => await Challenge(false, true),
            "Foul" => await Challenge(true, false),
            "Block" => await ManualBlock(),
            "BlockMiss" => await ManualBlock(true),
            "Centre" => await Centre(),
            "Catch" => await CatchAndShoot(),
            "Interception" => await Interception(),
            "DefenderPump" => await DefenderPump(),
            "Lean" => await Lean(),
            _ => throw new ArgumentOutOfRangeException(nameof(fixture))
        };
    }

    private static async Task<string> Controls()
    {
        var hud = Object.FindAnyObjectByType<MobileMatchControls>();
        var original = Selection.ActivePlayer;
        var opponent = Object.FindAnyObjectByType<PrototypeRoster>().FieldPlayers.First(p => p.Team != original.Team &&
            p.FieldPosition == FieldPositionRole.CentreForward);
        var layout = (GameplayActionButton[])typeof(MobileMatchControls).GetField("buttons", Private).GetValue(hud);
        var joystick = Object.FindAnyObjectByType<VirtualSwimJoystick>();
        var shoot = layout[0];
        var sprint = layout[3];
        await Wait(() => shoot.Available);
        Require(layout.Select(b => b.Action).SequenceEqual(new [] { MobileMatchAction.Shoot, MobileMatchAction.Pass,
            MobileMatchAction.Fake, MobileMatchAction.Sprint }), "Attack slots do not match.");
        await Awaitable.WaitForSecondsAsync(1.6f);
        CheckBounds(layout, new Rect(0,0,Screen.width,Screen.height));
        await Capture("Attack-HUD");
        await VerifyLandscapeSizes(layout, hud);
        var centres = layout.Select(b => b.transform.position).ToArray();

        var move = Pointer(joystick.gameObject, 12);
        move.position += Vector2.left * Screen.height * .055f;
        ExecuteEvents.Execute(joystick.gameObject, move, ExecuteEvents.pointerDownHandler);
        var sprintEvent = Press(sprint, 13);
        var shot = Press(shoot, 14);
        await Frame();
        Require(joystick.Value.sqrMagnitude > .1f && hud.SprintHeld && original.GetComponent<ShotCharge>().IsCharging,
            "Independent joystick, sprint and charge pointers did not stay active.");
        int releases = 0;
        void Released(SwimmerBallInteraction _, BallReleaseKind __) => releases++;
        Ball.Released += Released;
        try
        {
            StagePossession(opponent);
            await Wait(() => !hud.Attacking && shoot.Action == MobileMatchAction.Foul);
            ExecuteEvents.Execute(shoot.gameObject, shot, ExecuteEvents.pointerUpHandler);
            Require(!original.GetComponent<ShotCharge>().IsCharging && !Ball.HasPendingThrow && releases == 0 &&
                hud.SprintHeld && Ball.Match.IsPlaying, "Held shot became a foul, release or lost the independent sprint.");
            Require(layout.Select(b => b.Action).SequenceEqual(new [] { MobileMatchAction.Foul, MobileMatchAction.Steal,
                MobileMatchAction.Block, MobileMatchAction.Sprint }) && layout.Select(b => b.transform.position).SequenceEqual(centres),
                "Defense slots or centers changed.");
            ExecuteEvents.Execute(sprint.gameObject, sprintEvent, ExecuteEvents.pointerUpHandler);
            ExecuteEvents.Execute(joystick.gameObject, move, ExecuteEvents.pointerUpHandler);
            await Awaitable.WaitForSecondsAsync(.20f);
            await Capture("Defense-HUD");
            StagePossession(original);
            await Wait(() => shoot.Action == MobileMatchAction.Shoot && shoot.Available);
            var lob = Press(shoot, 15);
            lob.position += Vector2.up * Screen.height * .12f;
            ExecuteEvents.Execute(shoot.gameObject, lob, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(shoot.gameObject, lob, ExecuteEvents.pointerUpHandler);
            await Wait(() => Ball.ReleaseKind == BallReleaseKind.Lob);
            Require(releases == 1, "Lob swipe also released a normal shot.");
            var before = Selection.ActivePlayer;
            var neutral = Pointer(joystick.gameObject, 16);
            ExecuteEvents.Execute(joystick.gameObject, neutral, ExecuteEvents.pointerDownHandler);
            ExecuteEvents.Execute(joystick.gameObject, neutral, ExecuteEvents.pointerUpHandler);
            Require(Selection.ActivePlayer != before, "Joystick center tap did not engage manual switching.");
        }
        finally { Ball.Released -= Released; }
        return $"Both modes share four non-overlapping rendered buttons at {Screen.width} x {Screen.height}. 16:9 and 20:9 with inset safe areas fit. Pointer charge canceled across ownership change. Sprint persisted. Swipe released one lob. Neutral tap switched.";
    }

    private static void CheckBounds(IEnumerable<GameplayActionButton> layout, Rect safe)
    {
        var corners = new Vector3[4];
        var hitboxes = new List<Rect>();
        foreach (var button in layout)
        {
            ((RectTransform)button.transform).GetWorldCorners(corners);
            var rect = Rect.MinMaxRect(corners[0].x,corners[0].y,corners[2].x,corners[2].y);
            Require(safe.Contains(corners[0]) && safe.Contains(corners[2]) &&
                button.TryGetComponent<CanvasRenderer>(out _) && hitboxes.All(h => !h.Overlaps(rect)),
                "An action target overlaps another target, exceeds the safe area or has no renderer.");
            hitboxes.Add(rect);
        }
    }

    private static async Task VerifyLandscapeSizes(GameplayActionButton[] layout, MobileMatchControls hud)
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var assembly = typeof(EditorWindow).Assembly;
        var type = assembly.GetType("UnityEditor.GameView");
        var window = EditorWindow.GetWindow(type);
        var selected = type.GetProperty("selectedSizeIndex", flags);
        int previous = (int)selected.GetValue(window);
        var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
        var sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance", flags).GetValue(null);
        var group = sizesType.GetMethod("GetGroup",flags).Invoke(sizes, new[] { type.GetProperty("currentSizeGroupType",flags).GetValue(window) });
        var groupType = group.GetType();
        var added = new List<int>();
        var safe = hud.transform.Find("MatchSafeArea").GetComponent<SafeAreaLayout>();
        safe.enabled = false;
        try
        {
            foreach (int width in new[] { 1920, 2400 })
            {
                var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), new object[] {
                    Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"), width,1080,"30K temporary size" });
                groupType.GetMethod("AddCustomSize").Invoke(group, new[] { size });
                int index = (int)groupType.GetMethod("GetTotalCount").Invoke(group,null) - 1;
                added.Add(index);
                selected.SetValue(window,index);
                window.Repaint();
                await Wait(() => Screen.width == width && Screen.height == 1080);
                var inset = new Rect(78,27,width-160,1014);
                safe.Apply(inset,new Vector2(width,1080));
                Canvas.ForceUpdateCanvases();
                CheckBounds(layout,inset);
            }
        }
        finally
        {
            selected.SetValue(window,previous);
            for (int i = added.Count - 1; i >= 0; i--)
                groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[] { added[i] });
            safe.enabled = true;
            window.Repaint();
        }
        await Awaitable.WaitForSecondsAsync(.20f);
    }

    private static async Task<string> Pump(bool pass)
    {
        var carrier = Selection.ActivePlayer;
        var visual = carrier.GetComponentInChildren<RiggedSwimmerVisual>();
        var upper = visual.Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var elbow = visual.Animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        var chest = visual.Animator.GetBoneTransform(HumanBodyBones.Chest);
        var ball = Ball;
        await Awaitable.WaitForSecondsAsync(.18f);
        float headStart = visual.HeadPosition.y;
        int shotBefore = ball.ShotSequence;
        await SetKeys(Key.J);
        await Awaitable.WaitForSecondsAsync(.18f);
        var upperStart = upper.rotation;
        var elbowStart = elbow.position;
        var chestStart = chest.rotation;
        if (!pass) await Capture("Pump-Load");
        float started = Time.unscaledTime;
        bool peakCaptured = false;
        float error = 0f, arm = 0f, elbowTravel = 0f, torso = 0f, lift = 0f, clearance = 2f;
        while (Time.unscaledTime - started < .21f)
        {
            await Awaitable.EndOfFrameAsync();
            error = Mathf.Max(error, (ball.transform.position - visual.EvaluatedBallGrip).magnitude);
            arm = Mathf.Max(arm, Quaternion.Angle(upperStart, upper.rotation));
            elbowTravel = Mathf.Max(elbowTravel, (elbow.position - elbowStart).magnitude);
            torso = Mathf.Max(torso, Quaternion.Angle(chestStart, chest.rotation));
            lift = Mathf.Max(lift, visual.HeadPosition.y - headStart);
            clearance = Mathf.Min(clearance, Vector3.Distance(ball.transform.position, visual.HeadPosition));
            Require(ball.Owner == carrier.Interaction && ball.ShotSequence == shotBefore, "Fake released or lost possession.");
            if (!pass && !peakCaptured && Time.unscaledTime - started >= .15f)
            {
                WriteCapture("Pump-Drive");
                peakCaptured = true;
            }
        }
        Require(error < .025f && elbowTravel > .055f && arm > 12f && torso > 8f && lift > .12f && clearance > .23f,
            $"Pump result grip {error:F3}, arm {arm:F1}, elbow {elbowTravel:F3}, torso {torso:F1}, rise {lift:F3}, clearance {clearance:F3}.");
        if (!pass)
        {
            await Awaitable.WaitForSecondsAsync(.18f);
            await Capture("Pump-Recover");
            await Awaitable.WaitForSecondsAsync(.37f);
            Require(ball.Owner == carrier.Interaction && ball.ShotSequence == shotBefore, "Repeated fake released the ball.");
            await SetKeys(Key.J, Key.Space);
            await Capture("Fake-Shot-Blend");
            await Awaitable.WaitForSecondsAsync(.55f);
            await SetKeys();
        }
        else await SetKeys(Key.B);
        await Wait(() => ball.LastReleaser == carrier.Interaction &&
            ball.ReleaseKind == (pass ? BallReleaseKind.Pass : BallReleaseKind.Shot));
        if (!pass) await Capture("Fake-Shot-Release");
        await SetKeys();
        Require(ball.LastReleaseSource == BallActionSource.HumanInput &&
            (pass || ball.ShotSequence == shotBefore + 1 && ball.CurrentShot == ShotType.Powerful),
            "Deliberate follow-up did not use the expected human release.");
        return $"Grip error {error:F3} m, elbow travel {elbowTravel:F2} m, upper arm {arm:F0}°, torso {torso:F0}°, lift {lift:F2} m, head clearance {clearance:F2} m. Human {ball.ReleaseKind} released once.";
    }

    private static async Task<string> Keeper()
    {
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.enabled);
        await Awaitable.WaitForSecondsAsync(.15f);
        await SetKeys(Key.J);
        await Wait(() => keeper.ReactingToPreparation, .9f);
        await Capture("Goalkeeper-Fake-Reaction");
        Require(Ball.Owner == Selection.ActivePlayer.Interaction && keeper.SaveAttempts == 0 &&
            !keeper.ThreateningShot, "Preparation was treated as an airborne shot.");
        await SetKeys();
        await Wait(() => !keeper.ReactingToPreparation, 1f);
        typeof(PrototypeGoalkeeper).GetField("saveChance", Private).SetValue(keeper, 1f);
        await Awaitable.WaitForSecondsAsync(2.2f);
        await Tap(Key.J);
        bool reacted = false;
        float deadline = Time.unscaledTime + .9f;
        while (Time.unscaledTime < deadline)
        {
            reacted |= keeper.ReactingToPreparation;
            await Awaitable.NextFrameAsync();
        }
        Require(!reacted && keeper.SaveAttempts == 0, "The disciplined keeper committed to the same preparation.");
        return "Keeper anticipated the first credible fake while the ball stayed held. High-patience tuning observed the same preparation without commitment.";
    }

    private static async Task<string> Challenge(bool foul, bool protectedBall)
    {
        var ball = Ball;
        var original = ball.Owner;
        var player = Selection.ActivePlayer;
        await Awaitable.WaitForSecondsAsync(1.08f);
        var combat = player.GetComponent<SwimmerCombatActions>();
        var visual = player.GetComponentInChildren<RiggedSwimmerVisual>();
        var reach = typeof(SwimmerCombatActions).GetMethod("ReachPose",Private);
        float closest = 3f;
        bool ordinary = false;
        void Decided(RefereeEvent call) => ordinary |= call.Decision == RefereeDecision.Ordinary &&
            call.Contact == IllegalContact.Push && call.Player == player;
        ball.Match.Rules.Decided += Decided;
        try
        {
            await Tap(foul ? Key.H : Key.F);
            float end = Time.unscaledTime + .40f;
            while (Time.unscaledTime < end && !ordinary)
            {
                if (foul)
                {
                    var args = new object[] { Vector3.zero };
                    if ((float)reach.Invoke(combat,args) > .45f)
                        closest = Mathf.Min(closest, Vector3.Distance(visual.EvaluatedPalm,(Vector3)args[0]));
                }
                await Frame();
            }
        }
        finally { ball.Match.Rules.Decided -= Decided; }
        if (protectedBall) Require(ball.Owner == original && ball.Match.IsPlaying, "Shielded carrier lost the ball or drew a false whistle.");
        else if (foul) Require(ordinary,
            $"Close push did not enter the authorized ordinary restart. Phase {ball.Match.Phase}, owner {ball.Owner?.name}, palm gap {closest:F3} m.");
        else Require(ball.Owner == player.Interaction, $"Exposed ball was not won. Last result {player.GetComponent<SwimmerSteal>().LastResult}.");
        return foul ? "Contact awarded an ordinary free throw." : protectedBall ? "Shielded possession survived a reach." : "Exposed ball changed owner after evaluated reach.";
    }

    private static async Task<string> ManualBlock(bool mistimed = false)
    {
        var ball = Ball;
        var visual = Selection.ActivePlayer.GetComponentInChildren<RiggedSwimmerVisual>();
        var weight = typeof(RiggedSwimmerVisual).GetField("blockWeight", Private);
        var hand = typeof(RiggedSwimmerVisual).GetField("fieldPalm", Private);
        await Awaitable.WaitForSecondsAsync(1.55f);
        if (!mistimed) await Capture("Block-Neutral");
        await SetKeys(Key.K);
        await Wait(() => (float)weight.GetValue(visual) > .94f);
        if (!mistimed) await Capture("Block-Raised");
        Vector3 palm = (Vector3)hand.GetValue(visual);
        if (mistimed)
        {
            await SetKeys();
            await Wait(() => (float)weight.GetValue(visual) < .02f);
        }
        await SetKeys(mistimed ? new[] { Key.T } : new[] { Key.K, Key.T });
        await Wait(() => ball.IsAirborne && ball.IsScoringShot);
        if (!mistimed) palm = (Vector3)hand.GetValue(visual);
        Vector3 toward = -Selection.ActivePlayer.Motor.Facing;
        MethodInfo flight = typeof(BallController).GetMethod("BeginFlight", Private);
        // Feed a short incoming segment down the staged shot's lane, preserving its real release attribution.
        flight.Invoke(ball, new object[] { palm - toward * .73f, toward * 13f });
        using var detector = new BlockDetector(ball);
        if (mistimed)
        {
            await Awaitable.WaitForSecondsAsync(.35f);
            await SetKeys();
            Require(!detector.Contact, "The raised-palm segment was deflected after full recovery.");
            return "The same elevated test lane passed without palm contact after complete block recovery.";
        }
        await Wait(() => detector.Contact, .7f);
        await SetKeys();
        await Wait(() => (float)weight.GetValue(visual) < .02f);
        await Capture("Block-Recover");
        return "A timed one-arm posture deflected the staged physical shot segment. Release lowered the arm.";
    }

    private sealed class BlockDetector : IDisposable
    {
        private readonly BallController ball;
        public bool Contact { get; private set; }
        public BlockDetector(BallController value) { ball = value; ball.Contact += Handle; }
        private void Handle(BallImpactEvent impact) { if (impact.Kind == BallImpactKind.Save) Contact = true; }
        public void Dispose() => ball.Contact -= Handle;
    }

    private static async Task<string> Centre()
    {
        var team = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == Selection.HumanTeam);
        var defender = team.Roster.FieldPlayers.Single(p => p.Team == team.Team && p.FieldPosition == FieldPositionRole.CentreBack);
        await Wait(() => team.MarkFor(defender)?.FieldPosition == FieldPositionRole.CentreForward);
        var carrier = team.Carrier;
        var before = team.Defense(defender, carrier);
        await Tap(Key.T);
        var after = team.Defense(defender, carrier);
        Require((after - before).sqrMagnitude > .25f, "Center target did not shade to the new ball side.");
        await Awaitable.WaitForSecondsAsync(.75f);
        await Capture("Center-Defender-Positioning");
        return $"Center marker kept the assignment and shifted its target {Vector3.Distance(before, after):F2} m across the entry lane.";
    }

    private static async Task<string> CatchAndShoot()
    {
        var receiver = Object.FindAnyObjectByType<PrototypeRoster>().FieldPlayers.First(p => p.Team == Selection.HumanTeam);
        await Tap(Key.T);
        await Wait(() => Ball.Owner == receiver.Interaction, 2.8f);
        Require(Selection.ActivePlayer == receiver, "Receiving selection did not follow the physical catch.");
        await Tap(Key.Space);
        await Wait(() => Ball.LastReleaser == receiver.Interaction && Ball.ReleaseKind == BallReleaseKind.Shot);
        return "The selected athlete physically received the staged pass and accepted an immediate human quick shot.";
    }

    private static async Task<string> Interception()
    {
        var team = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == Selection.HumanTeam);
        var defender = team.Roster.FieldPlayers.Single(p => p.Team == team.Team && p.FieldPosition == FieldPositionRole.CentreBack);
        var visual = defender.GetComponentInChildren<RiggedSwimmerVisual>();
        var assigned = typeof(PrototypeTeamTactics).GetField("interceptingPlayer",Private);
        Vector3 before = defender.Motor.Position;
        bool anticipated = false;
        float gap = 5f;
        await Tap(Key.T);
        float end = Time.unscaledTime + 1.7f;
        while (Time.unscaledTime < end && Ball.Owner != defender.Interaction)
        {
            if (Ball.IsAirborne)
            {
                anticipated |= (SwimmerIdentity)assigned.GetValue(team) == defender;
                gap = Mathf.Min(gap,Vector3.Distance(Ball.PhysicsPosition,visual.EvaluatedPalm));
            }
            await Frame();
        }
        Require(Ball.Owner == defender.Interaction,
            $"No interception. Assigned {anticipated}, nearest palm {gap:F2} m, travel {Vector3.Distance(before,defender.Motor.Position):F2} m, final owner {Ball.Owner?.name}.");
        return $"The near-lane center defender physically intercepted the airborne dry pass. Shared team assignment observed: {anticipated}.";
    }

    private static async Task<string> DefenderPump()
    {
        var team = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team != Selection.HumanTeam);
        var selected = Selection.ActivePlayer;
        var blocker = typeof(PrototypeTeamTactics).GetField("blockingPlayer",Private);
        await Tap(Key.J);
        await Wait(() => blocker.GetValue(team) != null, .94f);
        Require(Ball.Owner == selected.Interaction && !Ball.IsAirborne, "Blocking readiness treated the fake as flight.");
        return "The opposing team committed one available marker to visible preparation while the ball remained held.";
    }

    private static async Task<string> Lean()
    {
        var athlete = Selection.ActivePlayer;
        var ball = Ball;
        var aim = Quaternion.AngleAxis(32f,Vector3.up) * athlete.Motor.Facing;
        var input = athlete.GetComponent<SwimmerInput>();
        input.enabled = false;
        typeof(SwimmerMotor).GetMethod("SetControlAim",Private).Invoke(athlete.Motor,new object[] { aim });
        await Tap(Key.Space);
        await Wait(() => ball.HasPendingThrow);
        float lean = (float)typeof(BallController).GetField("shotLean",Private).GetValue(ball);
        Require(lean > .55f, "The lateral release did not capture the off-axis angle.");
        await Wait(() => ball.LastReleaser == athlete.Interaction && ball.ReleaseKind == BallReleaseKind.Shot);
        Require(Vector3.Dot(new Vector3(ball.Velocity.x,0,ball.Velocity.z).normalized,aim) > .99f,
            "Lateral release changed the intended flight direction.");
        return $"Off-axis quick release used lean {lean:F2} and retained the intended planar flight angle.";
    }

    private static PointerEventData Pointer(GameObject target, int id)
    {
        Vector2 point = RectTransformUtility.WorldToScreenPoint(null, target.transform.position);
        var pointer = new PointerEventData(EventSystem.current) { pointerId = id, position = point,
            pressPosition = point, button = PointerEventData.InputButton.Left };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        Require(hits.Count > 0 && hits[0].gameObject == target, $"Pointer raycast does not hit {target.name}.");
        return pointer;
    }

    private static void StagePossession(SwimmerIdentity player)
    {
        Ball.ResetForRestart(player.Motor.Position + player.Motor.Facing * .57f);
        Require(player.Interaction.TryCollect(), "The fixture could not assign staged possession.");
    }

    private static PointerEventData Press(GameplayActionButton button, int id)
    {
        var pointer = Pointer(button.gameObject, id);
        ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerDownHandler);
        return pointer;
    }
    private static async Task SetKeys(params Key[] keys)
    {
        Require(Keyboard.current != null, "The Input System keyboard is missing.");
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(keys));
        await Frame();
    }
    private static async Task Tap(Key key) { await SetKeys(key); await SetKeys(); }
    private static async Task Frame() { await Awaitable.NextFrameAsync(); await Awaitable.EndOfFrameAsync(); }
    private static async Task Wait(Func<bool> condition, float seconds = 2.8f)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!condition())
        {
            Require(Application.isPlaying && Time.realtimeSinceStartup < until, $"Fixture condition timed out after {seconds:F1}s.");
            await Awaitable.NextFrameAsync();
        }
    }
    private static async Task Capture(string name) { await Awaitable.EndOfFrameAsync(); WriteCapture(name); }
    private static void WriteCapture(string name)
    {
        Directory.CreateDirectory("Logs/Milestone30K");
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes($"Logs/Milestone30K/{name}.jpg", image.EncodeToJPG(88)); }
        finally { Object.Destroy(image); }
    }
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

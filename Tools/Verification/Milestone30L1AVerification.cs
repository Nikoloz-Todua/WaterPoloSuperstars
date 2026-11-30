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
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class Milestone30L1AVerification
{
    const string Evidence = "docs/Evidence/Milestone30L1A";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly PropertyInfo Pump = typeof(SwimmerCombatActions).GetProperty("Pump", Hidden);
    static readonly FieldInfo Load = Pump.PropertyType.GetField("Load", Hidden);
    static readonly FieldInfo Lateral = Pump.PropertyType.GetField("Lateral", Hidden);

    public static async Task<string> Fake()
    {
        await PracticeReady("FakeStealPractice");
        var selection = Find<PlayerSelection>();
        var actor = selection.ActivePlayer;
        var ball = Find<BallController>();
        var combat = actor.GetComponent<SwimmerCombatActions>();
        var visual = actor.GetComponentInChildren<RiggedSwimmerVisual>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        int start = Time.frameCount;
        int sequence = ball.ShotSequence;
        float maxGripGap = 0f;
        try
        {
            await Wait(.24f);
            Check(ReferenceEquals(ball.Owner, actor.Interaction), "Practice started on the selected legal carrier.");
            await Down(keyboard, Key.J);
            await Wait(.25f);
            await Down(keyboard);
            await Until(() => ReadPose(combat).lateral > .98f, .48f, "A 250 ms J press did not complete the outward phase.");
            await Awaitable.EndOfFrameAsync();
            Check(ReferenceEquals(ball.Owner, actor.Interaction), "Fake kept the same owner.");
            Vector3 outPoint = actor.transform.InverseTransformPoint(ball.transform.position);
            await Capture("01-keyboard-outward-broadcast");
            await Until(() => ReadPose(combat).load > .9f && ReadPose(combat).lateral < .025f, .60f, "J did not return inward.");
            await Awaitable.EndOfFrameAsync();
            Vector3 inPoint = actor.transform.InverseTransformPoint(ball.transform.position);
            float sideTravel = Mathf.Abs(outPoint.x - inPoint.x);
            Check(sideTravel >= .25f && Mathf.Abs(outPoint.z - inPoint.z) < sideTravel, $"Lateral travel was {sideTravel:F3} m.");
            await Capture("02-keyboard-inward-broadcast");
            await Until(() => ReadPose(combat).load < .01f, .42f, "J did not settle.");

            var button = Button(MobileMatchAction.Fake);
            var point = await PointAt(mouse, button);
            MouseAt(mouse, point, true);
            await Until(() => ReadPose(combat).load > .97f, .50f, "Input System mouse-down did not start FAKE.");
            bool wasOutside = false;
            int peaks = 0;
            float end = Time.realtimeSinceStartup + 1.48f;
            while (Time.realtimeSinceStartup < end)
            {
                var pose = ReadPose(combat);
                Check(ReferenceEquals(ball.Owner, actor.Interaction), "Held FAKE lost possession.");
                maxGripGap = Mathf.Max(maxGripGap, Vector3.Distance(ball.transform.position, visual.EvaluatedBallGrip));
                if (pose.lateral > .89f && !wasOutside) { peaks++; wasOutside = true; }
                if (pose.lateral < .4f) wasOutside = false;
                if (peaks == 1 && wasOutside)
                {
                    await Capture("03-mouse-held-outward");
                    await Until(() => ReadPose(combat).lateral < .35f, .62f, "Held gesture did not turn back.");
                    wasOutside = false;
                }
                await Awaitable.NextFrameAsync();
            }
            Check(peaks >= 2, $"Mouse hold only produced {peaks} peaks.");
            MouseAt(mouse, point, false);
            await Until(() => ReadPose(combat).load < .01f, .45f, "Mouse up did not settle FAKE.");
            Check(ball.Owner == actor.Interaction && ball.ShotSequence == sequence && maxGripGap < .016f,
                $"Mouse fake changed ball state or grip gap was {maxGripGap:F3} m.");
            await Capture("04-mouse-released");

            point = await PointAt(mouse, button);
            MouseAt(mouse, point, true);
            await Wait(.24f);
            MouseAt(mouse, point, false);
            await Until(() => ReadPose(combat).lateral > .86f, .62f, "Mouse click did not complete a distinct gesture.");
            await Down(keyboard, Key.Space);
            await Wait(.19f);
            await Down(keyboard);
            await Until(() => ball.LastReleaser == actor.Interaction && ball.ReleaseKind == BallReleaseKind.Shot,
                1.15f, "Space did not take over from FAKE.");
            Check(ball.LastReleaseSource == BallActionSource.HumanInput, "The follow-up shot was human-controlled.");
            await Capture("05-fake-to-shot");
            Check(ball.Match.IsPlaying, "The follow-up pass needs the live fixture.");
            StageOwner(ball, actor);
            selection.Select(actor);
            await Wait(.22f);
            await Down(keyboard, Key.J);
            await Until(() => ReadPose(combat).lateral > .64f, .66f, "J could not restart after the shot.");
            await Down(keyboard, Key.B);
            await Until(() => ball.LastReleaser == actor.Interaction && ball.ReleaseKind == BallReleaseKind.Pass,
                1.20f, "B did not take over from FAKE.");
            await Down(keyboard);
            Check(ball.LastReleaseSource == BallActionSource.HumanInput, "The follow-up pass was human-controlled.");
            await Capture("06-fake-to-pass");
            Check(Time.frameCount > start + 30, "Unity must advance through separate real input frames.");
            return $"J tap, repeat mouse click, held FAKE ({peaks} outward peaks), release, Space and B passed. " +
                $"Broadcast fixture lateral travel {sideTravel:F3} m; peak palm-grip error {maxGripGap:F3} m.";
        }
        finally { InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(keyboard); }
    }

    public static async Task<string> Defense()
    {
        await PracticeReady("FakeStealPractice");
        var actor = Find<PlayerSelection>().ActivePlayer;
        var ball = Find<BallController>();
        var combat = actor.GetComponent<SwimmerCombatActions>();
        var steal = actor.GetComponent<SwimmerSteal>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var mouse = InputSystem.AddDevice<Mouse>();
        var rules = ball.Match.Rules;
        int decisions = rules.DecisionCount;
        try
        {
            await Tap(keyboard, Key.T);
            await Until(() => ball.Owner != null && ball.Owner != actor.Interaction, 1.2f, "T switched into exposed-ball practice.");
            await Wait(.52f);
            var carrier = ball.Owner;
            float initialGap = Vector3.Distance(actor.Motor.Position, carrier.GetComponent<SwimmerMotor>().Position);
            await Tap(keyboard, Key.F);
            await Until(() => steal.LastResult is StealResult.Success or StealResult.Dislodged, .62f,
                $"Keyboard F missed the exposed ball from {initialGap:F2} m ({steal.LastResult}).");
            Check(ball.Owner != carrier, "Physical F contact changed possession.");
            await Capture("07-keyboard-steal");
            string keyboardResult = steal.LastResult.ToString();

            // Jump from the current practice state to the following protected state via its two real T presses.
            await Tap(keyboard, Key.T);
            await Tap(keyboard, Key.T);
            await Wait(1.10f);
            var protectedOwner = ball.Owner;
            var button = Button(MobileMatchAction.Steal);
            Vector2 pixel = await PointAt(mouse, button);
            MouseAt(mouse, pixel, true);
            await Until(() => (bool)typeof(SwimmerCombatActions).GetProperty("ReachingForBall", Hidden).GetValue(combat),
                .25f, "Mouse click did not start STEAL.");
            await Wait(.13f);
            MouseAt(mouse, pixel, false);
            await Capture("08-protected-reach");
            await Wait(.50f);
            Check(ball.Owner == protectedOwner && protectedOwner != actor.Interaction &&
                rules.DecisionCount == decisions, "Protected possession and the no-foul result.");
            string protectedResult = steal.LastResult.ToString();
            Vector3 before = actor.Motor.Position;
            await Down(keyboard, Key.UpArrow);
            await Wait(.34f);
            await Down(keyboard);
            Check(Vector3.Distance(before, actor.Motor.Position) > .12f, "The failed reach left movement unresponsive.");
            await Capture("09-defense-recovered");

            await Tap(keyboard, Key.T);
            await Tap(keyboard, Key.T);
            await Wait(.55f);
            carrier = ball.Owner;
            button = Button(MobileMatchAction.Steal);
            pixel = await PointAt(mouse, button);
            MouseAt(mouse, pixel, true);
            await Wait(.10f);
            MouseAt(mouse, pixel, false);
            await Until(() => ball.Owner != carrier, .57f, $"HUD mouse steal did not recover the exposed ball ({steal.LastResult}).");
            await Capture("10-mouse-steal");
            return $"Keyboard F {keyboardResult} at {initialGap:F2} m, mouse STEAL {steal.LastResult}, " +
                $"protected mouse reach {protectedResult} with unchanged ownership and no whistle, movement resumed.";
        }
        finally { InputSystem.RemoveDevice(mouse); InputSystem.RemoveDevice(keyboard); }
    }

    public static async Task<string> Dribble()
    {
        await PracticeReady("StealDribble");
        var selection = Find<PlayerSelection>();
        var actor = selection.ActivePlayer;
        var ball = Find<BallController>();
        var steal = actor.GetComponent<SwimmerSteal>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Tap(keyboard, Key.T);
            var carrier = ball.Owner;
            await Until(() => ball.IsDribbling && Vector3.Distance(ball.transform.position, actor.Motor.Position) < .90f,
                3f, "The sprint lead never approached the defender.");
            await Down(keyboard, Key.F);
            await Capture("11-sprint-dribble-reach");
            await Down(keyboard);
            await Until(() => steal.LastResult == StealResult.Dislodged && ball.Owner == null,
                .63f, $"F did not knock the sprint-dribbled ball loose ({steal.LastResult}).");
            await Capture("12-dribble-dislodged");
            float recoveryUntil = Time.realtimeSinceStartup + 4f;
            while (ball.Owner == null)
            {
                Check(Time.realtimeSinceStartup < recoveryUntil && ball.Match.IsPlaying,
                    "No one physically recovered the loose ball.");
                MoveToward(keyboard, ball.Match, ball.transform.position - selection.ActivePlayer.Motor.Position);
                await Awaitable.NextFrameAsync();
            }
            await Down(keyboard);
            await Capture("13-loose-ball-recovery");
            return $"The sprint-dribble challenge dislodged the ball from {carrier.name}; {ball.Owner.name} physically recovered it.";
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    public static async Task<string> FakeFromDribble()
    {
        await PracticeReady("FakeStealPractice");
        var actor = Find<PlayerSelection>().ActivePlayer;
        var ball = Find<BallController>();
        var combat = actor.GetComponent<SwimmerCombatActions>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Down(keyboard, Key.UpArrow, Key.LeftShift);
            await Until(() => ball.IsDribbling && ball.Owner == actor.Interaction, 3f, "Human sprint did not lead the ball.");
            await Down(keyboard, Key.UpArrow, Key.LeftShift, Key.J);
            await Until(() => !ball.IsDribbling && ball.IsGathering && ball.Owner == actor.Interaction,
                .25f, "J did not bring the leading ball into the gather.");
            await Until(() => ReadPose(combat).lateral > .87f, .82f, "The buffered J request never reached the outward pose.");
            Check(!ball.IsDribbling && ball.Owner == actor.Interaction, "The fake held possession against a continuing sprint input.");
            await Capture("15-fake-after-dribble-gather");
            await Down(keyboard);
            return "Human Shift dribble gathered on J and reached the lateral peak while Shift was still held.";
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    public static Task<string> OrdinaryFoul() => RuleCheck("ContactChallenge", Key.H, RefereeDecision.Ordinary, false);
    public static Task<string> CenterExclusion() => RuleCheck("CenterExclusion", Key.G, RefereeDecision.Exclusion, true);

    private static async Task<string> RuleCheck(string fixture, Key key, RefereeDecision expected, bool center)
    {
        if (center)
            await Until(() => Milestone30BPreview.Active30K2Fixture == fixture, 21f, $"Start Test Lab {fixture}.");
        else await PracticeReady(fixture);
        var match = Find<PrototypeMatch>();
        var athlete = Find<PlayerSelection>().ActivePlayer;
        int decisions = 0;
        void Observe(RefereeEvent e) { if (e.Decision == expected && e.Player == athlete) decisions++; }
        match.Rules.Decided += Observe;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Wait(.18f);
            await Tap(keyboard, key);
            await Until(() => decisions == 1, 2.1f, $"Physical {key} did not produce {expected}.");
            Check(!center || athlete.ActiveExclusion != null && !athlete.EligibleForPlay &&
                athlete.ActiveExclusion.PersonalFouls == 1, "Center hold preserved its discipline and eligibility outcome.");
            if (center) await Capture("16-center-exclusion-regression");
            return $"{key} produced one {expected} through the existing match rules.";
        }
        finally { match.Rules.Decided -= Observe; InputSystem.RemoveDevice(keyboard); }
    }

    public static async Task<string> OpenPlay()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Until(() => Find<PrototypeMatch>() != null, 12f, "Start Play Short Match.");
            var match = Find<PrototypeMatch>();
            var ball = Find<BallController>();
            var selection = Find<PlayerSelection>();
            await Until(() => match.IsSprintRace, 8f, "Actual opening sprint before the normal match.");
            await Down(keyboard, Key.LeftShift);
            await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, 12f, "Physical sprint acquisition.");
            await Down(keyboard);
            var carrier = selection.ActivePlayer;
            Check(ball.Owner == carrier.Interaction, "Blue had to win the normal opening for this probe.");
            await Down(keyboard, Key.J);
            await Until(() => ReadPose(carrier.GetComponent<SwimmerCombatActions>()).lateral > .85f, .9f,
                "J fake did not run in a normal match with active AI.");
            await Capture("14-normal-match-fake");
            await Down(keyboard);
            return "J reached the outward phase after a real opening pickup with normal-match AI enabled.";
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    public static async Task<string> CloseFake()
    {
        await PracticeReady("Pump");
        var actor = Find<PlayerSelection>().ActivePlayer;
        var ball = Find<BallController>();
        var combat = actor.GetComponent<SwimmerCombatActions>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Wait(.20f);
            await Down(keyboard, Key.J);
            await Until(() => ReadPose(combat).lateral > .97f, .75f, "Outward peak in the close view.");
            await Capture("18-fake-close-out");
            await Until(() => ReadPose(combat).lateral < .03f, .60f, "Return in the close view.");
            await Capture("19-fake-close-in");
            await Down(keyboard);
            await Wait(.30f);
            Check(ball.Owner == actor.Interaction && ReadPose(combat).load < .01f, "Close view returned to the stationary hold.");
            return "Captured successive outward and inward J poses from the existing close camera.";
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    public static async Task<string> CenterEntry()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterWet", 21f, "Start Center Wet Entry Pass.");
        var selection = Find<PlayerSelection>();
        var ball = Find<BallController>();
        await Wait(.22f);
        var passer = ball.Owner;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Down(keyboard, Key.Q, Key.B);
            await Down(keyboard);
            await Until(() => ball.LastReleaser == passer && ball.CenterEntryTarget.HasValue && ball.Owner == null,
                1.15f, "Q+B did not release a physical wet entry.");
            string intended = ball.IntendedReceiver?.name;
            var slot = ball.IntendedReceiver;
            float until = Time.realtimeSinceStartup + 2.0f;
            while (Time.realtimeSinceStartup < until && ball.Owner == null && selection.ActivePlayer.Interaction == slot)
            {
                Vector3 delta = (ball.IsAirborne ? ball.CenterEntryTarget.Value : ball.PhysicsPosition) - selection.ActivePlayer.Motor.Position;
                MoveToward(keyboard, ball.Match, delta);
                await Awaitable.NextFrameAsync();
            }
            await Down(keyboard);
            Check(slot != null && ball.Owner == slot, "The intended center did not physically recover the wet pass.");
            await Capture("20-center-wet-entry-regression");
            return $"Human Q+B released a real wet center entry, physically recovered by {intended}.";
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    public static async Task<string> TurningAndRaisedCarrier()
    {
        await PracticeReady("FakeStealPractice");
        var selection = Find<PlayerSelection>();
        var actor = selection.ActivePlayer;
        var ball = Find<BallController>();
        var steal = actor.GetComponent<SwimmerSteal>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Tap(keyboard, Key.T);
            await Until(() => ball.Owner != null && ball.Owner != actor.Interaction, .9f, "Exposed-ball staging.");
            await Wait(.50f);
            var owner = ball.Owner;
            var carrier = owner.GetComponent<SwimmerMotor>();
            Vector3 initialHeading = carrier.Facing;
            carrier.SetFacingDirection(Quaternion.AngleAxis(28f, Vector3.up) * initialHeading);
            await Until(() => Vector3.Angle(initialHeading, carrier.Facing) > 8f, .40f, "The carrier turned through its motor.");
            await Tap(keyboard, Key.F);
            await Wait(.46f);
            var turning = steal.LastResult;
            bool recovered = ball.Owner != owner;
            Check(recovered == (turning is StealResult.Success or StealResult.Dislodged), "Turned-carrier ownership followed the physical result.");

            if (!ball.Match.IsPlaying) throw new InvalidOperationException("The raised-ball case needs live play.");
            var facing = actor.Motor.Facing;
            Vector3 side = Vector3.Cross(Vector3.up, facing);
            carrier.ResetPose(actor.Motor.Position + facing * .82f - side * .35f, Quaternion.LookRotation(-facing));
            StageOwner(ball, owner.GetComponent<SwimmerIdentity>());
            selection.Select(actor);
            await Wait(1.06f);
            int sequence = ball.ShotSequence;
            Check(owner.TryShoot(20f, ShotType.Powerful, BallActionSource.Verification), "Staged opponent requested a physical power shot.");
            var ready = ball.HasPendingThrow;
            float initialHeight = ball.transform.position.y;
            float high = initialHeight;
            await Tap(keyboard, Key.F);
            float until = Time.realtimeSinceStartup + .48f;
            bool observedLift = false;
            while (Time.realtimeSinceStartup < until)
            {
                if (ball.Owner == owner && ball.HasPendingThrow)
                {
                    high = Mathf.Max(high, ball.transform.position.y);
                    if (!observedLift && high > initialHeight + .12f)
                    {
                        observedLift = true;
                        await Capture("21-raised-shot-challenge");
                    }
                }
                await Awaitable.NextFrameAsync();
            }
            Check(ready && observedLift && actor.EligibleForPlay, "Raised ball observed during windup and the defender remained eligible.");
            return $"Turning hold outcome {turning}; raised windup reached +{high - initialHeight:F2} m, " +
                $"F outcome {steal.LastResult}, shot released={ball.ShotSequence > sequence}.";
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    public static async Task<string> NormalDefense()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Until(() => Find<PrototypeMatch>() != null, 12f, "Start Play Short Match.");
            var match = Find<PrototypeMatch>();
            var ball = Find<BallController>();
            var selection = Find<PlayerSelection>();
            await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession && ball.Owner != null &&
                ball.Owner.GetComponent<SwimmerIdentity>().Team != selection.HumanTeam, 15f,
                "Let White win the ordinary opening sprint.");
            await Tap(keyboard, Key.C);
            float deadline = Time.realtimeSinceStartup + 19f;
            while (Time.realtimeSinceStartup < deadline && match.Clock.Quarter == 1)
            {
                var actor = selection.ActivePlayer;
                if (match.IsPlaying && actor != null && ball.Owner != null &&
                    ball.Owner.GetComponent<SwimmerIdentity>().Team != selection.HumanTeam)
                {
                    Vector3 delta = ball.transform.position - actor.Motor.Position;
                    float distance = delta.magnitude;
                    if (distance < 1.6f && Vector3.Dot(actor.Motor.Facing, delta.normalized) > .12f)
                    {
                        var steal = actor.GetComponent<SwimmerSteal>();
                        float previous = steal.NextAttemptAt;
                        await Tap(keyboard, Key.F);
                        await Until(() => steal.NextAttemptAt > previous, .31f, "F did not start a live-match reach.");
                        await Wait(.15f);
                        await Capture("17-normal-match-steal");
                        await Wait(.40f);
                        return $"White won the ordinary sprint. Human C changed control and F challenged at {distance:F2} m. Outcome {steal.LastResult}.";
                    }
                    MoveToward(keyboard, match, delta, distance > 2.3f);
                }
                else if (match.GoalPresentationActive) await Tap(keyboard, Key.Backspace);
                else if ((match.CentreTaker ?? match.Rules.Taker)?.Team == selection.HumanTeam)
                    await Tap(keyboard, Key.B);
                await Awaitable.NextFrameAsync();
            }
            throw new InvalidOperationException("The bounded defensive run found no controllable reach opportunity.");
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    static async Task PracticeReady(string fixture)
    {
        await Until(() => Milestone30BPreview.Active30KFixture == fixture, 21f, $"Start Test Lab {fixture}.");
        Check(!HubMatchBridge.Active && Find<PrototypeMatch>().IsPlaying, "The fixture must be live and profile-free.");
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        await Awaitable.NextFrameAsync();
    }

    static GameplayActionButton Button(MobileMatchAction action) =>
        Object.FindObjectsByType<GameplayActionButton>().Single(button => button.Action == action);

    static async Task<Vector2> PointAt(Mouse mouse, GameplayActionButton button)
    {
        await Until(() => button.Available && button.gameObject.activeInHierarchy, 1.3f, $"HUD {button.Action} availability.");
        Check(button.GetComponentInChildren<Graphic>().canvasRenderer != null, "HUD graphics have a CanvasRenderer.");
        Vector2 point = RectTransformUtility.WorldToScreenPoint(null, button.transform.position);
        MouseAt(mouse, point, false);
        await Wait(.10f);
        var results = new List<RaycastResult>();
        var evt = new PointerEventData(EventSystem.current) { position = point };
        EventSystem.current.RaycastAll(evt, results);
        Check(results.Count > 0 && results[0].gameObject.transform.IsChildOf(button.transform),
            $"Mouse raycast top hit is {results.FirstOrDefault().gameObject?.name}, expected {button.name}.");
        return point;
    }

    static (float load, float lateral) ReadPose(SwimmerCombatActions combat)
    {
        object pose = Pump.GetValue(combat);
        return ((float)Load.GetValue(pose), (float)Lateral.GetValue(pose));
    }
    static void StageOwner(BallController ball, SwimmerIdentity actor)
    {
        ball.ResetForRestart(actor.Motor.Position + actor.Motor.Facing * .4f);
        Check(actor.Interaction.TryCollect(), "Possession setup for the focused input probe.");
    }
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static void Check(bool condition, string explanation)
    {
        if (!condition) throw new InvalidOperationException(explanation);
    }
    static async Task Until(Func<bool> condition, float seconds, string explanation)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!condition())
        {
            Check(Application.isPlaying && Time.realtimeSinceStartup < deadline, explanation);
            await Awaitable.NextFrameAsync();
        }
    }
    static async Task Wait(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        await Until(() => Time.realtimeSinceStartup >= end, seconds + 2f, "Unity did not advance.");
    }
    static async Task Down(Keyboard keyboard, params Key[] keys)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        await Awaitable.NextFrameAsync();
    }
    static async Task Tap(Keyboard keyboard, Key key)
    {
        await Down(keyboard, key);
        await Down(keyboard);
    }

    static void MoveToward(Keyboard keyboard, PrototypeMatch match, Vector3 target, bool sprint = false)
    {
        Vector2 desire = new Vector2(target.x, target.z).normalized;
        float x = Vector2.Dot(match.GameplayView.ScreenToWorldMovement(Vector2.right), desire);
        float y = Vector2.Dot(match.GameplayView.ScreenToWorldMovement(Vector2.up), desire);
        var keys = new List<Key>(3);
        if (sprint) keys.Add(Key.LeftShift);
        if (Mathf.Abs(x) > .35f) keys.Add(x > 0 ? Key.RightArrow : Key.LeftArrow);
        if (Mathf.Abs(y) > .35f) keys.Add(y > 0 ? Key.UpArrow : Key.DownArrow);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
    }
    static void MouseAt(Mouse mouse, Vector2 position, bool down) =>
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = down ? (ushort)1 : (ushort)0 });

    static async Task Capture(string name)
    {
        await Awaitable.EndOfFrameAsync();
        Directory.CreateDirectory(Evidence);
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(Path.Combine(Evidence, name + ".jpg"), image.EncodeToJPG(88)); }
        finally { Object.Destroy(image); }
    }
}

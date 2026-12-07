using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

public static class PracticePoolVerification
{
    const string Evidence = "docs/Evidence/Milestone33A6/";
    const string Video = "Logs/M33A6-practice-final-video/";
    static Mouse mouse;
    static Keyboard keyboard;
    static Touchscreen touch;
    static int frame;
    static readonly List<string> trace = new();

    public static async Task<string> Run()
    {
        Directory.CreateDirectory(Evidence);
        Directory.CreateDirectory(Video);
        frame = 0;
        trace.Clear();
        var settings = InputSystem.settings;
        var priorInput = settings.editorInputBehaviorInPlayMode;
        var priorBackground = settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        mouse = InputSystem.AddDevice<Mouse>();
        keyboard = InputSystem.AddDevice<Keyboard>();
        touch = InputSystem.AddDevice<Touchscreen>();
        try
        {
            await Until(() => Find<HubView>()?.Page == "Lobby", "Boot reached MainLobby");
            var hub = Find<HubView>();
            string before = JsonUtility.ToJson(hub.Service.Snapshot);
            await Record(.45f);
            await Click(hub.home.team);
            await Click("OpenAthleteStudio");
            await Click("PrimaryGreen");
            await Click("StripePattern");
            await Click("CapToggle");
            await Shot("Practice-Entry");
            await Record(.65f);
            var stage = Find<AthleteStudioStage>();
            var target = stage.PreviewTarget;
            var studioCamera = stage.PreviewCamera;
            await Click("OpenPracticePool");
            await Until(() => Find<PracticePoolController>() != null && Find<PlayerSelection>()?.ActivePlayer != null &&
                SceneManager.GetActiveScene().name == "PracticePool", "Studio opened Practice Pool");
            await Record(.55f);
            Check(target == null && studioCamera == null, "Dry render texture and preview camera released");
            var match = Find<PrototypeMatch>();
            var selection = Find<PlayerSelection>();
            var roster = Find<PrototypeRoster>();
            var swimmer = selection.ActivePlayer;
            var ball = roster.Members[0].Interaction.Ball;
            var kit = swimmer.GetComponentInChildren<AthleteStudioKit>();
            var visual = swimmer.GetComponentInChildren<RiggedSwimmerVisual>();
            Check(match.IsPractice && match.IsPlaying && Find<HubMatchBridge>() == null, "Independent practice context");
            Check(!kit.CapWorn && visual.SupportsEvaluatedGrip, "Cap continuity and production ball rig");
            Check(roster.Members.Count(p=>p.gameObject.activeInHierarchy) == 1 && !ball.gameObject.activeSelf, "Free Swim alone");
            Check(Mathf.Abs(ball.Radius - .110f) < .001f && Mathf.Abs(ball.GetComponent<Rigidbody>().mass - .450f) < .001f,
                "Competition ball dimensions and mass");
            await Shot("Practice-Free-Swim");
            var origin = swimmer.Motor.Position;
            await Keys(Key.W);
            await Record(.65f);
            Check((swimmer.Motor.Position - origin).magnitude > .35f, "Keyboard swim");
            await Keys(Key.W, Key.LeftShift);
            await Record(.85f);
            Check(swimmer.GetComponent<SwimmerStamina>().IsSprinting, "Keyboard sprint");
            await Keys();
            await Click("CameraMode");
            await Record(.28f);
            var camera = match.GameplayView.GetComponent<Camera>();
            var input = match.GameplayView.ScreenToWorldMovement(Vector2.up);
            Vector2 point = Point(Find<PracticeOrbit>().GetComponent<RectTransform>());
            var oldRotation = camera.transform.rotation;
            await Move(point, 1);
            await Move(point + Vector2.right * 305, 1);
            await Move(point + Vector2.right * 305, 0);
            Check(Quaternion.Angle(oldRotation, camera.transform.rotation) > 25f, "Pointer orbit");
            await Record(.22f);
            float distance = Vector3.Distance(camera.transform.position, swimmer.transform.position);
            await Move(point, 0, 3);
            await Record(.25f);
            Check(Vector3.Distance(camera.transform.position, swimmer.transform.position) < distance, "Wheel zoom");
            Check((input - match.GameplayView.ScreenToWorldMovement(Vector2.up)).sqrMagnitude < .00001f, "Orbit preserves input direction");
            distance = Vector3.Distance(camera.transform.position, swimmer.transform.position);
            await Touch(2, TouchPhase.Began, point - Vector2.right * 21);
            await Touch(3, TouchPhase.Began, point + Vector2.right * 21);
            await Touch(3, TouchPhase.Moved, point + Vector2.right * 73);
            await Touch(2, TouchPhase.Ended, point - Vector2.right * 21);
            await Touch(3, TouchPhase.Ended, point + Vector2.right * 73);
            Check(Vector3.Distance(camera.transform.position, swimmer.transform.position) < distance, "Simulated two-touch pinch");
            await Click("PracticeFrame");
            await Shot("Practice-Shoulders");
            await Click("PracticeFrame");
            await Shot("Practice-Hand");
            await Record(.40f);
            await Click("CameraMode");
            var joystick = Find<VirtualSwimJoystick>();
            point = Point((RectTransform)joystick.transform);
            origin = swimmer.Motor.Position;
            await Touch(1, TouchPhase.Began, point);
            await Touch(1, TouchPhase.Moved, point + Vector2.up * 57);
            await Record(.55f);
            await Touch(1, TouchPhase.Ended, point + Vector2.up * 57);
            Check((swimmer.Motor.Position - origin).magnitude > .29f, "Simulated touch joystick");
            await Click("PracticeMode");
            await Record(.45f);
            await Collect(swimmer, ball);
            await Shot("Practice-Possession");
            await Keys(Key.J);
            await Record(1.55f);
            Check(swimmer.GetComponent<SwimmerCombatActions>().FakeIntensity > .10f, "Keyboard progressive fake");
            await Shot("Practice-Fake");
            await Keys();
            await Click("PracticeMode");
            await Record(.25f);
            await Collect(swimmer, ball);
            int shots = ball.ShotSequence;
            await Keys(Key.Space);
            await Record(.52f);
            await Keys();
            await Until(() => ball.ShotSequence > shots && ball.ReleaseKind == BallReleaseKind.Shot, "Keyboard physical shot");
            await Shot("Practice-Shot");
            await Record(.6f);
            await Click("CameraMode");
            await Record(.42f);
            await Click("CameraMode");
            await Click("PracticePartner");
            Check(roster.Members.Count(p => p.isActiveAndEnabled) == 2, "Optional shooting goalkeeper enabled");
            await Collect(swimmer, ball);
            shots = ball.ShotSequence;
            await Keys(Key.Space);
            await Record(.40f);
            await Keys();
            await Until(() => ball.ShotSequence > shots, "Physical shot with goalkeeper");
            await Shot("Practice-Shooting-Keeper");
            await Record(.70f);
            await Click("ResetBall");
            Check(ball.Owner == null && ball.Velocity.sqrMagnitude < .01f, "Reset Ball clears ownership and velocity");
            await Shot("Practice-Reset-Ball");
            await Click("PracticeMode");
            await Collect(swimmer, ball);
            var partner = roster.Members.Single(p => p != swimmer && p.Team == swimmer.Team && p.IsFieldPlayer && p.isActiveAndEnabled);
            await Keys(Key.B);
            await Record(.10f);
            await Keys();
            await Until(() => ball.ReleaseKind == BallReleaseKind.Pass, "Physical outward pass");
            await Shot("Practice-Pass-Flight");
            await Until(() => ball.Owner == partner.Interaction, "Partner received physical pass");
            await Shot("Practice-Receive");
            await Click("PracticeRepeat");
            await Until(() => ball.LastReleaser == partner.Interaction && ball.ReleaseKind == BallReleaseKind.Pass, "Physical return pass");
            await Until(() => ball.Owner == swimmer.Interaction, "Player received return pass");
            await Click("PracticeMode");
            var opponent = roster.Members.Single(p => p.Team != swimmer.Team && p.IsFieldPlayer && p.isActiveAndEnabled);
            Check(ball.Owner == opponent.Interaction, "Defense starts with opponent possession");
            await Keys(Key.K);
            await Record(.22f);
            var blockWeight = typeof(RiggedSwimmerVisual).GetField("blockWeight", System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            Check((float)blockWeight.GetValue(visual) > .4f, "Keyboard engaged live block presentation");
            await Record(.24f);
            await Shot("Practice-Block");
            await Keys();
            await Keys(Key.F);
            await Record(.54f);
            await Keys();
            Check(swimmer.GetComponent<SwimmerSteal>().LastResult != StealResult.Unavailable, "Keyboard attempted physical steal");
            trace.Add("Steal result " + swimmer.GetComponent<SwimmerSteal>().LastResult);
            await Shot("Practice-Steal");
            await Click("PracticeRepeat");
            await Until(() => ball.LastReleaser == opponent.Interaction && ball.ReleaseKind == BallReleaseKind.Shot, "Field defense live shot feed");
            await Click("PracticeMode");
            var keeper = selection.ActivePlayer;
            Check(!keeper.IsFieldPlayer, "Practice goalkeeper selected without possession");
            await Click("PracticeRepeat");
            await Until(() => ball.LastReleaser == opponent.Interaction && ball.ReleaseKind == BallReleaseKind.Shot, "Practice repeat save live shot feed");
            await Shot("Practice-Goalkeeper");
            await Click("PracticePause");
            Check(match.IsPaused && Time.timeScale == 0, "Pause stops physics");
            await Click("ExitPractice");
            await Until(() => Find<HubView>()?.Page == "Athlete Studio", "Exit restored Athlete Studio");
            await Shot("Practice-Exit");
            await Record(.42f);
            Check(Time.timeScale == 1f && !AudioListener.pause && camera == null && ball == null && swimmer == null,
                "Scene teardown removed camera, athlete and ball and restored simulation");
            hub = Find<HubView>();
            Check(JsonUtility.ToJson(hub.Service.Snapshot) == before && !Find<AthleteStudioStage>().Equipment.CapWorn,
                "Progression unchanged and preview kit restored");
            await Click("OpenPracticePool");
            await Until(() => Find<PracticePoolController>() != null, "Reopened Practice Pool");
            await Record(.22f);
            Check(Object.FindObjectsByType<Camera>().Count(c => c.CompareTag("MainCamera")) == 1 &&
                Object.FindObjectsByType<AudioListener>().Length == 1 &&
                Object.FindObjectsByType<WaterInteractionEffects>().Length == 1, "Single camera, listener and water batch after reentry");
            await Keys(Key.Escape);
            await Until(() => Find<HubView>()?.Page == "Athlete Studio", "Escape exited practice");
            await Keys();
            hub = Find<HubView>();
            await Click(hub.shell.close);
            await Click(hub.shell.close);
            await Until(() => Find<HubView>()?.Page == "Lobby", "Returned to MainLobby");
            await Shot("Practice-Lobby");
            await Record(.5f);
            return string.Join("\n", trace);
        }
        finally
        {
            File.WriteAllLines(Evidence + "Practice-results.txt", trace);
            InputSystem.RemoveDevice(touch);
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            settings.editorInputBehaviorInPlayMode = priorInput;
            settings.backgroundBehavior = priorBackground;
        }
    }

    public static async Task<string> Performance()
    {
        var settings = InputSystem.settings;
        var priorInput = settings.editorInputBehaviorInPlayMode;
        var priorBackground = settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        mouse = InputSystem.AddDevice<Mouse>();
        keyboard = InputSystem.AddDevice<Keyboard>();
        var measurements = new List<string> { "scenario,frames,median_ms,p95_ms,draws_mean,triangles_mean,alloc_mean,effect_peak,droplet_peak" };
        trace.Clear();
        try
        {
            await Until(() => Find<HubView>()?.Page == "Lobby", "MainLobby ready");
            await Click(Find<HubView>().home.team);
            await Click("OpenAthleteStudio");
            float entry = Time.realtimeSinceStartup;
            await Click("OpenPracticePool");
            await Until(() => Find<PracticePoolController>() != null, "Practice scene ready");
            trace.Add($"Entry including routed click: {(Time.realtimeSinceStartup - entry) * 1000:F1} ms");
            await Frames(12);
            await Keys(Key.W);
            await Sample("Free swim");
            await Keys();
            await Click("CameraMode");
            Vector2 centre = Point(Find<PracticeOrbit>().GetComponent<RectTransform>());
            await Move(centre, 1);
            await Sample("Inspection orbit", i => InputSystem.QueueStateEvent(mouse,
                new MouseState { position = centre + Vector2.right * (i * 4f), buttons = 1 }));
            await Move(centre, 0);
            await Click("CameraMode");
            await Click("PracticeMode");
            await Click("PracticeMode");
            await Click("PracticePartner");
            await Sample("Shooting with goalkeeper");
            await Click("PracticeMode");
            await Sample("Passing with partner");
            await Click("ExitPractice");
            await Until(() => Find<HubView>()?.Page == "Athlete Studio", "Practice unloaded");
            await Click("OpenPracticePool");
            await Until(() => Find<PracticePoolController>() != null, "Practice loaded again");
            await Sample("Practice reentry");
            await Click("ExitPractice");
            await Until(() => Find<HubView>()?.Page == "Athlete Studio", "Repeated scene teardown");
            return string.Join("\n", trace);
        }
        finally
        {
            File.WriteAllLines(Evidence + "Practice-frame-timings.csv", measurements);
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            settings.editorInputBehaviorInPlayMode = priorInput;
            settings.backgroundBehavior = priorBackground;
        }

        async Task Sample(string label, Action<int> input = null)
        {
            const int frames = 60;
            float[] timings = new float[frames];
            int surfaces = 0, particles = 0, draws = 0;
            long triangles = 0, allocated = 0;
            var water = Find<WaterInteractionEffects>();
            using var gc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            for (int i = 0; i < frames; i++)
            {
                input?.Invoke(i);
                await Awaitable.NextFrameAsync();
                timings[i] = Time.unscaledDeltaTime * 1000;
                draws += UnityStats.drawCalls;
                triangles += UnityStats.triangles;
                allocated += gc.Valid ? gc.LastValue : 0;
                surfaces = Mathf.Max(surfaces, water.ActiveEffects);
                particles = Mathf.Max(particles, water.BubbleCount);
            }
            Array.Sort(timings);
            measurements.Add(FormattableString.Invariant(
                $"{label},{frames},{(timings[29] + timings[30]) * .5f:F3},{timings[56]:F3},{draws/(float)frames:F1},{triangles/(float)frames:F0},{allocated/(float)frames:F0},{surfaces},{particles}"));
        }
    }

    static async Task Collect(SwimmerIdentity swimmer, BallController ball)
    {
        await Keys(Key.W, Key.E);
        await Until(() => ball.Owner == swimmer.Interaction, "Wet pickup with gameplay input");
        await Keys();
        await Until(() => ball.Owner == swimmer.Interaction && !ball.IsDribbling && !ball.IsGathering, "Gather to evaluated hand");
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static Button ButtonNamed(string name) => Object.FindObjectsByType<Button>().Single(b => b.name == name);
    static Vector2 Point(RectTransform rect) => RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
    static Task Click(string name) => Click(ButtonNamed(name));

    static async Task Click(Button button)
    {
        Vector2 p = Point((RectTransform)button.transform);
        await Move(p, 0);
        await Move(p, 1);
        await Move(p, 0);
        await Frames(5);
    }
    static async Task Move(Vector2 p, ushort buttons, float scroll = 0)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = p, buttons = buttons, scroll = Vector2.up * scroll });
        await Frames(4);
    }
    static async Task Touch(int id, TouchPhase phase, Vector2 p)
    {
        InputSystem.QueueStateEvent(touch, new TouchState { touchId = id, phase = phase, position = p });
        await Frames(5);
    }
    static async Task Keys(params Key[] keys)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        await Frames(4);
    }
    static async Task Record(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        float next = 0;
        while (Time.realtimeSinceStartup < until)
        {
            await Awaitable.NextFrameAsync();
            if (Time.realtimeSinceStartup < next) continue;
            ScreenCapture.CaptureScreenshot(Path.GetFullPath(Video + $"frame-{++frame:D4}.png"));
            next = Time.realtimeSinceStartup + .067f;
        }
    }
    static async Task Shot(string name)
    {
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Evidence + name + ".png"));
        await Frames(4);
    }
    static async Task Until(Func<bool> condition, string label)
    {
        float until = Time.realtimeSinceStartup + 7;
        while (!condition() && Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
        Check(condition(), label);
    }
    static async Task Frames(int frames)
    {
        for (int i = 0; i < frames; i++) await Awaitable.NextFrameAsync();
    }
    static void Check(bool success, string message)
    {
        trace.Add($"{(success ? "PASS" : "FAIL")} {Time.frameCount}: {message}");
        if (!success) throw new InvalidOperationException(message);
    }
}

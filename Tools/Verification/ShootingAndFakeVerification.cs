using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ShootingAndFakeVerification
{
    const string Output = "docs/Evidence/Milestone33A5C3/";
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    public static Task<string> Shooting() => QuickMatch("Shooting", VerifyShooting);
    public static Task<string> Fake() => QuickMatch("Fake", VerifyFake);
    public static Task<string> Replay() => QuickMatch("Replay", VerifyReplay);

    public static async Task<string> Studio()
    {
        var hub = Object.FindAnyObjectByType<HubView>();
        Check(Application.isPlaying && hub != null, "Start Boot before Studio");
        hub.Show("Tactics");
        hub.Show("Athlete Studio");
        var stage = Object.FindAnyObjectByType<AthleteStudioStage>();
        Check(stage != null, "Studio stage is live");
        var input = InputSystem.settings;
        var background = input.backgroundBehavior;
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var mouse = InputSystem.AddDevice<Mouse>();
        var keys = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Frames(.10f);
            await Click("FrameUpper");
            await Click("Playback5");
            Check(Mathf.Abs(stage.Speed - .25f) < .01f, "Quarter-speed button responded");
            await Click("Playback3");
            await Click("Motion6");
            await Sequence("Studio-Shots", new[] { .49f, 2.12f, 3.61f, 4.78f, 5.10f, 5.42f });
            await Click("FrameHands");
            await Click("Motion13");
            await Until(() => stage.MotionTime > .78f, "Keeper water preview advanced");
            await Awaitable.EndOfFrameAsync();
            var game = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Output + "Studio-Game-View.jpg", game.EncodeToJPG(92));
            Object.Destroy(game);
            await Click("FrameUpper");
            await Click("Motion10");
            await Sequence("Studio-Fake", new[] { .55f, 2.35f, 3.44f, 4.73f, 5.83f, 8.15f });
            await Click("Playback1");
            float paused = stage.MotionTime;
            await Frames(.09f);
            Check(paused == stage.MotionTime, "Preview pause preserves the frame");
            await Click("Playback2");
            Check(stage.MotionTime < .2f, "Replay resets the effort sequence");
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Escape));
            await Until(() => hub.Page != "Athlete Studio", "Escape closes Studio");
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            hub.Show("Lobby");
            const string result = "Studio verified through input events for camera, quarter speed, all shot segments, keeper hold, progressive fake, pause, replay and Escape.";
            File.WriteAllText(Output + "Studio-summary.txt", result);
            return result;
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keys);
            input.backgroundBehavior = background;
        }

        async Task Click(string name)
        {
            var button = Object.FindObjectsByType<Button>().Single(x => x.name == name);
            var rect = (RectTransform)button.transform;
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var point = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, rect.TransformPoint(rect.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 });
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            await Awaitable.NextFrameAsync();
        }

        async Task Sequence(string label, float[] samples)
        {
            const int width = 416, height = 294;
            var panels = new Texture2D(width * 3, height * 2, TextureFormat.RGB24, false);
            var panel = RenderTexture.GetTemporary(width, height, 0);
            try
            {
                for (int i = 0; i < samples.Length; i++)
                {
                    await Until(() => stage.MotionTime >= samples[i], label + " timeline advances");
                    await Awaitable.EndOfFrameAsync();
                    var previous = RenderTexture.active;
                    Graphics.Blit(stage.PreviewTarget, panel);
                    RenderTexture.active = panel;
                    panels.ReadPixels(new Rect(0, 0, width, height), i % 3 * width, (1 - i / 3) * height, false);
                    RenderTexture.active = previous;
                }
                File.WriteAllBytes(Output + label + ".jpg", panels.EncodeToJPG(90));
            }
            finally
            {
                RenderTexture.ReleaseTemporary(panel);
                Object.Destroy(panels);
            }
        }
    }

    static async Task VerifyFake(Session s)
    {
        var actor = s.Fields[0];
        var opponent = s.Roster.FieldPlayers.First(p => p.Team != actor.Team);
        var combat = actor.GetComponent<SwimmerCombatActions>();
        var stamina = actor.GetComponent<SwimmerStamina>();
        var rows = new List<string>
        {
            "trial,frame,hold_s,frame_ms,intensity,fatigue,stamina,cadence,span,state,input,hand_span_m,grip_error_mm"
        };
        int oldRate = Application.targetFrameRate, oldSync = QualitySettings.vSyncCount;
        var totals = new List<(float PeakAt, float DropAt, float Finish)>();
        try
        {
            QualitySettings.vSyncCount = 0;
            foreach (int rate in new[] { 60, 30, 0 })
            {
                await s.Probe(rate == 0 ? "Variable pacing" : rate + " FPS target", async () =>
                {
                    Application.targetFrameRate = rate == 0 ? -1 : rate;
                    await Reown();
                    stamina.ResetStamina();
                    using var film = new Film(s);
                    using var fakeCost = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "Water Polo Fake Effort", 96);
                    using var physics = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics.Simulate", 96);
                    using var alloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 96);
                    object input = new();
                    Check(combat.BeginFake(input), "Existing fake hold accepted");
                    float at = s.Match.PresentationTime, peak = -1f, down = -1f, renewed = -1f;
                    float controlledLow = float.PositiveInfinity, controlledHigh = float.NegativeInfinity;
                    float hardLow = float.PositiveInfinity, hardHigh = float.NegativeInfinity;
                    float peakFatigue = 0f, error = 0f;
                    bool settleFrame = false, recoverFrame = false, introFrame = false, buildFrame = false;
                    var pacing = new List<float>();
                    while (s.Match.PresentationTime - at < 9.7f)
                    {
                        await Awaitable.EndOfFrameAsync();
                        if (rate == 0)
                            Application.targetFrameRate = Time.frameCount % 97 < 47 ? 42 : 82;
                        float age = s.Match.PresentationTime - at;
                        float intensity = combat.FakeIntensity;
                        pacing.Add(Time.unscaledDeltaTime * 1000f);
                        peakFatigue = Mathf.Max(peakFatigue, combat.FakeFatigue);
                        float x = actor.transform.InverseTransformPoint(s.Ball.PhysicsPosition).x;
                        error = Mathf.Max(error, Vector3.Distance(s.Ball.PhysicsPosition, Rig(actor).EvaluatedBallGrip));
                        if (age > .22f && age < 1.02f)
                        {
                            controlledLow = Mathf.Min(controlledLow, x);
                            controlledHigh = Mathf.Max(controlledHigh, x);
                        }
                        if (intensity >= .93f)
                        {
                            hardLow = Mathf.Min(hardLow, x);
                            hardHigh = Mathf.Max(hardHigh, x);
                            if (peak < 0f)
                            {
                                peak = age;
                                if (rate == 60) { film.Frame(actor); film.Sample(actor, "Fake", age, "Aggressive"); }
                            }
                        }
                        if (peak > 0f && combat.FakeRecovering && intensity <= .12f && down < 0f) down = age;
                        if (down > 0f && !combat.FakeRecovering && intensity >= .46f && renewed < 0f)
                        {
                            renewed = age;
                            if (rate == 60) film.Frame(actor);
                        }
                        if (rate == 60)
                        {
                            if (!introFrame && age > .44f) { introFrame = true; film.Frame(actor); }
                            if (!buildFrame && intensity > .50f) { buildFrame = true; film.Frame(actor); }
                            if (!settleFrame && combat.FakeRecovering && intensity < .60f)
                            { settleFrame = true; film.Frame(actor); }
                            if (!recoverFrame && down > 0f && intensity < .05f)
                            { recoverFrame = true; film.Frame(actor); }
                        }
                        FakeSample(rate.ToString(), age, true);
                        Check(s.Ball.Owner == actor.Interaction && !s.Ball.HasPendingThrow, "Held fake did not release the ball");
                    }
                    combat.EndFake(input);
                    FakeSample(rate.ToString(), s.Match.PresentationTime - at, false);
                    Check(peak > 2.6f && down > peak && renewed > down && peakFatigue >= .97f,
                        $"Expected build, drop and rebuild. Observed {peak:F2}, {down:F2}, {renewed:F2} s");
                    Check(stamina.Value < .74f && error < .004f, $"Stamina and grip from actual play. Peak error was {error:F4} m");
                    float controlSpan = controlledHigh - controlledLow, strongSpan = hardHigh - hardLow;
                    pacing.Sort();
                    s.Notes.Add(FormattableString.Invariant($"Target {rate}, frame p50/p95 {pacing[pacing.Count / 2]:F2}/{pacing[(int)(pacing.Count * .95f)]:F2} ms. Peak {peak:F2} s, reduced {down:F2} s, rebuilt {renewed:F2} s, stamina {stamina.Value:F3}. Actual lateral span {controlSpan:F3} to {strongSpan:F3} m. Grip error {error * 1000f:F2} mm. Fake effort p95 {P95(fakeCost, 1e-6):F4} ms. Whole physics p95 {P95(physics, 1e-6):F4} ms and frame allocations p95 {P95(alloc, 1):F0} bytes."));
                    if (rate == 60) film.Save("Fake-cycle");
                    Check(strongSpan > controlSpan * 1.08f, $"Actual lateral sweep {controlSpan:F3} m to {strongSpan:F3} m");
                    totals.Add((peak, down, stamina.Value));
                });
            }
            if (totals.Count == 3)
            {
                float peakDrift = totals.Max(x => x.PeakAt) - totals.Min(x => x.PeakAt);
                float dropDrift = totals.Max(x => x.DropAt) - totals.Min(x => x.DropAt);
                float staminaDrift = totals.Max(x => x.Finish) - totals.Min(x => x.Finish);
                s.Notes.Add($"Across pacing trials, peak spread {peakDrift:F3} s, reduction spread {dropDrift:F3} s, stamina spread {staminaDrift:F3}.");
                Check(peakDrift < .23f && dropDrift < .30f && staminaDrift < .055f, "Frame-paced effort agreement");
            }
            Application.targetFrameRate = 60;
            await s.Probe("Low stamina and rapid input", async () =>
            {
                await Reown();
                typeof(SwimmerStamina).GetMethod("RestoreMatchStamina", Private).Invoke(stamina, new object[] { .17f });
                object low = new();
                Check(combat.BeginFake(low), "Controlled fake at low stamina");
                float start = s.Match.PresentationTime, peak = 0f;
                while (s.Match.PresentationTime < start + 2.2f)
                {
                    await Awaitable.EndOfFrameAsync();
                    peak = Mathf.Max(peak, combat.FakeIntensity);
                    FakeSample("Low", s.Match.PresentationTime - start, true);
                }
                Check(peak < .20f && stamina.Value <= .17f, "Low stamina caps intensity and does not refill during effort");
                combat.EndFake(low);
                await Reown();
                stamina.ResetStamina();
                object held = new();
                Check(combat.BeginFake(held), "Build fatigue before tapping");
                await Until(() => combat.FakeFatigue > .40f, "Sustained effort accumulated fatigue");
                float initialFatigue = combat.FakeFatigue;
                for (int i = 0; i < 5; i++)
                {
                    combat.EndFake(held);
                    Check(combat.BeginFake(held), "Rapid retap accepted");
                    await Frames(.055f);
                    FakeSample("Retap", i * .055f, true);
                }
                Check(combat.FakeFatigue > initialFatigue - .05f, $"Retaps retained fatigue {initialFatigue:F3} to {combat.FakeFatigue:F3}");
                float pausedStamina = stamina.Value;
                s.Match.SetPaused(true);
                float resumeAt = Time.realtimeSinceStartup + .25f;
                await Until(() => Time.realtimeSinceStartup >= resumeAt, "Pause duration");
                Check(Mathf.Approximately(stamina.Value, pausedStamina) && combat.FakeIntensity == 0f, "Pause canceled input with no resource drain");
                s.Match.SetPaused(false);
                Check(combat.BeginFake(held), "Fresh input accepted after pause");
                combat.EndFake(held);
            });
            await s.Probe("Aggressive fake to pass", async () =>
            {
                await PrepareFake(.91f);
                using var film = new Film(s);
                film.Frame(actor);
                var receiver = s.Fields[1];
                Park(receiver, actor.Motor.Position + actor.Motor.Facing * 5.1f, -actor.Motor.Facing);
                Check(actor.GetComponent<SwimmerPassing>().TryPassTo(receiver), "Pass queue accepted during aggression");
                await Delivery(s, actor, film, "Fake-Pass", BallReleaseKind.Pass);
                film.Save("Fake-to-Pass");
            });
            await s.Probe("Aggressive fake to shot", async () =>
            {
                await PrepareFake(.91f);
                using var film = new Film(s);
                film.Frame(actor);
                var charge = actor.GetComponent<ShotCharge>();
                Check(charge.BeginCharge(), "Shot charge accepted during aggression");
                await Frames(.07f);
                film.Frame(actor);
                Check(charge.ReleaseCharge(), "Queued shot after short charge");
                await Delivery(s, actor, film, "Fake-Shot", BallReleaseKind.Shot);
                film.Save("Fake-to-Shot");
            });
            await s.Probe("Aggressive fake interrupted by steal", async () =>
            {
                await PrepareFake(.83f);
                Park(opponent, actor.Motor.Position + actor.Motor.Facing * .88f, -actor.Motor.Facing);
                await Frames(.043f);
                var result = s.Ball.TrySteal(opponent.Interaction, 1.28f, .25f, 0f, .20f);
                Check(result == StealResult.Success && s.Ball.Owner == opponent.Interaction &&
                    !s.Ball.HasPendingThrow, "Existing steal authority outcome " + result);
                await Frames(.08f);
                Check(combat.FakeIntensity == 0f, "Lost possession ended the fake");
            });
            await s.Probe("Keyboard and mobile action route", async () =>
            {
                await Reown();
                stamina.ResetStamina();
                var keyboard = InputSystem.AddDevice<Keyboard>();
                var settings = InputSystem.settings;
                var background = settings.backgroundBehavior;
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                try
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.J));
                    await Until(() => combat.FakeIntensity > .10f, "Keyboard hold progressed");
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    await Frames(.33f);
                    var mobile = Object.FindAnyObjectByType<MobileMatchControls>();
                    Check(mobile.Begin(MobileMatchAction.Fake), "Existing mobile action accepted hold");
                    await Until(() => combat.FakeIntensity > .15f, "Mobile action progressed");
                    mobile.End(MobileMatchAction.Fake, false);
                    await Frames(.35f);
                    Check(s.Ball.Owner == actor.Interaction && combat.FakeIntensity == 0f, "Mobile release settled without losing the ball");
                }
                finally
                {
                    InputSystem.RemoveDevice(keyboard);
                    settings.backgroundBehavior = background;
                }
            });
        }
        finally
        {
            Application.targetFrameRate = oldRate;
            QualitySettings.vSyncCount = oldSync;
            File.WriteAllLines(Output + "Fake-telemetry.csv", rows);
        }

        async Task Reown()
        {
            await s.Claim(opponent, s.Origin, Vector3.back);
            await s.Claim(actor, s.Origin, Vector3.forward);
            await Until(() => combat.FakeFatigue < .025f, "Independent trial starts with recovered local effort");
        }

        async Task PrepareFake(float threshold)
        {
            await Reown();
            stamina.ResetStamina();
            Check(combat.BeginFake(new object()), "Held fake request");
            await Until(() => combat.FakeIntensity >= threshold, "Aggressive range");
        }

        void FakeSample(string label, float time, bool held)
        {
            string state = combat.FakeRecovering ? "Recovery" : combat.FakeIntensity >= .93f ? "Aggressive" : "Build";
            float error = Vector3.Distance(s.Ball.PhysicsPosition, Rig(actor).EvaluatedBallGrip) * 1000f;
            float x = actor.transform.InverseTransformPoint(s.Ball.PhysicsPosition).x;
            rows.Add(FormattableString.Invariant($"{label},{Time.frameCount},{time:F4},{Time.unscaledDeltaTime * 1000f:F3},{combat.FakeIntensity:F4},{combat.FakeFatigue:F4},{stamina.Value:F4},{combat.FakeCadence:F4},{combat.FakeSpan:F4},{state},{(held ? "Held" : "Released")},{x:F4},{error:F3}"));
        }
    }

    static async Task VerifyReplay(Session s)
    {
        var actor = s.Fields[0];
        var goal = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == actor.Team).AttackingGoal;
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team != actor.Team);
        keeper.enabled = false;
        Vector3 forward = goal.transform.forward;
        await s.Claim(actor, goal.transform.position - forward * 5.3f, forward);
        var combat = actor.GetComponent<SwimmerCombatActions>();
        Check(combat.BeginFake(new object()), "Begin recorded fake");
        await Until(() => combat.FakeIntensity > .82f, "Aggressive fake before shot");
        var charge = actor.GetComponent<ShotCharge>();
        Check(charge.BeginCharge(), "Start charge from recorded fake");
        await Frames(.43f);
        Check(charge.ReleaseCharge(), "Release physical scoring shot");
        var replay = s.Match.GoalPresentation;
        await Until(() => replay.Phase == GoalPresentationPhase.Broadcast, "Goal and replay playback");
        GameObject stage = null;
        await Until(() => (stage = GameObject.Find("Goal replay actors (render only)")) != null, "Replay render hierarchy");
        int fingers = stage.GetComponentsInChildren<Transform>().Count(t => t.name == "middle_02_r");
        Check(fingers == 14 && stage.GetComponentsInChildren<BallController>().Length == 0, "Fourteen recorded finger chains and no replay physics authority");
        var before = replay.PlaybackBall;
        await Until(() => (replay.PlaybackBall - before).sqrMagnitude > .035f, "Recorded ball advances in the replay");
        await s.GameView("Replay");
        s.Notes.Add($"Replay advanced through {replay.RecordedFrames} samples following the fake and live shot. Fourteen recorded finger chains and one authoritative live ball.");
        replay.SkipAll();
    }

    static async Task VerifyShooting(Session s)
    {
        await s.GameView("Quick-Match");
        await s.Probe("Field water pickup and hold", async () =>
        {
            var player = s.Fields[0];
            await s.Claim(player, s.Origin, Vector3.forward, false);
            using var film = new Film(s);
            film.Frame(player, true);
            bool madeLowContact = false;
            float start = Time.time;
            while (Time.time < start + .50f)
            {
                await Awaitable.EndOfFrameAsync();
                var rig = Rig(player);
                bool touches = Vector3.Distance(s.Ball.PhysicsPosition, rig.EvaluatedBallGrip) < .008f;
                if (!madeLowContact && touches && s.Ball.PhysicsPosition.y < s.Ball.SurfaceHeight + .05f &&
                    rig.EvaluatedPalmNormal.y > .35f)
                {
                    madeLowContact = true;
                    film.Frame(player, true);
                    film.Sample(player, "Field", Time.time - start, "SurfaceContact");
                }
            }
            Check(madeLowContact && s.Ball.Owner == player.Interaction, "Field player still scoops under the floating ball");
            film.Frame(player, true);
            film.Sample(player, "Field", Time.time - start, "Settled");
            film.Save("Field-Water");
        });
        foreach (var keeper in s.Roster.Members.Where(p => !p.IsFieldPlayer))
        {
            string name = "Keeper-" + keeper.Team;
            await s.Probe(name, async () =>
            {
                var start = keeper.Motor.Position;
                var facing = keeper.Motor.Facing;
                await s.Claim(keeper, start, facing);
                var rig = Rig(keeper);
                Check(rig.EvaluatedPalmNormal.y < -.65f, "Top grip faces into the upper hemisphere");
                Check(Mathf.Abs(s.Ball.PhysicsPosition.y - s.Ball.SurfaceHeight) < .048f, "Keeper controls at float height");
                using var film = new Film(s);
                film.Frame(keeper, true, 0);
                film.Frame(keeper, true, 1);
                film.Sample(keeper, name, 0, "Surface");
                var outlet = s.Roster.FieldPlayers.First(p => p.Team == keeper.Team);
                Park(outlet, start + facing * 5.4f, -facing);
                var source = keeper.Team == s.Selection.HumanTeam ? BallActionSource.HumanInput : BallActionSource.TacticalAI;
                Check(keeper.GetComponent<SwimmerPassing>().TryPassTo(outlet, source), "Keeper aimed to a teammate");
                await Delivery(s, keeper, film, name, BallReleaseKind.Pass);
                film.Save(name);
            });
        }
        await s.Probe("Quick", () => Shot(s, "Quick", .044f, false, "QuickShot"));
        await s.Probe("Medium", () => Shot(s, "Medium", .34f, false, "Shot"));
        await s.Probe("Full", () => Shot(s, "Full", .73f, false, "Shot"));
        await s.Probe("Hip", () => Shot(s, "Hip", .70f, true, "SurfaceShot"));
    }

    static async Task Shot(Session s, string name, float hold, bool low, string expected)
    {
        var actor = s.Fields[0];
        await s.Claim(actor, s.Origin, Vector3.forward, !low);
        var charge = actor.GetComponent<ShotCharge>();
        using var film = new Film(s);
        film.Frame(actor);
        var start = Time.time;
        Check(charge.BeginCharge(), "Existing charge accepted");
        using var arm = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Water Polo Arm Contact", 64);
        using var fingers = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Water Polo Calibrated Fingers", 64);
        float releaseAt = start + hold;
        int columns = 0;
        do
        {
            await Awaitable.EndOfFrameAsync();
            float age = Time.time - start;
            film.Sample(actor, name, age, "Charge");
            int wanted = low ? 4 : 3;
            if (columns < wanted && age >= (columns + 1) * hold / (wanted + 1))
            {
                film.Frame(actor);
                columns++;
            }
        } while (Time.time < releaseAt);
        float expectedHorizontalSpeed = 10f + 12f * charge.NormalizedCharge;
        Check(charge.ReleaseCharge(), "Existing charge release accepted");
        Check(ThrowMotion(s.Ball) == expected, $"Expected {expected}, received {ThrowMotion(s.Ball)}");
        await Delivery(s, actor, film, name, BallReleaseKind.Shot, expectedHorizontalSpeed);
        film.Save(name);
        s.Notes.Add($"{name} command arm p95 {P95(arm, 1e-6):F4} ms and digits p95 {P95(fingers, 1e-6):F4} ms.");
    }

    static async Task Delivery(Session s, SwimmerIdentity actor, Film film, string name, BallReleaseKind kind,
        float expectedSpeed = 0f)
    {
        float began = Time.time, launchedAt = 0f, speed = 0f, error = -1f;
        int releases = 0, columns = 0;
        void Released(SwimmerBallInteraction player, BallReleaseKind type)
        {
            if (player != actor.Interaction || type != kind) return;
            launchedAt = Time.time;
            releases++;
            speed = Vector3.ProjectOnPlane(s.Ball.Velocity, Vector3.up).magnitude;
            error = Vector3.Distance(s.Ball.ShotOrigin, Rig(actor).EvaluatedBallGrip);
            film.Sample(actor, name, Time.time - began, "Launch");
        }
        s.Ball.Released += Released;
        try
        {
            while (releases == 0 && Time.time - began < 1.65f)
            {
                await Awaitable.EndOfFrameAsync();
                film.Sample(actor, name, Time.time - began, releases == 0 ? "Queued" : "FirstFlight");
                if (releases == 0 && columns < 3 && Time.time - began > .045f * (columns + 1))
                {
                    film.Frame(actor, kind == BallReleaseKind.Pass);
                    columns++;
                }
            }
            Check(releases == 1 && s.Ball.Owner != actor.Interaction && error < .005f, "Single launch from the evaluated hand");
            if (expectedSpeed > 0f) Check(Mathf.Abs(speed - expectedSpeed) < .12f, "Existing charge produced the original horizontal speed");
            film.Frame(actor);
            while (Time.time < launchedAt + .075f)
            {
                await Awaitable.EndOfFrameAsync();
                film.Sample(actor, name, Time.time - began, "Separation");
            }
            film.Sample(actor, name, Time.time - began, "FollowThrough");
            film.Frame(actor);
            await Frames(.23f);
            film.Frame(actor);
            Check(releases == 1, "No duplicate release");
            s.Notes.Add(FormattableString.Invariant($"{name} {kind} launched once after {(launchedAt - began) * 1000f:F1} ms at {speed:F3} m/s planar. Expected {expectedSpeed:F3}. Hand delta {1000f * error:F3} mm."));
        }
        finally { s.Ball.Released -= Released; }
    }

    static string ThrowMotion(BallController ball) => typeof(BallController).GetField("throwMotion", Private).GetValue(ball).ToString();
    static RiggedSwimmerVisual Rig(SwimmerIdentity player) => player.GetComponentInChildren<RiggedSwimmerVisual>();
    static void Park(SwimmerIdentity player, Vector3 position, Vector3 forward) =>
        player.Motor.ResetPose(position, Quaternion.LookRotation(forward));
    static double P95(ProfilerRecorder marker, double scale)
    {
        var values = marker.ToArray().Select(sample => sample.Value).OrderBy(n => n).ToArray();
        return values.Length == 0 ? -1 : values[(int)((values.Length - 1) * .95f)] * scale;
    }

    static async Task<string> QuickMatch(string name, Func<Session, Task> run)
    {
        var app = HubApplication.Instance;
        var hub = Object.FindAnyObjectByType<HubView>();
        Check(Application.isPlaying && hub != null, "Enter Boot and wait for MainLobby");
        if (hub.Page != "Lobby") hub.Show("Lobby");
        var profile = app.Progression;
        string before = Hash(HubApplication.SavePath), backup = Hash(HubApplication.SavePath + ".bak");
        app.UseVerificationProfile(new HubProgression(profile.Catalog, new MemoryProfile(), divisions: profile.Divisions));
        Directory.CreateDirectory(Output);
        var notes = new List<string>();
        try
        {
            hub.home.play.onClick.Invoke();
            await Until(() => hub.Page == "Play", "Open Play");
            Object.FindObjectsByType<Button>().Single(b => b.name == "Mode_quick").onClick.Invoke();
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "Boot routed to saved arena");
            var intro = Object.FindAnyObjectByType<PreMatchPresentation>();
            await Until(() => intro.Active, "Opening introduction");
            intro.SkipAll();
            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Live opening possession");
            using var session = new Session(match, name, notes);
            await run(session);
        }
        finally
        {
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena")
            {
                app.ReturnToLobby(true);
                await Until(() => Object.FindAnyObjectByType<HubView>()?.Page == "Lobby", "Return to MainLobby");
            }
            app.UseVerificationProfile(profile);
            Check(before == Hash(HubApplication.SavePath) && backup == Hash(HubApplication.SavePath + ".bak"), "Real profile and backup preserved");
            notes.Add("MainLobby restored with both real profile hashes unchanged.");
            File.WriteAllLines(Output + name + "-summary.txt", notes);
        }
        return string.Join("\n", notes);
    }

    sealed class Session : IDisposable
    {
        readonly string name;
        public readonly PrototypeMatch Match;
        public readonly BallController Ball;
        public readonly PlayerSelection Selection;
        public readonly PrototypeRoster Roster;
        public readonly SwimmerIdentity[] Fields;
        public readonly Vector3 Origin = new(-2f, 0f, -4.5f);
        public readonly List<string> Notes;
        public readonly Dictionary<string, int[]> Regions;
        public readonly List<string> Trace = new()
        {
            "fixture,frame,seconds,phase,ball_x,ball_y,ball_z,ball_above_float_m,head_y,grip_error_mm,palm_normal_y,wrist_local_z,elbow_angle,region,signed_mm"
        };

        public Session(PrototypeMatch match, string name, List<string> notes)
        {
            this.name = name;
            Match = match;
            Notes = notes;
            Ball = Object.FindAnyObjectByType<BallController>();
            Selection = Object.FindAnyObjectByType<PlayerSelection>();
            Roster = Object.FindAnyObjectByType<PrototypeRoster>();
            Fields = Roster.FieldPlayers.Where(p => p.Team == Selection.HumanTeam).ToArray();
            Regions = File.ReadLines(Output + "Right-hand-samples.csv").Skip(1)
                .Select(line => line.Split(',')).GroupBy(line => line[0])
                .ToDictionary(g => g.Key, g => g.Select(row => int.Parse(row[1])).ToArray());
            foreach (var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled = false;
            foreach (var outlet in Object.FindObjectsByType<GoalkeeperDistribution>()) outlet.enabled = false;
            Notes.Add($"Saved Quick Match: {Roster.Members.Count} starters, {Object.FindAnyObjectByType<PoolsideReserveBenches>().Count} reserves, one {Ball.Radius * 2f:F3} m ball.");
        }

        public async Task Probe(string scenario, Func<Task> run)
        {
            try { await run(); Notes.Add(scenario + " passed."); }
            catch (InvalidOperationException error) { Notes.Add(scenario + " incomplete. " + error.Message); }
        }

        public async Task Claim(SwimmerIdentity actor, Vector3 spot, Vector3 facing, bool settle = true)
        {
            Check(Match.IsPlaying, "Match still in play");
            int slot = 0;
            foreach (var p in Roster.FieldPlayers.Where(p => p != actor))
                Park(p, new Vector3(slot++ % 2 == 0 ? 8.2f : -8.2f, 0f, -8f + slot), Vector3.forward);
            Park(actor, spot, facing);
            if (actor.IsFieldPlayer && actor.Team == Selection.HumanTeam) Selection.Select(actor);
            Ball.ResetForRestart(actor.Motor.Position + facing * .43f);
            await Until(() => Ball.Owner == actor.Interaction || Ball.CanCollect && actor.Interaction.TryCollect(), "Physical pickup");
            if (actor.Team == Selection.HumanTeam)
            {
                Selection.Select(actor);
                actor.GetComponent<SwimmerInput>().enabled = false;
            }
            if (settle) await Frames(.53f);
        }

        public async Task GameView(string label)
        {
            await Awaitable.EndOfFrameAsync();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Output + label + ".jpg", frame.EncodeToJPG(91));
            Object.Destroy(frame);
        }

        public void Dispose()
        {
            if (Trace.Count > 1) File.WriteAllLines(Output + name + "-contact.csv", Trace);
        }
    }

    sealed class Film : IDisposable
    {
        const int Width = 384, Height = 272, Columns = 4, Rows = 3;
        readonly Session session;
        readonly Camera camera;
        readonly RenderTexture target = new(Width, Height, 24);
        readonly Texture2D sheet = new(Width * Columns, Height * Rows, TextureFormat.RGB24, false);
        readonly Mesh baked = new();
        readonly List<Vector3> vertices = new();
        readonly Dictionary<SwimmerIdentity, SkinnedMeshRenderer> skins = new();
        int count;

        public Film(Session session)
        {
            this.session = session;
            camera = new GameObject("Shot review lens").AddComponent<Camera>();
            camera.CopyFrom(session.Match.GameplayView.GetComponent<Camera>());
            camera.enabled = false;
            camera.orthographic = true;
            camera.aspect = (float)Width / Height;
            camera.targetTexture = target;
        }

        public void Frame(SwimmerIdentity player, bool close = false, int angle = 0)
        {
            if (count >= Columns * Rows) return;
            var rig = Rig(player);
            var facing = player.transform.forward;
            var side = Vector3.Cross(Vector3.up, facing);
            var focus = close ? (rig.RightHand.position + session.Ball.transform.position) * .5f :
                player.Motor.Position + Vector3.up * (session.Ball.SurfaceHeight + .04f);
            var direction = (side * (angle == 1 ? -.79f : .94f) + facing * .49f + Vector3.up * .37f).normalized;
            camera.orthographicSize = close ? .33f : 1.08f;
            camera.transform.SetPositionAndRotation(focus + direction * 3f, Quaternion.LookRotation(-direction));
            var previous = RenderTexture.active;
            try
            {
                camera.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, Width, Height), count % Columns * Width, (Rows - 1 - count / Columns) * Height, false);
                count++;
            }
            finally { RenderTexture.active = previous; }
        }

        public void Sample(SwimmerIdentity player, string name, float age, string phase)
        {
            if (!skins.TryGetValue(player, out var skin))
                skins.Add(player, skin = Rig(player).GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.name == "AthleteBody"));
            skin.BakeMesh(baked);
            baked.GetVertices(vertices);
            var rig = Rig(player);
            var center = session.Ball.PhysicsPosition;
            var wrist = rig.RightHand;
            var elbow = rig.Animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            var shoulder = rig.Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            float angle = Vector3.Angle(shoulder.position - elbow.position, wrist.position - elbow.position);
            float error = Vector3.Distance(center, rig.EvaluatedBallGrip) * 1000f;
            string prefix = FormattableString.Invariant($"{name},{Time.frameCount},{age:F4},{phase},{center.x:F4},{center.y:F4},{center.z:F4},{center.y - session.Ball.SurfaceHeight:F4},{rig.HeadPosition.y:F4},{error:F2},{rig.EvaluatedPalmNormal.y:F4},{player.transform.InverseTransformPoint(wrist.position).z:F4},{angle:F1}");
            foreach (var region in session.Regions)
            {
                float nearest = float.PositiveInfinity;
                foreach (int index in region.Value)
                    nearest = Mathf.Min(nearest, Vector3.Distance(skin.transform.TransformPoint(vertices[index]), center));
                session.Trace.Add(FormattableString.Invariant($"{prefix},{region.Key},{(nearest - session.Ball.Radius) * 1000f:F2}"));
            }
        }

        public void Save(string name)
        {
            if (count == 0) return;
            int height = ((count + Columns - 1) / Columns) * Height;
            var copy = new Texture2D(Mathf.Min(Columns, count) * Width, height, TextureFormat.RGB24, false);
            copy.SetPixels(sheet.GetPixels(0, Rows * Height - height, copy.width, height));
            File.WriteAllBytes(Output + name + ".jpg", copy.EncodeToJPG(90));
            Object.Destroy(copy);
        }

        public void Dispose()
        {
            target.Release();
            Object.Destroy(target);
            Object.Destroy(sheet);
            Object.Destroy(baked);
            Object.Destroy(camera.gameObject);
        }
    }

    sealed class MemoryProfile : IProfileRepository
    {
        LocalProfile profile;
        public LocalProfile Load() => profile;
        public void Save(LocalProfile value) => profile = value;
    }

    static string Hash(string path)
    {
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    static async Task Until(Func<bool> condition, string label)
    {
        float end = Time.realtimeSinceStartup + 12f;
        while (!condition() && Time.realtimeSinceStartup < end) await Awaitable.NextFrameAsync();
        Check(condition(), label);
    }

    static async Task Frames(float seconds)
    {
        float end = Time.time + seconds;
        do { await Awaitable.EndOfFrameAsync(); } while (Time.time < end);
    }

    static void Check(bool state, string why)
    {
        if (!state) throw new InvalidOperationException(why);
    }
}

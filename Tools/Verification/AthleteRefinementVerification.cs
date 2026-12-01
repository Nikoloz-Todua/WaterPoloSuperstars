using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

public static class AthleteRefinementVerification
{
    const string Output = "docs/Evidence/Milestone33A1";
    const string IntegratedOutput = "docs/Evidence/Milestone33A2";
    const string Menu = BalancedAthleteRefinement.Menu;
    public static void Review() => BalancedAthleteRefinement.PlayReview();
    public static void Build() => BalancedAthleteRefinement.Build();
    public static void LiveGrip() => Open(Menu + "Ball Grip and Shooting");
    public static void PreviousGrip() => Open(NextGenerationAthleteSetup.Menu + "Pilot Ball Grip and Throwing");
    public static void LiveFakeSteal() => Open(Menu + "Fake and Steal");
    public static void LiveKeeper() => Open(Menu + "Goalkeeper Elevation");
    public static void LiveSwim() => Open(Menu + "Swimming and Eggbeater");
    static void Open(string menu) => Check(EditorApplication.ExecuteMenuItem(menu), menu);

    public static async Task<string> Comparison()
    {
        var review = Find<AthleteRefinementReview>();
        var input = InputSystem.settings;
        var priorEditorInput = input.editorInputBehaviorInPlayMode;
        var priorBackground = input.backgroundBehavior;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        using var viewSize = new GameViewSize();
        var trace = new List<string>();
        try
        {
            await Wait(.18f);
            Check(review.ReferencePose && review.references.All(r => r.activeInHierarchy), "Five A-pose subjects must be visible.");
            var fitMats = review.references.Skip(2).Select(r => r.GetComponentsInChildren<MeshRenderer>()
                .Single(x => x.name.StartsWith("ReferenceBriefs", StringComparison.Ordinal)).sharedMaterial).ToArray();
            Check(fitMats.Distinct().Count() == 1 && fitMats[0].GetFloat("_Metallic") == 0, "The three fit comparisons must use one nonmetallic material.");
            await Capture("Unity-A-Pose-Front");
            await KeyPress(keyboard, Key.F2, () => review.View == 1);
            Check(review.View == 1, "F2 must select the side.");
            await Capture("Unity-A-Pose-Side");
            await KeyPress(keyboard, Key.F3, () => review.View == 2);
            Check(review.View == 2, "F3 must select the rear.");
            await Capture("Unity-A-Pose-Rear");
            await KeyPress(keyboard, Key.F5, () => review.View == 4);
            await Capture("Unity-A-Pose-Briefs");
            await KeyPress(keyboard, Key.Digit4, () => review.Subject == 3);
            Check(review.Subject == 3 && review.references.Count(r => r.activeInHierarchy) == 1, "4 selects the standard alone.");
            await KeyPress(keyboard, Key.F6, () => review.View == 5);
            await Capture("Unity-A-Pose-Face");
            await KeyPress(keyboard, Key.Digit0, () => review.Subject == -1);
            await KeyPress(keyboard, Key.F1, () => review.View == 0);
            await KeyPress(keyboard, Key.Tab, () => !review.ReferencePose);
            Check(!review.ReferencePose && review.actors.All(r => r.gameObject.activeInHierarchy), "Tab must start four matched live clips.");
            Check(review.actors[0].GetComponent<AthletePoseCorrectives>() == null &&
                review.actors.Skip(1).All(actor => Body(actor).sharedMesh.blendShapeCount == 9 &&
                    actor.GetComponent<AthletePoseCorrectives>() != null), "All refined fits must use the scoped nine authored surface corrections.");
            var standard = review.actors[2].GetComponent<AthleteEquipment>();
            ValidateImportedCorrectives(Body(review.actors[2]).sharedMesh, trace);
            await KeyPress(keyboard, Key.H, () => !standard.CapWorn);
            Check(review.actors.All(actor => !actor.GetComponent<AthleteEquipment>().NumberRenderer.enabled), "H must hide the dynamic number with the cap.");
            for (int motion = 0; motion < review.motions.Length; motion++)
            {
                review.View = motion == 5 || motion == 6 ? 1 : 0;
                review.SetMotion(motion);
                var length = review.motions[motion].length;
                await Until(() => review.MotionTime >= length * .13f, 4f, "The production clip must advance.");
                int startFrame = Time.frameCount;
                var first = LocalBone(review.actors[2], HumanBodyBones.RightHand);
                await Capture($"Unity-Motion-{motion:00}-A");
                await Until(() => review.MotionTime >= length * .55f, 5f, "The production clip must reach its second sample.");
                var second = LocalBone(review.actors[2], HumanBodyBones.RightHand);
                float discrepancy = Enumerable.Range(1, 3).Max(i => Vector3.Distance(
                    LocalBone(review.actors[0], HumanBodyBones.RightUpperArm), LocalBone(review.actors[i], HumanBodyBones.RightUpperArm)));
                int firstEight = Body(review.actors[2]).sharedMesh.blendShapeCount - 1;
                float correction = Enumerable.Range(0, firstEight).Max(Body(review.actors[2]).GetBlendShapeWeight);
                Check(discrepancy < .002f, $"The subject skeletons must share the same pose. Observed {discrepancy:F5} m.");
                await Capture($"Unity-Motion-{motion:00}-B");
                trace.Add($"{review.motions[motion].name} through {Time.frameCount - startFrame} advancing frames, " +
                    $"hand movement {(first - second).magnitude:F3}m, shared shoulder-transform discrepancy {discrepancy:F5}m, " +
                    $"peak sampled shoulder shape weight {correction:F0}%.");
            }
            review.SetMotion(0);
            await KeyPress(keyboard, Key.H, () => standard.CapWorn);
            Check(standard.NumberRenderer.enabled && standard.CapWorn, "Number and cap should come back together.");
            review.SetSubject(3);
            review.View = 5;
            await Capture("Unity-Refined-Cap-On");
            await KeyPress(keyboard, Key.H, () => !standard.CapWorn);
            Check(!standard.NumberRenderer.enabled, "Cap-off number visibility.");
            await Capture("Unity-Refined-Cap-Off");
            review.View = 4;
            var briefs = review.actors[2].GetComponentsInChildren<SkinnedMeshRenderer>()
                .Single(r => r.name == "CompetitionBriefs");
            var white = BalancedAthleteRefinement.Load().white.Briefs;
            await KeyPress(keyboard, Key.T, () => briefs.sharedMaterial == white);
            Check(briefs.sharedMaterial == BalancedAthleteRefinement.Load().white.Briefs, "T must independently recolor the pilot briefs.");
            await Capture("Unity-Refined-White-Kit");
            var originalImporter = (ModelImporter)AssetImporter.GetAtPath(NextGenerationAthleteSetup.Folder + "/EquippedAthlete.fbx");
            var refinedImporter = (ModelImporter)AssetImporter.GetAtPath(BalancedAthleteRefinement.Folder + "/RefinedAthlete.fbx");
            trace.Add($"Normals and tangents: 33A {originalImporter.importNormals}/{originalImporter.importTangents}, " +
                $"33A.1 {refinedImporter.importNormals}/{refinedImporter.importTangents}.");
            trace.Add("Input System keyboard tested all-subject/reference toggles, side/rear views, solo fit, cap/number and team kit.");
            File.WriteAllLines(Path.Combine(Output, "unity-comparison.txt"), trace);
            return string.Join("\n", trace);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            input.editorInputBehaviorInPlayMode = priorEditorInput;
            input.backgroundBehavior = priorBackground;
        }
    }

    public static Task<string> Grip() => GripCore(true);
    public static Task<string> BaselineGrip() => GripCore(false);
    public static Task<string> CalibrateGrip() => GripCore(true, true);
    public static Task<string> IntegratedGrip() => GripCore(true, integrated: true);
    public static Task<string> IntegratedShoulderCalibration() => GripCore(true, true, true);
    public static Task<string> IntegratedFakeSteal() => FakeStealCore(true);
    public static Task<string> IntegratedKeeper() => KeeperCore(true);

    static async Task<string> GripCore(bool refined, bool calibrate = false, bool integrated = false)
    {
        var match = Find<PrototypeMatch>();
        var ball = Find<BallController>();
        var camera = Find<ArenaDeveloperCamera>();
        var selection = Find<PlayerSelection>();
        await Until(() => match.IsPlaying && camera.ViewIndex == 2 && selection.ActivePlayer != null &&
            ball.Owner == selection.ActivePlayer.Interaction && !ball.IsGathering, 28f, "The carry fixture did not settle.");
        Check(!HubMatchBridge.Active, "Arena test must avoid the hub profile.");
        var actor = selection.ActivePlayer;
        var visual = Pilot(actor, refined, integrated);
        var charge = actor.GetComponent<ShotCharge>();
        var trace = new List<string>();
        string prefix = integrated ? "Integrated" : refined ? "Refined" : "Previous";
        string output = integrated ? IntegratedOutput : Output;
        int shots = 0;
        int passes = 0;
        float releaseError = float.NaN;
        using var viewSize = new GameViewSize();
        void OnRelease(SwimmerBallInteraction source, BallReleaseKind kind)
        {
            if (source != actor.Interaction) return;
            if (kind == BallReleaseKind.Pass) passes++;
            if (kind != BallReleaseKind.Shot) return;
            shots++;
            releaseError = Vector3.Distance(ball.ShotOrigin, visual.EvaluatedBallGrip);
        }
        ball.Released += OnRelease;
        try
        {
            Vector3 origin = actor.Motor.Position;
            Vector3 initial = actor.Motor.Facing;
            foreach (int yaw in new[] { 0, -48, 48 })
            {
                Vector3 facing = Quaternion.AngleAxis(yaw, Vector3.up) * initial;
                actor.Motor.ResetPose(origin, Quaternion.LookRotation(facing));
                await Wait(.25f);
                Check(charge.BeginCharge(), "The charged-shot command was rejected.");
                await Wait(.44f);
                Frame(camera, Vector3.Lerp(ball.transform.position, visual.HeadPosition, .32f), facing, -1.55f, .34f);
                await Awaitable.EndOfFrameAsync();
                if (calibrate && yaw == 0)
                    WriteGripCalibration(visual, ball, integrated ? "Tools/Art/Athlete002ShotShoulder.json" : "Tools/Art/Athlete002LoadedGrip.json");
                var contact = MeasureHand(visual, ball);
                float gap = Vector3.Distance(ball.transform.position, visual.EvaluatedBallGrip);
                float support = Vector3.Dot(ball.transform.position - visual.EvaluatedPalm, actor.transform.forward);
                trace.Add($"{yaw:+0;-0;0} deg: vertex clearance {contact.clearance * 1000f:F1} mm, nearest joint {contact.joint}, " +
                    $"radial grip error {gap:F4}m, behind-ball support {support:F3}m, " +
                    $"contact bind vertex {contact.rest:F4}, outward bind vector {contact.outward:F4}, wrist relief {contact.weight:F0}%.");
                Check(gap < .020f && support > .045f && ball.Owner == actor.Interaction, "The evaluated carry must remain stable.");
                await Capture("Unity-" + prefix + "-Grip-" + (yaw + 48), output);
                if (yaw != 48) charge.CancelCharge();
            }
            Check(charge.ReleaseCharge(), "Release the ordinary shot.");
            Frame(camera, visual.HeadPosition + actor.transform.forward * .12f, actor.transform.forward, -2.55f, .50f);
            await Capture("Unity-" + prefix + "-Shot-Prepare", output);
            if (integrated)
            {
                for (int i = 0; i < 9; i++)
                {
                    await Capture($"Unity-Integrated-Shot-{i:00}", output);
                    await Wait(.018f);
                }
            }
            await Until(() => shots == 1, 1.45f, "The public charge command did not release one physical shot.");
            await Capture("Unity-" + prefix + "-Shot-Release", output);
            Check(releaseError < .018f && ball.LastReleaseSource == BallActionSource.HumanInput, "Physical release contact/source.");
            if (integrated)
            {
                trace.Add($"One physical shot, grip-origin error {releaseError:F4}m. Source {ball.LastReleaseSource}.");
                return string.Join("\n", trace);
            }
            actor.Motor.ResetPose(origin, Quaternion.LookRotation(initial));
            ball.ResetForRestart(origin + initial * .57f);
            Check(actor.Interaction.TryCollect(), "Staged legal ball pickup.");
            await Until(() => !ball.IsGathering, 1.5f, "Held ball did not gather.");
            Check(actor.GetComponent<SwimmerPassing>().TryPass(), "The existing pass command was rejected.");
            await Until(() => passes == 1, 1.65f, "The requested pass must release once.");
            trace.Add($"One physical shot, grip-origin error {releaseError:F4}m. One physical pass. Source {ball.LastReleaseSource}.");
            return string.Join("\n", trace);
        }
        finally
        {
            File.WriteAllLines(Path.Combine(output, prefix.ToLowerInvariant() + "-grip.txt"), trace);
            charge.CancelCharge();
            ball.Released -= OnRelease;
        }
    }

    public static Task<string> FakeSteal() => FakeStealCore(false);

    static async Task<string> FakeStealCore(bool integrated)
    {
        await Until(() => Milestone30BPreview.Active30KFixture == "FakeStealPractice", 27f, "The practice fixture did not stage.");
        var selection = Find<PlayerSelection>();
        var actor = selection.ActivePlayer;
        var pilot = Pilot(actor, true, integrated);
        string output = integrated ? IntegratedOutput : Output;
        var ball = Find<BallController>();
        var camera = Find<ArenaDeveloperCamera>();
        var steal = actor.GetComponent<SwimmerSteal>();
        var combat = actor.GetComponent<SwimmerCombatActions>();
        var source = new object();
        var pump = typeof(SwimmerCombatActions).GetProperty("Pump", BindingFlags.Instance | BindingFlags.NonPublic);
        var lateral = pump.PropertyType.GetField("Lateral", BindingFlags.Instance | BindingFlags.NonPublic);
        float Lateral() => (float)lateral.GetValue(pump.GetValue(combat));
        using var viewSize = new GameViewSize();
        try
        {
            await Wait(.26f);
            Frame(camera, pilot.HeadPosition + Vector3.up * .06f, actor.transform.forward, -2.5f);
            Check(combat.BeginFake(source), "The pilot must begin the original fake.");
            await Until(() => Lateral() > .94f, .80f, "The fake did not advance outward.");
            float outer = actor.transform.InverseTransformPoint(ball.transform.position).x;
            await Capture("Unity-Refined-Fake-Out", output);
            combat.EndFake(source);
            await Until(() => Lateral() < .05f, .75f, "The fake did not return.");
            float inner = actor.transform.InverseTransformPoint(ball.transform.position).x;
            Check(ball.Owner == actor.Interaction && Mathf.Abs(outer - inner) > .25f, "The fake moved sideways with the original owner.");
            var rival = Find<PrototypeRoster>().FieldPlayers.First(p => p.Team != actor.Team && p.FieldPosition == FieldPositionRole.CentreForward);
            Vector3 direction = actor.Motor.Facing;
            Vector3 at = actor.Motor.Position + direction * .90f + Vector3.Cross(Vector3.up, direction) * .22f;
            rival.Motor.ResetPose(at, Quaternion.LookRotation(-direction));
            ball.ResetForRestart(at - direction * .57f);
            Check(rival.Interaction.TryCollect(), "The exposed opponent must collect.");
            await Wait(.55f);
            Check(combat.BeginChallenge(false), "Physical steal reach did not start.");
            await Until(() => steal.LastResult is StealResult.Success or StealResult.Dislodged, .85f, "No swept ball contact.");
            Check(ball.Owner != rival.Interaction, "The swept reach must change possession.");
            await Capture("Unity-Refined-Steal", output);
            var result = $"Lateral travel {Mathf.Abs(outer - inner):F3}m, possession maintained. Swept steal {steal.LastResult}.";
            File.WriteAllText(Path.Combine(output, "refined-fake-steal.txt"), result);
            return result;
        }
        finally { combat.EndFake(source, true); }
    }

    public static Task<string> Keeper() => KeeperCore(false);

    static async Task<string> KeeperCore(bool integrated)
    {
        var match = Find<PrototypeMatch>();
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => IsRefined(k.Identity.GetComponentInChildren<RiggedSwimmerVisual>(), integrated));
        var visual = Pilot(keeper.Identity, true, integrated);
        string output = integrated ? IntegratedOutput : Output;
        var camera = Find<ArenaDeveloperCamera>();
        using var viewSize = new GameViewSize();
        await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession && keeper.enabled && camera.ViewIndex == 2,
            27f, "The high-shot fixture did not stage.");
        Vector3 facing = -keeper.DefendedGoal.transform.forward;
        Frame(camera, visual.HeadPosition + Vector3.up * .22f, facing, -2.95f, .48f);
        await Capture("Unity-Refined-Keeper-Ready", output);
        await Until(() => keeper.ThreateningShot || keeper.SaveAttempts > 0, 4f, "The high ball never reached the animated goalkeeper's threat window.");
        float maxPalm = float.MinValue;
        int frames = 0;
        float lastPicture = float.MinValue;
        float until = Time.time + .60f;
        while (Time.time < until)
        {
            Frame(camera, visual.HeadPosition + Vector3.up * .20f, facing, -2.95f, .48f);
            await Awaitable.EndOfFrameAsync();
            float height = Mathf.Max(visual.RightHand.position.y, visual.LeftHand.position.y) - keeper.Ball.SurfaceHeight;
            if (height > maxPalm + .012f)
            {
                maxPalm = height;
                Save("Unity-Refined-Keeper-Peak", output);
            }
            if (frames < 3 && Time.time - lastPicture >= .14f)
            {
                lastPicture = Time.time;
                Save("Unity-Refined-Keeper-Elevation-" + frames, output);
                frames++;
            }
            await Awaitable.NextFrameAsync();
        }
        string result = $"Physical high-ball threat, {keeper.SaveAttempts} save attempts, peak wrist {maxPalm:F3}m above water in sampled window.";
        File.WriteAllText(Path.Combine(output, "refined-keeper.txt"), result);
        return result;
    }

    public static async Task<string> Swim()
    {
        var match = Find<PrototypeMatch>();
        var selection = Find<PlayerSelection>();
        var camera = Find<ArenaDeveloperCamera>();
        await Until(() => match.IsPlaying && camera.ViewIndex == 2 && selection.ActivePlayer != null, 27f, "Swim fixture readiness.");
        var actor = selection.ActivePlayer;
        var pilot = Pilot(actor, true);
        var input = actor.GetComponent<SwimmerInput>();
        bool prior = input.enabled;
        using var viewSize = new GameViewSize();
        try
        {
            await Wait(.24f);
            Vector3 direction = actor.Motor.Facing;
            Vector3 start = actor.Motor.Position;
            Frame(camera, pilot.HeadPosition - Vector3.up * .33f, direction, 3.15f, -.24f);
            await Capture("Unity-Refined-Eggbeater");
            input.enabled = false;
            actor.Motor.SetMoveInput(new Vector2(direction.x, direction.z));
            for (int i = 0; i < 3; i++)
            {
                await Wait(.26f);
                Frame(camera, pilot.HeadPosition - Vector3.up * .33f, direction, 3.15f, -.24f);
                await Capture("Unity-Refined-Freestyle-" + i);
            }
            float distance = Vector3.Distance(start, actor.Motor.Position);
            Check(distance > 1f && pilot.Locomotion > .5f, "Real motor distance and locomotion.");
            var result = $"Advancing live eggbeater and freestyle poses, movement {distance:F2}m.";
            File.WriteAllText(Path.Combine(Output, "refined-swim.txt"), result);
            return result;
        }
        finally
        {
            input.enabled = prior;
            actor.Motor.SetMoveInput(Vector2.zero);
        }
    }

    public static string State() => $"Scene {EditorSceneManager.GetActiveScene().path}, dirty {EditorSceneManager.GetActiveScene().isDirty}, " +
        $"Play {EditorApplication.isPlaying}, entry {AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)}";

    static Vector3 LocalBone(RiggedSwimmerVisual athlete, HumanBodyBones bone) =>
        athlete.transform.root.InverseTransformPoint(athlete.GetComponent<Animator>().GetBoneTransform(bone).position);

    static bool IsRefined(RiggedSwimmerVisual visual, bool integrated = false) => visual != null && visual.GetComponentsInChildren<SkinnedMeshRenderer>()
        .Any(r => r.name == "AthleteBody" && AssetDatabase.GetAssetPath(r.sharedMesh).Contains(integrated ? "/Integrated Pilot/" : "/Refinement/"));

    static RiggedSwimmerVisual Pilot(SwimmerIdentity actor, bool refined, bool integrated = false)
    {
        var visual = actor.GetComponentInChildren<RiggedSwimmerVisual>();
        Check(IsRefined(visual, integrated) == refined && visual.SupportsEvaluatedGrip, "The expected evaluated pilot must be in the fixture.");
        return visual;
    }

    static (float clearance, string joint, Vector3 rest, Vector3 outward, float weight) MeasureHand(RiggedSwimmerVisual pilot, BallController ball)
    {
        var body = Body(pilot);
        var mesh = new Mesh();
        try
        {
            body.BakeMesh(mesh);
            var nearest = mesh.vertices.Select((vertex, i) => (point: body.transform.TransformPoint(vertex), i))
                .Where(point => Vector3.Distance(pilot.RightHand.position, point.point) < .29f)
                .OrderBy(point => (point.point - ball.transform.position).sqrMagnitude).First();
            var closest = nearest.point;
            var bone = pilot.RightHand.GetComponentsInChildren<Transform>().Append(pilot.RightHand.parent)
                .OrderBy(transform => (transform.position - closest).sqrMagnitude).First().name;
            using var data = MeshUtility.AcquireReadOnlyMeshData(body.sharedMesh);
            using var vertices = new NativeArray<Vector3>(data[0].vertexCount, Allocator.Temp);
            data[0].GetVertices(vertices);
            var outward = (closest - ball.transform.position).normalized;
            int wrist = Array.IndexOf(body.bones, pilot.RightHand);
            var restDirection = body.sharedMesh.bindposes[wrist].inverse.MultiplyVector(pilot.RightHand.InverseTransformDirection(outward)).normalized;
            int shape = body.sharedMesh.GetBlendShapeIndex("LoadedWristRelief");
            return (Vector3.Distance(closest, ball.transform.position) - ball.Radius, bone,
                vertices[nearest.i], restDirection, shape >= 0 ? body.GetBlendShapeWeight(shape) : 0f);
        }
        finally { Object.Destroy(mesh); }
    }

    static SkinnedMeshRenderer Body(RiggedSwimmerVisual actor) =>
        actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");

    static void WriteGripCalibration(RiggedSwimmerVisual pilot, BallController ball, string path)
    {
        var renderer = Body(pilot);
        var bindings = renderer.sharedMesh.bindposes;
        string Number(float value) => value.ToString("R", CultureInfo.InvariantCulture);
        var matrices = renderer.bones.Select((bone, i) => (bone, i))
            .Select(item =>
            {
                var transform = renderer.transform.worldToLocalMatrix * item.bone.localToWorldMatrix * bindings[item.i];
                var rowMajor = Enumerable.Range(0, 16).Select(i => Number(transform[i / 4, i % 4]));
                return $"  {{\"name\": \"{item.bone.name}\", \"matrix\": [{string.Join(", ", rowMajor)}]}}";
            }).ToArray();
        Check(matrices.Length == 66, "The calibrated sample must contain the production rig.");
        var center = renderer.transform.InverseTransformPoint(ball.transform.position);
        var radius = ball.Radius / renderer.transform.lossyScale.x;
        File.WriteAllText(path, "{\n" +
            "\"meshBallCenter\": " + JsonUtility.ToJson(center) + ",\n" +
            "\"meshBallRadius\": " + Number(radius) + ",\n" +
            "\"bones\": [\n" + string.Join(",\n", matrices) + "\n]\n}\n");
    }

    static void Frame(ArenaDeveloperCamera camera, Vector3 target, Vector3 facing, float distance, float lift = .68f)
    {
        var point = camera.viewpoints[2];
        point.position = target - Vector3.Cross(Vector3.up, facing) * distance + facing * .58f + Vector3.up * lift;
        point.LookAt(target);
        camera.GetComponent<Camera>().fieldOfView = 39f;
        camera.SetView(2);
    }

    static void ValidateImportedCorrectives(Mesh mesh, List<string> trace)
    {
        var deltas = new Vector3[mesh.vertexCount];
        for (int shape = 0; shape < mesh.blendShapeCount; shape++)
        {
            mesh.GetBlendShapeFrameVertices(shape, 0, deltas, null, null);
            float max = deltas.Max(x => x.magnitude);
            Check(max <= .039f, $"Imported corrective {mesh.GetBlendShapeName(shape)} unexpectedly moved the rest geometry by {max:F4} m.");
            trace.Add($"{mesh.GetBlendShapeName(shape)} maximum imported vertex delta {max:F4}m.");
        }
    }

    static async Task KeyPress(Keyboard keyboard, Key key, Func<bool> accepted)
    {
        for (int attempt = 0; attempt < 3 && !accepted(); attempt++)
        {
            EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
            keyboard.MakeCurrent();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            await Wait(.085f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Wait(.085f);
        }
        Check(accepted(), $"Input System key {key} did not reach the review.");
    }

    static async Task Capture(string name, string output = Output)
    {
        await Awaitable.NextFrameAsync();
        await Awaitable.EndOfFrameAsync();
        Save(name, output);
        await Awaitable.NextFrameAsync();
    }

    static void Save(string name, string output = Output) => ScreenCapture.CaptureScreenshot(Path.GetFullPath(Path.Combine(output, name + ".png")));

    static async Task Wait(float time)
    {
        float end = Time.realtimeSinceStartup + time;
        while (Time.realtimeSinceStartup < end) await Awaitable.NextFrameAsync();
    }

    static async Task Until(Func<bool> test, float timeout, string message)
    {
        float end = Time.realtimeSinceStartup + timeout;
        while (!test())
        {
            Check(Application.isPlaying && Time.realtimeSinceStartup < end, message);
            await Awaitable.NextFrameAsync();
        }
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>() ?? throw new InvalidOperationException(typeof(T).Name);
    static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    sealed class GameViewSize : IDisposable
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        readonly EditorWindow window;
        readonly PropertyInfo selection;
        readonly object group;
        readonly int previous, temporary;

        public GameViewSize()
        {
            var assembly = typeof(UnityEditor.Editor).Assembly;
            var type = assembly.GetType("UnityEditor.GameView");
            window = EditorWindow.GetWindow(type);
            selection = type.GetProperty("selectedSizeIndex", Flags);
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance", Flags).GetValue(null);
            group = sizesType.GetMethod("GetGroup", Flags).Invoke(sizes,
                new[] { type.GetProperty("currentSizeGroupType", Flags).GetValue(window) });
            var sizeType = Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), sizeType, 1440, 810, "33A.1 capture");
            previous = (int)selection.GetValue(window);
            group.GetType().GetMethod("AddCustomSize", Flags).Invoke(group, new[] { size });
            temporary = (int)group.GetType().GetMethod("GetTotalCount", Flags).Invoke(group, null) - 1;
            selection.SetValue(window, temporary);
            window.Focus();
        }

        public void Dispose()
        {
            selection.SetValue(window, previous);
            group.GetType().GetMethod("RemoveCustomSize", Flags).Invoke(group, new object[] { temporary });
        }
    }
}

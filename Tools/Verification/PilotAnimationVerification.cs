using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.WaterVisuals;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

public static class PilotAnimationVerification
{
    const string Output = "docs/Evidence/Milestone33A2";

    public static async Task<string> Comparison()
    {
        var review = Object.FindAnyObjectByType<AthleteRefinementReview>();
        review.SetSubject(0);
        await Capture("Source-A-pose");
        review.SetSubject(2);
        await Capture("Calibrated-A-pose");
        review.SetReference(false);
        var rows = new System.Collections.Generic.List<string> {
            "Clip,Subject,Phase,Left area<35%,Left counted,Right area<35%,Right counted,Left wrist bend deg,Right wrist bend deg"
        };
        for (int subject = 1; subject <= 2; subject++)
        {
            review.SetSubject(subject);
            var actor = review.actors[subject - 1];
            actor.GetComponent<AthleteEquipment>().SetCapWorn(false);
            var body = Body(actor);
            var animator = actor.GetComponent<Animator>();
            for (int motion = 0; motion < review.motions.Length; motion++)
            {
                review.Paused = true;
                review.View = motion == 1 || motion == 2 ? 1 : 0;
                review.SetMotion(motion);
                var clip = review.motions[motion];
                for (int phase = 0; phase < 12; phase++)
                {
                    review.Sample(clip.length * phase / 12f);
                    await Awaitable.NextFrameAsync();
                    await Awaitable.EndOfFrameAsync();
                    rows.Add($"{clip.name},{subject},{phase},{ShoulderAreas(body)},{Wrists(animator)}");
                    if (phase == 3 && (motion == 0 || motion == 6 || motion == 7))
                        await Capture($"Subject-{subject}-{clip.name}");
                    if (phase == 3 && (motion == 0 || motion == 6))
                    {
                        review.View = 2;
                        await Capture($"Subject-{subject}-{clip.name}-Rear");
                        review.View = 0;
                    }
                }
                if (motion != 1 && motion != 2) continue;
                review.Sample(0);
                review.Paused = false;
                int frame = Time.frameCount;
                for (int i = 0; i < 9; i++)
                {
                    float target = clip.length * i / 9f;
                    while (review.MotionTime < target) await Awaitable.NextFrameAsync();
                    await Capture($"Subject-{subject}-{clip.name}-{i:00}");
                }
                if (Time.frameCount - frame < 9) throw new InvalidOperationException("The swimming sequence did not advance.");
            }
        }
        File.WriteAllLines($"{Output}/comparison-sampled-poses.csv", rows);
        review.SetMotion(0);
        review.View = 4;
        for (int kit = 0; kit < review.integratedKits.Length; kit++)
        {
            review.SetKit(kit, 0);
            await Capture("Kit-" + review.integratedKits[kit].name.Replace(' ', '-'));
        }
        review.View = 5;
        var equipment = review.actors[1].GetComponent<AthleteEquipment>();
        equipment.SetCapWorn(true);
        for (int color = 0; color < 3; color++)
        {
            review.SetKit(0, color);
            await Capture("Fitted-Cap-" + new[] {"Blue", "White", "Red"}[color]);
        }
        equipment.SetCapWorn(false);
        await Capture("Fitted-Cap-Off");
        review.SetSubject(1);
        review.actors[0].GetComponent<AthleteEquipment>().SetCapWorn(true);
        await Capture("Previous-Cap");
        review.SetSubject(2);
        review.SetMotion(1);
        review.View = 6;
        for (int i = 0; i < 4; i++)
        {
            review.Sample(review.motions[1].length * i / 4f);
            await Capture($"Wrist-{i}");
        }
        var input = InputSystem.settings;
        var priorInput = input.editorInputBehaviorInPlayMode;
        var priorBackground = input.backgroundBehavior;
        input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await KeyPress(keyboard, Key.Minus);
            if (review.PlaybackSpeed != .5f) throw new InvalidOperationException("Slow-motion key did not change playback.");
            await KeyPress(keyboard, Key.F3);
            if (review.View != 2) throw new InvalidOperationException("Rear view key did not reach the viewer.");
            await KeyPress(keyboard, Key.H);
            if (!equipment.CapWorn || !equipment.NumberRenderer.enabled) throw new InvalidOperationException("Cap and number visibility did not toggle.");
            await KeyPress(keyboard, Key.T);
            if (Body(review.actors[1]).sharedMaterial != review.integratedKits[1]) throw new InvalidOperationException("T did not advance the integrated kit.");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            input.editorInputBehaviorInPlayMode = priorInput;
            input.backgroundBehavior = priorBackground;
        }
        return $"Compared {rows.Count - 1} sampled poses, captured advancing cycles and verified the slow-motion, camera, cap and kit keys.";
    }

    public static Task<string> IsolatedPacing() => FramePacing("isolated", 240);
    public static Task<string> MatchPacing() => FramePacing("match", 240);
    public static Task<string> PilotPacing() => FramePacing("pilot", 240);
    public static Task<string> OriginalPacing() => FramePacing("original", 240);

    static async Task<string> FramePacing(string name, int count)
    {
        var selection = Object.FindAnyObjectByType<PlayerSelection>();
        var review = Object.FindAnyObjectByType<AthleteRefinementReview>();
        var match = Object.FindAnyObjectByType<PrototypeMatch>();
        var camera = Object.FindAnyObjectByType<ArenaDeveloperCamera>();
        if (review == null)
        {
            float deadline = Time.realtimeSinceStartup + 22f;
            while (!match.IsPlaying || match.AwaitingOpeningPossession || selection.ActivePlayer == null ||
                   (name != "match" && camera.ViewIndex != 2))
            {
                if (Time.realtimeSinceStartup > deadline) throw new InvalidOperationException("The live pacing fixture did not settle.");
                await Awaitable.NextFrameAsync();
            }
        }
        if (review != null)
        {
            review.SetSubject(2);
            review.SetReference(false);
            review.SetMotion(1);
            review.Paused = false;
        }
        var actor = selection != null ? selection.ActivePlayer : null;
        if (actor == null && review == null) throw new InvalidOperationException("The live swimming fixture has no selected athlete.");
        var activeVisual = actor != null ? actor.GetComponentInChildren<RiggedSwimmerVisual>() : review.actors[1];
        var roster = Object.FindAnyObjectByType<PrototypeRoster>();
        var visual = name == "match" ? roster.Members.Select(p => p.GetComponentInChildren<RiggedSwimmerVisual>())
            .Single(v => AssetDatabase.GetAssetPath(Body(v).sharedMesh).Contains("/Integrated Pilot/")) : activeVisual;
        var animator = visual.GetComponent<Animator>();
        var controller = animator.runtimeAnimatorController;
        var stamina = actor != null ? actor.GetComponent<SwimmerStamina>() : null;
        var input = actor != null ? actor.GetComponent<SwimmerInput>() : null;
        bool drive = actor != null && name != "match";
        bool prior = input != null && input.enabled;
        var frames = new double[count];
        var rows = new string[count + 1];
        rows[0] = "Frame,dt ms,Anim phase,Move,Animator ns,GC bytes";
        var markers = new System.Collections.Generic.List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable(markers);
        string marker = markers.Select(marker => ProfilerRecorderHandle.GetDescription(marker).Name)
            .FirstOrDefault(marker => marker == "Animators.Update" || marker == "Animator.Update");
        using var anim = marker == null ? default : ProfilerRecorder.StartNew(ProfilerCategory.Animation, marker);
        using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        var rawAnim = new long[count];
        var rawGc = new long[count];
        var phase = new float[count];
        var move = new float[count];
        int firstFrame = Time.frameCount;
        try
        {
            if (drive)
            {
                input.enabled = false;
                var facing = actor.Motor.Facing;
                actor.Motor.SetMoveInput(new Vector2(facing.x, facing.z));
            }
            for (int i = 0; i < count; i++)
            {
                if (drive && i == count / 3) stamina.RequestSprint(true);
                if (drive && i == count * 2 / 3) stamina.RequestSprint(false);
                if (drive && i == count * 5 / 6) actor.Motor.SetMoveInput(Vector2.zero);
                await Awaitable.NextFrameAsync();
                frames[i] = Time.unscaledDeltaTime * 1000.0;
                rawAnim[i] = anim.Valid ? anim.LastValue : -1;
                rawGc[i] = gc.Valid ? gc.LastValue : -1;
                phase[i] = controller != null ? animator.GetCurrentAnimatorStateInfo(0).normalizedTime :
                    review.MotionTime / review.motions[1].length;
                move[i] = controller != null ? animator.GetFloat("Move") : 1f;
            }
            for (int i = 0; i < count; i++)
                rows[i+1] = FormattableString.Invariant($"{firstFrame + i + 1},{frames[i]:F3},{phase[i]:F5},{move[i]:F4},{rawAnim[i]},{rawGc[i]}");
            File.WriteAllLines($"{Output}/pacing-{name}.csv", rows);
            if (name == "match")
            {
                await Capture("Production-Gameplay-Camera");
                if (!match.IsPlaying || roster.Members.Count() != 14 || Object.FindObjectsByType<BallController>().Length != 1)
                    throw new InvalidOperationException("The match sample requires advancing play, 14 athletes and the official ball.");
            }
            var sorted = frames.OrderBy(v => v).ToArray();
            var text = $"{name}: {count} frames, p50 {sorted[count/2]:F2} ms, p95 {sorted[(int)(count*.95)]:F2} ms, " +
                $"max {sorted[^1]:F2} ms, {frames.Count(v => v > 25)} over 25 ms, " +
                $"Move max {move.Max():F2}, phase resets {Enumerable.Range(1,count-1).Count(i => phase[i] < phase[i-1])}, " +
                $"Animator marker {marker ?? "unavailable"} mean {rawAnim.Average():F0} ns; " +
                $"whole frame GC {rawGc.Average():F0} B mean; controller {controller?.name}, mode {animator.updateMode}, " +
                $"rigidbody {actor?.GetComponent<Rigidbody>()?.interpolation}.";
            File.WriteAllText($"{Output}/pacing-{name}.txt", text);
            return text;
        }
        finally
        {
            if (drive)
            {
                stamina.RequestSprint(false);
                actor.Motor.SetMoveInput(Vector2.zero);
                input.enabled = prior;
            }
        }
    }

    static async Task Capture(string name)
    {
        await Awaitable.NextFrameAsync();
        await Awaitable.EndOfFrameAsync();
        ScreenCapture.CaptureScreenshot(Path.GetFullPath($"{Output}/{name}.png"));
        await Awaitable.NextFrameAsync();
    }

    static async Task KeyPress(Keyboard keyboard, Key key)
    {
        keyboard.MakeCurrent();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        await Awaitable.NextFrameAsync();
    }

    public static async Task<string> Baseline()
    {
        Directory.CreateDirectory(Output);
        var review = Object.FindAnyObjectByType<AthleteRefinementReview>();
        foreach (var item in review.actors)
            item.GetComponent<Animator>().runtimeAnimatorController = null;
        review.SetReference(false);
        review.SetSubject(3);
        review.Paused = true;
        var actor = review.actors[2];
        actor.GetComponent<AthleteEquipment>().SetCapWorn(false);
        var body = Body(actor);
        var correction = actor.GetComponent<AthletePoseCorrectives>() ?? actor.gameObject.AddComponent<AthletePoseCorrectives>();
        correction.SetBody(body);
        var result = new System.Collections.Generic.List<string>();
        for (int motion = 0; motion < 5; motion++)
        {
            review.SetMotion(motion);
            float length = review.motions[motion].length;
            for (int phase = 0; phase < 12; phase++)
            {
                review.Sample(length * phase / 12f);
                await Awaitable.NextFrameAsync();
                await Awaitable.EndOfFrameAsync();
                var areas = ShoulderAreas(body);
                var wrist = Wrists(actor.GetComponent<Animator>());
                result.Add($"{review.motions[motion].name},{phase},{areas},{wrist}");
                if (phase == 3 && motion < 4)
                {
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath($"{Output}/Baseline-{motion}-Front.png"));
                    await Awaitable.NextFrameAsync();
                    review.View = 1;
                    await Awaitable.NextFrameAsync();
                    await Awaitable.EndOfFrameAsync();
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath($"{Output}/Baseline-{motion}-Side.png"));
                    await Awaitable.NextFrameAsync();
                    review.View = 0;
                }
            }
        }
        result.Insert(0, "Clip,Sample,Left area<35%,Left counted,Right area<35%,Right counted,Left wrist bend deg,Right wrist bend deg");
        File.WriteAllLines($"{Output}/baseline-sampled-poses.csv", result);
        return $"Examined {result.Count-1} poses, {body.sharedMesh.blendShapeCount} shapes, active {correction.enabled}.";
    }

    static SkinnedMeshRenderer Body(RiggedSwimmerVisual actor) =>
        actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");

    static string Wrists(Animator animator)
    {
        float Bend(HumanBodyBones elbowBone, HumanBodyBones wristBone, string knuckleName)
        {
            var elbow = animator.GetBoneTransform(elbowBone);
            var wrist = animator.GetBoneTransform(wristBone);
            var knuckle = wrist.Find(knuckleName);
            return Vector3.Angle(wrist.position - elbow.position, knuckle.position - wrist.position);
        }
        return FormattableString.Invariant($"{Bend(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "middle_01_l"):F1},{Bend(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "middle_01_r"):F1}");
    }

    static string ShoulderAreas(SkinnedMeshRenderer body)
    {
        var mesh = new Mesh();
        try
        {
            body.BakeMesh(mesh);
            using var data = MeshUtility.AcquireReadOnlyMeshData(body.sharedMesh);
            using var vertices = new Unity.Collections.NativeArray<Vector3>(data[0].vertexCount, Unity.Collections.Allocator.Temp);
            data[0].GetVertices(vertices);
            var rest = body.sharedMesh.bindposes;
            var bones = body.bones;
            var left = rest[Array.FindIndex(bones, b => b.name == "upperarm_l")].inverse.GetPosition();
            var right = rest[Array.FindIndex(bones, b => b.name == "upperarm_r")].inverse.GetPosition();
            var points = mesh.vertices;
            var triangles = mesh.triangles;
            var total = new int[2];
            var shrunk = new int[2];
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                var center = (vertices[a] + vertices[b] + vertices[c]) / 3f;
                int side = Vector3.Distance(center, left) < .15f ? 0 : Vector3.Distance(center, right) < .15f ? 1 : -1;
                if (side < 0) continue;
                float bindArea = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]).magnitude;
                if (bindArea < 1e-7f) continue;
                total[side]++;
                if (Vector3.Cross(points[b] - points[a], points[c] - points[a]).magnitude < .35f * bindArea) shrunk[side]++;
            }
            return $"{shrunk[0]},{total[0]},{shrunk[1]},{total[1]}";
        }
        finally { Object.Destroy(mesh); }
    }
}

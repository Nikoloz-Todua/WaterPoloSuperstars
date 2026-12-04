using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.Hub;
using UnityEditor;
using Unity.Collections;
using Unity.Profiling;
using UnityEngine;
using Object = UnityEngine.Object;

public static class AthleteLowerBodyVerification
{
    const string PreviousEvidence = "docs/Evidence/Milestone33A4/";
    const string DynamicEvidence = "docs/Evidence/Milestone33A4B/";
    const int Width = 288, Height = 232, Samples = 24;
    static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    public static Task<string> Before() => Capture("Before");
    public static Task<string> After() => Capture("After");
    public static Task<string> DynamicBefore() => Capture("Before", true);
    public static Task<string> DynamicAfter() => Capture("After", true);

    public static async Task<string> HeadAndShoulders()
    {
        var hub = Object.FindAnyObjectByType<HubView>();
        var catalog = AssetDatabase.LoadAssetAtPath<AthleteStudioCatalog>(AthleteStudioSetup.Folder + "/Athlete Studio Catalog.asset");
        var athletes = catalog.athletes;
        var report = new List<string> { "variant,move,phase,head_scale_x,head_scale_y,head_scale_z,projected_head_width_m,shoulder_centers_width_m,axilla_triangles_over_2x,axilla_triangles_below_0.35x" };
        const int columnCount = 6;
        var sheet = new Texture2D(Width * columnCount, Height * 2, TextureFormat.RGB24, false);
        var target = new RenderTexture(Width, Height, 24);
        var camera = new GameObject("Matched head evidence camera").AddComponent<Camera>();
        var baked = new Mesh();
        try
        {
            for (int variant = 0; variant < 2; variant++)
            {
                catalog.athletes = (AthleteStudioCatalog.Athlete[])athletes.Clone();
                if (variant == 0) catalog.athletes[0].prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                    AthleteStudioSetup.Folder + "/Studio Athlete 33A4.prefab");
                hub.Show("Tactics");
                hub.Show("Athlete Studio");
                await Awaitable.NextFrameAsync();
                var stage = Object.FindAnyObjectByType<AthleteStudioStage>();
                var actor = stage.PreviewAthlete;
                var animator = actor.GetComponent<Animator>();
                var head = animator.GetBoneTransform(HumanBodyBones.Head);
                var left = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                var right = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                var body = actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
                var rendererAsset = catalog.athletes[0].prefab.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
                var toActor = catalog.athletes[0].prefab.transform.worldToLocalMatrix * rendererAsset.transform.localToWorldMatrix;
                var mesh = body.sharedMesh;
                using var meshData = MeshUtility.AcquireReadOnlyMeshData(mesh);
                using var points = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Persistent);
                using var indices = new NativeArray<int>((int)mesh.GetIndexCount(0), Allocator.Persistent);
                meshData[0].GetVertices(points);
                meshData[0].GetIndices(indices, 0);
                var face = new List<int>();
                var axilla = new List<(int a, int b, int c, float area)>();
                for (int i = 0; i < points.Length; i++)
                {
                    var p = toActor.MultiplyPoint3x4(points[i]);
                    if (p.y > 1.68f && p.y < 1.86f && Mathf.Abs(p.x) < .112f) face.Add(i);
                }
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                    var p = toActor.MultiplyPoint3x4((points[a] + points[b] + points[c]) / 3f);
                    float area = Vector3.Cross(points[b] - points[a], points[c] - points[a]).magnitude;
                    if (area > 1e-8f && p.y > 1.27f && p.y < 1.58f && Mathf.Abs(p.x) is > .135f and < .364f)
                        axilla.Add((a, b, c, area));
                }
                camera.CopyFrom(stage.PreviewCamera);
                camera.enabled = false;
                camera.targetTexture = target;
                camera.aspect = (float)Width / Height;
                camera.orthographicSize = .46f;
                var pose = new List<Vector3>();
                var motionTime = typeof(AthleteStudioStage).GetProperty(nameof(AthleteStudioStage.MotionTime));
                var dirty = typeof(AthleteStudioStage).GetField("dirty", Private);
                for (int move = 0; move <= 5; move++)
                {
                    if (move is not (0 or 4 or 5)) continue;
                    stage.SelectMove(move);
                    stage.Playing = false;
                    int sampleCount = move == 0 ? 1 : 24;
                    for (int i = 0; i < sampleCount; i++)
                    {
                        motionTime.SetValue(stage, i * catalog.moves[move].clip.length / 24f);
                        dirty.SetValue(stage, true);
                        await Awaitable.NextFrameAsync();
                        await Awaitable.EndOfFrameAsync();
                        body.BakeMesh(baked);
                        baked.GetVertices(pose);
                        float low = float.PositiveInfinity, high = float.NegativeInfinity;
                        foreach (int vertex in face)
                        {
                            float x = actor.transform.InverseTransformPoint(body.transform.TransformPoint(pose[vertex])).x;
                            low = Mathf.Min(x, low);
                            high = Mathf.Max(x, high);
                        }
                        float shoulders = Mathf.Abs(Vector3.Dot(left.position - right.position, actor.transform.right));
                        var ratios = axilla.Select(t => Area(pose, t.a, t.b, t.c) / t.area).ToArray();
                        Vector3 scale = head.lossyScale;
                        report.Add(FormattableString.Invariant($"{variant},{catalog.moves[move].name},{i},{scale.x:F5},{scale.y:F5},{scale.z:F5},{high - low:F5},{shoulders:F5},{ratios.Count(r => r > 2f)},{ratios.Count(r => r < .35f)}"));
                        int column = move == 0 ? 0 : move == 4 ? i switch { 3 => 1, 8 => 2, 15 => 3, 21 => 4, _ => -1 }
                            : i == 9 ? 5 : -1;
                        if (column < 0) continue;
                        Vector3 aim = head.position - Vector3.up * .14f;
                        camera.transform.SetPositionAndRotation(aim + Vector3.forward * 4f, Quaternion.LookRotation(Vector3.back));
                        camera.Render();
                        var active = RenderTexture.active;
                        RenderTexture.active = target;
                        sheet.ReadPixels(new Rect(0, 0, Width, Height), column * Width, (1 - variant) * Height, false);
                        RenderTexture.active = active;
                    }
                }
                hub.Show("Lobby");
            }
            File.WriteAllBytes(DynamicEvidence + "Matched-Head-and-Shoulders.png", sheet.EncodeToPNG());
            File.WriteAllLines(DynamicEvidence + "head-and-shoulders.csv", report);
            return "Compared face and shoulder proportions on the 33A.4 and 33A.4B Studio prefabs at fixed optical scale.";
        }
        finally
        {
            catalog.athletes = athletes;
            hub.Show("Lobby");
            Object.Destroy(baked);
            Object.Destroy(sheet);
            Object.Destroy(camera.gameObject);
            target.Release();
            Object.Destroy(target);
        }
    }

    static async Task<string> Capture(string label, bool dynamic = false)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Enter Boot Play Mode first.");
        var hub = Object.FindAnyObjectByType<HubView>();
        if (hub == null) throw new InvalidOperationException("Boot must reach MainLobby.");
        var catalog = AssetDatabase.LoadAssetAtPath<AthleteStudioCatalog>(AthleteStudioSetup.Folder + "/Athlete Studio Catalog.asset");
        var originalAthletes = catalog.athletes;
        var originalMoves = catalog.moves;
        if (label == "Before" && !dynamic)
        {
            var baseline = AssetDatabase.LoadAssetAtPath<GameObject>(AthleteStudioSetup.Folder + "/Studio Athlete.prefab");
            catalog.athletes = (AthleteStudioCatalog.Athlete[])originalAthletes.Clone();
            catalog.athletes[0].prefab = baseline;
            catalog.moves = (AthleteStudioCatalog.Move[])originalMoves.Clone();
            catalog.moves[4].clip = ProductionClip("WaterPoloFreestyle");
            catalog.moves[5].clip = ProductionClip("WaterPoloSprint");
            for (int i = 0; i < catalog.moves.Length; i++) catalog.moves[i].legs = default;
        }
        try { return await CaptureStage(label, hub, catalog, dynamic); }
        finally
        {
            catalog.athletes = originalAthletes;
            catalog.moves = originalMoves;
            hub.Show("Lobby");
        }
    }

    static AnimationClip ProductionClip(string name) => AssetDatabase.LoadAllAssetsAtPath(AuthenticAthleteMotionSetup.Root + "/" + name + ".fbx")
        .OfType<AnimationClip>().Single(clip => clip.name == name);

    static async Task<string> CaptureStage(string label, HubView hub, AthleteStudioCatalog catalog, bool dynamic)
    {
        string Evidence = dynamic ? DynamicEvidence : PreviousEvidence;
        hub.Show("Tactics");
        hub.Show("Athlete Studio");
        await Awaitable.NextFrameAsync();
        var stage = Object.FindAnyObjectByType<AthleteStudioStage>();
        var actor = stage.PreviewAthlete;
        var animator = actor.GetComponent<Animator>();
        var body = actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
        var mesh = body.sharedMesh;
        using var meshData = MeshUtility.AcquireReadOnlyMeshData(mesh);
        using var vertexBuffer = new NativeArray<Vector3>(mesh.vertexCount, Allocator.Persistent);
        using var indexBuffer = new NativeArray<int>((int)mesh.GetIndexCount(0), Allocator.Persistent);
        meshData[0].GetVertices(vertexBuffer);
        meshData[0].GetIndices(indexBuffer, 0);
        var points = vertexBuffer.ToArray();
        var triangles = indexBuffer.ToArray();
        var bind = mesh.bindposes;
        var bones = body.bones;
        var root = actor.transform.parent;
        var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        var head = animator.GetBoneTransform(HumanBodyBones.Head);
        var sourceBody = catalog.athletes[0].prefab.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
        var toActor = catalog.athletes[0].prefab.transform.worldToLocalMatrix * sourceBody.transform.localToWorldMatrix;
        var anchor = toActor.MultiplyPoint3x4(bind[Array.FindIndex(bones, b => b == hips)].inverse.GetColumn(3));
        var region = new List<(int a, int b, int c, float area, bool hip)>();
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            Vector3 center = toActor.MultiplyPoint3x4((points[a] + points[b] + points[c]) / 3f);
            if (Mathf.Abs(center.x - anchor.x) > .285f || center.y > anchor.y + .09f || center.y < anchor.y - .59f) continue;
            float area = Area(points, a, b, c);
            if (area < 1e-8f) continue;
            region.Add((a, b, c, area, center.y > anchor.y - .29f));
        }
        if (!region.Any(t => t.hip) || !region.Any(t => !t.hip))
            throw new InvalidOperationException($"Missing regions. Anchor {anchor:F3}, mesh {mesh.bounds}.");
        var feet = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot };
        var shins = new[] { HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg };
        var thighs = new[] { HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg };
        var toes = new[] { HumanBodyBones.LeftToes, HumanBodyBones.RightToes };
        var rows = new List<string> {"move,phase,hip triangles,hip area > 2x,hip area < .35x,hip max area ratio,knee triangles,knee area > 2x,knee area < .35x,knee max area ratio,left knee deg,right knee deg,left shin to toes deg,right shin to toes deg,left ankle step deg,right ankle step deg"};
        var clipInfo = new List<string> { "move,clip,seconds,fps,isHumanoid,loop,imported bindings" };
        var matrices = new List<string> {"move,phase,bone,m00,m01,m02,m03,m10,m11,m12,m13,m20,m21,m22,m23"};
        var shapes = new List<string> { "move,phase,shape,weight" };
        var joints = new List<string> { "move,phase,joint,x,y,z,w" };
        var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
        var measuredJoints = new[] { HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm,
            HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg };
        var camera = new GameObject("Lower body evidence camera").AddComponent<Camera>();
        camera.CopyFrom(stage.PreviewCamera);
        camera.enabled = false;
        var target = new RenderTexture(Width, Height, 24);
        camera.targetTexture = target;
        camera.aspect = (float)Width / Height;
        var baked = new Mesh();
        var posed = new List<Vector3>(mesh.vertexCount);
        var priorFoot = new Quaternion[2];
        var motionTime = typeof(AthleteStudioStage).GetProperty(nameof(AthleteStudioStage.MotionTime));
        var dirty = typeof(AthleteStudioStage).GetField("dirty", Private);
        var measurements = new List<string>();
        Directory.CreateDirectory(Evidence);
        try
        {
            for (int index = 0; index <= 14; index++)
            {
                var move = catalog.moves[index];
                clipInfo.Add(FormattableString.Invariant($"{move.name},{move.clip.name},{move.clip.length:R},{move.clip.frameRate:R},{move.clip.humanMotion},{move.clip.isLooping},{AnimationUtility.GetCurveBindings(move.clip).Length}"));
                float duration = move.motion == AthleteStudioCatalog.Motion.Clip ? move.clip.length
                    : move.motion == AthleteStudioCatalog.Motion.Hold ? (label == "Before" ? 1.2f : move.clip.length) : 1.45f;
                stage.SelectMove(index);
                stage.Playing = false;
                bool sheet = index is 0 or 1 or 2 or 3 or 4 or 5 or 12 or 13 or 14;
                var image = sheet ? new Texture2D(Width * 6, Height * 2, TextureFormat.RGB24, false) : null;
                try
                {
                    for (int sample = 0; sample < Samples; sample++)
                    {
                        motionTime.SetValue(stage, duration * sample / Samples);
                        dirty.SetValue(stage, true);
                        await Awaitable.NextFrameAsync();
                        await Awaitable.EndOfFrameAsync();
                        body.BakeMesh(baked);
                        baked.GetVertices(posed);
                        var ratios = region.Select(t => (Area(posed, t.a, t.b, t.c) / t.area, t.hip)).ToArray();
                        string Group(bool hip)
                        {
                            var data = ratios.Where(t => t.hip == hip).Select(t => t.Item1).ToArray();
                            return FormattableString.Invariant($"{data.Length},{data.Count(x => x > 2f)},{data.Count(x => x < .35f)},{data.Max():F3}");
                        }
                        var legData = new float[6];
                        for (int side = 0; side < 2; side++)
                        {
                            var thigh = animator.GetBoneTransform(thighs[side]);
                            var shin = animator.GetBoneTransform(shins[side]);
                            var foot = animator.GetBoneTransform(feet[side]);
                            var toe = animator.GetBoneTransform(toes[side]);
                            legData[side] = Vector3.Angle(shin.position - thigh.position, foot.position - shin.position);
                            legData[2 + side] = Vector3.Angle(foot.position - shin.position, toe.position - foot.position);
                            legData[4 + side] = sample == 0 ? 0f : Quaternion.Angle(priorFoot[side], foot.localRotation);
                            priorFoot[side] = foot.localRotation;
                        }
                        rows.Add(FormattableString.Invariant($"{move.name},{sample},{Group(true)},{Group(false)},{string.Join(",", legData.Select(x => x.ToString("F2", Invariant)))}"));
                        for (int i = 0; i < bones.Length; i++)
                        {
                            string name = bones[i].name;
                            if (!dynamic && !(name == "pelvis" || name.StartsWith("thigh") || name.StartsWith("calf") ||
                                name.StartsWith("foot") || name.StartsWith("ball") || name.StartsWith("spine"))) continue;
                            var m = body.transform.worldToLocalMatrix * bones[i].localToWorldMatrix * bind[i];
                            matrices.Add(FormattableString.Invariant($"{move.name},{sample},{name},{m.m00:R},{m.m01:R},{m.m02:R},{m.m03:R},{m.m10:R},{m.m11:R},{m.m12:R},{m.m13:R},{m.m20:R},{m.m21:R},{m.m22:R},{m.m23:R}"));
                        }
                        if (dynamic)
                        {
                            for (int i = 0; i < mesh.blendShapeCount; i++)
                                shapes.Add(FormattableString.Invariant($"{move.name},{sample},{mesh.GetBlendShapeName(i)},{body.GetBlendShapeWeight(i):R}"));
                            for (int i = 0; i < measuredJoints.Length; i++)
                            {
                                var joint = animator.GetBoneTransform(measuredJoints[i]);
                                var q = Quaternion.Inverse((i < 2 ? chest : hips).rotation) * joint.rotation;
                                joints.Add(FormattableString.Invariant($"{move.name},{sample},{measuredJoints[i]},{q.x:R},{q.y:R},{q.z:R},{q.w:R}"));
                            }
                        }
                        if (image != null && sample % 4 == 0)
                        {
                            for (int view = 0; view < 2; view++)
                            {
                                bool prone = index is 4 or 5;
                                bool full = index is 0 or 1 or 14;
                                var aim = full ? (head.position + hips.position) * .5f - Vector3.up * .30f
                                    : prone ? (head.position + hips.position) * .5f - root.forward * .28f
                                    : hips.position - Vector3.up * .29f;
                                float yaw = prone ? (view == 0 ? (dynamic ? 0f : 90f) : 157f)
                                    : (view == 0 ? (dynamic && index == 2 ? 90f : 23f) : 155f);
                                var direction = Quaternion.Euler(prone && view == 1 ? -12f : 0f, yaw, 0) * Vector3.forward;
                                camera.transform.SetPositionAndRotation(aim + direction * 4f, Quaternion.LookRotation(-direction));
                                camera.orthographicSize = full ? 1.14f : prone ? .98f : .70f;
                                camera.Render();
                                var active = RenderTexture.active;
                                RenderTexture.active = target;
                                image.ReadPixels(new Rect(0, 0, Width, Height), sample / 4 * Width, (1 - view) * Height, false);
                                RenderTexture.active = active;
                            }
                        }
                    }
                    if (image != null) File.WriteAllBytes(Evidence + label + "-" + move.name + ".png", image.EncodeToPNG());
                }
                finally { if (image != null) Object.Destroy(image); }
            }
            await Recovery(Evidence, label, stage, catalog, animator, camera, target, motionTime, dirty);
            using var cpu = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Athlete Studio Animation");
            using var legCpu = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Athlete Aquatic Legs");
            using var correctiveCpu = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Athlete Dynamic Correctives");
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            foreach (int move in new[] { 3, 4, 5 })
            {
                stage.SelectMove(move);
                for (int i = 0; i < 30; i++) await Awaitable.NextFrameAsync();
                var intervals = new double[180];
                var anim = new long[intervals.Length];
                var legs = new long[intervals.Length];
                var correctives = new long[intervals.Length];
                var allocation = new long[intervals.Length];
                long previous = Stopwatch.GetTimestamp();
                int start = Time.frameCount;
                for (int i = 0; i < intervals.Length; i++)
                {
                    await Awaitable.NextFrameAsync();
                    long now = Stopwatch.GetTimestamp();
                    intervals[i] = (now - previous) * 1000.0 / Stopwatch.Frequency;
                    anim[i] = cpu.Valid ? cpu.LastValue : 0;
                    legs[i] = legCpu.Valid ? legCpu.LastValue : 0;
                    correctives[i] = correctiveCpu.Valid ? correctiveCpu.LastValue : 0;
                    allocation[i] = gc.Valid ? gc.LastValue : 0;
                    previous = now;
                }
                Array.Sort(intervals);
                Array.Sort(anim);
                Array.Sort(legs);
                Array.Sort(correctives);
                Array.Sort(allocation);
                measurements.Add(FormattableString.Invariant($"{catalog.moves[move].name}: frames={Time.frameCount - start}, median={intervals[90]:F3}ms, p95={intervals[170]:F3}ms, max={intervals[^1]:F3}ms, >16.7ms={intervals.Count(x => x > 16.7)}, Animator median/p95={anim[90] / 1000f:F1}/{anim[170] / 1000f:F1}µs, legs median/p95={legs[90] / 1000f:F1}/{legs[170] / 1000f:F1}µs, corrective driver median/p95={correctives[90] / 1000f:F1}/{correctives[170] / 1000f:F1}µs, frame GC median/p95={allocation[90]}/{allocation[170]} bytes"));
            }
            File.WriteAllLines(Evidence + label + "-pose-diagnostics.csv", rows);
            File.WriteAllLines(Evidence + label + "-clips.csv", clipInfo);
            if (dynamic)
            {
                if (label == "Before") File.WriteAllLines(Evidence + "Before-skin-matrices.csv", matrices);
                File.WriteAllLines(Evidence + label + "-shape-weights.csv", shapes);
                File.WriteAllLines(Evidence + label + "-joint-rotations.csv", joints);
            }
            else if (label == "Before") File.WriteAllLines(Evidence + "Before-skin-matrices.csv", matrices);
            File.WriteAllLines(Evidence + label + "-frame-intervals.txt", measurements);
            return $"{label}: {rows.Count - 1} poses and three 180-frame samples. Avatar valid: {animator.avatar.isValid}.";
        }
        finally
        {
            Object.Destroy(baked);
            Object.Destroy(camera.gameObject);
            target.Release();
            Object.Destroy(target);
        }
    }

    static async Task Recovery(string evidence, string label, AthleteStudioStage stage, AthleteStudioCatalog catalog, Animator animator,
        Camera camera, RenderTexture target, PropertyInfo motionTime, FieldInfo dirty)
    {
        var rows = new List<string> { "move,phase,side,upper step deg,forearm step deg,wrist step deg,elbow travel meters,wrist bend deg,head direction elevation deg" };
        for (int index = 4; index <= 5; index++)
        {
            var move = catalog.moves[index];
            int samples = Mathf.RoundToInt(move.clip.length * 120f);
            stage.SelectMove(index);
            stage.Playing = false;
            var shoulders = new[] { animator.GetBoneTransform(HumanBodyBones.LeftUpperArm), animator.GetBoneTransform(HumanBodyBones.RightUpperArm) };
            var elbows = new[] { animator.GetBoneTransform(HumanBodyBones.LeftLowerArm), animator.GetBoneTransform(HumanBodyBones.RightLowerArm) };
            var wrists = new[] { animator.GetBoneTransform(HumanBodyBones.LeftHand), animator.GetBoneTransform(HumanBodyBones.RightHand) };
            var fingers = new[] { wrists[0].Find("middle_01_l"), wrists[1].Find("middle_01_r") };
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var actor = animator.transform;
            var rigAsset = catalog.athletes[0].prefab.GetComponent<Animator>();
            var referenceHead = rigAsset.GetBoneTransform(HumanBodyBones.Head);
            Vector3 referenceForward = referenceHead.InverseTransformDirection(catalog.athletes[0].prefab.transform.forward);
            var oldUpper = new Quaternion[2];
            var oldElbow = new Quaternion[2];
            var oldWrist = new Quaternion[2];
            var oldTravel = new Vector3[2];
            var image = new Texture2D(6 * Width, 2 * Height, TextureFormat.RGB24, false);
            int tile = 0;
            try
            {
                for (int i = -1; i <= samples; i++)
                {
                    float phase = Mathf.Repeat((float)i / samples, 1f);
                    motionTime.SetValue(stage, move.clip.length * phase);
                    dirty.SetValue(stage, true);
                    await Awaitable.NextFrameAsync();
                    await Awaitable.EndOfFrameAsync();
                    float gaze = Mathf.Asin(Mathf.Clamp(Vector3.Dot(Vector3.up, head.TransformDirection(referenceForward)), -1f, 1f)) * Mathf.Rad2Deg;
                    for (int side = 0; side < 2; side++)
                    {
                        var shoulder = shoulders[side];
                        var elbow = elbows[side];
                        var wrist = wrists[side];
                        var travel = actor.InverseTransformVector(elbow.position - shoulder.position);
                        if (i >= 0)
                        {
                            float bend = Vector3.Angle(wrist.position - elbow.position, fingers[side].position - wrist.position);
                            rows.Add(FormattableString.Invariant($"{move.name},{phase:F5},{side},{Quaternion.Angle(oldUpper[side], shoulder.localRotation):F3},{Quaternion.Angle(oldElbow[side], elbow.localRotation):F3},{Quaternion.Angle(oldWrist[side], wrist.localRotation):F3},{Vector3.Distance(travel, oldTravel[side]):F5},{bend:F2},{gaze:F2}"));
                        }
                        oldUpper[side] = shoulder.localRotation;
                        oldElbow[side] = elbow.localRotation;
                        oldWrist[side] = wrist.localRotation;
                        oldTravel[side] = travel;
                    }
                    if (i < 0 || tile >= 6 || phase < .06f + .07f * tile) continue;
                    for (int view = 0; view < 2; view++)
                    {
                        Vector3 aim = Vector3.Lerp(shoulders[1].position, wrists[1].position, .4f);
                        Vector3 direction = new Vector3(.91f, .26f, view == 0 ? .34f : -.55f).normalized;
                        camera.transform.SetPositionAndRotation(aim + direction * 4f, Quaternion.LookRotation(-direction));
                        camera.orthographicSize = view == 0 ? .40f : .32f;
                        camera.Render();
                        var active = RenderTexture.active;
                        RenderTexture.active = target;
                        image.ReadPixels(new Rect(0, 0, Width, Height), tile * Width, (1 - view) * Height, false);
                        RenderTexture.active = active;
                    }
                    tile++;
                }
                File.WriteAllBytes(evidence + label + "-" + move.name + "-Recovery.png", image.EncodeToPNG());
            }
            finally { Object.Destroy(image); }
        }
        File.WriteAllLines(evidence + label + "-stroke-diagnostics.csv", rows);
    }

    static float Area(IList<Vector3> p, int a, int b, int c) => Vector3.Cross(p[b] - p[a], p[c] - p[a]).magnitude;
}

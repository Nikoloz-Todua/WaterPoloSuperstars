using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.Hub;
using UnityEditor;
using Unity.Profiling;
using UnityEngine;
using Object = UnityEngine.Object;

public static class AthleteArticulationVerification
{
    const string Evidence = "docs/Evidence/Milestone33A4C/";
    const int Samples = 32, Columns = 8, Width = 232, Height = 205;
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly HumanBodyBones[] Joints =
    {
        HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm, HumanBodyBones.LeftUpperLeg, HumanBodyBones.RightUpperLeg,
        HumanBodyBones.LeftShoulder, HumanBodyBones.RightShoulder
    };
    static readonly HumanBodyBones[] Endpoints =
    {
        HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm, HumanBodyBones.LeftHand, HumanBodyBones.RightHand,
        HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
        HumanBodyBones.LeftToes, HumanBodyBones.RightToes
    };

    public static Task<string> Before() => Capture("Before", "Studio Athlete 33A4B.prefab", true);
    public static Task<string> After() => Capture("After", "Studio Athlete 33A4C.prefab", false);
    public static Task<string> LinearOnly() => Capture("Linear", "Studio Athlete 33A4B.prefab", false, true);

    static async Task<string> Capture(string label, string prefab, bool calibration, bool linearOnly = false)
    {
        var hub = Object.FindAnyObjectByType<HubView>();
        if (!Application.isPlaying || hub == null) throw new InvalidOperationException("Start Boot Play Mode and wait for MainLobby.");
        string folder = AthleteStudioSetup.Folder;
        var catalog = AssetDatabase.LoadAssetAtPath<AthleteStudioCatalog>(folder + "/Athlete Studio Catalog.asset");
        var original = catalog.athletes;
        catalog.athletes = (AthleteStudioCatalog.Athlete[])original.Clone();
        catalog.athletes[0].prefab = AssetDatabase.LoadAssetAtPath<GameObject>(folder + "/" + prefab);
        var camera = new GameObject("Matched anatomy camera").AddComponent<Camera>();
        var target = new RenderTexture(Width, Height, 24);
        var baked = new Mesh();
        Directory.CreateDirectory(Evidence);
        try
        {
            hub.Show("Tactics");
            hub.Show("Athlete Studio");
            await Awaitable.NextFrameAsync();
            var stage = Object.FindAnyObjectByType<AthleteStudioStage>();
            stage.Equipment.WearCap(false);
            var actor = stage.PreviewAthlete;
            var animator = actor.GetComponent<Animator>();
            foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.updateWhenOffscreen = true;
            var body = actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
            var joints = Joints.Select(animator.GetBoneTransform).ToArray();
            var endpoints = Endpoints.Select(animator.GetBoneTransform).ToArray();
            var head = animator.GetBoneTransform(HumanBodyBones.Head);
            var chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var bones = body.bones;
            var mesh = body.sharedMesh;
            var bind = mesh.bindposes;
            var meshToAvatar = actor.transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
            using var meshData = MeshUtility.AcquireReadOnlyMeshData(mesh);
            using var vertexData = new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount, Unity.Collections.Allocator.Persistent);
            using var indexData = new Unity.Collections.NativeArray<int>((int)mesh.GetIndexCount(0), Unity.Collections.Allocator.Persistent);
            meshData[0].GetVertices(vertexData);
            meshData[0].GetIndices(indexData, 0);
            var regions = new List<(int a, int b, int c, float bindArea, int region)>();
            for (int i = 0; i < indexData.Length; i += 3)
            {
                int a = indexData[i], b = indexData[i+1], c = indexData[i+2];
                Vector3 center = meshToAvatar.MultiplyPoint3x4((vertexData[a] + vertexData[b] + vertexData[c]) / 3f);
                float area = Vector3.Cross(vertexData[b] - vertexData[a], vertexData[c] - vertexData[a]).magnitude;
                if (area < 1e-8f) continue;
                float x = Mathf.Abs(center.x);
                int side = center.x < 0f ? 0 : 1;
                if (x is > .133f and < .374f && center.y is > 1.25f and < 1.63f) regions.Add((a,b,c,area,side));
                if (x < .274f && center.y is > .67f and < 1.046f) regions.Add((a,b,c,area,side+2));
            }
            var headVertices = Enumerable.Range(0, vertexData.Length).Where(i =>
            {
                Vector3 p = meshToAvatar.MultiplyPoint3x4(vertexData[i]);
                return p.y is > 1.68f and < 1.86f && Mathf.Abs(p.x) < .112f;
            }).ToArray();
            var shapeNames = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();
            var restore = new float[shapeNames.Length];
            var pose = new List<Vector3>(mesh.vertexCount);
            var metrics = new List<string> { "move,phase,region,stretch,compression,peak_area_ratio" };
            var jointsReport = new List<string> { "move,phase,joint,x,y,z,w" };
            var motionReport = new List<string> { "move,phase,bone,x,y,z,qx,qy,qz,qw" };
            var headReport = new List<string> { "move,phase,scale_x,scale_y,scale_z,head_width,shoulder_centers" };
            using var matrices = calibration ? Compressed(label + "-skin-matrices.csv.gz") : null;
            using var shapes = calibration ? Compressed(label + "-shape-weights.csv.gz") : null;
            matrices?.WriteLine("move,phase,bone,m00,m01,m02,m03,m10,m11,m12,m13,m20,m21,m22,m23");
            shapes?.WriteLine("move,phase,shape,weight");
            var timestamp = typeof(AthleteStudioStage).GetProperty(nameof(AthleteStudioStage.MotionTime));
            var dirty = typeof(AthleteStudioStage).GetField("dirty", Private);
            camera.CopyFrom(stage.PreviewCamera);
            camera.enabled = false;
            camera.targetTexture = target;
            camera.aspect = (float)Width / Height;
            int[] moves = linearOnly ? new[] { 2, 3, 4, 5, 6, 13 } : new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15 };
            foreach (int index in moves)
            {
                var move = catalog.moves[index];
                stage.SelectMove(index);
                stage.Playing = false;
                float duration = move.motion is AthleteStudioCatalog.Motion.Clip or AthleteStudioCatalog.Motion.Hold ? move.clip.length : 1.45f;
                bool upper = index is 0 or 4 or 5 or 6 or 7 or 12 or 13;
                bool image = linearOnly ? index is 2 or 4 or 13 : index is 0 or 2 or 3 or 4 or 5 or 6 or 9 or 12 or 13 or 14;
                var sheet = image ? new Texture2D(Width * Columns, Height * 3, TextureFormat.RGB24, false) : null;
                try
                {
                    for (int i = 0; i < Samples; i++)
                    {
                        timestamp.SetValue(stage, duration * i / Samples);
                        dirty.SetValue(stage, true);
                        await Awaitable.NextFrameAsync();
                        await Awaitable.EndOfFrameAsync();
                        for (int k = 0; k < restore.Length; k++)
                        {
                            restore[k] = body.GetBlendShapeWeight(k);
                            if (linearOnly && !shapeNames[k].EndsWith("CappedHair", StringComparison.Ordinal)) body.SetBlendShapeWeight(k, 0f);
                            shapes?.WriteLine(FormattableString.Invariant($"{move.name},{i},{shapeNames[k]},{restore[k]:R}"));
                        }
                        body.BakeMesh(baked);
                        baked.GetVertices(pose);
                        var stretching = new int[4];
                        var compression = new int[4];
                        var peak = new float[4];
                        foreach (var (a,b,c,area,region) in regions)
                        {
                            float ratio = Vector3.Cross(pose[b] - pose[a], pose[c] - pose[a]).magnitude / area;
                            if (ratio > 2f) stretching[region]++;
                            if (ratio < .35f) compression[region]++;
                            peak[region] = Mathf.Max(peak[region], ratio);
                        }
                        for (int k = 0; k < 4; k++) metrics.Add(FormattableString.Invariant($"{move.name},{i},{k},{stretching[k]},{compression[k]},{peak[k]:F4}"));
                        for (int k = 0; k < joints.Length; k++)
                        {
                            var reference = k is 2 or 3 ? hips : chest;
                            Quaternion q = Quaternion.Inverse(reference.rotation) * joints[k].rotation;
                            jointsReport.Add(FormattableString.Invariant($"{move.name},{i},{Joints[k]},{q.x:R},{q.y:R},{q.z:R},{q.w:R}"));
                        }
                        foreach (var end in endpoints)
                        {
                            Vector3 p = actor.transform.InverseTransformPoint(end.position);
                            Quaternion q = Quaternion.Inverse(actor.transform.rotation) * end.rotation;
                            motionReport.Add(FormattableString.Invariant($"{move.name},{i},{end.name},{p.x:F6},{p.y:F6},{p.z:F6},{q.x:F6},{q.y:F6},{q.z:F6},{q.w:F6}"));
                        }
                        if (index is 0 or 4 or 5)
                        {
                            var range = headVertices.Select(v => meshToAvatar.MultiplyPoint3x4(pose[v]).x).ToArray();
                            Vector3 scale = head.lossyScale;
                            float shoulderWidth = Mathf.Abs(Vector3.Dot(joints[0].position - joints[1].position, actor.transform.right));
                            headReport.Add(FormattableString.Invariant($"{move.name},{i},{scale.x:F5},{scale.y:F5},{scale.z:F5},{range.Max()-range.Min():F5},{shoulderWidth:F5}"));
                        }
                        if (matrices != null)
                            for (int k = 0; k < bones.Length; k++)
                            {
                                var m = body.transform.worldToLocalMatrix * bones[k].localToWorldMatrix * bind[k];
                                matrices.WriteLine(FormattableString.Invariant($"{move.name},{i},{bones[k].name},{m.m00:R},{m.m01:R},{m.m02:R},{m.m03:R},{m.m10:R},{m.m11:R},{m.m12:R},{m.m13:R},{m.m20:R},{m.m21:R},{m.m22:R},{m.m23:R}"));
                            }
                        if (sheet != null && i % (Samples / Columns) == 0) Paint(sheet, camera, target, actor.transform,
                            head.position, chest.position, hips.position, upper, index, i / (Samples / Columns));
                        if (linearOnly)
                            for (int k = 0; k < restore.Length; k++) body.SetBlendShapeWeight(k, restore[k]);
                    }
                    if (sheet != null) File.WriteAllBytes(Evidence + label + "-" + move.name + ".png", sheet.EncodeToPNG());
                }
                finally { if (sheet != null) Object.Destroy(sheet); }
            }
            File.WriteAllLines(Evidence + label + "-deformation.csv", metrics);
            File.WriteAllLines(Evidence + label + "-head.csv", headReport);
            File.WriteAllLines(Evidence + label + "-kinematics.csv", motionReport);
            if (calibration) File.WriteAllLines(Evidence + label + "-joint-rotations.csv", jointsReport);
            if (label == "After") await ProgressiveFlexion(stage, animator, body, pose, baked, camera, target);
            if (!linearOnly) await Performance(label, stage);
            return $"{label}: {actor.name}; {moves.Length * Samples} poses across real Studio frames; {mesh.blendShapeCount} shapes, {bones.Length} bones, {mesh.GetIndexCount(0)/3} body triangles.";
        }
        finally
        {
            catalog.athletes = original;
            hub.Show("Lobby");
            Object.Destroy(baked);
            Object.Destroy(camera.gameObject);
            target.Release();
            Object.Destroy(target);
        }
    }

    static StreamWriter Compressed(string name) => new(new GZipStream(File.Create(Evidence + name), System.IO.Compression.CompressionLevel.Optimal));

    static async Task ProgressiveFlexion(AthleteStudioStage stage, Animator animator, SkinnedMeshRenderer body,
        List<Vector3> pose, Mesh baked, Camera camera, RenderTexture target)
    {
        var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
        var bones = new[] { hips, animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg),
            animator.GetBoneTransform(HumanBodyBones.RightUpperLeg), animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg),
            animator.GetBoneTransform(HumanBodyBones.RightLowerLeg) };
        (Vector3 position, Quaternion[] rotation) Read() => (hips.localPosition, bones.Select(b => b.localRotation).ToArray());
        stage.SelectMove(0);
        stage.Playing = false;
        await Awaitable.NextFrameAsync();
        await Awaitable.EndOfFrameAsync();
        var stand = Read();
        stage.SelectMove(2);
        stage.Playing = false;
        await Awaitable.NextFrameAsync();
        await Awaitable.EndOfFrameAsync();
        var seat = Read();
        var actor = stage.PreviewAthlete.transform;
        var toActor = actor.worldToLocalMatrix * body.transform.localToWorldMatrix;
        using var data = MeshUtility.AcquireReadOnlyMeshData(body.sharedMesh);
        using var bind = new Unity.Collections.NativeArray<Vector3>(body.sharedMesh.vertexCount, Unity.Collections.Allocator.Persistent);
        data[0].GetVertices(bind);
        var hipVertices = Enumerable.Range(0, bind.Length).Where(i =>
        {
            var p = toActor.MultiplyPoint3x4(bind[i]);
            return p.y is > .72f and < 1.02f && Mathf.Abs(p.x) < .26f;
        }).ToArray();
        var previous = new Vector3[hipVertices.Length];
        var trace = new List<string> { "frame,fraction,hip_vertex_max_step_m" };
        var sheet = new Texture2D(Width * Columns, Height * 3, TextureFormat.RGB24, false);
        try
        {
            for (int i = 0; i < Samples; i++)
            {
                float fraction = i / (Samples - 1f);
                await Awaitable.NextFrameAsync();
                hips.localPosition = Vector3.Lerp(stand.position, seat.position, fraction);
                for (int n = 0; n < bones.Length; n++)
                    bones[n].localRotation = Quaternion.Slerp(stand.rotation[n], seat.rotation[n], fraction);
                await Awaitable.EndOfFrameAsync();
                body.BakeMesh(baked);
                baked.GetVertices(pose);
                float max = 0f;
                for (int v = 0; v < hipVertices.Length; v++)
                {
                    var point = pose[hipVertices[v]];
                    if (i > 0) max = Mathf.Max(max, Vector3.Distance(previous[v], point));
                    previous[v] = point;
                }
                trace.Add(FormattableString.Invariant($"{Time.frameCount},{fraction:F6},{max:F6}"));
                if (i % (Samples / Columns) == 0 || i == Samples - 1)
                    Paint(sheet, camera, target, actor, Vector3.zero, Vector3.zero, hips.position, false, 2,
                        Mathf.Min(Columns - 1, i / (Samples / Columns)));
            }
            File.WriteAllBytes(Evidence + "Progressive-Hip-Flexion.png", sheet.EncodeToPNG());
            File.WriteAllLines(Evidence + "Progressive-Hip-Flexion.csv", trace);
        }
        finally { Object.Destroy(sheet); }
    }

    static void Paint(Texture2D sheet, Camera camera, RenderTexture target, Transform root,
        Vector3 head, Vector3 chest, Vector3 hips, bool upper, int move, int column)
    {
        Vector3 aim = upper ? Vector3.Lerp(chest, head, .25f) : hips - Vector3.up * .18f;
        if (move == 0) aim = (head + hips) * .5f - Vector3.up * .33f;
        camera.orthographicSize = move == 0 ? 1.14f : upper ? .49f : .57f;
        for (int row = 0; row < 3; row++)
        {
            float yaw = upper ? row == 0 ? 0f : row == 1 ? 90f : 198f : row == 0 ? 28f : row == 1 ? 90f : 167f;
            float pitch = upper && row == 2 ? 18f : 0f;
            var ray = root.rotation * (Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward);
            camera.transform.SetPositionAndRotation(aim + ray * 4f, Quaternion.LookRotation(-ray));
            camera.Render();
            var active = RenderTexture.active;
            RenderTexture.active = target;
            sheet.ReadPixels(new Rect(0,0,Width,Height), column * Width, (2-row)*Height, false);
            RenderTexture.active = active;
        }
    }

    static async Task Performance(string label, AthleteStudioStage stage)
    {
        using var animation = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Athlete Studio Animation");
        using var correctives = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Athlete Dynamic Correctives");
        using var allocations = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        var rows = new List<string> { "move,frame,frame_ms,animation_us,corrective_us,frame_gc" };
        for (int move = 3; move <= 5; move++)
        {
            stage.SelectMove(move);
            for (int i = 0; i < 20; i++) await Awaitable.NextFrameAsync();
            for (int i = 0; i < 150; i++)
            {
                await Awaitable.NextFrameAsync();
                rows.Add(FormattableString.Invariant($"{move},{Time.frameCount},{Time.unscaledDeltaTime*1000f:F3},{animation.LastValue/1000f:F2},{correctives.LastValue/1000f:F2},{allocations.LastValue}"));
            }
        }
        File.WriteAllLines(Evidence + label + "-performance.csv", rows);
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Reflection;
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

public static class AthleteDeepHipVerification
{
    const string Evidence = "docs/Evidence/Milestone33A5A/";
    const string Scratch = "Temp/Wps33A5A/";
    const int Samples = 32, Width = 520, Height = 440;
    static readonly int[] Poses = { 0, 2, 3, 6, 7, 8, 9, 4, 5 };
    const int SweepStart = 45, SweepEnd = 115;
    static readonly int[] SweepViews = { 50, 60, 65, 75, 85, 90, 95, 105, 115 };
    static readonly float[] Angles = { 90f, 145f, 180f, 215f };

    public static Task<string> Before() => Capture("Before", true);
    public static Task<string> After() => Capture("After", false);

    sealed class MemoryProfile : IProfileRepository
    {
        string saved;
        public LocalProfile Load() => saved == null ? null : LocalProfileCodec.FromJson(saved);
        public void Save(LocalProfile profile) => saved = JsonUtility.ToJson(profile);
    }

    public static async Task<string> QuickMatch()
    {
        await WaitFor(() => Object.FindAnyObjectByType<HubView>()?.Page == "Lobby", "Boot to MainLobby");
        var app = HubApplication.Instance;
        var original = app.Progression;
        var profile = Fingerprint(HubApplication.SavePath);
        var backup = Fingerprint(HubApplication.SavePath + ".bak");
        var hub = Object.FindAnyObjectByType<HubView>();
        var settings = InputSystem.settings;
        var input = settings.editorInputBehaviorInPlayMode;
        var background = settings.backgroundBehavior;
        var keys = InputSystem.AddDevice<Keyboard>();
        try
        {
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            app.UseVerificationProfile(new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions));
            hub.home.play.onClick.Invoke();
            await WaitFor(() => hub.Page == "Play", "Play menu");
            Button("Mode_quick").onClick.Invoke();
            await WaitFor(() => SceneManager.GetActiveScene().name == "OlympicMatchArena" && Button("SkipIntro") != null, "Quick Match and Skip Intro");
            var roster = Object.FindAnyObjectByType<PrototypeRoster>();
            var rigs = roster.Members.Select(p => p.GetComponentInChildren<RiggedSwimmerVisual>(true)).ToArray();
            var bodies = rigs.Select(r => r.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == "AthleteBody")).ToArray();
            var mesh = bodies[0].sharedMesh;
            var shapes = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();
            int left = Array.FindIndex(shapes, n => n.EndsWith("Articulation_LeftUpperLeg_5", StringComparison.Ordinal));
            int right = Array.FindIndex(shapes, n => n.EndsWith("Articulation_RightUpperLeg_5", StringComparison.Ordinal));
            if (bodies.Length != 14 || bodies.Any(b => b.sharedMesh != mesh) || left < 0 || right < 0)
                throw new InvalidOperationException("Quick Match did not use both hip shapes on the shared 14-player mesh.");
            Button("SkipIntro").onClick.Invoke();
            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            await WaitFor(() => match.IsPlaying && !match.AwaitingOpeningPossession, "First live possession");
            var selection = Object.FindAnyObjectByType<PlayerSelection>();
            var active = selection.ActivePlayer;
            await WaitFor(() => bodies.Any(b => b.GetBlendShapeWeight(left) > 0f || b.GetBlendShapeWeight(right) > 0f),
                "A corrected hip pose during live play");
            float peak = bodies.Max(b => Mathf.Max(b.GetBlendShapeWeight(left), b.GetBlendShapeWeight(right)));
            await Screenshot("Quick-Match");
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W));
            await WaitFor(() => active.Motor.Velocity.magnitude > 1.7f, "Live swim from W input");
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W, Key.LeftShift));
            await WaitFor(() => selection.ActivePlayer.GetComponent<SwimmerStamina>().IsSprinting, "Live sprint from Shift");
            float sprintSpeed = selection.ActivePlayer.Motor.Velocity.magnitude;
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            app.ReturnToLobby(true);
            await WaitFor(() => Object.FindAnyObjectByType<HubView>()?.Page == "Lobby", "Return to MainLobby");
            if (Fingerprint(HubApplication.SavePath) != profile || Fingerprint(HubApplication.SavePath + ".bak") != backup)
                throw new InvalidOperationException("The real profile or its backup changed.");
            string result = FormattableString.Invariant($"Boot > Play > Quick Match. Shared mesh on 14 starters, live hip blend weight {peak:F2}%, swimming and sprint input, return to lobby. Sprint activation speed {sprintSpeed:F2} m/s. Real profile and backup hashes matched.");
            File.WriteAllText(Evidence + "Quick-Match-verification.txt", result);
            return result;
        }
        finally
        {
            InputSystem.RemoveDevice(keys);
            settings.editorInputBehaviorInPlayMode = input;
            settings.backgroundBehavior = background;
            app.UseVerificationProfile(original);
        }
    }

    static Button Button(string name) => Object.FindObjectsByType<Button>().FirstOrDefault(button => button.name == name);

    static async Task WaitFor(Func<bool> test, string label)
    {
        float deadline = Time.realtimeSinceStartup + 14f;
        while (!test() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
        if (!test()) throw new InvalidOperationException(label);
    }

    static string Fingerprint(string path)
    {
        if (!File.Exists(path)) return "";
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    static async Task Screenshot(string name)
    {
        await Awaitable.EndOfFrameAsync();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(Evidence + name + ".png", image.EncodeToPNG()); }
        finally { Object.Destroy(image); }
    }

    sealed class HipAxes
    {
        public readonly Transform Pelvis;
        public readonly Transform[] Thighs, Knees;
        readonly Vector3 localForward, localDown, localRight;

        public HipAxes(Animator animator, SkinnedMeshRenderer body)
        {
            Pelvis = animator.GetBoneTransform(HumanBodyBones.Hips);
            Thighs = new[] { animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg), animator.GetBoneTransform(HumanBodyBones.RightUpperLeg) };
            Knees = new[] { animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg), animator.GetBoneTransform(HumanBodyBones.RightLowerLeg) };
            int index = Array.IndexOf(body.bones, Pelvis);
            var meshToModel = animator.transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
            var basis = Quaternion.Inverse((meshToModel * body.sharedMesh.bindposes[index].inverse).rotation);
            localForward = basis * Vector3.forward;
            localDown = basis * Vector3.down;
            localRight = basis * Vector3.right;
        }

        public Vector3 Right => Pelvis.TransformDirection(localRight);

        public float Flexion(int side)
        {
            var femur = Pelvis.InverseTransformDirection(Knees[side].position - Thighs[side].position);
            return Mathf.Atan2(Vector3.Dot(femur, localForward), Vector3.Dot(femur, localDown)) * Mathf.Rad2Deg;
        }
    }

    static async Task<string> Capture(string label, bool calibrate)
    {
        var hub = Object.FindAnyObjectByType<HubView>();
        if (!Application.isPlaying || hub == null) throw new InvalidOperationException("Start Boot and wait for MainLobby.");
        Directory.CreateDirectory(Evidence);
        Directory.CreateDirectory(Scratch);
        hub.Show("Tactics");
        hub.Show("Athlete Studio");
        await Awaitable.NextFrameAsync();
        var stage = Object.FindAnyObjectByType<AthleteStudioStage>();
        var animator = stage.PreviewAthlete.GetComponent<Animator>();
        var body = animator.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
        var mesh = body.sharedMesh;
        var axes = new HipAxes(animator, body);
        var cameraObject = new GameObject("Hip comparison camera");
        var camera = cameraObject.AddComponent<Camera>();
        var target = new RenderTexture(Width, Height, 24);
        var baked = new Mesh();
        var state = new List<string> { "pose,frame,time_s,left_deg,right_deg,left_weight,right_weight,hip_area_min,hip_below_35pct,hip_above_200pct,max_hip_vertex_step_m" };
        var motion = new List<string>();
        var signature = new List<string>();
        using var matrices = calibrate ? Compressed("Before-skin-matrices.csv.gz") : null;
        using var shapes = calibrate ? Compressed("Before-shape-weights.csv.gz") : null;
        matrices?.WriteLine("move,phase,bone,m00,m01,m02,m03,m10,m11,m12,m13,m20,m21,m22,m23");
        shapes?.WriteLine("move,phase,shape,weight");
        var bones = body.bones;
        var bind = mesh.bindposes;
        var names = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();
        int leftShape = Array.FindIndex(names, n => n.EndsWith("Articulation_LeftUpperLeg_5", StringComparison.Ordinal));
        int rightShape = Array.FindIndex(names, n => n.EndsWith("Articulation_RightUpperLeg_5", StringComparison.Ordinal));
        var timestamp = typeof(AthleteStudioStage).GetProperty(nameof(AthleteStudioStage.MotionTime));
        var dirty = typeof(AthleteStudioStage).GetField("dirty", BindingFlags.Instance | BindingFlags.NonPublic);
        var catalog = (AthleteStudioCatalog)typeof(AthleteStudioStage).GetField("catalog", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(stage);
        var meshToModel = animator.transform.worldToLocalMatrix * body.transform.localToWorldMatrix;
        using var data = MeshUtility.AcquireReadOnlyMeshData(mesh);
        using var positions = new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount, Unity.Collections.Allocator.Persistent);
        using var indices = new Unity.Collections.NativeArray<int>((int)mesh.GetIndexCount(0), Unity.Collections.Allocator.Persistent);
        data[0].GetVertices(positions);
        data[0].GetIndices(indices, 0);
        bool InHipRegion(Vector3 point)
        {
            var p = meshToModel.MultiplyPoint3x4(point);
            return Mathf.Abs(p.x) is > .025f and < .25f && p.y is > .78f and < 1.015f;
        }
        var region = new List<(int A, int B, int C, float Area)>();
        for (int i = 0; i < indices.Length; i += 3)
        {
            int a = indices[i], b = indices[i + 1], c = indices[i + 2];
            if (!InHipRegion((positions[a] + positions[b] + positions[c]) / 3f)) continue;
            float area = Area(positions[a], positions[b], positions[c]);
            if (area > 1e-8f) region.Add((a, b, c, area));
        }
        var hipVertices = Enumerable.Range(0, positions.Length).Where(i => InHipRegion(positions[i])).ToArray();
        var vertices = new List<Vector3>(mesh.vertexCount);
        var previous = new Vector3[hipVertices.Length];
        body.updateWhenOffscreen = true;
        camera.CopyFrom(stage.PreviewCamera);
        camera.enabled = false;
        camera.targetTexture = target;
        camera.aspect = (float)Width / Height;
        try
        {
            foreach (int index in Poses)
            {
                var move = catalog.moves[index];
                bool locomotion = index is 4 or 5;
                stage.SelectMove(index);
                stage.Playing = false;
                float duration = move.motion is AthleteStudioCatalog.Motion.Clip or AthleteStudioCatalog.Motion.Hold ? move.clip.length : 1.45f;
                float peak = float.NegativeInfinity;
                int pick = 0;
                for (int i = 0; i < Samples; i++)
                {
                    await SetTime(duration * i / Samples);
                    Record(move.name, i, true);
                    float flexion = Mathf.Max(axes.Flexion(0), axes.Flexion(1));
                    if (flexion <= peak) continue;
                    peak = flexion;
                    pick = i;
                }
                if (locomotion) continue;
                // Standing and sitting use fixed mid-cycle frames. The aquatic cases show the deepest captured phase.
                if (index is 0 or 2) pick = Samples / 2;
                await SetTime(duration * pick / Samples);
                using var sheet = new ImageSheet(Angles.Length, 1);
                for (int view = 0; view < Angles.Length; view++)
                    Paint(sheet.Texture, view, 0, Angles[view], index == 0);
                sheet.Save(Scratch + label + "-" + move.name + ".png");
            }

            stage.SelectMove(2);
            stage.Playing = false;
            await SetTime(catalog.moves[2].clip.length * .5f);
            var seated = axes.Thighs.Select(t => t.rotation).ToArray();
            var seatedAngles = new[] { axes.Flexion(0), axes.Flexion(1) };
            using (var sweepSheet = new ImageSheet(SweepViews.Length, 1))
            {
                for (int degrees = SweepStart; degrees <= SweepEnd; degrees++)
                {
                    await Awaitable.NextFrameAsync();
                    for (int side = 0; side < 2; side++)
                        axes.Thighs[side].rotation = Quaternion.AngleAxis(seatedAngles[side] - degrees, axes.Right) * seated[side];
                    await Awaitable.EndOfFrameAsync();
                    ApplyCaptureState();
                    Record("Sweep", degrees - SweepStart, false);
                    int view = Array.IndexOf(SweepViews, degrees);
                    if (view >= 0) Paint(sweepSheet.Texture, view, 0, 90f, false);
                }
                sweepSheet.Save(Scratch + label + "-Flexion-Sweep.png");
            }
            File.WriteAllLines(Evidence + label + "-pose-samples.csv", state);
            File.WriteAllLines(Scratch + label + "-kinematics.txt", motion);
            File.WriteAllLines(Scratch + label + "-standing-and-strokes.txt", signature);
            return $"{label}: {Poses.Length * Samples} Studio samples and {SweepEnd - SweepStart + 1} measured flexion steps.";
        }
        finally
        {
            hub.Show("Lobby");
            Object.Destroy(baked);
            Object.Destroy(cameraObject);
            target.Release();
            Object.Destroy(target);
        }

        async Task SetTime(float time)
        {
            timestamp.SetValue(stage, time);
            dirty.SetValue(stage, true);
            await Awaitable.NextFrameAsync();
            await Awaitable.EndOfFrameAsync();
            ApplyCaptureState();
        }

        void ApplyCaptureState()
        {
            // Isolate the two added shapes when reproducing the baseline with the current FBX.
            if (!calibrate) return;
            if (leftShape >= 0) body.SetBlendShapeWeight(leftShape, 0f);
            if (rightShape >= 0) body.SetBlendShapeWeight(rightShape, 0f);
        }

        void Record(string pose, int frame, bool recordKinematics)
        {
            body.BakeMesh(baked);
            baked.GetVertices(vertices);
            float minArea = float.MaxValue;
            int compressed = 0, stretched = 0;
            foreach (var (a, b, c, reference) in region)
            {
                float ratio = Area(vertices[a], vertices[b], vertices[c]) / reference;
                minArea = Mathf.Min(minArea, ratio);
                if (ratio < .35f) compressed++;
                if (ratio > 2f) stretched++;
            }
            float step = 0f;
            for (int i = 0; i < previous.Length; i++)
            {
                Vector3 point = vertices[hipVertices[i]];
                if (frame > 0) step = Mathf.Max(step, Vector3.Distance(previous[i], point));
                previous[i] = point;
            }
            state.Add(FormattableString.Invariant($"{pose},{frame},{stage.MotionTime:F5},{axes.Flexion(0):F4},{axes.Flexion(1):F4},{(leftShape < 0 ? 0f : body.GetBlendShapeWeight(leftShape)):F5},{(rightShape < 0 ? 0f : body.GetBlendShapeWeight(rightShape)):F5},{minArea:F5},{compressed},{stretched},{step:F6}"));
            if (recordKinematics)
            {
                var root = animator.transform;
                foreach (var bone in bones)
                {
                    var p = root.InverseTransformPoint(bone.position);
                    var q = Quaternion.Inverse(root.rotation) * bone.rotation;
                    motion.Add(FormattableString.Invariant($"{pose},{frame},{bone.name},{p.x:F6},{p.y:F6},{p.z:F6},{q.x:F6},{q.y:F6},{q.z:F6},{q.w:F6}"));
                }
            }
            if (pose is "Standing" or "Swimming" or "Sprint")
                foreach (Vector3 p in vertices)
                    signature.Add(FormattableString.Invariant($"{p.x:F6},{p.y:F6},{p.z:F6}"));
            if (matrices == null) return;
            for (int i = 0; i < names.Length; i++)
                shapes.WriteLine(FormattableString.Invariant($"{pose},{frame},{names[i]},{body.GetBlendShapeWeight(i):R}"));
            var worldToMesh = body.transform.worldToLocalMatrix;
            for (int i = 0; i < bones.Length; i++)
            {
                var m = worldToMesh * bones[i].localToWorldMatrix * bind[i];
                matrices.WriteLine(FormattableString.Invariant($"{pose},{frame},{bones[i].name},{m.m00:R},{m.m01:R},{m.m02:R},{m.m03:R},{m.m10:R},{m.m11:R},{m.m12:R},{m.m13:R},{m.m20:R},{m.m21:R},{m.m22:R},{m.m23:R}"));
            }
        }

        void Paint(Texture2D sheet, int column, int row, float yaw, bool standing)
        {
            var root = animator.transform;
            Vector3 aim = axes.Pelvis.position - root.up * .045f + root.forward * .08f;
            camera.orthographicSize = standing ? .32f : .34f;
            Vector3 direction = root.rotation * (Quaternion.Euler(4f, yaw, 0f) * Vector3.forward);
            camera.transform.SetPositionAndRotation(aim + direction * 3f, Quaternion.LookRotation(-direction));
            camera.Render();
            var active = RenderTexture.active;
            RenderTexture.active = target;
            sheet.ReadPixels(new Rect(0f, 0f, Width, Height), Width * column, Height * row, false);
            RenderTexture.active = active;
        }
    }

    static float Area(Vector3 a, Vector3 b, Vector3 c) => Vector3.Cross(b - a, c - a).magnitude;

    static StreamWriter Compressed(string name) =>
        new(new GZipStream(File.Create("Temp/Wps33A5A/" + name), System.IO.Compression.CompressionLevel.Fastest));

    sealed class ImageSheet : IDisposable
    {
        public readonly Texture2D Texture;
        public ImageSheet(int columns, int rows) =>
            Texture = new Texture2D(columns * Width, rows * Height, TextureFormat.RGB24, false);
        public void Save(string path) => File.WriteAllBytes(path, Texture.EncodeToPNG());
        public void Dispose() => Object.Destroy(Texture);
    }
}

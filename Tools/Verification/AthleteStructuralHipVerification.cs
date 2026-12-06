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
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class AthleteStructuralHipVerification
{
    const string Evidence = "docs/Evidence/Milestone33A5A1/";
    const string Scratch = "Temp/Wps33A5A1/";
    const string ProductionPrefab = "Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/WPS Athlete 002.prefab";
    const int Samples = 32, Width = 520, Height = 440;
    static readonly int[] Poses = { 0, 2, 3, 6, 7, 8, 9, 4, 5 };
    const int SweepStart = 0, SweepEnd = 90;
    static readonly int[] SweepViews = { 0, 30, 45, 52, 60, 70, 80, 87, 90 };
    static readonly float[] Angles = { 90f, 45f, 145f };

    public static Task<string> Before() => Capture("Before", true);
    public static Task<string> After() => Capture("After", false);

    public static string BindProduction()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before updating the production prefab.");
        var prefab = PrefabUtility.LoadPrefabContents(ProductionPrefab);
        try
        {
            var body = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "AthleteBody");
            var mesh = body.sharedMesh;
            var names = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();
            if (mesh.blendShapeCount != 51 || names.Count(s => s.Contains("HipContour_")) != 4 ||
                names.Any(s => s.Contains("HipFlex_")))
                throw new InvalidOperationException("The shared prefab does not resolve the staged 51-shape mesh.");
            prefab.GetComponent<AthletePoseCorrectives>().SetDynamicFit(File.ReadAllText("Tools/Art/Athlete002Articulation.json"));
            if (PrefabUtility.SaveAsPrefabAsset(prefab, ProductionPrefab) == null)
                throw new InvalidOperationException("The production prefab could not be saved.");
            return $"Bound {mesh.vertexCount} imported vertices, {body.bones.Length} skin bones and {mesh.blendShapeCount} shapes.";
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
    }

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
        try
        {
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
            var contour = Enumerable.Range(0, shapes.Length).Where(i => shapes[i].Contains("HipContour_")).ToArray();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProductionPrefab);
            var shared = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "AthleteBody");
            if (bodies.Length != 14 || bodies.Any(b => b.sharedMesh != shared.sharedMesh) || contour.Length != 4 ||
                roster.Members.Count(p => !p.IsFieldPlayer) != 2)
                throw new InvalidOperationException("Quick Match did not use the shared contour mesh on all 14 starters.");
            var benches = Object.FindAnyObjectByType<PoolsideReserveBenches>();
            if (benches == null || benches.Count != 16)
                throw new InvalidOperationException("The opening lineup did not retain sixteen reserve actors.");
            float PeakWeight() => bodies.Max(b => contour.Max(b.GetBlendShapeWeight));
            Button("SkipIntro").onClick.Invoke();
            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            await WaitFor(() => match.IsPlaying && !match.AwaitingOpeningPossession, "First live possession");
            var selection = Object.FindAnyObjectByType<PlayerSelection>();
            await WaitFor(() => PeakWeight() > 0f,
                "A corrected hip pose during live play");
            float peak = PeakWeight();
            await Screenshot("Quick-Match");
            var active = roster.Members.Where(p => p.Team == selection.ActivePlayer.Team && p.IsFieldPlayer &&
                            p.EligibleForPlay && p.GetComponent<SwimmerStamina>().SprintAllowed && !p.Interaction.HasBall)
                .OrderBy(p => p.Motor.Position.sqrMagnitude).First();
            if (!selection.Select(active)) throw new InvalidOperationException("Live field-player selection was unavailable.");
            var controls = Object.FindAnyObjectByType<MobileMatchControls>();
            await WaitFor(() => controls != null && controls.CanMove, "Live HUD accepts swimming");
            var joystick = Object.FindAnyObjectByType<VirtualSwimJoystick>();
            var sprint = Object.FindObjectsByType<GameplayActionButton>()
                .Single(b => b.Action == MobileMatchAction.Sprint && b.Available);
            var rect = (RectTransform)joystick.transform;
            var pointer = new PointerEventData(EventSystem.current)
            {
                pointerId = 101,
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(Vector3.right * rect.rect.width * .32f))
            };
            var press = new PointerEventData(EventSystem.current)
            {
                pointerId = 102,
                button = PointerEventData.InputButton.Left,
                position = RectTransformUtility.WorldToScreenPoint(null, sprint.transform.position)
            };
            var start = active.Motor.Position;
            joystick.OnPointerDown(pointer);
            await WaitFor(() => joystick.Value.sqrMagnitude > .25f && Vector3.Distance(start, active.Motor.Position) > .20f,
                "The production joystick moved the selected field player");
            sprint.OnPointerDown(press);
            await WaitFor(() => active.GetComponent<SwimmerStamina>().IsSprinting, "The production Sprint button activated");
            float sprintSpeed = active.Motor.Velocity.magnitude;
            sprint.OnPointerUp(press);
            joystick.OnPointerUp(pointer);
            app.ReturnToLobby(true);
            await WaitFor(() => Object.FindAnyObjectByType<HubView>()?.Page == "Lobby", "Return to MainLobby");
            if (Fingerprint(HubApplication.SavePath) != profile || Fingerprint(HubApplication.SavePath + ".bak") != backup)
                throw new InvalidOperationException("The real profile or its backup changed.");
            string result = FormattableString.Invariant($"Boot > Play > Quick Match. Shared mesh on 14 starters including both keepers, 16 reserve actors, live hip shape weight {peak:F2}%, joystick and Sprint pointer handlers, and return to MainLobby. Sprint activation speed {sprintSpeed:F2} m/s. Real profile and backup hashes matched.");
            File.WriteAllText(Evidence + "Quick-Match-verification.txt", result);
            return result;
        }
        finally
        {
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena")
            {
                app.ReturnToLobby(true);
                await WaitFor(() => Object.FindAnyObjectByType<HubView>()?.Page == "Lobby", "Clean up isolated Quick Match");
            }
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
        var names = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();
        int leftShape = Array.FindIndex(names, n => n.EndsWith("Articulation_LeftUpperLeg_5", StringComparison.Ordinal));
        int rightShape = Array.FindIndex(names, n => n.EndsWith("Articulation_RightUpperLeg_5", StringComparison.Ordinal));
        var leftContour = Enumerable.Range(0, names.Length).Where(i => names[i].Contains("HipContour_L_")).ToArray();
        var rightContour = Enumerable.Range(0, names.Length).Where(i => names[i].Contains("HipContour_R_")).ToArray();
        var expected = AssetDatabase.LoadAssetAtPath<GameObject>(ProductionPrefab)
            .GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "AthleteBody").sharedMesh;
        bool usesExpectedShapes = calibrate ? leftShape >= 0 && rightShape >= 0 :
            leftContour.Length == 2 && rightContour.Length == 2;
        if (!usesExpectedShapes || mesh != expected)
        {
            hub.Show("Lobby");
            throw new InvalidOperationException(calibrate
                ? "Before requires the original production 33A.5A mesh."
                : "After requires the production 33A.5A.1 contour mesh.");
        }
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
        string Group(string name)
        {
            if (name.Contains("Hip_L_Seated") || name.Contains("Hip_R_Seated")) return "Seated";
            if (name.Contains("HipFlex_")) return "Dynamic";
            if (name.Contains("Articulation_") && name.Contains("UpperLeg"))
                return name.EndsWith("_5", StringComparison.Ordinal) ? "Deep" : "Articulation";
            return "";
        }
        var groups = names.Select(Group).ToArray();
        var originalWeights = new float[names.Length];
        var interference = new List<string> { "pose,mode,min_ratio,below_35pct,above_200pct,max_delta_mm,active_weights" };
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
                if (locomotion) pick = Samples / 2;
                // Standing and sitting use fixed mid-cycle frames. The aquatic cases show the deepest captured phase.
                if (index is 0 or 2 || locomotion) pick = Samples / 2;
                await SetTime(duration * pick / Samples);
                using var sheet = new ImageSheet(Angles.Length, 1);
                for (int view = 0; view < Angles.Length; view++)
                    Paint(sheet.Texture, view, 0, Angles[view], index == 0 || locomotion);
                sheet.Save(Scratch + label + "-" + move.name + ".png");
                if (calibrate && !locomotion && index != 0) CompareGroups(move.name);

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
                    Record("Sweep", degrees, false);
                    int view = Array.IndexOf(SweepViews, degrees);
                    if (view >= 0) Paint(sweepSheet.Texture, view, 0, 90f, false);
                }
                sweepSheet.Save(Scratch + label + "-Flexion-Sweep.png");
            }
            await SetTime(catalog.moves[2].clip.length * .5f);
            var other = axes.Thighs[1].rotation;
            for (int degrees = SweepStart; degrees <= SweepEnd; degrees += 5)
            {
                await Awaitable.NextFrameAsync();
                axes.Thighs[0].rotation = Quaternion.AngleAxis(seatedAngles[0] - degrees, axes.Right) * seated[0];
                axes.Thighs[1].rotation = Quaternion.AngleAxis(seatedAngles[1] - 30f, axes.Right) * other;
                await Awaitable.EndOfFrameAsync();
                Record("LeftSweep", degrees, false);
            }
            await SetTime(catalog.moves[2].clip.length * .5f);
            for (int degrees = SweepStart; degrees <= SweepEnd; degrees += 5)
            {
                await Awaitable.NextFrameAsync();
                axes.Thighs[0].rotation = Quaternion.AngleAxis(seatedAngles[0] - 30f, axes.Right) * seated[0];
                axes.Thighs[1].rotation = Quaternion.AngleAxis(seatedAngles[1] - degrees, axes.Right) * seated[1];
                await Awaitable.EndOfFrameAsync();
                Record("RightSweep", degrees, false);
            }
            File.WriteAllLines(Evidence + label + "-pose-samples.csv", state);
            if (calibrate)
            {
                File.WriteAllLines(Evidence + "Hip-corrective-interference.csv", interference);
                File.WriteAllLines(Scratch + "shape-names.txt", names);
            }
            File.WriteAllLines(Scratch + label + "-kinematics.txt", motion);
            File.WriteAllLines(Scratch + label + "-standing-and-strokes.txt", signature);
            if (!calibrate) await CaptureKit();
            return $"{label}: {Poses.Length * Samples} Studio samples, {SweepEnd - SweepStart + 1} bilateral flexion steps and 38 unilateral samples.";
        }
        finally
        {
            hub.Show("Lobby");
            Object.Destroy(baked);
            Object.Destroy(cameraObject);
            target.Release();
            Object.Destroy(target);
        }

        async Task CaptureKit()
        {
            stage.SelectMove(2);
            stage.Playing = false;
            await SetTime(catalog.moves[2].clip.length * .5f);
            var prior = stage.Kit.Colors;
            var kit = prior;
            kit.preserveSourceGarment = false;
            kit.garment = new Color(.06f, .24f, .73f);
            kit.garmentSecondary = new Color(.98f, .64f, .09f);
            kit.sideStripe = true;
            try
            {
                stage.Kit.Set(kit);
                await Awaitable.EndOfFrameAsync();
                using var sheet = new ImageSheet(Angles.Length, 1);
                for (int i = 0; i < Angles.Length; i++) Paint(sheet.Texture, i, 0, Angles[i], false);
                sheet.Save(Evidence + "Sitting-Kit-Customization.png");
            }
            finally { stage.Kit.Set(prior); }
        }

        async Task SetTime(float time)
        {
            timestamp.SetValue(stage, time);
            dirty.SetValue(stage, true);
            await Awaitable.NextFrameAsync();
            await Awaitable.EndOfFrameAsync();
        }

        void CompareGroups(string pose)
        {
            var modes = new[] { "All", "Off", "WithoutDeep", "Seated", "Dynamic", "Articulation", "Deep" };
            for (int i = 0; i < names.Length; i++) originalWeights[i] = body.GetBlendShapeWeight(i);
            body.BakeMesh(baked);
            var originalVertices = baked.vertices;
            using var comparison = new ImageSheet(2, modes.Length);
            try
            {
                for (int row = 0; row < modes.Length; row++)
                {
                    string mode = modes[row];
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (groups[i] == "") continue;
                        bool enabled = mode == "All" || mode == groups[i] || (mode == "WithoutDeep" && groups[i] != "Deep");
                        body.SetBlendShapeWeight(i, enabled ? originalWeights[i] : 0f);
                    }
                    body.BakeMesh(baked);
                    baked.GetVertices(vertices);
                    var ratios = region.Select(r => Area(vertices[r.A], vertices[r.B], vertices[r.C]) / r.Area).ToArray();
                    var delta = vertices.Select((v, i) => Vector3.Distance(v, originalVertices[i])).Max();
                    string active = string.Join("|", Enumerable.Range(0, names.Length).Where(i => groups[i] != "" && body.GetBlendShapeWeight(i) > .001f)
                        .Select(i => FormattableString.Invariant($"{names[i]}={body.GetBlendShapeWeight(i):F2}")));
                    interference.Add(FormattableString.Invariant($"{pose},{mode},{ratios.Min():F5},{ratios.Count(v => v < .35f)},{ratios.Count(v => v > 2f)},{delta * 1000f:F2},{active}"));
                    Paint(comparison.Texture, 0, modes.Length - 1 - row, 90f, false);
                    Paint(comparison.Texture, 1, modes.Length - 1 - row, 145f, false);
                }
                comparison.Save(Evidence + pose + "-Corrective-Isolation.png");
            }
            finally
            {
                for (int i = 0; i < names.Length; i++) body.SetBlendShapeWeight(i, originalWeights[i]);
            }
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
            float leftWeight = leftShape < 0 ? leftContour.Sum(body.GetBlendShapeWeight) : body.GetBlendShapeWeight(leftShape);
            float rightWeight = rightShape < 0 ? rightContour.Sum(body.GetBlendShapeWeight) : body.GetBlendShapeWeight(rightShape);
            state.Add(FormattableString.Invariant($"{pose},{frame},{stage.MotionTime:F5},{axes.Flexion(0):F4},{axes.Flexion(1):F4},{leftWeight:F5},{rightWeight:F5},{minArea:F5},{compressed},{stretched},{step:F6}"));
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
            camera.orthographicSize = standing ? .99f : .30f;
            if (standing) aim = body.bounds.center;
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
        new(new GZipStream(File.Create("Temp/Wps33A5A1/" + name), System.IO.Compression.CompressionLevel.Fastest));

    sealed class ImageSheet : IDisposable
    {
        public readonly Texture2D Texture;
        public ImageSheet(int columns, int rows) =>
            Texture = new Texture2D(columns * Width, rows * Height, TextureFormat.RGB24, false);
        public void Save(string path) => File.WriteAllBytes(path, Texture.EncodeToPNG());
        public void Dispose() => Object.Destroy(Texture);
    }
}

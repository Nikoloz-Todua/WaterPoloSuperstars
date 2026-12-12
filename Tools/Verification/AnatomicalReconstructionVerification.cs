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

public static class AnatomicalReconstructionVerification
{
    const string Evidence = "docs/Evidence/Milestone33A7A/";
    const string Scratch = "Temp/Wps33A7A/";
    const string ProductionPrefab = "Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/WPS Athlete 002.prefab";
    const int Samples = 32, Width = 420, Height = 340;
    static readonly float[] Angles = {90, 45, 145, 180};
    public static Task<string> Before() => Capture("Before", true);
    public static Task<string> After() => Capture("After", false);

    public static string BindCandidate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Use Edit Mode.");
        var prefab = PrefabUtility.LoadPrefabContents(ProductionPrefab);
        try
        {
            var mesh = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "AthleteBody").sharedMesh;
            if (mesh.GetBlendShapeIndex("Muscle_LeftUpperArm_1") < 0 &&
                !Enumerable.Range(0, mesh.blendShapeCount).Any(i => mesh.GetBlendShapeName(i).EndsWith("Muscle_LeftUpperArm_1")))
                throw new InvalidOperationException("Import the anatomical fit first.");
            prefab.GetComponent<AthletePoseCorrectives>().SetDynamicFit(File.ReadAllText("Tools/Art/Athlete002Articulation.json"));
            if (PrefabUtility.SaveAsPrefabAsset(prefab, ProductionPrefab) == null) throw new IOException(ProductionPrefab);
            return mesh.blendShapeCount + " production shapes bound.";
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
    }

    public static string ImportBefore() => InspectImport("Before");
    public static string ImportAfter() => InspectImport("After");

    static string InspectImport(string label)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ProductionPrefab);
        var body = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "AthleteBody");
        var mesh = body.sharedMesh;
        using var meshData = MeshUtility.AcquireReadOnlyMeshData(mesh);
        using var p = new Unity.Collections.NativeArray<Vector3>(mesh.vertexCount, Unity.Collections.Allocator.Temp);
        meshData[0].GetVertices(p);
        using var writer = Compressed(Scratch + label + "-bind.csv.gz");
        var allWeights = mesh.GetAllBoneWeights();
        var counts = mesh.GetBonesPerVertex();
        int slot = 0, maxInfluences = 0;
        float maxSumError = 0;
        for (int i = 0; i < mesh.vertexCount; i++)
        {
            Vector3 v = p[i];
            writer.Write(FormattableString.Invariant($"{v.x:R},{v.y:R},{v.z:R}"));
            float sum = 0;
            for (int j = 0; j < counts[i]; j++, slot++)
            {
                var influence = allWeights[slot];
                writer.Write(FormattableString.Invariant($",{body.bones[influence.boneIndex].name}:{influence.weight:R}"));
                sum += influence.weight;
            }
            writer.WriteLine();
            maxSumError = Mathf.Max(maxSumError, Mathf.Abs(sum - 1f));
            maxInfluences = Mathf.Max(maxInfluences, counts[i]);
        }
        return FormattableString.Invariant($"{mesh.vertexCount} imported vertices, maximum {maxInfluences} influences, maximum weight sum error {maxSumError:R}.");
    }

    sealed class MemoryProfile : IProfileRepository
    {
        string saved;
        public LocalProfile Load() => saved == null ? null : LocalProfileCodec.FromJson(saved);
        public void Save(LocalProfile profile) => saved = JsonUtility.ToJson(profile);
    }

    public static Task<string> LiveBefore() => QuickMatch("Before");
    public static Task<string> LiveAfter() => QuickMatch("After");

    const string ParityEvidence = "docs/Evidence/Milestone33A7A2/";
    const string ParityScratch = "Temp/Wps33A7A2/";

    public static Task<string> ParityEntryBefore() => QuickMatch("EntryBefore", ParityEvidence, true);
    public static Task<string> ParityEntryAfter() => QuickMatch("EntryAfter", ParityEvidence, true);
    public static async Task<string> ParityEntryFinal()
    {
        var previous = Time.timeScale;
        Time.timeScale = 1.8f;
        try { return await QuickMatch("EntryFinal", ParityEvidence, true); }
        finally { Time.timeScale = previous; }
    }
    public static Task<string> ParityTrial() => Capture("Candidate", false, ParityEvidence, ParityScratch, false, true);

    public static Task<string> RecoveryMatch() => QuickMatch("Production", RecoveryEvidence, true);

    static async Task<string> QuickMatch(string label, string evidence = Evidence, bool ceremony = false)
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
            await WaitFor(() => SceneManager.GetActiveScene().name == "OlympicMatchArena" && Object.FindAnyObjectByType<PreMatchPresentation>() != null, "Quick Match and Skip Intro");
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
            var intro = Object.FindAnyObjectByType<PreMatchPresentation>();
            if (ceremony) await ObservePresentation(intro, evidence, label);
            else intro.SkipAll();
            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            await WaitFor(() => match.IsPlaying && !match.AwaitingOpeningPossession, "First live possession");

            await WaitFor(() => PeakWeight() > 0f,
                "A corrected hip pose during live play");
            float peak = PeakWeight();
            await Screenshot(label + "-Quick-Match", evidence);
            var times = new List<float>();
            var garbage = new List<long>();
            var animation = new List<long>();
            var corrections = new List<long>();
            using (var gc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 1))
            using (var skin = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Animation, "Athlete Dynamic Correctives", 1))
            using (var cpu = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Animation, "Animators.Update", 1))
            {
                for (int i = 0; i < 180; i++)
                {
                    await Awaitable.NextFrameAsync();
                    times.Add(Time.unscaledDeltaTime * 1000);
                    corrections.Add(skin.Valid ? skin.LastValue : -1);
                    garbage.Add(gc.Valid ? gc.LastValue : -1);
                    animation.Add(cpu.Valid ? cpu.LastValue : -1);
                }
            }
            File.WriteAllLines(evidence + label + "-14-athlete-frames.csv", new[] { "frame_ms,frame_gc_bytes,animators_update_ns,dynamic_correctives_ns" }.Concat(times.Select((t,i) => FormattableString.Invariant($"{t:F4},{garbage[i]},{animation[i]},{corrections[i]}"))));
            app.ReturnToLobby(true);
            await WaitFor(() => Object.FindAnyObjectByType<HubView>()?.Page == "Lobby", "Return to MainLobby");
            if (Fingerprint(HubApplication.SavePath) != profile || Fingerprint(HubApplication.SavePath + ".bak") != backup)
                throw new InvalidOperationException("The real profile or its backup changed.");
            string result = FormattableString.Invariant($"Boot > Play > Quick Match. Shared mesh on 14 starters including both keepers, 16 reserve actors, live hip shape weight {peak:F2}%, 180 advancing frames and return to MainLobby. Real profile and backup hashes matched.");
            File.WriteAllText(evidence + label + "-Quick-Match-verification.txt", result);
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

    static async Task ObservePresentation(PreMatchPresentation intro, string evidence, string label)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        var stageLog = new List<string> { "frame,stage,time,entry_contacts,warmup_balls" };
        var footLog = new List<string> { "frame,stage_time,side,slot,delay,root_x,root_y,root_z,skin_min_y,deck_top_y,lip_x,lip_z,splashed,deck_gap_m,rope_gap_m" };
        bool compact = evidence == ParityEvidence;
        var pool = Object.FindAnyObjectByType<PoolBounds>();
        var decks = Object.FindObjectsByType<MeshRenderer>().Where(r=>r.name.EndsWith("Non Slip Walking Deck")).ToArray();
        File.WriteAllLines(evidence+(compact ? label+"-deck-surfaces.txt" : "Deck-surfaces.txt"), decks.Select(r => $"{r.name} {r.bounds} collider {r.GetComponent<Collider>()}"));
        var slots = new List<(object lane, Transform root, SkinnedMeshRenderer skin, int side, int index)>();
        var baked = new Mesh();
        var vertices = new List<Vector3>();
        bool record = label == "EntryFinal";
        string entryFrames = ParityScratch + "EntryFinal-frames/";
        if (record) Directory.CreateDirectory(entryFrames);
        var frameSizes = new List<string> { "index,stage_time" };
        var reduced = record ? new RenderTexture(960, 288, 0) : null;
        var small = record ? new Texture2D(960, 288, TextureFormat.RGB24, false) : null;
        var images = new HashSet<string>();
        int previousContacts = -1;
        float deadline = Time.realtimeSinceStartup + 240f;
        try
        {
            while (intro != null && intro.Active && Time.realtimeSinceStartup < deadline)
            {
                await Awaitable.NextFrameAsync();
                await Awaitable.EndOfFrameAsync();
                if (intro == null) break;
                int contacts = intro.PoolEntryContacts;
                string stage = intro.Stage.ToString();
                stageLog.Add(FormattableString.Invariant($"{Time.frameCount},{stage},{intro.StageElapsed:F4},{contacts},{intro.PracticeBallCount}"));
                string shot = stage;
                if (intro.Stage == PreMatchStage.PoolEntry)
                {
                    if (record)
                    {
                        Time.timeScale = 1f;
                        if (Time.frameCount % 4 == 0)
                        {
                            var screen = ScreenCapture.CaptureScreenshotAsTexture();
                            var active = RenderTexture.active;
                            Graphics.Blit(screen, reduced);
                            RenderTexture.active = reduced;
                            small.ReadPixels(new Rect(0,0,960,288),0,0,false);
                            RenderTexture.active = active;
                            Object.Destroy(screen);
                            int sequence = frameSizes.Count-1;
                            File.WriteAllBytes($"{entryFrames}{sequence:D4}.jpg",small.EncodeToJPG(78));
                            frameSizes.Add(FormattableString.Invariant($"{sequence},{intro.StageElapsed:F4}"));
                        }
                    }
                    shot += "-" + intro.AquaticPhase;
                    if (!compact) shot += "-" + contacts;
                    if (slots.Count == 0)
                    {
                        var cast = intro.GetType().GetField("cast",flags).GetValue(intro);
                        var aquatic = cast.GetType().GetProperty("Aquatic",flags).GetValue(cast);
                        var lanes = (Array)aquatic.GetType().GetField("lanes",flags).GetValue(aquatic);
                        for (int side=0; side<lanes.Length; side++)
                        {
                            var team=(Array)lanes.GetValue(side);
                            for (int i=0;i<team.Length;i++)
                            {
                                var lane=team.GetValue(i);
                                var actor=lane.GetType().GetField("Athlete").GetValue(lane);
                                var root=(Transform)actor.GetType().GetField("Root").GetValue(actor);
                                slots.Add((lane,root,root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r=>r.name=="AthleteBody"),side,i));
                            }
                        }
                    }
                    if (!compact || Time.frameCount % 2 == 0) foreach(var slot in slots)
                    {
                        var t=slot.lane.GetType();
                        var lip=(Vector3)t.GetField("Lip").GetValue(slot.lane);
                        var pos=slot.root.position;
                        slot.skin.BakeMesh(baked);
                        baked.GetVertices(vertices);
                        float low=float.PositiveInfinity, deckGap=float.PositiveInfinity, ropeGap=float.PositiveInfinity;
                        var matrix=slot.skin.transform.localToWorldMatrix;
                        float halfWidth=pool.Width*.5f, halfLength=pool.Length*.5f;
                        Vector3 center=pool.transform.position;
                        foreach (var vertex in vertices)
                        {
                            Vector3 world=matrix.MultiplyPoint3x4(vertex);
                            low=Mathf.Min(low,world.y);
                            foreach(var deckPart in decks)
                            {
                                var bounds=deckPart.bounds;
                                if(world.x>=bounds.min.x && world.x<=bounds.max.x && world.z>=bounds.min.z && world.z<=bounds.max.z)
                                    deckGap=Mathf.Min(deckGap,world.y-bounds.max.y);
                            }
                            if(Mathf.Abs(world.z-center.z)<halfLength)
                            {
                                float x=Mathf.Abs(world.x-center.x)-halfWidth;
                                float y=world.y-(pool.Waterline+.025f);
                                ropeGap=Mathf.Min(ropeGap,Mathf.Sqrt(x*x+y*y)-.055f);
                            }
                        }
                        var deck=decks.FirstOrDefault(r=>r.bounds.min.x<=pos.x && r.bounds.max.x>=pos.x && r.bounds.min.z<=pos.z && r.bounds.max.z>=pos.z);
                        float top=deck!=null?deck.bounds.max.y:float.NaN;
                        footLog.Add(FormattableString.Invariant($"{Time.frameCount},{intro.StageElapsed:F4},{slot.side},{slot.index},{t.GetField("Delay").GetValue(slot.lane)},{pos.x:F5},{pos.y:F5},{pos.z:F5},{low:F5},{top:F5},{lip.x:F5},{lip.z:F5},{t.GetField("Splashed").GetValue(slot.lane)},{deckGap:F5},{ropeGap:F5}"));
                    }
                }
                else if (intro.Stage == PreMatchStage.Warmup)
                {
                    if (record) Time.timeScale = 1.8f;
                    shot += "-" + intro.CurrentShot;
                }
                if (intro.StageElapsed>.12f && images.Add(shot))
                    await Screenshot((compact ? label+"-Presentation-" : "Presentation-")+shot.Replace(" ","-"),compact ? ParityScratch : evidence);
                previousContacts=Math.Max(previousContacts,contacts);
            }
            if (intro != null && intro.Active) throw new TimeoutException("Prematch completion");
            if (previousContacts != 14) throw new InvalidOperationException("Observed "+previousContacts+" water entries.");
        }
        finally
        {
            Object.Destroy(baked);
            if (record)
            {
                Object.Destroy(small);
                reduced.Release();
                Object.Destroy(reduced);
                File.WriteAllLines(evidence+label+"-video-timing.csv",frameSizes);
            }
            File.WriteAllLines(evidence+(compact ? label+"-presentation.csv" : "Presentation.csv"), stageLog);
            File.WriteAllLines(evidence+(compact ? label+"-entry-skin.csv" : "Entry-skin.csv"),footLog);
        }
    }

    static Button Button(string name) => Object.FindObjectsByType<Button>().FirstOrDefault(button => button.name == name);

    static async Task WaitFor(Func<bool> test, string label)
    {
        float deadline = Time.realtimeSinceStartup + 35f;
        while (!test() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
        if (!test()) throw new InvalidOperationException(label);
    }

    static string Fingerprint(string path)
    {
        if (!File.Exists(path)) return "";
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    static async Task Screenshot(string name, string evidence = Evidence)
    {
        await Awaitable.EndOfFrameAsync();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(evidence + name + ".png", image.EncodeToPNG()); }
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



        public float Flexion(int side)
        {
            var femur = Pelvis.InverseTransformDirection(Knees[side].position - Thighs[side].position);
            return Mathf.Atan2(Vector3.Dot(femur, localForward), Vector3.Dot(femur, localDown)) * Mathf.Rad2Deg;
        }
    }

    const string RecoveryEvidence = "docs/Evidence/Milestone33A7A1/";
    const string RecoveryScratch = "Temp/Wps33A7A1/";
    public static Task<string> RecoveryBefore() => Capture("Before", true, RecoveryEvidence, RecoveryScratch, true);
    public static Task<string> RecoveryCurvature() => Capture("Curvature", false, RecoveryEvidence, RecoveryScratch, true, true);
    public static Task<string> RecoveryTrial() => Capture("Surface", false, RecoveryEvidence, RecoveryScratch, true, true);

    static async Task<string> Capture(string label, bool calibrate, string evidence = Evidence, string scratch = Scratch, bool detail = false, bool useTrial = false)
    {
        var hub = Object.FindAnyObjectByType<HubView>();
        if (!Application.isPlaying || hub == null) throw new InvalidOperationException("Start Boot and wait for MainLobby.");
        Directory.CreateDirectory(evidence);
        Directory.CreateDirectory(scratch);
        hub.Show("Tactics");
        hub.Show("Athlete Studio");
        await Awaitable.NextFrameAsync();
        var stage = Object.FindAnyObjectByType<AthleteStudioStage>();
        var animator = stage.PreviewAthlete.GetComponent<Animator>();
        var body = animator.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
        if (useTrial)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Wps33A7A1Trial.fbx");
            var trial = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "AthleteBody");
            var avatar = AssetDatabase.LoadAllAssetsAtPath("Assets/Wps33A7A1Trial.fbx").OfType<Avatar>().Single();
            if (!avatar.isHuman || !avatar.isValid || !trial.bones.Select(b=>b.name).SequenceEqual(body.bones.Select(b=>b.name)) ||
                !trial.sharedMesh.bindposes.SequenceEqual(body.sharedMesh.bindposes) ||
                !Enumerable.Range(0,body.sharedMesh.blendShapeCount).All(i=>trial.sharedMesh.GetBlendShapeName(i)==body.sharedMesh.GetBlendShapeName(i)))
                throw new InvalidOperationException("Candidate skin binding mismatch");
            body.sharedMesh = trial.sharedMesh;
        }
        var mesh = body.sharedMesh;
        var names = Enumerable.Range(0, mesh.blendShapeCount).Select(mesh.GetBlendShapeName).ToArray();
        var leftContour = Enumerable.Range(0, names.Length).Where(i => names[i].Contains("HipContour_L_")).ToArray();
        var rightContour = Enumerable.Range(0, names.Length).Where(i => names[i].Contains("HipContour_R_")).ToArray();
        var expected = AssetDatabase.LoadAssetAtPath<GameObject>(ProductionPrefab)
            .GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "AthleteBody").sharedMesh;
        if (!useTrial && mesh != expected) throw new InvalidOperationException("Studio mesh differs from production.");
        var axes = new HipAxes(animator, body);
        var cameraObject = new GameObject("Hip comparison camera");
        var camera = cameraObject.AddComponent<Camera>();
        var target = new RenderTexture(Width, Height, 24);
        var baked = new Mesh();
        var state = new List<string> { "pose,frame,time_s,left_deg,right_deg,left_weight,right_weight,hip_area_min,hip_below_35pct,hip_above_200pct,max_hip_vertex_step_m" };
        var motion = new List<string>();
        using var matrices = calibrate ? Compressed(scratch + "Before-skin-matrices.csv.gz") : null;
        using var shapes = calibrate ? Compressed(scratch + "Before-shape-weights.csv.gz") : null;
        matrices?.WriteLine("move,phase,bone,m00,m01,m02,m03,m10,m11,m12,m13,m20,m21,m22,m23");
        shapes?.WriteLine("move,phase,shape,weight");
        var bones = body.bones;
        var bind = mesh.bindposes;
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
            for (int index = 0; index < catalog.moves.Length; index++)
            {
                var move = catalog.moves[index];
                stage.SelectMove(index);
                stage.Playing = false;
                float duration = (float)typeof(AthleteStudioStage).GetProperty("Duration", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(stage);
                using var lower = new ImageSheet(Angles.Length, 8);
                using var upper = new ImageSheet(Angles.Length, 8);
                using var digits = detail ? new ImageSheet(Angles.Length, 8) : null;
                using var feet = detail ? new ImageSheet(Angles.Length, 8) : null;
                for (int i = 0; i < Samples; i++)
                {
                    await SetTime(duration * i / Samples);
                    Record(move.name, i, true);
                    if (i % 4 != 0) continue;
                    for (int view = 0; view < Angles.Length; view++)
                    {
                        if (detail)
                        {
                            Paint(digits.Texture, view, 7 - i / 4, Angles[view], false, HumanBodyBones.RightHand);
                            Paint(feet.Texture, view, 7 - i / 4, Angles[view], false, HumanBodyBones.RightFoot);
                        }
                        Paint(lower.Texture, view, 7 - i / 4, Angles[view], false);
                        Paint(upper.Texture, view, 7 - i / 4, Angles[view], true);
                    }
                }
                digits?.Save(evidence + label + "-" + move.name + "-Hand.jpg");
                feet?.Save(evidence + label + "-" + move.name + "-Foot.jpg");
                lower.Save((detail ? evidence : scratch) + label + "-" + move.name + "-Hip.jpg");
                upper.Save((detail ? evidence : scratch) + label + "-" + move.name + "-Upper.jpg");
            }
            File.WriteAllLines(evidence + label + "-pose-samples.csv", state);
            using (var output = Compressed(scratch + label + "-bones.csv.gz"))
                foreach (var line in motion) output.WriteLine(line);
            File.WriteAllText(evidence + label + "-import.txt",
                $"Body {mesh.vertexCount} vertices, {mesh.GetIndexCount(0)/3} triangles, {bones.Length} mapped skin bones, {mesh.blendShapeCount} shapes, {UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(mesh)} bytes. Avatar {animator.avatar.name} valid {animator.avatar.isValid} human {animator.avatar.isHuman}. Equipped triangles {animator.GetComponentsInChildren<SkinnedMeshRenderer>(true).Sum(r => Enumerable.Range(0, r.sharedMesh.subMeshCount).Sum(k => (long)r.sharedMesh.GetIndexCount(k) / 3))}.");
            return label + " finished.";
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
            float leftWeight = leftContour.Sum(body.GetBlendShapeWeight);
            float rightWeight = rightContour.Sum(body.GetBlendShapeWeight);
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

        void Paint(Texture2D sheet, int column, int row, float yaw, bool standing, HumanBodyBones bone = HumanBodyBones.LastBone)
        {
            var root = animator.transform;
            Vector3 aim = axes.Pelvis.position - root.up * .045f + root.forward * .08f;
            camera.orthographicSize = standing ? .46f : .29f;
            if (standing) aim = animator.GetBoneTransform(HumanBodyBones.Chest).position + root.up * .095f;
            if (bone != HumanBodyBones.LastBone)
            {
                var joint = animator.GetBoneTransform(bone);
                aim = joint.position;
                if (bone == HumanBodyBones.RightHand && joint.Find("middle_01_r") is Transform knuckle)
                    aim = Vector3.Lerp(joint.position, knuckle.position, .85f);
                camera.orthographicSize = bone == HumanBodyBones.RightHand ? .155f : .23f;
            }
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
        new(new GZipStream(File.Create(name), System.IO.Compression.CompressionLevel.Fastest));

    sealed class ImageSheet : IDisposable
    {
        public readonly Texture2D Texture;
        public ImageSheet(int columns, int rows) =>
            Texture = new Texture2D(columns * Width, rows * Height, TextureFormat.RGB24, false);
        public void Save(string path) => File.WriteAllBytes(path, Texture.EncodeToJPG(86));
        public void Dispose() => Object.Destroy(Texture);
    }
}

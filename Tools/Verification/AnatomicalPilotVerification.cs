using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

public static class AnatomicalPilotVerification
{
    const string Evidence = "docs/Evidence/Milestone33A3/";
    const int Width = 320, Height = 240, Frames = 12;

    public static async Task<string> Compare()
    {
        var camera = Object.FindAnyObjectByType<Camera>();
        if (!EditorApplication.isPlaying || camera == null || camera.gameObject.scene.path != AnatomicalPilotSetup.ReviewPath)
            throw new InvalidOperationException("Enter Play Mode in the isolated anatomical review scene.");
        int startFrame = Time.frameCount;
        var oldPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PilotAnimationRefinementSetup.Folder + "/Integrated Pilot.prefab");
        var newPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AnatomicalPilotSetup.PrefabPath);
        var standIn = camera.gameObject.scene.GetRootGameObjects().SingleOrDefault(root =>
            root.GetComponentInChildren<SkinnedMeshRenderer>(true) != null);
        bool standInWasActive = standIn != null && standIn.activeSelf;
        if (standInWasActive) standIn.SetActive(false);
        var sourceModel = AssetDatabase.LoadAssetAtPath<GameObject>(PilotAnimationRefinementSetup.Folder + "/IntegratedReference.fbx");
        var source = new GameObject("Original Meshy source");
        var originalMesh = sourceModel.GetComponentsInChildren<MeshFilter>(true).Single(filter => filter.name == "MeshyReference");
        var mesh = source.AddComponent<MeshFilter>();
        mesh.sharedMesh = originalMesh.sharedMesh;
        var sourceTransform = sourceModel.transform.worldToLocalMatrix * originalMesh.transform.localToWorldMatrix;
        source.transform.SetPositionAndRotation(sourceTransform.GetPosition(), sourceTransform.rotation);
        source.transform.localScale = sourceTransform.lossyScale;
        source.AddComponent<MeshRenderer>().sharedMaterial = PilotAnimationRefinementSetup.Load().skin;
        var prior = Object.Instantiate(oldPrefab);
        var candidate = Object.Instantiate(newPrefab);
        var subjects = new[] { new Subject(prior, false), new Subject(candidate, true) };
        using var render = new FrameCapture(camera);
        try
        {
            source.SetActive(false);
            prior.SetActive(false);
            candidate.SetActive(false);
            using (var sheet = new Sheet(3, 3))
            {
                var models = new[] { source, prior, candidate };
                // Raw Meshy has no bones. Compare its source pose with both rigs'
                // relaxed stand using the same views and material.
                for (int row = 0; row < models.Length; row++)
                {
                    models[row].SetActive(true);
                    if (row > 0) subjects[row - 1].Sample(Clip(0), .3f);
                    for (int column = 0; column < 3; column++)
                        render.Tile(sheet, row, column, new Vector3(0, 1.41f, 0), column * 90, .48f);
                    models[row].SetActive(false);
                    await Awaitable.NextFrameAsync();
                }
                sheet.Save("Source-Previous-Candidate-Shoulders");
            }

            var rows = new List<string> { "Clip,Subject,Phase,Raw left wrist deg,Raw right wrist deg,Left wrist deg,Right wrist deg,Left compressed,Left region,Right compressed,Right region" };
            var handRows = new List<string> { "Clip,Subject,Phase,Raw left delta deg,Raw left joint,Raw right delta deg,Raw right joint,Reviewed left delta deg,Reviewed left joint,Reviewed right delta deg,Reviewed right joint" };
            var deformation = new List<string> { "clip,phase,bone,m00,m01,m02,m03,m10,m11,m12,m13,m20,m21,m22,m23" };
            foreach (int motion in new[] { 0, 1, 3, 11, 12, 14, 15, 16, 17, 18, 19 })
            {
                var clip = Clip(motion);
                bool sequence = motion is 14 or 15 or 17;
                using var sheet = sequence ? new Sheet(6, 4) : null;
                using var opposite = motion == 14 ? new Sheet(6, 4) : null;
                for (int index = 0; index < subjects.Length; index++)
                {
                    var subject = subjects[index];
                    subject.Root.SetActive(true);
                    for (int phase = 0; phase < Frames; phase++)
                    {
                        subject.Sample(clip, phase / (float)Frames, motion is 14 or 15);
                        rows.Add(FormattableString.Invariant($"{clip.name},{index},{phase},{subject.Measure()}"));
                        handRows.Add(FormattableString.Invariant($"{clip.name},{index},{phase},{subject.RawFingerMotion},{subject.FingerMotion()}"));
                        if (index == 1 && motion is 0 or 14 or 15 or 17 or 19)
                            subject.RecordDeformation(deformation, clip.name, phase);
                        await Awaitable.EndOfFrameAsync();
                        if (sequence)
                            render.Tile(sheet, index * 2 + phase / 6, phase % 6, subject.Shoulders, motion == 17 ? 30 : 62, .57f);
                        if (opposite != null)
                            render.Tile(opposite, index * 2 + phase / 6, phase % 6, subject.Shoulders, -62, .57f);
                        await Awaitable.NextFrameAsync();
                    }
                    subject.Root.SetActive(false);
                }
                sheet?.Save(clip.name + "-Cycle");
                opposite?.Save("WaterPoloFreestyle-Opposite-Cycle");
            }
            File.WriteAllLines(Evidence + "unity-sampled-motion.csv", rows);
            File.WriteAllLines(Evidence + "unity-finger-motion.csv", handRows);
            File.WriteAllLines(Evidence + "unity-candidate-deformation.csv", deformation);
            candidate.SetActive(true);
            using (var sheet = new Sheet(2, 2))
            {
                for (int row = 0; row < 2; row++)
                {
                    subjects[1].Sample(Clip(0), .3f);
                    subjects[1].RaiseArms(row == 1);
                    await Awaitable.EndOfFrameAsync();
                    render.Tile(sheet, row, 0, subjects[1].Shoulders, 0, .76f);
                    render.Tile(sheet, row, 1, subjects[1].Shoulders, 180, .76f);
                    await Awaitable.NextFrameAsync();
                }
                sheet.Save("Candidate-Lateral-And-Overhead");
            }
            using (var sheet = new Sheet(3, 2))
            {
                for (int column = 0; column < 3; column++)
                {
                    subjects[1].Sample(Clip(19), .5f);
                    await Awaitable.NextFrameAsync();
                    render.Tile(sheet, 0, column, subjects[1].Shoulders, column * 90, .61f);
                    subjects[1].Sample(Clip(14), column / 3f, true);
                    await Awaitable.NextFrameAsync();
                    render.Tile(sheet, 1, column, subjects[1].RightHand, 75, .22f);
                }
                sheet.Save("Candidate-Keeper-And-Wrist");
            }
            File.WriteAllText(Evidence + "unity-digit-local-bind.csv",
                "Bone,Angle deg from bind,Offset m from bind\n" + subjects[1].RawDigitBind + "\n");
            subjects[1].Sample(Clip(0), .3f);
            camera.transform.SetPositionAndRotation(new Vector3(0, 1.02f, 4f), Quaternion.Euler(0, 180, 0));
            camera.orthographicSize = 1.13f;
            camera.ResetAspect();
            await Awaitable.EndOfFrameAsync();
            var standing = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Evidence + "Candidate-GameView-Stand.png", standing.EncodeToPNG());
            Object.Destroy(standing);
            candidate.SetActive(false);
            await RecordPerformance(subjects);
            return $"Humanoid samples: {rows.Count - 1}, Editor frames advanced: {Time.frameCount - startFrame}. Standing Game View saved.";
        }
        finally
        {
            foreach (var subject in subjects) subject.Dispose();
            Object.Destroy(source);
            Object.Destroy(prior);
            Object.Destroy(candidate);
            if (standInWasActive) standIn.SetActive(true);
        }
    }

    static async Task RecordPerformance(Subject[] subjects)
    {
        var rows = new List<string> { "Subject,Triangles,Active renderers,Shared materials,Referenced texture runtime bytes,Blend shapes,Median Editor frame ms,P95 Editor frame ms" };
        for (int i = 0; i < subjects.Length; i++)
        {
            var subject = subjects[i];
            subject.Root.SetActive(true);
            for (int warmup = 0; warmup < 20; warmup++)
            {
                subject.Sample(Clip(14), warmup / 20f, true);
                await Awaitable.NextFrameAsync();
            }
            var frameMs = new float[120];
            for (int frame = 0; frame < frameMs.Length; frame++)
            {
                subject.Sample(Clip(14), frame % 60 / 60f, true);
                await Awaitable.NextFrameAsync();
                frameMs[frame] = 1000f * Time.unscaledDeltaTime;
            }
            Array.Sort(frameMs);
            var renderers = subject.Root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r => r.enabled).ToArray();
            var materials = renderers.SelectMany(r => r.sharedMaterials).Distinct().ToArray();
            var textures = materials.SelectMany(m => m.GetTexturePropertyNames().Select(m.GetTexture))
                .Where(t => t != null).Distinct();
            long bytes = textures.Sum(Profiler.GetRuntimeMemorySizeLong);
            long triangles = renderers.Sum(r => Enumerable.Range(0, r.sharedMesh.subMeshCount)
                .Sum(slot => (long)r.sharedMesh.GetIndexCount(slot) / 3));
            int shapes = renderers.Sum(r => r.sharedMesh.blendShapeCount);
            rows.Add(FormattableString.Invariant($"{i},{triangles},{renderers.Length},{materials.Length},{bytes},{shapes},{frameMs[59]:F2},{frameMs[113]:F2}"));
            subject.Root.SetActive(false);
        }
        File.WriteAllLines(Evidence + "windows-editor-render-cost.csv", rows);
    }

    static AnimationClip Clip(int index) => Clips[index];
    static AnimationClip[] Clips => clips ??= (AnimationClip[])typeof(NextGenerationAthleteSetup)
        .GetMethod("LoadReviewMotions", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic)
        .Invoke(null, null);
    static AnimationClip[] clips;

    sealed class Subject : IDisposable
    {
        public readonly GameObject Root;
        readonly Animator animator;
        readonly SkinnedMeshRenderer body;
        readonly Transform[] shoulders, elbows, wrists, middle;
        readonly Mesh baked = new();
        readonly Mesh rest;
        readonly (Transform bone, Vector3 position, Quaternion rotation)[] digits;
        readonly bool probeNeutralDigits;
        readonly (int a, int b, int c, float area, int side)[] region;
        readonly PlayableGraph graph;
        readonly AthletePoseCorrectives shoulderCorrection;
        readonly AthleteSwimHands swimHands;
        string rawBends;
        AnimationClip current;
        AnimationClipPlayable playable;
        public Vector3 Shoulders => (shoulders[0].position + shoulders[1].position) * .5f;
        public Vector3 RightHand => wrists[1].position;
        public string RawFingerMotion { get; private set; }
        public string RawDigitBind { get; private set; }

        public Subject(GameObject root, bool probeNeutralDigits)
        {
            Root = root;
            this.probeNeutralDigits = probeNeutralDigits;
            var visual = root.GetComponentInChildren<RiggedSwimmerVisual>(true);
            if (visual != null) visual.enabled = false;
            var equipment = root.GetComponentInChildren<AthleteEquipment>(true);
            if (equipment != null)
            {
                equipment.SetCapWorn(false);
                equipment.SetPreviewKit(default, false, PilotAnimationRefinementSetup.Load().skin);
            }
            animator = root.GetComponentInChildren<Animator>(true);
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            body = root.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(x => x.name == "AthleteBody");
            body.sharedMaterial = PilotAnimationRefinementSetup.Load().skin;
            body.updateWhenOffscreen = true;
            body.bounds = new Bounds(Vector3.up, Vector3.one * 5f);
            shoulderCorrection = root.GetComponentInChildren<AthletePoseCorrectives>(true);
            if (shoulderCorrection != null)
            {
                shoulderCorrection.SetBody(body);
                shoulderCorrection.enabled = false;
            }
            swimHands = new AthleteSwimHands(animator);
            shoulders = Pair(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
            elbows = Pair(HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm);
            wrists = Pair(HumanBodyBones.LeftHand, HumanBodyBones.RightHand);
            middle = new[] { wrists[0].Find("middle_01_l"), wrists[1].Find("middle_01_r") };
            rest = body.sharedMesh;
            var meshBones = body.bones;
            var transforms = rest.bindposes;
            digits = meshBones.Select((bone, i) => (bone, i))
                .Where(pair => wrists.Any(w => pair.bone != w && pair.bone.IsChildOf(w)))
                .Select(pair =>
                {
                    int parent = Array.IndexOf(meshBones, pair.bone.parent);
                    var local = transforms[parent] * transforms[pair.i].inverse;
                    return (pair.bone, local.GetPosition(), local.rotation);
                }).ToArray();
            region = SelectTriangles();
            graph = PlayableGraph.Create(root.name);
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            AnimationPlayableOutput.Create(graph, root.name, animator);
            graph.Play();
        }

        Transform[] Pair(HumanBodyBones left, HumanBodyBones right) =>
            new[] { animator.GetBoneTransform(left), animator.GetBoneTransform(right) };

        public void Sample(AnimationClip clip, float phase, bool freeStroke = false)
        {
            if (current != clip)
            {
                if (playable.IsValid()) graph.DestroyPlayable(playable);
                current = clip;
                playable = AnimationClipPlayable.Create(graph, clip);
                playable.SetApplyFootIK(false);
                playable.SetSpeed(0);
                ((AnimationPlayableOutput)graph.GetOutput(0)).SetSourcePlayable(playable);
            }
            playable.SetTime(clip.length * phase);
            graph.Evaluate(0f);
            rawBends = Bends();
            RawFingerMotion = FingerMotion();
            if (probeNeutralDigits)
            {
                RawDigitBind = CompareDigitBind();
                // Isolate the observed fixed digit curl without changing animation
                // assets or interfering with the evaluated grip solver.
                foreach (var digit in digits)
                    digit.bone.SetLocalPositionAndRotation(digit.position, digit.rotation);
            }
            if (freeStroke) swimHands.Apply(1f);
            if (shoulderCorrection != null) ApplyShoulders.Invoke(shoulderCorrection, null);
        }

        public void RaiseArms(bool overhead)
        {
            for (int side = 0; side < 2; side++)
            {
                var direction = side == 0 ? Vector3.left : Vector3.right;
                if (overhead) direction = Vector3.up + direction * .18f;
                var arm = shoulders[side];
                arm.rotation = Quaternion.FromToRotation(elbows[side].position - arm.position, direction) * arm.rotation;
            }
            if (shoulderCorrection != null) ApplyShoulders.Invoke(shoulderCorrection, null);
        }

        static readonly System.Reflection.MethodInfo ApplyShoulders = typeof(AthletePoseCorrectives)
            .GetMethod("LateUpdate", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        (int, int, int, float, int)[] SelectTriangles()
        {
            var vertices = rest.vertices;
            var triangles = rest.triangles;
            var joints = shoulders.Select(bone => body.transform.InverseTransformPoint(bone.position)).ToArray();
            var selected = new List<(int, int, int, float, int)>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                var mid = (vertices[a] + vertices[b] + vertices[c]) / 3f;
                for (int side = 0; side < 2; side++)
                    if ((mid - joints[side]).sqrMagnitude < .15f * .15f)
                        selected.Add((a, b, c, Area(vertices, a, b, c), side));
            }
            return selected.ToArray();
        }

        public string Measure()
        {
            body.BakeMesh(baked);
            Vector3[] vertices = baked.vertices;
            var counted = new int[2];
            var compressed = new int[2];
            foreach (var (a, b, c, area, side) in region)
            {
                counted[side]++;
                if (Area(vertices, a, b, c) < .35f * area) compressed[side]++;
            }
            return FormattableString.Invariant($"{rawBends},{Bends()},{compressed[0]},{counted[0]},{compressed[1]},{counted[1]}");
        }

        public void RecordDeformation(List<string> rows, string clip, int phase)
        {
            var bones = body.bones;
            var bind = rest.bindposes;
            for (int i = 0; i < bones.Length; i++)
            {
                if (!bones[i].name.StartsWith("clavicle_", StringComparison.Ordinal) &&
                    !bones[i].name.StartsWith("upperarm_", StringComparison.Ordinal) &&
                    !bones[i].name.StartsWith("lowerarm_", StringComparison.Ordinal) &&
                    !bones[i].name.StartsWith("spine_", StringComparison.Ordinal) &&
                    bones[i].name != "neck_01" && bones[i].name != "Head" && bones[i].name != "pelvis") continue;
                var root = body.transform.localToWorldMatrix;
                var delta = bones[i].localToWorldMatrix * bind[i] * root.inverse;
                var values = new List<string>(12);
                for (int row = 0; row < 3; row++)
                    for (int col = 0; col < 4; col++)
                        values.Add(FormattableString.Invariant($"{delta[row, col]:R}"));
                rows.Add($"{clip},{phase},{bones[i].name},{string.Join(",", values)}");
            }
        }

        public string FingerMotion()
        {
            var bones = body.bones;
            var bind = rest.bindposes;
            string Peak(Transform wrist)
            {
                var wristDelta = wrist.localToWorldMatrix * bind[Array.IndexOf(bones, wrist)];
                float max = 0f;
                string joint = "";
                for (int i = 0; i < bones.Length; i++)
                {
                    if (bones[i] == wrist || !bones[i].IsChildOf(wrist) || bones[i].name.Contains("_leaf_")) continue;
                    var relative = wristDelta.inverse * bones[i].localToWorldMatrix * bind[i];
                    float angle = Quaternion.Angle(Quaternion.identity, relative.rotation);
                    if (angle <= max) continue;
                    max = angle;
                    joint = bones[i].name;
                }
                return FormattableString.Invariant($"{max:F2},{joint}");
            }
            return $"{Peak(wrists[0])},{Peak(wrists[1])}";
        }

        public string CompareDigitBind()
        {
            return string.Join("\n", digits.Where(digit => digit.bone.name.StartsWith("index_"))
                .Select(digit => FormattableString.Invariant(
                    $"{digit.bone.name},{Quaternion.Angle(digit.bone.localRotation, digit.rotation):F2},{Vector3.Distance(digit.bone.localPosition, digit.position):F6}")));
        }

        string Bends()
        {
            float Bend(int side) => Vector3.Angle(wrists[side].position - elbows[side].position,
                middle[side].position - wrists[side].position);
            return FormattableString.Invariant($"{Bend(0):F2},{Bend(1):F2}");
        }

        static float Area(Vector3[] p, int a, int b, int c) => Vector3.Cross(p[b] - p[a], p[c] - p[a]).magnitude;
        public void Dispose()
        {
            graph.Destroy();
            Object.Destroy(baked);
        }
    }

    sealed class Sheet : IDisposable
    {
        public readonly Texture2D Pixels;
        readonly int rows;
        public Sheet(int columns, int rows)
        {
            this.rows = rows;
            Pixels = new Texture2D(Width * columns, Height * rows, TextureFormat.RGB24, false);
        }
        public void Copy(int row, int column) => Pixels.ReadPixels(new Rect(0, 0, Width, Height),
            column * Width, (rows - 1 - row) * Height, false);
        public void Save(string name)
        {
            File.WriteAllBytes(Evidence + name + ".png", Pixels.EncodeToPNG());
        }
        public void Dispose() => Object.Destroy(Pixels);
    }

    sealed class FrameCapture : IDisposable
    {
        readonly Camera camera;
        readonly RenderTexture target = new(Width, Height, 24);
        public FrameCapture(Camera camera) => this.camera = camera;
        public void Tile(Sheet sheet, int row, int column, Vector3 aim, float yaw, float halfHeight)
        {
            var direction = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            camera.transform.SetPositionAndRotation(aim + direction * 4f, Quaternion.LookRotation(-direction));
            camera.orthographicSize = halfHeight;
            var prior = RenderTexture.active;
            camera.targetTexture = target;
            try
            {
                camera.Render();
                RenderTexture.active = target;
                sheet.Copy(row, column);
            }
            finally
            {
                RenderTexture.active = prior;
                camera.targetTexture = null;
            }
        }
        public void Dispose()
        {
            target.Release();
            Object.Destroy(target);
        }
    }
}

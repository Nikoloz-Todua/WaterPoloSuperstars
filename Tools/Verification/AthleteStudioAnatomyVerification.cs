using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

public static class AthleteStudioAnatomyVerification
{
    const string Evidence = "docs/Evidence/Milestone33A3B/";
    const int TileWidth = 352, TileHeight = 264;

    public static async Task<string> Compare()
    {
        if (!Application.isPlaying || Object.FindAnyObjectByType<HubView>() == null)
            throw new InvalidOperationException("Enter MainLobby through Boot for the isolated anatomy comparison.");
        var stage = new GameObject("Anatomy evidence stage");
        stage.transform.position = new Vector3(280, -130, 190);
        var camera = new GameObject("Anatomy evidence camera").AddComponent<Camera>();
        camera.transform.SetParent(stage.transform, false);
        camera.enabled = false;
        camera.orthographic = true;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.12f, .16f, .22f);
        camera.cullingMask = 1 << 30;
        var rt = new RenderTexture(TileWidth, TileHeight, 24);
        camera.targetTexture = rt;
        MakeLight(stage.transform, new Vector3(-1.6f, 2.7f, 2.7f), 7);
        MakeLight(stage.transform, new Vector3(2f, 1.2f, 2f), 4);
        MakeLight(stage.transform, new Vector3(.7f, 2f, -2f), 5);

        var catalog = AssetDatabase.LoadAssetAtPath<AthleteStudioCatalog>(AthleteStudioSetup.Folder + "/Athlete Studio Catalog.asset");
        var subjects = new[]
        {
            new Subject(AssetDatabase.LoadAssetAtPath<GameObject>(AnatomicalPilotSetup.PrefabPath), stage.transform),
            new Subject(catalog.athletes[0].prefab, stage.transform)
        };
        var rows = new List<string> { "subject,move,phase,left wrist deg,right wrist deg,right first index delta deg,left compressed,left region,right compressed,right region" };
        try
        {
            await Sheet("Anatomy-Approved-Bind-Comparison", new[] { -1 }, new[] { 0f, 90f, 180f });
            await Sheet("Anatomy-Standing-Comparison", new[] { 0 }, new[] { 0f, 180f });
            await Sheet("Anatomy-Freestyle-Comparison", new[] { 4 }, new[] { 65f, -65f });
            await Sheet("Anatomy-Sprint-Comparison", new[] { 5 }, new[] { 65f, -65f });
            await Sheet("Anatomy-Raised-Arms-Comparison", new[] { 12, 13 }, new[] { 0f, 180f });
            File.WriteAllLines(Evidence + "anatomy-runtime-poses.csv", rows);
            return $"Captured matched bind, stand, freestyle, sprint and raised arms on actual prefabs. {rows.Count-1} pose rows.";
        }
        finally
        {
            foreach (var subject in subjects) subject.Dispose();
            Object.Destroy(stage);
            rt.Release();
            Object.Destroy(rt);
        }

        async Task Sheet(string name, int[] moves, float[] angles)
        {
            int phases = moves[0] is 4 or 5 ? 6 : 1;
            int columns = phases * angles.Length;
            int count = subjects.Length * moves.Length;
            var image = new Texture2D(TileWidth * columns, TileHeight * count, TextureFormat.RGB24, false);
            try
            {
                for (int model = 0; model < subjects.Length; model++)
                {
                    var subject = subjects[model];
                    subject.Root.SetActive(true);
                    foreach (var (motion, moveIndex) in moves.Select((value, i) => (value, i)))
                    {
                        for (int phase = 0; phase < phases; phase++)
                        {
                            if (motion >= 0) subject.Sample(catalog.moves[motion], (phase + (phases == 1 ? .35f : 0f)) / phases);
                            await Awaitable.EndOfFrameAsync();
                            if (motion >= 0) rows.Add($"{model},{catalog.moves[motion].name},{phase},{subject.Measure()}");
                            for (int angle = 0; angle < angles.Length; angle++)
                            {
                                var view = Quaternion.Euler(0, angles[angle], 0) * Vector3.forward;
                                var aim = subject.Shoulders + Vector3.down * .025f;
                                camera.transform.SetPositionAndRotation(aim + view * 3.4f, Quaternion.LookRotation(-view));
                                camera.orthographicSize = .55f;
                                camera.Render();
                                var prior = RenderTexture.active;
                                RenderTexture.active = rt;
                                image.ReadPixels(new Rect(0, 0, TileWidth, TileHeight), (angle * phases + phase) * TileWidth,
                                    (count - 1 - model * moves.Length - moveIndex) * TileHeight, false);
                                RenderTexture.active = prior;
                            }
                            await Awaitable.NextFrameAsync();
                        }
                    }
                    subject.Root.SetActive(false);
                }
                File.WriteAllBytes(Evidence + name + ".png", image.EncodeToPNG());
            }
            finally { Object.Destroy(image); }
        }
    }

    static void MakeLight(Transform parent, Vector3 offset, float intensity)
    {
        var light = new GameObject("Evidence lamp").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = offset;
        light.type = LightType.Point;
        light.cullingMask = 1 << 30;
        light.intensity = intensity;
        light.range = 8f;
    }

    sealed class Subject : IDisposable
    {
        public readonly GameObject Root;
        readonly Animator animator;
        readonly AthleteHandPresentation hands;
        readonly AthleteSwimHands baselineWrist;
        readonly SkinnedMeshRenderer body;
        readonly Transform[] shoulders, elbows, wrists, knuckles;
        readonly Mesh baked = new();
        readonly PlayableGraph graph;
        readonly AnimationPlayableOutput output;
        readonly (int a, int b, int c, float area, int side)[] patches;
        readonly Quaternion indexBind;
        readonly Transform indexJoint;
        AnimationClipPlayable player;
        AnimationClip clip;
        public Vector3 Shoulders => (shoulders[0].position + shoulders[1].position) * .5f;

        public Subject(GameObject prefab, Transform parent)
        {
            Root = Object.Instantiate(prefab, parent);
            animator = Root.GetComponent<Animator>();
            hands = Root.GetComponent<AthleteHandPresentation>();
            baselineWrist = hands == null ? new AthleteSwimHands(animator) : null;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = null;
            Root.GetComponent<AthleteStudioKit>()?.WearCap(false);
            foreach (var transform in Root.GetComponentsInChildren<Transform>(true)) transform.gameObject.layer = 30;
            body = Root.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
            body.sharedMaterial = PilotAnimationRefinementSetup.Load().skin;
            shoulders = Pair(HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm);
            elbows = Pair(HumanBodyBones.LeftLowerArm, HumanBodyBones.RightLowerArm);
            wrists = Pair(HumanBodyBones.LeftHand, HumanBodyBones.RightHand);
            knuckles = new[] { wrists[0].Find("middle_01_l"), wrists[1].Find("middle_01_r") };
            indexJoint = wrists[1].Find("index_01_r");
            var bind = body.sharedMesh.bindposes;
            indexBind = (bind[Array.IndexOf(body.bones, wrists[1])] * bind[Array.IndexOf(body.bones, indexJoint)].inverse).rotation;
            var vertices = body.sharedMesh.vertices;
            var triangles = body.sharedMesh.triangles;
            var region = new List<(int, int, int, float, int)>();
            var centers = shoulders.Select(x => body.transform.InverseTransformPoint(x.position)).ToArray();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                var center = (vertices[a] + vertices[b] + vertices[c]) / 3f;
                for (int side = 0; side < 2; side++)
                    if ((center - centers[side]).sqrMagnitude < .15f * .15f)
                        region.Add((a, b, c, Area(vertices, a, b, c), side));
            }
            patches = region.ToArray();
            graph = PlayableGraph.Create("Matched native bind review");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            output = AnimationPlayableOutput.Create(graph, Root.name, animator);
            graph.Play();
            Root.SetActive(false);
        }

        Transform[] Pair(HumanBodyBones a, HumanBodyBones b) =>
            new[] { animator.GetBoneTransform(a), animator.GetBoneTransform(b) };

        public void Sample(AthleteStudioCatalog.Move motion, float phase)
        {
            if (hands != null) hands.Mode = motion.hands;
            if (clip != motion.clip)
            {
                if (player.IsValid()) graph.DestroyPlayable(player);
                clip = motion.clip;
                player = AnimationClipPlayable.Create(graph, clip);
                player.SetApplyFootIK(false);
                player.SetSpeed(0);
                output.SetSourcePlayable(player);
            }
            player.SetTime(clip.length * phase);
            graph.Evaluate(0);
            if (motion.hands == AthleteHandPresentation.Pose.Stroke) baselineWrist?.Apply(1);
        }

        public string Measure()
        {
            body.BakeMesh(baked);
            var points = baked.vertices;
            var compressed = new int[2];
            var count = new int[2];
            foreach (var (a, b, c, area, side) in patches)
            {
                count[side]++;
                if (Area(points, a, b, c) < area * .35f) compressed[side]++;
            }
            float Bend(int side) => Vector3.Angle(wrists[side].position - elbows[side].position, knuckles[side].position - wrists[side].position);
            return FormattableString.Invariant($"{Bend(0):F2},{Bend(1):F2},{Quaternion.Angle(indexJoint.localRotation, indexBind):F2},{compressed[0]},{count[0]},{compressed[1]},{count[1]}");
        }

        static float Area(Vector3[] points, int a, int b, int c) => Vector3.Cross(points[b] - points[a], points[c] - points[a]).magnitude;
        public void Dispose() { graph.Destroy(); Object.Destroy(baked); }
    }
}

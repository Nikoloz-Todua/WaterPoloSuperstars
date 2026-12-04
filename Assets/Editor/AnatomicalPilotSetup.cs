using System;
using System.Linq;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ToduStudios.WaterPolo.Editor
{
    public static class AnatomicalPilotSetup
    {
        public const string Folder = NextGenerationAthleteSetup.Folder + "/Anatomical Pilot";
        public const string ModelPath = Folder + "/AnatomicalAthlete.fbx";
        public const string PrefabPath = Folder + "/Anatomical Pilot.prefab";
        public const string ReviewPath = Folder + "/Anatomical Rig Review.unity";
        public const string Menu = NextGenerationAthleteSetup.Menu + "Anatomical Pilot/";

        [MenuItem(Menu + "Build Isolated Rig Candidate")]
        public static void Build()
        {
            BalancedAthleteRefinement.RequireSaved();
            var previous = AssetDatabase.LoadAssetAtPath<GameObject>(PilotAnimationRefinementSetup.Folder + "/Integrated Pilot.prefab");
            var reference = previous.GetComponentInChildren<Animator>(true).avatar;
            var importer = AssetImporter.GetAtPath(ModelPath) as ModelImporter
                ?? throw new InvalidOperationException("Export the anatomical candidate from Blender first.");
            var description = reference.humanDescription;
            description.skeleton = Array.Empty<SkeletonBone>();
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = description;
            importer.importAnimation = false;
            importer.preserveHierarchy = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
            var actor = UnityEngine.Object.Instantiate(model);
            try
            {
                var animator = actor.GetComponent<Animator>();
                if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
                    throw new InvalidOperationException("The body-specific model failed Humanoid Avatar validation.");
                foreach (var pair in description.human)
                {
                    int index = Array.IndexOf(HumanTrait.BoneName, pair.humanName);
                    if (index < 0 || animator.GetBoneTransform((HumanBodyBones)index)?.name != pair.boneName)
                        throw new InvalidOperationException($"The source mapping for {pair.humanName} did not transfer.");
                }
                actor.name = "Anatomical Pilot";
                var body = actor.GetComponentsInChildren<SkinnedMeshRenderer>().Single();
                body.sharedMaterial = PilotAnimationRefinementSetup.Load().skin;
                if (body.sharedMesh.blendShapeCount > 0)
                    actor.AddComponent<AthletePoseCorrectives>().SetBody(body);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                if (PrefabUtility.SaveAsPrefabAsset(actor, PrefabPath) == null)
                    throw new InvalidOperationException("The anatomical review prefab could not be saved.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(actor);
            }
        }

        [MenuItem(Menu + "Open Rig Review")]
        public static void OpenReview()
        {
            BalancedAthleteRefinement.RequireSaved();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ReviewPath) != null)
            {
                var existing = EditorSceneManager.OpenScene(ReviewPath);
                if (AddStandIn(existing)) EditorSceneManager.SaveScene(existing);
                return;
            }
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camera = new GameObject("Rig review camera", typeof(Camera)).GetComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.14f, .17f, .22f);
            camera.transform.SetPositionAndRotation(new Vector3(0, 1f, 4f), Quaternion.Euler(0, 180, 0));
            camera.orthographicSize = 1.13f;
            MakeLight("Broad key", 1.18f, new Vector3(35, 149, 0));
            MakeLight("Soft fill", .62f, new Vector3(17, -155, 0));
            MakeLight("Rear", .45f, new Vector3(31, 0, 0));
            AddStandIn(scene);
            if (!EditorSceneManager.SaveScene(scene, ReviewPath))
                throw new InvalidOperationException("The review scene could not be saved.");
        }

        static void MakeLight(string name, float power, Vector3 direction)
        {
            var light = new GameObject(name, typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = power;
            light.transform.rotation = Quaternion.Euler(direction);
        }

        static bool AddStandIn(UnityEngine.SceneManagement.Scene scene)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null || scene.GetRootGameObjects().Any(root =>
                    PrefabUtility.GetCorrespondingObjectFromSource(root) == prefab))
                return false;
            PrefabUtility.InstantiatePrefab(prefab, scene);
            return true;
        }
    }
}

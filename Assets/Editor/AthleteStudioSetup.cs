using System;
using System.Linq;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using HandPose = ToduStudios.WaterPolo.WaterVisuals.AthleteHandPresentation.Pose;
using Motion = ToduStudios.WaterPolo.Hub.AthleteStudioCatalog.Motion;

namespace ToduStudios.WaterPolo.Editor
{
    public static class AthleteStudioSetup
    {
        public const string Folder = NextGenerationAthleteSetup.Folder + "/Studio Pilot";
        public const string PrefabPath = Folder + "/Studio Athlete.prefab";
        const string ModelPath = Folder + "/StudioAthlete.fbx";

        [MenuItem("Tools/Water Polo/Main Lobby/Set Up Athlete Studio")]
        public static void Build()
        {
            BalancedAthleteRefinement.RequireSaved();
            var catalog = BuildCatalog(BuildAthlete());
            var scenes = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                var lobby = EditorSceneManager.OpenScene(Milestone12HubSetup.LobbyPath);
                var hub = lobby.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<HubView>(true)).Single();
                using var data = new SerializedObject(hub);
                var field = data.FindProperty("athleteStudio");
                if (field.objectReferenceValue == catalog) return;
                field.objectReferenceValue = catalog;
                data.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(hub);
                EditorSceneManager.MarkSceneDirty(lobby);
                if (!EditorSceneManager.SaveScene(lobby))
                    throw new InvalidOperationException("Could not save Athlete Studio wiring.");
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(scenes);
                Milestone12HubSetup.SetBootEntry();
            }
        }

        static GameObject BuildAthlete()
        {
            var baseline = AssetDatabase.LoadAssetAtPath<GameObject>(AnatomicalPilotSetup.PrefabPath);
            var priorAvatar = baseline.GetComponent<Animator>().avatar;
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            var description = priorAvatar.humanDescription;
            description.skeleton = Array.Empty<SkeletonBone>();
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.humanDescription = description;
            importer.importAnimation = false;
            importer.preserveHierarchy = true;
            importer.importBlendShapes = true;
            importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.SaveAndReimport();
            var garment = (TextureImporter)AssetImporter.GetAtPath(Folder + "/Garment Mask.png");
            garment.sRGBTexture = false;
            garment.textureCompression = TextureImporterCompression.CompressedHQ;
            garment.maxTextureSize = 2048;
            var windows = garment.GetPlatformTextureSettings("Standalone");
            windows.overridden = true;
            windows.format = TextureImporterFormat.BC5;
            windows.maxTextureSize = 2048;
            garment.SetPlatformTextureSettings(windows);
            var mobile = garment.GetPlatformTextureSettings("Android");
            mobile.overridden = true;
            mobile.format = TextureImporterFormat.ASTC_6x6;
            mobile.maxTextureSize = 1024;
            garment.SetPlatformTextureSettings(mobile);
            garment.wrapMode = TextureWrapMode.Clamp;
            garment.SaveAndReimport();
            var historical = PilotAnimationRefinementSetup.Load();
            var shader = Shader.Find("Water Polo/Athlete Integrated Garment");
            if (shader == null) throw new InvalidOperationException("The integrated garment shader must import first.");
            var skin = Asset("Studio Skin.mat", () => new Material(shader));
            foreach (string property in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap" })
                skin.SetTexture(property, historical.skin.GetTexture(property));
            skin.SetTexture("_GarmentMask", AssetDatabase.LoadAssetAtPath<Texture2D>(garment.assetPath));
            EditorUtility.SetDirty(skin);
            AssetDatabase.SaveAssetIfDirty(skin);
            var capMat = Asset("Studio Cap Fabric.mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
            capMat.SetFloat("_Smoothness", .24f);
            var trimMat = Asset("Studio Cap Trim.mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit")));
            trimMat.SetFloat("_Smoothness", .32f);
            EditorUtility.SetDirty(capMat);
            EditorUtility.SetDirty(trimMat);
            AssetDatabase.SaveAssetIfDirty(capMat);
            AssetDatabase.SaveAssetIfDirty(trimMat);
            var actor = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            try
            {
                actor.name = "WPS Athlete 002 Studio";
                var animator = actor.GetComponent<Animator>();
                if (animator == null || animator.avatar == null || !animator.avatar.isHuman || !animator.avatar.isValid)
                    throw new InvalidOperationException("Studio Avatar failed Humanoid validation.");
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var parts = actor.GetComponentsInChildren<SkinnedMeshRenderer>();
                var body = parts.Single(r => r.name == "AthleteBody");
                var cap = parts.Single(r => r.name == "WaterPoloCap");
                var number = parts.Single(r => r.name == "CapNumber");
                body.sharedMaterial = skin;
                cap.sharedMaterials = new[] { capMat, trimMat };
                number.sharedMaterial = historical.blue.Number(false);
                actor.AddComponent<AthleteStudioKit>().Configure(body, cap, number);
                actor.AddComponent<AthleteHandPresentation>().Configure(body);
                actor.AddComponent<AthletePoseCorrectives>().SetBody(body);
                return PrefabUtility.SaveAsPrefabAsset(actor, PrefabPath)
                    ?? throw new InvalidOperationException("Could not save the Studio candidate.");
            }
            finally { Object.DestroyImmediate(actor); }
        }

        static AthleteStudioCatalog BuildCatalog(GameObject pilot)
        {
            var catalog = Asset("Athlete Studio Catalog.asset", ScriptableObject.CreateInstance<AthleteStudioCatalog>);
            var clips = NextGenerationAthleteSetup.LoadReviewMotions();
            AthleteStudioCatalog.Move Move(string name, int clip, bool loop = false, HandPose hands = HandPose.Relaxed,
                Motion motion = Motion.Clip) => new() { name = name, clip = clips[clip], hands = hands, motion = motion, loop = loop };
            catalog.athletes = new[] { new AthleteStudioCatalog.Athlete { name = "WPS ATHLETE 002", prefab = pilot, height = 1.9f } };
            catalog.moves = new[]
            {
                Move("Standing", 0, true), Move("Walking", 1, true), Move("Sitting", 3, true), Move("Eggbeater", 12, true, HandPose.Open),
                Move("Swimming", 14, true, HandPose.Stroke), Move("Sprint", 15, true, HandPose.Stroke),
                Move("Shoot", 12, false, HandPose.Cupped, Motion.Shoot), Move("Pass", 12, false, HandPose.Cupped, Motion.Pass),
                Move("Receive", 12, false, HandPose.Open, Motion.Receive), Move("Possession", 13, true, HandPose.Cupped, Motion.Hold),
                Move("Fake", 12, false, HandPose.Cupped, Motion.Fake), Move("Steal", 12, false, HandPose.Open, Motion.Steal),
                Move("Block", 18, false, HandPose.Open), Move("Goalkeeper", 19, false, HandPose.Open),
                Move("Jump", 11, false, HandPose.Open), Move("Celebrate", 5, false, HandPose.Open)
            };
            catalog.ballMesh = AssetDatabase.LoadAllAssetsAtPath("Assets/Equipment/CompetitionBall/CompetitionBall.fbx").OfType<Mesh>().First();
            catalog.ballMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Equipment/CompetitionBall/Competition Ball Rubber.mat");
            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssetIfDirty(catalog);
            return catalog;
        }

        static T Asset<T>(string name, Func<T> create) where T : Object
        {
            string path = Folder + "/" + name;
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}

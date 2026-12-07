using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using HandPose = ToduStudios.WaterPolo.WaterVisuals.AthleteHandPresentation.Pose;
using LegMotion = ToduStudios.WaterPolo.WaterVisuals.AthleteLegPresentation.Motion;
using Motion = ToduStudios.WaterPolo.Hub.AthleteStudioCatalog.Motion;

namespace ToduStudios.WaterPolo.Editor
{
    public static class AthleteStudioSetup
    {
        public const string Folder = NextGenerationAthleteSetup.Folder + "/Studio Pilot";
        public const string PrefabPath = Folder + "/WPS Athlete 002.prefab";
        const string ModelPath = Folder + "/StudioAthleteArticulation.fbx";

        [MenuItem("Tools/Water Polo/Development/Rebuild Athlete 002 and Studio Binding")]
        public static void Build()
        {
            BalancedAthleteRefinement.RequireSaved();
            var source = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(AuthenticAthleteMotionSetup.Controller);
            var crawl = ImportStudioStroke("StudioHeadUpFreestyle", "WaterPoloFreestyle");
            var sprint = ImportStudioStroke("StudioSprintFreestyle", "WaterPoloSprint");
            var strokes = BuildStrokeController(source, crawl, sprint);
            var catalog = BuildCatalog(BuildAthlete(source, strokes, crawl), crawl, sprint);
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

        static AnimationClip ImportStudioStroke(string name, string original)
        {
            string path = Folder + "/" + name + ".fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            var template = (ModelImporter)AssetImporter.GetAtPath(AuthenticAthleteMotionSetup.Root + "/" + original + ".fbx");
            var settings = template.clipAnimations.Single();
            settings.name = name;
            settings.takeName = importer.defaultClipAnimations.Single().takeName;
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = template.sourceAvatar;
            importer.importAnimation = true;
            importer.preserveHierarchy = true;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.animationCompression = ModelImporterAnimationCompression.Optimal;
            importer.animationRotationError = .15f;
            importer.clipAnimations = new[] { settings };
            importer.SaveAndReimport();
            var clip = AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>()
                .Single(take => take.name == name);
            if (!clip.humanMotion || !clip.isLooping)
                throw new InvalidOperationException("Studio stroke must import as a looping Humanoid take: " + name);
            return clip;
        }

        static AnimatorOverrideController BuildStrokeController(AnimatorOverrideController source, AnimationClip crawl, AnimationClip sprint)
        {
            var controller = Asset("Studio Swim.overrideController", () => new AnimatorOverrideController(source.runtimeAnimatorController));
            controller.runtimeAnimatorController = source.runtimeAnimatorController;
            var clips = new List<KeyValuePair<AnimationClip, AnimationClip>>(source.overridesCount);
            source.GetOverrides(clips);
            int changed = 0;
            for (int i = 0; i < clips.Count; i++)
            {
                var item = clips[i];
                var replacement = item.Value?.name switch
                {
                    "WaterPoloFreestyle" => crawl,
                    "WaterPoloSprint" => sprint,
                    _ => null
                };
                if (replacement == null) continue;
                clips[i] = new KeyValuePair<AnimationClip, AnimationClip>(item.Key, replacement);
                changed++;
            }
            if (changed != 2) throw new InvalidOperationException("The production controller lost a swimming take.");
            controller.ApplyOverrides(clips);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssetIfDirty(controller);
            return controller;
        }

        static GameObject BuildAthlete(RuntimeAnimatorController source, RuntimeAnimatorController strokes, AnimationClip crawl)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            var description = importer.humanDescription;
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
            var shader = Shader.Find("Water Polo/Athlete Integrated Garment");
            if (shader == null) throw new InvalidOperationException("The integrated garment shader must import first.");
            var skin = AssetDatabase.LoadAssetAtPath<Material>(Folder + "/Studio Skin.mat");
            if (skin == null || skin.shader != shader)
                throw new InvalidOperationException("The production skin material and its fitted source maps must be present.");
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
                actor.name = "WPS Athlete 002";
                var animator = actor.GetComponent<Animator>();
                if (animator == null || animator.avatar == null || !animator.avatar.isHuman || !animator.avatar.isValid)
                    throw new InvalidOperationException("Studio Avatar failed Humanoid validation.");
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.runtimeAnimatorController = source;
                var parts = actor.GetComponentsInChildren<SkinnedMeshRenderer>();
                var body = parts.Single(r => r.name == "AthleteBody");
                var cap = parts.Single(r => r.name == "WaterPoloCap");
                var number = parts.Single(r => r.name == "CapNumber");
                body.sharedMaterial = skin;
                for (int i = 0; i < body.sharedMesh.blendShapeCount; i++)
                {
                    string shape = body.sharedMesh.GetBlendShapeName(i);
                    if (shape.StartsWith("Articulation_", StringComparison.Ordinal))
                        body.SetBlendShapeWeight(i, 0f);
                }
                cap.sharedMaterials = new[] { capMat, trimMat };
                number.sharedMaterial = NumberMaterial("Chalk Number");
                actor.AddComponent<AthleteStudioKit>().Configure(body, cap, number, NumberMaterial("Ink Number"), reversePrinting: true);
                var hands = actor.AddComponent<AthleteHandPresentation>();
                hands.Configure(body);
                hands.ConfigureBallGrip(File.ReadAllText("Tools/Art/Athlete002BallGrip.json"));
                actor.AddComponent<AthleteLegPresentation>().Configure(body);
                var stroke = actor.AddComponent<AthleteStrokePresentation>();
                stroke.Configure(source, strokes, refineWrist: true);
                stroke.SetPrematchCrawl(crawl);
                var anatomy = actor.AddComponent<AthletePoseCorrectives>();
                anatomy.SetBody(body);
                anatomy.SetDynamicFit(File.ReadAllText("Tools/Art/Athlete002Articulation.json"));
                return PrefabUtility.SaveAsPrefabAsset(actor, PrefabPath)
                    ?? throw new InvalidOperationException("Could not save the Studio candidate.");
            }
            finally { Object.DestroyImmediate(actor); }
        }

        static Material NumberMaterial(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>("Assets/ProductionAthletes/Materials/" + name + ".mat");

        static AthleteStudioCatalog BuildCatalog(GameObject pilot, AnimationClip crawl, AnimationClip sprint)
        {
            var catalog = Asset("Athlete Studio Catalog.asset", ScriptableObject.CreateInstance<AthleteStudioCatalog>);
            var clips = NextGenerationAthleteSetup.LoadReviewMotions();
            AthleteStudioCatalog.Move Move(string name, int clip, bool loop = false, HandPose hands = HandPose.Relaxed,
                Motion motion = Motion.Clip, LegMotion legs = LegMotion.Authored) =>
                new() { name = name, clip = clips[clip], hands = hands, legs = legs, motion = motion, loop = loop };
            catalog.athletes = new[] { new AthleteStudioCatalog.Athlete { name = "WPS ATHLETE 002", prefab = pilot, height = 1.9f } };
            catalog.moves = new[]
            {
                Move("Standing", 0, true), Move("Walking", 1, true), Move("Sitting", 3, true),
                Move("Eggbeater", 12, true, HandPose.Open, legs: LegMotion.Tread),
                Move("Swimming", 14, true, HandPose.Stroke, legs: LegMotion.Crawl),
                Move("Sprint", 15, true, HandPose.Stroke, legs: LegMotion.Sprint),
                Move("Shoot", 12, false, HandPose.Cupped, Motion.Shoot, LegMotion.Tread),
                Move("Pass", 12, false, HandPose.Cupped, Motion.Pass, LegMotion.Tread),
                Move("Receive", 12, false, HandPose.Open, Motion.Receive, LegMotion.Tread),
                Move("Possession", 13, true, HandPose.Cupped, Motion.Hold, LegMotion.Tread),
                Move("Fake", 12, false, HandPose.Cupped, Motion.Fake, LegMotion.Tread),
                Move("Steal", 12, false, HandPose.Open, Motion.Steal, LegMotion.Tread),
                Move("Block", 18, false, HandPose.Open, Motion.Block, LegMotion.Block),
                Move("Goalkeeper", 19, false, HandPose.Open, Motion.Keeper, LegMotion.Save),
                Move("Jump", 11, false, HandPose.Open, legs: LegMotion.Jump), Move("Celebrate", 5, false, HandPose.Open)
            };
            catalog.moves[4].clip = crawl;
            catalog.moves[5].clip = sprint;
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

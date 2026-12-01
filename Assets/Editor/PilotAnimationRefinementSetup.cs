using System;
using System.IO;
using System.Linq;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    [InitializeOnLoad]
    public static class PilotAnimationRefinementSetup
    {
        public const string Menu = NextGenerationAthleteSetup.Menu + "Pilot Animation Refinement/";
        public const string Folder = NextGenerationAthleteSetup.Folder + "/Integrated Pilot";
        public const string ScenePath = Folder + "/Pilot Motion Review.unity";
        const string Entry = "WaterPolo.M33A2.Viewer";
        static readonly string[] KitNames = { "Navy", "Red", "White", "Black", "Stripes", "Two Tone", "Wave" };

        static PilotAnimationRefinementSetup()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (SessionState.GetInt(Entry, -1) < 0) return;
                if (state == PlayModeStateChange.EnteredPlayMode)
                {
                    var review = Object.FindAnyObjectByType<AthleteRefinementReview>();
                    int scenario = SessionState.GetInt(Entry, 0);
                    EditorApplication.delayCall += () =>
                    {
                        if (review == null) return;
                        if (scenario == 0) return;
                        review.SetSubject(2);
                        review.SetReference(false);
                        review.View = scenario == 1 ? 3 : scenario == 2 ? 4 : scenario == 3 ? 5 : 1;
                        review.SetMotion(scenario >= 4 ? scenario - 3 : 0);
                    };
                    EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
                }
                if (state != PlayModeStateChange.EnteredEditMode) return;
                SessionState.EraseInt(Entry);
                Milestone12HubSetup.SetBootEntry();
            };
        }

        public static AthleteAppearance Load() => AssetDatabase.LoadAssetAtPath<AthleteAppearance>(Folder + "/Integrated Appearance.asset");

        [MenuItem(Menu + "Build Integrated Pilot Assets")]
        public static void Build()
        {
            BalancedAthleteRefinement.RequireSaved();
            ImportModel("IntegratedAthlete", true);
            ImportModel("IntegratedReference", false);
            var gloss = Texture("Fabric Smoothness", false);
            var historical = NextGenerationAthleteSetup.LoadPilot();
            var previous = BalancedAthleteRefinement.Load();
            if (historical == null || previous == null) throw new IOException("The 33A and 33A.1 appearance assets must be available.");
            var rawMap = historical.skin.GetTexture("_BaseMap");
            Material BodyMaterial(string label, Texture albedo)
            {
                var mat = Asset(label + ".mat", () => new Material(historical.skin));
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTexture("_MetallicGlossMap", gloss);
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 1f);
                mat.SetFloat("_BumpScale", .30f);
                EditorUtility.SetDirty(mat);
                AssetDatabase.SaveAssetIfDirty(mat);
                return mat;
            }
            var raw = BodyMaterial("Source Gray", rawMap);
            var kits = KitNames.Select(name => BodyMaterial(name, Texture(name, true))).ToArray();
            var appearance = Asset("Integrated Appearance.asset", ScriptableObject.CreateInstance<AthleteAppearance>);
            appearance.sourceIdentity = historical.sourceIdentity;
            appearance.heightMeters = historical.heightMeters;
            appearance.equippedModel = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/IntegratedAthlete.fbx");
            appearance.integratedSwimwear = true;
            appearance.skin = raw;
            appearance.blue = Kit("Blue Integrated Kit.asset", historical.blue, kits[0]);
            appearance.white = Kit("White Integrated Kit.asset", historical.white, kits[2]);
            EditorUtility.SetDirty(appearance);
            AssetDatabase.SaveAssetIfDirty(appearance);
            AssetDatabase.SaveAssetIfDirty(appearance.blue);
            AssetDatabase.SaveAssetIfDirty(appearance.white);

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null) return;
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try { BuildReview(appearance, previous, raw, kits); }
            finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        static void BuildReview(AthleteAppearance appearance, AthleteAppearance previous, Material raw, Material[] kits)
        {
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(NextGenerationAthleteSetup.PilotPrefab);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var reference = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/IntegratedReference.fbx");
            var oldReference = AssetDatabase.LoadAssetAtPath<GameObject>(BalancedAthleteRefinement.Folder + "/AnatomyReference.fbx");
            var refs = new[] {new GameObject("Original Meshy source"), new GameObject("33A.1 fitted A-pose"),
                new GameObject("33A.2 fitted A-pose")};
            BalancedAthleteRefinement.CopyReference(reference, "MeshyReference", refs[0].transform, raw);
            BalancedAthleteRefinement.CopyReference(oldReference, "ReferenceBodyStandard", refs[1].transform, previous.skin);
            BalancedAthleteRefinement.CopyReference(oldReference, "ReferenceBriefsStandard", refs[1].transform, previous.blue.Briefs);
            BalancedAthleteRefinement.CopyReference(reference, "CalibratedReference", refs[2].transform, kits[0]);
            var actors = new RiggedSwimmerVisual[2];
            var appearances = new[] { previous, appearance };
            for (int i = 0; i < actors.Length; i++)
            {
                var root = (GameObject)PrefabUtility.InstantiatePrefab(template, scene);
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
                root.name = i == 0 ? "33A.1 Pilot" : "33A.2 Integrated Pilot";
                actors[i] = root.GetComponentInChildren<RiggedSwimmerVisual>(true);
                if (actors[i] == null || actors[i].GetComponent<AthleteEquipment>() == null)
                    throw new InvalidOperationException($"{root.name} has an unresolved rig or equipment script.");
                if (appearances[i].equippedModel == null)
                    throw new InvalidOperationException($"{appearances[i].name} has an unresolved FBX.");
                NextGenerationAthleteSetup.Apply(actors[i], appearances[i], true);
                if (i == 1 && PrefabUtility.SaveAsPrefabAsset(root, Folder + "/Integrated Pilot.prefab") == null)
                    throw new IOException("The isolated integrated prefab could not be saved.");
                actors[i].enabled = false;
                root.SetActive(false);
            }
            for (int i = 0; i < refs.Length; i++)
                refs[i].transform.position = new Vector3((1 - i) * 2.35f, 0f, 0f);
            var camera = new GameObject("Pilot Motion Review Camera", typeof(Camera), typeof(AudioListener), typeof(AthleteRefinementReview));
            var lens = camera.GetComponent<Camera>();
            lens.orthographic = true;
            lens.orthographicSize = 1.85f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(.15f, .18f, .225f);
            camera.transform.SetPositionAndRotation(new Vector3(0f, 1f, 6f), Quaternion.AngleAxis(180f, Vector3.up));
            var viewer = camera.GetComponent<AthleteRefinementReview>();
            viewer.references = refs;
            viewer.actors = actors;
            viewer.subjectNames = new[] { "Meshy source", "33A.1 pilot", "33A.2 pilot" };
            var motions = NextGenerationAthleteSetup.LoadReviewMotions();
            viewer.motions = new[] { motions[0], motions[14], motions[15], motions[12], motions[17], motions[19], motions[10], motions[18], motions[16] };
            viewer.freeSwimMotions = new[] { 1, 2 };
            viewer.integratedKits = kits;
            BalancedAthleteRefinement.Light("Broad Key", 1.13f, new Vector3(35, 149, 0), new Color(1f,.96f,.92f));
            BalancedAthleteRefinement.Light("Soft Fill", .55f, new Vector3(17,-155,0), new Color(.86f,.93f,1f));
            BalancedAthleteRefinement.Light("Rear", .46f, new Vector3(31, 0, 0), new Color(.91f,.94f,1f));
            RenderSettings.ambientLight = new Color(.41f,.44f,.48f);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save the pilot review.");
        }

        [MenuItem(Menu + "Original vs Corrected Athlete")]
        public static void Comparison() => Play(0);
        [MenuItem(Menu + "Single Athlete - Shoulder Deformation")]
        static void Shoulders() => Play(1);
        [MenuItem(Menu + "Original Swimwear Customization")]
        static void Swimwear() => Play(2);
        [MenuItem(Menu + "Cap Fitting and Hair")]
        static void Cap() => Play(3);
        [MenuItem(Menu + "Continuous Freestyle")]
        static void Freestyle() => Play(4);
        [MenuItem(Menu + "Sprint Swimming")]
        static void Sprint() => Play(5);

        static void Play(int scenario)
        {
            BalancedAthleteRefinement.RequireSaved();
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null) Build();
            EditorSceneManager.OpenScene(ScenePath);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            SessionState.SetInt(Entry, scenario);
            EditorApplication.EnterPlaymode();
        }

        static T Asset<T>(string name, Func<T> create) where T : Object
        {
            var path = Folder + "/" + name;
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static AthleteKitStyle Kit(string name, AthleteKitStyle original, Material body)
        {
            var kit = Asset(name, () => Object.Instantiate(original));
            using var data = new SerializedObject(kit);
            data.FindProperty("briefs").objectReferenceValue = body;
            data.ApplyModifiedPropertiesWithoutUndo();
            return kit;
        }

        static void ImportModel(string name, bool rig)
        {
            var model = (ModelImporter)AssetImporter.GetAtPath(Folder + "/" + name + ".fbx");
            if (model == null) throw new FileNotFoundException("Run Tools/Art/BuildIntegratedPilot.py first.", name);
            var type = rig ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (model.animationType == type && !model.importAnimation && model.preserveHierarchy &&
                model.importBlendShapes == rig && model.materialImportMode == ModelImporterMaterialImportMode.None) return;
            model.animationType = type;
            model.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            model.importAnimation = false;
            model.preserveHierarchy = true;
            model.importBlendShapes = rig;
            if (rig) model.importBlendShapeNormals = ModelImporterNormals.Calculate;
            model.materialImportMode = ModelImporterMaterialImportMode.None;
            model.SaveAndReimport();
        }

        static Texture2D Texture(string name, bool srgb)
        {
            string path = Folder + "/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var android = importer.GetPlatformTextureSettings("Android");
            var format = srgb ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8;
            if (importer.sRGBTexture != srgb || importer.maxTextureSize != 2048 || !android.overridden || android.format != format)
            {
                importer.sRGBTexture = srgb;
                importer.maxTextureSize = 2048;
                importer.alphaSource = srgb ? TextureImporterAlphaSource.None : TextureImporterAlphaSource.FromInput;
                android.overridden = true;
                android.maxTextureSize = 1024;
                android.format = format;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}

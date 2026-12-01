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
    public static class BalancedAthleteRefinement
    {
        public const string Menu = NextGenerationAthleteSetup.Menu + "Pilot Refinement/";
        public const string Folder = NextGenerationAthleteSetup.Folder + "/Refinement";
        public const string ScenePath = Folder + "/Anatomy and Briefs.unity";
        const string RefinedPrefab = Folder + "/Refined Pilot.prefab";
        const string Appearance = "Refined Appearance.asset";
        const string RestoreBoot = "WaterPolo.M33A1.RestoreBoot";
        static readonly string[] Fits = { "Compact", "Standard", "Higher" };

        static BalancedAthleteRefinement()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(RestoreBoot, false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode)
                    EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                SessionState.EraseBool(RestoreBoot);
                Milestone12HubSetup.SetBootEntry();
            };
        }

        public static AthleteAppearance Load() => AssetDatabase.LoadAssetAtPath<AthleteAppearance>(Folder + "/" + Appearance);

        [MenuItem(Menu + "Build Refinement Assets")]
        public static void Build()
        {
            RequireSaved();
            var previous = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                ImportModel("RefinedAthlete", true);
                ImportModel("AnatomyReference", false);
                var albedo = ImportTexture("RepairedAlbedo", TextureImporterType.Default, true, TextureImporterFormat.ASTC_6x6);
                var normal = ImportTexture("RepairedNormal", TextureImporterType.NormalMap, false, TextureImporterFormat.ASTC_6x6);
                var gloss = ImportTexture("SkinSmoothness", TextureImporterType.Default, false, TextureImporterFormat.ASTC_8x8);
                var skin = Asset("Refined Skin.mat", () =>
                {
                    var mat = Lit(Color.white, .67f);
                    mat.SetTexture("_BaseMap", albedo);
                    mat.SetTexture("_BumpMap", normal);
                    mat.SetFloat("_BumpScale", .30f);
                    mat.SetTexture("_MetallicGlossMap", gloss);
                    mat.EnableKeyword("_NORMALMAP");
                    mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                    return mat;
                });
                var navy = Asset("Matte Navy Briefs.mat", () => Lit(new Color(.085f, .162f, .253f), .19f));
                var white = Asset("Matte White Briefs.mat", () => Lit(new Color(.73f, .77f, .82f), .19f));
                var appearance = Asset(Appearance, ScriptableObject.CreateInstance<AthleteAppearance>);
                var old = NextGenerationAthleteSetup.LoadPilot();
                appearance.sourceIdentity = old.sourceIdentity;
                appearance.heightMeters = old.heightMeters;
                appearance.equippedModel = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/RefinedAthlete.fbx");
                appearance.skin = skin;
                appearance.blue = Kit("Navy Refinement Kit.asset", old.blue, navy);
                appearance.white = Kit("White Refinement Kit.asset", old.white, white);
                EditorUtility.SetDirty(appearance);
                AssetDatabase.SaveAssetIfDirty(appearance);
                BuildReview();
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(previous); }
        }

        [MenuItem(Menu + "Compare Anatomy and Briefs")]
        public static void PlayReview()
        {
            RequireSaved();
            var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath);
            if (scene == null) throw new InvalidOperationException("Build Refinement Assets first.");
            EditorSceneManager.OpenScene(ScenePath);
            EditorSceneManager.playModeStartScene = scene;
            SessionState.SetBool(RestoreBoot, true);
            EditorApplication.EnterPlaymode();
        }

        static void BuildReview()
        {
            bool existing = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
            var scene = existing ? EditorSceneManager.OpenScene(ScenePath) :
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var original = AssetDatabase.LoadAssetAtPath<GameObject>(NextGenerationAthleteSetup.PilotPrefab);
            var appearance = Load();
            // Validate and rebuild the isolated standard fit even when a reviewed layout already exists.
            var scratch = (GameObject)PrefabUtility.InstantiatePrefab(original, scene);
            PrefabUtility.UnpackPrefabInstance(scratch, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            scratch.name = "Refined Pilot";
            NextGenerationAthleteSetup.Apply(scratch.GetComponentInChildren<RiggedSwimmerVisual>(), appearance, true);
            if (PrefabUtility.SaveAsPrefabAsset(scratch, RefinedPrefab) == null)
                throw new IOException("Could not save the refined pilot.");
            Object.DestroyImmediate(scratch);
            if (existing)
            {
                var current = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<AthleteRefinementReview>(true)).Single();
                for (int i = 0; i < Fits.Length; i++)
                    ApplyFit(current.actors[i + 1], appearance, Fits[i]);
                if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not refresh the refinement comparison.");
                return;
            }

            var reference = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "/AnatomyReference.fbx");
            var oldAppearance = NextGenerationAthleteSetup.LoadPilot();
            var rawSkin = Asset("Reference Skin.mat", () =>
            {
                var mat = new Material(appearance.skin);
                mat.SetTexture("_BaseMap", oldAppearance.skin.GetTexture("_BaseMap"));
                mat.SetTexture("_BumpMap", oldAppearance.skin.GetTexture("_BumpMap"));
                mat.SetTexture("_MetallicGlossMap", oldAppearance.skin.GetTexture("_MetallicGlossMap"));
                return mat;
            });
            var referenceBodies = new GameObject[5];
            referenceBodies[0] = new GameObject("Meshy source reference");
            CopyReference(reference, "MeshyReference", referenceBodies[0].transform, rawSkin);
            referenceBodies[1] = new GameObject("33A A-pose");
            CopyReference(reference, "PreviousBody", referenceBodies[1].transform, rawSkin);
            CopyReference(reference, "PreviousBriefs", referenceBodies[1].transform, oldAppearance.white.Briefs);
            var animated = new RiggedSwimmerVisual[4];
            var previous = (GameObject)PrefabUtility.InstantiatePrefab(original, scene);
            previous.name = "33A";
            animated[0] = previous.GetComponentInChildren<RiggedSwimmerVisual>();
            animated[0].enabled = false;
            for (int i = 0; i < Fits.Length; i++)
            {
                string fit = Fits[i];
                referenceBodies[i + 2] = new GameObject(fit + " A-pose");
                CopyReference(reference, "ReferenceBody" + fit, referenceBodies[i + 2].transform, appearance.skin);
                CopyReference(reference, "ReferenceBriefs" + fit, referenceBodies[i + 2].transform, appearance.blue.Briefs);
                var actor = (GameObject)PrefabUtility.InstantiatePrefab(original, scene);
                actor.name = fit + " 33A.1";
                var visual = actor.GetComponentInChildren<RiggedSwimmerVisual>();
                ApplyFit(visual, appearance, fit);
                visual.enabled = false;
                animated[i + 1] = visual;
                actor.SetActive(false);
            }
            previous.SetActive(false);
            // Frame the reference in Edit Mode as well as the first runtime frame.
            for (int i = 0; i < referenceBodies.Length; i++)
                referenceBodies[i].transform.position = new Vector3((i - 2f) * 1.32f, 0f, 0f);
            var camera = new GameObject("Matched Athlete Camera", typeof(Camera), typeof(AudioListener), typeof(AthleteRefinementReview));
            var lens = camera.GetComponent<Camera>();
            lens.orthographic = true;
            lens.orthographicSize = 2.14f;
            lens.nearClipPlane = .025f;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(.15f,.18f,.225f);
            camera.transform.SetPositionAndRotation(new Vector3(0f,.98f,7f), Quaternion.AngleAxis(180, Vector3.up));
            var review = camera.GetComponent<AthleteRefinementReview>();
            review.references = referenceBodies;
            review.actors = animated;
            var motions = NextGenerationAthleteSetup.LoadReviewMotions();
            review.motions = new[] { motions[0], motions[14], motions[12], motions[17], motions[19], motions[2], motions[3], motions[10] };
            Light("Broad Key", 1.13f, new Vector3(35, 149, 0), new Color(1f,.96f,.92f));
            Light("Soft Fill", .55f, new Vector3(17,-155,0), new Color(.86f,.93f,1f));
            Light("Rear", .46f, new Vector3(31, 0, 0), new Color(.91f,.94f,1f));
            RenderSettings.ambientLight = new Color(.41f,.44f,.48f);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException("Could not save the refinement comparison.");
        }

        static void ApplyFit(RiggedSwimmerVisual visual, AthleteAppearance appearance, string fit)
        {
            var root = visual.transform.root.gameObject;
            if (PrefabUtility.IsOutermostPrefabInstanceRoot(root))
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            NextGenerationAthleteSetup.Apply(visual, appearance, true, fit == "Standard" ? "" : fit);
        }

        internal static void CopyReference(GameObject source, string name, Transform parent, Material material)
        {
            var mesh = source.GetComponentsInChildren<MeshFilter>().Single(item => item.name == name);
            var copy = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            var matrix = source.transform.worldToLocalMatrix * mesh.transform.localToWorldMatrix;
            copy.transform.SetParent(parent, false);
            copy.transform.SetLocalPositionAndRotation(matrix.GetPosition(), matrix.rotation);
            copy.transform.localScale = matrix.lossyScale;
            copy.GetComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
            copy.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        internal static void Light(string name, float power, Vector3 angles, Color color)
        {
            var light = new GameObject(name, typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = power;
            light.color = color;
            light.transform.rotation = Quaternion.Euler(angles);
        }

        static void ImportModel(string name, bool skinned)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Folder + "/" + name + ".fbx");
            if (importer == null) throw new FileNotFoundException("Run RefineBalancedAthlete.py first.", name);
            var type = skinned ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            if (importer.animationType == type && !importer.importAnimation && importer.preserveHierarchy &&
                !importer.optimizeGameObjects && importer.importNormals == ModelImporterNormals.Import &&
                importer.importTangents == ModelImporterTangents.CalculateMikk &&
                (!skinned || importer.importBlendShapes && importer.importBlendShapeNormals == ModelImporterNormals.Calculate) &&
                importer.materialImportMode == ModelImporterMaterialImportMode.None) return;
            importer.animationType = type;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.preserveHierarchy = true;
            importer.optimizeGameObjects = false;
            importer.importAnimation = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importTangents = ModelImporterTangents.CalculateMikk;
            importer.importBlendShapes = skinned;
            if (skinned) importer.importBlendShapeNormals = ModelImporterNormals.Calculate;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            importer.SaveAndReimport();
        }

        static Texture2D ImportTexture(string name, TextureImporterType type, bool srgb, TextureImporterFormat format)
        {
            string path = Folder + "/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var android = importer.GetPlatformTextureSettings("Android");
            if (importer.textureType != type || importer.sRGBTexture != srgb || !android.overridden ||
                android.maxTextureSize != 1024 || android.format != format)
            {
                importer.textureType = type;
                importer.sRGBTexture = srgb;
                importer.alphaSource = name == "SkinSmoothness" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                importer.mipmapEnabled = true;
                importer.isReadable = false;
                importer.maxTextureSize = 2048;
                android.overridden = true;
                android.maxTextureSize = 1024;
                android.format = format;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static AthleteKitStyle Kit(string name, AthleteKitStyle previous, Material briefs) => Asset(name, () =>
        {
            var kit = Object.Instantiate(previous);
            var data = new SerializedObject(kit);
            data.FindProperty("briefs").objectReferenceValue = briefs;
            data.FindProperty("briefsTrim").objectReferenceValue = null;
            data.ApplyModifiedPropertiesWithoutUndo();
            return kit;
        });

        static Material Lit(Color color, float smoothness)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            return mat;
        }

        static T Asset<T>(string name, Func<T> create) where T : Object
        {
            string path = Folder + "/" + name;
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = create();
            asset.name = Path.GetFileNameWithoutExtension(name);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        internal static void RequireSaved()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Stop Play Mode and wait for compilation.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save the open scenes first.");
        }
    }
}

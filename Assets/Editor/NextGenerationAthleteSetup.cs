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
    public static class NextGenerationAthleteSetup
    {
        public const string Menu = "Tools/Water Polo/Test Lab/Next-Generation Athletes/";
        public const string Folder = "Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002";
        public const string ReviewScene = Folder + "/AthleteComparison.unity";
        public const string PilotPrefab = Folder + "/Balanced Pilot.prefab";
        const string AppearancePath = Folder + "/Balanced Appearance.asset";
        const string ReviewPending = "WaterPolo.M33A.Review";

        static readonly string[] Parts = { "AthleteBody", "CompetitionBriefs", "WaterPoloCap", "CapNumber" };
        static readonly string[] Slots = { "body", "briefs", "cap", "number" };
        static readonly string[] MotionPaths =
        {
            "Assets/Resources/WPSDeckStand.fbx",
            "Assets/Resources/WPSDeckWalk.fbx",
            "Assets/Resources/BenchMotion/Bench_SitDown.fbx",
            "Assets/Resources/BenchMotion/Bench_Seated_Relaxed.fbx",
            "Assets/Resources/BenchMotion/Bench_StandUp.fbx",
            "Assets/Resources/BenchMotion/Bench_Stand_Cheer.fbx",
            "Assets/Resources/CeremonialMotion/WPS_Ceremony_Pennants.fbx",
            "Assets/Resources/CeremonialMotion/WPS_Ceremony_HighFiveRight.fbx",
            "Assets/Resources/CeremonialMotion/WPS_Ceremony_HighFiveLeft.fbx",
            "Assets/Resources/CeremonialMotion/WPS_Aquatic_Entry.fbx",
            "Assets/Resources/CeremonialMotion/WPS_Substitution_PoolExit.fbx",
            "Assets/Resources/CeremonialMotion/WPS_Aquatic_VerticalThrust.fbx",
            ProductionAthleteSetup.Root + "/AuthenticMotion/WaterPoloEggbeater.fbx",
            ProductionAthleteSetup.Root + "/AuthenticMotion/WaterPoloBallTread.fbx",
            ProductionAthleteSetup.Root + "/AuthenticMotion/WaterPoloFreestyle.fbx",
            ProductionAthleteSetup.Root + "/AuthenticMotion/WaterPoloSprint.fbx",
            AnimatedAthleteSetup.Root + "/Animations/Pass.fbx",
            AnimatedAthleteSetup.Root + "/Animations/Shoot.fbx",
            AnimatedAthleteSetup.Root + "/Animations/Block.fbx",
            AnimatedAthleteSetup.Root + "/Animations/Save.fbx"
        };

        internal static AnimationClip[] LoadReviewMotions() => MotionPaths.Select(path => AssetDatabase.LoadAllAssetsAtPath(path)
            .OfType<AnimationClip>().First(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal))).ToArray();

        static NextGenerationAthleteSetup()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (!SessionState.GetBool(ReviewPending, false)) return;
                if (state == PlayModeStateChange.EnteredPlayMode)
                    EditorWindow.GetWindow(typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
                if (state != PlayModeStateChange.EnteredEditMode) return;
                SessionState.EraseBool(ReviewPending);
                Milestone12HubSetup.SetBootEntry();
            };
        }

        [MenuItem(Menu + "Build Pilot Assets")]
        public static void Prepare()
        {
            RequireSaved();
            var previous = EditorSceneManager.GetSceneManagerSetup();
            PrepareAppearance();
            try
            {
                var reference = EditorSceneManager.OpenScene(ProductionAthleteSetup.Preview);
                var original = reference.GetRootGameObjects().SelectMany(root =>
                    root.GetComponentsInChildren<RiggedSwimmerVisual>(true)).Single();
                var clone = Object.Instantiate(original.transform.root.gameObject);
                clone.name = "Balanced Pilot";
                var visual = clone.GetComponentInChildren<RiggedSwimmerVisual>(true);
                Apply(visual, LoadPilot(), true);
                if (PrefabUtility.SaveAsPrefabAsset(clone, PilotPrefab) == null)
                    throw new IOException("Could not save the balanced pilot prefab.");
                Object.DestroyImmediate(clone);
                if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ReviewScene) == null)
                    BuildReview(original);
            }
            finally
            {
                EditorSceneManager.RestoreSceneManagerSetup(previous);
            }
        }

        [MenuItem(Menu + "Old vs New Athlete Comparison")]
        public static void PlayComparison() => PlayReview(0);

        [MenuItem(Menu + "Pilot Walking and Bench Animations")]
        public static void PlayDeck() => PlayReview(1);

        [MenuItem(Menu + "Pilot Pool Entry and Exit")]
        public static void PlayTransitions() => PlayReview(9);

        [MenuItem(Menu + "Pilot Equipment and Cap Customization")]
        public static void PlayEquipment() => PlayReview(0, 5);

        static void PlayReview(int motion, int view = 0)
        {
            RequireSaved();
            var scene = EditorSceneManager.OpenScene(ReviewScene);
            if (!scene.IsValid()) throw new InvalidOperationException("Build the pilot assets first.");
            var review = Object.FindAnyObjectByType<NextGenerationAthleteReview>();
            SessionState.SetInt(ReviewPending + ".Motion", motion);
            SessionState.SetInt(ReviewPending + ".View", view);
            if (review == null) throw new InvalidOperationException("The review scene has no clip player.");
            SessionState.SetBool(ReviewPending, true);
            EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>(ReviewScene);
            EditorApplication.isPlaying = true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static async void StartReview()
        {
            if (!SessionState.GetBool(ReviewPending, false)) return;
            await Awaitable.NextFrameAsync();
            var review = Object.FindAnyObjectByType<NextGenerationAthleteReview>();
            if (review == null) return;
            review.View = SessionState.GetInt(ReviewPending + ".View", 0);
            review.SetMotion(SessionState.GetInt(ReviewPending + ".Motion", 0));
        }

        public static AthleteAppearance LoadPilot() => AssetDatabase.LoadAssetAtPath<AthleteAppearance>(AppearancePath);

        public static void Apply(RiggedSwimmerVisual visual, AthleteAppearance appearance, bool validateRest = false,
            string fitSuffix = "")
        {
            if (appearance == null || appearance.equippedModel == null || visual == null ||
                !visual.TryGetComponent<AthleteEquipment>(out var equipment))
                throw new InvalidOperationException("The prepared pilot and an equipped production rig are required.");
            var model = appearance.equippedModel.transform;
            var rig = visual.transform;
            var state = new SerializedObject(equipment);
            var source = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            Transform Map(Transform bone)
            {
                var path = AnimationUtility.CalculateTransformPath(bone, model);
                var mapped = path.Length == 0 ? rig : rig.Find(path);
                if (mapped == null) throw new InvalidOperationException($"The compatible rig is missing {path}.");
                if (!validateRest) return mapped;
                var from = model.worldToLocalMatrix * bone.localToWorldMatrix;
                var to = rig.worldToLocalMatrix * mapped.localToWorldMatrix;
                for (int i = 0; i < 16; i++)
                    if (Mathf.Abs(from[i] - to[i]) > .001f)
                        throw new InvalidOperationException($"Rest matrix differs at {path} index {i}.");
                return mapped;
            }

            bool integrated = appearance.integratedSwimwear;
            var slots = integrated ? new[] { 0, 2, 3 } : new[] { 0, 1, 2, 3 };
            var bindings = slots.Select(index =>
            {
                string name = Parts[index];
                string sourceName = index < 2 ? name + fitSuffix : name;
                var part = source.Single(renderer => renderer.name == sourceName);
                var destination = state.FindProperty(Slots[index]).objectReferenceValue as SkinnedMeshRenderer;
                if (destination == null || part.sharedMesh == null)
                    throw new InvalidOperationException($"Missing required renderer {name}.");
                return (index, part.sharedMesh, destination, sourceRoot: Map(part.rootBone), bones: part.bones.Select(Map).ToArray(),
                    matrix: model.worldToLocalMatrix * part.transform.localToWorldMatrix, part.localBounds);
            }).ToArray();
            int briefsSlots = integrated ? 1 : bindings[1].sharedMesh.subMeshCount;
            if (briefsSlots is < 1 or > 2 || bindings[^2].sharedMesh.subMeshCount != 2)
                throw new InvalidOperationException("Pilot briefs need one or two submeshes and the cap needs two.");
            state.FindProperty("integratedSwimwear").boolValue = integrated;
            state.FindProperty("skin").objectReferenceValue = appearance.skin;
            state.FindProperty("blue").objectReferenceValue = appearance.blue;
            state.FindProperty("white").objectReferenceValue = appearance.white;
            state.ApplyModifiedPropertiesWithoutUndo();
            var goalkeeper = visual.identity != null && !visual.identity.IsFieldPlayer;
            var kit = visual.identity != null && visual.identity.Team == PrototypeTeam.White ? appearance.white : appearance.blue;
            Material[][] materials =
            {
                new[] { integrated ? kit.Briefs : appearance.skin }, briefsSlots == 1 ? new[] { kit.Briefs } : new[] { kit.Briefs, kit.BriefsTrim },
                kit.Cap(goalkeeper), new[] { kit.Number(goalkeeper) }
            };
            foreach (var (index, mesh, renderer, root, bones, matrix, bounds) in bindings)
            {
                renderer.transform.SetLocalPositionAndRotation(matrix.GetPosition(), matrix.rotation);
                renderer.transform.localScale = matrix.lossyScale;
                renderer.sharedMesh = mesh;
                renderer.bones = bones;
                renderer.rootBone = root;
                if (integrated) renderer.localBounds = bounds;
                renderer.sharedMaterials = materials[index];
            }
            var briefs = (SkinnedMeshRenderer)state.FindProperty("briefs").objectReferenceValue;
            if (integrated && briefs != null)
            {
                briefs.enabled = false;
                briefs.sharedMesh = null;
                briefs.sharedMaterials = Array.Empty<Material>();
                briefs.bones = Array.Empty<Transform>();
            }
            visual.UsePilotSwimPose(integrated);
            visual.UseRearLoadedGrip(true);
            if (bindings[0].sharedMesh.blendShapeCount > 0)
            {
                var correctives = visual.GetComponent<AthletePoseCorrectives>() ?? visual.gameObject.AddComponent<AthletePoseCorrectives>();
                correctives.SetBody(bindings[0].destination);
            }
        }

        static AthleteAppearance PrepareAppearance()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            string modelPath = Folder + "/EquippedAthlete.fbx";
            var importer = AssetImporter.GetAtPath(modelPath) as ModelImporter;
            if (importer == null) throw new FileNotFoundException("Run PrepareNextGenerationAthlete.py first.", modelPath);
            if (importer.animationType != ModelImporterAnimationType.Generic || importer.importAnimation ||
                !importer.preserveHierarchy || importer.materialImportMode != ModelImporterMaterialImportMode.None ||
                importer.optimizeGameObjects || !importer.optimizeBones ||
                importer.avatarSetup != ModelImporterAvatarSetup.NoAvatar)
            {
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                importer.preserveHierarchy = true;
                importer.optimizeGameObjects = false;
                importer.optimizeBones = true;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
            var baseMap = ImportTexture("SkinAlbedo", TextureImporterType.Default, true, TextureImporterFormat.ASTC_6x6);
            var normal = ImportTexture("SkinNormal", TextureImporterType.NormalMap, false, TextureImporterFormat.ASTC_6x6);
            var smooth = ImportTexture("SkinMetallicSmoothness", TextureImporterType.Default, false, TextureImporterFormat.ASTC_8x8);
            var skin = LoadOrCreate("Balanced Skin.mat", () =>
            {
                var mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                mat.SetTexture("_BaseMap", baseMap);
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", .42f);
                mat.SetTexture("_MetallicGlossMap", smooth);
                mat.SetFloat("_Smoothness", .73f);
                mat.SetFloat("_Metallic", 0);
                mat.EnableKeyword("_NORMALMAP");
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                return mat;
            });
            var appearance = LoadOrCreate("Balanced Appearance.asset", ScriptableObject.CreateInstance<AthleteAppearance>);
            appearance.sourceIdentity = "WPS_Athlete_002";
            appearance.heightMeters = 1.9f;
            appearance.equippedModel = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            appearance.skin = skin;
            appearance.blue = Kit("Blue");
            appearance.white = Kit("White");
            EditorUtility.SetDirty(appearance);
            AssetDatabase.SaveAssetIfDirty(appearance);
            return appearance;
        }

        static Texture2D ImportTexture(string name, TextureImporterType type, bool srgb, TextureImporterFormat format)
        {
            string path = Folder + "/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            var android = importer.GetPlatformTextureSettings("Android");
            if (importer.textureType == type && importer.sRGBTexture == srgb && importer.mipmapEnabled &&
                android.overridden && android.maxTextureSize == 1024 && android.format == format)
                return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.alphaSource = name == "SkinMetallicSmoothness" ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.maxTextureSize = 2048;
            importer.mipmapEnabled = true;
            importer.isReadable = false;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            android.overridden = true;
            android.maxTextureSize = 1024;
            android.format = format;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static AthleteKitStyle Kit(string team)
        {
            var production = AssetDatabase.LoadAssetAtPath<AthleteKitStyle>(
                ProductionAthleteSetup.Root + $"/AuthenticEquipment/{team} Premium Kit.asset");
            var cloth = LoadOrCreate($"{team} Pilot Briefs.mat", () =>
            {
                var fabric = new Material(production.Briefs);
                fabric.SetFloat("_Smoothness", .32f);
                fabric.SetFloat("_BumpScale", .24f);
                return fabric;
            });
            var trim = LoadOrCreate($"{team} Pilot Binding.mat", () => new Material(Shader.Find("Universal Render Pipeline/Lit"))
            {
                color = team == "Blue" ? new Color(.09f, .32f, .56f) : new Color(.08f, .19f, .37f)
            });
            return LoadOrCreate($"{team} Pilot Kit.asset", () =>
            {
                var kit = Object.Instantiate(production);
                var serialized = new SerializedObject(kit);
                serialized.FindProperty("briefs").objectReferenceValue = cloth;
                serialized.FindProperty("briefsTrim").objectReferenceValue = trim;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return kit;
            });
        }

        static T LoadOrCreate<T>(string name, Func<T> create) where T : Object
        {
            string path = Folder + "/" + name;
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;
            var asset = create();
            asset.name = Path.GetFileNameWithoutExtension(name);
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        static void BuildReview(RiggedSwimmerVisual original)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            var oldRoot = Object.Instantiate(original.transform.root.gameObject);
            oldRoot.name = "Original Athlete 001";
            oldRoot.transform.position = new Vector3(-.71f, 0, 0);
            var pilot = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PilotPrefab), scene);
            pilot.transform.position = new Vector3(.71f, 0, 0);
            var pilotKit = new SerializedObject(pilot.GetComponentInChildren<AthleteEquipment>());
            pilotKit.FindProperty("previewTeam").enumValueIndex = (int)PrototypeTeam.White;
            pilotKit.ApplyModifiedPropertiesWithoutUndo();
            var camera = new GameObject("Athlete Review Camera", typeof(Camera), typeof(AudioListener),
                typeof(NextGenerationAthleteReview));
            var lens = camera.GetComponent<Camera>();
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(.13f, .18f, .24f);
            lens.fieldOfView = 31f;
            lens.nearClipPlane = .025f;
            var review = camera.GetComponent<NextGenerationAthleteReview>();
            review.original = oldRoot.GetComponentInChildren<RiggedSwimmerVisual>();
            review.pilot = pilot.GetComponentInChildren<RiggedSwimmerVisual>();
            review.motions = LoadReviewMotions();
            Light("Key", 1.45f, new Vector3(38, 153, 0), new Color(1f, .94f, .88f));
            Light("Fill", .80f, new Vector3(24, -149, 0), new Color(.78f, .86f, 1f));
            Light("Rim", .62f, new Vector3(36, 0, 0), new Color(.85f, .9f, 1f));
            RenderSettings.ambientLight = new Color(.46f, .49f, .53f);
            if (!EditorSceneManager.SaveScene(scene, ReviewScene))
                throw new IOException("Could not save the comparison scene.");
        }

        static void Light(string name, float intensity, Vector3 angles, Color color)
        {
            var light = new GameObject(name, typeof(Light)).GetComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.transform.rotation = Quaternion.Euler(angles);
        }

        static void RequireSaved()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Stop Play Mode and allow compilation to finish.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scene edits before opening the athlete lab.");
        }
    }
}

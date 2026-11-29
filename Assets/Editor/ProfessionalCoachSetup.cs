using System;
using System.Linq;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public static class ProfessionalCoachSetup
    {
        const string Root = "Assets/Equipment/ProfessionalCoach/";

        [MenuItem("Tools/Water Polo/Arena/Set Up Professional Coaches")]
        public static void Apply()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode ||
                Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Use a saved arena in Edit Mode.");
            var scene = SceneManager.GetActiveScene();
            if (scene.path != OlympicArenaSetup.ScenePath)
                scene = EditorSceneManager.OpenScene(OlympicArenaSetup.ScenePath);
            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            var ball = Object.FindAnyObjectByType<BallController>();
            var anchors = Object.FindAnyObjectByType<VenueIntroductionAnchors>();
            var presentation = Object.FindAnyObjectByType<PreMatchPresentation>();
            var facilities = Object.FindObjectsByType<VenueTeamFacility>().OrderBy(f => f.defendedEnd).ToArray();
            if (!match || !ball || !anchors || !presentation || facilities.Length != 2)
                throw new InvalidOperationException("Production introduction and both team facilities are required.");
            var model = ImportModel();
            var home = Appearance("Primary Coach", model, new Color(.66f, .76f, .83f, 0f));
            var away = Appearance("Alternate Coach", model, new Color(.71f, .83f, .89f, 1f));
            var coaches = Object.FindAnyObjectByType<PoolsideCoaches>();
            if (!coaches) coaches = new GameObject("Poolside team coaches").AddComponent<PoolsideCoaches>();
            var settings = new SerializedObject(coaches);
            settings.FindProperty("match").objectReferenceValue = match;
            settings.FindProperty("ball").objectReferenceValue = ball;
            settings.FindProperty("anchors").objectReferenceValue = anchors;
            if (settings.FindProperty("primaryAppearance").objectReferenceValue == null)
                settings.FindProperty("primaryAppearance").objectReferenceValue = home;
            if (settings.FindProperty("alternateAppearance").objectReferenceValue == null)
                settings.FindProperty("alternateAppearance").objectReferenceValue = away;
            var list = settings.FindProperty("facilities");
            list.arraySize = facilities.Length;
            for (int i = 0; i < facilities.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = facilities[i];
            settings.ApplyModifiedPropertiesWithoutUndo();
            var intro = new SerializedObject(presentation);
            intro.FindProperty("coaches").objectReferenceValue = coaches;
            intro.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        static GameObject ImportModel()
        {
            string path = Root + "WPS_Coach_001.fbx";
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) throw new InvalidOperationException("Build the coach FBX from the editable source first.");
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                var athlete = (ModelImporter)AssetImporter.GetAtPath(AnimatedAthleteImport.Root + "/Models/WaterPoloAthlete.fbx");
                var mapping = athlete.humanDescription;
                mapping.skeleton = Array.Empty<SkeletonBone>();
                mapping.human = mapping.human.Where(b => !b.humanName.Contains("Thumb") && !b.humanName.Contains("Index") &&
                    !b.humanName.Contains("Middle") && !b.humanName.Contains("Ring") && !b.humanName.Contains("Little")).ToArray();
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.humanDescription = mapping;
                importer.importAnimation = false;
                importer.preserveHierarchy = true;
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var avatar = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Avatar>().SingleOrDefault();
            if (avatar == null || !avatar.isValid || !avatar.isHuman)
                throw new InvalidOperationException("The coach must produce a valid independent Humanoid Avatar.");
            return model;
        }

        static CoachAppearance Appearance(string name, GameObject model, Color polo)
        {
            string path = Root + name + ".asset";
            var saved = AssetDatabase.LoadAssetAtPath<CoachAppearance>(path);
            if (saved != null) return saved;
            var uniform = new Material(Shader.Find("Water Polo/Coach Polo"));
            uniform.SetTexture("_BaseMap", Texture("CoachColor", true, false));
            uniform.SetTexture("_BumpMap", Texture("CoachNormal", false, true));
            uniform.SetTexture("_MetallicGlossMap", Texture("CoachMetalSmooth", false, false));
            uniform.SetColor("_PoloColor", polo);
            AssetDatabase.CreateAsset(uniform, Root + name + " Polo.mat");
            var appearance = ScriptableObject.CreateInstance<CoachAppearance>();
            appearance.model = model;
            appearance.uniform = uniform;
            AssetDatabase.CreateAsset(appearance, path);
            return appearance;
        }

        static Texture2D Texture(string name, bool srgb, bool normal)
        {
            string path = Root + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = srgb;
            importer.alphaIsTransparency = false;
            importer.alphaSource = TextureImporterAlphaSource.FromInput;
            importer.mipmapEnabled = true;
            importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings
            {
                name = "Android", overridden = true, maxTextureSize = 1024,
                format = name == "CoachMetalSmooth" ? TextureImporterFormat.ASTC_8x8 : TextureImporterFormat.ASTC_6x6
            });
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}

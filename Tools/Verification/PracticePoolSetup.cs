using System;
using System.Linq;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

public static class PracticePoolSetup
{
    const string Arena = "Assets/Scenes/OlympicMatchArena.unity";
    const string Practice = "Assets/Scenes/PracticePool.unity";

    public static string Create()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode ||
            Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Use saved Edit Mode scenes.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(Practice) != null)
            throw new InvalidOperationException("Practice Pool already exists. Tune the saved scene directly.");

        var arena = EditorSceneManager.OpenScene(Arena);
        if (!EditorSceneManager.SaveScene(arena, Practice, true)) throw new InvalidOperationException("Practice scene could not be created.");
        var scene = EditorSceneManager.OpenScene(Practice);
        var actors = Root(scene, "Actors");
        var athlete = actors.Find("Swimmer").GetComponent<SwimmerIdentity>();
        var partner = actors.Find("Swimmer2").GetComponent<SwimmerIdentity>();
        var opponent = actors.Find("Opponent").GetComponent<SwimmerIdentity>();
        var keeper = actors.Find("BlueGoalkeeper").GetComponent<SwimmerIdentity>();
        var shootingKeeper = actors.Find("WhiteGoalkeeper").GetComponent<SwimmerIdentity>();
        var ball = actors.Find("Ball").GetComponent<BallController>();
        var roster = Object.FindAnyObjectByType<PrototypeRoster>();
        var match = Object.FindAnyObjectByType<PrototypeMatch>();
        var selection = Object.FindAnyObjectByType<PlayerSelection>();
        var pool = Object.FindAnyObjectByType<PoolBounds>();
        var effects = Object.FindAnyObjectByType<WaterInteractionEffects>();
        var mobile = Object.FindAnyObjectByType<MobileMatchControls>();
        var water = Object.FindAnyObjectByType<PoolWaterVisuals>();
        var appearance = PrefabUtility.GetCorrespondingObjectFromSource(athlete.GetComponentInChildren<RiggedSwimmerVisual>(true).gameObject);
        var sceneObjects = new[] { athlete, partner, opponent, keeper, shootingKeeper };
        var starts = sceneObjects.Select(player => player.StartPosition).ToArray();
        foreach (var actor in sceneObjects)
        {
            Remove(actor.GetComponent<PrototypeSwimmerAI>());
            var ring = actor.transform.Find("SelectionRing");
            if (ring != null) Remove(ring.gameObject);
        }
        Keep(actors, sceneObjects.Select(p => p.name).Append(ball.name).ToArray());
        SetArray(roster, "members", sceneObjects);
        SetFlag(match, "practice", true);
        SetReference(match, "periodSprint", null);
        SetFlag(pool, "officiateBallExits", false);
        Remove(match.GetComponent<HubMatchBridge>());
        Remove(match.GetComponent<PeriodSprintOff>());
        SetFlag(match.Rules, "useCompetitionReentryArea", false);

        var restart = Root(scene, "Gameplay").Find("RestartPositions");
        foreach (var child in restart.Cast<Transform>().ToArray())
            if (child.name.EndsWith("Start", StringComparison.Ordinal) && !starts.Contains(child) && child.name != "BallStart")
            {
                var matchSo = new SerializedObject(match);
                if (matchSo.FindProperty("swimmerStart").objectReferenceValue != child &&
                    matchSo.FindProperty("ballStart").objectReferenceValue != child) Remove(child.gameObject);
            }

        var hud = mobile.transform;
        var safe = hud.Find("MatchSafeArea");
        foreach (var component in hud.GetComponents<MonoBehaviour>())
            if (component != mobile && component is not UnityEngine.UI.CanvasScaler &&
                component is not UnityEngine.UI.GraphicRaycaster && component is not ActiveStaminaHUD &&
                component is not GamePreferences)
                Remove(component);
        SetReference(mobile, "menus", null);
        SetReference(mobile, "restartInstruction", safe.Find("RestartInstruction").GetComponent<TMPro.TMP_Text>());
        Keep(hud, "MatchSafeArea");
        Keep(safe, "MobileControls", "AthleteCard", "RestartInstruction");
        Remove(hud.GetComponent<AudioSource>());
        var camera = match.GameplayView.GetComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = new Color(.052f, .105f, .155f);
        camera.nearClipPlane = .055f;
        Remove(camera.GetComponent<ArenaDeveloperCamera>());
        SetReference(match.GameplayView, "openingOverview", null);
        SetFlag(match.GameplayView, "adaptiveBroadcast", false);

        foreach (var child in effects.transform.Cast<Transform>().ToArray()) Remove(child.gameObject);
        var venue = water.transform;
        var competition = venue.Find("Olympic Championship Venue M20");
        var deck = competition.Find("C Competition Deck Circulation and Coping");
        deck.SetParent(venue, true);
        foreach (var label in deck.GetComponentsInChildren<TMPro.TMP_Text>(true)) Remove(label.gameObject);
        var finish = competition.Find("Championship Arena Premium Finish");
        foreach (var child in finish.Cast<Transform>().ToArray())
            if (child.name.Contains("Professional Goal Engineering") || child.name == "Inlaid Swimming Lane T Markings")
                child.SetParent(venue, true);
        var equipment = venue.Find("Competition Field Equipment");
        Keep(equipment, "Measured Competition Ropes");
        Keep(venue, "Tiled Competition Pool", "Competition Transparent Water", "Baked Arena Reflection",
            "Competition Field Equipment", deck.name, "Inlaid Swimming Lane T Markings",
            "BlueScoringGoal Professional Goal Engineering", "WhiteScoringGoal Professional Goal Engineering");
        foreach (var component in venue.GetComponents<MonoBehaviour>())
            if (component != water && component is not ArenaQualityController) Remove(component);
        water.reflectionManager = null;
        water.reflectionVolume = null;
        venue.name = "Practice Deck and Pool";
        foreach (var root in scene.GetRootGameObjects())
            if (root.name is "Poolside team coaches" or "Poolside reserve benches") Remove(root);
        var controller = new GameObject("Practice Session").AddComponent<PracticePoolController>();
        foreach (var (field, value) in new (string, Object)[] {
            ("match",match), ("ball",ball), ("selection",selection), ("pool",pool), ("water",effects),
            ("athlete",athlete), ("partner",partner), ("opponent",opponent), ("keeper",keeper), ("shootingKeeper",shootingKeeper),
            ("safeArea",safe), ("mobile",mobile), ("productionAppearance",appearance)
        }) SetReference(controller, field, value);
        TuneCurrent(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Practice scene did not save.");
        EditorBuildSettings.globalScenes = EditorBuildSettings.globalScenes.Where(s => s.path != Practice)
            .Append(new EditorBuildSettingsScene(Practice, true)).ToArray();
        AssetDatabase.SaveAssets();
        EditorSceneManager.playModeStartScene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/Boot.unity");
        return $"Saved {scene.path}; appearance={AssetDatabase.GetAssetPath(appearance)}; roster={sceneObjects.Length}";
    }

    public static string Tune()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Use saved Edit Mode scenes.");
        var scene = EditorSceneManager.OpenScene(Practice);
        TuneCurrent(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        return scene.path;
    }

    static void TuneCurrent(Scene scene)
    {
        var camera = Object.FindAnyObjectByType<GameplayCamera>();
        var blue = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == PrototypeTeam.Blue);
        var cameraOptions = new SerializedObject(camera);
        cameraOptions.FindProperty("yaw").floatValue = Quaternion.LookRotation(blue.AttackDirection).eulerAngles.y;
        cameraOptions.FindProperty("pitch").floatValue = 42.5f;
        cameraOptions.FindProperty("height").floatValue = 5.7f;
        cameraOptions.FindProperty("distance").floatValue = 6.2f;
        cameraOptions.FindProperty("keeperHeight").floatValue = 5.7f;
        cameraOptions.FindProperty("keeperDistance").floatValue = 6.2f;
        cameraOptions.ApplyModifiedPropertiesWithoutUndo();
        camera.GetComponent<Camera>().fieldOfView = 49f;
        SetFlag(Object.FindAnyObjectByType<GamePreferences>(), "sceneCameraShortcut", false);
        foreach (var node in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<BroadcastSightlines>(true)))
            Remove(node);
        var deck = Root(scene, "Practice Deck and Pool");
        if (deck.Find("Practice Tiled Basin") == null)
        {
            var source = EditorSceneManager.OpenScene(Arena, OpenSceneMode.Additive);
            try
            {
                var original = source.GetRootGameObjects().Single(root => root.GetComponent<PoolWaterVisuals>() != null)
                    .transform.Find("Olympic Championship Venue M20/B Water Basin 50m Installation");
                var basin = Object.Instantiate(original.gameObject, original.position, original.rotation);
                SceneManager.MoveGameObjectToScene(basin, scene);
                basin.transform.SetParent(deck, true);
                basin.name = "Practice Tiled Basin";
                if (deck.Find("Tiled Competition Pool") is Transform legacy) legacy.gameObject.SetActive(false);
            }
            finally { EditorSceneManager.CloseScene(source, true); }
        }
        SceneManager.SetActiveScene(scene);
        var key = Root(scene, "Lighting").GetComponentInChildren<Light>();
        key.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
        key.color = new Color(1f, .965f, .92f);
        key.intensity = 1.45f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.51f, .55f, .62f);
        RenderSettings.fog = false;
    }

    static Transform Root(Scene scene, string name) => scene.GetRootGameObjects().Single(t => t.name == name).transform;
    static void Keep(Transform parent, params string[] names)
    {
        foreach (var child in parent.Cast<Transform>().ToArray())
            if (!names.Contains(child.name)) Remove(child.gameObject);
    }
    static void Remove(Object obj) { if (obj != null) Object.DestroyImmediate(obj); }
    static void SetReference(Object owner, string field, Object value)
    {
        var so = new SerializedObject(owner);
        so.FindProperty(field).objectReferenceValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void SetFlag(Object owner, string field, bool value)
    {
        var so = new SerializedObject(owner);
        so.FindProperty(field).boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void SetArray<T>(Object owner, string field, T[] values) where T : Object
    {
        var so = new SerializedObject(owner);
        var array = so.FindProperty(field);
        array.arraySize = values.Length;
        for (int i = 0; i < values.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}

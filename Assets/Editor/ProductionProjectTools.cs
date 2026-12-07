using System;
using System.Linq;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Scenario = ToduStudios.WaterPolo.Editor.Milestone30BPreview.Scenario;

namespace ToduStudios.WaterPolo.Editor
{
    public static class ProductionProjectTools
    {
        const string Tools = "Tools/Water Polo/";
        const string Lab = Tools + "Test Lab/";

        [MenuItem(Tools + "Play/Start from Boot", false, 1)]
        static void Boot() => Milestone12HubSetup.PlayHub();
        [MenuItem(Tools + "Play/Play Production Arena", false, 2)]
        static void Arena() => Milestone30BPreview.Launch(Scenario.Match);

        [MenuItem(Lab + "Core Gameplay/Short Match")]
        static void Core() => Milestone30BPreview.Launch(Scenario.CoreMatch);
        [MenuItem(Lab + "Ball Handling and Shooting/Possession and Shooting")]
        static void Shooting() => Milestone30BPreview.Launch(Scenario.Carry);
        [MenuItem(Lab + "Ball Handling and Shooting/Passing and Switching")]
        static void Passing() => Milestone30BPreview.Launch(Scenario.Passing);
        [MenuItem(Lab + "Ball Handling and Shooting/Fake and Steal")]
        static void FakeAndSteal() => Milestone30BPreview.Launch(Scenario.FakeStealPractice);
        [MenuItem(Lab + "Swimming and Aquatic Movement/Freestyle and Sprint")]
        static void Swimming() => Milestone30BPreview.Launch(Scenario.FreestyleSide);
        [MenuItem(Lab + "Swimming and Aquatic Movement/Eggbeater")]
        static void Tread() => Milestone30BPreview.Launch(Scenario.Eggbeater);
        [MenuItem(Lab + "Defense and Goalkeeping/Field Block")]
        static void Block() => Milestone30BPreview.Launch(Scenario.ManualBlock);
        [MenuItem(Lab + "Defense and Goalkeeping/High Keeper Save")]
        static void Save() => Milestone30BPreview.Launch(Scenario.KeeperHigh);
        [MenuItem(Lab + "Defense and Goalkeeping/Center Play")]
        static void Center() => Milestone30BPreview.Launch(Scenario.CenterRear);
        [MenuItem(Lab + "Rules and Match Management/Exclusion and Re-entry")]
        static void Exclusion() => Milestone30BPreview.Launch(Scenario.CenterExclusion);
        [MenuItem(Lab + "Rules and Match Management/Power Play")]
        static void Advantage() => Milestone30BPreview.Launch(Scenario.NumericalFourTwo);
        [MenuItem(Lab + "Rules and Match Management/Penalty")]
        static void Penalty() => Milestone30BPreview.Launch(Scenario.CenterPenalty);
        [MenuItem(Lab + "Presentation and Substitutions/Complete Prematch")]
        static void Ceremony() => Milestone30BPreview.LaunchPrematch("Full");
        [MenuItem(Lab + "Presentation and Substitutions/Pool Entry and Warm-up")]
        static void Warmup() => Milestone30BPreview.LaunchPrematch("PoolEntry");
        [MenuItem(Lab + "Presentation and Substitutions/Reserve Benches")]
        static void Reserves() => Milestone30BPreview.LaunchPrematch("ReserveBenchBoth");
        [MenuItem(Lab + "Presentation and Substitutions/Physical Substitution")]
        static void Substitute() => Milestone30BPreview.ManualExchange();
        [MenuItem(Lab + "Presentation and Substitutions/Goal Celebration and Replay")]
        static void Replay() => Milestone30BPreview.Launch(Scenario.GoalFlow);

        [MenuItem(Tools + "Verification/Validate Production Scenes and Athlete")]
        public static void Validate() => Debug.Log(Audit());

        public static string Audit()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save intended scene changes first.");
            string[] paths = { Milestone12HubSetup.BootPath, Milestone12HubSetup.LobbyPath, OlympicArenaSetup.ScenePath,
                "Assets/Scenes/" + HubApplication.Practice + ".unity" };
            Require(EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).SequenceEqual(paths),
                "Enabled scene order must be Boot, MainLobby, OlympicMatchArena and PracticePool.");
            Require("Assets/Scenes/" + HubApplication.Match + ".unity" == paths[2], "The hub match route must use the production arena.");
            Require(AssetDatabase.AssetPathToGUID(paths[2]) == "5c4d3741df6b7f54e8cfd34d391d78d1", "Arena GUID changed.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AthleteStudioSetup.PrefabPath);
            Require(prefab != null && prefab.GetComponent<RiggedSwimmerVisual>() == null, "The shared athlete must be presentation-only.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            try
            {
                foreach (string path in paths)
                {
                    var scene = EditorSceneManager.OpenScene(path);
                    foreach (var node in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
                        Require(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject) == 0,
                            "Missing script on " + path + " / " + node.name);
                }
                var practice = Object.FindAnyObjectByType<PrototypeMatch>();
                var practiceRigs = Object.FindObjectsByType<RiggedSwimmerVisual>(FindObjectsInactive.Include);
                Require(practice != null && practice.IsPractice && Object.FindAnyObjectByType<HubMatchBridge>() == null &&
                    practiceRigs.Length == 5 && practiceRigs.All(r => PrefabUtility.GetCorrespondingObjectFromSource(r.gameObject) == prefab),
                    "Practice Pool must be isolated and mount the five shared athlete instances.");
                EditorSceneManager.OpenScene(paths[2]);
                var rigs = Object.FindObjectsByType<RiggedSwimmerVisual>(FindObjectsInactive.Include);
                Require(rigs.Length == 14 && rigs.All(r => r.identity != null && PrefabUtility.GetCorrespondingObjectFromSource(r.gameObject) == prefab),
                    "Arena visual instances must reference the shared production athlete.");
                foreach (var team in new[] { PrototypeTeam.Blue, PrototypeTeam.White })
                    Require(rigs.Count(r => r.identity.Team == team && r.identity.IsFieldPlayer) == 6 &&
                        rigs.Count(r => r.identity.Team == team && !r.identity.IsFieldPlayer) == 1,
                        "Invalid production roster for " + team);
                var skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                Require(skins.Length == 3 && skins.All(r => r.sharedMesh != null && r.sharedMaterials.All(m => m != null && m.shader != null)),
                    "Missing mesh, material or shader on the production athlete.");
                var animator = prefab.GetComponent<Animator>();
                Require(animator.avatar.isValid && animator.avatar.isHuman &&
                    animator.runtimeAnimatorController.animationClips.All(clip => clip != null),
                    "Missing Animator clips or invalid Humanoid Avatar.");
                var catalog = AssetDatabase.LoadAssetAtPath<AthleteStudioCatalog>(AthleteStudioSetup.Folder + "/Athlete Studio Catalog.asset");
                Require(catalog != null && catalog.athletes.Any(a => a.prefab == prefab) && catalog.moves.All(m => m.clip != null),
                    "Studio must use the shared production athlete and resolved motion clips.");
                return $"Four build scenes, no missing scripts, fourteen arena and five practice athlete instances and {catalog.moves.Length} Studio moves. " +
                    $"Android module available: {BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android)}.";
            }
            finally { EditorSceneManager.RestoreSceneManagerSetup(setup); }
        }

        static void Require(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException(message);
        }
    }
}

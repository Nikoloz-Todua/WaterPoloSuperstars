using System.Linq;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ToduStudios.WaterPolo.Editor
{
    public static class ProfessionalReserveBenchSetup
    {
        [MenuItem("Tools/Water Polo/Development/Refresh Reserve Bench Wiring")]
        public static void Apply()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.path != OlympicArenaSetup.ScenePath || scene.isDirty)
                throw new System.InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode first.");

            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            var roster = Object.FindAnyObjectByType<PrototypeRoster>();
            var ball = Object.FindAnyObjectByType<BallController>();
            var facilities = Object.FindObjectsByType<VenueTeamFacility>().OrderBy(f => f.defendedEnd).ToArray();
            if (match == null || roster == null || ball == null || facilities.Length != 2)
                throw new System.InvalidOperationException("Production match, roster, ball and both facilities are required.");

            var benches = Object.FindAnyObjectByType<PoolsideReserveBenches>();
            if (benches == null)
            {
                var root = new GameObject("Poolside reserve benches");
                Undo.RegisterCreatedObjectUndo(root, "Set up professional reserve benches");
                benches = Undo.AddComponent<PoolsideReserveBenches>(root);
            }
            var settings = new SerializedObject(benches);
            settings.FindProperty("match").objectReferenceValue = match;
            settings.FindProperty("roster").objectReferenceValue = roster;
            settings.FindProperty("ball").objectReferenceValue = ball;
            settings.FindProperty("coaches").objectReferenceValue = Object.FindAnyObjectByType<PoolsideCoaches>();
            var rows = settings.FindProperty("facilities");
            rows.arraySize = facilities.Length;
            for (int i = 0; i < facilities.Length; i++) rows.GetArrayElementAtIndex(i).objectReferenceValue = facilities[i];
            settings.ApplyModifiedProperties();
            if (scene.isDirty) EditorSceneManager.SaveScene(scene);
        }
    }
}

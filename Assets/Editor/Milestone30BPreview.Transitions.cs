using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ToduStudios.WaterPolo.Editor
{
    public static partial class Milestone30BPreview
    {

        public static void ExclusionCrossing() => Launch(Scenario.CenterExclusion);

        public static void ExclusionSpecialCases() => Launch(Scenario.CenterExclusion);

        public static void CenterPenaltyMissedAdvantage() => Launch(Scenario.CenterPenalty);

        public static void ActiveExclusionExchange() => Launch(Scenario.CenterExclusion);

        public static void ManualExchange() => Launch(Scenario.CenterRear);

        public static void SetUpSubstitutionPrompts()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != OlympicArenaSetup.ScenePath)
                throw new System.InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");
            var menus = Object.FindAnyObjectByType<MatchMenuController>();
            var safe = menus.transform.Find("MatchSafeArea");
            if (safe == null) throw new System.InvalidOperationException("The production MatchSafeArea is required.");
            var view = safe.GetComponent<SubstitutionCoachPanel>();
            bool added = view == null;
            if (added) view = safe.gameObject.AddComponent<SubstitutionCoachPanel>();
            var ui = new SerializedObject(view);
            var menu = new SerializedObject(menus);
            ui.FindProperty("menu").objectReferenceValue = menus;
            ui.FindProperty("match").objectReferenceValue = menu.FindProperty("match").objectReferenceValue;
            ui.FindProperty("font").objectReferenceValue = (menu.FindProperty("outgoingLabel").objectReferenceValue as TMPro.TMP_Text)?.font;
            if (ui.ApplyModifiedPropertiesWithoutUndo() || added) EditorSceneManager.MarkSceneDirty(scene);
            if (scene.isDirty) EditorSceneManager.SaveScene(scene);
        }
    }
}

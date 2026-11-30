using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ToduStudios.WaterPolo.Editor
{
    public static partial class Milestone30BPreview
    {
        private const string ExclusionLab = Lab + "Exclusion Final Corrections/";
        private const string ExchangeLab = Lab + "Professional Substitutions/";

        [MenuItem(ExclusionLab + "Departure, Crossing and Resurfacing")]
        public static void ExclusionCrossing() => Launch(Scenario.CenterExclusion);

        [MenuItem(ExclusionLab + "Same-whistle and Improper Entry Fixture")]
        public static void ExclusionSpecialCases() => Launch(Scenario.CenterExclusion);

        [MenuItem(ExclusionLab + "Center Penalty - Missed Advantage Setup")]
        public static void CenterPenaltyMissedAdvantage() => Launch(Scenario.CenterPenalty);

        [MenuItem(ExchangeLab + "Substitution During Active Exclusion")]
        public static void ActiveExclusionExchange() => Launch(Scenario.CenterExclusion);

        [MenuItem(ExchangeLab + "Manual and Coach Substitution")]
        public static void ManualExchange() => Launch(Scenario.CenterRear);

        [MenuItem("Tools/Water Polo/Match UX/Set Up Professional Substitution Prompts")]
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

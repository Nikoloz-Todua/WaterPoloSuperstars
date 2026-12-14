using System;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ToduStudios.WaterPolo.Editor
{
    public static partial class MatchUxSetup
    {
        [MenuItem("Tools/Water Polo/Set Up Opening Sprinter Menu")]
        public static void SetUpOpeningSprinterMenu()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != OlympicArenaSetup.ScenePath)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");

            var menus = UnityEngine.Object.FindAnyObjectByType<MatchMenuController>();
            var safe = menus.transform.Find("MenuOverlay/MenuSafeArea");
            var instruction = menus.transform.Find("MatchSafeArea/SprintEffort/Instruction")?.GetComponent<TMP_Text>();
            if (instruction != null && instruction.text != "HOLD SHIFT / SPRINT")
            {
                instruction.text = "HOLD SHIFT / SPRINT";
                EditorSceneManager.MarkSceneDirty(scene);
            }
            if (safe.Find("SprinterPanel") != null)
            {
                if (scene.isDirty) EditorSceneManager.SaveScene(scene);
                return;
            }
            var pause = safe.Find("PausePanel");
            var substitutions = (RectTransform)pause.Find("Substitutions");
            substitutions.anchoredPosition = new Vector2(-137, -290);
            substitutions.sizeDelta = new Vector2(256, 64);
            var menuButton = Button(pause, "Sprinter", "SPRINTER", new Vector2(137, -290),
                new Vector2(256, 64), menus.OpenSprinter, Card);

            var panel = Panel(safe, "SprinterPanel", Vector2.one * .5f, Vector2.zero, new Vector2(810, 690), Navy);
            Text(panel, "Title", "OPENING SPRINTER", new Vector2(0, 242), new Vector2(650, 62), 38, Color.white);
            var current = Text(panel, "Current", "", new Vector2(0, 125), new Vector2(700, 100), 27, Cyan);
            var candidate = Button(panel, "NextCandidate", "CHOOSE ATHLETE", new Vector2(0, 14),
                new Vector2(700, 75), menus.NextSprinter, Card);
            var status = Text(panel, "Status", "", new Vector2(0, -96), new Vector2(690, 85), 25, Muted);
            var apply = Button(panel, "Apply", "ASSIGN FOR NEXT PERIOD", new Vector2(0, -225),
                new Vector2(580, 76), menus.AssignSprinter, Blue);
            Close(panel, menus.Cancel);
            Assign(menus, "sprinterPanel", panel.gameObject);
            Assign(menus, "sprinterButton", menuButton.GetComponent<UnityEngine.UI.Button>());
            Assign(menus, "sprinterCurrent", current);
            Assign(menus, "sprinterCandidate", candidate.GetComponentInChildren<TMP_Text>());
            Assign(menus, "sprinterStatus", status);
            Assign(menus, "sprinterApply", apply.GetComponent<UnityEngine.UI.Button>());
            panel.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}

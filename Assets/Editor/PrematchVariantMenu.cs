using System.Globalization;
using UnityEditor;
using UnityEngine;

namespace ToduStudios.WaterPolo.Editor
{
    /// <summary>
    /// Development-only controls for the four prematch cinematic directions.
    /// Forced previews and seed overrides never write the player's rotation history.
    /// </summary>
    public sealed class PrematchVariantWindow : EditorWindow
    {
        int seed = -1;

        [MenuItem("Tools/Water Polo/Prematch Variants/Variant Control...", false, 20)]
        static void Open() =>
            GetWindow<PrematchVariantWindow>("Prematch Variants").minSize = new Vector2(430f, 360f);

        void OnEnable() => seed = PrematchVariantOverride.RequestedSeed;

        void OnGUI()
        {
            EditorGUILayout.LabelField("Cinematic direction", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Forced previews use the real production sequence and leave the rotation history untouched. " +
                "Restore Grand Opening before recording ordinary matches.",
                MessageType.Info);

            int forced = PrematchVariantOverride.RequestedVariant ?? -1;
            if (GUILayout.Button((forced < 0 ? "> " : string.Empty) + "Grand Opening (production default)"))
            {
                PrematchVariantOverride.Force(null);
                Repaint();
            }

            foreach (var variant in PrematchVariantCatalog.All)
            {
                bool active = forced == (int)variant.id;
                if (GUILayout.Button((active ? "> " : "Force ") + variant.displayName + "  [" + variant.key + "]"))
                {
                    PrematchVariantOverride.Force((int)variant.id);
                    Repaint();
                }
                EditorGUILayout.LabelField("    " + variant.direction, EditorStyles.miniLabel);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Reproducible presentation", EditorStyles.boldLabel);
            seed = EditorGUILayout.IntField("Seed (-1 = random)", seed);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Apply seed")) PrematchVariantOverride.SetSeed(seed < 0 ? -1 : seed);
                if (GUILayout.Button("Clear seed")) { PrematchVariantOverride.SetSeed(-1); seed = -1; }
            }
            EditorGUILayout.HelpBox(
                "A seed reproduces gestures, casting and warm-up choreography. Combined with a forced variant it " +
                "replays the same presentation every match. The production default leaves rotation history untouched.",
                MessageType.None);

            EditorGUILayout.Space();
            if (GUILayout.Button("Log selection state")) Debug.Log(PrematchVariantSelection.Describe());
            if (GUILayout.Button("Reset rotation memory"))
            {
                PrematchVariantSelection.ResetHistory();
                Debug.Log("Prematch variant rotation memory cleared.");
            }
            EditorGUILayout.LabelField(
                "Current: " + (forced >= 0 ? PrematchVariantCatalog.Get(forced).displayName : "Grand Opening (production default)") +
                "   Seed: " + (PrematchVariantOverride.RequestedSeed >= 0
                    ? PrematchVariantOverride.RequestedSeed.ToString(CultureInfo.InvariantCulture)
                    : "none"),
                EditorStyles.miniBoldLabel);
        }
    }
}

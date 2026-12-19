using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;

namespace ToduStudios.WaterPolo.Hub
{
    internal readonly struct PracticeAppearance
    {
        internal readonly GameObject Prefab;
        internal readonly int AthleteIndex, Primary, Accent, Cap, Number;
        internal readonly string AppearanceId;
        internal readonly AthleteKitColors Colors;
        internal readonly bool CapOn;

        internal PracticeAppearance(GameObject prefab, int athleteIndex, AthleteKitColors colors, bool capOn,
            int primary, int accent, int cap, int number, string appearanceId) =>
            (Prefab, AthleteIndex, Colors, CapOn, Primary, Accent, Cap, Number, AppearanceId) =
            (prefab, athleteIndex, colors, capOn, primary, accent, cap, number, appearanceId);
    }
}

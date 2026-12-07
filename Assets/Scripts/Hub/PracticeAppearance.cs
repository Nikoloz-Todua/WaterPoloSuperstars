using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;

namespace ToduStudios.WaterPolo.Hub
{
    internal readonly struct PracticeAppearance
    {
        internal readonly GameObject Prefab;
        internal readonly int AthleteIndex, Primary, Accent, Cap;
        internal readonly AthleteKitColors Colors;
        internal readonly bool CapOn;

        internal PracticeAppearance(GameObject prefab, int athleteIndex, AthleteKitColors colors, bool capOn,
            int primary, int accent, int cap) =>
            (Prefab, AthleteIndex, Colors, CapOn, Primary, Accent, Cap) =
            (prefab, athleteIndex, colors, capOn, primary, accent, cap);
    }
}

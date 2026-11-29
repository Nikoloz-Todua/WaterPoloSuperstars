using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    [CreateAssetMenu(menuName = "Water Polo/Coach Appearance")]
    public sealed class CoachAppearance : ScriptableObject
    {
        public string coachName;
        public GameObject model;
        public Material uniform;
    }
}

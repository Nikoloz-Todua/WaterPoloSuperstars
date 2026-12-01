using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    [CreateAssetMenu(menuName = "Water Polo/Athlete Appearance")]
    public sealed class AthleteAppearance : ScriptableObject
    {
        public string sourceIdentity;
        [Min(.1f)] public float heightMeters = 1.9f;
        public GameObject equippedModel;
        public Material skin;
        public bool integratedSwimwear;
        public AthleteKitStyle blue, white;
        public Sprite portrait;
    }
}

using System;
using UnityEngine;
using ToduStudios.WaterPolo.WaterVisuals;

namespace ToduStudios.WaterPolo.Hub
{
    public sealed class AthleteStudioCatalog : ScriptableObject
    {
        public enum Motion { Clip, Hold, Shoot, Pass, Receive, Fake, Steal, Keeper, Block }

        [Serializable]
        public struct Athlete
        {
            public string name;
            public GameObject prefab;
            public float height;
        }

        [Serializable]
        public struct Move
        {
            public string name;
            public AnimationClip clip;
            public AthleteHandPresentation.Pose hands;
            public AthleteLegPresentation.Motion legs;
            public Motion motion;
            public bool loop;
        }

        public Athlete[] athletes;
        public Move[] moves;
        public Mesh ballMesh;
        public Material ballMaterial;
    }
}

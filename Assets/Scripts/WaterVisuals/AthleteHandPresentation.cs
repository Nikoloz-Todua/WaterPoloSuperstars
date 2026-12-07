using System;
using System.Collections.Generic;
using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Supplies hand poses for legacy clips with incompatible default phalanx rotation.</summary>
    [DefaultExecutionOrder(175), DisallowMultipleComponent]
    public sealed class AthleteHandPresentation : MonoBehaviour
    {
        public enum Pose { Relaxed, Stroke, Open, Cupped, Authored }
        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField] AthleteBallGripCalibration ballGrip;
        readonly List<Joint> joints = new(30);
        AthleteSwimHands stroke;
        public Pose Mode { get; set; }

        public void Configure(SkinnedMeshRenderer renderer) => body = renderer;
        public void ConfigureBallGrip(string json) => ballGrip = JsonUtility.FromJson<AthleteBallGripCalibration>(json);
        internal AthleteBallGripCalibration.Hand RightBallGrip => ballGrip?.right;
        internal AthleteBallGripCalibration.Hand LeftBallGrip => ballGrip?.left;

        void Awake()
        {
            if (body == null) return;
            var animator = GetComponent<Animator>();
            stroke = new AthleteSwimHands(animator,
                TryGetComponent<AthleteStrokePresentation>(out var fitted) && fitted.AnatomicalWrist);
            var bones = body.bones;
            var bind = body.sharedMesh.bindposes;
            foreach (var side in new[] { "l", "r" })
            {
                var wrist = animator.GetBoneTransform(side == "l" ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
                var index = wrist.Find("index_01_" + side);
                var little = wrist.Find("pinky_01_" + side);
                var middle = wrist.Find("middle_01_" + side);
                var direction = middle.localPosition.normalized;
                var palm = Vector3.Cross(direction, index.localPosition - little.localPosition).normalized;
                var curl = wrist.TransformDirection(Vector3.Cross(direction, palm) * (side == "r" ? 1 : -1));
                foreach (var digit in new[] { "index", "middle", "ring", "pinky", "thumb" })
                {
                    var parent = wrist;
                    for (int part = 1; part <= 3; part++)
                    {
                        var bone = parent.Find($"{digit}_0{part}_{side}");
                        if (bone == null) break;
                        int b = Array.IndexOf(bones, bone), p = Array.IndexOf(bones, parent);
                        if (b >= 0 && p >= 0)
                            joints.Add(new Joint(bone, (bind[p] * bind[b].inverse).rotation,
                                parent.InverseTransformDirection(curl), digit == "thumb" ? .25f : part == 1 ? .7f : 1f));
                        parent = bone;
                    }
                }
            }
        }

        void LateUpdate()
        {
            if (Mode == Pose.Authored) return;
            float flex = Mode switch { Pose.Stroke => 3f, Pose.Open => 0f, Pose.Cupped => 13f, _ => 5f };
            foreach (var joint in joints)
                joint.Bone.localRotation = Quaternion.AngleAxis(flex * joint.Flex, joint.Axis) * joint.Bind;
            if (Mode == Pose.Stroke) stroke?.Apply(1f);
            else if (Mode == Pose.Open) stroke?.Apply(1f, 48f);
        }

        readonly struct Joint
        {
            public readonly Transform Bone;
            public readonly Quaternion Bind;
            public readonly Vector3 Axis;
            public readonly float Flex;

            public Joint(Transform bone, Quaternion bind, Vector3 axis, float flex) =>
                (Bone, Bind, Axis, Flex) = (bone, bind, axis, flex);
        }
    }

    [Serializable]
    internal sealed class AthleteBallGripCalibration
    {
        public Hand left, right;

        [Serializable]
        internal sealed class Hand
        {
            public Vector3 palm, surfacePalm;
            public bool hasSurfaceFit;
            public Vector3 palmNormal, fingerDirection, thumbSide;
            public Finger[] joints;
        }

        [Serializable]
        internal sealed class Finger
        {
            public string bone;
            public Quaternion rest;
            public Vector3 curlAxis, spreadAxis, clearancePoint;
            public float curl, spread, openSpread, surfaceCurl, surfaceSpread;
        }
    }
}

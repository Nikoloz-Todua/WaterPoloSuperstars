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
        Transform leftArm, rightArm, leftElbow, rightElbow;
        public Pose Mode { get; set; }

        public void Configure(SkinnedMeshRenderer renderer) => body = renderer;
        public void ConfigureBallGrip(string json) => ballGrip = JsonUtility.FromJson<AthleteBallGripCalibration>(json);
        internal AthleteBallGripCalibration.Hand RightBallGrip => ballGrip?.right;
        internal AthleteBallGripCalibration.Hand LeftBallGrip => ballGrip?.left;

        internal void UseFit(AthleteHandPresentation template)
        {
            ballGrip = template.ballGrip;
            if (isActiveAndEnabled) BindHands();
        }

        void Awake()
        {
            if (body == null) return;
            BindHands();
        }

        internal AthleteHandPresentation BindPresentationCopy(Animator actor, SkinnedMeshRenderer skin)
        {
            var copy = actor.gameObject.AddComponent<AthleteHandPresentation>();
            copy.enabled = false;
            copy.body = skin;
            copy.ballGrip = ballGrip;
            copy.BindHands();
            return copy;
        }

        void BindHands()
        {
            joints.Clear();
            var animator = GetComponent<Animator>();
            leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightElbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            stroke = new AthleteSwimHands(animator,
                TryGetComponent<AthleteStrokePresentation>(out var fitted) && fitted.AnatomicalWrist);
            var bones = body.bones;
            var bind = body.sharedMesh.bindposes;
            foreach (var side in new[] { "l", "r" })
            {
                var calibration = side == "r" ? RightBallGrip : LeftBallGrip;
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
                        {
                            var fit = calibration?.joints == null ? null :
                                Array.Find(calibration.joints, entry => entry.bone == bone.name);
                            float curve = digit switch { "thumb" => .20f, "index" => .64f, "ring" => 1.12f, "pinky" => 1.25f, _ => .92f };
                            float segment = part == 1 ? .70f : part == 2 ? 1f : .55f;
                            joints.Add(new Joint(bone, (bind[p] * bind[b].inverse).rotation,
                                parent.InverseTransformDirection(curl), segment * curve, fit, side == "r"));
                        }
                        parent = bone;
                    }
                }
            }
        }

        void LateUpdate() => ApplyPose(Mode);

        internal void ApplyPose(Pose mode)
        {
            if (mode == Pose.Authored) return;
            ApplyDigits(mode);
            if (mode == Pose.Stroke) stroke?.Apply(1f);
            else if (mode == Pose.Open) stroke?.Apply(1f, 40f);
        }

        internal void ApplyDigits(Pose mode, float weight = 1f)
        {
            float flex = mode switch { Pose.Open => 1f, Pose.Cupped => 10f, _ => 6f };
            float left = mode == Pose.Stroke ? StrokeFlex(leftArm, leftElbow) : flex;
            float right = mode == Pose.Stroke ? StrokeFlex(rightArm, rightElbow) : flex;
            float spread = mode switch { Pose.Open => .72f, Pose.Cupped => .40f, Pose.Stroke => .16f, _ => .25f };
            foreach (var joint in joints)
            {
                var rotation = Quaternion.AngleAxis((joint.Right ? right : left) * joint.Flex, joint.Axis) * joint.Bind;
                if (joint.Fit != null && joint.Fit.openSpread != 0f)
                    rotation = Quaternion.AngleAxis(spread * joint.Fit.openSpread, joint.Fit.spreadAxis) * rotation;
                joint.Bone.localRotation = weight >= 1f ? rotation :
                    Quaternion.Slerp(joint.Bone.localRotation, rotation, weight);
            }
        }

        // Relax each hand as that elbow clears the shoulder, lengthen it into the catch.
        static float StrokeFlex(Transform arm, Transform elbow) => arm && elbow ?
            Mathf.SmoothStep(2.2f, 8f, Mathf.InverseLerp(-.08f, .14f, elbow.position.y - arm.position.y)) : 2.5f;

        readonly struct Joint
        {
            public readonly Transform Bone;
            public readonly Quaternion Bind;
            public readonly Vector3 Axis;
            public readonly float Flex;
            public readonly AthleteBallGripCalibration.Finger Fit;

            public readonly bool Right;
            public Joint(Transform bone, Quaternion bind, Vector3 axis, float flex, AthleteBallGripCalibration.Finger fit, bool right) =>
                (Bone, Bind, Axis, Flex, Fit, Right) = (bone, fit?.rest ?? bind, fit?.curlAxis ?? axis, flex, fit, right);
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

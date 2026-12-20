using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Corrects free-stroke hand axes on the fitted pilot after Humanoid evaluation.</summary>
    public sealed class AthleteSwimHands
    {
        readonly Hand left, right;
        readonly bool trackForearm;

        public AthleteSwimHands(Animator rig, bool trackForearm = false)
        {
            this.trackForearm = trackForearm;
            left = new Hand(rig, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "l");
            right = new Hand(rig, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "r");
        }

        public void Apply(float weight, float maxBendDegrees = 19f)
        {
            if (weight < .001f) return;
            bool freeStroke = trackForearm && maxBendDegrees <= 19f;
            left.Apply(weight, maxBendDegrees, freeStroke);
            right.Apply(weight, maxBendDegrees, freeStroke);
        }

        readonly struct Hand
        {
            readonly Transform upper, elbow, wrist;
            readonly Vector3 finger;
            readonly Vector3 forearmPalm;
            readonly Quaternion frame;

            public Hand(Animator rig, HumanBodyBones shoulder, HumanBodyBones forearm, HumanBodyBones hand, string side)
            {
                upper = rig.GetBoneTransform(shoulder);
                elbow = rig.GetBoneTransform(forearm);
                wrist = rig.GetBoneTransform(hand);
                var middle = wrist?.Find("middle_01_" + side);
                var index = wrist?.Find("index_01_" + side);
                var little = wrist?.Find("pinky_01_" + side);
                finger = middle != null ? middle.localPosition.normalized : Vector3.zero;
                var thumbSide = index != null && little != null ? index.localPosition - little.localPosition : Vector3.zero;
                var palm = Vector3.Cross(finger, thumbSide) * (side == "l" ? 1f : -1f);
                frame = palm.sqrMagnitude > 1e-8f ? Quaternion.LookRotation(finger, palm) : Quaternion.identity;
                forearmPalm = elbow != null && wrist != null ? elbow.InverseTransformDirection(wrist.TransformDirection(frame * Vector3.up)) : Vector3.zero;
            }

            public void Apply(float weight, float maxBendDegrees, bool trackForearm)
            {
                if (upper == null || elbow == null || finger == Vector3.zero) return;
                var axis = (wrist.position - elbow.position).normalized;
                var current = wrist.rotation * frame;
                // Retain modest cupping, while rejecting the large Humanoid swing away from the forearm.
                float bendLimit = trackForearm ? Mathf.SmoothStep(11.5f, 15f,
                    Mathf.InverseLerp(-.08f, .12f, elbow.position.y - upper.position.y)) : maxBendDegrees;
                var direction = Vector3.RotateTowards(axis, current * Vector3.forward, bendLimit * Mathf.Deg2Rad, 0f);
                var sampledPalm = (Quaternion.FromToRotation(current * Vector3.forward, direction) * current) * Vector3.up;
                if (trackForearm)
                {
                    // The anatomical palm follows forearm pronation. Retain a bounded part
                    // of the authored roll without a branch at the signed-angle wrap.
                    var carried = Vector3.ProjectOnPlane(elbow.TransformDirection(forearmPalm), direction).normalized;
                    sampledPalm = (.64f * carried + .36f * sampledPalm).normalized;
                }
                else
                {
                    var elbowPlane = Vector3.Cross(axis, elbow.position - upper.position);
                    var inward = Vector3.ProjectOnPlane(Vector3.Cross(elbowPlane, axis), direction);
                    if (inward.sqrMagnitude > .0001f)
                    {
                        float bend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.03f, .10f, elbowPlane.magnitude));
                        float twist = Vector3.SignedAngle(inward, sampledPalm, direction);
                        sampledPalm = Quaternion.AngleAxis(-Mathf.Sin(twist * Mathf.Deg2Rad) * 33f * bend, direction) * sampledPalm;
                    }
                }
                var target = Quaternion.LookRotation(direction, sampledPalm) * Quaternion.Inverse(frame);
                wrist.rotation = Quaternion.Slerp(wrist.rotation, target, weight);
            }
        }
    }
}

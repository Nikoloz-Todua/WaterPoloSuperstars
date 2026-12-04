using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Corrects free-stroke hand axes on the fitted pilot after Humanoid evaluation.</summary>
    public sealed class AthleteSwimHands
    {
        readonly Hand left, right;

        public AthleteSwimHands(Animator rig)
        {
            left = new Hand(rig, HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, "l");
            right = new Hand(rig, HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, "r");
        }

        public void Apply(float weight, float maxBendDegrees = 19f)
        {
            if (weight < .001f) return;
            left.Apply(weight, maxBendDegrees);
            right.Apply(weight, maxBendDegrees);
        }

        readonly struct Hand
        {
            readonly Transform upper, elbow, wrist;
            readonly Vector3 finger;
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
            }

            public void Apply(float weight, float maxBendDegrees)
            {
                if (upper == null || elbow == null || finger == Vector3.zero) return;
                var axis = (wrist.position - elbow.position).normalized;
                var current = wrist.rotation * frame;
                // Retain modest cupping, while rejecting the large Humanoid swing away from the forearm.
                var direction = Vector3.RotateTowards(axis, current * Vector3.forward, maxBendDegrees * Mathf.Deg2Rad, 0f);
                var sampledPalm = (Quaternion.FromToRotation(current * Vector3.forward, direction) * current) * Vector3.up;
                var elbowPlane = Vector3.Cross(axis, elbow.position - upper.position);
                var inward = Vector3.ProjectOnPlane(Vector3.Cross(elbowPlane, axis), direction);
                if (inward.sqrMagnitude > .0001f)
                {
                    // Limit extreme palm roll using the bent arm's plane, with a soft fade near extension.
                    float bend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.03f, .10f, elbowPlane.magnitude));
                    float twist = Vector3.SignedAngle(inward, sampledPalm, direction);
                    // Use a continuous sinusoidal bias so a roll around 180 degrees cannot flip the wrist.
                    sampledPalm = Quaternion.AngleAxis(-Mathf.Sin(twist * Mathf.Deg2Rad) * 33f * bend, direction) * sampledPalm;
                }
                var target = Quaternion.LookRotation(direction, sampledPalm) * Quaternion.Inverse(frame);
                wrist.rotation = Quaternion.Slerp(wrist.rotation, target, weight);
            }
        }
    }
}

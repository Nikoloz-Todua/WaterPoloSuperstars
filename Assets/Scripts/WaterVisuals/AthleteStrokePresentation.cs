using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Fitted stroke clips and immersion shared by the arena and its ceremonies.</summary>
    [DisallowMultipleComponent]
    public sealed class AthleteStrokePresentation : MonoBehaviour
    {
        [SerializeField] RuntimeAnimatorController source, fitted;
        [SerializeField] AnimationClip fittedCrawl;
        [SerializeField, Min(0f)] float immersion = .026f;
        [SerializeField] bool anatomicalWrist;
        SwimGirdle girdle;
        internal bool AnatomicalWrist => anatomicalWrist;

        public void Configure(RuntimeAnimatorController original, RuntimeAnimatorController candidate, bool refineWrist = false) =>
            (source, fitted, anatomicalWrist) = (original, candidate, refineWrist);

        public void SetPrematchCrawl(AnimationClip clip) => fittedCrawl = clip;

        internal AnimationClip PrematchClip(AnimationClip clip) =>
            fittedCrawl != null && clip != null && clip.name == "WaterPoloFreestyle" ? fittedCrawl : clip;

        internal void Bind(Animator animator)
        {
            if (fitted != null && animator.runtimeAnimatorController == source)
                animator.runtimeAnimatorController = fitted;
            girdle = CreateGirdle(animator);
        }

        internal SwimGirdle CreateGirdle(Animator animator) => anatomicalWrist ? new SwimGirdle(animator) : null;

        internal void ApplySwimGirdle(Vector3 facing, float weight, bool inWater = false) => girdle?.Apply(facing, weight, inWater);

        internal sealed class SwimGirdle
        {
            readonly Transform spine, chest, upperChest, neck, head;
            readonly Transform leftCollar, rightCollar, leftArm, rightArm, leftElbow, rightElbow;

            internal SwimGirdle(Animator animator)
            {
                spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                chest = animator.GetBoneTransform(HumanBodyBones.Chest);
                upperChest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
                neck = animator.GetBoneTransform(HumanBodyBones.Neck);
                head = animator.GetBoneTransform(HumanBodyBones.Head);
                leftCollar = animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
                rightCollar = animator.GetBoneTransform(HumanBodyBones.RightShoulder);
                leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                rightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                leftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                rightElbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            }

            internal void Apply(Vector3 facing, float weight, bool inWater)
            {
                if (weight <= .001f || spine == null || chest == null || upperChest == null || neck == null ||
                    head == null || leftCollar == null || rightCollar == null || leftArm == null || rightArm == null ||
                    leftElbow == null || rightElbow == null) return;

                Vector3 left = (leftElbow.position - leftArm.position).normalized;
                Vector3 right = (rightElbow.position - rightArm.position).normalized;
                float leftReach = Vector3.Dot(left, facing);
                float rightReach = Vector3.Dot(right, facing);
                float reach = (rightReach - leftReach) * .5f * weight;
                float recovery = (right.y - left.y) * .5f * weight;
                var gaze = head.rotation;
                var leftStroke = leftArm.rotation;
                var rightStroke = rightArm.rotation;

                // Divide the stroke's roll and rotation across the thorax, then let the
                // clavicles carry the shoulders into reach. The upper-arm axes largely
                // retain the authored pull and recovery arc.
                Turn(spine, facing, 2.5f * recovery, 1.5f * reach);
                Turn(chest, facing, 4f * recovery, 2.5f * reach);
                Turn(upperChest, facing, 4f * recovery, 3.5f * reach);
                Turn(leftCollar, facing, -CollarLift(left.y) * weight, 5.8f * leftReach * weight);
                Turn(rightCollar, facing, CollarLift(right.y) * weight, -5.8f * rightReach * weight);
                leftArm.rotation = Quaternion.Slerp(leftArm.rotation, leftStroke, .82f);
                rightArm.rotation = Quaternion.Slerp(rightArm.rotation, rightStroke, .82f);

                Turn(neck, facing, -5.3f * recovery, -4.5f * reach);
                if (inWater)
                    gaze = Quaternion.AngleAxis(1.2f * weight, Vector3.Cross(Vector3.up, facing)) * gaze;
                head.rotation = Quaternion.Slerp(head.rotation, gaze, .76f * weight);
            }

            static void Turn(Transform joint, Vector3 facing, float roll, float yaw) =>
                joint.rotation = Quaternion.AngleAxis(roll, facing) *
                    Quaternion.AngleAxis(yaw, Vector3.up) * joint.rotation;

            static float CollarLift(float recovery) =>
                Mathf.SmoothStep(-1.2f, 5.4f, Mathf.InverseLerp(-.55f, .65f, recovery));
        }

        internal float WaterlineDrop(float movement) =>
            immersion * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, movement));
    }
}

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
        Transform upperBack, neck, head, leftCollar, rightCollar, leftArm, rightArm, leftElbow, rightElbow;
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
            if (!anatomicalWrist) return;
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            upperBack = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            leftCollar = animator.GetBoneTransform(HumanBodyBones.LeftShoulder);
            rightCollar = animator.GetBoneTransform(HumanBodyBones.RightShoulder);
            leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightElbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
        }

        internal void ApplySwimGirdle(Vector3 facing, float weight, bool inWater = false)
        {
            if (weight <= .001f || neck == null || head == null || leftCollar == null || rightCollar == null ||
                leftElbow == null || rightElbow == null) return;
            Vector3 up = Vector3.up;
            Vector3 leftStroke = (leftElbow.position - leftCollar.position).normalized;
            Vector3 rightStroke = (rightElbow.position - rightCollar.position).normalized;
            float leftReach = Vector3.Dot(leftStroke, facing);
            float rightReach = Vector3.Dot(rightStroke, facing);
            Quaternion gaze = head.rotation;
            float difference = rightReach - leftReach;
            float recovery = rightStroke.y - leftStroke.y;
            if (upperBack != null && leftArm != null && rightArm != null)
            {
                Quaternion left = leftArm.rotation;
                Quaternion right = rightArm.rotation;
                upperBack.rotation = Quaternion.AngleAxis((inWater ? 2.35f : 1.75f) * difference * weight, facing) *
                    Quaternion.AngleAxis(1.35f * recovery * weight, up) * upperBack.rotation;
                leftArm.rotation = Quaternion.Slerp(leftArm.rotation, left, .90f);
                rightArm.rotation = Quaternion.Slerp(rightArm.rotation, right, .90f);
            }
            RollCollar(leftCollar, leftStroke, leftReach, facing, -weight);
            RollCollar(rightCollar, rightStroke, rightReach, facing, weight);

            // Counter the upper-back roll while retaining the authored sightline.
            neck.rotation = Quaternion.AngleAxis(3.1f * difference * weight, up) *
                Quaternion.AngleAxis(-2.1f * recovery * weight, facing) * neck.rotation;
            if (inWater)
                gaze = Quaternion.AngleAxis(2f * weight, Vector3.Cross(up, facing)) * gaze;
            head.rotation = Quaternion.Slerp(head.rotation, gaze, .93f);
        }

        static void RollCollar(Transform collar, Vector3 stroke, float reach, Vector3 facing, float side)
        {
            float lift = Mathf.SmoothStep(-1.2f, 4.6f, Mathf.InverseLerp(-.55f, .62f, stroke.y));
            collar.rotation = Quaternion.AngleAxis(lift * side, facing) *
                Quaternion.AngleAxis(-4.8f * reach * side, Vector3.up) * collar.rotation;
        }

        internal float WaterlineDrop(float movement) =>
            immersion * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, movement));
    }
}

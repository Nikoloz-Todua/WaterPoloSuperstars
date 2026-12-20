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

        internal void ApplySwimGirdle(Vector3 facing, float weight, float sprint = 0f) =>
            girdle?.Apply(facing, weight, sprint);

        internal void ApplyTread(Vector3 facing, float weight) => girdle?.Tread(facing, weight);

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

            internal void Tread(Vector3 facing, float weight)
            {
                if (weight < .001f || !Ready) return;
                // Sculling alternates the load on the shoulder girdle, even in place.
                float lift = (rightElbow.position.y - rightArm.position.y -
                    leftElbow.position.y + leftArm.position.y) * weight;
                float roll = Mathf.Clamp(lift * 13f, -2.8f, 2.8f);
                Turn(upperChest, facing, roll, 0);
                Turn(leftCollar, facing, roll * .62f, 0);
                Turn(rightCollar, facing, roll * .62f, 0);
                Turn(neck, facing, -roll * .66f, 0);
            }

            bool Ready => spine && chest && upperChest && neck && head && leftCollar && rightCollar &&
                leftArm && rightArm && leftElbow && rightElbow;

            internal void Apply(Vector3 facing, float weight, float sprint)
            {
                if (weight <= .001f || !Ready) return;

                Vector3 left = (leftElbow.position - leftArm.position).normalized;
                Vector3 right = (rightElbow.position - rightArm.position).normalized;
                float leftReach = Vector3.Dot(left, facing);
                float rightReach = Vector3.Dot(right, facing);
                float drive = weight * Mathf.Lerp(1f, 1.22f, sprint);
                float reach = (rightReach - leftReach) * .5f * drive;
                float recovery = (right.y - left.y) * .5f * drive;
                var gaze = head.rotation;
                var leftStroke = leftArm.rotation;
                var rightStroke = rightArm.rotation;

                // A positive roll lifts the recovering right shoulder. Negative yaw
                // brings that shoulder forward as the elbow passes the ear.
                Turn(spine, facing, 2.8f * recovery, -.8f * reach);
                Turn(chest, facing, 5.2f * recovery, -1.6f * reach);
                Turn(upperChest, facing, 6f * recovery, -2.1f * reach);
                Turn(leftCollar, facing, -CollarLift(left.y, leftReach) * drive, 9f * leftReach * drive);
                Turn(rightCollar, facing, CollarLift(right.y, rightReach) * drive, -9f * rightReach * drive);
                // Move the socket, retaining the authored elbow plane and hand path.
                leftArm.rotation = Quaternion.Slerp(leftArm.rotation, leftStroke, .91f);
                rightArm.rotation = Quaternion.Slerp(rightArm.rotation, rightStroke, .91f);

                // The clip already stabilizes the head. Share the counter-roll
                // across the cervical chain and retain tactical gaze from Look.
                Turn(neck, facing, -7.3f * recovery, 1.4f * reach);
                float extension = weight * (1.1f + sprint * 1.8f) - recovery * recovery * 1.9f;
                head.rotation = Quaternion.AngleAxis(extension, Vector3.Cross(Vector3.up, facing)) *
                    Quaternion.Slerp(head.rotation, gaze, .42f);
            }

            static void Turn(Transform joint, Vector3 facing, float roll, float yaw) =>
                joint.rotation = Quaternion.AngleAxis(roll, facing) *
                    Quaternion.AngleAxis(yaw, Vector3.up) * joint.rotation;

            static float CollarLift(float recovery, float reach) =>
                Mathf.SmoothStep(-2.4f, 8.5f, Mathf.InverseLerp(-.55f, .65f, recovery)) +
                2f * Mathf.Max(0f, reach);
        }

        internal float WaterlineDrop(float movement) =>
            immersion * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, movement));
    }
}

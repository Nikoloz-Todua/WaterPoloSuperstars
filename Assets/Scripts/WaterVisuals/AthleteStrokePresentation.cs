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

        internal void CoverSwimShoulders(Vector3 facing, float weight, WaterInteractionEffects water) =>
            girdle?.CoverShoulders(facing, weight, water);

        internal bool TryReadWaveShoulders(out SwimWaveShoulders joints)
        {
            joints = girdle != null ? girdle.WaveShoulders : default;
            return joints.Frame == Time.frameCount && joints.Frame != 0;
        }

        internal readonly struct SwimWaveShoulders
        {
            internal readonly Vector3 Left, Right, LeftElbow, RightElbow;
            internal readonly int Frame;
            internal SwimWaveShoulders(Transform left, Transform right, Transform leftElbow, Transform rightElbow)
            {
                Left = left.position; Right = right.position;
                LeftElbow = leftElbow.position; RightElbow = rightElbow.position;
                Frame = Time.frameCount;
            }
        }

        internal sealed class SwimGirdle
        {
            readonly Transform spine, chest, upperChest, neck, head;
            readonly Transform leftCollar, rightCollar, leftArm, rightArm, leftElbow, rightElbow;
            readonly Transform leftWrist, rightWrist;
            internal SwimWaveShoulders WaveShoulders { get; private set; }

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
                leftWrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                rightWrist = animator.GetBoneTransform(HumanBodyBones.RightHand);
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

            // Cover the opposite deltoid/trapezius with the real pool surface.
            // The fitted rig supplies shoulder span and wrist reach for every body.
            // Retain the approved shoulder pressure inputs and final wrist positions.
            internal void CoverShoulders(Vector3 facing, float weight, WaterInteractionEffects water)
            {
                if (weight < .5f || !Ready || !leftWrist || !rightWrist) return;
                WaveShoulders = new SwimWaveShoulders(leftArm, rightArm, leftElbow, rightElbow);
                float recovery = (rightElbow.position - rightArm.position).normalized.y -
                    (leftElbow.position - leftArm.position).normalized.y;
                float phase = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.10f, .70f, Mathf.Abs(recovery)));
                if (phase < .001f) return;
                Transform low = recovery > 0f ? leftArm : rightArm;
                float span = Vector3.Distance(leftArm.position, rightArm.position);
                float desiredDepth = span * .19f;
                float clearance = low.position.y - water.VisualSurfaceHeight(low.position) + desiredDepth;
                float roll = Mathf.Clamp(Mathf.Atan2(Mathf.Max(0f, clearance), span * .5f) * Mathf.Rad2Deg, 0f, 13f)
                    * phase * weight * Mathf.Sign(recovery);
                if (Mathf.Abs(roll) < .05f) return;

                var left = new StrokeArm(leftArm, leftElbow, leftWrist);
                var right = new StrokeArm(rightArm, rightElbow, rightWrist);
                Quaternion chestRotation = upperChest.rotation;
                Quaternion neckRotation = neck.rotation;
                Quaternion gaze = head.rotation;
                // Straight arms may have little available reach. Reduce the roll
                // until both existing hand locations can still be reached.
                for (int attempt = 0; attempt < 3; attempt++)
                {
                    upperChest.rotation = Quaternion.AngleAxis(roll, facing) * chestRotation;
                    neck.rotation = neckRotation;
                    head.rotation = gaze;
                    if (left.CanReach && right.CanReach && left.Solve() && right.Solve()) return;
                    roll *= .5f;
                    upperChest.rotation = chestRotation;
                    neck.rotation = neckRotation;
                    head.rotation = gaze;
                    left.Restore(); right.Restore();
                }
            }

            readonly struct StrokeArm
            {
                readonly Transform arm, elbow, wrist;
                readonly Vector3 shoulder, bend, target;
                readonly Quaternion armRotation, elbowRotation, wristRotation;
                readonly float upperLength, lowerLength;

                internal StrokeArm(Transform arm, Transform elbow, Transform wrist)
                {
                    this.arm = arm; this.elbow = elbow; this.wrist = wrist;
                    shoulder = arm.position; bend = elbow.position; target = wrist.position;
                    armRotation = arm.rotation; elbowRotation = elbow.rotation; wristRotation = wrist.rotation;
                    upperLength = Vector3.Distance(shoulder, bend);
                    lowerLength = Vector3.Distance(bend, target);
                }

                internal bool CanReach
                {
                    get
                    {
                        float distance = Vector3.Distance(arm.position, target);
                        return distance <= upperLength + lowerLength && distance > Mathf.Abs(upperLength - lowerLength) + .001f;
                    }
                }

                internal bool Solve()
                {
                    Vector3 delta = target - arm.position;
                    float distance = delta.magnitude;
                    Vector3 axis = delta / distance;
                    Vector3 pole = Vector3.ProjectOnPlane(bend - arm.position, axis).normalized;
                    if (pole == Vector3.zero) return false;
                    float along = (upperLength * upperLength - lowerLength * lowerLength + distance * distance) / (2f * distance);
                    Vector3 direction = axis * along + pole * Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
                    arm.rotation = Quaternion.FromToRotation(bend - shoulder, direction) * armRotation;
                    elbow.rotation = Quaternion.FromToRotation(target - bend, target - elbow.position) * elbowRotation;
                    wrist.rotation = wristRotation;
                    return (wrist.position - target).sqrMagnitude <= .000001f;
                }

                internal void Restore()
                {
                    arm.rotation = armRotation; elbow.rotation = elbowRotation; wrist.rotation = wristRotation;
                }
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

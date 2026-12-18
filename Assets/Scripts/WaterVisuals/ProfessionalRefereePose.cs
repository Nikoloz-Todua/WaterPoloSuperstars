using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>In-place deck gait and signals for the existing event-driven official.</summary>
    [RequireComponent(typeof(Animator))]
    public sealed class ProfessionalRefereePose : MonoBehaviour
    {
        [SerializeField] AnimationClip walking;
        Animator animator;
        PlayableGraph graph;
        AnimationClipPlayable gait, idle;
        AnimationMixerPlayable blend;
        AnimationClip deckWalk, deckStand;
        Transform[] bones;
        Vector3[] positions;
        Quaternion[] rotations;
        Transform leftArm, leftElbow, leftHand, rightArm, rightElbow, rightHand, head, chest, neck, leftFoot, rightFoot;
        Quaternion modelFacing, bodyHeading;
        DeckFootPlacement footPlacement;
        CeremonyPalm leftPalm, rightPalm;
        float stride, gazeYaw, gazePitch, walkWeight, turnWeight, idleTime;
        Vector3 headLocalForward;
        RefereeSignal lastSignal;
        float signalAge;
        internal float CeremonyStep {get;set;} = -1f;
        float PoseStep => CeremonyStep<0f ? Time.deltaTime : CeremonyStep;
        internal CeremonyPalm CeremonyHand => rightPalm;
        internal void SetCeremonyPhase(float phase) => stride = phase;
        public Vector3 HeadLookDirection => head != null ? head.TransformDirection(headLocalForward) : transform.forward;

        void Awake()
        {
            animator = GetComponent<Animator>();
            deckWalk = DeckMotion.Walk != null ? DeckMotion.Walk : walking;
            deckStand = DeckMotion.Stand;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            modelFacing = transform.localRotation;
            bones = transform.GetComponentsInChildren<Transform>(true);
            positions = new Vector3[bones.Length];
            rotations = new Quaternion[bones.Length];
            for (int i = 0; i < bones.Length; i++)
            {
                positions[i] = bones[i].localPosition;
                rotations[i] = bones[i].localRotation;
            }
            leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            leftHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            rightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            rightElbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            rightHand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            leftPalm = new CeremonyPalm(leftArm, leftElbow, leftHand, true);
            rightPalm = new CeremonyPalm(rightArm, rightElbow, rightHand, false);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            if (head != null) headLocalForward = head.InverseTransformDirection(transform.forward);
            chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ??
                animator.GetBoneTransform(HumanBodyBones.Chest);
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            footPlacement = new DeckFootPlacement(animator.GetBoneTransform, transform,
                .073f * transform.lossyScale.y, .019f * transform.lossyScale.y);
            Stand();
        }

        public void Stand()
        {
            RestoreRest();
            transform.localRotation = modelFacing;
            bodyHeading = transform.rotation;
            walkWeight = turnWeight = 0f;
            RelaxArms();
        }

        void RelaxArms()
        {
            Vector3 down = -transform.up;
            Point(leftArm, leftElbow, down - .11f * transform.right);
            Point(rightArm, rightElbow, down + .11f * transform.right);
            Point(leftElbow, leftHand, down + .14f * transform.forward);
            Point(rightElbow, rightHand, down + .14f * transform.forward);
        }

        public bool FacesTravel(float direction) =>
            Vector3.Dot(bodyHeading * Vector3.forward, Vector3.forward * direction) >= .95f;

        public void AnimateMatchOfficial(float travelled, float travelDirection, float deck,
            Vector3 observation, RefereePoseCue cue)
        {
            RestoreRest();
            Vector3 facing = Mathf.Abs(travelDirection) > .5f ? Vector3.forward * travelDirection :
                Vector3.ProjectOnPlane(observation - transform.position, Vector3.up);
            Quaternion previousHeading = bodyHeading;
            if (facing.sqrMagnitude > .01f)
                bodyHeading = Quaternion.RotateTowards(bodyHeading, Quaternion.LookRotation(facing), PoseStep * 210f);
            transform.rotation = bodyHeading;

            var feet = new Vector3(transform.position.x, deck, transform.position.z);
            float strideLength = DeckMotion.Stride * transform.lossyScale.y;
            if (deckWalk != null && deckStand != null)
            {
                float step = Mathf.Max(.001f, PoseStep);
                float speed = Mathf.Abs(travelled) / step;
                float turn = Quaternion.Angle(previousHeading, bodyHeading);
                float slow = 1f - Mathf.InverseLerp(.07f, .28f, speed);
                float pivot = slow * Mathf.InverseLerp(12f, 105f, turn / step);
                turnWeight = Mathf.MoveTowards(turnWeight, pivot, PoseStep * (pivot > turnWeight ? 7f : 4.8f));
                float weight = Mathf.Max(Mathf.InverseLerp(.025f, .52f, speed), turnWeight * .52f);
                float distance = Mathf.Abs(travelled) + turn * Mathf.Deg2Rad * .18f * slow;
                strideLength *= Mathf.Lerp(1f, .55f, turnWeight);
                walkWeight = Mathf.MoveTowards(walkWeight, weight, PoseStep * (weight > walkWeight ? 6f : 5f));
                SampleWalk(distance, strideLength, false, walkWeight);
                Vector3 travel = Vector3.Lerp(Vector3.forward * travelDirection, transform.forward, turnWeight);
                footPlacement.Apply(transform, feet, travel, stride, strideLength, walkWeight);
            }
            else if (deckWalk != null && Mathf.Abs(travelled) > .0002f)
                SampleWalk(Mathf.Abs(travelled), strideLength);
            else
            {
                footPlacement.Apply(transform, feet, transform.forward, stride, strideLength, 0f);
                RelaxArms();
            }

            Observe(observation);
            if (cue.Signal != RefereeSignal.None) SignalCue(cue);
        }

        void Observe(Vector3 target)
        {
            if (head == null) return;
            Vector3 look = target - head.position;
            Vector3 flat = Vector3.ProjectOnPlane(look, Vector3.up);
            if (flat.sqrMagnitude < .01f) return;
            float yaw = Vector3.SignedAngle(transform.forward, flat, Vector3.up);
            float pitch = Mathf.Atan2(-look.y, flat.magnitude) * Mathf.Rad2Deg;
            gazeYaw = Mathf.MoveTowards(gazeYaw, Mathf.Clamp(yaw, -96f, 96f), 240f * PoseStep);
            gazePitch = Mathf.MoveTowards(gazePitch, Mathf.Clamp(pitch, -17f, 18f), 150f * PoseStep);
            if (chest != null) chest.rotation = Quaternion.AngleAxis(gazeYaw * .35f, Vector3.up) * chest.rotation;
            if (neck != null) neck.rotation = Quaternion.AngleAxis(gazeYaw * .18f, Vector3.up) * neck.rotation;
            float headYaw = gazeYaw * (1f - (chest != null ? .35f : 0f) - (neck != null ? .18f : 0f));
            head.rotation = Quaternion.AngleAxis(gazePitch, Quaternion.AngleAxis(gazeYaw, Vector3.up) * transform.right) *
                Quaternion.AngleAxis(headYaw, Vector3.up) * head.rotation;
        }

        void SignalCue(RefereePoseCue cue)
        {
            float age = cue.Age;
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(Mathf.InverseLerp(0f, .11f, age),
                Mathf.InverseLerp(0f, .16f, cue.Duration - age)));
            Vector3 rightAtMark = cue.Point - rightArm.position;
            switch (cue.Signal)
            {
                // World Aquatics Part Six Appendix 2, figures A, B, D, H, I and O.
                case RefereeSignal.Start:
                    float lower = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .66f, age));
                    SignalArm(rightArm, rightElbow, rightHand, Vector3.Slerp(Vector3.up,
                        rightAtMark.normalized, lower), weight);
                    break;
                case RefereeSignal.Goal:
                    SignalArm(rightArm, rightElbow, rightHand, rightAtMark, weight);
                    break;
                case RefereeSignal.Exclusion:
                    Vector3 exit = Vector3.ProjectOnPlane(cue.Boundary - cue.Point, Vector3.up).normalized;
                    float sweep = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.27f, .56f, age));
                    float hold = cue.Contact == IllegalContact.Hold ? Mathf.SmoothStep(0f, 1f,
                        Mathf.InverseLerp(.72f, .92f, age)) * (1f - Mathf.InverseLerp(1.10f, 1.25f, age)) : 0f;
                    if (age >= 1.25f && cue.CapNumber is > 0 and <= 15 && age < 1.88f)
                    {
                        ShowCapNumber(cue.CapNumber, weight * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1.25f, 1.43f, age)));
                        break;
                    }
                    if (age >= 1.25f)
                    {
                        SignalDirection(cue, weight * Mathf.InverseLerp(1.85f, 2.02f, age));
                        break;
                    }
                    SignalArm(rightArm, rightElbow, rightHand, Vector3.Slerp(rightAtMark.normalized,
                        (exit * .62f + Vector3.up).normalized, sweep), weight * (1f - hold));
                    if (hold > 0f)
                    {
                        Vector3 across = chest != null ? chest.position : head.position - transform.up * .28f;
                        Reach(rightArm, rightElbow, rightHand, across + transform.forward * .27f -
                            transform.right * .15f - transform.up * .08f, weight * hold);
                        Reach(leftArm, leftElbow, leftHand, rightHand.position + transform.right * .065f, weight * hold);
                    }
                    break;
                case RefereeSignal.Reentry:
                    float beckon = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.15f, .67f, age));
                    Vector3 infield = Vector3.ProjectOnPlane(cue.Direction, Vector3.up).normalized;
                    SignalArm(rightArm, rightElbow, rightHand, Vector3.Slerp(rightAtMark.normalized,
                        (infield + Vector3.up * .38f).normalized, beckon), weight);
                    break;
                case RefereeSignal.Penalty:
                    if (age < .43f || cue.CapNumber is <= 0 or > 15)
                    {
                        SignalArm(leftArm, leftElbow, leftHand, Vector3.up + transform.forward * .08f, weight);
                        leftPalm.ShowDigits(5, weight);
                    }
                    else ShowCapNumber(cue.CapNumber, weight * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.43f, .58f, age)));
                    break;
                case RefereeSignal.Foul:
                    if (cue.Contact == IllegalContact.Push && age < .43f)
                    {
                        float push = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.04f, .31f, age));
                        Vector3 reach = transform.forward * Mathf.Lerp(.23f, .54f, push) - transform.up * .15f;
                        Reach(leftArm, leftElbow, leftHand, leftArm.position + reach - transform.right * .12f, weight);
                        Reach(rightArm, rightElbow, rightHand, rightArm.position + reach + transform.right * .12f, weight);
                        break;
                    }
                    SignalDirection(cue, weight);
                    break;
                case RefereeSignal.Restart:
                    SignalDirection(cue, weight);
                    break;
            }
        }

        void ShowCapNumber(int cap, float weight)
        {
            int first = cap >= 10 ? 0 : Mathf.Min(cap, 5);
            Vector3 pose = transform.forward * .26f + transform.up * .13f;
            var rightTarget = rightArm.position + pose + transform.right * .11f;
            rightPalm.Align(rightTarget, transform.forward, transform.up, transform.right - transform.up, weight, .54f);
            rightPalm.ShowDigits(first, weight);
            if (cap <= 5 || cap == 10) return;
            int second = cap > 10 ? cap - 10 : cap - 5;
            var leftTarget = leftArm.position + pose - transform.right * .11f;
            leftPalm.Align(leftTarget, transform.forward, transform.up, -transform.right - transform.up, weight, .54f);
            leftPalm.ShowDigits(second, weight);
        }

        void SignalDirection(RefereePoseCue cue, float weight)
        {
            // Choose the shoulder offering the cleanest path parallel to the sideline.
            Vector3 attack = Vector3.ProjectOnPlane(cue.Direction, Vector3.up);
            if (attack.sqrMagnitude < .01f) return;
            if (Vector3.Dot(rightArm.position - leftArm.position, attack) >= 0f)
            {
                SignalArm(rightArm, rightElbow, rightHand, attack, weight);
                SignalArm(leftArm, leftElbow, leftHand, cue.Point - leftArm.position, weight);
            }
            else
            {
                SignalArm(leftArm, leftElbow, leftHand, attack, weight);
                SignalArm(rightArm, rightElbow, rightHand, cue.Point - rightArm.position, weight);
            }
        }

        public void Animate(float speed, RefereeSignal signal, Vector3 point, Vector3 attack, bool restartSweep)
        {
            if (signal != lastSignal)
            {
                signalAge = 0f;
                lastSignal = signal;
            }
            else signalAge += PoseStep;

            if (signal == RefereeSignal.None && Mathf.Abs(speed) > .16f)
            {
                Walk(speed);
                return;
            }

            Stand();
            if (signal == RefereeSignal.None) return;
            if (signalAge < .29f)
            {
                Reach(rightArm, rightElbow, rightHand, head.position + transform.forward * .085f -
                    transform.right * .015f + transform.up * .027f);
                return;
            }

            Vector3 toward = (point - rightArm.position).normalized;
            switch (signal)
            {
                case RefereeSignal.Goal:
                    SignalArm(rightArm, rightElbow, rightHand, toward);
                    break;
                case RefereeSignal.Exclusion:
                    Vector3 outside = Vector3.ProjectOnPlane(transform.position - point, Vector3.up).normalized;
                    Vector3 sweep = Vector3.Slerp(toward, outside + transform.up * .17f, Mathf.InverseLerp(.47f, .85f, signalAge));
                    SignalArm(rightArm, rightElbow, rightHand, sweep);
                    break;
                case RefereeSignal.Penalty:
                    SignalArm(rightArm, rightElbow, rightHand, transform.up + transform.forward * .25f);
                    break;
                case RefereeSignal.Restart when restartSweep:
                    SignalArm(rightArm, rightElbow, rightHand, Vector3.Slerp(transform.up, toward, Mathf.InverseLerp(.55f, 1.08f, signalAge)));
                    break;
                case RefereeSignal.Foul:
                case RefereeSignal.Restart:
                    if (attack.sqrMagnitude > .01f) SignalArm(leftArm, leftElbow, leftHand, attack);
                    SignalArm(rightArm, rightElbow, rightHand, toward);
                    break;
            }
        }

        void Walk(float speed)
        {
            Quaternion previousFacing = transform.rotation;
            RestoreRest();
            // Recovery path for the Milestone 29 presentation.
            Quaternion target = Quaternion.LookRotation(Vector3.forward * Mathf.Sign(speed));
            transform.rotation = Quaternion.Slerp(previousFacing, target, 1f - Mathf.Exp(-14f * PoseStep));
            if (deckWalk != null) SampleWalk(Mathf.Abs(speed) * PoseStep, DeckMotion.Stride);
            float deck = transform.parent.position.y;
            float sole = Mathf.Min(leftFoot.position.y, rightFoot.position.y) - .073f * transform.lossyScale.y;
            transform.position += Vector3.up * Mathf.Clamp(deck - sole, -.12f, .12f);
        }

        void SampleWalk(float distance, float strideDistance, bool useFootIK = true, float movement = 1f)
        {
            if (!graph.IsValid())
            {
                graph = PlayableGraph.Create("Official deck gait");
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                gait = AnimationClipPlayable.Create(graph, deckWalk);
                var output = AnimationPlayableOutput.Create(graph, "Deck walking", animator);
                if (deckStand != null)
                {
                    idle = AnimationClipPlayable.Create(graph, deckStand);
                    idle.SetApplyFootIK(false);
                    blend = AnimationMixerPlayable.Create(graph, 2);
                    graph.Connect(idle, 0, blend, 0);
                    graph.Connect(gait, 0, blend, 1);
                    output.SetSourcePlayable(blend);
                }
                else output.SetSourcePlayable(gait);
                graph.Play();
            }
            gait.SetApplyFootIK(useFootIK);
            stride = Mathf.Repeat(stride + distance / strideDistance, 1f);
            gait.SetTime(stride * deckWalk.length);
            if (deckStand != null)
            {
                idleTime = Mathf.Repeat(idleTime + PoseStep, deckStand.length);
                idle.SetTime(idleTime);
                blend.SetInputWeight(0, 1f - movement);
                blend.SetInputWeight(1, movement);
            }
            graph.Evaluate(0f);
        }

        void RestoreRest()
        {
            if (bones == null) return;
            for (int i = 0; i < bones.Length; i++)
                bones[i].SetLocalPositionAndRotation(positions[i], rotations[i]);
        }

        static void SignalArm(Transform arm, Transform elbow, Transform hand, Vector3 direction, float weight = 1f)
        {
            Point(arm, elbow, direction, weight);
            Point(elbow, hand, direction, weight);
        }

        static void Point(Transform joint, Transform next, Vector3 direction, float weight = 1f)
        {
            Vector3 current = next.position - joint.position;
            if (current.sqrMagnitude > .00001f && direction.sqrMagnitude > .00001f)
                joint.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(current, direction), weight) *
                    joint.rotation;
        }

        void Reach(Transform arm, Transform elbow, Transform hand, Vector3 target, float weight = 1f)
        {
            float a = Vector3.Distance(arm.position, elbow.position);
            float b = Vector3.Distance(elbow.position, hand.position);
            Vector3 direction = (target - arm.position).normalized;
            float distance = Mathf.Clamp(Vector3.Distance(target, arm.position), Mathf.Abs(a-b)+.005f, a+b-.005f);
            float along = (a*a - b*b + distance*distance) / (2f*distance);
            Vector3 bendSide = arm == rightArm ? transform.right : -transform.right;
            Vector3 bend = Vector3.ProjectOnPlane(bendSide - transform.up * .35f, direction).normalized;
            Vector3 joint = arm.position + direction * along + bend * Mathf.Sqrt(Mathf.Max(0f, a*a-along*along));
            Point(arm, elbow, joint - arm.position, weight);
            Point(elbow, hand, target - elbow.position, weight);
        }

        void OnDestroy()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}

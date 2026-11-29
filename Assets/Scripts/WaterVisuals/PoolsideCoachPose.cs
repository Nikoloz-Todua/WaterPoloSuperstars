using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    // Both Actions use the same manually sampled deck motion as the ceremony athletes.
    internal sealed class PoolsideCoachPose
    {
        readonly Transform root, head, chest, shoulder, elbow, hand;
        readonly DeckFootPlacement feet;
        readonly PlayableGraph graph;
        readonly AnimationMixerPlayable mixer;
        readonly AnimationClipPlayable idle, walk;
        readonly float idleOffset;
        float phase, blend, yaw;

        public PoolsideCoachPose(Transform root, Animator animator, int variation)
        {
            this.root = root;
            idleOffset = variation * 1.31f;
            phase = variation * .43f;
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest);
            shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            elbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            hand = animator.GetBoneTransform(HumanBodyBones.RightHand);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            feet = new DeckFootPlacement(animator.GetBoneTransform, animator.transform, .095f, .033f);
            graph = PlayableGraph.Create("Coach deck motion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            idle = AnimationClipPlayable.Create(graph, DeckMotion.Stand);
            walk = AnimationClipPlayable.Create(graph, DeckMotion.Walk);
            idle.SetApplyFootIK(false);
            walk.SetApplyFootIK(false);
            graph.Connect(idle, 0, mixer, 0);
            graph.Connect(walk, 0, mixer, 1);
            AnimationPlayableOutput.Create(graph, "Coach Humanoid", animator).SetSourcePlayable(mixer);
            graph.Play();
        }

        public void Sample(Vector3 point, Vector3 travel, Vector3 forward, Vector3 look, float time, float delta, float instruction)
        {
            root.SetPositionAndRotation(point, Quaternion.LookRotation(forward));
            float speed = delta > 0.0001f ? travel.magnitude / delta : 0f;
            blend = Mathf.MoveTowards(blend, Mathf.InverseLerp(.04f, .86f, speed), delta * 4.8f);
            float stride = Mathf.Lerp(.57f, 1.22f, Mathf.InverseLerp(.2f, 1.35f, speed));
            phase = Mathf.Repeat(phase + travel.magnitude / stride, 1f);
            idle.SetTime(Mathf.Repeat(time * (.85f + idleOffset * .07f) + idleOffset, DeckMotion.Stand.length));
            walk.SetTime(phase * DeckMotion.Walk.length);
            mixer.SetInputWeight(0, 1f - blend);
            mixer.SetInputWeight(1, blend);
            graph.Evaluate(0f);
            feet.Apply(root, point, travel, phase, stride, blend);

            Vector3 toward = Vector3.ProjectOnPlane(look - root.position, Vector3.up);
            if (toward.sqrMagnitude > .01f)
                yaw = Mathf.MoveTowards(yaw, Mathf.Clamp(Vector3.SignedAngle(root.forward, toward, Vector3.up), -46f, 46f), delta * 58f);
            chest.rotation = Quaternion.AngleAxis(yaw * .22f, Vector3.up) * chest.rotation;
            head.rotation = Quaternion.AngleAxis(yaw * .68f, Vector3.up) * head.rotation;

            if (instruction <= 0f) return;
            Vector3 direction = (root.forward * .85f + root.right * .23f - root.up * .36f).normalized;
            Aim(shoulder, elbow, direction - root.up * .24f, instruction);
            Aim(elbow, hand, direction + root.up * .12f, instruction);
        }

        static void Aim(Transform joint, Transform next, Vector3 direction, float weight)
        {
            Quaternion turn = Quaternion.FromToRotation(next.position - joint.position, direction);
            joint.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * joint.rotation;
        }

        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}

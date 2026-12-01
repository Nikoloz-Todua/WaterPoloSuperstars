using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    public sealed class NextGenerationAthleteReview : MonoBehaviour
    {
        public RiggedSwimmerVisual original, pilot;
        public AnimationClip[] motions;
        public int CurrentMotion { get; private set; }
        public float MotionTime => graph.IsValid() ? (float)pilotMotion.GetTime() : 0f;
        public bool Paused { get; set; }
        public int View { get; set; }

        PlayableGraph graph;
        AnimationClipPlayable pilotMotion;
        AthleteEquipment equipment;

        void Start()
        {
            equipment = pilot.GetComponent<AthleteEquipment>();
            SetMotion(0);
        }

        public void SetMotion(int index)
        {
            if (motions.Length == 0) return;
            if (graph.IsValid()) graph.Destroy();
            CurrentMotion = (index + motions.Length) % motions.Length;
            graph = PlayableGraph.Create("Production athlete clip comparison");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            var clip = motions[CurrentMotion];
            Bind(original, clip);
            pilotMotion = Bind(pilot, clip);
            graph.Play();
            graph.Evaluate(0f);
        }

        AnimationClipPlayable Bind(RiggedSwimmerVisual actor, AnimationClip clip)
        {
            actor.enabled = false;
            var animator = actor.GetComponent<Animator>();
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var motion = AnimationClipPlayable.Create(graph, clip);
            motion.SetApplyFootIK(false);
            AnimationPlayableOutput.Create(graph, actor.name, animator).SetSourcePlayable(motion);
            return motion;
        }

        void LateUpdate()
        {
            var input = Keyboard.current;
            if (input != null)
            {
                if (input.leftArrowKey.wasPressedThisFrame) SetMotion(CurrentMotion - 1);
                if (input.rightArrowKey.wasPressedThisFrame) SetMotion(CurrentMotion + 1);
                if (input.spaceKey.wasPressedThisFrame) Paused = !Paused;
                if (input.digit1Key.wasPressedThisFrame) View = 0;
                if (input.digit2Key.wasPressedThisFrame) View = 1;
                if (input.digit3Key.wasPressedThisFrame) View = 2;
                if (input.digit4Key.wasPressedThisFrame) View = 3;
                if (input.digit5Key.wasPressedThisFrame) View = 4;
                if (input.digit6Key.wasPressedThisFrame) View = 5;
                if (input.hKey.wasPressedThisFrame) equipment.SetCapWorn(!equipment.CapWorn);
                if (input.tKey.wasPressedThisFrame) equipment.SwapPreviewTeam();
            }
            if (graph.IsValid() && !Paused)
            {
                var clip = motions[CurrentMotion];
                if (MotionTime >= clip.length)
                {
                    SetMotion(CurrentMotion);
                }
                graph.Evaluate(Time.deltaTime);
            }

            Transform head = pilot.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head);
            Transform hips = pilot.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Hips);
            Transform hand = pilot.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.RightHand);
            Vector3 focus = hips.position + Vector3.up * .08f;
            Vector3 offset;
            switch (View)
            {
                case 1: offset = new Vector3(0f, .14f, -3.85f); break;
                case 2: offset = new Vector3(3.85f, .12f, 0f); break;
                case 3: focus = head.position + Vector3.up * .14f; offset = new Vector3(.30f, .036f, .76f); break;
                case 4: focus = hand.position; offset = new Vector3(.24f, .14f, .55f); break;
                case 5: focus = hips.position + Vector3.up * .03f; offset = new Vector3(.14f, .095f, 1.08f); break;
                default:
                    focus.x = (original.transform.position.x + pilot.transform.position.x) * .5f;
                    offset = new Vector3(0f, .18f, 5.25f);
                    break;
            }
            transform.SetPositionAndRotation(focus + offset, Quaternion.LookRotation(-offset));
        }

        void OnDisable()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}

using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Opt-in clips and immersion for the fitted Studio athlete.</summary>
    [DisallowMultipleComponent]
    public sealed class AthleteStrokePresentation : MonoBehaviour
    {
        [SerializeField] RuntimeAnimatorController source, fitted;
        [SerializeField, Min(0f)] float immersion = .026f;
        [SerializeField] bool anatomicalWrist;
        internal bool AnatomicalWrist => anatomicalWrist;

        public void Configure(RuntimeAnimatorController original, RuntimeAnimatorController candidate, bool refineWrist = false) =>
            (source, fitted, anatomicalWrist) = (original, candidate, refineWrist);

        internal void Bind(Animator animator)
        {
            if (fitted != null && animator.runtimeAnimatorController == source)
                animator.runtimeAnimatorController = fitted;
        }

        internal float WaterlineDrop(float movement) =>
            immersion * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, movement));
    }
}

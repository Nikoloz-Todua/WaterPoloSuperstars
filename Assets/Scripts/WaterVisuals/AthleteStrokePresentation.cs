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
        }

        internal float WaterlineDrop(float movement) =>
            immersion * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.55f, 1f, movement));
    }
}

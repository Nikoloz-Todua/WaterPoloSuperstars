using System;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    [Serializable]
    internal sealed class ProgressiveFakeTuning
    {
        [SerializeField, Min(.1f)] private float buildSeconds = 3.05f;
        [SerializeField, Min(.1f)] private float fullEffortSeconds = 1.85f;
        [SerializeField, Min(.1f)] private float reductionSeconds = .57f;
        [SerializeField, Min(.1f)] private float controlledRecoverySeconds = 1.05f;
        [SerializeField, Min(.1f)] private float releaseRecoverySeconds = 2.2f;
        [SerializeField, Range(1f, 1.8f)] private float maximumCadence = 1.58f;
        [SerializeField, Range(1f, 1.45f)] private float maximumSpan = 1.30f;
        [SerializeField, Range(0f, .3f)] private float controlledStaminaRate = .014f;
        [SerializeField, Range(0f, .3f)] private float aggressiveStaminaRate = .144f;

        internal float BuildSeconds => Mathf.Max(.1f, buildSeconds);
        internal float FullEffortSeconds => Mathf.Max(.1f, fullEffortSeconds);
        internal float ReductionSeconds => Mathf.Max(.1f, reductionSeconds);
        internal float ControlledRecoverySeconds => Mathf.Max(.1f, controlledRecoverySeconds);
        internal float ReleaseRecoverySeconds => Mathf.Max(.1f, releaseRecoverySeconds);
        internal float Cadence(float intensity) => Mathf.Lerp(1f, maximumCadence, intensity);
        internal float Span(float intensity) => Mathf.Lerp(1f, maximumSpan, intensity);
        internal float StaminaRate(float intensity) =>
            Mathf.Lerp(controlledStaminaRate, Mathf.Max(controlledStaminaRate, aggressiveStaminaRate), intensity * intensity);
    }

    internal struct ProgressiveFake
    {
        internal float Intensity { get; private set; }
        internal float Fatigue { get; private set; }
        internal bool Recovering { get; private set; }

        internal void Advance(ProgressiveFakeTuning tuning, float dt, float stamina, bool performing, bool sustaining)
        {
            if (!sustaining || Recovering)
            {
                Intensity = Mathf.MoveTowards(Intensity, 0f, dt / tuning.ReductionSeconds);
                if (!performing || Recovering && Intensity <= .055f)
                {
                    float seconds = performing ? tuning.ControlledRecoverySeconds : tuning.ReleaseRecoverySeconds;
                    Fatigue = Mathf.MoveTowards(Fatigue, 0f, dt / seconds);
                    if (Fatigue <= .14f && Intensity <= .055f) Recovering = false;
                }
                return;
            }

            float available = Mathf.InverseLerp(.10f, .58f, stamina);
            float duration = available < Intensity ? tuning.ReductionSeconds : tuning.BuildSeconds;
            Intensity = Mathf.MoveTowards(Intensity, available, dt / duration);
            Fatigue = Mathf.Clamp01(Fatigue + Intensity * Intensity * Intensity * dt / tuning.FullEffortSeconds);
            if (Fatigue >= 1f) Recovering = true;
        }
    }
}

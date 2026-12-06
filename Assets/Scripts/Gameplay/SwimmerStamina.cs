using UnityEngine;

namespace ToduStudios.WaterPolo
{
    /// <summary>Shared fatigue rules; the motor advances this once per live physics step for human and AI alike.</summary>
    [DisallowMultipleComponent]
    public sealed class SwimmerStamina : MonoBehaviour
    {
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private bool sprintAllowed = true;
        [SerializeField, Range(1f,2f)] private float sprintMultiplier = 1.5f;
        [SerializeField, Min(1f)] private float sprintAccelerationMultiplier = 1.25f;
        [SerializeField, Min(0f)] private float drainPerSecond = 0.16f;
        [SerializeField, Min(0f)] private float restRecoveryPerSecond = 0.12f;
        [SerializeField, Min(0f)] private float swimRecoveryPerSecond = 0.06f;
        [SerializeField, Range(0.01f,1f)] private float restartThreshold = 0.25f;
        private bool requested,exhausted;
        private SwimmerCombatActions combat;
        public float Value { get; private set; } = 1f;
        public bool IsSprinting { get; private set; }
        public bool SprintAllowed => sprintAllowed;
        public float SpeedMultiplier => IsSprinting?sprintMultiplier:1f;
        public float AccelerationMultiplier => IsSprinting?sprintAccelerationMultiplier:1f;
        public void RequestSprint(bool value)=>requested=value;
        internal void SpendBlockEffort(float seconds) => Value = Mathf.Max(0f, Value - .24f * seconds);
        internal void SpendCenterEffort(float seconds) => Value = Mathf.Max(0f, Value - .115f * seconds);
        public void StopSprint(){requested=false;IsSprinting=false;}
        public void ResetStamina(){Value=1f;exhausted=false;StopSprint();}
        internal void RestoreMatchStamina(float value)
        {
            Value = Mathf.Clamp01(value);
            exhausted = Value < restartThreshold;
            StopSprint();
        }
        private void Awake() => combat = GetComponent<SwimmerCombatActions>();
        private void OnEnable(){if(match!=null)match.NewMatch+=ResetStamina;}
        private void OnDisable(){if(match!=null)match.NewMatch-=ResetStamina;StopSprint();}
        public void Simulate(bool moving,float seconds)
        {
            if(match!=null && match.IsPaused)return;
            if(match!=null && !match.CanSwim){StopSprint();return;}
            float fakeRate = combat != null ? combat.AdvanceFakeEffort(seconds, Value) : 0f;
            if (!sprintAllowed)
            {
                StopSprint();
                Value = Mathf.Max(0f, Value - fakeRate * seconds);
                return;
            }
            if(exhausted && Value>=restartThreshold)exhausted=false;
            IsSprinting=requested && moving && !exhausted && Value>0f;
            float rate = IsSprinting ? -drainPerSecond : fakeRate > 0f ? 0f :
                moving ? swimRecoveryPerSecond : restRecoveryPerSecond;
            Value = Mathf.Clamp01(Value + (rate - fakeRate) * Mathf.Max(0f, seconds));
            if(Value<=0f){exhausted=true;IsSprinting=false;}
        }
    }
}

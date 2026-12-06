using UnityEngine;

namespace ToduStudios.WaterPolo
{
    /// <summary>Human charge commands, shared by keyboard/gamepad and future touch buttons. AI shoots directly.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(SwimmerBallInteraction))]
    public sealed class ShotCharge : MonoBehaviour
    {
        [SerializeField] private PlayerSelection selection;
        [SerializeField, Min(0.05f)] private float chargeDuration = 0.7f;
        [SerializeField, Min(0.1f)] private float minimumShotSpeed = 10f;
        [SerializeField, Min(0.1f)] private float maximumShotSpeed = 22f;
        private SwimmerBallInteraction interaction;
        private SwimmerIdentity identity;
        private SwimmerCombatActions combat;
        private float startedAt;
        private ShotType selectedShot;
        private object chargeSource;
        private bool surfacePreparation;
        public bool IsCharging { get; private set; }
        public float NormalizedCharge => IsCharging ? Mathf.Clamp01((Time.time - startedAt) / chargeDuration) : 0f;
        internal ShotPresentation Presentation => IsCharging
            ? new ShotPresentation(NormalizedCharge, surfacePreparation ? ShotPresentation.SurfaceLoad(NormalizedCharge) : 0f)
            : default;
        private bool CanCharge => selection != null && !selection.InputLocked && selection.ActivePlayer == identity && identity.EligibleForPlay && interaction.HasBall &&
            !interaction.Ball.HasPendingThrow &&
            (identity.Rules==null || identity.Rules.CanRelease(interaction,BallReleaseKind.Shot));

        private void Awake()
        {
            interaction = GetComponent<SwimmerBallInteraction>();
            identity = GetComponent<SwimmerIdentity>();
            combat = GetComponent<SwimmerCombatActions>();
        }
        private void OnEnable() { if (interaction.Ball != null) interaction.Ball.PossessionChanged += OnPossessionChanged; }
        public bool BeginCharge() => BeginCharge(ShotType.Normal);
        public bool BeginCharge(ShotType shot)=>BeginCharge(shot,null);
        public bool BeginCharge(ShotType shot,object source)
        {
            if (IsCharging || !CanCharge) return false;
            startedAt = Time.time;chargeSource=source;
            selectedShot=shot;
            IsCharging = true;
            surfacePreparation = shot == ShotType.Normal && interaction.Ball.CanPrepareSurfaceShot(interaction) &&
                (combat == null || combat.Pump.Load <= .01f);
            combat?.BeginShotCharge();
            return true;
        }
        public bool ReleaseCharge()=>ReleaseCharge(null);
        public bool ReleaseCharge(object source)
        {
            if (!IsCharging || !ReferenceEquals(source,chargeSource)) return false;
            float speed = Mathf.Lerp(minimumShotSpeed, Mathf.Max(minimumShotSpeed, maximumShotSpeed), NormalizedCharge);
            bool allowed = CanCharge;
            ShotType shot=selectedShot==ShotType.Normal && NormalizedCharge>=0.65f?ShotType.Powerful:selectedShot;
            float? surfaceLoad = surfacePreparation && NormalizedCharge >= .40f
                ? ShotPresentation.SurfaceLoad(NormalizedCharge) : null;
            CancelCharge(); // Clear before release emits a synchronous possession/selection change.
            return allowed && interaction.Ball.TryShoot(interaction, speed, shot, BallActionSource.HumanInput, surfaceLoad);
        }
        public void CancelCharge(){IsCharging=false;chargeSource=null;surfacePreparation=false;}
        private void Update() { if (IsCharging && !CanCharge) CancelCharge(); }
        private void OnPossessionChanged(SwimmerBallInteraction previous, SwimmerBallInteraction next)
        { if (next != interaction) CancelCharge(); }
        private void OnDisable()
        {
            CancelCharge();
            if (interaction != null && interaction.Ball != null) interaction.Ball.PossessionChanged -= OnPossessionChanged;
        }
    }
}

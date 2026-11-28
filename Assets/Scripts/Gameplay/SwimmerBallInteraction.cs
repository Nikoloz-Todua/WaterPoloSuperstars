using UnityEngine;

namespace ToduStudios.WaterPolo
{
    /// <summary>Commands callable by human input, future touch controls or AI; no movement code.</summary>
    [DisallowMultipleComponent]
    public sealed class SwimmerBallInteraction : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [SerializeField] private Transform carryAnchor;
        [SerializeField, Min(0.1f)] private float pickupDistance = 2f;
        [SerializeField, Min(0f)] private float shotSpeed = 12f;
        [Tooltip("Distance from swimmer root, beyond the 1.1m capsule plus ball radius.")]
        [SerializeField, Min(0.1f)] private float releaseDistance = 1.5f;

        [SerializeField] private Vector3 raisedGrip = new Vector3(.24f,.44f,.34f);
        internal WaterVisuals.RiggedSwimmerVisual Visual { get; private set; }
        private SwimmerIdentity identity;
        internal SwimmerIdentity Identity => identity != null ? identity : identity = GetComponent<SwimmerIdentity>();
        private void Start() => Visual = GetComponentInChildren<WaterVisuals.RiggedSwimmerVisual>();
        public Vector3 HeldBallPoint => ball != null && ball.TryReadEvaluatedGrip(this, out Vector3 grip)
            ? grip
            : Visual != null ? transform.TransformPoint(raisedGrip) : carryAnchor.position;

        public Transform CarryAnchor => carryAnchor;
        public float PickupDistance => pickupDistance;
        public float ReleaseDistance => releaseDistance;
        public bool HasBall => ball != null && ball.Owner == this;
        public BallController Ball => ball;

        public bool TryCollect() => ball != null && ball.TryCollect(this);
        public bool TryShoot() => ball != null && ball.TryShoot(this, shotSpeed);
        public bool TryShoot(float speed, BallActionSource source = BallActionSource.HumanInput) =>
            ball != null && ball.TryShoot(this, Mathf.Max(0f, speed), source);
        public bool TryShoot(float speed, ShotType shot, BallActionSource source = BallActionSource.HumanInput) =>
            ball != null && ball.TryShoot(this, Mathf.Max(0f, speed), shot, source);

        private void OnDisable()
        {
            if (HasBall)
                ball.Drop(this);
        }
    }
}

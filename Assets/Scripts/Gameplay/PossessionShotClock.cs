using UnityEngine;

namespace ToduStudios.WaterPolo
{
    /// <summary>Observes real acquisitions. A release or same-team pass keeps the possession's remaining time.</summary>
    [DisallowMultipleComponent]
    public sealed class PossessionShotClock : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [SerializeField] private PrototypeMatch match;
        [SerializeField, Min(1f)] private float possessionSeconds = 28f;
        [SerializeField, Min(1f)] private float restartPossessionSeconds = 18f;
        [Tooltip("Possession seconds consumed per live second; independent of the match display ratio.")]
        [SerializeField,Min(0.01f)] private float clockRate = 1f;
        public PrototypeTeam? PossessionTeam { get; private set; }
        internal bool AwaitingShotRecovery { get; private set; }
        public float Remaining { get; private set; }
        public float LiveSecondsRemaining => PossessionTeam.HasValue && !AwaitingShotRecovery
            ? Remaining / Mathf.Max(0.01f, clockRate) : float.PositiveInfinity;
        public int TeamChanges { get; private set; }
        private void Awake()=>ResetPossession();
        private void OnEnable()
        {
            if (ball == null) return;
            ball.PossessionChanged += Acquired;
            ball.Released += Released;
        }
        private void OnDisable()
        {
            if (ball == null) return;
            ball.PossessionChanged -= Acquired;
            ball.Released -= Released;
        }
        public void ResetPossession()
        {
            PossessionTeam = null;
            AwaitingShotRecovery = false;
            Remaining = possessionSeconds;
        }
        public void AwardCentreRestart(PrototypeTeam team)
            => AwardBoundaryRestart(team, false, true);
        public void AwardFoul(PrototypeTeam team, bool exclusion)
        {
            if (PossessionTeam != team) { PossessionTeam = team; Remaining = possessionSeconds; TeamChanges++; }
            AwaitingShotRecovery = false;
            if (exclusion) Remaining = Mathf.Max(Remaining, restartPossessionSeconds);
            // An ordinary foul keeps time. A penalty's retained-possession reset is applied on resolution.
        }
        internal void AwardBoundaryRestart(PrototypeTeam team, bool shortClock, bool fullClock)
        {
            bool changed = PossessionTeam != team;
            if (changed) TeamChanges++;
            PossessionTeam = team;
            AwaitingShotRecovery = false;
            if (shortClock) Remaining = restartPossessionSeconds;
            else if (changed || fullClock) Remaining = possessionSeconds;
        }

        public void FinishPenalty(PrototypeTeam attackingTeam, SwimmerBallInteraction owner)
        {
            PrototypeTeam team = owner != null ? owner.Identity.Team : attackingTeam;
            AwardBoundaryRestart(team, team == attackingTeam, true);
            AwaitingShotRecovery = owner == null;
        }
        private void Released(SwimmerBallInteraction player, BallReleaseKind kind)
        {
            if (!match.IsPlaying || kind != BallReleaseKind.Shot || !ball.CanScoreGoal) return;
            PossessionTeam = player.Identity.Team;
            AwaitingShotRecovery = true;
            Remaining = restartPossessionSeconds;
        }
        private void Acquired(SwimmerBallInteraction previous,SwimmerBallInteraction next)
        {
            if(next==null || !match.IsPlaying)return;
            RegisterAcquisition(next);
        }

        internal void RegisterAcquisition(SwimmerBallInteraction next)
        {
            PrototypeTeam team = next.Identity.Team;
            bool recovering = AwaitingShotRecovery;
            AwaitingShotRecovery = false;
            if (recovering && PossessionTeam == team) { Remaining = restartPossessionSeconds; return; }
            if(PossessionTeam==team)return;
            PossessionTeam=team;Remaining=Mathf.Max(1f,possessionSeconds);TeamChanges++;
        }
        // Called once per live physics step by PrototypeMatch, after goal/quarter resolution.
        public void Tick(float seconds)
        {
            if(!match.IsPlaying || !PossessionTeam.HasValue || AwaitingShotRecovery)return;
            Remaining=Mathf.Max(0f,Remaining-Mathf.Max(0f,seconds)*clockRate);
            if(Remaining<=0f)match.RequestTurnover(PossessionTeam==PrototypeTeam.Blue?PrototypeTeam.White:PrototypeTeam.Blue);
        }
    }
}

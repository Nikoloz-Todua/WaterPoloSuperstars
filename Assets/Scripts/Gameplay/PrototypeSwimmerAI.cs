using UnityEngine;

namespace ToduStudios.WaterPolo
{
    [System.Serializable]
    public sealed class DefensiveTendencies
    {
        [Range(0f, 1f)] public float Aggression = .68f;
        [Range(0f, 1f)] public float MarkingDiscipline = .65f;
        [Range(0f, 1f)] public float StealWillingness = .72f;
        [Range(0f, 1f)] public float Reaction = .60f;
        [Range(0f, 1f)] public float RiskTolerance = .52f;
        [Range(0f, 1f)] public float RecoveryEffort = .68f;
    }

    public enum SwimmerAIBehaviour { Human, Idle, Support, PursueLooseBall, Defend, HoldBall, AwaitPass, Stopped, Carry, Pass, Shoot, Press, Formation }

    /// <summary>Movement/action adapter for the shared decision model; never writes ball ownership.</summary>
    [DefaultExecutionOrder(-20), DisallowMultipleComponent, RequireComponent(typeof(SwimmerIdentity))]
    public sealed class PrototypeSwimmerAI : MonoBehaviour
    {
        [SerializeField] private PrototypeRoster roster;
        [SerializeField] private PlayerSelection selection;
        [SerializeField] private BallController ball;
        [SerializeField] private PoolBounds pool;
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private PrototypeTeamTactics tacticalTeam;
        [SerializeField, Min(0.05f)] private float decisionInterval = 0.15f;
        [SerializeField, Range(0.1f, 1f)] private float movementFraction = 0.7f;
        [SerializeField, Min(0.1f)] private float arrivalRadius = 0.45f;
        [SerializeField, Min(0.5f)] private float slowingRadius = 1.5f;
        [SerializeField, Min(0.5f)] private float spacing = 2.2f;
        [SerializeField] private DefensiveTendencies defense = new();
        private SwimmerIdentity identity;
        private SwimmerPassing passing;
        private SwimmerSteal stealing;
        private SwimmerDecision decision;
        private SwimmerBallInteraction previousOwner;
        private float nextDecision;
        private float committedUntil;
        private BallReleaseKind awaitingRelease;
        private SwimmerStamina stamina;
        private SwimmerCombatActions combat;
        private SwimmerIdentity pressureTarget;
        private float readThreatAt, nextChallengeRead;
        private static readonly Unity.Profiling.ProfilerMarker DefensiveRead = new("WaterPolo.DefensiveRead");
        private static readonly Unity.Profiling.ProfilerMarker RestartPositioning = new("WaterPolo.RestartPositioning");
        public SwimmerAIBehaviour Behaviour { get; private set; }
        public Vector3 Target => decision.Target;
        public PrototypeTeamTactics TacticalTeam => tacticalTeam;
        public int PassesExecuted { get; private set; }
        public int ShotsExecuted { get; private set; }

        private void Awake()
        {
            identity = GetComponent<SwimmerIdentity>(); passing = GetComponent<SwimmerPassing>();
            stamina = GetComponent<SwimmerStamina>();
            stealing = GetComponent<SwimmerSteal>();
            combat = GetComponent<SwimmerCombatActions>();
            if (roster == null || selection == null || ball == null || pool == null || match == null || tacticalTeam == null || tacticalTeam.Team != identity.Team)
            { Debug.LogError("PrototypeSwimmerAI requires the matching tactical team and gameplay references.", this); enabled = false; }
        }
        private void OnEnable()
        {
            if (match != null) match.Changed += ResetDecisions;
            if (ball != null) ball.Released += CountRelease;
            nextDecision = 0f;
        }
        private void ResetDecisions()
        {
            nextDecision = committedUntil = 0f; previousOwner = null; decision = default;
            awaitingRelease = BallReleaseKind.None;
            pressureTarget = null;
            nextChallengeRead = 0f;
            if (identity != null && selection.ActivePlayer != identity) identity.Motor.StopMotion();
        }

        private void CountRelease(SwimmerBallInteraction player, BallReleaseKind kind)
        {
            if (player != identity.Interaction || kind != awaitingRelease) return;
            awaitingRelease = BallReleaseKind.None;
            if (kind == BallReleaseKind.Shot) ShotsExecuted++;
            else { PassesExecuted++; tacticalTeam.RecordPass(); }
            nextDecision = 0f;
        }

        private void Update()
        {
            if (match.IsPaused) return;
            if (identity.EligibleForPlay && identity.Motor.enabled && match.Rules != null && match.Rules.OrdinaryFreeThrow)
            {
                RepositionForFreeThrow(match.Rules.Taker);
                return;
            }
            if (identity.EligibleForPlay && match.Rules != null && match.Rules.RepositionAtPenalty(identity)) return;
            if (selection.ActivePlayer == identity) { Behaviour = SwimmerAIBehaviour.Human; nextDecision = 0f; return; }
            if(match.IsSprintRace&&identity.EligibleForPlay&&identity.Motor.enabled)
            {Behaviour=SwimmerAIBehaviour.PursueLooseBall;match.SprintOff.DriveAI(identity);return;}
            if (!identity.EligibleForPlay || !match.IsPlaying || selection.InputLocked || !identity.Motor.enabled)
            { Behaviour = SwimmerAIBehaviour.Stopped; nextDecision = 0f; return; }
            if (ball.TryCenterEntryApproach(identity, out Vector3 wetEntry))
            {
                Vector3 toEntry = PrototypeTeamTactics.Planar(wetEntry - identity.Motor.Position);
                Vector3 push = Vector3.ClampMagnitude(toEntry * 2.15f, .95f);
                identity.Motor.SetMoveInput(new Vector2(push.x, push.z));
                identity.Motor.SetFacingDirection(toEntry);
                stamina?.RequestSprint(toEntry.sqrMagnitude > .55f);
                Behaviour = SwimmerAIBehaviour.PursueLooseBall;
                return;
            }
            bool intercepting = tacticalTeam.TryIntercept(identity, out Vector3 interception);
            if (ball.TryReadReception(identity, out _))
            {
                Behaviour = SwimmerAIBehaviour.AwaitPass;
                nextDecision = 0f;
                stamina?.RequestSprint(false);
                identity.Motor.SetMoveInput(Vector2.zero);
                identity.Motor.ClearFacingDirection();
                return;
            }
            if (intercepting)
            {
                Vector3 lane = PrototypeTeamTactics.Planar(interception - identity.Motor.Position);
                identity.Motor.SetMoveInput(Vector2.ClampMagnitude(new Vector2(lane.x, lane.z) * 2f, .77f));
                identity.Motor.SetFacingDirection(-ball.Velocity);
                stamina?.RequestSprint(false);
                Behaviour = SwimmerAIBehaviour.Defend;
                ReadChallenge(null, tacticalTeam.BlockMobility(identity));
                return;
            }
            if (identity.Team == selection.HumanTeam && identity.Interaction.HasBall)
            {
                Behaviour = SwimmerAIBehaviour.Carry;
                awaitingRelease = BallReleaseKind.None;
                nextDecision = 0f;
                identity.Motor.SetMoveInput(Vector2.zero);
                identity.Motor.ClearFacingDirection();
                stamina?.RequestSprint(false);
                return;
            }
            if (identity.Interaction.HasBall && ball.HasPendingThrow) return;
            if (!identity.Interaction.HasBall && ball.Owner != null && tacticalTeam.TryCenterMovement(identity, out Vector3 centerTarget, out Vector3 centerLook))
            {
                bool attack = tacticalTeam.Carrier.Team == identity.Team;
                Behaviour = attack ? SwimmerAIBehaviour.Support : SwimmerAIBehaviour.Defend;
                Vector3 toCenter = PrototypeTeamTactics.Planar(centerTarget - identity.Motor.Position);
                bool driving = identity == tacticalTeam.CenterDriver && identity != tacticalTeam.SecondaryCenter;
                float intent = driving ? .93f : .69f;
                if (toCenter.sqrMagnitude < .026f) toCenter = Vector3.zero;
                toCenter = Vector3.ClampMagnitude(toCenter * 1.8f, intent);
                identity.Motor.SetFacingDirection(centerLook - identity.Motor.Position);
                identity.Motor.SetMoveInput(new Vector2(toCenter.x,toCenter.z));
                stamina?.RequestSprint(driving && toCenter.sqrMagnitude > .4f);
                if (!attack && identity.Motor.CenterContact.Opponent == tacticalTeam.Carrier &&
                    tacticalTeam.FieldAdvantage >= 0)
                    ReadChallenge(tacticalTeam.Carrier, tacticalTeam.BlockMobility(identity));
                nextDecision = 0f;
                return;
            }
            awaitingRelease = BallReleaseKind.None;
            if (Time.time >= nextDecision || previousOwner != ball.Owner)
            {
                bool ownershipChanged=previousOwner!=ball.Owner;
                previousOwner = ball.Owner; nextDecision = Time.time + decisionInterval;
                var next = WaterPoloDecision.Evaluate(identity, tacticalTeam, selection.ActivePlayer);
                bool committed=decision.Behaviour==SwimmerAIBehaviour.Pass || decision.Behaviour==SwimmerAIBehaviour.Shoot;
                bool receiverValid=decision.Receiver==null || PrototypeTeamTactics.Eligible(decision.Receiver);
                if(ownershipChanged || !committed || Time.time>=committedUntil || !receiverValid)
                {
                    if(next.Behaviour!=decision.Behaviour)committedUntil=Time.time+0.45f;
                    decision=next;
                }
            }
            Behaviour = decision.Behaviour;
            if(stamina!=null)stamina.RequestSprint(false);
            if (Behaviour == SwimmerAIBehaviour.Pass || Behaviour == SwimmerAIBehaviour.Shoot)
            {
                Vector3 point = decision.Receiver != null && decision.Delivery != PassDelivery.Wet
                    ? passing.AimPoint(decision.Receiver) : decision.Target;
                Vector3 aim = PrototypeTeamTactics.Planar(point - identity.Motor.Position).normalized;
                identity.Motor.SetMoveInput(Vector2.zero); identity.Motor.SetFacingDirection(aim);
                if (Vector3.Dot(identity.Motor.Facing, aim) > 0.9995f && identity.Motor.Velocity.sqrMagnitude < 0.04f && identity.Interaction.HasBall)
                {
                    ShotType shot=tacticalTeam.AIShotSpeed>=18f?ShotType.Powerful:ShotType.Normal;
                    float goalDistance=Vector3.Distance(identity.Motor.Position,tacticalTeam.AttackingGoal.transform.position);
                    if(goalDistance>6f && goalDistance<9f && tacticalTeam.Pressure(identity.Motor.Position)>0.3f)shot=ShotType.High;
                    else if(goalDistance>5f && goalDistance<8f && identity.FieldPosition==FieldPositionRole.CentreForward && tacticalTeam.LaneClear(identity.Motor.Position,point))shot=ShotType.Skip;
                    bool shooting = Behaviour == SwimmerAIBehaviour.Shoot;
                    awaitingRelease = shooting ? BallReleaseKind.Shot : BallReleaseKind.Pass;
                    bool accepted = shooting ? identity.Interaction.TryShoot(tacticalTeam.AIShotSpeed, shot, BallActionSource.TacticalAI) :
                        passing.TryPassTo(decision.Receiver, decision.Delivery, BallActionSource.TacticalAI);
                    if (!accepted) awaitingRelease = BallReleaseKind.None;
                }
                return;
            }
            identity.Motor.ClearFacingDirection();
            if (Behaviour == SwimmerAIBehaviour.AwaitPass || Behaviour == SwimmerAIBehaviour.Idle)
            { identity.Motor.SetMoveInput(Vector2.zero); return; }
            bool pressing = Behaviour == SwimmerAIBehaviour.Press && tacticalTeam.Carrier != null;
            Vector3 destination = pressing ? PressureStation(tacticalTeam.Carrier) : Target;
            Vector3 delta = PrototypeTeamTactics.Planar(destination - identity.Motor.Position); float distance = delta.magnitude;
            bool burst=(Behaviour==SwimmerAIBehaviour.PursueLooseBall && distance>4f) || (pressing && distance>Mathf.Lerp(4.2f, 2.5f, defense.RecoveryEffort)) || (Behaviour==SwimmerAIBehaviour.Carry && distance>5f && tacticalTeam.Pressure(identity.Motor.Position)<0.3f);
            if(stamina!=null)stamina.RequestSprint(burst);
            float stoppingRadius = Behaviour == SwimmerAIBehaviour.Press ? 0.1f : arrivalRadius;
            Vector3 steering = distance > stoppingRadius ? delta.normalized * Mathf.Clamp01(distance / (pressing ? .62f : slowingRadius)) : Vector3.zero;
            bool holdPocket = Behaviour == SwimmerAIBehaviour.Support && distance <= stoppingRadius &&
                tacticalTeam.Carrier != null && tacticalTeam.Carrier.Team == identity.Team;
            for (int i = 0; i < roster.Members.Count; i++)
            {
                if (holdPocket) break;
                var other = roster.Members[i]; if (other == identity || !PrototypeTeamTactics.Eligible(other)) continue;
                // Close pressure intentionally enters steal reach; ordinary spacing must not repel it forever.
                if (Behaviour == SwimmerAIBehaviour.Press && other == tacticalTeam.Carrier) continue;
                Vector3 away = PrototypeTeamTactics.Planar(identity.Motor.Position - other.Motor.Position); float gap = away.magnitude;
                float separation = Behaviour == SwimmerAIBehaviour.Defend && other.Team != identity.Team ? .85f : spacing;
                if (gap > 0.01f && gap < separation) steering += away / gap * (1f - gap / separation);
            }
            float blockMobility = tacticalTeam.BlockMobility(identity);
            identity.Motor.SetMoveInput(Vector2.ClampMagnitude(new Vector2(steering.x, steering.z), 1f) *
                (burst ? 1f : movementFraction) * blockMobility);
            if (holdPocket)
                identity.Motor.SetFacingDirection(tacticalTeam.Carrier.Motor.Position - identity.Motor.Position);
            else if (Behaviour == SwimmerAIBehaviour.Defend && tacticalTeam.ActiveNumericalFormation == NumericalFormation.CompactZone)
                identity.Motor.SetFacingDirection(ball.PlayPosition - identity.Motor.Position);
            if (Behaviour == SwimmerAIBehaviour.PursueLooseBall && ball.CanCollect)
            {
                var toBall = PrototypeTeamTactics.Planar(ball.PhysicsPosition - identity.Motor.Position);
                if (toBall.sqrMagnitude > .0025f && toBall.sqrMagnitude < 2.25f)
                    identity.Motor.SetFacingDirection(toBall);
                if (!ball.UsesAutomaticPickup) identity.Interaction.TryCollect();
            }
            if (pressing)
            {
                identity.Motor.SetFacingDirection(ball.transform.position - identity.Motor.Position);
                if (combat != null)
                    ReadChallenge(tacticalTeam.Carrier, blockMobility);
                else if (stealing != null && stealing.CanAttempt && blockMobility > .85f &&
                    PrototypeTeamTactics.Planar(tacticalTeam.Carrier.Motor.Position - identity.Motor.Position).sqrMagnitude <= stealing.Reach * stealing.Reach)
                    stealing.TrySteal();
            }
            else if (Behaviour == SwimmerAIBehaviour.PursueLooseBall && tacticalTeam.LoosePursuer == identity &&
                ball.Owner == null && ball.IsAirbornePass && ball.LastReleaser?.Identity.Team != identity.Team)
                ReadChallenge(null, blockMobility);
        }

        private Vector3 PressureStation(SwimmerIdentity carrier)
        {
            Vector3 root = carrier.Motor.Position;
            Vector3 goalSide = PrototypeTeamTactics.Planar(tacticalTeam.DefendedGoal.transform.position - root).normalized;
            Vector3 gap = PrototypeTeamTactics.Planar(identity.Motor.Position - root);
            Vector3 lateral = Vector3.Cross(Vector3.up, goalSide);
            bool recovering = Vector3.Dot(gap, goalSide) < -.15f;
            float exposure = Vector3.Dot(PrototypeTeamTactics.Planar(ball.transform.position - root), lateral);
            float side = recovering ? Mathf.Sign(Vector3.Dot(gap, lateral)) : Mathf.Clamp(exposure * 1.65f, -.53f, .53f);
            float distance = Mathf.Lerp(1.12f, .65f, defense.Aggression);
            distance += tacticalTeam.DefenseMode == DefenseStrategy.Zone ? .18f * defense.MarkingDiscipline : 0f;
            if (combat != null && combat.ChallengeRecovering) distance += .25f;
            if (ball.IsDribbling && !recovering) distance -= .18f;
            Vector3 lead = Vector3.ClampMagnitude(PrototypeTeamTactics.Planar(carrier.Motor.Velocity) *
                (ball.IsDribbling && !recovering ? .04f : .12f), .48f);
            return tacticalTeam.Clamp(root + goalSide * distance + lateral * side + lead);
        }

        private void ReadChallenge(SwimmerIdentity carrier, float mobility)
        {
            using var sample = DefensiveRead.Auto();
            if (combat == null || stealing == null) return;
            float now = match.PresentationTime;
            if (pressureTarget != carrier)
            {
                pressureTarget = carrier;
                readThreatAt = now + Mathf.Lerp(.32f, .08f, defense.Reaction);
            }
            if (now < readThreatAt || now < nextChallengeRead) return;
            nextChallengeRead = now + .085f + (identity.CapNumber % 3) * .015f;
            if (!stealing.CanAttempt || mobility < .85f || stamina != null && stamina.Value < .16f) return;
            Vector3 point = ball.Owner != null ? ball.transform.position : ball.PredictPosition(.10f);
            Vector3 gap = point - identity.Motor.Position;
            Vector3 planarGap = PrototypeTeamTactics.Planar(gap);
            if (gap.y > .95f || planarGap.sqrMagnitude < .01f ||
                Vector3.Dot(identity.Motor.Facing, planarGap.normalized) < .32f) return;
            float margin = Mathf.Lerp(.81f, 1.14f, defense.StealWillingness);
            if (carrier != null)
            {
                if (Time.time - ball.OwnershipStartedAt < .38f) return;
                Vector3 fromCarrier = PrototypeTeamTactics.Planar(identity.Motor.Position - carrier.Motor.Position);
                if (fromCarrier.sqrMagnitude > stealing.Reach * stealing.Reach) return;
                Vector3 goalSide = PrototypeTeamTactics.Planar(tacticalTeam.DefendedGoal.transform.position - carrier.Motor.Position).normalized;
                float risk = Mathf.Clamp01(defense.RiskTolerance - .22f * identity.PersonalFouls);
                int lead = (match.BlueScore - match.WhiteScore) * (identity.Team == PrototypeTeam.Blue ? 1 : -1);
                if (match.Clock.Remaining < 18f) risk = Mathf.Clamp01(risk - Mathf.Sign(lead) * .14f);
                if (Vector3.Dot(fromCarrier, goalSide) < -.12f && (ball.HasPendingThrow || risk < .45f)) return;
                if (ball.IsDribbling) margin += .12f * risk;
            }
            if (planarGap.sqrMagnitude <= margin * margin)
            {
                identity.Motor.SetFacingDirection(planarGap);
                combat.BeginChallenge(false, true);
            }
        }

        internal bool TryObservePlay(out Vector3 position, out bool friendlySupport)
        {
            position = default;
            friendlySupport = false;
            if (!isActiveAndEnabled || !(match.IsPlaying || match.Rules != null && match.Rules.OrdinaryFreeThrow) || !identity.EligibleForPlay ||
                selection.ActivePlayer == identity || selection.InputLocked || identity.Interaction.HasBall)
                return false;
            var carrier = match.Rules != null && match.Rules.OrdinaryFreeThrow ? match.Rules.Taker : tacticalTeam.Carrier;
            if (carrier == null) return false;
            position = carrier.Motor.Position + Vector3.up * .38f;
            friendlySupport = carrier.Team == identity.Team && Behaviour == SwimmerAIBehaviour.Support;
            if (friendlySupport || Behaviour == SwimmerAIBehaviour.Press) return true;
            if (Behaviour != SwimmerAIBehaviour.Defend) return false;
            var mark = tacticalTeam.MarkFor(identity);
            if (mark != null) position = Vector3.Lerp(mark.Motor.Position + Vector3.up * .35f, position, .46f);
            return true;
        }

        private void RepositionForFreeThrow(SwimmerIdentity taker)
        {
            using var sample = RestartPositioning.Auto();
            stamina?.RequestSprint(false);
            if (identity == taker)
            {
                Behaviour = selection.ActivePlayer == identity ? SwimmerAIBehaviour.Human : SwimmerAIBehaviour.HoldBall;
                return;
            }
            bool supporting = identity.Team == taker.Team;
            Behaviour = supporting ? SwimmerAIBehaviour.Support : SwimmerAIBehaviour.Defend;
            if (!tacticalTeam.TryCenterMovement(identity, out Vector3 target, out Vector3 look))
            {
                target = supporting ? tacticalTeam.LiveSupport(identity, taker, taker) : tacticalTeam.Defense(identity, taker);
                look = taker.Motor.Position;
            }
            target = match.Rules.OrdinaryRestartTarget(identity, target);
            Vector3 delta = PrototypeTeamTactics.Planar(target - identity.Motor.Position);
            bool clearance = !supporting && (identity.Motor.Position - taker.Motor.Position).sqrMagnitude < 1.5f;
            Vector3 move = delta.sqrMagnitude > .035f ? Vector3.ClampMagnitude(delta * (clearance ? 2f : 1.2f), .73f) : Vector3.zero;
            Vector3 face = clearance ? delta : look - identity.Motor.Position;
            identity.Motor.SetMoveInput(new Vector2(move.x, move.z));
            identity.Motor.SetFacingDirection(face);
        }
        private void OnDisable()
        {
            if (match != null) match.Changed -= ResetDecisions;
            if (ball != null) ball.Released -= CountRelease;
            awaitingRelease = BallReleaseKind.None;
            if (identity != null && selection != null && selection.ActivePlayer != identity) identity.Motor.StopMotion();
        }
    }
}

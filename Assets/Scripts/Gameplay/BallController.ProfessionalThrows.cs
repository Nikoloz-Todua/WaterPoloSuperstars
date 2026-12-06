using UnityEngine;

namespace ToduStudios.WaterPolo
{
    internal enum ThrowMotion { None, QuickShot, Shot, CompactPass, LongPass, Lob, CenterStepOut, CenterBackhand, CenterTurn }

    public sealed partial class BallController
    {
        [Header("Professional live throws")]
        [SerializeField] private bool professionalThrows;

        private const float GatherSeconds = .13f;
        private const float SurfacePresentationSeconds = .22f;
        private PendingThrow preparation;
        private ThrowMotion throwMotion;
        private Vector3 poseDirection, gatherLocalPoint, evaluatedGrip;
        private Vector3 gatherArrival, surfaceGatherOrigin;
        private bool surfaceGather;
        private float throwStart, throwDuration, gatherUntil;
        private float shotLean, passFacingDeadline;
        private PumpPose throwPump;
        private SwimmerBallInteraction centerEntryReceiver, centerEntryAcquirer;
        private float centerEntryAcquiredAt;
        public Vector3? CenterEntryTarget { get; private set; }
        public string LastCenterFinish { get; private set; }
        internal PumpPose ThrowPump => HasPendingThrow ? throwPump : default;
        private SwimmerMotor facingMotor;
        private bool AligningHumanPass => preparation.Kind == BallReleaseKind.Pass &&
            preparation.Source == BallActionSource.HumanInput && match != null && match.IsPlaying;
        private float PassFacingError => Vector3.Angle(facingMotor.RenderedFacing, poseDirection);
        private bool gripSampled;
        private bool firstCatchPose;
        private Quaternion lastGripOrientation;

        private readonly struct PendingThrow
        {
            public readonly BallReleaseKind Kind;
            public readonly BallActionSource Source;
            public readonly ShotType Shot;
            public readonly Vector3 Direction;
            public readonly float Power, FlightParameter, ReceiveWindow;
            public readonly SwimmerPassing Receiver;
            public readonly PassDelivery Delivery;
            public readonly Vector3? CenterEntry;
            public readonly ThrowMotion CenterFinish;

            public PendingThrow(BallReleaseKind kind, BallActionSource source, Vector3 direction, float power,
                SwimmerPassing receiver = null, float flightParameter = 0f, float receiveWindow = 0f,
                PassDelivery delivery = PassDelivery.Dry, ShotType shot = ShotType.Normal,
                Vector3? centerEntry = null, ThrowMotion centerFinish = ThrowMotion.None)
            {
                Kind = kind;
                Source = source;
                Direction = direction;
                Power = power;
                Receiver = receiver;
                FlightParameter = flightParameter;
                ReceiveWindow = receiveWindow;
                Delivery = delivery;
                Shot = shot;
                CenterEntry = centerEntry;
                CenterFinish = centerFinish;
            }
        }

        public bool ProfessionalThrows => professionalThrows;
        public bool HasPendingThrow => preparation.Kind != BallReleaseKind.None;
        public bool IsGathering => UsesEvaluatedGrip && Time.time < gatherUntil;
        public bool IsEvaluatedRelease { get; private set; }

        private bool UsesEvaluatedGrip => professionalThrows && Owner != null &&
            (match == null || match.Phase == MatchPhase.Playing ||
                match.Rules != null && match.Rules.OrdinaryFreeThrow && match.Rules.Taker.Interaction == Owner) &&
            carrierVisual != null && carrierVisual.SupportsEvaluatedGrip;
        private bool CanScheduleThrow => UsesEvaluatedGrip;

        internal bool ControlsEvaluatedGrip(SwimmerBallInteraction player) =>
            UsesEvaluatedGrip && Owner == player && !IsDribbling;

        internal void CommitEvaluatedDribble(SwimmerBallInteraction player)
        {
            if (!UsesEvaluatedGrip || Owner != player || !IsDribbling) return;
            FollowCarryTarget();
            RollVisual();
        }

        internal bool TryReadEvaluatedGrip(SwimmerBallInteraction player, out Vector3 grip)
        {
            grip = evaluatedGrip;
            return gripSampled && ControlsEvaluatedGrip(player);
        }

        private bool CanRequestThrow(SwimmerBallInteraction player, BallReleaseKind kind, BallActionSource source) =>
            !HasPendingThrow && CanPerformThrow(player, kind, source);

        private bool CanPerformThrow(SwimmerBallInteraction player, BallReleaseKind kind, BallActionSource source) =>
            !simulationPaused && State == BallState.Held && Owner == player &&
            Eligible(player) && CanRelease(player, kind) && HasThrowAuthority(player, source);

        private bool HasThrowAuthority(SwimmerBallInteraction player, BallActionSource source)
        {
#if UNITY_EDITOR
            if (source == BallActionSource.Verification)
                return !Hub.HubMatchBridge.Active;
#endif
            var selection = match != null ? match.Selection : null;
            if (selection == null)
                return source == BallActionSource.HumanInput || source == BallActionSource.TacticalAI ||
                    source == BallActionSource.VoluntaryRelease;
            var identity = player.GetComponent<SwimmerIdentity>();
            if (identity == null) return false;
            bool humanTeam = identity.Team == selection.HumanTeam;
            switch (source)
            {
                case BallActionSource.HumanInput:
                case BallActionSource.VoluntaryRelease:
                    return humanTeam && !selection.InputLocked && selection.ActivePlayer == identity;
                case BallActionSource.TacticalAI:
                    return !humanTeam && match.IsPlaying;
                case BallActionSource.RuleRestart:
                    return !humanTeam && (match.IsCentreRestart ||
                        match.Rules != null && match.Rules.IsRulePhase && match.Rules.Taker == identity);
                default:
                    return false;
            }
        }

        internal void CancelHumanThrowFrom(SwimmerBallInteraction player)
        {
            if (Owner == player && preparation.Source == BallActionSource.HumanInput)
                CancelPendingThrow();
        }

        private void BeginGather(Vector3 from, Vector3 arrival = default, bool dryPassCatch = false)
        {
            gatherLocalPoint = Owner.transform.InverseTransformPoint(from);
            gatherArrival = dryPassCatch || from.y > SurfaceHeight + .12f ? arrival : Vector3.zero;
            firstCatchPose = dryPassCatch && gatherArrival.sqrMagnitude > .01f;
            surfaceGather = carrierVisual != null && carrierVisual.UsesFieldHandFit &&
                !firstCatchPose && from.y <= SurfaceHeight + .12f && gatherArrival.sqrMagnitude < .01f;
            surfaceGatherOrigin = from;
            gatherUntil = Time.time + GatherSeconds;
            gripSampled = false;
        }

        private void EndDribble()
        {
            if (IsDribbling && UsesEvaluatedGrip)
                BeginGather(transform.position);
            IsDribbling = false;
            swimmingTime = 0f;
        }

        private void QueueThrow(PendingThrow action)
        {
            throwPump = Owner.TryGetComponent<SwimmerCombatActions>(out var combat) ? combat.TakeThrowSeed() : default;
            bool fromPump = throwPump.Load > .01f;
            bool compact = IsDribbling || IsGathering ||
                action.Kind == BallReleaseKind.Pass && action.Power < 7.5f ||
                action.Kind == BallReleaseKind.Shot && action.Source == BallActionSource.HumanInput && action.Power < 13f;
            EndDribble();
            preparation = action;
            throwStart = Mathf.Max(gatherUntil, Time.time);
            poseDirection = action.Direction;
            if (action.Receiver != null && !AligningHumanPass)
            {
                Vector3 aim = action.Receiver.Identity.Motor.Position - Owner.transform.position;
                aim.y = 0f;
                if (aim.sqrMagnitude > .01f) poseDirection = aim.normalized;
            }
            var motor = Owner.GetComponent<SwimmerMotor>();
            facingMotor = motor;
            passFacingDeadline = Time.time + .85f;
            float signedYaw = Vector3.SignedAngle(motor.Facing, poseDirection, Vector3.up);
            float yaw = Mathf.Abs(signedYaw);
            shotLean = Mathf.Clamp(signedYaw / 46f + Vector3.Dot(motor.Velocity,
                Vector3.Cross(Vector3.up, motor.Facing)) * .18f, -1f, 1f);
            if (action.Source == BallActionSource.HumanInput && !AligningHumanPass && yaw > 55f && action.CenterFinish != ThrowMotion.CenterBackhand)
                throwStart = Mathf.Max(throwStart, Time.time + (yaw - 48f) / 560f);

            switch (action.Kind)
            {
                case BallReleaseKind.Shot:
                    throwMotion = action.CenterFinish != ThrowMotion.None ? action.CenterFinish : compact ? ThrowMotion.QuickShot : ThrowMotion.Shot;
                    throwDuration = action.CenterFinish switch
                    {
                        ThrowMotion.CenterStepOut => .145f, ThrowMotion.CenterBackhand => .18f,
                        ThrowMotion.CenterTurn => .22f, _ => compact ? .14f : fromPump ? .19f : .23f
                    };
                    break;
                case BallReleaseKind.Lob:
                    throwMotion = ThrowMotion.Lob;
                    throwDuration = .20f;
                    break;
                default:
                    throwMotion = compact ? ThrowMotion.CompactPass : ThrowMotion.LongPass;
                    throwDuration = compact ? .12f : fromPump ? .15f : .18f;
                    break;
            }
        }

        internal bool TryGetThrowFacing(SwimmerBallInteraction player, out Vector3 facing)
        {
            facing = poseDirection;
            return HasPendingThrow && Owner == player && preparation.Source == BallActionSource.HumanInput &&
                throwMotion != ThrowMotion.CenterBackhand;
        }

        internal float ShotRise(SwimmerBallInteraction player, out float lean, out float phase)
        {
            lean = phase = 0f;
            if (Owner != player || preparation.Kind != BallReleaseKind.Shot) return 0f;
            phase = Mathf.Clamp01((Time.time - throwStart) / throwDuration);
            lean = shotLean;
            float effort = Mathf.InverseLerp(10f, 22f, preparation.Power);
            float peak = throwMotion is ThrowMotion.QuickShot or ThrowMotion.CenterStepOut or ThrowMotion.CenterBackhand ? Mathf.Lerp(.19f, .32f, effort)
                : Mathf.Lerp(.32f, .60f, effort);
            return peak * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f, .87f, phase));
        }

        internal bool CenterShootingAction(SwimmerBallInteraction player) =>
            Owner == player && preparation.Kind == BallReleaseKind.Shot &&
            Time.time >= throwStart && Time.time < throwStart + throwDuration;

        private ThrowMotion DecideCenterFinish(SwimmerBallInteraction player, ShotType shot, BallActionSource source, ref Vector3 aim)
        {
            if (shot != ShotType.Normal || match == null || !match.IsPlaying || !ProfessionalThrows) return ThrowMotion.None;
            var actor = player.Identity;
            var side = match.Team(actor.Team);
            if (side == null || (actor.FieldPosition != FieldPositionRole.CentreForward &&
                actor != side.SecondaryCenter && player != centerEntryAcquirer)) return ThrowMotion.None;
            var frame = side.AttackingGoal.transform;
            Vector3 from = actor.Motor.Position;
            Vector3 local = frame.InverseTransformPoint(from);
            if (local.z > -1.5f || local.z < -5.1f || Mathf.Abs(local.x) > 3.35f) return ThrowMotion.None;
            Vector3 goalAim = PrototypeTeamTactics.Planar(frame.position - from).normalized;
            float faced = Vector3.Dot(actor.Motor.RenderedFacing, goalAim);
            bool aimed = Vector3.Dot(aim, goalAim) > .65f;
            if (faced < -.59f && (aimed || source == BallActionSource.HumanInput && !actor.Motor.ExplicitControlAim &&
                Vector3.Dot(aim, actor.Motor.RenderedFacing) > .93f))
            {
                if (!aimed) aim = goalAim;
                return ThrowMotion.CenterBackhand;
            }
            if (!aimed) return ThrowMotion.None;
            if (faced < .84f) return ThrowMotion.CenterTurn;
            return player == centerEntryAcquirer && Time.time - centerEntryAcquiredAt < 2.2f
                ? ThrowMotion.CenterStepOut : ThrowMotion.None;
        }

        internal bool TryCenterEntryApproach(SwimmerIdentity athlete, out Vector3 point)
        {
            point = default;
            if (centerEntryReceiver == null || !CenterEntryTarget.HasValue || Owner != null || !Live ||
                !Eligible(athlete.Interaction) || Time.time > receiveUntil) return false;
            var receiver = centerEntryReceiver.Identity;
            if (athlete != receiver && match.Team(athlete.Team)?.IsCenterMarker(athlete, receiver) != true) return false;
            point = IsAirborne ? CenterEntryTarget.Value : PredictPosition(.10f);
            return PrototypeTeamTactics.Planar(point - athlete.Motor.Position).sqrMagnitude < 7.8f;
        }

        internal ThrowMotion GetThrowMotion(out float phase, out Vector3 aim)
        {
            aim = poseDirection;
            if (AligningHumanPass && PassFacingError > 24f)
                throwStart = Mathf.Max(throwStart, Time.time + .001f);
            phase = HasPendingThrow ? Mathf.Clamp01((Time.time - throwStart) / throwDuration) : 0f;
            return HasPendingThrow && Time.time >= throwStart ? throwMotion : ThrowMotion.None;
        }

        internal bool TryReadShotThreat(out SwimmerBallInteraction shooter, out Vector3 origin, out Vector3 direction,
            out int sequence)
        {
            if (preparation.Kind == BallReleaseKind.Shot && Time.time >= throwStart + throwDuration * .32f)
            {
                shooter = Owner;
                origin = PhysicsPosition;
                direction = preparation.Direction;
                sequence = ShotSequence + 1;
                return shooter != null;
            }
            shooter = LastReleaser;
            origin = ShotOrigin;
            direction = Velocity;
            sequence = ShotSequence;
            return Owner == null && shooter != null && IsScoringShot && ReleaseKind == BallReleaseKind.Shot &&
                Time.time <= ReleaseStartedAt + .22f && direction.sqrMagnitude > 16f;
        }

        internal bool TryReadVisiblePump(out SwimmerIdentity shooter, out Vector3 hand, out Vector3 aim,
            out int sequence, out float quality)
        {
            shooter = Owner != null ? Owner.Identity : null;
            hand = transform.position;
            aim = shooter != null ? shooter.Motor.RenderedFacing : Vector3.zero;
            sequence = 0;
            quality = 0f;
            return shooter != null && carrierCombat != null && !HasPendingThrow && !IsDribbling &&
                hand.y > SurfaceHeight + .29f && carrierCombat.ReadThrowPreparation(out sequence, out quality);
        }

        private SwimmerIdentity previousFieldBlocker;
        private int fieldBlockShot = -1;
        private bool TryFieldBlock(Vector3 from, Vector3 current)
        {
            if (match == null || !match.IsPlaying || roster == null || LastReleaser == null ||
                (current - from).sqrMagnitude < .00001f || Velocity.sqrMagnitude < 4f) return false;
            SwimmerIdentity blocker = null;
            Vector3 palm = default;
            float first = 1f;
            var shootingTeam = LastReleaser.Identity.Team;
            foreach (var player in roster.FieldPlayers)
            {
                if (player.Team == shootingTeam || !player.EligibleForPlay ||
                    player == previousFieldBlocker && fieldBlockShot == ShotSequence ||
                    (player.Motor.Position - current).sqrMagnitude > 3f) continue;
                var visual = player.Interaction.Visual;
                if (visual == null || !visual.TryReadFieldPalm(out Vector3 at, out _) ||
                    !GoalkeeperPositioning.SweptContact(from, current, at, at, Radius + .04f, out float fraction) ||
                    fraction >= first) continue;
                blocker = player;
                palm = at;
                first = fraction;
            }
            if (blocker == null) return false;
            Vector3 contact = Vector3.Lerp(from, current, first);
            if (!InPlay(contact) || TryGetFieldExit(from, contact, out _)) return false;
            foreach (var goal in goalMouths)
                if (goal != null && goal.TryGetCrossing(from, contact, Radius, out _)) return false;
            Vector3 incoming = Velocity;
            Vector3 normal = (contact - palm).normalized;
            if (Vector3.Dot(normal, incoming) >= -.1f) return false;
            Vector3 outgoing = Vector3.Reflect(incoming, normal) * .56f;
            NotePlayerContact(blocker, true);
            RestoreOwnerCollision();
            BeginFlight(contact, outgoing);
            NoteMotionOrigin(contact);
            collectAfter = Time.time + .15f;
            fieldBlockShot = ShotSequence;
            previousFieldBlocker = blocker;
            Contact?.Invoke(new BallImpactEvent(BallImpactKind.Save, contact, incoming, outgoing));
            return true;
        }

        internal float GetGatherProgress(out Vector3 point, out Vector3 incoming)
        {
            if (firstCatchPose)
            {
                point = MotionOrigin;
                incoming = gatherArrival;
                return 0f;
            }
            if (surfaceGather)
            {
                // The pickup radius can grant ownership before the arm can reach.
                // The visual reconciliation continues through the existing input window.
                point = surfaceGatherOrigin;
                incoming = Vector3.zero;
                return Mathf.Clamp01((Time.time - (gatherUntil - GatherSeconds)) / SurfacePresentationSeconds);
            }
            point = Owner != null ? Owner.transform.TransformPoint(gatherLocalPoint) : transform.position;
            incoming = IsGathering ? gatherArrival : Vector3.zero;
            float progress = Mathf.Clamp01(1f - (gatherUntil - Time.time) / GatherSeconds);
            if (incoming.sqrMagnitude > .01f)
            {
                // Let the last part of the incoming motion carry into the absorbing arm.
                // CommitEvaluatedGrip moves the same physical ball along this bounded path.
                Vector3 contactTravel = Vector3.ClampMagnitude(incoming * Mathf.Min(.027f, progress * GatherSeconds), .24f);
                point += contactTravel * (1f - Mathf.SmoothStep(0f, 1f, progress));
            }
            return progress;
        }

        internal bool CommitEvaluatedGrip(SwimmerBallInteraction player, Vector3 grip, Quaternion? orientation = null,
            Vector3? surfaceTarget = null)
        {
            if (!ControlsEvaluatedGrip(player) || simulationPaused || (match != null && match.IsPaused))
                return false;

            float gather = GetGatherProgress(out Vector3 start, out _);
            bool catching = firstCatchPose;
            if (orientation.HasValue)
            {
                Quaternion current = orientation.Value;
                if (rollingVisual != null && gripSampled && gather >= .8f)
                    rollingVisual.rotation = current * Quaternion.Inverse(lastGripOrientation) * rollingVisual.rotation;
                lastGripOrientation = current;
            }
            evaluatedGrip = grip;
            gripSampled = true;
            if (catching)
            {
                // Evaluate the contact pose before advancing to the absorption blend.
                firstCatchPose = false;
                gatherUntil = Time.time + GatherSeconds;
                gatherLocalPoint = player.transform.InverseTransformPoint(start);
                if (HasPendingThrow) throwStart = Mathf.Max(throwStart, gatherUntil);
            }
            float attach = orientation.HasValue && gatherArrival.sqrMagnitude < .01f
                ? Mathf.InverseLerp(.13f, .87f, gather) : gather;
            Vector3 point = catching && orientation.HasValue ? start :
                gather >= 1f || (gatherArrival.sqrMagnitude > .01f && (grip - start).sqrMagnitude < .0049f)
                ? grip : Vector3.Lerp(start, grip, Mathf.SmoothStep(0f, 1f, attach));
            if (surfaceGather && gather < 1f && surfaceTarget.HasValue)
            {
                // The same world-space path guides the wrist and the authoritative
                // ball. Transfer to the solved grip only after the reach closes.
                point = Vector3.Lerp(surfaceTarget.Value, grip,
                    Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.54f, 1f, gather)));
            }
            body.position = transform.position = point;
            lastCarrierPosition = player.transform.position;
            RollVisual();
            if (!HasPendingThrow || Time.time < throwStart + throwDuration ||
                AligningHumanPass && PassFacingError > 8f)
                return false;

            PendingThrow action = preparation;
            bool directionalPass = AligningHumanPass;
            // Clear before passing through the release path, which can synchronously notify rules and selection.
            CancelPendingThrow();
            if (!CanPerformThrow(player, action.Kind, action.Source) ||
                (!directionalPass && action.Receiver != null && (!action.Receiver.CanReceiveFrom(player) ||
                    match != null && match.IsCentreRestart && !match.IsCentreReceiver(action.Receiver.Identity))))
                return false;

            Vector3 release = poolBounds.ClampPosition(grip, Radius);
            release.y = grip.y;
            IsEvaluatedRelease = true;
            try
            {
                switch (action.Kind)
                {
                    case BallReleaseKind.Shot:
                        LastCenterFinish = action.CenterFinish == ThrowMotion.None ? null : action.CenterFinish.ToString();
                        LaunchShot(player, action.Direction, action.Power, action.Shot, release, action.Source);
                        break;
                    case BallReleaseKind.Lob:
                        LaunchLob(player, action.Direction, action.Power, action.FlightParameter, action.Receiver, release, action.Source);
                        break;
                    default:
                        LaunchDirectedPass(player, action.Direction, action.Power, action.Receiver, action.FlightParameter,
                            action.ReceiveWindow, action.Delivery, release, action.Source, action.CenterEntry);
                        break;
                }
            }
            finally { IsEvaluatedRelease = false; }
            return true;
        }

        private void CancelPendingThrow() => preparation = default;

        private void CancelThrowOnPause(bool paused)
        {
            if (paused) CancelPendingThrow();
        }

        private void Update()
        {
            if (HasPendingThrow && (!UsesEvaluatedGrip || !CanPerformThrow(Owner, preparation.Kind, preparation.Source) ||
                AligningHumanPass && Time.time > passFacingDeadline))
                CancelPendingThrow();
        }
    }
}

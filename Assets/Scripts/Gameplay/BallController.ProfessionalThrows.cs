using UnityEngine;

namespace ToduStudios.WaterPolo
{
    internal enum ThrowMotion { None, QuickShot, Shot, CompactPass, LongPass, Lob, CenterStepOut, CenterBackhand, CenterTurn, SurfaceShot }

    internal readonly struct ShotPresentation
    {
        internal readonly bool Active;
        internal readonly float Effort, LowLoad;

        internal ShotPresentation(float effort, float lowLoad = 0f) =>
            (Active, Effort, LowLoad) = (true, Mathf.Clamp01(effort), Mathf.Clamp01(lowLoad));

        internal static float SurfaceLoad(float charge) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.06f, .29f, charge)) *
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.43f, .82f, charge)));
    }

    internal readonly struct ReceivePose
    {
        internal const float SettleEnd = .66f;
        internal readonly Vector3 Point, Incoming;
        internal readonly float Elapsed;
        internal bool Active => Incoming.sqrMagnitude > .01f;

        internal ReceivePose(Vector3 point, Vector3 incoming, float elapsed) =>
            (Point, Incoming, Elapsed) = (point, incoming, elapsed);
    }

    public sealed partial class BallController
    {
        [Header("Professional live throws")]
        [SerializeField] private bool professionalThrows;

        private const float GatherSeconds = .13f;
        private const float SurfacePresentationSeconds = .19f;
        private const float SurfaceContactDistance = .022f;
        private const float SurfaceClosingSpeed = 1.7f;
        private PendingThrow preparation;
        private ThrowMotion throwMotion;
        private Vector3 poseDirection, gatherLocalPoint, evaluatedGrip;
        private Vector3 gatherArrival, surfaceGatherOrigin, receivedAtPoint;
        private float surfaceContactAt, receivePoseStart;
        private bool surfaceGather, receiving;
        private bool ReachingSurface => surfaceGather && float.IsPositiveInfinity(surfaceContactAt);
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
            public readonly float? SurfaceLoad;
            public readonly SwimmerPassing Receiver;
            public readonly PassDelivery Delivery;
            public readonly Vector3? CenterEntry;
            public readonly ThrowMotion CenterFinish;

            public PendingThrow(BallReleaseKind kind, BallActionSource source, Vector3 direction, float power,
                SwimmerPassing receiver = null, float flightParameter = 0f, float receiveWindow = 0f,
                PassDelivery delivery = PassDelivery.Dry, ShotType shot = ShotType.Normal,
                Vector3? centerEntry = null, ThrowMotion centerFinish = ThrowMotion.None, float? surfaceLoad = null)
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
                SurfaceLoad = surfaceLoad;
            }
        }

        public bool ProfessionalThrows => professionalThrows;
        public bool HasPendingThrow => preparation.Kind != BallReleaseKind.None;
        public bool IsGathering => UsesEvaluatedGrip && Time.time < gatherUntil;
        public bool IsEvaluatedRelease { get; private set; }

        private bool IsRestartGrip => Owner != null && match != null &&
            (match.IsCentreRestart && match.CentreTaker?.Interaction == Owner ||
             match.Rules != null && match.Rules.Taker?.Interaction == Owner &&
             match.Phase is MatchPhase.FreeThrowSetup or MatchPhase.FreeThrowReady or MatchPhase.PenaltySetup or MatchPhase.PenaltyReady);
        private bool UsesEvaluatedGrip => professionalThrows && Owner != null &&
            (match == null || match.IsPlaying || IsRestartGrip) &&
            carrierVisual != null && carrierVisual.SupportsEvaluatedGrip;
        private bool CanScheduleThrow => UsesEvaluatedGrip &&
            (match == null || match.IsPlaying || match.Rules?.OrdinaryFreeThrow == true || match.Phase == MatchPhase.PenaltyReady);

        internal bool ControlsEvaluatedGrip(SwimmerBallInteraction player) =>
            UsesEvaluatedGrip && Owner == player && !IsDribbling;

        // Ownership starts at pickup. A surface scoop can still be reaching toward the floating ball.
        internal bool IsHoldingForContact(SwimmerBallInteraction player) =>
            Owner == player && !IsDribbling && !(UsesEvaluatedGrip && ReachingSurface);

        internal bool ControlsRestartGrip(SwimmerBallInteraction player) =>
            ControlsEvaluatedGrip(player) && IsRestartGrip;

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
                case BallActionSource.PracticePartner:
                    return match.IsPractice && match.IsPlaying && humanTeam && selection.ActivePlayer != identity;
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
            bool calibrated = carrierVisual != null && carrierVisual.UsesHandFit;
            gatherArrival = dryPassCatch || from.y > SurfaceHeight + .12f ? arrival : Vector3.zero;
            firstCatchPose = dryPassCatch && gatherArrival.sqrMagnitude > .01f;
            receiving = calibrated && firstCatchPose;
            receivedAtPoint = from;
            receivePoseStart = Time.time;
            surfaceGather = calibrated && from.y <= SurfaceHeight + .12f && !firstCatchPose;
            surfaceGatherOrigin = from;
            surfaceContactAt = float.PositiveInfinity;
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
                case BallReleaseKind.Drop:
                case BallReleaseKind.SelfToss:
                    throwMotion = ThrowMotion.None;
                    throwDuration = .01f;
                    break;
                case BallReleaseKind.Shot:
                    if (match != null && match.Phase == MatchPhase.PenaltyReady)
                    {
                        throwMotion = ThrowMotion.Shot;
                        throwDuration = .23f;
                        break;
                    }
                    throwMotion = action.CenterFinish != ThrowMotion.None ? action.CenterFinish :
                        compact ? ThrowMotion.QuickShot : action.SurfaceLoad.HasValue && !fromPump ? ThrowMotion.SurfaceShot : ThrowMotion.Shot;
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

        internal bool CanPrepareSurfaceShot(SwimmerBallInteraction player) =>
            UsesEvaluatedGrip && Owner == player && match != null && match.IsPlaying && player.Identity.IsFieldPlayer &&
            (IsDribbling || PhysicsPosition.y <= SurfaceHeight + .075f ||
             surfaceGather && Time.time - (gatherUntil - GatherSeconds) <= .33f);

        internal ShotPresentation ReadQueuedShot()
        {
            if (preparation.Kind != BallReleaseKind.Shot ||
                throwMotion is not (ThrowMotion.QuickShot or ThrowMotion.Shot or ThrowMotion.SurfaceShot)) return default;
            return new ShotPresentation(Mathf.InverseLerp(10f, 22f, preparation.Power),
                throwMotion == ThrowMotion.SurfaceShot ? preparation.SurfaceLoad.GetValueOrDefault() : 0f);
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
            phase = ReachingSurface ? 0f : Mathf.Clamp01((Time.time - throwStart) / throwDuration);
            lean = shotLean;
            float effort = Mathf.InverseLerp(10f, 22f, preparation.Power);
            if (throwMotion is ThrowMotion.Shot or ThrowMotion.SurfaceShot)
            {
                float height = Mathf.Lerp(.32f, .55f, effort) + (throwMotion == ThrowMotion.SurfaceShot ? .045f : 0f);
                return height * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.04f, .72f, phase));
            }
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
            if (ReachingSurface)
            {
                phase = 0f;
                return ThrowMotion.None;
            }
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
        private int fieldBlockMotion = -1;
        private static readonly Unity.Profiling.ProfilerMarker FieldContactCost = new(Unity.Profiling.ProfilerCategory.Physics,
            "Water Polo Field Contact");
        private bool TryFieldBlock(Vector3 from, Vector3 current)
        {
            if (match == null || !match.IsPlaying || roster == null || LastReleaser == null ||
                (current - from).sqrMagnitude < .00001f || Velocity.sqrMagnitude < 4f) return false;
            using var measurement = FieldContactCost.Auto();
            SwimmerIdentity blocker = null;
            Vector3 skin = default;
            float first = 1f;
            var shootingTeam = LastTouch.Player != null ? LastTouch.Player.Team : LastReleaser.Identity.Team;
            Vector3 incoming = Velocity;
            foreach (var player in roster.FieldPlayers)
            {
                if (player.Team == shootingTeam || !player.EligibleForPlay ||
                    player == previousFieldBlocker && fieldBlockMotion == MotionRevision ||
                    (player.Motor.Position - current).sqrMagnitude > 4f) continue;
                var visual = player.Interaction.Visual;
                if (visual == null || !visual.TryReadFieldContact(out var hand, out var previous) ||
                    !hand.Sweep(previous, from, current, Radius, out float fraction, out Vector3 at, out _) ||
                    fraction >= first || Vector3.Dot((Vector3.Lerp(from, current, fraction) - at).normalized, incoming) >= -.10f) continue;
                blocker = player;
                skin = at;
                first = fraction;
            }
            if (blocker == null) return false;
            Vector3 contact = Vector3.Lerp(from, current, first);
            if (!InPlay(contact) || TryGetFieldExit(from, contact, out _)) return false;
            foreach (var goal in goalMouths)
                if (goal != null && goal.TryGetCrossing(from, contact, Radius, out _)) return false;
            Vector3 normal = (contact - skin).normalized;
            return DeflectFieldBall(blocker, contact, incoming, normal);
        }

        private bool DeflectFieldBall(SwimmerIdentity blocker, Vector3 contact, Vector3 incoming, Vector3 normal)
        {
            Vector3 outgoing = Vector3.Reflect(incoming, normal) * .56f;
            NotePlayerContact(blocker, IsScoringShot);
            intendedReceiver = null;
            receiveUntil = Time.time;
            RestoreOwnerCollision();
            BeginFlight(contact, outgoing);
            collectAfter = Time.time + .15f;
            fieldBlockMotion = MotionRevision;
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
                // Until the reach closes, solve against the actual float point.
                point = ReachingSurface ? transform.position : surfaceGatherOrigin;
                incoming = Vector3.zero;
                return Mathf.Clamp01((Time.time - surfaceContactAt) / SurfacePresentationSeconds);
            }
            point = Owner != null ? Owner.transform.TransformPoint(gatherLocalPoint) : transform.position;
            incoming = IsGathering ? gatherArrival : Vector3.zero;
            return Mathf.Clamp01(1f - (gatherUntil - Time.time) / GatherSeconds);
        }

        internal ReceivePose ReadReceivePose()
        {
            if (!receiving) return default;
            float elapsed = firstCatchPose ? 0f : Time.time - receivePoseStart;
            if (elapsed > ReceivePose.SettleEnd && !HasPendingThrow) return default;
            // Store the exact world-space station at impact. Then let the
            // prepared pose move with the athlete as the shoulder settles.
            Vector3 anchor = Vector3.Lerp(receivedAtPoint, Owner.transform.TransformPoint(gatherLocalPoint),
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.07f, .25f, elapsed)));
            return new ReceivePose(anchor, gatherArrival, elapsed);
        }

        internal bool CommitEvaluatedGrip(SwimmerBallInteraction player, Vector3 grip, Quaternion? orientation = null,
            bool reachesSurfaceBall = false)
        {
            if (!ControlsEvaluatedGrip(player) || simulationPaused && !IsRestartGrip || (match != null && match.IsPaused))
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
                receivePoseStart = Time.time;
                gatherLocalPoint = player.transform.InverseTransformPoint(start);
                if (HasPendingThrow) throwStart = Mathf.Max(throwStart, gatherUntil);
            }
            float attach = orientation.HasValue && gatherArrival.sqrMagnitude < .01f
                ? Mathf.InverseLerp(.13f, .87f, gather) : gather;
            Vector3 point = catching && receiving ? start : receiving || gather >= 1f
                ? grip : Vector3.Lerp(start, grip, Mathf.SmoothStep(0f, 1f, attach));
            if (surfaceGather && reachesSurfaceBall)
            {
                point = grip;
                if (ReachingSurface)
                {
                    Vector3 gap = grip - start;
                    if (gap.sqrMagnitude <= SurfaceContactDistance * SurfaceContactDistance)
                    {
                        surfaceContactAt = Time.time;
                        surfaceGatherOrigin = grip;
                        if (HasPendingThrow) throwStart = Mathf.Max(throwStart, Time.time + .04f);
                    }
                    else
                    {
                        // Ownership can arrive at the edge of the legal pickup
                        // radius. Let the reaching arm lead and close only the
                        // residual horizontal gap along the surface.
                        float rise = Mathf.InverseLerp(.06f, .02f, new Vector2(gap.x, gap.z).magnitude);
                        Vector3 driftLimit = new(grip.x, Mathf.Lerp(start.y, grip.y, rise), grip.z);
                        float speed = HasPendingThrow ? SurfaceClosingSpeed * 1.35f : SurfaceClosingSpeed;
                        point = Vector3.MoveTowards(start, driftLimit, Time.deltaTime * speed);
                    }
                }
            }
            body.position = transform.position = point;
            lastCarrierPosition = player.transform.position;
            RollVisual();
            if (!HasPendingThrow || ReachingSurface || Time.time < throwStart + throwDuration ||
                AligningHumanPass && PassFacingError > 8f)
                return false;

            PendingThrow action = preparation;
            if (action.Kind is BallReleaseKind.Drop or BallReleaseKind.SelfToss)
            {
                Vector3 fromSwimmer = Vector3.ProjectOnPlane(grip - carrierMotor.Position, Vector3.up);
                // A selected swimmer may have changed before the rig's next evaluated world pose.
                if (fromSwimmer.sqrMagnitude > 2.25f) return false;
            }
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
                    case BallReleaseKind.Drop:
                    case BallReleaseKind.SelfToss:
                        LaunchRestartSelfRelease(player, action.Kind, action.Direction, release, action.Source);
                        break;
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
            if (HasPendingThrow && (!CanScheduleThrow || !CanPerformThrow(Owner, preparation.Kind, preparation.Source) ||
                AligningHumanPass && Time.time > passFacingDeadline))
                CancelPendingThrow();
        }
    }
}

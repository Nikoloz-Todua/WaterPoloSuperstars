using UnityEngine;
using Unity.Profiling;

namespace ToduStudios.WaterPolo
{
    internal readonly struct PumpPose
    {
        internal readonly float Load, Lateral, Intensity, Span;
        internal PumpPose(float load, float lateral) : this(load, lateral, 0f, 1f) { }
        internal PumpPose(float load, float lateral, float intensity, float span) =>
            (Load, Lateral, Intensity, Span) = (load, lateral, intensity, span);
        internal float Lift => Load * (.086f + .064f * Lateral + .037f * Intensity);
    }

    /// <summary>Bounded physical actions. BallController and MatchRules resolve contacts.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(SwimmerIdentity))]
    public sealed class SwimmerCombatActions : MonoBehaviour
    {
        private SwimmerIdentity athlete;
        private BallController ball;
        private PrototypeMatch match;
        private PlayerSelection selection;
        private SwimmerStamina stamina;
        private SwimmerSteal steal;
        private object fakeInput, blockInput;
        private float fakeAt = -1f, settleAt = -1f, fakePendingUntil = -1f, chargeBlendUntil;
        private float lastCycleAt = -100f, settleLateral;
        private float blockAt, blockUntil, nextBlock, challengeAt = -100f, nextChallenge;
        private bool pushing, challengeResolved, tacticalReach, hasPreviousPalm, pursuingLiveBall, tackleContactReviewed;
        private int reachMotion;
        private bool? leftStealArm;
        private IllegalContact? centerContactIntent;
        private int pumpSequence, repeatCount, currentCycle;
        [SerializeField] private ProgressiveFakeTuning fakeTuning = new();
        private ProgressiveFake fakeEffort;
        private float extraFakeCycles;
        private static readonly ProfilerMarker FakeCost = new(ProfilerCategory.Scripts, "Water Polo Fake Effort");
        private PumpPose chargeSeed, entryPose;
        private SwimmerIdentity challenged;
        private Vector3 blockPoint, stealPoint, previousPalmOffset;
        private const float LiftSeconds = .17f;
        internal const float CycleSeconds = .60f;
        private const float SettleSeconds = .24f;
        private const float FakeBufferSeconds = .32f;
        private const float ChargeBlend = .22f;
        private const float BlockRecovery = .23f;
        private const float StealDuration = .53f;
        private const float PushDuration = .38f;
        private float Now => match.PresentationTime;
        private bool SprintContact => match.IsSprintRace && !match.IsPaused && athlete.EligibleForPlay;
        private SwimmerIdentity SprintOpponent => match.SprintOff?.Sprinter(athlete.Team == PrototypeTeam.Blue ?
            PrototypeTeam.White : PrototypeTeam.Blue);
        private bool Live => match != null && match.IsPlaying && !match.AwaitingOpeningPossession &&
            athlete.EligibleForPlay && athlete.Motor.isActiveAndEnabled;
        private bool Human => Live && !selection.InputLocked && selection.ActivePlayer == athlete;
        private bool Defending => !athlete.Interaction.HasBall &&
            (ball.Owner != null ? ball.Owner.Identity.Team : match.ShotClock.PossessionTeam) != athlete.Team;
        public bool CanFake => Human && athlete.Interaction.HasBall && ball.ProfessionalThrows &&
            athlete.Interaction.Visual != null && !ball.HasPendingThrow;
        public bool CanBlock => athlete.IsFieldPlayer && Defending && (Human ||
            match.Rules != null && match.Rules.OrdinaryFreeThrow && !match.Rules.HumanRestart &&
            !selection.InputLocked && selection.ActivePlayer == athlete && athlete.EligibleForPlay);
        public bool CanChallenge => Human && athlete.IsFieldPlayer && Opponent != null && Defending ||
            SprintContact && selection.ActivePlayer == athlete && SprintOpponent is { EligibleForPlay: true } opponent &&
            (opponent.Motor.Position - athlete.Motor.Position).sqrMagnitude < 2.35f;
        public bool CanSteal => Human && athlete.IsFieldPlayer && (Opponent != null && Defending || LooseReachAvailable);
        private bool LooseReachAvailable => ball.Owner == null && (ball.CanRecoverLooseBall ||
            ball.IsAirbornePass && ball.LastReleaser.Identity.Team != athlete.Team) &&
            (ball.PhysicsPosition - athlete.Motor.Position).sqrMagnitude < 3.25f;
        private SwimmerIdentity Opponent => ball.Owner != null && ball.Owner.Identity.Team != athlete.Team
            ? ball.Owner.Identity : null;
        internal bool ChallengeRecovering => !pushing && Now < nextChallenge && Now >= challengeAt + .33f;
        internal bool HoldingUp => CanFake && (fakePendingUntil >= Now ||
            fakeAt >= 0f && (settleAt < 0f || Now < settleAt + SettleSeconds));
        private bool Charging => chargeBlendUntil > 0f;
        private ShotCharge charge;
        public float FakeIntensity => Pump.Intensity;
        public float FakeFatigue => fakeEffort.Fatigue;
        public bool FakeRecovering => fakeEffort.Recovering;
        public float FakeCadence => fakeTuning.Cadence(FakeIntensity);
        public float FakeSpan => fakeTuning.Span(FakeIntensity);

        private void Awake()
        {
            athlete = GetComponent<SwimmerIdentity>();
            ball = athlete.Interaction.Ball;
            match = ball.Match;
            selection = match.Selection;
            stamina = GetComponent<SwimmerStamina>();
            steal = GetComponent<SwimmerSteal>();
            charge = GetComponent<ShotCharge>();
        }

        private void OnEnable()
        {
            match.Changed += ResetActions;
            match.NewMatch += ResetFakeEffort;
            match.PauseChanged += Pause;
            ball.PossessionChanged += OnPossessionChanged;
        }
        private void OnDisable()
        {
            match.Changed -= ResetActions;
            match.NewMatch -= ResetFakeEffort;
            match.PauseChanged -= Pause;
            ball.PossessionChanged -= OnPossessionChanged;
            ResetActions();
        }
        private void OnPossessionChanged(SwimmerBallInteraction previous, SwimmerBallInteraction next)
        {
            if (previous == athlete.Interaction && next != previous) ClearFake();
        }
        private void Pause(bool paused) { if (paused) ResetActions(); }
        private void OnApplicationFocus(bool focused) { if (!focused) ResetActions(); }
        private void OnApplicationPause(bool paused) { if (paused) ResetActions(); }
        private void ResetActions()
        {
            ClearFake();
            blockInput = null;
            blockUntil = nextBlock = 0f;
            challenged = null;
            pursuingLiveBall = false;
            nextChallenge = 0f;
        }

        public bool BeginFake(object source)
        {
            if (!CanFake || charge.IsCharging || fakeInput != null) return false;
            entryPose = Pump;
            fakeInput = source;
            fakePendingUntil = Now + FakeBufferSeconds;
            TryStartFake();
            return true;
        }

        private void TryStartFake()
        {
            if (ball.IsDribbling || ball.IsGathering || !athlete.Interaction.Visual.SupportsEvaluatedGrip) return;
            fakePendingUntil = -1f;
            fakeAt = Now;
            settleAt = -1f;
            currentCycle = 0;
            extraFakeCycles = 0f;
            AdvanceFakeCue();
            if (fakeInput == null) ScheduleSingleFake();
        }

        public void EndFake(object source, bool cancel = false)
        {
            if (!ReferenceEquals(fakeInput, source)) return;
            fakeInput = null;
            if (cancel) ClearFake();
            else if (fakePendingUntil >= 0f) return;
            else if (Now - fakeAt < LiftSeconds + CycleSeconds) ScheduleSingleFake();
            else
            {
                settleLateral = Pump.Lateral;
                settleAt = Now;
            }
        }

        private void ScheduleSingleFake()
        {
            settleAt = fakeAt + LiftSeconds + CycleSeconds;
            settleLateral = 0f;
        }

        private void AdvanceFakeCue()
        {
            repeatCount = Now - lastCycleAt < 2.4f ? Mathf.Min(4, repeatCount + 1) : 0;
            lastCycleAt = Now;
            pumpSequence++;
        }

        private void ClearFake()
        {
            fakeInput = null;
            fakeAt = settleAt = fakePendingUntil = -1f;
            chargeBlendUntil = 0f;
        }

        internal void ResetFakeEffort()
        {
            ResetActions();
            fakeEffort = default;
        }

        internal float AdvanceFakeEffort(float seconds, float generalStamina)
        {
            bool active = fakeAt >= 0f && HoldingUp && !Charging && !ball.IsDribbling && !ball.IsGathering;
            if (!active && fakeEffort.Intensity <= 0f && fakeEffort.Fatigue <= 0f) return 0f;
            using var measurement = FakeCost.Auto();
            bool sustaining = active && fakeInput != null && Now - fakeAt >= LiftSeconds;
            fakeEffort.Advance(fakeTuning, seconds, generalStamina, active, sustaining);
            if (sustaining)
                extraFakeCycles += (fakeTuning.Cadence(fakeEffort.Intensity) - 1f) * seconds / CycleSeconds;
            return active ? fakeTuning.StaminaRate(fakeEffort.Intensity) : 0f;
        }

        private float FakeCycles(float age) => Mathf.Max(0f, (age - LiftSeconds) / CycleSeconds + extraFakeCycles);

        private PumpPose FakePose(float load, float lateral, float intensity) =>
            new(load, lateral, intensity, fakeTuning.Span(intensity));

        internal PumpPose Pump
        {
            get
            {
                if (!CanFake) return default;
                if (Charging) return charge.IsCharging ? ChargePose() : default;
                if (fakeAt < 0f || !HoldingUp) return default;
                float age = Now - fakeAt;
                if (settleAt >= 0f && Now >= settleAt)
                {
                    float settle = Ease((Now - settleAt) / SettleSeconds);
                    return FakePose(1f - settle, settleLateral * (1f - settle), fakeEffort.Intensity * (1f - settle));
                }
                if (age < LiftSeconds)
                {
                    float lift = Ease(age / LiftSeconds);
                    return FakePose(Mathf.Lerp(entryPose.Load, 1f, lift), entryPose.Lateral * (1f - lift),
                        Mathf.Lerp(entryPose.Intensity, fakeEffort.Intensity, lift));
                }
                float phase = FakeCycles(age);
                return FakePose(1f, .5f - .5f * Mathf.Cos(Mathf.Repeat(phase, 1f) * 2f * Mathf.PI), fakeEffort.Intensity);
            }
        }

        internal void BeginShotCharge()
        {
            chargeSeed = Pump;
            ClearFake();
            if (chargeSeed.Load <= .01f) return;
            chargeBlendUntil = Now + ChargeBlend;
        }

        internal PumpPose TakeThrowSeed()
        {
            // ReleaseCharge clears its input lifetime before requesting the throw.
            PumpPose pose = Charging ? ChargePose() : Pump;
            ClearFake();
            return pose;
        }

        private PumpPose ChargePose()
        {
            float retain = Ease((chargeBlendUntil - Now) / ChargeBlend);
            return FakePose(chargeSeed.Load * retain, chargeSeed.Lateral, chargeSeed.Intensity * retain);
        }

        internal bool ReadThrowPreparation(out int sequence, out float strength)
        {
            sequence = pumpSequence;
            strength = 0f;
            if (!HoldingUp || settleAt >= 0f && Now >= settleAt) return false;
            PumpPose pose = Pump;
            strength = pose.Load * pose.Lateral * Mathf.Lerp(.70f, 1f, stamina != null ? stamina.Value : 1f) /
                (1f + repeatCount * .40f);
            return strength > .15f;
        }

        public bool BeginBlock(object source)
        {
            if (!CanBlock || blockInput != null || Now < nextBlock || (stamina != null && stamina.Value < .12f)) return false;
            blockInput = source;
            challenged = null;
            pursuingLiveBall = false;
            blockAt = Now;
            blockUntil = Now + 1.45f;
            nextBlock = blockUntil + BlockRecovery;
            blockPoint = ball.PlayPosition;
            return true;
        }

        public void EndBlock(object source, bool cancel = false)
        {
            if (!ReferenceEquals(blockInput, source)) return;
            blockInput = null;
            blockUntil = cancel ? 0f : Mathf.Min(blockUntil, Now);
            nextBlock = Now + BlockRecovery;
        }

        internal float BlockPose(out Vector3 point)
        {
            point = blockPoint;
            if (!CanBlock || Now >= blockUntil + BlockRecovery || blockUntil <= 0f) return 0f;
            return Ease((Now - blockAt) / .17f) * (1f - Ease((Now - blockUntil) / BlockRecovery));
        }

        public bool BeginChallenge(bool push) => BeginChallenge(push, false);

        internal bool BeginChallenge(bool push, bool tactical)
        {
            if (tactical ? !Live || selection.InputLocked || selection.ActivePlayer == athlete ||
                    Opponent == null && (push || !LooseReachAvailable) : push ? !CanChallenge : !CanSteal) return false;
            if (Now < nextChallenge || steal == null || !athlete.IsFieldPlayer || !push && !steal.CanAttempt) return false;
            var paired = athlete.Motor.CenterContact.Opponent;
            if (push && !tactical && match.Rules.ProfessionalExclusions && paired != null && paired != Opponent &&
                PrototypeTeamTactics.Planar(paired.Motor.Position - athlete.Motor.Position).sqrMagnitude < .90f)
                return BeginCenterContact(paired, IllegalContact.Hold);
            challenged = push && SprintContact ? SprintOpponent : Opponent;
            pursuingLiveBall = !push && challenged == null;
            reachMotion = ball.MotionRevision;
            stealPoint = ball.PhysicsPosition;
            challengeAt = Now;
            nextChallenge = Now + (push ? steal.Cooldown : steal.ContactCooldown);
            challengeResolved = false;
            tackleContactReviewed = false;
            pushing = push;
            centerContactIntent = null;
            tacticalReach = tactical;
            leftStealArm = null;
            hasPreviousPalm = false;
            if (!push) steal.BeginReachAttempt();
            return true;
        }

        internal bool BeginCenterContact(SwimmerIdentity opponent, IllegalContact contact)
        {
            if (!Human || opponent == null || athlete.Interaction.HasBall || Now < nextChallenge) return false;
            challenged = opponent;
            pursuingLiveBall = false;
            challengeAt = Now;
            nextChallenge = Now + 1.6f;
            challengeResolved = false;
            pushing = true;
            centerContactIntent = contact;
            return true;
        }

        internal float ReachPose(out Vector3 point)
        {
            point = default;
            float t = Now - challengeAt;
            if ((!Live && !SprintContact) || challenged == null && !pursuingLiveBall || t >= (pushing ? PushDuration : StealDuration)) return 0f;
            if (pushing)
            {
                Vector3 nearSide = PrototypeTeamTactics.Planar(athlete.Motor.Position - challenged.Motor.Position).normalized;
                float surface = athlete.Motor.CenterContact.Opponent == challenged ? .24f : .19f;
                point = (challenged.Interaction.Visual != null ? challenged.Interaction.Visual.UpperTorso :
                    challenged.Motor.Position + Vector3.up * .17f) + nearSide * surface;
            }
            else
            {
                if (pursuingLiveBall && ball.Owner == null && !challengeResolved)
                {
                    float ahead = ball.IsAirbornePass ? Mathf.Clamp(.13f - t, 0f, .085f) : 0f;
                    stealPoint = ball.PredictPosition(ahead);
                }
                else if (challenged != null && ball.Owner == challenged.Interaction) stealPoint = ball.transform.position;
                point = stealPoint;
                return Ease(t / .105f) * (1f - Ease(Mathf.InverseLerp(.33f, StealDuration, t)));
            }
            return Ease(t / .13f) * (1f - Ease(Mathf.InverseLerp(.24f, .38f, t)));
        }

        internal bool ReachingForBall => (challenged != null || pursuingLiveBall) && !pushing;
        internal bool UseLeftStealArm(bool preferred) => leftStealArm ??= preferred;

        internal void ResolveBallReach(Vector3 palm, Vector3 shoulder)
        {
            float elapsed = Now - challengeAt;
            if (elapsed < .078f || elapsed > .385f || challengeResolved ||
                (pursuingLiveBall ? ball.Owner != null : challenged == null || ball.Owner != challenged.Interaction) ||
                (tacticalReach ? selection.ActivePlayer == athlete : !Human)) return;
            Vector3 offset = palm - (pursuingLiveBall ? ball.PhysicsPosition : ball.transform.position);
            // Use relative hand-to-ball travel. A dropped render frame cannot step over a moving contact.
            Vector3 previous = hasPreviousPalm && reachMotion == ball.MotionRevision && (previousPalmOffset - offset).sqrMagnitude <= .45f * .45f
                ? previousPalmOffset : offset;
            previousPalmOffset = offset;
            reachMotion = ball.MotionRevision;
            hasPreviousPalm = true;
            var result = steal.ResolveReachedBall(offset, previous, shoulder);
            challengeResolved = result is StealResult.Success or StealResult.Dislodged;
            if (!challengeResolved && result is StealResult.OutOfRange or StealResult.Shielded && challenged != null)
            {
                var visual = challenged.Interaction.Visual;
                Vector3 torso = visual != null ? visual.UpperTorso : challenged.Motor.Position + Vector3.up * .17f;
                Vector3 near = PrototypeTeamTactics.Planar(athlete.Motor.Position - challenged.Motor.Position).normalized;
                if ((palm - torso - near * .19f).sqrMagnitude <= .12f * .12f)
                    ResolveTackleContact(challenged, palm);
            }
        }

        internal bool IsTackling(SwimmerIdentity opponent) => Live && !selection.InputLocked && !pushing &&
            !challengeResolved && !tackleContactReviewed && challenged == opponent && Now >= challengeAt + .078f && Now <= challengeAt + .385f &&
            (tacticalReach ? selection.ActivePlayer != athlete : Human);

        internal void ResolveTackleContact(SwimmerIdentity opponent, Vector3 point)
        {
            if (!IsTackling(opponent) || ball.Owner != opponent.Interaction) return;
            tackleContactReviewed = true;
            if (match.Rules.TryPerimeterContact(athlete, opponent, point)) challengeResolved = true;
        }

        internal void ResolveReach(Vector3 palm, Vector3 point)
        {
            float elapsed = Now - challengeAt;
            if (challengeResolved || challenged == null || (centerContactIntent.HasValue ?
                !Human || !challenged.EligibleForPlay : !SprintContact && ball.Owner != challenged.Interaction) ||
                elapsed < .09f || elapsed > .27f) return;
            Vector3 delta = PrototypeTeamTactics.Planar(challenged.Motor.Position - athlete.Motor.Position);
            if (delta.sqrMagnitude < .04f || Vector3.Dot(athlete.Motor.Facing, delta.normalized) < .34f) return;
            float pad = athlete.Motor.CenterContact.Opponent == challenged ? .145f : .12f;
            if (delta.sqrMagnitude > 1.18f * 1.18f || (palm - point).sqrMagnitude > pad * pad) return;
            challengeResolved = true;
            if (SprintContact)
                match.Rules.TrySprintInterference(athlete, challenged, palm);
            else if (centerContactIntent.HasValue)
                match.Rules.ReportCenterContact(athlete, challenged, centerContactIntent.Value, palm);
            else match.Rules.TryContactChallenge(athlete, challenged, palm);
        }

        private void Update()
        {
            if (!CanFake || Charging && !charge.IsCharging)
                ClearFake();
            else if (fakePendingUntil >= 0f)
            {
                if (Now > fakePendingUntil) ClearFake();
                else TryStartFake();
            }
            else if (fakeAt >= 0f && !HoldingUp)
                ClearFake();
            else if (fakeInput != null && fakeAt >= 0f)
            {
                int cycle = Mathf.FloorToInt(FakeCycles(Now - fakeAt));
                if (cycle > currentCycle)
                {
                    currentCycle = cycle;
                    AdvanceFakeCue();
                }
            }

            if ((!Live && !SprintContact) || !SprintContact && challenged != null && (centerContactIntent.HasValue ?
                    !Human || !challenged.EligibleForPlay : ball.Owner != challenged.Interaction && (pushing || !challengeResolved)) ||
                Now > challengeAt + (pushing ? PushDuration : StealDuration))
            {
                challenged = null;
                pursuingLiveBall = false;
            }
            if (!CanBlock)
            {
                blockInput = null;
                blockUntil = 0f;
            }
            else if (Now < blockUntil)
            {
                bool flight = ball.Owner == null && ball.IsAirborne;
                Vector3 target = ball.PlayPosition;
                if (flight)
                {
                    Vector3 v = ball.Velocity;
                    float soon = Vector3.Dot(athlete.Motor.Position - ball.PhysicsPosition, v) / Mathf.Max(1f, v.sqrMagnitude);
                    target = ball.PredictPosition(Mathf.Clamp(soon - .018f, 0f, .20f));
                }
                blockPoint = Vector3.Lerp(blockPoint, target, 1f - Mathf.Exp(-(flight ? 23f : 10f) * Time.deltaTime));
                stamina?.SpendBlockEffort(Time.deltaTime);
            }
        }

        private static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);
    }
}

using System;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    public enum IllegalContact { Push, Hold, Misconduct, PenaltyInterference, ViolentAction, RestartInterference, PerimeterContact }
    public enum RefereeDecision { Ordinary, Exclusion, Penalty, Reentry, FreeThrow, BallOut, PenaltyWarning, PenaltyRetake, RestartDelay, NeutralThrow }
    public readonly struct RefereeEvent
    {
        public readonly RefereeDecision Decision;
        public readonly SwimmerIdentity Player;
        public readonly PrototypeTeam AwardedTeam;
        public readonly Vector3? IncidentPoint;
        public readonly Vector3? RestartPoint;
        public readonly IllegalContact? Contact;
        public RefereeEvent(RefereeDecision decision, SwimmerIdentity player, PrototypeTeam team)
            : this(decision, player, team, null, null, null) { }

        internal RefereeEvent(RefereeDecision decision, SwimmerIdentity player, PrototypeTeam team,
            Vector3? incidentPoint, Vector3? restartPoint, IllegalContact? contact)
        {
            Decision = decision;
            Player = player;
            AwardedTeam = team;
            IncidentPoint = incidentPoint;
            RestartPoint = restartPoint;
            Contact = contact;
        }
    }

    /// <summary>Prototype rule profile. Decisions/eligibility here; phases in PrototypeMatch; ownership in BallController.</summary>
    [DefaultExecutionOrder(-90), DisallowMultipleComponent]
    public sealed partial class MatchRules : MonoBehaviour
    {
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private PrototypeRoster roster;
        [SerializeField] private BallController ball;
        [SerializeField] private PlayerSelection selection;
        [SerializeField] private PoolBounds pool;
        [SerializeField] private PrototypeTeamTactics[] teams;
        [SerializeField] private bool ordinaryFouls = true;
        [SerializeField, Min(1f)] private float exclusionSeconds = 18f;
        [SerializeField, Min(1)] private int personalFoulLimit = 3;
        [SerializeField, Min(0.1f)] private float setupSeconds = 0.8f;
        [Tooltip("Use the marked competition re-entry areas and physical exclusion routes in the production arena.")]
        [SerializeField] private bool useCompetitionReentryArea;
        private Collider[] colliders;
        private bool[] colliderEnabled;
        private float readyAt, flightUntil;
        private float immediateReplacementUntil;
        private bool admittedBeforePenalty;
        private bool penalty;
        private MatchExclusion improperEntryPenalty;
        private SwimmerIdentity taker;
        private PrototypeGoalkeeper penaltyKeeper;
        private MobileMatchControls mobile;
        private float nextHold;
        private float penaltyAimX;
        public Vector3 PenaltyAimPoint => PenaltyGoal.transform.position + PenaltyGoal.transform.right * penaltyAimX + Vector3.up * PenaltyTargetHeight;
        public float PenaltyTargetHeight { get; private set; } = .36f;
        private void AimPenalty(Vector2 input, float step)
        {
            float halfWidth = PenaltyGoal.Width * .5f;
            penaltyAimX = Mathf.Clamp(penaltyAimX + input.x * step * 2.2f, -halfWidth * 1.15f, halfWidth * 1.15f);
            PenaltyTargetHeight = Mathf.Clamp(PenaltyTargetHeight + input.y * step * .8f, .09f, PenaltyGoal.Height + .12f);
        }
        public SwimmerIdentity Taker => taker;
        private const float OrdinaryDefenderClearance = 1f;
        public bool OrdinaryFreeThrow => !penalty && !match.IsPaused && taker != null &&
            (match.Phase is MatchPhase.FreeThrowSetup or MatchPhase.FreeThrowReady);
        public GoalMouth PenaltyGoal => Team(taker.Team).AttackingGoal;
        internal Vector3 AttackDirection(PrototypeTeam team) => Team(team).AttackingGoal.transform.forward;
        private SwimmerIdentity advantageOffender, advantageShooter;
        private float advantageDeadline;
        private int advantageShot;
        internal PrototypeTeam? PendingPenaltyTeam => advantageShooter != null ? advantageShooter.Team : null;
        private IllegalContact? advantageContact;
        private SwimmerIdentity goalAreaCandidate;
        private float goalAreaEnteredAt;
        internal bool ResolvePendingPenalty()
        {
            if (advantageShooter == null) return false;
            var shooter = advantageShooter;
            advantageShooter = null;
            return Award(advantageOffender, shooter, shooter, true, false, contact: advantageContact);
        }
        public int PersonalFoulLimit => personalFoulLimit;
        public bool IsPenalty => penalty && IsRulePhase;
        public bool IsRulePhase => match.Phase == MatchPhase.FreeThrowSetup || match.Phase == MatchPhase.FreeThrowReady ||
            match.Phase == MatchPhase.PenaltySetup || match.Phase == MatchPhase.PenaltyReady || match.Phase == MatchPhase.PenaltyFlight;
        public event Action<RefereeEvent> Decided;
        public int DecisionCount { get; private set; }
        public int PerimeterContactReviews { get; private set; }
        public int PerimeterHeldBallReviews { get; private set; }
        public int PerimeterAdvantageContinuations { get; private set; }
        public int DeferredPenaltyReviews { get; private set; }

        private void Awake()
        {
            mobile = FindAnyObjectByType<MobileMatchControls>();
            colliders = new Collider[roster.Members.Count]; colliderEnabled = new bool[colliders.Length];
            for (int i = 0; i < colliders.Length; i++)
            {
                var p = roster.Members[i]; p.Rules = this;
                colliders[i] = p.GetComponent<Collider>(); colliderEnabled[i] = colliders[i] != null && colliders[i].enabled;
            }
        }
        private void OnEnable()
        {
            match.NewMatch += ResetMatch; match.Changed += PhaseChanged; ball.PossessionChanged += PossessionChanged;
            match.GoalConfirmed += RecordMatchGoal;
            ball.Released += Released;
        }
        private void OnDisable()
        {
            match.NewMatch -= ResetMatch; match.Changed -= PhaseChanged; ball.PossessionChanged -= PossessionChanged;
            match.GoalConfirmed -= RecordMatchGoal;
            ResetPhysicalExchanges();
            ball.Released -= Released;
        }
        private PrototypeTeamTactics Team(PrototypeTeam team)
        { for (int i = 0; i < teams.Length; i++) if (teams[i].Team == team) return teams[i]; return null; }
        public int ActiveFields(PrototypeTeam team)
        { int count = 0; foreach (var p in roster.FieldPlayers) if (p.Team == team && p.EligibleForPlay) count++; return count; }
        public bool CanSelect(SwimmerIdentity player) => match.IsPeriodSprint ? player==match.SprintOff.HumanSprinter : match.IsCentreRestart ? player==match.CentreTaker : !IsRulePhase || taker == null || taker.Team != selection.HumanTeam || player == taker;
        public bool CanRelease(SwimmerBallInteraction player, BallReleaseKind kind)
        {
            var identity = player != null ? player.GetComponent<SwimmerIdentity>() : null;
            if (match.IsPaused || identity == null || !identity.EligibleForPlay) return false;
            if (match.IsPlaying) return kind != BallReleaseKind.Shot || CanScoreAfterRestart(identity, ball.PhysicsPosition);
            if (match.IsCentreRestart) return match.CanCentreRelease(player,kind);
            return identity == taker && AtRestartMark(identity) && (match.Phase == MatchPhase.FreeThrowReady &&
                CornerAreaClear() && (kind is BallReleaseKind.Pass or BallReleaseKind.Lob or BallReleaseKind.Drop or BallReleaseKind.SelfToss) ||
                match.Phase == MatchPhase.PenaltyReady && kind == BallReleaseKind.Shot);
        }
        public bool KeeperMayAct(PrototypeGoalkeeper keeper) => !match.IsPaused && keeper != null &&
            (match.Phase is MatchPhase.PenaltyReady or MatchPhase.PenaltyFlight) && keeper == penaltyKeeper;
        internal bool HoldOutsideAtHorn(SwimmerIdentity player) => match.EndingPenalty && player != taker && (penaltyKeeper == null || player != penaltyKeeper.Identity);
        public bool PenaltyStation(PrototypeGoalkeeper keeper) => IsPenalty && keeper == penaltyKeeper;
        public bool CanMove(SwimmerIdentity player) => match.IsPlaying || match.IsPeriodSprint ||
            match.GoalRecoveryActive && player.IsFieldPlayer || OrdinaryFreeThrow && (!player.IsFieldPlayer || player != taker ||
                match.Phase == MatchPhase.FreeThrowSetup) || match.Phase == MatchPhase.PenaltySetup && !match.EndingPenalty ||
            match.Phase == MatchPhase.PenaltySetup && player == taker ||
            !player.IsFieldPlayer && KeeperMayAct(player.GetComponent<PrototypeGoalkeeper>());

        internal Vector3 ProtectOrdinaryRestart(SwimmerIdentity player, Vector3 proposed, Vector3 previous)
        {
            if (!OrdinaryFreeThrow || player == taker || player.Team == taker.Team) return proposed;
            float limit = OrdinaryDefenderClearance;
            Vector3 mark = taker.Motor.Position;
            Vector3 delta = PrototypeTeamTactics.Planar(proposed - mark);
            if (delta.sqrMagnitude >= limit * limit) return proposed;
            Vector3 prior = PrototypeTeamTactics.Planar(previous - mark);
            if (prior.sqrMagnitude < limit * limit) return delta.sqrMagnitude > prior.sqrMagnitude ? proposed : previous;
            Vector3 rim = mark + (delta.sqrMagnitude > .0001f ? delta.normalized : prior.normalized) * limit;
            rim = pool.HasPhysicalBasin ? pool.ClampSwimmer(previous, rim, player.Motor.SwimRadius) :
                pool.ClampPosition(rim, player.Motor.SwimRadius);
            return PrototypeTeamTactics.Planar(rim - mark).sqrMagnitude >= limit * limit - .001f ? rim : previous;
        }

        internal Vector3 OrdinaryRestartTarget(SwimmerIdentity player, Vector3 preferred)
        {
            if (player.Team == taker.Team)
            {
                var goal = Team(taker.Team).AttackingGoal;
                if (BoundaryRestart?.Kind != BoundaryRestartKind.CornerThrow || !InGoalArea(goal, preferred)) return preferred;
                Vector3 outside = goal.transform.InverseTransformPoint(preferred);
                outside.z = -2.3f;
                return goal.transform.TransformPoint(outside);
            }
            Vector3 mark = taker.Motor.Position;
            Vector3 current = PrototypeTeamTactics.Planar(player.Motor.Position - mark);
            const float standOff = OrdinaryDefenderClearance + .15f;
            if (current.sqrMagnitude < standOff * standOff)
                return mark + (current.sqrMagnitude > .001f ? current.normalized : -Team(taker.Team).AttackDirection) *
                    (standOff + .18f);
            Vector3 desired = PrototypeTeamTactics.Planar(preferred - mark);
            return desired.sqrMagnitude >= standOff * standOff ? preferred : mark +
                (desired.sqrMagnitude > .001f ? desired.normalized : Team(player.Team).AttackDirection) * standOff;
        }

        internal bool TryContactChallenge(SwimmerIdentity offender, SwimmerIdentity carrier, Vector3 contact)
        {
            if (ball.Owner != carrier.Interaction || !pool.ContainsPartOfBall(contact, 0f) ||
                !pool.ContainsPartOfBall(offender.Motor.Position, 0f)) return false;
            if (offender.Motor.CenterContact.Opponent == carrier)
                return ReportCenterContact(offender, carrier, IllegalContact.Push, contact);
            return ReportContact(offender, carrier, IllegalContact.Push);
        }

        internal bool TrySprintInterference(SwimmerIdentity offender, SwimmerIdentity victim, Vector3 point)
        {
            if (!match.IsSprintRace || match.IsPaused || ball.Owner != null || !victim.EligibleForPlay ||
                offender != match.SprintOff.Sprinter(offender.Team) || victim != match.SprintOff.Sprinter(victim.Team) ||
                offender.Team == victim.Team || !pool.ContainsPartOfBall(point, 0f)) return false;
            Vector3 against = offender.Motor.Facing;
            if (Vector3.Dot(victim.Motor.Velocity, against) > -.25f) return false;
            // The evaluated arm deliberately crosses the incoming swimmer's path.
            // The competition rule treats impeding an opponent without the ball as an exclusion.
            if (!ProfessionalExclusions && !ordinaryFouls) return false;
            return Award(offender, victim, victim, false, ProfessionalExclusions, contact: IllegalContact.Push);
        }

        internal void ReviewOpeningRelease(Vector3 landing)
        {
            if (!match.IsSprintRace || match.IsPaused) return;
            float displacement = Mathf.Abs(Vector3.Dot(landing - match.PeriodCenter, teams[0].AttackDirection));
            if (displacement < .60f) return;
            match.BeginRuleRestart(false);
            penalty = false;
            taker = null;
            neutralExclusionRestart = true;
            neutralExclusionMark = match.PeriodCenter;
            readyAt = match.PresentationTime + setupSeconds;
            match.ShotClock.ResetPossession();
            Emit(RefereeDecision.NeutralThrow, null, default, landing, neutralExclusionMark);
        }

        private static readonly Unity.Profiling.ProfilerMarker TackleReview = new("WaterPolo.TackleReview");

        internal bool TryPerimeterContact(SwimmerIdentity offender, SwimmerIdentity carrier, Vector3 point)
        {
            using var sample = TackleReview.Auto();
            if (!ProfessionalExclusions || match.IsPractice || !pool.ContainsPartOfBall(point, 0f)) return false;
            PerimeterContactReviews++;
            return ReportContact(offender, carrier, IllegalContact.PerimeterContact);
        }

        private bool HoldingBall(SwimmerIdentity player) => ball.IsHoldingForContact(player.Interaction);

        /// <summary>A real close-contact command is required. Failed/out-of-range steals alone never award fouls.</summary>
        public bool ReportContact(SwimmerIdentity offender, SwimmerIdentity victim, IllegalContact contact)
        {
            if (match.IsPractice || !match.IsPlaying || offender == null || victim == null ||
                !offender.isActiveAndEnabled || !victim.isActiveAndEnabled || !offender.EligibleForPlay || !victim.EligibleForPlay || offender.Team == victim.Team ||
                !roster.Contains(offender) || !roster.Contains(victim) ||
                PrototypeTeamTactics.Planar(offender.Motor.Position - victim.Motor.Position).sqrMagnitude > 1.96f) return false;
            var carrier = ball.Owner != null ? ball.Owner.GetComponent<SwimmerIdentity>() : null;
            if (!ProfessionalExclusions && (!offender.IsFieldPlayer || carrier == null || carrier.Team != victim.Team))
                return false;
            var possession = carrier != null ? carrier.Team : match.ShotClock?.PossessionTeam;
            if (possession == null || contact == IllegalContact.PenaltyInterference) return false;
            bool attacking = possession == offender.Team;
            if (contact == IllegalContact.PerimeterContact)
            {
                if (attacking || carrier != victim) return false;
                if (HoldingBall(victim))
                {
                    PerimeterHeldBallReviews++;
                    return false;
                }
                Vector3 towardGoal = PrototypeTeamTactics.Planar(Team(victim.Team).AttackingGoal.transform.position - victim.Motor.Position);
                Vector3 axis = towardGoal.normalized;
                Vector3 separation = PrototypeTeamTactics.Planar(offender.Motor.Position - victim.Motor.Position);
                float ahead = Vector3.Dot(separation, axis);
                if (ahead <= 0f || ahead >= towardGoal.magnitude) return false;
                // A glancing contact can leave a clear goalward drive. Keep the immediate scoring opportunity.
                if (towardGoal.sqrMagnitude < 25f && Vector3.Dot(victim.Motor.Velocity, axis) > 1.35f &&
                    (separation - axis * ahead).sqrMagnitude > .50f * .50f &&
                    Team(victim.Team).LaneClear(victim.Motor.Position, Team(victim.Team).ShotTarget(), .48f))
                {
                    PerimeterAdvantageContinuations++;
                    return true;
                }
            }
            bool misconduct = contact is IllegalContact.Misconduct or IllegalContact.ViolentAction;
            bool shooting = !attacking && carrier == victim && IsShooting(victim);
            bool isPenalty = contact == IllegalContact.ViolentAction ||
                !attacking && !misconduct && carrier == victim && ProbableGoal(victim, offender, shooting);
            if (advantageShooter != null) return false;
            if (isPenalty && shooting && !misconduct)
            {
                DeferredPenaltyReviews++;
                advantageOffender = offender;
                advantageShooter = victim;
                advantageShot = ball.ShotSequence;
                advantageDeadline = match.PresentationTime + 1.25f;
                advantageContact = contact;
                return true;
            }
            bool exclusion = misconduct || contact == IllegalContact.Hold &&
                (!ProfessionalExclusions ? carrier != victim : !attacking && !HoldingBall(victim));
            if (ProfessionalExclusions && contact == IllegalContact.Hold && HoldingBall(victim) && !isPenalty) return false;
            if (!isPenalty && !exclusion && !ordinaryFouls) return false;
            return Award(offender, victim, carrier != null && carrier.Team == victim.Team ? carrier : victim,
                isPenalty, exclusion, misconduct, contact);
        }
        private bool Award(SwimmerIdentity offender, SwimmerIdentity victim, SwimmerIdentity carrier, bool isPenalty,
            bool exclusion, bool misconduct = false, IllegalContact? contact = null, MatchExclusion continuingExclusion = null)
        {
            penaltyAimX = 0f;
            PenaltyTargetHeight = .36f;
            penalty = isPenalty; taker = carrier; penaltyKeeper = null;
            admittedBeforePenalty = false;
            immediateReplacementUntil = match.PresentationTime + 14f;
            // Capture the restart location before stopping clears the live ball and cancels shot charging.
            Vector3 location = ball.PhysicsPosition;
            Vector3 incident = offender.Motor.Position;
            bool allowSecond = !penalty && ball.Owner?.Identity.Team == victim.Team;
            match.BeginRuleRestart(penalty, true);
            if (penalty || exclusion)
            {
                offender.PersonalFouls++;
                offender.PermanentlyRemoved |= misconduct || offender.PersonalFouls >= personalFoulLimit;
                if (continuingExclusion != null)
                    ContinueExclusionAfterImproperEntry(offender, continuingExclusion);
                else if (ProfessionalExclusions && (exclusion || offender.PermanentlyRemoved))
                    RegisterExclusion(offender, isPenalty, contact);
                else
                {
                    if (exclusion) offender.ExclusionRemaining = exclusionSeconds;
                    if (!offender.EligibleForPlay) Park(offender);
                }
            }
            ReleaseTeam(victim.Team, ExclusionReturn.AwardedThrow);
            if (penalty)
            {
                var goal = Team(victim.Team).AttackingGoal;
                PrepareManagedRestart(victim.Team, goal.transform.position - goal.transform.forward * 5.20f,
                    location, carrier, setupSeconds);
                if (taker != null && match.EndingPenalty) ArrangeRestart();
            }
            else
                PrepareManagedRestart(victim.Team, FreeThrowMark(victim.Team, location, offender.Team != victim.Team),
                    location, carrier, exclusion ? setupSeconds : 0f, allowSecond);
            if (taker == null) { match.EndRuleRestart(); return false; }
            if (match.ShotClock != null)
                match.ShotClock.AwardFoul(victim.Team, exclusion && !isPenalty);
            Emit(penalty ? RefereeDecision.Penalty : exclusion ? RefereeDecision.Exclusion : RefereeDecision.Ordinary,
                offender, victim.Team, incident, restartMark, contact);
            if (penalty || exclusion) RecordDiscipline(offender, penalty);
            selection.RefreshEligibility();
            if (!penalty && !exclusion) AdvanceManagedSetup();
            return true;
        }

        private void RefreshPenaltyKeeper()
        {
            PrototypeGoalkeeper eligible = null;
            foreach (var player in roster.Members)
                if (!player.IsFieldPlayer && player.Team != taker.Team && player.EligibleForPlay)
                    eligible = player.GetComponent<PrototypeGoalkeeper>();
            if (penaltyKeeper == eligible) return;
            penaltyKeeper = eligible;
            penaltyKeeper?.PreparePenalty();
        }
        private SwimmerIdentity FindTaker(PrototypeTeam team, Vector3 point)
        {
            SwimmerIdentity best = null; float distance = float.PositiveInfinity;
            foreach (var p in roster.FieldPlayers)
            { if (p.Team != team || !p.EligibleForPlay) continue; float d = (p.Motor.Position - point).sqrMagnitude; if (d < distance) { best = p; distance = d; } }
            return best != null ? best : NearestTaker(point, team);
        }
        private bool IsShooting(SwimmerIdentity victim)
        {
            if (ball.CenterShootingAction(victim.Interaction)) return true;
            if (victim.TryGetComponent<ShotCharge>(out var charge) && charge.IsCharging) return true;
            return victim.TryGetComponent<PrototypeSwimmerAI>(out var ai) && ai.isActiveAndEnabled && ai.Behaviour == SwimmerAIBehaviour.Shoot;
        }

        private bool ProbableGoal(SwimmerIdentity victim, SwimmerIdentity offender, bool shooting)
        {
            var team = Team(victim.Team); Vector3 toGoal = PrototypeTeamTactics.Planar(team.AttackingGoal.transform.position - victim.Motor.Position);
            float depth = -team.AttackingGoal.transform.InverseTransformPoint(victim.Motor.Position).z;
            Vector3 defender = team.AttackingGoal.transform.InverseTransformPoint(offender.Motor.Position);
            if (ProfessionalExclusions &&
                (defender.z < -6f || defender.z > 0f || Mathf.Abs(defender.x) > team.AttackingGoal.Width * .5f + 2f))
                return false;
            if (depth <= 0f || depth > 6f || toGoal.magnitude > 7f || Vector3.Dot(victim.Motor.Facing, toGoal.normalized) < 0.8f ||
                Vector3.Dot(offender.Motor.Position - victim.Motor.Position, toGoal.normalized) > -0.15f) return false;
            // A non-shooting carrier must have a clear, central close-range chance and be driving forward.
            if (!shooting && (depth > 2f || Mathf.Abs(team.AttackingGoal.transform.InverseTransformPoint(victim.Motor.Position).x) > team.AttackingGoal.Width * .5f ||
                Vector3.Dot(victim.Motor.Velocity, toGoal.normalized) < 1f)) return false;
            foreach (var p in roster.FieldPlayers)
            {
                if (p.Team == victim.Team || p == offender || !p.EligibleForPlay) continue;
                Vector3 d = PrototypeTeamTactics.Planar(p.Motor.Position - victim.Motor.Position);
                float along = Vector3.Dot(d, toGoal.normalized);
                if (along > 0f && along < toGoal.magnitude && (d - toGoal.normalized * along).sqrMagnitude < 2.25f) return false;
            }
            return true;
        }
        // Intentional hold is a gameplay command available to humans and AI; it is never a random referee roll.
        public bool TryHold(SwimmerIdentity offender)
        {
            if (match.IsPractice || !match.IsPlaying || Time.time < nextHold || offender == null || !offender.EligibleForPlay) return false;
            SwimmerIdentity paired = offender.Motor.CenterContact.Opponent;
            if (paired != null && offender.TryGetComponent<SwimmerCombatActions>(out var combat))
                return combat.BeginCenterContact(paired, match.ShotClock.PossessionTeam == offender.Team ? IllegalContact.Push : IllegalContact.Hold);
            SwimmerIdentity nearest = null; float distance = 1.96f;
            foreach (var p in roster.Members)
            { if (p.Team == offender.Team || !p.EligibleForPlay) continue; float d = (p.Motor.Position - offender.Motor.Position).sqrMagnitude; if (d < distance) { nearest = p; distance = d; } }
            if (nearest == null) return false;
            if (ProfessionalExclusions && offender.TryGetComponent<SwimmerCombatActions>(out var reach))
                return reach.BeginCenterContact(nearest, match.ShotClock.PossessionTeam == offender.Team ? IllegalContact.Push : IllegalContact.Hold);
            nextHold = Time.time + 1.6f;
            return ReportContact(offender, nearest, IllegalContact.Hold);
        }

        internal bool ReportCenterContact(SwimmerIdentity offender, SwimmerIdentity victim, IllegalContact kind, Vector3 palm)
        {
            if (match.IsPractice || !match.IsPlaying || advantageShooter != null || !offender.EligibleForPlay || !victim.EligibleForPlay ||
                offender.Team == victim.Team || !pool.ContainsPartOfBall(palm, 0f) ||
                PrototypeTeamTactics.Planar(victim.Motor.Position - offender.Motor.Position).sqrMagnitude > 1.43f) return false;
            var possession = ball.Owner != null ? ball.Owner.Identity.Team : match.ShotClock.PossessionTeam;
            if (!possession.HasValue && (!ProfessionalExclusions || kind != IllegalContact.Hold)) return false;
            bool attacking = possession == offender.Team;
            bool victimHolding = HoldingBall(victim);
            var attackingGoal = Team(victim.Team).AttackingGoal;
            var frame = attackingGoal.transform;
            Vector3 towardGoal = PrototypeTeamTactics.Planar(frame.position - victim.Motor.Position).normalized;
            Vector3 attackerHead = victim.Interaction.Visual != null ? victim.Interaction.Visual.HeadPosition : victim.Motor.Position;
            Vector3 defenderHead = offender.Interaction.Visual != null ? offender.Interaction.Visual.HeadPosition : offender.Motor.Position;
            Vector3 defenseLocal = frame.InverseTransformPoint(defenderHead);
            Vector3 attackLocal = frame.InverseTransformPoint(attackerHead);
            bool insidePenalty = defenseLocal.z <= 0f && defenseLocal.z > -6f &&
                Mathf.Abs(defenseLocal.x) < attackingGoal.Width * .5f + 2f;
            bool shooting = ball.CenterShootingAction(victim.Interaction);
            bool rearShot = !attacking && insidePenalty && shooting && defenseLocal.z < attackLocal.z - .04f &&
                Vector3.Dot(victim.Motor.RenderedFacing, towardGoal) > .72f;
            if (rearShot)
            {
                DeferredPenaltyReviews++;
                advantageOffender = offender;
                advantageShooter = victim;
                advantageShot = ball.ShotSequence;
                advantageDeadline = match.PresentationTime + 1.25f;
                advantageContact = kind;
                return true;
            }
            bool probable = !attacking && insidePenalty && victimHolding && ProbableGoal(victim, offender, shooting);
            if (victimHolding && !probable) return false;
            var owner = ball.Owner != null && ball.Owner.Identity.Team == victim.Team ? ball.Owner.Identity : victim;
            bool exclusion = kind == IllegalContact.Hold && (!ProfessionalExclusions || !attacking);
            if (!probable && exclusion && ProfessionalExclusions) return QueueEvaluatedHold(offender, victim);
            return (probable || exclusion || ordinaryFouls) && Award(offender, victim, owner, probable, exclusion, contact: kind);
        }
        private void ArrangeRestart()
        {
            int rank = 0;
            foreach (var player in roster.Members)
            {
                if (player == taker || !player.EligibleForPlay || player == penaltyKeeper?.Identity) continue;
                Vector3 outside = new(pool.transform.position.x + pool.Width * .5f + .65f, pool.Waterline,
                    Mathf.Sign(Team(player.Team).DefendedGoal.transform.position.z) * (1f + rank++ % 7));
                player.GetComponent<Rigidbody>().position = outside;
            }
        }

        private void Update()
        {
            if (match.IsPaused) return;
            UpdateSubstitutionCoach();
            if (advantageShooter != null && match.IsPlaying)
            {
                if (match.PresentationTime >= advantageDeadline ||
                    (ball.Owner != null && ball.Owner != advantageShooter.Interaction))
                {
                    ResolvePendingPenalty();
                    return;
                }
            }
            if (!IsRulePhase && match.IsPlaying && CheckCenterGoalArea()) return;
            if (!IsRulePhase) return;
            if (match.Phase == MatchPhase.PenaltyFlight)
            {
                var goal = PenaltyGoal.transform;
                Vector3 local = goal.InverseTransformPoint(ball.PhysicsPosition);
                bool away = Vector3.Dot(ball.Velocity, goal.forward) < -.25f;
                if (ball.Owner != null || local.z > .6f || away || match.PresentationTime >= flightUntil)
                {
                    if (TryRetakePenalty()) return;
                    if (ball.Owner != null && ball.Owner.Identity.Team != taker.Team)
                        ReleaseTeam(ball.Owner.Identity.Team, ExclusionReturn.RecoveredPossession);
                    if (match.ShotClock != null) match.ShotClock.FinishPenalty(taker.Team, ball.Owner);
                    match.EndRuleRestart();
                }
                return;
            }
            if (neutralExclusionRestart)
            {
                if (match.PresentationTime < readyAt) return;
                neutralExclusionRestart = false;
                ball.ResetForRestart(neutralExclusionMark);
                match.EndRuleRestart(awaitNeutralTouch: true);
                return;
            }
            if (taker == null) { match.EndRuleRestart(); return; }
            if (!taker.EligibleForPlay)
            {
                var fallback = NearestTaker(penalty ? restartMark : awardBallPoint, taker.Team);
                if (fallback == null) { match.EndRuleRestart(); return; }
                taker = fallback;
                penaltySignalAt = 0f;
                ball.StageRestartMark(restartMark);
                if (penalty) match.ResetRuleSetup(true);
                else match.ReopenRuleRestart();
                SelectRestartTaker();
            }
            float deadline = decisionUntil > 0f ? decisionUntil : approachUntil;
            // Let an already accepted throwing motion finish within a bounded release window.
            if (match.PresentationTime >= deadline + (ball.HasPendingThrow ? .85f : 0f))
            {
                RestartDelayTurnover();
                return;
            }
            DriveRestartTaker();
            CheckRestartClearance();
            if (match.Phase == MatchPhase.FreeThrowReady &&
                BoundaryRestart?.Kind is (BoundaryRestartKind.CornerThrow or BoundaryRestartKind.GoalThrow) &&
                (!AtRestartMark(taker) || !CornerAreaClear()))
            {
                match.ReopenRuleRestart();
                return;
            }
            if (match.Phase is MatchPhase.FreeThrowSetup or MatchPhase.PenaltySetup)
            {
                if (match.PresentationTime < readyAt) return;
                if (improperEntryPenalty is { Stage: ExclusionStage.LeavingField }) return;
                if (penalty && WaitingForImmediateReplacement()) return;
                if (ball.AwaitingReplacement)
                {
                    ball.StageRestartMark(restartMark);
                    SelectRestartTaker();
                }
                if (penalty && admittedBeforePenalty)
                {
                    RefreshPenaltyKeeper();
                    if (match.EndingPenalty) ArrangeRestart();
                }
                AdvanceManagedSetup();
                return;
            }
            if (match.Phase == MatchPhase.PenaltyReady && penaltyKeeper != null && penaltyKeeper.Identity.Team == selection.HumanTeam)
            {
                var keyboard = UnityEngine.InputSystem.Keyboard.current;
                float lean = mobile != null ? mobile.KeeperLean : 0f;
                if (keyboard != null && ((keyboard.FindKeyOnCurrentKeyboardLayout("A")??keyboard.aKey).isPressed || keyboard.leftArrowKey.isPressed)) lean = -1f;
                if (keyboard != null && ((keyboard.FindKeyOnCurrentKeyboardLayout("D")??keyboard.dKey).isPressed || keyboard.rightArrowKey.isPressed)) lean = 1f;
                penaltyKeeper.ChoosePenaltySide(lean);
            }
            if (taker.Team == selection.HumanTeam || ball.HasPendingThrow || match.PresentationTime < aiReleaseAt) return;
            var team = Team(taker.Team);
            var receiver = penalty ? null : FindOutlet();
            Vector3 target = penalty ? team.ShotTarget() : receiver != null ? receiver.Motor.Position : taker.Motor.Position + (BoundaryRestart.HasValue ? RestartDirection(BoundaryRestart.Value.Mark) : team.AttackDirection) * 5f;
            Vector3 aim = PrototypeTeamTactics.Planar(target - taker.Motor.Position).normalized;
            taker.Motor.SetFacingDirection(aim);
            if (Vector3.Dot(taker.Motor.Facing, aim) < 0.998f) return;
            if (penalty)
            {
                penaltyAimX = PenaltyGoal.transform.InverseTransformPoint(target).x;
                taker.Interaction.TryShoot(team.AIShotSpeed, ShotType.Normal, BallActionSource.RuleRestart);
            }
            else if (receiver == null && TryPutRestartInPlay(false, BallActionSource.RuleRestart)) return;
            else if (receiver == null || !taker.GetComponent<SwimmerPassing>().TryPassTo(receiver, BallActionSource.RuleRestart))
                ball.TryPass(taker.Interaction, aim, 8f, null, 0.08f, 2.5f, source: BallActionSource.RuleRestart);
        }

        private bool CheckCenterGoalArea()
        {
            if (!ball.ProfessionalThrows || !ordinaryFouls || match.AwaitingOpeningPossession ||
                advantageShooter != null || !match.ShotClock.PossessionTeam.HasValue) return false;
            var offense = Team(match.ShotClock.PossessionTeam.Value);
            var goal = offense.AttackingGoal;
            var frame = goal.transform;
            Vector3 ballLocal = frame.InverseTransformPoint(ball.PhysicsPosition);
            SwimmerIdentity candidate = null;
            foreach (var p in roster.FieldPlayers)
            {
                if (!p.EligibleForPlay || p.Team != offense.Team ||
                    (p != offense.PrimaryCenter && p != offense.SecondaryCenter) || p.Interaction == ball.Owner) continue;
                Vector3 local = frame.InverseTransformPoint(p.Motor.Position);
                if (local.z >= -1.95f && local.z <= .08f)
                {
                    if (Mathf.Abs(local.x) >= goal.Width * .5f + goal.PostThickness ||
                        local.z <= ballLocal.z + .13f) continue;
                    if (ball.LastReleaser == p.Interaction && Time.time - ball.ReleaseStartedAt < .48f) continue;
                    candidate = p;
                    break;
                }
            }
            if (goalAreaCandidate != candidate)
            {
                goalAreaCandidate = candidate;
                goalAreaEnteredAt = match.PresentationTime;
            }
            if (candidate == null || match.PresentationTime < goalAreaEnteredAt + .20f) return false;
            PrototypeTeam defense = offense.Team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue;
            var receiver = FindTaker(defense, ball.PhysicsPosition);
            if (receiver == null) return false;
            goalAreaCandidate = null;
            return Award(candidate, receiver, receiver, false, false);
        }
        private SwimmerIdentity FindOutlet()
        {
            SwimmerIdentity best = null; float score = float.NegativeInfinity;
            foreach (var p in roster.FieldPlayers)
            {
                if (p == taker || p.Team != taker.Team || !p.EligibleForPlay) continue;
                float d = PrototypeTeamTactics.Planar(p.Motor.Position - taker.Motor.Position).magnitude;
                if (d < 2.5f || d > 11f) continue;
                var team = Team(taker.Team);
                if (!team.LaneClear(taker.Motor.Position, p.Motor.Position, .48f)) continue;
                Vector3 direction = PrototypeTeamTactics.Planar(p.Motor.Position - taker.Motor.Position);
                float progress = Vector3.Dot(direction, team.AttackDirection);
                float s = -d - team.Pressure(p.Motor.Position) * 4f + Mathf.Clamp(progress, -3f, 5f) * .35f;
                if (s > score) { best = p; score = s; }
            }
            return best;
        }
        private void Released(SwimmerBallInteraction player, BallReleaseKind kind)
        {
            if (advantageShooter != null && player == advantageShooter.Interaction && kind == BallReleaseKind.Shot && ball.ShotSequence != advantageShot)
                advantageDeadline = match.PresentationTime + 1.5f;
            if (player != taker?.Interaction) return;
            if (match.Phase == MatchPhase.FreeThrowReady &&
                kind is (BallReleaseKind.Pass or BallReleaseKind.Lob or BallReleaseKind.Drop or BallReleaseKind.SelfToss) &&
                ball.LastReleaseSource != BallActionSource.PossessionLoss)
            {
                restartScorer = taker;
                selfRestart = kind is BallReleaseKind.Drop or BallReleaseKind.SelfToss;
                scoringRestartKind = BoundaryRestart?.Kind;
                outsideSixAtRelease = BehindSix(taker, ball.ShotOrigin);
                match.EndRuleRestart();
            }
            else if (match.Phase == MatchPhase.PenaltyReady)
            {
                if (improperEntryPenalty != null)
                {
                    improperEntryPenalty.AwaitingImproperEntryThrow = false;
                    improperEntryPenalty = null;
                }
                flightUntil = match.PresentationTime + 3f;
                match.LaunchPenalty();
            }
        }
        public void TickLive(float seconds)
        {
            if(!match.IsPlaying || seconds<=0f)return;
            foreach (var p in roster.Members)
            {
                if (p.ActiveExclusion is MatchExclusion record)
                {
                    if (record.Authorization == ExclusionReturn.Pending)
                    {
                        record.Remaining = p.ExclusionRemaining = Mathf.Max(0f, record.Remaining - seconds);
                        if (record.Remaining <= 0f) Authorize(p, record, ExclusionReturn.TimeServed);
                    }
                    continue;
                }
                if (p.ExclusionRemaining <= 0f) continue;
                p.ExclusionRemaining = Mathf.Max(0f, p.ExclusionRemaining - seconds);
                if (p.ExclusionRemaining <= 0f && !p.AwaitingExit && (!p.PermanentlyRemoved || incoming.ContainsKey(p))) Reenter(p);
            }
        }
        private void PossessionChanged(SwimmerBallInteraction previous, SwimmerBallInteraction next)
        {
            if (match.IsPlaying && next != null && next.Identity.EligibleForPlay)
            {
                ReleaseOpposingExclusions(next.Identity.Team);
                ReleaseTeam(next.Identity.Team, ExclusionReturn.RecoveredPossession);
            }
        }
        public void GoalScored()
        {
            advantageShooter = null;
            ReleaseTeam(PrototypeTeam.Blue, ExclusionReturn.Goal);
            ReleaseTeam(PrototypeTeam.White, ExclusionReturn.Goal);
        }
        private void ReleaseTeam(PrototypeTeam team, ExclusionReturn cause)
        {
            foreach (var p in roster.Members)
            {
                if (p.Team != team || p.EligibleForPlay || p.EnteringField) continue;
                if (p.ActiveExclusion is MatchExclusion record)
                {
                    if (record.OpposingExclusionGroup != 0 && cause == ExclusionReturn.RecoveredPossession) continue;
                    Authorize(p, record, cause);
                    continue;
                }
                bool goal = cause == ExclusionReturn.Goal;
                p.ExclusionRemaining = 0f;
                if (p.PermanentlyRemoved && !incoming.ContainsKey(p)) continue;
                if (goal || !p.AwaitingExit)
                {
                    p.AwaitingExit = false;
                    Reenter(p, goal);
                }
            }
        }
        private void Reenter(SwimmerIdentity player, bool immediate = false)
        {
            bool flying = exchanges.TryGetValue(player, out var exchange) && exchange.Flying;
            Vector3 entry = flying ? Gate(player, true) - Vector3.right * 1.3f :
                Team(player.Team).DefendedGoal.transform.position - Team(player.Team).DefendedGoal.transform.forward * .8f + Vector3.right * (pool.Width * .5f - 1.2f);
            if (player.EnteringField) return;
            SwapAtEntry(player);
            if (IsPenalty && player != taker && player != penaltyKeeper?.Identity)
            {
                // A replacement admitted before the throw is still a non-participant.
                entry = PenaltyGoal.transform.TransformPoint(new Vector3(7.6f, 0f, -9.2f));
                if (match.EndingPenalty)
                {
                    entry.x = pool.transform.position.x + pool.Width * .5f + .65f;
                    entry.z = Team(player.Team).DefendedGoal.transform.position.z * .6f;
                }
                entry.y = pool.Waterline;
            }
            if (useCompetitionReentryArea && !immediate)
            {
                player.EnteringField = true;
                player.EntryPoint = entry;
                return;
            }
            FinishEntry(player, entry);
        }
        private void FinishEntry(SwimmerIdentity player, Vector3 entry)
        {
            player.EnteringField = false;
            player.Motor.ResetPose(entry,
                Quaternion.LookRotation(Team(player.Team).AttackDirection));
            RestoreCollider(player); selection.RefreshEligibility();
            Emit(RefereeDecision.Reentry, player, player.Team);
        }
        private void Park(SwimmerIdentity player)
        {
            player.Motor.StopMotion(); player.GetComponent<ShotCharge>()?.CancelCharge();
            if (useCompetitionReentryArea)
            {
                player.AwaitingExit = true;
                var hitbox = player.GetComponent<Collider>();
                if (hitbox != null) hitbox.enabled = false;
                return;
            }
            player.GetComponent<Rigidbody>().position = WaitingPoint(player);
            var collider = player.GetComponent<Collider>(); if (collider != null) collider.enabled = false;
        }
        private Vector3 WaitingPoint(SwimmerIdentity player)
        {
            Vector3 point = Team(player.Team).DefendedGoal.transform.position;
            point.x = pool.transform.position.x + pool.Width * 0.5f + 1.5f + player.CapNumber * 0.45f;
            if (useCompetitionReentryArea)
            {
                point.x = pool.transform.position.x + pool.Width * .5f - .35f - (player.CapNumber % 3) * .6f;
                point += Team(player.Team).DefendedGoal.transform.forward * (.5f + (player.CapNumber / 3 % 2) * .3f);
            }
            point.y = pool.Waterline;
            return point;
        }
        private void FixedUpdate()
        {
            if (match.IsPractice) return;
            ApplyQueuedExclusions();
            if (!useCompetitionReentryArea || match.IsPaused || match.GoalPresentationActive ||
                match.Phase is MatchPhase.PreMatch or MatchPhase.FullTime) return;
            AdvancePhysicalExchanges();
            foreach (var player in roster.Members)
            {
                if (player.EligibleForPlay) continue;
                if (player.Exchanging) continue;
                if (player.ActiveExclusion is MatchExclusion record)
                {
                    AdvanceProfessionalExclusion(player, record);
                    continue;
                }
                var body = player.GetComponent<Rigidbody>();
                bool flying = exchanges.TryGetValue(player, out var exchange) && exchange.Flying;
                if (player.EnteringField)
                {
                    Vector3 arrival = Vector3.MoveTowards(body.position, player.EntryPoint, 3.5f * Time.fixedDeltaTime);
                    if (arrival == player.EntryPoint) FinishEntry(player, arrival);
                    else body.MovePosition(arrival);
                    continue;
                }
                Vector3 destination = Gate(player, flying);
                bool ready = AdvanceReserve(player, destination);
                Vector3 delta = destination - body.position;
                if (delta.sqrMagnitude > .0025f)
                {
                    body.MovePosition(Vector3.MoveTowards(body.position, destination, 3.5f * Time.fixedDeltaTime));
                    if (new Vector2(delta.x, delta.z).sqrMagnitude > .01f)
                        body.MoveRotation(Quaternion.LookRotation(new Vector3(delta.x, 0, delta.z)));
                    continue;
                }
                if (!ready) continue;
                if (player.AwaitingExit) SubstitutionStage?.Invoke(player, "At exit");
                player.AwaitingExit = false;
                if ((!player.PermanentlyRemoved || incoming.ContainsKey(player)) && player.ExclusionRemaining <= 0f) Reenter(player);
            }
        }
        private void RestoreCollider(SwimmerIdentity player)
        { for (int i = 0; i < colliders.Length; i++) if (roster.Members[i] == player && colliders[i] != null) colliders[i].enabled = colliderEnabled[i]; }
        private void PhaseChanged()
        {
            goalAreaCandidate = null;
            if (!IsRulePhase)
            {
                BoundaryRestart = null;
                taker = null;
                decisionUntil = 0f;
                penaltyEncroacher = penaltyWarned = null;
                if (!match.IsPlaying) restartScorer = null;
            }
            if (match.Phase == MatchPhase.FullTime)
            {
                ClosePhysicalExchanges();
                SetCoachOffer(null);
            }
            if (!useCompetitionReentryArea) foreach (var p in roster.Members) if (!p.EligibleForPlay) Park(p);
        }
        private void ResetMatch()
        {
            ResetBench();
            ResetExclusions();
            ResetExclusionDecisions();
            advantageShooter = null; taker = restartScorer = null; penaltyKeeper = null; penalty = false; nextHold = 0f; DecisionCount = 0;
            PerimeterContactReviews = PerimeterHeldBallReviews = PerimeterAdvantageContinuations = DeferredPenaltyReviews = 0;
            ResetSubstitutionCoach();
            foreach (var p in roster.Members) { p.ActiveExclusion = null; p.Exchanging = false; p.EnteringField = false; p.AwaitingExit = false; p.PersonalFouls = 0; p.ExclusionRemaining = 0f; p.PermanentlyRemoved = false; p.Motor.ClearExclusionMotion(); RestoreCollider(p); }
        }
        private void Emit(RefereeDecision decision, SwimmerIdentity player, PrototypeTeam team,
            Vector3? incident = null, Vector3? restart = null, IllegalContact? contact = null)
        {
            DecisionCount++;
            Decided?.Invoke(new RefereeEvent(decision, player, team, incident, restart, contact));
        }
    }
}

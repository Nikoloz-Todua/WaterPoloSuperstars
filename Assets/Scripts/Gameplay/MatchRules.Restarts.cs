using UnityEngine;

namespace ToduStudios.WaterPolo
{
    public sealed partial class MatchRules
    {
        [SerializeField, Min(1f)] private float restartDecisionSeconds = 3.6f;
        private Vector3 restartMark, awardBallPoint, restartAim;
        private float approachUntil, decisionUntil, aiReleaseAt;
        private bool secondNearestException;
        private int takerChanges;
        private SwimmerIdentity aimedOutlet;
        private SwimmerIdentity restartScorer;
        private BoundaryRestartKind? scoringRestartKind;
        private bool selfRestart;
        private bool outsideSixAtRelease;
        private float penaltySignalAt;
        private SwimmerIdentity penaltyWarned, penaltyEncroacher;
        private float penaltyWarningAt;
        private float clearanceAfter;
        private static readonly Unity.Profiling.ProfilerMarker RestartTargets = new("WaterPolo.RestartPassingTarget");

        public Vector3 RestartMark => restartMark;
        public bool WaitingForCornerClearance => OrdinaryFreeThrow && !CornerAreaClear();
        public Vector3 RestartAim => IsRestartOutlet(aimedOutlet)
            ? PrototypeTeamTactics.Planar(aimedOutlet.Motor.Position - taker.Motor.Position).normalized : restartAim;
        public float RestartSecondsLeft => decisionUntil > 0f ? Mathf.Max(0f, decisionUntil - match.PresentationTime) : 0f;
        public bool HumanRestart => !match.IsPaused && IsRulePhase && taker != null && taker.Team == selection.HumanTeam;
        public bool CanChangeTaker => HumanRestart && takerChanges < 7 && !ball.HasPendingThrow &&
            (IsPenalty ? match.Phase == MatchPhase.PenaltySetup : OrdinaryFreeThrow) &&
            match.PresentationTime + .25f < (decisionUntil > 0f ? decisionUntil : approachUntil);
        public SwimmerIdentity RestartPassTarget
        {
            get
            {
                if (!HumanRestart || !OrdinaryFreeThrow || !taker.TryGetComponent(out SwimmerPassing passing)) return null;
                using var sample = RestartTargets.Auto();
                return passing.FindTarget(RestartAim)?.Identity;
            }
        }
        public string RestartShotRestriction => restartScorer != null && ball.Owner == restartScorer.Interaction &&
            restartScorer.Team == selection.HumanTeam ? ShotInstruction(restartScorer) : "";
        public string ShotInstruction(SwimmerIdentity player)
        {
            if (player == null) return "";
            if (player == taker && IsRulePhase)
                return IsPenalty ? (match.Phase == MatchPhase.PenaltyReady ? "SHOOT ON THE WHISTLE" : "AWAIT WHISTLE") : "PUT BALL IN PLAY FIRST";
            if (player != restartScorer || CanScoreAfterRestart(player, ball.PhysicsPosition)) return "";
            return selfRestart ? "MOVE BEYOND 6 M OR PASS" : "ANOTHER PLAYER MUST TOUCH";
        }

        private Vector3 FreeThrowMark(PrototypeTeam awarded, Vector3 at, bool defensiveFoul)
        {
            var goal = Team(awarded).AttackingGoal;
            if (!defensiveFoul || !InGoalArea(goal, at)) return pool.ClampPosition(at, 0f);
            Vector3 local = goal.transform.InverseTransformPoint(at);
            float edge = goal.Width * .5f + goal.PostThickness + 2f;
            float sideDistance = edge - Mathf.Abs(local.x);
            if (sideDistance < local.z + 2f) local.x = Mathf.Sign(local.x) * edge;
            else local.z = -2f;
            return pool.ClampPosition(goal.transform.TransformPoint(local), 0f);
        }

        private static bool InGoalArea(GoalMouth goal, Vector3 position)
        {
            Vector3 point = goal.transform.InverseTransformPoint(position);
            return point.z > -2f && point.z <= .02f && Mathf.Abs(point.x) < goal.Width * .5f + goal.PostThickness + 2f;
        }

        private void PrepareManagedRestart(PrototypeTeam awarded, Vector3 mark, Vector3 at, SwimmerIdentity preferred,
            float delay = 0f, bool allowSecond = false)
        {
            restartScorer = null;
            restartMark = mark;
            awardBallPoint = at;
            decisionUntil = 0f;
            takerChanges = 0;
            aimedOutlet = null;
            penaltySignalAt = 0f;
            penaltyWarned = penaltyEncroacher = null;
            clearanceAfter = match.PresentationTime + 1.35f;
            secondNearestException = allowSecond;
            readyAt = match.PresentationTime + delay;
            approachUntil = readyAt + (penalty || BoundaryRestart.HasValue ? 13f : 8f);
            taker = IsEligibleTaker(preferred, awarded) ? preferred : NearestTaker(penalty ? mark : at, awarded);
            restartAim = taker != null ? RestartDirection(mark) : Team(awarded).AttackDirection;
            if (taker == null) return;
            if (penalty) RefreshPenaltyKeeper();
            if (!ball.AwaitingReplacement) ball.StageRestartMark(mark);
            if (!ball.AwaitingReplacement) SelectRestartTaker();
        }

        private void SelectRestartTaker()
        {
            selection.SetInputLocked(false);
            if (taker.Team == selection.HumanTeam) selection.Select(taker);
        }

        private bool IsEligibleTaker(SwimmerIdentity player, PrototypeTeam awarded)
        {
            if (player == null || !player.EligibleForPlay || player.Team != awarded || !player.Interaction.isActiveAndEnabled ||
                !roster.Contains(player)) return false;
            if (penalty || BoundaryRestart?.Kind == BoundaryRestartKind.CornerThrow) return true;
            var nearest = NearestTaker(awardBallPoint, awarded);
            if (player == nearest) return true;
            float distance = PlanarDistance(player.Motor.Position, awardBallPoint);
            if (distance <= PlanarDistance(nearest.Motor.Position, awardBallPoint) + .24f ||
                AtRestartMark(player) && PlanarDistance(player.Motor.Position, restartMark) <=
                PlanarDistance(nearest.Motor.Position, restartMark) + .24f) return true;
            if (!secondNearestException || nearest == null ||
                Vector3.Dot(nearest.Motor.Position - awardBallPoint, Team(awarded).AttackDirection) < .6f) return false;
            foreach (var teammate in roster.Members)
                if (teammate != nearest && teammate.Team == awarded && PrototypeTeamTactics.Eligible(teammate) &&
                    PlanarDistance(teammate.Motor.Position, awardBallPoint) < distance - .24f) return false;
            return distance < 4f;
        }

        public bool TryChangeRestartTaker(SwimmerIdentity candidate)
        {
            if (!CanChangeTaker || candidate == taker || !IsEligibleTaker(candidate, taker.Team)) return false;
            // Once the decision window is running the replacement must be able to reach the mark promptly.
            if (decisionUntil > 0f && PlanarDistance(candidate.Motor.Position, TakerStation(candidate)) >
                Mathf.Max(.55f, (RestartSecondsLeft - .2f) * 2.2f)) return false;
            takerChanges++;
            taker = candidate;
            aimedOutlet = null;
            penaltySignalAt = 0f;
            penaltyWarned = null;
            clearanceAfter = match.PresentationTime + 1.35f;
            if (!ball.AwaitingReplacement) ball.StageRestartMark(restartMark);
            match.ReopenRuleRestart();
            SelectRestartTaker();
            return true;
        }

        public bool SelectNextRestartTaker()
        {
            if (!CanChangeTaker) return false;
            int start = 0;
            for (int i = 0; i < roster.Members.Count; i++)
                if (roster.Members[i] == taker) { start = i; break; }
            for (int offset = 1; offset < roster.Members.Count; offset++)
                if (TryChangeRestartTaker(roster.Members[(start + offset) % roster.Members.Count])) return true;
            return false;
        }

        internal void SetRestartAim(Vector2 input, bool drag = false)
        {
            if (!HumanRestart || ball.HasPendingThrow || input.sqrMagnitude < .01f) return;
            if (IsPenalty)
            {
                AimPenalty(input, drag ? .055f : Time.deltaTime);
                return;
            }
            if (Mathf.Abs(input.x) < .08f) return;
            Vector3 current = RestartAim;
            aimedOutlet = null;
            float turn = input.x * (drag ? 8f : 118f * Time.deltaTime);
            restartAim = Quaternion.AngleAxis(turn, Vector3.up) * current;
        }

        internal void SetRestartPassDirection(Vector3 direction)
        {
            if (HumanRestart && OrdinaryFreeThrow && direction.sqrMagnitude > .01f)
            {
                aimedOutlet = null;
                restartAim = PrototypeTeamTactics.Planar(direction).normalized;
            }
        }

        private bool IsRestartOutlet(SwimmerIdentity candidate)
        {
            if (taker == null || !PrototypeTeamTactics.Eligible(candidate) || candidate == taker || candidate.Team != taker.Team)
                return false;
            float distance = PlanarDistance(candidate.Motor.Position, taker.Motor.Position);
            return distance >= 2.5f && taker.TryGetComponent(out SwimmerPassing passer) &&
                distance <= passer.MaximumTargetDistance;
        }

        internal void CycleRestartTarget()
        {
            if (!HumanRestart || !OrdinaryFreeThrow || ball.HasPendingThrow) return;
            var start = aimedOutlet != null ? aimedOutlet : RestartPassTarget;
            int index = 0;
            for (int i = 0; i < roster.Members.Count; i++)
                if (roster.Members[i] == start) { index = i; break; }
            for (int offset = 1; offset <= roster.Members.Count; offset++)
            {
                var candidate = roster.Members[(index + offset) % roster.Members.Count];
                if (!IsRestartOutlet(candidate)) continue;
                aimedOutlet = candidate;
                return;
            }
        }

        internal bool TryHumanPenaltyShot()
        {
            if (!HumanRestart || match.Phase != MatchPhase.PenaltyReady || !CanRelease(taker.Interaction, BallReleaseKind.Shot)) return false;
            return ball.TryShoot(taker.Interaction, 17.5f, ShotType.Normal, BallActionSource.HumanInput);
        }

        internal bool TryPutRestartInPlay(bool toss, BallActionSource source = BallActionSource.HumanInput) =>
            taker != null && ball.TryRestartSelfRelease(taker.Interaction, toss, source);

        private Vector3 TakerStation(SwimmerIdentity player)
        {
            Vector3 station = pool.ClampPosition(restartMark, player.Motor.SwimRadius);
            station.y = pool.Waterline;
            return station;
        }

        private bool AtRestartMark(SwimmerIdentity player) =>
            PlanarDistance(player.Motor.Position, TakerStation(player)) <= (penalty ? .09f : .42f);

        private static float PlanarDistance(Vector3 a, Vector3 b) => PrototypeTeamTactics.Planar(a - b).magnitude;

        private void DriveRestartTaker()
        {
            Vector3 move = PrototypeTeamTactics.Planar(TakerStation(taker) - taker.Motor.Position);
            bool settling = AtRestartMark(taker);
            Vector3 input = settling ? Vector3.zero : Vector3.ClampMagnitude(move * 2.25f, .98f);
            taker.Motor.SetMoveInput(new Vector2(input.x, input.z));
            taker.Motor.SetFacingDirection(settling ? (penalty ? PenaltyAimPoint - taker.Motor.Position : RestartAim) : move);
        }

        private Vector3 PenaltyStationFor(SwimmerIdentity player, Vector3 preferred)
        {
            var frame = PenaltyGoal.transform;
            Vector3 local = frame.InverseTransformPoint(preferred);
            local.z = Mathf.Min(local.z, -6.18f);
            Vector3 takerPoint = frame.InverseTransformPoint(restartMark);
            Vector3 offset = PrototypeTeamTactics.Planar(local - takerPoint);
            if (offset.sqrMagnitude < 3.16f * 3.16f)
                local = takerPoint + offset.normalized * 3.16f;
            return frame.TransformPoint(local);
        }

        internal bool RepositionAtPenalty(SwimmerIdentity player)
        {
            if (match.Phase != MatchPhase.PenaltySetup || taker == null || player == taker || match.EndingPenalty) return false;
            Vector3 delta = PrototypeTeamTactics.Planar(PenaltyStationFor(player, player.Motor.Position) - player.Motor.Position);
            Vector3 move = Vector3.ClampMagnitude(delta * 2f, .85f);
            player.Motor.SetMoveInput(new Vector2(move.x, move.z));
            player.Motor.SetFacingDirection(taker.Motor.Position - player.Motor.Position);
            return true;
        }

        private static Vector3 AthleteHead(SwimmerIdentity player) =>
            player.Interaction.Visual != null ? player.Interaction.Visual.HeadPosition : player.Motor.Position;

        private SwimmerIdentity MispositionedPenaltyPlayer()
        {
            var goal = PenaltyGoal;
            if (penaltyKeeper != null && !penaltyKeeper.HeadBehindPenaltyLine) return penaltyKeeper.Identity;
            if (match.EndingPenalty) return null;
            Vector3 takerHead = AthleteHead(taker);
            foreach (var player in roster.Members)
            {
                if (player == taker || !player.EligibleForPlay || player == penaltyKeeper?.Identity) continue;
                Vector3 head = AthleteHead(player);
                if (goal.transform.InverseTransformPoint(head).z > -6f ||
                    PlanarDistance(head, takerHead) < 3f) return player;
            }
            return null;
        }

        private bool PenaltyMaySignal()
        {
            float now = match.PresentationTime;
            if (PenaltyGoal.transform.InverseTransformPoint(AthleteHead(taker)).z > -4.995f)
            {
                penaltySignalAt = 0f;
                return false;
            }
            var misplaced = MispositionedPenaltyPlayer();
            if (misplaced != null)
            {
                if (penaltySignalAt > 0f && now >= penaltySignalAt - .075f && misplaced.Team != taker.Team)
                {
                    penaltyEncroacher = misplaced;
                    return true;
                }
                penaltySignalAt = 0f;
                if (now < readyAt + 2.4f) return false;
                if (penaltyWarned != misplaced)
                {
                    penaltyWarned = misplaced;
                    penaltyWarningAt = now;
                    Emit(RefereeDecision.PenaltyWarning, misplaced, taker.Team);
                }
                else if (now >= penaltyWarningAt + 1.25f)
                {
                    ExcludeRestartInterference(misplaced, IllegalContact.PenaltyInterference);
                    RefreshPenaltyKeeper();
                    penaltyWarned = null;
                }
                return false;
            }
            penaltyWarned = null;
            if (penaltySignalAt <= 0f)
                penaltySignalAt = now + (taker.Team == selection.HumanTeam ? 1.15f : .32f);
            return now >= penaltySignalAt;
        }

        private bool CornerAreaClear()
        {
            if (BoundaryRestart?.Kind != BoundaryRestartKind.CornerThrow) return true;
            var goal = Team(taker.Team).AttackingGoal;
            foreach (var player in roster.FieldPlayers)
                if (player != taker && player.Team == taker.Team && player.EligibleForPlay && InGoalArea(goal, player.Motor.Position))
                    return false;
            return true;
        }

        private void AdvanceManagedSetup()
        {
            if (!AtRestartMark(taker) || taker.Motor.Velocity.sqrMagnitude > .35f) return;
            if (ball.Owner != taker.Interaction && !ball.TryAwardRestart(taker.Interaction, restartMark)) return;
            if (penalty) { if (!PenaltyMaySignal()) return; }
            else if (!CornerAreaClear()) return;

            if (decisionUntil <= 0f) decisionUntil = match.PresentationTime + (penalty ? 1.65f : restartDecisionSeconds);
            aiReleaseAt = match.PresentationTime + (penalty ? .22f : .24f + (taker.CapNumber % 4) * .13f);
            match.ReadyRuleRestart(penalty);
            if (!penalty && !BoundaryRestart.HasValue) Emit(RefereeDecision.FreeThrow, taker, taker.Team);
        }

        private void RestartDelayTurnover()
        {
            var offender = taker;
            var awarded = Other(offender.Team);
            if (match.EndingPenalty) { match.EndRuleRestart(); return; }
            var mark = restartMark;
            match.ResetRuleSetup();
            penalty = false;
            penaltyKeeper = null;
            BoundaryRestart = null;
            match.ShotClock.AwardFoul(awarded, false);
            ReleaseTeam(awarded, ExclusionReturn.AwardedThrow);
            PrepareManagedRestart(awarded, mark, mark, null);
            Emit(RefereeDecision.RestartDelay, offender, awarded, offender.Motor.Position, mark);
        }

        internal bool TryRetakePenalty()
        {
            if (match.Phase != MatchPhase.PenaltyFlight || penaltyEncroacher == null) return false;
            var offender = penaltyEncroacher;
            var shooter = taker;
            ExcludeRestartInterference(offender, IllegalContact.PenaltyInterference);
            match.ResetRuleSetup(true);
            penaltyKeeper = null;
            PrepareManagedRestart(shooter.Team, restartMark, restartMark, shooter, .3f);
            Emit(RefereeDecision.PenaltyRetake, offender, shooter.Team, offender.Motor.Position, restartMark);
            return true;
        }

        private bool CanScoreAfterRestart(SwimmerIdentity player, Vector3 point)
        {
            if (player != restartScorer) return true;
            if (!selfRestart) return false;
            if (scoringRestartKind == BoundaryRestartKind.CornerThrow || outsideSixAtRelease) return true;
            return scoringRestartKind != BoundaryRestartKind.GoalThrow && BehindSix(player, point);
        }

        internal bool AllowsGoalFromRelease(SwimmerIdentity player, Vector3 point) => CanScoreAfterRestart(player, point);

        internal bool RestartBlockAllowed(SwimmerIdentity player)
        {
            if (!OrdinaryFreeThrow || player.Team == taker.Team ||
                PlanarDistance(player.Motor.Position, taker.Motor.Position) >= OrdinaryDefenderClearance) return true;
            ExcludeRestartInterference(player, IllegalContact.RestartInterference);
            return false;
        }

        private void CheckRestartClearance()
        {
            if (!OrdinaryFreeThrow || match.Phase != MatchPhase.FreeThrowReady ||
                BoundaryRestart?.Kind is BoundaryRestartKind.CornerThrow or BoundaryRestartKind.GoalThrow ||
                match.PresentationTime < clearanceAfter) return;
            foreach (var player in roster.FieldPlayers)
            {
                if (!player.EligibleForPlay || player.Team == taker.Team) continue;
                Vector3 away = PrototypeTeamTactics.Planar(player.Motor.Position - taker.Motor.Position);
                if (away.sqrMagnitude >= .98f * .98f || Vector3.Dot(player.Motor.Velocity, away.normalized) > .11f) continue;
                ExcludeRestartInterference(player, IllegalContact.RestartInterference);
            }
        }

        private void ExcludeRestartInterference(SwimmerIdentity player, IllegalContact contact)
        {
            if (!player.EligibleForPlay) return;
            player.PersonalFouls++;
            player.PermanentlyRemoved |= player.PersonalFouls >= personalFoulLimit;
            if (ProfessionalExclusions) RegisterExclusion(player, false, contact);
            else { player.ExclusionRemaining = exclusionSeconds; Park(player); }
            if (!penalty) match.ShotClock.AwardFoul(taker.Team, true);
            RecordDiscipline(player, false);
            Emit(RefereeDecision.Exclusion, player, taker.Team, player.Motor.Position, restartMark, contact);
            selection.RefreshEligibility();
        }

        private bool BehindSix(SwimmerIdentity player, Vector3 point)
        {
            var goal = Team(player.Team).AttackingGoal.transform;
            return goal.InverseTransformPoint(player.Motor.Position).z <= -6f &&
                goal.InverseTransformPoint(point).z <= -6f;
        }

        internal void RestartPlayerTouch(SwimmerIdentity player, bool intentional)
        {
            if (!intentional || restartScorer == null || player == restartScorer) return;
            if (player.Team != restartScorer.Team && !player.IsFieldPlayer) return;
            restartScorer = null;
        }

        internal void RestartPossessionAcquired(SwimmerIdentity player)
        {
            if (restartScorer != null && player.Team != restartScorer.Team) restartScorer = null;
            else RestartPlayerTouch(player, true);
        }
    }
}

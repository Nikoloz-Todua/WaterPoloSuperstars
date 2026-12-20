using System;
using System.Collections.Generic;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    /// <summary>Prepares the active roster and drives opening swimming through the ordinary motors.</summary>
    [DisallowMultipleComponent]
    public sealed class PeriodSprintOff : MonoBehaviour
    {
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private PrototypeRoster roster;
        [SerializeField] private PlayerSelection selection;
        [SerializeField] private BallController ball;
        [SerializeField] private PoolBounds pool;
        [SerializeField] private PrototypeTeamTactics[] teams;
        [SerializeField, Min(.5f)] private float preparationSeconds = 2f;
        [SerializeField, Min(8f)] private float maximumRaceSeconds = 18f;

        private readonly SwimmerIdentity[] racers = new SwimmerIdentity[2];
        private readonly Dictionary<SwimmerIdentity, Vector3> stations = new();
        private readonly List<SwimmerIdentity> supportLine = new(6);
        private readonly int[] efforts = new int[2];
        private readonly bool[] sprinting = new bool[2];
        private readonly float[] passUntil = new float[2];
        private string preferredAthleteId;
        private float readyAt, startedAt, contactedAt = float.NegativeInfinity;
        private bool ready;
        private float slowUntil, slowFactor = 1f, normalScale = 1f;
        private bool slowUsed;
        public SwimmerIdentity HumanSprinter => Sprinter(selection.HumanTeam);
        public SwimmerIdentity Sprinter(PrototypeTeam team) => racers[(int)team];
        public Vector3 Center => match.PeriodCenter;
        public int Starts { get; private set; }
        public int Acquisitions { get; private set; }
        public int Fallbacks { get; private set; }
        public int BackwardReleases { get; private set; }
        public SwimmerIdentity LastBackwardReleaser { get; private set; }
        public SwimmerIdentity LastBackwardTarget { get; private set; }
        public Vector3 LastBackwardVelocity { get; private set; }
        public SwimmerIdentity FirstPhysicalTouch { get; private set; }
        public SwimmerIdentity FirstContact { get; private set; }
        public Vector3 ContactPoint { get; private set; }
        public bool RecentContact => Time.time - contactedAt < 1.25f;
        public int HumanStrokeCount => efforts[(int)selection.HumanTeam];
        public float HumanStrokePower => match.IsSprintRace &&
            HumanSprinter != null && HumanSprinter.GetComponent<SwimmerStamina>().IsSprinting ? 1f : 0f;
        public float HumanAcceleration => HumanSprinter != null
            ? HumanSprinter.GetComponent<SwimmerStamina>().AccelerationMultiplier : 1f;
        public bool Ready => ready && match.PresentationTime >= readyAt;
        public bool FormationSettled => ready;
        public float PreparationElapsed { get; private set; }
        public bool CloseApproach { get; private set; }
        public float SimulationFactor => slowFactor;
        public bool ContestExpired => Time.time - startedAt >= maximumRaceSeconds || !Eligible(racers[0]) && !Eligible(racers[1]);
        public bool NeedsRestage
        {
            get
            {
                foreach (var player in roster.Members)
                    if (player.EligibleForPlay != stations.ContainsKey(player)) return true;
                return !Eligible(racers[0]) && Choose(PrototypeTeam.Blue) != null ||
                    !Eligible(racers[1]) && Choose(PrototypeTeam.White) != null;
            }
        }
        public string PreferredAthleteId => preferredAthleteId;
        public bool CanAssign => !match.IsSprintRace && !match.IsPractice;

        public static string AthleteKey(SwimmerIdentity athlete) =>
            athlete.CollectionDefinitionId ?? athlete.MatchAthleteId ?? athlete.PlayerId;

        public IEnumerable<SwimmerIdentity> HumanCandidates
        {
            get
            {
                foreach (var player in roster.FieldPlayers)
                    if (player.Team == selection.HumanTeam && Eligible(player)) yield return player;
            }
        }

        internal void SetTeamPreference(string athleteId) => preferredAthleteId = athleteId;

        public bool AssignNextPeriod(SwimmerIdentity athlete)
        {
            if (!CanAssign || !match.IsPaused || !Eligible(athlete) || athlete.Team != selection.HumanTeam) return false;
            preferredAthleteId = AthleteKey(athlete);
            return true;
        }

        private bool Eligible(SwimmerIdentity player) => player != null && player.isActiveAndEnabled &&
            player.IsFieldPlayer && player.EligibleForPlay && roster.Contains(player);

        private SwimmerIdentity Choose(PrototypeTeam team)
        {
            SwimmerIdentity best = null;
            foreach (var player in roster.FieldPlayers)
            {
                if (player.Team != team || !Eligible(player)) continue;
                if (team == selection.HumanTeam && AthleteKey(player) == preferredAthleteId) return player;
                if (best == null || player.FieldPosition == FieldPositionRole.CentreForward ||
                    best.FieldPosition != FieldPositionRole.CentreForward &&
                    string.CompareOrdinal(AthleteKey(player), AthleteKey(best)) < 0) best = player;
            }
            return best;
        }

        private PrototypeTeamTactics Team(PrototypeTeam team)
        {
            foreach (var side in teams)
                if (side.Team == team) return side;
            return null;
        }

        private void OnEnable() { match.PauseChanged += Paused; match.NewMatch += ResetMatch; }
        private void OnDisable() { match.PauseChanged -= Paused; match.NewMatch -= ResetMatch; RestoreSpeed(); }
        private void Paused(bool paused) { if (paused) Array.Clear(passUntil, 0, passUntil.Length); }
        private void ResetMatch()
        {
            Starts = Acquisitions = Fallbacks = BackwardReleases = 0;
            LastBackwardReleaser = LastBackwardTarget = null;
            LastBackwardVelocity = default;
            Cancel();
        }

        public void Prepare()
        {
            Cancel();
            stations.Clear();
            for (int i = 0; i < racers.Length; i++)
            {
                var team = (PrototypeTeam)i;
                var tactics = Team(team);
                var goal = tactics.DefendedGoal;
                Vector3 forward = tactics.AttackDirection;
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                Vector3 line = goal.transform.position;
                line.y = pool.Waterline;
                line += right * Vector3.Dot(Center - line, right) - forward * .24f;
                racers[i] = Choose(team);
                float outsidePost = goal.Width * .5f + 1.04f;
                float spacing = 1.10f + Mathf.Max(0f, pool.Width - 15f) * .06f;
                supportLine.Clear();
                foreach (var player in roster.Members)
                {
                    if (player.Team != team || !player.EligibleForPlay) continue;
                    if (player == racers[i]) stations.Add(player, line);
                    else if (!player.IsFieldPlayer) stations.Add(player, line + right * outsidePost);
                    else supportLine.Add(player);
                }
                supportLine.Sort((a, b) => Vector3.Dot(a.Motor.Position - b.Motor.Position, right).CompareTo(0f));
                int left = (supportLine.Count + 1) / 2;
                for (int slot = 0; slot < supportLine.Count; slot++)
                {
                    float lateral = slot < left ? -outsidePost - (left - slot - 1) * spacing :
                        outsidePost + (1 + slot - left) * spacing;
                    stations.Add(supportLine[slot], line + right * lateral);
                }
            }
            ready = false;
            PreparationElapsed = 0f;
            readyAt = match.PresentationTime + preparationSeconds;
            ball.PreparePeriodBall(Center + Vector3.up * .45f);
        }

        public void TickPreparation()
        {
            bool wasReady = ready;
            ready = true;
            PreparationElapsed += Time.unscaledDeltaTime;
            foreach (var entry in stations)
            {
                var player = entry.Key;
                if (!player.EligibleForPlay) continue;
                Vector3 forward = Team(player.Team).AttackDirection;
                var motor = player.Motor;
                Vector3 gap = PrototypeTeamTactics.Planar(entry.Value - motor.Position);
                if (gap.sqrMagnitude < .018f && Vector3.Dot(motor.Facing, forward) > .97f)
                {
                    motor.StageOnGoalLine(entry.Value, Quaternion.LookRotation(forward));
                    continue;
                }
                ready = false;
                Vector3 lateral = Vector3.ProjectOnPlane(gap, forward);
                Vector3 move = gap;
                if (lateral.sqrMagnitude > .10f)
                {
                    // Make the cross-pool correction in front of the frame, then approach
                    // the line in the assigned lane. This keeps swimmers out of the posts.
                    float transitDepth = player.IsFieldPlayer ? 1.85f : 1.15f;
                    move += forward * Mathf.Max(0f, transitDepth + Vector3.Dot(gap, forward));
                }
                if (move.sqrMagnitude > 1f)
                    move = PassOnRight(player, move);
                Drive(player, Vector3.ClampMagnitude(move * 1.65f, 1f),
                    move.sqrMagnitude > .4f ? move : forward, false);
            }
            if (ready && !wasReady)
                readyAt = Mathf.Max(readyAt, match.PresentationTime + (match.Clock.Quarter == 1 ? .72f : .38f));
        }

        // Mirrored routes after the change of ends can meet exactly nose to nose.
        // Steer both swimmers to their own right until their tails have passed.
        // Keep the ordinary contact solver, station tolerance and whistle gate.
        private Vector3 PassOnRight(SwimmerIdentity player, Vector3 move)
        {
            Vector3 direction = move.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, direction);
            Vector3 origin = player.Motor.Position;
            float steer = 0f;
            foreach (var other in stations)
            {
                if (other.Key.Team == player.Team || !other.Key.EligibleForPlay) continue;
                Vector3 position = other.Key.Motor.Position;
                Vector3 offset = position - origin;
                if (offset.sqrMagnitude > 9f) continue;
                float ahead = Vector3.Dot(direction, offset);
                if (ahead < -1.45f || Vector3.Dot(other.Value - position, direction) > -.5f) continue;
                float side = Vector3.Dot(right, offset);
                if (Mathf.Abs(side) >= .82f) continue;
                float pressure = Mathf.InverseLerp(2.9f, 1.25f, ahead) * Mathf.InverseLerp(-1.45f, -.6f, ahead);
                // For an already offset approach continue passing on the free side.
                float turn = Mathf.InverseLerp(.82f, .26f, Mathf.Abs(side)) * pressure;
                if (turn > Mathf.Abs(steer)) steer = side > .18f ? -turn : turn;
            }
            return steer == 0f ? move : direction + right * (steer * .82f);
        }

        public void Begin()
        {
            Starts++;
            startedAt = Time.time;
            Array.Clear(efforts, 0, efforts.Length);
            Array.Clear(sprinting, 0, sprinting.Length);
        }

        internal void NoteContact(SwimmerIdentity player, Vector3 point)
        {
            if (FirstContact != null) return;
            FirstContact = player;
            ContactPoint = point;
            contactedAt = Time.time;
            int side = (int)player.Team;
            if (passUntil[side] > contactedAt)
                passUntil[side] = Mathf.Max(passUntil[side], contactedAt + .32f);
        }

        internal void NotePhysicalTouch(SwimmerIdentity player) => FirstPhysicalTouch ??= player;

        public void Finish() => Acquisitions++;
        public void EndUnclaimedContest() => Fallbacks++;

        internal void Cancel()
        {
            RestoreSpeed();
            slowUsed = false;
            CloseApproach = false;
            FirstContact = null;
            FirstPhysicalTouch = null;
            contactedAt = float.NegativeInfinity;
            Array.Clear(passUntil, 0, passUntil.Length);
        }

        internal void TickPresentation()
        {
            CloseApproach = match.IsSprintRace && Eligible(racers[0]) && Eligible(racers[1]) &&
                NearBall(racers[0], 3.1f) && NearBall(racers[1], 3.1f);
            if (CloseApproach && !slowUsed)
            {
                slowUsed = true;
                slowUntil = match.PresentationTime + 1.35f;
            }
            bool slow = slowUsed && match.PresentationTime < slowUntil &&
                (CloseApproach || match.IsPlaying && Time.time - contactedAt < .25f);
            float next = Mathf.MoveTowards(slowFactor, slow ? .57f : 1f, Time.unscaledDeltaTime * 3.7f);
            if (next == slowFactor) return;
            if (slowFactor == 1f) normalScale = Time.timeScale;
            slowFactor = next;
            // Preserve the exact physics integration step. Slow motion changes only the
            // rate at which equivalent simulation steps elapse in presentation time.
            Time.timeScale = normalScale * slowFactor;
        }

        internal void RestoreSpeed()
        {
            if (slowFactor == 1f) return;
            Time.timeScale = normalScale;
            slowFactor = 1f;
        }

        public Vector2 HumanMovement(Vector2 requested, bool sprintHeld)
        {
            if (!match.IsSprintRace || HumanSprinter == null) return requested;
            SetEffort(HumanSprinter, sprintHeld);
            Vector3 forward = Team(selection.HumanTeam).AttackDirection;
            return new Vector2(forward.x, forward.z);
        }

        private void SetEffort(SwimmerIdentity player, bool held)
        {
            int side = (int)player.Team;
            if (held && !sprinting[side]) efforts[side]++;
            sprinting[side] = held;
        }

        public void DriveAI(SwimmerIdentity player)
        {
            if (!match.IsSprintRace || match.IsPaused || !Eligible(player)) return;
            Vector3 forward = Team(player.Team).AttackDirection;
            if (player == Sprinter(player.Team))
            {
                float elapsed = Time.time - startedAt;
                // Start and finish the effort in bursts using the same stamina and speed as the human.
                float windup = match.Clock.Quarter % 2 == 0 ? .9f : .35f;
                bool sprint = elapsed >= windup && (elapsed - windup) % 3.1f < 2.45f;
                SetEffort(player, sprint);
                Drive(player, forward, forward, sprint);
                var opponent = Sprinter(player.Team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue);
                if (match.Clock.Quarter % 2 != 0 && NearBall(player, 1.85f) &&
                    opponent != null && NearBall(opponent, 3.35f))
                    passUntil[(int)player.Team] = Time.time + .24f;
                return;
            }

            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (!stations.TryGetValue(player, out Vector3 start)) return;
            float lane = Vector3.Dot(start - Center, right);
            Vector3 target = Center - forward * (2.3f + .24f * Mathf.Abs(lane)) + right * lane * .83f;
            Vector3 delta = PrototypeTeamTactics.Planar(target - player.Motor.Position);
            Drive(player, Vector3.ClampMagnitude(delta, .92f), delta.sqrMagnitude > .6f ? delta : forward, false);
        }

        private static void Drive(SwimmerIdentity player, Vector3 movement, Vector3 facing, bool sprint)
        {
            player.Motor.SetFacingDirection(facing);
            player.Motor.SetMoveInput(new Vector2(movement.x, movement.z));
            player.GetComponent<SwimmerStamina>()?.RequestSprint(sprint);
        }

        private bool NearBall(SwimmerIdentity player, float distance) =>
            PrototypeTeamTactics.Planar(ball.PhysicsPosition - player.Motor.Position).sqrMagnitude < distance * distance;

        internal bool CanQuickPass(SwimmerIdentity player) => player != null && player == Sprinter(player.Team) &&
            !match.IsPaused && (match.IsSprintRace && NearBall(player, 2.1f) ||
                match.IsPlaying && RecentContact && FirstContact == player && player.Interaction.HasBall &&
                Vector3.Dot(player.Motor.Facing, Team(player.Team).AttackDirection) > .52f);

        internal bool RequestQuickPass(SwimmerIdentity player)
        {
            if (!CanQuickPass(player)) return false;
            passUntil[(int)player.Team] = Time.time + .34f;
            return true;
        }

        internal bool TryBufferedRelease(SwimmerIdentity player)
        {
            if (!CanQuickPass(player) || Time.time >= passUntil[(int)player.Team]) return false;
            var passer = player.GetComponent<SwimmerPassing>();
            if (passer == null) return false;
            Vector3 backward = -Team(player.Team).AttackDirection;
            Vector3 origin = ball.PhysicsPosition;
            SwimmerPassing receiver = passer.FindOpeningOutlet(origin, backward);
            Vector3 side = Vector3.Cross(backward, Vector3.up);
            Vector3 local = origin - player.Motor.Position;
            float ballSide = Vector3.Dot(local, side);
            Vector3 openWater = origin + backward * 1.7f + side * (ballSide >= 0f ? 2.5f : -2.5f);
            Vector3 target = receiver != null ? passer.AimPoint(receiver.Identity) : openWater;
            if (receiver != null)
            {
                Vector3 path = PrototypeTeamTactics.Planar(target - origin);
                float crossing = Mathf.Clamp01(Vector3.Dot(-local, path) / Mathf.Max(.01f, path.sqrMagnitude));
                if (PrototypeTeamTactics.Planar(local + path * crossing).sqrMagnitude < .45f * .45f)
                {
                    receiver = null;
                    target = openWater;
                }
            }
            if (!ball.TryOpeningRelease(player.Interaction, target, receiver, player == HumanSprinter ?
                BallActionSource.HumanInput : BallActionSource.TacticalAI)) return false;
            passUntil[(int)player.Team] = 0f;
            BackwardReleases++;
            LastBackwardReleaser = player;
            LastBackwardTarget = receiver != null ? receiver.Identity : null;
            LastBackwardVelocity = ball.Velocity;
            return true;
        }

        internal void TryOwnedRelease()
        {
            if (ball.Owner != null) TryBufferedRelease(ball.Owner.Identity);
        }
    }
}

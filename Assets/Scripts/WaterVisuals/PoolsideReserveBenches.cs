using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Production seats and visual-only athletes. All active eligibility stays with the match.</summary>
    [DefaultExecutionOrder(305), DisallowMultipleComponent]
    public sealed class PoolsideReserveBenches : MonoBehaviour
    {
        [Serializable]
        struct TeamCapacity
        {
            [Min(0)] public int field;
            [Min(0)] public int goalkeepers;
        }

        [SerializeField] PrototypeMatch match;
        [SerializeField] PrototypeRoster roster;
        [SerializeField] BallController ball;
        [SerializeField] PoolsideCoaches coaches;
        [SerializeField] VenueTeamFacility[] facilities;
        [SerializeField] TeamCapacity blue = new() { field = 7, goalkeepers = 1 };
        [SerializeField] TeamCapacity white = new() { field = 7, goalkeepers = 1 };

        sealed class SeatRow
        {
            internal VenueTeamFacility Facility;
            internal Transform[] Chairs;
        }

        sealed class Actor
        {
            internal ReserveRosterMember Member;
            internal Transform Root, Chair;
            internal ReserveBenchPose Pose;
            internal PresentationVisualCopy.Deformation Deformation;
            internal bool NeedsPose;
        }

        readonly List<Actor> actors = new(16);
        readonly Plane[] viewPlanes = new Plane[6];
        SeatRow[] rows;
        SeatRow blueRow;
        Camera lens;
        bool rebuild;
        float nextSample;
        Guid lastGoalMatch;
        int lastGoalShot = -1;

        public int Count => actors.Count;
        public int ObservedGoals { get; private set; }
        public IEnumerable<ReserveRosterMember> Members => actors.Select(a => a.Member);

        void Start()
        {
            lens = match.GameplayView.GetComponent<Camera>();
            rows = facilities.Where(f => f != null).Select(f => new SeatRow
            {
                Facility = f,
                Chairs = f.seats.Where(s => s != null && s.name.StartsWith("Reserve Seat ", StringComparison.Ordinal)).ToArray()
            }).ToArray();
            if (!ReserveBenchPose.Ready)
            {
                Debug.LogError("Reserve benches require the imported Humanoid bench Actions.", this);
                return;
            }
            if (match.ShowReserveSeats) Rebuild();
        }

        void OnEnable()
        {
            if (match == null || match.Rules == null) return;
            match.NewMatch += ResetMatch;
            match.GoalConfirmed += ReactToGoal;
            match.Rules.SubstitutionStage += RosterChanged;
            match.Rules.Decided += ObserveDiscipline;
            rebuild = true;
        }

        void OnDisable()
        {
            if (match != null)
            {
                match.NewMatch -= ResetMatch;
                match.GoalConfirmed -= ReactToGoal;
                if (match.Rules != null)
                {
                    match.Rules.SubstitutionStage -= RosterChanged;
                    match.Rules.Decided -= ObserveDiscipline;
                }
            }
            ClearActors();
        }

        void QueueRebuild() => rebuild = true;
        internal void RefreshSeats() => QueueRebuild();
        void RosterChanged(SwimmerIdentity slot, string stage)
        {
            if (!match.Rules.ProfessionalExclusions) QueueRebuild();
        }

        internal Transform ReserveSeat(PrototypeTeam side, int cap)
        {
            foreach (var actor in actors)
                if (actor.Member.Team == side && actor.Member.CapNumber == cap) return actor.Chair;
            return null;
        }

        internal void VacateSeat(PrototypeTeam side, int cap)
        {
            for (int i = 0; i < actors.Count; i++)
            {
                var actor = actors[i];
                if (actor.Member.Team != side || actor.Member.CapNumber != cap) continue;
                actor.Root.gameObject.SetActive(false);
                actor.Pose.Dispose();
                Destroy(actor.Root.gameObject);
                actors.RemoveAt(i);
                return;
            }
        }

        internal void SeatReturningAthlete(ReserveRosterMember member, Transform chair)
        {
            if (chair == null) return;
            foreach (var actor in actors)
                if (actor.Chair == chair || actor.Member.MatchAthleteId == member.MatchAthleteId) return;
            var row = Row(member.Team);
            int index = row != null ? System.Array.IndexOf(row.Chairs, chair) : -1;
            if (index >= 0) AddActor(member, Source(member.Team, !member.Goalkeeper), chair, index);
        }
        SeatRow Row(PrototypeTeam side)
        {
            foreach (var row in rows)
                if (row.Facility.Serves(side)) return row;
            return null;
        }

        void ResetMatch()
        {
            lastGoalMatch = default;
            lastGoalShot = -1;
            ObservedGoals = 0;
            QueueRebuild();
        }

        void ObserveDiscipline(RefereeEvent decision)
        {
            if (decision.Player?.ActiveExclusion == null) return;
            int reactions = 0;
            foreach (var actor in actors)
            {
                if (actor.Member.Team != decision.Player.Team) continue;
                actor.Pose.SetReaction(ReserveBenchPose.Reaction.Disappointed, match.PresentationTime + reactions * .13f);
                actor.NeedsPose = true;
                if (++reactions == 2) break;
            }
        }

        void ReactToGoal(ConfirmedMatchGoal goal)
        {
            if (goal.MatchId != match.MatchReplayId || goal.MatchId == lastGoalMatch && goal.ShotId <= lastGoalShot) return;
            lastGoalMatch = goal.MatchId;
            lastGoalShot = goal.ShotId;
            ObservedGoals++;
            coaches?.ReactToGoal(goal);
            float time = match.PresentationTime;
            bool pivotal = goal.Late && goal.ScoringMargin is 0 or 1;
            bool restrained = goal.ScoringMargin is >= 4 or <= -2;
            ReactSide(goal.Team, true);
            ReactSide(goal.Team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue, false);

            void ReactSide(PrototypeTeam team, bool scored)
            {
                int count = 0;
                foreach (var actor in actors) if (actor.Member.Team == team) count++;
                int index = 0;
                foreach (var actor in actors)
                {
                    if (actor.Member.Team != team) continue;
                    int order = (index++ + goal.Total * 3 + (int)team) % count;
                    int rises = Mathf.Min(count, pivotal ? 4 : restrained ? 1 : 2);
                    var reaction = scored
                        ? order < rises ? ReserveBenchPose.Reaction.Rise : order < count - 1 ? ReserveBenchPose.Reaction.Applaud : ReserveBenchPose.Reaction.None
                        : order < (count + 1) / 2 ? ReserveBenchPose.Reaction.Disappointed : ReserveBenchPose.Reaction.None;
                    float lag = .09f + (.045f + (restrained ? .015f : 0f)) * ((actor.Member.CapNumber + goal.ShotId) % 7);
                    actor.Pose.SetReaction(reaction, time + lag);
                    actor.NeedsPose = true;
                }
            }
        }

        internal bool SelectCutaway(RecordedGoal goal, PrototypeTeam human, out PrototypeTeam subject)
        {
            subject = human;
            int total = match.BlueScore + match.WhiteScore;
            if (goal.MatchId != lastGoalMatch || goal.Id != lastGoalShot || total % 3 != 1) return false;
            // Lead with the human bench. Periodically show the opposing scorers when they take the goal.
            if (goal.Team != human && total % 2 == 0) subject = goal.Team;
            return true;
        }

        void Rebuild()
        {
            rebuild = false;
            ClearActors();
            blueRow = Row(PrototypeTeam.Blue);
            Populate(PrototypeTeam.Blue, blue);
            Populate(PrototypeTeam.White, white);
            nextSample = match.PresentationTime;
        }

        void Populate(PrototypeTeam side, TeamCapacity capacity)
        {
            var row = Row(side);
            if (row == null) return;
            var field = Source(side, true);
            var keeper = Source(side, false);
            int index = 0;
            foreach (var member in ResolveMembers(side, capacity, row))
            {
                var source = member.Goalkeeper ? keeper : field;
                if (AddActor(member, source, row.Chairs[index], index)) index++;
            }
        }

        internal ReserveRosterMember[] ResolvePrematchMembers(PrototypeTeam side)
        {
            var row = rows == null ? null : Row(side);
            return row == null ? Array.Empty<ReserveRosterMember>() :
                ResolveMembers(side, side == PrototypeTeam.Blue ? blue : white, row);
        }

        ReserveRosterMember[] ResolveMembers(PrototypeTeam side, TeamCapacity capacity, SeatRow row) =>
            ReserveRoster.Resolve(roster, match.Rules, side, capacity.field, capacity.goalkeepers, row.Chairs.Length);

        bool AddActor(ReserveRosterMember member, RiggedSwimmerVisual source, Transform chair, int index)
        {
                if (source == null || source.Animator == null || source.alignmentRoot == null) return false;
                using var selected = new AthleteLibrary.CopySource(source, member.MatchAthleteId, member.CapNumber);
                source = selected.Visual;
                var root = new GameObject(member.MatchAthleteId).transform;
                root.SetParent(transform, false);
                root.SetPositionAndRotation(chair.position, chair.rotation);
                var map = new Dictionary<Transform, Transform>();
                var copy = PresentationVisualCopy.Create(source.alignmentRoot, root, map, visibleOnly: true);
                copy.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
                var animator = map[source.transform].gameObject.AddComponent<Animator>();
                animator.avatar = source.Animator.avatar;
                var deformation = PresentationVisualCopy.BindDeformation(source, map, animator.gameObject);
                var label = PresentationVisualCopy.CapNumber(source);
                if (label != null && map.TryGetValue(label.transform, out var surface) &&
                    surface.TryGetComponent<Renderer>(out var number))
                    AthleteEquipment.SetNumber(number, member.CapNumber, new MaterialPropertyBlock());
                AthleteHandPresentation hands = null;
                if (source.TryGetComponent<AthleteHandPresentation>(out var fit) &&
                    source.TryGetComponent<AthletePoseCorrectives>(out var shape) && shape.Body != null &&
                    map.TryGetValue(shape.Body.transform, out var body))
                    hands = fit.BindPresentationCopy(animator, body.GetComponent<SkinnedMeshRenderer>());
                var pose = new ReserveBenchPose(animator, root, index, member.Team, hands);
                pose.Sample(match.PresentationTime, Vector3.zero, 0f);
                deformation.Evaluate();
                actors.Add(new Actor { Member = member, Root = root, Chair = chair, Pose = pose, Deformation = deformation });
                return true;
        }

        RiggedSwimmerVisual Source(PrototypeTeam side, bool field)
        {
            foreach (var starter in roster.Members)
                if (starter.Team == side && starter.IsFieldPlayer == field)
                    return starter.GetComponentInChildren<RiggedSwimmerVisual>();
            return null;
        }

        void LateUpdate()
        {
            if (rows == null || !ReserveBenchPose.Ready) return;
            if (!match.ShowReserveSeats)
            {
                if (actors.Count > 0) ClearActors();
                rebuild = true;
                return;
            }
            if (rebuild || blueRow != Row(PrototypeTeam.Blue)) Rebuild();
            if (match.IsPaused) return;
            match.Rules.SampleExchangeContacts();
            float now = match.PresentationTime;
            if (now < nextSample) return;
            nextSample = now + 1f / 30f;
            Vector3 focus = ball != null && !match.IsPreMatchPresentation ? ball.PhysicsPosition : Vector3.zero;
            GeometryUtility.CalculateFrustumPlanes(lens, viewPlanes);
            foreach (var actor in actors)
            {
                var bounds = new Bounds(actor.Chair.position + Vector3.up, new Vector3(2f, 2.1f, .85f));
                if (actor.NeedsPose || GeometryUtility.TestPlanesAABB(viewPlanes, bounds))
                {
                    actor.Pose.Sample(now, focus, 1f / 30f);
                    actor.Deformation.Evaluate();
                    actor.NeedsPose = false;
                }
            }
        }

        public bool TryFrame(PrototypeTeam team, bool close, out Vector3 eye, out Vector3 target, out float fov)
        {
            eye = target = default;
            fov = close ? 39f : 53f;
            Transform first = null, last = null;
            int covered = 0;
            foreach (var actor in actors)
            {
                if (actor.Member.Team != team) continue;
                first ??= actor.Chair;
                last = actor.Chair;
                if (++covered == 3 && close) break;
            }
            if (first == null) return false;
            Vector3 along = (last.position - first.position).normalized;
            Vector3 midpoint = Vector3.Lerp(first.position, last.position, .46f);
            eye = midpoint + first.forward * (close ? 3.65f : 5.40f) + along * (close ? .59f : .85f) +
                Vector3.up * (close ? 1.34f : 2.05f);
            target = midpoint + first.forward * .20f + Vector3.up * (close ? .95f : .90f);
            return true;
        }

        #if UNITY_EDITOR
        public void PreviewFirst(PrototypeTeam team)
        {
            var actor = actors.FirstOrDefault(a => a.Member.Team == team);
            if (actor == null) return;
            actor.Pose.SetReaction(ReserveBenchPose.Reaction.Rise, match.PresentationTime + .5f);
        }
        #endif

        void ClearActors()
        {
            foreach (var actor in actors)
            {
                actor.Pose.Dispose();
                actor.Root.gameObject.SetActive(false);
                Destroy(actor.Root.gameObject);
            }
            actors.Clear();
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    public enum ExclusionReason { Temporary, ThirdPersonalFoul, ThirdPersonalPenalty, Misconduct, PenaltyInterference, ViolentAction }
    public enum ExclusionReturn { Pending, TimeServed, Goal, RecoveredPossession, AwardedThrow, ImmediateReplacement }
    public enum ExclusionStage { LeavingField, SwimmingOutside, Waiting, Entering, Complete }

    public sealed class MatchExclusion
    {
        public int EventId { get; }
        public string AthleteId { get; }
        public PrototypeTeam Team { get; }
        public int CapNumber { get; }
        public AthleteRole Role { get; }
        public FieldPositionRole FieldRole { get; }
        public ExclusionReason Reason { get; }
        public IllegalContact? Contact { get; }
        public MatchPhase Restart { get; }
        public int PersonalFouls { get; }
        public float AwardTime { get; }
        public float Duration { get; }
        public bool Permanent => Reason != ExclusionReason.Temporary || DisqualifiedAfterImproperEntry;
        public bool ImproperEntryCalled { get; internal set; }
        internal bool DisqualifiedAfterImproperEntry, AwaitingImproperEntryThrow;
        public int OpposingExclusionGroup { get; internal set; }
        internal PrototypeTeam? RestartPossession;
        public float Remaining { get; internal set; }
        public ExclusionReturn Authorization { get; internal set; }
        public ExclusionStage Stage { get; internal set; }
        public Vector3 DeparturePoint { get; internal set; }
        public Vector3 WaitingPoint { get; internal set; }
        public bool ArrivedAtGate { get; internal set; }
        public bool ReplacementEligible => Permanent && Authorization != ExclusionReturn.Pending;
        public bool ReplacementUnavailable { get; internal set; }
        public bool Resolved => Stage == ExclusionStage.Complete;
        public string ReplacementId { get; internal set; }
        internal Vector3 DepartureNormal;
        internal Vector3 EntryOutside, EntryInside, EntryRope;
        internal readonly Vector3[] OutsideRoute = new Vector3[5];
        internal int RouteIndex, RouteCount, WaitingSlot, DefendedEnd;
        internal bool AuthorizationSignalled;

        internal MatchExclusion(int id, SwimmerIdentity player, ExclusionReason reason, IllegalContact? contact,
            MatchPhase restart, float now, float duration)
        {
            EventId = id;
            AthleteId = player.MatchAthleteId ?? player.PlayerId;
            Team = player.Team;
            CapNumber = player.CapNumber;
            Role = player.Role;
            FieldRole = player.FieldPosition;
            Reason = reason;
            Contact = contact;
            Restart = restart;
            PersonalFouls = player.PersonalFouls;
            AwardTime = now;
            Duration = Remaining = duration;
        }
    }

    public sealed partial class MatchRules
    {
        readonly List<MatchExclusion> exclusions = new();
        int exclusionSequence;
        public IReadOnlyList<MatchExclusion> Exclusions => exclusions;
        public bool ProfessionalExclusions => useCompetitionReentryArea && pool != null && pool.HasPhysicalBasin;
        public float ExclusionSeconds => exclusionSeconds;
        internal int EligibilityRevision { get; private set; }
        public event System.Action<SwimmerIdentity, MatchExclusion> ReturnAuthorized;

        internal bool HasEligibleKeeper(PrototypeTeam team)
        {
            foreach (var player in roster.Members)
                if (player.Team == team && !player.IsFieldPlayer && player.EligibleForPlay) return true;
            return false;
        }

        static Vector3 Planar(Vector3 point) => Vector3.ProjectOnPlane(point, Vector3.up);
        const float EndRope = .30f;
        const float SideLane = .82f;
        const float NetClearanceLane = 1.13f;

        void RegisterExclusion(SwimmerIdentity player, bool isPenalty, IllegalContact? contact)
        {
            var reason = contact switch
            {
                IllegalContact.ViolentAction => ExclusionReason.ViolentAction,
                IllegalContact.Misconduct => ExclusionReason.Misconduct,
                IllegalContact.PenaltyInterference => ExclusionReason.PenaltyInterference,
                _ => player.PermanentlyRemoved
                    ? isPenalty ? ExclusionReason.ThirdPersonalPenalty : ExclusionReason.ThirdPersonalFoul
                    : ExclusionReason.Temporary
            };
            float duration = reason switch
            {
                ExclusionReason.ThirdPersonalPenalty => 0f,
                ExclusionReason.ViolentAction => 240f,
                _ => exclusionSeconds
            };
            var record = new MatchExclusion(++exclusionSequence, player, reason, contact, match.Phase,
                match.PresentationTime, duration);
            while (WaitingSlotUsed(player.Team, record.WaitingSlot)) record.WaitingSlot++;
            player.ActiveExclusion = record;
            player.ExclusionRemaining = duration;
            exclusions.Add(record);
            EligibilityRevision++;
            Park(player);
            ChooseDeparture(player, record);
            SetGate(player, record);
            if (reason == ExclusionReason.ThirdPersonalPenalty)
                Authorize(player, record, ExclusionReturn.ImmediateReplacement);
        }

        bool WaitingSlotUsed(PrototypeTeam team, int slot)
        {
            foreach (var record in exclusions)
                if (!record.Resolved && record.Team == team && record.WaitingSlot == slot) return true;
            return false;
        }

        Vector3 FieldPoint(float x, float z)
        {
            Vector3 point = pool.transform.TransformPoint(new Vector3(x, 0f, z));
            point.y = pool.Waterline;
            return point;
        }

        void ChooseDeparture(SwimmerIdentity player, MatchExclusion record)
        {
            var local = pool.transform.InverseTransformPoint(player.Motor.Position);
            float side = pool.Width * .5f;
            float end = pool.Length * .5f + EndRope;
            float sideSign = local.x < 0f ? -1f : 1f;
            float endSign = local.z < 0f ? -1f : 1f;
            var goal = local.z * pool.transform.InverseTransformPoint(Team(player.Team).DefendedGoal.transform.position).z >= 0f
                ? Team(player.Team).DefendedGoal : Team(player.Team).AttackingGoal;
            float postClearance = goal.Width * .5f + goal.PostThickness + player.Motor.SwimRadius + .66f;
            float across = sideSign * Mathf.Clamp(Mathf.Abs(local.x), postClearance, side - .42f);
            Vector3 atSide = FieldPoint(sideSign * side, Mathf.Clamp(local.z, -end + .42f, end - .42f));
            Vector3 atEnd = FieldPoint(across, endSign * end);
            bool useSide = Planar(atSide - player.Motor.Position).sqrMagnitude <= Planar(atEnd - player.Motor.Position).sqrMagnitude;
            record.DeparturePoint = useSide ? atSide : atEnd;
            record.DepartureNormal = useSide ? pool.transform.right * sideSign : pool.transform.forward * endSign;
        }

        int DefendedEnd(SwimmerIdentity player) =>
            pool.transform.InverseTransformPoint(Team(player.Team).DefendedGoal.transform.position).z < 0f ? -1 : 1;

        void SetGate(SwimmerIdentity player, MatchExclusion record)
        {
            record.DefendedEnd = DefendedEnd(player);
            float side = pool.Width * .5f;
            float end = pool.Length * .5f + EndRope;
            float gateSide = 1f;
            if (facilities != null)
                foreach (var facility in facilities)
                    if (facility.Serves(player.Team) && facility.waterEntry != null)
                    {
                        gateSide = pool.transform.InverseTransformPoint(facility.waterEntry.position).x < 0f ? -1f : 1f;
                        break;
                    }
            float gateX = gateSide * (side - .37f - (record.WaitingSlot % 3) * .60f);
            float row = .38f + Mathf.Min(record.WaitingSlot / 3, 1) * .43f;
            record.WaitingPoint = FieldPoint(gateX, record.DefendedEnd * (end + row));
            record.EntryOutside = record.WaitingPoint;
            record.EntryRope = FieldPoint(gateX, record.DefendedEnd * end);
            record.EntryInside = FieldPoint(gateX, record.DefendedEnd * (end - .59f));
        }

        void RouteOutside(SwimmerIdentity player, MatchExclusion record)
        {
            var local = pool.transform.InverseTransformPoint(player.Motor.Position);
            var gate = pool.transform.InverseTransformPoint(record.WaitingPoint);
            float side = pool.Width * .5f;
            float end = pool.Length * .5f + EndRope;
            float laneX = Mathf.Sign(local.x) * (side + SideLane);
            float sameEndLane = record.DefendedEnd * (end + .45f);
            float rearLane = record.DefendedEnd * (end + NetClearanceLane);
            record.RouteIndex = record.RouteCount = 0;
            if (Mathf.Abs(local.x) > side)
            {
                // Stay on this side of the rope until the route is behind the goal line.
                bool gateSide = local.x * gate.x > 0f;
                record.OutsideRoute[record.RouteCount++] = FieldPoint(laneX, gateSide ? sameEndLane : rearLane);
                if (!gateSide)
                    record.OutsideRoute[record.RouteCount++] = FieldPoint(gate.x, rearLane);
            }
            else if (local.z * gate.z < 0f)
            {
                // Cross the width only beyond the applicable goal net, then use the nearer side lane.
                float rear = Mathf.Sign(local.z) * (end + NetClearanceLane);
                bool gateSide = laneX * gate.x > 0f;
                record.OutsideRoute[record.RouteCount++] = FieldPoint(local.x, rear);
                record.OutsideRoute[record.RouteCount++] = FieldPoint(laneX, rear);
                record.OutsideRoute[record.RouteCount++] = FieldPoint(laneX, gateSide ? sameEndLane : rearLane);
                if (!gateSide)
                    record.OutsideRoute[record.RouteCount++] = FieldPoint(gate.x, rearLane);
            }
            else if (local.x * gate.x < 0f)
            {
                record.OutsideRoute[record.RouteCount++] = FieldPoint(local.x, rearLane);
                record.OutsideRoute[record.RouteCount++] = FieldPoint(Mathf.Sign(gate.x) * 3.1f, rearLane);
            }
            record.OutsideRoute[record.RouteCount++] = record.WaitingPoint;
        }

        void Authorize(SwimmerIdentity player, MatchExclusion record, ExclusionReturn cause)
        {
            if (record.Resolved || record.Authorization != ExclusionReturn.Pending || record.AwaitingImproperEntryThrow ||
                record.ImproperEntryCalled && cause == ExclusionReturn.Goal ||
                record.OpposingExclusionGroup != 0 && cause == ExclusionReturn.AwardedThrow ||
                record.Reason == ExclusionReason.ViolentAction && cause != ExclusionReturn.TimeServed) return;
            record.Authorization = cause;
            record.Remaining = player.ExclusionRemaining = 0f;
        }

        void AdvanceProfessionalExclusion(SwimmerIdentity player, MatchExclusion record)
        {
            if (record.DefendedEnd != DefendedEnd(player))
            {
                SetGate(player, record);
                record.ArrivedAtGate = false;
                if (record.Stage != ExclusionStage.LeavingField)
                {
                    var local = pool.transform.InverseTransformPoint(player.Motor.Position);
                    if (Mathf.Abs(local.x) < pool.Width * .5f && Mathf.Abs(local.z) < pool.Length * .5f + EndRope)
                    {
                        record.Stage = ExclusionStage.LeavingField;
                        ChooseDeparture(player, record);
                    }
                    else
                    {
                        record.Stage = ExclusionStage.SwimmingOutside;
                        RouteOutside(player, record);
                    }
                }
            }
            Vector3 position = player.Motor.Position;
            Vector3 look = ball.PlayPosition;
            if (match.IsPlaying && (record.Stage is ExclusionStage.Waiting or ExclusionStage.SwimmingOutside) &&
                !record.ImproperEntryCalled && UnauthorizedBodyEntry(position))
            {
                var taker = FindTaker(Other(player.Team), position);
                if (taker != null && Award(player, taker, taker, true, false, continuingExclusion: record))
                    return;
            }
            switch (record.Stage)
            {
                case ExclusionStage.LeavingField:
                    Vector3 exit = record.DeparturePoint + record.DepartureNormal * .64f;
                    float range = Vector3.Dot(position - record.DeparturePoint, record.DepartureNormal);
                    MoveExcluded(player, record, exit, look, range);
                    if (!Near(position, exit)) return;
                    record.Stage = ExclusionStage.SwimmingOutside;
                    if (!record.Permanent && record.Authorization == ExclusionReturn.Goal && !IsPenalty &&
                        !physicalExchanges.ContainsKey(player))
                    {
                        record.EntryOutside = exit;
                        record.EntryRope = record.DeparturePoint;
                        record.EntryInside = record.DeparturePoint - record.DepartureNormal * .62f;
                        BeginAuthorizedEntry(player, record);
                    }
                    else RouteOutside(player, record);
                    break;

                case ExclusionStage.SwimmingOutside:
                    Vector3 waypoint = record.OutsideRoute[record.RouteIndex];
                    MoveExcluded(player, record, waypoint, look);
                    if (Near(position, waypoint) && ++record.RouteIndex == record.RouteCount)
                        record.Stage = ExclusionStage.Waiting;
                    break;

                case ExclusionStage.Waiting:
                    MoveExcluded(player, record, record.WaitingPoint, look);
                    if (player.Motor.ExclusionSubmergence > .01f) return;
                    record.ArrivedAtGate = true;
                    player.AwaitingExit = false;
                    if (record.Authorization != ExclusionReturn.Pending) BeginAuthorizedEntry(player, record);
                    break;

                case ExclusionStage.Entering:
                    if (IsPenalty) return;
                    Vector3 inward = Planar(record.EntryInside - record.EntryOutside).normalized;
                    float distance = Vector3.Dot(position - record.EntryInside, inward);
                    MoveExcluded(player, record, record.EntryInside, look, distance +
                        Vector3.Dot(record.EntryInside - record.EntryRope, inward));
                    if (Near(position, record.EntryInside) && player.Motor.ExclusionSubmergence < .06f)
                    {
                        record.Stage = ExclusionStage.Complete;
                        player.ActiveExclusion = null;
                        player.EnteringField = player.AwaitingExit = false;
                        player.Motor.ClearExclusionMotion();
                        RestoreCollider(player);
                        EligibilityRevision++;
                        selection.RefreshEligibility();
                        Emit(RefereeDecision.Reentry, player, player.Team);
                    }
                    break;
            }
        }

        static bool Near(Vector3 current, Vector3 target) => Planar(current - target).sqrMagnitude < .0036f;

        static void MoveExcluded(SwimmerIdentity player, MatchExclusion record, Vector3 target, Vector3 look,
            float crossingDistance = 2f)
        {
            float depth = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.38f, -.06f, crossingDistance)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.17f, .43f, crossingDistance)));
            player.Motor.MoveForExclusion(record, target, look, depth);
        }

        bool UnauthorizedBodyEntry(Vector3 position)
        {
            var point = pool.transform.InverseTransformPoint(position);
            return Mathf.Abs(point.x) < pool.Width * .5f - .32f &&
                Mathf.Abs(point.z) < pool.Length * .5f + EndRope - .32f;
        }

        void ContinueExclusionAfterImproperEntry(SwimmerIdentity player, MatchExclusion record)
        {
            record.ImproperEntryCalled = record.AwaitingImproperEntryThrow = true;
            record.DisqualifiedAfterImproperEntry = player.PermanentlyRemoved;
            record.Authorization = ExclusionReturn.Pending;
            record.ArrivedAtGate = false;
            record.Stage = ExclusionStage.LeavingField;
            player.AwaitingExit = true;
            ChooseDeparture(player, record);
            improperEntryPenalty = record;
        }

        void BeginAuthorizedEntry(SwimmerIdentity player, MatchExclusion record)
        {
            if (physicalExchanges.ContainsKey(player) || record.Permanent && PhysicalExchangeReady && !record.ReplacementUnavailable)
                return;
            if (IsPenalty) return;
            if (record.Permanent && !TransferMandatoryReserve(player, record)) return;
            record.Stage = ExclusionStage.Entering;
            player.EnteringField = true;
            if (!record.AuthorizationSignalled)
            {
                record.AuthorizationSignalled = true;
                ReturnAuthorized?.Invoke(player, record);
            }
        }

        void ResetExclusions()
        {
            exclusions.Clear();
            exclusionSequence = 0;
            EligibilityRevision++;
        }
    }
}

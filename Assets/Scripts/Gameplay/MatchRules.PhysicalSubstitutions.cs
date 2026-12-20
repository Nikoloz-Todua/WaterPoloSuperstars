using System.Collections.Generic;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    public enum SubstitutionRoute { Corner, Flying }
    public enum SubstitutionStageKind { Queued, Rising, Walking, WaterEntry, Waiting, Contact, Crossing, Returning, Climbing, Sitting, Complete }

    public sealed partial class MatchRules
    {
        const float FacilityPlatformHalfDepth = .50f;

        sealed class PhysicalExchange
        {
            public MatchAthlete Reserve, Outgoing;
            public MatchExclusion Exclusion;
            public VenueTeamFacility Facility;
            public Transform Chair;
            public PrematchCast.Athlete Actor;
            public CeremonyPalm FieldPalm;
            public SubstitutionRoute Route;
            public SubstitutionStageKind Stage;
            public Vector3 Root, Facing, Gate, Boundary, Entry, Lip, Waiting, ContactPoint;
            public AquaticEntryTrajectory Dive;
            public float StageElapsed;
            public float? ContactGap;
            public int PathIndex, approachStep;
            public bool ContactMade, ReturnAlongChannel, Splash;
        }

        readonly Dictionary<SwimmerIdentity, PhysicalExchange> physicalExchanges = new();
        PoolsideReserveBenches benchPresentation;
        PreMatchPresentation aquaticLibrary;
        WaterInteractionEffects exchangeEffects;
        AnimationClip exchangeRise, exchangeSit, exchangeEntry, exchangeClimb;
        bool loadedExchangeClips;
        public bool PhysicalExchangeReady => ProfessionalExclusions && exchangeRise && exchangeSit && exchangeEntry &&
            exchangeClimb && benchPresentation && aquaticLibrary && aquaticLibrary.ExchangeSwim && aquaticLibrary.ExchangeTread;

        public SubstitutionStageKind GetSubstitutionStage(SwimmerIdentity slot) =>
            slot != null && physicalExchanges.TryGetValue(slot, out var change) ? change.Stage : SubstitutionStageKind.Complete;
        public string IncomingSubstitution(SwimmerIdentity slot) =>
            slot != null && physicalExchanges.TryGetValue(slot, out var change) ? AthleteCaption(change.Reserve) : "";
        public float? ObservedSubstitutionContact(SwimmerIdentity slot) =>
            slot != null && physicalExchanges.TryGetValue(slot, out var change) ? change.ContactGap : null;

        void CacheExchangePresentation()
        {
            if (!ProfessionalExclusions) return;
            if (!loadedExchangeClips)
            {
                loadedExchangeClips = true;
                exchangeRise = DeckMotion.LoadClip("BenchMotion/Bench_StandUp");
                exchangeSit = DeckMotion.LoadClip("BenchMotion/Bench_SitDown");
                exchangeEntry = DeckMotion.LoadClip("CeremonialMotion/WPS_Aquatic_Entry");
                exchangeClimb = DeckMotion.LoadClip("CeremonialMotion/WPS_Substitution_PoolExit");
            }
            if (benchPresentation == null) benchPresentation = FindAnyObjectByType<PoolsideReserveBenches>();
            if (aquaticLibrary == null) aquaticLibrary = FindAnyObjectByType<PreMatchPresentation>();
            if (exchangeEffects == null) exchangeEffects = FindAnyObjectByType<WaterInteractionEffects>();
        }

        public bool RequestSubstitution(SwimmerIdentity slot, string reserveId, SubstitutionRoute route = SubstitutionRoute.Corner)
        {
            PrepareBench();
            CacheExchangePresentation();
            if (!PhysicalExchangeReady || slot == null || !roster.Contains(slot) || slot.EnteringField ||
                physicalExchanges.ContainsKey(slot) || match.Phase is MatchPhase.PreMatch or MatchPhase.FullTime ||
                IsPenalty && slot.ActiveExclusion?.Reason != ExclusionReason.ThirdPersonalPenalty ||
                !benches.TryGetValue(slot.Team, out var poolOfPlayers)) return false;
            var reserve = poolOfPlayers.Find(a => a.Definition?.id == reserveId && AvailableAthlete(slot, a));
            if (reserve == null || !occupants.TryGetValue(slot, out var outgoing)) return false;
            var record = slot.ActiveExclusion;
            reserve.Reserved = true;
            incoming.Add(slot, reserve);
            physicalExchanges.Add(slot, new PhysicalExchange
            {
                Reserve = reserve, Outgoing = outgoing, Exclusion = record,
                Route = record != null ? SubstitutionRoute.Corner : route
            });
            return true;
        }

        bool AvailableAthlete(SwimmerIdentity slot, MatchAthlete candidate) =>
            ValidReserveRole(slot, candidate) && !candidate.Reserved && candidate.BenchVisual == null &&
            (!PhysicalExchangeReady || benchPresentation.ReserveSeat(slot.Team, candidate.Cap) != null);

        bool ValidReserveRole(SwimmerIdentity slot, MatchAthlete candidate) => candidate.Definition != null &&
            !candidate.Disqualified && candidate.Fouls < personalFoulLimit && candidate.Keeper == !slot.IsFieldPlayer;

        public bool CancelSubstitution(SwimmerIdentity slot)
        {
            if (slot == null || !physicalExchanges.TryGetValue(slot, out var exchange) ||
                exchange.Stage != SubstitutionStageKind.Queued) return false;
            exchange.Reserve.Reserved = false;
            incoming.Remove(slot);
            physicalExchanges.Remove(slot);
            return true;
        }

        bool CanAdvanceExchange(PhysicalExchange change) =>
            !IsPenalty || change.Exclusion?.Reason == ExclusionReason.ThirdPersonalPenalty &&
                match.Phase == MatchPhase.PenaltySetup;

        bool WaitingForImmediateReplacement()
        {
            foreach (var slot in roster.Members)
            {
                if (slot.ActiveExclusion?.Reason != ExclusionReason.ThirdPersonalPenalty) continue;
                if (physicalExchanges.TryGetValue(slot, out var change))
                {
                    if (change.Stage == SubstitutionStageKind.Crossing ||
                        match.PresentationTime < immediateReplacementUntil) return true;
                }
                else if (match.PresentationTime < immediateReplacementUntil && RecommendReserve(slot) != null)
                    return true;
            }
            return false;
        }

        void AdvancePhysicalExchanges()
        {
            if (physicalExchanges.Count == 0) return;
            foreach (var slot in roster.Members)
            {
                if (!physicalExchanges.TryGetValue(slot, out var change)) continue;
                if (CanAdvanceExchange(change)) StepExchange(slot, change);
            }
        }

        internal void InterruptExchangesAtChangeOfEnds()
        {
            if (physicalExchanges.Count == 0) return;
            foreach (var slot in roster.Members)
                if (physicalExchanges.TryGetValue(slot, out var change) &&
                    change.Facility != null && change.Facility.defendedEnd != DefendedEnd(slot))
                    InterruptAtChangeOfEnds(slot, change);
        }

        void InterruptAtChangeOfEnds(SwimmerIdentity slot, PhysicalExchange change)
        {
            RemoveExchangeActor(change);
            change.Outgoing.BenchVisual = null;
            change.Reserve.Reserved = false;
            incoming.Remove(slot);
            physicalExchanges.Remove(slot);
            benchPresentation.RefreshSeats();
            if (!slot.Exchanging) return;

            slot.Exchanging = false;
            if (slot.ActiveExclusion != null) return;
            slot.AwaitingExit = false;
            slot.Motor.ClearExclusionMotion();
            var start = slot.StartPosition;
            if (start != null) slot.Motor.ResetPose(start.position, start.rotation);
            RestoreCollider(slot);
            EligibilityRevision++;
            selection.RefreshEligibility();
        }

        void StepExchange(SwimmerIdentity slot, PhysicalExchange change)
        {
            if (change.Facility != null && change.Exclusion == null && slot.ActiveExclusion != null &&
                change.Stage <= SubstitutionStageKind.Waiting)
            {
                change.Exclusion = slot.ActiveExclusion;
                change.ReturnAlongChannel = change.Route == SubstitutionRoute.Flying &&
                    change.Stage == SubstitutionStageKind.Waiting;
                change.Route = SubstitutionRoute.Corner;
                SetExchangeGate(slot, change);
            }
            float age = change.StageElapsed += Time.fixedDeltaTime;
            switch (change.Stage)
            {
                case SubstitutionStageKind.Queued:
                    StartExchange(slot, change);
                    break;
                case SubstitutionStageKind.Rising:
                    SampleAction(change, exchangeRise, age, change.Chair.position, change.Chair.forward);
                    if (age < 1f) return;
                    change.Root = change.Chair.position + change.Chair.forward * .39f;
                    SetExchangeStage(slot, change, SubstitutionStageKind.Walking);
                    break;
                case SubstitutionStageKind.Walking:
                    if (!WalkFacility(change, true)) return;
                    change.Dive = new AquaticEntryTrajectory(change.Lip, change.Lip, -change.Facing, pool.Waterline, 2f);
                    SetExchangeStage(slot, change, SubstitutionStageKind.WaterEntry);
                    break;
                case SubstitutionStageKind.WaterEntry:
                    EnterWater(slot, change, age);
                    break;
                case SubstitutionStageKind.Waiting:
                    WaitForExchange(slot, change);
                    break;
                case SubstitutionStageKind.Contact:
                    PoseExchangeSwim(change, change.Waiting, change.Gate, false);
                    if (change.ContactMade && age >= .39f) SetExchangeStage(slot, change, SubstitutionStageKind.Crossing);
                    break;
                case SubstitutionStageKind.Crossing:
                    if (SwimExchange(change, change.Entry, change.Entry, true))
                        CompleteAdmission(slot, change);
                    break;
                case SubstitutionStageKind.Returning:
                    if (change.Route == SubstitutionRoute.Flying && change.approachStep == 0)
                    {
                        var outside = pool.transform.InverseTransformPoint(change.Root);
                        var bend = FieldPoint(outside.x, change.Facility.defendedEnd * (pool.Length * .5f + EndRope + .58f));
                        if (SwimExchange(change, bend, change.Lip, false)) change.approachStep++;
                        return;
                    }
                    Vector3 foot = change.Lip - change.Facing * .36f;
                    foot.y = pool.Waterline;
                    if (change.approachStep < 2)
                    {
                        var bend = foot - change.Facing * .28f;
                        if (SwimExchange(change, bend, change.Lip, false)) change.approachStep = 2;
                        return;
                    }
                    if (SwimExchange(change, foot, change.Lip, false))
                        SetExchangeStage(slot, change, SubstitutionStageKind.Climbing);
                    break;
                case SubstitutionStageKind.Climbing:
                    float progress = age / exchangeClimb.length;
                    SampleAction(change, exchangeClimb, progress, change.Lip, change.Facing);
                    PoseDeckGrip(change, progress);
                    if (age < exchangeClimb.length) return;
                    change.Root = change.Lip + change.Facing * .55f;
                    change.PathIndex = change.Facility.accessRoute.Length - 4;
                    SetExchangeStage(slot, change, SubstitutionStageKind.Sitting);
                    change.approachStep = 0;
                    break;
                case SubstitutionStageKind.Sitting:
                    if (change.approachStep == 0)
                    {
                        if (!WalkFacility(change, false)) return;
                        change.approachStep = 1;
                        change.StageElapsed = 0f;
                        return;
                    }
                    SampleAction(change, exchangeSit, age / 1.22f, change.Chair.position, change.Chair.forward);
                    if (age >= 1.22f) FinishExchange(slot, change);
                    break;
            }
        }

        void StartExchange(SwimmerIdentity slot, PhysicalExchange change)
        {
            if (slot.Interaction.HasBall || match.IsPeriodSprint || match.AwaitingOpeningPossession) return;
            foreach (var running in physicalExchanges)
                if (running.Key != slot && running.Key.Team == slot.Team &&
                    running.Value.Stage != SubstitutionStageKind.Queued) return;
            foreach (var facility in facilities)
                if (facility.Serves(slot.Team) && facility.accessRoute.Length >= 5)
                {
                    change.Facility = facility;
                    break;
                }
            change.Chair = benchPresentation.ReserveSeat(slot.Team, change.Reserve.Cap);
            if (change.Facility == null || change.Chair == null) { CancelSubstitution(slot); return; }
            change.Exclusion ??= slot.ActiveExclusion;
            if (change.Exclusion != null) change.Route = SubstitutionRoute.Corner;
            SetExchangeGate(slot, change);
            if (change.Facility.poolExitLip != null)
            {
                change.Lip = change.Facility.poolExitLip.position;
                change.Facing = change.Facility.poolExitLip.forward;
            }
            else
            {
                change.Facing = change.Facility.defendedEnd * pool.transform.forward;
                change.Lip = change.Facility.accessRoute[^4].position - change.Facing * FacilityPlatformHalfDepth;
            }
            change.Root = change.Chair.position;
            change.Actor = CopyExchangeActor(slot, change.Chair, change.Reserve);
            benchPresentation.VacateSeat(slot.Team, change.Reserve.Cap);
            SetExchangeStage(slot, change, SubstitutionStageKind.Rising);
        }

        void SetExchangeGate(SwimmerIdentity slot, PhysicalExchange change)
        {
            var marker = change.Exclusion ?? new MatchExclusion(0, slot, ExclusionReason.Temporary, null, match.Phase, 0f, 0f);
            if (change.Exclusion == null) SetGate(slot, marker);
            Vector3 local = pool.transform.InverseTransformPoint(marker.WaitingPoint);
            float x = Mathf.Abs(local.x);
            float side = Mathf.Sign(local.x);
            int end = change.Facility.defendedEnd;
            float endLine = pool.Length * .5f + EndRope;
            change.Gate = marker.WaitingPoint;
            if (change.Route == SubstitutionRoute.Flying)
            {
                float depth = Mathf.Clamp(Mathf.Abs(pool.transform.InverseTransformPoint(slot.Motor.Position).z), 1.5f, pool.Length * .5f - 1.1f);
                change.Gate = FieldPoint(side * (pool.Width * .5f + .45f), end * depth);
                change.Waiting = FieldPoint(side * (pool.Width * .5f + .69f), end * (depth + .59f));
                change.Boundary = FieldPoint(side * pool.Width * .5f, end * (depth + .59f));
                change.Entry = FieldPoint(side * (pool.Width * .5f - .56f), end * (depth + .59f));
            }
            else
            {
                x += x > pool.Width * .5f - 1f ? -.72f : .73f;
                change.Waiting = FieldPoint(side * x, end * (endLine + .43f));
                change.Boundary = FieldPoint(side * x, end * endLine);
                change.Entry = FieldPoint(side * x, end * (endLine - .59f));
            }
        }

        PrematchCast.Athlete CopyExchangeActor(SwimmerIdentity slot, Transform mark, MatchAthlete athlete)
        {
            var actor = new PrematchCast.Athlete(slot, transform, mark, mark.position, false, null, true, athlete.Cap,
                appearanceKey: athlete.Key);
            actor.Root.name = "Exchange " + athlete.Key;
            return actor;
        }

        bool WalkFacility(PhysicalExchange change, bool outgoingToPool)
        {
            var route = change.Facility.accessRoute;
            int platform = route.Length - 4;
            Vector3 next = outgoingToPool && change.PathIndex > platform ? change.Lip :
                change.PathIndex >= 0 ? route[change.PathIndex].position : change.Chair.position + change.Chair.forward * .40f;
            Vector3 delta = Planar(next - change.Root);
            Vector3 facing = delta.sqrMagnitude > .003f ? delta.normalized :
                outgoingToPool ? -change.Facility.defendedEnd * pool.transform.forward : change.Chair.forward;
            change.Root = Vector3.MoveTowards(change.Root, next, 2.35f * Time.fixedDeltaTime);
            change.Actor.Pose(change.Root, facing, match.PresentationTime, 1f, 0f, true);
            if ((change.Root - next).sqrMagnitude > .008f) return false;
            if (outgoingToPool) return change.PathIndex++ > platform;
            return change.PathIndex-- < 0;
        }

        void EnterWater(SwimmerIdentity slot, PhysicalExchange change, float age)
        {
            float t = AquaticEntryTrajectory.Approach + age;
            var phase = change.Dive.Sample(t, out var point, out float pose, out _);
            // The red area is shallower in plan than the ceremony lane. Scale the
            // horizontal travel to the measured lip-to-water segment.
            var wet = change.Lip - change.Facing * .62f;
            wet.y = pool.Waterline;
            Vector3 xy = Vector3.Lerp(change.Lip, wet, Mathf.SmoothStep(0f, 1f, age / .84f));
            point.x = xy.x;
            point.z = xy.z;
            SampleAction(change, exchangeEntry, pose, point, change.Dive.Forward);
            if (!change.Splash && phase == AquaticTransitionPhase.Submerged)
            {
                change.Splash = true;
                exchangeEffects?.EmitCeremonyEntry(wet, Vector3.down * 3f, .60f);
            }
            if (phase != AquaticTransitionPhase.Swimming) return;
            change.Root = wet;
            SetExchangeStage(slot, change, SubstitutionStageKind.Waiting);
        }

        void WaitForExchange(SwimmerIdentity slot, PhysicalExchange change)
        {
            if (change.ReturnAlongChannel)
            {
                var local = pool.transform.InverseTransformPoint(change.Root);
                var end = pool.transform.InverseTransformPoint(change.Waiting).z;
                if (SwimExchange(change, FieldPoint(local.x, end), change.Waiting, false))
                    change.ReturnAlongChannel = false;
                return;
            }
            if (change.Route == SubstitutionRoute.Flying && change.approachStep == 0)
            {
                var outside = pool.transform.InverseTransformPoint(change.Waiting);
                var local = pool.transform.InverseTransformPoint(change.Root);
                if (SwimExchange(change, FieldPoint(outside.x, local.z), change.Waiting, false)) change.approachStep++;
                return;
            }
            if (!SwimExchange(change, change.Waiting, change.Gate, false)) return;
            if (change.Exclusion != null)
            {
                if (!change.Exclusion.ArrivedAtGate || change.Exclusion.Authorization == ExclusionReturn.Pending) return;
                SignalExchangeEntry(slot, change.Exclusion);
                SetExchangeStage(slot, change, SubstitutionStageKind.Crossing);
                return;
            }
            if (!slot.Exchanging)
            {
                if (!match.IsPlaying || !slot.EligibleForPlay || slot.Interaction.HasBall) return;
                slot.Exchanging = true;
                Park(slot);
                EligibilityRevision++;
                selection.RefreshEligibility();
            }
            Vector3 gateOut = change.Gate - pool.transform.position;
            Vector3 normal = change.Route == SubstitutionRoute.Flying
                ? pool.transform.right * Mathf.Sign(Vector3.Dot(gateOut, pool.transform.right))
                : pool.transform.forward * change.Facility.defendedEnd;
            Vector3 line = change.Route == SubstitutionRoute.Flying
                ? change.Gate - normal * .45f : change.Gate - normal * .38f;
            bool atGate = Near(slot.Motor.Position, change.Gate);
            float depth = atGate ? 0f : RopeDepth(Vector3.Dot(slot.Motor.Position - line, normal));
            slot.Motor.MoveForExchange(change.Gate, change.Waiting, depth);
            if (!atGate || slot.Motor.ExclusionSubmergence > .06f) return;
            if (change.Route == SubstitutionRoute.Flying)
            {
                var animation = slot.Interaction.Visual.Animator;
                change.FieldPalm = new CeremonyPalm(animation.GetBoneTransform(HumanBodyBones.RightUpperArm),
                    animation.GetBoneTransform(HumanBodyBones.RightLowerArm), animation.GetBoneTransform(HumanBodyBones.RightHand), false);
                change.ContactPoint = (change.Waiting + change.Gate) * .5f + Vector3.up * .31f;
                SetExchangeStage(slot, change, SubstitutionStageKind.Contact);
                return;
            }
            SetExchangeStage(slot, change, SubstitutionStageKind.Crossing);
        }

        internal void SampleExchangeContacts()
        {
            if (match.IsPaused || match.GoalPresentationActive || physicalExchanges.Count == 0) return;
            foreach (var item in physicalExchanges)
            {
                var change = item.Value;
                if (IsPenalty || change.Stage != SubstitutionStageKind.Contact)
                {
                    change.Actor?.EvaluateDeformation();
                    continue;
                }
                Vector3 separation = Planar(change.Waiting - change.Gate).normalized;
                float weight = Mathf.SmoothStep(0f, 1f, change.StageElapsed / .24f);
                var incomingPalm = change.Actor.RightPalm;
                var outgoingPalm = change.FieldPalm;
                incomingPalm.Align(change.ContactPoint, -separation, Vector3.up, Vector3.down, weight, .70f);
                outgoingPalm.Align(change.ContactPoint, separation, Vector3.up, Vector3.down, weight, .70f);
                change.Actor.EvaluateDeformation();
                float gap = Vector3.Distance(incomingPalm.Position, outgoingPalm.Position);
                if (weight > .9f && gap <= .13f && incomingPalm.Position.y > pool.Waterline + .07f &&
                    outgoingPalm.Position.y > pool.Waterline + .07f)
                {
                    change.ContactMade = true;
                    change.ContactGap = gap;
                }
            }
        }

        bool SwimExchange(PhysicalExchange change, Vector3 target, Vector3 lookAt, bool crossing)
        {
            bool moving = !Near(change.Root, target);
            change.Root = Vector3.MoveTowards(change.Root, target, Time.fixedDeltaTime * 2.65f);
            Vector3 facing = moving ? target : lookAt;
            PoseExchangeSwim(change, change.Root, facing, moving, crossing);
            return Near(change.Root, target);
        }

        void PoseExchangeSwim(PhysicalExchange change, Vector3 at, Vector3 lookAt, bool moving, bool crossing = false)
        {
            Vector3 facing = Planar(lookAt - at);
            if (facing.sqrMagnitude < .005f) facing = change.Actor.Root.forward;
            float depth = crossing ? RopeDepth(Vector3.Dot(at - change.Boundary, Planar(change.Entry - change.Waiting).normalized)) : 0f;
            var clip = moving ? aquaticLibrary.ExchangeSwim : aquaticLibrary.ExchangeTread;
            float phase = Mathf.Repeat(match.PresentationTime / (moving ? 1.36f : 1.15f), 1f);
            SampleAction(change, clip, phase, at - Vector3.up, facing);
            if (crossing) change.Actor.StreamlineRopeCrossing(phase);
            else if (moving) change.Actor.ApplyFreestyle(1f, phase);
            var actorRoot = change.Actor.Root;
            float highest = change.Actor.Head.position.y;
            if (crossing && depth > .02f)
            {
                float feet = Mathf.Max(change.Actor.LeftFoot.position.y, change.Actor.RightFoot.position.y);
                highest = Mathf.Lerp(highest, Mathf.Max(highest, Mathf.Max(feet, change.Actor.Hips.position.y)), depth);
            }
            actorRoot.position += Vector3.up * (pool.Waterline + Mathf.Lerp(.15f, -.33f, depth) - highest);
        }

        void PoseDeckGrip(PhysicalExchange change, float progress)
        {
            float weight = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.07f, .23f, progress)) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.53f, .73f, progress)));
            if (weight <= 0f) return;
            Vector3 right = Vector3.Cross(Vector3.up, change.Facing);
            Vector3 centre = change.Lip + change.Facing * .08f + Vector3.up * .025f;
            change.Actor.LeftPalm.Align(centre - right * .23f, Vector3.down, change.Facing, -right, weight, .63f);
            change.Actor.RightPalm.Align(centre + right * .23f, Vector3.down, change.Facing, right, weight, .63f);
        }

        static float RopeDepth(float signed) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.42f, -.06f, signed)) *
            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.16f, .46f, signed)));

        void SampleAction(PhysicalExchange change, AnimationClip clip, float progress, Vector3 at, Vector3 facing)
        {
            change.Actor.Action(clip, progress, 1f, true);
            change.Actor.Pose(at, Planar(facing).normalized, match.PresentationTime, 0f, 0f, true);
        }

        void CompleteAdmission(SwimmerIdentity slot, PhysicalExchange change)
        {
            Vector3 outgoingPoint = slot.Motor.Position;
            var entering = change.Actor;
            change.Actor = CopyExchangeActor(slot, change.Chair, change.Outgoing);
            entering.Root.gameObject.SetActive(false);
            entering.Dispose();
            Destroy(entering.Root.gameObject);
            SwapAtEntry(slot);
            if (change.Exclusion != null)
            {
                change.Exclusion.ReplacementId = slot.MatchAthleteId;
                change.Exclusion.Stage = ExclusionStage.Complete;
            }
            slot.ActiveExclusion = null;
            slot.Exchanging = slot.EnteringField = slot.AwaitingExit = false;
            slot.ExclusionRemaining = 0f;
            slot.Motor.ClearExclusionMotion();
            slot.Motor.ResetPose(change.Entry, Quaternion.LookRotation(Team(slot.Team).AttackDirection));
            admittedBeforePenalty |= match.Phase == MatchPhase.PenaltySetup;
            RestoreCollider(slot);
            EligibilityRevision++;
            selection.RefreshEligibility();
            change.Outgoing.BenchVisual = change.Actor.Root;
            change.Root = outgoingPoint;
            change.approachStep = 0;
            change.Facing = change.Facility.defendedEnd * pool.transform.forward;
            PoseExchangeSwim(change, change.Root, change.Lip, false);
            SetExchangeStage(slot, change, SubstitutionStageKind.Returning);
            SubstitutionCompleted?.Invoke(slot, AthleteCaption(change.Outgoing), AthleteCaption(change.Reserve));
        }

        void FinishExchange(SwimmerIdentity slot, PhysicalExchange change)
        {
            RemoveExchangeActor(change);
            change.Outgoing.BenchVisual = null;
            if (change.Exclusion == null || !change.Exclusion.Permanent ||
                change.Exclusion.Reason is ExclusionReason.ThirdPersonalFoul or ExclusionReason.ThirdPersonalPenalty)
                benchPresentation.SeatReturningAthlete(new ReserveRosterMember(slot.Team, change.Outgoing.Cap,
                    change.Outgoing.Keeper, change.Outgoing.Definition, null, 0, change.Outgoing.Key), change.Chair);
            physicalExchanges.Remove(slot);
            SubstitutionStage?.Invoke(slot, "On bench");
        }

        void SetExchangeStage(SwimmerIdentity slot, PhysicalExchange change, SubstitutionStageKind stage)
        {
            change.Stage = stage;
            change.StageElapsed = 0f;
            SubstitutionStage?.Invoke(slot, stage.ToString());
        }

        void SignalExchangeEntry(SwimmerIdentity slot, MatchExclusion record)
        {
            if (record.AuthorizationSignalled) return;
            record.AuthorizationSignalled = true;
            ReturnAuthorized?.Invoke(slot, record);
        }

        void ResetPhysicalExchanges()
        {
            foreach (var change in physicalExchanges.Values) RemoveExchangeActor(change);
            physicalExchanges.Clear();
        }

        void ClosePhysicalExchanges()
        {
            if (physicalExchanges.Count == 0) return;
            foreach (var (slot, change) in physicalExchanges)
            {
                change.Reserve.Reserved = false;
                incoming.Remove(slot);
                if (change.Stage >= SubstitutionStageKind.Returning)
                {
                    if (change.Exclusion == null || !change.Exclusion.Permanent ||
                        change.Exclusion.Reason is ExclusionReason.ThirdPersonalFoul or ExclusionReason.ThirdPersonalPenalty)
                        benchPresentation.SeatReturningAthlete(new ReserveRosterMember(slot.Team, change.Outgoing.Cap,
                            change.Outgoing.Keeper, change.Outgoing.Definition, null, 0, change.Outgoing.Key), change.Chair);
                }
                change.Outgoing.BenchVisual = null;
                RemoveExchangeActor(change);
                if (!slot.Exchanging) continue;
                slot.Exchanging = false;
                if (slot.ActiveExclusion != null) continue;
                slot.AwaitingExit = false;
                slot.Motor.ClearExclusionMotion();
                RestoreCollider(slot);
                EligibilityRevision++;
            }
            physicalExchanges.Clear();
            benchPresentation?.RefreshSeats();
            selection.RefreshEligibility();
        }

        void RemoveExchangeActor(PhysicalExchange change)
        {
            if (change.Actor?.Root == null) return;
            change.Actor.Root.gameObject.SetActive(false);
            change.Actor.Dispose();
            Destroy(change.Actor.Root.gameObject);
        }

        public event System.Action<SwimmerIdentity, string, string> SubstitutionCompleted;
    }
}


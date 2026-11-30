using UnityEngine;

namespace ToduStudios.WaterPolo
{
    public enum SubstitutionMode { Assisted, Manual, Automatic }
    public enum SubstitutionReason { Fatigue, PersonalFouls, Exclusion, MandatoryReplacement }

    public readonly struct SubstitutionOffer
    {
        public readonly SwimmerIdentity Outgoing;
        public readonly string ReserveId, OutgoingDetails, IncomingDetails;
        public readonly SubstitutionReason Reason;
        public readonly float Deadline;
        public bool Mandatory => Reason == SubstitutionReason.MandatoryReplacement;

        internal SubstitutionOffer(SwimmerIdentity outgoing, string reserveId, string outgoingDetails,
            string incomingDetails, SubstitutionReason reason, float deadline)
        {
            Outgoing = outgoing;
            ReserveId = reserveId;
            OutgoingDetails = outgoingDetails;
            IncomingDetails = incomingDetails;
            Reason = reason;
            Deadline = deadline;
        }
    }

    public sealed partial class MatchRules
    {
        [SerializeField] SubstitutionMode substitutionMode = SubstitutionMode.Assisted;
        public SubstitutionMode CoachMode => substitutionMode;
        public SubstitutionOffer? CoachOffer { get; private set; }
        float nextCoachRead, nextHumanOffer, nextOpponentExchange;
        public event System.Action CoachOfferChanged;

        public void SetSubstitutionMode(SubstitutionMode mode)
        {
            substitutionMode = mode;
            if (CoachOffer is { Mandatory: false }) SetCoachOffer(null);
        }

        public bool ResolveSubstitutionOffer(bool accept)
        {
            if (CoachOffer is not SubstitutionOffer offer || !accept && offer.Mandatory) return false;
            bool result = !accept || RequestSubstitution(offer.Outgoing, offer.ReserveId,
                offer.Outgoing.IsFieldPlayer ? SubstitutionRoute.Flying : SubstitutionRoute.Corner);
            SetCoachOffer(null);
            nextHumanOffer = match.PresentationTime + 18f;
            return result;
        }

        void SetCoachOffer(SubstitutionOffer? offer)
        {
            CoachOffer = offer;
            CoachOfferChanged?.Invoke();
        }

        void UpdateSubstitutionCoach()
        {
            if (!ProfessionalExclusions || match.Phase is MatchPhase.PreMatch or MatchPhase.FullTime ||
                match.GoalPresentationActive) return;
            float now = match.PresentationTime;
            if (now < nextCoachRead) return;
            nextCoachRead = now + .34f;
            PrepareBench();
            CacheExchangePresentation();
            if (!PhysicalExchangeReady) return;

            if (CoachOffer is SubstitutionOffer offer)
            {
                if (offer.Outgoing == null || physicalExchanges.ContainsKey(offer.Outgoing) ||
                    !offer.Mandatory && offer.Reason == SubstitutionReason.Exclusion && offer.Outgoing.ActiveExclusion == null)
                    SetCoachOffer(null);
                else if (now >= offer.Deadline)
                    ResolveSubstitutionOffer(offer.Mandatory);
            }

            foreach (var slot in roster.Members)
            {
                if (slot.ActiveExclusion is not { Permanent: true } record || record.ReplacementUnavailable ||
                    physicalExchanges.ContainsKey(slot)) continue;
                var reserve = RecommendReserve(slot);
                if (reserve == null)
                {
                    record.ReplacementUnavailable = !benches.TryGetValue(slot.Team, out var rosterBench) ||
                        !rosterBench.Exists(candidate => ValidReserveRole(slot, candidate));
                    continue;
                }
                if (slot.Team != selection.HumanTeam || substitutionMode == SubstitutionMode.Automatic)
                    RequestSubstitution(slot, reserve.Definition.id);
                else if (CoachOffer is not { Mandatory: true })
                    Offer(slot, reserve, SubstitutionReason.MandatoryReplacement, 3.4f);
            }
            if (!match.IsPlaying || match.AwaitingOpeningPossession || ball.HasPendingThrow ||
                ball.ReleaseKind == BallReleaseKind.Shot && ball.IsAirborne || (match.ShotClock.PossessionTeam.HasValue && match.ShotClock.Remaining < 4f)) return;

            EvaluateTeamCoach(Other(selection.HumanTeam), false, now);
            if (substitutionMode != SubstitutionMode.Manual && CoachOffer == null)
                EvaluateTeamCoach(selection.HumanTeam, true, now);
        }

        void EvaluateTeamCoach(PrototypeTeam team, bool human, float now)
        {
            if (now < (human ? nextHumanOffer : nextOpponentExchange)) return;
            foreach (var entry in physicalExchanges)
                if (entry.Key.Team == team) return;

            SwimmerIdentity best = null;
            SubstitutionReason reason = default;
            float score = 0f;
            foreach (var slot in roster.Members)
            {
                if (slot.Team != team || slot.Interaction.HasBall || slot.PermanentlyRemoved ||
                    slot == selection.ActivePlayer && slot.ActiveExclusion == null && slot.Motor.Velocity.sqrMagnitude > 4f)
                    continue;
                bool excluded = slot.ActiveExclusion is { Authorization: ExclusionReturn.Pending };
                if (!excluded && (!slot.EligibleForPlay || !slot.IsFieldPlayer)) continue;
                float stamina = slot.GetComponent<SwimmerStamina>()?.Value ?? 1f;
                var why = excluded ? SubstitutionReason.Exclusion : slot.PersonalFouls == personalFoulLimit - 1
                    ? SubstitutionReason.PersonalFouls : SubstitutionReason.Fatigue;
                float priority = excluded ? 2f : stamina < .34f ? 1.3f - stamina :
                    why == SubstitutionReason.PersonalFouls && match.ShotClock.PossessionTeam != team ? .6f : 0f;
                if (priority <= score || RecommendReserve(slot) == null) continue;
                score = priority;
                reason = why;
                best = slot;
            }
            if (best == null) return;
            var candidate = RecommendReserve(best);
            if (human && substitutionMode == SubstitutionMode.Assisted)
            {
                Offer(best, candidate, reason, 5.2f);
                nextHumanOffer = now + 18f;
            }
            else if (RequestSubstitution(best, candidate.Definition.id, SubstitutionRoute.Flying))
            {
                if (human) nextHumanOffer = now + 18f;
                else nextOpponentExchange = now + 18f;
            }
        }

        MatchAthlete RecommendReserve(SwimmerIdentity slot)
        {
            if (!benches.TryGetValue(slot.Team, out var reserves)) return null;
            MatchAthlete best = null;
            float score = float.NegativeInfinity;
            foreach (var athlete in reserves)
            {
                if (!AvailableAthlete(slot, athlete)) continue;
                float merit = athlete.Stamina - athlete.Fouls * .21f;
                if (merit <= score) continue;
                score = merit;
                best = athlete;
            }
            return best;
        }

        void Offer(SwimmerIdentity slot, MatchAthlete candidate, SubstitutionReason reason, float seconds)
        {
            SetCoachOffer(new SubstitutionOffer(slot, candidate.Definition.id, ActiveAthleteDetails(slot),
                ReserveAthleteDetails(slot, candidate.Definition.id), reason, match.PresentationTime + seconds));
        }

        void ResetSubstitutionCoach()
        {
            nextCoachRead = nextHumanOffer = nextOpponentExchange = 0f;
            SetCoachOffer(null);
        }
    }
}

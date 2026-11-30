using System;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    public enum NumericalFormation { Normal, FourTwo, ThreeThree, CompactZone }

    public sealed partial class PrototypeTeamTactics
    {
        const float NumericalSampleSeconds = .22f;
        const float ShapeCommitment = 2.6f;
        static readonly Vector2[] FourTwo =
        {
            new(-5.1f, 2.65f), new(-1.65f, 2.30f), new(1.65f, 2.30f), new(5.1f, 2.65f),
            new(-2.85f, 6.30f), new(2.85f, 6.30f)
        };
        static readonly Vector2[] ThreeThree =
        {
            new(-4.9f, 2.75f), new(0f, 2.45f), new(4.9f, 2.75f),
            new(-4.1f, 5.95f), new(0f, 6.85f), new(4.1f, 5.95f)
        };

        readonly Vector3[] numericalStations = new Vector3[6];
        readonly bool[] usedStations = new bool[6];
        Vector3[] numericalTargets;
        int[] numericalSlots;
        SwimmerIdentity cachedSelected, stationCarrier;
        PrototypeTeam? numericalPossession;
        int numericalRevision = -1;
        NumericalFormation numericalFormation;
        GoalMouth numericalGoal;
        float nextNumericalSample, changeShapeAt, recoveryEnds;

        public NumericalFormation ActiveNumericalFormation
        {
            get { RefreshNumericalFormation(); return numericalFormation; }
        }

        internal bool TryNumericalPosition(SwimmerIdentity athlete, out Vector3 target)
        {
            RefreshNumericalFormation();
            int index = NumericalIndex(athlete);
            if (numericalFormation != NumericalFormation.Normal && index >= 0)
            {
                target = numericalTargets[index];
                return true;
            }
            target = default;
            return false;
        }

        int NumericalIndex(SwimmerIdentity athlete)
        {
            if (numericalSlots == null || athlete == null || !athlete.EligibleForPlay) return -1;
            for (int i = 0; i < roster.Members.Count; i++)
                if (roster.Members[i] == athlete && numericalSlots[i] >= 0) return i;
            return -1;
        }

        Vector3 RecoverFromZone(SwimmerIdentity athlete, Vector3 target)
        {
            if (numericalFormation != NumericalFormation.Normal || Time.time >= recoveryEnds) return target;
            int index = NumericalIndex(athlete);
            return index >= 0 ? Vector3.Lerp(target, numericalTargets[index],
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 1.1f, recoveryEnds - Time.time))) : target;
        }

        void RefreshNumericalFormation()
        {
            var rules = match != null ? match.Rules : null;
            if (rules == null || !rules.ProfessionalExclusions) return;
            var possession = match.ShotClock.PossessionTeam;
            float now = Time.time;
            var selection = match.Selection.ActivePlayer;
            if (now < nextNumericalSample && possession == numericalPossession && rules.EligibilityRevision == numericalRevision &&
                cachedSelected == selection && numericalGoal != null &&
                (numericalGoal == attackingGoal || numericalGoal == defendedGoal))
                return;
            nextNumericalSample = now + NumericalSampleSeconds;
            numericalPossession = possession;
            numericalRevision = rules.EligibilityRevision;
            cachedSelected = selection;

            int own = rules.ActiveFields(team);
            int opponents = rules.ActiveFields(team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue);
            var desired = NumericalFormation.Normal;
            Vector3 play = ball.PlayPosition;
            GoalMouth goal = possession == team ? attackingGoal : defendedGoal;
            bool ready = (match.IsPlaying && !match.AwaitingOpeningPossession) || rules.OrdinaryFreeThrow;
            if (ready && possession.HasValue && possession == team && own > opponents)
            {
                float depth = -goal.transform.InverseTransformPoint(play).z;
                bool transition = Counterattacking && depth > 9.4f;
                if (!transition && depth < 12.5f)
                    desired = PowerPlayShape(goal, play, own, now);
            }
            else if (ready && possession.HasValue && possession != team &&
                (own < opponents || own == opponents && !rules.HasEligibleKeeper(team)))
                desired = NumericalFormation.CompactZone;

            bool continued = desired == numericalFormation && goal == numericalGoal;
            if (!continued && desired == NumericalFormation.Normal)
                recoveryEnds = ready && numericalFormation == NumericalFormation.CompactZone && possession != team ? now + 1.1f : 0f;
            if (!continued && (desired == NumericalFormation.ThreeThree || desired == NumericalFormation.FourTwo))
                changeShapeAt = now + ShapeCommitment;
            numericalFormation = desired;
            numericalGoal = goal;
            if (desired == NumericalFormation.Normal) return;

            if (numericalTargets == null)
            {
                numericalTargets = new Vector3[roster.Members.Count];
                numericalSlots = new int[roster.Members.Count];
                Array.Fill(numericalSlots, -1);
            }
            int count = Mathf.Min(numericalStations.Length, own);
            SetNumericalStations(goal, play, count);
            Array.Clear(usedStations, 0, count);

            // Reserve around the human's actual location. A moving carrier keeps a nearby
            // station while the remaining swimmers fill the open passing lanes.
            stationCarrier = Carrier;
            ReserveNumericalStation(cachedSelected, count, continued);
            if (stationCarrier != cachedSelected) ReserveNumericalStation(stationCarrier, count, continued);
            for (int i = 0; i < roster.Members.Count; i++)
            {
                var athlete = roster.Members[i];
                if (athlete == cachedSelected || athlete == stationCarrier) continue;
                PlaceNumericalAthlete(athlete, i, count, continued);
            }
        }

        NumericalFormation PowerPlayShape(GoalMouth goal, Vector3 play, int own, float now)
        {
            bool wasThree = numericalFormation == NumericalFormation.ThreeThree;
            if (own < 6) return NumericalFormation.FourTwo;
            if (now < changeShapeAt) return wasThree ? NumericalFormation.ThreeThree : NumericalFormation.FourTwo;
            float posts = Pressure(GoalPosition(goal, -1.65f, 2.30f)) + Pressure(GoalPosition(goal, 1.65f, 2.30f));
            float top = Pressure(GoalPosition(goal, 0f, 6.2f));
            float side = Mathf.Abs(goal.transform.InverseTransformPoint(play).x);
            return posts - top * .8f > (wasThree ? .43f : .77f) && side > (wasThree ? 1f : 2.25f)
                ? NumericalFormation.ThreeThree : NumericalFormation.FourTwo;
        }

        Vector3 GoalPosition(GoalMouth goal, float lateral, float depth) =>
            Clamp(goal.transform.TransformPoint(new Vector3(lateral, 0f, -depth)));

        void SetNumericalStations(GoalMouth goal, Vector3 play, int count)
        {
            Vector3 local = goal.transform.InverseTransformPoint(play);
            bool defending = numericalFormation == NumericalFormation.CompactZone;
            float shift = Mathf.Clamp(local.x * .21f, -1.10f, 1.10f);
            int posts = count >= 5 ? 2 : 1;
            if (defending && count > 0)
            {
                int upper = count - posts;
                for (int i = 0; i < posts; i++)
                {
                    float x = posts == 2 ? Mathf.Lerp(-1.84f, 1.84f, i) : 0f;
                    numericalStations[i] = GoalPosition(goal, x + shift * .40f, 1.70f);
                }
                for (int i = 0; i < upper; i++)
                {
                    float x = upper == 1 ? 0f : Mathf.Lerp(-3.5f, 3.5f, (float)i / (upper - 1));
                    float pressure = Mathf.Clamp01(1f - Mathf.Abs(local.x - x) / 6f);
                    float depth = Mathf.Lerp(3.4f, 5.10f, pressure * Mathf.InverseLerp(2.2f, 6.5f, -local.z));
                    numericalStations[posts + i] = GoalPosition(goal, x + shift, depth);
                }
                return;
            }
            var shape = numericalFormation == NumericalFormation.ThreeThree ? ThreeThree : FourTwo;
            int close = count >= 6 ? 4 : Mathf.Max(1, count - 2);
            for (int i = 0; i < count; i++)
            {
                if (count >= 6)
                    numericalStations[i] = GoalPosition(goal, shape[i].x, shape[i].y);
                else if (i < close)
                    numericalStations[i] = GoalPosition(goal, close == 1 ? 0f : Mathf.Lerp(-4.2f, 4.2f, i / (close - 1f)), 2.45f);
                else
                    numericalStations[i] = GoalPosition(goal, count - close == 1 ? 0f : i == close ? -2.75f : 2.75f, 6.20f);
            }
        }

        void ReserveNumericalStation(SwimmerIdentity athlete, int count, bool continued)
        {
            if (athlete == null) return;
            for (int i = 0; i < roster.Members.Count; i++)
                if (roster.Members[i] == athlete)
                {
                    PlaceNumericalAthlete(athlete, i, count, continued);
                    return;
                }
        }

        void PlaceNumericalAthlete(SwimmerIdentity athlete, int index, int count, bool continued)
        {
            int prior = continued ? numericalSlots[index] : -1;
            numericalSlots[index] = -1;
            if (!Eligible(athlete) || athlete.Team != team) return;
            int best = -1;
            float score = float.PositiveInfinity;
            Vector3 predicted = athlete.Motor.Position + athlete.Motor.Velocity * .22f;
            bool onBall = athlete == stationCarrier || athlete == cachedSelected;
            for (int i = 0; i < count; i++)
            {
                if (usedStations[i]) continue;
                float cost = Planar(numericalStations[i] - predicted).sqrMagnitude;
                if (i == prior && !onBall) cost -= 9f;
                if (cost < score) { best = i; score = cost; }
            }
            if (best < 0) return;
            numericalSlots[index] = best;
            usedStations[best] = true;
            numericalTargets[index] = best == prior ? Vector3.Lerp(numericalTargets[index], numericalStations[best], .70f) : numericalStations[best];
        }

        internal bool TryPowerPlayDecision(SwimmerIdentity athlete, out SwimmerDecision decision)
        {
            decision = default;
            if (ActiveNumericalFormation is not (NumericalFormation.FourTwo or NumericalFormation.ThreeThree)) return false;
            Vector3 origin = athlete.Motor.Position;
            Vector3 aim = ShotTarget();
            float held = Time.time - ball.OwnershipStartedAt;
            bool clear = LaneClear(origin, aim, .77f);
            float quality = ShotQuality(origin);
            Vector3 goalward = Planar(aim - origin).normalized;
            bool ready = quality >= shotQualityThreshold && clear && Vector3.Dot(athlete.Motor.Facing, goalward) > -.20f;
            if (held > .42f && (ready || ShotUrgent && quality > .37f && clear))
            {
                decision = new SwimmerDecision(SwimmerAIBehaviour.Shoot, aim);
                return true;
            }
            SwimmerIdentity outlet = null;
            float best = .15f;
            if (held > .35f && Time.time - lastPassTime > .76f)
                foreach (var candidate in roster.FieldPlayers)
                {
                    if (candidate == athlete || candidate.Team != team || !Eligible(candidate)) continue;
                    Vector3 position = candidate.Motor.Position;
                    float distance = Planar(position - origin).magnitude;
                    if (distance < 2f || distance > 10.8f || !LaneClear(origin, position, laneClearance)) continue;
                    var frame = attackingGoal.transform;
                    float switchSide = Mathf.Abs(frame.InverseTransformPoint(position).x - frame.InverseTransformPoint(origin).x);
                    float score = ShotQuality(position) * .72f - Pressure(position) * .48f + switchSide * .052f - distance * .026f;
                    if (candidate == lastPasser && Time.time - lastPassTime < 2.4f) score -= .61f;
                    if (score > best) { best = score; outlet = candidate; }
                }
            if (outlet != null)
            {
                decision = new SwimmerDecision(SwimmerAIBehaviour.Pass, outlet.Motor.Position, outlet);
                return true;
            }
            if (!TryNumericalPosition(athlete, out Vector3 target)) target = CarryTarget(athlete);
            decision = new SwimmerDecision(SwimmerAIBehaviour.Carry, target);
            return true;
        }
    }
}

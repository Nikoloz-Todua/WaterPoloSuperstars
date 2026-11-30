using System.Collections.Generic;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    public sealed partial class MatchRules
    {
        readonly List<(SwimmerIdentity Offender, SwimmerIdentity Victim)> pendingHolds = new(4);
        int opposingGroup;
        bool neutralExclusionRestart;
        Vector3 neutralExclusionMark;

        bool QueueEvaluatedHold(SwimmerIdentity offender, SwimmerIdentity victim)
        {
            foreach (var call in pendingHolds)
                if (call.Offender == offender) return false;
            pendingHolds.Add((offender, victim));
            return true;
        }

        void ApplyQueuedExclusions()
        {
            if (pendingHolds.Count == 0) return;
            if (!match.IsPlaying || advantageShooter != null)
            {
                pendingHolds.Clear();
                return;
            }
            var first = pendingHolds[0];
            var possession = ball.Owner?.Identity.Team ??
                (match.ShotClock.AwaitingShotRecovery ? null : match.ShotClock.PossessionTeam);
            if (pendingHolds.Count == 1)
            {
                var owner = ball.Owner != null && ball.Owner.Identity.Team == first.Victim.Team
                    ? ball.Owner.Identity : first.Victim;
                Award(first.Offender, first.Victim, owner, false, true, contact: IllegalContact.Hold);
                pendingHolds.Clear();
                return;
            }

            Vector3 mark = pool.ClampPosition(ball.PhysicsPosition, .5f);
            var previousOwner = ball.Owner?.Identity;
            ordinaryFoul = true;
            penalty = false;
            penaltyKeeper = null;
            bool opposing = pendingHolds.Exists(call => call.Offender.Team != first.Offender.Team);
            if (!opposing) possession = Other(first.Offender.Team);
            match.BeginRuleRestart(false, true);
            int group = opposing ? ++opposingGroup : 0;
            foreach (var call in pendingHolds)
                RecordGroupedHold(call.Offender, possession ?? Other(call.Offender.Team), group, possession);
            pendingHolds.Clear();
            readyAt = match.PresentationTime + setupSeconds;
            taker = possession.HasValue
                ? previousOwner != null && previousOwner.Team == possession && previousOwner.EligibleForPlay
                    ? previousOwner : FindTaker(possession.Value, mark)
                : null;
            if (!opposing)
            {
                match.ShotClock.AwardFoul(possession.Value, true);
                ReleaseTeam(possession.Value, ExclusionReturn.AwardedThrow);
            }
            if (taker != null)
            {
                taker.Motor.ResetPose(mark, Quaternion.LookRotation(Team(taker.Team).AttackDirection));
                ball.TryAwardRestart(taker.Interaction, mark);
            }
            else if (!possession.HasValue)
            {
                neutralExclusionRestart = true;
                neutralExclusionMark = mark;
                match.ShotClock.ResetPossession();
            }
            else match.EndRuleRestart();
            selection.RefreshEligibility();
        }

        void RecordGroupedHold(SwimmerIdentity offender, PrototypeTeam awarded, int group, PrototypeTeam? possession)
        {
            Vector3 incident = offender.Motor.Position;
            offender.PersonalFouls++;
            offender.PermanentlyRemoved |= offender.PersonalFouls >= personalFoulLimit;
            RegisterExclusion(offender, false, IllegalContact.Hold);
            offender.ActiveExclusion.OpposingExclusionGroup = group;
            offender.ActiveExclusion.RestartPossession = possession;
            RecordDiscipline(offender, false);
            Emit(RefereeDecision.Exclusion, offender, awarded, incident, ball.PhysicsPosition, IllegalContact.Hold);
        }

        void ReleaseOpposingExclusions(PrototypeTeam team)
        {
            foreach (var athlete in roster.Members)
            {
                var record = athlete.ActiveExclusion;
                if (record == null || record.OpposingExclusionGroup == 0) continue;
                if (!record.RestartPossession.HasValue) record.RestartPossession = team;
                else if (record.RestartPossession != team)
                    Authorize(athlete, record, ExclusionReturn.RecoveredPossession);
            }
        }

        void ResetExclusionDecisions()
        {
            pendingHolds.Clear();
            opposingGroup = 0;
            neutralExclusionRestart = false;
            improperEntryPenalty = null;
        }
    }
}

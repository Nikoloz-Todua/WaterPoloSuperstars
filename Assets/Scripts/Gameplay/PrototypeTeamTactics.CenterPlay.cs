using Unity.Profiling;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    internal enum CenterDefensePosition { Approach, Rear, LeftShade, RightShade, Front }

    internal readonly struct CenterContact
    {
        internal readonly SwimmerIdentity Opponent;
        internal readonly Vector3 TowardOpponent, BallPoint;
        internal readonly float Weight, Resistance;
        internal CenterContact(SwimmerIdentity opponent, Vector3 towardOpponent, Vector3 ballPoint, float weight, float resistance)
        { Opponent = opponent; TowardOpponent = towardOpponent; BallPoint = ballPoint; Weight = weight; Resistance = resistance; }
    }

    public sealed partial class PrototypeTeamTactics
    {
        private static readonly ProfilerMarker CenterSampling = new ProfilerMarker("WaterPolo.CenterTactics");
        private const float ContactDistance = 1.15f;
        private SwimmerIdentity primaryCenter, secondaryCenter;
        private Vector3 primaryStation, secondaryStation;
        private CenterPair firstPair, secondPair;
        private float nextCenterPlan;
        private SwimmerIdentity centerDriver;
        private Vector3 driveTarget, driveGate;
        private float driveUntil, driveRetry;
        private int drivingFieldAdvantage;
        private bool drivePastGate, attackPlanActive;
        public SwimmerIdentity PrimaryCenter => primaryCenter;
        public SwimmerIdentity SecondaryCenter => secondaryCenter;
        public SwimmerIdentity CenterDriver => centerDriver;

        private struct CenterPair
        {
            internal SwimmerIdentity Attacker, Defender;
            internal Vector3 Target, Axis;
            internal CenterDefensePosition Position;
            internal float Side, Effort, Advantage;
        }

        internal void UpdateCenterAttack()
        {
            if (Time.time < nextCenterPlan && Eligible(primaryCenter) &&
                (centerDriver == null || Eligible(centerDriver))) return;
            using var sample = CenterSampling.Auto();
            nextCenterPlan = Time.time + SupportInterval;
            attackPlanActive = true;
            primaryCenter = null;
            foreach (var p in roster.FieldPlayers)
                if (p.Team == team && p.FieldPosition == FieldPositionRole.CentreForward && Eligible(p))
                { primaryCenter = p; break; }
            var frame = attackingGoal.transform;
            Vector3 play = frame.InverseTransformPoint(ball.PlayPosition);
            float shift = Mathf.Clamp(play.x * .19f, -1.45f, 1.45f);
            var opposition = match.Team(team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue);
            if (opposition == null || primaryCenter == null) { CancelDrive(); return; }
            if (opposition.firstPair.Attacker == primaryCenter && opposition.firstPair.Position == CenterDefensePosition.Front)
                shift = Mathf.Clamp(shift - opposition.firstPair.Side * .9f, -2.15f, 2.15f);
            primaryStation = Clamp(frame.TransformPoint(shift, 0f, ShotUrgent ? -2.42f : -2.80f));
            UpdateDrive(play);
        }

        internal void ClearCenterAttack()
        {
            if (!attackPlanActive) return;
            attackPlanActive = false;
            primaryCenter = null;
            nextCenterPlan = 0f;
            CancelDrive();
        }

        internal void UpdateCenterDefense(PrototypeTeamTactics attack)
        {
            RefreshAssignments();
            UpdatePair(ref firstPair, attack.primaryCenter, null);
            UpdatePair(ref secondPair, attack.secondaryCenter, firstPair.Defender);
        }

        internal void ClearCenterDefense() { firstPair = secondPair = default; }

        private void UpdatePair(ref CenterPair pair, SwimmerIdentity attacker, SwimmerIdentity reserved)
        {
            SwimmerIdentity marker = null;
            if (Eligible(attacker))
                for (int i = 0; i < roster.Members.Count; i++)
                    if (marks[i] == attacker && roster.Members[i] != reserved && Eligible(roster.Members[i]))
                    { marker = roster.Members[i]; break; }
            if (marker == null) { pair = default; return; }
            if (pair.Attacker != attacker || pair.Defender != marker) pair = default;
            pair.Attacker = attacker;
            pair.Defender = marker;
            Vector3 root = attacker.Motor.Position;
            Vector3 rear = Planar(defendedGoal.transform.position - root).normalized;
            Vector3 pass = Planar(ball.PlayPosition - root);
            Vector3 towardBall = pass.normalized;
            Vector3 side = Vector3.Cross(Vector3.up, rear);
            float flank = Vector3.Dot(towardBall, side);
            Vector3 opponent = Planar(marker.Motor.Position - root);
            float distance = opponent.magnitude;
            float ballAlignment = Vector3.Dot(opponent.normalized, towardBall);
            float depth = -defendedGoal.transform.InverseTransformPoint(root).z;
            bool keeperCover = false;
            for (int i = 0; i < roster.Members.Count; i++)
            {
                var p = roster.Members[i];
                if (p.Team == team && !p.IsFieldPlayer && p.EligibleForPlay)
                { keeperCover = Planar(p.Motor.Position - defendedGoal.transform.position).sqrMagnitude < 7f; break; }
            }
            bool front = ball.Owner != attacker.Interaction && defenseStrategy == DefenseStrategy.Press &&
                keeperCover && depth > 2.15f && depth < 4.5f && pass.sqrMagnitude > 9f && Mathf.Abs(flank) > .36f;
            if (Mathf.Abs(flank) > .25f) pair.Side = Mathf.Sign(flank);
            if (pair.Side == 0f) pair.Side = marker.CapNumber % 2 == 0 ? 1f : -1f;
            Vector3 targetDirection = front ? towardBall :
                (rear + side * flank * (defenseStrategy == DefenseStrategy.Press ? 1.22f : .62f)).normalized;
            float angle = Vector3.SignedAngle(opponent.sqrMagnitude > .01f ? opponent : rear, targetDirection, Vector3.up);
            if (distance < 1.85f && Mathf.Abs(angle) > 28f)
            {
                if (Mathf.Abs(angle) > 155f) angle = pair.Side * 155f;
                targetDirection = Quaternion.AngleAxis(Mathf.Clamp(angle, -54f, 54f), Vector3.up) * opponent.normalized;
            }
            pair.Target = Clamp(root + targetDirection * (front ? .81f : .76f) +
                Vector3.ClampMagnitude(Planar(attacker.Motor.Velocity) * .17f, .30f));
            pair.Axis = opponent.normalized;
            pair.Position = distance > 1.35f ? CenterDefensePosition.Approach :
                ballAlignment > (pair.Position == CenterDefensePosition.Front ? .76f : .88f) && Vector3.Dot(pair.Axis, rear) < .28f
                    ? CenterDefensePosition.Front : Mathf.Abs(Vector3.Dot(pair.Axis, side)) > .52f
                    ? (Vector3.Dot(pair.Axis, side) > 0f ? CenterDefensePosition.RightShade : CenterDefensePosition.LeftShade)
                    : CenterDefensePosition.Rear;
            pair.Advantage = Mathf.Clamp01(.56f - ballAlignment * .37f + (attacker.Motor.CenterCapability - marker.Motor.CenterCapability) * .23f);
            float contact = depth > 1f && depth < 6.2f ? Mathf.InverseLerp(ContactDistance, .68f, distance) : 0f;
            Vector3 relative = Planar(attacker.Motor.Velocity - marker.Motor.Velocity);
            if (Vector3.Dot(relative, pair.Axis) < -.62f) contact *= .32f;
            pair.Effort = Mathf.MoveTowards(pair.Effort, contact, Time.fixedDeltaTime * (contact > pair.Effort ? 5f : 8f));
        }

        internal bool ReadCenterContact(SwimmerIdentity player, out CenterContact contact) =>
            ReadCenterContact(firstPair, player, out contact) || ReadCenterContact(secondPair, player, out contact);

        private bool ReadCenterContact(CenterPair pair, SwimmerIdentity player, out CenterContact contact)
        {
            contact = default;
            if (pair.Effort < .01f || (pair.Attacker != player && pair.Defender != player)) return false;
            bool attacker = pair.Attacker == player;
            var other = attacker ? pair.Defender : pair.Attacker;
            contact = new CenterContact(other, attacker ? pair.Axis : -pair.Axis, ball.PlayPosition,
                pair.Effort, Mathf.Lerp(.21f, .51f, other.Motor.CenterCapability));
            return true;
        }

        internal bool TryCenterMovement(SwimmerIdentity player, out Vector3 target, out Vector3 look)
        {
            look = ball.PlayPosition;
            if (player == primaryCenter) { target = primaryStation; return true; }
            if (player == secondaryCenter) { target = secondaryStation; return true; }
            if (player == centerDriver)
            {
                if (Planar(player.Motor.Position - driveGate).sqrMagnitude < .85f) drivePastGate = true;
                target = drivePastGate ? driveTarget : driveGate;
                look = target;
                return true;
            }
            if (firstPair.Defender == player) { target = firstPair.Target; return true; }
            if (secondPair.Defender == player) { target = secondPair.Target; return true; }
            target = default;
            return false;
        }

        internal bool TryCenterEntry(SwimmerIdentity passer, SwimmerIdentity receiver, Vector3 aim, out Vector3 target)
        {
            target = default;
            if (!attackPlanActive || !Eligible(receiver) || receiver.Team != team ||
                (receiver != primaryCenter && receiver != secondaryCenter && receiver != centerDriver)) return false;
            Vector3 origin = passer.Motor.Position;
            Vector3 root = receiver.Motor.Position;
            var frame = attackingGoal.transform;
            Vector3 local = frame.InverseTransformPoint(root);
            if (local.z < -6.6f || local.z > -2.15f) return false;
            float best = float.NegativeInfinity;
            foreach (int side in EntrySides)
            {
                Vector3 point = Clamp(root + frame.right * (side * .86f) - frame.forward * .36f +
                    Vector3.ClampMagnitude(Planar(receiver.Motor.Velocity) * .20f, .36f));
                Vector3 lane = Planar(point - origin);
                float range = lane.magnitude;
                if (range < 2.45f || range > 10.4f || Vector3.Dot(aim, lane / range) < .83f ||
                    !LaneClear(origin, point, .61f)) continue;
                float clearance = Mathf.Min(2.7f, 3f * (1f - Pressure(point)));
                float reach = Planar(point - root).magnitude;
                if (clearance < .68f || reach > 1.42f) continue;
                foreach (var p in roster.Members)
                    if (p.Team != team && !p.IsFieldPlayer && p.EligibleForPlay &&
                        Planar(p.Motor.Position - point).sqrMagnitude < 1.55f) { clearance = 0f; break; }
                if (clearance <= 0f) continue;
                var defending = match.Team(team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue);
                CenterPair pair = defending != null && defending.firstPair.Attacker == receiver ? defending.firstPair :
                    defending != null ? defending.secondPair : default;
                float advantage = pair.Attacker == receiver ? pair.Advantage : .62f;
                float score = clearance + advantage * .82f - reach * .36f - range * .05f;
                if (score <= best) continue;
                best = score;
                target = point;
            }
            return best > .52f;
        }

        private static readonly int[] EntrySides = { -1, 1 };

        internal bool ChooseCenterEntry(SwimmerIdentity passer, out SwimmerIdentity receiver, out Vector3 target)
        {
            receiver = null;
            target = default;
            if (!attackPlanActive || passer == primaryCenter || passer == secondaryCenter ||
                ShotUrgent || match.ShotClock.LiveSecondsRemaining < 4f) return false;
            float best = float.NegativeInfinity;
            ConsiderCenter(passer, primaryCenter, ref receiver, ref target, ref best);
            ConsiderCenter(passer, secondaryCenter != null ? secondaryCenter : centerDriver, ref receiver, ref target, ref best);
            return receiver != null;
        }

        private void ConsiderCenter(SwimmerIdentity passer, SwimmerIdentity candidate, ref SwimmerIdentity receiver,
            ref Vector3 target, ref float best)
        {
            if (!Eligible(candidate) || candidate == passer || candidate == lastReceiver && Time.time - lastPassTime < 4.2f) return;
            Vector3 ray = Planar(candidate.Motor.Position - passer.Motor.Position).normalized;
            if (!TryCenterEntry(passer, candidate, ray, out Vector3 point)) return;
            float score = 1f - Pressure(point) + (1f - ShotQuality(passer.Motor.Position)) - Planar(point - passer.Motor.Position).magnitude * .1f;
            if (score <= best) return;
            best = score;
            target = point;
            receiver = candidate;
        }

        internal SwimmerIdentity CenterOutlet(SwimmerIdentity passer)
        {
            if (!attackPlanActive || (passer != primaryCenter && passer != secondaryCenter)) return null;
            SwimmerIdentity best = null;
            float bestScore = .45f;
            Vector3 root = passer.Motor.Position;
            foreach (var p in roster.FieldPlayers)
            {
                if (!Eligible(p) || p.Team != team || p == passer || p == primaryCenter || p == secondaryCenter) continue;
                float span = Planar(p.Motor.Position - root).magnitude;
                if (span < 2.6f || span > 10.3f || !LaneClear(root,p.Motor.Position,.68f)) continue;
                float score = ShotQuality(p.Motor.Position) + (1f - Pressure(p.Motor.Position)) * .82f - span * .055f;
                if (p == lastPasser && Time.time - lastPassTime < 2.6f) score -= .32f;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        private Vector3 ReserveCenterSpace(SwimmerIdentity player, Vector3 point)
        {
            if (!attackPlanActive || primaryCenter == null || player == primaryCenter || player == centerDriver) return point;
            Transform frame = attackingGoal.transform;
            Vector3 local = frame.InverseTransformPoint(point);
            if (local.z < -6.6f) return point;
            float side = local.x < 0f ? -1f : 1f;
            float width = secondaryCenter != null ? 3.7f : 2.85f;
            if (Mathf.Abs(local.x) < width)
            {
                local.x = side * width;
                local.z = Mathf.Min(local.z, -4.8f);
            }
            if (centerDriver != null && Mathf.Sign(frame.InverseTransformPoint(driveTarget).x) == side &&
                local.z > -5.25f && Mathf.Abs(local.x) < 4.1f) local.x = side * 4.1f;
            return Clamp(frame.TransformPoint(local));
        }

        internal bool IsCenterMarker(SwimmerIdentity athlete, SwimmerIdentity receiver) =>
            (firstPair.Attacker == receiver && firstPair.Defender == athlete) ||
            (secondPair.Attacker == receiver && secondPair.Defender == athlete);

        private void CancelDrive()
        {
            if (centerDriver != null) driveRetry = Time.time + 3.5f;
            centerDriver = secondaryCenter = null;
            drivePastGate = false;
        }

        private void UpdateDrive(Vector3 play)
        {
            // A driver uses a distinct far-post lane. Both centers remain temporary tactical roles.
            if (centerDriver != null && (!Eligible(centerDriver) || Time.time >= driveUntil ||
                match.ShotClock.PossessionTeam != team || match.ShotClock.LiveSecondsRemaining < 5f || centerDriver == Carrier ||
                FieldAdvantage != drivingFieldAdvantage || secondaryCenter == null && Time.time > driveUntil - 5.35f &&
                Pressure(driveTarget) > .80f && !LaneClear(centerDriver.Motor.Position, driveTarget, .66f)))
                CancelDrive();
            if (centerDriver == null && Time.time >= driveRetry && Carrier != null && Carrier.IsFieldPlayer &&
                Carrier != primaryCenter && match.ShotClock.LiveSecondsRemaining > 8f &&
                play.z > -10.4f && play.z < -4.65f && Mathf.Abs(play.x) > 2.5f && FieldAdvantage >= 0)
            {
                float side = -Mathf.Sign(play.x);
                var frame = attackingGoal.transform;
                Vector3 destination = Clamp(frame.TransformPoint(side * 1.55f, 0f, -2.70f));
                Vector3 gate = Clamp(frame.TransformPoint(side * 2.85f, 0f, -4.65f));
                float best = 10f;
                foreach (var p in roster.FieldPlayers)
                {
                    if (!Eligible(p) || p.Team != team || p == Carrier || p == primaryCenter ||
                        p == match.Selection.ActivePlayer || p.FieldPosition == FieldPositionRole.CentreBack) continue;
                    Vector3 local = frame.InverseTransformPoint(p.Motor.Position);
                    if (local.x * side < 1.6f || local.z > -3.8f || local.z < -9.5f ||
                        !LaneClear(p.Motor.Position, gate, .62f) || !LaneClear(gate, destination, .56f)) continue;
                    float distance = Planar(p.Motor.Position - gate).magnitude - p.Motor.CenterCapability * .6f;
                    if (distance >= best) continue;
                    best = distance;
                    centerDriver = p;
                    driveTarget = destination;
                    driveGate = gate;
                    driveUntil = Time.time + 6.2f;
                    drivingFieldAdvantage = FieldAdvantage;
                }
            }
            if (centerDriver == null) return;
            var goal = attackingGoal.transform;
            float driverSide = Mathf.Sign(goal.InverseTransformPoint(driveTarget).x);
            primaryStation = Clamp(goal.TransformPoint(-driverSide * 1.55f, 0f, -2.83f));
            secondaryStation = driveTarget;
            if (Planar(centerDriver.Motor.Position - driveTarget).sqrMagnitude < 1.05f) secondaryCenter = centerDriver;
        }
    }
}

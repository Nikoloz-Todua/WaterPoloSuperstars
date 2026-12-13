using UnityEngine;

namespace ToduStudios.WaterPolo
{
    public readonly struct SwimmerDecision
    {
        public readonly SwimmerAIBehaviour Behaviour;
        public readonly Vector3 Target;
        public readonly SwimmerIdentity Receiver;
        public readonly PassDelivery Delivery;
        public SwimmerDecision(SwimmerAIBehaviour behaviour, Vector3 target, SwimmerIdentity receiver = null,
            PassDelivery delivery = PassDelivery.Dry)
        { Behaviour = behaviour; Target = target; Receiver = receiver; Delivery = delivery; }
    }

    /// <summary>Shared tactical reasoning for either team. Returns intent; never moves bodies or assigns ownership.</summary>
    public static class WaterPoloDecision
    {
        public static SwimmerDecision Evaluate(SwimmerIdentity player, PrototypeTeamTactics team, SwimmerIdentity selected = null)
        {
            BallController ball = team.Ball;
            SwimmerIdentity carrier = team.Carrier;
            if (carrier == player)
            {
                if (team.TryPowerPlayDecision(player, out var powerPlay)) return powerPlay;
                float held = Time.time - ball.OwnershipStartedAt;
                if (held >= team.MinimumHoldTime || team.ShotUrgent)
                {
                    Vector3 goal = team.ShotTarget();
                    float range=PrototypeTeamTactics.Planar(team.AttackingGoal.transform.position-player.Motor.Position).magnitude;
                    bool reachable=range<=Mathf.Min(team.ShootingRange+1f,ball.EstimateFlatTravelRange(team.AIShotSpeed)*0.85f);
                    if (team.ShotQuality(player.Motor.Position) >= team.ShotQualityThreshold || (team.ShotUrgent && reachable))
                        return new SwimmerDecision(SwimmerAIBehaviour.Shoot, goal);
                    if (team.CanPass && team.ChooseCenterEntry(player, out var center, out Vector3 entry))
                        return new SwimmerDecision(SwimmerAIBehaviour.Pass, entry, center, PassDelivery.Wet);
                    var receiver = team.CanPass ? team.CenterOutlet(player) ?? team.BetterPass(player) : null;
                    if (receiver != null) return new SwimmerDecision(SwimmerAIBehaviour.Pass, receiver.Motor.Position, receiver);
                    if (held >= team.MaximumHoldTime && reachable) return new SwimmerDecision(SwimmerAIBehaviour.Shoot, goal);
                }
                return new SwimmerDecision(SwimmerAIBehaviour.Carry, team.CarryTarget(player));
            }
            if (team.TryNumericalPosition(player, out var station) && ball.IntendedReceiver != player.Interaction &&
                !(carrier == null && ball.CanRecoverLooseBall && team.LoosePursuer == player))
                return new SwimmerDecision(team.ActiveNumericalFormation == NumericalFormation.CompactZone
                    ? SwimmerAIBehaviour.Defend : SwimmerAIBehaviour.Support, station);
            if (carrier != null)
            {
                if (carrier.Team == player.Team) return new SwimmerDecision(SwimmerAIBehaviour.Support, team.LiveSupport(player, carrier, selected));
                return new SwimmerDecision(carrier.IsFieldPlayer && team.Presser == player ? SwimmerAIBehaviour.Press : SwimmerAIBehaviour.Defend, team.Defense(player, carrier));
            }
            if(ball.IsAirborne)
                return new SwimmerDecision(team.LoosePursuer==player || ball.IntendedReceiver==player.Interaction?SwimmerAIBehaviour.PursueLooseBall:SwimmerAIBehaviour.Formation,
                    team.LoosePursuer==player || ball.IntendedReceiver==player.Interaction?team.Clamp(ball.LandingPoint):team.Formation(player));
            if (ball.IntendedReceiver != null)
            {
                var receiver=ball.IntendedReceiver.GetComponent<SwimmerIdentity>();
                if(receiver==player)
                {
                    float eta=Vector3.Distance(player.Motor.Position,ball.PhysicsPosition)/Mathf.Max(1f,player.Motor.MaxSpeed);
                    return new SwimmerDecision(SwimmerAIBehaviour.PursueLooseBall,team.Clamp(ball.PredictPosition(Mathf.Min(.42f,eta))));
                }
                if(receiver.Team==player.Team)return new SwimmerDecision(SwimmerAIBehaviour.Support,team.Support(player,receiver));
                if(ball.CanCollect && team.LoosePursuer==player)return new SwimmerDecision(SwimmerAIBehaviour.PursueLooseBall,team.Clamp(ball.PhysicsPosition));
                return new SwimmerDecision(SwimmerAIBehaviour.Defend,team.Defense(player,receiver));
            }
            if (team.LoosePursuer == player) return new SwimmerDecision(SwimmerAIBehaviour.PursueLooseBall, team.Clamp(ball.PredictPosition(0.35f)));
            return new SwimmerDecision(SwimmerAIBehaviour.Formation, team.Formation(player));
        }
    }
}

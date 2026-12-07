using UnityEngine;
using Unity.Profiling;
using ToduStudios.WaterPolo.WaterVisuals;

namespace ToduStudios.WaterPolo
{
    /// <summary>Observes actual ball/hand travel before score evaluation. No trigger timing or goal-wide collision wall.</summary>
    [DefaultExecutionOrder(-120), DisallowMultipleComponent]
    public sealed class GoalkeeperInterception : MonoBehaviour
    {
        [SerializeField] private BallController ball;
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private PrototypeGoalkeeper[] keepers;
        private Vector3 previousBall;
        private Vector3[] previousHands;
        private DefensiveHand[] previousLeft, previousRight;
        private bool[] touching;
        private int previousMotion;
        private static readonly ProfilerMarker ContactCost = new(ProfilerCategory.Physics, "Water Polo Keeper Contact");

        private void Awake()
        {
            if (ball == null || match == null || keepers == null || keepers.Length == 0)
            { Debug.LogError("GoalkeeperInterception requires ball, match and keeper references.", this); enabled = false; return; }
            previousHands = new Vector3[keepers.Length]; touching = new bool[keepers.Length];
            previousLeft = new DefensiveHand[keepers.Length];
            previousRight = new DefensiveHand[keepers.Length];
            Sample();
        }
        private void OnEnable() { if (match != null) match.Changed += ResetContacts; }
        private void OnDisable() { if (match != null) match.Changed -= ResetContacts; }
        private void ResetContacts()
        {
            if (touching == null) return;
            System.Array.Clear(touching, 0, touching.Length); Sample();
        }
        private void Sample()
        {
            previousBall = ball.PhysicsPosition; previousMotion = ball.MotionRevision;
            for (int i = 0; i < keepers.Length; i++)
            {
                if (keepers[i] == null) continue;
                previousHands[i] = keepers[i].HandPosition;
                previousLeft[i] = keepers[i].ReadContact(true);
                previousRight[i] = keepers[i].ReadContact(false);
            }
        }
        private void FixedUpdate()
        {
            using var measurement = ContactCost.Auto();
            Vector3 current = ball.PhysicsPosition;
            Vector3 from = previousMotion == ball.MotionRevision ? previousBall : ball.MotionOrigin;
            if (match.BallInMotion && ball.Owner == null)
            {
                // Two opposite goal areas do not overlap; resolve at most one confirmed contact per step.
                for (int i = 0; i < keepers.Length; i++)
                {
                    var keeper = keepers[i]; if (keeper == null || !keeper.isActiveAndEnabled) continue;
                    if (keeper.UsesAnimatedHands)
                    {
                        if (TryAnimatedContact(i, keeper, from, current)) break;
                        continue;
                    }
                    Vector3 hand = keeper.HandPosition;
                    float radius = keeper.SaveReach + ball.Radius;
                    if (touching[i])
                    {
                        // A settled loose ball can be collected without rerolling a previously missed fast save.
                        if ((current - hand).sqrMagnitude <= radius * radius && ball.CanCollect && ball.Velocity.sqrMagnitude < 6.25f && keeper.ResolveContact(current, hand, ball.Velocity)) break;
                        if ((current - hand).sqrMagnitude > (radius + 0.1f) * (radius + 0.1f)) touching[i] = false;
                        continue;
                    }
                    if (!GoalkeeperPositioning.SweptContact(from, current, previousHands[i], hand, radius, out float fraction)) continue;
                    Vector3 contact = Vector3.Lerp(from, current, fraction);
                    // A ball already across the whole-ball scoring plane cannot be rescued retroactively.
                    if (keeper.DefendedGoal.transform.InverseTransformPoint(contact).z >= 0f || keeper.DefendedGoal.TryGetCrossing(from, contact, ball.Radius, out _)) continue;
                    touching[i] = true;
                    if (keeper.ResolveContact(contact, Vector3.Lerp(previousHands[i], hand, fraction), ball.Velocity)) break;
                }
            }
            Sample();
        }

        private bool TryAnimatedContact(int index, PrototypeGoalkeeper keeper, Vector3 from, Vector3 current)
        {
            if (!keeper.CanContactWithPalm(out bool shot)) return false;
            bool sameFlight = previousMotion == ball.MotionRevision;
            var left = keeper.ReadContact(true);
            var right = keeper.ReadContact(false);
            bool hitLeft = left.Sweep(sameFlight ? previousLeft[index] : left, from, current, ball.Radius,
                out float leftTime, out Vector3 leftSkin, out _);
            bool hitRight = right.Sweep(sameFlight ? previousRight[index] : right, from, current, ball.Radius,
                out float rightTime, out Vector3 rightSkin, out bool rightPalm);
            if (!hitLeft && !hitRight) return false;
            bool useRight = hitRight && (!hitLeft || rightTime <= leftTime);
            float time = useRight ? rightTime : leftTime;
            Vector3 contact = Vector3.Lerp(from, current, time);
            if (keeper.DefendedGoal.transform.InverseTransformPoint(contact).z >= 0f ||
                keeper.DefendedGoal.TryGetCrossing(from, contact, ball.Radius, out _)) return false;
            return keeper.ResolvePalmContact(contact, useRight ? rightSkin : leftSkin, ball.Velocity, useRight && rightPalm, shot);
        }
    }
}

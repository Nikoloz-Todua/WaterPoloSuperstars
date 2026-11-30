using System;
using System.Linq;
using System.Threading.Tasks;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public static partial class Milestone30BPreview
    {
        const string BenchLab = Lab + "Reserve Athletes and Benches/";

        [MenuItem(BenchLab + "Both Populated Team Benches")]
        static void PopulatedBenches() => LaunchPrematch("ReserveBenchBoth");
        [MenuItem(BenchLab + "Reserve Goalkeeper")]
        static void ReserveKeepers() => LaunchPrematch("ReserveBenchClose");
        [MenuItem(BenchLab + "Natural Seated Animation")]
        static void ReserveSeated() => LaunchPrematch("ReserveBenchClose");
        [MenuItem(BenchLab + "Individual Bench Idle Variations")]
        static void ReserveVaried() => LaunchPrematch("ReserveBenchBoth");
        [MenuItem(BenchLab + "Reserve Standing Up")]
        static void ReserveUp() => LaunchPrematch("ReserveBenchTransition");
        [MenuItem(BenchLab + "Reserve Sitting Down")]
        static void ReserveDown() => LaunchPrematch("ReserveBenchTransition");
        [MenuItem(BenchLab + "Reserve Gameplay Isolation")]
        static void ReserveIsolation() => LaunchPrematch("ReserveBenchIsolation");
        [MenuItem(BenchLab + "Human Team Goal Reaction")]
        static void HumanBenchGoal() => LaunchPrematch("ReserveBenchGoalHuman");
        [MenuItem(BenchLab + "Opponent Team Goal Reaction")]
        static void OpponentBenchGoal() => LaunchPrematch("ReserveBenchGoalOpponent");
        [MenuItem(BenchLab + "Coach Goal Reaction")]
        static void CoachBenchGoal() => LaunchPrematch("ReserveBenchGoalHuman");
        [MenuItem(BenchLab + "Conceding Team Reaction")]
        static void BenchConceding() => LaunchPrematch("ReserveBenchGoalOpponent");
        [MenuItem(BenchLab + "Complete Bench Reaction and Recovery")]
        static void BenchRecovery() => LaunchPrematch("ReserveBenchGoalHuman");

        static async Task StageReserveBench(string fixture, PrototypeMatch match)
        {
            var benches = Object.FindAnyObjectByType<PoolsideReserveBenches>();
            await WaitFor(() => benches != null && benches.Count > 0, 8f);
            if (fixture == "ReserveBenchIsolation") return;
            var view = Object.FindAnyObjectByType<ArenaDeveloperCamera>();
            var human = Object.FindAnyObjectByType<PlayerSelection>().HumanTeam;
            var opponent = human == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue;
            if (fixture.StartsWith("ReserveBenchGoal", StringComparison.Ordinal))
            {
                await WaitFor(() => match.IsPlaying && !match.AwaitingOpeningPossession, 20f);
                var scoring = fixture == "ReserveBenchGoalHuman" ? human : opponent;
                var mouth = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == scoring).AttackingGoal;
                var roster = Object.FindAnyObjectByType<PrototypeRoster>();
                var shooter = roster.FieldPlayers.First(p => p.Team == scoring);
                var keeper = roster.Members.First(p => p.Team != scoring && !p.IsFieldPlayer);
                var ball = Object.FindAnyObjectByType<BallController>();
                var forward = mouth.transform.forward;
                var right = mouth.transform.right;
                var goal = mouth.transform.position;
                shooter.Motor.ResetPose(goal - forward * 2.2f, Quaternion.LookRotation(forward));
                keeper.Motor.ResetPose(goal - forward * 2.1f - right * 3f, Quaternion.LookRotation(-forward));
                Vector3 crossing = goal + right * .50f + Vector3.up * .44f;
                Vector3 start = crossing - forward * 1.8f;
                await Awaitable.WaitForSecondsAsync(.55f);
                LaunchFixtureShot(ball, shooter, forward, start, BallTrajectory.Velocity(start, crossing, .085f), 21f, ShotType.Normal);
                return;
            }
            int first = view.viewpoints.Length;
            foreach (var team in new[] { human, opponent })
            {
                if (!benches.TryFrame(team, fixture != "ReserveBenchBoth", out var eye, out var target, out var fov)) continue;
                var mark = new GameObject("Test Lab " + team + " reserve bench camera").transform;
                mark.SetPositionAndRotation(eye, Quaternion.LookRotation(target - eye));
                view.viewpoints = view.viewpoints.Append(mark).ToArray();
                match.GameplayView.GetComponent<Camera>().fieldOfView = fov;
            }
            view.SetView(first);
            if (fixture == "ReserveBenchTransition") benches.PreviewFirst(human);
        }
    }
}

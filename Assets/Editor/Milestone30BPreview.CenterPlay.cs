using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public static partial class Milestone30BPreview
    {
        public static string Active30K2Fixture { get; private set; }
        [MenuItem(Lab + "Center Play/Establishing Position")]
        private static void ShowCenterPosition() => Launch(Scenario.CenterPosition);
        [MenuItem(Lab + "Center Play/Center versus Rear Defender")]
        private static void ShowCenterRear() => Launch(Scenario.CenterRear);
        [MenuItem(Lab + "Center Play/Left and Right Side Defense")]
        private static void ShowCenterShade() => Launch(Scenario.CenterShade);
        [MenuItem(Lab + "Center Play/Center Defender Fronting")]
        private static void ShowCenterFront() => Launch(Scenario.CenterFront);
        [MenuItem(Lab + "Center Play/Center Regaining Position")]
        private static void ShowCenterRegain() => Launch(Scenario.CenterRegain);
        [MenuItem(Lab + "Center Play/Center Wet Entry Pass")]
        private static void ShowCenterWet() => Launch(Scenario.CenterWet);
        [MenuItem(Lab + "Center Play/Step-Out and Immediate Shot")]
        private static void ShowCenterStep() => Launch(Scenario.CenterStep);
        [MenuItem(Lab + "Center Play/Backhand Center Shot")]
        private static void ShowCenterBackhand() => Launch(Scenario.CenterBackhand);
        [MenuItem(Lab + "Center Play/Turning Center Shot")]
        private static void ShowCenterTurn() => Launch(Scenario.CenterTurn);
        [MenuItem(Lab + "Center Play/Defender Winning Entry Pass")]
        private static void ShowCenterDefWin() => Launch(Scenario.CenterDefWin);
        [MenuItem(Lab + "Center Play/Center Offensive Foul")]
        private static void ShowCenterOffensive() => Launch(Scenario.CenterOffensive);
        [MenuItem(Lab + "Center Play/Defender Exclusion")]
        private static void ShowCenterExclusion() => Launch(Scenario.CenterExclusion);
        [MenuItem(Lab + "Center Play/Center Penalty Situation")]
        private static void ShowCenterPenalty() => Launch(Scenario.CenterPenalty);
        [MenuItem(Lab + "Center Play/Legal Contact Without Foul")]
        private static void ShowCenterLegal() => Launch(Scenario.CenterLegal);
        [MenuItem(Lab + "Professional Exclusions/Physical Defensive Exclusion and Re-entry")]
        private static void ShowProfessionalExclusion() => Launch(Scenario.CenterExclusion);
        [MenuItem(Lab + "Professional Exclusions/Legal Center Contact")]
        private static void ShowProfessionalLegal() => Launch(Scenario.CenterLegal);
        [MenuItem(Lab + "Professional Exclusions/Ordinary Foul")]
        private static void ShowProfessionalOrdinary() => Launch(Scenario.OrdinaryFoul);
        [MenuItem(Lab + "Professional Exclusions/Center Penalty Situation")]
        private static void ShowProfessionalPenalty() => Launch(Scenario.CenterPenalty);
        [MenuItem(Lab + "Numerical Advantage/4–2 Attack and Compact Defense")]
        private static void ShowFourTwo() => Launch(Scenario.NumericalFourTwo);
        [MenuItem(Lab + "Numerical Advantage/3–3 Attack and Cross-Pass Shift")]
        private static void ShowThreeThree() => Launch(Scenario.NumericalThreeThree);
        [MenuItem(Lab + "Center Play/Center Disengagement and Recovery")]
        private static void ShowCenterDisengage() => Launch(Scenario.CenterDisengage);
        [MenuItem(Lab + "Advanced Team Tactics/Perimeter Center Support")]
        private static void ShowCenterPerimeter() => Launch(Scenario.CenterPerimeter);
        [MenuItem(Lab + "Advanced Team Tactics/Blocked Entry and Ball Circulation")]
        private static void ShowCenterCirculate() => Launch(Scenario.CenterCirculate);
        [MenuItem(Lab + "Advanced Team Tactics/Intelligent Wet Entry Targeting")]
        private static void ShowCenterTarget() => Launch(Scenario.CenterTarget);
        [MenuItem(Lab + "Advanced Team Tactics/Center Kick-Out Pass")]
        private static void ShowCenterOutlet() => Launch(Scenario.CenterOutlet);
        [MenuItem(Lab + "Advanced Team Tactics/Wing Drive and Center Rotation")]
        private static void ShowCenterDrive() => Launch(Scenario.CenterDrive);
        [MenuItem(Lab + "Advanced Team Tactics/Double-Center Attack")]
        private static void ShowCenterDouble() => Launch(Scenario.CenterDouble);
        [MenuItem(Lab + "Advanced Team Tactics/Defensive Assignment Switching")]
        private static void ShowCenterSwitch() => Launch(Scenario.CenterSwitch);
        [MenuItem(Lab + "Advanced Team Tactics/Press and Zone Help Defense")]
        private static void ShowCenterHelp() => Launch(Scenario.CenterHelp);
        [MenuItem(Lab + "Advanced Team Tactics/Failed Drive and Formation Recovery")]
        private static void ShowCenterRecovery() => Launch(Scenario.CenterRecovery);

        private static async Task StageCenterLab(Scenario scenario, PrototypeMatch match, PrototypeRoster roster,
            BallController ball, PlayerSelection selection, ArenaDeveloperCamera camera)
        {
            bool numerical = scenario is Scenario.NumericalFourTwo or Scenario.NumericalThreeThree;
            bool defenseControlled = numerical || scenario is Scenario.CenterDefWin or Scenario.CenterExclusion or Scenario.CenterPenalty;
            var attack = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => (t.Team == selection.HumanTeam) != defenseControlled);
            var defense = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team != attack.Team);
            var center = roster.FieldPlayers.Single(p => p.Team == attack.Team && p.FieldPosition == FieldPositionRole.CentreForward);
            var marker = roster.FieldPlayers.Single(p => p.Team == defense.Team && p.FieldPosition == FieldPositionRole.CentreBack);
            var carrier = roster.FieldPlayers.First(p => p.Team == attack.Team && p.FieldPosition == FieldPositionRole.LeftFlat);
            var outlet = roster.FieldPlayers.First(p => p.Team == attack.Team && p.FieldPosition == FieldPositionRole.RightWing);
            var forward = attack.AttackDirection;
            var frame = attack.AttackingGoal.transform;
            var right = Vector3.Cross(Vector3.up, forward);
            var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.DefendedGoal == attack.AttackingGoal);
            bool tactical = scenario >= Scenario.CenterPerimeter;
            bool possessionAtCenter = scenario is Scenario.CenterBackhand or Scenario.CenterTurn or Scenario.CenterPenalty or Scenario.CenterOutlet;
            bool wide = scenario is Scenario.CenterFront or Scenario.CenterRegain or Scenario.CenterShade or Scenario.CenterCirculate ||
                scenario >= Scenario.CenterDrive && scenario != Scenario.NumericalFourTwo;
            bool selectedCenter = scenario is Scenario.CenterOffensive or Scenario.CenterDisengage;
            Vector3 Local(float x,float z)
            {
                Vector3 point = frame.TransformPoint(x,0f,z);
                point.y = attack.Pool.Waterline;
                return point;
            }
            void Place(SwimmerIdentity p, Vector3 at, Vector3 to)
            {
                Vector3 direction = PrototypeTeamTactics.Planar(to-at);
                p.Motor.ResetPose(at, Quaternion.LookRotation(direction.sqrMagnitude > .01f ? direction : forward));
            }
            foreach (var athlete in roster.Members)
            {
                if (athlete.TryGetComponent<PrototypeSwimmerAI>(out var ai))
                    ai.enabled = tactical || athlete == marker || athlete == center && scenario != Scenario.CenterPenalty;
                if (athlete.TryGetComponent<PrototypeGoalkeeper>(out var controller)) controller.enabled = numerical;
                Vector3 point = Local((athlete.Team == attack.Team ? -1f : 1f) * (6.1f + athlete.CapNumber % 2 * 1.65f),
                    -6.6f - (athlete.CapNumber - 2) * 1.84f);
                Place(athlete, point, point + forward);
            }
            var station = Local(0f, scenario == Scenario.CenterPosition ? -4.4f : scenario == Scenario.CenterRear ? -3.31f : -2.83f);
            var passer = Local(wide ? -4.35f : -.85f, wide ? -6.9f : -7.75f);
            var markerPoint = Local(.11f,scenario == Scenario.CenterPosition ? -3.35f : -2.05f);
            if (scenario == Scenario.CenterRear) markerPoint = Local(.11f,-2.54f);
            if (scenario is Scenario.CenterFront or Scenario.CenterRegain)
                markerPoint = Local(-.49f,-2.17f);
            if (scenario == Scenario.CenterOffensive) markerPoint = Local(.23f,-2.18f);
            if (scenario == Scenario.CenterExclusion || numerical) markerPoint = Local(-.32f,-2.23f);
            if (scenario == Scenario.CenterPenalty) markerPoint = Local(-.25f,-3.47f);
            if (scenario == Scenario.CenterDefWin) markerPoint = Local(1.53f,-3.70f);
            if (scenario is Scenario.CenterWet or Scenario.CenterStep or Scenario.CenterTarget) markerPoint = Local(-.61f,-2.28f);
            Place(center, station, scenario == Scenario.CenterOffensive ? markerPoint :
                possessionAtCenter && scenario != Scenario.CenterBackhand ?
                station + (scenario == Scenario.CenterTurn ? right : forward) : passer);
            Place(carrier, passer, station);
            Place(marker, markerPoint, station);
            Place(outlet, Local(3.84f,-7.35f), station);
            if (numerical)
            {
                var defensePositions = new [] { new Vector2(-1.8f, -1.7f), new Vector2(1.8f, -1.7f),
                    new Vector2(-3.8f, -4.5f), new Vector2(0f, -4.1f), new Vector2(3.8f, -4.5f) };
                int index = 0;
                foreach (var p in roster.FieldPlayers)
                {
                    if (p.Team == defense.Team && p != marker)
                    {
                        var at = defensePositions[index++];
                        Place(p, Local(at.x, at.y), passer);
                    }
                    if (p.Team != attack.Team || p == carrier || p == center || p == outlet) continue;
                    float sign = p.FieldPosition is FieldPositionRole.RightWing or FieldPositionRole.RightFlat ? 1f : -1f;
                    bool deep = p.FieldPosition == FieldPositionRole.CentreBack;
                    Place(p, Local(sign * (deep ? 3.0f : 5.1f), deep ? -6.9f : -3.3f), passer);
                }
            }
            if (scenario == Scenario.CenterDefWin)
            {
                var help = roster.FieldPlayers.First(p => p.Team == defense.Team && p.FieldPosition == FieldPositionRole.LeftWing);
                Place(help, Local(-.96f,-3.69f), passer);
            }
            Place(keeper.Identity, Local(-.70f,-1.36f), station);
            Place(roster.Members.Single(p => p.Team == attack.Team && !p.IsFieldPlayer), Local(0f,-20.4f), passer);
            var settings = new SerializedObject(defense);
            settings.FindProperty("automaticDefense").boolValue = false;
            settings.ApplyModifiedPropertiesWithoutUndo();
            defense.SetDefense(scenario is Scenario.CenterFront or Scenario.CenterRegain or Scenario.CenterSwitch or Scenario.CenterDouble or Scenario.CenterCirculate
                ? DefenseStrategy.Press : DefenseStrategy.Zone);

            var owner = possessionAtCenter ? center : carrier;
            StageOwner(ball, owner);
            if (defenseControlled) selection.Select(marker);
            if (selectedCenter)
                typeof(PlayerSelection).GetMethod("SelectManually", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(selection,new object[] { center });
            if (tactical)
            {
                camera.SetView(-1);
                match.GameplayView.SnapToTarget();
            }
            else
            {
                Vector3 focus = Local(0f,-3.05f) + Vector3.up * .33f;
                var view = camera.viewpoints[2];
                view.position = focus + right * 3.38f - forward * .96f + Vector3.up * 1.25f;
                view.LookAt(focus);
                camera.GetComponent<Camera>().fieldOfView = 45f;
                camera.SetView(2);
            }
            Active30K2Fixture = scenario.ToString();

            while (EditorApplication.isPlaying && match != null)
            {
                if (Keyboard.current?.tKey.wasPressedThisFrame == true && match.IsPlaying)
                {
                    var ownerIdentity = ball.Owner != null ? ball.Owner.GetComponent<SwimmerIdentity>() : null;
                    if (numerical && ownerIdentity != null && ownerIdentity.Team == attack.Team)
                    {
                        var current = ownerIdentity;
                        var target = current == outlet ? carrier : outlet;
                        await TurnAndCrossPass(match, ball, current, target);
                    }
                    else if (scenario is Scenario.CenterWet or Scenario.CenterStep or Scenario.CenterTarget or Scenario.CenterDefWin)
                        carrier.GetComponent<SwimmerPassing>().TryPass(PassDelivery.Wet,
                            defenseControlled ? BallActionSource.Verification : BallActionSource.HumanInput);
                    else if (scenario == Scenario.CenterTurn || scenario == Scenario.CenterPenalty)
                    {
                        typeof(SwimmerMotor).GetMethod("SetControlAim",BindingFlags.Instance | BindingFlags.NonPublic)
                            ?.Invoke(center.Motor,new object[] { forward });
                        center.Interaction.TryShoot(12f, ShotType.Normal,
                            defenseControlled ? BallActionSource.Verification : BallActionSource.HumanInput);
                    }
                    else if (scenario == Scenario.CenterHelp)
                        defense.SetDefense(defense.DefenseMode == DefenseStrategy.Press ? DefenseStrategy.Zone : DefenseStrategy.Press);
                }
                await Awaitable.NextFrameAsync();
            }
        }

        private static async Task TurnAndCrossPass(PrototypeMatch match, BallController ball, SwimmerIdentity carrier,
            SwimmerIdentity target)
        {
            var ai = carrier.GetComponent<PrototypeSwimmerAI>();
            var passing = carrier.GetComponent<SwimmerPassing>();
            bool wasDriving = ai != null && ai.enabled;
            if (wasDriving) ai.enabled = false;
            try
            {
                float until = match.PresentationTime + 1.45f;
                while (match.IsPlaying && ball.Owner == carrier.Interaction && match.PresentationTime < until)
                {
                    Vector3 direction = passing.AimPoint(target) - carrier.Motor.Position;
                    carrier.Motor.SetFacingDirection(direction);
                    if (passing.TryPassTo(target, BallActionSource.Verification)) return;
                    await Awaitable.NextFrameAsync();
                }
            }
            finally
            {
                if (wasDriving && ai != null) ai.enabled = true;
            }
        }
    }
}


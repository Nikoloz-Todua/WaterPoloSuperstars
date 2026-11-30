using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

public static class Milestone30K2Verification
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    private static BallController ball;
    private static PrototypeTeamTactics attack, defense;
    private static SwimmerIdentity center, marker;
    private static PlayerSelection selection;
    private static string fixture;

    public static async Task<string> Run(string check)
    {
        await Wait(() => Milestone30BPreview.Active30K2Fixture != null,10f,"The Test Lab did not initialize.");
        Check(!HubMatchBridge.Active,"Verification requires an isolated Test Lab session.");
        fixture = Milestone30BPreview.Active30K2Fixture;
        ball = Object.FindAnyObjectByType<BallController>();
        selection = Object.FindAnyObjectByType<PlayerSelection>();
        var roster = Object.FindAnyObjectByType<PrototypeRoster>();
        var ownerTeam = ball.Owner.GetComponent<SwimmerIdentity>().Team;
        attack = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == ownerTeam);
        defense = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team != attack.Team);
        center = roster.FieldPlayers.Single(p => p.Team == attack.Team && p.FieldPosition == FieldPositionRole.CentreForward);
        marker = roster.FieldPlayers.Single(p => p.Team != attack.Team && p.FieldPosition == FieldPositionRole.CentreBack);
        return check switch
        {
            "Rear" => await Contest(false),
            "Front" => await Contest(true),
            "Wet" => await Entry(false),
            "Step" => await Entry(true),
            "Defender" => await DefenderEntry(),
            "Back" => await Finish("CenterBackhand",Key.Space),
            "Turn" => await Finish("CenterTurn",Key.T),
            "Double" => await Double(),
            "Offensive" => await Foul(RefereeDecision.Ordinary),
            "Exclusion" => await Foul(RefereeDecision.Exclusion),
            "Penalty" => await Penalty(),
            _ => throw new ArgumentException(check)
        };
    }

    private static async Task<string> Contest(bool front)
    {
        int original = ball.Match.Rules.DecisionCount;
        Vector3 prior = marker.Motor.Position, initial = prior;
        float min = 10f, step = 0f, progress = 0f, timeOfBest = 0f;
        string state = "";
        float end = Time.unscaledTime + (front ? 3.9f : 2.0f);
        await Capture(front ? "Front-Start" : "Rear-Start");
        while (Time.unscaledTime < end)
        {
            Vector3 current = marker.Motor.Position;
            min = Mathf.Min(min,Vector3.Distance(center.Motor.Position,current));
            step = Mathf.Max(step,Vector3.Distance(current,prior));
            prior = current;
            string active = ReadPair("firstPair","Position")?.ToString();
            if (active == "Front" && state != "Front")
            {
                state = active;
                timeOfBest = end - Time.unscaledTime;
                await Capture("Front-Achieved");
            }
            if (active != "Front" && state != "Front") state = active;
            progress = Mathf.Max(progress,Vector3.Distance(current,initial));
            await Frame();
        }
        await Capture(front ? "Front-End" : "Rear-Brace");
        Check(min > .56f && min < 1.18f && step < .29f && ball.Match.Rules.DecisionCount == original,
            $"Contact check returned separation {min:F2}, frame travel {step:F2}, state {state}.");
        if (front) Check(state == "Front" && progress > .80f,$"Marker moved {progress:F2} m. Furthest state {state}.");
        return $"{state}. Closest separation {min:F2} m, largest rendered root step {step:F2} m, defender travelled {progress:F2} m. Front time remaining {timeOfBest:F2}s. No whistle.";
    }

    private static async Task<string> Entry(bool finish)
    {
        var owner = ball.Owner;
        await For(.23f);
        Check(owner.GetComponent<SwimmerPassing>().TryPass(PassDelivery.Wet),"Human entry command was refused.");
        await Wait(() => ball.Owner == null,.9f,"Ball did not release.");
        int sequence = ball.ShotSequence;
        Check(ball.CenterEntryTarget.HasValue,$"Wet pass stayed generic. Intended {ball.IntendedReceiver?.name}.");
        Vector3 landing = ball.CenterEntryTarget.Value;
        Vector3 start = center.Motor.Position;
        var movement = center.GetComponent<SwimmerInput>();
        bool prior = movement.enabled;
        movement.enabled = false;
        try
        {
            float end = Time.unscaledTime + 1.50f;
            bool sawFlight = false;
            while (Time.unscaledTime < end && ball.Owner == null)
            {
                if (selection.ActivePlayer == center)
                {
                    Vector3 delta = (ball.IsAirborne ? landing : ball.PhysicsPosition) - center.Motor.Position;
                    delta.y = 0f;
                    Vector3 move = Vector3.ClampMagnitude(delta * 2.3f,.93f);
                    center.Motor.SetFacingDirection(delta);
                    center.Motor.SetMoveInput(new Vector2(move.x,move.z),true,true);
                }
                if (!sawFlight && ball.IsAirborne && Vector3.Distance(center.Motor.Position,ball.PhysicsPosition) < 2.45f)
                {
                    sawFlight = true;
                    await Capture("Wet-Flight");
                }
                await Frame();
            }
            Check(ball.Owner == center.Interaction,$"Entry winner {ball.Owner?.name}, center gap {Vector3.Distance(center.Motor.Position,ball.PhysicsPosition):F2} m.");
            await Capture("Wet-Acquired");
            Check(ball.ShotSequence == sequence && ball.LastReleaser == owner,"Human receiver released automatically.");
            if (finish)
            {
                Vector3 goalAim = PrototypeTeamTactics.Planar(attack.AttackingGoal.transform.position - center.Motor.Position);
                center.Motor.SetFacingDirection(goalAim);
                typeof(SwimmerMotor).GetMethod("SetControlAim",Hidden).Invoke(center.Motor,new object[] { goalAim });
                center.Motor.SetMoveInput(Vector2.zero,true,true);
                await Wait(() => Vector3.Dot(center.Motor.Facing,goalAim.normalized) > .91f,.78f,"Center did not orient for the compact step-out.");
                Check(center.Interaction.TryShoot(11f),"Intentional center shot request failed.");
                await Wait(() => ball.ShotSequence == sequence + 1,.95f,"The compact finish did not release.");
                Check(ball.LastCenterFinish == "CenterStepOut" && ball.LastReleaseSource == BallActionSource.HumanInput,
                    $"Observed finish {ball.LastCenterFinish}.");
                await Capture("Step-Out-Release");
            }
            return $"Wet center placement {Vector3.Distance(landing,start):F2} m from the starting center. Physical acquisition by {center.name}, intentional finish {ball.LastCenterFinish ?? "none"}.";
        }
        finally { movement.enabled = prior; }
    }

    private static async Task<string> DefenderEntry()
    {
        var passer = ball.Owner;
        await For(.21f);
        Check(passer.GetComponent<SwimmerPassing>().TryPass(PassDelivery.Wet,BallActionSource.Verification),
            "Opposing intentional wet entry was refused.");
        object preparation = typeof(BallController).GetField("preparation",Hidden).GetValue(ball);
        Vector3? planned = (Vector3?)preparation.GetType().GetField("CenterEntry").GetValue(preparation);
        var movement = marker.GetComponent<SwimmerInput>();
        movement.enabled = false;
        try
        {
            float until = Time.unscaledTime + 2.25f;
            bool sawRelease = false;
            float closestSurface = float.PositiveInfinity;
            while (Time.unscaledTime < until && (ball.Owner == passer || ball.Owner == null))
            {
                Vector3 target = ball.Owner == null && !ball.IsAirborne
                    ? ball.PredictPosition(.10f) : ball.CenterEntryTarget ?? planned ?? ball.LandingPoint;
                if (ball.Owner == null && !ball.IsAirborne)
                    closestSurface = Mathf.Min(closestSurface,
                        PrototypeTeamTactics.Planar(ball.PhysicsPosition - marker.Motor.Position).magnitude);
                Vector3 gap = Vector3.ClampMagnitude(PrototypeTeamTactics.Planar(target - marker.Motor.Position) * 2.2f,1f);
                marker.Motor.SetFacingDirection(gap);
                marker.Motor.SetMoveInput(new Vector2(gap.x,gap.z),true);
                if (!sawRelease && ball.Owner == null && Vector3.Distance(ball.PhysicsPosition,marker.Motor.Position) < 2.8f)
                {
                    sawRelease = true;
                    await Capture("Defender-Entry");
                }
                await Frame();
            }
            if (ball.Owner == marker.Interaction) await Capture("Defender-Won");
            var winner = ball.Owner != null ? ball.Owner.GetComponent<SwimmerIdentity>() : null;
            Check(ball.Owner == marker.Interaction, $"Marker did not win this setup. Winner {winner?.Team} #{winner?.CapNumber}. Center placement {planned.HasValue}. Closest surface gap {closestSurface:F2} m.");
            Check(selection.ActivePlayer == marker,"Defensive collection did not preserve human control.");
            return "Selected defender physically won the wet entry and retained control without a release.";
        }
        finally { movement.enabled = true; }
    }

    private static async Task<string> Finish(string type, Key key)
    {
        int sequence = ball.ShotSequence;
        await For(.23f);
        Check(ball.Owner == center.Interaction && ball.ShotSequence == sequence,"The center did not wait for its command.");
        await Capture(type + "-Load");
        await Tap(key);
        await Wait(() => ball.ShotSequence == sequence + 1,.95f,"Explicit center shot did not release.");
        await Capture(type + "-Release");
        Check(ball.LastCenterFinish == type && ball.LastReleaseSource == BallActionSource.HumanInput,
            $"Observed {ball.LastCenterFinish} from {ball.LastReleaseSource}.");
        bool endedRear = Vector3.Dot(center.Motor.Facing,attack.AttackDirection) < -.5f;
        if (type == "CenterBackhand") Check(endedRear,"Backhand turned the entire body toward goal before releasing.");
        return $"{type} released once under human authority. Back remained toward goal: {endedRear}.";
    }

    private static async Task<string> Double()
    {
        await Wait(() => attack.CenterDriver != null,1.55f,"The open-side driver was not nominated.");
        await Capture("Double-Drive");
        var driver = attack.CenterDriver;
        await Wait(() => attack.SecondaryCenter == driver,5.55f,"Driver did not reach the second slot.");
        await Capture("Double-Established");
        await Wait(() => ReadPair("secondPair","Defender") != null,1f,"The secondary center had no shared mark.");
        var first = ReadPair("firstPair","Defender");
        var second = ReadPair("secondPair","Defender");
        Check(first != null && second != null && !ReferenceEquals(first,second),"Both slots were not independently assigned.");
        float gap = Vector3.Distance(attack.PrimaryCenter.Motor.Position,driver.Motor.Position);
        Check(gap > 1.75f,"The center regions overlapped.");
        await Capture("Double-Paired");
        var carrier = ball.Owner;
        Check(carrier != null && carrier.TryShoot(10f),"Explicit shot did not start the formation exit.");
        await Wait(() => attack.CenterDriver == null && attack.SecondaryCenter == null,1.35f,"The drive did not clear after the shot.");
        await Capture("Double-Recovery");
        return $"Driver {driver.name} reached the opposite post. Two defender assignments were distinct. Attackers {gap:F2} m apart. The shot cleared both temporary roles.";
    }
    private static async Task<string> Foul(RefereeDecision result)
    {
        RefereeEvent? recorded = null;
        void CaptureCall(RefereeEvent e) { if (e.Decision == result) recorded = e; }
        ball.Match.Rules.Decided += CaptureCall;
        try
        {
            await For(.16f);
            await Capture(fixture+"-Before");
            await Tap(Key.G);
            var actor = result == RefereeDecision.Exclusion ? marker : center;
            var pose = actor.GetComponentInChildren<RiggedSwimmerVisual>();
            var combat = actor.GetComponent<SwimmerCombatActions>();
            var method = typeof(SwimmerCombatActions).GetMethod("ReachPose",Hidden);
            float deadline = Time.unscaledTime + .55f, closest = 5f;
            while (Time.unscaledTime < deadline && !recorded.HasValue)
            {
                object[] args = { Vector3.zero };
                if ((float)method.Invoke(combat,args) > .4f)
                    closest = Mathf.Min(closest,Vector3.Distance(pose.EvaluatedPalm,(Vector3)args[0]));
                await Frame();
            }
            Check(recorded.HasValue,$"No observed {result}. Palm gap {closest:F3} m. Pair {ReadPair("firstPair","Position")}, distance {Vector3.Distance(center.Motor.Position,marker.Motor.Position):F2} m.");
            await Capture(fixture+"-Decision");
            Check(recorded.Value.Player == selection.ActivePlayer || recorded.Value.Player == marker || recorded.Value.Player == center,
                "Wrong referee attribution.");
            return $"Observed {result}, contact {recorded.Value.Contact}, awarded {recorded.Value.AwardedTeam}.";
        }
        finally { ball.Match.Rules.Decided -= CaptureCall; }
    }
    private static async Task<string> Penalty()
    {
        bool penalty = false;
        void OnCall(RefereeEvent e) { if (e.Decision == RefereeDecision.Penalty) penalty = true; }
        ball.Match.Rules.Decided += OnCall;
        try
        {
            var combat = marker.GetComponent<SwimmerCombatActions>();
            var visual = marker.GetComponentInChildren<RiggedSwimmerVisual>();
            var reach = typeof(SwimmerCombatActions).GetMethod("ReachPose", Hidden);
            var shooting = typeof(BallController).GetMethod("CenterShootingAction", Hidden);
            var pending = typeof(MatchRules).GetField("advantageShooter",Hidden);
            float closest = float.PositiveInfinity;
            bool delayed = false;
            bool overlapping = false;
            await For(.12f);
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.H, Key.T));
            await Frame();
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            float end = Time.unscaledTime + 2.6f;
            while (Time.unscaledTime < end && !penalty && !ball.Match.GoalPresentationActive)
            {
                object[] args = { Vector3.zero };
                if ((float)reach.Invoke(combat, args) > .6f)
                {
                    closest = Mathf.Min(closest, Vector3.Distance(visual.EvaluatedPalm, (Vector3)args[0]));
                    overlapping |= (bool)shooting.Invoke(ball, new object[] { center.Interaction });
                }
                delayed |= pending.GetValue(ball.Match.Rules) is SwimmerIdentity;
                await Frame();
            }
            Check(penalty || ball.Match.GoalPresentationActive,"Neither penalty nor successful goal was observed.");
            await Capture("Center-Penalty");
            Check(penalty || delayed,$"The shot scored without a pending penalty. Closest palm gap {closest:F3} m. " +
                $"Reach overlapped shooting: {overlapping}.");
            return penalty ? "Qualifying contact resulted in a penalty." : "A delayed penalty was observed and canceled after the attacking shot scored.";
        }
        finally { ball.Match.Rules.Decided -= OnCall; }
    }

    private static object ReadPair(string pair,string field)
    {
        object value = typeof(PrototypeTeamTactics).GetField(pair,Hidden).GetValue(defense);
        return value.GetType().GetField(field,Hidden).GetValue(value);
    }
    private static async Task Tap(Key key)
    {
        InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState(key));
        await Frame();
        InputSystem.QueueStateEvent(Keyboard.current,new KeyboardState());
        await Frame();
    }
    private static async Task For(float seconds)
    {
        float end = Time.unscaledTime + seconds;
        while (Time.unscaledTime < end) await Frame();
    }
    private static async Task Frame() { await Awaitable.NextFrameAsync(); await Awaitable.EndOfFrameAsync(); }
    private static async Task Wait(Func<bool> predicate,float seconds,string error)
    {
        float limit = Time.realtimeSinceStartup + seconds;
        while (!predicate())
        {
            Check(Application.isPlaying && Time.realtimeSinceStartup < limit,error);
            await Frame();
        }
    }
    private static async Task Capture(string name)
    {
        await Awaitable.EndOfFrameAsync();
        Directory.CreateDirectory("Logs/Milestone30K2");
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes("Logs/Milestone30K2/" + name + ".jpg",image.EncodeToJPG(89)); }
        finally { Object.Destroy(image); }
    }
    private static void Check(bool value,string message) { if (!value) throw new InvalidOperationException(message); }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Unity.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ProfessionalRestartVerification
{
    const string Evidence = "docs/Evidence/Milestone33A5E/";
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();

    public static Task<string> Ordinary() => InQuickMatch("Ordinary", async (match, ball, keyboard) =>
    {
        var team = Find<PlayerSelection>().HumanTeam;
        var roster = Find<PrototypeRoster>();
        var taker = roster.FieldPlayers.First(p => p.Team == team && p.FieldPosition == FieldPositionRole.LeftWing);
        var defender = roster.FieldPlayers.First(p => p.Team != team);
        var goal = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == team).AttackingGoal.transform;
        Vector3 facing = goal.forward;
        StageAthletes(roster, facing);
        var center = roster.FieldPlayers.First(p => p.Team == team && p.FieldPosition == FieldPositionRole.CentreForward);
        var marker = roster.FieldPlayers.First(p => p.Team != team && p.FieldPosition == FieldPositionRole.CentreBack);
        Place(center, goal.position - facing * 4.6f + goal.right * .65f, -facing);
        Place(marker, goal.position - facing * 3.2f + goal.right * 1.35f, -facing);
        Claim(ball, match, taker, Vector3.zero, facing);
        Place(defender, taker.Motor.Position - facing * .7f, -facing);
        var other = roster.FieldPlayers.First(p => p.Team == team && p != taker);
        var far = roster.FieldPlayers.Last(p => p.Team == team && p != taker);
        Vector3 awardedAt = ball.PhysicsPosition;
        Require(match.Rules.ReportContact(defender, taker, IllegalContact.Push), "Legal close contact reaches ordinary foul authority");
        Require(match.Rules.Taker == taker, "Ordinary award selects nearby carrier");
        Require(!match.Rules.TryChangeRestartTaker(far), "Distant candidate rejected");
        await Until(() => match.Phase == MatchPhase.FreeThrowReady, "Ordinary ready");
        Require(!match.Rules.CanRelease(taker.Interaction, BallReleaseKind.Shot), "Direct shot rejected outside six metres");
        Require(Horizontal(match.Rules.RestartMark - awardedAt).magnitude < .05f, "Restart uses the ball point");
        var start = roster.Members.Select(p => p.Motor.Position).ToArray();
        float clock = match.Clock.Remaining, possession = match.ShotClock.Remaining, sampleStart = Time.time;
        var film = Film("self-toss", 40);
        await Wait(.35f);
        await Snapshot("Midfield-Free-Throw");
        await Wait(1.35f);
        float stoppedSeconds = Time.time - sampleStart;
        float distance = Horizontal(defender.Motor.Position - taker.Motor.Position).magnitude;
        Require(distance >= .99f, $"Defender retreated one metre ({distance:F2})");
        Require(match.Clock.Remaining == clock && match.ShotClock.Remaining == possession, "Both clocks remain stopped");
        var moves = roster.Members.Select((p, i) =>
            $"{p.Team} #{p.CapNumber} {p.FieldPosition} {start[i]:F2} to {p.Motor.Position:F2}, {Horizontal(p.Motor.Position - start[i]).magnitude:F2}m").ToArray();
        Require(Horizontal(other.Motor.Position - start[Array.IndexOf(roster.Members.ToArray(), other)]).sqrMagnitude > .03f,
            "Off-ball attacker changed world position");
        await Snapshot("Defender-Clearance");
        await Press(keyboard, Key.T);
        await Until(() => match.IsPlaying && ball.ReleaseKind == BallReleaseKind.SelfToss, "Physical self-toss enters live play");
        Require(ball.IsAirborne, "One released airborne ball");
        await Snapshot("Self-Toss");
        await Wait(.22f);
        Require(match.Clock.Remaining < clock && match.ShotClock.Remaining < possession, "Both clocks resume on release");
        await film;
        return $"Advancing stopped phase measured for {stoppedSeconds:F2}s. Period clock {clock:F2}, possession {possession:F2}. Clear distance {distance:F2}m.\n" +
            string.Join("\n", moves);
    });

    public static Task<string> QuickPass() => InQuickMatch("Quick-Pass", async (match, ball, keyboard) =>
    {
        var roster = Find<PrototypeRoster>();
        var team = Find<PlayerSelection>().HumanTeam;
        var goal = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == team).AttackingGoal.transform;
        var taker = roster.FieldPlayers.First(p => p.Team == team);
        var receiver = roster.FieldPlayers.First(p => p.Team == team && p != taker);
        var defender = roster.FieldPlayers.First(p => p.Team != team);
        StageAthletes(roster, goal.forward);
        Vector3 point = goal.position - goal.forward * 4.5f + goal.right * 5.4f;
        Claim(ball, match, taker, point, goal.forward);
        Place(receiver, point + goal.forward * 3.5f - goal.right * 1.2f, -goal.forward);
        Place(defender, taker.Motor.Position + goal.right * .72f, -goal.right);
        var film = Film("quick-pass", 24);
        Require(match.Rules.ReportContact(defender, taker, IllegalContact.Push), "Near-goal ordinary foul");
        await Until(() => match.Phase == MatchPhase.FreeThrowReady, "Free throw becomes ready without a camera wait");
        Require(!match.Rules.CanRelease(taker.Interaction, BallReleaseKind.Shot), "Direct shot rejected inside six metres");
        await Wait(.38f);
        await Snapshot("Near-Goal-Free-Throw");
        await Press(keyboard, Key.Tab);
        var intended = match.Rules.RestartPassTarget;
        await Snapshot("Moving-Pass-Target");
        await Press(keyboard, Key.B);
        await Until(() => match.IsPlaying && ball.ReleaseKind == BallReleaseKind.Pass, "B releases a physical pass");
        Require(ball.LastReleaser == taker.Interaction && ball.Owner == null, "One authoritative physical release");
        await film;
        await Snapshot("Return-to-Broadcast");
        return $"Near-goal free throw resumed by B. Aim target #{intended?.CapNumber}, real flight release by #{taker.CapNumber}.";
    });

    public static Task<string> SoloScoring() => InQuickMatch("Solo-Scoring", async (match, ball, keyboard) =>
    {
        var roster = Find<PrototypeRoster>();
        var team = Find<PlayerSelection>().HumanTeam;
        var goal = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == team).AttackingGoal.transform;
        var taker = roster.FieldPlayers.First(p => p.Team == team && p.FieldPosition == FieldPositionRole.LeftWing);
        var defender = roster.FieldPlayers.First(p => p.Team != team);
        int lane = 0;
        foreach (var player in roster.FieldPlayers.Where(p => p != taker && p != defender && p.EligibleForPlay))
        {
            Vector3 position = goal.position - goal.forward * (14f + (lane / 2) * .8f) +
                goal.right * (lane++ % 2 == 0 ? 7.8f : -7.8f);
            Place(player, position, goal.forward);
        }
        Claim(ball, match, taker, goal.position - goal.forward * 7.8f + goal.right * 1.5f, goal.forward);
        Place(defender, taker.Motor.Position - goal.forward * 1.28f, goal.forward);
        Require(match.Rules.ReportContact(defender, taker, IllegalContact.Push), "Behind-six free throw");
        await Until(() => match.Phase == MatchPhase.FreeThrowReady, "Behind-six free throw ready");
        Place(defender, goal.position - goal.forward * 13.5f + goal.right * 7.4f, goal.forward);
        Require(!match.Rules.CanRelease(taker.Interaction, BallReleaseKind.Shot), "Direct-shot attempt denied");
        await Press(keyboard, Key.T);
        await Until(() => match.IsPlaying && ball.ReleaseKind == BallReleaseKind.SelfToss, "Self-toss is in play");
        var swim = taker.GetComponent<SwimmerInput>();
        swim.enabled = false;
        try
        {
            await Until(() =>
            {
                Vector3 toBall = Horizontal(ball.PhysicsPosition - taker.Motor.Position);
                Vector3 step = Vector3.ClampMagnitude(toBall * 2.5f, 1f);
                taker.Motor.SetMoveInput(new Vector2(step.x, step.z));
                return ball.Owner != null || ball.CanCollect && taker.Interaction.TryCollect();
            }, "Taker swims into the physical self-toss recovery");
        }
        finally
        {
            taker.Motor.SetMoveInput(Vector2.zero);
            swim.enabled = true;
        }
        var recovery = ball.Owner.GetComponent<SwimmerIdentity>();
        Require(ball.Owner == taker.Interaction && match.Rules.CanRelease(taker.Interaction, BallReleaseKind.Shot),
            $"Same taker reclaimed the physical ball and can now shoot. Actual recovery #{recovery.CapNumber} {recovery.Team}.");
        Require(taker.Interaction.TryShoot(13.5f, ShotType.Normal), "Legal behind-six shot queued");
        await Until(() => ball.LastReleaser == taker.Interaction && ball.ReleaseKind == BallReleaseKind.Shot,
            "Legal physical follow-up shot released");
        return "Space-equivalent shot request rejected while dead. After T, the original taker recovered the same ball and released a legal shot.";
    });

    public static Task<string> Corners() => InQuickMatch("Corners", async (match, ball, keyboard) =>
    {
        var roster = Find<PrototypeRoster>();
        var team = Find<PlayerSelection>().HumanTeam;
        var goal = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == team).AttackingGoal.transform;
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team != team);
        var first = roster.FieldPlayers.First(p => p.Team == team);
        var second = roster.FieldPlayers.First(p => p.Team == team && p != first);
        var pool = Find<PoolBounds>();
        var touch = InputSystem.AddDevice<Touchscreen>();
        try
        {
            foreach (int side in new[] { -1, 1 })
            {
                StageAthletes(roster, goal.forward);
                Vector3 station = new Vector3(pool.transform.position.x + side * (pool.Width * .5f - .42f), pool.Waterline,
                    goal.position.z - goal.forward.z * 2f);
                Place(first, station, goal.forward);
                Place(second, station - goal.forward * .7f - Vector3.right * side * .8f, goal.forward);
                Vector3 contact = goal.position - goal.forward * .50f + Vector3.right * side * 2.4f +
                    Vector3.up * .42f;
                ball.ResetForRestart(contact);
                Require(ball.TryDeflectContact(keeper.Identity.Interaction, contact, goal.forward * 5f), "Stage keeper deflection using ball authority");
                await Until(() => match.Rules.BoundaryRestart?.Kind == BoundaryRestartKind.CornerThrow, "Physical goal-line crossing awards corner");
                var award = match.Rules.BoundaryRestart.Value;
                Require(award.Team == team && Mathf.Sign(award.Mark.x - pool.transform.position.x) == side &&
                    Mathf.Abs(goal.InverseTransformPoint(award.Mark).z + 2f) < .04f, "Correct side, attacking end and 2 m mark");
                Task film = side < 0 ? Film("corner", 32) : Task.CompletedTask;
                if (side < 0)
                {
                    var alternative = match.Rules.Taker == first ? second : first;
                    Require(match.Rules.TryChangeRestartTaker(alternative), "Corner eligible taker need not be nearest");
                }
                await Until(() => match.Phase == MatchPhase.FreeThrowReady, "Corner reached with off-ball movement");
                Require(match.ShotClock.Remaining == 18f, "Corner awards 18 seconds");
                var taker = match.Rules.Taker;
                Require(!match.Rules.CanRelease(taker.Interaction, BallReleaseKind.Shot), "Direct corner shot rejected");
                if (side > 0)
                {
                    var intruder = roster.FieldPlayers.First(p => p.Team == team && p != taker);
                    Place(intruder, goal.position - goal.forward * 1.15f, -goal.forward);
                    Require(!match.Rules.CanRelease(taker.Interaction, BallReleaseKind.Pass), "Incorrect offensive Goal Area position blocks release");
                    await Until(() => match.Phase == MatchPhase.FreeThrowSetup, "Illegal position sends corner back to setup");
                    await Until(() => match.Phase == MatchPhase.FreeThrowReady, "Corner is restored after the athlete swims clear");
                }
                await Wait(.45f);
                await Press(keyboard, Key.Tab);
                await Snapshot(side < 0 ? "Left-Corner" : "Right-Corner");
                var action = side < 0 ? MobileMatchAction.Pass : MobileMatchAction.RestartWater;
                await Until(() => Find<MobileMatchControls>().CanUse(action), $"Corner {side} {action} became available");
                await Tap(touch, action);
                var expected = side < 0 ? BallReleaseKind.Pass : BallReleaseKind.Drop;
                await Until(() => match.IsPlaying && ball.ReleaseKind == expected, "Simulated touch releases one physical corner restart");
                Require(ball.LastReleaser == taker.Interaction, "Selected corner taker releases physical ball");
                await film;
            }
        }
        finally { InputSystem.RemoveDevice(touch); }
        return FormattableString.Invariant($"Both physical keeper touches exited over end rope. Correct 2 m corners, selected taker and 18s. Simulated touchscreen PASS and RELEASE TO WATER. {Screen.width}x{Screen.height} actual Game view.");
    });

    public static Task<string> Edges() => InQuickMatch("Rules-Edges", async (match, ball, keyboard) =>
    {
        var roster = Find<PrototypeRoster>();
        var select = Find<PlayerSelection>();
        var ours = roster.FieldPlayers.Where(p => p.Team == select.HumanTeam).ToArray();
        var theirs = roster.FieldPlayers.Where(p => p.Team != select.HumanTeam).ToArray();
        var tactics = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == select.HumanTeam);
        var firstGoal = tactics.AttackingGoal;
        var notes = new List<string>();
        void Decided(RefereeEvent e) => notes.Add($"{e.Decision} {e.AwardedTeam} #{e.Player?.CapNumber} {e.Contact}");
        match.Rules.Decided += Decided;
        try
        {
            var goal = firstGoal.transform;
            StageAthletes(roster, goal.forward);
            Vector3 point = goal.position - goal.forward * 1.28f;
            Claim(ball, match, ours[0], point, -goal.forward);
            Place(ours[1], point + goal.right * 2f, -goal.forward);
            Place(theirs[0], ours[1].Motor.Position + goal.right * .7f, -goal.right);
            Require(match.Rules.ReportContact(theirs[0], ours[1], IllegalContact.Push), "Defensive off-ball push while ball is in Goal Area");
            Require(match.Rules.Taker.Team == select.HumanTeam && Mathf.Abs(goal.InverseTransformPoint(match.Rules.RestartMark).z + 2f) < .03f,
                "Ball-based restart relocates to two-metre edge");
            await Until(() => match.Phase == MatchPhase.FreeThrowReady, "Relocated throw becomes ready");
            await Snapshot("Goal-Area-Relocation");
            await Press(keyboard, Key.Y);
            await Until(() => match.IsPlaying && ball.ReleaseKind == BallReleaseKind.Drop, "Physical water release from inside six");
            Require(!match.Rules.CanRelease(ours[0].Interaction, BallReleaseKind.Shot), "Inside-six release still requires clearance or another touch");

            StageAthletes(roster, goal.forward);
            Claim(ball, match, ours[0], Vector3.zero, goal.forward);
            Vector3 award = ball.PhysicsPosition;
            Place(ours[2], award + goal.right * .27f, goal.forward);
            Place(theirs[0], ours[0].Motor.Position - goal.forward * .72f, goal.forward);
            Require(match.Rules.ReportContact(theirs[0], ours[0], IllegalContact.Push), "Second ordinary award");
            Require(match.Rules.Taker == ours[0] || match.Rules.Taker == ours[2], "Near-equal taker starts the restart");
            var original = match.Rules.Taker;
            var alternative = original == ours[0] ? ours[2] : ours[0];
            await Until(() => match.Phase == MatchPhase.FreeThrowReady, "Near-equal setup is ready");
            float before = match.Rules.RestartSecondsLeft;
            await Press(keyboard, Key.C);
            Require(match.Rules.Taker == alternative && select.ActivePlayer == alternative, "Keyboard cycles to the eligible near-equal athlete");
            Require(match.Rules.RestartSecondsLeft <= before, "Taker change does not refill decision time");
            await Snapshot("Free-Throw-Taker-Selection");
            await Until(() => notes.Any(x => x.StartsWith("RestartDelay")), "Expiry awards opposing free throw", 9);
            Require(match.ShotClock.PossessionTeam != select.HumanTeam, "Delay changes possession once");
            await Until(() => match.IsPlaying, "AI restarts after turnover");
            Require(ball.LastReleaseSource == BallActionSource.RuleRestart, "AI used the physical rule restart path");

            StageAthletes(roster, goal.forward);
            Claim(ball, match, theirs[1], Vector3.zero, -goal.forward);
            Place(ours[1], theirs[1].Motor.Position - goal.right * .63f, goal.right);
            select.Select(ours[1]);
            Require(match.Rules.ReportContact(ours[1], theirs[1], IllegalContact.Push), "Opponent ordinary restart for interference fixture");
            int personals = ours[1].PersonalFouls;
            await Press(keyboard, Key.K);
            Require(ours[1].PersonalFouls == personals + 1 && !ours[1].EligibleForPlay,
                "Illegal block within a metre is an exclusion");
            await Until(() => match.IsPlaying, "Opponent resumes after interference");

            for (int period = 1; period <= 2; period++)
            {
                ball.ResetForRestart(Vector3.zero);
                match.ShotClock.ResetPossession();
                match.AdvanceLiveTime(match.Clock.Remaining);
                Require(match.Phase == (period == 1 ? MatchPhase.QuarterBreak : MatchPhase.HalfTime), "Period ends via match authority");
                match.ContinueMatch();
                await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Physical opening after period change");
            }
            Require(tactics.AttackingGoal != firstGoal && match.Clock.Quarter == 3, "Halftime reverses attacking goal");
            goal = tactics.AttackingGoal.transform;
            var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team != select.HumanTeam);
            StageAthletes(roster, goal.forward);
            Vector3 defendTouch = goal.position - goal.forward * .42f + Vector3.right * 4.6f + Vector3.up * .46f;
            ball.ResetForRestart(defendTouch);
            Require(ball.TryDeflectContact(keeper.Identity.Interaction, defendTouch, goal.forward * 7f), "Keeper reacts through the correct current goal");
            for (int i = 0; i < 8 && !match.Rules.BoundaryRestart.HasValue; i++)
            {
                notes.Add($"Q3 sampled {match.Phase} goal:{goal.position} ball:{ball.PhysicsPosition} velocity:{ball.Velocity}");
                await Wait(.06f);
            }
            Require(match.Rules.BoundaryRestart?.Kind == BoundaryRestartKind.CornerThrow, "Q3 corner award");
            Require(match.Rules.BoundaryRestart.Value.Team == select.HumanTeam &&
                Mathf.Abs(goal.InverseTransformPoint(match.Rules.RestartMark).z + 2f) < .04f,
                "Q3 corner uses reversed attacking end");
            await Until(() => match.Phase == MatchPhase.FreeThrowReady, "Q3 corner ready");
            await Wait(.3f);
            await Snapshot("Reversed-End-Corner");
            await Press(keyboard, Key.B);
            await Until(() => match.IsPlaying, "Q3 corner resumes play");
            Vector3 untouched = goal.position - goal.forward * .37f - Vector3.right * 4.25f;
            ball.ResetForRestart(untouched);
            ball.GetComponent<Rigidbody>().linearVelocity = goal.forward * 6f;
            await Until(() => match.Rules.BoundaryRestart.HasValue, "Untouched end-rope exit");
            Require(match.Rules.BoundaryRestart?.Kind == BoundaryRestartKind.GoalThrow &&
                match.ShotClock.PossessionTeam != select.HumanTeam && match.ShotClock.Remaining == 28f,
                "Untouched end-rope exit awards a defending 28-second goal throw");
            return string.Join("\n", notes) + "\nQ3 corner used the reversed attacking goal. Untouched exit awarded the defense a 28-second goal throw.";
        }
        finally
        {
            match.Rules.Decided -= Decided;
            File.WriteAllLines(Evidence + "Rules-Edges-sequence.txt", notes);
        }
    });

    public static Task<string> Penalty() => InQuickMatch("Penalty", async (match, ball, keyboard) =>
    {
        var roster = Find<PrototypeRoster>();
        var team = Find<PlayerSelection>().HumanTeam;
        var taker = roster.FieldPlayers.First(p => p.Team == team);
        var alternative = roster.FieldPlayers.First(p => p.Team == team && p != taker);
        var defender = roster.FieldPlayers.First(p => p.Team != team);
        var goal = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == team).AttackingGoal.transform;
        StageAthletes(roster, goal.forward);
        Claim(ball, match, taker, goal.position - goal.forward * 4f, goal.forward);
        Place(alternative, goal.position - goal.forward * 7.8f + goal.right * 1.3f, goal.forward);
        Place(defender, taker.Motor.Position - goal.forward * .8f, goal.forward);
        Require(match.Rules.ReportContact(defender, taker, IllegalContact.ViolentAction), "Penalty award through the normal contact authority");
        Require(!match.Rules.CanRelease(taker.Interaction, BallReleaseKind.Shot), "No shot before signal");
        var film = Film("penalty", 60);
        Require(match.Rules.TryChangeRestartTaker(alternative), "Another eligible penalty taker selected");
        Require(match.Rules.Taker == alternative, "Selected athlete owns the restart");
        await Snapshot("Penalty-Taker-Selection");
        await Until(() => match.Phase == MatchPhase.PenaltyReady, "Penalty whistle", 14);
        float at = goal.InverseTransformPoint(alternative.Motor.Position).z;
        Require(at <= -4.9f && at >= -5.3f, $"Taker swam to five metre line ({at:F2})");
        Require(!match.Rules.CanRelease(alternative.Interaction, BallReleaseKind.Pass), "Penalty pass rejected");
        var beforeAim = match.Rules.PenaltyAimPoint;
        var touch = InputSystem.AddDevice<Touchscreen>();
        try { await AimPenaltyByTouch(touch); }
        finally { InputSystem.RemoveDevice(touch); }
        Require((match.Rules.PenaltyAimPoint - beforeAim).sqrMagnitude > .01f, "Touch joystick moves the projected target");
        await Snapshot("Penalty-Target");
        await Snapshot("Penalty-Whistle");
        await Press(keyboard, Key.Space);
        await Until(() => match.Phase == MatchPhase.PenaltyFlight, "Single press starts a physical penalty", 2);
        Require(ball.IsAirborne && ball.LastReleaser == alternative.Interaction, "Selected athlete physically released");
        await Snapshot("Penalty-Physical-Release");
        await Until(() => match.Phase != MatchPhase.PenaltyFlight, "Physical penalty ends");
        await film;
        return $"Taker #{alternative.CapNumber}, position {at:F2}m, shot origin {goal.InverseTransformPoint(ball.ShotOrigin).z:F2}m, outcome {match.Phase}, score {match.BlueScore}-{match.WhiteScore}.";
    });

    public static Task<string> Retake() => InQuickMatch("Penalty-Retake", async (match, ball, keyboard) =>
    {
        var roster = Find<PrototypeRoster>();
        var team = Find<PlayerSelection>().HumanTeam;
        var taker = roster.FieldPlayers.First(p => p.Team == team);
        var defenders = roster.FieldPlayers.Where(p => p.Team != team).ToArray();
        var goal = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == team).AttackingGoal.transform;
        StageAthletes(roster, goal.forward);
        Claim(ball, match, taker, goal.position - goal.forward * 4.35f, goal.forward);
        Place(defenders[0], taker.Motor.Position - goal.forward * .7f, goal.forward);
        Require(match.Rules.ReportContact(defenders[0], taker, IllegalContact.ViolentAction), "Penalty award");
        var signal = typeof(MatchRules).GetField("penaltySignalAt", BindingFlags.Instance | BindingFlags.NonPublic);
        await Until(() =>
        {
            float at = (float)signal.GetValue(match.Rules);
            return at > 0f && at - match.PresentationTime is > 0f and < .068f;
        }, "Late pre-whistle positioning window", 14);
        var early = defenders[1];
        Place(early, match.Rules.RestartMark - goal.forward * .55f + goal.right * 1.6f, goal.forward);
        await Until(() => match.Phase == MatchPhase.PenaltyReady, "Referee reached the signal edge", 3);
        var aim = typeof(MatchRules).GetField("penaltyAimX", BindingFlags.Instance | BindingFlags.NonPublic);
        aim.SetValue(match.Rules, 2.55f);
        int fouls = early.PersonalFouls;
        await Press(keyboard, Key.Space);
        await Until(() => match.Phase == MatchPhase.PenaltyFlight, "Attempt released");
        await Until(() => match.Phase == MatchPhase.PenaltySetup && early.PersonalFouls == fouls + 1, "Miss with encroachment returns to penalty setup");
        Require(match.Rules.Taker == taker && !early.EligibleForPlay, "Retake retains awarded team and excludes offending defender");
        await Snapshot("Penalty-Retake");
        return "Late pre-whistle field encroachment was staged. The real shot missed, the defender received one exclusion, and the same taker returned to setup.";
    });

    public static Task<string> PenaltyRecovery() => InQuickMatch("Penalty-Recovery", async (match, ball, keyboard) =>
    {
        var roster = Find<PrototypeRoster>();
        var team = Find<PlayerSelection>().HumanTeam;
        var taker = roster.FieldPlayers.First(p => p.Team == team);
        var defender = roster.FieldPlayers.First(p => p.Team != team);
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team != team);
        var goal = keeper.DefendedGoal.transform;
        StageAthletes(roster, goal.forward);
        Claim(ball, match, taker, goal.position - goal.forward * 4.2f, goal.forward);
        Place(defender, taker.Motor.Position - goal.forward * .78f, goal.forward);
        Require(match.Rules.ReportContact(defender, taker, IllegalContact.ViolentAction), "Penalty recovery award");
        await Until(() => match.Phase == MatchPhase.PenaltyReady, "Recovery scenario whistle", 12);
        int previousAttempts = keeper.SaveAttempts;
        var attempts = new List<BallImpactKind>();
        void Contact(BallImpactEvent contact) => attempts.Add(contact.Kind);
        ball.Contact += Contact;
        try
        {
            var readyOwner = ball.Owner;
            Require(readyOwner == taker.Interaction, "Penalty taker has the physical ball");
            Require(taker.Interaction.TryShoot(12f, ShotType.Normal), "Central physical penalty accepted");
            await Until(() => match.Phase == MatchPhase.PenaltyFlight, "Central physical flight");
            await Snapshot("Keeper-Penalty-Reaction");
            await Until(() => match.Phase != MatchPhase.PenaltyFlight, "Physical keeper or frame outcome");
            bool natural = keeper.SaveAttempts > previousAttempts && attempts.Contains(BallImpactKind.Save);
            if (natural) Require(match.IsPlaying, "Natural save resumes live play");
            string naturalResult = $"Natural center penalty: {match.Phase}, keeper attempts {keeper.SaveAttempts - previousAttempts}, impact {string.Join(", ", attempts)}.";
            if (match.Phase == MatchPhase.GoalRestart)
            {
                await Until(() => match.Phase == MatchPhase.CentreRestartReady, "Centre restart after penalty goal", 20);
                if (match.CentreTaker.Team == team) await Press(keyboard, Key.B);
                await Until(() => match.IsPlaying, "Centre pass resumes");
            }
            Require(match.IsPlaying, "Stage rebound in live match");
            StageAthletes(roster, goal.forward);
            var second = roster.FieldPlayers.First(p => p.Team != team && p.EligibleForPlay);
            Claim(ball, match, taker, goal.position - goal.forward * 4.3f, goal.forward);
            Place(second, taker.Motor.Position - goal.forward * .80f, goal.forward);
            Require(match.Rules.ReportContact(second, taker, IllegalContact.ViolentAction), "Second penalty awarded for rebound coverage");
            await Until(() => match.Phase == MatchPhase.PenaltyReady, "Second penalty ready", 12);
            int sequence = ball.ShotSequence;
            await Press(keyboard, Key.Space);
            await Until(() => match.Phase == MatchPhase.PenaltyFlight, "Second physical flight");
            Vector3 point = goal.position - goal.forward * .9f + Vector3.up * .36f;
            Require(ball.TryDeflectContact(keeper.Identity.Interaction, point, -goal.forward * 3.1f + goal.right * 1.4f),
                "Staged keeper contact produces a physical rebound");
            await Until(() => match.IsPlaying, "Rebound resumes immediately");
            Require(ball.ShotSequence == sequence + 1 && ball.Owner == null && match.ShotClock.Remaining == 18f,
                "One penalty shot with live, unowned rebound and retained recovery clock");
            await Snapshot("Penalty-Live-Rebound");
            return naturalResult + " Staged keeper parry resumed with one loose ball, 18-second recovery and live match clock.";
        }
        finally { ball.Contact -= Contact; }
    });

    public static Task<string> PenaltySave() => InQuickMatch("Penalty-Save", async (match, ball, keyboard) =>
    {
        var roster = Find<PrototypeRoster>();
        var team = Find<PlayerSelection>().HumanTeam;
        var taker = roster.FieldPlayers.First(p => p.Team == team);
        var defender = roster.FieldPlayers.First(p => p.Team != team);
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team != team);
        var goal = keeper.DefendedGoal.transform;
        StageAthletes(roster, goal.forward);
        Claim(ball, match, taker, goal.position - goal.forward * 4.35f, goal.forward);
        Place(defender, taker.Motor.Position - goal.forward * .78f, goal.forward);
        Require(match.Rules.ReportContact(defender, taker, IllegalContact.ViolentAction), "Natural save test penalty award");
        await Until(() => match.Phase == MatchPhase.PenaltyReady, "Natural save test referee signal");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
        await Wait(.42f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        await Awaitable.NextFrameAsync();
        int attempts = keeper.SaveAttempts;
        bool saved = false;
        void Contact(BallImpactEvent impact) { if (impact.Kind == BallImpactKind.Save) saved = true; }
        ball.Contact += Contact;
        try
        {
            Require(taker.Interaction.TryShoot(11.5f, ShotType.Normal), "Elevated central penalty through evaluated release");
            await Until(() => match.Phase == MatchPhase.PenaltyFlight, "Elevated penalty flight");
            await Until(() => match.Phase != MatchPhase.PenaltyFlight, "Elevated penalty resolved");
            if (saved) await Snapshot("Penalty-Natural-Save");
            return $"Natural elevated center penalty, aim height {match.Rules.PenaltyTargetHeight:F2}m. " +
                $"Keeper attempts {keeper.SaveAttempts - attempts}, physical save event {saved}, final phase {match.Phase}, score {match.BlueScore}-{match.WhiteScore}.";
        }
        finally { ball.Contact -= Contact; }
    });

    public static async Task<string> Landscape()
    {
        using var landscape = new GameViewSize(1560, 720);
        await Until(() => Screen.width == 1560 && Screen.height == 720, "Actual 1560 × 720 Game view", 6);
        return await Corners();
    }

    public static Task<string> Performance() => InQuickMatch("Restart-Performance", async (match, ball, keyboard) =>
    {
        var roster = Find<PrototypeRoster>();
        var team = Find<PlayerSelection>().HumanTeam;
        var taker = roster.FieldPlayers.First(p => p.Team == team && p.FieldPosition == FieldPositionRole.LeftWing);
        var defender = roster.FieldPlayers.First(p => p.Team != team);
        var goal = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == team).AttackingGoal.transform;
        var liveFrames = await FramePacing(40);
        StageAthletes(roster, goal.forward);
        Claim(ball, match, taker, Vector3.zero, goal.forward);
        Place(defender, taker.Motor.Position - goal.forward * .75f, goal.forward);
        Require(match.Rules.ReportContact(defender, taker, IllegalContact.Push), "Profile ordinary award");
        await Until(() => match.Phase == MatchPhase.FreeThrowReady, "Profile ready phase");
        using var camera = Record(ProfilerCategory.Scripts, "WaterPolo.RestartFraming");
        using var ai = Record(ProfilerCategory.Scripts, "WaterPolo.RestartPositioning");
        using var target = Record(ProfilerCategory.Scripts, "WaterPolo.RestartPassingTarget");
        using var input = Record(ProfilerCategory.Scripts, "WaterPolo.RestartInput");
        using var allocations = Record(ProfilerCategory.Memory, "GC Allocated In Frame");
        var restartFrames = await FramePacing(40);
        Require(match.Phase == MatchPhase.FreeThrowReady, "Profiling samples stayed in the stopped phase");
        string result = $"Windows Editor {Screen.width}x{Screen.height}. 40 frames each. No frame capture in the sampling windows.\n" +
            $"Frame time p50/p95 live {Percentile(liveFrames,.50):F2}/{Percentile(liveFrames,.95):F2} ms. " +
            $"Restart {Percentile(restartFrames,.50):F2}/{Percentile(restartFrames,.95):F2} ms.\n" +
            $"Restart CPU p95 in ms, summed by frame. Camera {Read(camera,1e-6)}; tactics {Read(ai,1e-6)}; " +
            $"target {Read(target,1e-6)}; input {Read(input,1e-6)}.\n" +
            $"Full Editor GC allocation counter p95 in bytes {Read(allocations,1d)}. Includes profiler and test overhead.";
        await Press(keyboard, Key.B);
        return result;
    });

    static async Task<string> InQuickMatch(string name, Func<PrototypeMatch, BallController, Keyboard, Task<string>> action)
    {
        Require(Application.isPlaying && Find<HubView>() != null, "Enter Play Mode from Boot");
        var app = HubApplication.Instance;
        var original = app.Progression;
        string before = HashProfile();
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        var editorInput = settings.editorInputBehaviorInPlayMode;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        app.UseVerificationProfile(new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions));
        var keyboard = InputSystem.AddDevice<Keyboard>();
        Directory.CreateDirectory(Evidence);
        try
        {
            var hub = Find<HubView>();
            hub.home.play.onClick.Invoke();
            await Until(() => hub.Page == "Play", "Play page");
            Object.FindObjectsByType<Button>().Single(b => b.name == "Mode_quick").onClick.Invoke();
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "Production arena");
            var intro = Find<PreMatchPresentation>();
            await Until(() => intro.Active, "Production introduction");
            intro.SkipAll();
            var match = Find<PrototypeMatch>();
            await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Production opening swim-up");
            var ball = Find<BallController>();
            Require(Find<PrototypeRoster>().Members.Count == 14 && Object.FindObjectsByType<BallController>().Length == 1,
                "Quick Match uses the production roster and one ball");
            string result = await action(match, ball, keyboard);
            File.WriteAllText(Evidence + name + "-telemetry.txt", result);
            return result;
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            settings.backgroundBehavior = background;
            settings.editorInputBehaviorInPlayMode = editorInput;
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            if (SceneManager.GetActiveScene().name == "MainLobby" && Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original, "MainLobby restored with original profile service");
            Require(HashProfile() == before, "Real profile and backup preserved");
        }
    }

    static void StageAthletes(PrototypeRoster roster, Vector3 facing)
    {
        int index = 0;
        foreach (var player in roster.FieldPlayers.Where(p => p.EligibleForPlay))
        {
            int lane = index++;
            Place(player, new Vector3((lane % 2 == 0 ? 1 : -1) * (3 + lane % 5), 0, -9 + lane * 1.5f), facing);
        }
    }

    static void Claim(BallController ball, PrototypeMatch match, SwimmerIdentity player, Vector3 at, Vector3 facing)
    {
        Place(player, at, facing);
        Find<PlayerSelection>().Select(player);
        ball.ResetForRestart(player.Motor.Position + facing * .4f);
        Require(player.Interaction.TryCollect(), "Fixture uses a real pickup");
    }

    static void Place(SwimmerIdentity player, Vector3 at, Vector3 facing) =>
        player.Motor.ResetPose(at, Quaternion.LookRotation(facing));
    static Vector3 Horizontal(Vector3 value) => Vector3.ProjectOnPlane(value, Vector3.up);
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static async Task Until(Func<bool> condition, string label, float seconds = 8)
    {
        double end = EditorApplication.timeSinceStartup + seconds;
        while (!condition())
        {
            Require(EditorApplication.timeSinceStartup < end, label);
            await Awaitable.NextFrameAsync();
        }
    }
    static async Task Wait(float seconds)
    {
        float end = Time.time + seconds;
        await Until(() => Time.time >= end, "Frames advancing");
    }
    static async Task Press(Keyboard keyboard, Key key)
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        await Awaitable.NextFrameAsync();
    }
    static async Task Snapshot(string title)
    {
        await Awaitable.EndOfFrameAsync();
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Evidence + title + ".jpg", frame.EncodeToJPG(90));
        Object.Destroy(frame);
    }

    static async Task Tap(Touchscreen touch, MobileMatchAction action)
    {
        var button = Object.FindObjectsByType<GameplayActionButton>().Single(b => b.Action == action);
        Require(button.Available, action + " is available");
        var rect = (RectTransform)button.transform;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        Require(corners.All(c => Screen.safeArea.Contains(RectTransformUtility.WorldToScreenPoint(null, c))) &&
            button.GetComponent<CanvasRenderer>() != null, action + " stays inside the safe area with a CanvasRenderer");
        Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        var data = new PointerEventData(EventSystem.current) { position = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Require(Screen.safeArea.Contains(point) && hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(rect),
            action + " has a safe-area raycast hit");
        InputSystem.QueueStateEvent(touch, new TouchState { touchId = 51, phase = UnityEngine.InputSystem.TouchPhase.Began, position = point });
        await Wait(.10f);
        InputSystem.QueueStateEvent(touch, new TouchState { touchId = 51, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = point });
        await Wait(.10f);
    }

    static async Task AimPenaltyByTouch(Touchscreen touch)
    {
        var joystick = Find<VirtualSwimJoystick>();
        Require(joystick != null, "Penalty joystick is active");
        var rect = (RectTransform)joystick.transform;
        Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
        Vector2 aim = RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(new Vector2(-rect.rect.width * .31f, rect.rect.height * .12f)));
        const int id = 59;
        InputSystem.QueueStateEvent(touch, new TouchState { touchId = id, phase = UnityEngine.InputSystem.TouchPhase.Began, position = point });
        await Wait(.07f);
        InputSystem.QueueStateEvent(touch, new TouchState { touchId = id, phase = UnityEngine.InputSystem.TouchPhase.Moved, position = aim });
        await Wait(.60f);
        InputSystem.QueueStateEvent(touch, new TouchState { touchId = id, phase = UnityEngine.InputSystem.TouchPhase.Ended, position = aim });
        await Wait(.05f);
    }

    static async Task Film(string clip, int frames)
    {
        string folder = "Temp/M33A5E/" + clip + "/";
        Directory.CreateDirectory(folder);
        for (int i = 0; i < frames && SceneManager.GetActiveScene().name == "OlympicMatchArena"; i++)
        {
            await Awaitable.EndOfFrameAsync();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(folder + $"{i:000}.jpg", frame.EncodeToJPG(72));
            Object.Destroy(frame);
            await Wait(.085f);
        }
    }

    static ProfilerRecorder Record(ProfilerCategory category, string name) =>
        ProfilerRecorder.StartNew(category, name, 60, ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.SumAllSamplesInFrame);

    static async Task<double[]> FramePacing(int count)
    {
        var milliseconds = new double[count];
        for (int i = 0; i < count; i++)
        {
            await Awaitable.NextFrameAsync();
            milliseconds[i] = Time.unscaledDeltaTime * 1000d;
        }
        return milliseconds;
    }

    static double Percentile(IEnumerable<double> values, double percentile)
    {
        var ordered = values.OrderBy(v => v).ToArray();
        return ordered.Length == 0 ? 0d : ordered[(int)((ordered.Length - 1) * percentile)];
    }

    static string Read(ProfilerRecorder recorder, double units) => recorder.Valid && recorder.Count > 0
        ? (Percentile(recorder.ToArray().Select(s => s.Value * units), .95)).ToString("F3") : "unavailable";

    sealed class GameViewSize : IDisposable
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        readonly EditorWindow window;
        readonly PropertyInfo selected;
        readonly object group;
        readonly int previous, custom;
        internal GameViewSize(int width, int height)
        {
            var editor = typeof(EditorWindow).Assembly;
            var view = editor.GetType("UnityEditor.GameView");
            window = EditorWindow.GetWindow(view);
            selected = view.GetProperty("selectedSizeIndex", Flags);
            previous = (int)selected.GetValue(window);
            var sizes = typeof(ScriptableSingleton<>).MakeGenericType(editor.GetType("UnityEditor.GameViewSizes"))
                .GetProperty("instance", Flags).GetValue(null);
            group = sizes.GetType().GetMethod("GetGroup", Flags).Invoke(sizes,
                new[] { view.GetProperty("currentSizeGroupType", Flags).GetValue(window) });
            var size = Activator.CreateInstance(editor.GetType("UnityEditor.GameViewSize"),
                Enum.Parse(editor.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), width, height, "33A.5E temporary landscape");
            group.GetType().GetMethod("AddCustomSize", Flags).Invoke(group, new[] { size });
            custom = (int)group.GetType().GetMethod("GetTotalCount", Flags).Invoke(group, null) - 1;
            selected.SetValue(window, custom);
            window.Show();
            window.Focus();
            window.Repaint();
        }
        public void Dispose()
        {
            selected.SetValue(window, previous);
            group.GetType().GetMethod("RemoveCustomSize", Flags).Invoke(group, new object[] { custom });
        }
    }
    static string HashProfile() => string.Join(" ", new[] { HubApplication.SavePath, HubApplication.SavePath + ".bak" }
        .Select(path => File.Exists(path) ? Hash(path) : "absent"));

    static string Hash(string path)
    {
        using var sha = SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    sealed class MemoryProfile : IProfileRepository
    {
        public LocalProfile Load() => null;
        public void Save(LocalProfile profile) { }
    }
}

using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

public static class Milestone30K4BVerification
{
    static string Evidence = "docs/Evidence/Milestone30K4B/";

    public static async Task<string> ProductionExclusion()
    {
        var previous = Evidence;
        Evidence = "docs/Evidence/Milestone33A4D/Exclusion/";
        Directory.CreateDirectory(Evidence);
        var settings = InputSystem.settings;
        var input = settings.editorInputBehaviorInPlayMode;
        var background = settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        try { return await PhysicalExclusion(); }
        finally
        {
            settings.editorInputBehaviorInPlayMode = input;
            settings.backgroundBehavior = background;
            Evidence = previous;
        }
    }

    enum ExclusionCheck { Timer, Third, Early, Goal, Halftime, Multiple }
    public static Task<string> PhysicalExclusion() => RunExclusion(ExclusionCheck.Timer);
    public static Task<string> MandatoryReplacement() => RunExclusion(ExclusionCheck.Third);
    public static Task<string> RecoveredPossession() => RunExclusion(ExclusionCheck.Early);
    public static Task<string> GoalAndReplay() => RunExclusion(ExclusionCheck.Goal);
    public static Task<string> AcrossHalftime() => RunExclusion(ExclusionCheck.Halftime);
    public static Task<string> Multiple() => RunExclusion(ExclusionCheck.Multiple);

    static async Task<string> RunExclusion(ExclusionCheck check)
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterExclusion", 20f, "Load Defender Exclusion.");
        Check(!HubMatchBridge.Active, "Use an isolated Test Lab session.");
        var match = Object.FindAnyObjectByType<PrototypeMatch>();
        var rules = match.Rules;
        var ball = Object.FindAnyObjectByType<BallController>();
        var selection = Object.FindAnyObjectByType<PlayerSelection>();
        var athlete = selection.ActivePlayer;
        var referee = Object.FindObjectsByType<PoolsideReferee>();
        var camera = Object.FindAnyObjectByType<ArenaDeveloperCamera>();
        var pool = Object.FindAnyObjectByType<PoolBounds>();
        var rig = athlete.GetComponentInChildren<RiggedSwimmerVisual>();
        bool third = check == ExclusionCheck.Third;
        bool early = check == ExclusionCheck.Early;
        bool timer = check == ExclusionCheck.Timer;
        string Prefix(string name) => timer ? name : check + "-" + name;
        if (third)
            typeof(SwimmerIdentity).GetProperty(nameof(SwimmerIdentity.PersonalFouls)).SetValue(athlete, 2);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        int calls = 0;
        void Award(RefereeEvent e) { if (e.Decision == RefereeDecision.Exclusion) calls++; }
        rules.Decided += Award;
        try
        {
            if (timer) await Capture("01-Center-contact");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.G));
            await Advance(.08f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Until(() => rules.Exclusions.Count == 1, 1.4f, "No physical exclusion award.");
            var record = rules.Exclusions[0];
            bool canCollect = athlete.Interaction.TryCollect();
            Check(calls == 1 && !athlete.EligibleForPlay && athlete.PersonalFouls == (third ? 3 : 1) &&
                record.Permanent == third &&
                athlete.ActiveExclusion == record && selection.ActivePlayer != athlete &&
                !canCollect, $"Award count {calls}, eligible {athlete.EligibleForPlay}, PF {athlete.PersonalFouls}, " +
                $"same record {athlete.ActiveExclusion == record}, same selection {selection.ActivePlayer == athlete}, pickup {canCollect}.");
            Check(referee.Count(r => r.Signal == RefereeSignal.Exclusion && r.SignalledCapNumber == record.CapNumber) == 1,
                "The calling official did not show the athlete's cap.");
            float stopped = record.Remaining;
            var official = referee.Single(r => r.Signal == RefereeSignal.Exclusion);
            Aim(camera, official.transform.position + Vector3.up * 1.35f, -Mathf.Sign(official.transform.position.x) * Vector3.right * 4f + Vector3.forward * 2.1f, 42f);
            await Advance(.30f);
            await Capture(Prefix("02-Referee-exclusion"));
            Check(Mathf.Approximately(stopped, record.Remaining), "Clock advanced during free-throw setup.");
            var departure = record.DeparturePoint;
            Vector3 local = pool.transform.InverseTransformPoint(departure);
            Vector3 normal = Mathf.Abs(local.x) > pool.Width * .5f - .05f
                ? Mathf.Sign(local.x) * pool.transform.right : Mathf.Sign(local.z) * pool.transform.forward;
            Vector3 parallel = Vector3.Cross(Vector3.up, normal);
            if (Vector3.Dot(parallel, departure - pool.transform.position) < 0f) parallel = -parallel;
            Aim(camera, departure + Vector3.up * .08f, parallel * 3.6f - normal * .85f + Vector3.up * 1.22f, 54f);
            if (timer) await Capture("03-Departure");
            await Until(() => rig.HeadPosition.y < pool.Waterline - .22f &&
                Mathf.Abs(Vector3.Dot(athlete.Motor.Position - departure, normal)) < .22f, 10f, "No visible dip below the rope.");
            if (timer) await Capture("04-Under-rope");
            await Until(() => record.Stage == ExclusionStage.SwimmingOutside, 3f, "No exterior swim.");
            if (timer) await Capture("05-Exterior-swim");
            await Until(() => match.IsPlaying && record.Remaining < stopped - .1f, 8f,
                "The normal restart failed or the live clock did not advance.");
            Check(!selection.Select(athlete), "An excluded athlete could be selected.");
            match.SetPaused(true);
            float pausedClock = record.Remaining;
            Vector3 pausedPosition = athlete.Motor.Position;
            await Advance(.30f);
            Check(record.Remaining == pausedClock && athlete.Motor.Position == pausedPosition,
                "Pause advanced the exclusion.");
            match.SetPaused(false);
            Vector3 side = Mathf.Sign(record.WaitingPoint.x) * Vector3.right;
            Aim(camera, record.WaitingPoint + Vector3.up * .18f, -side * 2.8f - Mathf.Sign(record.WaitingPoint.z) * Vector3.forward * 3.4f + Vector3.up * 2.2f, 46f);
            await Until(() => record.ArrivedAtGate, 19f,
                $"No gate arrival. Stage {record.Stage}, position {athlete.Motor.Position}, gate {record.WaitingPoint}.");
            Check(!athlete.EligibleForPlay && rig.HeadPosition.y > pool.Waterline, "Waiting athlete did not surface or entered early.");
            if (timer) await Capture("06-Reentry-area-and-countdown");
            if (early)
            {
                Check(record.Remaining > 4f && ball.Owner?.GetComponent<SwimmerIdentity>().Team != record.Team,
                    "Expected opposing possession and time left.");
                var claimant = selection.ActivePlayer;
                Vector3 pickup = claimant.Motor.Position + claimant.Motor.Facing * .55f;
                ball.ResetForRestart(pickup);
                Check(claimant.Interaction.TryCollect() && ball.Owner == claimant.Interaction, "Valid physical pickup failed.");
                Check(record.Authorization == ExclusionReturn.RecoveredPossession, "Possession did not authorize the gate.");
            }
            if (check == ExclusionCheck.Goal)
            {
                var offense = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team != athlete.Team);
                var shooter = ball.Owner.GetComponent<SwimmerIdentity>();
                Vector3 point = offense.AttackingGoal.transform.TransformPoint(.32f, 0f, -3.6f);
                shooter.Motor.ResetPose(point, Quaternion.LookRotation(offense.AttackingGoal.transform.position - point));
                await Advance(.12f);
                Check(shooter.Interaction.TryShoot(12f, ShotType.Normal, BallActionSource.Verification), "The physical shot was refused.");
                await Until(() => match.GoalPresentationActive, 4f, "The shot did not score.");
                Check(record.Authorization == ExclusionReturn.Goal && !athlete.EligibleForPlay && calls == 1,
                    "The goal did not authorize the return without restoring eligibility.");
                match.GoalPresentation.Advance();
                await Until(() => match.GoalPresentation.Phase == GoalPresentationPhase.Broadcast, 4f, "The broadcast replay did not start.");
                int decisions = rules.DecisionCount;
                Vector3 held = athlete.Motor.Position;
                await Advance(.50f);
                Check(record.Stage == ExclusionStage.Waiting && rules.DecisionCount == decisions &&
                    athlete.Motor.Position == held && athlete.PersonalFouls == 1, "Replay changed live discipline.");
                await Capture("Goal-Replay");
                match.GoalPresentation.SkipAll();
            }
            if (check == ExclusionCheck.Halftime)
            {
                match.Clock.NextQuarter();
                match.Clock.Tick(match.Clock.Remaining - .22f);
                await Until(() => match.Phase == MatchPhase.HalfTime, 2f, "Q2 did not reach halftime.");
                float remaining = record.Remaining;
                Vector3 oldGate = record.WaitingPoint;
                await Advance(.38f);
                Check(remaining == record.Remaining, "Halftime consumed the countdown.");
                match.ContinueMatch();
                await Until(() => oldGate.z * record.WaitingPoint.z < 0f, 2f, "The gate did not reverse.");
                Check(!athlete.EligibleForPlay && athlete.PersonalFouls == 1 && record.Remaining == remaining,
                    "Halftime discarded the actual-play time or restored eligibility.");
                camera.SetView(-1);
                await Capture("Halftime-Reversed-gate");
                return $"Blue #{record.CapNumber} retained PF {record.PersonalFouls} and {remaining:F2}s. " +
                    $"Gate reversed from {oldGate} to {record.WaitingPoint} in Q{match.Clock.Quarter}.";
            }
            if (check == ExclusionCheck.Multiple)
            {
                var second = selection.ActivePlayer;
                var victim = Object.FindAnyObjectByType<PrototypeRoster>().FieldPlayers.First(
                    p => p.Team != second.Team && p.Interaction != ball.Owner &&
                    p.FieldPosition != FieldPositionRole.CentreForward);
                Vector3 contact = pool.transform.TransformPoint(8.1f, 0f, Mathf.Sign(record.WaitingPoint.z) * 5.7f);
                Vector3 right = pool.transform.right;
                victim.Motor.ResetPose(contact, Quaternion.LookRotation(-right));
                second.Motor.ResetPose(contact - right * .69f, Quaternion.LookRotation(right));
                await Advance(.15f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.G));
                await Awaitable.NextFrameAsync();
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                await Until(() => rules.Exclusions.Count == 2, 1.6f, "The second physical hold was not confirmed.");
                var later = rules.Exclusions[1];
                Check(later.Team == record.Team && rules.ActiveFields(record.Team) == 4 &&
                    later.CapNumber != record.CapNumber && later.Remaining > record.Remaining &&
                    Vector3.Distance(record.WaitingPoint, later.WaitingPoint) > .5f,
                    "Independent records, field count or waiting slots were incorrect.");
                await Until(() => later.ArrivedAtGate, 8f, "The second swimmer did not reach their gate position.");
                await Capture("Multiple-Waiting-at-gate");
                return $"Two physical holds, caps #{record.CapNumber} and #{later.CapNumber}, " +
                    $"independent clocks ({record.Remaining:F2}s, {later.Remaining:F2}s) and 6 on 4.";
            }
            await Until(() => record.Stage == ExclusionStage.Entering, 24f, "No authorization or entry.");
            Check(!athlete.EligibleForPlay && record.Authorization != ExclusionReturn.Pending, "Eligibility restored before crossing.");
            await Capture(Prefix("07-Legal-return"));
            await Until(() => record.Resolved, 4f, "No return completion.");
            Check(athlete.EligibleForPlay && calls == 1 &&
                (third ? record.ReplacementId != null && athlete.CapNumber != record.CapNumber && athlete.PersonalFouls == 0
                    : athlete.PersonalFouls == 1), "Return duplicated the award, lost history or failed the roster transfer.");
            float seconds = record.Duration;
            camera.SetView(-1);
            await Advance(.22f);
            await Capture(Prefix("08-Play-continues"));
            return $"Physical hold on {record.Team} #{record.CapNumber}. {seconds:F0}s configured. " +
                $"Submerged, reached gate {record.WaitingPoint}, returned by {record.Authorization}. " +
                $"Stopped and paused clocks held, selection and ball eligibility passed. Current phase {match.Phase}, owner {ball.Owner?.name}.";
        }
        finally
        {
            rules.Decided -= Award;
            match.SetPaused(false);
            InputSystem.RemoveDevice(keyboard);
        }
    }

    public static Task<string> FourTwo() => RunNumerical("NumericalFourTwo", NumericalFormation.FourTwo);
    public static Task<string> ThreeThree() => RunNumerical("NumericalThreeThree", NumericalFormation.ThreeThree);

    public static async Task<string> PressAndZone()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterHelp", 20f, "Load Press and Zone Help Defense.");
        var match = Object.FindAnyObjectByType<PrototypeMatch>();
        var ball = Object.FindAnyObjectByType<BallController>();
        var carrier = ball.Owner.GetComponent<SwimmerIdentity>();
        var defense = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team != carrier.Team);
        var initial = defense.DefenseMode;
        var initialCalls = match.Rules.DecisionCount;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Advance(.20f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.T));
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Until(() => defense.DefenseMode != initial, 1.2f, "The Press/Zone toggle did not reach the team tactics.");
            await Advance(.35f);
            Check(match.Rules.DecisionCount == initialCalls && match.Rules.Exclusions.Count == 0,
                "The legal center set or strategy change generated a foul.");
            return $"{initial} changed to {defense.DefenseMode}. No foul or exclusion during the observed center contest.";
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    static async Task<string> RunNumerical(string fixture, NumericalFormation shape)
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == fixture, 20f, "Load the matching numerical-advantage fixture.");
        var match = Object.FindAnyObjectByType<PrototypeMatch>();
        Check(!HubMatchBridge.Active, "Use an isolated Test Lab session.");
        var rules = match.Rules;
        var selection = Object.FindAnyObjectByType<PlayerSelection>();
        var roster = Object.FindAnyObjectByType<PrototypeRoster>();
        var ball = Object.FindAnyObjectByType<BallController>();
        var camera = Object.FindAnyObjectByType<ArenaDeveloperCamera>();
        var teams = Object.FindObjectsByType<PrototypeTeamTactics>();
        var defense = teams.Single(t => t.Team == selection.HumanTeam);
        var offense = teams.Single(t => t.Team != defense.Team);
        var excluded = selection.ActivePlayer;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Capture("Numerical-" + shape + "-opening");
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.G));
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Until(() => rules.Exclusions.Count > 0, 2f, "No physical hold before tactical observation.");
            await Until(() => match.IsPlaying && defense.ActiveNumericalFormation == NumericalFormation.CompactZone &&
                offense.ActiveNumericalFormation == shape, 11f, $"Expected compact zone against {shape}.");
            Check(!excluded.EligibleForPlay && rules.ActiveFields(offense.Team) == 6 && rules.ActiveFields(defense.Team) == 5,
                "The authoritative field count was incorrect.");
            var eligible = roster.FieldPlayers.Where(p => p.Team == defense.Team && p.EligibleForPlay).ToArray();
            var selected = selection.ActivePlayer;
            var original = selected.Motor.Position;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
            await Advance(.33f);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Check(Vector3.Distance(original, selected.Motor.Position) > .12f && selected == selection.ActivePlayer,
                "Human steering did not move the replacement selection.");
            Vector3 focus = defense.DefendedGoal.transform.position - defense.DefendedGoal.transform.forward * 4.2f;
            await Capture("Numerical-" + shape + "-broadcast");
            Aim(camera, focus, 13f * Vector3.up - defense.DefendedGoal.transform.forward * 4.7f, 54f);
            await Capture("Numerical-" + shape + "-overhead");
            float before = 0f, after = 0f;
            bool passed = false;
            void ObservePass(SwimmerBallInteraction actor, BallReleaseKind kind)
            {
                if (kind == BallReleaseKind.Pass && ball.LastReleaseSource == BallActionSource.Verification) passed = true;
            }
            ball.Released += ObservePass;
            try
            {
                if (shape == NumericalFormation.ThreeThree)
                {
                    await Until(() => ball.Owner != null && ball.Owner.GetComponent<SwimmerIdentity>().Team == offense.Team ||
                        !match.IsPlaying, 5f, "The restart produced no playable carrier.");
                    if (ball.Owner != null && match.IsPlaying)
                    {
                        var carrier = ball.Owner.GetComponent<SwimmerIdentity>();
                        before = defense.Defense(eligible[2], carrier).x;
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.T));
                        await Awaitable.NextFrameAsync();
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                        float deadline = Time.realtimeSinceStartup + 2.4f;
                        await Until(() => passed || Time.realtimeSinceStartup > deadline, 3f, "Pass observation timed out.");
                        if (passed)
                        {
                            await Advance(.45f);
                            after = defense.Defense(eligible[2], carrier).x;
                            await Capture("Numerical-" + shape + "-after-cross-pass");
                        }
                    }
                }
            }
            finally { ball.Released -= ObservePass; }
            camera.SetView(-1);
            return $"Physical exclusion followed by {shape} and compact defense. Count 6 on 5. " +
                $"Human W moved {Vector3.Distance(original, selected.Motor.Position):F2} m. " +
                $"Cross-pass release observed: {passed}. Sampled zone target shift {Mathf.Abs(after - before):F2} m.";
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    static void Aim(ArenaDeveloperCamera camera, Vector3 target, Vector3 offset, float fov)
    {
        var view = camera.viewpoints[2];
        view.position = target + offset;
        view.LookAt(target);
        camera.GetComponent<Camera>().fieldOfView = fov;
        camera.SetView(2);
    }

    static async Task Until(Func<bool> predicate, float seconds, string error)
    {
        float end = Time.realtimeSinceStartup + seconds;
        while (!predicate())
        {
            Check(Application.isPlaying && Time.realtimeSinceStartup < end, error);
            await Awaitable.NextFrameAsync();
        }
    }

    static async Task Advance(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        await Until(() => Time.realtimeSinceStartup >= end, seconds + 1f, "Frame advance timed out.");
    }

    static async Task Capture(string name)
    {
        await Awaitable.NextFrameAsync();
        await Awaitable.EndOfFrameAsync();
        Directory.CreateDirectory(Evidence);
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(Evidence + name + ".jpg", image.EncodeToJPG(86)); }
        finally { Object.Destroy(image); }
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}

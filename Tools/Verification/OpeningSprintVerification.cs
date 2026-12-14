using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class OpeningSprintVerification
{
    const string Evidence = "docs/Evidence/Milestone33A7B3/";
    const string Scratch = "Temp/OpeningSprintVerification/";

    public static async Task<string> QuickMatch()
    {
        var app = HubApplication.Instance;
        Require(Application.isPlaying && Find<HubView>() != null, "Start from the normal Boot entry.");
        var original = app.Progression;
        var hashes = Hashes();
        Directory.CreateDirectory(Scratch);
        var repository = new JsonProfileRepository(Path.Combine(Scratch, Guid.NewGuid().ToString("N") + ".json"));
        var isolated = new HubProgression(original.Catalog, repository, divisions: original.Divisions);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var touch = InputSystem.AddDevice<Touchscreen>();
        var log = new List<string>();
        Directory.CreateDirectory(Evidence);
        Directory.CreateDirectory(Scratch);
        app.UseVerificationProfile(isolated);
        try
        {
            app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == isolated, "isolated lobby");
            var hub = Find<HubView>();
            hub.Show("Tactics");
            await Click("TeamSprinter");
            string assigned = isolated.Snapshot.lineup[3];
            await Capture(Evidence + "Team-sprinter.png");
            await Click("Sprinter_" + assigned);
            Require(isolated.OpeningSprinterId == assigned, "Team assignment");
            Require(new HubProgression(original.Catalog, repository, divisions: original.Divisions).OpeningSprinterId == assigned,
                "Assignment survived profile serialization");
            log.Add("Team page selected a stable collection identity and reloaded it from the isolated profile.");
            hub.home.play.onClick.Invoke();
            await Click("Mode_quick");
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "saved production scene");
            var intro = Find<PreMatchPresentation>();
            await Until(() => intro != null && intro.Active, "active introduction");
            intro.SkipAll();
            var match = Find<PrototypeMatch>();
            var ball = Find<BallController>();
            var selection = Find<PlayerSelection>();
            var menu = Find<MatchMenuController>();
            var roster = Find<PrototypeRoster>();
            var record = Record("White", () => match.IsPeriodSprint, 13f);
            await Until(() => match.IsSprintRace, "Q1 whistle", 16);
            Require(match.SprintOff.HumanSprinter.CollectionDefinitionId == assigned, "production roster binding");
            await Capture(Evidence + "Opening-formation.png");
            KeyState(keyboard, Key.Escape);
            await Until(() => match.IsPaused, "pause during racing");
            KeyState(keyboard);
            await Click("Sprinter");
            Require(menu.Page == MatchMenuPage.Sprinter && !ButtonNamed("Apply").interactable, "No race assignment while paused");
            await Capture(Evidence + "Pause-sprinter.png");
            menu.Cancel();
            menu.Resume();
            var racer = match.SprintOff.HumanSprinter;
            var support = roster.FieldPlayers.First(p => p.IsFieldPlayer && p.Team == racer.Team && p != racer);
            var keeper = roster.Members.Single(p => !p.IsFieldPlayer && p.Team == racer.Team);
            var keeperStart = keeper.Motor.Position;
            var position = racer.Motor.Position;
            var supportStart = support.Motor.Position;
            var axis = Vector3.ProjectOnPlane(match.PeriodCenter - position, Vector3.up).normalized;
            float matchStart = match.Clock.Remaining;
            float shotStart = match.ShotClock.Remaining;
            await Seconds(.28f);
            float baseline = racer.Motor.Velocity.magnitude;
            Vector3 afterBaseline = racer.Motor.Position;
            Require(Vector3.Dot(afterBaseline - position, axis) > .25f, "No-input baseline advances");
            Require(match.Clock.Remaining == matchStart && match.ShotClock.Remaining == shotStart, "Both clocks wait for initial touch");
            KeyState(keyboard, Key.LeftShift, Key.A, Key.C);
            await Until(() => racer.Motor.Velocity.magnitude > baseline + .28f &&
                racer.GetComponent<SwimmerStamina>().Value < .99f, "held Shift takes effect in the physics step", 1.25f);
            await Seconds(.075f);
            float peak = racer.Motor.Velocity.magnitude;
            float stamina = racer.GetComponent<SwimmerStamina>().Value;
            float teammateStamina = support.GetComponent<SwimmerStamina>().Value;
            log.Add($"Q1 baseline sample {baseline:F2} m/s, held Sprint {peak:F2} m/s. Racer stamina {stamina:F3}, support {teammateStamina:F3}.");
            Require(selection.ActivePlayer == racer && selection.SwitchingLocked, "C is locked during automatic race");
            Require(Vector3.Distance(support.Motor.Position, supportStart) > .35f, "Support advances");
            Require(peak > baseline + .25f && stamina < .99f && teammateStamina > .999f, "Individual held-sprint acceleration and stamina");
            KeyState(keyboard, Key.D);
            await Until(() => !racer.GetComponent<SwimmerStamina>().IsSprinting, "Sprint effort ends on key release", .9f);
            Require(match.IsSprintRace && racer.Motor.Velocity.magnitude > .80f, "Release continues swimming during the race");
            Require(Vector3.Cross(racer.Motor.Position - position, axis).magnitude < .065f, "A and D cannot steer the opening lane");
            KeyState(keyboard);
            await Until(() => match.IsPlaying, "race releases controls at contact", 15);
            Require(!selection.SwitchingLocked, "Ordinary movement and selection restored");
            await Until(() => ball.Owner != null, "real ball acquisition", 12);
            Require(Vector3.Distance(keeperStart, keeper.Motor.Position) > .25f, "Keeper swims back toward the goal");
            log.Add($"Keeper moved {Vector3.Distance(keeperStart, keeper.Motor.Position):F2} m by acquisition.");
            log.Add($"Q1 first touch {match.SprintOff.FirstContact?.Team}, possession {ball.Owner.GetComponent<SwimmerIdentity>().Team}.");
            await record;
            await Capture(Evidence + "Opening-outcome.png");

            string next = PeriodSprintOff.AthleteKey(support);
            menu.OpenPause();
            await Click("Sprinter");
            string details = match.Rules.ActiveAthleteDetails(support);
            for (int i = 0; i < 6 && ButtonNamed("NextCandidate").GetComponentInChildren<TMPro.TMP_Text>().text != details; i++)
                await Click("NextCandidate");
            Require(ButtonNamed("NextCandidate").GetComponentInChildren<TMPro.TMP_Text>().text == details,
                "Can select an active teammate in pause menu");
            await Click("Apply");
            menu.Back();
            menu.Resume();
            Require(match.SprintOff.PreferredAthleteId == next && isolated.OpeningSprinterId == assigned, "Match override isolated from saved team preference");

            for (int quarter = 2; quarter <= 4; quarter++)
            {
                match.Clock.Tick(match.Clock.Remaining - .03f);
                await Until(() => match.Phase == MatchPhase.QuarterBreak || match.Phase == MatchPhase.HalfTime, "quarter ended", 4);
                match.ContinueMatch();
                var clip = Record(quarter == 2 ? "Blue" : quarter == 3 ? "Halftime" : "Contest",
                    () => match.IsPeriodSprint, 13f);
                await Until(() => match.IsSprintRace, "next-period whistle", 26);
                racer = match.SprintOff.HumanSprinter;
                Require(match.Clock.Quarter == quarter && PeriodSprintOff.AthleteKey(racer) == next, "Next-period identity");
                Require(match.EndsSwitched == (quarter >= 3), "Halftime side assignment");
                log.Add($"Q{quarter} reversal {match.EndsSwitched}, centerline {racer.Motor.Position.x:F3}, goal line end {racer.Motor.Position.z:F3}.");
                if (quarter == 2)
                {
                    var sprint = Object.FindObjectsByType<GameplayActionButton>().Single(b => b.Action == MobileMatchAction.Sprint);
                    var rt = (RectTransform)sprint.transform;
                    Vector2 point = RectTransformUtility.WorldToScreenPoint(null, rt.TransformPoint(rt.rect.center));
                    TouchState state = new TouchState { touchId = 2, position = point, phase = UnityEngine.InputSystem.TouchPhase.Began };
                    InputSystem.QueueStateEvent(touch, state);
                    await Seconds(.25f);
                    Require(Find<MobileMatchControls>().SprintHeld, "Input System touch reaches the actual Sprint button");
                    await Until(() => match.IsPlaying, "full sprint touch contact", 12);
                    state.phase = UnityEngine.InputSystem.TouchPhase.Ended;
                    InputSystem.QueueStateEvent(touch, state);
                    await Seconds(.10f);
                    Require(!Find<MobileMatchControls>().SprintHeld, "touch release clears sprint");
                }
                if (quarter == 3) await Capture(Evidence + "Halftime-opening.png");
                if (quarter == 4)
                {
                    float scale = Time.timeScale, fixedStep = Time.fixedDeltaTime;
                    await Seconds(.48f);
                    KeyState(keyboard, Key.LeftShift);
                    await Until(() => !match.IsSprintRace || match.SprintOff.CloseApproach, "contest approach", 12);
                    if (match.SprintOff.CloseApproach)
                    {
                        await Seconds(.16f);
                        float slowed = Time.timeScale;
                        if (slowed < scale)
                        {
                            menu.OpenPause();
                            Require(Time.timeScale == 0f && Time.fixedDeltaTime == fixedStep, "Slow-motion pause preserves fixed step");
                            await Seconds(.18f);
                            menu.Resume();
                            KeyState(keyboard, Key.LeftShift);
                            log.Add($"Close contest time scale {slowed:F3}, paused 0, resumed {Time.timeScale:F3}; fixed step {fixedStep:F3} s.");
                            await Capture(Evidence + "Close-contest.png");
                        }
                        while (match.IsSprintRace && (racer.Motor.Position - ball.PhysicsPosition).magnitude > 1.72f)
                            await Awaitable.NextFrameAsync();
                        KeyState(keyboard, Key.LeftShift, Key.B);
                    }
                    await Until(() => !match.IsSprintRace, "contest unlock", 10f);
                    KeyState(keyboard);
                    await Seconds(1.25f);
                    Require(Mathf.Approximately(Time.timeScale, scale) && Time.fixedDeltaTime == fixedStep,
                        "Normal simulation settings restored after opening");
                    log.Add($"Q4 successful backward releases {match.SprintOff.BackwardReleases}; final scale {Time.timeScale:F3}.");
                    if (match.SprintOff.LastBackwardReleaser != null)
                        log.Add($"Last opening release by {match.SprintOff.LastBackwardReleaser.Team}, outlet " +
                            $"{match.SprintOff.LastBackwardTarget?.PlayerId ?? "open water"}, launch {match.SprintOff.LastBackwardVelocity} m/s.");
                }
                await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "next-period recovery", 24);
                log.Add($"Q{quarter} first possession {ball.Owner?.GetComponent<SwimmerIdentity>().Team}.");
                await clip;
            }
            return string.Join(Environment.NewLine, log);
        }
        finally
        {
            File.WriteAllLines(Evidence + "Opening-telemetry.txt", log);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(touch);
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            await Until(() => !app.Busy, "return to lobby");
            if (Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original, "original lobby restored");
            Require(Hashes() == hashes, "Real profile and backup hash equality");
        }
    }

    public static async Task<string> ContactLab()
    {
        var app = HubApplication.Instance;
        var original = app.Progression;
        var hashes = Hashes();
        var isolated = new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions);
        var log = new List<string>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        app.UseVerificationProfile(isolated);
        try
        {
            Find<HubView>().home.play.onClick.Invoke();
            await Click("Mode_quick");
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "production arena");
            var intro = Find<PreMatchPresentation>();
            await Until(() => intro.Active, "presentation active");
            intro.SkipAll();
            var match = Find<PrototypeMatch>();
            var ball = Find<BallController>();
            var roster = Find<PrototypeRoster>();
            await Until(() => match.IsSprintRace && ball.CanCollect, "center release", 17);
            var human = match.SprintOff.HumanSprinter;
            var opponent = match.SprintOff.Sprinter(human.Team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue);
            Vector3 forward = Vector3.ProjectOnPlane(ball.PhysicsPosition - human.Motor.Position, Vector3.up).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            Vector3 center = ball.PhysicsPosition;
            center.y = human.Motor.Position.y;
            human.Motor.ResetPose(center - forward * 1.92f, Quaternion.LookRotation(forward));
            opponent.Motor.ResetPose(center + forward * 3.25f, Quaternion.LookRotation(-forward));
            var outlet = roster.FieldPlayers.First(p => p.Team == human.Team && p != human &&
                Vector3.Dot(p.Motor.Position - center, side) > 2.5f);
            outlet.Motor.ResetPose(center - forward * 2.9f + side * 3.3f, Quaternion.LookRotation(-side));
            var contest = Record("Staged-contest", () => match.IsPeriodSprint, 7f);
            await Until(() => Vector3.Distance(human.Motor.Position, ball.PhysicsPosition) < 2.00f, "reachable approach");
            KeyState(keyboard, Key.B);
            await Awaitable.NextFrameAsync();
            KeyState(keyboard);
            await Until(() => !match.IsSprintRace, "physical contact unlocked control", 5);
            int released = match.SprintOff.BackwardReleases;
            if (ball.Owner == human.Interaction && released == 0)
            {
                KeyState(keyboard, Key.B);
                await Seconds(.07f);
                KeyState(keyboard);
            }
            await Until(() => match.SprintOff.BackwardReleases > 0 || !match.SprintOff.RecentContact, "quick-release window", 4);
            released = match.SprintOff.BackwardReleases;
            log.Add($"Staged approach. Physical touch {match.SprintOff.FirstPhysicalTouch?.Team}; control contact {match.SprintOff.FirstContact?.Team}; " +
                $"backward releases {released}; ball {ball.State}; last release {ball.LastReleaser?.GetComponent<SwimmerIdentity>().Team} ({ball.LastReleaseSource}).");
            if (released > 0)
            {
                var intended = ball.IntendedReceiver;
                log.Add($"Launch origin {ball.ShotOrigin}, velocity {match.SprintOff.LastBackwardVelocity}, " +
                    $"receiver {intended?.GetComponent<SwimmerIdentity>().PlayerId ?? "open water"}.");
                float recoveryUntil = Time.time + 2.4f;
                await Until(() => ball.Owner != null || Time.time >= recoveryUntil, "wet-release recovery interval", 5);
                log.Add(ball.Owner == null ? "The redirected ball remained loose through the recovery interval." :
                    $"Recovery by {ball.Owner.GetComponent<SwimmerIdentity>().PlayerId}, intended receiver {ball.Owner == intended}.");
            }
            await contest;

            match.RestartMatch();
            await Until(() => match.IsSprintRace && ball.CanCollect, "opponent opening release", 18);
            human = match.SprintOff.HumanSprinter;
            opponent = match.SprintOff.Sprinter(human.Team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue);
            human.Motor.ResetPose(center - forward * 3.22f, Quaternion.LookRotation(forward));
            opponent.Motor.ResetPose(center + forward * 1.80f, Quaternion.LookRotation(-forward));
            await Until(() => match.IsPlaying, "opponent reaches the ball", 10);
            await Until(() => match.SprintOff.BackwardReleases > 0 || !match.SprintOff.RecentContact,
                "opponent release window finished", 5);
            log.Add($"Opponent pressure trial. First touch {match.SprintOff.FirstPhysicalTouch?.Team}; " +
                $"backward release {match.SprintOff.LastBackwardReleaser?.Team}; command {ball.LastReleaseSource}.");

            match.RestartMatch();
            var unavailable = match.SprintOff.HumanSprinter;
            typeof(SwimmerIdentity).GetProperty(nameof(SwimmerIdentity.ExclusionRemaining)).SetValue(unavailable, 18f);
            await Until(() => match.SprintOff.HumanSprinter != unavailable, "fallback for unavailable preference");
            Require(match.SprintOff.HumanSprinter != null && match.SprintOff.HumanSprinter.EligibleForPlay, "eligible fallback");
            log.Add($"Unavailable {unavailable.PlayerId} resolved to {match.SprintOff.HumanSprinter.PlayerId}.");

            match.RestartMatch();
            RefereeDecision? decision = null;
            match.Rules.Decided += ruling => decision = ruling.Decision;
            await Until(() => match.IsSprintRace, "new race whistle", 19);
            ball.GetComponent<Rigidbody>().position += forward * .85f;
            await Until(() => decision.HasValue, "unfair release called by referee", 4);
            Require(decision == RefereeDecision.NeutralThrow && !match.ShotClock.PossessionTeam.HasValue, "neutral restart");
            await Until(() => match.IsPlaying, "neutral ball returned to halfway", 6);
            log.Add("An experimentally offset release triggered the referee's neutral restart with no team awarded possession.");

            match.RestartMatch();
            decision = null;
            await Until(() => match.IsSprintRace && ball.CanCollect, "race for interference trial", 20);
            human = match.SprintOff.HumanSprinter;
            opponent = match.SprintOff.Sprinter(human.Team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue);
            human.Motor.ResetPose(center - forward * 3.8f, Quaternion.LookRotation(forward));
            opponent.Motor.ResetPose(center - forward * 2.44f, Quaternion.LookRotation(-forward));
            KeyState(keyboard, Key.H);
            await Seconds(.42f);
            KeyState(keyboard);
            log.Add($"Deliberate close-contact challenge produced {decision?.ToString() ?? "no whistle"}; current phase {match.Phase}.");
            if (decision is RefereeDecision.Exclusion or RefereeDecision.Ordinary)
            {
                await Until(() => match.Phase == MatchPhase.FreeThrowReady || match.IsPlaying, "existing free throw ready", 12);
                log.Add($"Restart resolved in {match.Phase} with {match.ShotClock.PossessionTeam} awarded.");
            }
            match.RestartMatch();
            await Until(() => match.IsSprintRace && ball.CanCollect, "special-camera exit trial", 20);
            human = match.SprintOff.HumanSprinter;
            opponent = match.SprintOff.Sprinter(human.Team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue);
            human.Motor.ResetPose(center - forward * 2.85f, Quaternion.LookRotation(forward));
            opponent.Motor.ResetPose(center + forward * 2.80f, Quaternion.LookRotation(-forward));
            float fixedStep = Time.fixedDeltaTime;
            await Until(() => match.SprintOff.SimulationFactor < .95f, "special camera and time dilation active", 3);
            app.ReturnToLobby(true);
            await Until(() => SceneManager.GetActiveScene().name == "MainLobby", "exit during slow-motion camera");
            Require(Time.timeScale == 1f && Time.fixedDeltaTime == fixedStep, "Exit restores exact simulation settings");
            log.Add("Exiting during the close-camera slow-motion window restored normal time and the original physics step.");
            return string.Join(Environment.NewLine, log);
        }
        finally
        {
            File.WriteAllLines(Evidence + "Contact-lab.txt", log);
            InputSystem.RemoveDevice(keyboard);
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            await Until(() => !app.Busy, "lobby after contact lab");
            if (Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original, "original lobby restored");
            Require(Hashes() == hashes, "Real profile and backup hash equality");
        }
    }

    public static async Task<string> Performance()
    {
        var app = HubApplication.Instance;
        var original = app.Progression;
        var hashes = Hashes();
        var isolated = new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions);
        var log = new List<string>();
        app.UseVerificationProfile(isolated);
        try
        {
            Find<HubView>().home.play.onClick.Invoke();
            await Click("Mode_quick");
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "production arena");
            var intro = Find<PreMatchPresentation>();
            await Until(() => intro.Active, "intro");
            await Until(() => intro.Stage == PreMatchStage.Warmup, "natural warm-up for performance sample", 105);
            await Seconds(.85f);
            log.Add(await Measure("Warm-up", intro.WarmupAthletes));
            intro.SkipAll();
            var match = Find<PrototypeMatch>();
            await Until(() => !intro.Active && intro.PracticeBallCount == 0, "warm-up skip clears presentation balls");
            await Until(() => Find<ToduStudios.WaterPolo.WaterVisuals.PoolsideReserveBenches>().Count == 16, "warm-up skip restores reserve seats");
            log.Add("Warm-up skip cleared practice balls and restored sixteen reserve seats.");
            await Until(() => match.IsSprintRace, "race", 20);
            log.Add(await Measure("Race", 14));
            await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "live", 16);
            await Seconds(1.6f);
            log.Add(await Measure("Live", 14));
            return string.Join(Environment.NewLine, log);
        }
        finally
        {
            File.WriteAllLines(Evidence + "Editor-performance.txt", log);
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            await Until(() => !app.Busy, "return to lobby after performance sample");
            if (Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original, "original lobby restored");
            Require(Hashes() == hashes, "Real profile and backup hash equality");
        }
    }

    public static async Task<string> GameplaySmoke()
    {
        var app = HubApplication.Instance;
        var original = app.Progression;
        var hashes = Hashes();
        var isolated = new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions);
        var log = new List<string>();
        app.UseVerificationProfile(isolated);
        try
        {
            Find<HubView>().home.play.onClick.Invoke();
            await Click("Mode_quick");
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "arena");
            var intro = Find<PreMatchPresentation>();
            await Until(() => intro.Active, "intro");
            intro.SkipAll();
            var match = Find<PrototypeMatch>();
            await Until(() => match.IsSprintRace, "production race", 18);
            var cue = Find<SprintBallReleaseVisual>();
            var field = typeof(SprintBallReleaseVisual).GetField("blueCue",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            Require(!((Transform)field.GetValue(cue)).gameObject.activeSelf, "One visual selection ring for the human");
            await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "opening resolves", 15);
            float scale = Time.timeScale;
            float step = Time.fixedDeltaTime;
            var ball = Find<BallController>();
            var select = Find<PlayerSelection>();
            var roster = Find<PrototypeRoster>();
            var human = roster.FieldPlayers.First(p => p.Team == select.HumanTeam);
            var goal = Object.FindObjectsByType<GoalMouth>().Single(net => net.ScoringTeam == human.Team);
            foreach (var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled = false;
            var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(p => p.DefendedGoal == goal);
            keeper.enabled = false;
            Vector3 shot = goal.transform.position - goal.transform.forward * 4.1f;
            shot.y = human.Motor.Position.y;
            keeper.Identity.Motor.ResetPose(shot + goal.transform.right * 3.8f, Quaternion.LookRotation(-goal.transform.forward));
            human.Motor.ResetPose(shot, Quaternion.LookRotation(goal.transform.forward));
            ball.ResetForRestart(shot + goal.transform.forward * .62f);
            select.Select(human);
            await Until(() => ball.Owner == human.Interaction, "staged shooter gains the physical ball");
            Require(human.Interaction.TryShoot(15f), "ordinary shot accepted");
            var replay = match.GoalPresentation;
            await Until(() => replay.Active, "physical goal and celebration", 10);
            await Until(() => replay.Phase == GoalPresentationPhase.Broadcast, "advancing broadcast replay", 12);
            float replayTime = replay.PlaybackTime;
            await Until(() => replay.PlaybackTime > replayTime + .10f, "recorded replay advances", 4);
            replay.SkipAll();
            await Until(() => match.IsCentreRestart, "normal post-goal centre restart", 12);
            Require(match.SprintOff.Starts == 1 && Time.timeScale == scale && Time.fixedDeltaTime == step,
                "Replay and goal restart preserve simulation and sprint state");
            log.Add("Ordinary shot, goal celebration, advancing replay and centre restart passed. Scale and physics step restored.");
            app.ReturnToLobby(true);
            await Until(() => Find<HubView>()?.Page == "Lobby", "return to lobby");
            Find<HubView>().Show("Tactics");
            await Click("OpenAthleteStudio");
            await Click("OpenPracticePool");
            await Until(() => SceneManager.GetActiveScene().name == "PracticePool" && Find<PracticePoolController>() != null,
                "production Studio to Practice Pool");
            await Until(() => ButtonNamed("PracticeMode") != null, "Practice Pool controls");
            Require(Find<PrototypeMatch>().IsPractice && Find<BallController>() == null, "Free Swim begins without the practice ball");
            await Click("PracticeMode");
            Require(Find<BallController>() != null, "Ball Handling activates the usual competition ball");
            log.Add("Team to Athlete Studio to Practice Pool passed through Free Swim and Ball Handling.");
            return string.Join(Environment.NewLine, log);
        }
        finally
        {
            File.WriteAllLines(Evidence + "Gameplay-smoke.txt", log);
            if (SceneManager.GetActiveScene().name != "MainLobby") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            await Until(() => !app.Busy, "return to lobby after smoke");
            if (Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original, "original lobby restored");
            Require(Hashes() == hashes, "Real profile and backup hash equality");
        }
    }

    static async Task<string> Measure(string name, int swimmers)
    {
        var durations = new float[36];
        long draws = 0, triangles = 0, allocation = 0;
        using var gc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 1);
        for (int i = 0; i < durations.Length; i++)
        {
            await Awaitable.NextFrameAsync();
            durations[i] = Time.unscaledDeltaTime * 1000f;
            draws += UnityStats.drawCalls;
            triangles += UnityStats.triangles;
            if (gc.Valid) allocation += gc.LastValue;
        }
        Array.Sort(durations);
        int cameras = Object.FindObjectsByType<Camera>().Count(camera => camera.isActiveAndEnabled);
        return $"{name}, {Screen.width}x{Screen.height}, {swimmers} swimmers, {cameras} active camera(s). " +
            $"{durations[18]:F2} ms median, {durations[34]:F2} ms p95, {draws / durations.Length} draws, " +
            $"{triangles / durations.Length} triangles and {allocation / durations.Length} B GC per frame. Editor only.";
    }

    public static async Task<string> Warmup()
    {
        var app = HubApplication.Instance;
        var original = app.Progression;
        var hashes = Hashes();
        var isolated = new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions);
        var log = new List<string>();
        app.UseVerificationProfile(isolated);
        try
        {
            Find<HubView>().home.play.onClick.Invoke();
            await Click("Mode_quick");
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "saved production arena");
            var intro = Find<PreMatchPresentation>();
            var seats = Find<ToduStudios.WaterPolo.WaterVisuals.PoolsideReserveBenches>();
            await Until(() => intro.Active, "Introduction started");
            log.Add($"Starting cast {intro.CastCount}, live slots {Find<PrototypeRoster>().Members.Count}.");
            await Until(() => intro.Stage == PreMatchStage.PoolEntry, "natural entry stage", 75);
            var entry = Record("Entry", () => intro.Stage == PreMatchStage.PoolEntry, 15f);
            await Until(() => intro.Stage == PreMatchStage.Warmup, "warm-up reached", 30);
            log.Add($"Entry contacts starters {intro.PoolEntryContacts}, reserves {intro.ReserveEntryContacts}. Warm-up athletes {intro.WarmupAthletes}, balls {intro.PracticeBallCount}.");
            Require(intro.WarmupAthletes == 30, "Both full warm-up rosters");
            Require(intro.ReserveEntryContacts >= 14, "Reserve entry continuity");
            var warm = Record("Warmup", () => intro.Stage == PreMatchStage.Warmup, 17f);
            await Capture(Evidence + "Warmup-overview.png");
            await Until(() => intro.CurrentShot == "Reserve passing pair", "reserve cutaway", 10);
            await Capture(Evidence + "Reserve-passing.png");
            await Until(() => intro.CurrentShot == "Opposition freestyle", "opposition cutaway", 11);
            await Capture(Evidence + "Opposition-warmup.png");
            await Until(() => intro.StageElapsed >= 15f, "advancing drills", 12);
            log.Add($"Warm-up total passes {intro.WarmupPasses}, catches {intro.WarmupCatches}; reserve pair passes {intro.ReserveWarmupPasses}, catches {intro.ReserveWarmupCatches}.");
            await entry;
            await warm;
            await Until(() => intro.Stage == PreMatchStage.HumanFormation, "starting seven showcase", 20);
            await Until(() => seats.Count == 16, "Both reserve benches reseated");
            log.Add($"Eight per team seated. Reserve keepers {seats.Members.Count(member => member.Goalkeeper)}.");
            await Until(() => !intro.Active, "complete unskipped introduction", 46);
            Require(Object.FindObjectsByType<BallController>().Length == 1, "only the competition ball remains");
            Require(Find<PrototypeRoster>().Members.Count == 14, "fourteen live athletes after warm-up");
            log.Add($"Full intro completed. Reserve bench controller {seats != null}; one competition ball and fourteen active slots.");
            return string.Join(Environment.NewLine, log);
        }
        finally
        {
            File.WriteAllLines(Evidence + "Warmup-telemetry.txt", log);
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            await Until(() => !app.Busy, "return to lobby after intro");
            if (Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original, "original lobby restored");
            Require(Hashes() == hashes, "Real profile and backup hash equality");
        }
    }

    static async Task Record(string name, Func<bool> active, float limit)
    {
        string directory = Path.Combine(Scratch, name);
        Directory.CreateDirectory(directory);
        float start = Time.unscaledTime;
        float tail = float.PositiveInfinity;
        int frame = 0;
        while (Time.unscaledTime - start < limit && Time.unscaledTime < tail)
        {
            if (!active() && float.IsPositiveInfinity(tail)) tail = Time.unscaledTime + .85f;
            ScreenCapture.CaptureScreenshot(Path.Combine(directory, $"{frame++:0000}.png"));
            await Seconds(.1f);
        }
        File.WriteAllText(Path.Combine(directory, "count.txt"), frame.ToString());
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static Button ButtonNamed(string name) => Object.FindObjectsByType<Button>().FirstOrDefault(button => button.name == name);
    static async Task Click(string name)
    {
        await Until(() => ButtonNamed(name) != null, name);
        ButtonNamed(name).onClick.Invoke();
        await Awaitable.NextFrameAsync();
    }
    static void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static void KeyState(Keyboard keyboard, params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    static Task Seconds(float time)
    {
        float end = Time.unscaledTime + time;
        return Until(() => Time.unscaledTime >= end, "advancing frames", time + 4);
    }

    static async Task Until(Func<bool> condition, string label, float seconds = 8)
    {
        double deadline = EditorApplication.timeSinceStartup + seconds;
        while (!condition())
        {
            Require(EditorApplication.timeSinceStartup < deadline, label);
            await Awaitable.NextFrameAsync();
        }
    }
    static async Task Capture(string path)
    {
        ScreenCapture.CaptureScreenshot(path);
        await Awaitable.NextFrameAsync();
        await Awaitable.NextFrameAsync();
    }
    static string Hashes() => string.Join(" ", new[] { HubApplication.SavePath, HubApplication.SavePath + ".bak" }
        .Select(path => File.Exists(path) ? Convert.ToBase64String(SHA256.Create().ComputeHash(File.ReadAllBytes(path))) : "absent"));

    sealed class MemoryProfile : IProfileRepository
    {
        private string content;
        public LocalProfile Load() => content == null ? null : LocalProfileCodec.FromJson(content);
        public void Save(LocalProfile profile) => content = JsonUtility.ToJson(profile);
    }
}

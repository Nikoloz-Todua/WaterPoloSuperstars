using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Profiling;
using Object = UnityEngine.Object;

public static class DefensivePressureVerification
{
    const string Evidence = "docs/Evidence/Milestone33A5E1/";
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    public static Task<string> Before() => Run("Before");
    public static Task<string> After() => Run("After");
    public static Task<string> AtThirty() => Run("After-30");
    public static Task<string> LiveChallenges() => Run("Live-Challenges", true, true);
    public static Task<string> SustainedChallenges() => Run("Sustained-Challenges", true);

    static async Task<string> Run(string name, bool motorTrial = false, bool film = false)
    {
        var app = HubApplication.Instance;
        var original = app.Progression;
        using var sha = SHA256.Create();
        string Hash() => string.Join(" ", new[] { HubApplication.SavePath, HubApplication.SavePath + ".bak" }
            .Select(path => File.Exists(path) ? BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))) : "absent"));
        string originalHash = Hash();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var background = InputSystem.settings.backgroundBehavior;
        var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
        int cap = Application.targetFrameRate;
        int sync = QualitySettings.vSyncCount;
        Directory.CreateDirectory(Evidence);
        try
        {
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = name == "After-30" ? 30 : 60;
            app.UseVerificationProfile(new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions));
            var hub = Find<HubView>();
            hub.home.play.onClick.Invoke();
            await Until(() => hub.Page == "Play");
            Object.FindObjectsByType<Button>().Single(b => b.name == "Mode_quick").onClick.Invoke();
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena");
            var intro = Find<PreMatchPresentation>();
            await Until(() => intro.Active);
            intro.SkipAll();
            var match = Find<PrototypeMatch>();
            await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession);
            var ball = Find<BallController>();
            var selection = Find<PlayerSelection>();
            var roster = Find<PrototypeRoster>();
            var teams = Object.FindObjectsByType<PrototypeTeamTactics>();
            if (roster.Members.Count != 14 || Object.FindObjectsByType<BallController>().Length != 1)
                throw new InvalidOperationException("Quick Match should have fourteen starters and one ball.");
            var offense = teams.Single(t => t.Team == selection.HumanTeam);
            var defense = teams.Single(t => t.Team != selection.HumanTeam);
            defense.SetDefense(DefenseStrategy.Press);
            var carrier = roster.FieldPlayers.First(p => p.Team == offense.Team && p.FieldPosition == FieldPositionRole.LeftWing);
            var defender = roster.FieldPlayers.First(p => p.Team == defense.Team && p.FieldPosition == FieldPositionRole.LeftWing);
            var enemies = roster.FieldPlayers.Where(p => p.Team == defense.Team).Select(p => p.GetComponent<SwimmerSteal>()).ToArray();
            var goal = offense.AttackingGoal.transform;
            var events = new List<string>();
            SwimmerIdentity offendingPlayer = null;
            float clockAtFoul = 0f, possessionAtFoul = 0f;
            Vector3 markAtFoul = default, otherAtFoul = default;
            SwimmerIdentity offBall = roster.FieldPlayers.First(p => p.Team == offense.Team && p != carrier);
            match.Rules.Decided += e =>
            {
                events.Add(FormattableString.Invariant($"{Time.time:F2},{e.Decision},{e.Player?.Team},{e.Player?.CapNumber},{e.Contact}"));
                if (e.Contact != IllegalContact.PerimeterContact || !match.Rules.HumanRestart) return;
                offendingPlayer = e.Player;
                clockAtFoul = match.Clock.Remaining;
                possessionAtFoul = match.ShotClock.Remaining;
                markAtFoul = offendingPlayer.Motor.Position;
                otherAtFoul = offBall.Motor.Position;
            };
            var restartTrace = new List<string>();
            ball.Released += (from, kind) => restartTrace.Add(
                FormattableString.Invariant($"{Time.time:F2},{from.GetComponent<SwimmerIdentity>().Team},{kind},{ball.LastReleaseSource},{match.Phase}"));
            var rows = new List<string> { "trial,seconds,phase,owner,carrier_gap,dribble,nearest_behaviour,attempts,successes,dislodged,shot_sequence,dt_ms" };
            int attempts = 0, successes = 0, dislodged = 0;
            var phases = new Dictionary<MatchPhase, double>();
            var frames = new List<float>();
            int sessions = 0, goals = 0;
            using var ai = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "WaterPolo.DefensiveRead", 1);
            using var rules = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "WaterPolo.TackleReview", 1);
            using var physics = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "WaterPolo.SwimmerContact", 1);
            using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            var perf = new List<string> { "frame,dt_ms,defensive_read_ns,referee_ns,swimmer_contact_ns,allocated_bytes" };
            match.GoalConfirmed += _ => goals++;
            for (int trial = 0; trial < 6 && match.IsPlaying; trial++)
            {
                if (motorTrial)
                {
                    carrier = roster.FieldPlayers.First(p => p.Team == offense.Team &&
                        p.FieldPosition == (trial == 4 ? FieldPositionRole.CentreForward : FieldPositionRole.LeftWing));
                    defender = roster.FieldPlayers.First(p => p.Team == defense.Team &&
                        p.FieldPosition == (trial == 4 ? FieldPositionRole.CentreBack : FieldPositionRole.LeftWing));
                }
                Vector3 point = goal.position - goal.forward * (trial >= 4 ? 10f : 8f) + goal.right * 3.5f;
                if (motorTrial && trial == 4) point = goal.position - goal.forward * 4.5f;
                if (trial < 5)
                {
                    int lane = 0;
                    foreach (var p in roster.FieldPlayers.Where(p => p != carrier && p != defender))
                    {
                        p.Motor.ResetPose(goal.position - goal.forward * (12f + lane / 2) + goal.right * (lane++ % 2 == 0 ? -5.8f : 6.8f),
                            Quaternion.LookRotation(goal.forward));
                    }
                    carrier.Motor.ResetPose(point, Quaternion.LookRotation(trial == 1 ? goal.right : goal.forward));
                    float openingGap = motorTrial ? trial is 1 or 2 or 3 ? 4.3f : 2.2f : 2.7f;
                    defender.Motor.ResetPose(point + goal.forward * openingGap +
                        goal.right * (motorTrial && trial is 1 or 3 ? .45f : 0f), Quaternion.LookRotation(-goal.forward));
                    selection.Select(carrier);
                    ball.ResetForRestart(point + goal.forward * .4f);
                    if (!carrier.Interaction.TryCollect()) throw new InvalidOperationException("Could not stage physical pickup.");
                    sessions++;
                }
                var swim = carrier.GetComponent<SwimmerInput>();
                var seen = enemies.Select(s => s.NextAttemptAt).ToArray();
                var results = enemies.Select(s => s.LastResult).ToArray();
                float start = Time.time;
                float sample = 0f;
                bool restart = false;
                bool captured = false;
                int frameIndex = 0;
                int restartInputFrames = 0;
                int restartFrame = -1;
                var previousBallOwner = ball.Owner;
                while (Time.time - start < (trial == 5 ? 25f : 6f))
                {
                    bool ready = match.Phase == MatchPhase.FreeThrowReady && match.Rules.HumanRestart;
                    if (ready && !captured && name != "After-30")
                    {
                        captured = true;
                        await Awaitable.EndOfFrameAsync();
                        var frame = ScreenCapture.CaptureScreenshotAsTexture();
                        File.WriteAllBytes(Evidence + $"{name}-Natural-Restart-{trial}.jpg", frame.EncodeToJPG(88));
                        Object.Destroy(frame);
                        if (offendingPlayer != null)
                        {
                            restartTrace.Add(FormattableString.Invariant(
                                $"{Time.time:F2},Ready: period {clockAtFoul:F2}/{match.Clock.Remaining:F2}; possession {possessionAtFoul:F2}/{match.ShotClock.Remaining:F2}; offender moved {Vector3.Distance(markAtFoul, offendingPlayer.Motor.Position):F2}m; defender clearance {Vector3.Distance(match.Rules.Taker.Motor.Position, offendingPlayer.Motor.Position):F2}m; teammate moved {Vector3.Distance(otherAtFoul, offBall.Motor.Position):F2}m; offender personal fouls {offendingPlayer.PersonalFouls}."));
                        }
                    }
                    float age = Time.time - start;
                    if (motorTrial && trial < 5 && selection.ActivePlayer == carrier)
                    {
                        bool driving = match.IsPlaying && ball.Owner == carrier.Interaction && age is > .23f and < 2.85f && trial != 0;
                        swim.enabled = !driving;
                        if (driving)
                        {
                            Vector3 direction = (goal.forward + (trial == 3 ? goal.right * .65f : Vector3.zero)).normalized;
                            carrier.Motor.SetMoveInput(new Vector2(direction.x, direction.z), usePossessionFacing: true);
                            carrier.GetComponent<SwimmerStamina>().RequestSprint(trial == 2);
                        }
                    }
                    if (ready && !restart && (!motorTrial || restartFrame < 0))
                    {
                        restart = true;
                        restartInputFrames = 3;
                        restartFrame = frameIndex;
                    }
                    Key[] keys = ready && restartInputFrames-- > 0 ? new[] { Key.B } :
                        ready ? Array.Empty<Key>() :
                        trial == 2 && age < 2.8f ? new[] { Key.W, Key.LeftShift } :
                        trial == 3 && age < 2.8f ? new[] { Key.W } :
                        trial == 4 && age < 2.5f ? new[] { Key.J } : Array.Empty<Key>();
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
                    await Awaitable.NextFrameAsync();
                    if (offendingPlayer != null && match.IsPlaying && ball.LastReleaseSource == BallActionSource.HumanInput &&
                        restart)
                    {
                        restartTrace.Add(FormattableString.Invariant($"{Time.time:F2},Human release returned to play."));
                        offendingPlayer = null;
                    }
                    if (previousBallOwner != ball.Owner && ball.Owner != null) sessions++;
                    previousBallOwner = ball.Owner;
                    phases.TryGetValue(match.Phase, out double elapsed);
                    phases[match.Phase] = elapsed + Time.deltaTime;
                    frames.Add(Time.unscaledDeltaTime * 1000f);
                    perf.Add(FormattableString.Invariant($"{Time.frameCount},{Time.unscaledDeltaTime * 1000f:F2},{Read(ai)},{Read(rules)},{Read(physics)},{Read(gc)}"));
                    for (int i = 0; i < enemies.Length; i++)
                    {
                        var steal = enemies[i];
                        if (steal.NextAttemptAt > seen[i]) { attempts++; results[i] = StealResult.Unavailable; }
                        seen[i] = steal.NextAttemptAt;
                        if (steal.LastResult != results[i])
                        {
                            if (steal.LastResult == StealResult.Success) successes++;
                            if (steal.LastResult == StealResult.Dislodged) dislodged++;
                            results[i] = steal.LastResult;
                        }
                    }
                    if (age < sample) continue;
                    sample += .1f;
                    if (film && trial < 5)
                    {
                        await Awaitable.EndOfFrameAsync();
                        var frame = ScreenCapture.CaptureScreenshotAsTexture();
                        string folder = Path.Combine("Library", "WpsDefenseFrames", trial.ToString());
                        Directory.CreateDirectory(folder);
                        File.WriteAllBytes(Path.Combine(folder, $"{frameIndex++:D3}.jpg"), frame.EncodeToJPG(82));
                        Object.Destroy(frame);
                    }
                    var nearest = roster.FieldPlayers.Where(p => p.Team != carrier.Team)
                        .OrderBy(p => (p.Motor.Position - carrier.Motor.Position).sqrMagnitude).First();
                    rows.Add(FormattableString.Invariant($"{trial},{age:F2},{match.Phase},{ball.Owner?.GetComponent<SwimmerIdentity>().Team},{Vector3.Distance(nearest.Motor.Position, carrier.Motor.Position):F2},{ball.IsDribbling},{nearest.GetComponent<PrototypeSwimmerAI>().Behaviour},{attempts},{successes},{dislodged},{ball.ShotSequence},{Time.unscaledDeltaTime * 1000:F2}"));
                }
                if (!swim.enabled && selection.ActivePlayer == carrier) swim.enabled = true;
            }
            File.WriteAllLines(Evidence + name + "-samples.csv", rows);
            File.WriteAllLines(Evidence + name + "-decisions.csv", new[] { "time,decision,team,cap,contact" }.Concat(events));
            File.WriteAllLines(Evidence + name + "-performance.csv", perf);
            File.WriteAllLines(Evidence + name + "-release-trace.txt", restartTrace);
            frames.Sort();
            var summary = new List<string>
            {
                $"{name}: {rows.Count - 1} advancing samples, {attempts} reach attempts, {successes} steals, {dislodged} dislodgements, {events.Count} referee events.",
                $"Owner gains (including staged pickups) {sessions}; goals {goals}; shot sequence {ball.ShotSequence}.",
                $"Frame median {frames[frames.Count / 2]:F2} ms, p95 {frames[(int)(frames.Count * .95f)]:F2} ms."
            };
            foreach (var phase in phases) summary.Add($"{phase.Key}: {phase.Value:F2} s");
            foreach (var property in new[] { "PerimeterContactReviews", "PerimeterHeldBallReviews", "PerimeterAdvantageContinuations", "DeferredPenaltyReviews" })
                summary.Add($"{property}: {typeof(MatchRules).GetProperty(property)?.GetValue(match.Rules) ?? "unavailable"}");
            File.WriteAllLines(Evidence + name + "-summary.txt", summary);
            return string.Join("\n", summary);
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
            Application.targetFrameRate = cap;
            QualitySettings.vSyncCount = sync;
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena") app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
            if (SceneManager.GetActiveScene().name == "MainLobby" && Find<HubView>()?.Service != original) app.OpenLobby();
            await Until(() => Find<HubView>()?.Service == original);
            if (Hash() != originalHash) throw new InvalidOperationException("Real profile or backup changed.");
        }
    }

    static long Read(ProfilerRecorder recorder) => recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1;

    static async Task Until(Func<bool> condition)
    {
        float end = Time.realtimeSinceStartup + 20f;
        while (!condition())
        {
            if (Time.realtimeSinceStartup > end) throw new TimeoutException("Production Quick Match transition did not advance.");
            await Awaitable.NextFrameAsync();
        }
    }

    sealed class MemoryProfile : IProfileRepository
    {
        public LocalProfile Load() => null;
        public void Save(LocalProfile profile) { }
    }
}


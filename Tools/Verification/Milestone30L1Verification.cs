using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;
using Object = UnityEngine.Object;

public static class Milestone30L1Verification
{
    const string Evidence = "docs/Evidence/Milestone30L1";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    public static async Task<string> ExclusionExchange()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterExclusion", 25f, "Start the active exclusion fixture.");
        var match = Find<PrototypeMatch>();
        var rules = match.Rules;
        var selection = Find<PlayerSelection>();
        var outgoing = selection.ActivePlayer;
        var benches = Find<PoolsideReserveBenches>();
        string outgoingId = Id(outgoing);
        int admissions = 0;
        void Admitted(SwimmerIdentity slot, string before, string after) { if (slot == outgoing) admissions++; }
        rules.SubstitutionCompleted += Admitted;
        try
        {
            await Tap(Key.G);
            await Until(() => rules.CoachOffer is { Reason: SubstitutionReason.Exclusion }, 6f, "Evaluated hold and assisted offer.");
            var receipt = outgoing.ActiveExclusion;
            Check(receipt.AthleteId == outgoingId && receipt.PersonalFouls == 1 && !outgoing.EligibleForPlay, "Exclusion identity and disciplinary receipt.");
            await Capture("01-exclusion-offer");
            float sanction = receipt.Remaining;
            float period = match.Clock.Remaining;
            match.SetPaused(true);
            await Wait(.25f);
            Check(sanction == receipt.Remaining && period == match.Clock.Remaining, "Exclusion and period stop while paused.");
            match.SetPaused(false);
            await Until(() => GameObject.Find("Coach substitution prompt") != null, 2f, "Coach prompt restored after pause.");
            var button = (RectTransform)GameObject.Find("Coach substitution prompt").transform.Find("Accept");
            await Click(button);
            await Until(() => receipt.ArrivedAtGate && rules.GetSubstitutionStage(outgoing) == SubstitutionStageKind.Waiting,
                19f, "Excluded athlete and reserve staging.");
            await Wait(.70f);
            Check(receipt.Authorization == ExclusionReturn.Pending && rules.ActiveFields(outgoing.Team) == 5 &&
                !outgoing.EligibleForPlay, "No admission before the authorization.");
            AimAt(receipt.WaitingPoint, new Vector3(-4f, 3f, -Mathf.Sign(receipt.WaitingPoint.z) * 4f));
            await Capture("02-exclusion-wait");
            await Until(() => admissions == 1, 23f, "One legal physical admission.");
            Check(receipt.Resolved && receipt.ReplacementId == Id(outgoing) && Id(outgoing) != outgoingId &&
                receipt.Authorization == ExclusionReturn.TimeServed && outgoing.EligibleForPlay &&
                outgoing.PersonalFouls == 0 && rules.ActiveFields(outgoing.Team) == 6, "Identity, discipline and live strength after admission.");
            await Capture("03-legal-admission");
            await Until(() => benches.Members.Any(member => member.MatchAthleteId == outgoingId), 24f, "Outgoing athlete physically returns to the bench.");
            Check(admissions == 1 && benches.Members.Count(member => member.MatchAthleteId == outgoingId) == 1 &&
                benches.Members.All(member => member.MatchAthleteId != Id(outgoing)), "One active identity and one bench identity.");
            if (benches.TryFrame(outgoing.Team, true, out var eye, out var target, out _)) AimAt(target, eye - target);
            await Capture("04-outgoing-back-on-bench");
            return $"Exclusion {receipt.EventId} for {outgoingId} served its full live-time sanction. {Id(outgoing)} entered once and the outgoing athlete sat.";
        }
        finally
        {
            rules.SubstitutionCompleted -= Admitted;
            match.SetPaused(false);
            Find<ArenaDeveloperCamera>()?.SetView(-1);
        }
    }

    public static async Task<string> ThirdPersonalPenalty()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterPenalty", 25f, "Start Center Penalty - Missed Advantage Setup.");
        var match = Find<PrototypeMatch>();
        var rules = match.Rules;
        var ball = Find<BallController>();
        var offender = Find<PlayerSelection>().ActivePlayer;
        var shooter = ball.Owner.GetComponent<SwimmerIdentity>();
        var attack = Object.FindObjectsByType<PrototypeTeamTactics>().Single(team => team.Team == shooter.Team);
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(guard => guard.DefendedGoal == attack.AttackingGoal);
        keeper.enabled = true;
        string outgoing = Id(offender);
        typeof(SwimmerIdentity).GetProperty(nameof(SwimmerIdentity.PersonalFouls)).SetValue(offender, 2);
        Vector3 aim = (attack.AttackDirection + attack.AttackingGoal.transform.right * .78f).normalized;
        shooter.Motor.ResetPose(shooter.Motor.Position, Quaternion.LookRotation(aim));
        await Wait(.15f);
        Check(shooter.Interaction.TryShoot(12f, ShotType.Normal, BallActionSource.Verification), "Physical late-advantage shot request.");
        await Tap(Key.H);
        await Until(() => offender.ActiveExclusion != null && rules.IsPenalty, 5f, "A miss and a penalty award from the actual contact.");
        var receipt = offender.ActiveExclusion;
        Check(receipt.AthleteId == outgoing && receipt.PersonalFouls == 3 && receipt.Permanent &&
            receipt.Authorization == ExclusionReturn.ImmediateReplacement && rules.Taker == shooter &&
            !offender.EligibleForPlay, "Immediate authorization, permanent removal and correct taker.");
        await Until(() => rules.CoachOffer is { Mandatory: true }, 3f, "Mandatory coach offer.");
        await Capture("05-third-personal-penalty");
        // Ignore the offer so the existing bounded coach fallback requests the reserve.
        await Until(() => match.Phase == MatchPhase.PenaltyReady || match.Phase == MatchPhase.PenaltyFlight,
            18f, "Bounded penalty readiness.");
        Check(receipt.Resolved && receipt.ReplacementId == Id(offender) && Id(offender) != outgoing &&
            offender.EligibleForPlay && offender.PersonalFouls == 0, "Legal reserve admission before the throw.");
        await Until(() => match.Phase == MatchPhase.PenaltyFlight, 5f, "Assigned taker released a physical penalty.");
        await Until(() => match.IsPlaying || match.GoalPresentationActive, 6f, "Penalty resolved through match authority.");
        return $"Exclusion {receipt.EventId} kept {outgoing}'s third foul. {receipt.ReplacementId} entered before the physical penalty. Outcome phase {match.Phase}.";
    }

    public static async Task<string> SameSideHoldBatch()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterExclusion", 25f, "Start Same-whistle and Improper Entry Fixture.");
        var match = Find<PrototypeMatch>();
        var ball = Find<BallController>();
        var roster = Find<PrototypeRoster>();
        var owner = ball.Owner.GetComponent<SwimmerIdentity>();
        var attacking = owner.Team;
        var awarded = attacking == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue;
        var holdingPlayers = roster.FieldPlayers.Where(p => p.Team == attacking && p != owner && p.EligibleForPlay).Take(2).ToArray();
        var victims = roster.FieldPlayers.Where(p => p.Team == awarded && p.EligibleForPlay).Take(2).ToArray();
        var queue = typeof(MatchRules).GetMethod("QueueEvaluatedHold", Private);
        // Stage the adjudicator inputs after contact validation. This checks same-step classification, not hand reach.
        for (int i = 0; i < holdingPlayers.Length; i++)
            Check((bool)queue.Invoke(match.Rules, new object[] { holdingPlayers[i], victims[i] }), "Two distinct evaluated holds queued.");
        await Until(() => match.Rules.Exclusions.Count == 2, 3f, "Same-side exclusions processed.");
        Check(match.Rules.Exclusions.All(receipt => receipt.Team == attacking && receipt.OpposingExclusionGroup == 0 &&
            receipt.Authorization == ExclusionReturn.Pending) && match.Rules.ActiveFields(attacking) == 4 &&
            match.Rules.ActiveFields(awarded) == 6 && match.Rules.Taker.Team == awarded &&
            match.ShotClock.PossessionTeam == awarded && Mathf.Abs(match.ShotClock.Remaining - 28f) < .06f,
            "Two exclusions, 4:6 strength and correct throw and clock for the non-offending team.");
        return $"Two staged evaluated holds by {attacking}. {awarded} received the ordinary exclusion restart with 28 seconds.";
    }

    public static async Task<string> InterruptedAtHalftime()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterRear", 25f, "Start Manual and Coach Substitution.");
        var match = Find<PrototypeMatch>();
        var rules = match.Rules;
        var selection = Find<PlayerSelection>();
        var ball = Find<BallController>();
        var slot = rules.MatchMembers.First(p => p.Team == selection.HumanTeam && p.IsFieldPlayer &&
            p != selection.ActivePlayer && !p.Interaction.HasBall && rules.Replacements(p).Length > 0);
        var original = Id(slot);
        // Set only the focused fixture's period number. The horn, end change and opening sprint still use match authority.
        typeof(MatchClock).GetProperty(nameof(MatchClock.Quarter)).SetValue(match.Clock, 2);
        Check(rules.RequestSubstitution(slot, rules.Replacements(slot)[0]), "Queued corner exchange.");
        await Until(() => !slot.EligibleForPlay && rules.GetSubstitutionStage(slot) == SubstitutionStageKind.Waiting,
            20f, "The outgoing slot began physically leaving before the horn.");
        match.ShotClock.ResetPossession();
        match.AdvanceLiveTime(match.Clock.Remaining);
        Check(match.Phase == MatchPhase.HalfTime, "Halftime horn used the match authority.");
        match.ContinueMatch();
        await Until(() => rules.GetSubstitutionStage(slot) == SubstitutionStageKind.Complete, 4f, "Old-end exchange was cleared.");
        Check(match.EndsSwitched && match.EndSwitchCount == 1 && match.Clock.Quarter == 3 && slot.EligibleForPlay &&
            !slot.AwaitingExit && slot.ActiveExclusion == null && Id(slot) == original &&
            rules.ActiveFields(slot.Team) == 6 && Object.FindObjectsByType<BallController>().Single() == ball,
            "Original athlete eligible at the reverse end before the next live period.");
        return $"Interrupted exchange left {original} eligible in Q3 without a phantom exclusion or re-entry.";
    }

    public static async Task<string> ShortMatchSmoke()
    {
        await Until(() => Find<PrototypeMatch>() is { IsPlaying: true, AwaitingOpeningPossession: false, SprintOff: { Acquisitions: 1 } },
            25f, "The short fixture reached live play from the real sprint.");
        var match = Find<PrototypeMatch>();
        Check(match.Clock.RealDuration == 32f && !HubMatchBridge.Active && match.Clock.Quarter == 1,
            "The saved menu started an isolated 32-second period.");
        return $"The Short Match menu reached Q1 Playing after one opening acquisition. Live period {match.Clock.RealDuration:F0}s.";
    }

    public static async Task<string> KeeperExchange()
    {
        await Until(() => Find<PrototypeMatch>()?.SprintOff?.Acquisitions >= 1, 25f, "Start Play Short Match.");
        var match = Find<PrototypeMatch>();
        Check(match.Clock.RealDuration == 32f && !HubMatchBridge.Active, "Isolated short match required.");
        var rules = match.Rules;
        var selection = Find<PlayerSelection>();
        var roster = Find<PrototypeRoster>();
        var benches = Find<PoolsideReserveBenches>();
        var keeper = roster.Members.Single(player => player.Team == selection.HumanTeam && !player.IsFieldPlayer);
        var component = keeper.GetComponent<PrototypeGoalkeeper>();
        var original = Id(keeper);
        if (rules.GetSubstitutionStage(keeper) == SubstitutionStageKind.Complete)
        {
            var reserve = rules.Replacements(keeper).FirstOrDefault();
            Check(reserve != null && !keeper.Interaction.HasBall &&
                rules.RequestSubstitution(keeper, reserve, SubstitutionRoute.Corner), "Eligible keeper-to-keeper exchange requested.");
        }
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            float deadline = Time.realtimeSinceStartup + 43f;
            bool captured = false;
            while (!benches.Members.Any(member => member.MatchAthleteId == original && member.Goalkeeper))
            {
                Check(Application.isPlaying && Time.realtimeSinceStartup < deadline,
                    $"Keeper exchange did not finish. Phase {match.Phase}, stage {rules.GetSubstitutionStage(keeper)}, position {keeper.Motor.Position}.");
                if (match.Phase is MatchPhase.FreeThrowReady or MatchPhase.CentreRestartReady &&
                    (match.CentreTaker ?? rules.Taker)?.Team == selection.HumanTeam)
                    await Tap(Key.B, keyboard);
                else if (match.Phase == MatchPhase.QuarterBreak) Find<MatchMenuController>().Continue();
                else if (match.GoalPresentationActive) match.GoalPresentation.SkipAll();
                if (!captured && keeper.EligibleForPlay && Id(keeper) != original)
                {
                    captured = true;
                    await Capture("06-keeper-admission");
                }
                await Awaitable.NextFrameAsync();
            }
            Check(keeper.EligibleForPlay && Id(keeper) != original && component.Identity == keeper &&
                roster.Members.Count(player => player.Team == keeper.Team && !player.IsFieldPlayer && player.EligibleForPlay) == 1 &&
                rules.ActiveFields(keeper.Team) == 6 && roster.FieldPlayers.All(player => player.GetComponent<PrototypeGoalkeeper>() == null),
                "Single keeper authority, incoming identity and no transferred keeper privileges.");
            return $"{Id(keeper)} took over the existing keeper controller, and {original} returned to one reserve seat.";
        }
        finally { InputSystem.RemoveDevice(keyboard); }
    }

    public static async Task<string> PendingAtFullTime()
    {
        await ShortMatchSmoke();
        var match = Find<PrototypeMatch>();
        var rules = match.Rules;
        var selection = Find<PlayerSelection>();
        var benches = Find<PoolsideReserveBenches>();
        var slot = rules.MatchMembers.First(p => p.Team == selection.HumanTeam && p.IsFieldPlayer &&
            !p.Interaction.HasBall && p.EligibleForPlay && rules.Replacements(p).Length > 0);
        string original = Id(slot);
        string reserve = rules.Replacements(slot)[0];
        Check(rules.RequestSubstitution(slot, reserve), "Optional exchange requested.");
        await Until(() => rules.GetSubstitutionStage(slot) == SubstitutionStageKind.Rising,
            5f, "Reserve has left its seat before the horn.");
        typeof(MatchClock).GetProperty(nameof(MatchClock.Quarter)).SetValue(match.Clock, match.Clock.Quarters);
        match.ShotClock.ResetPossession();
        match.AdvanceLiveTime(match.Clock.Remaining);
        await Wait(.45f);
        Check(match.Phase == MatchPhase.FullTime && match.Clock.Remaining == 0f && selection.InputLocked &&
            Id(slot) == original && slot.EligibleForPlay && rules.GetSubstitutionStage(slot) == SubstitutionStageKind.Complete &&
            benches.Count == 16 && rules.Replacements(slot).Contains(reserve),
            "Final period cleanup removed the physical transaction, preserved the starter and restored the reserve seat.");
        await Capture("18-focused-full-time-cleanup");
        return "Final horn closed a pending physical route, restored the reserved seat and locked gameplay.";
    }

    sealed class MemoryProfile : IProfileRepository
    {
        LocalProfile state;
        public int Writes { get; private set; }
        public LocalProfile Load() => state;
        public void Save(LocalProfile profile) { state = profile; Writes++; }
    }

    public static async Task<string> CompleteMatch()
    {
        await Until(() => Find<HubView>() != null && HubApplication.Instance is { Busy: false, Progression: not null },
            20f, "Start Play Mode from Boot and reach the lobby.");
        var app = HubApplication.Instance;
        var original = app.Progression;
        var repository = new MemoryProfile();
        var sandbox = new HubProgression(original.Catalog, repository, divisions: original.Divisions);
        app.UseVerificationProfile(sandbox);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        Directory.CreateDirectory(Evidence);
        using var trace = new StreamWriter(Path.Combine(Evidence, "integration-trace.txt")) { AutoFlush = true };
        try
        {
            app.Launch("quick");
            Check(sandbox.Snapshot.activeMatch?.mode == "quick", "An isolated Quick Match session was created.");
            await Until(() => Find<PrototypeMatch>() != null && Find<PreMatchPresentation>()?.Active == true,
                25f, "Production scene and intro.");
            var match = Find<PrototypeMatch>();
            var intro = Find<PreMatchPresentation>();
            var roster = Find<PrototypeRoster>();
            var ball = Find<BallController>();
            var selection = Find<PlayerSelection>();
            var benches = Find<PoolsideReserveBenches>();
            var menus = Find<MatchMenuController>();
            var teams = Object.FindObjectsByType<PrototypeTeamTactics>();
            var blue = teams.Single(team => team.Team == PrototypeTeam.Blue);
            var firstAttack = blue.AttackingGoal;
            var goals = new HashSet<int>();
            var reentries = new HashSet<int>();
            var admissions = new HashSet<(string, string)>();
            var frameTimes = new List<float>(110);
            var timing = new FrameTiming[1];
            var timingCount = 0;
            double cpuMillis = 0, gpuMillis = 0;
            int liveCaptures = 0, passCaptures = 0, shotCaptures = 0, saveCaptures = 0, replayCaptures = 0;
            int passes = 0, shots = 0, acquisitions = 0, keeperContacts = 0, fullTimeEntries = 0, shotRecoveries = 0;
            bool capturePass = false, captureShot = false, captureSave = false, captureExchange = false;
            bool showReplay = false, pauseChecked = false;
            bool requestedExchange = false, shooting = false, wantsPass = true;
            float nextAction = 0f, shootUntil = 0f, nextSample = 0f;
            MatchPhase? phase = null;
            string priorOwner = null;
            int priorQuarter = 0;
            var startReceiptCount = sandbox.Snapshot.history.Count;
            var matchId = sandbox.Snapshot.activeMatch.id;
            typeof(MatchClock).GetField("realSecondsPerQuarter", Private).SetValue(match.Clock, 22f);
            EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();

            void Log(string value) => trace.WriteLine(
                $"Q{match.Clock.Quarter} {match.Clock.Remaining,5:F2} live left | {match.Phase} | " +
                $"{match.BlueScore}-{match.WhiteScore} | {match.Rules.ActiveFields(PrototypeTeam.Blue)}:{match.Rules.ActiveFields(PrototypeTeam.White)} fields | {value}");
            void Release(SwimmerBallInteraction athlete, BallReleaseKind kind)
            {
                if (kind is BallReleaseKind.Pass or BallReleaseKind.Lob) { passes++; capturePass = passes == 1; }
                if (kind == BallReleaseKind.Shot)
                {
                    shots++;
                    captureShot = shots == 1;
                    if (match.IsPlaying && float.IsPositiveInfinity(match.ShotClock.LiveSecondsRemaining))
                        shotRecoveries++;
                }
                Log($"{kind} {Id(athlete.GetComponent<SwimmerIdentity>())} source={ball.LastReleaseSource} receiver={ball.IntendedReceiver?.name ?? "-"} possession={match.ShotClock.Remaining:F2}");
            }
            void Possession(SwimmerBallInteraction previous, SwimmerBallInteraction next)
            {
                if (next == null) return;
                acquisitions++;
                Log($"acquisition {Id(next.GetComponent<SwimmerIdentity>())} possession={match.ShotClock.Remaining:F2}");
            }
            void Goal(ConfirmedMatchGoal goal)
            {
                Check(goals.Add(goal.ShotId) && goal.MatchId == match.MatchReplayId, "Duplicate or foreign goal receipt.");
                Log($"goal shot={goal.ShotId} team={goal.Team} actor={match.LastGoalAttribution.PlayerId}");
            }
            void Save()
            {
                keeperContacts++;
                captureSave = keeperContacts == 1;
                Log("keeper made physical contact");
            }
            void Decision(RefereeEvent decision) => Log($"referee {decision.Decision} awarded={decision.AwardedTeam} cap={decision.Player?.CapNumber} contact={decision.Contact}");
            void Reentry(SwimmerIdentity slot, MatchExclusion receipt)
            {
                Check(reentries.Add(receipt.EventId), "Exclusion signalled twice.");
                Log($"return {receipt.EventId} {receipt.AthleteId} authorization={receipt.Authorization}");
            }
            void Stage(SwimmerIdentity slot, string stage) => Log($"substitution slot={slot.PlayerId} identity={Id(slot)} stage={stage}");
            void Admission(SwimmerIdentity slot, string before, string after)
            {
                Check(admissions.Add((before, after)), "Duplicate sampled substitution admission.");
                captureExchange = admissions.Count == 1;
                Log($"admission {before} => {after}, current={Id(slot)}");
            }

            ball.Released += Release;
            ball.PossessionChanged += Possession;
            ball.Saved += Save;
            match.GoalConfirmed += Goal;
            match.Rules.Decided += Decision;
            match.Rules.ReturnAuthorized += Reentry;
            match.Rules.SubstitutionStage += Stage;
            match.Rules.SubstitutionCompleted += Admission;
            try
            {
                Check(roster.Members.Count == 14 && benches.Count == 16, "Expected saved arena roster and bench composition.");
                Log($"scene={match.gameObject.scene.path} startList=14 bench={benches.Count} scale={Time.timeScale} fixed={Time.fixedDeltaTime}");
                Log($"editor={Application.unityVersion} system={SystemInfo.processorType}, {SystemInfo.systemMemorySize} MiB RAM, " +
                    $"{SystemInfo.graphicsDeviceName}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsMemorySize} MiB reported VRAM, " +
                    $"quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} render={Screen.width}x{Screen.height}");
                await Until(() => match.IsPreMatchPresentation && intro.Active, 4f, "Intro ready for Skip.");
                intro.SkipAll();
                await Until(() => !intro.Active && match.IsPeriodSprint, 5f, "Skip Intro reached the single opening sprint.");
                Check(intro.PracticeBallCount == 0 && Object.FindObjectsByType<BallController>().Length == 1, "Official ball after intro cleanup.");
                float deadline = Time.realtimeSinceStartup + 150f;
                while (match.Phase != MatchPhase.FullTime)
                {
                    Check(Application.isPlaying && Time.realtimeSinceStartup < deadline, $"Complete-match deadline at Q{match.Clock.Quarter} {match.Phase}.");
                    await Awaitable.NextFrameAsync();
                    if (phase != match.Phase || priorQuarter != match.Clock.Quarter)
                    {
                        Log($"phase from {phase}, ends={match.EndSwitchCount}, sprints={match.SprintOff.Starts}");
                        phase = match.Phase;
                        priorQuarter = match.Clock.Quarter;
                    }
                    if (Time.realtimeSinceStartup >= nextSample)
                    {
                        VerifyInvariants(match, roster, ball, selection, benches, teams);
                        nextSample = Time.realtimeSinceStartup + .35f;
                    }
                    if (match.Phase is MatchPhase.QuarterBreak or MatchPhase.HalfTime)
                    {
                        SetKeys(keyboard);
                        shooting = false;
                        if (match.Phase == MatchPhase.HalfTime) await Capture("14-halftime");
                        menus.Continue();
                        bool reversed = match.Clock.Quarter >= 3;
                        Check(match.EndSwitchCount == (reversed ? 1 : 0) &&
                            (blue.AttackingGoal != firstAttack) == reversed && blue.AttackingGoal.ScoringTeam == blue.Team,
                            "Exactly one halftime reversal updated goal ownership.");
                        continue;
                    }
                    if (match.IsSprintRace) { SetKeys(keyboard, Key.LeftShift); continue; }
                    if (match.GoalPresentationActive)
                    {
                        SetKeys(keyboard);
                        shooting = false;
                        if (match.GoalPresentation.Phase is GoalPresentationPhase.Broadcast or GoalPresentationPhase.BehindGoal && !showReplay)
                        {
                            showReplay = true;
                            var count = goals.Count;
                            var clock = match.Clock.Remaining;
                            var possession = match.ShotClock.Remaining;
                            var fouls = roster.Members.Sum(p => p.PersonalFouls);
                            await Capture("13-goal-replay");
                            await Wait(.35f);
                            Check(goals.Count == count && match.Clock.Remaining == clock &&
                                match.ShotClock.Remaining == possession && roster.Members.Sum(p => p.PersonalFouls) == fouls,
                                "Recorded replay did not change score, clocks or discipline.");
                            replayCaptures++;
                            Log("replay invariant interval passed");
                        }
                        if (match.GoalPresentation.Phase == GoalPresentationPhase.Celebration && replayCaptures == 0)
                            match.GoalPresentation.Advance();
                        else if (showReplay || goals.Count > 1)
                            await Tap(Key.Backspace, keyboard);
                        continue;
                    }
                    if (match.Phase is MatchPhase.CentreRestartReady or MatchPhase.FreeThrowReady &&
                        (match.CentreTaker ?? match.Rules.Taker)?.Team == selection.HumanTeam)
                    {
                        await Tap(Key.B, keyboard);
                        continue;
                    }
                    if (match.Phase == MatchPhase.PenaltyReady && match.Rules.Taker.Team == selection.HumanTeam)
                    {
                        SetKeys(keyboard, Key.Space);
                        await Wait(.28f);
                        SetKeys(keyboard);
                        continue;
                    }
                    if (!match.IsPlaying || match.AwaitingOpeningPossession) { SetKeys(keyboard); continue; }
                    if (match.Clock.Quarter == 1 && liveCaptures == 0 || match.Clock.Quarter == 3 && liveCaptures == 1)
                    {
                        liveCaptures++;
                        await Capture(liveCaptures == 1 ? "10-q1-live" : "15-q3-reverse-end-live");
                        CaptureInventory(trace, roster, benches);
                    }
                    if (capturePass) { capturePass = false; await Capture("11-physical-pass"); passCaptures++; }
                    if (captureShot) { captureShot = false; await Capture("12-physical-shot"); shotCaptures++; }
                    if (captureSave) { captureSave = false; await Capture("12b-keeper-contact"); saveCaptures++; }
                    if (captureExchange) { captureExchange = false; await Capture("12c-live-substitution"); }
                    if (match.Clock.Quarter == 1 && frameTimes.Count < 100)
                    {
                        frameTimes.Add(Time.unscaledDeltaTime * 1000f);
                        FrameTimingManager.CaptureFrameTimings();
                        if (FrameTimingManager.GetLatestTimings(1, timing) != 0 && timing[0].cpuFrameTime > 0)
                        {
                            timingCount++;
                            cpuMillis += timing[0].cpuFrameTime;
                            gpuMillis += timing[0].gpuFrameTime;
                        }
                    }
                    if (!pauseChecked)
                    {
                        pauseChecked = true;
                        var period = match.Clock.Remaining;
                        var possession = match.ShotClock.Remaining;
                        match.SetPaused(true);
                        await Wait(.25f);
                        Check(match.Clock.Remaining == period && match.ShotClock.Remaining == possession, "Pause froze both clocks.");
                        match.SetPaused(false);
                    }
                    var active = selection.ActivePlayer;
                    if (!requestedExchange && match.Clock.Quarter == 2)
                    {
                        var candidate = roster.FieldPlayers.FirstOrDefault(p => p.Team == selection.HumanTeam &&
                            p != active && p.EligibleForPlay && match.Rules.Replacements(p).Length > 0);
                        if (candidate != null)
                        {
                            requestedExchange = match.Rules.RequestSubstitution(candidate, match.Rules.Replacements(candidate)[0]);
                            Log($"manual substitution request accepted={requestedExchange} for {Id(candidate)}");
                        }
                    }
                    if (active == null) continue;
                    var owner = ball.Owner;
                    if (owner == active.Interaction)
                    {
                        string activeId = Id(active);
                        if (activeId != priorOwner)
                        {
                            nextAction = Time.time + .55f;
                            priorOwner = activeId;
                            wantsPass = !active.IsFieldPlayer ||
                                match.Clock.Quarter == 1 && passes == 0;
                        }
                        var goal = blue.AttackingGoal;
                        Vector3 target = goal.transform.position - goal.transform.right * .85f;
                        Vector3 forward = target - active.Motor.Position;
                        if (shooting && Time.time >= shootUntil) { shooting = false; SetKeys(keyboard); continue; }
                        if (shooting) continue;
                        if (Time.time >= nextAction && !ball.HasPendingThrow)
                        {
                            if (wantsPass || !active.IsFieldPlayer)
                            {
                                var outlet = blue.BetterPass(active) ?? roster.FieldPlayers
                                    .Where(p => p != active && p.Team == selection.HumanTeam && p.EligibleForPlay)
                                    .OrderBy(p => (p.Motor.Position - active.Motor.Position).sqrMagnitude).FirstOrDefault();
                                nextAction = Time.time + 1.15f;
                                wantsPass = false;
                                SetMovement(keyboard, match, outlet != null ? outlet.Motor.Position - active.Motor.Position : forward, Key.LeftAlt);
                                await Awaitable.NextFrameAsync();
                                SetMovement(keyboard, match, outlet != null ? outlet.Motor.Position - active.Motor.Position : forward, Key.LeftAlt, Key.B);
                                continue;
                            }
                            if (PrototypeTeamTactics.Planar(forward).magnitude < 9.5f || match.ShotClock.Remaining < 4f)
                            {
                                shootUntil = Time.time + .42f;
                                nextAction = Time.time + 1.65f;
                                SetMovement(keyboard, match, forward, Key.LeftAlt, Key.Space);
                                shooting = true;
                                continue;
                            }
                        }
                        SetMovement(keyboard, match, forward, Key.LeftShift);
                    }
                    else
                    {
                        var target = owner == null ? ball.PhysicsPosition : owner.GetComponent<SwimmerIdentity>().Team == active.Team
                            ? blue.Support(active, owner.GetComponent<SwimmerIdentity>()) : owner.GetComponent<SwimmerMotor>().Position;
                        priorOwner = null;
                        shooting = false;
                        var delta = PrototypeTeamTactics.Planar(target - active.Motor.Position);
                        if (delta.magnitude > .65f) SetMovement(keyboard, match, delta);
                        else if (owner != null && owner.GetComponent<SwimmerIdentity>().Team != active.Team && Time.time > nextAction)
                        {
                            nextAction = Time.time + .65f;
                            await Tap(Key.H, keyboard);
                        }
                        else SetKeys(keyboard);
                    }
                }

                fullTimeEntries++;
                SetKeys(keyboard);
                Log("full time");
                await Capture("16-full-time");
                int savesAfterResult = repository.Writes;
                var receipt = sandbox.Snapshot.pendingResult;
                Check(receipt?.id == matchId && receipt.blue == match.BlueScore && receipt.white == match.WhiteScore &&
                    sandbox.Snapshot.activeMatch == null && sandbox.Snapshot.history.Count == startReceiptCount + 1 &&
                    sandbox.Snapshot.played == 1 && match.GetComponent<HubMatchBridge>().TrySaveResult() &&
                    repository.Writes == savesAfterResult, "Single persisted result with correct score and no active session.");
                Check(match.SprintOff.Starts == 4 && match.SprintOff.Acquisitions == 4 && match.EndSwitchCount == 1 &&
                    match.Clock.Remaining == 0f && selection.InputLocked &&
                    roster.Members.All(p => match.Rules.GetSubstitutionStage(p) == SubstitutionStageKind.Complete),
                    "Four physical openings, one end change and clean final lock.");
                Check(goals.Count == match.BlueScore + match.WhiteScore, "Score equals physical goal receipts.");
                menus.Continue();
                await Until(() => Find<HubView>() is { Page: "Result" } && !app.Busy, 15f, "Saved hub result screen.");
                await Capture("17-isolated-result");
                await Tap(Key.Escape, keyboard);
                await Until(() => Find<HubView>() is { Page: "Lobby" }, 8f, "Result dismissal to lobby.");
                Check(sandbox.Snapshot.pendingResult == null && sandbox.Snapshot.activeMatch == null,
                    "Lobby dismissed the receipt and left no active match.");
                frameTimes.Sort();
                trace.WriteLine($"FRAME BASELINE | normal Q1 game frame n={frameTimes.Count}, " +
                    $"median={frameTimes[frameTimes.Count / 2]:F2} ms, p95={frameTimes[(int)((frameTimes.Count - 1) * .95f)]:F2} ms | " +
                    $"hardware timing samples={timingCount}, CPU={cpuMillis / Math.Max(1, timingCount):F2} ms, GPU={gpuMillis / Math.Max(1, timingCount):F2} ms");
                string outcome = $"Verified {fullTimeEntries} full time, four sprints/acquisitions, one halftime reversal, {receipt.result} " +
                    $"{receipt.blue}-{receipt.white}, {passes} passes, {shots} shots ({shotRecoveries} live shot-clock holds), {acquisitions} acquisitions, " +
                    $"{keeperContacts} keeper contacts, {goals.Count} goals, {match.Rules.Exclusions.Count} exclusions, {reentries.Count} return signals, " +
                    $"{admissions.Count} substitutions; captures pass/shot/save/replay {passCaptures}/{shotCaptures}/{saveCaptures}/{replayCaptures}; one result and lobby return.";
                trace.WriteLine(outcome);
                return outcome;
            }
            finally
            {
                ball.Released -= Release;
                ball.PossessionChanged -= Possession;
                ball.Saved -= Save;
                match.GoalConfirmed -= Goal;
                match.Rules.Decided -= Decision;
                match.Rules.ReturnAuthorized -= Reentry;
                match.Rules.SubstitutionStage -= Stage;
                match.Rules.SubstitutionCompleted -= Admission;
            }
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            app.UseVerificationProfile(original);
        }
    }

    static void SetMovement(Keyboard keyboard, PrototypeMatch match, Vector3 desired, params Key[] modifiers)
    {
        Vector2 flat = new Vector2(desired.x, desired.z).normalized;
        float x = Vector2.Dot(match.GameplayView.ScreenToWorldMovement(Vector2.right), flat);
        float y = Vector2.Dot(match.GameplayView.ScreenToWorldMovement(Vector2.up), flat);
        var keys = new List<Key>(modifiers);
        if (Mathf.Abs(x) > .38f) keys.Add(x > 0 ? Key.RightArrow : Key.LeftArrow);
        if (Mathf.Abs(y) > .38f) keys.Add(y > 0 ? Key.UpArrow : Key.DownArrow);
        SetKeys(keyboard, keys.ToArray());
    }

    static void VerifyInvariants(PrototypeMatch match, PrototypeRoster roster, BallController ball,
        PlayerSelection selection, PoolsideReserveBenches benches, PrototypeTeamTactics[] teams)
    {
        string where = $"Q{match.Clock.Quarter} {match.Phase} remaining {match.Clock.Remaining:F2}";
        Check(Object.FindObjectsByType<BallController>().Length == 1, $"{where}: official ball count.");
        Check(ball.Owner == null || ball.Owner.GetComponent<SwimmerIdentity>().EligibleForPlay, $"{where}: ineligible owner.");
        Check(roster.Members.Select(Id).Distinct().Count() == roster.Members.Count, $"{where}: duplicate runtime identities.");
        var eligible = roster.Members.Where(p => p.EligibleForPlay).ToArray();
        Check(eligible.All(p => !p.PermanentlyRemoved) &&
            eligible.All(p => !benches.Members.Any(member => member.MatchAthleteId == Id(p))), $"{where}: ineligible or seated active athlete.");
        foreach (var group in eligible.GroupBy(p => p.Team))
            Check(group.Count() <= 7 && group.Count(p => !p.IsFieldPlayer) <= 1, $"{where}: illegal active count for {group.Key}.");
        Check(benches.Members.Select(member => member.MatchAthleteId).Distinct().Count() == benches.Count,
            $"{where}: duplicate bench identity.");
        Check(selection.InputLocked || selection.ActivePlayer == null || selection.IsEligible(selection.ActivePlayer),
            $"{where}: stale human control.");
        Check(match.Clock.Remaining >= 0f && match.Clock.Remaining <= match.Clock.RealDuration &&
            match.ShotClock.Remaining is >= 0f and <= 28f &&
            match.Rules.Exclusions.All(receipt => receipt.Remaining >= 0f), $"{where}: invalid clock.");
        if (!match.IsPlaying || match.AwaitingOpeningPossession) return;
        foreach (var team in teams)
        {
            Check(team.Presser == null || team.Presser.EligibleForPlay, $"{where}: ineligible presser for {team.Team}.");
            Check(team.LoosePursuer == null || team.LoosePursuer.EligibleForPlay, $"{where}: ineligible loose-ball pursuer for {team.Team}.");
            foreach (var player in eligible.Where(p => p.IsFieldPlayer && p.Team == team.Team))
            {
                var mark = team.MarkFor(player);
                Check(mark == null || mark.EligibleForPlay, $"{where}: {Id(player)} marked ineligible athlete {(mark == null ? "-" : Id(mark))}.");
            }
        }
    }

    static void CaptureInventory(StreamWriter trace, PrototypeRoster roster, PoolsideReserveBenches benches)
    {
        var visuals = Object.FindObjectsByType<RiggedSwimmerVisual>();
        var kits = visuals.SelectMany(visual => visual.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            .Where(renderer => renderer.enabled && renderer.sharedMesh != null).ToArray();
        long Triangles(Mesh mesh) => Enumerable.Range(0, mesh.subMeshCount)
            .Where(i => mesh.GetTopology(i) == MeshTopology.Triangles).Sum(i => (long)mesh.GetIndexCount(i) / 3);
        var materials = kits.SelectMany(renderer => renderer.sharedMaterials).Where(m => m != null).Distinct().ToArray();
        trace.WriteLine($"INVENTORY | runtime roster={roster.Members.Count}, eligible={roster.Members.Count(p => p.EligibleForPlay)}, " +
            $"benched={benches.Count}, live rig renderers={kits.Length}, live rig triangles={kits.Sum(r => Triangles(r.sharedMesh))}, " +
            $"distinct rig meshes={kits.Select(r => r.sharedMesh).Distinct().Count()}, rig materials={materials.Length}, " +
            $"arena active renderers={Object.FindObjectsByType<Renderer>().Count(r => r.enabled)}, " +
            $"arena animators={Object.FindObjectsByType<Animator>().Length}, " +
            $"tracked Unity allocation={Profiler.GetTotalAllocatedMemoryLong() / 1048576} MiB, " +
            $"managed heap used={Profiler.GetMonoUsedSizeLong() / 1048576} MiB");
        foreach (var mesh in kits.Select(renderer => renderer.sharedMesh).Distinct())
            trace.WriteLine($"MESH | {mesh.name} vertices={mesh.vertexCount} triangles={Triangles(mesh)}");
    }

    static string Id(SwimmerIdentity player) => player.MatchAthleteId ?? player.PlayerId;
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }

    static async Task Until(Func<bool> condition, float timeout, string description)
    {
        float deadline = Time.realtimeSinceStartup + timeout;
        while (!condition())
        {
            Check(Application.isPlaying && Time.realtimeSinceStartup < deadline, description);
            await Awaitable.NextFrameAsync();
        }
    }

    static async Task Wait(float seconds)
    {
        float until = Time.realtimeSinceStartup + seconds;
        await Until(() => Time.realtimeSinceStartup >= until, seconds + 2f, "Wait for advancing frames.");
    }

    static async Task Tap(Key key, Keyboard device = null)
    {
        var keyboard = device ?? InputSystem.AddDevice<Keyboard>();
        try
        {
            SetKeys(keyboard, key);
            await Awaitable.NextFrameAsync();
            SetKeys(keyboard);
            await Awaitable.NextFrameAsync();
        }
        finally { if (device == null) InputSystem.RemoveDevice(keyboard); }
    }

    static void SetKeys(Keyboard keyboard, params Key[] keys) =>
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));

    static async Task Click(RectTransform target)
    {
        Check(target != null && target.gameObject.activeInHierarchy, "Expected a visible click target.");
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            Vector2 point = RectTransformUtility.WorldToScreenPoint(null, target.position);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = 1 });
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
            await Awaitable.NextFrameAsync();
        }
        finally { InputSystem.RemoveDevice(mouse); }
    }

    static void AimAt(Vector3 target, Vector3 offset)
    {
        var view = Find<ArenaDeveloperCamera>();
        var mark = view.viewpoints[2];
        mark.position = target + offset;
        mark.LookAt(target);
        view.SetView(2);
    }

    static async Task Capture(string name)
    {
        await Awaitable.EndOfFrameAsync();
        Directory.CreateDirectory(Evidence);
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(Path.Combine(Evidence, name + ".jpg"), image.EncodeToJPG(88)); }
        finally { Object.Destroy(image); }
    }
}

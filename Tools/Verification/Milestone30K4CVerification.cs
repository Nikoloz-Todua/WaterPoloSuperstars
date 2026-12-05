using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Editor;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static partial class Milestone30K4CVerification
{
    static string Evidence = "docs/Evidence/Milestone30K4C/";

    public static async Task<string> ProductionSubstitution()
    {
        var previous = Evidence;
        Evidence = "docs/Evidence/Milestone33A4D/Substitution/";
        Directory.CreateDirectory(Evidence);
        try { return await ManualFlying(); }
        finally { Evidence = previous; }
    }

    public static async Task<string> ProductionKeeperSubstitution()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterRear", 20f, "Start the physical substitution fixture.");
        var match = Find<PrototypeMatch>();
        var selection = Find<PlayerSelection>();
        var benches = Find<PoolsideReserveBenches>();
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team == selection.HumanTeam);
        var slot = keeper.Identity;
        var visual = slot.GetComponentInChildren<RiggedSwimmerVisual>();
        int oldCap = slot.CapNumber;
        var reserve = benches.Members.Single(member => member.Team == slot.Team && member.Goalkeeper);
        var option = match.Rules.Replacements(slot).Single();
        Check(match.Rules.RequestSubstitution(slot, option), "Request physical keeper substitution.");
        await Until(() => slot.EligibleForPlay && slot.CapNumber == reserve.CapNumber, 45f, "Reserve keeper did not enter the field.");
        await For(.2f);
        Check(slot.GetComponent<PrototypeGoalkeeper>() == keeper &&
            slot.GetComponentInChildren<RiggedSwimmerVisual>() == visual && visual.GetComponent<AthletePoseCorrectives>() != null,
            "The current appearance and keeper behavior stay on the active slot.");
        return $"Reserve keeper #{slot.CapNumber} replaced #{oldCap} in the original goalkeeper slot.";
    }

    public static async Task<string> ProductionMandatoryReplacement()
    {
        var previous = Evidence;
        Evidence = "docs/Evidence/Milestone33A4D/Substitution/";
        Directory.CreateDirectory(Evidence);
        var settings = InputSystem.settings;
        var input = settings.editorInputBehaviorInPlayMode;
        var background = settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        try { return await MandatoryFallback(); }
        finally
        {
            settings.editorInputBehaviorInPlayMode = input;
            settings.backgroundBehavior = background;
            Evidence = previous;
        }
    }
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();

    public static async Task<string> ImproperEntry()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterExclusion", 20f, "Start the exclusion fixture.");
        var match = Find<PrototypeMatch>();
        var rules = match.Rules;
        var athlete = Find<PlayerSelection>().ActivePlayer;
        await For(.18f);
        await Tap(Key.G);
        await Until(() => athlete.ActiveExclusion != null, 2f, "There was no physical holding award.");
        await Until(() => athlete.ActiveExclusion?.ArrivedAtGate == true && match.IsPlaying, 14f, "No legal waiting state.");
        var record = athlete.ActiveExclusion;
        var previous = athlete.PersonalFouls;
        var calls = 0;
        rules.Decided += Count;
        try
        {
            // Stage an actual body crossing. No animated hand or final rule state is assigned.
            var gate = record.WaitingPoint;
            athlete.GetComponent<Rigidbody>().position = gate - Vector3.forward * Mathf.Sign(gate.z) * 1.17f;
            await Until(() => record.ImproperEntryCalled, 2f, "Unauthorized body entry did not reach MatchRules.");
            Check(calls == 1 && athlete.PersonalFouls == previous + 1 && !athlete.EligibleForPlay &&
                athlete.ActiveExclusion == record && rules.IsPenalty, "Penalty was duplicated or the original exclusion was lost.");
            await Capture("Improper-entry-penalty");
            return "An unauthorized body crossing added one personal foul and awarded one penalty while retaining the exclusion.";
        }
        finally { rules.Decided -= Count; }
        void Count(RefereeEvent value) { if (value.Decision == RefereeDecision.Penalty) calls++; }
    }

    public static Task<string> ExclusionReplacement() => ReplaceDuringExclusion(false);
    public static Task<string> EarlyExclusionReplacement() => ReplaceDuringExclusion(true);

    public static async Task<string> MandatoryFallback()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterExclusion", 20f, "Start the active exclusion fixture.");
        var match = Find<PrototypeMatch>();
        var rules = match.Rules;
        var slot = Find<PlayerSelection>().ActivePlayer;
        int cap = slot.CapNumber;
        typeof(SwimmerIdentity).GetProperty(nameof(SwimmerIdentity.PersonalFouls)).SetValue(slot, 2);
        await For(.18f);
        await Tap(Key.G);
        await Until(() => rules.CoachOffer is { Mandatory: true }, 4f, "The third personal foul did not offer a mandatory replacement.");
        var original = slot.ActiveExclusion;
        Check(original.Permanent && original.PersonalFouls == 3 && !slot.EligibleForPlay && slot.PermanentlyRemoved,
            "The third personal foul did not disqualify the outgoing athlete.");
        await Capture("Mandatory-replacement-offer");
        await Until(() => rules.GetSubstitutionStage(slot) == SubstitutionStageKind.Rising, 6f,
            "The bounded mandatory offer did not fall back automatically.");
        Check(original.Authorization == ExclusionReturn.Pending && rules.ActiveFields(slot.Team) == 5,
            "Fallback selection consumed time or restored eligibility.");
        await Until(() => original.Resolved, 27f, "The authorized replacement did not enter.");
        Check(slot.CapNumber != cap && slot.PersonalFouls == 0 && slot.EligibleForPlay &&
            !rules.Replacements(slot).Contains(original.AthleteId.Split('/').Last()), "The outgoing discipline or eligibility leaked to the reserve.");
        return $"Mandatory offer auto-selected one reserve. #{cap} remains disqualified and #{slot.CapNumber} is eligible after {original.Authorization}.";
    }

    public static Task<string> CoachDecline() => CoachResponse(false);
    public static Task<string> CoachIgnore() => CoachResponse(true);

    static async Task<string> CoachResponse(bool ignore)
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterRear", 20f, "Start the manual and coach fixture.");
        var rules = Find<PrototypeMatch>().Rules;
        var selection = Find<PlayerSelection>();
        var tired = rules.MatchMembers.First(p => p.Team == selection.HumanTeam && p.IsFieldPlayer &&
            !p.Interaction.HasBall && p != selection.ActivePlayer && rules.Replacements(p).Length != 0);
        SetFatigue(tired, .05f);
        rules.SetSubstitutionMode(SubstitutionMode.Assisted);
        await Until(() => rules.CoachOffer is { Reason: SubstitutionReason.Fatigue }, 2f, "No fatigue recommendation appeared.");
        Check(rules.CoachOffer.Value.Outgoing == tired, "The offer picked a different athlete.");
        await Capture(ignore ? "Coach-optional-offer" : "Coach-low-stamina");
        if (!ignore) await Click((RectTransform)GameObject.Find("Coach substitution prompt").transform.Find("Decline"));
        await Until(() => rules.CoachOffer == null, ignore ? 6.5f : 1.5f, "The optional recommendation did not clear.");
        Check(tired.EligibleForPlay && rules.GetSubstitutionStage(tired) == SubstitutionStageKind.Complete,
            "An unaccepted suggestion changed active eligibility.");
        return ignore ? "Ignored optional offer expired without a request." : "Decline closed the optional offer without a request.";
    }

    public static async Task<string> OpponentStamina()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterRear", 20f, "Start the manual and coach fixture.");
        var rules = Find<PrototypeMatch>().Rules;
        var selection = Find<PlayerSelection>();
        var tired = rules.MatchMembers.First(p => p.Team != selection.HumanTeam && p.IsFieldPlayer &&
            !p.Interaction.HasBall && rules.Replacements(p).Length != 0);
        SetFatigue(tired, .04f);
        await Until(() => rules.GetSubstitutionStage(tired) == SubstitutionStageKind.Rising, 3f,
            "The opponent did not automatically request a substitute for its exhausted athlete.");
        Check(rules.CoachOffer == null && tired.EligibleForPlay, "Opponent preparation affected the human prompt or live eligibility prematurely.");
        return $"Opponent requested a substitute for #{tired.CapNumber} below the fatigue threshold.";
    }

    static void SetFatigue(SwimmerIdentity athlete, float stamina) => typeof(SwimmerStamina).GetMethod("RestoreMatchStamina", Private)
        .Invoke(athlete.GetComponent<SwimmerStamina>(), new object[] { stamina });

    public static async Task<string> MissedAdvantage()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterPenalty", 20f, "Start the center penalty fixture.");
        var match = Find<PrototypeMatch>();
        var rules = match.Rules;
        var ball = Find<BallController>();
        var offender = Find<PlayerSelection>().ActivePlayer;
        var shooter = ball.Owner.GetComponent<SwimmerIdentity>();
        var attack = Object.FindObjectsByType<PrototypeTeamTactics>().Single(tactic => tactic.Team == shooter.Team);
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(guard => guard.DefendedGoal == attack.AttackingGoal);
        keeper.enabled = true;
        int goals = match.BlueScore + match.WhiteScore;
        int calls = 0;
        var pending = typeof(MatchRules).GetField("advantageShooter", Private);
        rules.Decided += Count;
        try
        {
            Vector3 aim = (attack.AttackDirection + attack.AttackingGoal.transform.right * .78f).normalized;
            shooter.Motor.ResetPose(shooter.Motor.Position, Quaternion.LookRotation(aim));
            await For(.15f);
            Check(shooter.Interaction.TryShoot(12f, ShotType.Normal, BallActionSource.Verification), "The staged player could not release the wide shot.");
            await Tap(Key.H);
            await Until(() => (SwimmerIdentity)pending.GetValue(rules) == shooter, 2f, "The wide shot did not overlap a genuine foul and pending decision.");
            await Capture("Penalty-wide-shot-pending");
            await Until(() => calls == 1 && rules.IsPenalty, 4f, "No penalty award followed the missed advantage shot.");
            Check(match.BlueScore + match.WhiteScore == goals && rules.Taker == shooter && offender.PersonalFouls == 1,
                "The advantage scored or assigned the wrong taker or personal foul.");
            await Capture("Penalty-awarded-after-miss");
            await Until(() => match.Phase == MatchPhase.PenaltyFlight, 5f, "The penalty throw did not enter physical flight.");
            await Capture("Penalty-physical-flight");
            await Until(() => match.IsPlaying || match.GoalPresentationActive, 5f, "The penalty did not resolve through match authority.");
            return $"One physical foul, a pending penalty, a missed shot and one penalty taken by #{shooter.CapNumber}. Phase {match.Phase}.";
        }
        finally { rules.Decided -= Count; }
        void Count(RefereeEvent value) { if (value.Decision == RefereeDecision.Penalty) calls++; }
    }

    public static async Task<string> ManualFlying()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterRear", 20f, "Start the manual and coach fixture.");
        var match = Find<PrototypeMatch>();
        var rules = match.Rules;
        var menus = Find<MatchMenuController>();
        var selection = Find<PlayerSelection>();
        var roster = rules.MatchMembers.Where(p => p.Team == selection.HumanTeam).ToArray();
        var slot = roster.First(p => p.IsFieldPlayer && !p.Interaction.HasBall && rules.Replacements(p).Length != 0);
        int previousCap = slot.CapNumber;
        menus.OpenPause();
        await For(.15f);
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            await Click((RectTransform)GameObject.Find("Substitutions").transform, mouse);
            await Until(() => menus.Page == MatchMenuPage.Substitutions, 2f, "The pause menu did not open the roster interface.");
            var panel = GameObject.Find("SubstitutionPanel").transform;
            for (int i = 0; i < Array.IndexOf(roster, slot); i++) await Click((RectTransform)panel.Find("Outgoing"), mouse);
            await Click((RectTransform)panel.Find("Exchange route"), mouse);
            Check(panel.Find("Exchange route").GetComponentInChildren<TMPro.TMP_Text>().text.Contains("FLYING"),
                "The route button did not select the flying route.");
            await Capture("Manual-substitution-interface");
            await Click((RectTransform)panel.Find("Confirm"), mouse);
            Check(rules.GetSubstitutionStage(slot) == SubstitutionStageKind.Queued && match.IsPaused,
                "Manual confirmation did not queue an exchange while paused.");
        }
        finally { InputSystem.RemoveDevice(mouse); }
        menus.Resume();
        await Until(() => rules.GetSubstitutionStage(slot) == SubstitutionStageKind.Contact, 27f,
            "The flying exchange did not reach its exterior contact position.");
        var view = Find<ArenaDeveloperCamera>();
        Aim(view, slot.Motor.Position + Vector3.up * .32f, -Vector3.right * 3.1f + Vector3.up * 1.35f + Vector3.forward * 1.5f);
        await Capture("Flying-hand-contact-approach");
        await Until(() => rules.ObservedSubstitutionContact(slot).HasValue, 3f,
            "The evaluated palms did not reach lawful above-water contact.");
        float palmGap = rules.ObservedSubstitutionContact(slot).Value;
        await Capture("Flying-hand-contact-validated");
        await Until(() => rules.GetSubstitutionStage(slot) == SubstitutionStageKind.Crossing, 3f,
            "A validated exchange did not advance to its crossing.");
        await Until(() => slot.EligibleForPlay && slot.CapNumber != previousCap, 3f, "Flying entry did not update live eligibility.");
        return $"Manual flying substitution #{previousCap} to #{slot.CapNumber} admitted one athlete after an above-water palm gap of {palmGap:F3} m.";
    }

    static async Task<string> ReplaceDuringExclusion(bool early)
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterExclusion", 20f, "Load Substitution During Active Exclusion.");
        var rules = Find<PrototypeMatch>().Rules;
        var match = Find<PrototypeMatch>();
        var selection = Find<PlayerSelection>();
        var outgoing = selection.ActivePlayer;
        var benches = Find<PoolsideReserveBenches>();
        var view = Find<ArenaDeveloperCamera>();
        int cap = outgoing.CapNumber;
        string original = outgoing.MatchAthleteId ?? outgoing.PlayerId;
        rules.SetSubstitutionMode(SubstitutionMode.Assisted);
        await For(.18f);
        Check(rules.PhysicalExchangeReady, "The saved arena did not bind the physical exchange assets.");
        await Tap(Key.G);
        await Until(() => rules.CoachOffer is { Reason: SubstitutionReason.Exclusion }, 5f, "The assisted exclusion offer was not shown.");
        var exclusion = outgoing.ActiveExclusion;
        Check(exclusion != null && exclusion.Remaining > 0f && !outgoing.EligibleForPlay, "The exclusion did not stay active.");
        string prefix = early ? "Early-" : "";
        await Capture(prefix + "Coach-recommendation");
        var prompt = GameObject.Find("Coach substitution prompt");
        Check(prompt != null, "The saved arena did not instantiate the coach UI.");
        var button = (RectTransform)prompt.transform.Find("Accept");
        Check(button.GetComponent<CanvasRenderer>() != null, "The Accept button could not render.");
        await Click(button);
        await Until(() => rules.GetSubstitutionStage(outgoing) == SubstitutionStageKind.Rising, 4f, "Accept did not start the reserve.");
        var actor = GameObject.FindObjectsByType<Animator>().First(a => a.transform.parent != null &&
            a.transform.parent.name.StartsWith("Exchange ", StringComparison.Ordinal)).transform.parent;
        Aim(view, actor.position + Vector3.up * .95f, Vector3.right * -3.1f + Vector3.up * .9f);
        await For(.50f);
        await Capture(prefix + "Reserve-standing");
        await Until(() => rules.GetSubstitutionStage(outgoing) == SubstitutionStageKind.Walking, 4f, "The reserve never left the chair.");
        await For(.36f);
        Aim(view, actor.position + Vector3.up * .95f, Vector3.right * -3.8f + Vector3.up * 1.5f);
        await Capture(prefix + "Reserve-deck-walk");
        await Until(() => rules.GetSubstitutionStage(outgoing) == SubstitutionStageKind.WaterEntry, 11f, "The reserve never reached the lip.");
        var lip = new Vector3(11.2f, .70f, Mathf.Sign(exclusion.WaitingPoint.z) * 13.70f);
        Aim(view, lip + Vector3.up * .25f,
            -Mathf.Sign(exclusion.WaitingPoint.z) * Vector3.forward * 4.25f + Vector3.up * 1.8f - Vector3.right * 2.35f);
        await For(.94f);
        await Capture(prefix + "Reserve-water-entry");
        await Until(() => exclusion.ArrivedAtGate && rules.GetSubstitutionStage(outgoing) == SubstitutionStageKind.Waiting &&
            actor.position.z * exclusion.WaitingPoint.z > 0f, 10f, "Both athletes did not reach the red gate.");
        await For(.52f);
        Check(exclusion.Remaining > 0f && !outgoing.EligibleForPlay && rules.ActiveFields(outgoing.Team) == 5,
            "The request consumed part of the sanction or restored team strength.");
        Aim(view, exclusion.WaitingPoint + Vector3.up * .4f, -Mathf.Sign(lip.z) * Vector3.forward * 4.25f + Vector3.up * 1.8f - Vector3.right * 2.35f);
        await Capture(prefix + "Two-at-the-red-gate");
        if (early)
        {
            var ball = Find<BallController>();
            var claimant = selection.ActivePlayer;
            ball.ResetForRestart(claimant.Motor.Position);
            Check(claimant.Interaction.TryCollect(), "The eligible Blue pickup did not establish possession.");
        }
        await Until(() => rules.GetSubstitutionStage(outgoing) == SubstitutionStageKind.Crossing, 23f, "The reserve did not take the authorized crossing.");
        await For(.18f);
        await Capture(prefix + "Incoming-legal-crossing");
        await Until(() => outgoing.EligibleForPlay && outgoing.CapNumber != cap, 5f, "The live slot did not acquire the incoming identity.");
        Check(exclusion.Resolved && exclusion.ReplacementId == outgoing.MatchAthleteId && outgoing.PersonalFouls == 0 &&
            rules.ActiveFields(outgoing.Team) == 6, "The original or incoming identity leaked eligibility or discipline.");
        await Until(() => rules.GetSubstitutionStage(outgoing) == SubstitutionStageKind.Climbing, 8f, "The outgoing athlete did not approach the pool exit.");
        Aim(view, lip + Vector3.up * .24f, -Vector3.right * 3.0f + Vector3.up * 1.25f - Mathf.Sign(lip.z) * Vector3.forward * 2.3f);
        await For(.94f);
        await Capture(prefix + "Outgoing-deck-grip");
        await For(.64f);
        await Capture(prefix + "Outgoing-hip-clearance");
        await Until(() => rules.GetSubstitutionStage(outgoing) == SubstitutionStageKind.Sitting, 6f, "No return-to-bench phase.");
        Aim(view, lip + Vector3.right * 2.8f + Vector3.up * .58f, -Vector3.right * 1.5f + Vector3.up * 2f - Mathf.Sign(lip.z) * Vector3.forward * 4.4f);
        await For(1.3f);
        await Capture(prefix + "Outgoing-deck-return");
        await Until(() => benches.Members.Any(member => member.MatchAthleteId == original), 15f, "The original athlete did not resume the assigned reserve chair.");
        Check(benches.Members.Count(member => member.MatchAthleteId == original) == 1 &&
            benches.Members.All(member => member.MatchAthleteId != outgoing.MatchAthleteId),
            "An active or returning athlete has duplicate representation.");
        if (benches.TryFrame(outgoing.Team, true, out var eye, out var target, out _)) Aim(view, target, eye - target);
        await Capture(prefix + "Benched-after-exchange");
        view.SetView(-1);
        return $"Blue #{cap} remained excluded until {exclusion.Authorization}. Incoming #{outgoing.CapNumber} crossed legally, " +
            "and the outgoing athlete climbed out and reclaimed one bench chair.";
    }

    public static async Task<string> OpposingHolds()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterExclusion", 20f, "Start the exclusion fixture.");
        var match = Find<PrototypeMatch>();
        var blue = Find<PlayerSelection>().ActivePlayer;
        var ball = Find<BallController>();
        var white = Find<PrototypeRoster>().FieldPlayers.First(p => p.Team != blue.Team && p.FieldPosition == FieldPositionRole.CentreForward);
        var rules = match.Rules;
        var adjudicate = typeof(MatchRules).GetMethod("ReportCenterContact", Private);
        var before = match.ShotClock.Remaining;
        var team = match.ShotClock.PossessionTeam;
        Vector3 contact = (blue.Motor.Position + white.Motor.Position) * .5f + Vector3.up * .18f;
        Check((bool)adjudicate.Invoke(rules, new object[] { blue, white, IllegalContact.Hold, contact }) &&
            (bool)adjudicate.Invoke(rules, new object[] { white, blue, IllegalContact.Hold, contact }),
            "The paired reports did not meet adjudication requirements.");
        await Until(() => rules.Exclusions.Count == 2, 2f, "Neither pair was awarded as a batch.");
        var first = rules.Exclusions[0];
        var second = rules.Exclusions[1];
        Check(first.OpposingExclusionGroup > 0 && first.OpposingExclusionGroup == second.OpposingExclusionGroup &&
            rules.ActiveFields(PrototypeTeam.Blue) == 5 && rules.ActiveFields(PrototypeTeam.White) == 5 &&
            Mathf.Abs(match.ShotClock.Remaining - before) < .05f &&
            match.ShotClock.PossessionTeam == team, "Field strength or retained possession/clock was incorrect.");
        await Capture("Opposing-hold-batch");
        await Until(() => match.IsPlaying, 5f, "The retained free throw did not resume play.");
        Check(first.Authorization == ExclusionReturn.Pending && second.Authorization == ExclusionReturn.Pending,
            "The free throw released an opposing pair prematurely.");
        var next = Find<PlayerSelection>().ActivePlayer;
        ball.ResetForRestart(next.Motor.Position);
        Check(next.Interaction.TryCollect() && first.Authorization == ExclusionReturn.RecoveredPossession &&
            second.Authorization == ExclusionReturn.RecoveredPossession, "The next possession change did not release both athletes.");
        return "Two close-contact reports in one adjudication step. 5 on 5, retained free throw and clock, both released on the next change.";
    }

    static void Check(bool value, string message)
    {
        if (!value) throw new InvalidOperationException(message);
    }

    static async Task Until(Func<bool> condition, float seconds, string message)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!condition())
        {
            Check(Application.isPlaying && Time.realtimeSinceStartup < deadline, message);
            await Awaitable.NextFrameAsync();
        }
    }

    static async Task Tap(Key key)
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
        await Awaitable.NextFrameAsync();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        await Awaitable.NextFrameAsync();
        InputSystem.RemoveDevice(keyboard);
    }

    static async Task For(float seconds)
    {
        float time = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < time) await Awaitable.NextFrameAsync();
    }

    static async Task Click(RectTransform target, Mouse pointer = null)
    {
        var mouse = pointer ?? InputSystem.AddDevice<Mouse>();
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
        finally { if (pointer == null) InputSystem.RemoveDevice(mouse); }
    }

    static void Aim(ArenaDeveloperCamera camera, Vector3 focus, Vector3 offset)
    {
        var mark = camera.viewpoints[2];
        mark.position = focus + offset;
        mark.LookAt(focus);
        camera.GetComponent<Camera>().fieldOfView = 50f;
        camera.SetView(2);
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
}

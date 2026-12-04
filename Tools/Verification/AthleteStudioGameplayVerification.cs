using System;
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
using Object = UnityEngine.Object;

public static class AthleteStudioGameplayVerification
{
    const string Evidence = "docs/Evidence/Milestone33A3B/";
    const string Menu = "Tools/Water Polo/Test Lab/";
    const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;

    public static bool StartGripFixture() => EditorApplication.ExecuteMenuItem(
        NextGenerationAthleteSetup.Menu + "Pilot Ball Grip and Throwing");
    public static bool StartStealFixture() => EditorApplication.ExecuteMenuItem(Menu + "Fake and Steal/Practice Fake and Steal");
    public static bool StartKeeperFixture() => EditorApplication.ExecuteMenuItem(Menu + "Goalkeeper and Penalties/Keeper Save High");

    public static async Task<string> GripAndMovement()
    {
        var ball = Find<BallController>();
        var match = Find<PrototypeMatch>();
        var selection = Find<PlayerSelection>();
        await Until(() => match.IsPlaying && selection.ActivePlayer != null &&
            ball.Owner == selection.ActivePlayer.Interaction && !ball.IsGathering, 28f, "Grip fixture settle");
        var player = selection.ActivePlayer;
        var visual = Mount(player);
        var origin = player.Motor.Position;
        var facing = player.Motor.Facing;
        await Collect(player, ball);
        var report = "";
        int shots = 0, passes = 0;
        float releaseError = float.NaN;
        void Released(SwimmerBallInteraction source, BallReleaseKind kind)
        {
            if (source != player.Interaction) return;
            if (kind == BallReleaseKind.Pass) passes++;
            if (kind != BallReleaseKind.Shot) return;
            releaseError = Vector3.Distance(ball.ShotOrigin, visual.EvaluatedBallGrip);
            shots++;
        }
        ball.Released += Released;
        try
        {
            var charge = player.GetComponent<ShotCharge>();
            Check(charge.BeginCharge(), "Production charge");
            await Seconds(.46f);
            Check(ball.Owner == player.Interaction, "Physical possession maintained during charge");
            float gap = Vector3.Distance(visual.EvaluatedBallGrip, ball.transform.position);
            Check(gap < .035f, $"Evaluated grip gap {gap:F4} m");
            await Screen("Live-Candidate-Possession");
            Check(charge.ReleaseCharge(), "Production release accepted");
            await Until(() => shots == 1, 2f, "Authoritative physical shot");
            Check(releaseError < .025f, $"Release origin gap {releaseError:F4} m");
            player.Motor.ResetPose(origin, Quaternion.LookRotation(facing));
            await Collect(player, ball);
            Check(player.GetComponent<SwimmerPassing>().TryPass(), "Production pass");
            await Until(() => passes == 1, 2f, "Authoritative physical pass");
            report = FormattableString.Invariant($"Candidate pickup and settled ownership. Charged grip gap {gap:F4} m. One physical shot, release origin delta {releaseError:F4} m. One physical pass.");
            File.WriteAllText(Evidence + "live-grip-and-movement.txt", report);
        }
        finally { ball.Released -= Released; }

        var input = player.GetComponent<SwimmerInput>();
        var stamina = player.GetComponent<SwimmerStamina>();
        bool prior = input.enabled;
        try
        {
            input.enabled = false;
            player.Motor.SetMoveInput(new Vector2(facing.x, facing.z));
            await Seconds(.37f);
            float swimSpeed = player.Motor.Velocity.magnitude;
            Check(swimSpeed > .5f, "Normal physical movement");
            stamina.RequestSprint(true);
            await Until(() => visual.Locomotion > 1f, 2f, "Production sprint visual blend");
            float sprintBlend = visual.Locomotion;
            await Until(() => Vector3.Distance(origin, player.Motor.Position) > .8f, 1.2f,
                "Sprint advanced the original motor");
            float distance = Vector3.Distance(origin, player.Motor.Position);
            await Screen("Live-Candidate-Sprint");
            report += FormattableString.Invariant($" Normal swim {swimSpeed:F2} m/s, sprint locomotion {sprintBlend:F2}, travel {distance:F2} m.");
            File.WriteAllText(Evidence + "live-grip-and-movement.txt", report);
        }
        finally
        {
            player.Motor.SetMoveInput(Vector2.zero);
            stamina.RequestSprint(false);
            input.enabled = prior;
        }
        return report;
    }

    public static async Task<string> FakeAndSteal()
    {
        await Until(() => Milestone30BPreview.Active30KFixture == "FakeStealPractice", 28f, "Fake/steal fixture settle");
        var selection = Find<PlayerSelection>();
        var player = selection.ActivePlayer;
        var ball = Find<BallController>();
        var combat = player.GetComponent<SwimmerCombatActions>();
        var steal = player.GetComponent<SwimmerSteal>();
        Mount(player);
        await Collect(player, ball);
        var pump = typeof(SwimmerCombatActions).GetProperty("Pump", Private);
        var side = pump.PropertyType.GetField("Lateral", Private);
        float Lateral() => (float)side.GetValue(pump.GetValue(combat));
        var trigger = new object();
        float outward;
        try
        {
            Check(combat.BeginFake(trigger), "Candidate production fake");
            await Until(() => Lateral() > .94f, 1.2f, "Lateral fake reached outward apex");
            outward = player.transform.InverseTransformPoint(ball.transform.position).x;
            await Screen("Live-Candidate-Fake");
            Check(ball.Owner == player.Interaction, "Fake retains authoritative ball ownership");
        }
        finally { combat.EndFake(trigger, true); }
        var rival = Find<PrototypeRoster>().FieldPlayers.First(p =>
            p.Team != player.Team && p.FieldPosition == FieldPositionRole.CentreForward);
        var forward = player.Motor.Facing;
        var position = player.Motor.Position + forward * .90f + Vector3.Cross(Vector3.up, forward) * .22f;
        rival.Motor.ResetPose(position, Quaternion.LookRotation(-forward));
        ball.ResetForRestart(position - forward * .57f);
        Check(rival.Interaction.TryCollect(), "Opponent staged pickup");
        await Seconds(.54f);
        Check(combat.BeginChallenge(false), "Candidate production steal");
        await Until(() => steal.LastResult is StealResult.Success or StealResult.Dislodged, 1f, "Swept physical steal contact");
        Check(ball.Owner != rival.Interaction, "Physical steal changes ownership");
        await Screen("Live-Candidate-Steal");
        var result = FormattableString.Invariant($"Lateral fake outward position {outward:F3} m with unchanged ownership. Swept steal {steal.LastResult} changed ball ownership.");
        File.WriteAllText(Evidence + "live-fake-and-steal.txt", result);
        return result;
    }

    public static async Task<string> Keeper()
    {
        var selection = Find<PlayerSelection>();
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team != selection.HumanTeam);
        var visual = Mount(keeper.Identity);
        var match = Find<PrototypeMatch>();
        await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession && keeper.enabled, 30f, "Keeper fixture settle");
        await Until(() => keeper.SaveAttempts > 0 || keeper.Catches > 0, 8f, "Animated keeper response to physical threat");
        await Screen("Live-Candidate-Keeper");
        await Seconds(1.2f);
        var result = $"Candidate keeper rig {visual.SupportsEvaluatedGrip}, save attempts {keeper.SaveAttempts}, catches {keeper.Catches}, deflections {keeper.Deflections}, score {match.BlueScore}-{match.WhiteScore}.";
        File.WriteAllText(Evidence + "live-keeper.txt", result);
        return result;
    }

    static RiggedSwimmerVisual Mount(SwimmerIdentity player)
    {
        Check(!HubMatchBridge.Active, "The candidate can only be mounted in the profile-free fixture.");
        var old = player.GetComponentInChildren<RiggedSwimmerVisual>();
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AthleteStudioSetup.PrefabPath);
        var staging = new GameObject("Temporary rig setup");
        staging.SetActive(false);
        var candidate = Object.Instantiate(prefab, staging.transform);
        candidate.name = "Studio Candidate Live Fixture";
        var animator = candidate.GetComponent<Animator>();
        animator.runtimeAnimatorController = old.GetComponent<Animator>().runtimeAnimatorController;
        var visual = candidate.AddComponent<RiggedSwimmerVisual>();
        visual.identity = player;
        visual.motor = old.motor;
        visual.ball = old.ball;
        visual.match = old.match;
        visual.pool = old.pool;
        visual.water = old.water;
        visual.alignmentRoot = old.alignmentRoot == old.transform ? candidate.transform : old.alignmentRoot;
        visual.headHeight = old.headHeight;
        visual.useAuthoredWaterline = old.useAuthoredWaterline;
        visual.deckWalk = old.deckWalk;
        visual.UseRearLoadedGrip(true);
        visual.UsePilotSwimPose(true);
        candidate.GetComponent<AthleteStudioKit>().Bind(new AthleteTeamKit(AthleteKitColors.Source), !player.IsFieldPlayer, player.CapNumber);

        // Rebind only the existing presentation endpoint of this live instance.
        // The arena, motor, collider, swimmer identity, match and ball are unmodified.
        candidate.SetActive(false);
        candidate.transform.SetParent(old.transform.parent, false);
        candidate.transform.SetLocalPositionAndRotation(old.transform.localPosition, old.transform.localRotation);
        candidate.transform.localScale = old.transform.localScale;
        old.gameObject.SetActive(false);
        candidate.SetActive(true);
        Object.Destroy(staging);
        typeof(SwimmerBallInteraction).GetProperty("Visual", Private).SetValue(player.Interaction, visual);
        Check(visual.SupportsEvaluatedGrip, "The candidate uses the existing evaluated gameplay grip path");
        return visual;
    }

    static async Task Collect(SwimmerIdentity player, BallController ball)
    {
        ball.ResetForRestart(player.Motor.Position + player.Motor.Facing * .52f);
        Check(player.Interaction.TryCollect(), "Original physical pickup on native rig");
        await Until(() => ball.Owner == player.Interaction && !ball.IsGathering, 2f, "Ownership settled");
        await Seconds(.17f);
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static async Task Seconds(float time)
    {
        float until = Time.realtimeSinceStartup + time;
        while (Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
    }
    static async Task Until(Func<bool> test, float seconds, string description)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!test() && Time.realtimeSinceStartup < until) await Awaitable.NextFrameAsync();
        Check(test(), description);
    }
    static async Task Screen(string name)
    {
        await Awaitable.EndOfFrameAsync();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Evidence + name + ".png", image.EncodeToPNG());
        Object.Destroy(image);
    }
    static void Check(bool value, string description)
    {
        if (!value) throw new InvalidOperationException(description);
    }
}

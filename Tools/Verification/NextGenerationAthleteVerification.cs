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
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

public static class NextGenerationAthleteVerification
{
    static bool integrated;
    static string Evidence => integrated ? "docs/Evidence/Milestone33A2" : "docs/Evidence/Milestone33A";
    public static async Task<string> IntegratedReceiving() { integrated = true; return await CaptureReceiving(); }
    public static async Task<string> IntegratedCenter() { integrated = true; return await CaptureCenter(); }
    public static async Task<string> IntegratedExclusion() { integrated = true; return await CaptureExclusion(); }
    public static async Task<string> IntegratedCeremony() { integrated = true; return await CaptureCeremony(); }

    public static async Task<string> IntegratedPoolExit()
    {
        integrated = true;
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterExclusion", 25f, "The exclusion fixture did not stage.");
        var match = Find<PrototypeMatch>();
        var rules = match.Rules;
        var slot = Find<PlayerSelection>().ActivePlayer;
        var pilot = Pilot(slot);
        var mesh = ActiveParts(pilot).Single(part => part.name == "AthleteBody").sharedMesh;
        var original = slot.MatchAthleteId ?? slot.PlayerId;
        int cap = slot.CapNumber;
        await Wait(.26f);
        Require(rules.TryHold(slot), "The contact command was rejected.");
        await Until(() => slot.ActiveExclusion != null, 4f, "The physical hold did not award an exclusion.");
        var exclusion = slot.ActiveExclusion;
        var reserve = rules.Replacements(slot).First();
        Require(rules.RequestSubstitution(slot, reserve), "The existing replacement transaction was rejected.");
        await Until(() => rules.GetSubstitutionStage(slot) == SubstitutionStageKind.Climbing, 44f,
            "The active exclusion exchange did not reach pool exit.");
        bool ExchangeCopy(Transform transform)
        {
            for (var item = transform; item != null; item = item.parent)
                if (item.name.StartsWith("Exchange ", StringComparison.Ordinal)) return true;
            return false;
        }
        var outgoing = Object.FindObjectsByType<SkinnedMeshRenderer>()
            .Single(part => part.enabled && part.sharedMesh == mesh && ExchangeCopy(part.transform));
        Require(exclusion.Resolved && slot.CapNumber != cap, "The original exclusion was not resolved by the incoming athlete.");
        var camera = Find<ArenaDeveloperCamera>();
        using var size = new GameViewSize();
        var start = outgoing.rootBone.position;
        float peak = start.y;
        for (int frame = 0; frame < 8; frame++)
        {
            var position = outgoing.rootBone.position;
            peak = Mathf.Max(peak, position.y);
            Frame(camera, position + Vector3.up * .20f, Vector3.forward * Mathf.Sign(position.z), -3.3f, 1f);
            await Capture($"Unity-Pilot-Physical-Exit-{frame:00}");
            await Wait(.18f);
        }
        await Until(() => Find<PoolsideReserveBenches>().Members.Any(p => p.MatchAthleteId == original), 19f,
            "The outgoing athlete did not return to a reserve chair.");
        var result = $"Integrated outgoing mesh reached Climbing after one legal replacement, sampled root rise {peak - start.y:F3}m, and the outgoing identity returned to its bench.";
        File.WriteAllText(Path.Combine(Evidence, "unity-physical-exit-trace.txt"), result);
        return result;
    }
    const string Menu = NextGenerationAthleteSetup.Menu;

    public static void Build() => NextGenerationAthleteSetup.Prepare();
    public static void Comparison() => NextGenerationAthleteSetup.PlayComparison();
    public static void LiveGrip() => Launch("Pilot Ball Grip and Throwing");
    public static void LiveFakeSteal() => Launch("Pilot Fake and Steal");
    public static void LiveSwim() => Launch("Pilot Swimming and Eggbeater");
    public static void LiveMatch() => Launch("Pilot Production Gameplay");
    public static void LiveKeeper() => Launch("Pilot Goalkeeper Catch");
    public static void LiveCenter() => Launch("Pilot Center Backhand");
    public static void LiveExclusion() => Launch("Pilot Exclusion Departure");
    public static void LiveCeremony() => Launch("Pilot Production Ceremony");
    public static void LiveReceiving() => LiveGrip();

    static void Launch(string name) => Require(EditorApplication.ExecuteMenuItem(Menu + name), name);

    public static async Task<string> CaptureComparison()
    {
        var review = Find<NextGenerationAthleteReview>();
        var pilot = review.pilot;
        var original = review.original;
        var appearance = NextGenerationAthleteSetup.LoadPilot();
        var kit = pilot.GetComponent<AthleteEquipment>();
        var metrics = new List<string>();
        using var size = new GameViewSize();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            keyboard.MakeCurrent();
            await Wait(.20f);
            Require(pilot.Animator.isHuman && pilot.Animator.avatar.isValid &&
                pilot.Animator.avatar == original.Animator.avatar && !pilot.Animator.applyRootMotion,
                "The pilot must reuse the production avatar and in-place animation.");
            metrics.AddRange(Inspect("Original preview", original));
            metrics.AddRange(Inspect("Pilot preview", pilot));
            Require(kit.NumberRenderer.enabled, "The cap number must be visible.");
            await Capture("Unity-Old-vs-New-Front");
            await Tap(keyboard, Key.Digit2);
            Require(review.View == 1, "Rear view key");
            await Capture("Unity-Old-vs-New-Rear");
            await Tap(keyboard, Key.Digit3);
            Require(review.View == 2, "Side view key");
            await Capture("Unity-Pilot-Side");
            await Tap(keyboard, Key.Digit4);
            await Capture("Unity-Pilot-Cap-On");
            await Tap(keyboard, Key.H);
            Require(!kit.CapWorn && !kit.NumberRenderer.enabled, "Cap-off hides the number and cap.");
            await Capture("Unity-Pilot-Cap-Off");
            await Tap(keyboard, Key.H);
            await Tap(keyboard, Key.Digit6);
            await Capture("Unity-Pilot-Swimwear-White");
            await Tap(keyboard, Key.T);
            var brief = ActiveParts(pilot).Single(p => p.name == "CompetitionBriefs");
            Require(brief.sharedMaterials.SequenceEqual(new[] { appearance.blue.Briefs, appearance.blue.BriefsTrim }),
                "Both blue garment regions must change through the kit.");
            await Capture("Unity-Pilot-Swimwear-Blue");
            await Tap(keyboard, Key.Digit1);
            await Tap(keyboard, Key.RightArrow);
            Require(review.CurrentMotion == 1, "The next-clip key should select actual walking.");

            for (int index = 0; index < review.motions.Length; index++)
            {
                review.SetMotion(index);
                float clipLength = review.motions[index].length;
                int first = Time.frameCount;
                await Until(() => review.MotionTime >= Mathf.Min(.05f, clipLength * .15f), 5f, "Clip never advanced");
                Vector3 wrist = pilot.RightHand.position;
                bool photographed = index is 1 or 2 or 4 or 6 or 9 or 10 or 12 or 14 or 15 or 17;
                if (photographed) await Capture($"Unity-Clip-{index:00}-A");
                await Until(() => review.MotionTime >= clipLength * .54f, clipLength + 3f, "Clip did not reach midpoint");
                if (photographed) await Capture($"Unity-Clip-{index:00}-B");
                metrics.Add($"clip {index:00} {review.motions[index].name} length {clipLength:F3}s sampled " +
                    $"{review.MotionTime:F3}s frames {Time.frameCount - first} wristDelta {(pilot.RightHand.position - wrist).magnitude:F3}m");
            }
            File.WriteAllLines(Path.Combine(Evidence, "unity-comparison-trace.txt"), metrics);
            return $"Recorded {review.motions.Length} advancing imported clips, kit toggle, two team styles and shared Avatar.";
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
        }
    }

    public static async Task<string> CaptureGrip()
    {
        var match = Find<PrototypeMatch>();
        var ball = Find<BallController>();
        var camera = Find<ArenaDeveloperCamera>();
        var selection = Find<PlayerSelection>();
        await Until(() => match.IsPlaying && camera.ViewIndex == 2 && selection.ActivePlayer != null &&
            ball.Owner == selection.ActivePlayer.Interaction && !ball.IsGathering, 28f, "Pilot hold fixture did not settle.");
        var actor = selection.ActivePlayer;
        var visual = Pilot(actor);
        var report = new List<string>();
        var charge = actor.GetComponent<ShotCharge>();
        using var size = new GameViewSize();
        int releases = 0, passes = 0;
        float releaseError = float.NaN;
        void OnRelease(SwimmerBallInteraction source, BallReleaseKind kind)
        {
            if (source != actor.Interaction) return;
            if (kind == BallReleaseKind.Pass) passes++;
            if (kind != BallReleaseKind.Shot) return;
            releases++;
            releaseError = Vector3.Distance(ball.ShotOrigin, visual.EvaluatedBallGrip);
        }
        ball.Released += OnRelease;
        try
        {
            var origin = actor.Motor.Position;
            var initial = actor.Motor.Facing;
            foreach (int angle in new[] { 0, -48, 48 })
            {
                charge.CancelCharge();
                var facing = Quaternion.AngleAxis(angle, Vector3.up) * initial;
                actor.Motor.ResetPose(origin, Quaternion.LookRotation(facing));
                await Wait(.28f);
                Require(charge.BeginCharge(), "The game rejected the pilot charge command.");
                await Wait(.43f);
                Frame(camera, Vector3.Lerp(ball.transform.position, visual.HeadPosition, .25f), facing, -1.45f, .27f);
                await Awaitable.EndOfFrameAsync();
                Require(charge.IsCharging && ball.Owner == actor.Interaction, "Space should charge without ownership change.");
                float rear = Vector3.Dot(ball.transform.position - visual.EvaluatedPalm, actor.transform.forward);
                float gap = Vector3.Distance(ball.transform.position, visual.EvaluatedBallGrip);
                report.Add($"charge yaw {angle:+0;-0;0}° rear contact {rear:F3}m grip gap {gap:F4}m " +
                    $"closest rendered hand surface to ball {(ClosestHandSurface(visual, ball) - ball.Radius):F3}m signed clearance");
                await Capture("Unity-Grip-Loaded-" + (angle + 48));
                Require(rear > .045f && gap < .025f, report.Last());
                if (angle != 48) charge.CancelCharge();
                if (angle == 48)
                {
                    Require(charge.ReleaseCharge(), "The game rejected the pilot shot command.");
                    await Until(() => ball.HasPendingThrow || releases > 0, 1f, "Shot did not reach preparation.");
                    Frame(camera, visual.HeadPosition + facing * .10f, facing, -2.2f, .52f);
                    await Capture("Unity-Shooting-Drive");
                    await Until(() => releases == 1, 1.2f, "No authoritative shot release.");
                    await Capture("Unity-Shooting-Released");
                }
            }
            report.Add($"releases {releases} releaseError {releaseError:F4}m human {ball.LastReleaseSource}");
            Require(releases == 1 && releaseError < .018f && ball.LastReleaseSource == BallActionSource.HumanInput, report.Last());
            actor.Motor.ResetPose(origin, Quaternion.LookRotation(initial));
            ball.ResetForRestart(origin + initial * .57f);
            Require(actor.Interaction.TryCollect(), "The focused repeat fixture could not restore legal possession.");
            await Until(() => !ball.IsGathering, 1.5f, "Pilot did not settle with the ball.");
            Require(actor.GetComponent<SwimmerPassing>().TryPass(), "The game rejected the pilot pass command.");
            await Until(() => passes == 1, 1.5f, "The pilot did not release a physical pass.");
            await Capture("Unity-Pilot-Pass-Released");
            report.Add($"passes {passes} source {ball.LastReleaseSource}");
            return string.Join("\n", report);
        }
        finally
        {
            File.WriteAllLines(Path.Combine(Evidence, "unity-grip-trace.txt"), report);
            ball.Released -= OnRelease;
            charge.CancelCharge();
        }
    }

    public static async Task<string> CaptureKeeper()
    {
        var match = Find<PrototypeMatch>();
        var ball = Find<BallController>();
        var camera = Find<ArenaDeveloperCamera>();
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => IsPilot(k.GetComponentInChildren<RiggedSwimmerVisual>()));
        var visual = Pilot(keeper.Identity);
        using var size = new GameViewSize();
        await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession && keeper.enabled, 30f, "Keeper fixture did not start.");
        Frame(camera, visual.HeadPosition + Vector3.up * .12f, keeper.transform.forward, 2.55f);
        await Capture("Unity-Keeper-Ready");
        await Until(() => ball.Owner == keeper.Identity.Interaction || keeper.Catches > 0, 5f, "No physical open-play goalkeeper catch.");
        await Capture("Unity-Keeper-Possession");
        string report = $"Pilot keeper cap {keeper.Identity.CapNumber}, catches {keeper.Catches}, " +
            $"save attempts {keeper.SaveAttempts}, current possession {ball.Owner == keeper.Identity.Interaction}.";
        File.WriteAllText(Path.Combine(Evidence, "unity-keeper-trace.txt"), report);
        return report;
    }

    public static async Task<string> CaptureReceiving()
    {
        var match = Find<PrototypeMatch>();
        var ball = Find<BallController>();
        var camera = Find<ArenaDeveloperCamera>();
        var selection = Find<PlayerSelection>();
        await Until(() => match.IsPlaying && camera.ViewIndex == 2 && !ball.IsGathering &&
            selection.ActivePlayer != null && ball.Owner == selection.ActivePlayer.Interaction, 26f, "The carry fixture did not stage.");
        var actor = selection.ActivePlayer;
        var visual = Pilot(actor);
        var passer = Find<PrototypeRoster>().FieldPlayers.First(player => player.Team == actor.Team && player != actor);
        var input = actor.GetComponent<SwimmerInput>();
        var stamina = actor.GetComponent<SwimmerStamina>();
        bool wasEnabled = input.enabled;
        using var size = new GameViewSize();
        try
        {
            input.enabled = false;
            var origin = actor.Motor.Position;
            var facing = actor.Motor.Facing;
            actor.Motor.SetMoveInput(new Vector2(facing.x, facing.z));
            stamina.RequestSprint(true);
            await Until(() => ball.IsDribbling, 1.7f, "The pilot did not enter the live dribble state.");
            Frame(camera, actor.Motor.Position + facing * .35f, facing, -3f, .42f);
            await Capture("Unity-Pilot-Sprint-Dribble");
            stamina.RequestSprint(false);
            if (integrated)
            {
                actor.Motor.SetMoveInput(Vector2.zero);
                await Until(() => ball.Owner == actor.Interaction && !ball.IsDribbling && !ball.IsGathering,
                    2.5f, "The original carrier did not gather from sprint dribble.");
                var receiver = passer;
                receiver.Motor.ResetPose(actor.Motor.Position + facing * 4.4f, Quaternion.LookRotation(-facing));
                Require(actor.GetComponent<SwimmerPassing>().TryPassTo(receiver, BallActionSource.Verification),
                    "The existing API rejected the pilot's outgoing pass.");
                await Until(() => ball.Owner == receiver.Interaction, 2.5f, "The teammate did not receive the pilot's physical pass.");
            }
            actor.Motor.ResetPose(origin, Quaternion.LookRotation(facing));
            var passerSpot = origin + facing * 4.5f;
            passer.Motor.ResetPose(passerSpot, Quaternion.LookRotation(-facing));
            ball.ResetForRestart(passerSpot - facing * .57f);
            Require(passer.Interaction.TryCollect(), "The teammate did not collect the staged ball.");
            await Until(() => !ball.IsGathering, 1.5f, "The teammate gather did not settle.");
            Require(passer.GetComponent<SwimmerPassing>().TryPassTo(actor, BallActionSource.Verification),
                "The existing passing API rejected the pilot receiver.");
            Frame(camera, visual.HeadPosition + facing * .28f, facing, -3.1f, .57f);
            await Until(() => visual.ReceivingHandWeight > .25f || ball.Owner == actor.Interaction,
                2f, "The pilot did not reach toward an incoming pass.");
            await Capture("Unity-Pilot-Receiving");
            await Until(() => ball.Owner == actor.Interaction, 2.5f, "The pilot did not collect the physical delivery.");
            await Capture("Unity-Pilot-Reception-Possession");
            var report = integrated ?
                "Pilot entered live sprint dribble, gathered, released a physical teammate pass and received a physical return delivery." :
                "Pilot entered live sprint dribble and acquired a physical teammate pass after an evaluated receiving pose.";
            File.WriteAllText(Path.Combine(Evidence, "unity-receiving-trace.txt"), report);
            return report;
        }
        finally
        {
            actor.Motor.SetMoveInput(Vector2.zero);
            stamina.RequestSprint(false);
            input.enabled = wasEnabled;
        }
    }

    public static async Task<string> CaptureFakeSteal()
    {
        await Until(() => Milestone30BPreview.Active30KFixture == "FakeStealPractice", 29f, "Practice did not start.");
        var actor = Find<PlayerSelection>().ActivePlayer;
        var ball = Find<BallController>();
        var visual = Pilot(actor);
        var camera = Find<ArenaDeveloperCamera>();
        var steal = actor.GetComponent<SwimmerSteal>();
        var combat = actor.GetComponent<SwimmerCombatActions>();
        var source = new object();
        var pump = typeof(SwimmerCombatActions).GetProperty("Pump", BindingFlags.Instance | BindingFlags.NonPublic);
        var lateral = pump.PropertyType.GetField("Lateral", BindingFlags.Instance | BindingFlags.NonPublic);
        float Lateral() => (float)lateral.GetValue(pump.GetValue(combat));
        using var size = new GameViewSize();
        try
        {
            await Wait(.28f);
            Frame(camera, visual.HeadPosition + Vector3.up * .08f, actor.transform.forward, 2.6f);
            Require(combat.BeginFake(source), "The game rejected the pilot fake.");
            await Until(() => Lateral() > .94f, .8f, "Fake did not reach the outward pose.");
            float outer = actor.transform.InverseTransformPoint(ball.transform.position).x;
            await Capture("Unity-Fake-Outward");
            combat.EndFake(source);
            await Until(() => Lateral() < .05f, .75f, "Fake did not return inward.");
            await Capture("Unity-Fake-Inward");
            float inner = actor.transform.InverseTransformPoint(ball.transform.position).x;
            Require(ball.Owner == actor.Interaction, "Fake changed possession.");
            Require(Mathf.Abs(outer - inner) > .23f, "Outward and inward grips must be distinct.");
            var rival = Find<PrototypeRoster>().FieldPlayers.First(p => p.Team != actor.Team &&
                p.FieldPosition == FieldPositionRole.CentreForward);
            Vector3 forward = actor.Motor.Facing;
            Vector3 position = actor.Motor.Position + forward * .90f + Vector3.Cross(Vector3.up, forward) * .22f;
            rival.Motor.ResetPose(position, Quaternion.LookRotation(-forward));
            ball.ResetForRestart(position - forward * .57f);
            Require(rival.Interaction.TryCollect(), "The staged carrier could not collect.");
            await Wait(.54f);
            var opponent = rival.Interaction;
            Frame(camera, visual.HeadPosition + Vector3.up * .10f + actor.transform.forward * .36f, actor.transform.forward, 2.7f);
            await Capture("Unity-Steal-Approach");
            Require(combat.BeginChallenge(false), "The game rejected the physical steal challenge.");
            await Until(() => steal.LastResult is StealResult.Success or StealResult.Dislodged, .8f, "Steal did not make physical contact.");
            await Capture("Unity-Steal-Contact");
            Require(ball.Owner != opponent, "Physical steal must affect possession.");
            var result = $"Pilot fake command retained possession with {Mathf.Abs(outer - inner):F3}m lateral travel. " +
                $"Swept steal result {steal.LastResult}, new owner {ball.Owner}.";
            File.WriteAllText(Path.Combine(Evidence, "unity-fake-steal-trace.txt"), result);
            return result;
        }
        finally { combat.EndFake(source, true); }
    }

    public static async Task<string> CaptureSwim()
    {
        var match = Find<PrototypeMatch>();
        var selection = Find<PlayerSelection>();
        var camera = Find<ArenaDeveloperCamera>();
        await Until(() => match.IsPlaying && camera.ViewIndex == 2 && selection.ActivePlayer != null, 28f, "Swimming fixture did not settle.");
        var actor = selection.ActivePlayer;
        var visual = Pilot(actor);
        using var size = new GameViewSize();
        var input = actor.GetComponent<SwimmerInput>();
        var stamina = actor.GetComponent<SwimmerStamina>();
        bool wasEnabled = input.enabled;
        async Task Follow(string label, float delay)
        {
            await Wait(delay);
            Frame(camera, visual.HeadPosition - Vector3.up * .18f, actor.transform.forward, 3.2f, -.35f);
            await Capture(label);
        }
        try
        {
            await Follow("Unity-Swim-Eggbeater", .22f);
            var start = actor.Motor.Position;
            var direction = actor.Motor.Facing;
            input.enabled = false;
            actor.Motor.SetMoveInput(new Vector2(direction.x, direction.z));
            await Follow("Unity-Swim-Freestyle-A", .32f);
            await Follow("Unity-Swim-Freestyle-B", .28f);
            stamina.RequestSprint(true);
            await Follow("Unity-Swim-Sprint-A", .32f);
            await Follow("Unity-Swim-Sprint-B", .28f);
            float locomotion = visual.Locomotion;
            float travel = Vector3.Distance(start, actor.Motor.Position);
            Require(travel > 1f && locomotion > 1f, $"travel {travel:F2} locomotion {locomotion:F2}");
            stamina.RequestSprint(false);
            var cross = Quaternion.AngleAxis(75f, Vector3.up) * direction;
            actor.Motor.SetMoveInput(new Vector2(cross.x, cross.z));
            await Until(() => Vector3.Angle(direction, actor.transform.forward) > 40f, 2f, "The directional swimmer turn did not resolve.");
            await Follow("Unity-Swim-Turn", .10f);
            float turn = Vector3.Angle(direction, actor.transform.forward);
            var report = $"Production motor freestyle and sprint commands. Travel {travel:F2} m, sprint locomotion {locomotion:F2}, turn {turn:F1}°.";
            File.WriteAllText(Path.Combine(Evidence, "unity-swimming-trace.txt"), report);
            return report;
        }
        finally
        {
            actor.Motor.SetMoveInput(Vector2.zero);
            stamina.RequestSprint(false);
            input.enabled = wasEnabled;
        }
    }

    public static async Task<string> CaptureMatch()
    {
        var match = Find<PrototypeMatch>();
        var ball = Find<BallController>();
        var roster = Find<PrototypeRoster>();
        await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, 30f, "The live opening did not complete.");
        Require(!HubMatchBridge.Active, "The lab should have no profile match session.");
        var pilot = roster.FieldPlayers.Select(p => p.GetComponentInChildren<RiggedSwimmerVisual>())
            .Single(IsPilot);
        var original = roster.FieldPlayers.Select(p => p.GetComponentInChildren<RiggedSwimmerVisual>()).First(p => !IsPilot(p));
        int players = roster.Members.Count();
        Require(players == 14 && Object.FindObjectsByType<BallController>().Length == 1, "Production roster and official ball counts.");
        using var size = new GameViewSize();
        await Capture("Unity-Pilot-Production-Gameplay");
        var frameTimes = new List<float>();
        for (int i = 0; i < 100; i++)
        {
            await Awaitable.NextFrameAsync();
            frameTimes.Add(Time.unscaledDeltaTime * 1000f);
        }
        frameTimes.Sort();
        string report = $"Production sprint-off and live play reached. Players {players}, one pilot, one ball. " +
            $"Pilot cap {pilot.identity.CapNumber}. Current ball owner {ball.Owner}. " +
            $"Windows Game View {Screen.width}x{Screen.height} whole frame, 100 samples: median {frameTimes[50]:F2} ms p95 {frameTimes[95]:F2} ms.";
        File.WriteAllLines(Path.Combine(Evidence, "unity-gameplay-trace.txt"),
            new[] { report }.Concat(Inspect("Live original", original)).Concat(Inspect("Live pilot", pilot)));
        return report;
    }

    public static async Task<string> CaptureCenter()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterBackhand", 25f, "Center fixture did not stage.");
        var ball = Find<BallController>();
        var center = Find<PrototypeRoster>().FieldPlayers.Single(player => IsPilot(player.GetComponentInChildren<RiggedSwimmerVisual>()));
        var visual = Pilot(center);
        using var size = new GameViewSize();
        Require(ball.Owner == center.Interaction, "The pilot center must hold the ball.");
        if (center.TryGetComponent<PrototypeSwimmerAI>(out var ai)) ai.enabled = false;
        Find<PlayerSelection>().Select(center);
        await Until(() => !ball.IsGathering, 1.5f, "The center did not finish gathering.");
        await Capture("Unity-Center-Possession");
        Require(center.Interaction.TryShoot(12f, ShotType.Normal), "The ordinary center shot request was rejected.");
        await Wait(.08f);
        await Capture("Unity-Center-Backhand-Prepare");
        await Until(() => ball.LastReleaser == center.Interaction && ball.ReleaseKind == BallReleaseKind.Shot, 1.7f, "The center did not release.");
        await Capture("Unity-Center-Backhand-Release");
        string report = $"Pilot center finish {ball.LastCenterFinish}, release pose count {visual.ReleaseAnimations}.";
        File.WriteAllText(Path.Combine(Evidence, "unity-center-trace.txt"), report);
        Require(ball.LastCenterFinish == "CenterBackhand", report);
        return report;
    }

    public static async Task<string> CaptureExclusion()
    {
        await Until(() => Milestone30BPreview.Active30K2Fixture == "CenterExclusion", 25f, "Exclusion fixture did not stage.");
        var match = Find<PrototypeMatch>();
        var outgoing = Find<PlayerSelection>().ActivePlayer;
        var visual = Pilot(outgoing);
        var camera = Find<ArenaDeveloperCamera>();
        using var size = new GameViewSize();
        await Wait(.26f);
        Require(match.Rules.TryHold(outgoing), "The existing center hold did not start.");
        await Until(() => outgoing.ActiveExclusion != null, 4f, "The evaluated hold did not award an exclusion.");
        var receipt = outgoing.ActiveExclusion;
        async Task Follow(string name, float delay, float height)
        {
            await Wait(delay);
            Frame(camera, visual.HeadPosition - Vector3.up * .15f, outgoing.Motor.Facing, 2.9f, height);
            await Capture(name);
        }
        await Follow("Unity-Exclusion-Departure-A", .2f, .55f);
        var start = outgoing.Motor.Position;
        await Follow("Unity-Exclusion-Departure-B", .78f, .15f);
        float distance = Vector3.Distance(start, outgoing.Motor.Position);
        await Until(() => receipt.ArrivedAtGate, 22f, "The outgoing pilot did not reach the rope-side gate.");
        await Follow("Unity-Exclusion-Gate", .06f, .38f);
        string report = $"Pilot cap {outgoing.CapNumber}, physical exclusion {receipt.ArrivedAtGate}, " +
            $"measured departure travel {distance:F2}m, remaining sanction {receipt.Remaining:F2}s.";
        File.WriteAllText(Path.Combine(Evidence, "unity-exclusion-trace.txt"), report);
        return report;
    }

    public static async Task<string> CaptureCeremony()
    {
        var intro = Find<PreMatchPresentation>();
        var pilot = Find<PrototypeRoster>().FieldPlayers.Select(player => player.GetComponentInChildren<RiggedSwimmerVisual>()).Single(IsPilot);
        var pilotMesh = pilot.GetComponentsInChildren<SkinnedMeshRenderer>().Single(p => p.name == "AthleteBody").sharedMesh;
        using var size = new GameViewSize();
        await Until(() => intro.Stage == PreMatchStage.TeamWalkout, 18f, "The original walkout did not begin.");
        int copies = Object.FindObjectsByType<SkinnedMeshRenderer>().Count(r => r.sharedMesh == pilotMesh && r.enabled);
        Require(copies > 0, "The production ceremony did not copy the pilot's visual.");
        await Wait(.45f);
        await Capture("Unity-Ceremony-Walkout");
        await Until(() => intro.Stage == PreMatchStage.FormalLineup, 32f, "The original lineup did not begin.");
        await Until(() => intro.FeaturedLineupPlayer == pilot.identity || intro.Stage != PreMatchStage.FormalLineup,
            12f, "The lineup did not reach the pilot.");
        if (intro.FeaturedLineupPlayer == pilot.identity) await Capture("Unity-Ceremony-Lineup-Pilot");
        else await Capture("Unity-Ceremony-Lineup-Transition");
        await Until(() => intro.Stage == PreMatchStage.PoolEntry, 35f, "The real pool entry did not begin.");
        await Capture("Unity-Ceremony-Pool-Entry-A");
        await Until(() => intro.PoolEntryContacts > 0, 7f, "No real presentation contact with water.");
        await Capture("Unity-Ceremony-Pool-Entry-B");
        string report = $"Observed {copies} enabled pilot mesh copies during walkout, production lineup and " +
            $"{intro.PoolEntryContacts} entry contacts by the final capture. Full ceremony handoff covered separately by the live short match after Skip.";
        File.WriteAllText(Path.Combine(Evidence, "unity-ceremony-trace.txt"), report);
        return report;
    }

    public static string State() => $"Scene {EditorSceneManager.GetActiveScene().path}, " +
        $"dirty {EditorSceneManager.GetActiveScene().isDirty}, playing {EditorApplication.isPlaying}, " +
        $"entry {AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene)}";

    static SkinnedMeshRenderer[] ActiveParts(RiggedSwimmerVisual visual) =>
        visual.GetComponentsInChildren<SkinnedMeshRenderer>().Where(p => p.enabled).ToArray();

    static IEnumerable<string> Inspect(string label, RiggedSwimmerVisual visual)
    {
        foreach (var part in ActiveParts(visual))
            yield return $"{label} {part.name}: {part.sharedMesh.vertexCount} vertices, " +
                $"{Enumerable.Range(0, part.sharedMesh.subMeshCount).Sum(i => (long)part.sharedMesh.GetIndexCount(i)) / 3} triangles, " +
                $"{part.bones.Length} weighted bones, {part.sharedMaterials.Length} materials";
    }

    static bool IsPilot(RiggedSwimmerVisual visual) => visual != null &&
        visual.GetComponentsInChildren<SkinnedMeshRenderer>().Any(p => p.sharedMesh != null &&
            (integrated ? p.name == "AthleteBody" && AssetDatabase.GetAssetPath(p.sharedMesh).Contains("/Integrated Pilot/") :
                p.name == "CompetitionBriefs" && p.sharedMesh.subMeshCount == 2));

    static float ClosestHandSurface(RiggedSwimmerVisual visual, BallController ball)
    {
        var body = ActiveParts(visual).Single(part => part.name == "AthleteBody");
        var baked = new Mesh();
        try
        {
            body.BakeMesh(baked);
            return baked.vertices.Select(body.transform.TransformPoint)
                .Where(point => Vector3.Distance(visual.RightHand.position, point) < .29f)
                .Min(point => Vector3.Distance(point, ball.transform.position));
        }
        finally
        {
            Object.Destroy(baked);
        }
    }

    static RiggedSwimmerVisual Pilot(SwimmerIdentity athlete)
    {
        var visual = athlete.GetComponentInChildren<RiggedSwimmerVisual>();
        Require(IsPilot(visual) && visual.SupportsEvaluatedGrip, "The selected athlete must be the equipped, evaluated pilot.");
        return visual;
    }

    static void Frame(ArenaDeveloperCamera camera, Vector3 focus, Vector3 facing, float distance, float height = .70f)
    {
        var point = camera.viewpoints[2];
        point.position = focus - Vector3.Cross(Vector3.up, facing) * distance + facing * .58f + Vector3.up * height;
        point.LookAt(focus);
        camera.GetComponent<Camera>().fieldOfView = 38f;
        camera.SetView(2);
    }

    static async Task Capture(string name)
    {
        await Awaitable.NextFrameAsync();
        await Awaitable.EndOfFrameAsync();
        var path = Path.GetFullPath(Path.Combine(Evidence, name + ".png"));
        ScreenCapture.CaptureScreenshot(path);
        await Awaitable.NextFrameAsync();
    }

    static async Task Tap(Keyboard keyboard, Key key)
    {
        await SetKeys(keyboard, key);
        await SetKeys(keyboard);
    }

    static async Task SetKeys(Keyboard keyboard, params Key[] keys)
    {
        keyboard.MakeCurrent();
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        await Wait(.08f);
    }

    static async Task Wait(float seconds)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
    }

    static async Task Until(Func<bool> predicate, float seconds, string description)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!predicate())
        {
            Require(EditorApplication.isPlaying && Time.realtimeSinceStartup < deadline, description);
            await Awaitable.NextFrameAsync();
        }
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>() ??
        throw new InvalidOperationException($"The test scene has no {typeof(T).Name}.");

    static void Require(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }

    sealed class GameViewSize : IDisposable
    {
        const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        readonly EditorWindow window;
        readonly PropertyInfo selection;
        readonly object group;
        readonly int previous, temporary;

        public GameViewSize()
        {
            var assembly = typeof(UnityEditor.Editor).Assembly;
            var type = assembly.GetType("UnityEditor.GameView");
            window = EditorWindow.GetWindow(type);
            selection = type.GetProperty("selectedSizeIndex", Flags);
            var sizesType = assembly.GetType("UnityEditor.GameViewSizes");
            var sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance", Flags).GetValue(null);
            group = sizesType.GetMethod("GetGroup", Flags).Invoke(sizes,
                new[] { type.GetProperty("currentSizeGroupType", Flags).GetValue(window) });
            var sizeType = Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution");
            var size = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), sizeType, 1280, 720, "33A temporary verification");
            previous = (int)selection.GetValue(window);
            group.GetType().GetMethod("AddCustomSize", Flags).Invoke(group, new[] { size });
            temporary = (int)group.GetType().GetMethod("GetTotalCount", Flags).Invoke(group, null) - 1;
            selection.SetValue(window, temporary);
            window.Focus();
        }

        public void Dispose()
        {
            selection.SetValue(window, previous);
            group.GetType().GetMethod("RemoveCustomSize", Flags).Invoke(group, new object[] { temporary });
        }
    }
}

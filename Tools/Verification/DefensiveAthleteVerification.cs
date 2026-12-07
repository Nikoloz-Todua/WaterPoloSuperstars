using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class DefensiveAthleteVerification
{
    const string Output = "docs/Evidence/Milestone33A5D/";
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    public static async Task<string> Keeper()
    {
        var blue = await QuickMatch("Keeper-Blue", (match, ball, notes) => VerifyKeeper(match, ball, notes, PrototypeTeam.Blue));
        var white = await QuickMatch("Keeper-White", (match, ball, notes) => VerifyKeeper(match, ball, notes, PrototypeTeam.White));
        return blue + "\n" + white;
    }

    public static Task<string> Field() => QuickMatch("Field-Defense", VerifyField);
    public static Task<string> Grip() => QuickMatch("Keeper-Grip", VerifyGrip);
    public static Task<string> Substitution() => QuickMatch("Defense-Substitution", async (match, ball, notes) =>
    {
        var team = Object.FindAnyObjectByType<PlayerSelection>().HumanTeam;
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team == team);
        var slot = keeper.Identity;
        var visual = slot.GetComponentInChildren<RiggedSwimmerVisual>();
        int previous = slot.CapNumber;
        string replacement = match.Rules.Replacements(slot).Single();
        Require(match.Rules.RequestSubstitution(slot, replacement), "Keeper exchange accepted an eligible reserve");
        await Until(() => slot.EligibleForPlay && slot.CapNumber != previous, "Keeper reserve enters through the physical exchange", 42f);
        Require(slot.GetComponent<PrototypeGoalkeeper>() == keeper && slot.GetComponentInChildren<RiggedSwimmerVisual>() == visual,
            "Reserve uses the same goalkeeper authority and production rig");
        await GameView("Keeper-Substitution");
        notes.Add($"Keeper #{previous} was replaced by #{slot.CapNumber} in the original goalkeeper slot and rig.");
    });

    public static async Task<string> Rules()
    {
        var penalty = await QuickMatch("Defense-Penalty", async (match, ball, notes) =>
        {
            var roster = Object.FindAnyObjectByType<PrototypeRoster>();
            var human = Object.FindAnyObjectByType<PlayerSelection>().HumanTeam;
            foreach (var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled = false;
            var taker = roster.FieldPlayers.First(p => p.Team == human);
            var offender = roster.FieldPlayers.First(p => p.Team != human);
            var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team != human);
            var goal = keeper.DefendedGoal.transform;
            await Claim(match, ball, taker, goal.position - goal.forward * 4f, goal.forward);
            Park(offender, taker.Motor.Position - goal.forward * .80f, goal.forward);
            var charge = taker.GetComponent<ShotCharge>();
            Require(charge.BeginCharge(), "Visible shooting preparation");
            Require(match.Rules.ReportContact(offender, taker, IllegalContact.Push) && match.IsPlaying, "Existing advantage delayed the penalty whistle");
            await Until(() => match.Phase == MatchPhase.PenaltyReady, "Penalty reaches ready phase");
            float atFive = goal.InverseTransformPoint(taker.Motor.Position).z;
            Require(Mathf.Abs(atFive + 5f) < .06f && offender.PersonalFouls == 1, "Five-metre placement and foul recorded");
            await GameView("Penalty-Ready");
            Require(taker.Interaction.TryShoot(11.5f, ShotType.Normal), "Eligible taker can release");
            await Until(() => match.Phase == MatchPhase.PenaltyFlight, "Existing penalty flight phase");
            int prior = keeper.SaveAttempts;
            await Until(() => match.Phase != MatchPhase.PenaltyFlight, "Physical penalty resolved");
            notes.Add($"Delay, five-metre placement ({atFive:F2}), one personal foul and penalty release passed. Keeper attempted {keeper.SaveAttempts - prior}. Final phase {match.Phase}.");
        });
        var exclusion = await QuickMatch("Defense-Exclusion", async (match, ball, notes) =>
        {
            var roster = Object.FindAnyObjectByType<PrototypeRoster>();
            var fields = roster.FieldPlayers;
            var attacker = fields.First(p => p.Team == PrototypeTeam.Blue);
            var victim = fields.First(p => p.Team == attacker.Team && p != attacker);
            var offender = fields.First(p => p.Team != attacker.Team);
            foreach (var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled = false;
            await Claim(match, ball, attacker, new Vector3(-2f, 0f, -4.5f), Vector3.forward);
            Park(victim, new Vector3(0f, 0f, -4.5f), Vector3.forward);
            Park(offender, victim.Motor.Position + Vector3.right * .78f, Vector3.left);
            Require(match.Rules.ReportContact(offender, victim, IllegalContact.Hold), "Existing close off-ball hold is penalized");
            Require(offender.ActiveExclusion != null && !offender.EligibleForPlay, "The excluded defender becomes ineligible");
            await GameView("Exclusion-Decision");
            notes.Add("An off-ball hold entered the existing exclusion system and removed the defender from eligibility.");
        });
        return penalty + "\n" + exclusion;
    }

    static async Task VerifyGrip(PrototypeMatch match, BallController ball, List<string> notes)
    {
        var roster = Object.FindAnyObjectByType<PrototypeRoster>();
        var human = Object.FindAnyObjectByType<PlayerSelection>().HumanTeam;
        foreach (var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled = false;
        foreach (var outlet in Object.FindObjectsByType<GoalkeeperDistribution>()) outlet.enabled = false;
        var regions = File.ReadLines("docs/Evidence/Milestone33A5C3/Right-hand-samples.csv").Skip(1)
            .Select(line => line.Split(',')).GroupBy(line => line[0])
            .ToDictionary(g => g.Key, g => g.Select(row => int.Parse(row[1])).ToArray());
        var rows = new List<string> { "team,elapsed,ball_y,palm_normal_y,center_error_mm,region,nearest_skin_mm" };
        var mesh = new Mesh();
        var vertices = new List<Vector3>();
        using var film = new Film(match);
        try
        {
            foreach (var keeper in roster.Members.Where(p => !p.IsFieldPlayer))
            {
                await Probe(notes, keeper.Team + " grip and outlet", async () =>
                {
                    var rig = keeper.GetComponentInChildren<RiggedSwimmerVisual>();
                    var skin = rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.name == "AthleteBody");
                    Vector3 point = keeper.Motor.Position;
                    Vector3 facing = keeper.Motor.Facing;
                    await Claim(match, ball, keeper, point, facing, settle: false);
                    float initial = Time.time;
                    float lowest = float.PositiveInfinity;
                    for (int i = 0; i < 30; i++)
                    {
                        await Awaitable.EndOfFrameAsync();
                        skin.BakeMesh(mesh);
                        mesh.GetVertices(vertices);
                        foreach (var (region, indices) in regions)
                        {
                            float signed = indices.Min(index => Vector3.Distance(skin.transform.TransformPoint(vertices[index]), ball.PhysicsPosition) - ball.Radius) * 1000f;
                            lowest = Mathf.Min(lowest, signed);
                            rows.Add(FormattableString.Invariant($"{keeper.Team},{Time.time - initial:F4},{ball.PhysicsPosition.y:F4},{rig.EvaluatedPalmNormal.y:F4},{Vector3.Distance(ball.PhysicsPosition, rig.EvaluatedBallGrip) * 1000f:F2},{region},{signed:F2}"));
                        }
                        if (i < 20 && i % 5 == 0) film.Frame(keeper, ball, i < 10 ? 0 : 1, true);
                    }
                    Require(ball.Owner == keeper.Interaction && rig.EvaluatedPalmNormal.y < -.65f, "Keeper retained the palm-down hold");
                    var receiver = roster.FieldPlayers.First(p => p.Team == keeper.Team);
                    Park(receiver, keeper.Motor.Position + facing * 5.1f, -facing);
                    var source = keeper.Team == human ? BallActionSource.HumanInput : BallActionSource.TacticalAI;
                    Require(keeper.GetComponent<SwimmerPassing>().TryPassTo(receiver, source), "Outlet command accepted");
                    for (int i = 0; i < 4; i++)
                    {
                        await Advance(.065f);
                        await Awaitable.EndOfFrameAsync();
                        film.Frame(keeper, ball, 1, true);
                    }
                    film.Save("Keeper-" + keeper.Team + "-Grip-to-Outlet");
                    Require(ball.LastReleaser == keeper.Interaction && ball.ReleaseKind == BallReleaseKind.Pass, "Keeper released a physical pass");
                    notes.Add($"{keeper.Team}: 30 consecutive skin samples, minimum signed distance {lowest:F2} mm, outlet released.");
                });
            }
        }
        finally { Object.Destroy(mesh); }
        File.WriteAllLines(Output + "Keeper-Grip-contact.csv", rows);
    }

    static async Task VerifyField(PrototypeMatch match, BallController ball, List<string> notes)
    {
        var roster = Object.FindAnyObjectByType<PrototypeRoster>();
        var selection = Object.FindAnyObjectByType<PlayerSelection>();
        var defender = roster.FieldPlayers.First(p => p.Team == selection.HumanTeam);
        var opponent = roster.FieldPlayers.First(p => p.Team != defender.Team);
        var combat = defender.GetComponent<SwimmerCombatActions>();
        var rig = defender.GetComponentInChildren<RiggedSwimmerVisual>();
        var pose = typeof(RiggedSwimmerVisual).GetField("fieldHand", Private);
        var palm = pose.FieldType.GetField("Palm", Private);
        var weight = pose.FieldType.GetField("Weight", Private);
        var beginFlight = typeof(BallController).GetMethod("BeginFlight", Private);
        foreach (var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled = false;
        using var film = new Film(match);
        using var fieldCost = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Water Polo Field Contact", 800);
        var center = new Vector3(-2f, 0f, -4.5f);
        foreach (int side in new[] { -1, 1 })
        {
            await Probe(notes, "Directional block " + side, async () =>
            {
                Vector3 across = Vector3.right * side;
                await Claim(match, ball, opponent, center + across * 1.12f + Vector3.forward * 2.1f, Vector3.back);
                Park(defender, center, Vector3.forward);
                selection.Select(defender);
                defender.GetComponent<SwimmerInput>().enabled = false;
                string label = side < 0 ? "Block-Left" : "Block-Right";
                var button = new object();
                Require(combat.BeginBlock(button), "BLOCK command accepted");
                film.Frame(defender, ball, 0, false);
                await Advance(.17f);
                await Awaitable.EndOfFrameAsync();
                float difference = rig.RightHand.position.y - rig.LeftHand.position.y;
                Require(difference * side > .14f, $"One selected hand is elevated by {difference * side:F3} m");
                film.Frame(defender, ball, 0, false);
                await Advance(.18f);
                film.Frame(defender, ball, 1, false);
                Require((float)weight.GetValue(pose.GetValue(rig)) >= .40f, "A committed arm supplies its evaluated contact");
                int impacts = 0;
                void Hit(BallImpactEvent impact) { if (impact.Kind == BallImpactKind.Save && impact.Outgoing.sqrMagnitude > 1f) impacts++; }
                ball.Contact += Hit;
                try
                {
                    Require(opponent.Interaction.TryShoot(15f, ShotType.Normal, BallActionSource.TacticalAI), "Opposing shot accepted");
                    await Until(() => ball.Owner == null && ball.LastReleaser == opponent.Interaction, "Opposing shot released");
                    Vector3 at = (Vector3)palm.GetValue(pose.GetValue(rig));
                    Vector3 start = at + Vector3.forward * .44f + Vector3.up * .005f;
                    if (side > 0) start += Vector3.right * 1.05f;
                    ball.transform.position = start;
                    Physics.SyncTransforms();
                    beginFlight.Invoke(ball, new object[] { start, Vector3.back * 15f });
                    for (int i = 0; i < 4; i++)
                    {
                        await Advance(.038f);
                        await Awaitable.EndOfFrameAsync();
                        film.Frame(defender, ball, i % 2, false);
                    }
                }
                finally { ball.Contact -= Hit; combat.EndBlock(button); }
                await Advance(.26f);
                film.Frame(defender, ball, 1, false);
                film.Save(label);
                Require(impacts == (side < 0 ? 1 : 0), $"Expected physical outcome, observed {impacts} deflections");
                notes.Add($"{label}: wrist height difference {Mathf.Abs(difference):F3} m, {impacts} physical deflections, release and recovery.");
                await Advance(.24f);
            });
        }
        notes.Add($"Field contact p95 during measured block frames {Marker(fieldCost, 1e-6, activeOnly: true):F4} ms.");

        foreach (var sample in new[] { ("Steal-Human-Left", true, -1f, false),
            ("Steal-Human-Miss", true, 1f, true), ("Steal-AI-Right", false, 1f, false) })
        {
            await Probe(notes, sample.Item1, async () =>
            {
                bool human = sample.Item2;
                var actor = human ? defender : opponent;
                var carrier = human ? opponent : defender;
                await Claim(match, ball, carrier, center, Vector3.forward);
                if (human) selection.Select(actor);
                var actions = actor.GetComponent<SwimmerCombatActions>();
                var outcome = actor.GetComponent<SwimmerSteal>();
                Vector3 side = Vector3.Cross(Vector3.up, Vector3.back) * sample.Item3;
                Vector3 actual = ball.transform.position;
                Vector3 start = actual + Vector3.forward * (sample.Item4 ? 1.52f : .63f) - side * .11f;
                start.y = 0f;
                Park(actor, start, Vector3.back);
                await Advance(.06f);
                if (human) Require(actions.BeginChallenge(false), "Human STEAL accepted");
                else Require((bool)typeof(SwimmerCombatActions).GetMethod("BeginChallenge", Private, null,
                    new[] { typeof(bool), typeof(bool) }, null).Invoke(actions, new object[] { false, true }), "Tactical STEAL accepted");
                var chosenArm = typeof(SwimmerCombatActions).GetField("leftStealArm", Private);
                bool? observedLeft = null;
                for (int i = 0; i < 8; i++)
                {
                    await Advance(.065f);
                    await Awaitable.EndOfFrameAsync();
                    observedLeft ??= (bool?)chosenArm.GetValue(actions);
                    film.Frame(actor, ball, i % 3 == 0 ? 1 : 0, false);
                }
                film.Save(sample.Item1);
                Require(observedLeft == (sample.Item3 < 0f), $"Observed {(observedLeft == true ? "left" : "right")} reach");
                notes.Add($"{sample.Item1}: {(observedLeft == true ? "left" : "right")} reach, {outcome.LastResult}, owner {ball.Owner?.name ?? "none"}.");
                if (sample.Item4) Require(ball.Owner == carrier.Interaction, "A missed reach leaves ownership unchanged");
                else Require(outcome.LastResult is StealResult.Success or StealResult.Dislodged, "The reachable ball was played");
                if (!sample.Item4 && ball.Owner == actor.Interaction)
                {
                    var source = human ? BallActionSource.HumanInput : BallActionSource.TacticalAI;
                    if (human)
                    {
                        var receiver = roster.FieldPlayers.First(p => p != actor && p.Team == actor.Team);
                        Park(receiver, actor.Motor.Position + actor.Motor.Facing * 4.8f, -actor.Motor.Facing);
                        Require(actor.GetComponent<SwimmerPassing>().TryPassTo(receiver, source), "Steal-to-pass command accepted");
                        await Until(() => ball.LastReleaser == actor.Interaction && ball.ReleaseKind == BallReleaseKind.Pass, "Pass left the new owner's hand");
                        notes.Add("Steal-to-pass completed one live release.");
                    }
                    else
                    {
                        Require(actor.Interaction.TryShoot(12f, ShotType.Normal, source), "Steal-to-shot command accepted");
                        await Until(() => ball.LastReleaser == actor.Interaction && ball.ReleaseKind == BallReleaseKind.Shot, "Shot left the new owner's hand");
                        notes.Add("Steal-to-shot completed one live release.");
                    }
                }
                await Advance(.65f);
            });
        }

        await Probe(notes, "Reach for a leading dribble", async () =>
        {
            await Claim(match, ball, opponent, center - Vector3.forward * 1.8f, Vector3.forward);
            selection.Select(defender);
            defender.GetComponent<SwimmerInput>().enabled = false;
            var stamina = opponent.GetComponent<SwimmerStamina>();
            opponent.Motor.SetMoveInput(Vector2.up, usePossessionFacing: true);
            stamina.RequestSprint(true);
            try
            {
                await Until(() => ball.IsDribbling, "Carrier leads the physical ball");
                Vector3 leap = ball.PhysicsPosition + Vector3.forward * 1.10f - Vector3.right * .24f;
                leap.y = 0f;
                Park(defender, leap, Vector3.back);
                var steal = defender.GetComponent<SwimmerSteal>();
                bool loose = false;
                void OnPossession(SwimmerBallInteraction before, SwimmerBallInteraction after) => loose |= before == opponent.Interaction && after == null;
                ball.PossessionChanged += OnPossession;
                try
                {
                    Require(combat.BeginChallenge(false), "Steal at an exposed leading ball accepted");
                    for (int i = 0; i < 8; i++)
                    {
                        await Advance(.047f);
                        await Awaitable.EndOfFrameAsync();
                        film.Frame(defender, ball, i % 3 == 0 ? 1 : 0, false);
                    }
                    film.Save("Steal-Leading-Dribble");
                    Require(loose && steal.LastResult == StealResult.Dislodged, $"Expected loose ball, observed {steal.LastResult}");
                    notes.Add("Leading dribble went loose after contact, with no direct ownership transfer.");
                }
                finally { ball.PossessionChanged -= OnPossession; }
            }
            finally { opponent.Motor.SetMoveInput(Vector2.zero); stamina.RequestSprint(false); }
        });

        await Probe(notes, "Tactical AI one-arm block", async () =>
        {
            var team = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == opponent.Team);
            Vector3 towardGoal = team.DefendedGoal.transform.forward;
            Vector3 across = Vector3.Cross(Vector3.up, towardGoal);
            Vector3 zone = team.DefendedGoal.transform.position - towardGoal * 7.6f;
            await Claim(match, ball, defender, zone - towardGoal * 2.9f, towardGoal);
            Park(opponent, zone + across * .24f, -towardGoal);
            var defendingRig = opponent.GetComponentInChildren<RiggedSwimmerVisual>();
            Require(defender.Interaction.TryShoot(10.5f, ShotType.Normal), "Live shot initiated near an AI defender");
            await Until(() => ball.LastReleaser == defender.Interaction && ball.ReleaseKind == BallReleaseKind.Shot, "Shoot beside the tactical lane");
            await Until(() => Mathf.Abs(defendingRig.RightHand.position.y - defendingRig.LeftHand.position.y) > .13f,
                "The tactical nomination raises one arm", 1.25f);
            await Awaitable.EndOfFrameAsync();
            film.Frame(opponent, ball, 0, false);
            await Advance(.095f);
            film.Frame(opponent, ball, 1, false);
            await Advance(.30f);
            film.Frame(opponent, ball, 0, false);
            film.Save("Block-AI");
            notes.Add("Tactical AI nominated the field defender and raised one arm on the actual shot.");
        });

        await Probe(notes, "Actual pass and receive", async () =>
        {
            await Claim(match, ball, defender, center, Vector3.forward);
            var teammate = roster.FieldPlayers.First(p => p != defender && p.Team == defender.Team);
            Park(teammate, center + Vector3.forward * 5.1f, Vector3.back);
            Require(defender.GetComponent<SwimmerPassing>().TryPassTo(teammate), "Ordinary pass command accepted");
            await Until(() => ball.Owner == teammate.Interaction, "Swept receive transfers the ball to the target");
            notes.Add("A 5.1 m dry pass reached the intended field player with swept possession.");
        });

        await Probe(notes, "Challenged opposing pass", async () =>
        {
            await Claim(match, ball, opponent, center + Vector3.forward * 2.8f, Vector3.back);
            var target = roster.FieldPlayers.First(p => p != opponent && p.Team == opponent.Team);
            Park(target, center - Vector3.forward * 3.0f, Vector3.forward);
            Park(defender, center - Vector3.right * .19f, Vector3.forward);
            selection.Select(defender);
            defender.GetComponent<SwimmerInput>().enabled = false;
            bool deflection = false;
            void Impact(BallImpactEvent value) => deflection |= value.Kind == BallImpactKind.Save && value.Outgoing.sqrMagnitude > .1f;
            ball.Contact += Impact;
            try
            {
                Require(opponent.GetComponent<SwimmerPassing>().TryPassTo(target, BallActionSource.TacticalAI), "Opposing pass was released physically");
                await Until(() => ball.Owner == defender.Interaction || combat.CanSteal && ball.Owner == null, "Opposing pass reaches the defender's approach");
                if (ball.Owner == null) Require(combat.BeginChallenge(false), "Field reach can challenge a moving opposing pass");
                for (int i = 0; i < 6; i++)
                {
                    await Advance(.052f);
                    await Awaitable.EndOfFrameAsync();
                    film.Frame(defender, ball, i < 3 ? 0 : 1, false);
                }
                film.Save("Steal-Passing-Lane");
                Require(deflection || ball.Owner == defender.Interaction, "Existing receive or reached deflection resolves the opposing pass");
                notes.Add(deflection ? "An opposing airborne pass was deflected." : "The defender intercepted the opposing pass through the existing swept receive.");
            }
            finally { ball.Contact -= Impact; }
        });

        await Probe(notes, "Mobile reach for a floating ball", async () =>
        {
            await Claim(match, ball, defender, center, Vector3.forward);
            var mobile = Object.FindAnyObjectByType<MobileMatchControls>();
            var steal = defender.GetComponent<SwimmerSteal>();
            await Until(() => steal.CanAttempt, "The preceding pass challenge cooldown elapsed");
            Vector3 point = center + Vector3.forward * 1.36f + Vector3.left * .08f;
            ball.ResetForRestart(point);
            await Advance(.07f);
            Require(ball.Owner == null && mobile.CanUse(MobileMatchAction.Steal) && mobile.Begin(MobileMatchAction.Steal),
                "The existing mobile slot accepts a free-ball reach");
            await Advance(.10f);
            await Awaitable.EndOfFrameAsync();
            film.Frame(defender, ball, 0, false);
            defender.Motor.SetMoveInput(Vector2.up);
            await Until(() => ball.Owner == defender.Interaction, "Moving into reach uses the existing loose pickup");
            defender.Motor.SetMoveInput(Vector2.zero);
            await Awaitable.EndOfFrameAsync();
            film.Frame(defender, ball, 1, false);
            film.Save("Steal-Floating-Ball");
            notes.Add("Mobile STEAL started a floating-ball reach. The normal loose pickup acquired the ball once the swimmer moved in.");
        });

        await Probe(notes, "Swim, sprint gather and shot", async () =>
        {
            await Claim(match, ball, defender, center, Vector3.forward);
            var stamina = defender.GetComponent<SwimmerStamina>();
            defender.Motor.SetMoveInput(Vector2.up, usePossessionFacing: true);
            try
            {
                await Until(() => defender.Motor.Velocity.magnitude > 1.35f, "Ordinary swim with possession");
                stamina.RequestSprint(true);
                await Until(() => stamina.IsSprinting && ball.IsDribbling, "Sprint leads the one physical ball");
                await GameView("Field-Sprint-Dribble");
            }
            finally { stamina.RequestSprint(false); defender.Motor.SetMoveInput(Vector2.zero); }
            await Until(() => ball.Owner == defender.Interaction && !ball.IsDribbling && !ball.IsGathering, "Sprint release gathers the same ball");
            Require(defender.Interaction.TryShoot(12f), "Shot from the gathered ball is accepted");
            await Until(() => ball.LastReleaser == defender.Interaction && ball.ReleaseKind == BallReleaseKind.Shot, "Shot from sprint gather releases");
            notes.Add("Possession swim, sprint leading ball, stop gather and physical shot passed.");
        });

        await Probe(notes, "Existing ordinary-foul authority", async () =>
        {
            await Claim(match, ball, opponent, center, Vector3.forward);
            Park(defender, center + Vector3.forward * .79f, Vector3.back);
            Require(match.Rules.ReportContact(defender, opponent, IllegalContact.Push), "MatchRules accepted close ordinary push");
            Require(match.Phase is MatchPhase.FreeThrowSetup or MatchPhase.FreeThrowReady, "Ordinary push used existing free-throw phase");
            notes.Add("Close push reported to MatchRules entered the existing ordinary free-throw phase.");
            await GameView("Field-Ordinary-Foul");
        });
    }

    public static async Task<string> Studio()
    {
        var hub = Object.FindAnyObjectByType<HubView>();
        Require(Application.isPlaying && hub != null, "Start Boot and wait for MainLobby");
        if (hub.Page != "Lobby") hub.Show("Lobby");
        Pointer(hub.home.team);
        await Until(() => hub.Page == "Tactics", "Team page");
        Button studio = Object.FindObjectsByType<Button>().First(b => b.name == "OpenAthleteStudio");
        Pointer(studio);
        await Until(() => Object.FindAnyObjectByType<AthleteStudioStage>() != null, "Athlete Studio route");
        var stage = Object.FindAnyObjectByType<AthleteStudioStage>();
        Require(stage.PreviewAthlete.name.Contains("002"), "Studio shares WPS Athlete 002");
        var notes = new List<string>();
        foreach (string move in new[] { "Goalkeeper", "Block", "Steal", "Possession", "Receive" })
        {
            var button = Object.FindObjectsByType<Button>().FirstOrDefault(b => b.name.StartsWith("Motion", StringComparison.Ordinal) &&
                b.GetComponentInChildren<TMPro.TMP_Text>().text == move);
            if (button == null) { notes.Add(move + " button unavailable."); continue; }
            Pointer(button);
            await Until(() => stage.MotionTime > .46f, move + " advancing");
            await GameView("Studio-" + move);
            if (move is "Block" or "Steal" or "Goalkeeper")
            {
                await Until(() => stage.MotionTime > 1.68f, move + " second variation advances");
                await GameView("Studio-" + move + "-Second");
            }
            notes.Add(move + " selected and advanced through its actual preview.");
        }
        Pointer(Object.FindObjectsByType<Button>().Single(b => b.name == "Playback1"));
        float paused = stage.MotionTime;
        await Advance(.2f);
        Require(Mathf.Approximately(paused, stage.MotionTime), "Pause holds the pose");
        Pointer(Object.FindObjectsByType<Button>().Single(b => b.name == "Playback5"));
        Pointer(Object.FindObjectsByType<Button>().Single(b => b.name == "Playback2"));
        await Until(() => stage.MotionTime > .08f, "Quarter speed replay advances");
        Require(Mathf.Approximately(stage.Speed, .25f), "Quarter speed is active");
        notes.Add("Pointer pause, quarter speed and replay passed.");
        File.WriteAllLines(Output + "Studio-summary.txt", notes);
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var inputSettings = InputSystem.settings;
        var background = inputSettings.backgroundBehavior;
        try
        {
            inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            await Until(() => hub.Page != "Athlete Studio", "Escape closes Athlete Studio");
            hub.Show("Lobby");
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            inputSettings.backgroundBehavior = background;
        }
        return string.Join("\n", notes);
    }

    static void Pointer(Button button)
    {
        var input = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(button.gameObject, input, ExecuteEvents.pointerClickHandler);
    }

    static async Task VerifyKeeper(PrototypeMatch match, BallController ball, List<string> notes, PrototypeTeam team)
    {
        var roster = Object.FindAnyObjectByType<PrototypeRoster>();
        var keepers = Object.FindObjectsByType<PrototypeGoalkeeper>().Where(k => k.Identity.Team == team).ToArray();
        var beginFlight = typeof(BallController).GetMethod("BeginFlight", Private);
        foreach (var outlet in Object.FindObjectsByType<GoalkeeperDistribution>()) outlet.enabled = false;
        foreach (var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled = false;
        using var film = new Film(match);
        using var physics = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics.Simulate", 800);
        using var keeperCost = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Water Polo Keeper Contact", 800);
        using var arms = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Water Polo Arm Contact", 800);
        using var fingers = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Water Polo Calibrated Fingers", 800);
        using var alloc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 800);
        var intervals = new List<double>(720);
        var rows = new List<string> { "scenario,time,ball_local_x,ball_y,ball_local_z,head_y,left_wrist_y,right_wrist_y,attempts,catches,deflections,owner" };

        foreach (var keeper in keepers)
        {
            await Probe(notes, keeper.Identity.Team + " ready tracking", async () =>
            {
                Transform goal = keeper.DefendedGoal.transform;
                Vector3 lane = -goal.forward;
                var shooter = roster.FieldPlayers.First(p => p.Team != keeper.Identity.Team);
                await Claim(match, ball, shooter, goal.TransformPoint(new Vector3(-2.1f, 0f, -6f)), goal.forward);
                await Advance(.28f);
                Vector3 initial = keeper.Identity.Motor.Position;
                film.Frame(keeper.Identity, ball, 0, false);
                Park(shooter, goal.TransformPoint(new Vector3(2.1f, 0f, -6f)), goal.forward);
                await Advance(.62f);
                film.Frame(keeper.Identity, ball, 1, false);
                film.Save(keeper.Identity.Team + "-Ready-Tracking");
                notes.Add($"{keeper.Identity.Team} tracked {Vector3.Dot(keeper.Identity.Motor.Position - initial, goal.right):F3} m along the goal. Pool facing {lane}.");
            });
            foreach (var shot in new[] { ("Central", 0f, .30f, 0f, 10.5f), ("High-Central", 0f, .72f, 0f, 15f),
                ("High-Left", -.72f, .66f, 0f, 15f), ("High-Right", .72f, .66f, 0f, 15f),
                ("Low-Left", -.66f, .18f, 0f, 14f), ("Low-Right", .66f, .18f, 0f, 14f),
                ("Lob", .20f, .63f, -2.8f, 7.6f), ("Late-Miss", 1.23f, .69f, 0f, 22f) })
            {
                string label = keeper.Identity.Team + "-" + shot.Item1;
                await Probe(notes, label, async () =>
                {
                    Transform goal = keeper.DefendedGoal.transform;
                    var side = Vector3.Cross(Vector3.up, -goal.forward);
                    var shooter = roster.FieldPlayers.First(p => p.Team != keeper.Identity.Team);
                    await Claim(match, ball, shooter, goal.TransformPoint(new Vector3(0f, 0f, -7.4f)), goal.forward);
                    Park(keeper.Identity, goal.TransformPoint(new Vector3(0f, 0f, -1.4f)), -goal.forward);
                    int attempts = keeper.SaveAttempts, catches = keeper.Catches, saves = keeper.Deflections;
                    Vector3 ballAtPlane = goal.TransformPoint(new Vector3(0f, shot.Item3, -1.70f)) + side * shot.Item2;
                    float duration = shot.Item1 == "Lob" ? .60f : shot.Item1 == "Late-Miss" ? .155f : .28f;
                    Vector3 incoming = goal.forward * shot.Item5 + Vector3.up * shot.Item4;
                    Vector3 startSpeed = incoming - Physics.gravity * duration;
                    Vector3 start = ballAtPlane - startSpeed * duration - Physics.gravity * (.5f * duration * duration);
                    var source = shooter.Team == Object.FindAnyObjectByType<PlayerSelection>().HumanTeam ? BallActionSource.HumanInput : BallActionSource.TacticalAI;
                    Require(shooter.Interaction.TryShoot(shot.Item5, ShotType.High, source), "Live shoot command");
                    await Until(() => ball.Owner == null && ball.LastReleaser == shooter.Interaction, "Actual shot release");
                    ball.transform.position = start;
                    Physics.SyncTransforms();
                    beginFlight.Invoke(ball, new object[] { start, startSpeed });
                    float origin = Time.time;
                    int frame = 0;
                    float sample = 0f;
                    var rig = keeper.Identity.GetComponentInChildren<RiggedSwimmerVisual>();
                    while (Time.time < origin + duration + .34f)
                    {
                        await Awaitable.EndOfFrameAsync();
                        float elapsed = Time.time - origin;
                        Vector3 point = goal.InverseTransformPoint(ball.PhysicsPosition);
                        intervals.Add(Time.unscaledDeltaTime * 1000d);
                        rows.Add(FormattableString.Invariant($"{label},{elapsed:F4},{point.x:F4},{ball.PhysicsPosition.y:F4},{point.z:F4},{rig.HeadPosition.y:F4},{rig.LeftHand.position.y:F4},{rig.RightHand.position.y:F4},{keeper.SaveAttempts-attempts},{keeper.Catches-catches},{keeper.Deflections-saves},{ball.Owner?.GetComponent<SwimmerIdentity>().Team.ToString() ?? "free"}"));
                        if (elapsed < sample || frame == 8) continue;
                        film.Frame(keeper.Identity, ball, frame < 4 ? 0 : 1, false);
                        frame++;
                        sample += .081f;
                    }
                    film.Save(label);
                    notes.Add($"{label}: {keeper.SaveAttempts-attempts} attempts, {keeper.Catches-catches} catches, {keeper.Deflections-saves} deflections, {frame} advancing images.");
                    if (shot.Item1 == "Late-Miss")
                    {
                        Require(keeper.SaveAttempts > attempts && keeper.Catches == catches && keeper.Deflections == saves,
                            "Late reach misses the live ball");
                    }
                    if (!match.IsPlaying && shot.Item1 != "Late-Miss")
                    {
                        match.RestartMatch();
                        await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Resume after staged goal or boundary", 15f);
                    }
                });
            }
        }
        File.WriteAllLines(Output + "Keeper-" + team + "-flight.csv", rows);
        intervals.Sort();
        notes.Add($"Frame p50/p95 {Quantile(intervals, .5f):F2}/{Quantile(intervals, .95f):F2} ms including staged camera renders. p95 arm IK {Marker(arms, 1e-6):F4} ms, digits {Marker(fingers, 1e-6):F4} ms, keeper sweep {Marker(keeperCost, 1e-6):F4} ms, physics {Marker(physics, 1e-6):F4} ms, whole frame GC {Marker(alloc, 1):F0} bytes.");
    }

    static async Task Claim(PrototypeMatch match, BallController ball, SwimmerIdentity player, Vector3 position, Vector3 facing,
        bool settle = true)
    {
        Require(match.IsPlaying, "Match accepting live play");
        int slot = 0;
        foreach (var p in Object.FindAnyObjectByType<PrototypeRoster>().FieldPlayers.Where(p => p != player))
            Park(p, new Vector3(slot++ % 2 == 0 ? 8f : -8f, 0f, -8f + slot), Vector3.forward);
        Park(player, position, facing);
        var selection = Object.FindAnyObjectByType<PlayerSelection>();
        if (player.Team == selection.HumanTeam) selection.Select(player);
        foreach (var input in Object.FindObjectsByType<SwimmerInput>()) input.enabled = false;
        ball.ResetForRestart(player.Motor.Position + facing * .43f);
        await Until(() => ball.Owner == player.Interaction || ball.CanCollect && player.Interaction.TryCollect(), "Physical pickup");
        if (settle) await Advance(.46f);
    }

    static void Park(SwimmerIdentity player, Vector3 point, Vector3 facing) => player.Motor.ResetPose(point, Quaternion.LookRotation(facing));

    static async Task<string> QuickMatch(string suite, Func<PrototypeMatch, BallController, List<string>, Task> verify)
    {
        Require(Application.isPlaying, "Start Play Mode from Boot");
        await Until(() => HubApplication.Instance != null && Object.FindAnyObjectByType<HubView>() != null, "Boot reaches MainLobby");
        var app = HubApplication.Instance;
        var hub = Object.FindAnyObjectByType<HubView>();
        if (hub.Page != "Lobby") hub.Show("Lobby");
        Directory.CreateDirectory(Output);
        var profile = app.Progression;
        string main = Hash(HubApplication.SavePath), backup = Hash(HubApplication.SavePath + ".bak");
        app.UseVerificationProfile(new HubProgression(profile.Catalog, new MemoryProfile(), divisions: profile.Divisions));
        var notes = new List<string>();
        try
        {
            hub.home.play.onClick.Invoke();
            await Until(() => hub.Page == "Play", "Play page");
            Object.FindObjectsByType<Button>().Single(b => b.name == "Mode_quick").onClick.Invoke();
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "Normal Quick Match route");
            var intro = Object.FindAnyObjectByType<PreMatchPresentation>();
            await Until(() => intro.Active, "Prematch intro");
            intro.SkipAll();
            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Opening possession");
            var ball = Object.FindAnyObjectByType<BallController>();
            notes.Add($"OlympicMatchArena with {Object.FindAnyObjectByType<PrototypeRoster>().Members.Count} starters and a {ball.Radius * 2f:F3} m, {ball.GetComponent<Rigidbody>().mass:F3} kg ball.");
            await GameView(suite + "-Game-View");
            await verify(match, ball, notes);
        }
        finally
        {
            try
            {
                if (SceneManager.GetActiveScene().name == "OlympicMatchArena")
                {
                    app.ReturnToLobby(true);
                    await Until(() => Object.FindAnyObjectByType<HubView>()?.Page == "Lobby", "Return to MainLobby");
                }
            }
            finally { app.UseVerificationProfile(profile); }
            Require(main == Hash(HubApplication.SavePath) && backup == Hash(HubApplication.SavePath + ".bak"), "Both real profile files preserved");
            notes.Add("Real profile and backup hashes unchanged.");
            File.WriteAllLines(Output + suite + "-summary.txt", notes);
        }
        return string.Join("\n", notes);
    }

    static async Task Probe(List<string> notes, string label, Func<Task> action)
    {
        try { await action(); }
        catch (InvalidOperationException e) { notes.Add(label + " incomplete. " + e.Message); }
        catch (TimeoutException e) { notes.Add(label + " incomplete. " + e.Message); }
    }

    static async Task GameView(string name)
    {
        await Awaitable.EndOfFrameAsync();
        Texture2D texture = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Output + name + ".jpg", texture.EncodeToJPG(90));
        Object.Destroy(texture);
    }

    static double Marker(ProfilerRecorder marker, double multiplier, bool activeOnly = false) => marker.Valid
        ? Quantile(marker.ToArray().Where(s => !activeOnly || s.Value > 0).Select(s => (double)s.Value).OrderBy(v => v).ToArray(), .95f) * multiplier : 0;

    static double Quantile(IReadOnlyList<double> ordered, float p) => ordered.Count > 0 ? ordered[Mathf.FloorToInt((ordered.Count - 1) * p)] : 0;
    static string Hash(string path)
    {
        if (!File.Exists(path)) return "absent";
        using var hash = SHA256.Create();
        return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)));
    }

    static async Task Advance(float seconds)
    {
        float end = Time.time + seconds;
        await Until(() => Time.time >= end, "Simulation advances");
    }

    static async Task Until(Func<bool> test, string label, float timeout = 12f)
    {
        var elapsed = Stopwatch.StartNew();
        while (!test())
        {
            if (elapsed.Elapsed.TotalSeconds > timeout) throw new TimeoutException(label);
            await Task.Yield();
        }
    }

    static void Require(bool test, string label) { if (!test) throw new InvalidOperationException(label); }

    sealed class MemoryProfile : IProfileRepository
    {
        public LocalProfile Load() => null;
        public void Save(LocalProfile profile) { }
    }

    sealed class Film : IDisposable
    {
        const int Width = 326, Height = 244, Columns = 4, Rows = 2;
        readonly Camera camera;
        readonly RenderTexture target = new(Width, Height, 24);
        readonly Texture2D sheet = new(Width * Columns, Height * Rows, TextureFormat.RGB24, false);
        int index;

        internal Film(PrototypeMatch match)
        {
            camera = new GameObject("Defense review lens").AddComponent<Camera>();
            camera.CopyFrom(match.GameplayView.GetComponent<Camera>());
            camera.enabled = false;
            camera.orthographic = true;
            camera.aspect = (float)Width / Height;
            camera.targetTexture = target;
        }

        internal void Frame(SwimmerIdentity actor, BallController ball, int view, bool close)
        {
            if (index == Columns * Rows) return;
            Vector3 forward = actor.Motor.Facing;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            Vector3 focus = actor.Motor.Position + Vector3.up * (ball.SurfaceHeight + .13f);
            if (close) focus = Vector3.Lerp(actor.GetComponentInChildren<RiggedSwimmerVisual>().RightHand.position, ball.transform.position, .5f);
            Vector3 direction = (forward * (view == 0 ? .96f : .36f) + side * (view == 0 ? -.18f : .94f) + Vector3.up * .24f).normalized;
            camera.orthographicSize = close ? .35f : 1.12f;
            camera.transform.SetPositionAndRotation(focus + direction * 3f, Quaternion.LookRotation(-direction));
            var previous = RenderTexture.active;
            try
            {
                camera.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, Width, Height), index % Columns * Width, (Rows - 1 - index / Columns) * Height, false);
                index++;
            }
            finally { RenderTexture.active = previous; }
        }

        internal void Save(string name)
        {
            sheet.Apply();
            File.WriteAllBytes(Output + name + ".jpg", sheet.EncodeToJPG(90));
            index = 0;
            sheet.SetPixels32(new Color32[Columns * Width * Rows * Height]);
        }

        public void Dispose()
        {
            Object.Destroy(camera.gameObject);
            Object.Destroy(target);
            Object.Destroy(sheet);
        }
    }
}

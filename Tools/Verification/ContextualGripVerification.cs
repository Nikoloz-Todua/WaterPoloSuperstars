using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class ContextualGripVerification
{
    const string Output = "docs/Evidence/Milestone33A5C2/";
    static RiggedSwimmerVisual Rig(SwimmerIdentity athlete) => athlete.GetComponentInChildren<RiggedSwimmerVisual>();
    static string Fingerprint(string path)
    {
        using var hash = System.Security.Cryptography.SHA256.Create();
        return Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(path)));
    }
    public static Task<string> Before() => Run("Before");
    public static Task<string> After() => Run("After");

    public static async Task<string> Studio()
    {
        var hub = Object.FindAnyObjectByType<HubView>();
        Check(Application.isPlaying && hub != null, "Open Boot before Studio verification.");
        hub.Show("Tactics");
        hub.Show("Athlete Studio");
        var stage = Object.FindAnyObjectByType<AthleteStudioStage>();
        Check(stage != null, "Shared Athlete Studio stage opened");
        var settings = InputSystem.settings;
        var background = settings.backgroundBehavior;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var mouse = InputSystem.AddDevice<Mouse>();
        var keys = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Frames(.12f);
            await Click("FrameHands");
            await Click("Playback5");
            Check(Mathf.Abs(stage.Speed - .25f) < .01f, "Quarter speed pointer action");
            var samples = new Texture2D(1440, 810, TextureFormat.RGB24, false);
            try
            {
                int slot = 0;
                foreach (var move in new[] { (8, .32f), (8, .62f), (8, .79f), (8, 1.11f), (8, 1.26f),
                    (13, .74f), (6, .76f), (10, .74f), (9, .42f) })
                {
                    await Click("Motion" + move.Item1);
                    stage.Speed = 1f;
                    await Until(() => stage.MotionTime >= move.Item2, "Advancing Studio movement");
                    await Awaitable.EndOfFrameAsync();
                    CopyTarget(stage, samples, slot++);
                }
                File.WriteAllBytes(Output + "Studio-Contact-and-Receive.jpg", samples.EncodeToJPG(90));
            }
            finally { Object.Destroy(samples); }
            await Click("Motion13");
            await Until(() => stage.MotionTime > .76f, "Goalkeeper grip in actual UI");
            await Awaitable.EndOfFrameAsync();
            var screen = ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Output + "Studio-Game-View.png", screen.EncodeToPNG());
            Object.Destroy(screen);
            await Click("Playback1");
            float paused = stage.MotionTime;
            await Frames(.10f);
            Check(paused == stage.MotionTime, "Pointer pause freezes the preview");
            await Click("Playback2");
            Check(stage.MotionTime < .2f, "Pointer replay resets the preview");
            await Click("FrameFull");
            var movement = new Texture2D(1440, 270, TextureFormat.RGB24, false);
            try
            {
                int slot = 0;
                foreach (int mode in new[] { 0, 4, 5 })
                {
                    await Click("Motion" + mode);
                    await Frames(.43f);
                    CopyTarget(stage, movement, slot++);
                }
                File.WriteAllBytes(Output + "Studio-Stand-Swim-Sprint.jpg", movement.EncodeToJPG(90));
            }
            finally { Object.Destroy(movement); }
            InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Escape));
            await Until(() => hub.Page != "Athlete Studio", "Escape backs out of Studio");
            InputSystem.QueueStateEvent(keys, new KeyboardState());
            hub.Show("Lobby");
            return "Studio Hands, quarter-speed, receive choreography, keeper grip, pause, replay and Escape passed.";
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keys);
            settings.backgroundBehavior = background;
        }

        async Task Click(string name)
        {
            var button = Object.FindObjectsByType<Button>().Single(b => b.name == name);
            var rt = (RectTransform)button.transform;
            var canvas = button.GetComponentInParent<Canvas>().rootCanvas;
            var location = RectTransformUtility.WorldToScreenPoint(canvas.worldCamera, rt.TransformPoint(rt.rect.center));
            InputSystem.QueueStateEvent(mouse, new MouseState { position = location });
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = location, buttons = 1 });
            await Awaitable.NextFrameAsync();
            InputSystem.QueueStateEvent(mouse, new MouseState { position = location });
            await Awaitable.NextFrameAsync();
        }
    }

    static void CopyTarget(AthleteStudioStage stage, Texture2D sheet, int slot, int columns = 3)
    {
        var previous = RenderTexture.active;
        var panel = RenderTexture.GetTemporary(480, 270, 0);
        try
        {
            Graphics.Blit(stage.PreviewTarget, panel);
            RenderTexture.active = panel;
            sheet.ReadPixels(new Rect(0, 0, 480, 270), slot % columns * 480, (sheet.height / 270 - 1 - slot / columns) * 270, false);
        }
        finally
        {
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(panel);
        }
    }

    public static string Bind()
    {
        Check(!Application.isPlaying, "Bind contact data in Edit Mode.");
        const string folder = "Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/";
        string path = folder + "WPS Athlete 002.prefab";
        using (var asset = new PrefabUtility.EditPrefabContentsScope(path))
        {
            var hand = asset.prefabContentsRoot.GetComponent<AthleteHandPresentation>();
            hand.ConfigureBallGrip(File.ReadAllText("Tools/Art/Athlete002BallGrip.json"));
            EditorUtility.SetDirty(hand);
        }
        var catalog = AssetDatabase.LoadAssetAtPath<AthleteStudioCatalog>(folder + "Athlete Studio Catalog.asset");
        int keeper = Array.FindIndex(catalog.moves, move => move.name == "Goalkeeper");
        var saved = new SerializedObject(catalog);
        saved.FindProperty("moves").GetArrayElementAtIndex(keeper).FindPropertyRelative("motion").intValue =
            (int)AthleteStudioCatalog.Motion.Keeper;
        saved.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(catalog);
        return "Bound Athlete 002 contextual hand data and the existing Studio Goalkeeper preview entry.";
    }

    sealed class MemoryProfile : IProfileRepository
    {
        LocalProfile saved;
        public LocalProfile Load() => saved;
        public void Save(LocalProfile profile) => saved = profile;
    }

    static async Task<string> Run(string version)
    {
        var hub = Object.FindAnyObjectByType<HubView>();
        var app = HubApplication.Instance;
        Check(Application.isPlaying && hub != null && SceneManager.GetActiveScene().name == "MainLobby",
            "Start Boot and wait for MainLobby.");
        var profile = app.Progression;
        var original = Fingerprint(HubApplication.SavePath);
        var backup = Fingerprint(HubApplication.SavePath + ".bak");
        var regions = File.ReadLines("Temp/Wps33A5B/right-hand-regions.csv").Skip(1)
            .Select(line => line.Split(',')).GroupBy(line => line[0])
            .ToDictionary(g => g.Key, g => g.Select(row => int.Parse(row[1])).ToArray());
        Directory.CreateDirectory(Output);
        var notes = new List<string>();
        app.UseVerificationProfile(new HubProgression(profile.Catalog, new MemoryProfile(), divisions: profile.Divisions));
        try
        {
            if (hub.Page != "Lobby")
            {
                hub.Show("Lobby");
                await Until(() => hub.Page == "Lobby", "Open MainLobby home");
            }
            hub.home.play.onClick.Invoke();
            await Until(() => hub.Page == "Play", "Open Play menu");
            Object.FindObjectsByType<Button>().Single(b => b.name == "Mode_quick").onClick.Invoke();
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "Open ordinary Quick Match");
            var intro = Object.FindAnyObjectByType<PreMatchPresentation>();
            await Until(() => intro != null && intro.Active, "Pre-match introduction");
            intro.SkipAll();
            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            var ball = Object.FindAnyObjectByType<BallController>();
            var roster = Object.FindAnyObjectByType<PrototypeRoster>();
            var selection = Object.FindAnyObjectByType<PlayerSelection>();
            await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Opening physical possession");
            notes.Add($"Quick Match: {roster.Members.Count} starters, {Object.FindAnyObjectByType<PoolsideReserveBenches>().Count} reserves, {ball.Radius * 2f:F3} m ball, {ball.GetComponent<Rigidbody>().mass:F3} kg.");
            if (version == "After")
            {
                await Awaitable.EndOfFrameAsync();
                var game = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Output + "Quick-Match.png", game.EncodeToPNG());
                Object.Destroy(game);
            }
            foreach (var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled = false;
            var fields = roster.FieldPlayers.Where(p => p.Team == selection.HumanTeam).ToArray();
            var a = fields[0];
            var b = fields[1];
            var enemy = roster.FieldPlayers.First(p => p.Team != a.Team);
            var keeper = roster.Members.Single(p => p.Team == a.Team && !p.IsFieldPlayer);
            var origin = new Vector3(-2f, 0f, -4.5f);
            foreach (var athlete in fields.Append(keeper))
                if (athlete.TryGetComponent(out SwimmerInput input)) input.enabled = false;
            using var film = new Film(match, ball, regions, version);

            void Park(SwimmerIdentity actor, Vector3 at, Vector3 forward) =>
                actor.Motor.ResetPose(at, Quaternion.LookRotation(forward));

            void Stage(SwimmerIdentity actor, Vector3 at, Vector3 forward)
            {
                int slot = 0;
                foreach (var p in roster.FieldPlayers.Where(p => p != actor))
                    Park(p, new Vector3(slot++ % 2 == 0 ? 8.2f : -8.2f, 0f, -8f + slot), Vector3.forward);
                Park(actor, at, forward);
                if (actor.IsFieldPlayer)
                    Check(selection.Select(actor) || selection.ActivePlayer == actor, "Select staged athlete");
            }

            async Task Own(SwimmerIdentity actor, Vector3 at, Vector3 forward, float distance = .44f)
            {
                Stage(actor, at, forward);
                ball.ResetForRestart(at + forward * distance);
                await Until(() => ball.Owner == actor.Interaction || ball.CanCollect && actor.Interaction.TryCollect(), "Physical pickup");
                Check(selection.Select(actor) || selection.ActivePlayer == actor, "Select owner");
                await Frames(.30f);
            }

            async Task Probe(string name, Func<Task> act)
            {
                try { await act(); notes.Add(name + " passed."); }
                catch (InvalidOperationException e) { notes.Add(name + " incomplete. " + e.Message); }
            }

            await Probe("Field water edge pickup and settled contact", async () =>
            {
                Stage(a, origin, Vector3.forward);
                await Frames(.04f);
                ball.ResetForRestart(a.Motor.Position + Vector3.forward * 1.08f);
                await Until(() => ball.Owner == a.Interaction || ball.CanCollect && a.Interaction.TryCollect(), "1.08 m edge pickup");
                float started = Time.time;
                while (Time.time - started < .43f)
                {
                    await Awaitable.EndOfFrameAsync();
                    film.Sample(a, "Wet", Time.time - started);
                    if (film.Count < 6 && Time.time - started >= film.Count * .055f)
                        film.Frame(a, 0, true);
                }
                film.Save("Wet");
                film.Sample(a, "Hold", 0f);
                film.Frame(a, 0, true);
                film.Frame(a, 1, true);
                film.Frame(a, 2, true);
                film.Save("Hold");
                if (version == "After") film.CompareLayers(a);
            });

            if (version == "After")
            {
                await Probe("Manual range-edge pickup with an immediate pass", async () =>
                {
                    Stage(a, origin, Vector3.forward);
                    await Frames(.06f);
                    Park(b, origin + Vector3.forward * 4.2f, Vector3.back);
                    Vector3 point = a.Motor.Position + Vector3.forward * (a.Interaction.PickupDistance - .12f);
                    ball.ResetForRestart(point);
                    Check(a.Interaction.TryCollect(), "Legal far-edge claim");
                    float start = Time.time;
                    Check(a.GetComponent<SwimmerPassing>().TryPassTo(b), "Pass accepted as soon as ownership changes");
                    while (ball.Owner == a.Interaction && Time.time - start < 1.8f)
                    {
                        await Awaitable.EndOfFrameAsync();
                        film.Sample(a, "Edge-Queued", Time.time - start);
                    }
                    Check(ball.LastReleaser == a.Interaction && ball.ReleaseKind == BallReleaseKind.Pass,
                        "Far-edge request produced one physical launch");
                    notes.Add(FormattableString.Invariant($"Far-edge input stayed queued through reach for {(ball.ReleaseStartedAt - start) * 1000f:F0} ms."));
                });
            }

            await Probe("Goalkeeper water control and distribution", async () =>
            {
                await Own(keeper, keeper.Motor.Position, keeper.Motor.Facing);
                film.Sample(keeper, "Keeper", 0f);
                for (int i = 0; i < 3; i++) film.Frame(keeper, i, true);
                film.Save("Keeper");
                Vector3 forward = keeper.Motor.Facing;
                Park(b, keeper.Motor.Position + forward * 4.2f, -forward);
                Check(keeper.GetComponent<SwimmerPassing>().TryPassTo(b), "Keeper distribution request");
                await Until(() => ball.LastReleaser == keeper.Interaction && ball.Owner != keeper.Interaction, "Keeper physically distributed");
                film.Sample(keeper, "Keeper-release", 0f);
            });

            foreach (float distance in new[] { 3.4f, 8.5f })
            {
                string name = distance < 4f ? "Short-Relay" : "Long-Relay";
                await Probe(name, async () =>
                {
                    await Own(a, origin, Vector3.forward);
                    Park(b, origin + Vector3.forward * distance, Vector3.back);
                    int passes = 0, catches = 0;
                    void Release(SwimmerBallInteraction owner, BallReleaseKind kind)
                    {
                        if ((owner == a.Interaction || owner == b.Interaction) && kind == BallReleaseKind.Pass) passes++;
                    }
                    void Catch(SwimmerBallInteraction owner)
                    {
                        if (owner == a.Interaction || owner == b.Interaction) catches++;
                    }
                    ball.Released += Release;
                    ball.DryCaught += Catch;
                    try
                    {
                        film.Frame(a);
                        Check(a.GetComponent<SwimmerPassing>().TryPassTo(b), "First pass request");
                        await RelayFlight(a, b, "Out");
                        Check(selection.Select(b) || selection.ActivePlayer == b, "Receiver selected");
                        Check(b.GetComponent<SwimmerPassing>().TryPassTo(a), "Immediate return request");
                        await RelayFlight(b, a, "Back");
                        Check(passes == 2 && catches == 2, $"Expected two passes and two catches, got {passes} and {catches}.");
                    }
                    finally
                    {
                        ball.Released -= Release;
                        ball.DryCaught -= Catch;
                        film.Save(name);
                    }

                    async Task RelayFlight(SwimmerIdentity from, SwimmerIdentity to, string leg)
                    {
                        float start = Time.time, contact = -1f;
                        bool flightCaptured = false, approachCaptured = false, absorbCaptured = false, followCaptured = false;
                        int preparationFrames = 0;
                        while (Time.time < start + 2.6f)
                        {
                            await Awaitable.EndOfFrameAsync();
                            bool owns = ball.Owner == to.Interaction;
                            film.Sample(to, name + "-" + leg, Time.time - start);
                            if (leg == "Back" && ball.Owner == from.Interaction)
                            {
                                film.Sample(from, name + "-Return-Preparation", Time.time - start);
                                if (preparationFrames < 2 && Time.time - start >= .05f * (preparationFrames + 1))
                                {
                                    film.Frame(from);
                                    preparationFrames++;
                                }
                            }
                            if (!flightCaptured && ball.Owner == null && ball.LastReleaser == from.Interaction)
                            {
                                film.Frame(from);
                                flightCaptured = true;
                            }
                            if (leg == "Back" && flightCaptured && !followCaptured && Time.time - ball.ReleaseStartedAt >= .055f)
                            {
                                film.Frame(from);
                                followCaptured = true;
                            }
                            if (!approachCaptured && !owns && ball.Owner == null && Vector3.Distance(ball.PhysicsPosition, to.Motor.Position) < 1.8f)
                            {
                                film.Frame(to);
                                approachCaptured = true;
                            }
                            if (owns && contact < 0f)
                            {
                                contact = Time.time;
                                film.Frame(to);
                                if (leg == "Out") return;
                            }
                            if (contact >= 0f && Time.time - contact >= .085f && !absorbCaptured)
                            {
                                film.Frame(to);
                                absorbCaptured = true;
                            }
                            if (contact >= 0f && Time.time - contact >= .27f)
                            {
                                film.Frame(to);
                                return;
                            }
                        }
                        throw new InvalidOperationException("Swept catch timed out on " + leg);
                    }
                });
            }

            await Probe("Ordinary foul, turn and legal pass", async () =>
            {
                await Own(a, origin, Vector3.forward);
                Park(enemy, a.Motor.Position - Vector3.forward * .78f, Vector3.forward);
                Check(match.Rules.ReportContact(enemy, a, IllegalContact.Push), "Authoritative foul");
                await Until(() => match.Phase == MatchPhase.FreeThrowReady && ball.Owner == a.Interaction, "Free throw ready");
                await Frames(.16f);
                film.Sample(a, "Foul-ready", 0f);
                film.Frame(a, 0, true);
                Vector3 aim = Quaternion.Euler(0f, 35f, 0f) * a.Motor.Facing;
                a.Motor.SetFacingDirection(aim);
                await Frames(.22f);
                film.Sample(a, "Foul-turn", 0f);
                film.Frame(a, 1, true);
                film.Save("Foul");
                Park(b, a.Motor.Position + aim * 4f, -aim);
                Check(a.GetComponent<SwimmerPassing>().TryPassTo(b), "Legal restart pass");
                await Until(() => match.IsPlaying && ball.Owner != a.Interaction, "Restart resumed playing");
            });

            if (version == "After")
            {
                await Probe("Sprint leads and gathers", async () =>
                {
                    await Own(a, origin, Vector3.forward);
                    a.GetComponent<SwimmerInput>().enabled = false;
                    var stamina = a.GetComponent<SwimmerStamina>();
                    a.Motor.ResetPose(origin, Quaternion.identity);
                    a.Motor.SetMoveInput(Vector2.up, usePossessionFacing: true);
                    await Until(() => a.Motor.Velocity.magnitude > 1.35f && ball.Owner == a.Interaction, "Swim with possession");
                    stamina.RequestSprint(true);
                    await Until(() => ball.IsDribbling && stamina.IsSprinting && ball.Owner == a.Interaction,
                        "Sprint-leading physical ball");
                    film.Frame(a);
                    stamina.StopSprint();
                    a.Motor.SetMoveInput(Vector2.zero);
                    await Until(() => !ball.IsDribbling && ball.Owner == a.Interaction, "Sprint gathered by the same owner");
                    await Frames(.33f);
                    film.Sample(a, "Sprint-gather", 0f);
                    film.Frame(a);
                    film.Save("Sprint");
                });

                await Probe("Goal throw and corner throw", async () =>
                {
                    var tactics = Object.FindObjectsByType<PrototypeTeamTactics>();
                    GoalMouth Goal(PrototypeTeam team) => tactics.Single(t => t.Team == team).AttackingGoal;
                    async Task CheckRestart(BoundaryRestartKind kind)
                    {
                        await Until(() => match.Rules.BoundaryRestart?.Kind == kind, "Official " + kind + " award");
                        await Until(() => match.Phase == MatchPhase.FreeThrowReady && ball.Owner == match.Rules.Taker.Interaction,
                            "Awarded restart owner");
                        var taker = match.Rules.Taker;
                        Check(taker.Team == selection.HumanTeam, "Human-side contact inspection");
                        await Awaitable.EndOfFrameAsync();
                        film.Sample(taker, kind.ToString(), 0f);
                        film.Frame(taker, 0, true);
                        film.Frame(taker, 1, true);
                        film.Save(kind.ToString());
                        var outlet = fields.First(p => p != taker);
                        Park(outlet, taker.Motor.Position + taker.Motor.Facing * 4.2f, -taker.Motor.Facing);
                        Check(taker.GetComponent<SwimmerPassing>().TryPassTo(outlet), "Legal " + kind + " release");
                        await Until(() => match.IsPlaying && ball.LastReleaser == taker.Interaction && ball.Owner != taker.Interaction,
                            "Restart resumed once with a physical pass");
                    }
                    var homeGoal = Goal(enemy.Team);
                    var awayGoal = Goal(a.Team);
                    Vector3 toward = homeGoal.transform.forward;
                    Park(enemy, homeGoal.transform.position - toward * 4f + Vector3.right * 5f, toward);
                    ball.ResetForRestart(enemy.Motor.Position + toward * .44f);
                    await Until(() => ball.Owner == enemy.Interaction || ball.CanCollect && enemy.Interaction.TryCollect(), "Visiting shooter owns ball");
                    await Frames(.30f);
                    Check(enemy.Interaction.TryShoot(21f, ShotType.Normal, BallActionSource.TacticalAI), "Opponent wide shot");
                    await CheckRestart(BoundaryRestartKind.GoalThrow);
                    toward = awayGoal.transform.forward;
                    await Own(a, awayGoal.transform.position - toward * 5.5f, toward);
                    Check(a.Interaction.TryShoot(21f, ShotType.Normal), "Shot for the corner deflection");
                    await Until(() => ball.Owner == null && ball.ReleaseKind == BallReleaseKind.Shot &&
                        awayGoal.transform.InverseTransformPoint(ball.PhysicsPosition).z > -3.4f, "Shot reaches keeper area");
                    var opposingKeeper = roster.Members.Single(p => p.Team != a.Team && !p.IsFieldPlayer);
                    Check(ball.TryDeflectContact(opposingKeeper.Interaction, ball.PhysicsPosition, toward * 12f + Vector3.right * 15f),
                        "Keeper contact through production ball API");
                    await CheckRestart(BoundaryRestartKind.CornerThrow);
                });
                await Probe("Directional receive and honest miss", async () =>
                {
                    foreach (float yaw in new[] { -38f, 41f })
                    {
                        Vector3 lane = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
                        await Own(a, origin, lane);
                        Park(b, origin + lane * 5.1f, Vector3.back);
                        Check(a.GetComponent<SwimmerPassing>().TryPassTo(b), "Angled delivery request");
                        await Until(() => ball.Owner == b.Interaction, "Real directional catch at " + yaw);
                        await Awaitable.EndOfFrameAsync();
                        film.Sample(b, "Direction-" + yaw, 0f);
                        film.Frame(b);
                    }
                    film.Save("Directional-receive");
                    await Own(a, origin, Vector3.forward);
                    Park(b, origin + Vector3.forward * 7f, Vector3.back);
                    Check(a.GetComponent<SwimmerPassing>().TryPassTo(b), "Pass whose target leaves the lane");
                    await Until(() => ball.Owner == null && ball.LastReleaser == a.Interaction, "The pass was physically released");
                    Park(b, origin + new Vector3(6f, 0f, 7f), Vector3.back);
                    await Until(() => !ball.IsAirborne, "The missed ball reached the water");
                    Check(ball.Owner != b.Interaction, "Moving away did not grant possession");
                });
                await Probe("Contested pass and interception", async () =>
                {
                    await Own(a, origin, Vector3.forward);
                    Park(b, origin + Vector3.forward * 8.5f, Vector3.back);
                    Check(a.GetComponent<SwimmerPassing>().TryPassTo(b), "Contested pass request");
                    await Until(() => ball.Owner == null && ball.LastReleaser == a.Interaction, "Contested pass release");
                    Vector3 incoming = Vector3.ProjectOnPlane(ball.Velocity, Vector3.up).normalized;
                    Vector3 contact = ball.PredictPosition(.44f);
                    Vector3 enemyRoot = contact + incoming * .51f + Vector3.Cross(Vector3.up, incoming) * .19f;
                    Park(enemy, enemyRoot, -incoming);
                    await Until(() => ball.Owner != null || !ball.IsAirborne, "Contested physical outcome");
                    Check(ball.Owner == enemy.Interaction, "Defender took the swept interception");
                    await Awaitable.EndOfFrameAsync();
                    film.Sample(enemy, "Intercept", 0f);
                    film.Frame(enemy);
                    film.Save("Interception");
                });
                await Probe("Moving reception, fake and different outlet", async () =>
                {
                    await Own(a, origin, Vector3.forward);
                    Park(b, origin + Vector3.forward * 5.4f, Vector3.back);
                    Check(a.GetComponent<SwimmerPassing>().TryPassTo(b), "Pass to moving receiver");
                    await Until(() => ball.Owner == null && ball.LastReleaser == a.Interaction, "Physical delivery");
                    await Until(() => Vector3.Distance(ball.PhysicsPosition, b.Motor.Position) < 2.2f, "Receiver's late movement window");
                    b.GetComponent<SwimmerInput>().enabled = false;
                    b.Motor.SetMoveInput(Vector2.left * .21f, usePossessionFacing: true);
                    float speed = 0f;
                    float until = Time.time + 1.1f;
                    while (ball.Owner == null && ball.IsAirborne && Time.time < until)
                    {
                        await Awaitable.EndOfFrameAsync();
                        speed = Mathf.Max(speed, b.Motor.Velocity.magnitude);
                    }
                    b.Motor.SetMoveInput(Vector2.zero);
                    Check(ball.Owner == b.Interaction && speed > .08f, "Receiver moved and held after the swept catch");
                    var combat = b.GetComponent<SwimmerCombatActions>();
                    object token = new();
                    Check(combat.BeginFake(token), "Fake input accepted directly after the catch");
                    await Frames(.36f);
                    Check(ball.Owner == b.Interaction && !ball.HasPendingThrow, "Continuous fake retained possession");
                    film.Frame(b);
                    film.Sample(b, "Receive-Fake", 0f);
                    combat.EndFake(token);
                    var outlet = fields[2];
                    Vector3 heading = b.Motor.Facing;
                    Vector3 side = Vector3.Cross(Vector3.up, heading);
                    Park(outlet, b.Motor.Position + heading * 4.3f + side * 1.4f, -heading);
                    Check(b.GetComponent<SwimmerPassing>().TryPassTo(outlet), "Different teammate requested as the next outlet");
                    await Until(() => ball.Owner == outlet.Interaction, "Different teammate made the physical catch");
                    await Awaitable.EndOfFrameAsync();
                    film.Frame(outlet);
                    film.Save("Moving-Receive-Fake");
                });
            }

            if (version == "After" && match.IsPlaying)
            {
                await Own(a, origin, Vector3.forward);
                using var arm = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Water Polo Arm Contact", 60);
                using var fingers = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Water Polo Calibrated Fingers", 60);
                using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 60);
                using var physics = ProfilerRecorder.StartNew(ProfilerCategory.Physics, "Physics.Simulate", 60);
                var pacing = new float[60];
                for (int i = 0; i < pacing.Length; i++) { await Awaitable.EndOfFrameAsync(); pacing[i] = Time.unscaledDeltaTime * 1000f; }
                Array.Sort(pacing);
                notes.Add($"Windows Editor pacing p50/p95 {pacing[30]:F2}/{pacing[57]:F2} ms; arm {Metrics(arm, 1e-6)} ms; fingers {Metrics(fingers, 1e-6)} ms; whole-frame GC {Metrics(gc, 1)} bytes; physics {Metrics(physics, 1e-6)} ms.");
            }
        }
        finally
        {
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena")
            {
                app.ReturnToLobby(true);
                await Until(() => Object.FindAnyObjectByType<HubView>()?.Page == "Lobby", "Return to MainLobby");
            }
            app.UseVerificationProfile(profile);
            Check(original == Fingerprint(HubApplication.SavePath) && backup == Fingerprint(HubApplication.SavePath + ".bak"), "Real profile and backup preserved");
            notes.Add("Returned to MainLobby with the real profile and backup hashes unchanged.");
            File.WriteAllLines(Output + version + "-runtime.txt", notes);
        }
        return string.Join("\n", notes);
    }

    static string Metrics(ProfilerRecorder recorder, double factor)
    {
        var values = recorder.ToArray().Select(s => s.Value).OrderBy(n => n).ToArray();
        return values.Length == 0 ? "unavailable" :
            FormattableString.Invariant($"{values[values.Length / 2] * factor:F4}/{values[(int)((values.Length - 1) * .95f)] * factor:F4}");
    }

    static async Task Frames(float seconds)
    {
        float stop = Time.time + seconds;
        do { await Awaitable.EndOfFrameAsync(); } while (Time.time < stop);
    }

    static async Task Until(Func<bool> condition, string description)
    {
        float stop = Time.realtimeSinceStartup + 14f;
        while (!condition() && Time.realtimeSinceStartup < stop) await Awaitable.NextFrameAsync();
        Check(condition(), description);
    }

    static void Check(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }

    sealed class Film : IDisposable
    {
        const int Width = 380, Height = 280, Columns = 4;
        readonly BallController ball;
        readonly Dictionary<string, int[]> regions;
        readonly string version;
        readonly Camera camera;
        readonly RenderTexture render = new(Width, Height, 24);
        readonly Texture2D sheet = new(Width * Columns, Height * 3, TextureFormat.RGB24, false);
        readonly Mesh baked = new();
        readonly List<Vector3> vertices = new();
        readonly Dictionary<RiggedSwimmerVisual, SkinnedMeshRenderer> bodies = new();
        readonly List<string> rows = new() { "pose,frame,seconds,owner,grip_error_mm,region,nearest_signed_mm,within_3mm,scale_x,scale_y,scale_z,span_mm,wrist_x,wrist_y,wrist_z,max_finger_scale_delta,max_parent_scale_delta" };
        public int Count { get; private set; }

        public Film(PrototypeMatch match, BallController ball, Dictionary<string, int[]> regions, string version)
        {
            this.ball = ball;
            this.regions = regions;
            this.version = version;
            camera = new GameObject("Contact verification view").AddComponent<Camera>();
            camera.CopyFrom(match.GameplayView.GetComponent<Camera>());
            camera.enabled = false;
            camera.orthographic = true;
            camera.aspect = (float)Width / Height;
            camera.targetTexture = render;
        }

        public void Frame(SwimmerIdentity athlete, int angle = 0, bool close = false, Vector3? fixedFocus = null)
        {
            if (Count >= Columns * 3) return;
            var rig = Rig(athlete);
            var facing = athlete.transform.forward;
            var side = Vector3.Cross(Vector3.up, facing);
            var focus = fixedFocus ?? (close ? (rig.RightHand.position + ball.transform.position) * .5f :
                Vector3.Lerp(rig.HeadPosition - Vector3.up * .18f, rig.RightHand.position, .50f));
            var direction = angle switch
            {
                1 => -side * .85f + facing * .52f + Vector3.up * .44f,
                2 => side * .26f - facing * .80f + Vector3.up * .66f,
                _ => side * .86f + facing * .55f + Vector3.up * .53f
            };
            direction.Normalize();
            camera.orthographicSize = close ? .34f : .89f;
            camera.transform.SetPositionAndRotation(focus + direction * 3f, Quaternion.LookRotation(-direction));
            var previous = RenderTexture.active;
            try
            {
                camera.Render();
                RenderTexture.active = render;
                sheet.ReadPixels(new Rect(0, 0, Width, Height), Count % Columns * Width, (2 - Count / Columns) * Height, false);
                Count++;
            }
            finally { RenderTexture.active = previous; }
        }

        public void Save(string name)
        {
            if (Count == 0) return;
            int height = ((Count + Columns - 1) / Columns) * Height;
            var cropped = new Texture2D(Width * Math.Min(Columns, Count), height, TextureFormat.RGB24, false);
            cropped.SetPixels(sheet.GetPixels(0, 3 * Height - height, cropped.width, height));
            File.WriteAllBytes(Output + version + "-" + name + ".jpg", cropped.EncodeToJPG(90));
            Object.Destroy(cropped);
            sheet.SetPixels(new Color[Width * Columns * Height * 3]);
            Count = 0;
        }

        public void Sample(SwimmerIdentity athlete, string stage, float seconds)
        {
            var rig = Rig(athlete);
            if (!bodies.TryGetValue(rig, out var skin))
            {
                skin = rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.name == "AthleteBody");
                bodies.Add(rig, skin);
            }
            skin.BakeMesh(baked);
            baked.GetVertices(vertices);
            Vector3 center = ball.transform.position;
            Vector3 scale = rig.RightHand.lossyScale;
            var index = rig.RightHand.Find("index_01_r");
            var little = rig.RightHand.Find("pinky_01_r");
            float span = Vector3.Distance(index.position, little.position) * 1000f;
            float error = Vector3.Distance(rig.EvaluatedBallGrip, center) * 1000f;
            var wrist = athlete.transform.InverseTransformPoint(rig.RightHand.position);
            float fingerScale = rig.RightHand.GetComponentsInChildren<Transform>().Max(t => (t.localScale - Vector3.one).magnitude);
            float parentScale = 0f;
            for (var bone = rig.RightHand.parent; bone != null && bone != athlete.transform; bone = bone.parent)
                parentScale = Mathf.Max(parentScale, (bone.localScale - Vector3.one).magnitude);
            foreach (var region in regions)
            {
                float nearest = float.PositiveInfinity;
                int touching = 0;
                foreach (int vertex in region.Value)
                {
                    float signed = (Vector3.Distance(skin.transform.TransformPoint(vertices[vertex]), center) - ball.Radius) * 1000f;
                    nearest = Mathf.Min(nearest, signed);
                    if (Mathf.Abs(signed) <= 3f) touching++;
                }
                rows.Add(FormattableString.Invariant($"{stage},{Time.frameCount},{seconds:F4},{(ball.Owner == athlete.Interaction ? 1 : 0)},{error:F2},{region.Key},{nearest:F2},{touching},{scale.x:F5},{scale.y:F5},{scale.z:F5},{span:F2},{wrist.x:F4},{wrist.y:F4},{wrist.z:F4},{fingerScale:F6},{parentScale:F6}"));
            }
        }

        public void CompareLayers(SwimmerIdentity athlete)
        {
            var rig = Rig(athlete);
            var animator = rig.Animator;
            var bones = animator.GetComponentsInChildren<Transform>();
            var hand = rig.RightHand;
            var complete = Take();
            var handBones = hand.GetComponentsInChildren<Transform>();
            var arm = new[] { HumanBodyBones.Chest, HumanBodyBones.RightShoulder,
                HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand }
                .Select(animator.GetBoneTransform).ToArray();
            var skin = bodies[rig];
            var bind = skin.sharedMesh.bindposes;
            var skinBones = skin.bones;
            var focus = (hand.position + ball.transform.position) * .5f;
            var copy = new GameObject("Baked diagnostic skin");
            var mesh = new Mesh();
            var renderer = copy.AddComponent<MeshRenderer>();
            copy.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer.sharedMaterials = skin.sharedMaterials;
            var material = new MaterialPropertyBlock();
            for (int i = 0; i < renderer.sharedMaterials.Length; i++)
            {
                skin.GetPropertyBlock(material, i);
                renderer.SetPropertyBlock(material, i);
            }
            copy.layer = skin.gameObject.layer;
            copy.transform.SetParent(skin.transform, false);
            skin.enabled = false;
            try
            {
                foreach (var finger in handBones.Skip(1))
                {
                    int i = Array.IndexOf(skinBones, finger), p = Array.IndexOf(skinBones, finger.parent);
                    if (i >= 0 && p >= 0) finger.localRotation = (bind[p] * bind[i].inverse).rotation;
                }
                animator.Update(0f);
                var authored = Take();
                Capture("Layer-Authored");
                Restore(authored);
                SetRotation(hand);
                Capture("Layer-Wrist");
                Restore(authored);
                foreach (var joint in arm) SetRotation(joint);
                Capture("Layer-ArmIK");
                Restore(authored);
                foreach (var finger in handBones.Skip(1)) SetRotation(finger);
                Capture("Layer-Fingers");
                Restore(complete);
                Capture("Layer-Complete");
                Save("Controlled-Layers");
            }
            finally
            {
                Restore(complete);
                skin.enabled = true;
                copy.SetActive(false);
                Object.Destroy(copy);
                Object.Destroy(mesh);
            }

            (Vector3 position, Quaternion rotation, Vector3 scale)[] Take() =>
                bones.Select(t => (t.localPosition, t.localRotation, t.localScale)).ToArray();

            void Restore((Vector3 position, Quaternion rotation, Vector3 scale)[] snapshot)
            {
                for (int i = 0; i < bones.Length; i++)
                {
                    bones[i].SetLocalPositionAndRotation(snapshot[i].position, snapshot[i].rotation);
                    bones[i].localScale = snapshot[i].scale;
                }
            }

            void SetRotation(Transform bone)
            {
                int index = Array.IndexOf(bones, bone);
                if (index >= 0) bone.localRotation = complete[index].rotation;
            }

            void Capture(string pose)
            {
                Sample(athlete, pose, 0f);
                skin.BakeMesh(mesh);
                mesh.RecalculateBounds();
                renderer.localBounds = mesh.bounds;
                if (Count == 0)
                {
                    Frame(athlete, 0, true, focus);
                    Count = 0;
                }
                Frame(athlete, 0, true, focus);
            }
        }

        public void Dispose()
        {
            File.WriteAllLines(Output + version + "-contact.csv", rows);
            render.Release();
            Object.Destroy(render);
            Object.Destroy(sheet);
            Object.Destroy(baked);
            Object.Destroy(camera.gameObject);
        }
    }
}

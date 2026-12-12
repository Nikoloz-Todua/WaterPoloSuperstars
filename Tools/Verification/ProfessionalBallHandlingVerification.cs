using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Unity.Profiling;
using UnityEngine.Animations;
using UnityEngine.Playables;
using Object = UnityEngine.Object;

public static class ProfessionalBallHandlingVerification
{
    const string Output = "docs/Evidence/Milestone33A5B/";
    const string Scratch = "Temp/Wps33A5B/";
    const string PrefabPath = "Assets/ProductionAthletes/NextGeneration/WPS_Athlete_002/Studio Pilot/WPS Athlete 002.prefab";

    public static string Audit()
    {
        Directory.CreateDirectory(Output);
        Directory.CreateDirectory(Scratch);
        var ball = Object.FindAnyObjectByType<BallController>();
        ExportHandBind();
        if (ball == null) return "Exported production hand bind points and joint frames.";
        var collider = ball.GetComponent<SphereCollider>();
        var visual = ball.GetComponentsInChildren<MeshFilter>().Single();
        var mesh = visual.sharedMesh;
        float diameter = collider.radius * 2f * Mathf.Max(collider.transform.lossyScale.x,
            Mathf.Max(collider.transform.lossyScale.y, collider.transform.lossyScale.z));
        var result = FormattableString.Invariant($"Parent scale {ball.transform.parent?.lossyScale:F6}, ball local scale {ball.transform.localScale:F6}, ball world scale {ball.transform.lossyScale:F6}, visual world scale {visual.transform.lossyScale:F6}, mesh diameter {Vector3.Scale(mesh.bounds.size, visual.transform.lossyScale):F6}, collider world diameter {diameter:F6}, rigidbody mass {ball.GetComponent<Rigidbody>().mass:F3} kg.");
        File.WriteAllText(Output + "Ball-dimensions-" + (collider.radius > .12f ? "before" : "after") + ".txt", result + "\n");
        return result;
    }

    static void ExportHandBind()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var body = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "AthleteBody");
        var animator = prefab.GetComponent<Animator>();
        RuntimeAnimatorController controller = animator.runtimeAnimatorController;
        while (controller is AnimatorOverrideController variant) controller = variant.runtimeAnimatorController;
        var layers = (controller as UnityEditor.Animations.AnimatorController)?.layers ?? Array.Empty<UnityEditor.Animations.AnimatorControllerLayer>();
        var human = animator.avatar.humanDescription.human;
        var fingers = human.Count(b => b.humanName.Contains("Thumb") || b.humanName.Contains("Index") ||
                                       b.humanName.Contains("Middle") || b.humanName.Contains("Ring") ||
                                       b.humanName.Contains("Little"));
        File.WriteAllLines(Output + "Rig-audit.txt", new[]
        {
            $"Avatar Human mappings {human.Length}, mapped phalanges {fingers}. Renderer bones {body.bones.Length}.",
            string.Join("\n", layers.Select(l => $"Layer {l.name}, IK pass {l.iKPass}, mask {l.avatarMask?.name ?? "none"}."))
        });
        var bones = body.bones;
        var bind = body.sharedMesh.bindposes;
        using var data = MeshUtility.AcquireReadOnlyMeshData(body.sharedMesh);
        using var points = new Unity.Collections.NativeArray<Vector3>(body.sharedMesh.vertexCount, Unity.Collections.Allocator.Temp);
        data[0].GetVertices(points);
        var indices = new List<string> { "side,index,x,y,z,mesh_x,mesh_y,mesh_z" };
        var joints = new List<string> { "side,bone,parent,m00,m01,m02,m03,m10,m11,m12,m13,m20,m21,m22,m23" };
        foreach (var side in new[] { "l", "r" })
        {
            var wrist = bones.Single(t => t.name == "hand_" + side);
            int slot = Array.IndexOf(bones, wrist);
            var root = bind[slot];
            foreach (var bone in bones.Where(t => t == wrist || t.IsChildOf(wrist)))
            {
                var m = root * bind[Array.IndexOf(bones, bone)].inverse;
                joints.Add(FormattableString.Invariant($"{side},{bone.name},{bone.parent.name},{m.m00:R},{m.m01:R},{m.m02:R},{m.m03:R},{m.m10:R},{m.m11:R},{m.m12:R},{m.m13:R},{m.m20:R},{m.m21:R},{m.m22:R},{m.m23:R}"));
            }
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 p = root.MultiplyPoint3x4(points[i]);
                if (p.sqrMagnitude > .24f * .24f) continue;
                var vertex = points[i];
                indices.Add(FormattableString.Invariant($"{side},{i},{p.x:R},{p.y:R},{p.z:R},{vertex.x:R},{vertex.y:R},{vertex.z:R}"));
            }
        }
        File.WriteAllLines(Scratch + "hand-surface.csv", indices);
        File.WriteAllLines(Scratch + "hand-joints.csv", joints);
    }

    public static Task<string> StudioBefore() => Studio("Before", true);
    public static Task<string> StudioAfter() => Studio("After");
    public static Task<string> LiveBefore() => Live("Before");
    public static Task<string> LiveAfter() => Live("After");
    public static Task<string> LiveActions() => Live("After", true);
    public static Task<string> LiveReplay() => Live("After", true, true);

    public static async Task<string> KeeperFlight()
    {
        if (HubMatchBridge.Active)
            throw new InvalidOperationException("Use the existing profile-free High Keeper Save fixture.");
        await Wait(() => Object.FindObjectsByType<PrototypeGoalkeeper>().Any(k => k.Deflections > 0),
            "The active keeper made a swept deflection in advancing flight.");
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().First(k => k.Deflections > 0);
        var ball = Object.FindAnyObjectByType<BallController>();
        string result = FormattableString.Invariant($"Existing High Keeper Save fixture. Attempts {keeper.SaveAttempts}, deflections {keeper.Deflections}, catches {keeper.Catches}, ball radius {ball.Radius:F3} m.");
        File.WriteAllText(Output + "Keeper-flight-verification.txt", result + "\n");
        await GameView("Keeper-Deflection");
        return result;
    }

    public static string BindProduction()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Stop Play Mode before saving the ball and shared athlete.");
        var scene = SceneManager.GetActiveScene();
        if (scene.name != "OlympicMatchArena" || scene.isDirty)
            throw new InvalidOperationException("Open the saved OlympicMatchArena before binding production.");
        var ball = Object.FindAnyObjectByType<BallController>();
        var view = ball.GetComponentsInChildren<MeshFilter>().Single();
        var prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            prefab.GetComponent<AthleteHandPresentation>()
                .ConfigureBallGrip(File.ReadAllText("Tools/Art/Athlete002BallGrip.json"));
            if (PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath) == null)
                throw new InvalidOperationException("Could not save calibrated Athlete 002.");
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        ToduStudios.WaterPolo.Editor.CompetitionBallSetup.SetCompetitionScale(ball, view);
        UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
        if (!UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene))
            throw new InvalidOperationException("Could not save the ball radius and visual scale.");
        return Audit();
    }

    sealed class MemoryProfile : IProfileRepository
    {
        string saved;
        public LocalProfile Load() => saved == null ? null : LocalProfileCodec.FromJson(saved);
        public void Save(LocalProfile profile) => saved = JsonUtility.ToJson(profile);
    }

    static async Task<string> Live(string label, bool actions = false, bool replayOnly = false)
    {
        var hub = Object.FindAnyObjectByType<HubView>();
        var app = HubApplication.Instance;
        if (!Application.isPlaying || hub?.Page != "Lobby" || app == null)
            throw new InvalidOperationException("Start Boot and wait for MainLobby.");
        var profile = app.Progression;
        string profileBefore = PhysicalProfileHash(HubApplication.SavePath);
        string backupBefore = PhysicalProfileHash(HubApplication.SavePath + ".bak");
        app.UseVerificationProfile(new HubProgression(profile.Catalog, new MemoryProfile(), divisions: profile.Divisions));
        var result = new List<string>();
        try
        {
            hub.home.play.onClick.Invoke();
            await Wait(() => hub.Page == "Play", "Play menu");
            Object.FindObjectsByType<Button>().Single(b => b.name == "Mode_quick").onClick.Invoke();
            await Wait(() => SceneManager.GetActiveScene().name == "OlympicMatchArena", "Quick Match route");
            var intro = Object.FindAnyObjectByType<PreMatchPresentation>();
            await Wait(() => intro != null && intro.Active, "Opening presentation");
            intro.SkipAll();
            var match = Object.FindAnyObjectByType<PrototypeMatch>();
            var ball = Object.FindAnyObjectByType<BallController>();
            var roster = Object.FindAnyObjectByType<PrototypeRoster>();
            var selection = Object.FindAnyObjectByType<PlayerSelection>();
            await Wait(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Live opening possession");
            result.Add(Audit());
            var bones = roster.Members.Select(s => s.GetComponentInChildren<RiggedSwimmerVisual>(true)).ToArray();
            var skins = bones.Select(r => r.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == "AthleteBody")).ToArray();
            if (skins.Length != 14 || skins.Any(s => s.sharedMesh != skins[0].sharedMesh))
                throw new InvalidOperationException("The saved match did not use the shared body on all fourteen starters.");
            result.Add($"Boot > Play > Quick Match reached live frames with {skins.Length} shared bodies and {Object.FindAnyObjectByType<PoolsideReserveBenches>().Count} reserve actors.");
            if (!actions) await GameView(label + "-Quick-Match");

            foreach (var brain in Object.FindObjectsByType<PrototypeSwimmerAI>()) brain.enabled = false;
            var athlete = roster.FieldPlayers.First(p => p.Team == selection.HumanTeam && p.EligibleForPlay);
            if (!selection.Select(athlete)) throw new InvalidOperationException("Could not select a live field player.");
            var rig = athlete.GetComponentInChildren<RiggedSwimmerVisual>();
            var skin = rig.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.name == "AthleteBody");
            int count = 0;
            foreach (var player in roster.Members.Where(p => p != athlete && p.IsFieldPlayer))
            {
                player.Motor.ResetPose(new Vector3(count % 2 == 0 ? 8f : -8f, 0f, -8f + count), Quaternion.identity);
                count++;
            }
            if (actions)
            {
                await VerifyActions(match, ball, roster, selection, athlete, result, replayOnly);
                return string.Join("\n", result);
            }
            athlete.GetComponent<SwimmerInput>().enabled = false;
            var spot = new Vector3(-2f, 0f, -4f);
            var direction = Vector3.forward;
            athlete.Motor.ResetPose(spot, Quaternion.LookRotation(direction));
            ball.ResetForRestart(spot + direction * .46f);
            await Wait(() => ball.Owner == athlete.Interaction ||
                ball.CanCollect && athlete.Interaction.TryCollect(), "Physical pickup");
            await Wait(() => !ball.IsGathering, "Settle the owned ball");

            var rows = new List<string> { "pose,time_s,diameter_m,region,min_signed_mm,within_3mm,region_vertices" };
            var regions = ReadRegions();
            var baked = new Mesh();
            var vertices = new List<Vector3>(skin.sharedMesh.vertexCount);
            try
            {
                for (int heading = 0; heading < 3; heading++)
                {
                    direction = Quaternion.Euler(0f, 90f * heading, 0f) * Vector3.forward;
                    athlete.Motor.SetFacingDirection(direction);
                    await Wait(() => Vector3.Dot(athlete.transform.forward, direction) > .91f, "Turn with possession");
                    await Awaitable.EndOfFrameAsync();
                    Record(rows, "Hold-" + heading, Time.time, ball.Radius * 2f, ball.transform.position, skin, baked, vertices, regions);
                    float gap = Vector3.Distance(ball.transform.position, rig.EvaluatedBallGrip);
                    result.Add($"Hold heading {heading} grip-centre delta {gap * 1000f:F2} mm.");
                    if (gap > .012f || ball.Owner != athlete.Interaction)
                        throw new InvalidOperationException("The ball detached during possession.");
                    if (heading == 0) SaveLiveGrip(label, match, ball, rig);
                }
                File.WriteAllLines(Output + label + "-Live-contact.csv", rows);
                athlete.Motor.ResetPose(spot, Quaternion.identity);
                athlete.Motor.SetMoveInput(Vector2.up, usePossessionFacing: true);
                await Wait(() => athlete.Motor.Velocity.magnitude > 1.35f && ball.Owner == athlete.Interaction, "Swim with possession");
                var stamina = athlete.GetComponent<SwimmerStamina>();
                stamina.RequestSprint(true);
                await Wait(() => ball.IsDribbling && stamina.IsSprinting &&
                    Mathf.Abs(ball.transform.position.y - ball.SurfaceHeight) < .035f, "Sprint leads the ball at the surface");
                result.Add($"Sprint dribble centre {ball.transform.position.y - ball.SurfaceHeight:F3} m above the float centre, hand distance {Vector3.Distance(ball.transform.position, rig.EvaluatedBallGrip):F3} m.");
                athlete.Motor.SetMoveInput(Vector2.zero);
                stamina.RequestSprint(false);
                await Wait(() => !ball.IsDribbling || ball.Owner != athlete.Interaction, "Sprint stopped leading the ball");
                float peak = 0f;
                bool sampledGather = ball.IsGathering;
                while (ball.IsGathering)
                {
                    await Awaitable.EndOfFrameAsync();
                    peak = Mathf.Max(peak, Vector3.Distance(ball.PhysicsPosition, rig.EvaluatedBallGrip));
                }
                if (ball.Owner != athlete.Interaction) throw new InvalidOperationException("Gather lost the physical ball.");
                result.Add($"Gather retained ownership. Transition sampled {sampledGather}, maximum ball/grip centre separation during the reach {peak * 1000f:F1} mm.");
                Record(rows, "AfterGather", Time.time, ball.Radius * 2f, ball.transform.position, skin, baked, vertices, regions);
                File.WriteAllLines(Output + label + "-Live-contact.csv", rows);
                if (label == "After")
                {
                    await RecordPerformance();
                    var charge = athlete.GetComponent<ShotCharge>();
                    if (match.IsPlaying && selection.Select(athlete) && charge.BeginCharge())
                    {
                        await Awaitable.NextFrameAsync();
                        if (!charge.ReleaseCharge()) throw new InvalidOperationException("Release after gathering was rejected.");
                        await Wait(() => ball.LastReleaser == athlete.Interaction && ball.ReleaseKind == BallReleaseKind.Shot,
                            "Physical quick shot after gather");
                        result.Add("A quick charge after gathering launched the same owned ball.");
                    }
                }
            }
            finally { Object.Destroy(baked); }
        }
        finally
        {
            if (SceneManager.GetActiveScene().name == "OlympicMatchArena")
            {
                app.ReturnToLobby(true);
                await Wait(() => Object.FindAnyObjectByType<HubView>()?.Page == "Lobby", "Return to MainLobby");
            }
            app.UseVerificationProfile(profile);
            if (PhysicalProfileHash(HubApplication.SavePath) != profileBefore ||
                PhysicalProfileHash(HubApplication.SavePath + ".bak") != backupBefore)
                throw new InvalidOperationException("The real profile or its backup changed.");
            result.Add("Returned to MainLobby. Real profile and backup hashes match.");
            string report = replayOnly ? "Live-replay" : actions ? "Live-actions" : label + "-Live-possession";
            File.WriteAllLines(Output + report + ".txt", result);
        }
        return string.Join("\n", result);
    }

    static async Task RecordPerformance()
    {
        using var arm = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Water Polo Arm Contact", 60);
        using var hands = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Water Polo Calibrated Fingers", 60);
        using var gc = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 60);
        var step = new List<float>();
        for (int i = 0; i < 48; i++)
        {
            await Awaitable.NextFrameAsync();
            step.Add(Time.unscaledDeltaTime * 1000f);
        }
        string Describe(ProfilerRecorder recorder, string displayUnit, float divisor)
        {
            if (!recorder.Valid || recorder.Count == 0) return "counter unavailable";
            var samples = recorder.ToArray().Select(s => s.Value / divisor).OrderBy(x => x).ToArray();
            return FormattableString.Invariant($"p50 {samples[samples.Length / 2]:F3} {displayUnit}, p95 {samples[(int)(samples.Length * .95f)]:F3} {displayUnit}, {samples.Length} frame samples");
        }
        step.Sort();
        File.WriteAllLines(Output + "Editor-performance.txt", new[]
        {
            "Windows Unity Editor, controlled live settled field possession. Rendering, debug tools and the fixture contribute to whole-frame data.",
            $"Arm contact marker, aggregate per frame: {Describe(arm, "ms", 1e6f)}.",
            $"Calibrated fingers marker, aggregate per frame: {Describe(hands, "ms", 1e6f)}.",
            $"Whole-frame GC: {Describe(gc, "bytes", 1f)}.",
            FormattableString.Invariant($"Unscaled frame interval p50 {step[24]:F2} ms and p95 {step[45]:F2} ms."),
        });
    }

    static async Task VerifyActions(PrototypeMatch match, BallController ball, PrototypeRoster roster,
        PlayerSelection selection, SwimmerIdentity athlete, List<string> result, bool replayOnly)
    {
        var partner = roster.FieldPlayers.First(p => p.Team == athlete.Team && p != athlete);
        var opponent = roster.FieldPlayers.First(p => p.Team != athlete.Team);
        var opponentPartner = roster.FieldPlayers.First(p => p.Team == opponent.Team && p != opponent);
        foreach (var player in new[] { athlete, partner }) player.GetComponent<SwimmerInput>().enabled = false;
        var releaseRows = new List<string> { "action,kind,source,latency_ms,start_x,start_y,start_z,speed_m_s,grip_delta_mm" };
        var contactRows = new List<string> { "pose,time_s,diameter_m,region,min_signed_mm,within_3mm,region_vertices" };
        var regions = ReadRegions();
        var vertices = new List<Vector3>();
        var mesh = new Mesh();
        var left = new Vector3(-2f, 0f, -4.5f);
        int passes = 0, shots = 0;
        var failed = new List<string>();

        RiggedSwimmerVisual Visual(SwimmerIdentity player) => player.GetComponentInChildren<RiggedSwimmerVisual>();
        void Check(bool condition, string what)
        {
            if (!condition) throw new InvalidOperationException(what);
        }

        async Task Probe(string name, Func<Task> probe)
        {
            try { await probe(); }
            catch (InvalidOperationException failure)
            {
                failed.Add(name);
                result.Add($"{name} incomplete: {failure.Message}");
            }
        }

        async Task Own(SwimmerIdentity owner, Vector3 at, Vector3 facing)
        {
            if (!match.IsPlaying)
            {
                match.RestartMatch();
                var intro = Object.FindAnyObjectByType<PreMatchPresentation>();
                if (intro != null && intro.Active) intro.SkipAll();
                await Wait(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Resume isolated open play through a new kickoff.");
            }
            foreach (var player in roster.FieldPlayers.Where(p => p != owner))
                player.Motor.ResetPose(new Vector3(player == partner || player.Team != owner.Team ? 7.7f : -7.6f,
                    0f, -8f + player.CapNumber), Quaternion.identity);
            owner.Motor.ResetPose(at, Quaternion.LookRotation(facing));
            if (owner.Team == selection.HumanTeam) Check(selection.Select(owner), "Select active field player.");
            // ResetPose can clamp the fixture's requested point to the legal pool.
            ball.ResetForRestart(owner.Motor.Position + owner.Motor.Facing * .60f);
            await Wait(() => ball.Owner == owner.Interaction || ball.CanCollect && owner.Interaction.TryCollect(), "Physical fixture pickup");
            await Wait(() => !ball.IsGathering, "Settle physical fixture possession");
            await Awaitable.EndOfFrameAsync();
        }

        void Sample(SwimmerIdentity player, string stage)
        {
            var skin = Visual(player).GetComponentsInChildren<SkinnedMeshRenderer>()
                .Single(r => r.name == "AthleteBody");
            Record(contactRows, stage, Time.time, ball.Radius * 2f, ball.transform.position, skin, mesh, vertices, regions);
        }

        async Task Deliver(SwimmerIdentity owner, string name, Func<bool> request, BallReleaseKind expected,
            ActionFilm film = null)
        {
            int releases = 0;
            float elapsed = 0f, error = 0f, speed = 0f;
            Vector3 origin = default;
            bool evaluated = false;
            float began = Time.time;
            var rig = Visual(owner);
            void Released(SwimmerBallInteraction from, BallReleaseKind kind)
            {
                if (from != owner.Interaction || kind != expected) return;
                releases++;
                elapsed = Time.time - began;
                origin = ball.ShotOrigin;
                error = Vector3.Distance(origin, rig.EvaluatedBallGrip);
                speed = ball.Velocity.magnitude;
                evaluated = ball.IsEvaluatedRelease;
            }
            ball.Released += Released;
            try
            {
                film?.Frame(rig, ball, 0);
                Check(request() && ball.HasPendingThrow && ball.Owner == owner.Interaction, "Throw request entered preparation.");
                while (Time.time - began < .04f && ball.HasPendingThrow) await Awaitable.EndOfFrameAsync();
                film?.Frame(rig, ball, 1);
                while (Time.time - began < .085f && ball.HasPendingThrow) await Awaitable.EndOfFrameAsync();
                film?.Frame(rig, ball, 2);
                await Wait(() => releases > 0, "Authoritative release event");
                await Awaitable.EndOfFrameAsync();
                film?.Frame(rig, ball, 3);
                Sample(owner, name + "-release");
                float followAt = Time.time + .09f;
                while (Time.time < followAt) await Awaitable.EndOfFrameAsync();
                film?.Frame(rig, ball, 4);
                Check(releases == 1 && evaluated && error < .012f && ball.LastReleaser == owner.Interaction,
                    $"Expected one evaluated launch. Count {releases}, origin delta {error:F4} m.");
                releaseRows.Add(FormattableString.Invariant($"{name},{expected},{ball.LastReleaseSource},{elapsed * 1000f:F1},{origin.x:F5},{origin.y:F5},{origin.z:F5},{speed:F4},{error * 1000f:F3}"));
                if (expected == BallReleaseKind.Pass) passes++;
                else shots++;
            }
            finally { ball.Released -= Released; }
        }

        async Task Pass(float distance, SwimmerIdentity from, SwimmerIdentity receiver, BallActionSource source, string name)
        {
            await Own(from, left, Vector3.forward);
            receiver.Motor.ResetPose(left + Vector3.forward * distance, Quaternion.LookRotation(Vector3.back));
            using var delivery = new ActionFilm(match);
            using var receiving = new ActionFilm(match);
            var receiverRig = Visual(receiver);
            bool firstFrame = false;
            float captureGap = float.NaN;
            void Received(SwimmerBallInteraction oldOwner, SwimmerBallInteraction next)
            {
                if (next == receiver.Interaction) firstFrame = true;
            }
            ball.PossessionChanged += Received;
            try
            {
                await Deliver(from, name, () => from.GetComponent<SwimmerPassing>().TryPassTo(receiver, source),
                    BallReleaseKind.Pass, source == BallActionSource.HumanInput ? delivery : null);
                int col = 0;
                float deadline = Time.time + 2.4f;
                while (!firstFrame && Time.time < deadline)
                {
                    await Awaitable.EndOfFrameAsync();
                    if (col < 3 && Vector3.Distance(receiver.Motor.Position, ball.PhysicsPosition) < (2.3f - col * .56f))
                        receiving.Frame(receiverRig, ball, col++);
                }
                Check(firstFrame && ball.Owner == receiver.Interaction, $"{distance:F1} m pass did not complete the swept catch.");
                await Awaitable.EndOfFrameAsync();
                captureGap = Vector3.Distance(ball.PhysicsPosition, receiverRig.EvaluatedBallGrip);
                Sample(receiver, name + "-catch");
                receiving.Frame(receiverRig, ball, 3);
                await Wait(() => !ball.IsGathering, "Catch absorbs into possession");
                receiving.Frame(receiverRig, ball, 4);
                if (source == BallActionSource.HumanInput)
                {
                    delivery.Save(name + "-live");
                    receiving.Save(name + "-receive");
                }
                result.Add(FormattableString.Invariant($"{name}: {distance:F1} m dry pass caught, catch-frame grip-centre delta {captureGap * 1000f:F1} mm."));
                if (name == "Long-Pass")
                {
                    var charge = receiver.GetComponent<ShotCharge>();
                    Check(selection.Select(receiver) && charge.BeginCharge(), "The active receiver can charge after catching.");
                    await Awaitable.NextFrameAsync();
                    await Deliver(receiver, "Shot after receive", () => charge.ReleaseCharge(), BallReleaseKind.Shot);
                    result.Add("The active receiver caught the pass and issued a physical quick shot.");
                }
            }
            finally { ball.PossessionChanged -= Received; }
        }

        async Task Charge(string name, float duration, bool fake = false)
        {
            await Own(athlete, left, Vector3.forward);
            var charge = athlete.GetComponent<ShotCharge>();
            if (fake)
            {
                var combat = athlete.GetComponent<SwimmerCombatActions>();
                object token = new();
                Check(combat.BeginFake(token), "Existing fake command accepted.");
                float endFake = Time.time + .26f;
                while (Time.time < endFake) await Awaitable.EndOfFrameAsync();
                Check(ball.Owner == athlete.Interaction && !ball.HasPendingThrow, "Fake retained exclusive possession.");
                combat.EndFake(token);
            }
            Check(charge.BeginCharge(), "Existing charge command accepted.");
            float charged = Time.time + duration;
            if (duration > .25f) athlete.Motor.SetFacingDirection(Vector3.forward + Vector3.right * .25f);
            while (Time.time < charged) await Awaitable.EndOfFrameAsync();
            Sample(athlete, name + "-charge");
            using var film = new ActionFilm(match);
            await Deliver(athlete, name, () => charge.ReleaseCharge(), BallReleaseKind.Shot, duration > .65f ? film : null);
            if (duration > .65f) film.Save("Charged-Shot-live");
            result.Add($"{name}: charged {duration:F2} s and launched once. Mode {ball.CurrentShot}.");
        }

        try
        {
            if (replayOnly)
            {
                await GoalAndReplay();
            }
            else
            {
                await Probe("Short pass", () => Pass(3.4f, athlete, partner, BallActionSource.HumanInput, "Short-Pass"));
                await Probe("Long pass", () => Pass(8.5f, athlete, partner, BallActionSource.HumanInput, "Long-Pass"));
                await Probe("Tactical AI pass", () => Pass(6.2f, opponent, opponentPartner, BallActionSource.TacticalAI, "AI pass"));
                await Probe("Quick shot", () => Charge("Quick shot", .045f));
                await Probe("Medium charge", () => Charge("Medium charge", .34f));
                await Probe("High charge", () => Charge("High charge", .73f));
                await Probe("Fake to shot", () => Charge("Fake to shot", .26f, true));

                await Probe("Cancel and steal", async () =>
                {
                    await Own(athlete, left, Vector3.forward);
                    var charge = athlete.GetComponent<ShotCharge>();
                    Check(charge.BeginCharge(), "Start cancellable preparation.");
                    charge.CancelCharge();
                    Check(!charge.ReleaseCharge() && ball.Owner == athlete.Interaction && !ball.HasPendingThrow, "Canceled charge produced a throw.");
                    opponent.Motor.ResetPose(athlete.Motor.Position + Vector3.forward * .88f, Quaternion.LookRotation(Vector3.back));
                    await Awaitable.EndOfFrameAsync();
                    Check(ball.TrySteal(opponent.Interaction, 1.1f, .25f, 0f, .2f) == StealResult.Success &&
                          ball.Owner == opponent.Interaction, "Authoritative steal did not transfer the single ball.");
                    result.Add("Canceled charge retained possession. Staged legal steal transferred the ball once through the ball API.");
                });

                var goal = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == athlete.Team).AttackingGoal;
                await Probe("Center wet entry and backhand", async () =>
                {
                    var center = roster.FieldPlayers.First(p => p.Team == athlete.Team && p.FieldPosition == FieldPositionRole.CentreForward);
                    var passer = center == athlete ? partner : athlete;
                    var forward = goal.transform.forward;
                    var entry = goal.transform.position - forward * 3.75f;
                    await Own(passer, entry - forward * 4f, forward);
                    center.Motor.ResetPose(entry, Quaternion.LookRotation(-forward));
                    center.GetComponent<SwimmerInput>().enabled = false;
                    await Deliver(passer, "Center wet entry", () => ball.TryPass(passer.Interaction, forward, 7.5f,
                        center.GetComponent<SwimmerPassing>(), .10f, 2.5f, PassDelivery.Wet, BallActionSource.HumanInput, entry),
                        BallReleaseKind.Pass);
                    float wetDeadline = Time.time + 3f;
                    while (ball.Owner == null && Time.time < wetDeadline)
                    {
                        await Awaitable.NextFrameAsync();
                        Vector3 target = ball.IsAirborne && ball.CenterEntryTarget.HasValue ? ball.CenterEntryTarget.Value : ball.PhysicsPosition;
                        Vector3 travel = target - center.Motor.Position;
                        center.Motor.SetMoveInput(Vector2.ClampMagnitude(new Vector2(travel.x, travel.z) * 1.7f, 1f), usePossessionFacing: true);
                    }
                    center.Motor.SetMoveInput(Vector2.zero);
                    Check(ball.Owner == center.Interaction, "Center receives the wet entry after the ball lands.");
                    await Wait(() => !ball.IsGathering, "Center settles possession");
                    Check(selection.Select(center), "Select center for existing contextual finish.");
                    center.Motor.ResetPose(entry, Quaternion.LookRotation(-forward));
                    await Wait(() => Vector3.Dot(center.transform.forward, -forward) > .94f, "Center faces back before release");
                    await Deliver(center, "Center backhand", () => center.Interaction.TryShoot(14f, ShotType.Normal), BallReleaseKind.Shot);
                    Check(ball.LastCenterFinish == "CenterBackhand", "The back-facing center selected its distinct backhand.");
                    result.Add("Staged wet entry was picked up by the center and released through the existing backhand motion.");
                });
            }
        }
        finally
        {
            Object.Destroy(mesh);
            File.WriteAllLines(Output + (replayOnly ? "Replay-release-trace.csv" : "Release-trace.csv"), releaseRows);
            if (!replayOnly) File.WriteAllLines(Output + "Catch-and-release-contact.csv", contactRows);
        }
        result.Add($"Verified {passes} authoritative pass launches and {shots} shot launches. Incomplete probes: {(failed.Count == 0 ? "none" : string.Join(", ", failed))}.");

        async Task GoalAndReplay()
        {
            var goal = Object.FindObjectsByType<PrototypeTeamTactics>().Single(t => t.Team == athlete.Team).AttackingGoal;
            var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.Identity.Team != athlete.Team);
            await Probe("Keeper and goal replay", async () =>
            {
                Vector3 forward = goal.transform.forward;
                await Own(athlete, goal.transform.position - forward * 5.3f, forward);
                keeper.Identity.Motor.ResetPose(goal.transform.position - forward * 1.3f, Quaternion.LookRotation(-forward));
                keeper.enabled = false;
                await Deliver(athlete, "Goal shot", () => athlete.Interaction.TryShoot(20f, ShotType.Powerful), BallReleaseKind.Shot);
                await Wait(() => goal.transform.InverseTransformPoint(ball.PhysicsPosition).z > -1.8f, "Goal shot approached the keeper");
                if (!match.GoalPresentationActive)
                {
                    var point = ball.PhysicsPosition;
                    var aimed = goal.transform.position + forward * .54f + Vector3.up * .40f;
                    Check(ball.TryDeflectContact(keeper.Identity.Interaction, point, BallTrajectory.Velocity(point, aimed, .14f)),
                        "Staged keeper deflection through the physics API.");
                    result.Add("The moving shot was deflected through the keeper contact API. This fixture injects the keeper contact.");
                }
                var replay = match.GoalPresentation;
                await Wait(() => replay.Phase == GoalPresentationPhase.Broadcast, "Goal and broadcast replay");
                GameObject stage = null;
                await Wait(() => (stage = GameObject.Find("Goal replay actors (render only)")) != null,
                    "Broadcast made the replay actors visible");
                var liveVisual = ball.GetComponentsInChildren<MeshFilter>(true).Single().sharedMesh;
                var replayBall = stage.GetComponentsInChildren<MeshFilter>(true).SingleOrDefault(m => m.sharedMesh == liveVisual);
                Check(replayBall != null, "Prepared replay contains the branded live ball mesh.");
                var size = Vector3.Scale(replayBall.sharedMesh.bounds.size, replayBall.transform.lossyScale);
                int fingers = stage.GetComponentsInChildren<Transform>().Count(t => t.name == "middle_02_r");
                Check(Mathf.Abs(Mathf.Max(size.x, size.y, size.z) - .22f) < .001f && fingers == 14 &&
                      stage.GetComponentsInChildren<BallController>(true).Length == 0, "Replay uses the same ball scale, complete hand hierarchy and render-only ball.");
                var before = replay.PlaybackBall;
                await Wait(() => (before - replay.PlaybackBall).sqrMagnitude > .04f, "Replay ball trajectory advances");
                await GameView("Goal-Replay");
                result.Add($"Goal score and moving broadcast replay. Render mesh {size:F4} m, {fingers} right middle finger chains, {replay.RecordedFrames} sampled frames.");
                replay.SkipAll();
            });
        }
    }

    static async Task GameView(string name)
    {
        await Awaitable.EndOfFrameAsync();
        var image = ScreenCapture.CaptureScreenshotAsTexture();
        try { File.WriteAllBytes(Output + name + ".png", image.EncodeToPNG()); }
        finally { Object.Destroy(image); }
    }

    sealed class ActionFilm : IDisposable
    {
        const int Width = 420, Height = 340;
        readonly Camera lens;
        readonly RenderTexture frame = new(Width, Height, 24);
        readonly Texture2D strip = new(Width * 5, Height, TextureFormat.RGB24, false);

        public ActionFilm(PrototypeMatch match)
        {
            lens = new GameObject("Action verification camera").AddComponent<Camera>();
            lens.CopyFrom(match.GameplayView.GetComponent<Camera>());
            lens.enabled = false;
            lens.orthographic = true;
            lens.orthographicSize = .79f;
            lens.aspect = (float)Width / Height;
            lens.targetTexture = frame;
        }

        public void Frame(RiggedSwimmerVisual athlete, BallController ball, int column)
        {
            var facing = athlete.identity.transform.forward;
            var side = Vector3.Cross(Vector3.up, facing);
            var aim = Vector3.Lerp(athlete.HeadPosition - Vector3.up * .20f, athlete.RightHand.position, .42f);
            aim += Vector3.ClampMagnitude(ball.transform.position - aim, .30f) * .35f;
            var direction = (side * .90f + facing * .38f + Vector3.up * .28f).normalized;
            lens.transform.SetPositionAndRotation(aim + direction * 3f, Quaternion.LookRotation(-direction));
            var previous = RenderTexture.active;
            lens.Render();
            RenderTexture.active = frame;
            strip.ReadPixels(new Rect(0, 0, Width, Height), column * Width, 0, false);
            RenderTexture.active = previous;
        }

        public void Save(string name) => File.WriteAllBytes(Output + name + ".png", strip.EncodeToPNG());

        public void Dispose()
        {
            frame.Release();
            Object.Destroy(frame);
            Object.Destroy(strip);
            Object.Destroy(lens.gameObject);
        }
    }

    static void SaveLiveGrip(string label, PrototypeMatch match, BallController ball, RiggedSwimmerVisual athlete)
    {
        var camera = new GameObject("Live grip evidence camera").AddComponent<Camera>();
        camera.CopyFrom(match.GameplayView.GetComponent<Camera>());
        camera.enabled = false;
        camera.orthographic = true;
        camera.orthographicSize = .32f;
        const int width = 620, height = 460;
        var target = new RenderTexture(width, height, 24);
        var shot = new Texture2D(width, height, TextureFormat.RGB24, false);
        camera.targetTexture = target;
        camera.aspect = (float)width / height;
        var focus = (ball.transform.position + athlete.RightHand.position) * .5f + Vector3.up * .10f;
        var direction = new Vector3(.9f, .62f, .53f).normalized;
        camera.transform.SetPositionAndRotation(focus + direction * 3f, Quaternion.LookRotation(-direction));
        var active = RenderTexture.active;
        try
        {
            camera.Render();
            RenderTexture.active = target;
            shot.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
            File.WriteAllBytes(Scratch + label + "-Live-Grip.png", shot.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = active;
            target.Release();
            Object.Destroy(target);
            Object.Destroy(shot);
            Object.Destroy(camera.gameObject);
        }
    }

    static async Task Wait(Func<bool> condition, string description)
    {
        float deadline = Time.realtimeSinceStartup + 14f;
        while (!condition() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
        if (!condition()) throw new InvalidOperationException(description);
    }

    static string PhysicalProfileHash(string path)
    {
        if (!File.Exists(path)) return "";
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    static async Task<string> Studio(string label, bool legacy = false)
    {
        var hub = Object.FindAnyObjectByType<HubView>();
        if (!Application.isPlaying || hub == null) throw new InvalidOperationException("Start Boot and wait for MainLobby.");
        hub.Show("Tactics");
        hub.Show("Athlete Studio");
        await Awaitable.NextFrameAsync();
        var stage = Object.FindAnyObjectByType<AthleteStudioStage>();
        var animator = stage.PreviewAthlete.GetComponent<Animator>();
        var wrist = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var skin = stage.PreviewAthlete.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
        var sphere = stage.PreviewCamera.transform.parent.Find("Preview Ball").GetComponent<MeshFilter>();
        var catalog = (AthleteStudioCatalog)typeof(AthleteStudioStage).GetField("catalog", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(stage);
        var clock = typeof(AthleteStudioStage).GetProperty(nameof(AthleteStudioStage.MotionTime));
        var dirty = typeof(AthleteStudioStage).GetField("dirty", BindingFlags.Instance | BindingFlags.NonPublic);
        var baseline = legacy ? new LegacyStudioGrip(stage, sphere, animator) : null;
        var camera = new GameObject("Grip evidence camera").AddComponent<Camera>();
        camera.CopyFrom(stage.PreviewCamera);
        camera.enabled = false;
        const int width = 400, height = 340;
        var target = new RenderTexture(width, height, 24);
        camera.targetTexture = target;
        camera.aspect = (float)width / height;
        var baked = new Mesh();
        var vertices = new List<Vector3>(skin.sharedMesh.vertexCount);
        var rows = new List<string> { "pose,time_s,diameter_m,region,min_signed_mm,within_3mm,region_vertices" };
        var regions = ReadRegions();
        try
        {
            foreach (var (name, times) in new (string, float[])[]
            {
                ("Possession", new[] {.55f}), ("Receive", new[] {.27f, .52f, .78f, 1.12f}),
                ("Pass", new[] {.24f, .57f, .9f, .97f, 1.12f}), ("Shoot", new[] {.32f, .65f, .9f, .97f, 1.14f}),
                ("Fake", new[] {.66f})
            })
            {
                int option = Array.FindIndex(catalog.moves, m => m.name == name);
                stage.SelectMove(option);
                stage.Playing = false;
                int columns = name == "Possession" ? 4 : times.Length;
                var sheet = new Texture2D(width * columns, height, TextureFormat.RGB24, false);
                try
                {
                    for (int i = 0; i < times.Length; i++)
                    {
                        clock.SetValue(stage, times[i]);
                        dirty.SetValue(stage, true);
                        await Awaitable.NextFrameAsync();
                        await Awaitable.EndOfFrameAsync();
                        baseline?.RestoreSample(catalog.moves[option], times[i], i);
                        float diameter = sphere.sharedMesh.bounds.size.x * sphere.transform.lossyScale.x;
                        Record(rows, name, times[i], diameter, sphere.transform.position, skin, baked, vertices, regions);
                        if (name == "Possession")
                        {
                            float[] yaw = { 0f, 85f, 155f, 42f };
                            for (int view = 0; view < columns; view++)
                                Paint(sheet, view, yaw[view], (wrist.position + sphere.transform.position) * .5f, .23f);
                        }
                        else Paint(sheet, i, 55f, stage.PreviewCamera.transform.parent.position +
                            new Vector3(.23f, 1.45f, .15f), .77f);
                    }
                    File.WriteAllBytes(Scratch + label + "-Studio-" + name + ".png", sheet.EncodeToPNG());
                }
                finally { Object.Destroy(sheet); }
            }
            File.WriteAllLines(Output + label + "-Studio-contact.csv", rows);
            return $"{label}: measured Studio ball and the evaluated right hand in {rows.Count - 1} region samples.";
        }
        finally
        {
            hub.Show("Lobby");
            Object.Destroy(baked);
            Object.Destroy(camera.gameObject);
            target.Release();
            Object.Destroy(target);
        }

        void Paint(Texture2D sheet, int column, float yaw, Vector3 focus, float scale)
        {
            camera.orthographicSize = scale;
            Vector3 direction = Quaternion.Euler(8f, yaw, 0f) * Vector3.forward;
            camera.transform.SetPositionAndRotation(focus + direction * 3f, Quaternion.LookRotation(-direction));
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            sheet.ReadPixels(new Rect(0, 0, width, height), column * width, 0, false);
            RenderTexture.active = previous;
        }
    }

    // Recreates the archived 33A.5A.1 dry-preview callers against the same studio
    // character and camera. It has no production gameplay or serialized state.
    sealed class LegacyStudioGrip
    {
        const float Radius = .14f;
        readonly AthleteStudioStage stage;
        readonly MeshFilter ball;
        readonly Animator animator;
        readonly object solver;
        readonly MethodInfo apply, receive, grip, fingers, correctives;
        readonly Type motion;
        readonly FieldInfo clip, graph;
        Vector3 launch;
        bool launched;

        public LegacyStudioGrip(AthleteStudioStage stage, MeshFilter ball, Animator animator)
        {
            this.stage = stage;
            this.ball = ball;
            this.animator = animator;
            var type = typeof(AthleteHandPresentation).Assembly.GetType("ToduStudios.WaterPolo.WaterVisuals.WaterPoloThrowPose", true);
            solver = Activator.CreateInstance(type, new object[] { animator, Vector3.forward, null });
            apply = type.GetMethod("Apply");
            receive = type.GetMethod("Receive");
            grip = type.GetMethod("Grip");
            motion = apply.GetParameters()[7].ParameterType;
            fingers = typeof(AthleteHandPresentation).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            correctives = typeof(AthletePoseCorrectives).GetMethod("Evaluate", BindingFlags.Instance | BindingFlags.NonPublic);
            clip = typeof(AthleteStudioStage).GetField("clip", BindingFlags.Instance | BindingFlags.NonPublic);
            graph = typeof(AthleteStudioStage).GetField("graph", BindingFlags.Instance | BindingFlags.NonPublic);
        }

        public void RestoreSample(AthleteStudioCatalog.Move move, float time, int frame)
        {
            if (frame == 0) launched = false;
            var source = (AnimationClipPlayable)clip.GetValue(stage);
            source.SetTime(Mathf.Min(time, move.clip.length - .0001f));
            ((PlayableGraph)graph.GetValue(stage)).Evaluate(0f);
            animator.GetComponent<AthleteLegPresentation>().Preview(move.legs, time / move.clip.length, time);
            fingers.Invoke(animator.GetComponent<AthleteHandPresentation>(), null);
            ball.transform.localScale = Vector3.one * (2f * Radius / ball.sharedMesh.bounds.size.x);
            float load = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / .66f));
            var origin = ball.transform.parent.position;
            var facing = Vector3.forward;
            float surface = origin.y + .86f;
            if (move.motion == AthleteStudioCatalog.Motion.Receive)
            {
                Vector3 incoming = origin + new Vector3(.28f, 1.30f, .6f * (1 - load) + .34f);
                receive.Invoke(solver, new object[] { Radius, facing, -facing, incoming, incoming, load, .8f });
                ball.transform.position = incoming;
            }
            else
            {
                const float release = .9f;
                bool pass = move.motion == AthleteStudioCatalog.Motion.Pass;
                bool released = time >= release && (pass || move.motion == AthleteStudioCatalog.Motion.Shoot);
                var action = Enum.Parse(motion, pass ? "CompactPass" : "Shot");
                var aim = pass ? new Vector3(.50f, .1f, .87f).normalized : facing + Vector3.up * .19f;
                var pumpType = apply.GetParameters()[13].ParameterType;
                var pump = move.motion == AthleteStudioCatalog.Motion.Fake
                    ? Activator.CreateInstance(pumpType, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public,
                        null, new object[] { load, Mathf.Sin(time * 9f) * .5f + .5f }, null)
                    : Activator.CreateInstance(pumpType);
                float follow = released ? Mathf.Clamp01((time - release) / .23f) : 0f;
                if (released && !launched)
                {
                    Apply(1f, 0f, 0f);
                    launch = (Vector3)grip.Invoke(solver, new object[] { Radius });
                    launched = true;
                }
                Apply(move.motion == AthleteStudioCatalog.Motion.Hold ? .2f : load, follow, released ? 1f - follow : 0f);
                float air = time - release;
                ball.transform.position = released ? launch + aim * air * 4f + Physics.gravity * (.5f * air * air) :
                    (Vector3)grip.Invoke(solver, new object[] { Radius });

                void Apply(float readiness, float phase, float recovery) => apply.Invoke(solver,
                    new object[] { Radius, surface, facing, aim, readiness, 0f, Vector3.zero, action, phase, recovery,
                        0f, Vector3.zero, 0f, pump, true, true });
            }
            correctives.Invoke(animator.GetComponent<AthletePoseCorrectives>(), null);
        }
    }

    static Dictionary<string, int[]> ReadRegions()
    {
        string path = Scratch + "right-hand-regions.csv";
        if (File.Exists(path))
            return File.ReadLines(path).Skip(1).Select(line => line.Split(',')).GroupBy(fields => fields[0])
                .ToDictionary(group => group.Key, group => group.Select(fields => int.Parse(fields[1])).ToArray());

        // Fresh workspaces may lack the optional pad calibration table. Use
        // dominant skin influences and label the samples by their bones.
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        var body = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(r => r.name == "AthleteBody");
        var bones = body.bones;
        var weights = body.sharedMesh.GetAllBoneWeights();
        var counts = body.sharedMesh.GetBonesPerVertex();
        var groups = new Dictionary<string, List<int>>();
        int offset = 0;
        for (int i = 0; i < counts.Length; i++)
        {
            if (counts[i] == 0) continue;
            string name = bones[weights[offset].boneIndex].name;
            offset += counts[i];
            if (!name.EndsWith("_r", StringComparison.Ordinal) ||
                !(name.StartsWith("hand", StringComparison.Ordinal) || name.StartsWith("thumb", StringComparison.Ordinal) ||
                name.StartsWith("index", StringComparison.Ordinal) || name.StartsWith("middle", StringComparison.Ordinal) ||
                name.StartsWith("ring", StringComparison.Ordinal) || name.StartsWith("pinky", StringComparison.Ordinal))) continue;
            if (!groups.TryGetValue(name, out var group)) groups[name] = group = new List<int>();
            group.Add(i);
        }
        return groups.ToDictionary(group => group.Key, group => group.Value.ToArray());
    }

    static void Record(List<string> rows, string pose, float time, float diameter, Vector3 center,
        SkinnedMeshRenderer skin, Mesh baked, List<Vector3> points, Dictionary<string, int[]> regions)
    {
        skin.BakeMesh(baked);
        baked.GetVertices(points);
        foreach (var region in regions)
        {
            float minimum = float.PositiveInfinity;
            int contacts = 0;
            foreach (int index in region.Value)
            {
                float signed = Vector3.Distance(skin.transform.TransformPoint(points[index]), center) - diameter * .5f;
                minimum = Mathf.Min(minimum, signed);
                if (Mathf.Abs(signed) < .003f) contacts++;
            }
            rows.Add(FormattableString.Invariant($"{pose},{time:F4},{diameter:F5},{region.Key},{minimum * 1000f:F2},{contacts},{region.Value.Length}"));
        }
    }
}

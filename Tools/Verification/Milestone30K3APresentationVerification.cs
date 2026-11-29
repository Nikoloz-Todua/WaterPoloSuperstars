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
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class Milestone30K3APresentationVerification
{
    const string Output = "docs/Evidence/Milestone30K3A/";
    static T One<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static void Check(bool pass, string message)
    {
        if (!pass) throw new InvalidOperationException(message);
    }

    static async Task Until(Func<bool> condition, string message, float timeout = 40f)
    {
        double end = Time.realtimeSinceStartupAsDouble + timeout;
        while (!condition())
        {
            Check(Time.realtimeSinceStartupAsDouble < end && Application.isPlaying, message);
            await Awaitable.NextFrameAsync();
        }
    }

    static async Task Shot(string name)
    {
        Directory.CreateDirectory(Output);
        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Output + name + ".png"));
        int frame = Time.frameCount;
        await Until(() => Time.frameCount > frame + 2, "Game view did not advance");
    }

    const string Overlay = "MatchSafeArea/PreMatchPresentation/";
    const string Menu = "MenuOverlay/MenuSafeArea/";

    static async Task Click(Mouse mouse, string path)
    {
        var rect = (RectTransform)One<Canvas>().transform.Find(path.TrimEnd('/'));
        Check(rect != null && rect.gameObject.activeInHierarchy, "Visible button " + path);
        Vector2 point = RectTransformUtility.WorldToScreenPoint(null,rect.TransformPoint(rect.rect.center));
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = point }, hits);
        Check(hits.Any() && hits[0].gameObject.transform.IsChildOf(rect), "Reachable pointer target " + path);
        for (int i=0; i<3; i++)
        {
            InputSystem.QueueStateEvent(mouse, new MouseState { position = point, buttons = (ushort)(i == 1 ? 1 : 0) });
            int frame = Time.frameCount;
            await Until(() => Time.frameCount > frame + 2, "Input frame " + path, 2f);
        }
    }

    public static Task<object> StadiumSkip() => Controls(PreMatchStage.ArenaIntro, false);
    public static Task<object> WalkoutSkip() => Controls(PreMatchStage.TeamWalkout, false);
    public static Task<object> LineupSkip() => Controls(PreMatchStage.FormalLineup, false);
    public static Task<object> RestartIntro() => Controls(PreMatchStage.ArenaIntro, true);

    sealed class MemoryProfile : IProfileRepository
    {
        string json;
        public LocalProfile Load() => json == null ? null : LocalProfileCodec.FromJson(json);
        public void Save(LocalProfile profile) => json = JsonUtility.ToJson(profile);
    }

    public static async Task<object> OfficialExit()
    {
        await Until(() => One<HubView>() != null && HubApplication.Instance?.Progression != null, "Boot opens MainLobby", 10f);
        var app = HubApplication.Instance;
        var original = app.Progression;
        var profile = new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions);
        app.UseVerificationProfile(profile);
        var mouse = InputSystem.AddDevice<Mouse>();
        var settings = InputSystem.settings;
        var oldBackground = settings.backgroundBehavior;
        var oldInput = settings.editorInputBehaviorInPlayMode;
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        try
        {
            var initial = profile.Snapshot;
            app.LaunchDivision("division_1");
            Check(profile.Snapshot.activeMatch != null, app.Error ?? "Official session creation");
            await Until(() => One<PreMatchPresentation>()?.Active == true, "Official production arena",10f);
            var intro = One<PreMatchPresentation>();
            var athlete = intro.FeaturedEntrancePlayer;
            Check(profile.Snapshot.activeMatch.lineup.Contains(athlete.CollectionDefinitionId), "Featured identity follows official lineup");
            await Until(() => intro.CurrentShot == "Across the competition pool" && intro.StageElapsed > 3.08f,
                "Official matchup graphic",10f);
            var plate = GameObject.Find("Team Matchup");
            var fixture = plate.transform.Find("Competition").GetComponent<TMPro.TMP_Text>();
            var session = profile.Snapshot.activeMatch;
            string label = fixture.text, featuredId = athlete.CollectionDefinitionId;
            Check(fixture.text.Contains(profile.Divisions.divisions[0].title) &&
                fixture.text.Contains(session.round.ToString()), "Only official fixture metadata displayed");
            Check(plate.GetComponent<CanvasRenderer>() != null && plate.GetComponent<Graphic>().raycastTarget == false,
                "Matchup graphic renders without intercepting input");
            await Shot("20-Official-Matchup");
            await Until(() => intro.Stage == PreMatchStage.TeamWalkout, "Official walkout",10f);
            await Click(mouse,Overlay + "IntroPause");
            await Click(mouse,Menu + "PausePanel/Exit");
            await Click(mouse,Menu + "ConfirmationPanel/Confirm");
            await Until(() => One<HubView>() != null && !app.Busy, "Confirmed exit returns to the lobby",10f);
            var final = profile.Snapshot;
            Check(One<PreMatchPresentation>() == null && One<PoolsideCoaches>() == null &&
                GameObject.Find("Prematch visual cast") == null && GameObject.Find("Ceremony deck contact shadows") == null,
                "Exit destroys the complete production presentation");
            Check(final.activeMatch == null && final.played == initial.played && final.coins == initial.coins &&
                final.gems == initial.gems, "Abandoned preview with no result or rewards");
            return new { officialMetadata = label, seededAthlete = featuredId, rewardDelta = 0 };
        }
        finally
        {
            app.UseVerificationProfile(original);
            InputSystem.RemoveDevice(mouse);
            settings.backgroundBehavior = oldBackground;
            settings.editorInputBehaviorInPlayMode = oldInput;
        }
    }

    public static async Task<object> MatchupFormats()
    {
        var intro = One<PreMatchPresentation>();
        await Until(() => intro.CurrentShot == "Across the competition pool", "Matchup shot", 9f);
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var assembly = typeof(Editor).Assembly;
        var type = assembly.GetType("UnityEditor.GameView");
        var window = EditorWindow.GetWindow(type);
        var selected = type.GetProperty("selectedSizeIndex", flags);
        var sizes = assembly.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizes).GetProperty("instance", flags).GetValue(null);
        var group = sizes.GetMethod("GetGroup", flags).Invoke(singleton, new[] { type.GetProperty("currentSizeGroupType", flags).GetValue(window) });
        var groupType = group.GetType();
        int initial = (int)selected.GetValue(window);
        int added = -1;
        var record = new List<string>();
        try
        {
            foreach (var size in new[] { (1280, 960), (1560, 720) })
            {
                var resolution = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"), new object[] {
                    Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"), size.Item1, size.Item2, "30K.3A temporary" });
                groupType.GetMethod("AddCustomSize").Invoke(group, new[] { resolution });
                added = (int)groupType.GetMethod("GetTotalCount").Invoke(group,null) - 1;
                selected.SetValue(window,added);
                window.Repaint();
                var plate = (RectTransform)GameObject.Find("Team Matchup").transform;
                await Until(() => Screen.width == size.Item1 && Screen.height == size.Item2 &&
                    plate.GetComponent<CanvasGroup>().alpha > .93f, "Rendered matchup size", 3f);
                var corners = new Vector3[4];
                foreach (var rect in new[] { plate, (RectTransform)One<Canvas>().transform.Find(Overlay + "SkipIntro") })
                {
                    rect.GetWorldCorners(corners);
                    Check(corners.Select(p => RectTransformUtility.WorldToScreenPoint(null,p))
                        .All(p => Screen.safeArea.Contains(p)), "Safe-area bounds " + rect.name);
                }
                string dims = $"{Screen.width}x{Screen.height}";
                await Shot("Matchup-" + dims);
                record.Add(dims);
                selected.SetValue(window,initial);
                groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[] { added });
                added = -1;
            }
            return new { formats = record };
        }
        finally
        {
            selected.SetValue(window,initial);
            if (added >= 0)
                groupType.GetMethod("RemoveCustomSize").Invoke(group,new object[] { added });
        }
    }

    static async Task<object> Controls(PreMatchStage target, bool restart)
    {
        var intro = One<PreMatchPresentation>();
        var match = One<PrototypeMatch>();
        var staff = One<PoolsideCoaches>();
        var settings = InputSystem.settings;
        var oldBackground = settings.backgroundBehavior;
        var oldInput = settings.editorInputBehaviorInPlayMode;
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var mouse = InputSystem.AddDevice<Mouse>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        try
        {
            await Until(() => intro.Active && intro.StageElapsed > .26f, "Ready ceremony controls");
            while (intro.Stage < target)
            {
                var previous = intro.Stage;
                if (previous == PreMatchStage.ArenaIntro && target != PreMatchStage.FormalLineup)
                {
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter));
                    await Until(() => intro.Stage == previous + 1, "Enter advances one stage", 2f);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                }
                else
                {
                    await Click(mouse,Overlay);
                    Check(intro.Stage == previous + 1, "Empty-space tap advances one stage");
                }
                await Until(() => intro.StageElapsed > .29f, "Advance guard");
            }
            if (target == PreMatchStage.ArenaIntro)
            {
                await Click(mouse,Overlay + "IntroPause");
                Check(match.IsPaused, "Pointer Pause");
                float elapsed = intro.StageElapsed;
                var camera = match.GameplayView.CaptureCameraPose();
                var actor = staff.Actor(PrototypeTeam.Blue);
                Vector3 pose = actor.position;
                await Task.Delay(260);
                Check(intro.StageElapsed == elapsed && match.GameplayView.transform.position == camera.position &&
                    actor.position == pose, "Paused camera and coach");
                if (restart)
                {
                    await Click(mouse,Menu + "PausePanel/Restart");
                    await Click(mouse,Menu + "ConfirmationPanel/Cancel");
                    Check(match.IsPaused && intro.Stage == target, "Restart cancellation preserves ceremony");
                    await Click(mouse,Menu + "PausePanel/Restart");
                    await Click(mouse,Menu + "ConfirmationPanel/Confirm");
                }
                else
                {
                    await Click(mouse,Menu + "PausePanel/Resume");
                    Check(!match.IsPaused && intro.Stage == target, "Pointer Resume");
                }
            }
            if (!restart)
            {
                if (target == PreMatchStage.TeamWalkout)
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Backspace));
                else
                    await Click(mouse,Overlay + "SkipIntro");
            }
            await Until(() => !intro.Active && match.IsPeriodSprint, "Controls enter the existing sprint", 3f);
            Check(intro.CastCount == 0 && staff.transform.childCount == 2 &&
                staff.Actor(PrototypeTeam.Blue).gameObject.activeSelf && staff.Actor(PrototypeTeam.White).gameObject.activeSelf &&
                !match.GameplayView.CinematicOverride, "Director cleanup and both poolside staff");
            await Until(() => match.SprintOff.Starts == 1, "One opening sprint starts after the setup", 8f);
            return new { target = target.ToString(), restart, sprintStarts = match.SprintOff.Starts };
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(mouse);
            settings.backgroundBehavior = oldBackground;
            settings.editorInputBehaviorInPlayMode = oldInput;
        }
    }

    public static async Task<object> Ceremony()
    {
        var intro = One<PreMatchPresentation>();
        var match = One<PrototypeMatch>();
        var selection = One<PlayerSelection>();
        var coaches = One<PoolsideCoaches>();
        Check(!HubMatchBridge.Active, "Use the direct production Test Lab");
        await Until(() => intro.Active, "Presentation startup");
        Check(intro.CastCount == 14 && intro.Captain(selection.HumanTeam).IsFieldPlayer &&
            !intro.Goalkeeper(selection.HumanTeam).IsFieldPlayer, "Current captain and goalkeeper roles");
        var featured = intro.FeaturedEntrancePlayer;
        var cast = typeof(PreMatchPresentation).GetField("cast", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(intro);
        var featuredRole = cast.GetType().GetMethod("Featured");
        var alternate = featuredRole.Invoke(cast, new object[] { selection.HumanTeam, 1 });
        var alternateIdentity = (SwimmerIdentity)alternate.GetType().GetField("Identity").GetValue(alternate);
        Check(featured != alternateIdentity && alternateIdentity.EligibleForPlay, "Seed changes the eligible featured identity");
        float clock = match.Clock.Remaining;
        float near = match.GameplayView.GetComponent<Camera>().nearClipPlane;
        match.GameplayView.SetView(MatchCameraView.SidelineBroadcast);
        var seen = new List<string>();
        var captures = new (PreMatchStage stage, float seconds, string name)[]
        {
            (PreMatchStage.ArenaIntro, .58f, "01-Stadium"),
            (PreMatchStage.ArenaIntro, 3.2f, "02-Pool-Level"),
            (PreMatchStage.ArenaIntro, 5.7f, "03-Tunnel"),
            (PreMatchStage.TeamWalkout, .64f, "04-Entrance-A"),
            (PreMatchStage.TeamWalkout, 1.56f, "05-Entrance-B"),
            (PreMatchStage.TeamWalkout, 2.36f, "06-Entrance-C"),
            (PreMatchStage.TeamWalkout, 3.95f, "07-Three-Quarter-A"),
            (PreMatchStage.TeamWalkout, 4.6f, "08-Three-Quarter-B"),
            (PreMatchStage.TeamWalkout, 5.2f, "09-Three-Quarter-C"),
            (PreMatchStage.TeamWalkout, 7.35f, "10-Opponent"),
            (PreMatchStage.TeamWalkout, 9.35f, "11-Both-Teams"),
            (PreMatchStage.FormalLineup, 1.22f, "12-Captain-And-Lineup"),
            (PreMatchStage.FormalLineup, 2.8f, "13-Lineup-And-Officials"),
            (PreMatchStage.CaptainExchange, 1.25f, "14-Captain-Exchange"),
            (PreMatchStage.PresentationHold, 1.24f, "15-Coach-Cue"),
            (PreMatchStage.TeamRoster, 1.4f, "16-Starting-Sevens"),
            (PreMatchStage.MatchStartTransition, .82f, "17-Transition")
        };
        foreach (var sample in captures)
        {
            await Until(() => intro.Stage == sample.stage && intro.StageElapsed >= sample.seconds,
                "Missed natural presentation sample " + sample.name);
            Check(match.Clock.Remaining == clock && match.IsPreMatchPresentation && selection.InputLocked,
                "Clock and selection held through " + sample.name);
            if (intro.CurrentShot != null && !seen.Contains(intro.CurrentShot)) seen.Add(intro.CurrentShot);
            await Shot(sample.name);
        }
        await Until(() => !intro.Active && match.IsPeriodSprint, "Natural opening sprint");
        Check(match.GameplayView.View == MatchCameraView.SidelineBroadcast && !match.GameplayView.CinematicOverride &&
            match.GameplayView.GetComponent<Camera>().nearClipPlane != near, "Gameplay view and lens restored");
        Check(coaches.Actor(PrototypeTeam.Blue).gameObject.activeInHierarchy &&
            coaches.Actor(PrototypeTeam.White).gameObject.activeInHierarchy && intro.CastCount == 0, "Cast cleanup and persistent coaches");
        await Shot("18-Q1-Sprint");
        await Until(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Physical sprint handoff", 20f);
        Check(match.SprintOff.Starts == 1 && match.SprintOff.Acquisitions == 1, "One sprint and physical pickup");
        await Shot("19-Live-Gameplay");
        return new { featured = featured.PlayerId, alternate = alternateIdentity.PlayerId, shots = seen,
            sprintStarts = match.SprintOff.Starts, match.SprintOff.Acquisitions, roster = One<PrototypeRoster>().Members.Count };
    }

    public static async Task<object> Coaches()
    {
        var intro = One<PreMatchPresentation>();
        var match = One<PrototypeMatch>();
        var staff = One<PoolsideCoaches>();
        Check(!HubMatchBridge.Active && staff != null, "Start the isolated production Test Lab");
        await Until(() => staff.Actor(PrototypeTeam.Blue) != null, "Coach startup");
        intro.SkipAll();
        var blue = staff.Actor(PrototypeTeam.Blue);
        var white = staff.Actor(PrototypeTeam.White);
        var animators = staff.GetComponentsInChildren<Animator>();
        Check(animators.Length == 2 && animators.All(a => a.isHuman && a.avatar.isValid), "Two valid Humanoid coaches");
        Check(staff.GetComponentsInChildren<Collider>().Length == 0 && One<PrototypeRoster>().Members.Count == 14, "Render-only staff");
        var mesh = blue.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
        string[] poolside = { blue.position.ToString(), white.position.ToString() };
        staff.enabled = false;
        var cameraOverride = typeof(GameplayCamera).GetProperty(nameof(GameplayCamera.CinematicOverride));
        cameraOverride.SetValue(match.GameplayView, true);
        var camera = match.GameplayView.GetComponent<Camera>();
        camera.fieldOfView = 34f;
        float near = camera.nearClipPlane;
        camera.nearClipPlane = .06f;
        void Frame(Transform actor, Vector3 relative, float height = .96f)
        {
            var position = actor.TransformPoint(relative);
            camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(actor.position + Vector3.up * height - position));
        }
        var canvases = Object.FindObjectsByType<Canvas>().Where(c => c.enabled).ToArray();
        foreach (var canvas in canvases) canvas.enabled = false;
        var lightRig = (GameObject)typeof(PreMatchPresentation).GetField("ceremonyLights",
            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(intro);
        try
        {
            Frame(blue, new Vector3(.32f, 1.36f, 4.0f));
            await Shot("Coach-Front-Poolside");
            Frame(blue, new Vector3(4.0f, 1.33f, 0f));
            await Shot("Coach-Side");
            Frame(blue, new Vector3(.23f, 1.29f, -4f));
            await Shot("Coach-Rear");
            Frame(white, new Vector3(-.65f, 1.38f, 4f));
            await Shot("Coach-Alternate-Poolside");

            // Sample the same deck pose pipeline on the dry introduction deck for inspection.
            lightRig.SetActive(true);
            var states = (Array)typeof(PoolsideCoaches).GetField("coaches", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(staff);
            object state = states.GetValue((int)PrototypeTeam.Blue);
            object pose = state.GetType().GetField("Pose").GetValue(state);
            var sample = pose.GetType().GetMethod("Sample");
            Vector3 point = new Vector3(-3.6f, .72f, -29.25f);
            white.SetPositionAndRotation(point + Vector3.right * 1.35f, Quaternion.identity);
            sample.Invoke(pose, new object[] { point, Vector3.zero, Vector3.forward, point + Vector3.forward, 0f, .02f, 0f });
            Frame(blue, new Vector3(1.1f, 1.28f, 4.5f));
            await Shot("Coach-Uniform-Comparison");
            Vector3 direction = Vector3.left;
            Vector3 last = point;
            for (int i = 1; i <= 48; i++)
            {
                Vector3 current = point + direction * (i / 36f);
                sample.Invoke(pose, new object[] { current, current - last, direction, current + direction, i / 48f, 1f / 48f, 0f });
                last = current;
                Frame(blue, new Vector3(3.25f, 1.23f, 2.2f));
                if (i % 8 == 0) await Shot($"Coach-Walk-{i / 8}");
                else await Awaitable.NextFrameAsync();
            }
            for (int i = 0; i < 14; i++)
            {
                sample.Invoke(pose, new object[] { last, Vector3.zero, direction, last + direction, 1f + i * .03f, .03f, Mathf.Clamp01(i/8f) });
                await Awaitable.NextFrameAsync();
            }
            Frame(blue, new Vector3(1.85f, 1.35f, 2.65f), 1.27f);
            await Shot("Coach-Instruction");
            return new { avatars = animators.Select(a => a.avatar.name).ToArray(), triangles = Enumerable.Range(0, mesh.subMeshCount).Sum(i => mesh.GetIndexCount(i)) / 3,
                poolside, actors = staff.transform.childCount, roster = One<PrototypeRoster>().Members.Count, frame = Time.frameCount };
        }
        finally
        {
            lightRig.SetActive(false);
            foreach (var canvas in canvases) canvas.enabled = true;
            camera.nearClipPlane = near;
            cameraOverride.SetValue(match.GameplayView, false);
            staff.enabled = true;
            staff.PlacePoolside();
        }
    }
}

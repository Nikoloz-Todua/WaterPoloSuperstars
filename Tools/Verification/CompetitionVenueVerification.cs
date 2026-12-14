using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CompetitionVenueVerification
{
    const string Evidence = "docs/Evidence/Milestone33A7B1/";
    const string Scratch = "Temp/Wps33A7B1/Frames/";
    enum Scenario { Baseline, Score, Save, NearMiss, Walkout, Halftime, Branding, Aspect }
    sealed class MemoryProfile : IProfileRepository
    {
        string saved;
        public LocalProfile Load() => saved == null ? null : LocalProfileCodec.FromJson(saved);
        public void Save(LocalProfile profile) => saved = JsonUtility.ToJson(profile);
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static void Check(bool condition, string label)
    {
        if (!condition) throw new InvalidOperationException(label);
    }
    static async Task Wait(Func<bool> condition, string label, float timeout = 28)
    {
        float until = Time.realtimeSinceStartup + timeout;
        while (!condition() && Time.realtimeSinceStartup < until)
            await Awaitable.NextFrameAsync();
        Check(condition(), label);
    }
    static async Task Frames(int count)
    {
        int frame = Time.frameCount;
        await Wait(() => Time.frameCount >= frame + count, "Game frames advancing");
    }
    static async Task Shot(string name)
    {
        await Frames(3);
        string path = Scratch + name + ".png";
        ScreenCapture.CaptureScreenshot(path);
        await Wait(() => File.Exists(path) && new FileInfo(path).Length > 0, name);
        await Frames(2);
    }
    static string Hash(string path)
    {
        if (!File.Exists(path)) return "absent";
        using var sha = System.Security.Cryptography.SHA256.Create();
        return Convert.ToBase64String(sha.ComputeHash(File.ReadAllBytes(path)));
    }

    public static Task<string> Baseline() => Run("Before", Scenario.Baseline);
    public static Task<string> Candidate() => Run("After", Scenario.Score);
    public static Task<string> Save() => Run("Save", Scenario.Save);
    public static Task<string> NearMiss() => Run("NearMiss", Scenario.NearMiss);
    public static Task<string> Walkout() => Run("Walkout", Scenario.Walkout);
    public static Task<string> Halftime() => Run("Halftime", Scenario.Halftime);
    public static Task<string> Branding() => Run("Branding", Scenario.Branding);
    public static Task<string> Aspect() => Run("Aspect", Scenario.Aspect);
    static async Task<string> Run(string label, Scenario scenario)
    {
        Directory.CreateDirectory(Evidence);
        Directory.CreateDirectory(Scratch);
        var capture = scenario == Scenario.Baseline || scenario == Scenario.Score;
        if (capture) File.WriteAllText(Evidence + label + "-Performance.txt", "");
        var viewType = typeof(Editor).Assembly.GetType("UnityEditor.GameView");
        EditorWindow.GetWindow(viewType).Focus();
        await Wait(() => Find<HubView>()?.Page == "Lobby", "Boot reached Main Lobby");
        var app = HubApplication.Instance;
        var original = app.Progression;
        var profileHash = Hash(HubApplication.SavePath);
        var backupHash = Hash(HubApplication.SavePath + ".bak");
        var log = new List<string>();
        try
        {
            app.UseVerificationProfile(new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions));
            var hub = Find<HubView>();
            hub.home.play.onClick.Invoke();
            await Wait(() => hub.Page == "Play", "Play route");
            Object.FindObjectsByType<Button>().Single(b => b.name == "Mode_quick").onClick.Invoke();
            await Wait(() => Find<PreMatchPresentation>()?.Active == true || !string.IsNullOrEmpty(app.Error),
                "Quick Match prematch", 42);
            Check(string.IsNullOrEmpty(app.Error), app.Error);
            var intro = Find<PreMatchPresentation>();
            var match = Find<PrototypeMatch>();
            Check(match.gameObject.scene.name == "OlympicMatchArena", "Production arena");
            if (capture)
            {
                await WaitTime(.85f);
                await Shot(label + "-Prematch");
                VerifyClock(match);
                await SamplePerformance(label, "Prematch");
            }
            if (scenario == Scenario.Walkout) await FollowWalkout(intro, match, log);
            else intro.SkipAll();
            await Wait(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Live opening possession", 38);
            var gameplay = match.GameplayView;
            var camera = gameplay.GetComponent<Camera>();
            var developer = Find<ArenaDeveloperCamera>();
            var ball = Find<BallController>();
            Check(Find<PrototypeRoster>().Members.Count == 14, "Fourteen production athletes");
            if (capture) await Shot(label + "-LiveIdle");
            if (capture) await SamplePerformance(label, "Live");
            var source = developer.viewpoints[2];
            var originalPosition = source.position;
            var originalRotation = source.rotation;
            var originalFov = camera.fieldOfView;
            if (capture) developer.SetView(2);
            try
            {
                if (capture)
                {
                    await Probe("Wide", new Vector3(21, 27, -22), new Vector3(-3, 1.5f, 0), 64);
                    await SamplePerformance(label, "Wide");
                    await Probe("Tunnel", new Vector3(.65f, 2.36f, -27.0f), new Vector3(.2f, 2.1f, -38), 67);
                    await Probe("Desk", new Vector3(-12.85f, 2.95f, -3.4f), new Vector3(-16.6f, 1.60f, .20f), 48);
                    await Probe("Media", new Vector3(-14.1f, 3.2f, 6.2f), new Vector3(-19.0f, 2f, 8.7f), 49);
                    await Probe("Bench", new Vector3(14.8f, 2.5f, -15.1f), new Vector3(19.5f, 1.75f, -18.4f), 51);
                    await Probe("DeskReverse", new Vector3(-18.55f, 2.20f, .98f), new Vector3(-16.35f, 1.66f, 1.85f), 51);
                    await Probe("Timing", new Vector3(8.7f, .51f, -16f), new Vector3(13.37f, .99f, -16.2f), 38);
                    await Probe("Stands", new Vector3(17, 5.2f, 9), new Vector3(32, 6, 2), 57);
                    var north = Object.FindObjectsByType<GoalMouth>().OrderBy(g => g.transform.position.z).Last();
                    await Probe("GoalDetail", north.transform.position + new Vector3(3.4f, 1.75f, 3.4f),
                        north.transform.position + Vector3.up * .55f, 51);
                }
            }
            finally
            {
                source.SetPositionAndRotation(originalPosition, originalRotation);
                camera.fieldOfView = originalFov;
                if (capture) developer.SetView(-1);
            }
            log.Add($"Advancing production match, camera {gameplay.View}, ball {ball.PhysicsPosition:F2}, {Screen.width}x{Screen.height}.");
            if (capture)
            {
                await QualityBudget(label, log);
                var before = Mathf.CeilToInt(match.ShotClock.Remaining);
                match.SetPaused(true);
                await WaitTime(.36f);
                VerifyClock(match);
                Check(Mathf.CeilToInt(match.ShotClock.Remaining)==before, "Paused possession clock stood still");
                match.SetPaused(false);
                await ScoreAndReplay(match, label, log);
            }
            if (scenario == Scenario.NearMiss || scenario == Scenario.Save) await ReactionFixture(match, scenario, log);
            if (scenario == Scenario.Halftime) await FollowPeriods(match, log);
            if (scenario == Scenario.Branding) await FilmBranding(developer, camera, log);
            if (scenario == Scenario.Aspect) await VerifyAspect(gameplay, log);
            if (scenario == Scenario.Walkout)
            {
                await Awaitable.EndOfFrameAsync();
                VerifyClock(match);
                var menu = Find<MatchMenuController>();
                menu.OpenPause();
                menu.AskExit();
                menu.Confirm();
                await Wait(() => Find<HubView>()?.Page == "Lobby", "Match exits to the production lobby");
                log.Add("Existing pause / confirmation callbacks returned to the lobby.");
            }
            Check(profileHash == Hash(HubApplication.SavePath) && backupHash == Hash(HubApplication.SavePath + ".bak"), "Real profile preserved");
            log.Add("Real profile and backup hashes matched.");
            return string.Join("\n", log);

            async Task Probe(string name, Vector3 position, Vector3 target, float fov)
            {
                source.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
                camera.fieldOfView = fov;
                await Shot(label + "-" + name);
            }
        }
        finally
        {
            app.UseVerificationProfile(original);
            File.WriteAllLines(Evidence + label + "-Checks.txt", log);
        }
    }

    static async Task FollowPeriods(PrototypeMatch match, List<string> log)
    {
        var venue=Find<CompetitionVenueOperations>();
        var first=venue.benches[0].CurrentTeam;
        match.Clock.Tick(Math.Max(0,match.Clock.Remaining - .20));
        match.AdvanceLiveTime(.25f);
        await Wait(() => match.Phase==MatchPhase.QuarterBreak, "First period ended");
        await Awaitable.EndOfFrameAsync();
        VerifyClock(match);
        match.ContinueMatch();
        await Wait(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Second opening possession", 34);
        await Awaitable.EndOfFrameAsync();
        VerifyClock(match);
        match.Clock.Tick(Math.Max(0,match.Clock.Remaining - .20));
        match.AdvanceLiveTime(.25f);
        await Wait(() => match.Phase==MatchPhase.HalfTime, "Halftime reached");
        await Awaitable.EndOfFrameAsync();
        VerifyClock(match);
        match.ContinueMatch();
        await Wait(() => match.EndSwitchCount==1 && match.IsPlaying && !match.AwaitingOpeningPossession, "Third opening possession", 34);
        await Awaitable.EndOfFrameAsync();
        VerifyClock(match);
        Check(venue.benches[0].CurrentTeam!=first, "Team identity follows the authoritative end switch");
        match.Clock.Tick(Math.Max(0,match.Clock.Remaining - .20));
        match.AdvanceLiveTime(.25f);
        await Wait(() => match.Phase==MatchPhase.QuarterBreak, "Third period ended");
        match.ContinueMatch();
        await Wait(() => match.IsPlaying && !match.AwaitingOpeningPossession, "Fourth opening possession", 34);
        match.Clock.Tick(Math.Max(0,match.Clock.Remaining - .20));
        match.AdvanceLiveTime(.25f);
        await Wait(() => match.Phase==MatchPhase.FullTime, "Full time reached");
        await WaitTime(.48f);
        await Awaitable.EndOfFrameAsync();
        VerifyClock(match);
        Check(venue.DisplayedPeriod==0 && match.EndSwitchCount==1, "Displayed full-time zero and one end swap");
        log.Add("Accelerated four-period expiration, live opening possessions, single halftime end switch and full-time display zero. Physical readouts and bench assignment verified.");
    }

    static async Task FilmBranding(ArenaDeveloperCamera developer, Camera camera, List<string> log)
    {
        string footage=Scratch+"Branding-"+DateTime.UtcNow.ToString("HHmmssfff")+"/";
        Directory.CreateDirectory(footage);
        var source=developer.viewpoints[2];
        var p=source.position;
        var q=source.rotation;
        float fov=camera.fieldOfView;
        var eye=new Vector3(6f,3.2f,4f);
        var target=new Vector3(14.5f,2.25f,7.9f);
        try
        {
            source.SetPositionAndRotation(eye,Quaternion.LookRotation(target-eye));
            camera.fieldOfView=52;
            developer.SetView(2);
            await Frames(3);
            for(int frame=0;frame<32;frame++)
            {
                ScreenCapture.CaptureScreenshot(footage+$"frame-{frame:D3}.png");
                await WaitTime(.125f);
            }
            log.Add($"Thirty-two advancing fixed-camera samples in {footage}.");
        }
        finally
        {
            source.SetPositionAndRotation(p,q);
            camera.fieldOfView=fov;
            developer.SetView(-1);
        }
    }

    static async Task VerifyAspect(GameplayCamera gameplay,List<string> log)
    {
        const BindingFlags flags=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        var assembly=typeof(Editor).Assembly;
        var viewType=assembly.GetType("UnityEditor.GameView");
        var window=EditorWindow.GetWindow(viewType);
        var selected=viewType.GetProperty("selectedSizeIndex",flags);
        int original=(int)selected.GetValue(window);
        var sizes=typeof(ScriptableSingleton<>).MakeGenericType(assembly.GetType("UnityEditor.GameViewSizes"))
            .GetProperty("instance",flags).GetValue(null);
        var group=sizes.GetType().GetMethod("GetGroup",flags)
            .Invoke(sizes,new[]{viewType.GetProperty("currentSizeGroupType",flags).GetValue(window)});
        var prefs=Find<GamePreferences>();
        foreach(var width in new[]{1920,2400})
        {
            var size=Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),new object[]{
                Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"),"FixedResolution"),width,1080,"33A.7B.1 review fixture"});
            group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
            int added=(int)group.GetType().GetMethod("GetTotalCount").Invoke(group,null)-1;
            try
            {
                selected.SetValue(window,added);
                await Wait(()=>Screen.width==width&&Screen.height==1080,"Requested Game-view ratio");
                for(int i=0;i<2;i++)
                {
                    prefs.SetCameraView(i);
                    gameplay.SnapToTarget();
                    await Frames(4);
                    var lens=gameplay.GetComponent<Camera>();
                    var point=lens.WorldToViewportPoint(Find<PlayerSelection>().ActivePlayer.Motor.Position+Vector3.up*.32f);
                    Check(point.z>0 && point.x>.04f && point.x<.96f && point.y>.13f && point.y<.90f,
                        "Selected player stays in the view at the tested aspect");
                    var pause=GameObject.Find("PauseButton")?.GetComponent<RectTransform>();
                    Check(pause!=null && pause.GetComponent<CanvasRenderer>()!=null,"Visible pause control");
                    var corners=new Vector3[4];
                    pause.GetWorldCorners(corners);
                    Check(corners.All(c=>Screen.safeArea.Contains(RectTransformUtility.WorldToScreenPoint(null,c))),
                        "Pause stays inside the Editor safe area");
                    if(width==2400 && i==1)
                    {
                        await Awaitable.EndOfFrameAsync();
                        VerifyClock(Find<PrototypeMatch>());
                        await Shot("After-WidePhone");
                    }
                }
                log.Add($"{width}x1080 production views checked for selected-player and pause-control visibility.");
            }
            finally
            {
                prefs.Reload();
                selected.SetValue(window,original);
                group.GetType().GetMethod("RemoveCustomSize").Invoke(group,new object[]{added});
            }
        }
    }

    static async Task FollowWalkout(PreMatchPresentation intro, PrototypeMatch match, List<string> log)
    {
        var stages = new HashSet<PreMatchStage>();
        string footage = Scratch + "Walkout-" + DateTime.UtcNow.ToString("HHmmssfff") + "/";
        Directory.CreateDirectory(footage);
        float expiration = Time.realtimeSinceStartup + 120;
        int frame = 0;
        bool still = false;
        float next = 0;
        while (intro.Active && Time.realtimeSinceStartup < expiration)
        {
            await Awaitable.EndOfFrameAsync();
            VerifyClock(match);
            stages.Add(intro.Stage);
            if (intro.Stage == PreMatchStage.TeamWalkout && intro.StageElapsed >= .7f && Time.realtimeSinceStartup >= next)
            {
                ScreenCapture.CaptureScreenshot(footage + $"frame-{frame++:D3}.png");
                next = Time.realtimeSinceStartup + .125f;
                if (!still && intro.StageElapsed >= 2.20f)
                {
                    ScreenCapture.CaptureScreenshot(Scratch + "After-Walkout.png");
                    still = true;
                }
            }
        }
        Check(!intro.Active && stages.Contains(PreMatchStage.TeamWalkout) && stages.Contains(PreMatchStage.PoolEntry) &&
            stages.Contains(PreMatchStage.Warmup) && stages.Contains(PreMatchStage.HumanFormation) &&
            stages.Contains(PreMatchStage.OpponentFormation), "Unskipped walkout, entry, warmup and formations");
        log.Add($"Unskipped production stages: {string.Join(", ", stages)}. {frame} Game-view frames in {footage}.");
    }

    static void VerifyClock(PrototypeMatch match)
    {
        var venue = Find<CompetitionVenueOperations>();
        if (venue == null) return;
        int possession = Mathf.CeilToInt(match.ShotClock.Remaining), period = Mathf.CeilToInt(match.Clock.DisplayRemaining);
        int fixedShot = Shader.PropertyToID("_FixedShotThirty");
        var poolside = venue.GetComponentsInChildren<MeshRenderer>().Where(r => r.enabled && r.sharedMaterial != null &&
            r.sharedMaterial.HasProperty(fixedShot) && r.sharedMaterial.GetFloat(fixedShot) > .5f).ToArray();
        Check(poolside.Length == 4 && venue.clockFaces.Length == 2 && venue.stations.Count(s => s.seated) == 4 &&
            venue.stations.Count(s => s.tilt != null) == 2, "Clock and staffed stations");
        Check(poolside.Select(r => new Vector2(Mathf.Sign(r.bounds.center.x), Mathf.Sign(r.bounds.center.z))).Distinct().Count() == 4 &&
            poolside.All(r => Mathf.Abs(Mathf.Abs(r.bounds.center.x) - 13.36f) < .07f &&
                Mathf.Abs(Mathf.Abs(r.bounds.center.z) - 16.24f) < .09f && Mathf.Abs(r.bounds.center.y - .98f) < .06f &&
                r.bounds.size.z < .80f), "Compact floor clocks mirror one another on both long sides of the basin");
        Check(venue.DisplayedPossession == possession && venue.DisplayedPeriod == period,
            $"Timing mirrors match values: {venue.DisplayedPossession}/{possession}, {venue.DisplayedPeriod}/{period}");
        int timing = Shader.PropertyToID("_Timing");
        var block = new MaterialPropertyBlock();
        foreach (var face in poolside)
        {
            face.GetPropertyBlock(block);
            Check(block.isEmpty, face.name + " stays fixed at 30");
        }
        foreach (var face in venue.clockFaces)
        {
            face.GetPropertyBlock(block);
            Vector4 value = block.GetVector(timing);
            Check(value.x == possession && value.y == period, face.name + " timing data matches");
        }
    }

    static async Task SamplePerformance(string label, string view)
    {
        var frame = new float[90];
        using var allocation = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame", 1);
        int triangles = 0, draws = 0;
        long bytes = 0;
        for (int i = 0; i < frame.Length; i++)
        {
            await Awaitable.NextFrameAsync();
            frame[i] = Time.unscaledDeltaTime * 1000f;
            triangles += UnityStats.triangles;

            draws += UnityStats.drawCalls;
            bytes += allocation.Valid ? allocation.LastValue : 0;
        }
        Array.Sort(frame);
        File.AppendAllText(Evidence + label + "-Performance.txt",
            $"{view}: median {frame[45]:F2} ms; p95 {frame[85]:F2} ms; draws {draws/90}; triangles {triangles/90}; entire-frame managed bytes {bytes/90}.\n");
    }

    static async Task QualityBudget(string label, List<string> log)
    {
        var preferences = Find<GamePreferences>();
        var crowd = Find<ChampionshipCrowd>();
        int CountTriangles() => crowd.GetComponentsInChildren<MeshFilter>().Sum(f => (int)f.sharedMesh.GetIndexCount(0) / 3);
        try
        {
            preferences.SetGraphics(2);
            await Frames(3);
            int high = CountTriangles();
            for (int j = 0; j < 3; j++)
            {
                preferences.SetGraphics(0);
                for (int k = 0; k < 5; k++)
                {
                    ScreenCapture.CaptureScreenshot(Scratch+$"Quality-{label}-{j}-{k}.png");
                    await Awaitable.NextFrameAsync();
                }
                await WaitTime(.3f);
                preferences.SetGraphics(2);
                await WaitTime(.3f);
            }
            preferences.SetGraphics(0);
            await WaitTime(.85f);
            int low = CountTriangles();
            log.Add($"Spectator geometry before culling: {high} High, {low} Low.");
        }
        finally { preferences.Reload(); }
    }

    static async Task ScoreAndReplay(PrototypeMatch match, string label, List<string> log)
    {
        var ball = Find<BallController>();
        var selection = Find<PlayerSelection>();
        var shooter = Find<PrototypeRoster>().FieldPlayers.First(p => p.Team == PrototypeTeam.Blue);
        var goal = shooter.GetComponent<PrototypeSwimmerAI>().TacticalTeam.AttackingGoal;
        foreach (var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled = false;
        foreach (var keeper in Object.FindObjectsByType<PrototypeGoalkeeper>()) keeper.enabled = false;
        ParkAthletes(shooter);
        var forward = goal.transform.forward;
        var mark = goal.transform.position - forward * 4.6f + goal.transform.right * .48f;
        shooter.Motor.ResetPose(mark, Quaternion.LookRotation(forward));
        selection.Select(shooter);
        ball.ResetForRestart(mark + forward * .36f);
        Check(shooter.Interaction.TryCollect(), "Authoritative approach pickup");
        match.GameplayView.SnapToTarget();
        await Shot(label + "-AttackingHalf");
        var crowd = Find<ChampionshipCrowd>();
        Check(crowd != null && crowd.SectorCount == 23, "Production crowd sectors");
        await Wait(() => crowd.LastCue == ChampionshipCrowd.Cue.Attack, "Attacking possession engages supporters", 4);
        var director = match.GoalPresentation;
        await WaitTime(2.3f);
        RenderStand(label + "-CrowdIdleDetail");
        int score = match.BlueScore + match.WhiteScore;
        Check(shooter.Interaction.TryShoot(20, ShotType.Powerful), "Authoritative physical shot");
        await Wait(() => director.Active && match.BlueScore + match.WhiteScore == score + 1, "Swept goal starts replay");
        Check(crowd.LastCue == ChampionshipCrowd.Cue.Goal, "Authoritative goal crowd cue");
        await Frames(2);
        VerifyClock(match);
        float goalAt = match.PresentationTime;
        int goalId = director.CurrentGoal.Id;
        float clock = match.Clock.Remaining;
        await Wait(() => match.PresentationTime >= goalAt + .72f, "Staggered goal response reaches its peak");
        RenderStand(label + "-CrowdGoalDetail");
        int frame = 0;
        var phases = new HashSet<GoalPresentationPhase>();
        string footage = Scratch + label + "-Replay-" + DateTime.UtcNow.ToString("HHmmssfff") + "/";
        Directory.CreateDirectory(footage);
        float playbackStart = -1f;
        bool playbackAdvanced = false;
        bool goalLineCaptured = false;
        bool capturedMonitor = false;
        Vector3 dotStart = Vector3.zero;
        var operations = Find<CompetitionVenueOperations>();
        while (director.Active && match.PresentationTime < goalAt + 19f)
        {
            var phase = director.Phase;
            if (phases.Add(phase))
            {
                VerifyClock(match);
                if (phase == GoalPresentationPhase.Celebration) await Shot(label + "-GoalCelebration");
                if (phase == GoalPresentationPhase.Broadcast)
                {
                    await Frames(2);
                    playbackStart = director.PlaybackTime;
                    await WaitTime(.22f);
                    await Shot(label + "-ReplayBroadcast");
                    if (operations != null)
                    {
                        Check(operations.replayStatus.text == "REPLAY / 01", "Desk switched to the recorded feed");
                        dotStart = operations.replayMarker.localPosition;
                    }
                }
            }
            if (phase == GoalPresentationPhase.Broadcast && director.PlaybackTime > playbackStart + .12f)
                playbackAdvanced = true;
            if (operations != null && !capturedMonitor && phase == GoalPresentationPhase.Broadcast &&
                Vector3.Distance(operations.replayMarker.localPosition, dotStart) > .0001f)
            {
                RenderInspection(label + "-ReplayDesk", new Vector3(-18.33f,2.06f,1.30f),
                    new Vector3(-16.27f,1.73f,2.02f),44);
                capturedMonitor = true;
            }
            if (phase == GoalPresentationPhase.BehindGoal && !goalLineCaptured &&
                director.PlaybackTime >= director.GoalTime - .12f)
            {
                await Shot(label + "-ReplayGoalLine");
                goalLineCaptured = true;
            }
            ScreenCapture.CaptureScreenshot(footage + $"frame-{frame++:D3}.png");
            await WaitTime(.125f);
            if (phase == GoalPresentationPhase.BehindGoal && goalLineCaptured && director.PlaybackTime >= director.ClipEndTime - .10f)
                break;
        }
        Check(phases.Contains(GoalPresentationPhase.Celebration) && phases.Contains(GoalPresentationPhase.Broadcast) &&
            phases.Contains(GoalPresentationPhase.BehindGoal), "All three production replay phases");
        Check(playbackAdvanced && goalLineCaptured && director.CurrentGoal.Id == goalId &&
            match.Clock.Remaining == clock, $"Replay and clock check: playback {playbackAdvanced}, goal line {goalLineCaptured}, clock {clock:F3}/{match.Clock.Remaining:F3}");
        Check(crowd.LastCue == ChampionshipCrowd.Cue.Replay, "Replay cut renewed spectator response");
        log.Add($"Crowd attack, goal and replay cues fired. {frame} advancing Game-view video samples in {footage}.");
        director.SkipAll();
        await Wait(() => !director.Active && match.IsCentreRestart, "Centre restart after replay");
        await Awaitable.EndOfFrameAsync();
        VerifyClock(match);
        log.Add($"Physical goal {goalId}; celebration, broadcast and goal-line replay; clock stable and centre restart restored.");
        if(operations!=null)
        {
            Check(capturedMonitor,"Desk marker moved with the advancing replay");
            log.Add("Officials' desk faces matched authoritative possession and period seconds through the sampled match states. Four poolside props stayed fixed at 30. Desk schematic followed the recorded ball.");
        }
    }

    static async Task ReactionFixture(PrototypeMatch match, Scenario scenario, List<string> log)
    {
        var ball = Find<BallController>();
        var crowd = Find<ChampionshipCrowd>();
        var roster = Find<PrototypeRoster>();
        var shooter = roster.FieldPlayers.First(p => p.Team == PrototypeTeam.Blue);
        var goal = shooter.GetComponent<PrototypeSwimmerAI>().TacticalTeam.AttackingGoal;
        var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().Single(k => k.DefendedGoal == goal);
        foreach (var ai in Object.FindObjectsByType<PrototypeSwimmerAI>()) ai.enabled = false;
        foreach (var guard in Object.FindObjectsByType<PrototypeGoalkeeper>()) guard.enabled = false;
        ParkAthletes(shooter);
        var forward = goal.transform.forward;
        var mark = goal.transform.position - forward * 4.6f + goal.transform.right * .48f;
        shooter.Motor.ResetPose(mark, Quaternion.LookRotation(forward));
        Find<PlayerSelection>().Select(shooter);
        ball.ResetForRestart(mark + forward * .36f);
        await Wait(() => ball.Owner == shooter.Interaction || shooter.Interaction.TryCollect(), "Legal staged pickup", 2);
        if (scenario == Scenario.NearMiss)
            shooter.Motor.ResetPose(goal.transform.TransformPoint(new Vector3(-1.94f, 0, -4.6f)), Quaternion.LookRotation(forward));
        await Frames(5);
        var expected = scenario == Scenario.NearMiss ? ChampionshipCrowd.Cue.NearMiss : ChampionshipCrowd.Cue.Save;
        int score = match.BlueScore + match.WhiteScore;
        Check(shooter.Interaction.TryShoot(20, ShotType.Powerful), "Authoritative attempted shot");
        if (scenario == Scenario.Save)
        {
            // Fixture supplies a contact within the mouth approach. The ball still resolves and publishes the save.
            await Wait(() => goal.transform.InverseTransformPoint(ball.PhysicsPosition).z > -1.7f, "Shot reaches save corridor", 2);
            var contact = ball.PhysicsPosition;
            Check(ball.TryDeflectContact(keeper.Identity.Interaction, contact, -goal.transform.forward * 5f + Vector3.up),
                "Authoritative keeper deflection");
        }
        await Wait(() => crowd.LastCue == expected, "Expected contextual crowd response: " + expected, 4);
        await Awaitable.EndOfFrameAsync();
        VerifyClock(match);
        Check(match.BlueScore + match.WhiteScore == score && !match.GoalPresentationActive, "Save/miss produces no goal");
        log.Add($"Physical shot with {expected} crowd response and unchanged score.");
    }

    static void ParkAthletes(SwimmerIdentity shooter)
    {
        int blue = 0, white = 0;
        foreach (var player in Find<PrototypeRoster>().Members)
            if (player != shooter)
            {
                bool isBlue = player.Team == PrototypeTeam.Blue;
                player.Motor.ResetPose(new Vector3(isBlue ? -7.4f : 7.4f, 0f, -9f + 3f * (isBlue ? blue++ : white++)),
                    Quaternion.identity);
            }
    }

    static Task WaitTime(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        return Wait(() => Time.realtimeSinceStartup >= end, "Advancing Unity rendering");
    }

    static void RenderStand(string name) => RenderInspection(name,new Vector3(17f,4.65f,-9f),
        new Vector3(28f,4.4f,-13.4f),53);

    static void RenderInspection(string name, Vector3 origin, Vector3 focus, float fov)
    {
        var obj = new GameObject("Temporary crowd evidence lens");
        var camera = obj.AddComponent<Camera>();
        var target = RenderTexture.GetTemporary(1376, 792, 24);
        var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        var originalActive = RenderTexture.active;
        try
        {
            camera.CopyFrom(Find<PrototypeMatch>().GameplayView.GetComponent<Camera>());
            camera.enabled = false;
            camera.targetTexture = target;
            camera.transform.SetPositionAndRotation(origin,Quaternion.LookRotation(focus-origin));
            camera.fieldOfView = fov;
            camera.aspect = (float)target.width / target.height;
            camera.Render();
            RenderTexture.active = target;
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(Scratch + name + ".png", image.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = originalActive;
            camera.targetTexture = null;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(obj);
            Object.Destroy(image);
        }
    }

}






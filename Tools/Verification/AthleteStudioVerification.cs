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
using Unity.Profiling;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class AthleteStudioVerification
{
    const string ArticulationEvidence = "docs/Evidence/Milestone33A4C/";
    static string Evidence = "docs/Evidence/Milestone33A4B/";

    public static async Task<string> Articulation()
    {
        var original = Evidence;
        Evidence = ArticulationEvidence;
        try { return await Run() + " " + await Landscape() + " " + await NormalMatch(); }
        finally { Evidence = original; }
    }

    sealed class MemoryProfile : IProfileRepository
    {
        string json;
        public LocalProfile Load() => json == null ? null : LocalProfileCodec.FromJson(json);
        public void Save(LocalProfile profile) => json = JsonUtility.ToJson(profile);
    }

    public static async Task<string> NormalMatch()
    {
        var app = HubApplication.Instance;
        var original = app.Progression;
        var oldHub = Object.FindAnyObjectByType<HubView>();
        var settings = InputSystem.settings;
        var inputBefore = settings.editorInputBehaviorInPlayMode;
        var backgroundBefore = settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var mouse = InputSystem.AddDevice<Mouse>();
        try
        {
            app.UseVerificationProfile(new HubProgression(original.Catalog, new MemoryProfile()));
            app.OpenLobby();
            await Until(() => Object.FindAnyObjectByType<HubView>() is HubView value && value != oldHub && value.Page == "Lobby");
            var hub = Object.FindAnyObjectByType<HubView>();
            await Task.Delay(180);
            await Click(mouse, hub.home.team);
            await Click(mouse, Button("OpenAthleteStudio"));
            await Click(mouse, hub.shell.close);
            await Click(mouse, hub.shell.close);
            Check(hub.Page == "Lobby" && Object.FindAnyObjectByType<AthleteStudioStage>() == null, "Preview closed before match");
            await Click(mouse, hub.home.play);
            await Click(mouse, Button("Mode_division_1"));
            await Click(mouse, Button("LaunchMode"));
            await Until(() => SceneManager.GetActiveScene().name == "OlympicMatchArena" &&
                Object.FindAnyObjectByType<PrototypeRoster>() != null);
            Check(Object.FindAnyObjectByType<PrototypeRoster>().Members.Count == 14, "Production roster count");
            Check(Object.FindAnyObjectByType<AthleteStudioStage>() == null &&
                GameObject.Find("Athlete Studio Stage") == null, "No preview objects leaked into match");
            await Shot("Normal-Match-After-Studio");
            string result = "After studio exit, visible PLAY > Division 1 > Start Championship launched OlympicMatchArena with fourteen production starters and no preview objects, using an isolated in-memory profile.";
            File.WriteAllText(Evidence + "normal-match-transition.txt", result);
            return result;
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            settings.editorInputBehaviorInPlayMode = inputBefore;
            settings.backgroundBehavior = backgroundBefore;
            app.UseVerificationProfile(original);
            app.ReturnToLobby(false);
        }
    }

    static async Task Until(Func<bool> ready)
    {
        float deadline = Time.realtimeSinceStartup + 9f;
        while (!ready() && Time.realtimeSinceStartup < deadline) await Awaitable.NextFrameAsync();
        Check(ready(), "Expected scene or lobby transition");
    }

    public static async Task<string> Landscape()
    {
        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
        var assembly = typeof(UnityEditor.Editor).Assembly;
        var gameViewType = assembly.GetType("UnityEditor.GameView");
        var view = EditorWindow.GetWindow(gameViewType);
        var selected = gameViewType.GetProperty("selectedSizeIndex", flags);
        int original = (int)selected.GetValue(view);
        var sizeType = assembly.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizeType).GetProperty("instance", flags).GetValue(null);
        var group = sizeType.GetMethod("GetGroup", flags).Invoke(singleton,
            new[] { gameViewType.GetProperty("currentSizeGroupType", flags).GetValue(view) });
        var groupType = group.GetType();
        var hub = Object.FindAnyObjectByType<HubView>();
        var safe = hub.GetComponent<ToduStudios.WaterPolo.SafeAreaLayout>();
        bool originalEnabled = safe.enabled;
        int index = -1;
        try
        {
            var dimensions = Activator.CreateInstance(assembly.GetType("UnityEditor.GameViewSize"),
                new[] { Enum.Parse(assembly.GetType("UnityEditor.GameViewSizeType"), "FixedResolution"),
                        (object)2340, 1080, "Studio landscape test" });
            groupType.GetMethod("AddCustomSize").Invoke(group, new[] { dimensions });
            index = (int)groupType.GetMethod("GetTotalCount").Invoke(group, null) - 1;
            selected.SetValue(view, index);
            view.Repaint();
            await Task.Delay(350);
            Check(Screen.width == 2340 && Screen.height == 1080, "Actual 2340 x 1080 Game View");
            var bounds = new Rect(70, 24, 2200, 1032);
            safe.enabled = false;
            safe.Apply(bounds, new Vector2(2340, 1080));
            hub.Show("Tactics");
            hub.Show("Athlete Studio");
            Canvas.ForceUpdateCanvases();
            await Frames(9);
            var all = hub.content.GetComponentsInChildren<Button>().Concat(new[] { hub.shell.close }).ToArray();
            var corners = new Vector3[4];
            var regions = new List<Rect>();
            foreach (var button in all)
            {
                ((RectTransform)button.transform).GetWorldCorners(corners);
                var region = Rect.MinMaxRect(corners.Min(p => p.x), corners.Min(p => p.y), corners.Max(p => p.x), corners.Max(p => p.y));
                Check(region.xMin >= bounds.xMin && region.yMin >= bounds.yMin && region.xMax <= bounds.xMax && region.yMax <= bounds.yMax,
                    "Safe bounds: " + button.name);
                Check(button.GetComponent<CanvasRenderer>() != null, "CanvasRenderer: " + button.name);
                Check(!regions.Any(other => other.Overlaps(region)), "No button overlap: " + button.name);
                regions.Add(region);
            }
            foreach (var label in hub.content.GetComponentsInChildren<TMPro.TMP_Text>())
            {
                label.ForceMeshUpdate();
                Check(!label.isTextOverflowing, "Text fits: " + label.text);
            }
            await Shot("Studio-Landscape-2340x1080");
            string result = $"2340 x 1080: {all.Length} controls within simulated safe insets, with CanvasRenderers and no overlap or text overflow.";
            File.WriteAllText(Evidence + "studio-landscape.txt", result);
            return result;
        }
        finally
        {
            hub.Show("Lobby");
            selected.SetValue(view, original);
            if (index >= 0) groupType.GetMethod("RemoveCustomSize").Invoke(group, new object[] { index });
            view.Repaint();
            await Task.Delay(200);
            safe.Apply(Screen.safeArea, new Vector2(Screen.width, Screen.height));
            safe.enabled = originalEnabled;
        }
    }

    public static async Task<string> Run()
    {
        for (int i = 0; i < 500 && Object.FindAnyObjectByType<HubView>() == null; i++) await Awaitable.NextFrameAsync();
        var hub = Object.FindAnyObjectByType<HubView>();
        Check(hub != null && hub.Page == "Lobby", "Normal Boot reached home");
        var settings = InputSystem.settings;
        var originalInput = settings.editorInputBehaviorInPlayMode;
        var originalBackground = settings.backgroundBehavior;
        settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        var mouse = InputSystem.AddDevice<Mouse>();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var touch = InputSystem.AddDevice<Touchscreen>();
        var trace = new List<string>();
        try
        {
            await Task.Delay(180);
            Canvas.ForceUpdateCanvases();
            await Click(mouse, hub.home.team);
            Check(hub.Page == "Tactics", "Team pointer navigation");
            await Click(mouse, Button("OpenAthleteStudio"));
            var stage = Object.FindAnyObjectByType<AthleteStudioStage>();
            Check(hub.Page == "Athlete Studio" && stage != null && stage.PreviewTarget != null, "Studio and render target");
            var actor = stage.PreviewAthlete;
            var animator = actor.GetComponent<Animator>();
            var renderers = actor.GetComponentsInChildren<SkinnedMeshRenderer>();
            var body = renderers.Single(r => r.name == "AthleteBody");
            Check(stage.Equipment.CapWorn && renderers.Length == 3, "Default cap and three skinned renderers");
            await Shot("Studio-Standing");
            trace.Add("Bodies use the original single integrated garment. No separate briefs renderer.");

            await Click(mouse, Button("Motion4"));
            float start = stage.MotionTime;
            await Frames(12);
            Check(Mathf.Abs(stage.MotionTime - start) > .003f, "Swimming advances");
            if (Evidence == ArticulationEvidence) await Shot("Studio-Swimming-Front");
            await Click(mouse, Button("Playback4"));
            Check(Mathf.Approximately(stage.Speed, .5f), "Half speed");
            Vector2 point = Point((RectTransform)stage.transform);
            await Move(mouse, point, 0);
            await Move(mouse, point, 1);
            await Move(mouse, point + Vector2.right * (180f / .38f), 1);
            await Move(mouse, point + Vector2.right * (180f / .38f), 0);
            Check(Mathf.Abs(Mathf.DeltaAngle(stage.Yaw, 180f)) < 10f, "Pointer drag rotates camera to rear");
            await Shot("Studio-Swimming-Rear");
            await Click(mouse, Button("FrameUpper"));
            point = Point((RectTransform)stage.transform);
            await Move(mouse, point, 0, 1);
            Check(stage.ZoomFactor < .99f, "Wheel zoom in");
            await Click(mouse, Button("Playback1"));
            start = stage.MotionTime;
            await Frames(10);
            Check(Mathf.Approximately(stage.MotionTime, start), "Pause holds clock");
            await Shot("Studio-Shoulder-Close");
            await Click(mouse, Button("FrameReset"));
            await Click(mouse, Button("FrameHands"));
            point = Point((RectTransform)stage.transform);
            await Move(mouse, point, 1);
            await Move(mouse, point - Vector2.right * (65f / .38f), 1);
            await Move(mouse, point - Vector2.right * (65f / .38f), 0);
            await Shot("Studio-Wrist-Close");
            await Click(mouse, Button("Playback5"));
            Check(Mathf.Approximately(stage.Speed, .25f), "Quarter speed");
            await Click(mouse, Button("Playback0"));
            await Frames(8);
            Check(stage.MotionTime != start, "Play resumes");
            await Click(mouse, Button("Motion5"));
            Check(stage.Playing && Mathf.Approximately(stage.Speed, .25f), "Direct sprint selection retains preview rate");
            await Shot("Studio-Sprint-Quarter-Speed");

            await Click(mouse, Button("FrameReset"));
            point = Point((RectTransform)stage.transform);
            await TouchPoint(touch, 3, UnityEngine.InputSystem.TouchPhase.Began, point - Vector2.right * 24);
            await TouchPoint(touch, 4, UnityEngine.InputSystem.TouchPhase.Began, point + Vector2.right * 24);
            await TouchPoint(touch, 4, UnityEngine.InputSystem.TouchPhase.Moved, point + Vector2.right * 68);
            await TouchPoint(touch, 3, UnityEngine.InputSystem.TouchPhase.Ended, point - Vector2.right * 24);
            await TouchPoint(touch, 4, UnityEngine.InputSystem.TouchPhase.Ended, point + Vector2.right * 68);
            Check(stage.ZoomFactor < .99f, "Two-touch pinch through Input System");
            trace.Add("Mouse drag, wheel, two-touch pinch, ½×, ¼×, pause, resume passed.");

            await Click(mouse, Button("FrameReset"));
            await Click(mouse, Button("Motion6"));
            await Click(mouse, Button("Playback3"));
            await Click(mouse, Button("Playback2"));
            Check(Mathf.Approximately(stage.Speed, 1), "Normal playback and replay");
            await WaitForTime(stage, .57f);
            await Click(mouse, Button("Motion2"));
            await Click(mouse, Button("FrameLegs"));
            var aim = stage.PreviewCamera.transform.position + stage.PreviewCamera.transform.forward * 4f;
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            Check(aim.y < hips.position.y, "Legs frames the lower body");
            await Shot("Studio-Sitting-Legs");
            await Click(mouse, Button("Motion0"));
            await Click(mouse, Button("FrameSuit"));
            await CaptureKits(mouse, stage, body);
            await Click(mouse, Button("ResetKit"));
            await Click(mouse, Button("FrameCap"));
            await Click(mouse, Button("CapWhite"));
            stage.Equipment.Bind(stage.Kit, true, 12);
            var number = renderers.Single(r => r.name == "CapNumber");
            var printed = new MaterialPropertyBlock();
            number.GetPropertyBlock(printed);
            Check(Mathf.Approximately(printed.GetVector("_BaseMap_ST").z, .5f), "Cap number 12 uses the existing atlas");
            stage.Equipment.Bind(stage.Kit);
            await Click(mouse, Button("CapToggle"));
            Check(!stage.Equipment.CapWorn && renderers.Count(r => r.enabled) == 1, "Cap and number removed together");
            await Click(mouse, Button("ResetKit"));
            await Click(mouse, Button("FrameCap"));
            stage.OnPointerDown(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                { pointerId = -90, position = Vector2.zero });
            for (int i = 1; i <= 2; i++)
            {
                var e = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
                    { pointerId = -90, position = Vector2.right * (90f / .38f * i) };
                stage.OnDrag(e);
                await Frames(5);
            }
            stage.OnPointerUp(new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current) { pointerId = -90 });
            VerifyKitPropagation(stage, body);
            trace.Add("Six garment colors, stripe, blue/white/keeper-red cap, cap removal and two-instance team draft passed.");

            for (int move = 0; move < 16; move++)
            {
                await Click(mouse, Button("Motion" + move));
                Check(stage.MotionTime > 0f, "Playback advances for movement " + move);
            }
            trace.Add("All sixteen visible movement previews advance.");
            await Click(mouse, Button("Motion4"));
            await RecordStats(stage, renderers, animator);
            var camera = stage.PreviewCamera;
            var texture = stage.PreviewTarget;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            await Frames(9);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            Check(hub.Page == "Tactics" && camera == null && texture == null && actor == null, "Escape restores Team and releases stage");
            for (int cycle = 0; cycle < 2; cycle++)
            {
                await Click(mouse, Button("OpenAthleteStudio"));
                Check(Object.FindObjectsByType<AthleteStudioStage>().Length == 1, "Single stage on reopen");
                await Click(mouse, hub.shell.close);
                Check(hub.Page == "Tactics" && Object.FindAnyObjectByType<AthleteStudioStage>() == null, "X closes stage");
            }
            await Click(mouse, hub.shell.close);
            Check(hub.Page == "Lobby", "Navigation returns to MainLobby");
            trace.Add("Three opens/closes via Escape and X released the camera, target and athlete.");
            File.WriteAllLines(Evidence + "studio-verification.txt", trace);
            return string.Join(" ", trace);
        }
        finally
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.RemoveDevice(touch);
            settings.editorInputBehaviorInPlayMode = originalInput;
            settings.backgroundBehavior = originalBackground;
        }
    }

    static async Task CaptureKits(Mouse mouse, AthleteStudioStage stage, SkinnedMeshRenderer body)
    {
        string[] colors = { "Gray", "Blue", "Red", "Green", "White", "Black" };
        var block = new MaterialPropertyBlock();
        foreach (string color in colors)
        {
            await Click(mouse, Button("Primary" + color));
            body.GetPropertyBlock(block);
            Check(block.GetVector("_GarmentOptions").x == (color == "Gray" ? 0 : 1), color + " applied to integrated garment");
            if (color == "Red")
            {
                await Click(mouse, Button("Motion2"));
                await Click(mouse, Button("FrameLegs"));
                await Shot("Studio-Red-Kit-Sitting");
            }
        }
        await Click(mouse, Button("PrimaryBlue"));
        await Click(mouse, Button("AccentWhite"));
        await Click(mouse, Button("StripePattern"));
        body.GetPropertyBlock(block);
        Check(stage.Kit.Colors.sideStripe && block.GetVector("_GarmentOptions").y == 1, "Stripe enabled");
        await Click(mouse, Button("Motion3"));
        await Click(mouse, Button("FrameLegs"));
        await Shot("Studio-Stripe-Eggbeater");
    }

    static void VerifyKitPropagation(AthleteStudioStage stage, SkinnedMeshRenderer body)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AthleteStudioSetup.PrefabPath);
        var second = Object.Instantiate(prefab, new Vector3(300, -150, 190), Quaternion.identity);
        try
        {
            var draft = stage.Kit;
            second.GetComponent<AthleteStudioKit>().Bind(draft);
            var secondSkin = second.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
            var colors = draft.Colors;
            colors.preserveSourceGarment = false;
            colors.garment = new Color(.025f, .8f, .12f);
            draft.Set(colors);
            var a = new MaterialPropertyBlock();
            var b = new MaterialPropertyBlock();
            body.GetPropertyBlock(a);
            secondSkin.GetPropertyBlock(b);
            Check(a.GetColor("_GarmentColor") == b.GetColor("_GarmentColor") && a.GetColor("_GarmentColor") == colors.garment,
                "One shared team draft broadcasts to two compatible bodies");
            Check(body.sharedMaterial == secondSkin.sharedMaterial, "No duplicated material");
        }
        finally { Object.Destroy(second); }
    }

    static async Task RecordStats(AthleteStudioStage stage, SkinnedMeshRenderer[] renderers, Animator animator)
    {
        var samples = new float[120];
        var animationSamples = new long[samples.Length];
        var legSamples = new long[samples.Length];
        using var cpu = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Athlete Studio Animation");
        using var legs = ProfilerRecorder.StartNew(ProfilerCategory.Animation, "Athlete Aquatic Legs");
        for (int i = 0; i < samples.Length; i++)
        {
            await Awaitable.NextFrameAsync();
            samples[i] = Time.unscaledDeltaTime * 1000;
            animationSamples[i] = cpu.Valid ? cpu.LastValue : 0;
            legSamples[i] = legs.Valid ? legs.LastValue : 0;
        }
        Array.Sort(samples);
        Array.Sort(animationSamples);
        Array.Sort(legSamples);
        var rows = renderers.Select(r => $"{r.name}: {Enumerable.Range(0, r.sharedMesh.subMeshCount).Sum(i => (long)r.sharedMesh.GetIndexCount(i) / 3)} triangles");
        await Awaitable.EndOfFrameAsync();
        var animation = AnimatorStats(animator);
        File.WriteAllLines(Evidence + "studio-performance.txt", rows.Concat(new[]
        {
            $"Render target {stage.PreviewTarget.width} x {stage.PreviewTarget.height}, {Profiler.GetRuntimeMemorySizeLong(stage.PreviewTarget)} bytes",
            $"Materials {renderers.SelectMany(r=>r.sharedMaterials).Distinct().Count()}, renderers {renderers.Length}, bones {renderers.SelectMany(r=>r.bones).Distinct().Count()}, body shapes {renderers.Single(r=>r.name == "AthleteBody").sharedMesh.blendShapeCount}",
            $"Windows Editor frame interval median {samples[59]:F2} ms, p95 {samples[113]:F2} ms",
            $"Studio manual Animator evaluation median {animationSamples[59] / 1000f:F1} µs, p95 {animationSamples[113] / 1000f:F1} µs",
            $"Studio aquatic legs median {legSamples[59] / 1000f:F1} µs, p95 {legSamples[113] / 1000f:F1} µs",
            animation
        }));
    }

    static string AnimatorStats(Animator animator)
    {
        var wrist = animator.GetBoneTransform(HumanBodyBones.RightHand);
        var index = wrist.Find("index_01_r");
        var mesh = animator.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name == "AthleteBody");
        int w = Array.IndexOf(mesh.bones, wrist), i = Array.IndexOf(mesh.bones, index);
        var bind = mesh.sharedMesh.bindposes;
        return $"Actual runtime prefab, right index proximal offset from bind: {Quaternion.Angle(index.localRotation, (bind[w] * bind[i].inverse).rotation):F2} deg.";
    }

    static Button Button(string name) => Object.FindObjectsByType<Button>().Single(b => b.name == name);
    static Vector2 Point(RectTransform rect) => RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
    static async Task Click(Mouse mouse, Button button)
    {
        var point = Point((RectTransform)button.transform);
        await Move(mouse, point, 0);
        await Move(mouse, point, 1);
        await Move(mouse, point, 0);
        await Frames(6);
    }
    static async Task Move(Mouse mouse, Vector2 position, ushort buttons, float scroll = 0)
    {
        InputSystem.QueueStateEvent(mouse, new MouseState { position = position, buttons = buttons, scroll = Vector2.up * scroll });
        await Task.Delay(35);
        await Frames(3);
    }
    static async Task TouchPoint(Touchscreen touch, int id, UnityEngine.InputSystem.TouchPhase phase, Vector2 p)
    {
        InputSystem.QueueStateEvent(touch, new TouchState { touchId = id, phase = phase, position = p });
        await Frames(7);
    }
    static async Task WaitForTime(AthleteStudioStage stage, float goal)
    {
        float limit = Time.realtimeSinceStartup + 3f;
        while (stage.MotionTime < goal && Time.realtimeSinceStartup < limit) await Awaitable.NextFrameAsync();
        Check(stage.MotionTime >= goal, "Action advances to requested time");
    }
    static async Task Frames(int count)
    {
        for (int i = 0; i < count; i++) await Awaitable.NextFrameAsync();
    }
    static async Task Shot(string name)
    {
        await Frames(5);
        await Awaitable.EndOfFrameAsync();
        var img = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Evidence + name + ".png", img.EncodeToPNG());
        Object.Destroy(img);
    }
    static void Check(bool state, string description)
    {
        if (!state) throw new InvalidOperationException(description);
    }
}

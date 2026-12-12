using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.UI;
using Unity.Profiling;
using Object = UnityEngine.Object;

public static class CompetitionWaterVerification
{
    const string Output = "docs/Evidence/Milestone33A6A/";
    const string Scratch = "Temp/Wps33A6A/";
    static readonly string[] Floats = { "_Water_Depth", "_Specular_Spread", "_Specular_Size", "_Reflection_Strength",
        "_Reflection_Distortion", "_Reflection_Fresnel", "_Normal_Scale", "_Normal_Pan", "_Normal_Strength",
        "_Normal_DistanceStrength", "_Caustics_Strength", "_Caustics_Pan", "_Caustics_Scale", "_Refraction_Strength",
        "_Refraction_Distance_Strength", "_Refraction_Distance_Fade" };
    static readonly string[] Colors = { "_Color_Deep", "_Color_Shallow", "_Specular_Color" };

    [Serializable]
    sealed class Finish { public float[] scalars; public Color[] colors; }

    [Serializable]
    sealed class ReferenceFinishes
    {
        public Finish[] OlympicMatchArena = Array.Empty<Finish>();
        public Finish[] PracticePool = Array.Empty<Finish>();
    }

    sealed class MemoryProfile : IProfileRepository
    {
        string saved;
        public LocalProfile Load() => saved == null ? null : LocalProfileCodec.FromJson(saved);
        public void Save(LocalProfile profile) => saved = JsonUtility.ToJson(profile);
    }

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();
    static Button Button(string name) => Object.FindObjectsByType<Button>().Single(b => b.name == name);
    public static Task<string> Before() => Run(false);
    public static Task<string> After() => Run(true);
    static async Task Until(Func<bool> ready, string label)
    {
        float end = Time.realtimeSinceStartup + 26;
        while (!ready() && Time.realtimeSinceStartup < end) await Awaitable.NextFrameAsync();
        if (!ready()) throw new InvalidOperationException(label);
    }

    static async Task<string> Run(bool compare)
    {
        if (!Application.isPlaying) throw new InvalidOperationException("Start Boot first.");
        Directory.CreateDirectory(Scratch);
        Directory.CreateDirectory(Output);
        if (Find<HubView>()?.Page == "Athlete Studio") Find<HubView>().Show("Lobby");
        await Until(() => Find<HubView>()?.Page == "Lobby", "Boot reached lobby");
        var reference = compare ? JsonUtility.FromJson<ReferenceFinishes>(
            File.ReadAllText(Output + "Baseline-material-values.json")) : null;
        var hub = Find<HubView>();
        var app = HubApplication.Instance;
        var original = app.Progression;
        var log = new List<string>();
        var frameLog = new List<string> { "scene,quality,finish,frame_ms,gpu_ms,draw_calls,triangles" };
        try
        {
            app.UseVerificationProfile(new HubProgression(original.Catalog, new MemoryProfile(), divisions: original.Divisions));
            hub.home.play.onClick.Invoke();
            await Until(() => hub.Page == "Play", "Play menu");
            Button("Mode_quick").onClick.Invoke();
            await Until(() => Find<PreMatchPresentation>()?.Active == true, "Normal Quick Match");
            Find<PreMatchPresentation>().SkipAll();
            await Until(() => Find<PrototypeMatch>() is PrototypeMatch m && m.IsPlaying && !m.AwaitingOpeningPossession, "Opening race");
            await CaptureArena(false);
            app.ReturnToLobby(true);
            await Until(() => Find<HubView>()?.Page == "Lobby", "Return from Quick Match");
            hub = Find<HubView>();
            hub.home.team.onClick.Invoke();
            Button("OpenAthleteStudio").onClick.Invoke();
            await Until(() => Find<AthleteStudioStage>() != null, "Athlete Studio");
            if (Find<PoolWaterVisuals>() != null) throw new InvalidOperationException("Unexpected water in dry Studio");
            await Until(() => !app.Busy, "Lobby finished loading");
            Button("OpenPracticePool").onClick.Invoke();
            await Until(() => Find<PracticePoolController>() != null && Find<PoolWaterVisuals>()?.RuntimeMaterial != null, "Practice Pool");
            await CaptureArena(true);
            Button("ExitPractice").onClick.Invoke();
            await Until(() => Find<HubView>()?.Page == "Athlete Studio", "Practice exits to Studio");
            Find<HubView>().Show("Lobby");
            File.WriteAllLines(Output + (compare ? "Matched" : "Baseline") + "-frames.csv", frameLog);
            File.WriteAllLines(Output + (compare ? "Matched" : "Baseline") + "-routes.txt", log);
            return string.Join("\n", log);
        }
        finally
        {
            if (Find<PracticePoolController>() != null) Button("ExitPractice").onClick.Invoke();
            else if (Find<PrototypeMatch>() != null) app.ReturnToLobby(true);
            app.UseVerificationProfile(original);
        }

        async Task CaptureArena(bool practice)
        {
            var water = Find<PoolWaterVisuals>();
            var camera = water.viewCamera;
            var gameplay = camera.GetComponent<GameplayCamera>();
            var match = Find<PrototypeMatch>();
            var selection = Find<PlayerSelection>();
            var roster = Find<PrototypeRoster>();
            var pool = Find<PoolBounds>();

            var athlete = practice ? selection.ActivePlayer : roster.FieldPlayers.First(p => p.Team == selection.HumanTeam);
            var ball = athlete.Interaction.Ball;
            string scene = camera.gameObject.scene.name;
            if (athlete == null || water.RuntimeMaterial == null) throw new InvalidOperationException(scene);
            int quality = water.qualityIndex;
            var referenceTiers = practice ? reference?.PracticePool : reference?.OlympicMatchArena;
            log.Add($"{scene} | {water.RuntimeMaterial.name} | {water.RuntimeMaterial.shader.name} | {roster.Members.Count} roster | planar manager {water.reflectionManager != null} | physical waterline {pool.Waterline:F3}");
            for (int q=0;q<water.profiles.Length;q++)
            {
                water.ApplyQuality(q);
                var material = water.RuntimeMaterial;
                Finish current = Read(material);
                string path = Scratch + scene + "-" + q + ".json";
                if (!compare) File.WriteAllText(path, JsonUtility.ToJson(current));
                if (compare) await Measure("Previous", referenceTiers[q], material, q);
                await Measure(compare ? "Tuned" : "Baseline", current, material, q);
            }
            water.ApplyQuality(quality);
            var active = water.RuntimeMaterial;
            var tuned = Read(active);
            var old = referenceTiers?[quality];
            if (practice)
            {
                Button("PracticeMode").onClick.Invoke();
                await Awaitable.NextFrameAsync();
                await View("Practice", null, null);
            }
            else
            {
                gameplay.SetView(MatchCameraView.SidelineBroadcast);
                for (int i=0;i<25;i++) await Awaitable.NextFrameAsync();
                await View("Broadcast", null, null);
            }

            foreach (var brain in Object.FindObjectsByType<PrototypeSwimmerAI>()) brain.enabled = false;
            var input = athlete.GetComponent<SwimmerInput>();
            input.enabled = false;
            gameplay.enabled = false;
            Vector3 center = pool.transform.position;
            center.y = pool.Waterline;
            if (!practice)
            {
                foreach(var other in roster.FieldPlayers.Where(p=>p!=athlete))
                    other.Motor.ResetPose(center + new Vector3(other.Team==athlete.Team ? -7.5f : 7.5f,0,other.CapNumber*1.4f-8),Quaternion.identity);
            }
            athlete.Motor.ResetPose(center + new Vector3(-1,0,-4), Quaternion.identity);
            ball.ResetForRestart(center + new Vector3(.5f,0,-3.55f));
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            Vector3 at = athlete.Motor.Position;
            at.y = pool.Waterline;
            await View(practice ? "Practice-Waterline" : "Waterline", (at + new Vector3(3.05f,.46f,1.8f), at + new Vector3(.40f,-.13f,.30f)), 41f);
            if (practice) return;

            await View("Medium", (at + new Vector3(5.5f,4.1f,3.5f), at + new Vector3(.25f,-.10f,.4f)), 44f);
            ball.ResetForRestart(center + new Vector3(5,0,5));
            selection.Select(athlete);
            input.enabled = false;
            athlete.Motor.SetMoveInput(Vector2.up);
            var stamina = athlete.GetComponent<SwimmerStamina>();
            stamina.ResetStamina();
            stamina.RequestSprint(true);
            float sprintEnd = Time.time + .66f;
            while (Time.time < sprintEnd)
            {
                athlete.Motor.SetMoveInput(Vector2.up);
                stamina.RequestSprint(true);
                await Awaitable.NextFrameAsync();
            }
            if (!stamina.IsSprinting) throw new InvalidOperationException("Sprint did not advance");
            at = athlete.Motor.Position;
            at.y = pool.Waterline;
            log.Add($"Sprint speed {athlete.Motor.Velocity.magnitude:F2} m/s");
            await View("Swimming", (at + new Vector3(3.1f,2.4f,-3.0f), at + new Vector3(0,-.18f,-.5f)), 44f);
            athlete.Motor.StopMotion();
            stamina.RequestSprint(false);
            var goal = Object.FindObjectsByType<GoalMouth>().First(g=>g.transform.position.z>0);
            var keeper = Object.FindObjectsByType<PrototypeGoalkeeper>().OrderBy(k=>Vector3.Distance(k.transform.position,goal.transform.position)).First();
            Vector3 front = goal.transform.position - goal.transform.forward * 2.5f;
            athlete.Motor.ResetPose(front + Vector3.right * 1.8f, Quaternion.LookRotation(goal.transform.forward));
            ball.ResetForRestart(front + Vector3.right*.45f);
            await Awaitable.NextFrameAsync();
            await Awaitable.NextFrameAsync();
            await View("Goal-Area", (front + new Vector3(5.5f,2.65f,-5.6f), Vector3.Lerp(front, keeper.transform.position,.48f)), 45f);

            async Task View(string label, (Vector3 camera, Vector3 look)? shot, float? fov)
            {
                if (shot is { } pose)
                    camera.transform.SetPositionAndRotation(pose.camera, Quaternion.LookRotation(pose.look-pose.camera));
                if (fov.HasValue) camera.fieldOfView=fov.Value;
                float speed = Time.timeScale;
                bool enabled = gameplay.enabled;
                gameplay.enabled=false;
                Time.timeScale=0;
                try
                {
                    if (compare) await Shot("Before", old);
                    await Shot(compare ? "After" : "Baseline", tuned);
                }
                finally
                {
                    Write(active,tuned);
                    Time.timeScale=speed;
                    gameplay.enabled=enabled;
                }
                async Task Shot(string name, Finish finish)
                {
                    Write(active,finish);
                    await Awaitable.NextFrameAsync();
                    await Awaitable.EndOfFrameAsync();
                    var capture=ScreenCapture.CaptureScreenshotAsTexture();
                    try { File.WriteAllBytes(Scratch+name+"-"+label+".jpg",capture.EncodeToJPG(92)); }
                    finally { Object.Destroy(capture); }
                }
            }

            async Task Measure(string name, Finish finish, Material material, int q)
            {
                Write(material,finish);
                var timings=new FrameTiming[1];
                for(int i=0;i<64;i++)
                {
                    FrameTimingManager.CaptureFrameTimings();
                    await Awaitable.NextFrameAsync();
                    if (i<16) continue;
                    uint count=FrameTimingManager.GetLatestTimings(1,timings);
                    frameLog.Add(FormattableString.Invariant($"{scene},{q},{name},{Time.unscaledDeltaTime*1000:F4},{(count>0 ? timings[0].gpuFrameTime : -1):F4},{UnityEditor.UnityStats.drawCalls},{UnityEditor.UnityStats.triangles}"));
                }
            }
        }
    }

    static Finish Read(Material material) => new Finish {
        scalars = Floats.Select(material.GetFloat).ToArray(), colors = Colors.Select(material.GetColor).ToArray()
    };
    static void Write(Material material, Finish finish)
    {
        for(int i=0;i<Floats.Length;i++) material.SetFloat(Floats[i],finish.scalars[i]);
        for(int i=0;i<Colors.Length;i++) material.SetColor(Colors[i],finish.colors[i]);
    }
}

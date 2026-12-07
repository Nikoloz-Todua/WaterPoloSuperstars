using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ToduStudios.WaterPolo;
using ToduStudios.WaterPolo.WaterVisuals;
using Unity.Profiling;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

public static class AquaticInteractionVerification
{
    const string Evidence = "docs/Evidence/Milestone33A6/";
    const string Frames = "Logs/M33A6-water-video/";
    public static async Task<string> Capture()
    {
        Directory.CreateDirectory(Frames);
        var match = Object.FindAnyObjectByType<PrototypeMatch>();
        var roster = Object.FindAnyObjectByType<PrototypeRoster>();
        var effects = Object.FindAnyObjectByType<WaterInteractionEffects>();
        var camera = Object.FindAnyObjectByType<ArenaDeveloperCamera>();
        var water = Object.FindAnyObjectByType<PoolWaterVisuals>();
        var ball = Object.FindAnyObjectByType<BallController>();
        var selection = Object.FindAnyObjectByType<PlayerSelection>();
        var pool = Object.FindAnyObjectByType<PoolBounds>();
        var introduction = Object.FindAnyObjectByType<PreMatchPresentation>();
        if (introduction.Active) introduction.SkipAll();
        float limit = Time.realtimeSinceStartup + 17;
        while ((!match.IsPlaying || match.AwaitingOpeningPossession) && Time.realtimeSinceStartup < limit)
            await Awaitable.NextFrameAsync();
        if (!match.IsPlaying || match.AwaitingOpeningPossession) throw new InvalidOperationException("Saved arena did not reach live play.");
        float line = pool.Waterline;
        var player = roster.Members.First(p => p.Team == PrototypeTeam.Blue && p.IsFieldPlayer);
        var skin = player.GetComponentInChildren<RiggedSwimmerVisual>();
        var head = skin.Animator.GetBoneTransform(HumanBodyBones.Head);
        var chest = skin.Animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? skin.Animator.GetBoneTransform(HumanBodyBones.Chest);
        var left = skin.Animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        var right = skin.Animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
        var mesh = water.waterSurface.GetComponent<MeshFilter>();
        var stamina = player.GetComponent<SwimmerStamina>();
        var inputs = Object.FindObjectsByType<SwimmerInput>().Cast<Behaviour>()
            .Concat(Object.FindObjectsByType<PrototypeSwimmerAI>()).Concat(Object.FindObjectsByType<PrototypeGoalkeeper>())
            .Where(b => b.enabled).ToArray();
        var viewport = camera.viewpoints[2];
        var previousPosition = viewport.position;
        var previousRotation = viewport.rotation;
        var previousQuality = effects.Quality;
        var csv = new List<string> { "frame,view,head_m,chest_m,left_shoulder_m,right_shoulder_m,left_hand_m,right_hand_m,left_local_rise_m,right_local_rise_m,left_entries,right_entries,surface_vertices" };
        var bench = new List<string> { "scenario,frames,median_interval_ms,p95_interval_ms,mean_draws,mean_triangles,mean_main_ms,mean_gpu_ms,mean_water_sample_ms,mean_water_mesh_ms,mean_gc_bytes,effects_peak,droplets_peak" };
        int captured = 0;
        try
        {
            effects.Quality = WaterEffectsQuality.High;
            selection.enabled = false;
            foreach (var input in inputs) input.enabled = false;
            foreach (var canvas in Object.FindObjectsByType<Canvas>()) canvas.enabled = false;
            foreach (var member in roster.Members)
            {
                member.SetSelected(false);
                member.Motor.ResetPose(new Vector3(8.7f * (member.Team == PrototypeTeam.Blue ? -1 : 1), line, -9 + member.CapNumber * 2), Quaternion.identity);
            }
            ball.ResetForRestart(new Vector3(9.35f, line, 7.8f));
            camera.SetView(2);
            await Sequence("Rear", new Vector3(1.62f, .94f, -1.60f), Vector2.up, false, 2.38f, true);
            await Sequence("Side", new Vector3(2.57f, .56f, .05f), Vector2.up, false, 1.35f, true);
            await Sequence("Front", new Vector3(.36f, .46f, 2.50f), Vector2.up, false, 1.35f, true);
            await Sequence("Sprint", new Vector3(2.1f, .91f, -1.8f), Vector2.up, true, 1.55f, true);
            await Sequence("Eggbeater", new Vector3(1.85f, .60f, 1.15f), Vector2.zero, false, 1.1f, true);
            await Sequence("Ordinary", new Vector3(2.6f, .80f, -.6f), Vector2.up, false, 1.8f, false);
            await Sequence("OneSprint", new Vector3(2.6f, .80f, -.6f), Vector2.up, true, 1.8f, false);
            await Sequence("Tread", new Vector3(2.6f, .80f, -.6f), Vector2.zero, false, 1.8f, false);
            foreach (var member in roster.Members)
            {
                int i = roster.Members.ToList().IndexOf(member);
                bool blue = member.Team == PrototypeTeam.Blue;
                var forward = blue ? Vector3.forward : Vector3.back;
                member.Motor.ResetPose(new Vector3(-8 + (i % 7) * 2.55f, line, blue ? -8f : 8f), Quaternion.LookRotation(forward));
                member.Motor.SetMoveInput(blue ? Vector2.up : Vector2.down);
                member.GetComponent<SwimmerStamina>().RequestSprint(i % 2 == 0 && member.IsFieldPlayer);
            }
            viewport.position = new Vector3(13, 11, -18);
            viewport.LookAt(Vector3.zero);
            await Sample("Roster", 1.7f, false, null);
            return $"{captured} advancing Game view frames; water contacts L{effects.LeftHandEntries}/R{effects.RightHandEntries}; {effects.WakeEmissions} wakes.";
        }
        finally
        {
            File.WriteAllLines(Evidence + "Water-stroke-samples.csv", csv);
            File.WriteAllLines(Evidence + "Water-frame-timings.csv", bench);
            viewport.SetPositionAndRotation(previousPosition, previousRotation);
            camera.SetView(-1);
            effects.Quality = previousQuality;
            foreach (var canvas in Object.FindObjectsByType<Canvas>()) canvas.enabled = true;
            foreach (var input in inputs) if (input != null) input.enabled = true;
            selection.enabled = true;
        }

        async Task Sequence(string label, Vector3 offset, Vector2 move, bool sprint, float seconds, bool video)
        {
            player.Motor.ResetPose(new Vector3(0, line, -6f), Quaternion.identity);
            stamina.ResetStamina();
            stamina.RequestSprint(sprint);
            player.Motor.SetMoveInput(move);
            await Sample(label, seconds, video, () =>
            {
                Vector3 focus = player.transform.position + Vector3.back * .27f;
                focus.y = line;
                viewport.position = focus + offset;
                viewport.LookAt(focus);
            });
        }

        async Task Sample(string label, float seconds, bool video, Action position)
        {
            using var main = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 1);
            using var sample = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "WPS.Water.SampleContacts", 1);
            using var build = ProfilerRecorder.StartNew(ProfilerCategory.Scripts, "WPS.Water.BuildContactMesh", 1);
            using var allocation = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame", 1);
            var timings = new FrameTiming[1];
            var intervals = new List<double>(160);
            int draws = 0, effectsPeak = 0, particlePeak = 0, gpuCount = 0;
            long triangles = 0, mainNs = 0, contactNs = 0, meshNs = 0, gc = 0;
            double gpuMs = 0;
            float start = Time.realtimeSinceStartup, next = start + .30f;
            long previous = Stopwatch.GetTimestamp();
            while (Time.realtimeSinceStartup < start + seconds)
            {
                position?.Invoke();
                FrameTimingManager.CaptureFrameTimings();
                await Awaitable.EndOfFrameAsync();
                long stamp = Stopwatch.GetTimestamp();
                if (!video && Time.realtimeSinceStartup > start + .30f)
                {
                    intervals.Add((stamp - previous) * 1000d / Stopwatch.Frequency);
                    draws += UnityStats.drawCalls;
                    triangles += UnityStats.triangles;
                    mainNs += main.Valid ? main.LastValue : 0;
                    contactNs += sample.Valid ? sample.LastValue : 0;
                    meshNs += build.Valid ? build.LastValue : 0;
                    gc += allocation.Valid ? allocation.LastValue : 0;
                    effectsPeak = Mathf.Max(effectsPeak, effects.ActiveEffects);
                    particlePeak = Mathf.Max(particlePeak, effects.BubbleCount);
                    if (FrameTimingManager.GetLatestTimings(1, timings) > 0 && timings[0].gpuFrameTime > 0)
                    { gpuMs += timings[0].gpuFrameTime; gpuCount++; }
                }
                previous = stamp;
                if (video && Time.realtimeSinceStartup >= next)
                {
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath(Frames + $"frame-{++captured:D4}.png"));
                    if (next == start + .30f)
                        ScreenCapture.CaptureScreenshot(Path.GetFullPath(Evidence + $"Water-{label}.png"));
                    next = Time.realtimeSinceStartup + .055f;
                    csv.Add(FormattableString.Invariant(
                        $"{Time.frameCount},{label},{head.position.y - line:F4},{chest.position.y - line:F4},{left.position.y - line:F4},{right.position.y - line:F4},{skin.LeftHand.position.y - line:F4},{skin.RightHand.position.y - line:F4},{effects.VisualSurfaceHeight(left.position) - line:F4},{effects.VisualSurfaceHeight(right.position) - line:F4},{effects.LeftHandEntries},{effects.RightHandEntries},{mesh.sharedMesh.vertexCount}"));
                }
                await Awaitable.NextFrameAsync();
            }
            if (intervals.Count == 0) return;
            intervals.Sort();
            int n = intervals.Count;
            string gpu = gpuCount > 0 ? (gpuMs / gpuCount).ToString("F3", CultureInfo.InvariantCulture) : "";
            bench.Add(FormattableString.Invariant($"{label},{n},{intervals[n/2]:F3},{intervals[(int)(.95 * (n-1))]:F3},{draws/(float)n:F1},{triangles/(float)n:F0},{mainNs/(1e6*n):F3},{gpu},{contactNs/(1e6*n):F3},{meshNs/(1e6*n):F3},{gc/(float)n:F0},{effectsPeak},{particlePeak}"));
        }
    }
}

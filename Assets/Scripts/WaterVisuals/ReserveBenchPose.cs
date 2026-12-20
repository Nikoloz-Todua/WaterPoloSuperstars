using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Samples authored motion with match presentation time and an optional crossfade.</summary>
    internal sealed class ReserveBenchPose : IDisposable
    {
        internal enum Reaction { None, Applaud, Rise, Disappointed }

        static readonly AnimationClip[] Idles =
        {
            Load("Seated_Relaxed"), Load("Seated_Focused"), Load("Seated_Attentive"), Load("Seated_Posture_Adjust")
        };
        static readonly AnimationClip Clap = Load("Seated_Clap"), Up = Load("StandUp"),
            Cheer = Load("Stand_Cheer"), Down = Load("SitDown"), Disappointed = Load("Disappointed");
        internal static bool Ready => Idles[0] && Idles[1] && Idles[2] && Idles[3] && Clap && Up && Cheer && Down && Disappointed;
        static AnimationClip Load(string clip) => DeckMotion.LoadClip("BenchMotion/Bench_" + clip);

        readonly PlayableGraph graph;
        readonly AnimationMixerPlayable mixer;
        readonly AnimationClip idle;
        readonly AnimationClipPlayable idleInput;
        readonly Transform head, neck, root;
        readonly AthleteHandPresentation hands;
        readonly float seed;
        AnimationClip active;
        AnimationClipPlayable actionInput;
        Reaction reaction;
        float at, lookYaw;

        internal ReserveBenchPose(Animator animator, Transform root, int index, PrototypeTeam team, AthleteHandPresentation hands)
        {
            this.root = root;
            this.hands = hands;
            neck = animator.GetBoneTransform(HumanBodyBones.Neck);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            seed = Mathf.Repeat((index + 1) * .618034f + (int)team * .37f, 1f);
            idle = Idles[(index + (int)team) % Idles.Length];
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create("Reserve bench pose");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, 2);
            idleInput = Input(idle, 0);
            mixer.SetInputWeight(0, 1f);
            AnimationPlayableOutput.Create(graph, "Reserve athlete", animator).SetSourcePlayable(mixer);
            graph.Play();
        }

        AnimationClipPlayable Input(AnimationClip clip, int index)
        {
            var input = AnimationClipPlayable.Create(graph, clip);
            input.SetApplyFootIK(false);
            input.SetSpeed(0);
            graph.Connect(input, 0, mixer, index);
            return input;
        }

        internal void SetReaction(Reaction next, float time)
        {
            reaction = next;
            at = time;
        }

        internal void Sample(float time, Vector3 focus, float step)
        {
            float phase = Mathf.Repeat(time * (.91f + seed * .18f) + seed * idle.length, idle.length);
            float elapsed = time - at;
            float length = reaction switch
            {
                Reaction.Applaud => Clap.length,
                Reaction.Rise => Up.length + Cheer.length + Down.length,
                Reaction.Disappointed => Disappointed.length,
                _ => 0f
            };
            AnimationClip clip = null;
            float clipTime = elapsed;
            float weight = 0f;
            if (elapsed >= 0f && elapsed < length)
            {
                clip = reaction switch { Reaction.Applaud => Clap, Reaction.Disappointed => Disappointed, _ => Up };
                if (reaction == Reaction.Rise && elapsed >= Up.length)
                {
                    clipTime -= Up.length;
                    clip = Cheer;
                    if (clipTime >= Cheer.length) { clipTime -= Cheer.length; clip = Down; }
                }
                weight = Mathf.SmoothStep(0f, 1f, Mathf.Min(elapsed / .16f, (length - elapsed) / .22f));
            }
            if (clip != active)
            {
                if (actionInput.IsValid())
                {
                    graph.Disconnect(mixer, 1);
                    actionInput.Destroy();
                }
                active = clip;
                if (clip) actionInput = Input(clip, 1);
            }
            idleInput.SetTime(phase);
            mixer.SetInputWeight(0, 1f - weight);
            mixer.SetInputWeight(1, weight);
            if (clip) actionInput.SetTime(clipTime);
            graph.Evaluate(0f);

            hands?.ApplyDigits(AthleteHandPresentation.Pose.Relaxed, 1f - weight);
            if (head == null) return;
            Vector3 direction = Vector3.ProjectOnPlane(focus - head.position, Vector3.up);
            float yaw = Mathf.Clamp(Vector3.SignedAngle(root.forward, direction, Vector3.up), -24f, 24f);
            lookYaw = Mathf.MoveTowards(lookYaw, yaw * (1f - weight * .84f), 72f * step);
            float lead = neck != null ? lookYaw * .32f : 0f;
            if (neck != null) neck.rotation = Quaternion.AngleAxis(lead, Vector3.up) * neck.rotation;
            head.rotation = Quaternion.AngleAxis(lookYaw - lead, Vector3.up) * head.rotation;
        }

        public void Dispose()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}

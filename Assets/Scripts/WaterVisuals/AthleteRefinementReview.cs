using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.Playables;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    [DefaultExecutionOrder(170), DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class AthleteRefinementReview : MonoBehaviour
    {
        public GameObject[] references;
        public RiggedSwimmerVisual[] actors;
        public AnimationClip[] motions;
        public string[] subjectNames;
        public Material[] integratedKits;
        public int[] freeSwimMotions;
        public bool ReferencePose { get; private set; } = true;
        public int Subject { get; private set; } = -1;
        public int View { get; set; }
        public int Motion { get; private set; }
        public float MotionTime { get; private set; }
        public bool Paused { get; set; }

        static readonly string[] Names = { "Meshy source", "33A pilot", "33A.1 compact", "33A.1 standard", "33A.1 higher" };
        static readonly string[] Views = { "Front", "Side", "Rear", "Shoulders", "Briefs", "Face", "Wrist" };
        Camera lens;
        PlayableGraph graph;
        AnimationClipPlayable[] samples;
        Animator[] animators;
        SkinnedMeshRenderer[][] reviewMeshes;
        AthleteSwimHands fittedHands;
        int kit, cap;
        public float PlaybackSpeed { get; private set; } = 1f;
        bool Integrated => integratedKits != null && integratedKits.Length != 0;

        void Start()
        {
            lens = GetComponent<Camera>();
            if (System.Array.Exists(actors, actor => actor == null))
            {
                Debug.LogWarning("The athlete review has missing animated subjects. Build or open the current pilot review.");
                enabled = false;
                return;
            }
            animators = new Animator[actors.Length];
            reviewMeshes = new SkinnedMeshRenderer[actors.Length][];
            for (int i = 0; i < actors.Length; i++)
            {
                animators[i] = actors[i].GetComponent<Animator>();
                animators[i].applyRootMotion = false;
                animators[i].cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animators[i].runtimeAnimatorController = null;
                reviewMeshes[i] = actors[i].GetComponentsInChildren<SkinnedMeshRenderer>(true);
            }
            if (Integrated) fittedHands = new AthleteSwimHands(animators[^1]);
            Arrange();
        }

        public void SetSubject(int index)
        {
            if (index >= references.Length) return;
            Subject = index;
            if (index == 0 && !ReferencePose) SetReference(true);
            Arrange();
        }

        public void SetReference(bool enabled)
        {
            if (ReferencePose == enabled) return;
            ReferencePose = enabled;
            if (!enabled && Subject == 0) Subject = -1;
            Arrange();
            if (!enabled) SetMotion(Motion);
            else DestroyGraph();
        }

        public void SetMotion(int index)
        {
            if (ReferencePose) return;
            DestroyGraph();
            Motion = (index + motions.Length) % motions.Length;
            graph = PlayableGraph.Create("Matched production motion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            samples = new AnimationClipPlayable[actors.Length];
            for (int i = 0; i < actors.Length; i++)
            {
                var motion = AnimationClipPlayable.Create(graph, motions[Motion]);
                motion.SetApplyFootIK(false);
                motion.SetSpeed(0d);
                AnimationPlayableOutput.Create(graph, actors[i].name, animators[i]).SetSourcePlayable(motion);
                samples[i] = motion;
            }
            graph.Play();
            Sample(0f);
        }

        public void Sample(float seconds)
        {
            if (!graph.IsValid()) return;
            MotionTime = Mathf.Repeat(seconds, motions[Motion].length);
            foreach (var sample in samples) sample.SetTime(MotionTime);
            graph.Evaluate(0f);
            if (Integrated && System.Array.IndexOf(freeSwimMotions, Motion) >= 0 &&
                actors[^1].gameObject.activeInHierarchy) fittedHands.Apply(1f);
        }

        void LateUpdate()
        {
            var input = Keyboard.current;
            if (input != null)
            {
                if (input.tabKey.wasPressedThisFrame) SetReference(!ReferencePose);
                if (input.digit0Key.wasPressedThisFrame) SetSubject(-1);
                if (input.digit1Key.wasPressedThisFrame) SetSubject(0);
                if (input.digit2Key.wasPressedThisFrame) SetSubject(1);
                if (input.digit3Key.wasPressedThisFrame) SetSubject(2);
                if (input.digit4Key.wasPressedThisFrame) SetSubject(3);
                if (input.digit5Key.wasPressedThisFrame) SetSubject(4);
                if (input.f1Key.wasPressedThisFrame) View = 0;
                if (input.f2Key.wasPressedThisFrame) View = 1;
                if (input.f3Key.wasPressedThisFrame) View = 2;
                if (input.f4Key.wasPressedThisFrame) View = 3;
                if (input.f5Key.wasPressedThisFrame) View = 4;
                if (input.f6Key.wasPressedThisFrame) View = 5;
                if (input.f7Key.wasPressedThisFrame && Integrated) View = 6;
                if (input.minusKey.wasPressedThisFrame) PlaybackSpeed = Mathf.Max(.125f, PlaybackSpeed * .5f);
                if (input.equalsKey.wasPressedThisFrame) PlaybackSpeed = Mathf.Min(1f, PlaybackSpeed * 2f);
                if (input.leftArrowKey.wasPressedThisFrame) SetMotion(Motion - 1);
                if (input.rightArrowKey.wasPressedThisFrame) SetMotion(Motion + 1);
                if (input.spaceKey.wasPressedThisFrame) Paused = !Paused;
                if (!ReferencePose && input.hKey.wasPressedThisFrame)
                {
                    foreach (var actor in actors)
                    {
                        var equipment = actor.GetComponent<AthleteEquipment>();
                        equipment.SetCapWorn(!equipment.CapWorn);
                    }
                }
                if (!ReferencePose && input.tKey.wasPressedThisFrame)
                {
                    if (Integrated) SetKit(kit + 1, cap);
                    else for (int i = 1; i < actors.Length; i++)
                        actors[i].GetComponent<AthleteEquipment>().SwapPreviewTeam();
                }
                if (!ReferencePose && Integrated && input.cKey.wasPressedThisFrame) SetKit(kit, cap + 1);
            }
            if (!ReferencePose) Sample(MotionTime + (Paused ? 0f : Time.deltaTime * PlaybackSpeed));
            PositionAndFrame();
        }

        public void SetKit(int kitIndex, int capIndex)
        {
            if (!Integrated) return;
            kit = kitIndex % integratedKits.Length;
            cap = capIndex % 3;
            var team = cap == 1 ? PrototypeTeam.White : PrototypeTeam.Blue;
            actors[^1].GetComponent<AthleteEquipment>().SetPreviewKit(team, cap == 2, integratedKits[kit]);
        }

        void Arrange()
        {
            for (int i = 0; i < references.Length; i++)
                references[i].SetActive(ReferencePose && (Subject < 0 || Subject == i));
            for (int i = 0; i < actors.Length; i++)
                actors[i].transform.root.gameObject.SetActive(!ReferencePose && (Subject < 0 || Subject == i + 1));
        }

        void PositionAndFrame()
        {
            int count = Subject >= 0 ? 1 : ReferencePose ? references.Length : actors.Length;
            float spacing = Integrated ? 2.35f : View >= 3 ? View == 3 ? .86f : .63f : 1.25f;
            float yaw = View == 1 ? -90f : View == 2 ? 180f : 0f;
            float cameraY = View switch { 3 => 1.44f, 4 => 1.01f, 5 => 1.73f, _ => 1.01f };
            float cameraZ = 0f;
            float cameraX = 0f;
            for (int i = 0; i < count; i++)
            {
                int index = Subject >= 0 ? Subject : ReferencePose ? i : i + 1;
                Transform root = ReferencePose ? references[index].transform : actors[index - 1].transform.root;
                root.SetPositionAndRotation(new Vector3(((count - 1) * .5f - i) * spacing, 0f, 0f),
                    Quaternion.AngleAxis(yaw, Vector3.up));
                if (ReferencePose) continue;
                if (Integrated)
                    foreach (var renderer in reviewMeshes[index - 1])
                        renderer.bounds = new Bounds(root.position + Vector3.up * .94f, Vector3.one * 3.6f);
                var animator = animators[index - 1];
                Transform anchor = animator.GetBoneTransform(View switch
                {
                    3 => HumanBodyBones.UpperChest, 5 => HumanBodyBones.Head, 6 => HumanBodyBones.RightHand,
                    _ => HumanBodyBones.Hips
                });
                if (anchor == null) anchor = animator.GetBoneTransform(HumanBodyBones.Chest);
                float offset = View switch { 3 => .12f, 4 => .025f, 5 => .14f, 6 => 0f, _ => .09f };
                if (i == 0)
                {
                    cameraY = anchor.position.y + offset;
                    cameraZ = anchor.position.z;
                    if (count == 1 && View == 6) cameraX = anchor.position.x;
                }
            }
            float halfHeight = View switch { 3 => .36f, 4 => .31f, 5 => .21f, 6 => .22f, _ => 1.17f };
            lens.orthographicSize = Mathf.Max(halfHeight, (count - 1) * spacing / (2f * lens.aspect) +
                (View >= 3 ? .35f : .62f) / lens.aspect);
            transform.position = new Vector3(cameraX, cameraY, cameraZ + 6f);
        }

        void OnGUI()
        {
            string mode = ReferencePose ? "Measured source A-pose" : motions[Motion].name;
            var labels = Integrated ? subjectNames : Names;
            string names = Subject < 0 ? (ReferencePose ? string.Join("  |  ", labels) :
                string.Join("  |  ", labels, 1, labels.Length - 1)) : labels[Subject];
            GUI.Box(new Rect(0f, 0f, Screen.width, 51f), GUIContent.none);
            GUI.Label(new Rect(15f, 4f, Screen.width - 28f, 20f), mode + "    •    " + Views[View] + "    •    " + names +
                (Integrated && !ReferencePose ? $"    •    {integratedKits[kit].name}    •    {PlaybackSpeed:0.###}×" : ""));
            GUI.Label(new Rect(15f, 26f, Screen.width - 28f, 20f),
                Integrated ? "Tab pose/clip   0 all   1–3 subject   F1–F7 view   ←/→ clip   Space pause   −/= speed   H cap   C cap color   T kit" :
                "Tab pose / animation    0 all    1–5 subject    F1–F6 view    ←/→ clip    Space pause    H cap    T kit");
        }

        void OnDisable() => DestroyGraph();

        void DestroyGraph()
        {
            if (graph.IsValid()) graph.Destroy();
        }
    }
}

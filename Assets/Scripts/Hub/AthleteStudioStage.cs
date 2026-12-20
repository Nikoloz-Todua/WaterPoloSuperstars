using System.Collections.Generic;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.EventSystems;
using UnityEngine.Playables;
using UnityEngine.UI;
using Unity.Profiling;

namespace ToduStudios.WaterPolo.Hub
{
    /// <summary>Owns one dry preview world, detached from all live match objects.</summary>
    [DefaultExecutionOrder(185)]
    public sealed class AthleteStudioStage : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler,
        IScrollHandler, IInitializePotentialDragHandler
    {
        public enum Frame { Full, Upper, Cap, Hands, Swimwear, Legs }
        const int PreviewLayer = 30;
        const float ShotPreviewInterval = 1.48f;
        const float DefensePreviewInterval = 1.23f;
        const int KeeperPreviews = 6;
        const float KeeperOutletStart = KeeperPreviews * DefensePreviewInterval;
        const float FakePreviewHold = 10f;
        const float BallRadius = BallController.CompetitionRadius;
        static readonly ProfilerMarker AnimationCost = new(ProfilerCategory.Animation, "Athlete Studio Animation");
        readonly Dictionary<int, Vector2> pointers = new(2);
        readonly AthleteTeamKit kit = new(AthleteKitColors.Source);
        RawImage display;
        Camera lens;
        GameObject stage, actor, ball;
        RenderTexture target;
        Animator animator;
        AthleteHandPresentation hands;
        AthleteLegPresentation legs;
        AthleteStrokePresentation stroke;
        Transform hips, head, chest, wrist, leftWrist, leftFoot, rightFoot;
        AthleteStudioKit equipment;
        WaterPoloThrowPose throwing;
        PlayableGraph graph;
        AnimationPlayableOutput output;
        AnimationClipPlayable clip;
        AthleteStudioCatalog catalog;
        AthleteStudioCatalog.Move move;
        float height, yaw, pitch, zoom = 1f;
        Vector3 actorRest;
        float previewRise;
        Frame framing;
        bool dirty, ballLaunched;
        Vector3 launchPoint;
        int shotPreviewIndex = -1;
        bool inspectLeftHand;
        readonly ProgressiveFakeTuning fakeTuning = new();
        ProgressiveFake fakePreview;
        float fakePreviewClock, fakePreviewCycles, fakePreviewStamina = 1f;
        public float Speed { get; set; } = 1f;
        public bool Playing { get; set; } = true;
        public float MotionTime { get; private set; }
        public float Yaw => yaw;
        public float ZoomFactor => zoom;
        public GameObject PreviewAthlete => actor;
        public Camera PreviewCamera => lens;
        public RenderTexture PreviewTarget => target;
        public AthleteTeamKit Kit => kit;
        public AthleteStudioKit Equipment => equipment;
        public int AppearanceIndex { get; private set; }
        public string AppearanceId => AppearanceIndex == 0 ? AthleteLibrary.Baseline : AthleteLibrary.Current.entries[AppearanceIndex].id;
        public GameObject SelectedPrefab { get; private set; }
        int moveIndex;
        int swaps;
        AsyncOperation release;

        public void Open(AthleteStudioCatalog source, int selected)
        {
            catalog = source;
            display = GetComponent<RawImage>();
            stage = new GameObject("Athlete Studio Stage");
            stage.transform.position = new Vector3(256, -128, 192);
            lens = Child("Athlete Studio Camera").AddComponent<Camera>();
            lens.orthographic = true;
            lens.clearFlags = CameraClearFlags.SolidColor;
            lens.backgroundColor = new Color(.10f, .145f, .20f);
            lens.cullingMask = 1 << PreviewLayer;
            lens.nearClipPlane = .05f;
            lens.farClipPlane = 8f;
            lens.allowHDR = false;
            lens.allowMSAA = false;
            MakeLight("Key", new Vector3(-1.6f, 2.7f, 2.7f), 6.1f, new Color(1f, .96f, .91f));
            MakeLight("Fill", new Vector3(2f, 1.2f, 2f), 3.8f, new Color(.86f, .94f, 1f));
            MakeLight("Rim", new Vector3(.7f, 2f, -2f), 4.6f, new Color(.86f, .94f, 1f));

            if (source.ballMesh != null && source.ballMaterial != null)
            {
                ball = Child("Preview Ball");
                ball.AddComponent<MeshFilter>().sharedMesh = source.ballMesh;
                ball.AddComponent<MeshRenderer>().sharedMaterial = source.ballMaterial;
                var bounds = source.ballMesh.bounds.size;
                ball.transform.localScale = Vector3.one * (2f * BallRadius / Mathf.Max(bounds.x, Mathf.Max(bounds.y, bounds.z)));
                ball.SetActive(false);
            }
            SelectAthlete(selected);
        }

        public void SelectAthlete(int index)
        {
            var library = AthleteLibrary.Current;
            var entry = catalog.athletes[0];
            var prefab = library != null ? library.Resolve(index) : entry.prefab;
            if (prefab == entry.prefab) index = 0;
            if (actor && index == AppearanceIndex) return;
            bool comparing = actor;
            bool running = Playing;
            float time = MotionTime;
            bool worn = !equipment || equipment.CapWorn;
            if (graph.IsValid()) graph.Destroy();
            if (actor != null) { actor.SetActive(false); Destroy(actor); }
            AppearanceIndex = index;
            SelectedPrefab = prefab;
            height = index == 0 ? entry.height : library.entries[index].height;
            actor = Instantiate(prefab, stage.transform);
            actorRest = actor.transform.localPosition;
            previewRise = 0;
            foreach (var node in actor.GetComponentsInChildren<Transform>(true)) node.gameObject.layer = PreviewLayer;
            animator = actor.GetComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = null;
            animator.applyRootMotion = false;
            equipment = actor.GetComponent<AthleteStudioKit>();
            equipment.Bind(kit);
            equipment.WearCap(worn);
            hands = actor.GetComponent<AthleteHandPresentation>();
            legs = actor.GetComponent<AthleteLegPresentation>();
            stroke = actor.GetComponent<AthleteStrokePresentation>();
            stroke?.Bind(animator);
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            head = animator.GetBoneTransform(HumanBodyBones.Head);
            chest = animator.GetBoneTransform(HumanBodyBones.Chest);
            wrist = animator.GetBoneTransform(HumanBodyBones.RightHand);
            leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            throwing = new WaterPoloThrowPose(animator, Vector3.forward, hands.RightBallGrip, hands.LeftBallGrip);
            leftWrist = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            graph = PlayableGraph.Create("Athlete Studio Playback");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            output = AnimationPlayableOutput.Create(graph, "Athlete", animator);
            graph.Play();
            SelectMove(moveIndex);
            if (comparing)
            {
                MotionTime = time;
                Playing = running;
                if (++swaps >= 4 && (release == null || release.isDone))
                {
                    swaps = 0;
                    release = Resources.UnloadUnusedAssets();
                }
            }
        }

        public void SelectMove(int index)
        {
            moveIndex = index;
            throwing?.ResetFingers();
            move = catalog.moves[index];
            if (clip.IsValid()) graph.DestroyPlayable(clip);
            clip = AnimationClipPlayable.Create(graph, move.clip);
            clip.SetApplyFootIK(false);
            clip.SetSpeed(0);
            output.SetSourcePlayable(clip);
            hands.Mode = move.hands;
            Replay();
        }

        public void Replay()
        {
            MotionTime = 0f;
            Playing = true;
            ballLaunched = false;
            shotPreviewIndex = -1;
            fakePreview = default;
            fakePreviewClock = fakePreviewCycles = 0f;
            fakePreviewStamina = 1f;
            dirty = true;
        }

        public void Resume()
        {
            if (!move.loop && MotionTime >= Duration) Replay();
            else Playing = true;
        }

        public void FrameCamera(Frame preset)
        {
            framing = preset;
            zoom = 1f;
        }

        public void ResetCamera()
        {
            yaw = pitch = 0f;
            FrameCamera(Frame.Full);
        }

        public void Zoom(float delta) => zoom = Mathf.Clamp(zoom * Mathf.Exp(delta), .46f, 2.3f);

        void Update()
        {
            if (!graph.IsValid() || (!Playing && !dirty && move.motion == AthleteStudioCatalog.Motion.Clip)) return;
            dirty = false;
            float duration = Duration;
            MotionTime += Playing ? Time.unscaledDeltaTime * Speed : 0;
            if (move.loop) MotionTime = Mathf.Repeat(MotionTime, duration);
            else if (MotionTime >= duration) { MotionTime = duration; Playing = false; }
            if (move.motion == AthleteStudioCatalog.Motion.Fake) AdvanceFakePreview();
            float clipTime = move.motion == AthleteStudioCatalog.Motion.Shoot
                ? Mathf.Repeat(MotionTime, ShotPreviewInterval) : MotionTime;
            if (move.motion is AthleteStudioCatalog.Motion.Block or AthleteStudioCatalog.Motion.Steal or AthleteStudioCatalog.Motion.Keeper)
                clipTime = Mathf.Repeat(MotionTime, DefensePreviewInterval);
            clip.SetTime(Mathf.Min(clipTime, Mathf.Max(0, move.clip.length - .0001f)));
            using (AnimationCost.Auto()) graph.Evaluate(0);
            if (legs != null)
            {
                float rise = move.legs == AthleteLegPresentation.Motion.Jump ? AthleteLegPresentation.PreviewJumpHeight(MotionTime) : 0f;
                if (move.motion == AthleteStudioCatalog.Motion.Shoot)
                {
                    var shot = ReadShotPreview();
                    rise = shot.Elevation;
                    legs.PreviewShot(clipTime, rise, shot.LegTime, shot.LegStrength);
                }
                else if (move.motion is AthleteStudioCatalog.Motion.Keeper or AthleteStudioCatalog.Motion.Block)
                {
                    var defense = ReadDefensePreview();
                    bool save = move.motion == AthleteStudioCatalog.Motion.Keeper;
                    if (!save || MotionTime < KeeperOutletStart)
                        rise = defense.Amount * (save ? Mathf.Lerp(.055f, .39f, defense.Height) : .06f + defense.Height * .14f);
                    legs.Preview(defense.Amount > .05f && rise > .04f ? move.legs : AthleteLegPresentation.Motion.Tread,
                        clipTime / move.clip.length, clipTime);
                }
                else legs.Preview(move.legs, MotionTime / move.clip.length, MotionTime);
                if (previewRise != rise) actor.transform.localPosition = actorRest + Vector3.up * rise;
                previewRise = rise;
            }
            if (move.legs is AthleteLegPresentation.Motion.Crawl or AthleteLegPresentation.Motion.Sprint)
                stroke?.ApplySwimGirdle(actor.transform.forward, 1f, move.legs == AthleteLegPresentation.Motion.Sprint ? 1f : 0f);
            else if (move.legs == AthleteLegPresentation.Motion.Tread && move.motion == AthleteStudioCatalog.Motion.Clip)
                stroke?.ApplyTread(actor.transform.forward, 1f);
        }

        float Duration => move.motion == AthleteStudioCatalog.Motion.Clip
            || move.motion == AthleteStudioCatalog.Motion.Hold ? Mathf.Max(.001f, move.clip.length) :
            move.motion switch
            {
                AthleteStudioCatalog.Motion.Shoot => ShotPreviewInterval * 4f,
                AthleteStudioCatalog.Motion.Fake => FakePreviewHold + .28f,
                AthleteStudioCatalog.Motion.Receive => 1.72f,
                AthleteStudioCatalog.Motion.Keeper => KeeperOutletStart + 1.72f,
                AthleteStudioCatalog.Motion.Block or AthleteStudioCatalog.Motion.Steal => DefensePreviewInterval * 2f,
                _ => 1.45f
            };

        // The visual solver runs after the hand fallback, using the same grip
        // geometry as the match while leaving possession and physics out of this stage.
        void LateUpdate()
        {
            if (lens == null || !graph.IsValid()) return;
            PresentAction();
            UpdateTarget();
            bool prone = move.legs is AthleteLegPresentation.Motion.Crawl or AthleteLegPresentation.Motion.Sprint;
            Vector3 feet = (leftFoot.position + rightFoot.position) * .5f;
            Transform framedWrist = inspectLeftHand && leftWrist != null ? leftWrist : wrist;
            Vector3 aim = framing switch
            {
                Frame.Upper => chest.position,
                Frame.Cap => head.position + Vector3.up * .12f,
                Frame.Hands => framedWrist.position,
                Frame.Swimwear => hips.position + Vector3.up * .09f,
                Frame.Legs => Vector3.Lerp(hips.position, feet, .44f),
                Frame.Full when prone => (head.position + feet) * .5f + actor.transform.forward * .09f,
                _ => (head.position + hips.position) * .5f - Vector3.up * height * .16f
            };
            float size = framing switch
            {
                Frame.Upper => .47f, Frame.Cap => .24f, Frame.Hands => .24f, Frame.Swimwear => .33f,
                Frame.Legs => .60f, _ => height * .64f
            };
            if (framing == Frame.Hands && ball != null && ball.activeSelf)
            {
                Vector3 separation = ball.transform.position - framedWrist.position;
                aim += Vector3.ClampMagnitude(separation, .48f) * .55f;
                size += Mathf.Min(.17f, separation.magnitude * .27f);
            }
            var orbit = Quaternion.Euler(pitch, yaw, 0);
            if (framing == Frame.Full)
            {
                aim -= Vector3.up * previewRise;
                if (move.motion == AthleteStudioCatalog.Motion.Keeper && MotionTime < KeeperOutletStart)
                {
                    aim += Vector3.up * (.14f + .30f * previewRise);
                    size *= 1.10f;
                }
                if (prone)
                {
                    var view = orbit * Vector3.forward;
                    float front = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.83f, 1f, Vector3.Dot(view, actor.transform.forward)));
                    // A head-on swimmer occupies less vertical screen space than in a side view.
                    size *= Mathf.Lerp(1f, .78f, front);
                    aim = Vector3.Lerp(aim, Vector3.Lerp(chest.position, head.position, .40f), .32f * front);
                }
            }
            lens.orthographicSize = size * zoom * Mathf.Max(1f, .73f / lens.aspect);
            lens.transform.SetPositionAndRotation(aim + orbit * Vector3.forward * 4f, orbit * Quaternion.Euler(0, 180, 0));
        }

        void PresentAction()
        {
            throwing.ResetContactCorrection();
            inspectLeftHand = false;
            var type = move.motion;
            if (type is AthleteStudioCatalog.Motion.Keeper or AthleteStudioCatalog.Motion.Block or AthleteStudioCatalog.Motion.Steal)
                throwing.ResetFingers();
            if (ball != null) ball.SetActive(type != AthleteStudioCatalog.Motion.Clip);
            if (type == AthleteStudioCatalog.Motion.Clip || !throwing.Ready) return;
            const float release = .9f;
            float time = MotionTime;
            var origin = stage.transform.position;
            var facing = Vector3.forward;
            float surface = origin.y + .96f;
            if (type == AthleteStudioCatalog.Motion.Hold)
            {
                throwing.Apply(BallRadius, surface, facing, facing, 0f, 1f, default,
                    ThrowMotion.None, 0f, 0f, limitUpperArmRoll: true);
                MoveBall(throwing.Grip(BallRadius));
                return;
            }
            if (type == AthleteStudioCatalog.Motion.Receive)
            {
                const float contactAt = .62f;
                var contact = origin + new Vector3(.39f, 1.47f, .40f);
                var arrival = new Vector3(-.35f, -.28f, -5.2f);
                if (time < contactAt)
                {
                    Vector3 flight = contact + arrival * (time - contactAt);
                    float recognition = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .45f, time));
                    float reach = Mathf.SmoothStep(.15f, 1f, Mathf.InverseLerp(.29f, contactAt, time));
                    throwing.Receive(BallRadius, facing, arrival, flight, flight, recognition, reach);
                    MoveBall(flight);
                }
                else
                {
                    var received = new ReceivePose(contact, arrival, time - contactAt);
                    PresentReturn(surface, facing, time, .98f, 1.23f, BallGripContext.Carry, received);
                }
                return;
            }
            if (type == AthleteStudioCatalog.Motion.Keeper)
            {
                if (time < KeeperOutletStart)
                {
                    var defense = ReadDefensePreview();
                    float age = defense.Time - .52f;
                    Vector3 point = origin + new Vector3(defense.Side, .96f + Mathf.Lerp(.17f, 1.28f, defense.Height), .32f);
                    Vector3 incoming = new(.0f, defense.Index == 5 ? -2.8f : -.4f, -4.8f);
                    Vector3 outgoing = new(defense.Side * 1.1f, .3f, 2.6f);
                    Vector3 ballPoint = point + (age < 0f ? incoming : outgoing) * age;
                    inspectLeftHand = defense.Side < 0f;
                    throwing.Keeper(facing, ballPoint, point, defense.Amount, .65f, true, incoming, BallRadius, surface, time, true);
                    MoveBall(ballPoint);
                    return;
                }
                time -= KeeperOutletStart;
                const float secured = .59f;
                Vector3 floating = origin + new Vector3(.39f, surface - origin.y + .012f, .32f);
                if (time < secured)
                {
                    float reach = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.34f, secured, time));
                    throwing.ApproachSurfaceBall(BallRadius, facing, floating, reach, overBall: true);
                    MoveBall(floating);
                }
                else if (time < secured + .19f)
                {
                    throwing.Apply(BallRadius, surface, facing, facing, 0f, (time - secured) / .19f,
                        floating, ThrowMotion.None, 0f, 0f, context: BallGripContext.Water);
                    MoveBall(throwing.Grip(BallRadius));
                }
                else PresentReturn(surface, facing, time, 1.05f, 1.30f, BallGripContext.Water);
                return;
            }
            if (type == AthleteStudioCatalog.Motion.Block)
            {
                var defense = ReadDefensePreview();
                inspectLeftHand = defense.Index == 0;
                Vector3 point = origin + new Vector3(inspectLeftHand ? -.45f : .45f, 1.52f + defense.Height * .24f, .47f);
                throwing.Guard(facing, point, defense.Amount, inspectLeftHand, surface, time, defense.Height);
                MoveBall(point + facing * Mathf.Abs(defense.Time - .54f) * 2.35f);
                return;
            }
            if (type == AthleteStudioCatalog.Motion.Steal)
            {
                var defense = ReadDefensePreview();
                inspectLeftHand = defense.Index == 0;
                var target = origin + new Vector3(inspectLeftHand ? -.41f : .39f, 1.25f, .48f);
                throwing.ChallengeBall(facing, target, defense.Amount, inspectLeftHand, out _);
                MoveBall(target);
                return;
            }
            if (type == AthleteStudioCatalog.Motion.Fake)
            {
                float end = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(FakePreviewHold, Duration, time));
                float load = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / .17f)) * end;
                float lateral = .5f - .5f * Mathf.Cos(fakePreviewCycles * 2f * Mathf.PI);
                var pump = new PumpPose(load, lateral, fakePreview.Intensity * end, fakeTuning.Span(fakePreview.Intensity * end));
                throwing.Apply(BallRadius, surface, facing, facing, 0f, 1f, default, ThrowMotion.None,
                    0f, 0f, pump: pump);
                MoveBall(throwing.Grip(BallRadius));
                return;
            }
            if (type == AthleteStudioCatalog.Motion.Shoot)
            {
                PresentShot(surface, facing);
                return;
            }
            bool released = time >= release;
            var action = type == AthleteStudioCatalog.Motion.Pass ? ThrowMotion.CompactPass : ThrowMotion.Shot;
            var aim = type == AthleteStudioCatalog.Motion.Pass ? new Vector3(.50f, .1f, .87f).normalized : facing + Vector3.up * .19f;
            float start = action == ThrowMotion.CompactPass ? .58f : .52f;
            float loadWeight = action == ThrowMotion.CompactPass ? .3f :
                Mathf.SmoothStep(0f, .88f, Mathf.InverseLerp(.12f, start, time));
            float phase = Mathf.InverseLerp(start, release, time);
            float follow = released ? Mathf.Clamp01((time - release) / .23f) : 0;
            if (released && !ballLaunched)
            {
                throwing.Apply(BallRadius, surface, facing, aim, loadWeight, 1f, default,
                    action, 1f, 0f, supportFromBehind: true, limitUpperArmRoll: true);
                launchPoint = throwing.Grip(BallRadius);
                ballLaunched = true;
                MoveBall(launchPoint);
                return;
            }
            throwing.Apply(BallRadius, surface, facing, aim, loadWeight, 1f, default,
                time >= start ? action : ThrowMotion.None, phase, follow, supportFromBehind: true, limitUpperArmRoll: true);
            float air = time - release;
            MoveBall(released ? launchPoint + aim * air * 4f + Physics.gravity * (.5f * air * air) : throwing.Grip(BallRadius));
            if (released && ball != null) throwing.ClearReleasedBall(ball.transform.position, BallRadius, follow);
        }

        (int Index, float Time, float Side, float Height, float Amount) ReadDefensePreview()
        {
            int index = (int)(MotionTime / DefensePreviewInterval);
            float time = Mathf.Repeat(MotionTime, DefensePreviewInterval);
            float side = index switch { 1 or 3 => -.55f, 2 or 4 => .55f, 5 => .18f, _ => 0f };
            float height = move.motion == AthleteStudioCatalog.Motion.Keeper ? (index is 3 or 4 ? .13f : .92f) : index == 0 ? .26f : .92f;
            float load = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.14f, .49f, time));
            float release = Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(.55f, 1.06f, time));
            return (index, time, side, height, load * release);
        }

        void AdvanceFakePreview()
        {
            const float step = .02f;
            while (fakePreviewClock + step <= MotionTime)
            {
                fakePreviewClock += step;
                bool holding = fakePreviewClock <= FakePreviewHold;
                bool cycling = holding && fakePreviewClock > .17f;
                fakePreview.Advance(fakeTuning, step, fakePreviewStamina, holding, cycling);
                if (holding)
                    fakePreviewStamina = Mathf.Max(0f, fakePreviewStamina - fakeTuning.StaminaRate(fakePreview.Intensity) * step);
                if (cycling)
                    fakePreviewCycles = Mathf.Repeat(fakePreviewCycles + fakeTuning.Cadence(fakePreview.Intensity) *
                        step / SwimmerCombatActions.CycleSeconds, 1f);
            }
        }

        (int Index, float Time, float Start, float Release, float Effort, float Phase, float Elevation, float LegTime, float LegStrength) ReadShotPreview()
        {
            int index = Mathf.Min(3, (int)(MotionTime / ShotPreviewInterval));
            float time = MotionTime - index * ShotPreviewInterval;
            float effort = index switch { 0 => .10f, 1 => .53f, _ => .96f };
            float start = index == 0 ? .41f : .65f;
            float release = index == 0 ? .63f : .96f;
            float phase = Mathf.InverseLerp(start, release, time);
            float readiness = Mathf.SmoothStep(0f, effort, Mathf.InverseLerp(.19f, start, time));
            float rise = (.16f * readiness + Mathf.Lerp(.15f, .44f, effort) *
                Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.06f, .75f, phase))) *
                (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(release, release + .42f, time)));
            float legTime = time < start ? readiness * .12f : Mathf.Lerp(.11f, .33f, phase) + Mathf.Max(0f, time - release);
            return (index, time, start, release, effort, phase, rise, legTime, Mathf.Lerp(.29f, .92f, effort));
        }

        void PresentShot(float surface, Vector3 facing)
        {
            var action = ReadShotPreview();
            if (shotPreviewIndex != action.Index)
            {
                shotPreviewIndex = action.Index;
                ballLaunched = false;
            }
            ThrowMotion motion = action.Index switch { 0 => ThrowMotion.QuickShot, 3 => ThrowMotion.SurfaceShot, _ => ThrowMotion.Shot };
            float charge = Mathf.InverseLerp(.07f, action.Start, action.Time) * action.Effort;
            float low = action.Index == 3 ? ShotPresentation.SurfaceLoad(charge) : 0f;
            float load = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.20f, .92f, charge));
            var shot = new ShotPresentation(action.Time < action.Start ? charge : action.Effort, low);
            float air = action.Time - action.Release;
            float follow = Mathf.Clamp01(air / .28f);
            var aim = (facing + Vector3.up * .14f).normalized;
            bool firstRelease = air >= 0f && !ballLaunched;
            throwing.Apply(BallRadius, surface, facing, aim, load, 1f, default,
                action.Time < action.Start ? ThrowMotion.None : motion, action.Phase, firstRelease ? 0f : follow, shot: shot);
            if (firstRelease)
            {
                launchPoint = throwing.Grip(BallRadius);
                ballLaunched = true;
                MoveBall(launchPoint);
                return;
            }
            MoveBall(air > 0f ? launchPoint + aim * (air * 6f) + Physics.gravity * (.5f * air * air) : throwing.Grip(BallRadius));
            if (air > 0f && ball != null) throwing.ClearReleasedBall(ball.transform.position, BallRadius, follow);
        }

        void PresentReturn(float surface, Vector3 facing, float time, float driveAt, float releaseAt,
            BallGripContext context, ReceivePose received = default)
        {
            var aim = (facing + Vector3.up * .17f).normalized;
            float phase = Mathf.InverseLerp(driveAt, releaseAt, time);
            float air = time - releaseAt;
            if (phase >= 1f && !ballLaunched)
            {
                throwing.Apply(BallRadius, surface, facing, aim, 0f, 1f, default,
                    ThrowMotion.CompactPass, 1f, 0f, context: context, receive: received);
                launchPoint = throwing.Grip(BallRadius);
                ballLaunched = true;
                MoveBall(launchPoint);
                return;
            }
            throwing.Apply(BallRadius, surface, facing, aim, 0f, 1f, default,
                time < driveAt ? ThrowMotion.None : ThrowMotion.CompactPass, phase,
                Mathf.Clamp01(air / .22f), context: context, receive: received);
            MoveBall(air > 0f ? launchPoint + aim * (air * 6f) + Physics.gravity * (.5f * air * air) : throwing.Grip(BallRadius));
            if (air > 0f && ball != null) throwing.ClearReleasedBall(ball.transform.position, BallRadius, air / .22f);
        }

        void MoveBall(Vector3 position)
        {
            if (ball != null) ball.transform.position = position;
        }

        void UpdateTarget()
        {
            var area = display.rectTransform.rect.size;
            float aspect = Mathf.Clamp(area.x / Mathf.Max(1f, area.y), .45f, 2.6f);
            int width = Mathf.RoundToInt(640 * aspect / 8f) * 8;
            if (target != null && target.width == width) return;
            ReleaseTarget();
            target = new RenderTexture(width, 640, 24) { name = "Athlete Studio Preview" };
            target.Create();
            lens.targetTexture = target;
            lens.aspect = aspect;
            display.texture = target;
        }

        GameObject Child(string objectName)
        {
            var child = new GameObject(objectName) { layer = PreviewLayer };
            child.transform.SetParent(stage.transform, false);
            return child;
        }

        void MakeLight(string label, Vector3 position, float power, Color tint)
        {
            var light = Child(label).AddComponent<Light>();
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.cullingMask = 1 << PreviewLayer;
            light.range = 8f;
            light.intensity = power;
            light.color = tint;
        }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left && pointers.Count < 2) pointers[e.pointerId] = e.position;
        }
        public void OnPointerUp(PointerEventData e) => pointers.Remove(e.pointerId);
        public void OnDrag(PointerEventData e)
        {
            if (!pointers.TryGetValue(e.pointerId, out var last)) return;
            if (pointers.Count == 2)
            {
                Vector2 other = default;
                foreach (var pair in pointers)
                    if (pair.Key != e.pointerId) other = pair.Value;
                Zoom((Vector2.Distance(last, other) - Vector2.Distance(e.position, other)) * .006f);
            }
            else
            {
                var delta = e.position - last;
                yaw = Mathf.Repeat(yaw - delta.x * .38f, 360f);
                pitch = Mathf.Clamp(pitch + delta.y * .31f, -55f, 55f);
            }
            pointers[e.pointerId] = e.position;
        }
        public void OnScroll(PointerEventData e) => Zoom(-Mathf.Clamp(e.scrollDelta.y, -3f, 3f) * .12f);

        void ReleaseTarget()
        {
            if (target == null) return;
            if (lens != null) lens.targetTexture = null;
            if (display != null) display.texture = null;
            target.Release();
            Destroy(target);
            target = null;
        }

        void OnDisable()
        {
            pointers.Clear();
            if (graph.IsValid()) graph.Destroy();
            ReleaseTarget();
            if (stage != null) { stage.SetActive(false); Destroy(stage); }
            stage = null;
        }
    }
}

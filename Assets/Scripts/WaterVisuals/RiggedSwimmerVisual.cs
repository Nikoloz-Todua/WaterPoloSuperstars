using UnityEngine;
using UnityEngine.InputSystem;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>In-place Humanoid presentation. Never moves the motor, releases a ball or decides a save.</summary>
    [DefaultExecutionOrder(180), RequireComponent(typeof(Animator))]
    public sealed class RiggedSwimmerVisual : MonoBehaviour
    {
        public SwimmerIdentity identity;
        public SwimmerMotor motor;
        public BallController ball;
        public PrototypeMatch match;
        public PoolBounds pool;
        public Transform alignmentRoot;
        public WaterInteractionEffects water;
        [Tooltip("Isolated laboratory only: 0 tread, 1 swim, 2 sprint, 3 possession, 4 pass, 5 shoot, 6 block, 7 save.")]
        [Range(0,7)] public int previewState;
        [Min(.02f)] public float idleRippleInterval=2.4f, strokeCooldown=.32f;
        public float headHeight=.26f;
        [Tooltip("Use the lower visual waterline authored for the Milestone 28 pose set.")]
        public bool useAuthoredWaterline;
        public AnimationClip deckWalk;
        [SerializeField] bool rearLoadedGrip;
        [SerializeField] bool pilotSwimHands;

        public void UseRearLoadedGrip(bool enabled) => rearLoadedGrip = enabled;
        public void UsePilotSwimPose(bool enabled)
        {
            pilotSwimHands = enabled;
            if (!enabled) swimHands = null;
            else if (animator != null) swimHands ??= new AthleteSwimHands(animator, fittedStroke && fittedStroke.AnatomicalWrist);
        }

        AthleteSwimHands swimHands;
        AthleteHandPresentation digits;
        float sprintVisualBlend;
        Animator animator;
        SwimmerStamina stamina;
        PrototypeGoalkeeper keeper;
        PrototypeTeamTactics tactics;
        PrototypeSwimmerAI swimmerAI;
        ShotCharge charge;
        SwimmerCombatActions combat;
        Transform head,leftHand,rightHand,leftFoot,rightFoot;
        ProneFlutterPose flutter;
        AthleteLegPresentation fittedLegs;
        AthleteStrokePresentation fittedStroke;
        Vector3 lastLeft,lastRight;
        float idleAt,leftAt,rightAt,bubbleAt;
        int previousPreview=-1,saveAttempts;
        BallController.PassReception reception;
        float receiveWeight, scoopWeight;
        Vector3 scoopPoint;
        Quaternion restAlignment;
        float throwAt, throwTurn;
        WaterPoloThrowPose evaluatedPose;
        ThrowMotion followMotion;
        Vector3 openingFlickPoint, openingFlickDirection;
        float openingFlickUntil;
        ShotPresentation followShot;
        Vector3 followAim;
        float followAt, loadedWeight, carryWeight;
        Vector3 saveContact, saveIncoming, blockTarget;
        float saveWeight, blockWeight, receiveRise;
        DefensiveHand fieldHand, previousFieldHand;
        float blockArm, blockThreat, blockRise;
        bool blockLeft, fieldContactLeft;
        float keeperRise, keeperReadiness;
        bool keeperShot, keeperSplash;
        float shotLift, shootingLean;
        float lastShotStrength;
        bool shootingSplash;
        const float FollowSeconds = .22f;
        static readonly int Move=Animator.StringToHash("Move"),Hold=Animator.StringToHash("Hold"),Block=Animator.StringToHash("Block");
        public Animator Animator=>animator;
        public Transform LeftHand=>leftHand;
        public Transform RightHand=>rightHand;
        public Transform LeftFoot=>leftFoot;
        public Transform RightFoot=>rightFoot;
        public bool SupportsEvaluatedGrip => isActiveAndEnabled && evaluatedPose != null && evaluatedPose.Ready;
        internal bool UsesHandFit => SupportsEvaluatedGrip && evaluatedPose.UsesHandCalibration;
        public Vector3 EvaluatedBallGrip => SupportsEvaluatedGrip && ball != null
            ? evaluatedPose.Grip(ball.Radius) : transform.position;
        public Vector3 EvaluatedPalm => SupportsEvaluatedGrip ? evaluatedPose.ContactPalmPosition : transform.position;
        public Vector3 EvaluatedPalmNormal => SupportsEvaluatedGrip ? evaluatedPose.PalmDirection : Vector3.zero;
        internal void BeginOpeningFlick(Vector3 contact, Vector3 direction)
        {
            openingFlickPoint = contact;
            openingFlickDirection = direction;
            openingFlickUntil = Time.time + .18f;
        }
        internal Vector3 UpperTorso => SupportsEvaluatedGrip ? evaluatedPose.UpperTorso : HeadPosition - Vector3.up * .25f;
        internal bool TryReadFieldContact(out DefensiveHand current, out DefensiveHand previous)
        {
            current = fieldHand;
            previous = previousFieldHand;
            return SupportsEvaluatedGrip && identity.IsFieldPlayer && current.Weight >= .40f;
        }
        public float ReceivingHandWeight => receiveWeight;
        internal bool CanReachDryCatch(Vector3 contact, Vector3 velocity)
        {
            if (!SupportsEvaluatedGrip) return false;
            var root = identity.transform;
            var toRendered = root.rotation * Quaternion.Inverse(Quaternion.LookRotation(motor.Facing));
            return evaluatedPose.CanReceive(root.position + toRendered * (contact - motor.Position),
                root.forward, toRendered * velocity, ball.Radius);
        }
        internal bool CanReachSurfaceBall(Vector3 point, float margin = 0f)
        {
            if (!UsesHandFit) return true;
            // Test the current physics pose with the last evaluated anatomy in root space.
            // This removes the positional and yaw lag of the interpolated Rigidbody.
            var root = identity.transform;
            var facing = motor.Facing;
            var physicsRotation = Quaternion.LookRotation(facing);
            var toRendered = root.rotation * Quaternion.Inverse(physicsRotation);
            var renderedPoint = root.position + toRendered * (point - motor.Position);
            return evaluatedPose.CanScoop(renderedPoint, root.forward, root.position, ball.Radius, keeper != null, margin);
        }
        public Vector3 HeadPosition => head != null ? head.position : transform.position;
        public int StrokeEmissions { get; private set; }
        public int ReleaseAnimations { get; private set; }
        public int SaveAnimations { get; private set; }
        public float Locomotion { get; private set; }
        internal bool TryReadWaveShoulders(out AthleteStrokePresentation.SwimWaveShoulders joints)
        {
            joints = default;
            return fittedStroke != null && fittedStroke.TryReadWaveShoulders(out joints);
        }
        internal bool WaterThrowAction => identity != null && ball != null &&
            (followMotion != ThrowMotion.None || ball.ControlsEvaluatedGrip(identity.Interaction) &&
                (ball.HasPendingThrow || charge != null && charge.IsCharging || combat != null && combat.Pump.Load > .08f));
        public bool Preview=>identity==null;
        public float PreviewPlaybackSpeed { get; set; } = 1f;
        public string AppearanceId { get; private set; } = AthleteLibrary.Baseline;
        internal bool LibraryRoster { get; private set; }
        string openingAppearance;

        internal void SetOccupant(string key)
        {
            if (LibraryRoster) Wear(key == null ? openingAppearance : AthleteLibrary.Current.ForKey(key));
        }

        internal void Wear(string id)
        {
            var library = AthleteLibrary.Current;
            if (!library || AppearanceId == id) return;
            var template = library.Resolve(library.IndexOf(id));
            if (template == library.fallback) id = AthleteLibrary.Baseline;
            if (id == AppearanceId) return;
            var actor = GetComponent<Animator>();
            AthleteLibrary.CopySurface(template.transform, transform, true);
            actor.avatar = template.GetComponent<Animator>().avatar;
            if (actor.isActiveAndEnabled) actor.Rebind();
            GetComponent<AthleteHandPresentation>().UseFit(template.GetComponent<AthleteHandPresentation>());
            template.GetComponent<AthletePoseCorrectives>().CopyFitTo(GetComponent<AthletePoseCorrectives>());
            var legs = GetComponent<AthleteLegPresentation>();
            legs.Configure(legs.Body);
            GetComponent<AthleteStudioKit>().RefreshFit();
            AppearanceId = id;
            if (animator && isActiveAndEnabled) BindRig();
        }

        void Awake()
        {
            if(alignmentRoot!=null)restAlignment=alignmentRoot.localRotation;
            if (identity && match && !match.IsPractice && TryGetComponent<AthleteStudioKit>(out _) &&
                gameObject.scene.name == Hub.HubApplication.Match && Hub.HubApplication.Instance && AthleteLibrary.Current)
            {
                LibraryRoster = AthleteLibrary.Current.developmentRoster && (Application.isEditor || Debug.isDebugBuild);
                openingAppearance = AthleteLibrary.Current.Starter(identity);
                Wear(openingAppearance);
            }
            BindRig();
        }

        void BindRig()
        {
            animator=GetComponent<Animator>();animator.applyRootMotion=false;
            // Animator must tick while offscreen too: alignment and hand-entry sampling share its bones.
            animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            if (TryGetComponent(out fittedStroke)) fittedStroke.Bind(animator);
            TryGetComponent(out digits);
            if (pilotSwimHands) swimHands = new AthleteSwimHands(animator, fittedStroke && fittedStroke.AnatomicalWrist);
            head=animator.GetBoneTransform(HumanBodyBones.Head);
            leftHand=animator.GetBoneTransform(HumanBodyBones.LeftHand);rightHand=animator.GetBoneTransform(HumanBodyBones.RightHand);
            leftFoot=animator.GetBoneTransform(HumanBodyBones.LeftFoot);rightFoot=animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (useAuthoredWaterline && !TryGetComponent(out fittedLegs)) flutter = new ProneFlutterPose(animator, transform);
            if(identity!=null)
            {
                if (TryGetComponent<AthleteStudioKit>(out var kit)) kit.BindMatch(identity);
                stamina=identity.GetComponent<SwimmerStamina>();keeper=identity.GetComponent<PrototypeGoalkeeper>();
                swimmerAI = identity.GetComponent<PrototypeSwimmerAI>();
                tactics = swimmerAI?.TacticalTeam;
                charge=identity.GetComponent<ShotCharge>();
                combat=identity.GetComponent<SwimmerCombatActions>();
                TryGetComponent<AthleteHandPresentation>(out var handPresentation);
                evaluatedPose = new WaterPoloThrowPose(animator, identity.transform.forward, handPresentation?.RightBallGrip,
                    handPresentation?.LeftBallGrip);
            }
            idleAt=(identity!=null?identity.CapNumber*.173f:.7f);
            if(keeper!=null)saveAttempts=keeper.SaveAttempts;
        }
        void OnEnable(){if(ball!=null)ball.Released+=Released;}
        void OnDisable(){if(ball!=null)ball.Released-=Released;}
        void Released(SwimmerBallInteraction source,BallReleaseKind kind)
        {
            if(identity==null||source!=identity.Interaction||kind==BallReleaseKind.Drop)return;
            if (!ball.IsEvaluatedRelease)
            {
                Vector3 direction=Vector3.ProjectOnPlane(ball.Velocity,Vector3.up);
                throwTurn=Mathf.Clamp(Vector3.SignedAngle(motor.Facing,direction,Vector3.up),-37f,37f);
                throwAt=Time.time+.26f;
                animator.SetTrigger(kind==BallReleaseKind.Pass||kind==BallReleaseKind.Lob?"Pass":"Shoot");
            }
            ReleaseAnimations++;
            if(water!=null && !water.UsesContactSampling)water.EmitAthleteSurface(source.transform.position,.48f,true);
        }
        void Update()
        {
            bool paused = match != null && (match.IsPaused || match.IsPreMatchPresentation ||
                match.GoalPresentationActive && match.GoalPresentation.Phase != GoalPresentationPhase.Celebration && !SettlingKeeper);
            animator.speed = paused ? 0f : Preview ? PreviewPlaybackSpeed
                : motor.IsRetreating ? Mathf.Lerp(1f, 1.28f, motor.Velocity.magnitude / 4f) : 1f;
            if(paused)return;
            bool evaluatedHold = false;
            if(Preview)
            {
                var k=Keyboard.current;
                if(k!=null)for(int i=0;i<8;i++)if(k[(Key)((int)Key.Digit1+i)].wasPressedThisFrame)previewState=i;
                Locomotion=previewState==1?1:previewState==2?2:0;
                animator.SetBool(Hold,previewState==3);animator.SetBool(Block,previewState==6);
                if(previousPreview!=previewState){if(previewState==4)animator.SetTrigger("Pass");if(previewState==5)animator.SetTrigger("Shoot");if(previewState==7)animator.SetTrigger("Save");previousPreview=previewState;}
            }
            else
            {
                float speed=motor.Velocity.magnitude;
                Locomotion=identity.EligibleForPlay || identity.ActiveExclusion != null || identity.Exchanging ? Mathf.Clamp01(speed/2.8f) : 0f;
                if (identity.ActiveExclusion != null || identity.Exchanging)
                    Locomotion = Mathf.Max(Locomotion, motor.ExclusionSubmergence);
                if (pilotSwimHands)
                {
                    float sprint = stamina != null && stamina.IsSprinting ? 1f : 0f;
                    sprintVisualBlend = Mathf.MoveTowards(sprintVisualBlend, sprint, Time.deltaTime * 5.5f);
                    Locomotion += sprintVisualBlend * Mathf.Clamp01((speed - 3f) / 2.5f);
                }
                else if(stamina!=null&&stamina.IsSprinting&&speed>3)Locomotion=1+Mathf.Clamp01((speed-3)/2.5f);
                BallController.PassReception nextReception = default;
                bool reading = identity.IsFieldPlayer &&
                    ball.TryReadReception(identity, out nextReception, includeInterception: true);
                float presentation = 0f;
                if (reading)
                {
                    reception = nextReception;
                    float facing = Vector3.Dot(motor.RenderedFacing, reception.Facing);
                    float alignment = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.28f, .48f, facing));
                    float timeWeight = reception.Airborne ? Mathf.Lerp(.62f, 1f, 1f - Mathf.InverseLerp(.08f, .55f, reception.Seconds)) : .64f;
                    if (motor.HasManualSwim) timeWeight *= .78f;
                    presentation = timeWeight * alignment;
                    if (reception.Committed && !motor.HasManualSwim)
                        Locomotion = Mathf.Min(Locomotion, .16f + .22f * (1f - alignment));
                }
                receiveWeight = Mathf.MoveTowards(receiveWeight, presentation, Time.deltaTime * (reading ? 7f : 9f));
                evaluatedHold = ball.ControlsEvaluatedGrip(identity.Interaction);
                if (evaluatedHold || followMotion != ThrowMotion.None || motor.IsRetreating)
                    Locomotion = Mathf.Min(Locomotion, .08f);
                if (motor.CenterContact.Weight > .02f)
                    Locomotion = Mathf.Lerp(Locomotion, .08f, motor.CenterContact.Weight);
                if (blockWeight > .08f)
                    Locomotion = Mathf.Min(Locomotion, Mathf.Lerp(.7f, .13f, blockWeight));
                if (combat != null && combat.ReachingForBall)
                    Locomotion = Mathf.Min(Locomotion, Mathf.Lerp(Locomotion, .22f, combat.ReachPose(out _)));
                if (identity.EligibleForPlay && ball.ProfessionalThrows && keeper != null &&
                    !keeper.PursuingLooseBall && (keeper.AtStation || keeper.Recovering))
                    Locomotion = Mathf.Min(Locomotion, .12f);
                animator.SetBool(Hold,!evaluatedHold &&
                    ((identity.Interaction.HasBall && !ball.IsDribbling)||(charge!=null&&charge.IsCharging)));
                animator.SetBool(Block, keeper != null && !keeper.UsesAnimatedHands && keeper.ThreateningShot);
                if (keeper != null && keeper.SaveAttempts != saveAttempts)
                {
                    saveAttempts = keeper.SaveAttempts;
                    if (!keeper.UsesAnimatedHands) animator.SetTrigger("Save");
                    SaveAnimations++;
                }
            }
            animator.SetFloat(Move,Locomotion,evaluatedHold ? .042f : .16f,Time.deltaTime);
            // Empty override states retain their last sampled muscles with write-defaults off.
            // Fade the entire action layer out so the locomotion stroke owns free arms again.
            bool action=receiveWeight > .005f && (!ball.ProfessionalThrows || !SupportsEvaluatedGrip) ||
                animator.GetBool(Hold)||animator.GetBool(Block)||animator.IsInTransition(1)||!animator.GetCurrentAnimatorStateInfo(1).IsName("Free arms");
            animator.SetLayerWeight(1,Mathf.MoveTowards(animator.GetLayerWeight(1),action?1:0,Time.deltaTime*8));
        }
        void LateUpdate()
        {
            if (head == null || alignmentRoot == null || match != null && (match.IsPaused ||
                match.IsPreMatchPresentation || match.GoalPresentationActive &&
                match.GoalPresentation.Phase != GoalPresentationPhase.Celebration && !SettlingKeeper)) return;
            float surface=pool!=null?pool.Waterline:0;
            float turn=Mathf.SmoothStep(0,1,Mathf.Clamp01((throwAt-Time.time)*5f));
            alignmentRoot.localRotation=restAlignment*Quaternion.Euler(0f,throwTurn*turn,0f);
            // Outside the animated hierarchy: correct the mesh waterline, never the swimmer root.
            float now=match!=null?match.PresentationTime:Time.time;
            GoalReaction reaction = default;
            bool reacting = match != null && match.GoalPresentation != null &&
                match.GoalPresentation.TryReadReaction(identity, out reaction);
            float elevation = headHeight;
            float shotTime = -1f;
            float shotStrength = 0f;
            float fakeSupport = 0f;
            if (ball != null && ball.ProfessionalThrows && identity != null)
                UpdateDefensivePresentation();
            if (useAuthoredWaterline)
            {
                float moving = Mathf.Clamp01(animator.GetFloat(Move));
                float support = Mathf.Max(turn, animator.GetBool(Block) ? animator.GetLayerWeight(1) : 0f);
                bool professional = ball != null && ball.ProfessionalThrows;
                if (professional && ball.ControlsEvaluatedGrip(identity.Interaction))
                    support = Mathf.Max(support, Mathf.Max(loadedWeight * .66f, ball.HasPendingThrow ? .9f : 0f));
                elevation = Mathf.Lerp(.15f, professional ? .087f : .12f, moving) + (professional ? .048f : .038f) * support +
                    Mathf.Sin(now * 5.4f) * Mathf.Lerp(.009f, .003f, moving);
                if (fittedStroke != null && (Preview || professional && FreeSwimHands()))
                    elevation -= fittedStroke.WaterlineDrop(moving);
                if (!Preview && professional && fittedStroke != null && FreeSwimHands() && water != null && water.UsesContactSampling)
                    elevation -= .028f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.44f, .91f, moving));
                elevation += keeperRise + blockRise + reaction.Lift + motor.CenterContact.Weight * .042f;
                float high = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(surface + .55f, surface + .79f, reception.Point.y));
                float receiveTarget = professional ? receiveWeight * Mathf.Lerp(.055f, .41f, high) : 0f;
                receiveRise = Mathf.MoveTowards(receiveRise, receiveTarget, (receiveTarget > receiveRise ? 2.3f : 1.65f) * Time.deltaTime);
                elevation += receiveRise;
                float rise = 0f;
                float phase = 0f;
                bool hasGrip = professional && ball.ControlsEvaluatedGrip(identity.Interaction);
                if (hasGrip)
                {
                    rise = ball.ShotRise(identity.Interaction, out shootingLean, out phase);
                    PumpPose pump = ball.HasPendingThrow ? ball.ThrowPump : combat != null ? combat.Pump : default;
                    rise = Mathf.Max(rise, pump.Lift * (1f - phase));
                    fakeSupport = pump.Load * pump.Intensity * (1f - phase) * .53f;
                    if (charge != null && charge.IsCharging && match.IsPlaying)
                    {
                        var shot = charge.Presentation;
                        float readiness = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.24f, .92f, shot.Effort));
                        rise += .18f * readiness * (1f - shot.LowLoad);
                        elevation -= .027f * shot.LowLoad;
                        shotTime = readiness * .128f;
                        shotStrength = readiness * .72f;
                    }
                    var queued = ball.ReadQueuedShot();
                    if (queued.Active && phase > 0f)
                    {
                        shotTime = Mathf.Lerp(.11f, .33f, phase);
                        shotStrength = Mathf.Lerp(.35f, .95f, queued.Effort);
                        lastShotStrength = shotStrength;
                    }
                }
                else if (followMotion is ThrowMotion.QuickShot or ThrowMotion.Shot or ThrowMotion.SurfaceShot)
                {
                    shotTime = .33f + Time.time - followAt;
                    shotStrength = lastShotStrength;
                }
                float before = shotLift;
                shotLift = Mathf.MoveTowards(shotLift, rise, Time.deltaTime * (rise > shotLift ? 6.2f : 2.35f));
                elevation += shotLift;
                if (rise > .13f && phase >= .48f && !shootingSplash)
                {
                    shootingSplash = true;
                    if (water != null && !water.UsesContactSampling) water.EmitAthleteSurface(motor.Position - transform.forward * .18f,
                        Mathf.Lerp(.48f, .90f, Mathf.InverseLerp(.16f, .54f, rise)), true);
                }
                if (shootingSplash && before > .09f && shotLift <= .09f && rise <= .06f)
                {
                    shootingSplash = false;
                    if (water != null && !water.UsesContactSampling) water.EmitAthleteSurface(motor.Position, .34f, true);
                }
            }
            if (identity != null) elevation = Mathf.Lerp(elevation, -.34f, motor.ExclusionSubmergence);
            Vector3 p=alignmentRoot.position;p.y+=surface+elevation-head.position.y;alignmentRoot.position=p;
            if (useAuthoredWaterline)
            {
                Vector3 facing = identity != null ? identity.transform.forward : alignmentRoot.forward;
                float press = shotLift > .08f ? Mathf.InverseLerp(.08f, .48f, shotLift) * .72f
                    : blockWeight > .40f ? blockWeight * .27f
                    : reaction.Lift > .09f ? Mathf.InverseLerp(.09f, .33f, reaction.Lift) * .64f
                    : keeperShot && keeperRise > .11f ? Mathf.InverseLerp(.11f, .43f, keeperRise) * .80f : 0f;
                float movement = animator.GetFloat(Move);
                float phase = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
                if (fittedLegs != null)
                {
                    float throwPress = Mathf.InverseLerp(.08f, .48f, shotLift) * .72f;
                    float support = Mathf.Max(fakeSupport,
                        Mathf.Max(blockWeight * .75f, Mathf.Max(keeperReadiness * .30f, saveWeight * .66f)));
                    float boost = Mathf.Max(Mathf.InverseLerp(.04f, .19f, blockRise) * .75f,
                        Mathf.Max(keeperShot ? Mathf.InverseLerp(.055f, .32f, keeperRise) : 0f,
                            Mathf.InverseLerp(.09f, .33f, reaction.Lift) * .85f));
                    fittedLegs.ApplyLive(facing, movement, phase, throwPress, support, boost, Time.deltaTime, shotTime, shotStrength);
                }
                else if (press > 0f)
                    flutter?.PressWater(facing, press);
                else
                    flutter?.Apply(facing, movement, phase);
            }
            if (ball != null && ball.ProfessionalThrows && SupportsEvaluatedGrip)
            {
                evaluatedPose.ResetContactCorrection();
                FinishEvaluatedPose();
                if (reacting && !SettlingKeeper)
                    evaluatedPose.ReactToGoal(motor.RenderedFacing, reaction);
            }
            if (swimHands != null && !reacting && (Preview || FreeSwimHands()))
            {
                float stroke = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.38f, .91f, animator.GetFloat(Move)));
                Vector3 forward = Preview ? alignmentRoot.forward : motor.RenderedFacing;
                fittedStroke?.ApplyTread(forward, 1f - stroke);
                fittedStroke?.ApplySwimGirdle(forward, stroke, Mathf.Clamp01(animator.GetFloat(Move) - 1f));
                if (stroke > .001f) digits?.ApplyDigits(AthleteHandPresentation.Pose.Stroke, stroke);
                swimHands.Apply(stroke);
                if (!Preview && water != null && water.UsesContactSampling)
                    fittedStroke?.CoverSwimShoulders(forward, stroke, water);
            }
            if(water!=null && !water.UsesContactSampling && (identity==null||identity.EligibleForPlay))
            {
                float speed=Preview?Locomotion*2.5f:motor.Velocity.magnitude;
                if(speed<.3f&&now>=idleAt){water.EmitAthleteSurface(alignmentRoot.position,.10f,false);idleAt=now+idleRippleInterval;}
                if(speed>.3f)
                {
                    Entry(leftHand,lastLeft,ref leftAt,surface,now,speed);
                    Entry(rightHand,lastRight,ref rightAt,surface,now,speed);
                    if(now>=bubbleAt){water.EmitAthleteBubbles(leftFoot.position,speed);water.EmitAthleteBubbles(rightFoot.position,speed);bubbleAt=now+(Locomotion>1?.28f:.5f);}
                }
            }
            lastLeft=leftHand.position;lastRight=rightHand.position;
        }

        bool FreeSwimHands() => identity.EligibleForPlay && !ball.ControlsEvaluatedGrip(identity.Interaction) &&
            receiveWeight < .005f && scoopWeight < .005f && followMotion == ThrowMotion.None && blockWeight < .01f && saveWeight < .01f &&
            motor.CenterContact.Weight < .01f && !(combat != null && combat.ReachingForBall) &&
            animator.GetLayerWeight(1) < .01f;

        void FinishEvaluatedPose()
        {
            previousFieldHand = fieldHand;
            fieldHand = default;
            Vector3 forward = motor.RenderedFacing;
            bool active = match == null || match.CanSwim || match.Rules != null && match.Rules.OrdinaryFreeThrow;
            if (ball.ControlsEvaluatedGrip(identity.Interaction))
            {
                scoopWeight = 0f;
                followMotion = ThrowMotion.None;
                ThrowMotion motion = ball.GetThrowMotion(out float phase, out Vector3 queuedAim);
                bool protectedCarry = active && motor.UsesProtectedCarry;
                float readiness = charge != null && charge.IsCharging
                    ? evaluatedPose.UsesHandCalibration ? Mathf.SmoothStep(.30f, 1f, charge.NormalizedCharge) : 1f
                    : protectedCarry ? 0f :
                    motor.IsRetreating ? .72f : 0f;
                // The queued standard throw starts from the wind-up already visible at button release.
                if (motion is not (ThrowMotion.Shot or ThrowMotion.SurfaceShot))
                    loadedWeight = Mathf.MoveTowards(loadedWeight, readiness, Time.deltaTime * 10f);
                float carry = protectedCarry ? 0f : motor.IsRetreating ? .55f :
                    Mathf.InverseLerp(.42f, 1.65f, motor.Velocity.magnitude) * .64f;
                carryWeight = Mathf.MoveTowards(carryWeight, carry, Time.deltaTime * 5f);
                float gather = ball.GetGatherProgress(out Vector3 gatheringAt, out Vector3 arrival);
                bool restart = ball.ControlsRestartGrip(identity.Interaction);
                BallGripContext context = restart ? BallGripContext.Restart :
                    keeper != null ? BallGripContext.Water : BallGripContext.Carry;
                Vector3 aim = motion != ThrowMotion.None ? queuedAim :
                    charge != null && charge.IsCharging && evaluatedPose.UsesHandCalibration ? motor.ControlAim : forward;
                PumpPose pump = ball.HasPendingThrow ? ball.ThrowPump : combat != null ? combat.Pump : default;
                if (pump.Load > .01f) aim = ball.HasPendingThrow ? queuedAim : motor.ControlAim;
                var shot = motion != ThrowMotion.None ? ball.ReadQueuedShot()
                    : match.IsPlaying && charge != null ? charge.Presentation : default;
                evaluatedPose.Apply(ball.Radius, ball.SurfaceHeight, forward, aim, loadedWeight,
                    gather, gatheringAt, motion, phase, 0f, carryWeight, arrival, shootingLean, pump,
                    rearLoadedGrip && keeper == null && (motion != ThrowMotion.None || charge != null && charge.IsCharging),
                    pilotSwimHands && keeper == null && pump.Load <= .01f &&
                    (motion is ThrowMotion.Shot or ThrowMotion.SurfaceShot or ThrowMotion.QuickShot || charge != null && charge.IsCharging),
                    context, ball.ReadReceivePose(), shot, protectedCarry ? motor.RenderedProtectedCarry : 0f);
                if (ball.CommitEvaluatedGrip(identity.Interaction, evaluatedPose.Grip(ball.Radius),
                    evaluatedPose.UsesHandCalibration ? rightHand.rotation : null, evaluatedPose.ReachesSurfaceBall))
                {
                    followMotion = motion;
                    followShot = shot;
                    followAim = aim;
                    followAt = Time.time;
                }
                return;
            }

            loadedWeight = 0f;
            carryWeight = 0f;
            if (followMotion != ThrowMotion.None)
            {
                float duration = followMotion is ThrowMotion.Shot or ThrowMotion.SurfaceShot ? .28f : FollowSeconds;
                float follow = (Time.time - followAt) / duration;
                if (active && follow < 1f)
                {
                    evaluatedPose.Apply(ball.Radius, ball.SurfaceHeight, forward, followAim, 0f, 1f,
                        default, followMotion, 1f, Mathf.Max(.001f, follow), lateralLean: shootingLean,
                        limitUpperArmRoll: pilotSwimHands && followMotion is ThrowMotion.Shot or ThrowMotion.SurfaceShot or ThrowMotion.QuickShot,
                        shot: followShot);
                    if (ball.Owner == null && ball.LastReleaser == identity.Interaction)
                        evaluatedPose.ClearReleasedBall(ball.transform.position, ball.Radius, follow);
                    return;
                }
                followMotion = ThrowMotion.None;
            }

            bool keeperStation = keeper != null &&
                (keeper.AtStation && !keeper.PursuingLooseBall && (!keeper.Stopped ||
                    match?.GoalPresentation?.Phase == GoalPresentationPhase.Celebration) || SettlingKeeper);
            if ((!active && !keeperStation) || !identity.EligibleForPlay)
            {
                scoopWeight = 0f;
                evaluatedPose.ResetFingers();
                return;
            }
            if (Time.time < openingFlickUntil)
            {
                float follow = Mathf.Clamp01((openingFlickUntil - Time.time) / .18f);
                Vector3 point = openingFlickPoint + openingFlickDirection * ((1f - follow) * .18f);
                if (CanReachSurfaceBall(point, .11f))
                {
                    evaluatedPose.ApproachSurfaceBall(ball.Radius, forward, point, follow, false);
                    return;
                }
            }
            Vector3 reachPoint = default;
            float reaching = combat != null ? combat.ReachPose(out reachPoint) : 0f;
            if (reaching > .005f && combat.ReachingForBall)
            {
                bool left = combat.UseLeftStealArm(evaluatedPose.BallOnLeft(reachPoint));
                Vector3 palm = evaluatedPose.ChallengeBall(forward, reachPoint, reaching, left, out Vector3 shoulder);
                combat.ResolveBallReach(palm, shoulder);
                return;
            }
            if (receiveWeight > .005f)
            {
                scoopWeight = 0f;
                float reach = reception.Airborne ? 1f - Mathf.InverseLerp(.08f, .30f, reception.Seconds) : 0f;
                float timing = 1f - Mathf.InverseLerp(.035f, .11f, reception.Seconds);
                float contact = reception.Airborne && reception.Committed
                    ? timing * Mathf.InverseLerp(.15f, .85f, Vector3.Dot(forward, reception.Facing)) : 0f;
                evaluatedPose.Receive(ball.Radius, forward, reception.Incoming, reception.Point,
                    reception.LookAt, Mathf.Lerp(receiveWeight, 1f, contact), reach);
                return;
            }
            if (active && TrySurfaceReach(forward))
            {
                evaluatedPose.ApproachSurfaceBall(ball.Radius, forward, scoopPoint, scoopWeight, keeper != null);
                return;
            }
            evaluatedPose.ResetFingers();
            if (keeperStation)
            {
                evaluatedPose.Keeper(forward, ball.transform.position, saveContact, saveWeight,
                    keeperReadiness, keeperShot, saveIncoming, ball.Radius, ball.SurfaceHeight, match.PresentationTime,
                    keeper.TwoHandSaveAllowed(saveContact), Vector3.Dot(motor.Velocity, Vector3.Cross(Vector3.up, forward)));
            }
            else if (blockWeight > 0f)
            {
                bool left = blockArm < 0f;
                if (left != fieldContactLeft) previousFieldHand = default;
                fieldContactLeft = left;
                fieldHand = evaluatedPose.Guard(forward, blockTarget, blockWeight * Mathf.Abs(blockArm),
                    left, ball.SurfaceHeight, match.PresentationTime, blockThreat);
            }
            else if (reaching > .005f)
            {
                evaluatedPose.Challenge(forward, reachPoint, reaching);
                combat.ResolveReach(evaluatedPose.PalmPosition, reachPoint);
            }
            else if (motor.CenterContact.Weight > .02f)
                evaluatedPose.BraceCenter(forward, motor.CenterContact, Time.time + identity.CapNumber * .17f);
            else if (swimmerAI != null && swimmerAI.TryObservePlay(out Vector3 tracking, out bool support))
            {
                Vector3 gaze = tracking - head.position;
                float swim = Mathf.InverseLerp(.12f, .7f, Locomotion);
                float visibility = Mathf.InverseLerp(-.22f, .36f, Vector3.Dot(forward, gaze.normalized));
                float glance = .5f + .5f * Mathf.Cos(Time.time * 2f + identity.CapNumber * .71f);
                float weight = Mathf.Lerp(support ? .87f : .53f, (.23f + .30f * glance) * visibility, swim);
                evaluatedPose.Look(forward, gaze, weight, Mathf.Lerp(55f, 42f, swim));
            }
            else if (!keeperStation && blockWeight <= 0f && Locomotion > .2f)
                evaluatedPose.Look(forward, forward + Vector3.down * .14f, Mathf.Clamp01(Locomotion) * .53f, 36f);
            ball.CommitEvaluatedDribble(identity.Interaction);
        }

        bool TrySurfaceReach(Vector3 facing)
        {
            float target = 0f;
            if (UsesHandFit && blockWeight < .01f && motor.CenterContact.Weight < .02f &&
                ball.CanPreviewSurfaceRecovery(identity) && ball.IsRecoveryCandidate(identity.Interaction))
            {
                Vector3 point = ball.PhysicsPosition;
                Vector3 gap = Vector3.ProjectOnPlane(point - motor.Position, Vector3.up);
                float distance = gap.magnitude;
                Vector3 lane = gap.normalized;
                float approach = Mathf.Max(Vector3.Dot(motor.Velocity, lane),
                    match != null && match.Selection.ActivePlayer == identity ? .55f : 0f);
                if (!CanReachSurfaceBall(point, .26f))
                {
                    scoopWeight = 0f;
                    return false;
                }
                target = Mathf.InverseLerp(1.48f, .94f, distance) *
                    Mathf.Lerp(.68f, 1f, Mathf.InverseLerp(0f, .72f, Vector3.Dot(facing, lane))) *
                    Mathf.InverseLerp(.03f, .55f, approach);
                if (target > .005f) scoopPoint = point;
            }
            scoopWeight = Mathf.MoveTowards(scoopWeight, target, Time.deltaTime * (target > scoopWeight ? 11f : 15f));
            return scoopWeight > .005f;
        }

        void UpdateDefensivePresentation()
        {
            bool manual = match != null && match.Selection.ActivePlayer == identity;
            if (keeper == null)
            {
                float demand = manual && combat != null ? combat.BlockPose(out blockTarget) :
                    tactics != null ? tactics.BlockPose(identity, out blockTarget) : 0f;
                bool stealing = combat != null && combat.ReachingForBall;
                if (demand > 0f && !stealing && identity.IsFieldPlayer)
                {
                    Vector3 forward = motor.RenderedFacing;
                    Vector3 across = Vector3.Cross(Vector3.up, forward);
                    Vector3 offset = Vector3.ProjectOnPlane(blockTarget - motor.Position, Vector3.up);
                    float side = Vector3.Dot(across, offset.normalized);
                    if (blockWeight <= 0f)
                    {
                        blockLeft = side < -.09f;
                        blockArm = blockLeft ? -1f : 1f;
                    }
                    else if (Mathf.Abs(side) > .27f)
                        blockLeft = side < 0f;
                    blockArm = Mathf.MoveTowards(blockArm, blockLeft ? -1f : 1f, 10f * Time.deltaTime);
                    Vector3 incoming = ball.Velocity;
                    bool incomingFlight = ball.Owner == null && ball.IsAirborne &&
                        Vector3.Dot(incoming, motor.Position - ball.PhysicsPosition) > 0f;
                    float blockHeight = Mathf.InverseLerp(ball.SurfaceHeight + .32f, ball.SurfaceHeight + .85f, blockTarget.y);
                    float reach = incomingFlight ? Mathf.InverseLerp(3.7f, .5f, offset.magnitude) : .29f;
                    blockThreat = Mathf.MoveTowards(blockThreat, blockHeight * reach, Time.deltaTime * 7f);
                    blockWeight = demand;
                }
                else
                {
                    blockWeight = 0f;
                    blockThreat = 0f;
                }
                float blockLift = blockWeight * Mathf.Lerp(.044f, .21f, blockThreat);
                blockRise = Mathf.MoveTowards(blockRise, blockLift, Time.deltaTime * (blockLift > blockRise ? 3.8f : 1.20f));
                return;
            }
            float drive = 0f;
            if (keeper.TryGetSavePresentation(out Vector3 contact, out float weight, out bool shot))
            {
                saveContact = saveWeight < .02f ? contact : Vector3.Lerp(saveContact, contact,
                    1f - Mathf.Exp(-30f * Time.deltaTime));
                drive = weight;
                keeperShot = shot;
                if (!keeper.Recovering) saveIncoming = ball.Velocity;
            }
            if (drive <= 0f && saveWeight < .01f) keeperShot = false;
            saveWeight = Mathf.MoveTowards(saveWeight, drive, Time.deltaTime * (drive > saveWeight ? 15f : 4.5f));
            keeperReadiness = Mathf.MoveTowards(keeperReadiness, keeper.Readiness, Time.deltaTime * 4f);
            float high = Mathf.InverseLerp(ball.SurfaceHeight + .26f, ball.SurfaceHeight + 1.25f, saveContact.y);
            float rise = saveWeight * (keeperShot ? Mathf.Lerp(.08f, .46f, high) : Mathf.Lerp(.02f, .13f, high));
            keeperRise = Mathf.MoveTowards(keeperRise, rise, Time.deltaTime * (rise > keeperRise ? 8.5f : 1.85f));
            if (!keeperSplash && keeperShot && keeperRise > .25f)
            {
                keeperSplash = true;
                water?.EmitAthleteSurface(motor.Position, .56f, true);
            }
            else if (keeperSplash && keeperRise < .08f)
            {
                keeperSplash = false;
                water?.EmitAthleteSurface(motor.Position, .28f, true);
            }
        }

        internal bool TryReadKeeperPalms(out Vector3 left, out Vector3 right)
        {
            left = right = default;
            return SupportsEvaluatedGrip && evaluatedPose.TryKeeperPalms(out left, out right);
        }

        internal DefensiveHand ReadKeeperContact(bool left) => SupportsEvaluatedGrip && saveWeight > .005f
            ? evaluatedPose.KeeperContact(left) : default;

        private bool SettlingKeeper => keeper != null && (saveWeight > 0f || keeperRise > 0f);

        void OnDrawGizmosSelected()
        {
            if (!Application.isPlaying || !SupportsEvaluatedGrip || !ball.ProfessionalThrows) return;
            Vector3 grip = EvaluatedBallGrip;
            Gizmos.color = new Color(.28f, .91f, 1f);
            Gizmos.DrawLine(rightHand.position, grip);
            Gizmos.DrawWireSphere(grip, ball.Radius);
            if (pool == null) return;
            Vector3 waterline = new Vector3(grip.x, pool.Waterline, grip.z);
            Gizmos.DrawLine(waterline - Vector3.right * .5f, waterline + Vector3.right * .5f);
        }
        void Entry(Transform hand,Vector3 last,ref float at,float surface,float now,float speed)
        {
            if(last.y>=surface&&hand.position.y<surface&&now>=at)
            {
                water.EmitAthleteSurface(hand.position,Locomotion>1?.34f:.22f,true);
                water.EmitAthleteBubbles(hand.position,speed);at=now+strokeCooldown;StrokeEmissions++;
            }
        }
        void OnAnimatorIK(int layer)
        {
            if(layer!=1||identity==null||ball==null)return;
            if (ball.ControlsEvaluatedGrip(identity.Interaction) || followMotion != ThrowMotion.None ||
                (ball.ProfessionalThrows && receiveWeight > .005f && SupportsEvaluatedGrip))
            {
                animator.SetIKPositionWeight(AvatarIKGoal.RightHand, 0f);
                return;
            }
            bool holding=identity.Interaction.HasBall && (!ball.IsDribbling || (charge != null && charge.IsCharging));
            if (!holding && receiveWeight <= .005f) { animator.SetIKPositionWeight(AvatarIKGoal.RightHand,0); return; }
            Vector3 target=holding?identity.Interaction.HeldBallPoint:ball.RaisedHand(identity.Interaction,ball.PhysicsPosition);
            var shoulder=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            target=shoulder.position+Vector3.ClampMagnitude(target-shoulder.position,.53f);
            animator.SetIKPositionWeight(AvatarIKGoal.RightHand,holding?1f:receiveWeight);animator.SetIKPosition(AvatarIKGoal.RightHand,target);
        }

    }
}

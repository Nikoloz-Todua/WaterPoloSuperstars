using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;
using ToduStudios.WaterPolo.Hub;
using ToduStudios.WaterPolo.WaterVisuals;
using Object=UnityEngine.Object;

namespace ToduStudios.WaterPolo
{
    internal sealed class PrematchCast : IDisposable
    {
        internal sealed class Athlete
        {
            private readonly Transform[] joints=new Transform[(int)HumanBodyBones.LastBone];
            private readonly Quaternion[] rest=new Quaternion[(int)HumanBodyBones.LastBone];
            public readonly SwimmerIdentity Identity;
            public readonly int Cap;
            public readonly Transform Root;
            public readonly Vector3 Mark;
            public readonly Vector3 Entry;
            public readonly bool Captain;
            public readonly string DisplayName;
            public readonly string AppearanceId;
            public readonly SkinnedMeshRenderer BodyRenderer;
            public Transform Hand => Joint(HumanBodyBones.RightHand);
            public Transform LeftFoot => Joint(HumanBodyBones.LeftFoot);
            public Transform RightFoot => Joint(HumanBodyBones.RightFoot);
            public Vector3 EntrySole
            {
                get
                {
                    if (footPlacement != null) return footPlacement.LowestSole;
                    var ankle = LeftFoot.position.y < RightFoot.position.y ? LeftFoot : RightFoot;
                    return ankle.position - Vector3.up * .066f + Root.forward * .055f;
                }
            }
            public Transform Head => Joint(HumanBodyBones.Head);
            internal void ClearTakeoff(Vector3 lip, Vector3 inward, float weight)
            {
                if (footPlacement != null)
                    Root.position += Vector3.up * (weight * footPlacement.TakeoffClearance(lip, inward));
            }
            public Transform Hips => Joint(HumanBodyBones.Hips);
            public Transform Chest => Joint(HumanBodyBones.UpperChest) ?? Joint(HumanBodyBones.Chest);
            public CeremonyPalm LeftPalm { get; }
            public CeremonyPalm RightPalm { get; }
            public bool UsesDeckWalk => deckWalk != null;
            readonly Animator deckAnimator;
            readonly AnimationClip deckWalk, deckStand;
            readonly (Transform Joint, Vector3 Position, Quaternion Rotation)[] deckRest;
            readonly DeckFootPlacement footPlacement;
            readonly float characterPhase;
            Vector3 previousHeading;
            float pivotWeight, turnLean;
            bool contextualLand;
            internal float WalkWeight => walkWeight;
            PlayableGraph walkGraph;
            AnimationClipPlayable walkPlayable, standPlayable;
            AnimationMixerPlayable deckBlend;
            AnimationLayerMixerPlayable actionBlend;
            AnimationMixerPlayable actionMixer;
            AnimationClipPlayable actionPlayable, nextPlayable;
            AnimationClip requestedAction, connectedAction, nextAction, connectedNext;
            AvatarMask upperMask, wholeMask;
            float actionTime, actionWeight, nextTime, nextWeight;
            bool waterPose, previousMaskWasFull;
            readonly ProneFlutterPose flutter;
            readonly AthleteLegPresentation aquaticLegs;
            readonly AthleteStrokePresentation fittedStroke;
            readonly AthleteStrokePresentation.SwimGirdle swimGirdle;
            readonly AthleteSwimHands fittedHands;
            readonly AthleteHandPresentation deckHands;
            readonly PresentationVisualCopy.Deformation deformation;
            WaterPoloThrowPose practicePose;
            public WaterPoloThrowPose PracticePose => practicePose;
            public void ResetPracticeFingers()
            {
                if(Root!=null) practicePose?.ResetFingers();
            }
            Vector3 previousFeet;
            float previousTime, routeDistance, walkWeight;

            public Athlete(SwimmerIdentity player, Transform parent, Transform mark, Vector3 entry, bool captain,
                HubCatalog catalog, bool refinedWalking, int capOverride = 0, ReserveRosterMember reserve = null,
                string appearanceKey = null, Vector3? markOverride = null)
            {
                Identity=player;
                Cap=capOverride>0 ? capOverride : player.CapNumber;
                Mark=markOverride??mark.position;
                Entry=entry;
                Captain=captain;
                characterPhase = Mathf.Repeat(Cap * .618034f + (int)player.Team * .327f, 1f);
                DisplayName=catalog?.Player(player.CollectionDefinitionId)?.name;
                var visual=player.GetComponentInChildren<RiggedSwimmerVisual>();
                AppearanceId=visual.AppearanceId;
                using var selected = new AthleteLibrary.CopySource(visual, appearanceKey, Cap);
                visual.TryGetComponent(out fittedStroke);
                visual = selected.Visual;
                var bones=new Dictionary<Transform,Transform>();
                Root=PresentationVisualCopy.Create(visual.alignmentRoot,parent,bones);
                BodyRenderer=Root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(renderer=>renderer.name=="AthleteBody");
                var number = PresentationVisualCopy.CapNumber(visual);
                if (capOverride > 0 && number != null && bones.TryGetValue(number.transform, out var label) &&
                    label.TryGetComponent<Renderer>(out var renderer))
                    AthleteEquipment.SetNumber(renderer, capOverride, new MaterialPropertyBlock());
                for(int i=0;i<joints.Length;i++)
                {
                    var key=visual.Animator.GetBoneTransform((HumanBodyBones)i);
                    if(key!=null && bones.TryGetValue(key,out var joint))
                    {
                        joints[i]=joint;
                        rest[i]=joint.localRotation;
                    }
                }
                LeftPalm=new CeremonyPalm(Joint(HumanBodyBones.LeftUpperArm), Joint(HumanBodyBones.LeftLowerArm), Joint(HumanBodyBones.LeftHand),true);
                RightPalm=new CeremonyPalm(Joint(HumanBodyBones.RightUpperArm), Joint(HumanBodyBones.RightLowerArm), Joint(HumanBodyBones.RightHand),false);
                var authored = refinedWalking && DeckMotion.Walk != null && DeckMotion.Stand != null;
                var walk = authored ? DeckMotion.Walk : visual.deckWalk;
                if (walk != null && walk.humanMotion &&
                    bones.TryGetValue(visual.transform, out var modelRoot))
                {
                    deckWalk = walk;
                    deckStand = authored ? DeckMotion.Stand : null;
                    deckRest = modelRoot.GetComponentsInChildren<Transform>(true)
                        .Select(t => (t, t.localPosition, t.localRotation)).ToArray();
                    deckAnimator = modelRoot.gameObject.AddComponent<Animator>();
                    deckAnimator.avatar = visual.Animator.avatar;
                    deckAnimator.applyRootMotion = false;
                    deckAnimator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                    deformation = PresentationVisualCopy.BindDeformation(visual, bones, modelRoot.gameObject);
                    if (visual.TryGetComponent<AthleteHandPresentation>(out var liveHands) &&
                        visual.TryGetComponent<AthletePoseCorrectives>(out var fit) && fit.Body != null &&
                        bones.TryGetValue(fit.Body.transform, out var skin))
                        deckHands = liveHands.BindPresentationCopy(deckAnimator, skin.GetComponent<SkinnedMeshRenderer>());
                    practicePose = new WaterPoloThrowPose(deckAnimator, Root.forward, deckHands?.RightBallGrip, deckHands?.LeftBallGrip);
                    aquaticLegs = deformation.Legs;
                    if (aquaticLegs == null) flutter = new ProneFlutterPose(deckAnimator,modelRoot);
                    if (fittedStroke != null) fittedHands = new AthleteSwimHands(deckAnimator, fittedStroke.AnatomicalWrist);
                    swimGirdle = fittedStroke?.CreateGirdle(deckAnimator);
                    if (authored) footPlacement = new DeckFootPlacement(Joint, modelRoot, .065f, .045f);
                    routeDistance = authored ? characterPhase * footPlacement.Stride : 0f;
                }
            }

            public void Action(AnimationClip clip,float progress,float weight=1f,bool fullBody=false,
                AnimationClip next=null,float nextProgress=0f,float crossfade=0f)
            {
                requestedAction=fittedStroke != null ? fittedStroke.PrematchClip(clip) : clip;
                actionTime=Mathf.Clamp01(progress);
                actionWeight=Mathf.Clamp01(weight);
                waterPose=fullBody;
                nextAction=fittedStroke != null ? fittedStroke.PrematchClip(next) : next;
                nextTime=nextProgress;
                nextWeight=crossfade;
            }

            public void ApplyFreestyle(float blend,float phase,bool driveLegs=true)
            {
                if (driveLegs)
                {
                    float movement = .48f + blend * .47f;
                    if (aquaticLegs != null) aquaticLegs.ApplyLive(Root.forward, movement, phase, 0f, 0f, 0f, 0f);
                    else flutter?.Apply(Root.forward, movement, phase);
                }
                deckHands?.ApplyDigits(AthleteHandPresentation.Pose.Stroke, blend);
                swimGirdle?.Apply(Root.forward, blend, 0f);
                fittedHands?.Apply(blend);
            }

            public void ApplyAquaticThrust(float phase, float seconds) => aquaticLegs?.ApplyCeremony(Root.forward, phase, seconds);

            internal void EvaluateDeformation() => deformation.Evaluate();

            public void StreamlineRopeCrossing(float phase)
            {
                Vector3 aft = -Root.forward;
                Vector3 flutterKick = Vector3.up * (.12f * Mathf.Sin(phase * Mathf.PI * 4f));
                Point(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, aft - Root.right * .10f - Vector3.up * .15f);
                Point(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, aft + Root.right * .10f - Vector3.up * .15f);
                Point(HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, aft + flutterKick);
                Point(HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, aft - flutterKick);
                Point(HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, aft);
                Point(HumanBodyBones.RightFoot, HumanBodyBones.RightToes, aft);
            }

            public void LookAt(Vector3 point, float weight)
            {
                if(Head==null) return;
                var dir=Vector3.ProjectOnPlane(point-Head.position,Vector3.up);
                if(dir.sqrMagnitude<.001f) return;
                var amount=Mathf.Clamp(Vector3.SignedAngle(Root.forward,dir,Vector3.up),-51f,51f)*weight;
                var neck=Joint(HumanBodyBones.Neck);
                if(neck!=null) neck.rotation=Quaternion.AngleAxis(amount*.31f,Vector3.up)*neck.rotation;
                Head.rotation=Quaternion.AngleAxis(amount*(neck!=null?.69f:1f),Vector3.up)*Head.rotation;
            }

            internal void Gesture(float time, int kind)
            {
                if (Chest == null || !RightPalm.Ready || time <= 0f || time >= 1f) return;
                float weight = Mathf.SmoothStep(0f,1f,Mathf.Min(time/.25f,(1f-time)/.28f));
                Vector3 up=Vector3.up, forward=Root.forward, right=Root.right;
                Vector3 chest=Chest.position;
                if (kind == 0 && LeftPalm.Ready)
                {
                    // Raise, make three discrete contacts, then let the arms drop.
                    float strikes=Mathf.InverseLerp(.17f,.80f,time)*3f;
                    float pulse=Mathf.Cos(2f*Mathf.PI*(strikes-.5f));
                    float close=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(-.52f,.35f,pulse));
                    float gap=Mathf.Lerp(.003f,.103f,1f-close);
                    weight=Mathf.SmoothStep(0f,1f,Mathf.Min(time/.15f,(1f-time)/.19f));
                    Vector3 centre=chest+forward*.30f+up*.06f+right*((characterPhase-.5f)*.09f);
                    Vector3 fingers=up*.70f+forward*.69f;
                    Vector3 normal=(right+forward*.12f).normalized;
                    LeftPalm.Align(centre-normal*gap,normal,fingers,chest-right*.36f-up*.25f,weight,.75f,true);
                    RightPalm.Align(centre+normal*gap,-normal,fingers,chest+right*.36f-up*.25f,weight,.75f,true);
                    LeftPalm.ShowDigits(4,weight);
                    RightPalm.ShowDigits(4,weight);
                }
                else if (kind == 1)
                {
                    Vector3 hand=chest+right*(.37f+.036f*Mathf.Sin(time*21f))+up*.40f+forward*.18f;
                    RightPalm.Align(hand,forward,up+right*.15f,chest+right*.40f-up*.15f,weight,.65f);
                    RightPalm.ShowDigits(4,weight);
                }
                else
                {
                    var shoulder=Joint(HumanBodyBones.RightShoulder);
                    if (shoulder!=null)
                        shoulder.rotation=Quaternion.AngleAxis(Mathf.Sin(time*Mathf.PI*2f)*5f*weight,forward)*shoulder.rotation;
                    RightPalm.Close(.25f*weight);
                }
            }

            internal Transform Joint(HumanBodyBones bone)=>joints[(int)bone];
            void Point(HumanBodyBones parent,HumanBodyBones child,Vector3 direction)
            {
                var joint=Joint(parent);
                var next=Joint(child);
                if (joint==null || next==null) return;
                Vector3 current=next.position-joint.position;
                if (current.sqrMagnitude>.00001f) joint.rotation=Quaternion.FromToRotation(current,direction)*joint.rotation;
            }

            public void Pose(Vector3 feet,Vector3 facing,float time,float gait,float offer,bool useWalk,bool contextual=false)
            {
                contextualLand=contextual;
                facing=Vector3.ProjectOnPlane(facing,Vector3.up).normalized;
                if(facing.sqrMagnitude<.5f) facing=previousHeading.sqrMagnitude>.5f?previousHeading:Vector3.forward;
                Root.SetPositionAndRotation(feet,Quaternion.LookRotation(facing));
                Vector3 travel = Vector3.ProjectOnPlane(feet - previousFeet, Vector3.up);
                float elapsed = time - previousTime;
                if (elapsed <= 0f || elapsed > .25f || travel.sqrMagnitude > .25f)
                    travel = Vector3.zero;
                // At low translation a turn still needs alternating foot placements.
                float turn=contextual && gait>.01f && elapsed>0f && elapsed<.15f && previousHeading.sqrMagnitude>.5f
                    ? Vector3.Angle(previousHeading,facing)*Mathf.Deg2Rad : 0f;
                float lean = turn > 0f ? Mathf.Clamp(Vector3.SignedAngle(previousHeading, facing, Vector3.up) /
                    Mathf.Max(.001f,elapsed) * -.014f, -3f, 3f) : 0f;
                turnLean = elapsed <= 0f || elapsed > .25f ? 0f : Mathf.MoveTowards(turnLean, lean, elapsed * 14f);
                previousHeading=facing;
                float angularStep=turn*.37f;
                float distance=travel.magnitude;
                float pivotStep=angularStep*Mathf.Clamp01(1f-distance/Mathf.Max(.003f,elapsed*.35f));
                pivotWeight=Mathf.Clamp01(pivotStep/Mathf.Max(.001f,distance+pivotStep));
                float movement=gait>.01f ? Mathf.SmoothStep(0f,1f,
                    Mathf.InverseLerp(.10f,contextual?.86f:.95f,(distance+pivotStep)/Mathf.Max(.001f,elapsed))) : 0f;
                if(gait>.01f) routeDistance+=distance+pivotStep;
                else if (deckStand == null) routeDistance = 0f;
                walkWeight = Mathf.MoveTowards(walkWeight, movement, Mathf.Clamp(elapsed, 0f, .05f) * (movement > walkWeight ? 5.8f : 5.2f));
                previousFeet = feet;
                previousTime = time;
                if (deckStand != null)
                {
                    Walk(feet, travel, walkWeight, time, offer);
                    return;
                }
                if (deckAnimator != null && useWalk && gait > .01f)
                {
                    Walk(feet, travel, movement, time, 0f);
                    return;
                }
                if (walkGraph.IsValid())
                {
                    Dispose();
                    foreach (var bone in deckRest)
                        bone.Joint.SetLocalPositionAndRotation(bone.Position, bone.Rotation);
                }
                foreach(var bone in PoseJoints)
                {
                    var joint=Joint(bone);
                    if(joint!=null) joint.localRotation=rest[(int)bone];
                }
                float swing=Mathf.Sin(time*8f)*gait;
                Vector3 right=Root.right, forward=Root.forward;
                Point(HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,-Vector3.up-right*.10f+forward*swing*.40f);
                Point(HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,-Vector3.up+right*.10f-forward*swing*.40f);
                Point(HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,-Vector3.up-forward*Mathf.Max(0,swing)*.48f);
                Point(HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,-Vector3.up-forward*Mathf.Max(0,-swing)*.48f);
                Point(HumanBodyBones.LeftFoot,HumanBodyBones.LeftToes,forward);
                Point(HumanBodyBones.RightFoot,HumanBodyBones.RightToes,forward);
                Point(HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,-Vector3.up-right*.22f-forward*swing*.27f);
                Point(HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,
                    Vector3.Lerp(-Vector3.up+right*.20f+forward*swing*.27f,forward-Vector3.up*.55f,offer));
                Point(HumanBodyBones.LeftLowerArm,HumanBodyBones.LeftHand,-Vector3.up+forward*.08f);
                Point(HumanBodyBones.RightLowerArm,HumanBodyBones.RightHand,
                    Vector3.Lerp(-Vector3.up+forward*.14f,forward*.85f+Vector3.up*.28f,offer));
                var lf=Joint(HumanBodyBones.LeftFoot);
                var rf=Joint(HumanBodyBones.RightFoot);
                if (lf!=null&&rf!=null) Root.position+=Vector3.up*(feet.y+.05f-Mathf.Min(lf.position.y,rf.position.y));
                var head=Joint(HumanBodyBones.Head);
                if (head!=null) head.rotation=Quaternion.AngleAxis(Mathf.Sin(time*1.45f)*2f,Root.up)*head.rotation;
            }

            void Walk(Vector3 feet, Vector3 travel, float movement, float time, float offer)
            {
                if (!walkGraph.IsValid())
                {
                    walkGraph = PlayableGraph.Create("Ceremony athlete walk");
                    walkGraph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                    walkPlayable = AnimationClipPlayable.Create(walkGraph, deckWalk);
                    walkPlayable.SetApplyFootIK(footPlacement == null);
                    var output = AnimationPlayableOutput.Create(walkGraph, "Deck athlete", deckAnimator);
                    if (deckStand != null)
                    {
                        standPlayable = AnimationClipPlayable.Create(walkGraph, deckStand);
                        standPlayable.SetApplyFootIK(false);
                        deckBlend = AnimationMixerPlayable.Create(walkGraph, 2);
                        walkGraph.Connect(standPlayable, 0, deckBlend, 0);
                        walkGraph.Connect(walkPlayable, 0, deckBlend, 1);
                        actionBlend=AnimationLayerMixerPlayable.Create(walkGraph,2);
                        walkGraph.Connect(deckBlend,0,actionBlend,0);
                        actionBlend.SetInputWeight(0,1f);
                        actionMixer=AnimationMixerPlayable.Create(walkGraph,2);
                        walkGraph.Connect(actionMixer,0,actionBlend,1);
                        output.SetSourcePlayable(actionBlend);
                    }
                    else output.SetSourcePlayable(walkPlayable);
                    walkGraph.Play();
                }

                // Match the in-place stride to distance along the existing deck route.
                float cycleDistance = footPlacement?.Stride ?? 1.36f;
                float phase = routeDistance / cycleDistance;
                walkPlayable.SetTime(Mathf.Repeat(phase, 1f) * deckWalk.length);
                if (deckStand != null)
                {
                    standPlayable.SetTime(Mathf.Repeat(time * Mathf.Lerp(.82f, 1.04f, characterPhase) +
                        characterPhase * deckStand.length, deckStand.length));
                    deckBlend.SetInputWeight(0, 1f - movement);
                    deckBlend.SetInputWeight(1, movement);
                }
                EvaluateAction();
                walkGraph.Evaluate(0f);
                deckHands?.ApplyPose(waterPose ? AthleteHandPresentation.Pose.Cupped :
                    offer > .01f ? AthleteHandPresentation.Pose.Open : AthleteHandPresentation.Pose.Relaxed);
                practicePose?.ResetContactCorrection();
                requestedAction=null;
                if (waterPose)
                {
                    waterPose=false;
                    return;
                }
                if (footPlacement != null)
                {
                    if (contextualLand && Hips != null)
                    {
                        float standing = 1f - movement;
                        float breath = Mathf.Sin(time * (2.1f + characterPhase * .8f) + characterPhase * 21f);
                        float hold = Mathf.Sin(time * .77f + characterPhase * 15f);
                        float weight = Mathf.SmoothStep(-1f, 1f, Mathf.InverseLerp(-.7f,.7f,hold));
                        float beat=phase*2f*Mathf.PI;
                        float transfer=-Mathf.Sin(beat)*movement;
                        float swing=Mathf.Cos(beat)*movement;
                        Hips.position += Root.right*(transfer*.021f) + Vector3.up*(.007f*movement*-Mathf.Cos(2f*beat));
                        Hips.rotation = Quaternion.AngleAxis(transfer*1.7f,Root.forward)*Hips.rotation;
                        if(Chest!=null)
                        {
                            Chest.rotation=Quaternion.AngleAxis(turnLean-transfer*1.9f,Root.forward)*
                                Quaternion.AngleAxis(-swing*(2.5f+characterPhase),Root.up)*Chest.rotation;
                            var neck=Joint(HumanBodyBones.Neck);
                            if (neck != null) neck.rotation=Quaternion.AngleAxis(transfer*.9f-turnLean*.5f,Root.forward)*
                                Quaternion.AngleAxis(swing*1.9f,Root.up)*neck.rotation;
                        }
                        Hips.position += (Root.right * (.025f * weight) - Vector3.up * (.012f + .009f * Mathf.Abs(weight))) * standing;
                        Hips.rotation = Quaternion.AngleAxis(weight * 2.2f * standing, Root.forward) * Hips.rotation;
                        if (Chest != null)
                        {
                            Chest.rotation = Quaternion.AngleAxis(-weight * standing * 2.1f, Root.forward) * Chest.rotation;
                            Chest.rotation = Quaternion.AngleAxis(breath * .75f, Root.right) * Chest.rotation;
                        }
                    }
                    footPlacement.Apply(Root, feet, travel, phase, cycleDistance, movement, contextualLand, pivotWeight);
                    if(contextualLand && movement>.12f)
                    {
                        float curl=(.09f+.05f*characterPhase)*movement;
                        LeftPalm.Close(curl);
                        RightPalm.Close(curl);
                    }
                    if (offer <= .01f)
                    {
                        float gaze = Mathf.Sin(time * 1.02f + characterPhase * 11f) *
                            Mathf.Lerp(4.2f, 1.4f, movement) * Mathf.Lerp(.4f, 1f, characterPhase);
                        var neck = Joint(HumanBodyBones.Neck);
                        var head = Joint(HumanBodyBones.Head);
                        if (neck != null) neck.rotation = Quaternion.AngleAxis(gaze * .31f, Root.up) * neck.rotation;
                        if (head != null) head.rotation = Quaternion.AngleAxis(gaze * .69f, Root.up) * head.rotation;
                    }
                    if (offer > 0f)
                    {
                        Transform arm = Joint(HumanBodyBones.RightUpperArm);
                        Transform elbow = Joint(HumanBodyBones.RightLowerArm);
                        Transform hand = Joint(HumanBodyBones.RightHand);
                        if (arm != null && elbow != null && hand != null)
                        {
                            Point(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm,
                                Vector3.Slerp(elbow.position - arm.position, Root.forward - Vector3.up * .55f, offer));
                            Point(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand,
                                Vector3.Slerp(hand.position - elbow.position, Root.forward * .85f + Vector3.up * .28f, offer));
                        }
                    }
                    return;
                }
                float floor = Mathf.Min(EstimateSole(HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes),
                    EstimateSole(HumanBodyBones.RightFoot, HumanBodyBones.RightToes));
                if (!float.IsPositiveInfinity(floor)) Root.position += Vector3.up * Mathf.Clamp(feet.y - floor, -.13f, .13f);
            }

            void EvaluateAction()
            {
                if(!actionBlend.IsValid()) return;
                if(requestedAction==null)
                {
                    actionBlend.SetInputWeight(1,0f);
                    return;
                }
                if(connectedAction!=requestedAction)
                {
                    if(actionPlayable.IsValid())
                    {
                        walkGraph.Disconnect(actionMixer,0);
                        walkGraph.DestroyPlayable(actionPlayable);
                    }
                    connectedAction=requestedAction;
                    actionPlayable=AnimationClipPlayable.Create(walkGraph,connectedAction);
                    actionPlayable.SetApplyFootIK(false);
                    walkGraph.Connect(actionPlayable,0,actionMixer,0);
                }
                if(nextAction!=null && nextAction!=connectedNext)
                {
                    if(nextPlayable.IsValid())
                    {
                        walkGraph.Disconnect(actionMixer,1);
                        walkGraph.DestroyPlayable(nextPlayable);
                    }
                    connectedNext=nextAction;
                    nextPlayable=AnimationClipPlayable.Create(walkGraph,connectedNext);
                    nextPlayable.SetApplyFootIK(false);
                    walkGraph.Connect(nextPlayable,0,actionMixer,1);
                }
                if(upperMask==null)
                {
                    upperMask=new AvatarMask();
                    wholeMask=new AvatarMask();
                    upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.Root,false);
                    upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg,false);
                    upperMask.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg,false);
                    actionBlend.SetLayerMaskFromAvatarMask(1,upperMask);
                }
                if(previousMaskWasFull!=waterPose)
                {
                    previousMaskWasFull=waterPose;
                    actionBlend.SetLayerMaskFromAvatarMask(1,waterPose?wholeMask:upperMask);
                }
                actionPlayable.SetTime(Mathf.Min(actionTime,.9998f)*connectedAction.length);
                if(nextAction!=null) nextPlayable.SetTime(Mathf.Min(nextTime,.9998f)*connectedNext.length);
                actionMixer.SetInputWeight(0,nextAction!=null?1f-nextWeight:1f);
                actionMixer.SetInputWeight(1,nextAction!=null?nextWeight:0f);
                actionBlend.SetInputWeight(1,actionWeight);
            }

            float EstimateSole(HumanBodyBones ankleBone, HumanBodyBones toeBone)
            {
                var ankle = Joint(ankleBone);
                var toe = Joint(toeBone);
                if (ankle == null || toe == null) return float.PositiveInfinity;
                return Mathf.Min(ankle.position.y - .065f, toe.position.y - .016f);
            }

            public void Dispose()
            {
                if (walkGraph.IsValid()) walkGraph.Destroy();
                if(upperMask!=null) Object.Destroy(upperMask);
                if(wholeMask!=null) Object.Destroy(wholeMask);
            }

            private static readonly HumanBodyBones[] PoseJoints=
            {
                HumanBodyBones.LeftUpperLeg,HumanBodyBones.LeftLowerLeg,HumanBodyBones.LeftFoot,
                HumanBodyBones.RightUpperLeg,HumanBodyBones.RightLowerLeg,HumanBodyBones.RightFoot,
                HumanBodyBones.LeftUpperArm,HumanBodyBones.LeftLowerArm,
                HumanBodyBones.RightUpperArm,HumanBodyBones.RightLowerArm,HumanBodyBones.Head
            };
        }

        private readonly GameObject stage;
        private readonly bool refinedWalking;
        private readonly int behaviorSeed;
        private readonly Mesh pennantMesh;
        private readonly Transform[] pennants;
        private readonly Transform[] officials;
        private readonly ProfessionalRefereePose[] officialMotion;
        private readonly Vector3[] officialMarks, previousOfficialFeet;
        private readonly PrematchPairedInteractions interactions;
        private PrematchAquatic aquatic;
        private readonly Athlete[][] teams;
        private readonly Athlete[][] featured;
        private readonly Dictionary<Material, Material> castMaterials = new();
        private readonly Vector3 centre, waterRouteCentre, lineupFacing;
        private readonly bool broadcast;
        private readonly Vector3[] poolsideOfficialMarks;
        internal Vector3 Centre=>centre;
        public IReadOnlyList<Athlete> Blue=>teams[0];
        public IReadOnlyList<Athlete> White=>teams[1];
        public IReadOnlyList<Athlete> StartingLine(PrototypeTeam side)=>teams[(int)side];
        public Athlete BlueCaptain=>teams[0][6];
        public Athlete WhiteCaptain=>teams[1][6];
        public Athlete Captain(PrototypeTeam team) => teams[(int)team][6];
        public Athlete Goalkeeper(PrototypeTeam team) => teams[(int)team].First(a => !a.Identity.IsFieldPlayer);
        public Athlete Featured(PrototypeTeam side, int seed) => featured[(int)side][seed % 2];
        public int Count=>teams[0].Length+teams[1].Length;
        public int PennantTransfers => interactions?.Transfers ?? 0;
        public int Greetings => interactions?.Greetings ?? 0;
        public int ExpectedGreetings => interactions?.Expected ?? 0;
        public int AttemptedGreetings => interactions?.Attempted ?? 0;
        public int MovingGreetings => interactions?.ProcessionContacts ?? 0;
        public PrematchAquatic Aquatic => aquatic;
        public Transform PresentationRoot => stage.transform;

        internal void EvaluateDeformation()
        {
            if (!stage.activeSelf) return;
            foreach (var team in teams)
                foreach (var athlete in team) if(athlete.Root.gameObject.activeSelf) athlete.EvaluateDeformation();
        }

        public void SetUpAquatic(PrototypeTeam human,PoolBounds pool,WaterInteractionEffects effects,
            AnimationClip crawl,AnimationClip tread,float deck,float depth)
        {
            var surface=Object.FindAnyObjectByType<ArenaQualityController>()?.water?.waterSurface;
            var facilities=Object.FindObjectsByType<VenueTeamFacility>();
            if(PrematchAquatic.Ready && pool!=null && crawl!=null && tread!=null && surface!=null &&
                facilities.Length==2 && facilities.All(f=>f.bench!=null && PrematchFacilityRoute.DefendedGoal(f)!=null) &&
                facilities[0].CurrentTeam!=facilities[1].CurrentTeam)
                aquatic=new PrematchAquatic(teams,human,pool,effects,crawl,tread,deck,depth,
                    new PrematchFacilityRoute(surface,pool,facilities,waterRouteCentre),interactions,broadcast);
        }

        public static bool Ready(PrototypeRoster roster,VenueIntroductionAnchors anchors)
        {
            if (roster==null || anchors==null || !HasMarks(anchors.blueLineup,7) || !HasMarks(anchors.whiteLineup,7) ||
                !HasMarks(anchors.blueEntranceRoute,3) || !HasMarks(anchors.whiteEntranceRoute,3)) return false;
            return Starters(roster, PrototypeTeam.Blue).Count == 7 && Starters(roster, PrototypeTeam.White).Count == 7;
        }

        // The current roster exposes occupied field slots. Future roster selection can supply
        // those eligible starters here without requiring any camera or mark changes.
        static List<SwimmerIdentity> Starters(PrototypeRoster roster, PrototypeTeam team)
        {
            var valid = roster.Members.Where(player =>
            {
                if (player == null || player.Team != team || !player.isActiveAndEnabled || !player.EligibleForPlay ||
                    player.StartPosition == null) return false;
                var visual = player.GetComponentInChildren<RiggedSwimmerVisual>();
                return visual != null && visual.Animator != null && visual.Animator.isHuman && visual.alignmentRoot != null;
            }).OrderBy(p => p.CapNumber).ThenBy(p => p.PlayerId, StringComparer.Ordinal).ToList();
            var keeper = valid.FirstOrDefault(p => !p.IsFieldPlayer);
            var field = valid.Where(p => p.IsFieldPlayer).Take(6).ToList();
            if (keeper == null || field.Count != 6) return new List<SwimmerIdentity>();
            var captain = field.FirstOrDefault(p => p.FieldPosition == FieldPositionRole.CentreForward) ?? field[0];
            field.Remove(captain);
            field.Insert(0, keeper);
            field.Add(captain);
            return field;
        }

        private static bool HasMarks(Transform[] anchors,int count)
        {
            if (anchors==null || anchors.Length<count) return false;
            for(int i=0;i<count;i++) if (anchors[i]==null) return false;
            return true;
        }

        public PrematchCast(PrototypeRoster roster,VenueIntroductionAnchors anchors,RefereeVisual[] referees,
            Material blue,Material white,bool useRefinedWalking, int seed, PrototypeTeam human, bool leadWithFeatured,
            bool paired, CeremonyGreetingStyle greetingStyle, ChampionshipBroadcastSettings broadcastSettings=null)
        {
            refinedWalking = useRefinedWalking;
            broadcast=broadcastSettings!=null;
            lineupFacing=broadcast?Vector3.right:Vector3.forward;
            stage=new GameObject("Prematch visual cast");
            stage.SetActive(false);
            try
            {
                waterRouteCentre=(anchors.blueLineup[6].position+anchors.whiteLineup[6].position)*.5f;
                centre=broadcast?broadcastSettings.lineupCentre:waterRouteCentre;
                var catalog=HubApplication.Instance?.Progression?.Catalog;
                behaviorSeed=seed;
                teams=new Athlete[2][];
                featured=new Athlete[2][];
                for(int side=0;side<2;side++)
                {
                    var players=Starters(roster, (PrototypeTeam)side);
                    var primary = players[1];
                    var alternate = players[2];
                    if (leadWithFeatured && !broadcast)
                    {
                        int focusSeed = side == (int)human ? seed : seed ^ 1;
                        var lead = focusSeed % 2 == 0 ? primary : alternate;
                        players.Remove(lead);
                        players.Insert(0, lead);
                    }
                    var marks=side==0?anchors.blueLineup:anchors.whiteLineup;
                    var lane=side==0?anchors.blueEntranceRoute:anchors.whiteEntranceRoute;
                    var direction=(lane[2].position-lane[1].position).normalized;
                    teams[side]=new Athlete[7];
                    for(int i=0;i<7;i++)
                    {
                        var entry=lane[1].position-direction*(i*.94f+(i==0?0f:.08f*Mathf.Sin(i*2.4f+seed%17)));
                        entry.x+=.077f*Mathf.Sin(i*3.17f+side*1.27f+seed%29);
                        Vector3? custom=broadcast?centre+Vector3.forward*((side==(int)human?1f:-1f)*(broadcastSettings.captainGap+(6-i)*broadcastSettings.lineupSpacing)):null;
                        teams[side][i]=new Athlete(players[i],stage.transform,marks[i],entry,i==6,catalog,refinedWalking,markOverride:custom);
                    }
                    featured[side] = new[] { teams[side].First(a => a.Identity == primary),
                        teams[side].First(a => a.Identity == alternate) };
                }
                if (teams.Any(team => team.Any(athlete => athlete.UsesDeckWalk)))
                    SetCastExposure();

                officials=new Transform[broadcast && referees.Length>=2?3:Mathf.Min(2,referees.Length)];
                officialMotion=new ProfessionalRefereePose[officials.Length];
                officialMarks=new Vector3[officials.Length];
                previousOfficialFeet=new Vector3[officials.Length];
                poolsideOfficialMarks=new Vector3[officials.Length];
                for(int i=0;i<officials.Length;i++)
                {
                    var referee=referees[i%referees.Length];
                    referee.StandForCeremony();
                    var map=new Dictionary<Transform,Transform>();
                    officials[i]=PresentationVisualCopy.Create(referee.transform,stage.transform,map);
                    poolsideOfficialMarks[i]=referee.transform.position;
                    officialMarks[i]=broadcast?centre+Vector3.forward*((i-1)*.86f):centre+new Vector3(i==0?-.35f:.35f,0,-.66f);
                    officials[i].SetPositionAndRotation(officialMarks[i],Quaternion.LookRotation(lineupFacing));
                    if(paired && referee.GetComponentInChildren<ProfessionalRefereePose>() is { } actor &&
                        map.TryGetValue(actor.transform,out var rig))
                    {
                        var animator=rig.gameObject.AddComponent<Animator>();
                        animator.avatar=actor.GetComponent<Animator>().avatar;
                        animator.applyRootMotion=false;
                        officialMotion[i]=rig.gameObject.AddComponent<ProfessionalRefereePose>();
                        officialMotion[i].SetCeremonyPhase(i*.41f);
                    }
                    if (referee.UsesProfessional) SetCastExposure(officials[i]);
                }
                pennantMesh=CreatePennant(paired);
                pennants=new[]{AddPennant("Blue pennant",blue),AddPennant("White pennant",white)};
                if(paired && PrematchPairedInteractions.Ready)
                    interactions=new PrematchPairedInteractions(teams,pennants,centre,greetingStyle,broadcast?lineupFacing:null);
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        public void AddFootContacts(PrematchDeckShadows shadows)
        {
            foreach (var team in teams)
                foreach (var athlete in team)
                {
                    if(!athlete.Root.gameObject.activeSelf) continue;
                    shadows.Place(athlete.LeftFoot, athlete.Root.forward, athlete.Mark.y, .069f);
                    shadows.Place(athlete.RightFoot, athlete.Root.forward, athlete.Mark.y, .069f);
                }
        }

        void SetCastExposure()
        {
            foreach (var team in teams)
                foreach (var athlete in team)
                    SetCastExposure(athlete.Root);
        }

        void SetCastExposure(Transform root)
        {
            var properties = new MaterialPropertyBlock();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials = renderer.sharedMaterials;
                if (materials.Length == 1 && materials[0] != null && materials[0].HasProperty("_GarmentOptions"))
                {
                    renderer.GetPropertyBlock(properties);
                    var options = properties.GetVector("_GarmentOptions");
                    options.z = .22f;
                    properties.SetVector("_GarmentOptions", options);
                    renderer.SetPropertyBlock(properties);
                    continue;
                }
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (material == null || !material.HasProperty("_EmissionColor") ||
                        material.IsKeywordEnabled("_ALPHATEST_ON")) continue;
                    if (!castMaterials.TryGetValue(material, out var exposure))
                    {
                        // Share stage-only exposure copies across the cast.
                        exposure = new Material(material) { name = material.name + " (ceremony)" };
                        exposure.EnableKeyword("_EMISSION");
                        exposure.SetTexture("_EmissionMap", material.GetTexture("_BaseMap"));
                        exposure.SetColor("_EmissionColor", material.GetColor("_BaseColor") * .37f);
                        if (material.HasProperty("_EnvironmentReflections"))
                        {
                            exposure.SetFloat("_EnvironmentReflections", 0f);
                            exposure.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                        }
                        castMaterials.Add(material, exposure);
                    }
                    materials[i] = exposure;
                }
                var overrides = new MaterialPropertyBlock[materials.Length];
                for (int i = 0; i < overrides.Length; i++)
                {
                    renderer.GetPropertyBlock(properties, i);
                    if (properties.isEmpty) continue;
                    overrides[i] = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(overrides[i], i);
                    if (materials[i] != null && materials[i].HasProperty("_EmissionColor") && properties.HasColor("_BaseColor"))
                        overrides[i].SetColor("_EmissionColor", properties.GetColor("_BaseColor") * .25f);
                }
                renderer.sharedMaterials = materials;
                for (int i = 0; i < overrides.Length; i++)
                    if (overrides[i] != null) renderer.SetPropertyBlock(overrides[i], i);
            }
        }

        Transform AddPennant(string name,Material material)
        {
            var prop=new GameObject(name);
            prop.transform.SetParent(stage.transform,false);
            prop.AddComponent<MeshFilter>().sharedMesh=pennantMesh;
            prop.AddComponent<MeshRenderer>().sharedMaterial=material;
            return prop.transform;
        }

        static Mesh CreatePennant(bool hanging)
        {
            // Two-sided cloth silhouette and stem. Team colours come from the existing kit materials.
            var mesh=new Mesh{name="Ceremonial pennant"};
            var face=hanging
                ? new[]{new Vector3(-.015f,-.22f,0),new Vector3(.014f,-.22f,0),new Vector3(.014f,.046f,0),
                    new Vector3(-.015f,.046f,0),new Vector3(.012f,-.042f,0),new Vector3(.218f,-.047f,0),new Vector3(.12f,-.241f,.012f)}
                : new[]{new Vector3(-.015f,-.10f,0),new Vector3(.012f,-.10f,0),new Vector3(.012f,.28f,0),
                    new Vector3(-.015f,.28f,0),new Vector3(.012f,.25f,0),new Vector3(.27f,.25f,0),new Vector3(.20f,.065f,0)};
            mesh.vertices=face.Concat(face).ToArray();
            mesh.triangles=new[]{0,1,2,0,2,3,7,9,8,7,10,9,4,5,6,11,13,12};
            mesh.RecalculateNormals();
            return mesh;
        }

        internal void Show(PreMatchStage phase,float progress,float timeline,bool cinematicRoute,float elapsed,float delta,
            int behaviorBias=0)
        {
            if(stage==null)return;
            stage.SetActive(phase!=PreMatchStage.MatchStartTransition &&
                phase!=PreMatchStage.HumanFormation && phase!=PreMatchStage.OpponentFormation);
            if (!stage.activeSelf) return;
            if(broadcast) foreach(var team in teams) foreach(var athlete in team) athlete.Root.gameObject.SetActive(true);
            SampleOfficials(phase,progress,elapsed,delta);
            if(phase==PreMatchStage.Warmup || phase==PreMatchStage.WaterHuddle)
            {
                interactions?.PlaceProps(false,timeline);
                return;
            }
            if(aquatic!=null && (phase==PreMatchStage.PoolEntry || phase==PreMatchStage.VerticalThrust))
            {
                interactions?.PlaceProps(false,timeline);
                if(phase==PreMatchStage.PoolEntry) aquatic.SampleEntry(elapsed,timeline,delta);
                else aquatic.SampleThrust(elapsed,timeline);
                return;
            }
            bool pairedPhase=interactions!=null &&
                (phase==PreMatchStage.CaptainExchange || phase==PreMatchStage.CaptainGreetings);
            float step=phase==PreMatchStage.CaptainExchange
                ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.24f,progress))*(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.74f,1,progress))) : 0;
            for(int side=0;side<2;side++)
            for(int i=0;i<7;i++)
            {
                var athlete=teams[side][i];
                if(pairedPhase) continue;
                Vector3 feet=athlete.Mark, facing=lineupFacing;
                float gait=0, offer=0;
                if (phase is PreMatchStage.ArenaIntro or PreMatchStage.TeamWalkout)
                {
                    float walkProgress=phase==PreMatchStage.ArenaIntro ? 0 : progress;
                    float p=Mathf.Clamp01(walkProgress*1.30f-i*.047f);
                    float bend=.58f;
                    Vector3 doorway=new Vector3(athlete.Entry.x,athlete.Mark.y,athlete.Mark.z-.95f-i*.09f);
                    feet=p<bend?Vector3.Lerp(athlete.Entry,doorway,p/bend):Vector3.Lerp(doorway,athlete.Mark,(p-bend)/(1-bend));
                    var movement=p<bend?doorway-athlete.Entry:athlete.Mark-doorway;
                    if (cinematicRoute)
                    {
                        p = Mathf.Clamp01(walkProgress * Mathf.Lerp(1.60f, 1.288f, i / 6f) - .048f * i);
                        const float accelerate = .10f, brake = .86f;
                        float start = Mathf.InverseLerp(0f, accelerate, p);
                        float end = Mathf.InverseLerp(brake, 1f, p);
                        float route = p < accelerate ? accelerate * start * start * (2f - start) :
                            p < brake ? p : Mathf.Lerp(brake, 1f, end + end * end - end * end * end);
                        doorway = new Vector3(athlete.Entry.x, athlete.Mark.y, athlete.Mark.z - 2.10f - i * .10f);
                        float pivot = Vector3.Distance(athlete.Entry, doorway) /
                            (Vector3.Distance(athlete.Entry, doorway) + Vector3.Distance(doorway, athlete.Mark));
                        pivot = Mathf.Clamp(pivot, .32f, .84f);
                        feet = WalkoutPoint(athlete.Entry, doorway, athlete.Mark, route, pivot);
                        movement = WalkoutPoint(athlete.Entry, doorway, athlete.Mark, Mathf.Min(1f, route + .006f), pivot) -
                            WalkoutPoint(athlete.Entry, doorway, athlete.Mark, Mathf.Max(0f, route - .006f), pivot);
                    }
                    else if (refinedWalking)
                    {
                        const float startAt = .088f, brakeAt = .84f;
                        float start = Mathf.InverseLerp(0f, startAt, p);
                        float t = Mathf.InverseLerp(brakeAt, 1f, p);
                        float route = p < startAt ? startAt * start * start * (2f - start) :
                            p < brakeAt ? p : Mathf.Lerp(brakeAt, 1f, t + t * t - t * t * t);
                        feet = WalkoutPoint(athlete.Entry, doorway, athlete.Mark, route);
                        movement = WalkoutPoint(athlete.Entry, doorway, athlete.Mark, Mathf.Min(1f, route + .006f)) -
                            WalkoutPoint(athlete.Entry, doorway, athlete.Mark, Mathf.Max(0f, route - .006f));
                    }
                    movement.y=0;
                    facing=Vector3.Slerp(movement.normalized,Vector3.forward,Mathf.InverseLerp(refinedWalking ? .94f : .84f,1,p));
                    gait=phase==PreMatchStage.TeamWalkout && p<1?.92f:0f;
                }
                if (athlete.Captain && phase==PreMatchStage.CaptainExchange)
                {
                    feet=Vector3.Lerp(feet,centre+new Vector3(side==0?-.64f:.64f,0,1.05f),step);
                    Vector3 exchangeFacing = side == 0 ? Vector3.right : Vector3.left;
                    facing=Vector3.Slerp(facing,exchangeFacing,step*.88f);
                    if (refinedWalking && progress > .74f)
                    {
                        Vector3 retreat = Vector3.ProjectOnPlane(athlete.Mark - feet, Vector3.up);
                        float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.74f, .87f, progress)) *
                            (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.92f, 1f, progress)));
                        if (retreat.sqrMagnitude > .001f) facing = Vector3.Slerp(facing, retreat.normalized, turn);
                    }
                    gait=progress<.24f||progress>.74f?.55f*step:0f;
                    offer=step;
                }
                if (phase==PreMatchStage.TeamHuddle)
                {
                    float angle=(Mathf.PI*2*i)/7;
                    var group=centre+new Vector3(side==0?-4.0f:4.0f,0,.45f);
                    var offset=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                    float gather=Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,.62f,progress));
                    float depart=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.79f,1,progress));
                    feet=Vector3.Lerp(feet,group+offset*1.10f,gather)+Vector3.forward*depart*.90f;
                    facing=Vector3.Slerp(Vector3.Slerp(Vector3.forward,-offset,gather),Vector3.forward,depart);
                    gait=(progress<.62f||progress>.79f)?.68f:0;
                }
                bool incidental=phase is PreMatchStage.TeamWalkout or PreMatchStage.FormalLineup or PreMatchStage.TeamApplause;
                athlete.Pose(feet,facing,timeline+i*.11f,gait,offer,phase==PreMatchStage.TeamWalkout,incidental);
                if (!incidental) continue;
                int selected=((behaviorSeed%7+behaviorBias*11)%7+side*3)%7;
                int role=(i+7-selected)%7;
                if(phase==PreMatchStage.TeamWalkout)
                {
                    if(role==0 || role==3)
                    {
                        float start=role==0?2.85f:5.25f;
                        float wave=(elapsed-start-side*.32f)/1.52f;
                        if(wave>0f && wave<1f)
                        {
                            athlete.LookAt(feet+facing+Vector3.right*1.3f,Mathf.Sin(wave*Mathf.PI)*.66f);
                            athlete.Gesture(wave,1);
                        }
                    }
                    else if(role==1 || role==4)
                        athlete.LookAt(feet+facing+Vector3.right*(role==1?1f:-1f),Window(elapsed,2.9f+i*.33f,2.0f));
                    continue;
                }

                float glance=Window(elapsed,.18f+role*.19f,2.05f);
                int neighbor=i<6?i+1:i-1;
                Vector3 target=role%3==0 ? feet+lineupFacing*3f+Vector3.Cross(Vector3.up,lineupFacing)*(side==0?-2f:2f) :
                    teams[side][neighbor].Mark+lineupFacing*.6f;
                athlete.LookAt(target,glance*(role%3==0?.68f:.51f));
                if(phase==PreMatchStage.TeamApplause)
                {
                    // A shared ceremony with individual starts, short bursts and a common clean finish.
                    athlete.Gesture((elapsed-(.09f+role*.065f+side*.09f))/(1.58f+role*.048f),0);
                }
                else if(role==0 || role==4) athlete.Gesture((elapsed-(.64f+role*.19f+side*.14f))/1.52f,1);
                else if(role==2 || role==5) athlete.Gesture((elapsed-1.32f-role*.15f)/1.25f,2);
                else if(role==3) athlete.Gesture((elapsed-1.15f-side*.18f)/1.54f,0);
            }

            if(interactions!=null)
            {
                if(pairedPhase) interactions.Sample(phase,progress,timeline);
                bool lineup=broadcast && phase==PreMatchStage.FormalLineup;
                if(lineup) interactions.PrepareLineup();
                interactions.PlaceProps(pairedPhase||lineup,timeline);
                return;
            }
            float exchange=phase>PreMatchStage.CaptainExchange ? 1f : phase==PreMatchStage.CaptainExchange
                ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(.44f,.61f,progress)) : 0f;
            bool props=phase>=PreMatchStage.CaptainExchange && phase<PreMatchStage.TeamHuddle;
            for(int team=0;team<2;team++)
            {
                var prop=pennants[team];
                prop.gameObject.SetActive(props);
                if(!props)continue;
                var sender=teams[team][6].Hand;
                var recipient=teams[1-team][6].Hand;
                if(sender==null || recipient==null)continue;
                var handoff=Vector3.Lerp(sender.position,recipient.position,exchange);
                handoff.y+=.075f+Mathf.Sin(exchange*Mathf.PI)*(team==0?.13f:0f);
                prop.SetPositionAndRotation(handoff,Quaternion.Euler(0f,team==0?16f:-16f,team==0?-8f:8f));
            }
        }

        static float Window(float elapsed,float start,float duration)
        {
            float progress=Mathf.Clamp01((elapsed-start)/duration);
            return Mathf.Sin(Mathf.PI*progress);
        }

        internal PrematchGallery Gallery;
        internal void StageBroadcastWalkout(PreMatchStage phase,float time,float delta,IReadOnlyList<Athlete> visible)
        {
            stage.SetActive(true);
            foreach(var team in teams)foreach(var athlete in team)athlete.Root.gameObject.SetActive(visible!=null&&visible.Contains(athlete));
            interactions?.PlaceProps(false,time);
            for(int i=0;i<officials.Length;i++)
            {
                bool show=phase==PreMatchStage.ArenaIntro && i<2;
                officials[i].gameObject.SetActive(show);
                if(!show)continue;
                officials[i].SetPositionAndRotation(poolsideOfficialMarks[i],Quaternion.LookRotation(i==0?Vector3.left:Vector3.right));
                var motion=officialMotion[i];
                if(motion==null)continue;
                motion.CeremonyStep=delta;
                motion.AnimateMatchOfficial(0f,1f,poolsideOfficialMarks[i].y,poolsideOfficialMarks[i]+officials[i].forward*3f+Vector3.up*1.6f,default);
            }
        }
        internal IReadOnlyList<Transform> Officials=>officials;
        internal CeremonyPalm OfficialHand(int index)=>officialMotion[index]?.CeremonyHand;
        internal bool OfficialLeads;
        internal Vector3 OfficialFeet => officials.Length>1 ? officials[1].position : centre;
        void SampleOfficials(PreMatchStage phase,float progress,float elapsed,float delta)
        {
            for(int i=0;i<officials.Length;i++)
            {
                var official=officials[i];
                official.gameObject.SetActive(phase!=PreMatchStage.TeamHuddle);
                var motion=officialMotion[i];
                if(motion==null || phase==PreMatchStage.TeamHuddle) continue;
                var point=officialMarks[i];
                if(broadcast)
                {
                    bool ceremony=phase is PreMatchStage.CaptainExchange or PreMatchStage.CaptainGreetings;
                    if(ceremony)point-=lineupFacing*Mathf.SmoothStep(0,1,phase==PreMatchStage.CaptainExchange?progress*5f:1f)*.55f;
                    official.SetPositionAndRotation(point,Quaternion.LookRotation(lineupFacing));
                    float distance=Vector3.Distance(previousOfficialFeet[i],point);previousOfficialFeet[i]=point;
                    motion.CeremonyStep=delta;
                    motion.AnimateMatchOfficial(distance<.35f?distance:0f,1f,point.y,point+lineupFacing*3f+Vector3.up*1.6f,default);
                    continue;
                }
                if(phase is PreMatchStage.TeamWalkout or PreMatchStage.ArenaIntro)
                {
                    float walk=phase==PreMatchStage.ArenaIntro ? 0 : progress;
                    point-=Vector3.forward*(2.03f*(1f-Mathf.SmoothStep(0f,1f,Mathf.Clamp01((walk-i*.047f)/.50f))));
                }
                float collection=phase==PreMatchStage.ArenaIntro ? elapsed-3.8f : 4f;
                if(OfficialLeads && phase is (PreMatchStage.ArenaIntro or PreMatchStage.TeamWalkout))
                {
                    // Officials lead out of the shared centre aisle, clear of both team routes.
                    float advance=1.88f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(.06f,3.56f,collection));
                    if(i==1) advance=.74f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(0,1.15f,collection))
                        +1.14f*Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.98f,3.66f,collection));
                    point=officialMarks[i]-Vector3.forward*(1.88f-advance);
                }
                float travel=Vector3.Distance(previousOfficialFeet[i],point);
                previousOfficialFeet[i]=point;
                official.position=point;
                var gaze=point+Vector3.forward*3f+Vector3.up*1.58f+Vector3.right*(.48f*Mathf.Sin(elapsed*.93f+i*3));
                if(OfficialLeads && i==1 && collection>.18f && collection<2.3f) gaze=Gallery.Pickup;
                motion.CeremonyStep=delta;
                motion.AnimateMatchOfficial(travel<.35f?travel:0f,1f,point.y,gaze,default);
                if(OfficialLeads && i==1) Gallery.Sample(phase,collection,motion.CeremonyHand,point);
            }
        }

        private static Vector3 WalkoutPoint(Vector3 entry, Vector3 corner, Vector3 mark, float route, float bend = .58f)
        {
            float before = bend - .06f, after = bend + .06f;
            if (route < before) return Vector3.Lerp(entry, corner, route / bend);
            if (route > after) return Vector3.Lerp(corner, mark, (route - bend) / (1f - bend));
            Vector3 a = Vector3.Lerp(entry, corner, before / bend);
            Vector3 b = Vector3.Lerp(corner, mark, (after - bend) / (1f - bend));
            float t = Mathf.InverseLerp(before, after, route);
            return Vector3.Lerp(Vector3.Lerp(a, corner, t), Vector3.Lerp(corner, b, t), t);
        }

        public void Dispose()
        {
            if (teams != null)
                foreach (var team in teams)
                    if (team != null)
                        foreach (var athlete in team) athlete?.Dispose();
            if(stage!=null) {stage.SetActive(false);Object.Destroy(stage);}
            Gallery?.Dispose();
            if(pennantMesh!=null) Object.Destroy(pennantMesh);
            foreach (var material in castMaterials.Values) Object.Destroy(material);
            castMaterials.Clear();
        }
    }
}

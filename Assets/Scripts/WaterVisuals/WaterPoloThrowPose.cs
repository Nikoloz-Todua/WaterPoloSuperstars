using UnityEngine;
using Unity.Profiling;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    internal readonly struct DefensiveHand
    {
        internal readonly Vector3 Palm, Normal, Forearm;
        internal readonly float Weight;

        internal DefensiveHand(Vector3 palm, Vector3 normal, Vector3 forearm, float weight = 0f) =>
            (Palm, Normal, Forearm, Weight) = (palm, normal, forearm, weight);

        internal DefensiveHand WithWeight(float weight) => new(Palm, Normal, Forearm, weight);

        internal bool Sweep(DefensiveHand previous, Vector3 from, Vector3 to, float radius,
            out float time, out Vector3 skin, out bool palm)
        {
            time = float.PositiveInfinity;
            skin = default;
            palm = false;
            if (Weight < .40f) return false;
            if (previous.Weight < .40f) previous = this;
            Vector3 palmFrom = previous.Palm - previous.Normal * .020f;
            Vector3 palmTo = Palm - Normal * .020f;
            if (GoalkeeperPositioning.SweptContact(from, to, palmFrom, palmTo, radius + .023f, out float padTime))
            {
                time = padTime;
                skin = Vector3.Lerp(palmFrom, palmTo, time);
                palm = true;
            }
            if (GoalkeeperPositioning.SweptContact(from, to, previous.Forearm, Forearm, radius + .040f, out float armTime) && armTime < time)
            {
                time = armTime;
                skin = Vector3.Lerp(previous.Forearm, Forearm, time);
                palm = false;
            }
            return !float.IsPositiveInfinity(time);
        }
    }

    internal enum BallGripContext { Carry, Restart, Water }

    /// <summary>Solves the final throwing arm and palm on the in-place aquatic rig.</summary>
    internal sealed class WaterPoloThrowPose
    {
        private static readonly Vector3 Up = Vector3.up;
        private static readonly ProfilerMarker ArmCost = new(ProfilerCategory.Animation, "Water Polo Arm Contact");
        private static readonly ProfilerMarker FingerCost = new(ProfilerCategory.Animation, "Water Polo Calibrated Fingers");
        private readonly Transform upper, forearm, wrist, chest, neck, head;
        private readonly Transform clavicle;
        private readonly AthletePoseCorrectives correctives;
        private readonly Transform leftUpper, leftForearm, leftWrist;
        private readonly Vector3 palmLocal, leftPalmLocal, palmNormalLocal, fingerAxisLocal;
        private readonly Quaternion upperFrame, forearmFrame, handFrame, headFrame, restWrist;
        private readonly Quaternion leftHandFrame;
        private readonly FingerJoint[] fingers;
        private readonly CalibratedJoint[] gripJoints;
        private readonly Vector3 gripPalmLocal, waterPalmLocal;
        private readonly DefensiveArm defenseRight, defenseLeft;
        private float keeperLeftWeight, keeperRightWeight;
        private Vector3 contactPalmLocal;
        private readonly bool hasWaterFit;
        private bool HasCalibratedGrip => gripJoints != null;
        private bool posedFingers;

        private readonly struct CalibratedJoint
        {
            public readonly Transform Bone;
            public readonly AthleteBallGripCalibration.Finger Fit;
            public readonly float CurlStart, CurlFull, RestCurl, ReleaseLead, KeeperSurfaceRelaxation;

            public CalibratedJoint(Transform bone, AthleteBallGripCalibration.Finger fit, Transform hand)
            {
                Bone = bone;
                Fit = fit;
                bool proximal = bone.parent == hand;
                bool middle = !proximal && bone.parent.parent == hand;
                CurlStart = proximal ? 0f : middle ? .10f : .24f;
                CurlFull = proximal ? .88f : middle ? .95f : 1f;
                bool thumb = bone.name.StartsWith("thumb_", System.StringComparison.Ordinal);
                bool ring = bone.name.StartsWith("ring_", System.StringComparison.Ordinal);
                RestCurl = thumb ? .8f : proximal ? 2f : middle ? 3f : 1.5f;
                ReleaseLead = thumb || bone.name.StartsWith("pinky_", System.StringComparison.Ordinal) ? .22f :
                    ring ? .13f : .04f;
                KeeperSurfaceRelaxation = thumb ? .18f : ring ? .017f : .006f;
            }
        }

        private readonly struct FingerJoint
        {
            public readonly Transform Bone;
            public readonly Quaternion Rest;
            public readonly Vector3 CurlAxis, SpreadAxis;
            public readonly float Curl, Spread;

            public FingerJoint(Transform bone, Vector3 curlAxis, Vector3 spreadAxis, float curl, float spread)
            {
                Bone = bone;
                Rest = bone.localRotation;
                CurlAxis = bone.parent.InverseTransformDirection(curlAxis);
                SpreadAxis = bone.parent.InverseTransformDirection(spreadAxis);
                Curl = curl;
                Spread = spread;
            }
        }

        private readonly struct ArmPose
        {
            public readonly Vector3 Ball, Pole, Fingers, Palm;

            public ArmPose(Vector3 ball, Vector3 pole, Vector3 fingers, Vector3 palm)
            {
                Ball = ball;
                Pole = pole;
                Fingers = fingers;
                Palm = palm;
            }

            public static ArmPose Blend(ArmPose a, ArmPose b, float weight, bool preserveFrame = false)
            {
                Vector3 ball = Vector3.Lerp(a.Ball, b.Ball, weight), pole = Vector3.Lerp(a.Pole, b.Pole, weight);
                if (!preserveFrame)
                    return new ArmPose(ball, pole, Vector3.Slerp(a.Fingers, b.Fingers, weight), Vector3.Slerp(a.Palm, b.Palm, weight));
                var rotation = Quaternion.Slerp(a.Frame, b.Frame, weight);
                return new ArmPose(ball, pole, rotation * Vector3.forward, rotation * Up);
            }

            Quaternion Frame => Quaternion.LookRotation(Vector3.ProjectOnPlane(Fingers, Palm), Palm);
        }

        private static readonly ArmPose Low = new ArmPose(
            new Vector3(.27f, -.14f, .36f), new Vector3(.39f, -.28f, .06f),
            new Vector3(.14f, -.10f, 1f), new Vector3(.02f, -1f, -.11f));
        private static readonly ArmPose FieldCarry = new ArmPose(
            new Vector3(.33f, .065f, .34f), new Vector3(.40f, -.20f, .22f),
            new Vector3(.17f, .92f, -.32f), new Vector3(.17f, .48f, .86f));
        private static readonly ArmPose FieldMovingCarry = new ArmPose(
            new Vector3(.35f, -.015f, .38f), new Vector3(.42f, -.24f, .20f),
            new Vector3(.14f, .90f, -.38f), new Vector3(.04f, .50f, .86f));
        private static readonly ArmPose RaisedCarry = new ArmPose(
            new Vector3(.34f, .29f, .16f), new Vector3(.44f, -.005f, .08f),
            new Vector3(.12f, .96f, -.17f), new Vector3(.18f, .24f, .95f));
        private static readonly ArmPose WaterCarry = new ArmPose(
            new Vector3(.37f, -.22f, .40f), new Vector3(.44f, -.23f, .06f),
            new Vector3(.03f, -.12f, 1f), new Vector3(.10f, -.98f, -.14f));
        private static readonly ArmPose RestartCarry = new ArmPose(
            new Vector3(.29f, .13f, .31f), new Vector3(.41f, -.17f, .13f),
            new Vector3(.14f, .86f, -.33f), new Vector3(.16f, .51f, .84f));
        private static readonly ArmPose SupportedLow = new ArmPose(
            new Vector3(.29f, .01f, .37f), new Vector3(.43f, -.31f, .06f),
            new Vector3(.08f, .20f, .98f), new Vector3(.08f, .98f, -.28f));
        private static readonly ArmPose ReadyCarry = new ArmPose(
            new Vector3(.34f, .06f, .18f), new Vector3(.40f, -.16f, -.04f),
            new Vector3(.16f, .62f, .87f), new Vector3(.08f, .34f, -.88f));
        private static readonly ArmPose Load = new ArmPose(
            new Vector3(.32f, .38f, -.43f), new Vector3(.46f, .16f, -.30f),
            new Vector3(.14f, 1f, .24f), new Vector3(.14f, .30f, -.91f));
        private static readonly ArmPose FakeInward = new ArmPose(
            new Vector3(.055f, .36f, -.34f), new Vector3(.41f, .19f, -.18f),
            new Vector3(.14f, 1f, .19f), new Vector3(.16f, .20f, -.97f));
        private static readonly ArmPose FakeOutward = new ArmPose(
            new Vector3(.69f, .33f, -.39f), new Vector3(.60f, .16f, -.26f),
            new Vector3(.12f, 1f, .11f), new Vector3(.55f, .27f, -.79f));
        private static readonly ArmPose SupportedFakeInward = new ArmPose(
            new Vector3(.16f, .34f, -.13f), new Vector3(.43f, .12f, -.17f),
            new Vector3(.05f, 1f, -.19f), new Vector3(.06f, .24f, 1f));
        private static readonly ArmPose SupportedFakeOutward = new ArmPose(
            new Vector3(.57f, .34f, -.15f), new Vector3(.56f, .12f, -.16f),
            new Vector3(.20f, .92f, -.21f), new Vector3(.25f, .28f, .90f));
        private static readonly ArmPose CompactLoad = new ArmPose(
            new Vector3(.34f, .24f, -.20f), new Vector3(.45f, .12f, -.16f),
            new Vector3(.07f, 1f, .37f), new Vector3(.16f, .49f, -.69f));
        private static readonly ArmPose RearSupportLoad = new ArmPose(
            new Vector3(.34f, .32f, -.16f), new Vector3(.50f, .10f, -.16f),
            new Vector3(-.09f, 1f, -.13f), new Vector3(.20f, .12f, .94f));
        private static readonly ArmPose RearSupportCompact = new ArmPose(
            new Vector3(.31f, .26f, -.07f), new Vector3(.46f, .10f, -.10f),
            new Vector3(-.05f, 1f, -.17f), new Vector3(.17f, .16f, .96f));
        private static readonly ArmPose FieldShotLoad = new ArmPose(
            new Vector3(.34f, .35f, -.24f), new Vector3(.50f, .19f, -.28f),
            new Vector3(.05f, .91f, -.30f), new Vector3(.16f, .41f, .90f));
        private static readonly ArmPose DeepShotLoad = new ArmPose(
            new Vector3(.37f, .34f, -.49f), new Vector3(.53f, .15f, -.24f),
            new Vector3(.05f, .83f, -.54f), new Vector3(.23f, .50f, .85f));
        private static readonly ArmPose HipShotLoad = new ArmPose(
            new Vector3(.42f, -.37f, .13f), new Vector3(.46f, -.27f, -.14f),
            new Vector3(.16f, -.11f, .98f), new Vector3(.15f, -.94f, .28f));
        private static readonly ArmPose FieldPassLoad = new ArmPose(
            new Vector3(.32f, .27f, -.13f), new Vector3(.48f, .13f, -.20f),
            new Vector3(.13f, .92f, -.24f), new Vector3(.15f, .37f, .92f));
        private static readonly ArmPose Overarm = new ArmPose(
            new Vector3(.14f, .49f, .44f), new Vector3(.25f, .28f, .03f),
            new Vector3(0f, .89f, .38f), new Vector3(.04f, .33f, 1f));
        private static readonly ArmPose FittedOverarm = new ArmPose(
            new Vector3(.23f, .46f, .45f), new Vector3(.47f, .26f, .19f),
            new Vector3(.02f, .75f, .66f), new Vector3(.04f, .31f, 1f));
        private static readonly ArmPose ExtendedShot = new ArmPose(
            new Vector3(.24f, .44f, .52f), new Vector3(.46f, .24f, .21f),
            new Vector3(.04f, .68f, .74f), new Vector3(.05f, .29f, 1f));
        private static readonly ArmPose PushPass = new ArmPose(
            new Vector3(.25f, .30f, .48f), new Vector3(.36f, .14f, .02f),
            new Vector3(.12f, .86f, .42f), new Vector3(.04f, .24f, 1f));
        private static readonly ArmPose ShortPass = new ArmPose(
            new Vector3(.24f, .34f, .46f), new Vector3(.42f, .18f, .19f),
            new Vector3(.09f, .84f, .44f), new Vector3(.05f, .20f, 1f));
        private static readonly ArmPose PassFollow = new ArmPose(
            new Vector3(.27f, .08f, .36f), new Vector3(.35f, .02f, .09f),
            new Vector3(-.06f, .14f, 1f), new Vector3(.07f, -.84f, .34f));
        private static readonly ArmPose Follow = new ArmPose(
            new Vector3(.03f, .05f, .53f), new Vector3(.29f, -.03f, .08f),
            new Vector3(-.14f, -.32f, 1f), new Vector3(.04f, -.94f, .43f));

        public bool Ready => upper != null && forearm != null && wrist != null && chest != null && head != null;
        internal bool UsesHandCalibration => HasCalibratedGrip;

        public WaterPoloThrowPose(Animator rig, Vector3 facing, AthleteBallGripCalibration.Hand grip = null,
            AthleteBallGripCalibration.Hand leftGrip = null)
        {
            upper = rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            clavicle = rig.GetBoneTransform(HumanBodyBones.RightShoulder);
            forearm = rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            wrist = rig.GetBoneTransform(HumanBodyBones.RightHand);
            chest = rig.GetBoneTransform(HumanBodyBones.Chest);
            head = rig.GetBoneTransform(HumanBodyBones.Head);
            neck = rig.GetBoneTransform(HumanBodyBones.Neck);
            leftUpper = rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftForearm = rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            leftWrist = rig.GetBoneTransform(HumanBodyBones.LeftHand);
            if (!Ready) return;

            upperFrame = FrameAt(upper, forearm, facing);
            forearmFrame = FrameAt(forearm, wrist, facing);
            restWrist = Quaternion.Inverse(forearm.rotation) * wrist.rotation;
            headFrame = Quaternion.Inverse(head.rotation) * Quaternion.LookRotation(facing, Up);

            // The shipped rig keeps these landmarks even where the Humanoid Avatar omits finger channels.
            Transform index = wrist.Find("index_01_r");
            Transform pinky = wrist.Find("pinky_01_r");
            Vector3 indexLocal = index != null ? index.localPosition : new Vector3(0f, .12f, .035f);
            Vector3 pinkyLocal = pinky != null ? pinky.localPosition : new Vector3(0f, .10f, -.035f);
            Vector3 knuckles = (indexLocal + pinkyLocal) * .5f;
            Vector3 legacyFingerAxis = knuckles.normalized;
            Vector3 legacyPalmNormal = Vector3.Cross(legacyFingerAxis, indexLocal - pinkyLocal).normalized;
            fingerAxisLocal = grip != null && grip.fingerDirection.sqrMagnitude > .5f
                ? grip.fingerDirection.normalized : knuckles.normalized;
            palmNormalLocal = grip != null && grip.palmNormal.sqrMagnitude > .5f
                ? Vector3.ProjectOnPlane(grip.palmNormal, fingerAxisLocal).normalized
                : Vector3.Cross(fingerAxisLocal, indexLocal - pinkyLocal).normalized;
            handFrame = Quaternion.LookRotation(fingerAxisLocal, palmNormalLocal);
            leftHandFrame = PalmFrame(leftWrist, "l");
            palmLocal = knuckles * .64f + palmNormalLocal * .013f;
            if (grip?.joints != null)
            {
                var bindings = new System.Collections.Generic.List<CalibratedJoint>(grip.joints.Length);
                foreach (var joint in grip.joints)
                {
                    var bone = FindFinger(wrist, joint.bone);
                    if (bone != null) bindings.Add(new CalibratedJoint(bone, joint, wrist));
                }
                if (bindings.Count == grip.joints.Length && bindings.Count > 0) gripJoints = bindings.ToArray();
            }
            gripPalmLocal = HasCalibratedGrip ? grip.palm : palmLocal;
            hasWaterFit = HasCalibratedGrip && grip.hasSurfaceFit;
            waterPalmLocal = hasWaterFit ? grip.surfacePalm : gripPalmLocal;
            contactPalmLocal = gripPalmLocal;
            if (HasCalibratedGrip) rig.TryGetComponent(out correctives);
            Transform leftIndex = leftWrist != null ? leftWrist.Find("index_01_l") : null;
            Transform leftPinky = leftWrist != null ? leftWrist.Find("pinky_01_l") : null;
            if (leftIndex != null && leftPinky != null)
                leftPalmLocal = (leftIndex.localPosition + leftPinky.localPosition) * .32f + leftHandFrame * Up * .013f;
            defenseRight = new DefensiveArm(clavicle, upper, forearm, wrist, handFrame, gripPalmLocal, grip, facing);
            if (leftUpper != null && leftForearm != null && leftWrist != null)
                defenseLeft = new DefensiveArm(rig.GetBoneTransform(HumanBodyBones.LeftShoulder), leftUpper,
                    leftForearm, leftWrist, leftHandFrame, leftPalmLocal, leftGrip, facing);
            var joints = new System.Collections.Generic.List<FingerJoint>(12);
            string[] digits = { "index", "middle", "ring", "pinky" };
            float[] spread = { -8f, -2f, 4f, 12f };
            Vector3 normal = wrist.TransformDirection(palmNormalLocal);
            Vector3 fan = wrist.TransformDirection(fingerAxisLocal);
            Vector3 curl = Vector3.Cross(fan, normal).normalized;
            for (int digit = 0; digit < digits.Length; digit++)
            {
                Transform bone = wrist.Find(digits[digit] + "_01_r");
                for (int joint = 0; bone != null && joint < 3; joint++)
                {
                    joints.Add(new FingerJoint(bone, curl, normal, joint == 0 ? 7f : 13f,
                        joint == 0 ? spread[digit] : 0f));
                    bone = joint < 2 ? bone.Find(digits[digit] + (joint == 0 ? "_02_r" : "_03_r")) : null;
                }
            }
            fingers = joints.ToArray();
        }

        public Vector3 PalmPosition => wrist.TransformPoint(palmLocal);
        public Vector3 ContactPalmPosition => wrist.TransformPoint(contactPalmLocal);
        public Vector3 UpperTorso => chest.position;
        public Vector3 PalmDirection => wrist.TransformDirection(palmNormalLocal);
        public Vector3 Grip(float radius) =>
            ContactPalmPosition + PalmDirection * radius;
        internal bool ReachesSurfaceBall { get; private set; }
        public void ResetContactCorrection() => correctives?.SetFieldContactWeight(0f);

        public bool CanReceive(Vector3 target, Vector3 facing, Vector3 velocity, float radius)
        {
            Vector3 palm = ReceptionNormal(velocity);
            Vector3 fingers = Vector3.ProjectOnPlane(CatchFingers(facing), palm).normalized;
            Quaternion hand = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(handFrame);
            Vector3 pivot = HasCalibratedGrip ? gripPalmLocal : palmLocal;
            Vector3 wantedWrist = target - hand * Vector3.Scale(pivot, wrist.lossyScale) - palm * radius;
            Vector3 shoulder = chest.position + CatchTorso(facing, velocity, target, 1f, 1f) * (upper.position - chest.position);
            float arm = Vector3.Distance(upper.position, forearm.position) + Vector3.Distance(forearm.position, wrist.position);
            return (wantedWrist - shoulder).sqrMagnitude <= arm * arm &&
                (target - head.position).sqrMagnitude >= (radius + .095f) * (radius + .095f);
        }

        public void ResetFingers()
        {
            defenseRight?.ResetDigits();
            defenseLeft?.ResetDigits();
            if (!posedFingers) return;
            foreach (var joint in fingers) joint.Bone.localRotation = joint.Rest;
            if (HasCalibratedGrip)
                foreach (var joint in gripJoints) joint.Bone.localRotation = joint.Fit.rest;
            posedFingers = false;
        }

        private static Transform FindFinger(Transform root, string name)
        {
            foreach (Transform child in root)
            {
                if (child.name == name) return child;
                var found = FindFinger(child, name);
                if (found != null) return found;
            }
            return null;
        }

        private void PoseContactFingers(float closure, float weight, float surface = 0f, float release = 0f,
            float keeperSurface = 0f)
        {
            if (!HasCalibratedGrip)
            {
                PoseFingers(.12f + .58f * closure, weight);
                return;
            }
            using var measurement = FingerCost.Auto();
            foreach (var joint in gripJoints)
            {
                var fit = joint.Fit;
                float wrap = release > 0f ? closure * (1f - Ease(Mathf.InverseLerp(
                    .25f - joint.ReleaseLead, .85f - joint.ReleaseLead, release))) : closure;
                // The base joints cradle first. The last phalanges finish the wrap.
                float curl = Ease(Mathf.InverseLerp(joint.CurlStart, joint.CurlFull, wrap));
                float spread = Mathf.Lerp(fit.openSpread, Mathf.Lerp(fit.spread, fit.surfaceSpread, surface), Ease(wrap));
                float flex = Mathf.Lerp(fit.curl, fit.surfaceCurl, surface);
                // The keeper's closer palm crease needs slightly less wrap at the fingertips.
                flex *= 1f - keeperSurface * joint.KeeperSurfaceRelaxation;
                Quaternion target = Quaternion.AngleAxis(spread, fit.spreadAxis) *
                    Quaternion.AngleAxis(Mathf.Lerp(joint.RestCurl, flex, curl), fit.curlAxis) * fit.rest;
                joint.Bone.localRotation = Quaternion.Slerp(joint.Bone.localRotation, target, weight);
            }
            posedFingers = true;
        }

        private void PoseFingers(float curl, float spread)
        {
            foreach (var joint in fingers)
                joint.Bone.localRotation = Quaternion.AngleAxis(joint.Spread * spread, joint.SpreadAxis) *
                    Quaternion.AngleAxis(joint.Curl * curl, joint.CurlAxis) * joint.Rest;
            posedFingers = true;
        }

        internal void ClearReleasedBall(Vector3 center, float radius, float follow)
        {
            if (!hasWaterFit || follow > .53f || (wrist.position - center).sqrMagnitude > .32f * .32f) return;
            using var measurement = ArmCost.Auto();
            Quaternion rotation = wrist.rotation;
            Vector3 elbow = forearm.position;
            for (int i = 0; i < 2; i++)
            {
                float nearest = radius + .009f;
                foreach (var joint in gripJoints)
                    nearest = Mathf.Min(nearest, Vector3.Distance(joint.Bone.TransformPoint(joint.Fit.clearancePoint), center));
                float depth = radius + .009f - nearest;
                if (depth <= .001f) break;
                // Preserve the wrist orientation and the elbow line. The hand
                // withdraws from the departing sphere after the physics launch.
                Vector3 away = (wrist.position - center).normalized;
                Reach(upper, forearm, wrist, wrist.position + away * Mathf.Min(depth * 1.30f, .048f), elbow, 1f);
                wrist.rotation = rotation;
            }
        }

        public void Look(Vector3 facing, Vector3 aim, float blend, float maxYaw)
        {
            if (head == null || aim.sqrMagnitude < .001f || blend <= 0f) return;
            Vector3 flat = Vector3.ProjectOnPlane(aim, Up);
            if (flat.sqrMagnitude < .001f) return;
            float yaw = Mathf.Clamp(Vector3.SignedAngle(facing, flat, Up), -maxYaw, maxYaw);
            float pitch = Mathf.Clamp(Mathf.Atan2(aim.y, flat.magnitude) * Mathf.Rad2Deg, -14f, 19f);
            Vector3 glance = Quaternion.AngleAxis(yaw, Up) * facing;
            Quaternion look = Quaternion.LookRotation(glance + Up * Mathf.Tan(pitch * Mathf.Deg2Rad), Up);
            var target = Quaternion.Slerp(head.rotation, look * Quaternion.Inverse(headFrame), blend);
            // Carry part of the gaze through the neck without moving the throwing chain.
            if (neck != null)
            {
                var delta = Quaternion.Slerp(Quaternion.identity, target * Quaternion.Inverse(head.rotation), .34f);
                neck.rotation = Quaternion.RotateTowards(Quaternion.identity, delta, 12f) * neck.rotation;
            }
            head.rotation = target;
        }

        public void Apply(float radius, float surfaceHeight, Vector3 facing, Vector3 aim, float loadWeight, float gather,
            Vector3 gatherPoint, ThrowMotion motion, float phase, float follow, float readyCarry = 0f,
            Vector3 gatherArrival = default, float lateralLean = 0f, PumpPose pump = default, bool supportFromBehind = false,
            bool limitUpperArmRoll = false, BallGripContext context = BallGripContext.Carry, ReceivePose receive = default,
            ShotPresentation shot = default, float protectedHeight = 0f)
        {
            ReachesSurfaceBall = false;
            Quaternion facingFrame = Quaternion.LookRotation(facing, Up);
            float yaw = Mathf.Clamp(Vector3.SignedAngle(facing, aim, Up), -45f, 45f);
            bool backhand = motion == ThrowMotion.CenterBackhand;
            bool stepOut = motion == ThrowMotion.CenterStepOut;
            bool turning = motion == ThrowMotion.CenterTurn;
            bool fieldArm = HasCalibratedGrip && !backhand && !stepOut && !turning;
            bool dryContact = fieldArm && receive.Active && follow <= 0f;
            ArmPose Blend(ArmPose a, ArmPose b, float amount) => ArmPose.Blend(a, b, amount, fieldArm);
            if (backhand) yaw = 0f;
            bool compact = motion is ThrowMotion.QuickShot or ThrowMotion.CompactPass or ThrowMotion.CenterStepOut or ThrowMotion.CenterBackhand;
            bool pass = motion == ThrowMotion.CompactPass || motion == ThrowMotion.LongPass;
            bool overarmShot = fieldArm && shot.Active && motion is ThrowMotion.None or ThrowMotion.Shot or ThrowMotion.SurfaceShot;
            float shoulderLoad = overarmShot ? Ease(Mathf.InverseLerp(.19f, .92f, shot.Effort)) : 0f;
            float hipLoad = overarmShot ? shot.LowLoad * (1f - Ease(Mathf.InverseLerp(0f, .42f, phase))) : 0f;
            ArmPose shotLoad = Blend(FieldShotLoad, DeepShotLoad, shoulderLoad);
            bool fittedOverarm = HasCalibratedGrip && motion is
                ThrowMotion.QuickShot or ThrowMotion.Shot or ThrowMotion.SurfaceShot or ThrowMotion.CompactPass or ThrowMotion.LongPass;
            bool rearSupport = supportFromBehind && pump.Load <= .01f && motion is
                ThrowMotion.None or ThrowMotion.QuickShot or ThrowMotion.Shot or ThrowMotion.CompactPass or ThrowMotion.LongPass;
            ArmPose load = rearSupport ? (compact ? RearSupportCompact : RearSupportLoad) : (compact ? CompactLoad : Load);
            if (fittedOverarm) load = compact || pass ? FieldPassLoad : shotLoad;
            ArmPose release = pass ? PushPass : fittedOverarm ? FittedOverarm : Overarm;
            if (overarmShot && motion != ThrowMotion.None) release = Blend(FittedOverarm, ExtendedShot, .76f);
            if (fittedOverarm && motion == ThrowMotion.CompactPass) release = ShortPass;
            if (backhand)
            {
                load = new ArmPose(new Vector3(.33f,.26f,.30f), new Vector3(.44f,.02f,.13f),
                    new Vector3(.36f,.95f,.04f),new Vector3(.29f,.15f,-.95f));
                release = new ArmPose(new Vector3(.48f,.38f,-.37f),new Vector3(.54f,.17f,-.02f),
                    new Vector3(.30f,.72f,-.63f),new Vector3(.05f,.66f,-.76f));
            }
            else if (stepOut) release = new ArmPose(new Vector3(.28f,.41f,.46f),new Vector3(.33f,.13f,.04f),
                PushPass.Fingers,Overarm.Palm);
            if (motion == ThrowMotion.Lob)
                release = Blend(release, new ArmPose(new Vector3(.16f, .54f, .30f),
                    Overarm.Pole, Overarm.Fingers, Overarm.Palm), .7f);

            ArmPose carry = context == BallGripContext.Water ? WaterCarry :
                context == BallGripContext.Restart ? RestartCarry : FieldCarry;
            if (fieldArm && context == BallGripContext.Carry && protectedHeight > 0f)
                carry = Blend(carry, RaisedCarry, protectedHeight);
            ArmPose pose = Blend(Blend(fieldArm ? carry : HasCalibratedGrip ? SupportedLow : Low,
                fieldArm ? FieldMovingCarry : ReadyCarry, readyCarry),
                fieldArm ? shotLoad : rearSupport ? RearSupportLoad : Load, loadWeight);
            float departure = Mathf.Lerp(readyCarry, 1f, loadWeight);
            float shoulderTurn = (overarmShot ? Mathf.Lerp(19f, 34f, shoulderLoad) : fieldArm ? -23f : -16f) * loadWeight;
            float shoulderRoll = fieldArm ? -4f * loadWeight : 0f;
            float shoulderLean = 0f;
            float weight = 1f;
            bool fromPump = pump.Load > .01f;
            if (fromPump)
            {
                var inward = fieldArm ? SupportedFakeInward : FakeInward;
                var outward = fieldArm ? SupportedFakeOutward : FakeOutward;
                ArmPose pumpArm = Blend(inward, outward, pump.Lateral);
                float widening = (outward.Ball.x - inward.Ball.x) * (pump.Span - 1f) * (pump.Lateral - .5f);
                Vector3 scullSpace = new Vector3(widening, -.055f * pump.Intensity * pump.Lateral,
                    .068f * pump.Intensity * pump.Lateral);
                pumpArm = new ArmPose(pumpArm.Ball + scullSpace,
                    pumpArm.Pole + Vector3.right * widening * .54f, pumpArm.Fingers, pumpArm.Palm);
                pose = Blend(pose, pumpArm, pump.Load);
                departure = Mathf.Lerp(departure, 1f, pump.Load);
                shoulderTurn = Mathf.Lerp(shoulderTurn,
                    Mathf.Lerp(-17f - 7f * pump.Intensity, -5f + 7f * pump.Intensity, pump.Lateral), pump.Load);
                shoulderRoll = (-4f - 6f * pump.Intensity) * pump.Lateral * pump.Load;
                shoulderLean = (6f * pump.Lateral + pump.Intensity * (6f - 21f * pump.Lateral)) * pump.Load;
            }
            if (motion != ThrowMotion.None)
            {
                if (follow > 0f)
                {
                    ArmPose end = backhand ? new ArmPose(new Vector3(.38f,.05f,-.48f),release.Pole,
                        new Vector3(.04f,-.39f,-1f),new Vector3(.20f,-.92f,-.14f)) : fittedOverarm && pass ? PassFollow : Follow;
                    pose = Blend(release, end, fittedOverarm && pass ? Ease(Mathf.Sqrt(follow)) : Ease(follow));
                    departure = 1f;
                    shoulderTurn = backhand ? Mathf.Lerp(-19f, -9f, follow) :
                        Mathf.Lerp(13f, 29f, follow) * (overarmShot ? -1f : 1f);
                    shoulderRoll = (fittedOverarm ? 11f : 6f) * Ease(follow);
                    weight = 1f - Ease(Mathf.InverseLerp(.37f, 1f, follow));
                }
                else if (fromPump)
                {
                    // Follow the evaluated fake, with a short reload only for a rear-loaded shot.
                    float reload = motion == ThrowMotion.Shot ? Mathf.Lerp(.26f, .53f, shoulderLoad) : .10f;
                    ArmPose driveFrom = Blend(pose, load, reload);
                    if (phase < .29f) pose = Blend(pose, driveFrom, Ease(phase / .29f));
                    else pose = Blend(driveFrom, release, Ease(Mathf.InverseLerp(.29f, 1f, phase)));
                    float acceleration = Ease(Mathf.InverseLerp(.22f, 1f, phase));
                    if (overarmShot)
                        shoulderTurn = Mathf.Lerp(shoulderTurn, Mathf.Lerp(12f, 23f, shoulderLoad), Ease(phase / .29f));
                    shoulderTurn = Mathf.Lerp(shoulderTurn, overarmShot ? -13f : 13f, acceleration);
                    shoulderRoll = Mathf.Lerp(shoulderRoll, 5f, acceleration);
                    shoulderLean *= 1f - acceleration;
                    departure = Mathf.Lerp(departure, 1f, Ease(phase * 3f));
                }
                else
                {
                    float loadEnd = fittedOverarm ? (compact ? .32f : pass ? .43f :
                        Mathf.Lerp(.52f, .37f, loadWeight) + hipLoad * .07f)
                        : compact ? .48f : .64f;
                    float acceleration = Ease(Mathf.InverseLerp(loadEnd, 1f, phase));
                    pose = phase < loadEnd
                        ? Blend(pose, load, Ease(phase / loadEnd))
                        : Blend(load, release, acceleration);
                    if (fittedOverarm && phase >= loadEnd)
                    {
                        float elbowDrive = Ease(Mathf.InverseLerp(loadEnd, .88f, phase));
                        pose = new ArmPose(pose.Ball, Vector3.Lerp(load.Pole, release.Pole, elbowDrive), pose.Fingers, pose.Palm);
                    }
                    departure = Mathf.Lerp(departure, 1f, Ease(Mathf.InverseLerp(0f, loadEnd, phase)));
                    float twist = fittedOverarm ? (compact ? 14f : pass ? 21f : Mathf.Lerp(27f, 37f, shoulderLoad)) :
                        (compact ? 13f : pass ? 18f : 28f);
                    float drive = fittedOverarm ? Ease(Mathf.InverseLerp(loadEnd - (overarmShot ? .17f : .10f), .82f, phase)) : acceleration;
                    float turnSign = overarmShot ? 1f : -1f;
                    shoulderTurn = Mathf.Lerp(shoulderTurn, turnSign * twist, Ease(Mathf.InverseLerp(0f, loadEnd, phase))) *
                        (1f - drive) - turnSign * 13f * drive;
                    if (backhand) shoulderTurn = Mathf.Lerp(12f,-19f,acceleration) * Ease(phase * 5f);
                    if (turning) shoulderTurn += (1f - acceleration) * Mathf.Clamp(-yaw * .40f,-16f,16f) * Ease(phase * 5f);
                    shoulderRoll = Mathf.Lerp(-4f, fittedOverarm && !pass ? 9f : 5f, drive) * Mathf.Clamp01(phase * 7f);
                }
            }

            if (hipLoad > 0f)
            {
                pose = Blend(pose, HipShotLoad, hipLoad);
                shoulderTurn = Mathf.Lerp(shoulderTurn, 12f, hipLoad);
                shoulderLean -= 17f * hipLoad;
                shoulderRoll += 8f * hipLoad;
            }
            bool shooting = motion is ThrowMotion.QuickShot or ThrowMotion.Shot or ThrowMotion.SurfaceShot or
                ThrowMotion.CenterStepOut or ThrowMotion.CenterTurn;
            float leanWeight = shooting ? weight * (follow > 0f ? 1f - follow : Ease(phase)) : 0f;
            float lateral = lateralLean * 13f * leanWeight;
            // A lateral release works around the shoulder line and starts flight at the same hand.
            if (leanWeight > 0f)
            {
                float reachAcross = lateralLean * .13f * leanWeight;
                pose = new ArmPose(pose.Ball + Vector3.right * reachAcross,
                    pose.Pole + Vector3.right * Mathf.Abs(reachAcross) * .34f, pose.Fingers, pose.Palm);
            }
            // A held fake follows the rendered body. Reintroduce aiming yaw only during the throw.
            float bodyRelative = fromPump ? pump.Load * (1f - Ease(phase)) : 0f;
            float armYaw = yaw * (1f - bodyRelative);
            Quaternion throwTorso = Quaternion.AngleAxis(lateral + shoulderLean, facing) *
                Quaternion.AngleAxis((armYaw * .42f + shoulderTurn) * weight, Up) *
                Quaternion.AngleAxis(shoulderRoll * weight, facingFrame * Vector3.right);
            bool wetGather = fieldArm && !dryContact && gather < 1f && gatherArrival.sqrMagnitude < .01f;
            bool keeperWater = context == BallGripContext.Water;
            float scoop = wetGather ? 1f - Ease(Mathf.InverseLerp(0f, .90f, gather)) : 0f;
            float waterCarry = fieldArm && keeperWater
                ? 1f - Mathf.Max(Ease(phase * 3f), Mathf.Max(loadWeight, pump.Load)) : 0f;
            float receiveWeight = dryContact
                ? (1f - Ease(Mathf.InverseLerp(.28f, ReceivePose.SettleEnd, receive.Elapsed))) *
                  (1f - Mathf.Max(Ease(Mathf.InverseLerp(.04f, .46f, phase)), Mathf.Max(pump.Load, loadWeight * .82f)))
                : 0f;
            if (dryContact)
            {
                float yielding = Ease(receive.Elapsed / .16f);
                Vector3 incoming = Vector3.ProjectOnPlane(receive.Incoming, Up).normalized;
                float turnWithBall = Mathf.Clamp(Vector3.Dot(incoming, Vector3.Cross(Up, facing)) * 15f - 11f, -22f, 6f);
                Quaternion absorbTorso = Quaternion.AngleAxis(turnWithBall * yielding, Up) *
                    CatchTorso(facing, receive.Incoming, receive.Point, 1f, 1f);
                throwTorso = Quaternion.Slerp(throwTorso, absorbTorso, receiveWeight);
            }
            else if (scoop > 0f)
                throwTorso = Quaternion.AngleAxis(22f * scoop, Vector3.Cross(Up, facing)) * throwTorso;
            chest.rotation = throwTorso * chest.rotation;
            Quaternion throwFrame = Quaternion.AngleAxis(armYaw * .83f, Up) * facingFrame;
            Vector3 shoulder = upper.position;
            float scale = Mathf.Abs(wrist.lossyScale.y);
            Vector3 target = shoulder + throwFrame * pose.Ball * scale;
            target.y = fieldArm ? Mathf.Max(surfaceHeight + .12f, target.y)
                : Mathf.Lerp(surfaceHeight + (HasCalibratedGrip ? .115f : 0f), target.y, departure);
            target.y = Mathf.Lerp(target.y, surfaceHeight + .012f, waterCarry);
            target.y = Mathf.Lerp(target.y, surfaceHeight - .024f, hipLoad);
            if (overarmShot && (target - head.position).sqrMagnitude < .24f * .24f)
                target += throwFrame * Vector3.right * (.24f - (target - head.position).magnitude);
            Vector3 pole = shoulder + throwFrame * pose.Pole * scale;
            if (gather < 1f && !dryContact)
            {
                float liftHeight = target.y;
                target = Vector3.Lerp(gatherPoint, target, Ease(gather));
                if (wetGather)
                {
                    target.y = Mathf.Lerp(gatherPoint.y, liftHeight, Ease(Mathf.InverseLerp(.26f, 1f, gather)));
                    ReachesSurfaceBall = true;
                }
                if (!wetGather && gatherArrival.sqrMagnitude < .01f)
                    weight *= Mathf.Lerp(.48f, 1f, Ease(gather));
            }

            Vector3 fingers = throwFrame * pose.Fingers;
            Vector3 palm = throwFrame * pose.Palm;
            if (receiveWeight > 0f)
            {
                float speed = Mathf.InverseLerp(3f, 14f, receive.Incoming.magnitude);
                float take = Ease(receive.Elapsed / Mathf.Lerp(.115f, .175f, speed));
                float prepare = Ease(Mathf.InverseLerp(.085f, .29f, receive.Elapsed));
                Vector3 yield = receive.Incoming.normalized * Mathf.Lerp(.065f, .235f, speed);
                // Start at the swept impact, give along the lane, then load the
                // elbow on its own side as an immediate return begins.
                Vector3 position = receive.Point + yield * take + Up * (.034f * take);
                var ready = FieldPassLoad;
                Vector3 held = shoulder + throwFrame * ready.Ball * scale;
                target = Vector3.Lerp(target, Vector3.Lerp(position, held, prepare * .87f), receiveWeight);
                pole = Vector3.Lerp(pole, Vector3.Lerp(CatchPole(facing), shoulder + throwFrame * ready.Pole * scale, take), receiveWeight);
                var receivingHand = Quaternion.LookRotation(
                    Vector3.ProjectOnPlane(CatchFingers(facing), ReceptionNormal(receive.Incoming)), ReceptionNormal(receive.Incoming));
                var preparedHand = Quaternion.LookRotation(throwFrame * ready.Fingers, throwFrame * ready.Palm);
                var actionHand = Quaternion.LookRotation(fingers, palm);
                var hand = Quaternion.Slerp(actionHand, Quaternion.Slerp(receivingHand, preparedHand, prepare), receiveWeight);
                fingers = hand * Vector3.forward;
                palm = hand * Up;
            }
            if (scoop > 0f)
            {
                ReadScoop(facing, gatherPoint, out var scoopFingers, out var scoopPalm, out var scoopPole, keeperWater);
                Quaternion hand = Quaternion.Slerp(Quaternion.LookRotation(Vector3.ProjectOnPlane(fingers, palm), palm),
                    Quaternion.LookRotation(scoopFingers, scoopPalm), scoop);
                fingers = hand * Vector3.forward;
                palm = hand * Up;
                pole = Vector3.Lerp(pole, scoopPole, scoop);
            }
            if (fittedOverarm)
            {
                float turnToRelease = Ease(Mathf.InverseLerp(.59f, 1f, phase)) * (1f - Ease(follow / .48f));
                palm = Vector3.Slerp(palm.normalized, (aim + Up * .07f).normalized, turnToRelease * .73f);
            }
            if (!dryContact && gather < 1f && gatherArrival.sqrMagnitude > .01f)
            {
                float absorb = Ease(gather);
                fingers = Vector3.Slerp(dryContact ? CatchFingers(facing) : Up, fingers, absorb);
                palm = Vector3.Slerp(ReceptionNormal(gatherArrival), palm, absorb);
            }
            float waterFit = hasWaterFit ? Mathf.Max(hipLoad, Mathf.Max(scoop, waterCarry)) : 0f;
            contactPalmLocal = Vector3.Lerp(gripPalmLocal, waterPalmLocal, waterFit);
            if (keeperWater && hasWaterFit)
                contactPalmLocal -= palmNormalLocal * (.0006f * waterFit / scale);
            if (fieldArm)
            {
                float loaded = shoulderLoad * (1f - hipLoad) *
                    (1f - Ease(Mathf.InverseLerp(.44f, .82f, phase))) * Mathf.Max(loadWeight, Ease(phase * 3.5f));
                SolveFieldArm(target, pole, fingers, palm, radius, weight, facing, dryContact, wetGather,
                    Mathf.Lerp(180f, 122f, loaded));
                if (wetGather && gather <= .001f)
                {
                    // At long reach the ball is still ahead of the pocket.
                    // Bring the pads under its approach instead of closing
                    // the surface gap through the ends of the fingers.
                    float gap = Vector3.ProjectOnPlane(target - Grip(radius), Up).magnitude;
                    float clearance = (keeperWater ? .048f : .112f) * Ease(Mathf.InverseLerp(.016f, .105f, gap));
                    if (clearance > .001f)
                    {
                        Quaternion rotation = wrist.rotation;
                        Reach(upper, forearm, wrist, wrist.position + Up * (keeperWater ? clearance : -clearance),
                            forearm.position, 1f);
                        wrist.rotation = rotation;
                    }
                }
            }
            else SolveArm(target, pole, fingers, palm, radius, weight, limitUpperArmRoll);
            float fakeSupport = pump.Intensity * pump.Load * (1f - phase) * .62f;
            if (fittedOverarm || fieldArm && (loadWeight > .01f || fakeSupport > .01f) && !wetGather)
            {
                float support = Mathf.Max(hipLoad * .75f, fittedOverarm ? .55f * weight : loadWeight * .45f);
                BalanceArm(facing, surfaceHeight, Mathf.Max(support, fakeSupport),
                    Mathf.Max(Ease(phase), pump.Lateral * fakeSupport));
            }
            if (gather < 1f && !fieldArm && gatherArrival.sqrMagnitude > .01f)
            {
                Vector3 correction = target - Grip(radius);
                Quaternion hand = wrist.rotation;
                Reach(upper, forearm, wrist, wrist.position + correction, pole, 1f);
                wrist.rotation = hand;
            }
            if (HasCalibratedGrip)
            {
                float closure = dryContact ? Mathf.Lerp(.42f, 1f, Ease(receive.Elapsed / .105f)) : 1f;
                PoseContactFingers(closure, weight, waterFit, follow / .48f, keeperWater ? waterFit : 0f);
            }
            else PoseFingers(follow > 0f ? 1f - weight : .70f, weight);
            Vector3 gaze = backhand ? facing : Vector3.Slerp(aim, facing, bodyRelative * .85f);
            float attention = Mathf.Max(loadWeight, pump.Load);
            gaze.y += Mathf.Lerp(-.09f, .10f, motion != ThrowMotion.None ? .85f : attention);
            Look(facing, gaze, Mathf.Lerp(.45f, .97f, motion != ThrowMotion.None ? weight : attention), 45f);
        }

        private void BalanceArm(Vector3 facing, float surface, float weight, float drive)
        {
            if (leftUpper == null || leftForearm == null || leftWrist == null || weight <= .01f) return;
            Vector3 outside = Vector3.Cross(facing, Up);
            Vector3 shoulder = leftUpper.position;
            Vector3 target = shoulder + outside * Mathf.Lerp(.34f, .26f, drive) +
                facing * Mathf.Lerp(.26f, .17f, drive);
            target.y = Mathf.Max(shoulder.y - .42f, Mathf.Min(shoulder.y - .18f, surface - .025f));
            Vector3 pole = shoulder + outside * .36f - Up * .28f;
            Reach(leftUpper, leftForearm, leftWrist, target, pole, weight);
            OpenHand(leftWrist, leftForearm, leftHandFrame, -Up + facing * .30f, weight * .72f);
        }

        internal void ApproachSurfaceBall(float radius, Vector3 facing, Vector3 point, float amount, bool overBall = false)
        {
            contactPalmLocal = waterPalmLocal;
            chest.rotation = Quaternion.AngleAxis(22f * amount, Vector3.Cross(Up, facing)) * chest.rotation;
            ReadScoop(facing, point, out var fingers, out var palm, out var pole, overBall);
            Vector3 approach = point - facing * (.12f * (1f - amount)) +
                Up * ((overBall ? .075f : -.055f) * (1f - amount));
            SolveFieldArm(approach, pole, fingers, palm, radius, amount, facing, false, true);
            PoseContactFingers(Mathf.Lerp(.06f, .30f, Ease(amount)), amount);
            Look(facing, point - head.position, .45f * amount, 40f);
        }

        internal bool CanScoop(Vector3 point, Vector3 forward, Vector3 root, float radius, bool overBall, float margin)
        {
            // A low lateral reach on the throwing side can extend to the shoulder
            // plane. Across the body the palm must pass in front of the torso.
            Vector3 across = Vector3.Cross(Up, forward);
            Vector3 offset = point - root;
            float lateral = Vector3.Dot(offset, across);
            float ahead = Vector3.Dot(offset, forward);
            float reach = Vector3.Distance(upper.position, forearm.position) + Vector3.Distance(forearm.position, wrist.position);
            float shoulderWidth = Mathf.Clamp(reach * .29f, .13f, .21f);
            float crossBody = Mathf.InverseLerp(0f, shoulderWidth, -lateral);
            if (ahead < Mathf.Lerp(-.045f, .13f, crossBody))
                return false;

            var lean = Quaternion.AngleAxis(22f, across);
            Vector3 shoulder = chest.position + lean * (upper.position - chest.position);
            ReadScoop(forward, point, out var fingers, out var palm, out _, overBall);
            var hand = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(handFrame);
            Vector3 wristTarget = point - hand * (Vector3.Scale(waterPalmLocal, wrist.lossyScale) + palmNormalLocal * radius);
            // The reach solve advances the shoulder from this sample through a
            // clavicle swing and trunk lean. Reserve that reach only in front.
            reach += reach * .18f * Mathf.InverseLerp(shoulderWidth, shoulderWidth * 2.8f, ahead);
            return (wristTarget - shoulder).sqrMagnitude <= (reach + margin) * (reach + margin);
        }

        private void ReadScoop(Vector3 facing, Vector3 contact, out Vector3 fingers, out Vector3 palm, out Vector3 pole,
            bool overBall = false)
        {
            Vector3 side = Vector3.Cross(Up, facing);
            Vector3 lane = Vector3.ProjectOnPlane(contact - upper.position, Up).normalized;
            lane = Vector3.Slerp(facing, lane, .52f);
            palm = (overBall ? -Up - lane * .13f + side * .10f : Up + lane * .27f - side * .22f).normalized;
            fingers = Vector3.ProjectOnPlane(lane + side * .16f, palm).normalized;
            pole = upper.position + side * .40f - Up * (overBall ? .19f : .23f) + facing * .09f;
        }

        public void Receive(float radius, Vector3 facing, Vector3 incoming, Vector3 ballTarget,
            Vector3 lookAt, float weight, float reach)
        {
            contactPalmLocal = gripPalmLocal;
            Vector3 right = Vector3.Cross(Up, facing);
            float height = ballTarget.y - upper.position.y;
            chest.rotation = CatchTorso(facing, incoming, ballTarget, weight, reach) * chest.rotation;
            Vector3 ready = upper.position + facing * .29f + right * .13f +
                Up * Mathf.Clamp(.16f + height * .24f, .05f, .28f);
            Vector3 contact = Vector3.Lerp(ready, ballTarget, reach);
            Vector3 pole = HasCalibratedGrip ? CatchPole(facing) : upper.position + right * .31f - Up * .22f + facing * .15f;
            Vector3 palm = ReceptionNormal(incoming);
            if (HasCalibratedGrip)
                SolveFieldArm(contact, pole, CatchFingers(facing), palm, radius, weight, facing, reach > .5f);
            else
                SolveArm(contact, pole, CatchFingers(facing), palm, radius, weight);
            PoseContactFingers(HasCalibratedGrip ? Mathf.Lerp(.06f, .18f, Ease(reach)) : 0f, weight);
            Look(facing, lookAt - head.position, Mathf.Min(1f, weight * 1.35f), 56f);
        }

        private Vector3 CatchPole(Vector3 facing) =>
            upper.position + Vector3.Cross(Up, facing) * .34f - Up * .17f + facing * .07f;

        private static Vector3 CatchFingers(Vector3 facing) => Up + Vector3.Cross(Up, facing) * .10f;

        private Quaternion CatchTorso(Vector3 facing, Vector3 incoming, Vector3 ball, float weight, float reach)
        {
            float across = Vector3.Dot(ball - upper.position, Vector3.Cross(Up, facing));
            float yaw = Mathf.Clamp(Vector3.SignedAngle(facing, -Vector3.ProjectOnPlane(incoming, Up), Up), -18f, 18f);
            return Quaternion.AngleAxis(yaw * weight * .55f, Up) *
                Quaternion.AngleAxis(Mathf.Clamp(-across * 20f, -10f, 10f) * weight * reach, facing);
        }

        private static Vector3 ReceptionNormal(Vector3 incoming)
        {
            Vector3 horizontal = Vector3.ProjectOnPlane(-incoming, Up);
            float rise = Mathf.Clamp(-incoming.y / Mathf.Max(1f, horizontal.magnitude), -.24f, .48f);
            return (horizontal.normalized + Up * (rise + .12f)).normalized;
        }

        internal DefensiveHand Guard(Vector3 facing, Vector3 target, float amount, bool left, float waterline, float clock,
            float threat)
        {
            using var measurement = ArmCost.Auto();
            Vector3 right = Vector3.Cross(Up, facing);
            Vector3 side = left ? -right : right;
            var arm = left ? defenseLeft : defenseRight;
            if (arm == null) return default;
            Vector3 toward = Vector3.ProjectOnPlane(target - chest.position, Up);
            if (toward.sqrMagnitude < .003f) toward = facing;
            Vector3 lane = Vector3.RotateTowards(facing, toward.normalized, 1.22f, 0f);
            float lean = Mathf.Clamp(Vector3.Dot(lane, right) * 13f, -9f, 9f) * amount;
            chest.rotation = Quaternion.AngleAxis(-lean, facing) * Quaternion.AngleAxis(5f * amount, right) * chest.rotation;
            var support = left ? defenseRight : defenseLeft;
            support?.Scull(facing, -side, waterline, .12f, clock, amount);
            float height = Mathf.Lerp(.34f, .58f, threat);
            Vector3 pad = arm.Shoulder + Up * height + lane * .25f + side * .12f;
            pad = Vector3.Lerp(pad, arm.Shoulder + Vector3.ClampMagnitude(target - arm.Shoulder, .62f), threat * .64f);
            Vector3 pole = arm.Shoulder + side * .32f + lane * .18f - Up * .18f;
            arm.Present(pad, pole, Up + side * .17f, lane, facing, amount);
            Look(facing, target - head.position, amount, 58f);
            return arm.Contact.WithWeight(Vector3.Dot(facing, toward.normalized) >= -.05f ? amount : 0f);
        }

        public void Challenge(Vector3 facing, Vector3 point, float amount)
        {
            Vector3 across = Vector3.Cross(Up, facing);
            Vector3 toward = (point - upper.position).normalized;
            Vector3 pole = upper.position + across * .42f - Up * .23f;
            Vector3 rest = upper.position + facing * .23f + across * .13f - Up * .17f;
            Vector3 target = Vector3.Lerp(rest, point - toward * .075f, amount);
            Reach(upper, forearm, wrist, target, pole, Mathf.Lerp(.55f, 1f, amount) * amount);
            OpenHand(wrist, forearm, handFrame, toward + Up * .26f, amount);
            if (amount > .55f)
            {
                Quaternion handRotation = wrist.rotation;
                Vector3 adjustment = point - toward * .05f - PalmPosition;
                Reach(upper, forearm, wrist, wrist.position + adjustment, pole, Ease((amount - .55f) / .45f));
                wrist.rotation = handRotation;
            }
            Look(facing, point - head.position, amount * .6f, 45f);
        }

        internal bool BallOnLeft(Vector3 point) => leftUpper != null && leftForearm != null && leftWrist != null &&
            (point - leftUpper.position).sqrMagnitude + .01f < (point - upper.position).sqrMagnitude;

        internal Vector3 ChallengeBall(Vector3 facing, Vector3 point, float amount, bool left, out Vector3 shoulderPoint)
        {
            using var measurement = ArmCost.Auto();
            var arm = left && defenseLeft != null ? defenseLeft : defenseRight;
            Vector3 across = Vector3.Cross(Up, facing);
            Vector3 side = left ? -across : across;
            Vector3 flat = Vector3.ProjectOnPlane(point - chest.position, Up);
            float turn = Mathf.Clamp(Vector3.SignedAngle(facing, flat, Up), -28f, 28f);
            float dip = Mathf.InverseLerp(.03f, .48f, arm.Shoulder.y - point.y);
            chest.rotation = Quaternion.AngleAxis(turn * amount * .62f, Up) *
                Quaternion.AngleAxis(14f * dip * amount, across) * chest.rotation;
            shoulderPoint = arm.Shoulder;
            Vector3 toward = (point - shoulderPoint).normalized;
            Vector3 pole = shoulderPoint + side * .41f - Up * .20f;
            Vector3 normal = (toward * .72f + Up * .43f - side * .11f).normalized;
            Vector3 fingers = Vector3.ProjectOnPlane(toward + side * .12f - Up * .72f, normal).normalized;
            // Aim the skin at the near hemisphere. Arm length and carrier shielding still decide whether it reaches.
            arm.Present(point - toward * .105f, pole, fingers, normal, facing, amount);
            shoulderPoint = arm.Shoulder;
            Look(facing, point - head.position, amount * .75f, 64f);
            return arm.Contact.Palm;
        }

        internal void BraceCenter(Vector3 facing, CenterContact contact, float time)
        {
            Vector3 right = Vector3.Cross(Up, facing);
            float pressureSide = Vector3.Dot(contact.TowardOpponent, right);
            float weight = contact.Weight;
            chest.rotation = Quaternion.AngleAxis(-pressureSide * 12f * weight, Up) *
                Quaternion.AngleAxis(-pressureSide * 6f * weight, facing) * chest.rotation;
            CenterScull(upper, forearm, wrist, handFrame, facing, right, contact.TowardOpponent, time, weight);
            if (leftWrist != null)
                CenterScull(leftUpper, leftForearm, leftWrist, leftHandFrame, facing, -right, contact.TowardOpponent, time + .27f, weight);
            Look(facing, contact.BallPoint - head.position, weight * .75f, 54f);
        }

        private static void CenterScull(Transform shoulder, Transform elbow, Transform hand, Quaternion frame,
            Vector3 forward, Vector3 side, Vector3 opponent, float time, float weight)
        {
            float stroke = Mathf.Sin(time * 11f);
            float near = Mathf.Max(0f, Vector3.Dot(side, opponent));
            Vector3 target = shoulder.position + side * (.30f + stroke * .05f - near * .12f) +
                forward * (.19f + near * .07f) - Up * (.22f + .04f * Mathf.Cos(time * 11f));
            Vector3 pole = shoulder.position + side * .32f - Up * .32f;
            Reach(shoulder, elbow, hand, target, pole, weight);
            OpenHand(hand, elbow, frame, -Up + forward * .34f, weight * .8f);
        }

        public bool TryKeeperPalms(out Vector3 left, out Vector3 right)
        {
            left = right = default;
            if (defenseLeft == null || defenseRight == null) return false;
            left = defenseLeft.Contact.Palm;
            right = defenseRight.Contact.Palm;
            return true;
        }

        internal DefensiveHand KeeperContact(bool left) => left
            ? defenseLeft != null ? defenseLeft.Contact.WithWeight(keeperLeftWeight) : default
            : defenseRight != null ? defenseRight.Contact.WithWeight(keeperRightWeight) : default;

        internal void ReactToGoal(Vector3 facing, GoalReaction reaction)
        {
            float weight = reaction.Weight;
            Vector3 side = Vector3.Cross(Up, facing);
            if (reaction.Gesture == GoalGesture.KeeperGlance)
            {
                Look(facing, reaction.LookAt - head.position, .56f * weight, 75f);
                return;
            }
            if (reaction.Gesture == GoalGesture.Regret)
            {
                Look(facing, reaction.LookAt - head.position - Up * 1.3f, .78f * weight, 76f);
                chest.rotation = Quaternion.AngleAxis(8f * weight, side) * chest.rotation;
                return;
            }

            bool both = reaction.Gesture is GoalGesture.PowerRaise or GoalGesture.LateSurge;
            bool salute = reaction.Gesture is GoalGesture.Acknowledge or GoalGesture.Teammate;
            float pump = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.30f, .86f, reaction.Age));
            float height = reaction.Gesture switch
            {
                GoalGesture.PowerRaise => .58f,
                GoalGesture.LateSurge => .67f,
                GoalGesture.Acknowledge => .45f,
                GoalGesture.Teammate => .23f,
                GoalGesture.Composed => .12f,
                _ => .47f - .15f * pump
            };
            float reach = weight * (reaction.Gesture == GoalGesture.Teammate ? .64f : .94f);
            chest.rotation = Quaternion.AngleAxis((both ? -9f : 5f) * weight, side) * chest.rotation;
            GoalArm(upper, forearm, wrist, handFrame, facing, side, height, reach);
            if (both && leftUpper != null && leftForearm != null && leftWrist != null)
                GoalArm(leftUpper, leftForearm, leftWrist, leftHandFrame, facing, -side,
                    reaction.Gesture == GoalGesture.LateSurge ? height - .19f * (1f - pump) : height - .04f, reach);
            if (!salute) PoseFingers(weight * .87f, 0f);
            Look(facing, reaction.LookAt - head.position, (salute ? .90f : .40f) * weight, 70f);
        }

        private static void GoalArm(Transform shoulder, Transform elbow, Transform hand, Quaternion frame,
            Vector3 facing, Vector3 outside, float height, float weight)
        {
            Vector3 target = shoulder.position + outside * .21f + facing * .22f + Up * height;
            Vector3 pole = shoulder.position + outside * .46f + facing * .14f - Up * .16f;
            Reach(shoulder, elbow, hand, target, pole, weight);
            OpenHand(hand, elbow, frame, facing, weight * .68f);
        }

        public void Keeper(Vector3 facing, Vector3 tracking, Vector3 contact, float dive, float readiness,
            bool shot, Vector3 incoming, float radius, float surface, float clock, bool twoHands,
            float lateralSpeed = 0f)
        {
            if (defenseLeft == null || defenseRight == null) return;
            using var measurement = ArmCost.Auto();
            Vector3 right = Vector3.Cross(Up, facing);
            float lateral = Vector3.Dot(contact - chest.position, right);
            float central = twoHands && shot ? 1f - Ease(Mathf.InverseLerp(.15f, .29f, Mathf.Abs(lateral))) : 0f;
            float height = Mathf.InverseLerp(surface + .18f, surface + .95f, contact.y);
            central *= Ease(Mathf.InverseLerp(.15f, .47f, height));
            bool reachRight = lateral >= (shot ? -.045f : -.25f);
            keeperRightWeight = dive * (reachRight ? 1f : central);
            keeperLeftWeight = dive * (reachRight ? central : 1f);
            float lean = Mathf.Clamp(lateral * 30f, -21f, 21f) * dive;
            chest.rotation = Quaternion.AngleAxis(-lean - lateralSpeed * 4.5f, facing) *
                Quaternion.AngleAxis(4f + dive * Mathf.Lerp(8f, -7f, height), right) * chest.rotation;
            Vector3 normal = incoming.sqrMagnitude > .01f
                ? Vector3.RotateTowards(facing, -incoming.normalized, 69f * Mathf.Deg2Rad, 0f) : facing;
            defenseRight.Scull(facing, right, surface, readiness, clock, 1f);
            defenseLeft.Scull(facing, -right, surface, readiness, clock + .39f, 1f);
            KeeperReach(defenseRight, right, keeperRightWeight);
            KeeperReach(defenseLeft, -right, keeperLeftWeight);
            Look(facing, tracking - head.position, Mathf.Lerp(.58f, .83f, readiness), 68f);

            void KeeperReach(DefensiveArm arm, Vector3 outside, float amount)
            {
                if (amount <= .005f) return;
                Vector3 palm = (normal - outside * (.63f * central)).normalized;
                Vector3 fingers = Vector3.Lerp(outside + Up * .14f, Up + outside * .37f, height);
                Vector3 pole = arm.Shoulder + outside * .37f + facing * .12f - Up * .29f;
                arm.Present(contact - palm * radius, pole, fingers, palm, facing, amount);
            }
        }

        private sealed class DefensiveArm
        {
            readonly Transform collar, upper, lower, hand;
            readonly Quaternion frame, lowerFrame, restWrist;
            readonly Vector3 palmLocal, fingerAxis, palmAxis;
            readonly CalibratedJoint[] digits;
            bool posed;

            internal DefensiveArm(Transform collar, Transform upper, Transform lower, Transform hand,
                Quaternion fallbackFrame, Vector3 fallbackPalm, AthleteBallGripCalibration.Hand fit, Vector3 facing)
            {
                this.collar = collar;
                this.upper = upper;
                this.lower = lower;
                this.hand = hand;
                frame = fit != null ? Quaternion.LookRotation(fit.fingerDirection, fit.palmNormal) : fallbackFrame;
                palmLocal = fit != null ? fit.palm : fallbackPalm;
                fingerAxis = frame * Vector3.forward;
                palmAxis = frame * Up;
                lowerFrame = FrameAt(lower, hand, facing);
                restWrist = Quaternion.Inverse(lower.rotation) * hand.rotation;
                if (fit?.joints == null) return;
                var bindings = new System.Collections.Generic.List<CalibratedJoint>(fit.joints.Length);
                foreach (var joint in fit.joints)
                {
                    var bone = FindFinger(hand, joint.bone);
                    if (bone != null) bindings.Add(new CalibratedJoint(bone, joint, hand));
                }
                digits = bindings.ToArray();
            }

            internal Vector3 Shoulder => upper.position;
            internal DefensiveHand Contact => new(hand.TransformPoint(palmLocal), hand.TransformDirection(palmAxis),
                Vector3.Lerp(lower.position, hand.position, .64f));

            internal void Scull(Vector3 facing, Vector3 outside, float surface, float readiness, float clock, float weight)
            {
                float phase = clock * 8f;
                Vector3 target = upper.position + outside * (.25f + .058f * Mathf.Sin(phase)) + facing * .28f;
                target.y = Mathf.Clamp(surface - .022f + .045f * readiness + .019f * Mathf.Cos(phase),
                    upper.position.y - .37f, upper.position.y + .13f);
                Vector3 pole = upper.position + outside * .34f - Up * .28f;
                Reach(upper, lower, hand, target, pole, weight * .84f);
                Vector3 normal = -Up + facing * (.34f + .20f * Mathf.Sin(phase));
                OpenHand(hand, lower, frame, normal, weight * .66f);
            }

            internal void Present(Vector3 pad, Vector3 pole, Vector3 fingers, Vector3 palm, Vector3 facing, float weight)
            {
                if (collar != null)
                {
                    Vector3 reach = (pad - upper.position).normalized;
                    float side = Mathf.Sign(Vector3.Dot(upper.position - collar.position, Vector3.Cross(Up, facing)));
                    float lift = Ease(Mathf.InverseLerp(-.20f, .71f, reach.y));
                    collar.rotation = Quaternion.AngleAxis(-side * 9f * lift * weight, facing) * collar.rotation;
                }
                Vector3 first = lower.position - upper.position;
                Vector3 second = hand.position - lower.position;
                Vector3 offset = Vector3.Scale(palmLocal, hand.lossyScale);
                Quaternion desired = Quaternion.LookRotation(Vector3.ProjectOnPlane(fingers, palm), palm) * Quaternion.Inverse(frame);
                Vector3 upperAim = default, lowerAim = default;
                for (int pass = 0; pass < 3; pass++)
                {
                    if (!JointDirections(upper.position, pad - desired * offset, pole, first, second, out upperAim, out lowerAim))
                        return;
                    if (pass == 2) break;
                    Vector3 axis = lowerAim.normalized;
                    Vector3 digitAim = desired * fingerAxis;
                    Vector3 tangent = Vector3.ProjectOnPlane(axis, palm);
                    if (tangent.sqrMagnitude > .08f && Vector3.Dot(digitAim, tangent) > -.34f)
                        digitAim = Vector3.RotateTowards(digitAim, tangent, .62f, 0f).normalized;
                    digitAim = Vector3.RotateTowards(axis, digitAim, 40f * Mathf.Deg2Rad, 0f);
                    desired = Quaternion.LookRotation(digitAim, Vector3.ProjectOnPlane(palm, digitAim)) * Quaternion.Inverse(frame);
                }
                upper.rotation = Quaternion.Slerp(upper.rotation, Quaternion.FromToRotation(first, upperAim) * upper.rotation, weight);
                Quaternion lowerRotation = Quaternion.LookRotation(lowerAim, -upperAim) * Quaternion.Inverse(lowerFrame);
                Vector3 rollAxis = lowerAim.normalized;
                float twist = Vector3.SignedAngle(Vector3.ProjectOnPlane(lowerRotation * (restWrist * palmAxis), rollAxis),
                    Vector3.ProjectOnPlane(desired * palmAxis, rollAxis), rollAxis);
                lowerRotation = Quaternion.AngleAxis(Mathf.Clamp(twist * .79f, -88f, 88f), rollAxis) * lowerRotation;
                lower.rotation = Quaternion.Slerp(lower.rotation, lowerRotation, weight);
                hand.rotation = Quaternion.Slerp(hand.rotation, desired, weight);
                if (digits == null) return;
                using var measurement = FingerCost.Auto();
                foreach (var joint in digits)
                {
                    var f = joint.Fit;
                    var open = Quaternion.AngleAxis(f.openSpread, f.spreadAxis) *
                        Quaternion.AngleAxis(joint.RestCurl * .42f, f.curlAxis) * f.rest;
                    joint.Bone.localRotation = Quaternion.Slerp(joint.Bone.localRotation, open, weight);
                }
                posed = true;
            }

            internal void ResetDigits()
            {
                if (!posed) return;
                foreach (var joint in digits) joint.Bone.localRotation = joint.Fit.rest;
                posed = false;
            }
        }

        private static Quaternion PalmFrame(Transform hand, string side)
        {
            var index = hand != null ? hand.Find("index_01_" + side) : null;
            var pinky = hand != null ? hand.Find("pinky_01_" + side) : null;
            if (index == null || pinky == null) return Quaternion.identity;
            Vector3 fingers = (index.localPosition + pinky.localPosition).normalized;
            Vector3 palm = Vector3.Cross(index.localPosition - pinky.localPosition, fingers);
            return Quaternion.LookRotation(fingers, palm);
        }

        private static void OpenHand(Transform hand, Transform elbow, Quaternion frame, Vector3 forward, float weight)
        {
            Vector3 fingers = (hand.position - elbow.position).normalized;
            Vector3 palm = Vector3.ProjectOnPlane(forward, fingers);
            if (palm.sqrMagnitude < .02f || fingers.sqrMagnitude < .01f) return;
            Quaternion open = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(frame);
            hand.rotation = Quaternion.Slerp(hand.rotation, open, weight);
        }

        internal static void Reach(Transform shoulder, Transform elbow, Transform hand, Vector3 target, Vector3 pole, float weight)
        {
            Vector3 first = elbow.position - shoulder.position;
            Vector3 second = hand.position - elbow.position;
            if (!JointDirections(shoulder.position, target, pole, first, second, out var upperAim, out var lowerAim))
                return;
            shoulder.rotation = Quaternion.Slerp(shoulder.rotation,
                Quaternion.FromToRotation(first, upperAim) * shoulder.rotation, weight);
            elbow.rotation = Quaternion.Slerp(elbow.rotation,
                Quaternion.FromToRotation(hand.position - elbow.position, lowerAim) * elbow.rotation, weight);
        }

        private void SolveFieldArm(Vector3 ballTarget, Vector3 pole, Vector3 fingers, Vector3 palm, float radius,
            float weight, Vector3 facing, bool receiving, bool scooping = false, float elbowLimit = 180f)
        {
            using var measurement = ArmCost.Auto();
            palm.Normalize();
            fingers = Vector3.ProjectOnPlane(fingers, palm).normalized;
            if (fingers == Vector3.zero) return;
            Quaternion desired = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(handFrame);
            Vector3 contact = Vector3.Scale(contactPalmLocal, wrist.lossyScale) + palmNormalLocal * radius;

            // Move the shoulder girdle before locating the elbow and wrist.
            // The collarbone remains hinged at the torso.
            if (clavicle != null)
            {
                Vector3 reach = (ballTarget - upper.position).normalized;
                float elevation = Ease(Mathf.InverseLerp(-.35f, .55f, reach.y));
                float advance = Vector3.Dot(reach, facing);
                clavicle.rotation = Quaternion.AngleAxis(10f * elevation * weight, facing) *
                    Quaternion.AngleAxis(-Mathf.Clamp(advance * 10f, -7f, 9f) * weight, Up) * clavicle.rotation;
            }

            Vector3 first = forearm.position - upper.position;
            Vector3 second = wrist.position - forearm.position;
            float lengthA = first.magnitude, lengthB = second.magnitude;
            float reachLimit = elbowLimit >= 179f ? float.PositiveInfinity :
                Mathf.Sqrt(lengthA * lengthA + lengthB * lengthB - 2f * lengthA * lengthB * Mathf.Cos(elbowLimit * Mathf.Deg2Rad));
            Vector3 toBall = ballTarget - upper.position;
            float armLength = first.magnitude + second.magnitude - .014f;
            Vector3 humerus = default, radiusAxis = default;
            for (int i = 0; i <= 3; i++)
            {
                if (receiving)
                    desired = FitContactReach(desired, contact, toBall, armLength);
                Vector3 target = ballTarget - desired * contact;
                if (!JointDirections(upper.position, target, pole, first, second, out humerus, out radiusAxis, reachLimit)) return;
                if (i == 3) break;
                Vector3 lower = radiusAxis.normalized;
                Vector3 aim = desired * fingerAxisLocal;
                float flex = Vector3.Angle(lower, aim);
                float excess = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(34f, 51f, flex));
                if (excess <= 0f) break;
                Quaternion previousOrientation = desired;

                // Turn in the palm plane first. A small wrist swing follows only
                // when the incoming ball or throwing line requires it.
                Vector3 tangent = Vector3.ProjectOnPlane(lower, desired * palmNormalLocal);
                float alignment = Vector3.Dot(aim, tangent);
                float inPlane = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.02f, .09f, tangent.sqrMagnitude)) *
                    Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.22f, -.02f, alignment));
                if (inPlane > 0f)
                {
                    var turn = Vector3.RotateTowards(aim, tangent.normalized, inPlane * (receiving ? 19f : 27f) * Mathf.Deg2Rad, 0f);
                    desired = Quaternion.FromToRotation(aim, turn) * desired;
                    aim = turn;
                }
                Vector3 limited = Vector3.RotateTowards(lower, aim, 36f * Mathf.Deg2Rad, 0f);
                float bend = receiving ? .55f : .84f;
                desired = Quaternion.Slerp(desired, Quaternion.FromToRotation(aim, limited) * desired, bend);
                if (!receiving || palm.y > .74f)
                {
                    Vector3 actualPalm = desired * palmNormalLocal;
                    Vector3 supported = Vector3.RotateTowards(palm, actualPalm, 29f * Mathf.Deg2Rad, 0f);
                    desired = Quaternion.FromToRotation(actualPalm, supported) * desired;
                }
                desired = Quaternion.Slerp(previousOrientation, desired, excess);
            }

            if (!receiving)
            {
                var aim = desired * fingerAxisLocal;
                var limited = Vector3.RotateTowards(radiusAxis.normalized, aim, (scooping ? 34f : 44f) * Mathf.Deg2Rad, 0f);
                desired = Quaternion.FromToRotation(aim, limited) * desired;
                if (!JointDirections(upper.position, ballTarget - desired * contact, pole, first, second, out humerus, out radiusAxis, reachLimit))
                    return;
            }

            var transported = Quaternion.FromToRotation(first, humerus) * upper.rotation;
            var elbowFrame = Quaternion.LookRotation(humerus, radiusAxis) * Quaternion.Inverse(upperFrame);
            Quaternion upperRotation = Quaternion.RotateTowards(transported, elbowFrame, 25f);

            var lowerFrame = Quaternion.LookRotation(radiusAxis, -humerus) * Quaternion.Inverse(forearmFrame);
            var shaft = radiusAxis.normalized;
            // Share pronation with the forearm. Keep the elbow's bend axis as
            // the reference so wrist rotation cannot wind the biceps around it.
            var lowerPad = Vector3.ProjectOnPlane(lowerFrame * (restWrist * palmNormalLocal), shaft);
            var handPad = Vector3.ProjectOnPlane(desired * palmNormalLocal, shaft);
            if (handPad.sqrMagnitude > .03f)
            {
                float twist = Vector3.SignedAngle(lowerPad, handPad, shaft);
                float axial = twist * Ease(Mathf.InverseLerp(180f, 148f, Mathf.Abs(twist)));
                lowerFrame = Quaternion.AngleAxis(Mathf.Clamp(axial * .77f, -86f, 86f), shaft) * lowerFrame;
                upperRotation = Quaternion.AngleAxis(Mathf.Clamp(axial * .10f, -10f, 10f), humerus.normalized) * upperRotation;
            }
            upper.rotation = Quaternion.Slerp(upper.rotation, upperRotation, weight);
            forearm.rotation = Quaternion.Slerp(forearm.rotation, lowerFrame, weight);
            wrist.rotation = Quaternion.Slerp(wrist.rotation, desired, weight);
            correctives?.SetFieldContactWeight(weight);
        }

        private static Quaternion FitContactReach(Quaternion hand, Vector3 contact, Vector3 toBall, float armLength)
        {
            Vector3 offset = hand * contact;
            if ((toBall - offset).sqrMagnitude <= armLength * armLength) return hand;
            float reach = toBall.magnitude;
            float radius = contact.magnitude;
            if (reach < .001f || radius < .001f) return hand;
            float dot = (reach * reach + radius * radius - armLength * armLength) / (2f * reach * radius);
            float cone = Mathf.Acos(Mathf.Clamp(dot, -1f, 1f));
            Vector3 supported = Vector3.RotateTowards(toBall, offset, cone, 0f);
            return Quaternion.FromToRotation(offset, supported) * hand;
        }

        private void SolveArm(Vector3 ballTarget, Vector3 pole, Vector3 fingers, Vector3 palm, float radius, float weight,
            bool limitUpperArmRoll = false)
        {
            using var measurement = ArmCost.Auto();
            fingers.Normalize();
            palm = Vector3.ProjectOnPlane(palm, fingers).normalized;
            Quaternion desiredHand = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(handFrame);
            Vector3 localContact = Vector3.Scale(contactPalmLocal, wrist.lossyScale) + palmNormalLocal * radius;
            Vector3 wristTarget = ballTarget - desiredHand * localContact;
            Vector3 sampledUpperAxis = forearm.position - upper.position;
            Vector3 sampledLowerAxis = wrist.position - forearm.position;
            Quaternion sampledUpper = upper.rotation;
            if (!JointDirections(upper.position, wristTarget, pole, sampledUpperAxis,
                sampledLowerAxis, out var upperDirection, out var lowerDirection)) return;
            Quaternion upperRotation = Quaternion.LookRotation(upperDirection, lowerDirection) * Quaternion.Inverse(upperFrame);
            Quaternion lowerRotation = Quaternion.LookRotation(lowerDirection, -upperDirection) * Quaternion.Inverse(forearmFrame);

            upper.rotation = Quaternion.Slerp(upper.rotation, upperRotation, weight);
            forearm.rotation = Quaternion.Slerp(forearm.rotation, lowerRotation, weight);
            if (limitUpperArmRoll)
            {
                // Keep the solved elbow axis and forearm frame. This redistributes
                // twist at the shoulder without translating the physical grip.
                var elbowFrame = forearm.rotation;
                var transported = Quaternion.FromToRotation(sampledUpperAxis, forearm.position - upper.position) * sampledUpper;
                upper.rotation = Quaternion.RotateTowards(transported, upper.rotation, 40f);
                forearm.rotation = elbowFrame;
            }
            Vector3 actualForearm = (wrist.position - forearm.position).normalized;
            fingers = Vector3.RotateTowards(actualForearm, fingers, (HasCalibratedGrip ? 55f : 73f) * Mathf.Deg2Rad, 0f);
            if (Vector3.Cross(fingers, palm).sqrMagnitude > .001f)
                desiredHand = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(handFrame);
            wrist.rotation = Quaternion.Slerp(wrist.rotation, desiredHand, weight);
        }

        private static bool JointDirections(Vector3 shoulder, Vector3 target, Vector3 pole, Vector3 first,
            Vector3 second, out Vector3 upperDirection, out Vector3 lowerDirection, float reachLimit = float.PositiveInfinity)
        {
            upperDirection = lowerDirection = Vector3.zero;
            Vector3 axis = (target - shoulder).normalized;
            if (axis == Vector3.zero) return false;
            float upperLength = first.magnitude;
            float lowerLength = second.magnitude;
            float reach = Mathf.Clamp(Vector3.Distance(target, shoulder),
                Mathf.Abs(upperLength - lowerLength) + .008f, Mathf.Min(reachLimit, upperLength + lowerLength - .018f));
            Vector3 bend = Vector3.ProjectOnPlane(pole - shoulder, axis).normalized;
            if (bend == Vector3.zero) bend = Vector3.ProjectOnPlane(first, axis).normalized;
            if (bend == Vector3.zero) return false;
            float along = (upperLength * upperLength - lowerLength * lowerLength + reach * reach) / (2f * reach);
            float lateral = Mathf.Sqrt(Mathf.Max(0f, upperLength * upperLength - along * along));
            upperDirection = axis * along + bend * lateral;
            lowerDirection = axis * reach - upperDirection;
            return true;
        }
        private static Quaternion FrameAt(Transform joint, Transform next, Vector3 bend) =>
            Quaternion.LookRotation(joint.InverseTransformDirection(next.position - joint.position),
                joint.InverseTransformDirection(bend));

        private static float Ease(float fraction) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(fraction));
    }
}

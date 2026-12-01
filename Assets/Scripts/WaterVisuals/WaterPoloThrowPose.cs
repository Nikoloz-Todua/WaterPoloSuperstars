using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Solves the final throwing arm and palm on the in-place aquatic rig.</summary>
    internal sealed class WaterPoloThrowPose
    {
        private static readonly Vector3 Up = Vector3.up;
        private readonly Transform upper, forearm, wrist, chest, head;
        private readonly Transform leftUpper, leftForearm, leftWrist;
        private readonly Vector3 palmLocal, leftPalmLocal, palmNormalLocal, fingerAxisLocal;
        private readonly Quaternion upperFrame, forearmFrame, handFrame, headFrame;
        private readonly Quaternion leftHandFrame;
        private readonly FingerJoint[] fingers;
        private bool posedFingers;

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

            public static ArmPose Blend(ArmPose a, ArmPose b, float weight) => new ArmPose(
                Vector3.Lerp(a.Ball, b.Ball, weight), Vector3.Lerp(a.Pole, b.Pole, weight),
                Vector3.Slerp(a.Fingers, b.Fingers, weight), Vector3.Slerp(a.Palm, b.Palm, weight));
        }

        private static readonly ArmPose Low = new ArmPose(
            new Vector3(.27f, -.14f, .36f), new Vector3(.39f, -.28f, .06f),
            new Vector3(.14f, -.10f, 1f), new Vector3(.02f, -1f, -.11f));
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
        private static readonly ArmPose CompactLoad = new ArmPose(
            new Vector3(.34f, .24f, -.20f), new Vector3(.45f, .12f, -.16f),
            new Vector3(.07f, 1f, .37f), new Vector3(.16f, .49f, -.69f));
        private static readonly ArmPose RearSupportLoad = new ArmPose(
            new Vector3(.34f, .32f, -.16f), new Vector3(.50f, .10f, -.16f),
            new Vector3(-.09f, 1f, -.13f), new Vector3(.20f, .12f, .94f));
        private static readonly ArmPose RearSupportCompact = new ArmPose(
            new Vector3(.31f, .26f, -.07f), new Vector3(.46f, .10f, -.10f),
            new Vector3(-.05f, 1f, -.17f), new Vector3(.17f, .16f, .96f));
        private static readonly ArmPose Overarm = new ArmPose(
            new Vector3(.14f, .49f, .44f), new Vector3(.25f, .28f, .03f),
            new Vector3(0f, .89f, .38f), new Vector3(.04f, .33f, 1f));
        private static readonly ArmPose PushPass = new ArmPose(
            new Vector3(.25f, .30f, .48f), new Vector3(.36f, .14f, .02f),
            new Vector3(.12f, .86f, .42f), new Vector3(.04f, .24f, 1f));
        private static readonly ArmPose Follow = new ArmPose(
            new Vector3(.03f, .05f, .53f), new Vector3(.29f, -.03f, .08f),
            new Vector3(-.14f, -.32f, 1f), new Vector3(.04f, -.94f, .43f));

        public bool Ready => upper != null && forearm != null && wrist != null && chest != null && head != null;

        public WaterPoloThrowPose(Animator rig, Vector3 facing)
        {
            upper = rig.GetBoneTransform(HumanBodyBones.RightUpperArm);
            forearm = rig.GetBoneTransform(HumanBodyBones.RightLowerArm);
            wrist = rig.GetBoneTransform(HumanBodyBones.RightHand);
            chest = rig.GetBoneTransform(HumanBodyBones.Chest);
            head = rig.GetBoneTransform(HumanBodyBones.Head);
            leftUpper = rig.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            leftForearm = rig.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            leftWrist = rig.GetBoneTransform(HumanBodyBones.LeftHand);
            if (!Ready) return;

            upperFrame = FrameAt(upper, forearm, facing);
            forearmFrame = FrameAt(forearm, wrist, facing);
            headFrame = Quaternion.Inverse(head.rotation) * Quaternion.LookRotation(facing, Up);

            // The shipped rig keeps these landmarks even where the Humanoid Avatar omits finger channels.
            Transform index = wrist.Find("index_01_r");
            Transform pinky = wrist.Find("pinky_01_r");
            Vector3 indexLocal = index != null ? index.localPosition : new Vector3(0f, .12f, .035f);
            Vector3 pinkyLocal = pinky != null ? pinky.localPosition : new Vector3(0f, .10f, -.035f);
            Vector3 knuckles = (indexLocal + pinkyLocal) * .5f;
            fingerAxisLocal = knuckles.normalized;
            palmNormalLocal = Vector3.Cross(fingerAxisLocal, indexLocal - pinkyLocal).normalized;
            handFrame = Quaternion.LookRotation(fingerAxisLocal, palmNormalLocal);
            leftHandFrame = PalmFrame(leftWrist, "l");
            palmLocal = knuckles * .64f + palmNormalLocal * .013f;
            Transform leftIndex = leftWrist != null ? leftWrist.Find("index_01_l") : null;
            Transform leftPinky = leftWrist != null ? leftWrist.Find("pinky_01_l") : null;
            if (leftIndex != null && leftPinky != null)
                leftPalmLocal = (leftIndex.localPosition + leftPinky.localPosition) * .32f + leftHandFrame * Up * .013f;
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
        public Vector3 UpperTorso => chest.position;
        public Vector3 PalmDirection => wrist.TransformDirection(palmNormalLocal);
        public Vector3 Grip(float radius) =>
            PalmPosition + PalmDirection * radius;

        public bool CanReceive(Vector3 target, Vector3 velocity, float radius)
        {
            Vector3 palm = Vector3.ProjectOnPlane(ReceptionNormal(velocity), Up).normalized;
            Quaternion hand = Quaternion.LookRotation(Up, palm) * Quaternion.Inverse(handFrame);
            Vector3 wantedWrist = target - hand * Vector3.Scale(palmLocal, wrist.lossyScale) - palm * radius;
            float arm = Vector3.Distance(upper.position, forearm.position) + Vector3.Distance(forearm.position, wrist.position);
            return (wantedWrist - upper.position).sqrMagnitude <= (arm - .025f) * (arm - .025f) &&
                (target - head.position).sqrMagnitude >= (radius + .095f) * (radius + .095f);
        }

        public void ResetFingers()
        {
            if (!posedFingers) return;
            foreach (var joint in fingers) joint.Bone.localRotation = joint.Rest;
            posedFingers = false;
        }

        private void PoseFingers(float curl, float spread)
        {
            foreach (var joint in fingers)
                joint.Bone.localRotation = Quaternion.AngleAxis(joint.Spread * spread, joint.SpreadAxis) *
                    Quaternion.AngleAxis(joint.Curl * curl, joint.CurlAxis) * joint.Rest;
            posedFingers = true;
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
            head.rotation = Quaternion.Slerp(head.rotation, look * Quaternion.Inverse(headFrame), blend);
        }

        public void Apply(float radius, float surfaceHeight, Vector3 facing, Vector3 aim, float loadWeight, float gather,
            Vector3 gatherPoint, ThrowMotion motion, float phase, float follow, float readyCarry = 0f,
            Vector3 gatherArrival = default, float lateralLean = 0f, PumpPose pump = default, bool supportFromBehind = false,
            bool limitUpperArmRoll = false)
        {
            Quaternion facingFrame = Quaternion.LookRotation(facing, Up);
            float yaw = Mathf.Clamp(Vector3.SignedAngle(facing, aim, Up), -45f, 45f);
            bool backhand = motion == ThrowMotion.CenterBackhand;
            bool stepOut = motion == ThrowMotion.CenterStepOut;
            bool turning = motion == ThrowMotion.CenterTurn;
            if (backhand) yaw = 0f;
            bool compact = motion is ThrowMotion.QuickShot or ThrowMotion.CompactPass or ThrowMotion.CenterStepOut or ThrowMotion.CenterBackhand;
            bool pass = motion == ThrowMotion.CompactPass || motion == ThrowMotion.LongPass;
            bool rearSupport = supportFromBehind && pump.Load <= .01f && motion is
                ThrowMotion.None or ThrowMotion.QuickShot or ThrowMotion.Shot or ThrowMotion.CompactPass or ThrowMotion.LongPass;
            ArmPose load = rearSupport ? (compact ? RearSupportCompact : RearSupportLoad) : (compact ? CompactLoad : Load);
            ArmPose release = pass ? PushPass : Overarm;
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
                release = ArmPose.Blend(release, new ArmPose(new Vector3(.16f, .54f, .30f),
                    Overarm.Pole, Overarm.Fingers, Overarm.Palm), .7f);

            ArmPose pose = ArmPose.Blend(ArmPose.Blend(Low, ReadyCarry, readyCarry),
                rearSupport ? RearSupportLoad : Load, loadWeight);
            float departure = Mathf.Lerp(readyCarry, 1f, loadWeight);
            float shoulderTurn = -16f * loadWeight;
            float shoulderRoll = 0f;
            float shoulderLean = 0f;
            float weight = 1f;
            bool fromPump = pump.Load > .01f;
            if (fromPump)
            {
                pose = ArmPose.Blend(pose, ArmPose.Blend(FakeInward, FakeOutward, pump.Lateral), pump.Load);
                departure = Mathf.Lerp(departure, 1f, pump.Load);
                shoulderTurn = Mathf.Lerp(shoulderTurn, Mathf.Lerp(-17f, -5f, pump.Lateral), pump.Load);
                shoulderRoll = -4f * pump.Lateral * pump.Load;
                shoulderLean = 6f * pump.Lateral * pump.Load;
            }
            if (motion != ThrowMotion.None)
            {
                if (follow > 0f)
                {
                    ArmPose end = backhand ? new ArmPose(new Vector3(.38f,.05f,-.48f),release.Pole,
                        new Vector3(.04f,-.39f,-1f),new Vector3(.20f,-.92f,-.14f)) : Follow;
                    pose = ArmPose.Blend(release, end, Ease(follow));
                    departure = 1f;
                    shoulderTurn = backhand ? Mathf.Lerp(-19f, -9f, follow) : Mathf.Lerp(13f, 29f, follow);
                    shoulderRoll = 6f * follow;
                    weight = 1f - Ease(Mathf.InverseLerp(.37f, 1f, follow));
                }
                else if (fromPump)
                {
                    // Follow the evaluated fake, with a short reload only for a rear-loaded shot.
                    float reload = motion == ThrowMotion.Shot ? .26f : .10f;
                    ArmPose driveFrom = ArmPose.Blend(pose, load, reload);
                    if (phase < .29f) pose = ArmPose.Blend(pose, driveFrom, Ease(phase / .29f));
                    else pose = ArmPose.Blend(driveFrom, release, Ease(Mathf.InverseLerp(.29f, 1f, phase)));
                    float acceleration = Ease(Mathf.InverseLerp(.22f, 1f, phase));
                    shoulderTurn = Mathf.Lerp(shoulderTurn, 13f, acceleration);
                    shoulderRoll = Mathf.Lerp(shoulderRoll, 5f, acceleration);
                    shoulderLean *= 1f - acceleration;
                    departure = Mathf.Lerp(departure, 1f, Ease(phase * 3f));
                }
                else
                {
                    float loadEnd = compact ? .48f : .64f;
                    float acceleration = Ease(Mathf.InverseLerp(loadEnd, 1f, phase));
                    pose = phase < loadEnd
                        ? ArmPose.Blend(pose, load, Ease(phase / loadEnd))
                        : ArmPose.Blend(load, release, acceleration);
                    departure = Mathf.Lerp(departure, 1f, Ease(Mathf.InverseLerp(0f, loadEnd, phase)));
                    float twist = compact ? 13f : pass ? 18f : 28f;
                    shoulderTurn = Mathf.Lerp(shoulderTurn, -twist, Ease(Mathf.InverseLerp(0f, loadEnd, phase))) *
                        (1f - acceleration) + 13f * acceleration;
                    if (backhand) shoulderTurn = Mathf.Lerp(12f,-19f,acceleration) * Ease(phase * 5f);
                    if (turning) shoulderTurn += (1f - acceleration) * Mathf.Clamp(-yaw * .40f,-16f,16f) * Ease(phase * 5f);
                    shoulderRoll = Mathf.Lerp(-4f, 5f, acceleration) * Mathf.Clamp01(phase * 7f);
                }
            }

            bool shooting = motion is ThrowMotion.QuickShot or ThrowMotion.Shot or ThrowMotion.CenterStepOut or ThrowMotion.CenterTurn;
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
            chest.rotation = Quaternion.AngleAxis(lateral + shoulderLean, facing) *
                Quaternion.AngleAxis((armYaw * .42f + shoulderTurn) * weight, Up) *
                Quaternion.AngleAxis(shoulderRoll * weight, facingFrame * Vector3.right) * chest.rotation;
            Quaternion throwFrame = Quaternion.AngleAxis(armYaw * .83f, Up) * facingFrame;
            Vector3 shoulder = upper.position;
            float scale = Mathf.Abs(wrist.lossyScale.y);
            Vector3 target = shoulder + throwFrame * pose.Ball * scale;
            target.y = Mathf.Lerp(surfaceHeight, target.y, departure);
            Vector3 pole = shoulder + throwFrame * pose.Pole * scale;
            if (gather < 1f)
            {
                // Reach toward the last controlled surface point before lifting toward the low hold.
                target = Vector3.Lerp(gatherPoint, target, Ease(gather));
                if (gatherArrival.sqrMagnitude < .01f) weight *= Mathf.Lerp(.48f, 1f, Ease(gather));
            }

            Vector3 fingers = throwFrame * pose.Fingers;
            Vector3 palm = throwFrame * pose.Palm;
            if (gather < 1f && gatherArrival.sqrMagnitude > .01f)
            {
                float absorb = Ease(gather);
                fingers = Vector3.Slerp(Up, fingers, absorb);
                palm = Vector3.Slerp(ReceptionNormal(gatherArrival), palm, absorb);
            }
            SolveArm(target, pole, fingers, palm, radius, weight, limitUpperArmRoll);
            if (gather < 1f && gatherArrival.sqrMagnitude > .01f)
            {
                Vector3 correction = target - Grip(radius);
                Quaternion hand = wrist.rotation;
                Reach(upper, forearm, wrist, wrist.position + correction, pole, 1f);
                wrist.rotation = hand;
            }
            PoseFingers(follow > 0f ? 1f - weight : .70f, weight);
            Vector3 gaze = backhand ? facing : Vector3.Slerp(aim, facing, bodyRelative * .85f);
            float attention = Mathf.Max(loadWeight, pump.Load);
            gaze.y += Mathf.Lerp(-.09f, .10f, motion != ThrowMotion.None ? .85f : attention);
            Look(facing, gaze, Mathf.Lerp(.45f, .97f, motion != ThrowMotion.None ? weight : attention), 45f);
        }

        public void Receive(float radius, Vector3 facing, Vector3 incoming, Vector3 ballTarget,
            Vector3 lookAt, float weight, float reach)
        {
            Vector3 right = Vector3.Cross(Up, facing);
            float across = Vector3.Dot(ballTarget - upper.position, right);
            float height = ballTarget.y - upper.position.y;
            float yaw = Mathf.Clamp(Vector3.SignedAngle(facing, -Vector3.ProjectOnPlane(incoming, Up), Up), -18f, 18f);
            chest.rotation = Quaternion.AngleAxis(yaw * weight * .55f, Up) *
                Quaternion.AngleAxis(Mathf.Clamp(-across * 20f, -10f, 10f) * weight * reach, facing) * chest.rotation;
            Vector3 ready = upper.position + facing * .29f + right * .13f +
                Up * Mathf.Clamp(.16f + height * .24f, .05f, .28f);
            Vector3 contact = Vector3.Lerp(ready, ballTarget, reach);
            Vector3 pole = upper.position + right * .31f - Up * .22f + facing * .15f;
            Vector3 palm = ReceptionNormal(incoming);
            SolveArm(contact, pole, Up + right * .10f, palm, radius, weight);
            PoseFingers(.12f, weight);
            Look(facing, lookAt - head.position, Mathf.Min(1f, weight * 1.35f), 56f);
        }

        private static Vector3 ReceptionNormal(Vector3 incoming)
        {
            Vector3 horizontal = Vector3.ProjectOnPlane(-incoming, Up);
            float rise = Mathf.Clamp(-incoming.y / Mathf.Max(1f, horizontal.magnitude), -.24f, .48f);
            return (horizontal.normalized + Up * (rise + .12f)).normalized;
        }

        public Vector3 Guard(Vector3 facing, Vector3 target, float amount, out bool left)
        {
            Vector3 right = Vector3.Cross(Up, facing);
            Vector3 lane = Vector3.ProjectOnPlane(target - chest.position, Up).normalized;
            left = Vector3.Dot(lane, right) < -.22f && leftUpper != null && leftForearm != null && leftWrist != null;
            Vector3 side = left ? -right : right;
            Transform shoulder = left ? leftUpper : upper;
            float height = Mathf.Clamp(target.y - shoulder.position.y, .38f, .61f);
            Vector3 end = shoulder.position + Up * height + lane * .25f + side * .15f;
            Vector3 pole = shoulder.position + side * .28f + lane * .18f - Up * .12f;
            Transform elbow = left ? leftForearm : forearm;
            Transform hand = left ? leftWrist : wrist;
            Reach(shoulder, elbow, hand, end, pole, amount);
            OpenHand(hand, elbow, left ? leftHandFrame : handFrame, lane, amount);
            Look(facing, target - head.position, amount, 58f);
            return left ? hand.TransformPoint(leftPalmLocal) : PalmPosition;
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
            var shoulder = left ? leftUpper : upper;
            var elbow = left ? leftForearm : forearm;
            var hand = left ? leftWrist : wrist;
            Quaternion frame = left ? leftHandFrame : handFrame;
            Vector3 palmOffset = left ? leftPalmLocal : palmLocal;
            Vector3 across = Vector3.Cross(Up, facing);
            Vector3 side = left ? -across : across;
            Vector3 flat = Vector3.ProjectOnPlane(point - chest.position, Up);
            float turn = Mathf.Clamp(Vector3.SignedAngle(facing, flat, Up), -28f, 28f);
            float dip = Mathf.InverseLerp(.03f, .48f, shoulder.position.y - point.y);
            chest.rotation = Quaternion.AngleAxis(turn * amount * .62f, Up) *
                Quaternion.AngleAxis(14f * dip * amount, across) * chest.rotation;
            shoulderPoint = shoulder.position;
            Vector3 toward = (point - shoulderPoint).normalized;
            Vector3 pole = shoulderPoint + side * .41f - Up * .20f;
            Vector3 wristTarget = point - toward * .025f - hand.TransformVector(palmOffset);
            Reach(shoulder, elbow, hand, wristTarget, pole, amount);
            OpenHand(hand, elbow, frame, toward + Up * .36f, amount);
            if (amount > .40f)
            {
                var rotation = hand.rotation;
                var correction = point - toward * .025f - hand.TransformPoint(palmOffset);
                Reach(shoulder, elbow, hand, hand.position + correction, pole, Ease((amount - .40f) / .60f));
                hand.rotation = rotation;
            }
            Look(facing, point - head.position, amount * .75f, 64f);
            return hand.TransformPoint(palmOffset);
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
            if (!Ready || leftWrist == null) return false;
            left = leftWrist.TransformPoint(leftPalmLocal) - leftWrist.TransformDirection(leftHandFrame * Up) * .018f;
            right = PalmPosition - PalmDirection * .018f;
            return true;
        }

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
            bool shot, Vector3 incoming, float radius, float surface)
        {
            if (leftUpper == null || leftForearm == null || leftWrist == null) return;
            Vector3 right = Vector3.Cross(Up, facing);
            float lateral = Vector3.Dot(contact - chest.position, right);
            bool centralHigh = shot && Mathf.Abs(lateral) < .22f && contact.y > surface + .65f;
            bool reachRight = centralHigh || lateral >= (shot ? 0f : -.34f);
            bool reachLeft = centralHigh || !reachRight;
            float lean = Mathf.Clamp(lateral * 38f, -26f, 26f) * dive * (shot ? 1f : .54f);
            chest.rotation = Quaternion.AngleAxis(-lean, facing) * Quaternion.AngleAxis(6f * dive, right) * chest.rotation;
            Vector3 normal = Vector3.ProjectOnPlane(-incoming, Up).normalized;
            if (normal.sqrMagnitude < .01f) normal = facing;
            float spread = centralHigh ? radius * .73f : 0f;
            KeeperArm(upper, forearm, wrist, handFrame, palmLocal, facing, right, contact, normal,
                readiness, reachRight ? dive : 0f, spread, radius);
            KeeperArm(leftUpper, leftForearm, leftWrist, leftHandFrame, leftPalmLocal, facing, -right, contact, normal,
                readiness, reachLeft ? dive : 0f, spread, radius);
            if (reachRight && dive > .03f) PoseFingers(0f, dive * .70f);
            Look(facing, tracking - head.position, .75f, 68f);
        }

        private static void KeeperArm(Transform shoulder, Transform elbow, Transform hand, Quaternion frame,
            Vector3 localPalm, Vector3 facing, Vector3 outside, Vector3 ball, Vector3 normal, float readiness,
            float reach, float spread, float radius)
        {
            Vector3 rest = shoulder.position + outside * .25f + facing * .22f + Up * Mathf.Lerp(-.26f, -.09f, readiness);
            Vector3 pole = shoulder.position + outside * .37f - Up * .25f;
            Reach(shoulder, elbow, hand, rest, pole, Mathf.Lerp(.34f, .67f, readiness));
            OpenHand(hand, elbow, frame, Vector3.Lerp(-Up, facing, readiness), .30f);
            if (reach <= .005f) return;

            Vector3 palm = (normal - outside * (spread / radius)).normalized;
            Vector3 fingers = Vector3.ProjectOnPlane(Up + outside * .52f, palm).normalized;
            Quaternion presented = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(frame);
            Vector3 target = ball - palm * radius - presented * Vector3.Scale(localPalm, hand.lossyScale);
            Reach(shoulder, elbow, hand, target, pole, reach);
            hand.rotation = Quaternion.Slerp(hand.rotation, presented, reach);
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

        private void SolveArm(Vector3 ballTarget, Vector3 pole, Vector3 fingers, Vector3 palm, float radius, float weight,
            bool limitUpperArmRoll = false)
        {
            fingers.Normalize();
            palm = Vector3.ProjectOnPlane(palm, fingers).normalized;
            Quaternion desiredHand = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(handFrame);
            Vector3 wristTarget = ballTarget -
                desiredHand * Vector3.Scale(palmLocal, wrist.lossyScale) - palm * radius;
            Vector3 sampledUpperAxis = forearm.position - upper.position;
            Quaternion sampledUpper = upper.rotation;

            if (!JointDirections(upper.position, wristTarget, pole, sampledUpperAxis,
                wrist.position - forearm.position, out var upperDirection, out var lowerDirection)) return;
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
            fingers = Vector3.RotateTowards(actualForearm, fingers, 73f * Mathf.Deg2Rad, 0f);
            if (Vector3.Cross(fingers, palm).sqrMagnitude > .001f)
                desiredHand = Quaternion.LookRotation(fingers, palm) * Quaternion.Inverse(handFrame);
            wrist.rotation = Quaternion.Slerp(wrist.rotation, desiredHand, weight);
        }

        private static bool JointDirections(Vector3 shoulder, Vector3 target, Vector3 pole, Vector3 first,
            Vector3 second, out Vector3 upperDirection, out Vector3 lowerDirection)
        {
            upperDirection = lowerDirection = Vector3.zero;
            Vector3 axis = (target - shoulder).normalized;
            if (axis == Vector3.zero) return false;
            float upperLength = first.magnitude;
            float lowerLength = second.magnitude;
            float reach = Mathf.Clamp(Vector3.Distance(target, shoulder),
                Mathf.Abs(upperLength - lowerLength) + .008f, upperLength + lowerLength - .018f);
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

using Unity.Profiling;
using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Aquatic leg posing from the fitted body bind axes.</summary>
    [DefaultExecutionOrder(190), DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class AthleteLegPresentation : MonoBehaviour
    {
        public enum Motion { Authored, Tread, Crawl, Sprint, Block, Save, Jump }

        static readonly ProfilerMarker PoseCost = new(ProfilerCategory.Animation, "Athlete Aquatic Legs");
        [SerializeField] SkinnedMeshRenderer body;
        Leg left, right;
        ProneFlutterPose flutter;
        Transform hips;
        Vector3 pelvisForward, pelvisRight, pelvisDown;
        int leftSeated, rightSeated;
        int leftAquatic, rightAquatic, leftDeepHip, rightDeepHip;
        float effort, strideOffset, boostTime = 1f, boostPower;
        bool loaded;

        public void Configure(SkinnedMeshRenderer renderer)
        {
            body = renderer;
            if (isActiveAndEnabled) Bind();
        }
        internal SkinnedMeshRenderer Body => body;

        void Awake() => Bind();

        void Bind()
        {
            if (body == null) return;
            var animator = GetComponent<Animator>();
            var bind = new BindAxes(transform, body);
            left = new Leg(animator, bind, true);
            right = new Leg(animator, bind, false);
            flutter = new ProneFlutterPose(animator, transform);
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var pelvisBind = Quaternion.Inverse(bind.Rotation(hips));
            pelvisForward = pelvisBind * Vector3.forward;
            pelvisRight = pelvisBind * Vector3.right;
            pelvisDown = pelvisBind * Vector3.down;
            leftSeated = Shape("Hip_L_Seated");
            rightSeated = Shape("Hip_R_Seated");
            leftAquatic = Shape("HipContour_L_Aquatic");
            rightAquatic = Shape("HipContour_R_Aquatic");
            leftDeepHip = Shape("HipContour_L_Deep");
            rightDeepHip = Shape("HipContour_R_Deep");
        }

        void LateUpdate() => EvaluateSeatedShape();

        internal void EvaluateSeatedShape()
        {
            if (body == null) return;
            // Play Mode script reload restores the renderer reference but discards the derived axes.
            if (left == null) Bind();
            if (hips == null) return;
            Vector3 forward = hips.TransformDirection(pelvisForward);
            Vector3 rightward = hips.TransformDirection(pelvisRight);
            if (leftSeated >= 0) body.SetBlendShapeWeight(leftSeated, left.SeatedWeight(forward, rightward));
            if (rightSeated >= 0) body.SetBlendShapeWeight(rightSeated, right.SeatedWeight(forward, rightward));
            if (leftAquatic < 0 && rightAquatic < 0 && leftDeepHip < 0 && rightDeepHip < 0) return;
            Vector3 down = hips.TransformDirection(pelvisDown);
            ApplyHipContour(left, leftAquatic, leftDeepHip, forward, down);
            ApplyHipContour(right, rightAquatic, rightDeepHip, forward, down);
        }

        void ApplyHipContour(Leg leg, int aquaticShape, int deepShape, Vector3 forward, Vector3 down)
        {
            float angle = leg.ForwardFlexion(forward, down);
            float aquatic = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(34f, 65f, angle));
            float deep = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(65f, 88f, angle));
            // Crossfade the two fits so a seated pose never stacks both corrections.
            if (aquaticShape >= 0) body.SetBlendShapeWeight(aquaticShape, 100f * aquatic * (1f - deep));
            if (deepShape >= 0) body.SetBlendShapeWeight(deepShape, 100f * deep);
        }

        int Shape(string suffix)
        {
            for (int i = 0; i < body.sharedMesh.blendShapeCount; i++)
                if (body.sharedMesh.GetBlendShapeName(i).EndsWith(suffix, System.StringComparison.Ordinal)) return i;
            return -1;
        }

        public void Preview(Motion motion, float phase, float seconds)
        {
            if (motion == Motion.Authored) return;
            float movement = motion == Motion.Sprint ? 2f : motion == Motion.Crawl ? 1f : 0f;
            float lead = 0f, intensity = 0f;
            switch (motion)
            {
                case Motion.Block: lead = .10f; intensity = .58f; break;
                case Motion.Save: lead = .07f; intensity = .91f; break;
                case Motion.Jump: lead = .39f; intensity = 1f; break;
            }
            if (intensity > 0f) phase = seconds * (.82f + .23f * intensity);
            Apply(transform.forward, movement, phase, phase, 0f, intensity * .6f,
                Elevation.Sample(seconds - lead, intensity));
        }

        internal void ApplyLive(Vector3 facing, float movement, float phase, float throwPress,
            float support, float rise, float delta, float shotTime = -1f, float shotStrength = 0f)
        {
            effort = Mathf.MoveTowards(effort, support, delta * (support > effort ? 6f : 3.6f));
            // Accumulate only the extra kick cadence. The authored stroke phase stays intact.
            strideOffset = Mathf.Repeat(strideOffset + effort * delta * .37f, 1f);
            if (!loaded && rise > .26f)
            {
                loaded = true;
                boostTime = 0f;
                boostPower = rise;
            }
            else if (loaded && rise < .11f) loaded = false;
            boostTime = Mathf.Min(1f, boostTime + delta);
            if (loaded) boostPower = Mathf.Max(boostPower, rise);
            var boost = shotTime >= 0f ? Elevation.Sample(shotTime, shotStrength) : Elevation.Sample(boostTime, boostPower);
            float proneBlend = 1f - Mathf.Max(throwPress, boost.Weight * .46f);
            Apply(facing, movement * proneBlend, phase, phase + strideOffset, throwPress, effort, boost);
        }

        internal void PreviewShot(float seconds, float lift, float shotTime, float strength) =>
            Apply(transform.forward, 0f, seconds, seconds, Mathf.InverseLerp(.07f, .48f, lift) * .72f,
                lift * .65f, Elevation.Sample(shotTime, strength));

        internal void ApplyCeremony(Vector3 facing, float phase, float seconds) =>
            Apply(facing, 0f, phase, phase, 0f, .30f, Elevation.Sample(seconds - .59f, 1f));

        public static float PreviewJumpHeight(float seconds)
        {
            float load = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.39f, .54f, seconds));
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.54f, .80f, seconds));
            float settle = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.80f, 1.37f, seconds));
            return -.059f * load * (1f - rise) + .36f * rise * (1f - settle);
        }

        void Apply(Vector3 facing, float movement, float phase, float treadPhase, float press, float support, Elevation boost)
        {
            if (left?.Ready != true || right?.Ready != true) return;
            using var measurement = PoseCost.Auto();
            Vector3 across = Vector3.Cross(Vector3.up, facing).normalized;
            float prone = ProneFlutterPose.Weight(movement);
            if (prone < 1f)
            {
                float tread = Mathf.Repeat(treadPhase, 1f) * (2f * Mathf.PI);
                left.Tread(facing, -across, tread, press, support, boost);
                right.Tread(facing, across, tread + Mathf.PI, press, support, boost);
            }
            flutter.Apply(facing, movement, phase);
            if (prone <= 0f) return;
            float cycle = Mathf.Repeat(phase, 1f) * (2f * Mathf.PI);
            var anterior = -Vector3.up;
            left.PointFoot(anterior, cycle * 3f, prone);
            right.PointFoot(anterior, cycle * 3f + Mathf.PI, prone);
        }

        readonly struct Elevation
        {
            public readonly float Weight, Extension;

            Elevation(float weight, float extension) => (Weight, Extension) = (weight, extension);

            public static Elevation Sample(float time, float strength)
            {
                float tuck = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, .135f, time));
                float drive = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.13f, .32f, time));
                float recovery = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.30f, .68f, time));
                return new Elevation(strength * tuck * (1f - recovery), drive);
            }
        }

        sealed class BindAxes
        {
            readonly Transform[] bones;
            readonly Matrix4x4[] bind;
            readonly Matrix4x4 meshToModel;

            public BindAxes(Transform model, SkinnedMeshRenderer body)
            {
                bones = body.bones;
                bind = body.sharedMesh.bindposes;
                meshToModel = model.worldToLocalMatrix * body.transform.localToWorldMatrix;
            }

            Matrix4x4 Frame(Transform joint)
            {
                int index = System.Array.IndexOf(bones, joint);
                return index < 0 ? Matrix4x4.identity : meshToModel * bind[index].inverse;
            }

            public Quaternion LocalFrame(Transform joint, Transform end, Vector3 anterior)
            {
                var bone = Frame(joint);
                Vector3 segment = Frame(end).GetColumn(3) - bone.GetColumn(3);
                return Quaternion.Inverse(Quaternion.LookRotation(bone.inverse.MultiplyVector(segment),
                    bone.inverse.MultiplyVector(anterior)));
            }

            public Quaternion Rotation(Transform joint) => Frame(joint).rotation;
        }

        sealed class Leg
        {
            readonly Transform thigh, shin, foot, toe;
            readonly Quaternion thighAxis, shinAxis, footAxis, toeRest;
            readonly float femurLength, shinLength;
            public bool Ready => toe != null && foot != null && shin != null && thigh != null;

            public Leg(Animator animator, BindAxes bind, bool left)
            {
                thigh = animator.GetBoneTransform(left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg);
                shin = animator.GetBoneTransform(left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg);
                foot = animator.GetBoneTransform(left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot);
                toe = animator.GetBoneTransform(left ? HumanBodyBones.LeftToes : HumanBodyBones.RightToes);
                if (!Ready) return;
                thighAxis = bind.LocalFrame(thigh, shin, Vector3.forward);
                shinAxis = bind.LocalFrame(shin, foot, Vector3.forward);
                footAxis = bind.LocalFrame(foot, toe, Vector3.up);
                toeRest = Quaternion.Inverse(bind.Rotation(foot)) * bind.Rotation(toe);
                femurLength = Vector3.Distance(thigh.position, shin.position);
                shinLength = Vector3.Distance(shin.position, foot.position);
            }

            public void Tread(Vector3 forward, Vector3 outside, float phase, float press, float support, Elevation boost)
            {
                float outward = Mathf.Cos(phase);
                float sweep = Mathf.Sin(phase);
                // The ankle sweeps a mostly horizontal oval. A forward,
                // outward knee pole maintains hip turnout while it recovers.
                float length = femurLength + shinLength;
                Vector3 ankle = forward * Mathf.Lerp(.02f + .17f * sweep, -.06f, press) +
                    outside * Mathf.Lerp(.19f + (.16f - .044f * support) * outward, .18f, press) -
                    Vector3.up * Mathf.Lerp(.66f + .035f * outward + .052f * support, .94f, press);
                Vector3 pole = forward * (.35f - .05f * sweep) + outside * (.26f + .06f * outward - .075f * support);
                if (boost.Weight > 0f)
                {
                    float drive = boost.Extension;
                    float sweepOut = Mathf.Sin(drive * Mathf.PI);
                    var thrust = forward * Mathf.Lerp(-.055f, -.16f, drive) +
                        outside * (.13f - .10f * drive + .12f * sweepOut) - Vector3.up * Mathf.Lerp(.60f, .956f, drive);
                    ankle = Vector3.Lerp(ankle, thrust, boost.Weight);
                    pole = Vector3.Lerp(pole, forward * .39f + outside * (.20f - .13f * drive), boost.Weight);
                }
                ankle *= length;
                Vector3 axis = ankle.normalized;
                float distance = Mathf.Clamp(ankle.magnitude, .56f * length, .98f * length);
                float along = (femurLength * femurLength - shinLength * shinLength + distance * distance) / (2f * distance);
                float lift = Mathf.Sqrt(Mathf.Max(0f, femurLength * femurLength - along * along));
                Vector3 knee = axis * along + Vector3.ProjectOnPlane(pole, axis).normalized * lift;
                Vector3 femur = knee.normalized;
                Vector3 shank = (axis * distance - knee).normalized;
                Vector3 thighFront = -Vector3.ProjectOnPlane(shank, femur).normalized;
                Vector3 shinFront = Vector3.ProjectOnPlane(femur, shank).normalized;
                thigh.rotation = Quaternion.LookRotation(femur, thighFront) * thighAxis;
                shin.rotation = Quaternion.LookRotation(shank, shinFront) * shinAxis;

                float spread = Mathf.Clamp(.22f + .22f * Mathf.Cos(phase - .28f), 0f, .44f);
                spread = Mathf.Lerp(spread, Mathf.Lerp(.37f, .035f, boost.Extension), boost.Weight);
                Vector3 footFront = Vector3.ProjectOnPlane(shinFront + outside * spread, shank).normalized;
                float bend = Mathf.Lerp(53f + 20f * Mathf.Sin(phase + .58f), 32f, press);
                bend = Mathf.Lerp(bend, Mathf.Lerp(68f, 19f, boost.Extension), boost.Weight);
                AimFoot(shank, footFront, bend, 1f);
            }

            public void PointFoot(Vector3 anterior, float beat, float weight)
            {
                Vector3 shank = (foot.position - shin.position).normalized;
                Vector3 front = Vector3.ProjectOnPlane(anterior, shank);
                // The shank can still be nearly vertical in the transition.
                // Preserve its last resolved ankle orientation in that region.
                if (front.sqrMagnitude < .12f) return;
                AimFoot(shank, front.normalized, 10f + 4f * Mathf.Sin(beat - 1.6f), weight * weight);
            }

            public float SeatedWeight(Vector3 forward, Vector3 across)
            {
                if (!Ready) return 0f;
                Vector3 femur = (shin.position - thigh.position).normalized;
                float flexion = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.83f, .98f, Vector3.Dot(femur, forward)));
                float adduction = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .46f, Mathf.Abs(Vector3.Dot(femur, across))));
                return 100f * flexion * adduction;
            }

            public float ForwardFlexion(Vector3 forward, Vector3 down)
            {
                if (!Ready) return 0f;
                Vector3 femur = shin.position - thigh.position;
                return Mathf.Atan2(Vector3.Dot(femur, forward), Vector3.Dot(femur, down)) * Mathf.Rad2Deg;
            }

            void AimFoot(Vector3 shank, Vector3 anterior, float bend, float weight)
            {
                var swing = Quaternion.AngleAxis(bend, Vector3.Cross(shank, anterior).normalized);
                var desired = Quaternion.LookRotation(swing * shank, swing * anterior) * footAxis;
                foot.rotation = Quaternion.Slerp(foot.rotation, desired, weight);
                toe.localRotation = Quaternion.Slerp(toe.localRotation, toeRest, weight);
            }
        }
    }
}

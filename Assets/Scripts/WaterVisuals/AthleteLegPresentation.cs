using Unity.Profiling;
using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Candidate-only aquatic leg posing from the fitted bind axes.</summary>
    [DefaultExecutionOrder(190), DisallowMultipleComponent, RequireComponent(typeof(Animator))]
    public sealed class AthleteLegPresentation : MonoBehaviour
    {
        public enum Motion { Authored, Tread, Crawl, Sprint, Block, Save, Jump }

        static readonly ProfilerMarker PoseCost = new(ProfilerCategory.Animation, "Athlete Aquatic Legs");
        [SerializeField] SkinnedMeshRenderer body;
        Leg left, right;
        ProneFlutterPose flutter;
        Transform hips;
        Vector3 pelvisForward, pelvisRight;
        int leftSeated, rightSeated;

        public void Configure(SkinnedMeshRenderer renderer) => body = renderer;

        void Awake()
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
            leftSeated = Shape("Hip_L_Seated");
            rightSeated = Shape("Hip_R_Seated");
        }

        void LateUpdate()
        {
            if (hips == null || leftSeated < 0 && rightSeated < 0) return;
            Vector3 forward = hips.TransformDirection(pelvisForward);
            Vector3 rightward = hips.TransformDirection(pelvisRight);
            if (leftSeated >= 0) body.SetBlendShapeWeight(leftSeated, left.SeatedWeight(forward, rightward));
            if (rightSeated >= 0) body.SetBlendShapeWeight(rightSeated, right.SeatedWeight(forward, rightward));
        }

        int Shape(string suffix)
        {
            for (int i = 0; i < body.sharedMesh.blendShapeCount; i++)
                if (body.sharedMesh.GetBlendShapeName(i).EndsWith(suffix, System.StringComparison.Ordinal)) return i;
            return -1;
        }

        public void Preview(Motion motion, float phase)
        {
            if (motion == Motion.Authored) return;
            if (motion == Motion.Jump)
            {
                if (left?.Ready != true || right?.Ready != true) return;
                float preload = Mathf.SmoothStep(36f, 75f, Mathf.InverseLerp(0f, .34f, phase));
                float extension = Mathf.SmoothStep(preload, 12f, Mathf.InverseLerp(.35f, .60f, phase));
                float bend = Mathf.SmoothStep(extension, 33f, Mathf.InverseLerp(.70f, 1f, phase));
                left.ThrustFoot(transform.forward, bend);
                right.ThrustFoot(transform.forward, bend);
                return;
            }
            float move = motion == Motion.Sprint ? 2f : motion == Motion.Crawl ? 1f : 0f;
            float press = motion is Motion.Block or Motion.Save
                ? Mathf.Sin(Mathf.Clamp01(phase) * Mathf.PI) * (motion == Motion.Save ? .84f : .64f)
                : 0f;
            // The save clip is short. One fractional kick and a leg press
            // keep it at a comparable cadence to the standing tread.
            if (motion == Motion.Save) phase *= .48f;
            Apply(transform.forward, move, phase, press);
        }

        internal void Apply(Vector3 facing, float movement, float phase, float press)
        {
            if (left?.Ready != true || right?.Ready != true) return;
            using var measurement = PoseCost.Auto();
            Vector3 across = Vector3.Cross(Vector3.up, facing).normalized;
            float cycle = Mathf.Repeat(phase, 1f) * (2f * Mathf.PI);
            left.Tread(facing, -across, cycle, press);
            right.Tread(facing, across, cycle + Mathf.PI, press);
            flutter.Apply(facing, movement, phase);
            float prone = ProneFlutterPose.Weight(movement);
            if (prone <= 0f) return;
            var anterior = -Vector3.up;
            left.PointFoot(anterior, cycle * 3f, prone);
            right.PointFoot(anterior, cycle * 3f + Mathf.PI, prone);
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

            public void Tread(Vector3 forward, Vector3 outside, float phase, float press)
            {
                float outward = Mathf.Cos(phase);
                float sweep = Mathf.Sin(phase);
                // The ankle sweeps a mostly horizontal oval. A forward,
                // outward knee pole maintains hip turnout while it recovers.
                float length = femurLength + shinLength;
                Vector3 ankle = (forward * Mathf.Lerp(.02f + .17f * sweep, -.06f, press) +
                    outside * Mathf.Lerp(.19f + .16f * outward, .18f, press) -
                    Vector3.up * Mathf.Lerp(.66f + .035f * outward, .94f, press)) * length;
                Vector3 pole = forward * (.35f - .05f * sweep) + outside * (.26f + .06f * outward);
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
                Vector3 footFront = Vector3.ProjectOnPlane(shinFront + outside * spread, shank).normalized;
                float bend = Mathf.Lerp(53f + 20f * Mathf.Sin(phase + .58f), 32f, press);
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

            public void ThrustFoot(Vector3 anterior, float bend)
            {
                Vector3 shank = (foot.position - shin.position).normalized;
                Vector3 front = Vector3.ProjectOnPlane(anterior, shank);
                if (front.sqrMagnitude > .12f) AimFoot(shank, front.normalized, bend, 1f);
            }

            public float SeatedWeight(Vector3 forward, Vector3 across)
            {
                if (!Ready) return 0f;
                Vector3 femur = (shin.position - thigh.position).normalized;
                float flexion = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.83f, .98f, Vector3.Dot(femur, forward)));
                float adduction = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.18f, .46f, Mathf.Abs(Vector3.Dot(femur, across))));
                return 100f * flexion * adduction;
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

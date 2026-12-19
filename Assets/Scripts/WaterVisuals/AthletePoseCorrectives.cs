using System;
using Unity.Profiling;
using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Applies authored surface corrections after the production rig finishes posing.</summary>
    [DefaultExecutionOrder(190), DisallowMultipleComponent]
    public sealed class AthletePoseCorrectives : MonoBehaviour
    {
        static readonly string[] Poses = { "Lowered", "Forward", "Elevated", "Loaded" };
        static readonly Vector3[] Directions =
        {
            new Vector3(.09f, -.99f, .08f).normalized,
            new Vector3(.38f, -.14f, .90f).normalized,
            new Vector3(.43f, .90f, .03f).normalized,
            new Vector3(.71f, .45f, -.54f).normalized
        };
        [SerializeField] SkinnedMeshRenderer body;
        [SerializeField] DynamicFit fit;
        static readonly ProfilerMarker DynamicCost = new(ProfilerCategory.Animation, "Athlete Dynamic Correctives");
        Transform chest, leftArm, rightArm, leftElbow, rightElbow;
        Quaternion restChest;
        SwimmerIdentity athlete;
        ShotCharge charge;
        SwimmerCombatActions combat;
        readonly int[] leftShapes = new int[4], rightShapes = new int[4];
        readonly float[] weights = new float[4];
        int contact = -1;
        float contactWeight, fieldContactWeight;
        bool ready;

        public void SetBody(SkinnedMeshRenderer target)
        {
            body = target;
            ready = false;
        }

        public void SetDynamicFit(string json) => fit = JsonUtility.FromJson<DynamicFit>(json);

        internal SkinnedMeshRenderer Body => body;
        internal void SetFieldContactWeight(float weight) => fieldContactWeight = weight;

        internal void CopyFitTo(AthletePoseCorrectives copy)
        {
            copy.ready = false;
            copy.fit = null;
            if (fit != null) copy.SetDynamicFit(JsonUtility.ToJson(fit));
        }

        void LateUpdate() => Evaluate();

        internal void Evaluate()
        {
            if (!ready && !Bind()) return;
            bool loaded = charge != null && athlete.IsFieldPlayer && charge.IsCharging && athlete.Interaction.HasBall &&
                (combat == null || combat.Pump.Load <= .01f);
            contactWeight = Mathf.MoveTowards(contactWeight, loaded ? 100f : 0f, Time.deltaTime * 850f);
            float legacyContact = contactWeight * (1f - fieldContactWeight);
            SetShoulder(leftArm, leftElbow, leftShapes, 0f, 1f);
            SetShoulder(rightArm, rightElbow, rightShapes, legacyContact * .01f, 1f - .50f * fieldContactWeight);
            if (contact >= 0) body.SetBlendShapeWeight(contact, legacyContact);
            if (fit?.groups == null) return;
            using var measurement = DynamicCost.Auto();
            foreach (var group in fit.groups) group.Apply(body, fieldContactWeight);
        }

        bool Bind()
        {
            if (body == null || body.sharedMesh == null) return false;
            var animator = GetComponent<Animator>();
            chest = animator.GetBoneTransform(HumanBodyBones.UpperChest);
            leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
            rightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
            rightElbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm);
            if (chest == null || leftArm == null || rightArm == null || leftElbow == null || rightElbow == null) return false;
            int chestIndex = Array.IndexOf(body.bones, chest);
            if (chestIndex < 0) return false;
            restChest = body.transform.localRotation * body.sharedMesh.bindposes[chestIndex].inverse.rotation;
            for (int i = 0; i < Poses.Length; i++)
            {
                leftShapes[i] = Shape("Shoulder_L_" + Poses[i]);
                rightShapes[i] = Shape("Shoulder_R_" + Poses[i]);
            }
            contact = Shape("LoadedWristRelief");
            if (fit?.groups != null)
                foreach (var group in fit.groups) group.Bind(animator, chest, body, Shape);
            if (TryGetComponent<RiggedSwimmerVisual>(out var visual)) athlete = visual.identity;
            if (athlete != null)
            {
                charge = athlete.GetComponent<ShotCharge>();
                combat = athlete.GetComponent<SwimmerCombatActions>();
            }
            ready = true;
            return true;
        }

        int Shape(string name)
        {
            for (int i = 0; i < body.sharedMesh.blendShapeCount; i++)
                if (body.sharedMesh.GetBlendShapeName(i).EndsWith(name, StringComparison.Ordinal)) return i;
            return -1;
        }

        void SetShoulder(Transform arm, Transform elbow, int[] shapes, float loaded, float layer)
        {
            Vector3 direction = restChest * chest.InverseTransformDirection(elbow.position - arm.position).normalized;
            direction.x = Mathf.Abs(direction.x);
            float total = 0f;
            for (int i = 0; i < shapes.Length; i++)
            {
                float dot = Vector3.Dot(direction, Directions[i]);
                float onset = i == 0 ? .94f : .62f;
                weights[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(onset, .98f, dot));
                total += weights[i];
            }
            float scale = 100f * layer * (1f - loaded) / Mathf.Max(1f, total);
            for (int i = 0; i < shapes.Length; i++)
                if (shapes[i] >= 0) body.SetBlendShapeWeight(shapes[i], weights[i] * scale);
            if (shapes[3] >= 0 && loaded > 0f)
                body.SetBlendShapeWeight(shapes[3], weights[3] * scale + loaded * 100f);
        }

        [Serializable]
        sealed class DynamicFit
        {
            public JointFit[] groups;
        }

        [Serializable]
        sealed class JointFit
        {
            public string joint;
            public string supportJoint;
            public string referenceJoint;
            public bool fieldContact, fullPoseWeight;
            public Quaternion neutral;
            public float neutralStart, neutralEnd, nearAngle, farAngle;
            public Channel[] channels;
            Transform bone, reference, support;
            float gateStart, gateFull, near, far;
            bool fieldActive;
            bool generalRightShoulder;

            public void Bind(Animator animator, Transform chest, SkinnedMeshRenderer renderer, Func<string, int> findShape)
            {
                if (!Enum.TryParse(joint, out HumanBodyBones humanBone)) return;
                bone = animator.GetBoneTransform(humanBone);
                generalRightShoulder = !fieldContact && !fullPoseWeight && humanBone == HumanBodyBones.RightUpperArm;
                reference = humanBone is HumanBodyBones.LeftUpperArm or HumanBodyBones.RightUpperArm
                    ? chest : animator.GetBoneTransform(HumanBodyBones.Hips);
                if (Enum.TryParse(referenceJoint, out HumanBodyBones anchor)) reference = animator.GetBoneTransform(anchor);
                if (Enum.TryParse(supportJoint, out HumanBodyBones secondary)) support = animator.GetBoneTransform(secondary);
                gateStart = Mathf.Cos(neutralStart * .5f * Mathf.Deg2Rad);
                gateFull = Mathf.Cos(neutralEnd * .5f * Mathf.Deg2Rad);
                near = Mathf.Cos((nearAngle > 0f ? nearAngle : 12f) * .5f * Mathf.Deg2Rad);
                far = Mathf.Cos((farAngle > 0f ? farAngle : 56f) * .5f * Mathf.Deg2Rad);
                foreach (var channel in channels)
                {
                    channel.index = findShape(channel.shape);
                    channel.applied = channel.index >= 0 ? renderer.GetBlendShapeWeight(channel.index) : 0f;
                }
            }

            public void Apply(SkinnedMeshRenderer renderer, float fieldWeight)
            {
                if (bone == null || reference == null) return;
                if (fieldContact)
                {
                    bool active = fieldWeight > .001f;
                    if (!active && !fieldActive) return;
                    fieldActive = active;
                }
                Quaternion inverseReference = Quaternion.Inverse(reference.rotation);
                Quaternion rotation = inverseReference * bone.rotation;
                bool useSupport = support != null;
                Quaternion secondary = useSupport ? inverseReference * support.rotation : Quaternion.identity;
                float gate = fieldContact ? fieldWeight : 1f - Mathf.SmoothStep(0f, 1f,
                    Mathf.InverseLerp(gateFull, gateStart, Mathf.Abs(Quaternion.Dot(rotation, neutral))));
                if (generalRightShoulder) gate *= 1f - .50f * fieldWeight;
                float total = 0f;
                foreach (var channel in channels)
                {
                    float similarity = Mathf.Abs(Quaternion.Dot(rotation, channel.center));
                    if (useSupport) similarity = .82f * similarity + .18f * Mathf.Abs(Quaternion.Dot(secondary, channel.supportCenter));
                    channel.weight = gate > 0f ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(far, near, similarity)) : 0f;
                    total += channel.weight;
                }
                float scale = 100f * gate / Mathf.Max(1f, total);
                foreach (var channel in channels)
                {
                    float weight = channel.weight * scale;
                    if (channel.index < 0 || weight == channel.applied) continue;
                    renderer.SetBlendShapeWeight(channel.index, weight);
                    channel.applied = weight;
                }
            }
        }

        [Serializable]
        sealed class Channel
        {
            public string shape;
            public Quaternion center, supportCenter;
            [NonSerialized] public int index;
            [NonSerialized] public float weight, applied;
        }
    }
}

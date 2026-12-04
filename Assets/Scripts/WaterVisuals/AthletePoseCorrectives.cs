using System;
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
        Transform chest, leftArm, rightArm, leftElbow, rightElbow;
        Quaternion restChest;
        SwimmerIdentity athlete;
        ShotCharge charge;
        SwimmerCombatActions combat;
        readonly int[] leftShapes = new int[4], rightShapes = new int[4];
        readonly float[] weights = new float[4];
        int contact = -1;
        float contactWeight;
        bool ready;

        public void SetBody(SkinnedMeshRenderer target)
        {
            body = target;
            ready = false;
        }

        void LateUpdate()
        {
            if (!ready && !Bind()) return;
            bool loaded = charge != null && athlete.IsFieldPlayer && charge.IsCharging && athlete.Interaction.HasBall &&
                (combat == null || combat.Pump.Load <= .01f);
            contactWeight = Mathf.MoveTowards(contactWeight, loaded ? 100f : 0f, Time.deltaTime * 850f);
            SetShoulder(leftArm, leftElbow, leftShapes, 0f);
            SetShoulder(rightArm, rightElbow, rightShapes, contactWeight * .01f);
            if (contact >= 0) body.SetBlendShapeWeight(contact, contactWeight);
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

        void SetShoulder(Transform arm, Transform elbow, int[] shapes, float loaded)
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
            float scale = 100f * (1f - loaded) / Mathf.Max(1f, total);
            for (int i = 0; i < shapes.Length; i++)
                if (shapes[i] >= 0) body.SetBlendShapeWeight(shapes[i], weights[i] * scale);
            if (shapes[3] >= 0 && loaded > 0f)
                body.SetBlendShapeWeight(shapes[3], weights[3] * scale + loaded * 100f);
        }
    }
}

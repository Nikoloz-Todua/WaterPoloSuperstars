using System.Collections.Generic;
using UnityEngine;
using ToduStudios.WaterPolo.WaterVisuals;

namespace ToduStudios.WaterPolo
{
    internal sealed class CeremonyPalm
    {
        readonly Transform upper, elbow, wrist;
        readonly Quaternion anatomicalFrame;
        readonly Vector3 centre;
        readonly (Transform Joint, Quaternion Bind, Vector3 Axis, float Bend, int Digit)[] digits;

        public CeremonyPalm(Transform upper, Transform elbow, Transform wrist, bool left)
        {
            this.upper = upper;
            this.elbow = elbow;
            this.wrist = wrist;
            if (wrist == null) return;
            string suffix = left ? "_l" : "_r";
            var index = wrist.Find("index_01" + suffix);
            var pinky = wrist.Find("pinky_01" + suffix);
            if (index != null && pinky != null)
            {
                var fingers = (index.localPosition + pinky.localPosition) * .5f;
                var across = index.localPosition - pinky.localPosition;
                var normal = (left ? Vector3.Cross(across,fingers) : Vector3.Cross(fingers,across)).normalized;
                anatomicalFrame = Quaternion.LookRotation(fingers,normal);
                centre = fingers*.64f + normal*.014f;
            }
            else
            {
                anatomicalFrame = Quaternion.identity;
                centre = Vector3.forward * .065f;
            }
            var joints = new List<(Transform, Quaternion, Vector3, float, int)>(15);
            Vector3 normalWorld = wrist.TransformDirection(anatomicalFrame * Vector3.up);
            int digit = 0;
            foreach (string name in new[] { "index", "middle", "ring", "pinky", "thumb" })
            {
                var node = wrist.Find(name + "_01" + suffix);
                for (int i=1; node != null && i<3; i++)
                {
                    var next = node.Find(name + (i==1 ? "_02" : "_03") + suffix);
                    if (next == null) break;
                    Vector3 axis = Vector3.Cross(next.position-node.position,normalWorld).normalized;
                    joints.Add((node,node.localRotation,node.InverseTransformDirection(axis),i==1 ? 29f : 32f,digit));
                    node=next;
                }
                digit++;
            }
            digits=joints.ToArray();
        }

        public bool Ready => upper != null && elbow != null && wrist != null;
        public Vector3 Position => wrist.TransformPoint(centre);
        public Vector3 Normal => wrist.TransformDirection(anatomicalFrame*Vector3.up);
        public float Reach => Ready ? Vector3.Distance(upper.position,elbow.position) + Vector3.Distance(elbow.position,wrist.position) : .5f;

        public void Align(Vector3 point, Vector3 normal, Vector3 fingers, Vector3 elbowPole, float weight, float maxCorrection, bool keepPalmTarget = false)
        {
            if (!Ready || weight<=0f) return;
            fingers=Vector3.ProjectOnPlane(fingers,normal).normalized;
            if (fingers.sqrMagnitude < .01f) return;
            Quaternion target=Quaternion.LookRotation(fingers,normal)*Quaternion.Inverse(anatomicalFrame);
            Quaternion rotation=Quaternion.Slerp(wrist.rotation,target,weight);
            Vector3 goal=point-rotation*Vector3.Scale(centre,wrist.lossyScale);
            goal=wrist.position+Vector3.ClampMagnitude(goal-wrist.position,maxCorrection)*weight;
            WaterPoloThrowPose.Reach(upper,elbow,wrist,goal,elbowPole,1f);
            // Bound the final wrist flex relative to the forearm.
            Vector3 direction=Vector3.RotateTowards((wrist.position-elbow.position).normalized,fingers,72f*Mathf.Deg2Rad,0f);
            if (keepPalmTarget)
            {
                // The bounded wrist changed the palm offset. Resolve the arm again against
                // that final rotation so the palm remains on the contact surface.
                Vector3 corrected = point-rotation*Vector3.Scale(centre,wrist.lossyScale);
                WaterPoloThrowPose.Reach(upper,elbow,wrist,
                    wrist.position+Vector3.ClampMagnitude(corrected-wrist.position,.15f)*weight,elbowPole,1f);
                wrist.rotation=rotation;
                return;
            }
            if (Vector3.Cross(direction,normal).sqrMagnitude > .005f)
                wrist.rotation=Quaternion.Slerp(wrist.rotation,Quaternion.LookRotation(direction,normal)*Quaternion.Inverse(anatomicalFrame),weight);
        }

        public void Close(float weight)
        {
            if (digits==null) return;
            foreach (var finger in digits)
                if (finger.Digit < 4)
                    finger.Joint.localRotation=finger.Bind*Quaternion.AngleAxis(finger.Bend*weight,finger.Axis);
        }

        public void ShowDigits(int count, float weight)
        {
            if (digits == null) return;
            foreach (var finger in digits)
            {
                float bend = finger.Digit < count ? 0f : finger.Bend * 1.85f;
                finger.Joint.localRotation = Quaternion.Slerp(finger.Joint.localRotation,
                    finger.Bind * Quaternion.AngleAxis(bend, finger.Axis), weight);
            }
        }
    }
}

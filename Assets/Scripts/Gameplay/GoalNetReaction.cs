using UnityEngine;

namespace ToduStudios.WaterPolo
{
    /// <summary>Visual net response driven by the evaluated ball reaching the enclosure.</summary>
    [DefaultExecutionOrder(325), DisallowMultipleComponent]
    public sealed class GoalNetReaction : MonoBehaviour
    {
        [SerializeField] private GoalMouth goal;
        [SerializeField] private BallController ball;
        [SerializeField] private PrototypeMatch match;
        [SerializeField] private Transform[] strands = new Transform[0];
        [SerializeField, Range(0f, .4f)] private float maximumDeformation = .24f;
        private MeshFilter net;
        private Mesh original, dynamicNet;
        private Vector3[] rest, positions;
        private float[] fixedWeight;
        private GoalReplayDirector replay;
        private Vector3 lastBall, contact, direction;
        private float impactTime = float.NegativeInfinity, strength, lastTime, enteredAt;
        private Vector3[] legacyRest;
        private bool tracking, deformed;
        public bool Reacting => tracking || match != null && match.PresentationTime - impactTime < 1.2f;

        private void Awake()
        {
            replay = FindAnyObjectByType<GoalReplayDirector>();
            if (strands.Length != 1 || !strands[0].TryGetComponent(out net) || net.sharedMesh == null)
            {
                legacyRest = new Vector3[strands.Length];
                for(int i=0;i<strands.Length;i++) legacyRest[i]=strands[i].localPosition;
                return;
            }
            original = net.sharedMesh;
            dynamicNet = Instantiate(original);
            dynamicNet.MarkDynamic();
            rest = dynamicNet.vertices;
            positions = new Vector3[rest.Length];
            fixedWeight = new float[rest.Length];
            for (int i = 0; i < rest.Length; i++)
            {
                Vector3 p = goal.transform.InverseTransformPoint(net.transform.TransformPoint(rest[i]));
                // The mouth, floating bottom rail and rear upright frame are pinned.
                float mouth = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.08f,.27f,p.z));
                float bottom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-.10f,.07f,p.y));
                float side = Mathf.Abs(p.x) / (goal.Width * .5f);
                float rearFrame = Mathf.InverseLerp(goal.Depth-.20f,goal.Depth,p.z) *
                    Mathf.Max(Mathf.InverseLerp(.89f,1f,side),Mathf.InverseLerp(goal.Height-.23f,goal.Height-.10f,p.y));
                fixedWeight[i] = mouth * bottom * (1f-rearFrame);
            }
            var bounds = dynamicNet.bounds;
            bounds.Expand(.8f);
            dynamicNet.bounds = bounds;
            net.sharedMesh = dynamicNet;
        }

        private void OnEnable()
        {
            if (ball != null) { ball.Netted += EnterNet; ball.Contact += ContactNet; }
            if (match != null) { match.Changed += PhaseChanged; match.NewMatch += ResetNet; }
        }

        private void OnDisable()
        {
            if (ball != null) { ball.Netted -= EnterNet; ball.Contact -= ContactNet; }
            if (match != null) { match.Changed -= PhaseChanged; match.NewMatch -= ResetNet; }
            ResetNet();
        }

        private void EnterNet(GoalMouth mouth, Vector3 position, float speed)
        {
            if (mouth != goal) return;
            tracking = true;
            lastBall = goal.transform.InverseTransformPoint(position);
            enteredAt = lastTime = match.PresentationTime;
            strength = Mathf.Clamp01(speed / 20f);
            impactTime = dynamicNet == null ? enteredAt : float.NegativeInfinity;
        }

        private void ContactNet(BallImpactEvent impact)
        {
            if (dynamicNet == null || tracking || impact.Kind != BallImpactKind.Frame || !match.IsPlaying) return;
            Vector3 p = goal.transform.InverseTransformPoint(impact.Position);
            if (p.z < .22f || p.z > goal.Depth + .10f || p.y < -.10f || p.y > goal.Height + .02f) return;
            Vector3 outward;
            if (Mathf.Abs(p.z-goal.Depth)<.09f && Mathf.Abs(p.x)<goal.Width*.5f)
                outward=Vector3.forward;
            else if (Mathf.Abs(Mathf.Abs(p.x)-goal.Width*.5f)<.09f)
                outward=Vector3.right*Mathf.Sign(p.x);
            else return;
            Vector3 incoming=goal.transform.InverseTransformDirection(impact.Incoming);
            float speed=Vector3.Dot(incoming,outward);
            if (Mathf.Abs(speed)<.7f) return;
            contact=impact.Position;
            direction=goal.transform.TransformDirection(outward*Mathf.Sign(speed));
            strength=Mathf.Clamp01(Mathf.Abs(speed)/12f);
            impactTime=match.PresentationTime;
        }

        private void PhaseChanged()
        {
            if (match.Phase != MatchPhase.GoalRestart) ResetNet();
        }

        private void ResetNet()
        {
            tracking = false;
            impactTime = float.NegativeInfinity;
            RestoreMesh();
        }

        private void RestoreMesh()
        {
            if (legacyRest != null)
            {
                for(int i=0;i<strands.Length;i++) if(strands[i]!=null) strands[i].localPosition=legacyRest[i];
            }
            if (!deformed || dynamicNet == null) return;
            dynamicNet.vertices = rest;
            deformed = false;
        }

        private void LateUpdate()
        {
            if (match == null || match.IsPaused) return;
            if (dynamicNet == null)
            {
                float legacyAge=match.PresentationTime-impactTime;
                if(legacyRest!=null && legacyAge>=0 && legacyAge<1.2f)
                    for(int i=0;i<strands.Length;i++) strands[i].localPosition=legacyRest[i]+Vector3.forward*
                        (Mathf.Sin(legacyAge*15f)*Mathf.Exp(-legacyAge*4f)*maximumDeformation*strength);
                else RestoreMesh();
                tracking=false;
                return;
            }
            float now = match.PresentationTime;
            bool playback = replay != null && replay.Active && replay.Phase != GoalPresentationPhase.Celebration;
            if (tracking && !playback)
            {
                Vector3 p = goal.transform.InverseTransformPoint(ball.PhysicsPosition);
                float radius = ball.Radius;
                Vector3 outward = Vector3.zero;
                if (p.z >= goal.Depth - radius - .012f) outward = Vector3.forward;
                else if (Mathf.Abs(p.x) >= goal.Width*.5f - radius - .012f && p.z > radius) outward = Vector3.right * Mathf.Sign(p.x);
                else if (p.y >= goal.Height - radius - .012f && p.z > radius) outward = Vector3.up;
                if (outward != Vector3.zero)
                {
                    float speed = Vector3.Dot(p-lastBall,outward) / Mathf.Max(.004f,now-lastTime);
                    contact = goal.transform.TransformPoint(p+outward*radius);
                    direction = goal.transform.TransformDirection(outward);
                    strength = Mathf.Max(strength*.85f, Mathf.Clamp01(speed/5f));
                    impactTime = now;
                    tracking = false;
                }
                else if (now-enteredAt > 1f || playback) tracking = false;
                lastBall = p;
                lastTime = now;
            }
            float age = (playback ? replay.PlaybackTime : now) - impactTime;
            if (age < 0f || age >= 1.15f) { RestoreMesh(); return; }
            Vector3 localContact = net.transform.InverseTransformPoint(contact);
            Vector3 localDirection = net.transform.InverseTransformDirection(direction);
            float amplitude = maximumDeformation * strength;
            for (int i=0;i<rest.Length;i++)
            {
                float distance = Vector3.Distance(rest[i],localContact);
                float delay = distance / 4.2f;
                float t = age-delay;
                float displacement = t > 0f ? Mathf.Sin(t*17f)*Mathf.Exp(-t*4.5f)*
                    Mathf.Exp(-distance*1.7f)*amplitude*fixedWeight[i] : 0f;
                positions[i] = rest[i] + localDirection*displacement;
            }
            dynamicNet.SetVertices(positions,0,positions.Length,UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            deformed = true;
        }

        private void OnDestroy()
        {
            if (net != null && net.sharedMesh == dynamicNet) net.sharedMesh = original;
            if (dynamicNet != null) Destroy(dynamicNet);
        }
    }
}





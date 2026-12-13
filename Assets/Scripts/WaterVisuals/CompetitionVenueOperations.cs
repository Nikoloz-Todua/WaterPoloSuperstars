using System;
using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Physical readouts and decorative personnel observe the active production match.</summary>
    [DisallowMultipleComponent]
    public sealed class CompetitionVenueOperations : MonoBehaviour
    {
        [Serializable]
        public struct Station
        {
            public Transform actor, head, hand, tilt;
            public Vector3 monitor;
            public bool seated, replay;
        }

        public PrototypeMatch match;
        public BallController ball;
        public Renderer[] clockFaces = Array.Empty<Renderer>();
        public VenueTeamFacility[] benches = Array.Empty<VenueTeamFacility>();
        public Renderer[] benchPanels = Array.Empty<Renderer>();
        public Station[] stations = Array.Empty<Station>();
        public Transform replayMarker;
        public TMPro.TMP_Text replayStatus;

        static readonly int ClockData = Shader.PropertyToID("_Timing");
        static readonly int PatternTime = Shader.PropertyToID("_WpsVenuePresentation");
        static readonly int ReducedMotion = Shader.PropertyToID("_WpsVenueReducedMotion");
        static readonly int GoalGraphic = Shader.PropertyToID("_WpsVenueGoal");
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int Royal = Shader.PropertyToID("_Royal");
        static readonly int Aqua = Shader.PropertyToID("_Aqua");

        MaterialPropertyBlock block;
        Quaternion[] headRest, handRest;
        Vector4 lastTiming = Vector4.one * -1;
        float nextSample, lastGraphicsTime, goalBlend;
        GamePreferences preferences;
        GoalPresentationPhase lastReplay = (GoalPresentationPhase)(-1);
        int lastEnds = -1;
        public int DisplayedPossession => (int)lastTiming.x;
        public int DisplayedPeriod => (int)lastTiming.y;

        void OnEnable()
        {
            block ??= new MaterialPropertyBlock();
            lastTiming = Vector4.one * -1;
            lastEnds = -1;
            nextSample = goalBlend = 0;
            lastGraphicsTime = match != null ? match.PresentationTime : 0;
            preferences = FindAnyObjectByType<GamePreferences>();
            headRest = new Quaternion[stations.Length];
            handRest = new Quaternion[stations.Length];
            for (int i = 0; i < stations.Length; i++)
            {
                headRest[i] = stations[i].head != null ? stations[i].head.localRotation : Quaternion.identity;
                handRest[i] = stations[i].hand != null ? stations[i].hand.localRotation : Quaternion.identity;
            }
        }

        void OnDisable()
        {
            Shader.SetGlobalFloat(PatternTime, 0);
            Shader.SetGlobalFloat(ReducedMotion, 0);
            Shader.SetGlobalFloat(GoalGraphic, 0);
        }

        void LateUpdate()
        {
            if (match == null || ball == null) return;
            var replay = match.GoalPresentation;
            var stage = replay != null ? replay.Phase : GoalPresentationPhase.None;
            bool clip = stage == GoalPresentationPhase.Broadcast || stage == GoalPresentationPhase.BehindGoal;
            var timing = new Vector4(Mathf.CeilToInt(match.ShotClock.Remaining),
                Mathf.CeilToInt(match.Clock.DisplayRemaining), match.IsPlaying ? 1 : 0, clip ? 1 : 0);
            if (timing != lastTiming)
            {
                lastTiming = timing;
                block.Clear();
                block.SetVector(ClockData, timing);
                foreach (var face in clockFaces) if (face != null) face.SetPropertyBlock(block);
            }

            if (match.EndSwitchCount != lastEnds)
            {
                lastEnds = match.EndSwitchCount;
                for (int i = 0; i < Mathf.Min(benches.Length, benchPanels.Length); i++)
                {
                    var bench = benches[i];
                    if (bench == null || benchPanels[i] == null) continue;
                    bool blue = bench.blue.DefendedGoal.transform.position.z * bench.defendedEnd > 0;
                    block.Clear();
                    block.SetColor(BaseColor, blue ? new Color(.038f,.14f,.36f) : new Color(.045f,.10f,.22f));
                    block.SetColor(Royal, blue ? new Color(.06f,.31f,.60f) : new Color(.32f,.51f,.73f));
                    block.SetColor(Aqua, blue ? new Color(.11f,.57f,.71f) : new Color(.60f,.79f,.91f));
                    benchPanels[i].SetPropertyBlock(block);
                }
            }

            if (stage != lastReplay)
            {
                lastReplay = stage;
                if (replayStatus != null)
                    replayStatus.text = clip ? (stage == GoalPresentationPhase.Broadcast ? "REPLAY / 01" : "REPLAY / 02") :
                        stage == GoalPresentationPhase.Celebration ? "GOAL MARKED" : "LIVE TRACK";
            }

            float now = match.PresentationTime;
            Shader.SetGlobalFloat(PatternTime, now);
            float elapsed = Mathf.Max(0, now - lastGraphicsTime);
            lastGraphicsTime = now;
            goalBlend = Mathf.MoveTowards(goalBlend, stage == GoalPresentationPhase.Celebration ? 1 : 0, elapsed * 2.7f);
            Shader.SetGlobalFloat(GoalGraphic, Mathf.SmoothStep(0, 1, goalBlend));
            Shader.SetGlobalFloat(ReducedMotion, preferences != null && preferences.Graphics == MatchGraphicsQuality.Low ? 1 : 0);
            if (now < nextSample || match.IsPaused) return;
            float delta = nextSample <= 0 ? .1f : Mathf.Clamp(now - nextSample + .083f, .05f, .18f);
            nextSample = now + .083f;
            Vector3 point = clip ? replay.PlaybackBall : ball.PlayPosition;
            if (replayMarker != null)
                replayMarker.localPosition = new Vector3(Mathf.Clamp(point.z / 25f, -.5f, .5f) * .37f,
                    Mathf.Clamp(point.x / 20f, -.5f, .5f) * .16f + .015f, .010f);

            for (int i = 0; i < stations.Length; i++)
            {
                var station = stations[i];
                float glance = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .95f,
                    Mathf.Sin(now * (.65f + .10f * i) + i * 1.79f)));
                Vector3 target = station.seated ? Vector3.Lerp(point, station.monitor, station.replay && clip ? .97f : glance) : point;
                if (station.head != null)
                {
                    Vector3 toward = station.actor.InverseTransformDirection(target - station.head.position);
                    float yaw = Mathf.Clamp(Mathf.Atan2(toward.x, Mathf.Max(.35f, toward.z))*Mathf.Rad2Deg,-26,26);
                    float pitch = Mathf.Clamp(Mathf.Atan2(-toward.y, Mathf.Max(.35f, toward.z))*Mathf.Rad2Deg,-7,17);
                    station.head.localRotation = Quaternion.Slerp(station.head.localRotation,
                        headRest[i] * Quaternion.Euler(pitch,yaw,0), 1-Mathf.Exp(-5*delta));
                }
                if (station.hand != null)
                    station.hand.localRotation = handRest[i] * Quaternion.Euler(station.seated ? 6 * glance * Mathf.Sin(now * 9 + i) : 1.5f * Mathf.Sin(now * 2 + i),0,0);
                if (station.tilt != null)
                {
                    Vector3 aim = target - station.tilt.position;
                    var mount = station.tilt.parent;
                    Vector3 local = mount.InverseTransformDirection(aim);
                    float yaw = Mathf.Clamp(Mathf.Atan2(local.x, Mathf.Max(.1f, local.z))*Mathf.Rad2Deg,-29,29);
                    float pitch = Mathf.Clamp(Mathf.Atan2(-local.y, Mathf.Max(.1f, local.z))*Mathf.Rad2Deg,3,18);
                    station.tilt.localRotation = Quaternion.RotateTowards(station.tilt.localRotation,
                        Quaternion.Euler(pitch,yaw,0), 24*delta);
                }
            }
        }
    }
}

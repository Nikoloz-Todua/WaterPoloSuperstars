using System;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    public enum PrematchSubject { Venue, HumanTunnel, HumanEntrance, OpponentEntrance, HumanCaptain, HumanCoach, Lineup }

    [Serializable]
    public sealed class PrematchShot
    {
        public string name;
        public PreMatchStage stage;
        [Range(0f, 1f)] public float start;
        public PrematchSubject subject;
        public Vector3 eye, eyeEnd, target, targetEnd;
        [Range(24f, 75f)] public float fieldOfView;
        [Range(0f, 1f)] public float dissolveSeconds;
        public bool matchup;

        public PrematchShot(string name, PreMatchStage stage, float start, PrematchSubject subject,
            Vector3 eye, Vector3 eyeEnd, Vector3 target, Vector3 targetEnd, float fov, bool matchup = false, float blend = 0f)
        {
            this.name = name;
            this.stage = stage;
            this.start = start;
            this.subject = subject;
            this.eye = eye;
            this.eyeEnd = eyeEnd;
            this.target = target;
            this.targetEnd = targetEnd;
            fieldOfView = fov;
            this.matchup = matchup;
            dissolveSeconds = blend;
        }
    }

    [CreateAssetMenu(menuName = "Water Polo/Pre-Match Shot List")]
    public sealed class PrematchShotList : ScriptableObject
    {
        public PrematchShot[] shots = Array.Empty<PrematchShot>();

        public PrematchShot Select(PreMatchStage stage, float progress, out float localProgress)
        {
            PrematchShot selected = null;
            float next = 1f;
            foreach (var shot in shots)
            {
                if (shot == null || shot.stage != stage) continue;
                if (shot.start <= progress && (selected == null || shot.start > selected.start)) selected = shot;
                if (shot.start > progress && shot.start < next) next = shot.start;
            }
            localProgress = selected == null ? 0f : Mathf.InverseLerp(selected.start, next, progress);
            return selected;
        }

        public static PrematchShot[] ChampionshipSequence() => new[]
        {
            new PrematchShot("Championship bowl", PreMatchStage.ArenaIntro, 0f, PrematchSubject.Venue,
                new Vector3(28,20,37), new Vector3(24,18,35), new Vector3(0,1,-2), new Vector3(0,1,-4), 57),
            new PrematchShot("Across the competition pool", PreMatchStage.ArenaIntro, .36f, PrematchSubject.Venue,
                new Vector3(-9.1f,1.72f,-17.5f), new Vector3(-5.6f,1.32f,-17), new Vector3(1.1f,.92f,4), new Vector3(1.2f,1.25f,7), 52, true),
            new PrematchShot("Tunnel threshold", PreMatchStage.ArenaIntro, .72f, PrematchSubject.HumanTunnel,
                new Vector3(1.75f,1.78f,7.00f), new Vector3(1.30f,1.69f,5.95f), new Vector3(-.45f,1.94f,-1.15f), new Vector3(-.38f,1.86f,-1.35f), 52, true),
            new PrematchShot("Human team arrival", PreMatchStage.TeamWalkout, 0f, PrematchSubject.HumanEntrance,
                new Vector3(1.04f,1.36f,3.35f), new Vector3(.71f,1.30f,2.95f), new Vector3(.30f,1.25f,-.23f), new Vector3(.29f,1.25f,-.24f), 43, true),
            new PrematchShot("From the side of the lane", PreMatchStage.TeamWalkout, .34f, PrematchSubject.HumanEntrance,
                new Vector3(2.5f,1.34f,2.7f), new Vector3(2.85f,1.42f,2.6f), new Vector3(0,1.15f,-.2f), new Vector3(.03f,1.17f,-.2f), 41),
            new PrematchShot("Opposing arrival", PreMatchStage.TeamWalkout, .62f, PrematchSubject.OpponentEntrance,
                new Vector3(2.3f,1.52f,2.95f), new Vector3(2.15f,1.43f,2.65f), new Vector3(0,1.14f,-.25f), new Vector3(0,1.23f,-.20f), 44),
            new PrematchShot("Captains and officials at the mark", PreMatchStage.TeamWalkout, .84f, PrematchSubject.Lineup,
                new Vector3(.55f,1.80f,5.85f), new Vector3(.16f,1.73f,6.0f), new Vector3(0,1.16f,-.85f), new Vector3(0,1.17f,-.60f), 54),
            new PrematchShot("The captain and starting seven", PreMatchStage.FormalLineup, 0f, PrematchSubject.HumanCaptain,
                new Vector3(.25f,1.54f,3.05f), new Vector3(-1.1f,1.51f,3.65f), new Vector3(-.48f,1.27f,0), new Vector3(-1.04f,1.27f,0), 41),
            new PrematchShot("The teams at the pool", PreMatchStage.FormalLineup, .63f, PrematchSubject.Lineup,
                new Vector3(2.1f,1.83f,8.55f), new Vector3(1.3f,1.8f,9.15f), new Vector3(0,1.13f,0), new Vector3(0,1.13f,0), 53),
            new PrematchShot("Coach instructions", PreMatchStage.PresentationHold, 0f, PrematchSubject.HumanCoach,
                new Vector3(-1.4f,1.48f,2.48f), new Vector3(-.94f,1.46f,2.38f), new Vector3(.16f,1.32f,0), new Vector3(.18f,1.34f,0), 36),
        };
    }
}

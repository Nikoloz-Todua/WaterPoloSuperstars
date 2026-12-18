using System;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    public enum PrematchSubject { Venue, HumanTunnel, HumanEntrance, OpponentEntrance, HumanCaptain, HumanCoach, Lineup,
        BothEntrances, CaptainPair, PoolEntryAthlete, OpponentCaptain, RearEntrance, MovingLine, Official, HumanKeeper }

    [Serializable]
    public sealed class PrematchShot
    {
        public string name;
        public string id;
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
        [SerializeField] private string sequenceId;
        public string SequenceId => sequenceId;
        internal bool Compact => !string.IsNullOrEmpty(sequenceId);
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

        public static PrematchShot[] CeremonialInteractions() => new[]
        {
            new PrematchShot("Both teams emerge",PreMatchStage.TeamWalkout,0f,PrematchSubject.BothEntrances,
                new Vector3(-1.08f,1.58f,7.65f),new Vector3(-.68f,1.49f,7.30f),new Vector3(0f,1.15f,-.42f),new Vector3(0f,1.15f,-.4f),48f,true),
            new PrematchShot("Human lane and opposing team",PreMatchStage.TeamWalkout,.23f,PrematchSubject.BothEntrances,
                new Vector3(-2.48f,1.45f,6.25f),new Vector3(-2.21f,1.41f,6.22f),new Vector3(-.89f,1.22f,-.37f),new Vector3(-.66f,1.23f,-.38f),54f,true),
            new PrematchShot("Opposing arrival",PreMatchStage.TeamWalkout,.60f,PrematchSubject.OpponentEntrance,
                new Vector3(2.26f,1.52f,2.98f),new Vector3(1.96f,1.43f,2.67f),new Vector3(0,1.14f,-.25f),new Vector3(0,1.23f,-.20f),44f),
            new PrematchShot("Captains and officials at the mark",PreMatchStage.TeamWalkout,.81f,PrematchSubject.Lineup,
                new Vector3(.55f,1.85f,7.25f),new Vector3(.16f,1.79f,7.37f),new Vector3(0,1.16f,-.62f),new Vector3(0,1.17f,-.54f),56f),
            new PrematchShot("Captains approach",PreMatchStage.CaptainExchange,0f,PrematchSubject.CaptainPair,
                new Vector3(-.5f,1.33f,3.98f),new Vector3(-.27f,1.33f,3.64f),new Vector3(0,1.08f,0),new Vector3(0,1.13f,0),41f),
            new PrematchShot("Pennants at the grip",PreMatchStage.CaptainExchange,.277f,PrematchSubject.CaptainPair,
                new Vector3(.11f,1.42f,2.35f),new Vector3(-.14f,1.46f,2.20f),new Vector3(0,1.25f,0),new Vector3(0,1.21f,0),40f),
            new PrematchShot("Captains greet",PreMatchStage.CaptainExchange,.65f,PrematchSubject.CaptainPair,
                new Vector3(-.46f,1.43f,2.62f),new Vector3(-.55f,1.49f,2.62f),new Vector3(0,1.26f,0),new Vector3(0,1.29f,0),43f),
            new PrematchShot("Captains cross",PreMatchStage.CaptainGreetings,0f,PrematchSubject.CaptainPair,
                new Vector3(.12f,1.88f,5.08f),new Vector3(.4f,1.93f,4.84f),new Vector3(0,1.09f,-.22f),new Vector3(0,1.12f,-.22f),50f),
            new PrematchShot("Visiting captain",PreMatchStage.CaptainGreetings,.17f,PrematchSubject.HumanCaptain,
                new Vector3(2.52f,1.53f,1.01f),new Vector3(2.33f,1.49f,.88f),new Vector3(.05f,1.25f,-.40f),new Vector3(.05f,1.28f,-.41f),46f),
            new PrematchShot("Reciprocal greetings",PreMatchStage.CaptainGreetings,.41f,PrematchSubject.OpponentCaptain,
                new Vector3(2.52f,1.57f,1.03f),new Vector3(2.32f,1.49f,.88f),new Vector3(.05f,1.25f,-.40f),new Vector3(.05f,1.28f,-.41f),46f),
            new PrematchShot("Teams reform",PreMatchStage.CaptainGreetings,.65f,PrematchSubject.Lineup,
                new Vector3(2.0f,2.15f,8.65f),new Vector3(.7f,1.95f,8.30f),new Vector3(0,1.11f,.19f),new Vector3(0,1.11f,.13f),56f),
        };

        public static PrematchShot[] AquaticTransitions() => new[]
        {
            new PrematchShot("The teams approach the coping",PreMatchStage.PoolEntry,0f,PrematchSubject.Lineup,
                new Vector3(-1.64f,3.25f,11.95f),new Vector3(-2.01f,3.13f,11.0f),new Vector3(0,.86f,1.11f),new Vector3(0,.93f,2.38f),54f),
            new PrematchShot("Prepare and leave the deck",PreMatchStage.PoolEntry,.256f,PrematchSubject.PoolEntryAthlete,
                new Vector3(3.34f,1.78f,1.95f),new Vector3(3.39f,1.62f,1.75f),new Vector3(.12f,1.69f,.28f),new Vector3(.19f,1.05f,.15f),47f),
            new PrematchShot("Moving below the surface",PreMatchStage.PoolEntry,.493f,PrematchSubject.PoolEntryAthlete,
                new Vector3(2.10f,.73f,.93f),new Vector3(1.95f,.54f,1.08f),new Vector3(.06f,-.30f,.43f),new Vector3(.04f,-.29f,.40f),44f),
            new PrematchShot("Head-up freestyle",PreMatchStage.PoolEntry,.639f,PrematchSubject.PoolEntryAthlete,
                new Vector3(2.0f,.63f,2.26f),new Vector3(2.35f,.68f,2.57f),new Vector3(.10f,.12f,.48f),new Vector3(.10f,.12f,.48f),46f),
            new PrematchShot("Both teams in the basin",PreMatchStage.PoolEntry,.81f,PrematchSubject.Lineup,
                new Vector3(-9.4f,4.75f,11.83f),new Vector3(-8.9f,4.51f,12.55f),new Vector3(0,.06f,8.04f),new Vector3(0,.06f,9.22f),54f),
            new PrematchShot("Neutral aquatic thrust",PreMatchStage.VerticalThrust,0f,PrematchSubject.PoolEntryAthlete,
                new Vector3(1.83f,.70f,2.14f),new Vector3(1.79f,.66f,2.12f),new Vector3(.02f,.13f,0),new Vector3(.02f,.15f,0),43f),
        };
    }
}

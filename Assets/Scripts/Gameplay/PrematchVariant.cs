using System;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    /// <summary>Stable identifiers for the four prematch cinematic directions.</summary>
    public enum PrematchVariantId { GrandOpening = 0, CompetitiveFocus = 1, AthleticPreparation = 2, ChampionshipAtmosphere = 3 }

    [Flags]
    internal enum WarmupFocus
    {
        None = 0, Passing = 1, Receiving = 2, Shooting = 4, Keeper = 8,
        Swimming = 16, Faking = 32, Opposition = 64
    }

    /// <summary>
    /// One authored cinematic direction. All variants share the saved arena, roster,
    /// cast, choreography and gameplay handoff; only direction and emphasis differ.
    /// </summary>
    public sealed class PrematchVariant
    {
        public readonly PrematchVariantId id;
        public readonly string key, displayName, direction;
        public readonly PrematchShot[] shots;
        public readonly float arenaSeconds, warmupSeconds;
        public bool HasWarmup => warmupSeconds > 0f;
        public bool OfficialLeads => id == PrematchVariantId.ChampionshipAtmosphere;
        public float FormationSeconds => id == PrematchVariantId.CompetitiveFocus ? 5.2f : 5.8f;
        public float LineupSeconds => id == PrematchVariantId.CompetitiveFocus ? 3.2f : 3.85f;
        public readonly int behaviorBias;
        public readonly bool opponentEmphasis;
        internal readonly WarmupFocus warmupFocus;
        internal readonly float fakeSeconds, passCadence, warmupEstablishSeconds;
        internal readonly bool comboPasses, swimSprint;
        internal readonly float crossoverSide, crossoverHeight, crossoverBack, crossoverFov;
        internal readonly float entryHeightOffset, entryWideHeight;

        internal PrematchVariant(PrematchVariantId id, string key, string displayName, string direction,
            PrematchShot[] shots, float arenaSeconds, float warmupSeconds, int behaviorBias, bool opponentEmphasis,
            WarmupFocus warmupFocus, float fakeSeconds, float passCadence, bool comboPasses, bool swimSprint,
            float warmupEstablishSeconds, Vector4 crossover, Vector2 entry)
        {
            this.id = id;
            this.key = key;
            this.displayName = displayName;
            this.direction = direction;
            this.shots = shots;
            this.arenaSeconds = arenaSeconds;
            this.warmupSeconds = warmupSeconds;
            this.behaviorBias = behaviorBias;
            this.opponentEmphasis = opponentEmphasis;
            this.warmupFocus = warmupFocus;
            this.fakeSeconds = fakeSeconds;
            this.passCadence = passCadence;
            this.comboPasses = comboPasses;
            this.swimSprint = swimSprint;
            this.warmupEstablishSeconds = warmupEstablishSeconds;
            crossoverSide = crossover.x; crossoverHeight = crossover.y; crossoverBack = crossover.z; crossoverFov = crossover.w;
            entryHeightOffset = entry.x; entryWideHeight = entry.y;
        }

        internal float FirstShotAt => (warmupFocus & WarmupFocus.Shooting)!=0 ? 3.8f : 4.35f;
        internal bool HasFaking => (warmupFocus & WarmupFocus.Faking) != 0;
        internal bool HasSwimming => (warmupFocus & WarmupFocus.Swimming) != 0;
        internal bool HasOpposition => (warmupFocus & WarmupFocus.Opposition) != 0;

        /// <summary>The authored shot covering this stage progress, or null for shared coverage.</summary>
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

        public PrematchShot[] ShotsFor(PreMatchStage stage) =>
            Array.FindAll(shots, shot => shot != null && shot.stage == stage);
    }

    /// <summary>
    /// Four complete professional introductions. Establishing and presentation camera work
    /// changes per direction; ceremonies, formation cards and the pool entry stay shared.
    /// </summary>
    public static class PrematchVariantCatalog
    {
        public const int Count = 4;
        static readonly PrematchVariant[] all =
        {
            GrandOpening(), CompetitiveFocus(), AthleticPreparation(), ChampionshipAtmosphere()
        };

        public static PrematchVariant[] All => all;
        public static bool Contains(int id) => id >= 0 && id < all.Length;
        public static PrematchVariant Get(PrematchVariantId id) => all[Mathf.Clamp((int)id, 0, all.Length - 1)];
        public static PrematchVariant Get(int id) => Get((PrematchVariantId)Mathf.Clamp(id, 0, all.Length - 1));

        public static bool TryParse(string key, out PrematchVariantId id)
        {
            foreach (var variant in all)
                if (string.Equals(variant.key, key, StringComparison.OrdinalIgnoreCase))
                {
                    id = variant.id;
                    return true;
                }
            id = PrematchVariantId.GrandOpening;
            return false;
        }

        static PrematchVariant GrandOpening() => new(PrematchVariantId.GrandOpening, "grand-opening", "Grand Opening",
            "Prestige, scale and a clean passing showcase.",
            new[]
            {
                Shot("v1.arena.bowl", "Championship bowl", PreMatchStage.ArenaIntro, 0f, PrematchSubject.Venue,
                    new Vector3(28f,20f,37f), new Vector3(24f,18f,35f), new Vector3(0f,1f,-2f), new Vector3(0f,1f,-4f), 57f),
                Shot("v1.arena.poolside", "Across the competition pool", PreMatchStage.ArenaIntro, .50f, PrematchSubject.Venue,
                    new Vector3(-9.1f,1.72f,-17.5f), new Vector3(-5.6f,1.32f,-17f), new Vector3(1.1f,.92f,4f), new Vector3(1.2f,1.25f,7f), 52f, matchup:true),
                Shot("v1.walkout.rear", "Behind the starters", PreMatchStage.TeamWalkout, 0f, PrematchSubject.RearEntrance,
                    new Vector3(.86f,2.19f,-4.55f), new Vector3(.81f,2.13f,-4.35f), new Vector3(-.15f,1.05f,1.15f), new Vector3(-.08f,1.14f,1.97f), 62f),
                Shot("v1.walkout.diagonal", "Walkout toward the pool", PreMatchStage.TeamWalkout, .27f, PrematchSubject.HumanEntrance,
                    new Vector3(1.4f,1.53f,3.7f), new Vector3(2.4f,1.65f,4.45f), new Vector3(0f,.94f,-.48f), new Vector3(0f,1.05f,-.8f), 52f),
                Shot("v1.walkout.opposition", "Opposing arrival", PreMatchStage.TeamWalkout, .67f, PrematchSubject.OpponentEntrance,
                    new Vector3(2.26f,1.52f,2.98f), new Vector3(1.96f,1.43f,2.67f), new Vector3(0f,1.14f,-.25f), new Vector3(0f,1.23f,-.2f), 44f),
                Shot("v1.lineup.tracking", "Starting seven", PreMatchStage.FormalLineup, 0f, PrematchSubject.MovingLine,
                    new Vector3(-4.25f,1.72f,5.2f), new Vector3(-.8f,1.65f,4.35f), new Vector3(-2.6f,1.02f,0f), new Vector3(-.35f,1.13f,0f), 48f),
                Shot("v1.lineup.coach", "Coach acknowledgment", PreMatchStage.FormalLineup, .62f, PrematchSubject.HumanCoach,
                    new Vector3(-1.1f,1.55f,2.3f), new Vector3(-.8f,1.5f,2.1f), new Vector3(.1f,1.3f,0f), new Vector3(.1f,1.32f,0f), 34f),
                Shot("v1.exchange.approach", "Captains approach", PreMatchStage.CaptainExchange, 0f, PrematchSubject.CaptainPair,
                    new Vector3(-.5f,1.33f,3.98f), new Vector3(-.27f,1.33f,3.64f), new Vector3(0f,1.08f,0f), new Vector3(0f,1.13f,0f), 41f),
                Shot("v1.exchange.grip", "Pennants at the grip", PreMatchStage.CaptainExchange, .277f, PrematchSubject.CaptainPair,
                    new Vector3(.11f,1.42f,2.35f), new Vector3(-.14f,1.46f,2.2f), new Vector3(0f,1.25f,0f), new Vector3(0f,1.21f,0f), 40f),
                Shot("v1.applause.line", "Team applause", PreMatchStage.TeamApplause, 0f, PrematchSubject.Lineup,
                    new Vector3(-1.65f,2.06f,8.7f), new Vector3(1.25f,1.87f,8.25f), new Vector3(-.45f,1.02f,0f), new Vector3(.55f,1.08f,0f), 50f)
            }, 3.9f, 7.15f, 0, false, WarmupFocus.Passing | WarmupFocus.Receiving | WarmupFocus.Shooting | WarmupFocus.Keeper,
            .70f, 1.55f, false, false, 1.0f, new Vector4(1f,0f,0f,0f), Vector2.zero);

        static PrematchVariant CompetitiveFocus() => new(PrematchVariantId.CompetitiveFocus, "competitive-focus", "Competitive Focus",
            "Rival captains and a direct cut from entry to the starting sevens.",
            new[]
            {
                Shot("v2.arena.opposite", "Opposite bowl", PreMatchStage.ArenaIntro, 0f, PrematchSubject.Venue,
                    new Vector3(-28f,20f,37f), new Vector3(-24f,18.5f,35f), new Vector3(0f,1f,-2f), new Vector3(0f,1f,-3.5f), 58f),
                Shot("v2.arena.low", "Low along the water", PreMatchStage.ArenaIntro, .46f, PrematchSubject.Venue,
                    new Vector3(10.4f,1.58f,17.6f), new Vector3(8.2f,1.42f,19.4f), new Vector3(-1f,.95f,-4.2f), new Vector3(-.7f,1.12f,-6.8f), 49f, matchup:true),
                Shot("v2.walkout.lateral", "Lateral front walkout", PreMatchStage.TeamWalkout, 0f, PrematchSubject.HumanEntrance,
                    new Vector3(1.45f,1.42f,3.5f), new Vector3(3.3f,1.55f,3.85f), new Vector3(-.05f,1f,-.25f), new Vector3(-.1f,1.1f,-.5f), 47f),
                Shot("v2.walkout.opposition", "Focused opposition", PreMatchStage.TeamWalkout, .5f, PrematchSubject.OpponentEntrance,
                    new Vector3(2.6f,1.62f,3.15f), new Vector3(2.25f,1.5f,2.8f), new Vector3(0f,1.12f,-.3f), new Vector3(0f,1.2f,-.25f), 46f),
                Shot("v2.lineup.captain", "Human captain", PreMatchStage.FormalLineup, 0f, PrematchSubject.HumanCaptain,
                    new Vector3(.9f,1.7f,3.4f), new Vector3(.4f,1.62f,3.1f), new Vector3(0f,1.1f,0f), new Vector3(-.2f,1.14f,0f), 42f),
                Shot("v2.lineup.rival", "Opposing captain", PreMatchStage.FormalLineup, .34f, PrematchSubject.OpponentCaptain,
                    new Vector3(.35f,1.6f,2.9f), new Vector3(-.05f,1.55f,2.7f), new Vector3(-.1f,1.1f,0f), new Vector3(-.12f,1.14f,0f), 40f),
                Shot("v2.lineup.pair", "Both captains", PreMatchStage.FormalLineup, .72f, PrematchSubject.CaptainPair,
                    new Vector3(1.9f,1.9f,5.6f), new Vector3(1.3f,1.82f,5.1f), new Vector3(0f,1.1f,0f), new Vector3(0f,1.14f,0f), 52f),
                Shot("v2.exchange.offset", "Captains and their teams", PreMatchStage.CaptainExchange, 0f, PrematchSubject.CaptainPair,
                    new Vector3(-1.55f,1.55f,4.6f), new Vector3(-1.2f,1.52f,4.1f), new Vector3(0f,1.15f,0f), new Vector3(0f,1.15f,0f), 48f),
                Shot("v2.exchange.grip", "Pennant grip from the side", PreMatchStage.CaptainExchange, .30f, PrematchSubject.CaptainPair,
                    new Vector3(-.95f,1.62f,2.9f), new Vector3(-.8f,1.6f,2.7f), new Vector3(0f,1.2f,0f), new Vector3(0f,1.22f,0f), 46f),
                Shot("v2.applause.diagonal", "Applause across the mark", PreMatchStage.TeamApplause, 0f, PrematchSubject.Lineup,
                    new Vector3(2.4f,2.25f,8.3f), new Vector3(.6f,2.05f,7.9f), new Vector3(-.2f,1.02f,.2f), new Vector3(-.6f,1.08f,.3f), 54f)
            }, 3.45f, 0f, 3, true, WarmupFocus.Passing | WarmupFocus.Receiving | WarmupFocus.Opposition | WarmupFocus.Shooting,
            .80f, 1.45f, true, false, 1.0f, new Vector4(1.25f,.2f,1.2f,4f), new Vector2(.12f,.6f));

        static PrematchVariant AthleticPreparation() => new(PrematchVariantId.AthleticPreparation, "athletic-preparation", "Athletic Preparation",
            "Technique, water work, eggbeater and progressive faking.",
            new[]
            {
                Shot("v3.arena.water", "Racing surface", PreMatchStage.ArenaIntro, 0, PrematchSubject.Venue,
                    new Vector3(6f,.85f,10f), new Vector3(4f,1.4f,9f), new Vector3(0f,.25f,-2f), new Vector3(-.2f,.4f,-5f), 49f),
                Shot("v3.arena.end", "End line", PreMatchStage.ArenaIntro, .42f, PrematchSubject.Venue,
                    new Vector3(12,9,-19), new Vector3(9,7,-18), new Vector3(0,.8f,1), new Vector3(0,1,3), 54f,true),
                Shot("v3.walkout.rear", "Rear tunnel, lower frame", PreMatchStage.TeamWalkout, 0f, PrematchSubject.RearEntrance,
                    new Vector3(.72f,2.05f,-4.25f), new Vector3(.68f,1.99f,-4.05f), new Vector3(-.1f,1.02f,1.2f), new Vector3(-.05f,1.1f,1.95f), 65f),
                Shot("v3.walkout.low", "Low front walkout", PreMatchStage.TeamWalkout, .29f, PrematchSubject.HumanEntrance,
                    new Vector3(1.05f,1.32f,3.45f), new Vector3(1.65f,1.42f,3.95f), new Vector3(0f,.98f,-.55f), new Vector3(0f,1.06f,-.85f), 50f),
                Shot("v3.walkout.opposition", "Opposing preparation", PreMatchStage.TeamWalkout, .67f, PrematchSubject.OpponentEntrance,
                    new Vector3(2.15f,1.48f,2.9f), new Vector3(1.9f,1.4f,2.62f), new Vector3(0f,1.15f,-.25f), new Vector3(0f,1.22f,-.2f), 45f),
                Shot("v3.lineup.tracking", "Technique along the line", PreMatchStage.FormalLineup, 0f, PrematchSubject.MovingLine,
                    new Vector3(-3.2f,1.55f,4.3f), new Vector3(-1.2f,1.5f,3.8f), new Vector3(-1.8f,1.04f,0f), new Vector3(-.4f,1.12f,0f), 40f),
                Shot("v3.lineup.captain", "Captain preparation", PreMatchStage.FormalLineup, .70f, PrematchSubject.HumanCaptain,
                    new Vector3(.1f,1.42f,2.5f), new Vector3(-.2f,1.4f,2.35f), new Vector3(-.1f,1.16f,0f), new Vector3(-.12f,1.18f,0f), 36f),
                Shot("v3.exchange.tight", "Captains in profile", PreMatchStage.CaptainExchange, 0f, PrematchSubject.CaptainPair,
                    new Vector3(-.2f,1.45f,3.2f), new Vector3(.1f,1.47f,3f), new Vector3(0f,1.15f,0f), new Vector3(0f,1.17f,0f), 36f),
                Shot("v3.exchange.grip", "Pennants close", PreMatchStage.CaptainExchange, .30f, PrematchSubject.CaptainPair,
                    new Vector3(.35f,1.55f,1.95f), new Vector3(.1f,1.5f,1.85f), new Vector3(0f,1.28f,0f), new Vector3(0f,1.26f,0f), 38f),
                Shot("v3.applause.low", "Applause from deck height", PreMatchStage.TeamApplause, 0f, PrematchSubject.Lineup,
                    new Vector3(-2.1f,1.75f,6.4f), new Vector3(-1.4f,1.7f,6f), new Vector3(-.3f,1.05f,0f), new Vector3(.1f,1.08f,0f), 44f)
            }, 3.7f, 9.45f, 5, false, WarmupFocus.Swimming | WarmupFocus.Faking | WarmupFocus.Passing | WarmupFocus.Keeper,
            1.25f, 1.8f, false, true, 1.2f, new Vector4(.75f,-.1f,-.4f,-6f), new Vector2(-.08f,.9f));

        static PrematchVariant ChampionshipAtmosphere() => new(PrematchVariantId.ChampionshipAtmosphere, "championship-atmosphere", "Championship Atmosphere",
            "Officials collect the match ball before a goalkeeper spotlight.",
            new[]
            {
                Shot("v4.arena.crowd", "Championship arena", PreMatchStage.ArenaIntro, 0f, PrematchSubject.Venue,
                    new Vector3(-26f,22f,-30f), new Vector3(-23f,20f,-27f), new Vector3(0f,.9f,1f), new Vector3(0f,1f,2.5f), 56f),
                Shot("v4.arena.stands", "Stands over the pool", PreMatchStage.ArenaIntro, .24f, PrematchSubject.Venue,
                    new Vector3(11.8f,2.35f,15.6f), new Vector3(9.4f,2.1f,17.2f), new Vector3(-3f,3.4f,-3f), new Vector3(-4.2f,3.9f,-5.5f), 51f, matchup:true),
                Shot("v4.official", "Match ball collection", PreMatchStage.ArenaIntro, .50f, PrematchSubject.Official,
                    new Vector3(1.22f,1.32f,2.18f), new Vector3(.83f,1.34f,1.84f), new Vector3(.20f,1.14f,0), new Vector3(.12f,1.23f,0), 43f),
                Shot("v4.walkout.rear", "Rear tunnel with crowd light", PreMatchStage.TeamWalkout, 0f, PrematchSubject.RearEntrance,
                    new Vector3(.95f,2.3f,-4.85f), new Vector3(.9f,2.22f,-4.6f), new Vector3(-.18f,1.06f,1.2f), new Vector3(-.1f,1.16f,2f), 60f),
                Shot("v4.walkout.wide", "Walkout into the bowl", PreMatchStage.TeamWalkout, .28f, PrematchSubject.HumanEntrance,
                    new Vector3(2.35f,1.75f,4.5f), new Vector3(2.75f,1.82f,5f), new Vector3(0f,1.05f,-.6f), new Vector3(0f,1.15f,-.9f), 58f),
                Shot("v4.walkout.opposition", "Opposition arrival", PreMatchStage.TeamWalkout, .68f, PrematchSubject.OpponentEntrance,
                    new Vector3(2.5f,1.55f,3.05f), new Vector3(2.2f,1.46f,2.74f), new Vector3(0f,1.13f,-.25f), new Vector3(0f,1.2f,-.2f), 44f),
                Shot("v4.lineup.wide", "Starting seven and the bowl", PreMatchStage.FormalLineup, 0f, PrematchSubject.Lineup,
                    new Vector3(-2.6f,2.6f,10.5f), new Vector3(-.9f,2.25f,9.4f), new Vector3(0f,1.05f,.4f), new Vector3(0f,1.1f,.6f), 58f),
                Shot("v4.lineup.keeper", "Starting goalkeeper", PreMatchStage.FormalLineup, .48f, PrematchSubject.HumanKeeper,
                    new Vector3(.75f,1.68f,2.15f), new Vector3(.3f,1.6f,2.05f), new Vector3(-.1f,1.39f,0f), new Vector3(-.12f,1.42f,0f), 36f),
                Shot("v4.lineup.coach", "Coach acknowledgment", PreMatchStage.FormalLineup, .82f, PrematchSubject.HumanCoach,
                    new Vector3(-1.1f,1.55f,2.3f), new Vector3(-.8f,1.5f,2.1f), new Vector3(.1f,1.3f,0f), new Vector3(.1f,1.32f,0f), 34f),
                Shot("v4.exchange.wide", "Ceremony wide", PreMatchStage.CaptainExchange, 0f, PrematchSubject.CaptainPair,
                    new Vector3(1.85f,1.9f,6.2f), new Vector3(1.3f,1.82f,5.6f), new Vector3(0f,1.1f,0f), new Vector3(0f,1.14f,0f), 56f),
                Shot("v4.exchange.grip", "Pennant exchange", PreMatchStage.CaptainExchange, .31f, PrematchSubject.CaptainPair,
                    new Vector3(.9f,1.75f,3.3f), new Vector3(.6f,1.7f,3.05f), new Vector3(0f,1.2f,0f), new Vector3(0f,1.22f,0f), 48f),
                Shot("v4.applause.wide", "Applause under the bowl", PreMatchStage.TeamApplause, 0f, PrematchSubject.Lineup,
                    new Vector3(-3.4f,3.3f,10.2f), new Vector3(-1.6f,2.9f,9.2f), new Vector3(0f,1f,.6f), new Vector3(0f,1.06f,.6f), 58f)
            }, 7.6f, 6.95f, 6, false, WarmupFocus.Shooting | WarmupFocus.Keeper | WarmupFocus.Passing | WarmupFocus.Opposition,
            .90f, 1.6f, false, false, 1.0f, new Vector4(1.35f,1.2f,1.6f,6f), new Vector2(.18f,1.25f));

        static PrematchShot Shot(string id, string name, PreMatchStage stage, float start, PrematchSubject subject,
            Vector3 eye, Vector3 eyeEnd, Vector3 target, Vector3 targetEnd, float fov, bool matchup = false, float blend = 0f) =>
            new(name, stage, start, subject, eye, eyeEnd, target, targetEnd, fov, matchup, blend) { id = id };
    }
}

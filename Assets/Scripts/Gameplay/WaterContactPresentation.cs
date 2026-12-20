using Unity.Profiling;
using UnityEngine;
using ToduStudios.WaterPolo.WaterVisuals;

namespace ToduStudios.WaterPolo
{
    internal enum WaterContactKind { Entry, Exit, Pull, Kick, Wake, Tread, Bow, Impact, SkipImpact, Turn, Keeper, Gather, Release, Celebration, Float, CeremonyImpact, ShoulderWash, BodySurge }

    internal readonly struct WaterContactStamp
    {
        internal readonly float Time, Strength, Radius;
        internal readonly Vector3 Point, Velocity;
        internal readonly WaterContactKind Kind;

        internal WaterContactStamp(float time, WaterContactKind kind, Vector3 point, Vector3 velocity, float strength, float radius)
        {
            Time = time;
            Kind = kind;
            Point = point;
            Velocity = velocity;
            Strength = strength;
            Radius = radius;
        }
    }

    /// <summary>Samples final animated contacts and stores presentation-only events on the match clock.</summary>
    internal sealed class WaterContactPresentation
    {
        private const int HistoryCapacity = 1536;
        private const float RearmHeight = .047f;
        private static readonly ProfilerMarker SampleMarker = new("WPS.Water.SampleContacts");
        private static readonly ProfilerMarker RenderMarker = new("WPS.Water.BuildContactMesh");

        private struct Hand
        {
            public Vector3 Previous;
            public float PreviousHeight, WashUntil, NextWash;
            public float NextEntry, NextExit, NextPull, NextScull;
            public bool Armed, Wet;
        }

        private sealed class Athlete
        {
            public SwimmerIdentity Identity;
            public SwimmerStamina Stamina;
            public RiggedSwimmerVisual Visual;
            public Transform Left, Right, LeftFoot, RightFoot, Chest, LeftShoulder, RightShoulder, LeftElbow, RightElbow;
            public Hand LeftState, RightState;
            public Vector3 PreviousRoot, PreviousMotion;
            public float PreviousChest, NextWake, NextKick, NextKeeper, NextTurn, PreviousLeftFoot, PreviousRightFoot;
            public float Distance, NextBodyWash;
            public bool Rising;
            public bool Valid;
        }

        private readonly WaterContactStamp[] history = new WaterContactStamp[HistoryCapacity];
        private readonly int[] totals = new int[(int)WaterContactKind.BodySurge + 1];
        private readonly BallController ball;
        private readonly PrototypeMatch match;
        private readonly PoolBounds pool;
        private readonly PrototypeRoster roster;
        private readonly WaterContactMesh mesh;
        private readonly MeshFilter surface;
        private WaterSurfaceDisplacement displacement;
        private WaterEffectsQuality fieldQuality;
        private Athlete[] athletes;
        private readonly Athlete[] ceremony = new Athlete[14];
        private float ceremonyTime, fieldTime = float.NegativeInfinity, lastUpload;
        private int fieldEvent;
        private float Now => match.IsPreMatchPresentation ? ceremonyTime : match.PresentationTime;
        private int written, count;
        private float lastSample, visibleSince, playbackTime, nextBow, nextFloat;
        private bool wasDribbling, playback;
        private SwimmerBallInteraction lastOwner;
        private SwimmerMotor leadingMotor;
        private Vector3 lastBall;
        private MatchPhase phase;
        private Camera camera;
        internal int LeftEntries { get; private set; }
        internal int RightEntries { get; private set; }
        internal int SurfaceCount => mesh.SurfaceCount;
        internal int ParticleCount => mesh.ParticleCount;
        internal int ImpactSurfaceCount => mesh.ImpactSurfaceCount;
        internal int ImpactCount => totals[(int)WaterContactKind.Impact] + totals[(int)WaterContactKind.SkipImpact];
        internal int WakeCount => totals[(int)WaterContactKind.Wake];
        internal int TreadCount => totals[(int)WaterContactKind.Tread];
        internal int HistoryCount => count;
        internal bool IsPlayback => playback;
        internal WaterContactStamp LatestImpact { get; private set; }
        internal WaterContactStamp LatestEntry { get; private set; }

        internal WaterContactPresentation(Transform parent, BallController ball, PrototypeMatch match, PrototypeRoster roster,
            PoolBounds pool, Material material, MeshFilter surface)
        {
            this.ball = ball;
            this.match = match;
            this.roster = roster;
            this.pool = pool;
            phase = match.Phase;
            mesh = new WaterContactMesh(parent, material);
            this.surface = surface;
        }

        internal void CacheAthletes()
        {
            athletes ??= new Athlete[roster.Members.Count];
            for (int i = 0; i < athletes.Length; i++)
            {
                var player = roster.Members[i];
                if (athletes[i] != null || !player.gameObject.activeInHierarchy) continue;
                var visual = player.GetComponentInChildren<RiggedSwimmerVisual>(true);
                var animator = visual != null ? visual.GetComponent<Animator>() : null;
                if (animator == null || !animator.isHuman || !animator.isInitialized) continue;
                athletes[i] = new Athlete
                {
                    Identity = player, Visual = visual, Stamina = player.GetComponent<SwimmerStamina>(),
                    Left = animator.GetBoneTransform(HumanBodyBones.LeftHand),
                    Right = animator.GetBoneTransform(HumanBodyBones.RightHand),
                    LeftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot),
                    RightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot),
                    Chest = animator.GetBoneTransform(HumanBodyBones.UpperChest) ?? animator.GetBoneTransform(HumanBodyBones.Chest),
                    LeftShoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm),
                    RightShoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm),
                    LeftElbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm),
                    RightElbow = animator.GetBoneTransform(HumanBodyBones.RightLowerArm),
                };
            }
        }

        internal void Tick(WaterEffectsQuality quality, int surfaceBudget, int particleBudget, float range)
        {
            if (quality == WaterEffectsQuality.Off) { mesh.Clear(); return; }
            if (surface != null && surface.sharedMesh != null && surface.sharedMesh.isReadable &&
                (displacement == null || fieldQuality != quality))
            {
                displacement?.Dispose();
                fieldQuality = quality;
                float spacing = quality == WaterEffectsQuality.Low ? .36f :
                    quality == WaterEffectsQuality.Standard ? .27f : .20f;
                displacement = new WaterSurfaceDisplacement(surface, spacing);
                fieldTime = float.NegativeInfinity;
            }
            if (match.IsPaused) return;
            if (camera == null) camera = match.GameplayView != null ? match.GameplayView.GetComponent<Camera>() : Camera.main;
            if (camera == null) return;
            float now = Now;
            float dt = now - lastSample;
            lastSample = now;
            if (!playback && dt > 0f && (match.CanSwim || match.GoalRecoveryActive ||
                match.Rules != null && match.Rules.OrdinaryFreeThrow ||
                phase == MatchPhase.PenaltyReady || phase == MatchPhase.PenaltyFlight))
            {
                using (SampleMarker.Auto())
                {
                    CacheAthletes();
                    foreach (var athlete in athletes)
                        if (athlete != null) SampleAthlete(athlete, now, dt);
                    if (ball.isActiveAndEnabled) SampleBall(now);
                }
            }
            using (RenderMarker.Auto()) Draw(playback ? playbackTime : now, quality, surfaceBudget, particleBudget, range);
        }

        internal void SetCeremonyTime(float time)
        {
            if (time < ceremonyTime) Clear();
            ceremonyTime = time;
            if (count == 0) visibleSince = time;
        }

        internal void SampleCeremony(PrematchCast cast, float dt)
        {
            using var profile = SampleMarker.Auto();
            int index = 0;
            for (int side = 0; side < 2; side++)
            {
                var line = cast.StartingLine((PrototypeTeam)side);
                for (int i = 0; i < line.Count && index < ceremony.Length; i++, index++)
                    SampleCastPose(line[i], index, dt);
            }
        }

        internal void SampleCastPose(PrematchCast.Athlete actor, int index, float dt)
        {
            if (dt <= 0f || playback || match.IsPaused) return;
            var a = ceremony[index];
            if (a == null || a.Chest != actor.Chest)
            {
                a = ceremony[index] = new Athlete
                {
                    Chest = actor.Chest, LeftFoot = actor.LeftFoot, RightFoot = actor.RightFoot,
                    Left = actor.Joint(HumanBodyBones.LeftHand), Right = actor.Hand,
                    LeftShoulder = actor.Joint(HumanBodyBones.LeftUpperArm),
                    RightShoulder = actor.Joint(HumanBodyBones.RightUpperArm),
                    LeftElbow = actor.Joint(HumanBodyBones.LeftLowerArm),
                    RightElbow = actor.Joint(HumanBodyBones.RightLowerArm)
                };
            }
            // The route owns the dive and the impact. Start tracking the posed
            // limbs as the athlete comes up, also after cuts to drill marks.
            if (!a.Chest || Mathf.Abs(a.Chest.position.y - pool.Waterline) > .43f)
            {
                a.Valid = false;
                return;
            }
            Vector3 root = actor.Root.position;
            Vector3 motion = Vector3.ProjectOnPlane(root - a.PreviousRoot, Vector3.up) / dt;
            if (!a.Valid || motion.sqrMagnitude > 49f) { a.Valid = false; motion = Vector3.zero; }
            bool prone = Vector3.Dot(actor.Chest.position - actor.Hips.position, actor.Root.forward) > .19f;
            SamplePose(a, Now, dt, root, motion, actor.Root.forward, false, prone);
        }

        private void SampleAthlete(Athlete athlete, float now, float dt)
        {
            if (!athlete.Identity.EligibleForPlay || !athlete.Identity.gameObject.activeInHierarchy || !athlete.Visual.isActiveAndEnabled)
            {
                athlete.Valid = false;
                return;
            }
            Vector3 motion = athlete.Identity.Motor.Velocity;
            motion.y = 0f;
            SamplePose(athlete, now, dt, athlete.Identity.Motor.Position, motion, athlete.Identity.transform.forward,
                athlete.Stamina != null && athlete.Stamina.IsSprinting, athlete.Visual.Locomotion > .55f);
        }

        private void SamplePose(Athlete athlete, float now, float dt, Vector3 root, Vector3 motion, Vector3 facing,
            bool sprint, bool stroke)
        {
            bool reset = !athlete.Valid || dt > .20f || (root - athlete.PreviousRoot).sqrMagnitude > 2.25f;
            float waterline = pool.Waterline;
            float speed = motion.magnitude;
            float effort = Mathf.InverseLerp(.48f, 6f, speed);
            if (reset)
            {
                athlete.Distance = 0f;
                athlete.NextWake = athlete.NextTurn = athlete.NextKeeper = athlete.NextKick = athlete.NextBodyWash = now;
            }
            bool sculling = speed < .48f && !stroke;
            SampleHand(athlete.Left, ref athlete.LeftState, true, now, dt, VisualHeight(athlete.Left), sprint, stroke, sculling, reset);
            SampleHand(athlete.Right, ref athlete.RightState, false, now, dt, VisualHeight(athlete.Right), sprint, stroke, sculling, reset);
            if (stroke && athlete.Chest != null)
            {
                SampleWash(athlete.LeftShoulder, athlete.LeftElbow, athlete.Chest, ref athlete.LeftState, now, sprint, motion);
                SampleWash(athlete.RightShoulder, athlete.RightElbow, athlete.Chest, ref athlete.RightState, now, sprint, motion);
                // Feed the lower shoulder of the rolling torso, also between entries.
                if (speed > .75f && now >= athlete.NextBodyWash && athlete.LeftShoulder && athlete.RightShoulder)
                {
                    Vector3 left = athlete.LeftShoulder.position, right = athlete.RightShoulder.position;
                    Vector3 low = left.y < right.y ? left : right;
                    float roll = Mathf.InverseLerp(.012f, .10f, Mathf.Abs(left.y - right.y));
                    if (roll > .1f && low.y - waterline < .105f && low.y > waterline - .19f)
                    {
                        Add(now, WaterContactKind.ShoulderWash, low + motion * .044f, -motion,
                            (.42f + .57f * roll) * (.69f + .31f * effort), .49f);
                        athlete.NextBodyWash = now + (sprint ? .068f : .083f);
                    }
                }
            }

            Vector3 change = motion - athlete.PreviousMotion;
            float turbulence = !reset ? Mathf.InverseLerp(3.2f, 12f, change.magnitude / dt) *
                Mathf.InverseLerp(.65f, 3f, athlete.PreviousMotion.magnitude) : 0f;
            if (turbulence > .25f && now >= athlete.NextTurn)
            {
                Add(now, WaterContactKind.Turn, root - athlete.PreviousMotion.normalized * .47f, -change,
                    turbulence * (sprint ? 1f : .73f), .42f + turbulence * .32f);
                athlete.NextTurn = now + .24f;
            }

            if (speed <= .48f) athlete.Distance = 0f;
            else if (!reset) athlete.Distance += Vector3.ProjectOnPlane(root - athlete.PreviousRoot, Vector3.up).magnitude;
            float spacing = Mathf.Lerp(.46f, .38f, effort);
            if (athlete.Distance >= spacing && now >= athlete.NextWake)
            {
                Vector3 forward = motion / speed;
                Vector3 path = Vector3.Lerp(athlete.PreviousMotion, motion, .64f);
                Vector3 bow = stroke && athlete.Chest != null ? athlete.Chest.position : root;
                Add(now, WaterContactKind.Wake, bow + forward * .12f, path,
                    .24f + .59f * effort + (sprint ? .15f : 0f), .53f + .43f * effort);
                athlete.Distance = Mathf.Min(spacing, athlete.Distance - spacing);
                athlete.NextWake = now + (sprint ? .078f : .109f);
            }
            if (athlete.LeftFoot && athlete.RightFoot)
            {
                Vector3 l = athlete.LeftFoot.position, r = athlete.RightFoot.position;
                float lv = (l.y - athlete.PreviousLeftFoot) / dt, rv = (r.y - athlete.PreviousRightFoot) / dt;
                athlete.PreviousLeftFoot = l.y;
                athlete.PreviousRightFoot = r.y;
                Vector3 foot = lv < rv ? l : r;
                float beat = Mathf.InverseLerp(.16f, 1.9f, -Mathf.Min(lv, rv));
                if (!reset && stroke && speed > .65f && now >= athlete.NextKick && beat > 0f &&
                    foot.y > waterline - .49f && foot.y < waterline + .035f)
                {
                    float depthFactor = Mathf.InverseLerp(-.49f, -.06f, foot.y - waterline);
                    Add(now, WaterContactKind.Kick, foot, motion, (.15f + .54f * beat) * depthFactor, .39f);
                    athlete.NextKick = now + (sprint ? .11f : .16f);
                }
            }

            if (athlete.Chest != null)
            {
                Vector3 chest = athlete.Chest.position;
                float vertical = (chest.y - athlete.PreviousChest) / dt;
                bool rise = vertical > 0f;
                if (!reset && !stroke && Mathf.Abs(vertical) > .53f && (now >= athlete.NextKeeper || rise != athlete.Rising) &&
                    chest.y > waterline - .20f && chest.y < waterline + .46f)
                {
                    float thrust = Mathf.InverseLerp(.58f, 2.5f, Mathf.Abs(vertical));
                    Add(now, WaterContactKind.BodySurge, chest, motion + facing * .25f,
                        .38f + .54f * thrust, .56f + .25f * thrust);
                    if (thrust > .24f)
                        Add(now, WaterContactKind.Keeper, chest, motion + Vector3.up * vertical, .20f + .46f * thrust, .57f);
                    athlete.NextKeeper = now + .36f;
                    athlete.Rising = rise;
                }
                athlete.PreviousChest = chest.y;
            }
            athlete.PreviousRoot = root;
            athlete.PreviousMotion = motion;
            athlete.Valid = true;
        }

        internal float SurfaceHeight(Vector3 point) => pool.Waterline + (displacement?.Height(point) ?? 0f);
        private float VisualHeight(Transform point) => pool.Waterline;

        private void SampleWash(Transform shoulder, Transform elbow, Transform chest, ref Hand state, float now, bool sprint, Vector3 motion)
        {
            if (shoulder == null || elbow == null || now >= state.WashUntil || now < state.NextWash) return;
            Vector3 seam = shoulder.position;
            float depth = pool.Waterline - Mathf.Lerp(seam.y, elbow.position.y, .32f);
            if (depth < -.095f) return;
            Vector3 inward = chest.position - seam;
            inward.y = 0f;
            if (inward.sqrMagnitude < .003f) return;
            Vector3 flow = inward.normalized;
            float remaining = Mathf.InverseLerp(0f, .21f, state.WashUntil - now);
            float strength = Mathf.Lerp(.36f, sprint ? .98f : .80f, remaining) *
                Mathf.Lerp(.72f, 1f, Mathf.InverseLerp(-.095f, .08f, depth));
            Add(now, WaterContactKind.ShoulderWash, seam - flow * .055f + motion * .025f, flow - motion * .14f, strength, .47f);
            state.NextWash = now + .105f;
        }

        private void SampleHand(Transform hand, ref Hand state, bool left, float now, float dt, float line,
            bool sprint, bool stroke, bool sculling, bool reset)
        {
            if (hand == null) return;
            Vector3 point = hand.position;
            float height = point.y - line;
            Vector3 previous = state.Previous;
            float previousHeight = state.PreviousHeight;
            state.Previous = point;
            state.PreviousHeight = height;
            if (reset)
            {
                state = new Hand { Previous = point, PreviousHeight = height, Armed = height >= RearmHeight, NextPull = now + .12f,
                    NextScull = now + (left ? .13f : .32f) };
                return;
            }
            if (height >= RearmHeight) state.Armed = true;
            Vector3 velocity = (point - previous) / dt;
            if (state.Armed && previousHeight >= 0f && height < 0f && velocity.y < -.19f && velocity.sqrMagnitude < 400f)
            {
                state.Armed = false;
                state.Wet = true;
                if (now >= state.NextEntry)
                {
                    float strength = Mathf.Clamp(.18f + -velocity.y * .14f + (sprint ? .16f : 0f),
                        stroke ? .45f : .25f, stroke ? 1f : .68f);
                    LatestEntry = Add(now, WaterContactKind.Entry, Vector3.Lerp(previous, point, Mathf.InverseLerp(previousHeight, height, 0f)),
                        velocity, strength, stroke ? .49f + strength * .15f : .34f);
                    state.NextEntry = now + .24f;
                    if (stroke) state.WashUntil = now + .31f;
                    if (left) LeftEntries++; else RightEntries++;
                }
            }
            else if (state.Wet && previousHeight <= 0f && height > 0f && velocity.y > .30f && now >= state.NextExit)
            {
                state.Wet = false;
                state.NextExit = now + .28f;
                Add(now, WaterContactKind.Exit, Vector3.Lerp(previous, point, Mathf.InverseLerp(previousHeight, height, 0f)), velocity, sprint ? .46f : .28f, .33f);
            }
            else if (sculling && height > -.28f && height < .025f && now >= state.NextScull)
            {
                Vector3 sweep = Vector3.ProjectOnPlane(velocity, Vector3.up);
                float speed = sweep.magnitude;
                if (speed < .20f) return;
                float strength = Mathf.Lerp(.10f, .35f, Mathf.InverseLerp(.20f, 1.6f, speed));
                Add(now, WaterContactKind.Tread, point, sweep, strength, .24f + .26f * strength);
                state.NextScull = now + (left ? .58f : .64f);
            }
            else if (stroke && height < -.03f && height > -.24f && velocity.sqrMagnitude > 1.75f && now >= state.NextPull)
            {
                Add(now, WaterContactKind.Pull, point, velocity, sprint ? .30f : .18f, .38f);
                state.NextPull = now + .36f;
            }
        }

        internal static Vector3 SurfaceCrossing(Vector3 from, Vector3 to, float line)
            => Vector3.Lerp(from, to, Mathf.InverseLerp(from.y, to.y, line));

        private void SampleBall(float now)
        {
            Vector3 point = ball.transform.position;
            var owner = ball.Owner;
            if (owner != lastOwner) leadingMotor = owner != null ? owner.GetComponent<SwimmerMotor>() : null;
            if (owner != null && (wasDribbling && !ball.IsDribbling && owner == lastOwner ||
                lastOwner == null && Mathf.Abs(lastBall.y - ball.SurfaceHeight) < .10f && (point - lastBall).sqrMagnitude < .36f))
                Add(now, WaterContactKind.Gather, lastBall, lastBall - point, .40f, .42f);
            if (ball.IsDribbling && now >= nextBow && leadingMotor != null)
            {
                var motion = leadingMotor.Velocity;
                if (motion.sqrMagnitude > .16f)
                    Add(now, WaterContactKind.Bow, point - motion.normalized * ball.Radius * .55f, motion,
                        Mathf.Lerp(.23f, .46f, Mathf.InverseLerp(1f, 5f, motion.magnitude)), .34f);
                nextBow = now + .115f;
            }
            else if (owner == null && !ball.IsAirborne && !ball.AwaitingReplacement && now >= nextFloat &&
                Mathf.Abs(point.y - ball.SurfaceHeight) < .065f && ball.Velocity.sqrMagnitude < .35f)
            {
                Add(now, WaterContactKind.Float, point, ball.Velocity, .13f, ball.Radius * 2.05f);
                nextFloat = now + .83f;
            }
            lastBall = point;
            lastOwner = owner;
            wasDribbling = ball.IsDribbling;
        }

        internal void Contact(BallImpactEvent impact)
        {
            if (match.IsPaused || playback) return;
            if (impact.Kind == BallImpactKind.Water || impact.Kind == BallImpactKind.Skip)
            {
                bool skip = impact.Kind == BallImpactKind.Skip;
                float impulse = Mathf.Max(0f, -impact.Incoming.y) + (skip ? .32f : .13f) *
                    Vector3.ProjectOnPlane(impact.Incoming, Vector3.up).magnitude;
                float strength = Mathf.Clamp(.13f + impulse * .105f, .17f, 1f);
                LatestImpact = Add(match.PresentationTime, skip ? WaterContactKind.SkipImpact : WaterContactKind.Impact,
                    impact.Position, skip ? impact.Outgoing : impact.Incoming, strength,
                    Mathf.Lerp(.46f, 1.10f, strength) * ball.Radius / .14f);
            }
            else if (impact.Kind == BallImpactKind.Save && Mathf.Abs(impact.Position.y - pool.Waterline) < ball.Radius + .14f)
                Add(match.PresentationTime, WaterContactKind.Keeper, impact.Position, impact.Incoming, .38f + .55f * impact.Intensity, .68f);
        }

        internal void Release(BallReleaseKind kind)
        {
            if (!match.IsPaused && !playback && ball.PhysicsPosition.y <= pool.Waterline + .40f &&
                (kind == BallReleaseKind.Shot || kind == BallReleaseKind.Pass || kind == BallReleaseKind.Lob))
                Add(match.PresentationTime, WaterContactKind.Release, ball.PhysicsPosition, ball.Velocity, kind == BallReleaseKind.Pass ? .43f : .73f, .45f);
        }

        private WaterContactStamp Add(float now, WaterContactKind kind, Vector3 point, Vector3 velocity, float strength, float radius)
        {
            if (kind is not (WaterContactKind.Release or WaterContactKind.Entry or WaterContactKind.Exit or WaterContactKind.Kick or WaterContactKind.Pull))
                point.y = pool.Waterline;
            var stamp = new WaterContactStamp(now, kind, point, velocity, strength, radius);
            history[written++ % HistoryCapacity] = stamp;
            count = Mathf.Min(count + 1, HistoryCapacity);
            totals[(int)kind]++;
            return stamp;
        }

        internal void ExternalSurface(Vector3 point, float strength, bool splash)
        {
            if (!match.IsPaused && !playback)
                Add(Now, splash ? WaterContactKind.Celebration : WaterContactKind.Tread,
                    point, Vector3.zero, strength, .6f);
        }

        internal void CeremonySurface(Vector3 point,Vector3 motion,float strength,bool bubble)
        {
            if(match.IsPaused || !(match.IsPreMatchPresentation || match.IsPractice) || playback) return;
            Add(Now,bubble?WaterContactKind.Kick:WaterContactKind.CeremonyImpact,point,motion,strength,
                bubble?.36f:Mathf.Lerp(.47f,.84f,strength));
        }

        internal void SetPlayback(float time)
        {
            playback = true;
            playbackTime = time;
        }

        internal void EndPlayback()
        {
            playback = false;
            Clear();
        }

        internal void PhaseChanged()
        {
            if (phase == match.Phase) return;
            phase = match.Phase;
            visibleSince = match.PresentationTime;
            ResetSampling();
            if (!playback) { mesh.Clear(); displacement?.Clear(); }
        }

        internal void Clear()
        {
            mesh.Clear();
            displacement?.Clear();
            visibleSince = match.PresentationTime;
            written = count = 0;
            ResetSampling();
        }

        private void ResetSampling()
        {
            fieldTime = float.NegativeInfinity;
            System.Array.Clear(ceremony, 0, ceremony.Length);
            wasDribbling = false;
            lastOwner = null;
            lastBall = Vector3.down * 100f;
            nextBow = 0f;
            nextFloat = 0f;
            if (athletes != null)
                foreach (var athlete in athletes)
                    if (athlete != null)
                    {
                        athlete.Valid = false;
                        athlete.NextWake = athlete.NextKick = athlete.NextKeeper = athlete.NextTurn = 0f;
                    }
        }

        private void Draw(float now, WaterEffectsQuality quality, int surfaceBudget, int particleBudget, float range)
        {
            float start = playback ? now - WaterContactMesh.LongestLifetime : Mathf.Max(visibleSince, now - WaterContactMesh.LongestLifetime);
            int min = written - count, max = written;
            while (min < max)
            {
                int mid = min + (max - min) / 2;
                if (history[mid % HistoryCapacity].Time <= now) min = mid + 1; else max = mid;
            }
            int end = min;
            float interval = quality == WaterEffectsQuality.Low ? 1f / 20f :
                quality == WaterEffectsQuality.Standard ? 1f / 30f : 1f / 50f;
            if (displacement != null)
            {
                // The same fixed-step solver runs for live and replay. Seeking
                // reconstructs a bounded warm-up from the recorded contacts.
                if (float.IsNegativeInfinity(fieldTime) || now < fieldTime || now - fieldTime > .5f)
                {
                    displacement.Clear();
                    fieldTime = playback ? now - 2.5f : Mathf.Max(visibleSince, now - 2.5f);
                    fieldEvent = written - count;
                    while (fieldEvent < end && history[fieldEvent % HistoryCapacity].Time < fieldTime) fieldEvent++;
                    lastUpload = float.NegativeInfinity;
                }
                fieldEvent = Mathf.Max(fieldEvent, written - count);
                while (fieldTime + WaterSurfaceDisplacement.Step <= now + .00001f)
                {
                    fieldTime += WaterSurfaceDisplacement.Step;
                    while (fieldEvent < end && history[fieldEvent % HistoryCapacity].Time <= fieldTime)
                        displacement.Impulse(history[fieldEvent++ % HistoryCapacity]);
                    displacement.Advance();
                }
                if (now - lastUpload >= interval || playback)
                {
                    displacement.Flush();
                    lastUpload = now;
                }
            }
            mesh.Begin(camera, surfaceBudget, particleBudget, range, pool.Waterline, quality, displacement);
            for (int pass = 0; pass < 2; pass++)
            for (int i = end - 1; i >= written - count; i--)
            {
                var stamp = history[i % HistoryCapacity];
                if (stamp.Time < start) break;
                bool priority = stamp.Kind == WaterContactKind.Impact || stamp.Kind == WaterContactKind.SkipImpact ||
                    stamp.Kind == WaterContactKind.Keeper || stamp.Kind == WaterContactKind.Entry || stamp.Kind == WaterContactKind.CeremonyImpact;
                if (priority == (pass == 0)) mesh.Append(stamp, i, now - stamp.Time);
            }
            mesh.Flush();
        }

        internal void Dispose() { mesh.Dispose(); displacement?.Dispose(); }
    }
}





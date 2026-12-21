using Unity.Profiling;
using UnityEngine;
using ToduStudios.WaterPolo.WaterVisuals;

namespace ToduStudios.WaterPolo
{
    internal enum WaterContactKind { Entry, Exit, Pull, Kick, Wake, Tread, Bow, Impact, SkipImpact, Turn, Keeper, Gather, Release, Celebration, Float, CeremonyImpact, ShoulderWash, BodySurge, ActionSplash }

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
            public Vector3 Previous, PreviousForearm;
            public float PreviousHeight, WashUntil, NextWash;
            public float NextEntry, NextExit, NextPull, NextScull, NextActionSplash;
            public bool Armed, Wet;
        }

        private sealed class Athlete
        {
            public SwimmerIdentity Identity;
            public SwimmerStamina Stamina;
            public RiggedSwimmerVisual Visual;
            public Transform Left, Right, LeftFoot, RightFoot, Chest, LeftShoulder, RightShoulder, LeftElbow, RightElbow;
            public Hand LeftState, RightState, LeftKick, RightKick;
            public Vector3 PreviousRoot, PreviousMotion;
            public float PreviousChest, NextWake, NextKeeper, NextTurn, NextTread;
            public float Distance, NextBodyWash;
            public bool Rising;
            public bool Valid;
        }

        private readonly WaterContactStamp[] history = new WaterContactStamp[HistoryCapacity];
        private readonly int[] totals = new int[(int)WaterContactKind.ActionSplash + 1];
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
                if (!player.gameObject.activeInHierarchy) continue;
                if (athletes[i] != null && athletes[i].Visual != null && athletes[i].Left != null) continue;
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
                athlete.NextWake = athlete.NextTurn = athlete.NextKeeper = athlete.NextBodyWash = now;
                athlete.NextTread = now + .12f + Mathf.Abs(Mathf.Sin(root.x * 2.1f + root.z)) * .36f;
                athlete.PreviousMotion = motion;
            }
            bool sculling = !stroke;
            bool throwing = athlete.Visual != null && athlete.Visual.WaterThrowAction;
            SampleHand(athlete.Left, athlete.LeftElbow, ref athlete.LeftState, true, now, dt, VisualHeight(athlete.Left), sprint, stroke, sculling, throwing, reset);
            SampleHand(athlete.Right, athlete.RightElbow, ref athlete.RightState, false, now, dt, VisualHeight(athlete.Right), sprint, stroke, sculling, throwing, reset);
            if (stroke && athlete.Chest != null)
            {
                // Use the approved stroke's pressure inputs. The small visual
                // shoulder immersion correction retains the real wrist path.
                AthleteStrokePresentation.SwimWaveShoulders wave = default;
                bool fitted = athlete.Visual != null && athlete.Visual.TryReadWaveShoulders(out wave);
                if (athlete.LeftShoulder && athlete.LeftElbow)
                    SampleWash(fitted ? wave.Left : athlete.LeftShoulder.position,
                        fitted ? wave.LeftElbow : athlete.LeftElbow.position, athlete.Chest.position,
                        ref athlete.LeftState, now, sprint, motion);
                if (athlete.RightShoulder && athlete.RightElbow)
                    SampleWash(fitted ? wave.Right : athlete.RightShoulder.position,
                        fitted ? wave.RightElbow : athlete.RightElbow.position, athlete.Chest.position,
                        ref athlete.RightState, now, sprint, motion);
                // Feed the lower shoulder of the rolling torso, also between entries.
                if (speed > .75f && now >= athlete.NextBodyWash && athlete.LeftShoulder && athlete.RightShoulder)
                {
                    Vector3 left = fitted ? wave.Left : athlete.LeftShoulder.position;
                    Vector3 right = fitted ? wave.Right : athlete.RightShoulder.position;
                    Vector3 low = left.y < right.y ? left : right;
                    float roll = Mathf.InverseLerp(.012f, .10f, Mathf.Abs(left.y - right.y));
                    if (roll > .1f && low.y - waterline < .105f && low.y > waterline - .19f)
                    {
                        Add(now, WaterContactKind.ShoulderWash, low + motion * .044f, -motion,
                            (.30f + .47f * roll) * (.69f + .31f * effort), .37f);
                        athlete.NextBodyWash = now + (sprint ? .11f : .14f);
                    }
                }
            }

            // Brake and turn inputs are filtered and bounded independently
            // of trail energy. Existing waves retain their world-space motion.
            Vector3 filtered = Vector3.Lerp(athlete.PreviousMotion, motion, 1f - Mathf.Exp(-dt * 7f));
            Vector3 change = filtered - athlete.PreviousMotion;
            float turning = !reset && speed > .35f && athlete.PreviousMotion.sqrMagnitude > .35f
                ? (1f - Vector3.Dot(motion.normalized, athlete.PreviousMotion.normalized)) * .5f : 0f;
            if (turning > .10f && now >= athlete.NextTurn)
            {
                Add(now, WaterContactKind.Turn, root, change, Mathf.Min(.22f, turning * .32f), .32f);
                athlete.NextTurn = now + .35f;
            }

            // The kick and sculling of a treading athlete couple to the
            // common surface even when their horizontal speed is zero.
            if (!stroke && now >= athlete.NextTread)
            {
                Vector3 side = Vector3.Cross(Vector3.up, facing);
                float phase = now * 3.7f + root.x * .43f + root.z * .31f;
                Add(now, WaterContactKind.Tread, root + side * (.22f * Mathf.Sin(phase)),
                    side * Mathf.Cos(phase) + motion * .2f, .32f + .10f * effort, .50f);
                athlete.NextTread = now + .26f + .13f * Mathf.Abs(Mathf.Sin(phase));
            }

            if (speed <= .48f) athlete.Distance = 0f;
            else if (!reset) athlete.Distance += Vector3.ProjectOnPlane(root - athlete.PreviousRoot, Vector3.up).magnitude;
            float spacing = Mathf.Lerp(.48f, .40f, effort);
            if (athlete.Distance >= spacing && now >= athlete.NextWake)
            {
                Vector3 forward = motion / speed;
                Vector3 path = filtered;
                Vector3 bow = stroke && athlete.Chest != null ? athlete.Chest.position : root;
                Add(now, WaterContactKind.Wake, bow - forward * .13f, path,
                    .23f + .55f * effort + (sprint ? .12f : 0f), .43f + .22f * effort);
                athlete.Distance = Mathf.Min(spacing, athlete.Distance - spacing);
                athlete.NextWake = now + (sprint ? .078f : .109f);
            }
            SampleFoot(athlete.LeftFoot, ref athlete.LeftKick, now, dt, sprint, stroke, reset);
            SampleFoot(athlete.RightFoot, ref athlete.RightKick, now, dt, sprint, stroke, reset);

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
                        .22f + .38f * thrust, .40f + .15f * thrust);
                    if (thrust > .35f && Mathf.Abs(chest.y - waterline) < .14f)
                        Add(now, WaterContactKind.Keeper, chest, motion + Vector3.up * vertical, .20f + .40f * thrust, .38f);
                    else if (throwing && thrust > .25f && Mathf.Abs(chest.y - SurfaceHeight(chest)) < .22f)
                        Add(now, WaterContactKind.ActionSplash, new Vector3(chest.x, SurfaceHeight(chest), chest.z),
                            motion + facing * .25f + Vector3.up * vertical, .24f + thrust * .35f, .29f);
                    athlete.NextKeeper = now + .36f;
                    athlete.Rising = rise;
                }
                athlete.PreviousChest = chest.y;
            }
            athlete.PreviousRoot = root;
            athlete.PreviousMotion = filtered;
            athlete.Valid = true;
        }

        internal float SurfaceHeight(Vector3 point) => pool.Waterline + (displacement?.Height(point) ?? 0f);
        private float VisualHeight(Transform point) => point == null ? pool.Waterline :
            SurfaceHeight(point.position);

        private void SampleFoot(Transform foot, ref Hand state, float now, float dt, bool sprint, bool stroke, bool reset)
        {
            if (foot == null) return;
            Vector3 point = foot.position;
            float line = VisualHeight(foot);
            float height = point.y - line;
            Vector3 velocity = (point - state.Previous) / dt;
            float previousHeight = state.PreviousHeight;
            state.Previous = point;
            state.PreviousHeight = height;
            if (reset)
            {
                state.NextEntry = now + .10f;
                state.NextPull = now + .12f;
                state.Armed = height > .03f;
                return;
            }
            if (height > .035f) state.Armed = true;
            if (state.Armed && previousHeight >= 0f && height < 0f && velocity.y < -.30f && now >= state.NextEntry)
            {
                state.Armed = false;
                state.NextEntry = now + .20f;
                Add(now, WaterContactKind.Kick, Vector3.Lerp(point-velocity*dt, point, Mathf.InverseLerp(previousHeight, height, 0f)), velocity,
                    Mathf.Lerp(.35f, sprint ? .78f : .58f, Mathf.InverseLerp(.30f,2.4f,-velocity.y)), .24f);
            }
            else if (height < .035f && height > (stroke ? -.65f : -1.25f) &&
                now >= state.NextPull && velocity.sqrMagnitude > (stroke ? .55f : .85f))
            {
                // A foot close to the surface can fling spray. A deeply
                // immersed kick only contributes bubbles and attenuated waves.
                float effort = Mathf.InverseLerp(.55f, 3.8f, velocity.magnitude);
                Add(now, WaterContactKind.Kick, point, velocity,
                    Mathf.Lerp(.14f, sprint ? .66f : .47f, effort), .30f);
                state.NextPull = now + (sprint ? .18f : .24f);
            }
        }

        private void SampleWash(Vector3 seam, Vector3 elbow, Vector3 chest, ref Hand state, float now, bool sprint, Vector3 motion)
        {
            if (now >= state.WashUntil || now < state.NextWash) return;
            float depth = pool.Waterline - Mathf.Lerp(seam.y, elbow.y, .32f);
            if (depth < -.095f) return;
            Vector3 inward = chest - seam;
            inward.y = 0f;
            if (inward.sqrMagnitude < .003f) return;
            Vector3 flow = inward.normalized;
            float remaining = Mathf.InverseLerp(0f, .21f, state.WashUntil - now);
            float strength = Mathf.Lerp(.25f, sprint ? .70f : .56f, remaining) *
                Mathf.Lerp(.72f, 1f, Mathf.InverseLerp(-.095f, .08f, depth));
            Add(now, WaterContactKind.ShoulderWash, seam - flow * .055f + motion * .025f, flow - motion * .14f, strength, .39f);
            state.NextWash = now + .105f;
        }

        private void SampleHand(Transform hand, Transform elbow, ref Hand state, bool left, float now, float dt, float line,
            bool sprint, bool stroke, bool sculling, bool throwing, bool reset)
        {
            if (hand == null) return;
            Vector3 point = hand.position;
            Vector3 forearm = elbow != null ? Vector3.Lerp(elbow.position, point, .60f) : point;
            Vector3 previousForearm = state.PreviousForearm;
            state.PreviousForearm = forearm;
            float height = point.y - line;
            Vector3 previous = state.Previous;
            float previousHeight = state.PreviousHeight;
            state.Previous = point;
            state.PreviousHeight = height;
            if (reset)
            {
                state = new Hand { Previous = point, PreviousForearm = forearm, PreviousHeight = height, Armed = height >= RearmHeight, Wet = height < -RearmHeight, NextPull = now + .12f,
                    NextScull = now + (left ? .13f : .32f) };
                return;
            }
            if (height >= RearmHeight) state.Armed = true;
            Vector3 velocity = (point - previous) / dt;
            // A supporting hand or forearm sweeping through the local surface
            // during a fake or throw can throw a short, directional liquid fan.
            // This record is spray only and never contributes wave pressure.
            if (throwing && sculling && now >= state.NextActionSplash &&
                !(state.Armed && previousHeight >= 0f && height < 0f))
            {
                float forearmLine = SurfaceHeight(forearm);
                Vector3 forearmVelocity = (forearm - previousForearm) / dt;
                float handStrength = ActionContactStrength(height, previousHeight, velocity);
                float forearmStrength = ActionContactStrength(forearm.y - forearmLine,
                    previousForearm.y - forearmLine, forearmVelocity);
                bool useForearm = forearmStrength > handStrength;
                float intensity = Mathf.Max(handStrength, forearmStrength);
                if (intensity > .14f)
                {
                    Vector3 origin = useForearm ? forearm : point;
                    origin.y = useForearm ? forearmLine : line;
                    Add(now, WaterContactKind.ActionSplash, origin, useForearm ? forearmVelocity : velocity,
                        intensity, .24f + .08f * intensity);
                    state.NextActionSplash = now + .27f;
                }
            }
            if (state.Armed && previousHeight >= 0f && height < 0f && velocity.y < -.19f && velocity.sqrMagnitude < 400f)
            {
                state.Armed = false;
                state.Wet = true;
                if (now >= state.NextEntry)
                {
                    float strength = Mathf.Clamp(.18f + -velocity.y * .14f + (sprint ? .16f : 0f),
                        stroke ? .45f : .25f, stroke ? 1f : .68f);
                    LatestEntry = Add(now, WaterContactKind.Entry, Vector3.Lerp(previous, point, Mathf.InverseLerp(previousHeight, height, 0f)),
                        velocity, strength, stroke ? .34f + strength * .13f : .28f);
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

        private static float ActionContactStrength(float height, float previousHeight, Vector3 velocity)
        {
            if (height <= -.18f || height >= .03f || previousHeight >= 0f || velocity.sqrMagnitude < .64f || velocity.sqrMagnitude >= 400f)
                return 0f;
            float sweep = Mathf.InverseLerp(.8f, 3.2f, velocity.magnitude);
            return (.25f + .40f * sweep) * Mathf.InverseLerp(-.18f, -.025f, height);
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
                    Mathf.Lerp(.24f, .54f, strength) * ball.Radius / .14f);
            }
            else if (impact.Kind == BallImpactKind.Save && Mathf.Abs(impact.Position.y - pool.Waterline) < ball.Radius + .14f)
                Add(match.PresentationTime, WaterContactKind.Keeper, impact.Position, impact.Incoming, .38f + .55f * impact.Intensity, .68f);
        }

        internal void Release(BallReleaseKind kind)
        {
            if (!match.IsPaused && !playback && Mathf.Abs(ball.PhysicsPosition.y - pool.Waterline) <= .06f &&
                (kind == BallReleaseKind.Shot || kind == BallReleaseKind.Pass || kind == BallReleaseKind.Lob))
                Add(match.PresentationTime, WaterContactKind.Release, ball.PhysicsPosition, ball.Velocity, kind == BallReleaseKind.Pass ? .43f : .73f, .45f);
        }

        private WaterContactStamp Add(float now, WaterContactKind kind, Vector3 point, Vector3 velocity, float strength, float radius)
        {
            if (kind is not (WaterContactKind.Release or WaterContactKind.Entry or WaterContactKind.Exit or WaterContactKind.Kick or WaterContactKind.Pull or WaterContactKind.Tread or WaterContactKind.ActionSplash))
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
            MatchPhase previous = phase;
            phase = match.Phase;
            bool discontinuity = previous == MatchPhase.PreMatchPresentation ||
                phase is MatchPhase.PreMatch or MatchPhase.PreMatchPresentation or MatchPhase.HalfTime or MatchPhase.QuarterBreak or MatchPhase.FullTime;
            if (discontinuity)
            {
                visibleSince = match.PresentationTime;
                ResetSampling();
                if (!playback) { mesh.Clear(); displacement?.Clear(); }
            }
            else if (athletes != null)
                foreach (var athlete in athletes)
                    if (athlete != null) athlete.Valid = false;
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
                        athlete.NextWake = athlete.NextKeeper = athlete.NextTurn = athlete.NextTread = 0f;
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
                    fieldTime = playback ? now - 3.5f : Mathf.Max(visibleSince, now - 3.5f);
                    fieldEvent = written - count;
                    while (fieldEvent < end && history[fieldEvent % HistoryCapacity].Time < fieldTime) fieldEvent++;
                    lastUpload = float.NegativeInfinity;
                }
                fieldEvent = Mathf.Max(fieldEvent, written - count);
                while (fieldTime + WaterSurfaceDisplacement.Step <= now + .00001f)
                {
                    fieldTime += WaterSurfaceDisplacement.Step;
                    while (fieldEvent < end && history[fieldEvent % HistoryCapacity].Time <= fieldTime)
                    {
                        var contact = history[fieldEvent++ % HistoryCapacity];
                        if (contact.Kind != WaterContactKind.ActionSplash) displacement.Impulse(contact);
                    }
                    displacement.Advance();
                }
                if (now - lastUpload >= interval || playback)
                {
                    displacement.Flush();
                    lastUpload = now;
                }
            }
            mesh.Begin(camera, surfaceBudget, particleBudget, range, pool.Waterline, quality, displacement);
            // Reserve the first part of the existing budget for physical impacts,
            // then limb sheets, then smaller submerged and recovery contacts.
            for (int pass = 0; pass < 3; pass++)
            for (int i = end - 1; i >= written - count; i--)
            {
                var stamp = history[i % HistoryCapacity];
                if (stamp.Time < start) break;
                int priority = stamp.Kind is WaterContactKind.Impact or WaterContactKind.SkipImpact or
                    WaterContactKind.CeremonyImpact ? 0 :
                    stamp.Kind is WaterContactKind.Keeper or WaterContactKind.Entry or WaterContactKind.ActionSplash ||
                    stamp.Kind == WaterContactKind.Kick && stamp.Point.y > pool.Waterline - .16f ? 1 : 2;
                if (priority == pass) mesh.Append(stamp, i, now - stamp.Time);
            }
            mesh.Flush();
        }

        internal void Dispose() { mesh.Dispose(); displacement?.Dispose(); }
    }
}





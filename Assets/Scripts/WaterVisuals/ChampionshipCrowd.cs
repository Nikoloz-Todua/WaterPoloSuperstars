using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Venue-only observer. Three shader vectors drive the entire audience.</summary>
    [DisallowMultipleComponent]
    public sealed class ChampionshipCrowd : MonoBehaviour
    {
        public enum Cue { Idle, Attack, NearMiss, Save, Replay, Goal }

        [SerializeField] PrototypeMatch match;
        [SerializeField] BallController ball;
        [SerializeField] ArenaQualityController quality;
        [SerializeField] GoalMouth[] goals;
        [SerializeField] MeshRenderer[] sectors;
        [SerializeField] Mesh[] lowDetail;
        [SerializeField] Material audienceMaterial;

        static readonly int CrowdTime = Shader.PropertyToID("_CrowdTime");
        static readonly int BlueCue = Shader.PropertyToID("_BlueCue");
        static readonly int WhiteCue = Shader.PropertyToID("_WhiteCue");
        static readonly int Motion = Shader.PropertyToID("_Motion");

        Material liveMaterial;
        GamePreferences preferences;
        MeshFilter[] filters;
        Mesh[] fullDetail;
        Vector4 blue, white;
        GoalMouth shotGoal;
        Vector3 lastShotPosition;
        float shotDeadline, nextAttackSample, nextAttack, nextRender;
        GoalPresentationPhase replayPhase;

        public Cue LastCue { get; private set; }
        public int CueCount { get; private set; }
        public int SectorCount => sectors.Length;

        void OnEnable()
        {
            if (match == null || ball == null || audienceMaterial == null) return;
            liveMaterial = new Material(audienceMaterial) { hideFlags = HideFlags.DontSave };
            filters = new MeshFilter[sectors.Length];
            fullDetail = new Mesh[sectors.Length];
            for (int i = 0; i < sectors.Length; i++)
            {
                var sector = sectors[i];
                if (sector == null) continue;
                sector.sharedMaterial = liveMaterial;
                filters[i] = sector.GetComponent<MeshFilter>();
                if (filters[i] != null) fullDetail[i] = filters[i].sharedMesh;
            }
            preferences = quality != null ? quality.preferences : null;
            if (preferences != null) preferences.Changed += ApplyQuality;
            ApplyQuality();
            ResetCues();
            ball.Released += OnRelease;
            ball.Contact += OnContact;
            match.GoalConfirmed += OnGoal;
            match.NewMatch += ResetCues;
        }

        void OnDisable()
        {
            if (liveMaterial == null) return;
            ball.Released -= OnRelease;
            ball.Contact -= OnContact;
            match.GoalConfirmed -= OnGoal;
            match.NewMatch -= ResetCues;
            if (preferences != null) preferences.Changed -= ApplyQuality;
            for (int i = 0; i < sectors.Length; i++)
            {
                if (sectors[i] != null) sectors[i].sharedMaterial = audienceMaterial;
                if (filters[i] != null) filters[i].sharedMesh = fullDetail[i];
            }
            Destroy(liveMaterial);
            liveMaterial = null;
        }

        void Start()
        {
            if (liveMaterial != null) ApplyQuality();
        }

        void ApplyQuality()
        {
            int level = preferences != null ? (int)preferences.Current.graphics : 2;
            liveMaterial.SetFloat(Motion, level == 0 ? .76f : level == 1 ? .91f : 1f);
            for (int i = 0; i < filters.Length; i++)
            {
                if (filters[i] == null) continue;
                var target = level == 0 && lowDetail != null && i < lowDetail.Length && lowDetail[i] != null ? lowDetail[i] : fullDetail[i];
                if (filters[i].sharedMesh != target) filters[i].sharedMesh = target;
            }
        }

        void ResetCues()
        {
            blue = white = Vector4.zero;
            shotGoal = null;
            replayPhase = GoalPresentationPhase.None;
            nextAttack = nextAttackSample = nextRender = match.PresentationTime;
            LastCue = Cue.Idle;
            CueCount = 0;
        }

        GoalMouth AttackingGoal(PrototypeTeam team)
        {
            foreach (var goal in goals)
                if (goal != null && goal.ScoringTeam == team) return goal;
            return null;
        }

        void OnRelease(SwimmerBallInteraction player, BallReleaseKind kind)
        {
            if (kind != BallReleaseKind.Shot && kind != BallReleaseKind.Lob) return;
            if (player == null || !player.TryGetComponent(out SwimmerIdentity identity)) return;
            shotGoal = AttackingGoal(identity.Team);
            lastShotPosition = ball.PhysicsPosition;
            shotDeadline = match.PresentationTime + 3f;
            if (shotGoal != null && Vector3.Distance(lastShotPosition, shotGoal.transform.position) < 10f)
                React(Cue.Attack, identity.Team, .43f, .27f, 1.8f);
        }

        void OnContact(BallImpactEvent contact)
        {
            if (contact.Kind != BallImpactKind.Save && contact.Kind != BallImpactKind.Frame) return;
            GoalMouth goal = shotGoal;
            if (goal == null && contact.Kind == BallImpactKind.Save)
            {
                foreach (var candidate in goals)
                    if (candidate != null && (goal == null ||
                        (candidate.transform.position - contact.Position).sqrMagnitude <
                        (goal.transform.position - contact.Position).sqrMagnitude))
                        goal = candidate;
            }
            if (goal == null) return;
            var local = goal.transform.InverseTransformPoint(contact.Position);
            if (Mathf.Abs(local.z) > 2.2f || Mathf.Abs(local.x) > goal.Width * .5f + 1.4f ||
                local.y < -.10f || local.y > goal.Height + .65f) return;
            shotGoal = null;
            if (contact.Kind == BallImpactKind.Save)
                React(Cue.Save, Other(goal.ScoringTeam), .85f, .38f, 2.7f);
            else
                React(Cue.NearMiss, goal.ScoringTeam, .69f, .34f, 2.2f);
        }

        void OnGoal(ConfirmedMatchGoal goal)
        {
            shotGoal = null;
            React(Cue.Goal, goal.Team, 1f, .37f, 4.6f);
        }

        // Observe close, missed crossings through the same plane used by the mouth.
        void FixedUpdate()
        {
            if (shotGoal == null || match.IsPaused) return;
            if (!match.BallInMotion || ball.Owner != null || match.PresentationTime > shotDeadline)
            {
                shotGoal = null;
                return;
            }
            var position = ball.PhysicsPosition;
            var mouth = shotGoal.transform;
            var from = mouth.InverseTransformPoint(lastShotPosition);
            var to = mouth.InverseTransformPoint(position);
            lastShotPosition = position;
            if (from.z >= 0 || to.z < 0) return;
            var crossing = Vector3.LerpUnclamped(from, to, -from.z / (to.z - from.z));
            var horizontal = Mathf.Abs(crossing.x) - shotGoal.Width * .5f;
            var above = crossing.y - shotGoal.Height;
            if (crossing.y >= -.04f && horizontal < .86f && above < .57f &&
                (horizontal >= 0 || above >= 0))
            {
                React(Cue.NearMiss, shotGoal.ScoringTeam, .68f, .33f, 2.2f);
                shotGoal = null;
            }
        }

        void LateUpdate()
        {
            if (liveMaterial == null || match.IsPaused) return;
            float now = match.PresentationTime;
            if (now >= nextAttackSample)
            {
                nextAttackSample = now + .2f;
                SampleAttack(now);
                var replay = match.GoalPresentation;
                var phase = replay != null ? replay.Phase : GoalPresentationPhase.None;
                if (phase != replayPhase && (phase == GoalPresentationPhase.Broadcast ||
                    phase == GoalPresentationPhase.BehindGoal))
                    React(Cue.Replay, replay.CurrentGoal.Team, .73f, .26f, 3f);
                replayPhase = phase;
            }
            if (now < nextRender) return;
            nextRender = now + 1f / 30f;
            liveMaterial.SetFloat(CrowdTime, now);
            liveMaterial.SetVector(BlueCue, blue);
            liveMaterial.SetVector(WhiteCue, white);
        }

        void SampleAttack(float now)
        {
            if (!match.IsPlaying || now < nextAttack || ball.Owner == null ||
                !ball.Owner.TryGetComponent(out SwimmerIdentity owner)) return;
            var goal = AttackingGoal(owner.Team);
            if (goal == null) return;
            var local = goal.transform.InverseTransformPoint(ball.PhysicsPosition);
            if (local.z < -6.3f || local.z > -.7f || Mathf.Abs(local.x) > 4.2f) return;
            nextAttack = now + 8f;
            React(Cue.Attack, owner.Team, .43f, .24f, 1.9f);
        }

        void React(Cue cue, PrototypeTeam team, float leading, float other, float duration)
        {
            float now = match.PresentationTime;
            bool blueLeads = team == PrototypeTeam.Blue;
            bool changed = SetCue(ref blue, now, cue, blueLeads ? leading : other, duration) |
                SetCue(ref white, now, cue, blueLeads ? other : leading, duration);
            if (!changed) return;
            LastCue = cue;
            CueCount++;
        }

        static bool SetCue(ref Vector4 active, float time, Cue cue, float intensity, float duration)
        {
            float age = time - active.x;
            float hold = cue == Cue.Replay ? 1.45f : active.y * .72f;
            if ((age < .45f && (int)cue <= active.w) || (age < hold && (int)cue < active.w))
                return false;
            active = new Vector4(time, duration, intensity, (int)cue);
            return true;
        }

        static PrototypeTeam Other(PrototypeTeam team) =>
            team == PrototypeTeam.Blue ? PrototypeTeam.White : PrototypeTeam.Blue;
    }
}

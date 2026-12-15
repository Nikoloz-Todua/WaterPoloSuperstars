using UnityEngine;

namespace ToduStudios.WaterPolo.WaterVisuals
{
    /// <summary>Two persistent visual staff actors. The match and its roster have no dependency on them.</summary>
    [DefaultExecutionOrder(310), DisallowMultipleComponent]
    public sealed class PoolsideCoaches : MonoBehaviour
    {
        sealed class Coach
        {
            public Transform Root;
            public PoolsideCoachPose Pose;
            public Vector3 Previous;
            public VenueTeamFacility Facility;
            public Transform LeftFoot, RightFoot;
        }

        [SerializeField] PrototypeMatch match;
        [SerializeField] BallController ball;
        [SerializeField] VenueIntroductionAnchors anchors;
        [SerializeField] VenueTeamFacility[] facilities;
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("humanAppearance")] CoachAppearance primaryAppearance;
        [SerializeField, UnityEngine.Serialization.FormerlySerializedAs("opponentAppearance")] CoachAppearance alternateAppearance;
        readonly Coach[] coaches = new Coach[2];
        bool presenting;
        float previousTime;
        ConfirmedMatchGoal reaction;
        float reactionAt;

        public Transform Actor(PrototypeTeam team) => coaches[(int)team]?.Root;
        public VenueTeamFacility Facility(PrototypeTeam team) => coaches[(int)team]?.Facility;

        internal void ReactToGoal(ConfirmedMatchGoal goal)
        {
            reaction = goal;
            reactionAt = match.PresentationTime;
        }

        void Start()
        {
            if (DeckMotion.Walk == null || DeckMotion.Stand == null) return;
            for (int side = 0; side < coaches.Length; side++)
            {
                var appearance = side == 0 ? primaryAppearance : alternateAppearance;
                if (appearance == null || appearance.model == null) continue;
                var root = new GameObject(string.IsNullOrEmpty(appearance.coachName) ? "Team coach" : appearance.coachName).transform;
                root.SetParent(transform, false);
                var model = Instantiate(appearance.model, root, false);
                var animator = model.GetComponentInChildren<Animator>();
                if (animator == null || !animator.isHuman || !animator.avatar.isValid)
                {
                    Destroy(root.gameObject);
                    continue;
                }
                foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
                    renderer.sharedMaterial = appearance.uniform;
                coaches[side] = new Coach
                {
                    Root = root, Pose = new PoolsideCoachPose(root, animator, side + 1),
                    LeftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot),
                    RightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot)
                };
            }
            PlacePoolside();
        }

        public void BeginCeremony()
        {
            presenting = true;
            previousTime = match.PresentationTime;
            foreach (var coach in coaches) if (coach != null) coach.Root.gameObject.SetActive(false);
        }

        public void Present(PreMatchStage stage, float progress, float elapsed)
        {
            float time = match.PresentationTime;
            float delta = Mathf.Clamp(time - previousTime, 0f, .075f);
            previousTime = time;
            for (int side = 0; side < coaches.Length; side++)
            {
                var coach = coaches[side];
                if (coach == null || coach.Root == null) continue;
                if (stage == PreMatchStage.ArenaIntro || stage == PreMatchStage.MatchStartTransition)
                {
                    coach.Root.gameObject.SetActive(false);
                    continue;
                }
                var lane = side == 0 ? anchors.blueEntranceRoute : anchors.whiteEntranceRoute;
                float sign = side == 0 ? -1f : 1f;
                Vector3 doorway = lane[2].position + new Vector3(sign * 1.18f, 0f, -.40f);
                Vector3 mark = doorway + Vector3.right * (sign * 3.68f);
                float route = Mathf.SmoothStep(0f, 1f, progress);
                Vector3 entry = lane[1].position + new Vector3(sign * 1.18f, .02f, -2.6f - side * .22f);
                Vector3 point = stage == PreMatchStage.TeamWalkout ? Vector3.Lerp(entry, doorway, route) :
                    stage == PreMatchStage.FormalLineup ? Vector3.Lerp(doorway, mark, route) : mark;
                if(stage==PreMatchStage.PoolEntry)
                    point=mark+new Vector3(sign*.43f,0f,1.42f)*Mathf.SmoothStep(0f,1f,Mathf.Clamp01(progress*2.3f));
                Vector3 travel = coach.Root.gameObject.activeSelf ? point - coach.Previous : Vector3.zero;
                if (travel.sqrMagnitude > .12f) travel = Vector3.zero;
                coach.Root.gameObject.SetActive(true);
                coach.Previous = point;
                float gestureTime = elapsed - .60f - side * .24f;
                float gesture = stage == PreMatchStage.PresentationHold ?
                    Mathf.SmoothStep(0f, 1f, Mathf.Min(Mathf.InverseLerp(0f, .32f, gestureTime),
                        Mathf.InverseLerp(1.05f, .72f, gestureTime))) : 0f;
                float turn = stage == PreMatchStage.FormalLineup ? Mathf.Sin(Mathf.PI * progress) : 0f;
                Vector3 facing = Vector3.Slerp(Vector3.forward, Vector3.right * sign, turn);
                coach.Pose.Sample(point, travel, facing, mark + new Vector3(-sign * 1.5f, 0f, 4f), time, delta, gesture);
            }
        }

        internal void GreetStarter(PrototypeTeam team, PrematchCast.Athlete athlete)
        {
            var coach=coaches[(int)team];
            if (coach?.Pose.Chest==null || athlete.Chest==null || athlete.WalkWeight<.36f) return;
            var offset=coach.Root.position-athlete.Root.position;
            float longitudinal=Vector3.Dot(offset,athlete.Root.forward);
            float lateral=Vector3.Dot(offset,athlete.Root.right);
            if (Mathf.Abs(longitudinal)>.57f || Mathf.Abs(lateral)<.52f || Mathf.Abs(lateral)>1.04f) return;
            var coachPalm=coach.Pose.GreetingPalm;
            var playerPalm=lateral>0f?athlete.RightPalm:athlete.LeftPalm;
            if (!coachPalm.Ready || !playerPalm.Ready) return;
            Vector3 axis=Vector3.ProjectOnPlane(offset,Vector3.up).normalized;
            Vector3 contact=(coach.Root.position+athlete.Root.position)*.5f;
            contact.y=Mathf.Min(coach.Pose.Chest.position.y,athlete.Chest.position.y)+.095f;
            float weight=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.57f,.13f,Mathf.Abs(longitudinal)));
            athlete.LookAt(coach.Root.position,weight*.64f);
            playerPalm.Align(contact-axis*.012f,axis,Vector3.up,
                athlete.Root.position+axis*.32f+Vector3.up*1.12f,weight,.64f);
            coachPalm.Align(contact+axis*.012f,-axis,Vector3.up,
                coach.Root.position-axis*.34f+Vector3.up*1.12f,weight,.64f);
            playerPalm.ShowDigits(4,weight);
            coachPalm.ShowDigits(4,weight);
        }

        internal void AddFootContacts(PrematchDeckShadows shadows)
        {
            foreach (var coach in coaches)
            {
                if (coach == null || !coach.Root.gameObject.activeSelf) continue;
                shadows.Place(coach.LeftFoot, coach.Root.forward, coach.Previous.y, .095f);
                shadows.Place(coach.RightFoot, coach.Root.forward, coach.Previous.y, .095f);
            }
        }

        internal void PresentWarmup(float elapsed,Vector3 blueFocus,Vector3 whiteFocus)
        {
            float time=match.PresentationTime;
            float delta=Mathf.Clamp(time-previousTime,0f,.075f);
            previousTime=time;
            for(int side=0;side<coaches.Length;side++)
            {
                var coach=coaches[side];
                var facility=coach?.Facility;
                if(facility==null || facility.bench==null) continue;
                Vector3 point=facility.bench.position+new Vector3(-2.42f,-.02f,-facility.defendedEnd*1.6f);
                Vector3 look=side==0?blueFocus:whiteFocus;
                Vector3 forward=Vector3.ProjectOnPlane(look-point,Vector3.up).normalized;
                float beat=elapsed-10.55f-side*.42f;
                float gesture=Mathf.SmoothStep(0f,1f,Mathf.Min(Mathf.InverseLerp(0f,.30f,beat),Mathf.InverseLerp(1.25f,.80f,beat)));
                coach.Root.gameObject.SetActive(true);
                coach.Pose.Sample(point,Vector3.zero,forward,look,time,delta,gesture);
            }
        }

        public void PlacePoolside()
        {
            presenting = false;
            previousTime = match.PresentationTime;
            SamplePoolside(0f);
        }

        void LateUpdate()
        {
            if (presenting || match.IsPaused) return;
            float time = match.PresentationTime;
            SamplePoolside(Mathf.Clamp(time - previousTime, 0f, .075f));
            previousTime = time;
        }

        void SamplePoolside(float delta)
        {
            for (int side = 0; side < coaches.Length; side++)
            {
                var coach = coaches[side];
                if (coach == null || coach.Root == null) continue;
                VenueTeamFacility facility = null;
                foreach (var candidate in facilities)
                    if (candidate != null && candidate.Serves((PrototypeTeam)side)) { facility = candidate; break; }
                if (facility == null || facility.bench == null) continue;
                coach.Facility = facility;
                Vector3 point = facility.bench.position + new Vector3(-2.42f, -.02f, -facility.defendedEnd * 1.6f);
                Vector3 target = ball != null ? ball.transform.position : Vector3.zero;
                Vector3 forward = Vector3.ProjectOnPlane(-point, Vector3.up).normalized;
                coach.Root.gameObject.SetActive(true);
                coach.Previous = point;
                float time = match.PresentationTime;
                float elapsed = time - reactionAt - .18f - .11f * side;
                float amount = reaction.MatchId == match.MatchReplayId
                    ? Mathf.SmoothStep(0f, 1f, Mathf.Min(elapsed / .28f, (2.60f - elapsed) / .45f)) : 0f;
                bool scored = reaction.Team == (PrototypeTeam)side;
                if (scored && reaction.ScoringMargin is >= 4 or <= -2) amount *= .72f;
                coach.Pose.Sample(point, Vector3.zero, forward, target, time, delta, 0f,
                    scored ? amount : -amount, elapsed);
            }
        }

        void OnDestroy()
        {
            foreach (var coach in coaches) coach?.Pose.Dispose();
        }
    }
}

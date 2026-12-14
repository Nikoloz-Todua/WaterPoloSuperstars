using System;
using System.Linq;
using UnityEngine;
using Athlete = ToduStudios.WaterPolo.PrematchCast.Athlete;

namespace ToduStudios.WaterPolo
{
    // This simulation starts and stops with the cinematic cast. BallController owns the live ball.
    internal sealed class PrematchWarmup : IDisposable
    {
        enum Motion { Water, Held, Air, Goal }
        enum Role { Passer, Partner, Shooter, SecondShooter, Retriever, Swimmer, Keeper }

        sealed class Player
        {
            public Athlete Actor;
            public Role Role;
            public Vector3 Station, Facing;
            public PracticeBall Held, Incoming;
            public float LoadAt=-1f, LastRelease=-10f;
            public bool Arrived, ReadyForPass;
        }

        sealed class PracticeBall
        {
            public Transform Visual;
            public Motion State;
            public Vector3 Point, Velocity;
            public Player Owner, Receiver, Reserved;
            public float RecoverAt;
            public bool Shot, Recoverable;
        }

        sealed class TeamDrill
        {
            public int Side;
            public Player[] Players;
            public PracticeBall[] Balls;
            public GoalMouth Goal;
            public PracticeBall Shot;
            public float Offset, NextShot, LastSave=-10f;
            public bool BehindGoal;
            public Player At(Role role) => Players[(int)role];
        }

        readonly TeamDrill[] drills=new TeamDrill[2];
        readonly TeamDrill[] reserveDrills = new TeamDrill[2];
        readonly PrematchAquatic aquatic;
        readonly PrematchFacilityRoute field;
        readonly Transform rack;
        readonly float radius, water, surface;
        readonly int human;
        public int Collections { get; private set; }
        public int Recoveries { get; private set; }
        public int Passes { get; private set; }
        public int Catches { get; private set; }
        public int KeeperCatches { get; private set; }
        public int Shots { get; private set; }
        public int Saves { get; private set; }
        public int Goals { get; private set; }
        public int Frames { get; private set; }
        public int ActiveBalls { get; private set; }
        public int ReservePasses { get; private set; }
        public int ReserveCatches { get; private set; }
        public GoalMouth RecentGoal => Elapsed<showGoalUntil ? recentGoal : null;
        public Vector3 RecentGoalBall => recentGoalBall.Point;
        public string View { get; private set; }
        public float Elapsed { get; private set; }
        public Transform FeaturedSwimmer => drills[human].At(Role.Swimmer).Actor.Root;
        public Transform Shooter { get; private set; }
        public Transform PassingAthlete => drills[human].At(Role.Passer).Actor.Root;
        public Transform Receiver => drills[human].At(Role.Partner).Actor.Root;
        public Transform Keeper => drills[human].At(Role.Keeper).Actor.Root;
        public Transform OpponentSwimmer => drills[1-human].At(Role.Swimmer).Actor.Root;
        internal Transform ReservePair(int side) => reserveDrills[side]?.At(Role.Passer).Actor.Root;
        public Vector3 ShotPoint => drills[human].Shot?.Point ?? Keeper.position;
        public bool ShotInFlight => drills[human].Shot?.State==Motion.Air;
        public bool ShowingSave => Elapsed-drills[human].LastSave<.44f;
        public Vector3 Observe(int side) => drills[side].Shot?.Point ?? drills[side].At(Role.Shooter).Actor.Root.position;
        GoalMouth recentGoal;
        PracticeBall recentGoalBall;
        float showGoalUntil;

        public static PrematchWarmup Create(PrematchCast cast,PrototypeMatch match,BallController source,int count,int seed,
            PrematchReserveSwimmers reserves)
        {
            if(cast.Aquatic==null || source==null) return null;
            var mesh=source.transform.Find("Visual")?.GetComponent<MeshFilter>();
            if(mesh==null || mesh.sharedMesh==null || !mesh.TryGetComponent<MeshRenderer>(out var renderer)) return null;
            return new PrematchWarmup(cast,match,source,mesh,renderer,Mathf.Clamp(count,3,6),seed,reserves);
        }

        PrematchWarmup(PrematchCast cast,PrototypeMatch match,BallController source,MeshFilter mesh,MeshRenderer renderer,
            int count,int seed, PrematchReserveSwimmers reserves)
        {
            aquatic=cast.Aquatic;
            field=aquatic.Venue;
            radius=source.Radius;
            water=aquatic.Waterline;
            surface=source.SurfaceHeight;
            human=(int)match.Selection.HumanTeam;
            rack=new GameObject("Prematch practice balls").transform;
            rack.SetParent(cast.PresentationRoot,false);
            Vector3 scale=mesh.transform.lossyScale;
            Vector3 meshCentre=mesh.sharedMesh.bounds.center;
            var materials=renderer.sharedMaterials;
            for(int side=0;side<drills.Length;side++)
            {
                var team=drills[side]=new TeamDrill
                {
                    Side=side, Goal=match.Team((PrototypeTeam)side).DefendedGoal, Offset=side*.64f,
                    Players=new Player[7],Balls=new PracticeBall[count]
                };
                var actors=new System.Collections.Generic.List<Athlete>(cast.StartingLine((PrototypeTeam)side));
                var keeper=cast.Goalkeeper((PrototypeTeam)side);
                actors.Remove(keeper);
                for(int i=0;i<team.Players.Length;i++)
                {
                    var role=(Role)i;
                    float x=role switch {Role.Passer=>-2.6f,Role.Partner=>1.05f,Role.Shooter=>-1.65f,
                        Role.SecondShooter=>2.05f,Role.Retriever=>4.75f,Role.Swimmer=>-5.6f,_=>0f};
                    float depth=role switch {Role.Passer=>3.8f,Role.Partner=>4.35f,Role.Shooter=>7.25f,
                        Role.SecondShooter=>7.5f,Role.Retriever=>6.95f,Role.Swimmer=>9.8f,_=>field.FieldHalfLength-.93f};
                    var point=Point(team,x,depth);
                    Athlete actor=keeper;
                    if(role!=Role.Keeper)
                    {
                        int nearest=0;
                        float best=float.PositiveInfinity;
                        for(int j=0;j<actors.Count;j++)
                        {
                            int index=(j+seed%actors.Count)%actors.Count;
                            float travel=(actors[index].Root.position-point).sqrMagnitude;
                            if(travel<best){best=travel;nearest=index;}
                        }
                        actor=actors[nearest];
                        actors.RemoveAt(nearest);
                    }
                    team.Players[i]=new Player{Actor=actor,Role=role,Station=point,Facing=actor.Root.forward};
                }
                for(int i=0;i<count;i++)
                {
                    var visual = CreateBallVisual("Practice ball " + (side * count + i + 1));
                    var reserve=i switch {0=>team.At(Role.Passer),1=>team.At(Role.Shooter),2=>team.At(Role.SecondShooter),_=>team.At(Role.Retriever)};
                    Vector3 point=i<4 ? reserve.Station+Direction(team,reserve)*.53f : Point(team,5.35f,5.65f+(i-4)*1.6f);
                    point.y=surface;
                    team.Balls[i]=new PracticeBall{Visual=visual,Point=point,Reserved=reserve,
                        RecoverAt=i>=3?7.0f+(i-3)*3.4f:1.55f+team.Offset,Velocity=field.Across*((i%2==0?1f:-1f)*.04f)};
                    visual.position=point;
                }
                if (reserves == null || !reserves.TryGetPair(side, out var passer, out var receiver)) continue;
                var reserveTeam = new TeamDrill { Side = side, BehindGoal = true, Offset = side * .8f,
                    Players = new Player[2], Balls = new PracticeBall[1] };
                var a = field.ReserveStation(side, 1, water);
                var b = field.ReserveStation(side, 2, water);
                reserveTeam.Players[0] = new Player { Actor = passer, Role = Role.Passer, Station = a, Facing = (b - a).normalized };
                reserveTeam.Players[1] = new Player { Actor = receiver, Role = Role.Partner, Station = b, Facing = (a - b).normalized };
                var root = CreateBallVisual("Reserve practice ball " + side);
                Vector3 servePoint = a + reserveTeam.Players[0].Facing * .44f;
                servePoint.y = surface;
                root.position = servePoint;
                reserveTeam.Balls[0] = new PracticeBall { Visual = root, Point = servePoint,
                    Reserved = reserveTeam.Players[0], RecoverAt = .8f + reserveTeam.Offset };
                reserveDrills[side] = reserveTeam;
                ActiveBalls++;
            }
            ActiveBalls+=count*2;

            Transform CreateBallVisual(string name)
            {
                var visual = new GameObject(name).transform;
                visual.SetParent(rack, false);
                var model = new GameObject("Shared competition ball mesh").transform;
                model.SetParent(visual, false);
                model.localScale = scale;
                model.localPosition = -Vector3.Scale(meshCentre, scale);
                model.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                model.gameObject.AddComponent<MeshRenderer>().sharedMaterials = materials;
                return visual;
            }
        }

        Vector3 Point(TeamDrill team,float x,float depth) => field.FieldPoint(team.Side,
            team.BehindGoal ? Mathf.Clamp(x, -field.FieldHalfWidth + .8f, -2.65f) :
                Mathf.Clamp(x,-field.FieldHalfWidth+.8f,field.FieldHalfWidth-.8f),
            team.BehindGoal ? Mathf.Clamp(depth, field.FieldHalfLength + .56f, field.ShortWall(team.Side) - .33f) :
                Mathf.Clamp(depth,1.1f,field.FieldHalfLength-.8f),water);
        Vector3 Direction(TeamDrill team,Player p)
        {
            Vector3 target=p.Role switch {Role.Passer=>team.At(Role.Partner).Station,Role.Partner=>team.At(Role.Passer).Station,
                Role.Shooter or Role.SecondShooter=>team.Goal.transform.position,
                Role.Retriever=>p.Station-field.Across*2f,_=>p.Station-field.Along*field.Half[team.Side]*3f};
            return Flat(target-p.Station).normalized;
        }

        public void Sample(float time,float timeline,float delta, bool reservesDeparting)
        {
            Elapsed=time;
            Shooter=null;
            foreach(var team in drills)
            {
                foreach(var player in team.Players) Pose(team,player,timeline,delta);
                foreach(var ball in team.Balls) Step(team,ball,delta);
            }
            foreach (var team in reserveDrills)
            {
                if (team == null) continue;
                if (reservesDeparting)
                {
                    var ball = team.Balls[0].Visual.gameObject;
                    if (ball.activeSelf) { ball.SetActive(false); ActiveBalls--; }
                    continue;
                }
                foreach (var player in team.Players) Pose(team, player, timeline, delta);
                Step(team, team.Balls[0], delta);
            }
        }

        void Pose(TeamDrill team,Player p,float timeline,float dt)
        {
            var actor=p.Actor;
            var point=actor.Root.position;
            var desired=p.Station;
            Vector3 facing=Direction(team,p);
            var held=p.Held;
            var flight=p.Incoming;
            PracticeBall offered=null;
            if(held==null && flight==null)
            {
                foreach(var ball in team.Balls)
                {
                    if(ball.State!=Motion.Water || ball.Reserved!=p || Elapsed<ball.RecoverAt) continue;
                    offered=ball;
                    break;
                }
            }
            if(offered!=null && p.Arrived)
            {
                var toward=Flat(offered.Point-point);
                if(toward.sqrMagnitude>.02f) facing=toward.normalized;
                desired=offered.Point-facing*.43f-field.Across*.10f;
            }
            if(p.Role==Role.Swimmer)
            {
                float repeat=Mathf.Repeat((Elapsed-1f)/8.1f,1f);
                float course=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.08f,.45f,repeat))-
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(.62f,.94f,repeat));
                desired-=field.Along*field.Half[team.Side]*(course*2.6f);
                facing=repeat<.58f ? -field.Along*field.Half[team.Side] : field.Along*field.Half[team.Side];
            }
            var shot=team.Shot;
            bool blocking=p.Role==Role.Keeper && shot?.State==Motion.Air;
            Vector3 blockPoint=default;
            if(blocking)
            {
                Vector3 front=-field.Along*field.Half[team.Side];
                float into=Vector3.Dot(shot.Velocity,-front);
                float eta=into>.1f?Vector3.Dot(p.Station-shot.Point,-front)/into:0f;
                blockPoint=BallTrajectory.Position(shot.Point,shot.Velocity,Mathf.Clamp(eta-.03f,0f,.36f),true);
                desired+=field.Across*Mathf.Clamp(field.FieldLocal(blockPoint,team.Side).x,-.58f,.58f);
                facing=front;
                blocking=eta<.32f;
            }

            var motion=Flat(desired-point);
            float distance=motion.magnitude;
            if(distance<.26f) p.Arrived=true;
            float speed=blocking?1.95f:p.Arrived?1.29f:2.05f;
            point+=Vector3.ClampMagnitude(motion,speed*dt);
            float tread=held!=null || blocking || flight!=null ? 1f : Mathf.InverseLerp(1.23f,.22f,distance);
            p.Facing=Vector3.RotateTowards(p.Facing,Vector3.Slerp(motion.sqrMagnitude>.003f?motion.normalized:facing,facing,tread),dt*4.8f,0f);
            if(p.Facing.sqrMagnitude<.1f) p.Facing=facing;
            p.ReadyForPass=p.Arrived && distance<.48f && held==null && flight==null && offered==null &&
                Vector3.Dot(p.Facing,facing)>.86f;
            float load=p.LoadAt<0f ? 0f : Elapsed-p.LoadAt;
            float recovery=Elapsed-p.LastRelease;
            float follow=recovery>0f && recovery<.38f ? recovery/.38f : 0f;
            if(tread>.98f) aquatic.TreadPose(actor,point,p.Facing,timeline,blocking?.21f:load>0f?.25f*Mathf.Sin(Mathf.PI*Mathf.Clamp01(load/.87f)):0f);
            else aquatic.SwimPose(actor,point,p.Facing,timeline,tread);

            var arm=actor.PracticePose;
            if(arm == null || !arm.Ready) return;
            if(blocking)
            {
                arm.Keeper(p.Facing,shot.Point,blockPoint,1f,.88f,true,shot.Velocity,radius,surface,Elapsed,true);
                return;
            }
            if(flight?.State==Motion.Air)
            {
                var catchPoint=BallTrajectory.Position(flight.Point,flight.Velocity,.042f,true);
                float reach=Mathf.InverseLerp(1.45f,.58f,Flat(flight.Point-point).magnitude);
                arm.Receive(radius,p.Facing,flight.Velocity,catchPoint,flight.Point,.95f,reach);
                return;
            }
            if(offered!=null && p.Arrived && (Flat(offered.Point-point)).sqrMagnitude<.98f)
            {
                arm.Receive(radius,p.Facing,-p.Facing,offered.Point,offered.Point,1f,1f);
                return;
            }
            if(held==null && follow<=0f) return;
            bool shooter=p.Role is Role.Shooter or Role.SecondShooter;
            var release=shooter?ThrowMotion.QuickShot:ThrowMotion.CompactPass;
            if(held!=null && p.Role==Role.Keeper)
                facing=Flat(team.At(Role.Passer).Actor.Root.position-actor.Root.position).normalized;
            var receiver=team.At(p.Role==Role.Passer ? Role.Partner : Role.Passer);
            bool passReady=(p.Role is Role.Passer or Role.Partner or Role.Retriever or Role.Keeper) && receiver.ReadyForPass &&
                Elapsed>3.75f+team.Offset && Elapsed-p.LastRelease>2.1f;
            bool shotReady=shooter && Elapsed>(p.Role==Role.Shooter?7.15f:13.0f)+team.Offset &&
                Elapsed>team.NextShot && team.Shot==null;
            if(held!=null && p.LoadAt<0f && (passReady || shotReady)) p.LoadAt=Elapsed;
            if(p.LoadAt>=0f && team.Side==human && shooter) Shooter=actor.Root;
            float drive=p.LoadAt<0f?0f:Mathf.InverseLerp(.28f,.75f,load);
            arm.Apply(radius,surface,p.Facing,facing,Mathf.Clamp01(load/.25f),1f,default,
                drive>0f||follow>0f?release:ThrowMotion.None,drive,follow,readyCarry:1f);
            if(held!=null)
            {
                held.Point=arm.Grip(radius);
                if(load>=.75f)
                {
                    if(shooter || receiver.ReadyForPass) Release(team,p,held,shooter);
                    else p.LoadAt=-1f;
                }
            }
        }

        void Release(TeamDrill team,Player p,PracticeBall ball,bool shooting)
        {
            p.Held=null;
            p.LoadAt=-1f;
            p.LastRelease=Elapsed;
            ball.Owner=null;
            ball.Reserved=null;
            ball.State=Motion.Air;
            ball.Shot=shooting;
            Vector3 target;
            if(shooting)
            {
                bool first=p.Role==Role.Shooter;
                target=team.Goal.transform.TransformPoint(new Vector3(first?.16f:1.25f,first?.58f:.68f,.08f));
                team.Shot=ball;
                team.NextShot=Elapsed+2.3f;
                Shots++;
            }
            else
            {
                var receiver=team.At(p.Role==Role.Passer?Role.Partner:Role.Passer);
                target=receiver.Actor.Root.position+receiver.Facing*.43f+receiver.Actor.Root.right*.17f;
                target.y=surface+.40f;
                ball.Receiver=receiver.Held==null?receiver:null;
                if(ball.Receiver!=null) ball.Receiver.Incoming=ball;
                Passes++;
                if (team.BehindGoal) ReservePasses++;
            }
            float pace=shooting?(p.Role==Role.Shooter?(team.Side==human?9f:7.1f):13.8f):6.15f;
            float travel=Vector3.Distance(ball.Point,target)/pace;
            ball.Velocity=BallTrajectory.Velocity(ball.Point,target,Mathf.Max(.22f,travel));
        }

        void Step(TeamDrill team,PracticeBall ball,float dt)
        {
            Vector3 previous=ball.Point;
            if(ball.State==Motion.Air)
            {
                ball.Point=BallTrajectory.Position(previous,ball.Velocity,dt,true);
                ball.Velocity+=Physics.gravity*dt;
                if(ball.Receiver!=null && HandContact(ball.Receiver,previous,ball.Point,false) && ball.Receiver.Held==null)
                {
                    Acquire(ball,ball.Receiver);
                    Catches++;
                    if (team.BehindGoal) ReserveCatches++;
                }
                else if(ball.Shot && HandContact(team.At(Role.Keeper),previous,ball.Point,true) &&
                    Vector3.Dot(ball.Velocity,field.Along*field.Half[team.Side])>0f)
                {
                    var keeper=team.At(Role.Keeper);
                    if(ball.Velocity.magnitude<8.15f && keeper.Held==null)
                    {
                        Acquire(ball,keeper);
                        KeeperCatches++;
                    }
                    else ball.Velocity=-field.Along*field.Half[team.Side]*2.7f+field.Across*1.55f+Vector3.up*.66f;
                    ball.Shot=false;
                    team.LastSave=Elapsed;
                    team.Shot=null;
                    Saves++;
                }
                else if(ball.Shot && team.Goal.TryGetCrossing(previous,ball.Point,radius,out var crossing))
                {
                    ball.State=Motion.Goal;
                    ball.Point=crossing;
                    ball.Velocity*=.22f;
                    team.Shot=null;
                    recentGoal=team.Goal;
                    recentGoalBall=ball;
                    showGoalUntil=Elapsed+.88f;
                    Goals++;
                }
                else if(ball.Shot && FrameContact(team.Goal,previous,ball.Point))
                {
                    ball.Point=previous;
                    ball.Velocity=Vector3.Reflect(ball.Velocity,team.Goal.transform.forward)*.43f;
                    ball.Shot=false;
                    team.Shot=null;
                    Frames++;
                }
                if(ball.State==Motion.Air && ball.Point.y<=surface)
                {
                    if(team.Shot==ball) team.Shot=null;
                    aquatic.Effects?.EmitCeremonyEntry(ball.Point,ball.Velocity,.23f);
                    ball.Point.y=surface;
                    ball.Velocity=Flat(ball.Velocity)*.27f;
                    DropForRecovery(team,ball);
                }
            }
            else if(ball.State==Motion.Goal)
            {
                ball.Velocity=Flat(ball.Velocity)*Mathf.Exp(-dt*5.4f);
                ball.Point+=ball.Velocity*dt;
                ball.Point.y=Mathf.MoveTowards(ball.Point.y,surface,dt*.85f);
            }
            else if(ball.State==Motion.Water)
            {
                ball.Point+=ball.Velocity*dt;
                var local=field.FieldLocal(ball.Point,team.Side);
                ball.Point=Point(team,local.x,local.y);
                ball.Point.y=surface+.017f*Mathf.Sin(Elapsed*4.8f+local.x);
                ball.Velocity*=Mathf.Exp(-dt*1.8f);
                if(ball.Reserved!=null && ball.Reserved.Held==null && Elapsed>=ball.RecoverAt &&
                    HandContact(ball.Reserved,previous,ball.Point,false))
                {
                    if(ball.Recoverable) Recoveries++;
                    Acquire(ball,ball.Reserved);
                    Collections++;
                }
            }
            ball.Visual.position=ball.Point;
            if(ball.State!=Motion.Held)
                ball.Visual.Rotate(Vector3.Cross(Vector3.up,ball.Velocity),Mathf.Min(840f,ball.Velocity.magnitude*390f)*dt,Space.World);
        }

        bool HandContact(Player player,Vector3 from,Vector3 to,bool keeper)
        {
            var hands=player.Actor.PracticePose;
            if(hands == null) return false;
            if(keeper && hands.TryKeeperPalms(out var left,out var right))
                return Sweep(from,to,left,radius+.094f) || Sweep(from,to,right,radius+.094f);
            return hands.Ready && Sweep(from,to,hands.PalmPosition,radius+.066f);
        }

        static bool Sweep(Vector3 from,Vector3 to,Vector3 palm,float reach)
        {
            var segment=to-from;
            float t=Mathf.Clamp01(Vector3.Dot(palm-from,segment)/Mathf.Max(.00001f,segment.sqrMagnitude));
            return (from+segment*t-palm).sqrMagnitude<=reach*reach;
        }

        bool FrameContact(GoalMouth goal,Vector3 from,Vector3 to)
        {
            var a=goal.transform.InverseTransformPoint(from);
            var b=goal.transform.InverseTransformPoint(to);
            if(a.z>=0f || b.z<0f) return false;
            var p=Vector3.Lerp(a,b,Mathf.InverseLerp(a.z,b.z,0f));
            float edge=goal.Width*.5f;
            float gap=goal.PostThickness*.5f+radius;
            return p.y>=0f && (Mathf.Abs(Mathf.Abs(p.x)-edge)<gap && p.y<goal.Height+gap ||
                Mathf.Abs(p.x)<edge+gap && Mathf.Abs(p.y-goal.Height)<gap);
        }

        static void Acquire(PracticeBall ball,Player owner)
        {
            ClearReceiver(ball);
            ball.Owner=owner;
            ball.Reserved=null;
            ball.State=Motion.Held;
            ball.Velocity=Vector3.zero;
            owner.Held=ball;
        }

        void DropForRecovery(TeamDrill team,PracticeBall ball)
        {
            var receiver=ball.Receiver;
            ClearReceiver(ball);
            ball.State=Motion.Water;
            ball.Recoverable=true;
            ball.RecoverAt=Elapsed+.45f;
            var reserved=receiver!=null && receiver.Held==null ? receiver : team.At(team.BehindGoal ? Role.Passer : Role.Retriever);
            foreach(var other in team.Balls)
                if(other!=ball && other.Reserved==reserved) return;
            ball.Reserved=reserved.Held==null?reserved:null;
        }

        static void ClearReceiver(PracticeBall ball)
        {
            if(ball.Receiver!=null && ball.Receiver.Incoming==ball) ball.Receiver.Incoming=null;
            ball.Receiver=null;
        }

        public void SetView(string shot) => View=shot;
        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v,Vector3.up);

        public void Dispose()
        {
            ActiveBalls=0;
            if(rack!=null)
            {
                rack.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(rack.gameObject);
            }
            foreach(var team in drills)
            {
                foreach(var ball in team.Balls){ball.Owner=null;ball.Reserved=null;ClearReceiver(ball);}
                foreach(var player in team.Players){player.Held=null;player.Incoming=null;player.Actor.ResetPracticeFingers();}
            }
        }
    }
    // The drill balls and match roster have no references to these swimmers.
    internal sealed class PrematchReserveSwimmers : IDisposable
    {
        sealed class Lane
        {
            internal Athlete Actor;
            internal int Side, Index;
            internal Vector3 Position, Facing;
            internal float NextPose;
        }

        readonly System.Collections.Generic.List<Lane> lanes = new(16);
        readonly PrematchAquatic aquatic;
        readonly PrematchFacilityRoute field;
        readonly Transform group;
        readonly GamePreferences preferences;
        public int Count => lanes.Count;

        internal PrematchReserveSwimmers(PrematchCast cast, WaterVisuals.PoolsideReserveBenches seats)
        {
            aquatic=cast.Aquatic;
            field=aquatic.Venue;
            preferences=UnityEngine.Object.FindAnyObjectByType<GamePreferences>();
            group=new GameObject("Prematch reserve swimmers").transform;
            group.SetParent(cast.PresentationRoot,false);
            try
            {
                for(int side=0;side<2;side++)
                {
                    var team=(PrototypeTeam)side;
                    var members=seats.ResolvePrematchMembers(team);
                    var keeper=cast.Goalkeeper(team).Identity;
                    var starter=cast.StartingLine(team).First(a=>a.Identity.IsFieldPlayer).Identity;
                    foreach(var member in members)
                    {
                        int index=lanes.Count(l=>l.Side==side);
                        var point=Station(side,index);
                        var actor=new Athlete(member.Goalkeeper ? keeper : starter,group,group,point,false,null,true,
                            member.CapNumber,member);
                        actor.Root.name=member.MatchAthleteId;
                        var direction=-field.Along*field.Half[side];
                        lanes.Add(new Lane{Actor=actor,Side=side,Index=index,Position=point,Facing=direction});
                    }
                }
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        internal void PrepareEntry()
        {
            for(int side=0;side<2;side++)
            {
                int team=side;
                aquatic.StageReserveEntries(side,lanes.Where(l=>l.Side==team).Select(l=>l.Actor).ToArray());
            }
        }

        internal void BeginWarmup()
        {
            foreach(var lane in lanes)
            {
                lane.Position=lane.Actor.Root.position;
                lane.Position.y=aquatic.Waterline;
                lane.Facing=lane.Actor.Root.forward;
            }
        }

        Vector3 Station(int side,int index)
        {
            return field.ReserveStation(side, index, aquatic.Waterline);
        }

        internal bool TryGetPair(int side, out Athlete passer, out Athlete receiver)
        {
            passer = lanes.Find(lane => lane.Side == side && lane.Index == 1)?.Actor;
            receiver = lanes.Find(lane => lane.Side == side && lane.Index == 2)?.Actor;
            return passer != null && receiver != null;
        }

        internal void Sample(float timeline,float dt,float departing)
        {
            float interval=preferences!=null && preferences.Graphics==MatchGraphicsQuality.Low ? 1f/25f : 0f;
            foreach(var lane in lanes)
            {
                int side=lane.Side, index=lane.Index;
                bool pair = index is 1 or 2;
                if (pair && departing <= 0f)
                {
                    lane.Position = lane.Actor.Root.position;
                    lane.Position.y = aquatic.Waterline;
                    lane.Facing = lane.Actor.Root.forward;
                    continue;
                }
                var target=Station(side,index);
                var along=field.Along*field.Half[side];
                bool laneDrill=index is 0 or 7;
                // Short crawl efforts run parallel to the rope with room to turn.
                float repeat=Mathf.Repeat(timeline*.19f+index*.31f+side*.13f,1f);
                float stride=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.16f,.43f,repeat))-
                    Mathf.SmoothStep(0,1,Mathf.InverseLerp(.64f,.91f,repeat));
                if(laneDrill) target += field.Across * ((index == 0 ? -1f : 1f) * stride * .90f * (1f-departing));
                var outward=along;
                target+=outward*(departing*(field.ShortWall(side)-field.FieldLocal(target, side).y-.29f));
                var motion=target-lane.Position;
                lane.Position=Vector3.MoveTowards(lane.Position,target,dt*1.47f);
                var facing=departing>.15f ? outward : -along;
                if(motion.sqrMagnitude>.11f) facing=motion.normalized;
                lane.Facing=Vector3.RotateTowards(lane.Facing,facing,dt*3.4f,0f);
                if(timeline>=lane.NextPose)
                {
                    float tread=(1f-departing)*Mathf.InverseLerp(.66f,.12f,motion.magnitude);
                    if (!laneDrill && departing <= 0f && tread > .96f)
                    {
                        float phase = Mathf.Repeat(timeline * .22f + index * .27f + side * .13f, 1f);
                        float lift = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(.22f, .42f, phase)) * .18f;
                        aquatic.TreadPose(lane.Actor, lane.Position, lane.Facing, timeline, lift);
                    }
                    else aquatic.SwimPose(lane.Actor,lane.Position,lane.Facing,timeline+index*.17f,tread);
                    lane.Actor.EvaluateDeformation();
                    lane.NextPose=timeline+interval;
                }
                else
                {
                    var root=lane.Actor.Root;
                    root.SetPositionAndRotation(new Vector3(lane.Position.x,root.position.y,lane.Position.z),
                        Quaternion.LookRotation(lane.Facing));
                }
            }
        }

        public void Dispose()
        {
            group.gameObject.SetActive(false);
            foreach(var lane in lanes) lane.Actor.Dispose();
            lanes.Clear();
            UnityEngine.Object.Destroy(group.gameObject);
        }
    }
}


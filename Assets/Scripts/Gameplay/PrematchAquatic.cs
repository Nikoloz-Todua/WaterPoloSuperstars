using System;
using System.Linq;
using UnityEngine;
using ToduStudios.WaterPolo.WaterVisuals;
using Athlete = ToduStudios.WaterPolo.PrematchCast.Athlete;

namespace ToduStudios.WaterPolo
{
    internal sealed class PrematchAquatic
    {
        sealed class Lane
        {
            public Athlete Athlete;
            public AquaticEntryTrajectory Route;
            public float Delay;
            public Vector3 Lip;
            public Vector3 Departure, ApproachStart, ApproachEnd;
            public Vector3 SwimStart, SwimTarget, PreviousSole, Impact, SurfacePoint;
            public float SwimSeconds, Bend, StrokePeriod;
            public float TakeoffSupport;
            public bool TurnsBack, Reserve;
            public bool HadSole, Splashed, Bubbles, Surfaced;
        }

        readonly Lane[][] lanes=new Lane[2][];
        readonly PoolBounds pool;
        readonly WaterInteractionEffects effects;
        readonly AnimationClip freestyle, eggbeater;
        public PrematchFacilityRoute Venue {get;}
        readonly PrematchPairedInteractions procession;
        readonly int human;
        readonly float[] approachSeconds=new float[2];
        readonly float entryDeck, entryDepth;
        readonly Lane[][] reserveLanes={Array.Empty<Lane>(),Array.Empty<Lane>()};
        public int ReserveContacts { get; private set; }
        public float EntryReadyAt { get; private set; } = 7.05f;
        const float DeckPace=1.62f;
        public const float TravelCut=1.12f;
        bool ComingFromProcession => procession?.ProcessionStarted==true;
        public float TransitSeconds => Mathf.Max(EntryStart(0),EntryStart(1));
        public float EntryStart(int side) => ComingFromProcession ? TravelCut+approachSeconds[side] : 0f;
        public float EntryElapsed(float elapsed,int side) => elapsed-EntryStart(side);
        public Transform OpponentFocus => lanes[1-human][0].Athlete.Root;
        public Vector3 Heading(int side) => Venue.Inward[side];
        public float Waterline => pool.Waterline;
        public WaterInteractionEffects Effects => effects;

        public void SwimPose(Athlete actor,Vector3 position,Vector3 facing,float time,float tread)
        {
            float phase=Mathf.Repeat(time*(.69f+.04f*(actor.Cap%4)),1f);
            position.y=pool.Waterline-Mathf.Lerp(1.02f,1.39f,tread);
            actor.Action(freestyle,phase,1f,true,eggbeater,Mathf.Repeat(time*.82f+actor.Cap*.119f,1f),tread);
            actor.Pose(position,facing,time,0,0,true);
            if(tread<.999f) actor.ApplyFreestyle(1f-tread,phase,tread<.12f);
        }

        public void TreadPose(Athlete actor,Vector3 position,Vector3 facing,float time,float rise)
        {
            position.y=pool.Waterline-1.39f+rise;
            actor.Action(eggbeater,Mathf.Repeat(time*.82f+actor.Cap*.119f,1f),1f,true);
            actor.Pose(position,facing,time,0,0,true);
        }
        public int SideContacts(int side)
        {
            int count=0;
            foreach(var lane in lanes[side]) if(lane.Splashed) count++;
            return count;
        }
        readonly Athlete feature;
        bool boostSent, settleSent;
        static readonly AnimationClip entry=DeckMotion.LoadClip("CeremonialMotion/WPS_Aquatic_Entry");
        static readonly AnimationClip thrust=DeckMotion.LoadClip("CeremonialMotion/WPS_Aquatic_VerticalThrust");
        public static bool Ready => entry!=null && thrust!=null;
        public Transform Focus => feature.Root;
        public AquaticTransitionPhase FocusPhase {get;private set;}
        public int EntryContacts {get;private set;}
        public Vector3 LastContact {get;private set;}
        public bool FocusEntryContact {get;private set;}

        public PrematchAquatic(Athlete[][] teams,PrototypeTeam human,PoolBounds pool,WaterInteractionEffects effects,
            AnimationClip freestyle,AnimationClip eggbeater,float deck,float depth,
            PrematchFacilityRoute venue,PrematchPairedInteractions procession)
        {
            this.pool=pool; this.effects=effects; this.freestyle=freestyle; this.eggbeater=eggbeater;
            this.procession=procession;
            entryDeck=deck;
            entryDepth=depth;
            this.human=(int)human;
            Venue=venue;
            for(int side=0;side<2;side++)
            {
                int count=teams[side].Length;
                lanes[side]=new Lane[count];
                // Fill the deep end of the half with the keeper's lane beside the goal.
                var lineup=teams[side].Reverse().OrderBy(a=>a.Identity.IsFieldPlayer?0:1).ToArray();
                float launchDelay=Venue.Half[side]>0f?.14f:0f;
                for(int i=0;i<count;i++)
                {
                    var athlete=lineup[i];
                    int departureRank=count-1-Array.IndexOf(teams[side],athlete);
                    var lip=Venue.Lip(side,i,count,deck);
                    var inward=Venue.Inward[side];
                    var start=Venue.DeckMark(lip,side);
                    var approach=procession!=null ? Venue.ApproachStart(start,side,procession.ProcessionDirection(side)) : start;
                    approachSeconds[side]=Vector3.Distance(approach,start)/DeckPace;
                    var lane=new Lane
                    {
                        Athlete=athlete, Route=new AquaticEntryTrajectory(start,lip-inward*.315f,inward,pool.Waterline,depth,true),
                        Departure=procession?.ProcessionEnd(side,departureRank) ?? athlete.Mark,
                        ApproachStart=approach, ApproachEnd=start, Lip=lip,
                        Delay=launchDelay
                    };
                    // Slots are longitudinally separated. Vary between short
                    // and longer gaps within the existing team entry window.
                    launchDelay+=(i%6) switch {0=>.18f,1=>.12f,2=>.26f,3=>.14f,4=>.27f,_=>.19f};
                    PlanSwimming(lane,side,i);
                    lanes[side][i]=lane;
                }
            }
            feature=lanes[this.human][0].Athlete;
        }

        internal void StageReserveEntries(int side, Athlete[] team)
        {
            var wave=reserveLanes[side]=new Lane[team.Length];
            Vector3 inward = -Venue.Along * Venue.Half[side];
            float wall = Venue.ShortWall(side);
            float delay = .32f + side * .12f;
            for(int i=0;i<wave.Length;i++)
            {
                Vector3 target = Venue.ReserveStation(side, i, pool.Waterline);
                float lateral = Venue.FieldLocal(target, side).x;
                var lip = Venue.FieldPoint(side, lateral, wall, pool.DeckHeight);
                var start = lip - inward * (1.02f + (i % 3) * .18f);
                var approach = start - inward * (1.25f + (i % 2) * .4f);
                float launchTravel = wall - Venue.FieldLocal(target, side).y + .24f;
                var route = new AquaticEntryTrajectory(start, lip - inward * .16f, inward, pool.Waterline,
                    entryDepth, maximumTravel: launchTravel);
                var lane=wave[i]=new Lane
                {
                    Athlete=team[i], Reserve=true, Route=route, Lip=lip, Delay=delay,
                    ApproachStart=approach, ApproachEnd=start, SwimSeconds=1.35f,
                    StrokePeriod=1.24f+.07f*(i%4)
                };
                route.Sample(route.SwimStart,out lane.SwimStart,out _,out _);
                lane.SwimTarget = target;
                lane.SwimTarget.y = lane.SwimStart.y;
                EntryReadyAt=Mathf.Max(EntryReadyAt,delay+route.SwimStart+.2f);
                delay += i % 4 == 1 ? .36f : .15f;
            }
        }

        void PlanSwimming(Lane lane,int side,int rank)
        {
            lane.Route.Sample(lane.Route.SwimStart,out lane.SwimStart,out _,out _);
            float seed=Mathf.Repeat(lane.Athlete.Identity.CapNumber*.618f,1f);
            bool fieldPlayer=lane.Athlete.Identity.IsFieldPlayer;
            float width=fieldPlayer ? (rank%6) switch {0=>.78f,1=>.46f,2=>.91f,3=>.29f,4=>.67f,_=>.22f} : .50f;
            float dockSign=-Vector3.Dot(Heading(side),Venue.Across);
            float lateral=dockSign*Mathf.Lerp(Venue.FieldHalfWidth-.95f,.95f-Venue.FieldHalfWidth,width);
            float launchDepth=Venue.FieldLocal(lane.Lip,side).y;
            float goalDepth=Venue.FieldHalfLength-1.66f;
            float depthDelta=fieldPlayer ? (seed-.5f)*.69f : goalDepth-launchDepth;
            lane.SwimTarget=Venue.FieldPoint(side,lateral,launchDepth+depthDelta,lane.SwimStart.y);
            lane.Bend=(seed-.5f)*.95f;
            lane.TurnsBack=fieldPlayer && (rank%6==1 || rank%6==4);
            lane.SwimSeconds=Mathf.Clamp(Vector3.Distance(lane.SwimStart,lane.SwimTarget)/Mathf.Lerp(1.10f,1.53f,seed),3.8f,10.8f);
            lane.StrokePeriod=1.23f+seed*.37f;
        }

        void Swim(Lane lane,int side,float t,float timeline)
        {
            float seconds=Mathf.Max(0f,t-lane.Route.SwimStart);
            float fraction=Mathf.Clamp01(seconds/lane.SwimSeconds);
            float coast=Mathf.InverseLerp(.74f,1f,fraction);
            float advance=Mathf.Lerp(fraction,1f,coast*coast);
            Vector3 course=lane.SwimTarget-lane.SwimStart;
            Vector3 longitudinal=Venue.Along*Venue.Half[side];
            Vector3 point=Vector3.Lerp(lane.SwimStart,lane.SwimTarget,advance);
            float bow=Mathf.Sin(fraction*Mathf.PI);
            point+=longitudinal*(lane.Bend*bow*bow);
            Vector3 face=(course+longitudinal*(lane.Bend*Mathf.PI*Mathf.Sin(2f*Mathf.PI*fraction))).normalized;
            float arrived=Mathf.Max(0f,seconds-lane.SwimSeconds);
            float tread=Ease((seconds-lane.SwimSeconds+.20f)/.85f);
            if(lane.TurnsBack)
            {
                float turn=Ease(arrived/.92f);
                face=Quaternion.AngleAxis((lane.Bend>0f?180f:-180f)*turn,Vector3.up)*face;
                float returning=Mathf.Clamp01((arrived-.56f)/3.5f);
                point-=course.normalized*(2.55f*Ease(returning));
                tread*=Mathf.Max(1f-Ease((arrived-.48f)/.78f),Ease((returning-.80f)/.20f));
            }
            else
                face=Vector3.Slerp(face,-longitudinal,tread*.84f);
            float stroke=Mathf.Repeat((lane.Route.SwimStart-4.68f)/1.39f+seconds/lane.StrokePeriod,1f);
            lane.Athlete.Action(freestyle,stroke,1f,true,eggbeater,Mathf.Repeat(t*.91f,1f),tread);
            lane.Athlete.Pose(point-Vector3.up*(.37f*tread),face,timeline,0f,0f,true);
            if(tread<.999f) lane.Athlete.ApplyFreestyle(1f-tread,stroke,tread<=.015f);
        }

        public void SampleEntry(float elapsed,float timeline,float delta)
        {
            for(int side=0;side<lanes.Length;side++)
            {
                SampleWave(lanes[side],side,elapsed,timeline,delta);
                SampleWave(reserveLanes[side],side,elapsed,timeline,delta);
            }
        }

        void SampleWave(Lane[] wave,int side,float elapsed,float timeline,float delta)
        {
            foreach(var lane in wave)
            {
                var actor=lane.Athlete;
                bool travelling=ComingFromProcession && elapsed<TravelCut;
                if(lane.Reserve)
                {
                    actor.Root.gameObject.SetActive(!travelling);
                    if(travelling) continue;
                }
                if(travelling)
                {
                    Vector3 departureHeading=procession.ProcessionDirection(side);
                    actor.Pose(lane.Departure+departureHeading*(elapsed*DeckPace),departureHeading,timeline,1f,0f,true);
                    continue;
                }
                float local=EntryElapsed(elapsed,side);
                if(local<0f)
                {
                    Vector3 towardMark=lane.ApproachEnd-lane.ApproachStart;
                    float progress=1f+local/approachSeconds[side];
                    // Brake at the mark and begin rotating into the inward entry heading.
                    float turn=Ease((progress-.67f)/.33f);
                    float walked=progress+turn*(1f-progress);
                    var face=Vector3.Slerp(towardMark.normalized,lane.Route.Forward,turn);
                    actor.Pose(Vector3.Lerp(lane.ApproachStart,lane.ApproachEnd,walked),face,timeline,1f-turn*.75f,0f,true);
                    continue;
                }
                float t=local-lane.Delay;
                var phase=lane.Route.Sample(t,out var point,out float pose,out float swim);
                if(actor==feature) FocusPhase=phase;
                Vector3 heading=lane.Route.Forward;
                float stroke=Mathf.Repeat((t-4.68f)/1.39f,1f);
                if(phase==AquaticTransitionPhase.Swimming)
                {
                    Swim(lane,side,t,timeline);
                    continue;
                }
                bool grounded=phase==AquaticTransitionPhase.Approach || phase==AquaticTransitionPhase.Preparation;
                if(phase!=AquaticTransitionPhase.Approach)
                {
                    actor.Action(entry,pose,Mathf.SmoothStep(0f,1f,(t-AquaticEntryTrajectory.Approach)/.14f),
                        true,freestyle,stroke,swim);
                    actor.Pose(point,heading,timeline,0f,0f,true);
                    if (phase==AquaticTransitionPhase.Preparation)
                    {
                        float planted=Ease((t-AquaticEntryTrajectory.Approach)/.14f);
                        lane.TakeoffSupport=(lane.Lip.y-actor.EntrySole.y)*planted;
                        actor.Root.position+=Vector3.up*lane.TakeoffSupport;
                        actor.ClearTakeoff(lane.Lip,heading,planted);
                    }
                    else if (phase==AquaticTransitionPhase.Airborne)
                    {
                        float airborne=t-AquaticEntryTrajectory.Approach-AquaticEntryTrajectory.Prepare;
                        actor.Root.position+=Vector3.up*lane.TakeoffSupport*(1f-Ease(airborne/.17f));
                        actor.ClearTakeoff(lane.Lip,heading,1f);
                    }
                    if(swim>0f) actor.ApplyFreestyle(swim,stroke);
                }
                else actor.Pose(point,heading,timeline,t>0f?1f:0f,0f,true);

                Vector3 sole=actor.EntrySole;
                if (!grounded && !lane.Splashed && lane.HadSole &&
                    lane.PreviousSole.y>pool.Waterline && sole.y<=pool.Waterline && Vector3.Dot(sole-lane.Lip,lane.Route.Forward)>.025f && Venue.ContainsWater(sole))
                {
                    float crossing=Mathf.InverseLerp(lane.PreviousSole.y,sole.y,pool.Waterline);
                    Vector3 contact=Vector3.Lerp(lane.PreviousSole,sole,crossing);
                    Vector3 velocity=(sole-lane.PreviousSole)/Mathf.Max(delta,.008f);
                    lane.Splashed=true;
                    lane.Impact=contact;
                    if(actor==feature) FocusEntryContact=true;
                    if(lane.Reserve) ReserveContacts++;
                    else EntryContacts++;
                    LastContact=contact;
                    effects?.EmitCeremonyEntry(contact,velocity,
                        Mathf.Clamp(.24f+Mathf.Abs(velocity.y)*.14f,.35f,.94f));
                }
                if(lane.Splashed && !lane.Bubbles && phase==AquaticTransitionPhase.Submerged && actor.Hips.position.y<pool.Waterline-.22f)
                {
                    lane.Bubbles=true;
                    effects?.EmitCeremonyBubbles(actor.Hips.position,lane.Route.Forward);
                }
                if(lane.Splashed && !lane.Surfaced && phase==AquaticTransitionPhase.Resurfacing && actor.Head.position.y>pool.Waterline)
                {
                    lane.Surfaced=true;
                    lane.SurfacePoint=actor.Head.position;
                    effects?.EmitAthleteSurface(actor.Head.position,.30f,false);
                }
                lane.PreviousSole=sole;
                lane.HadSole=true;
                if(lane.Reserve) actor.EvaluateDeformation();
            }
        }

        public void SampleThrust(float time,float timeline)
        {
            foreach(var team in lanes)
            foreach(var lane in team)
                if(lane.Athlete!=feature) lane.Athlete.Pose(lane.Athlete.Mark,Vector3.forward,timeline,0f,0f,true);

            Vector3 point=lanes[human][0].Lip+Heading(human)*3.6f;
            ThrustPose(feature,point,Heading(human),timeline,time,Mathf.Repeat(time*.82f,1f));
            if(!boostSent && time>=.88f)
            {
                boostSent=true;
                effects?.EmitCeremonyEntry(feature.Hips.position,Vector3.up*1.3f,.48f);
            }
            if(!settleSent && time>=1.42f)
            {
                settleSent=true;
                effects?.EmitAthleteSurface(feature.Hips.position,.38f,false);
            }
        }

        public void ThrustPose(Athlete actor,Vector3 point,Vector3 facing,float timeline,float time,float treadPhase)
        {
            float load=Ease((time-.38f)/.36f), release=Ease((time-.73f)/.31f), settle=Ease((time-1.04f)/.75f);
            float amplitude=Mathf.Clamp((actor.LeftPalm.Reach+actor.RightPalm.Reach)*.43f,.34f,.49f);
            float rise=-.066f*load*(1f-release)+amplitude*release*(1f-settle);
            float strength=Ease((time-.32f)/.22f)*(1f-Ease((time-1.42f)/.43f));
            point.y=pool.Waterline-1.39f+rise;
            actor.Action(eggbeater,treadPhase,1f,true,thrust,Mathf.Clamp01((time-.38f)/1.48f),strength);
            actor.Pose(point,facing,timeline,0f,0f,true);
            actor.ApplyAquaticThrust(treadPhase, time);
        }

        static float Ease(float t)=>Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t));
    }
}

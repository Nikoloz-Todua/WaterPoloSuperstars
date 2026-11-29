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
            public Vector3[] Dry;
            public float DryLength;
            public Vector3 PreviousSole;
            public bool HadSole, Splashed, Bubbles, Surfaced;
        }

        readonly Lane[][] lanes=new Lane[2][];
        readonly PoolBounds pool;
        readonly WaterInteractionEffects effects;
        readonly AnimationClip freestyle, eggbeater;
        public PrematchFacilityRoute Venue {get;}
        readonly PrematchPairedInteractions procession;
        readonly int human;
        readonly float transit;
        public float TransitSeconds => procession?.ProcessionStarted==true ? transit : 0f;
        public float EntryElapsed(float elapsed) => elapsed-TransitSeconds;
        public Transform OpponentFocus => lanes[1-human][0].Athlete.Root;
        public Vector3 Heading(int side) => Venue.Inward[side];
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
            this.human=(int)human;
            Venue=venue;
            feature=teams[(int)human][teams[(int)human].Length-1];
            float longest=0f;
            for(int side=0;side<2;side++)
            {
                int count=teams[side].Length;
                lanes[side]=new Lane[count];
                for(int i=0;i<count;i++)
                {
                    var athlete=teams[side][count-1-i];
                    var lip=Venue.Lip(side,i,count,deck);
                    var inward=Venue.Inward[side];
                    var dry=procession!=null ? Venue.Transit(procession.ProcessionEnd(side,i),
                        procession.ProcessionEnd(side,0),lip,side,procession.ProcessionDirection(side)) : null;
                    float length=0f;
                    if(dry!=null) for(int j=1;j<dry.Length;j++) length+=Vector3.Distance(dry[j-1],dry[j]);
                    longest=Mathf.Max(longest,length);
                    var start=dry!=null ? dry[dry.Length-1] : lip-inward*1.1f;
                    lanes[side][i]=new Lane
                    {
                        Athlete=athlete, Route=new AquaticEntryTrajectory(start,lip-inward*.315f,inward,pool.Waterline,depth),
                        Dry=dry, DryLength=length, Lip=lip,
                        Delay=(side==(int)human?0f:.14f)+i*.175f+(i%2)*.07f
                    };
                }
            }
            transit=longest/1.92f+.45f;
        }

        static Vector3 DryPoint(Lane lane,float distance)
        {
            for(int i=1;i<lane.Dry.Length;i++)
            {
                float span=Vector3.Distance(lane.Dry[i-1],lane.Dry[i]);
                if(distance<span) return Vector3.Lerp(lane.Dry[i-1],lane.Dry[i],distance/span);
                distance-=span;
            }
            return lane.Dry[lane.Dry.Length-1];
        }
        public void SampleEntry(float elapsed,float timeline,float delta)
        {
            for(int side=0;side<lanes.Length;side++)
            foreach(var lane in lanes[side])
            {
                var actor=lane.Athlete;
                if(elapsed<TransitSeconds)
                {
                    float step=elapsed*1.92f;
                    if(lane.DryLength-step<.70f)
                    {
                        float blend=Mathf.Clamp01((step-lane.DryLength+.70f)/1.4f);
                        step=lane.DryLength-.70f*(1f-blend)*(1f-blend);
                    }
                    var feet=DryPoint(lane,step);
                    var ahead=DryPoint(lane,step+.42f)-DryPoint(lane,step-.22f);
                    var facing=Vector3.ProjectOnPlane(ahead,Vector3.up);
                    if(facing.sqrMagnitude<.001f) facing=lane.Route.Forward;
                    float stride=Mathf.SmoothStep(0f,1f,(lane.DryLength-step)/.66f);
                    actor.Pose(feet,facing,timeline,stride,0f,true);
                    continue;
                }
                float t=EntryElapsed(elapsed)-lane.Delay;
                var phase=lane.Route.Sample(t,out var point,out float pose,out float swim);
                if(actor==feature) FocusPhase=phase;
                Vector3 heading=lane.Route.Forward;
                float stroke=Mathf.Repeat((t-4.68f)/1.39f,1f);
                if(phase==AquaticTransitionPhase.Swimming)
                {
                    // Phase offsets and speed changes stay within each actor's spaced strip.
                    float swimTime=Mathf.Max(0f,t-5.62f);
                    float seed=Mathf.Repeat(actor.Identity.CapNumber*.618f,1f);
                    lane.Route.Sample(5.62f,out var start,out _,out _);
                    float easeOut=5.8f+seed;
                    float tread=seed>.57f ? Ease((swimTime-easeOut)/1.25f) : 0f;
                    float slow=seed>.57f?Mathf.Clamp(swimTime-easeOut,0f,1.25f):0f;
                    float travelTime=seed>.57f?Mathf.Min(swimTime,easeOut)+slow-slow*slow/2.5f:swimTime;
                    float speed=1.02f+seed*.45f;
                    float distance=speed*travelTime;
                    float signed=(seed>.5f?1f:-1f);
                    Vector3 across=Venue.Along*signed;
                    float bend=.25f*Mathf.Sin(travelTime*.69f)*Ease(travelTime);
                    point=start+heading*distance+across*bend;
                    var facing=heading+across*(.1725f*Mathf.Cos(travelTime*.69f)/speed);
                    heading=Vector3.Slerp(facing,across,tread*.68f);
                    stroke=Mathf.Repeat((5.62f-4.68f)/1.39f+swimTime/(1.20f+seed*.42f),1f);
                    if(tread>.01f)
                    {
                        point-=Vector3.up*(.37f*tread);
                        actor.Action(freestyle,stroke,1f,true,
                            eggbeater,Mathf.Repeat(t*.91f,1f),tread);
                        actor.Pose(point,heading,timeline,0f,0f,true);
                        continue;
                    }
                }
                bool grounded=phase==AquaticTransitionPhase.Approach || phase==AquaticTransitionPhase.Preparation;
                if(phase!=AquaticTransitionPhase.Approach)
                {
                    actor.Action(entry,pose,Mathf.SmoothStep(0f,1f,(t-AquaticEntryTrajectory.Approach)/.14f),
                        true,freestyle,stroke,swim);
                    actor.Pose(point,heading,timeline,0f,0f,true);
                    if(swim>0f) actor.ApplyFreestyle(swim,stroke);
                }
                else actor.Pose(point,heading,timeline,t>0f?1f:0f,0f,true);

                Vector3 sole=Sole(actor);
                if (!grounded && !lane.Splashed && lane.HadSole &&
                    lane.PreviousSole.y>pool.Waterline && sole.y<=pool.Waterline && Vector3.Dot(sole-lane.Lip,lane.Route.Forward)>.025f && Venue.Contains(sole,side))
                {
                    float crossing=Mathf.InverseLerp(lane.PreviousSole.y,sole.y,pool.Waterline);
                    Vector3 contact=Vector3.Lerp(lane.PreviousSole,sole,crossing);
                    Vector3 velocity=(sole-lane.PreviousSole)/Mathf.Max(delta,.008f);
                    lane.Splashed=true;
                    if(actor==feature) FocusEntryContact=true;
                    EntryContacts++;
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
                    effects?.EmitAthleteSurface(actor.Head.position,.30f,false);
                }
                lane.PreviousSole=sole;
                lane.HadSole=true;
            }
        }

        public void SampleThrust(float time,float timeline)
        {
            foreach(var team in lanes)
            foreach(var lane in team)
                if(lane.Athlete!=feature) lane.Athlete.Pose(lane.Athlete.Mark,Vector3.forward,timeline,0f,0f,true);

            float load=Ease((time-.38f)/.36f), release=Ease((time-.73f)/.31f), settle=Ease((time-1.04f)/.75f);
            float amplitude=Mathf.Clamp((feature.LeftPalm.Reach+feature.RightPalm.Reach)*.43f,.34f,.49f);
            float rise=-.066f*load*(1f-release)+amplitude*release*(1f-settle);
            float strength=Ease((time-.32f)/.22f)*(1f-Ease((time-1.42f)/.43f));
            Vector3 point=lanes[human][0].Lip+Heading(human)*3.6f;
            point.y=pool.Waterline-1.39f+rise;
            feature.Action(eggbeater,Mathf.Repeat(time*.82f,1f),1f,true,thrust,Mathf.Clamp01((time-.38f)/1.48f),strength);
            feature.Pose(point,Heading(human),timeline,0f,0f,true);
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

        static Vector3 Sole(Athlete actor)
        {
            Vector3 left=actor.LeftFoot.position;
            Vector3 right=actor.RightFoot.position;
            var sole=left.y<right.y?left:right;
            return sole-Vector3.up*.066f+actor.Root.forward*.055f;
        }

        static float Ease(float t)=>Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t));
    }
}

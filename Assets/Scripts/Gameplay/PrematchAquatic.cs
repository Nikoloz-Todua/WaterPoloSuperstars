using UnityEngine;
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
            public Vector3 PreviousSole;
            public bool HadSole, Splashed, Bubbles, Surfaced;
        }

        readonly Lane[][] lanes=new Lane[2][];
        readonly PoolBounds pool;
        readonly WaterInteractionEffects effects;
        readonly AnimationClip freestyle, eggbeater;
        readonly float edge;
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
            AnimationClip freestyle,AnimationClip eggbeater,float edge,float deck,float depth)
        {
            this.pool=pool; this.effects=effects; this.freestyle=freestyle; this.eggbeater=eggbeater;
            this.edge=edge;
            feature=teams[(int)human][0];
            for(int side=0;side<2;side++)
            {
                lanes[side]=new Lane[7];
                for(int i=0;i<7;i++)
                {
                    var athlete=teams[side][i];
                    var launch=new Vector3(athlete.Mark.x,deck,edge-.315f);
                    lanes[side][i]=new Lane
                    {
                        Athlete=athlete, Route=new AquaticEntryTrajectory(athlete.Mark,launch,Vector3.forward,pool.Waterline,depth),
                        Delay=(side==(int)human?0f:.28f)+i*.175f+(i%2)*.07f
                    };
                }
            }
        }

        public void SampleEntry(float elapsed,float timeline,float delta)
        {
            foreach(var team in lanes)
            foreach(var lane in team)
            {
                var actor=lane.Athlete;
                float t=elapsed-lane.Delay;
                var phase=lane.Route.Sample(t,out var point,out float pose,out float swim);
                if(actor==feature) FocusPhase=phase;
                bool grounded=phase==AquaticTransitionPhase.Approach || phase==AquaticTransitionPhase.Preparation;
                if(phase!=AquaticTransitionPhase.Approach)
                {
                    float stroke=Mathf.Repeat((t-4.68f)/1.39f,1f);
                    actor.Action(entry,pose,Mathf.SmoothStep(0f,1f,(t-AquaticEntryTrajectory.Approach)/.14f),
                        true,freestyle,stroke,swim);
                    actor.Pose(point,lane.Route.Forward,timeline,0f,0f,true);
                    if(swim>0f) actor.ApplyFreestyle(swim,stroke);
                }
                else actor.Pose(point,lane.Route.Forward,timeline,t>0f?1f:0f,0f,true);

                Vector3 sole=Sole(actor);
                if (!grounded && !lane.Splashed && lane.HadSole &&
                    lane.PreviousSole.y>pool.Waterline && sole.y<=pool.Waterline && sole.z>edge+.025f)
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
            Vector3 point=new Vector3(feature.Mark.x*.49f,pool.Waterline-1.39f+rise,edge+3.6f);
            feature.Action(eggbeater,Mathf.Repeat(time*.82f,1f),1f,true,thrust,Mathf.Clamp01((time-.38f)/1.48f),strength);
            feature.Pose(point,Vector3.forward,timeline,0f,0f,true);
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

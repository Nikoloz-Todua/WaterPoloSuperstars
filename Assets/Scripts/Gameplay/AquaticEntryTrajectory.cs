using UnityEngine;

namespace ToduStudios.WaterPolo
{
    internal enum AquaticTransitionPhase { Approach, Preparation, Airborne, Submerged, Resurfacing, Swimming }

    /// <summary>A geometry-relative visual route. The clip poses the body around this one root trajectory.</summary>
    internal readonly struct AquaticEntryTrajectory
    {
        public const float Approach = 2.6f, Prepare = .67f, UpSpeed = .98f, AirSpeed = 2.62f;
        const float Gravity=9.81f, Drag=1.98f, SpeedAfterDrag=1.08f;
        readonly Vector3 start, launch, heading;
        readonly float line, depth, flight;

        public AquaticEntryTrajectory(Vector3 start,Vector3 launch,Vector3 heading,float waterline,float depth)
        {
            this.start=start;
            this.launch=launch;
            this.heading=heading;
            line=waterline;
            this.depth=depth;
            flight=(UpSpeed+Mathf.Sqrt(UpSpeed*UpSpeed+2f*Gravity*Mathf.Max(0f,launch.y-line)))/Gravity;
        }

        public Vector3 Forward => heading;
        public float SwimStart => Approach+Prepare+flight+1.82f;

        public AquaticTransitionPhase Sample(float time,out Vector3 point,out float pose,out float swimBlend)
        {
            swimBlend=0f;
            pose=0f;
            if(time<Approach)
            {
                point=Vector3.Lerp(start,launch,Mathf.SmoothStep(0f,1f,time/Approach));
                return AquaticTransitionPhase.Approach;
            }
            time-=Approach;
            if(time<Prepare)
            {
                point=launch;
                pose=.29f*Mathf.Clamp01(time/Prepare);
                return AquaticTransitionPhase.Preparation;
            }
            time-=Prepare;
            if(time<flight)
            {
                point=launch+heading*(AirSpeed*time);
                point.y+=UpSpeed*time-.5f*Gravity*time*time;
                pose=Mathf.Lerp(.29f,.46f,time/flight);
                return AquaticTransitionPhase.Airborne;
            }
            float wet=time-flight;
            float surge=(AirSpeed-SpeedAfterDrag)*(1f-Mathf.Exp(-Drag*wet))/Drag;
            float travel=AirSpeed*flight+surge+SpeedAfterDrag*wet;
            point=launch+heading*travel;
            // An entry pivot roughly 0.95 m above the root is shared with the authored rotation.
            float covered=Mathf.Min(1.56f,depth-.30f);
            float sink=wet<.70f ? covered*(1f-Mathf.Pow(1f-wet/.70f,2f)) :
                Mathf.Lerp(covered,1.02f,Mathf.SmoothStep(0f,1f,(wet-.70f)/1.09f));
            point.y=line-sink;
            pose=Mathf.Lerp(.46f,1f,Mathf.InverseLerp(0f,1.77f,wet));
            swimBlend=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.04f,1.82f,wet));
            if(wet<.70f) return AquaticTransitionPhase.Submerged;
            if(wet<1.82f) return AquaticTransitionPhase.Resurfacing;
            return AquaticTransitionPhase.Swimming;
        }
    }
}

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
        readonly float maximumTravel;
        readonly bool crossingRope;

        public AquaticEntryTrajectory(Vector3 start,Vector3 launch,Vector3 heading,float waterline,float depth,
            bool crossingRope=false, float maximumTravel = float.PositiveInfinity)
        {
            this.start=start;
            this.launch=launch;
            this.heading=heading;
            line=waterline;
            this.depth=depth;
            this.crossingRope=crossingRope;
            this.maximumTravel=maximumTravel;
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
            if(crossingRope)
            {
                // Allow the feet-first landing to pitch into the glide before
                // the crown and reaching shoulders arrive at the side float.
                float braking=Mathf.SmoothStep(0f,1f,wet/.48f);
                float glide=Mathf.SmoothStep(0f,1f,(wet-.62f)/.78f);
                travel-=.53f*braking*(1f-glide);
                // Carry the trailing feet under the rope before the flutter
                // resumes. The tuck and the feet-first impact stay outside it.
                travel+=.48f*Mathf.SmoothStep(0f,1f,(wet-.76f)/.93f);
            }
            if (!float.IsPositiveInfinity(maximumTravel))
            {
                float airborneTravel = AirSpeed * flight;
                float remaining = Mathf.Max(.05f, maximumTravel - airborneTravel);
                travel = airborneTravel + remaining * (1f - Mathf.Exp(-(travel - airborneTravel) / remaining));
            }
            point=launch+heading*travel;
            // An entry pivot roughly 0.95 m above the root is shared with the authored rotation.
            float covered=Mathf.Min(crossingRope ? 1.80f : 1.56f,depth-(crossingRope ? .24f : .30f));
            float descent=crossingRope ? .49f : .70f;
            float riseAt=crossingRope ? 1.23f : .70f;
            float sink=wet<descent ? covered*(1f-Mathf.Pow(1f-wet/descent,2f)) :
                Mathf.Lerp(covered,1.02f,Mathf.SmoothStep(0f,1f,(wet-riseAt)/(1.82f-riseAt)));
            point.y=line-sink;
            pose=Mathf.Lerp(.46f,1f,Mathf.InverseLerp(0f,crossingRope ? 1.39f : 1.77f,wet));
            swimBlend=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(1.04f,1.82f,wet));
            if(wet<riseAt) return AquaticTransitionPhase.Submerged;
            if(wet<1.82f) return AquaticTransitionPhase.Resurfacing;
            return AquaticTransitionPhase.Swimming;
        }
    }
}

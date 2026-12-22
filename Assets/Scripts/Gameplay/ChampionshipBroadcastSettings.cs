using System;
using UnityEngine;

namespace ToduStudios.WaterPolo
{
    [Serializable]
    internal sealed class ChampionshipBroadcastSettings
    {
        [Serializable]
        internal struct OrbitKey
        {
            public float time, yaw, height, distance;
            public Vector2 screen;
            public OrbitKey(float time,float yaw,float height,float distance,float x,float y)
            { this.time=time;this.yaw=yaw;this.height=height;this.distance=distance;screen=new Vector2(x,y); }
        }

        public float overviewSeconds=10f, homeWalkoutSeconds=15f, awayWalkoutSeconds=6f, lineupSeconds=10.5f;
        public float ceremonySpeed=1.25f, warmupSeconds=5.9f, horizontalFov=80f;
        public Vector3 lineupCentre=new(-13.6f,.72f,0f);
        public float lineupSpacing=1.05f, captainGap=1.9f, walkSpeed=1.36f;
        public float[] teammateForward={3f,5.5f,8f,10f,13f,15f};
        public float[] teammateSide={-1.2f,.7f,-.3f,1.5f,-.9f,.4f};
        public OrbitKey[] orbit={new(0,35,3,12,.47f,.52f),new(1.8f,45,2.8f,11,.48f,.52f),
            new(4,90,1.2f,6,.53f,.49f),new(5.2f,125,1.6f,7,.53f,.47f),new(6.5f,160,2.2f,9,.41f,.46f),
            new(8,178,3.2f,14,.39f,.55f),new(10,180,3.5f,16,.40f,.55f)};

        public void SampleOrbit(float seconds,out float yaw,out float height,out float distance,out Vector2 screen)
        {
            int i=0;while(i<orbit.Length-2 && seconds>=orbit[i+1].time)i++;
            var a=orbit[i];var b=orbit[i+1];var p=orbit[Mathf.Max(0,i-1)];var n=orbit[Mathf.Min(orbit.Length-1,i+2)];
            float interval=b.time-a.time,t=Mathf.Clamp01((seconds-a.time)/interval);
            float S(float before,float start,float end,float after)
            {
                float m0=i==0?0f:(end-before)/(b.time-p.time)*interval;
                float m1=i==orbit.Length-2?0f:(after-start)/(n.time-a.time)*interval;
                float t2=t*t,t3=t2*t;
                return (2*t3-3*t2+1)*start+(t3-2*t2+t)*m0+(-2*t3+3*t2)*end+(t3-t2)*m1;
            }
            yaw=S(p.yaw,a.yaw,b.yaw,n.yaw);height=S(p.height,a.height,b.height,n.height);
            distance=S(p.distance,a.distance,b.distance,n.distance);
            screen=new Vector2(S(p.screen.x,a.screen.x,b.screen.x,n.screen.x),S(p.screen.y,a.screen.y,b.screen.y,n.screen.y));
        }
    }
}

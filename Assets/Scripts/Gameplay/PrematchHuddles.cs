using System;
using System.Linq;
using UnityEngine;
using Athlete = ToduStudios.WaterPolo.PrematchCast.Athlete;

namespace ToduStudios.WaterPolo
{
    internal sealed class PrematchHuddles : IDisposable
    {
        sealed class Member
        {
            public Athlete Actor;
            public Vector3 From, Target, Facing;
            public float Travel, Delay;
            public bool Splash, Settle;
        }
        sealed class Group
        {
            public Athlete Captain;
            public Member[] Members;
            public Vector3 Center;
            public PrematchTeamIdentity Identity;
            public float Speech, Cheer;
            public bool Chanted;
            public AudioSource Audio;
        }

        readonly Group[] groups=new Group[2];
        readonly PrematchAquatic aquatic;
        public float Duration { get; }
        public int Chants { get; private set; }
        public int BoostSplashes { get; private set; }
        public string CurrentChant { get; private set; }
        public event Action<PrototypeTeam,PrematchTeamIdentity> Chant;
        public Vector3 Center(int side) => groups[side].Center;
        public Transform Captain(int side) => groups[side].Captain.Root;
        public float CheerAt(int side) => groups[side].Cheer;

        public PrematchHuddles(PrematchCast cast,PrematchTeamIdentity blue,PrematchTeamIdentity white,int human)
        {
            aquatic=cast.Aquatic;
            var venue=aquatic.Venue;
            float duration=0f;
            for(int side=0;side<groups.Length;side++)
            {
                var middle=venue.FieldPoint(side,0f,venue.FieldHalfLength*.48f,aquatic.Waterline);
                var captain=cast.Captain((PrototypeTeam)side);
                var order=cast.StartingLine((PrototypeTeam)side).OrderBy(a=>Angle(a.Root.position-middle,venue)).ToArray();
                // Fit the ring to the approach bearings so teammates keep their order as they swim in.
                float phase=0f;
                for(int i=0;i<order.Length;i++) phase+=Angle(order[i].Root.position-middle,venue)-i*2f*Mathf.PI/order.Length;
                phase/=order.Length;
                var group=groups[side]=new Group
                {
                    Center=middle,Captain=captain,Identity=side==0?blue:white,
                    Members=new Member[order.Length]
                };
                float arrival=0f;
                for(int i=0;i<order.Length;i++)
                {
                    var actor=order[i];
                    float angle=phase+i*2f*Mathf.PI/order.Length;
                    float radius=1.76f+Mathf.Sin(i*3.84f)*.09f;
                    Vector3 point=middle+(venue.Across*Mathf.Cos(angle)+venue.Along*Mathf.Sin(angle))*radius;
                    var member=group.Members[i]=new Member{Actor=actor,From=actor.Root.position,Target=point,Facing=actor.Root.forward,Delay=i*.064f};
                    member.Travel=Mathf.Max(.7f,Flat(point-member.From).magnitude/1.62f);
                    arrival=Mathf.Max(arrival,member.Travel+member.Delay);
                }
                group.Speech=arrival+.08f;
                group.Cheer=group.Speech+(side==human?1.78f:2.40f);
                duration=Mathf.Max(duration,group.Cheer+1.81f);
                if(group.Identity.chantClip!=null)
                {
                    var audioObject=new GameObject("Prematch team chant");
                    audioObject.transform.SetParent(cast.PresentationRoot,false);
                    audioObject.transform.position=middle;
                    group.Audio=audioObject.AddComponent<AudioSource>();
                    group.Audio.playOnAwake=false;
                    group.Audio.spatialBlend=.45f;
                    group.Audio.clip=group.Identity.chantClip;
                }
            }
            Duration=duration;
        }

        public void Sample(float time,float timeline,float dt)
        {
            CurrentChant=null;
            for(int side=0;side<groups.Length;side++)
            {
                var group=groups[side];
                float cheer=time-group.Cheer;
                if(cheer>=.76f && !group.Chanted)
                {
                    group.Chanted=true;
                    Chants++;
                    group.Audio?.Play();
                    Chant?.Invoke((PrototypeTeam)side,group.Identity);
                }
                if(cheer>=.74f && cheer<1.48f) CurrentChant=group.Identity.displayName;
                foreach(var member in group.Members)
                    SampleMember(group,member,time,timeline,dt,cheer);
            }
        }

        void SampleMember(Group group,Member member,float time,float timeline,float dt,float cheer)
        {
            var actor=member.Actor;
            float travel=Mathf.Clamp01((time-member.Delay)/member.Travel);
            float coast=Mathf.InverseLerp(.72f,1f,travel);
            float progress=Mathf.Lerp(travel,1f,coast*coast);
            Vector3 point=Vector3.Lerp(member.From,member.Target,progress);
            Vector3 toward=Flat(member.Target-member.From).normalized;
            float turn=Ease(coast);
            bool captain=actor==group.Captain;
            Vector3 listen=captain ? group.Center : group.Captain.Root.position;
            var inward=Flat(Vector3.Lerp(group.Center,listen,.63f)-point).normalized;
            var wanted=toward.sqrMagnitude>.1f?Vector3.Slerp(toward,inward,turn):inward;
            member.Facing=Vector3.RotateTowards(member.Facing,wanted,dt*5f,0f);
            if(member.Facing.sqrMagnitude<.05f) member.Facing=inward;
            if(travel<1f)
                aquatic.SwimPose(actor,point,member.Facing,timeline,turn);
            else if(cheer>=0f)
            {
                float individual=cheer-(member.Delay-.18f)*.23f;
                aquatic.ThrustPose(actor,point,member.Facing,timeline,individual,
                    Mathf.Repeat(timeline*.82f+member.Delay,1f));
                if(individual>=.88f && !member.Splash)
                {
                    member.Splash=true;
                    BoostSplashes++;
                    aquatic.Effects?.EmitCeremonyEntry(point,Vector3.up*1.3f,.34f);
                }
                if(individual>=1.42f && !member.Settle)
                {
                    member.Settle=true;
                    aquatic.Effects?.EmitAthleteSurface(point,.24f,false);
                }
            }
            else
            {
                aquatic.TreadPose(actor,point,member.Facing,timeline,0f);
                actor.LookAt(listen,.55f);
                float speech=time-group.Speech;
                if(speech>=0f && captain)
                {
                    float wave=Mathf.Sin(Mathf.PI*Ease(speech/.98f))+.77f*Mathf.Sin(Mathf.PI*Ease((speech-.80f)/.85f));
                    Vector3 hand=actor.Chest.position+actor.Root.forward*.37f+actor.Root.right*.27f+
                        Vector3.up*(.09f+wave*.14f);
                    actor.RightPalm.Align(hand,actor.Root.forward,Vector3.up+actor.Root.right*.38f,
                        actor.Chest.position+actor.Root.right*.45f-Vector3.up*.22f,wave*.88f,.45f);
                }
                else if(speech>.25f && actor.Head!=null)
                {
                    float nod=6f*Mathf.Sin(Mathf.PI*Ease((speech-.35f-member.Delay)/.69f));
                    actor.Head.rotation=Quaternion.AngleAxis(nod,actor.Root.right)*actor.Head.rotation;
                }
            }
        }

        static float Angle(Vector3 point,PrematchFacilityRoute venue) =>
            Mathf.Atan2(Vector3.Dot(point,venue.Along),Vector3.Dot(point,venue.Across));
        static Vector3 Flat(Vector3 v) => Vector3.ProjectOnPlane(v,Vector3.up);
        static float Ease(float t) => Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t));

        public void Pause(bool paused)
        {
            foreach(var group in groups)
                if(group.Audio!=null){if(paused) group.Audio.Pause();else group.Audio.UnPause();}
        }

        public void Dispose()
        {
            foreach(var group in groups)
                if(group.Audio!=null){group.Audio.Stop();UnityEngine.Object.Destroy(group.Audio.gameObject);}
        }
    }
}


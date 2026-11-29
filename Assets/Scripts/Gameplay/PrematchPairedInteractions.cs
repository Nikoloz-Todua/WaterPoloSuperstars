using UnityEngine;
using Athlete = ToduStudios.WaterPolo.PrematchCast.Athlete;

namespace ToduStudios.WaterPolo
{
    internal enum CeremonyGreetingStyle { PennantsOnly, CaptainGreeting, FullSportsmanship }

    /// <summary>One pause-clock plan for both participants. Props follow the evaluated grips.</summary>
    internal sealed class PrematchPairedInteractions
    {
        sealed class Pennant
        {
            public readonly Transform Prop;
            public readonly Athlete Giver, Receiver;
            public Athlete Holder => Transferred ? Receiver : Giver;
            public CeremonyPalm Grip => Transferred ? Receiver.RightPalm : Giver.LeftPalm;
            public bool Transferred;
            public float ContactTime;
            public Vector3 JoinOffset;

            public Pennant(Transform prop, Athlete giver, Athlete receiver)
            {
                Prop=prop; Giver=giver; Receiver=receiver;
            }

            public void TryTransfer(float time)
            {
                if (Transferred || !Giver.LeftPalm.Ready || !Receiver.RightPalm.Ready ||
                    Vector3.Distance(Giver.LeftPalm.Position,Receiver.RightPalm.Position)>.058f ||
                    Vector3.Dot(Giver.LeftPalm.Normal, Receiver.RightPalm.Normal)>-.28f) return;
                JoinOffset=Giver.LeftPalm.Position-Receiver.RightPalm.Position;
                ContactTime=time;
                Transferred=true;
            }

            public void Place(float time)
            {
                if(!Grip.Ready) { Prop.gameObject.SetActive(false); return; }
                Vector3 point=Grip.Position;
                if (Transferred) point+=JoinOffset*(1f-Ease((time-ContactTime)/.24f));
                Grip.Close(.9f);
                // Keep the fabric hanging from its stem while the grip changes hands.
                var facing=Holder.Root.forward;
                Quaternion next=Quaternion.LookRotation(Vector3.Lerp(Vector3.forward,facing,.52f));
                if (!Prop.gameObject.activeSelf) Prop.rotation=next;
                Prop.gameObject.SetActive(true);
                Prop.SetPositionAndRotation(point, Quaternion.RotateTowards(Prop.rotation,next,180f*Time.unscaledDeltaTime));
            }
        }

        readonly Athlete[][] teams;
        readonly Athlete[] captains;
        readonly Pennant[] pennants;
        readonly Vector3 centre;
        readonly Vector3[] exchangeSpots=new Vector3[2];
        readonly bool[,] greeted=new bool[2,6];
        readonly CeremonyGreetingStyle style;

        static readonly AnimationClip exchange=DeckMotion.LoadClip("CeremonialMotion/WPS_Ceremony_Pennants");
        static readonly AnimationClip leftFive=DeckMotion.LoadClip("CeremonialMotion/WPS_Ceremony_HighFiveLeft");
        static readonly AnimationClip rightFive=DeckMotion.LoadClip("CeremonialMotion/WPS_Ceremony_HighFiveRight");
        bool captainGreeting;
        int greetingCount;
        public static bool Ready => exchange!=null && leftFive!=null && rightFive!=null;
        public bool HasCrossover => style==CeremonyGreetingStyle.FullSportsmanship;
        public int Transfers => (pennants[0].Transferred?1:0)+(pennants[1].Transferred?1:0);
        public int Greetings => greetingCount+(captainGreeting?1:0);

        public PrematchPairedInteractions(Athlete[][] teams,Transform[] props,Vector3 centralMark,CeremonyGreetingStyle style)
        {
            this.teams=teams;
            this.style=style;
            captains=new[] {teams[0][6],teams[1][6]};
            centre=centralMark+Vector3.forward*1.04f;
            float gap=Mathf.Clamp((captains[0].LeftPalm.Reach+captains[1].RightPalm.Reach)*.70f,.69f,.90f);
            exchangeSpots[0]=centre-Vector3.right*(gap*.5f);
            exchangeSpots[1]=centre+Vector3.right*(gap*.5f);
            pennants=new[]{new Pennant(props[0],captains[0],captains[1]),new Pennant(props[1],captains[1],captains[0])};
        }

        public void Sample(PreMatchStage stage,float progress,float time)
        {
            bool exchangeStage=stage==PreMatchStage.CaptainExchange;
            if (exchangeStage) SampleExchange(progress,time);
            else if(stage==PreMatchStage.CaptainGreetings) SampleCrossover(progress,time);
        }

        void SampleExchange(float p,float time)
        {
            float approach=Ease(p/.25f);
            float turn=Ease((p-.085f)/.155f);
            float pass=Mathf.InverseLerp(.24f,.67f,p);
            float reach=Envelope(pass,.18f,.41f,.71f,.92f);
            float greet=Mathf.InverseLerp(.65f,.96f,p);
            float greeting=style==CeremonyGreetingStyle.PennantsOnly ? 0f : Envelope(greet,.12f,.40f,.65f,.98f);
            for(int side=0;side<2;side++)
            {
                var captain=captains[side];
                Vector3 feet=Vector3.Lerp(captain.Mark,exchangeSpots[side],approach);
                Vector3 partnerFacing=side==0?Vector3.right:Vector3.left;
                Vector3 travel=(exchangeSpots[side]-captain.Mark).normalized;
                Vector3 facing=Vector3.Slerp(travel,partnerFacing,turn);
                if (!HasCrossover)
                {
                    float retreat=Ease((p-.87f)/.13f);
                    feet=Vector3.Lerp(feet,captain.Mark,retreat);
                    facing=Vector3.Slerp(facing,Vector3.forward,retreat);
                }
                bool ownLeft=!pennants[side].Transferred;
                bool freeLeft=!ownLeft;
                if (greeting>.001f) captain.Action(freeLeft?leftFive:rightFive,greet,.86f);
                else captain.Action(exchange,pass,Ease(p/.13f)*.96f);
                captain.Pose(feet,facing,time,p<.26f || (!HasCrossover && p>.87f) ? 1f : 0f,0f,true);
                captain.LookAt(captains[1-side].Root.position,.57f*turn);
                if (ownLeft) Hold(captain,true,.88f*(1f-reach));
                if (pennants[1-side].Transferred) Hold(captain,false,.90f*(1f-reach));
            }
            if(reach>0f)
            {
                for(int side=0;side<2;side++)
                {
                    var prop=pennants[side];
                    float sign=side==0?1f:-1f;
                    float vertical=Mathf.Min(prop.Giver.Chest.position.y,prop.Receiver.Chest.position.y)-.19f;
                    Vector3 grip=centre+Vector3.forward*(sign*.205f);
                    grip.y=vertical;
                    Vector3 normal=Vector3.forward*sign;
                    Align(prop.Giver,prop.Giver.LeftPalm,grip-normal*.016f,normal,reach,false);
                    Align(prop.Receiver,prop.Receiver.RightPalm,grip+normal*.017f,-normal,reach,false);
                    if(pass>=.38f && pass<=.77f && reach>.86f) prop.TryTransfer(time);
                }
            }
            if(greeting>.01f)
            {
                var a=Free(0);
                var b=Free(1);
                if (a!=null && b!=null)
                {
                    Vector3 point=centre;
                    point.y=Mathf.Min(captains[0].Chest.position.y,captains[1].Chest.position.y)+.14f;
                    if (Contact(captains[0],a,captains[1],b,point,Vector3.right,greeting)) captainGreeting=true;
                }
            }
        }

        void SampleCrossover(float p,float time)
        {
            const float crossing=.13f, first=.17f,last=.64f;
            for (int side=0;side<2;side++)
            {
                var captain=captains[side];
                var opponents=teams[1-side];
                float direction=side==0?1f:-1f;
                int slot=Mathf.Min(5,Mathf.FloorToInt(Mathf.Clamp01((p-first)/(last-first))*6f));
                float local=Mathf.Clamp01((p-first)/(last-first)*6f-slot);
                var peer=opponents[5-slot];
                var next=opponents[Mathf.Max(0,4-slot)];
                Vector3 pathOffset=Vector3.forward*.81f;
                Vector3 end=opponents[5].Mark+pathOffset-Vector3.right*direction*.40f;
                float step=Ease(p/crossing);
                float roll=Ease((local-.51f)/.49f);
                Vector3 route=Vector3.Lerp(peer.Mark-Vector3.right*direction*.19f,
                    next.Mark-Vector3.right*direction*.19f,roll)+pathOffset;
                Vector3 feet=p<crossing?Vector3.Lerp(exchangeSpots[side],end,step):route;
                if (p<crossing) feet+=Vector3.forward*(direction*.39f*Mathf.Sin(step*Mathf.PI));
                else if(p<first) feet=Vector3.Lerp(end,route,Ease((p-crossing)/(first-crossing)));
                float greet=p<first || p>=last ? 0f : Envelope(local,.04f,.29f,.52f,.77f);
                float returning=Ease((p-last)/(1f-last));
                if(p>=last)
                {
                    Vector3 start=opponents[0].Mark+pathOffset-Vector3.right*direction*.19f;
                    feet=Vector3.Lerp(start,captain.Mark,returning);
                    // Keep the reciprocal routes on opposite sides as the two captains pass.
                    feet.z+=.78f*Mathf.Sin(returning*Mathf.PI)+direction*.44f*Mathf.Sin(returning*Mathf.PI);
                }

                Vector3 ahead=(p>=last?-1f:1f)*direction*Vector3.right;
                Vector3 facing=Vector3.Slerp(ahead,-Vector3.forward,greet*.91f);
                if(p>=last)
                {
                    float turn=Ease((p-last)/.086f);
                    facing=Quaternion.AngleAxis(-direction*180f*turn,Vector3.up)*(direction*Vector3.right);
                    facing=Vector3.Slerp(facing,Vector3.forward,Ease((returning-.76f)/.24f));
                }
                var free=Free(side);
                bool leftFree=free==captain.LeftPalm;
                if(greet>.001f && free!=null)
                {
                    captain.Action(leftFree?leftFive:rightFive,local,.87f);
                    peer.Action(leftFree?rightFive:leftFive,local,.90f);
                    peer.Pose(peer.Mark,Vector3.forward,time,0f,0f,true);
                    peer.LookAt(feet,.66f*greet);
                }
                captain.Pose(feet,facing,time,1f,0f,true);
                if (!pennants[side].Transferred) Hold(captain,true,.84f);
                if(pennants[1-side].Transferred) Hold(captain,false,.84f);
                if(greet <= .001f || free==null) continue;

                var receiving=leftFree?peer.RightPalm:peer.LeftPalm;
                if(!receiving.Ready) continue;
                Vector3 target=Vector3.Lerp(feet,peer.Mark,.52f);
                target+=Vector3.right*(leftFree?.13f:-.13f);
                target.y=Mathf.Min(captain.Chest.position.y,peer.Chest.position.y)+.16f;
                captain.LookAt(peer.Root.position,.47f*greet);
                Vector3 axis=Vector3.ProjectOnPlane(peer.Mark-feet,Vector3.up).normalized;
                if(Contact(captain,free,peer,receiving,target,axis,greet) && !greeted[side,slot])
                {
                    greeted[side,slot]=true;
                    greetingCount++;
                }
            }
        }

        CeremonyPalm Free(int side)
        {
            if(!pennants[side].Transferred && pennants[1-side].Transferred) return null;
            return pennants[side].Transferred ? captains[side].LeftPalm : captains[side].RightPalm;
        }

        static bool Contact(Athlete a,CeremonyPalm first,Athlete b,CeremonyPalm second,Vector3 point,Vector3 axis,float weight)
        {
            Align(a,first,point-axis*.011f,axis,weight,true);
            Align(b,second,point+axis*.011f,-axis,weight,true);
            return weight>.88f && first.Ready && second.Ready && Vector3.Distance(first.Position,second.Position)<.054f &&
                Vector3.Dot(first.Normal,second.Normal)<-.36f;
        }

        static void Align(Athlete actor,CeremonyPalm palm,Vector3 target,Vector3 normal,float weight,bool high)
        {
            Vector3 pole=actor.Root.position+Vector3.up*(high?1.05f:.85f)+(palm==actor.LeftPalm?-actor.Root.right:actor.Root.right)*.46f;
            Vector3 fingers=high?Vector3.up+actor.Root.forward*.38f:actor.Root.forward+Vector3.up*.42f;
            palm.Align(target,normal,fingers,pole,weight,high?.37f:.33f);
        }

        static void Hold(Athlete actor,bool left,float weight)
        {
            var hand=left?actor.LeftPalm:actor.RightPalm;
            Vector3 outboard=actor.Root.right*(left?-1f:1f);
            Vector3 point=actor.Root.position+actor.Root.forward*.27f+outboard*.22f;
            point.y=actor.Chest.position.y-.40f;
            hand.Align(point,-outboard,Vector3.up*.63f+actor.Root.forward,
                actor.Root.position+outboard*.45f+Vector3.up*.87f,weight,.33f);
        }

        public void PlaceProps(bool visible,float time)
        {
            foreach(var prop in pennants)
            {
                if(visible) prop.Place(time);
                else prop.Prop.gameObject.SetActive(false);
            }
        }

        static float Ease(float t) => Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t));
        static float Envelope(float t,float start,float attack,float hold,float stop) =>
            Mathf.Min(Ease(Mathf.InverseLerp(start,attack,t)),1f-Ease(Mathf.InverseLerp(hold,stop,t)));
    }
}

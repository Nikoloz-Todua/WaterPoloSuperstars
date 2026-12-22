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
            public float ContactTime, PreviousTime;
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
                Prop.SetPositionAndRotation(point, Quaternion.RotateTowards(Prop.rotation,next,180f*Mathf.Clamp(time-PreviousTime,0,.075f)));
                PreviousTime=time;
            }
        }

        readonly Athlete[][] teams;
        readonly Athlete[] captains;
        readonly Pennant[] pennants;
        readonly Vector3 centre;
        readonly Vector3[] exchangeSpots=new Vector3[2];
        readonly bool[,] greeted;
        readonly CeremonyGreetingStyle style;
        readonly bool broadcast;
        PreMatchStage sampledStage=PreMatchStage.Complete;
        float sampledProgress,sampledTime;

        static readonly AnimationClip exchange=DeckMotion.LoadClip("CeremonialMotion/WPS_Ceremony_Pennants");
        static readonly AnimationClip leftFive=DeckMotion.LoadClip("CeremonialMotion/WPS_Ceremony_HighFiveLeft");
        static readonly AnimationClip rightFive=DeckMotion.LoadClip("CeremonialMotion/WPS_Ceremony_HighFiveRight");
        bool captainGreeting;
        int greetingCount;
        public static bool Ready => exchange!=null && leftFive!=null && rightFive!=null;
        public bool HasCrossover => style==CeremonyGreetingStyle.FullSportsmanship;
        public int Transfers => (pennants[0].Transferred?1:0)+(pennants[1].Transferred?1:0);
        public int Greetings => greetingCount+(captainGreeting?1:0);

        public PrematchPairedInteractions(Athlete[][] teams,Transform[] props,Vector3 centralMark,CeremonyGreetingStyle style,Vector3? lineupFacing=null)
        {
            this.teams=teams;
            greeted=new bool[teams[0].Length,teams[1].Length];
            attempted=new bool[teams[0].Length,teams[1].Length];
            this.style=style;
            broadcast=lineupFacing.HasValue;
            captains=new[] {teams[0][teams[0].Length-1],teams[1][teams[1].Length-1]};
            axis=Vector3.ProjectOnPlane(captains[1].Mark-captains[0].Mark,Vector3.up).normalized;
            forward=Vector3.Cross(axis,Vector3.up);
            spacing=teams[0].Length>1 ? Vector3.Distance(teams[0][0].Mark,teams[0][1].Mark) : 1.08f;
            centre=centralMark+(lineupFacing??forward)*(broadcast?.10f:1.04f);
            float gap=Mathf.Clamp((captains[0].LeftPalm.Reach+captains[1].RightPalm.Reach)*.70f,.69f,.90f);
            exchangeSpots[0]=centre-axis*(gap*.5f);
            exchangeSpots[1]=centre+axis*(gap*.5f);
            pennants=new[]{new Pennant(props[0],captains[0],captains[1]),new Pennant(props[1],captains[1],captains[0])};
        }

        public void Sample(PreMatchStage stage,float progress,float time)
        {
            void Evaluate(float p,float t)
            {
                if(stage==PreMatchStage.CaptainExchange)SampleExchange(p,t);
                else if(stage==PreMatchStage.CaptainGreetings)SampleCrossover(p,t);
            }
            if(!broadcast){Evaluate(progress,time);return;}
            // At 1.25x one rendered frame can span an entire grip/contact window.
            // Evaluate the same physical palms and pose path at bounded local-time
            // intervals, including the endpoint, even during a slow render frame.
            float duration=stage==PreMatchStage.CaptainExchange?4.65f:7.45f;
            if(sampledStage!=stage||progress<sampledProgress)
            {
                sampledStage=stage;sampledProgress=0f;sampledTime=time-progress*duration;
                Evaluate(0,sampledTime);
            }
            int steps=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(time-sampledTime,(progress-sampledProgress)*duration)*40f),1,120);
            for(int i=1;i<=steps;i++)
            {
                float f=(float)i/steps;
                float sampleTime=Mathf.Lerp(sampledTime,time,f);
                Evaluate(Mathf.Lerp(sampledProgress,progress,f),sampleTime);
                PlaceProps(true,sampleTime);
            }
            sampledProgress=progress;sampledTime=time;
        }

        void SampleExchange(float p,float time)
        {
            // Bring the lines into parallel passing lanes while the captains are exchanging.
            for (int side=0; side<2; side++)
            for (int rank=1; rank<teams[side].Length; rank++)
            {
                var actor=teams[side][teams[side].Length-1-rank];
                float gather=broadcast?1f:Ease((p-.23f-rank*.025f)/.58f);
                Vector3 destination=Mark(side,rank,0f);
                Vector3 step=(destination-actor.Mark).normalized;
                Vector3 face=Vector3.Slerp(forward,step,Ease(gather*4f));
                face=Vector3.Slerp(face,ProcessionDirection(side),Ease((gather-.55f)/.45f));
                actor.Pose(Vector3.Lerp(actor.Mark,destination,gather),face,time,broadcast?0f:1f,0,true,true);
            }
            float ceremony=p;
            float approach=Ease(ceremony/.25f);
            float turn=Ease((ceremony-.16f)/.09f);
            float pass=Mathf.InverseLerp(.24f,.67f,ceremony);
            float reach=Envelope(pass,.18f,.41f,.71f,.92f);
            float greet=Mathf.InverseLerp(.65f,.96f,ceremony);
            float greeting=style==CeremonyGreetingStyle.PennantsOnly ? 0f : Envelope(greet,.12f,.40f,.65f,.98f);
            for(int side=0;side<2;side++)
            {
                var captain=captains[side];
                Vector3 feet=Vector3.Lerp(captain.Mark,exchangeSpots[side],approach);
                if (HasCrossover)
                    feet+=forward*(side==0?-.35f:.35f)*Ease((p-.85f)/.15f);
                Vector3 partnerFacing=side==0?axis:-axis;
                Vector3 travel=(exchangeSpots[side]-captain.Mark).normalized;
                Vector3 facing=Vector3.Slerp(travel,partnerFacing,turn);
                bool ownLeft=!pennants[side].Transferred;
                bool freeLeft=!ownLeft;
                if (greeting>.001f) captain.Action(freeLeft?leftFive:rightFive,greet,.86f);
                else captain.Action(exchange,pass,Ease(ceremony/.13f)*(1f-Ease((ceremony-.64f)/.18f))*.96f);
                captain.Pose(feet,facing,time,1f,0f,true,true);
                captain.LookAt(captains[1-side].Root.position,.57f*turn*(HasCrossover?1f:1f-Ease((p-.55f)/.08f)));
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
                    Vector3 grip=centre+forward*(sign*.205f);
                    grip.y=vertical;
                    Vector3 normal=forward*sign;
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
                    if (Contact(captains[0],a,captains[1],b,point,axis,greeting)) captainGreeting=true;
                }
            }
        }

        public int Expected => greeted.Length;
        public int Attempted { get; private set; }
        public int ProcessionContacts => greetingCount;
        public bool ProcessionStarted { get; private set; }
        public Vector3 ProcessionDirection(int side) => axis*(side==0?1f:-1f);
        public Vector3 ProcessionEnd(int side,int rank) => Mark(side,rank,Distance);
        readonly Vector3 axis, forward;
        readonly bool[,] attempted;
        readonly float spacing;
        float Distance => spacing*(Mathf.Max(teams[0].Length,teams[1].Length)-1)+1.9f;

        Vector3 Mark(int side,int rank,float distance)
        {
            var heading=ProcessionDirection(side);
            return centre+heading*(distance-.95f-rank*spacing) + forward*(side==0?-.35f:.35f);
        }

        void SampleCrossover(float p,float time)
        {
            ProcessionStarted=true;
            float travel=p;
            // Ease only at the ends. A constant relative cadence separates successive contacts.
            float walk=travel<.045f ? travel*travel/.09f :
                travel>.955f ? .955f-(1f-travel)*(1f-travel)/.09f : travel-.0225f;
            float distance=Distance*walk/.955f;
            
            int round=Mathf.RoundToInt((2f*distance-1.9f)/spacing);
            float delta=2f*distance-1.9f-round*spacing;
            float reach=1f-Ease(Mathf.InverseLerp(.20f,.46f,Mathf.Abs(delta)));
            float ready=Ease(travel/.045f)*(1f-Ease((travel-.92f)/.08f));
            for(int side=0;side<2;side++)
            {
                var row=teams[side];
                Vector3 heading=ProcessionDirection(side);
                for(int rank=0;rank<row.Length;rank++)
                {
                    var actor=row[row.Length-1-rank];
                    var feet=Mark(side,rank,distance);
                    // Separate the two leads laterally during the first step, never retreat.
                    if(actor.Captain)
                    {
                        float lead=Vector3.Dot(exchangeSpots[side]-Mark(side,0,0),heading);
                        feet+=heading*lead*(1f-Ease(distance/1.25f));
                    }
                    int partner=round-rank;
                    bool hasPeer=partner>=0 && partner<teams[1-side].Length;
                    actor.Action(leftFive,hasPeer ? Mathf.Lerp(.42f,.60f,Mathf.InverseLerp(-.44f,.44f,delta)):.42f,
                        ready*(hasPeer?.89f*reach:0f));
                    actor.Pose(feet,heading,time,1f,0f,true,true);
                    if(actor.Captain)
                    {
                        if(!pennants[side].Transferred) Hold(actor,true,.86f);
                        if(pennants[1-side].Transferred) Hold(actor,false,.86f);
                    }
                }
            }
            if(reach<=.01f || ready<=.01f) return;
            for(int a=0;a<teams[0].Length;a++)
            {
                int b=round-a;
                if(b<0 || b>=teams[1].Length) continue;
                var first=teams[0][teams[0].Length-1-a];
                var second=teams[1][teams[1].Length-1-b];
                if(first.Captain && !pennants[0].Transferred || second.Captain && !pennants[1].Transferred) continue;
                if(!attempted[a,b]) {attempted[a,b]=true; Attempted++;}
                var point=(first.Root.position+second.Root.position)*.5f;
                point.y=Mathf.Min(first.Chest.position.y,second.Chest.position.y)+.13f;
                first.LookAt(second.Root.position,reach*.42f);
                second.LookAt(first.Root.position,reach*.42f);
                if(Contact(first,first.LeftPalm,second,second.LeftPalm,point,forward,reach) && !greeted[a,b])
                {
                    greeted[a,b]=true;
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
            palm.Align(target,normal,fingers,pole,weight,high?.48f:.33f,high);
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

        public void PrepareLineup()
        {
            foreach(var captain in captains)Hold(captain,true,.9f);
        }

        static float Ease(float t) => Mathf.SmoothStep(0f,1f,Mathf.Clamp01(t));
        static float Envelope(float t,float start,float attack,float hold,float stop) =>
            Mathf.Min(Ease(Mathf.InverseLerp(start,attack,t)),1f-Ease(Mathf.InverseLerp(hold,stop,t)));
    }
}

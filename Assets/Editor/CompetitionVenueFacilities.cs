using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public sealed partial class CompetitionVenueSetup
    {
        readonly List<Renderer> timingFaces=new List<Renderer>();
        readonly List<CompetitionVenueOperations.Station> staff=new List<CompetitionVenueOperations.Station>();
        Material screenGreen, monitorWhite, crimson, darkLens;

        void BuildOperations(Transform legacy)
        {
            Hide(legacy);
            foreach(var labels in Object.FindObjectsByType<TextMeshPro>())
                if(labels.transform.parent.name=="Match Operations and Protected Sidelines" && labels.text=="MATCH OPERATIONS")
                    Hide(labels.transform);
            screenGreen=Lit("Replay diagram matte teal","Competition Polymer",new Color(.05f,.22f,.23f),.20f);
            monitorWhite=Lit("Warm white telemetry accents","Competition Polymer",new Color(.83f,.88f,.79f),.29f);
            crimson=Lit("Recording status enamel","Competition Polymer",new Color(.78f,.11f,.075f),.32f);
            darkLens=Lit("Multicoated lens glass","Competition Polymer",new Color(.075f,.19f,.24f),.75f);
            var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Equipment/ProfessionalReferee/Professional Official.prefab");
            if(source==null) throw new InvalidOperationException("Missing clothed personnel asset.");

            BuildDesk(source);
            BuildBroadcast(source);
            BuildTimingUnits();
            operations.clockFaces=timingFaces.ToArray();
            operations.stations=staff.ToArray();
        }

        void BuildDesk(GameObject source)
        {
            var group=Child(root,"Four position competition desk");
            var b=new Parts(this,group);
            var center=new Vector3(-16.37f,1.44f,0);
            b.Floor(rubber,new Vector3(-17.2f,.707f,0),3.05f,6.9f);
            b.Bevel(porcelain,center+Vector3.up*.045f,new Vector3(1.18f,.085f,5.66f),.038f);
            b.Box(graphite,center+new Vector3(.544f,-.14f,0),new Vector3(.11f,.32f,5.50f));
            b.Box(blue,new Vector3(-15.806f,1.040f,0),new Vector3(.072f,.45f,5.5f));
            b.Box(rail,new Vector3(-15.772f,.808f,0),new Vector3(.035f,.06f,5.51f));
            b.Box(graphite,new Vector3(-16.59f,.773f,0),new Vector3(.31f,.105f,5.46f));
            foreach(float z in new[]{-2.68f,-.70f,.70f,2.68f})
            {
                b.Bevel(rail,new Vector3(-16.45f,1.057f,z),new Vector3(1.00f,.70f,.075f),.017f);
                b.Box(graphite,new Vector3(-16.42f,.736f,z),new Vector3(1.08f,.063f,.25f));
            }

            Vector3 front=Vector3.right;
            var print=new ChampionshipArenaMesh();
            Panel(print,new Vector3(-15.764f,1.064f,0),front,5.28f,.35f,new Vector2(0,1.25f));
            Draw(group,"Desk fascia competition graphics",print,artwork);
            Label(group,"COMPETITION SERVICES",new Vector3(-15.75f,1.064f,0),front,3.5f,1.75f,Color.white);

            for(int i=0;i<4;i++)
            {
                float z=(i-1.5f)*1.35f;
                Vector3 seat=new Vector3(-17.51f,.72f,z);
                Chair(b,seat,Quaternion.LookRotation(Vector3.right));
                var display=new Vector3(-16.16f,1.74f,z);
                b.Bevel(graphite,display,new Vector3(.107f,.37f,.57f),.032f);
                b.Box(rail,display+new Vector3(.035f,-.145f,0),new Vector3(.075f,.23f,.065f));
                b.Bevel(graphite,new Vector3(display.x,1.508f,z),new Vector3(.24f,.033f,.34f),.011f);
                var keyboard=new Vector3(-16.82f,1.503f,z);
                b.Bevel(graphite,keyboard,new Vector3(.216f,.038f,.361f),.016f);
                for(int row=0;row<4;row++) for(int j=0;j<8;j++)
                    b.Box(rail,keyboard+new Vector3((row-1.5f)*.046f,.021f,(j-3.5f)*.037f),new Vector3(.026f,.008f,.025f));
                b.Box(graphite,new Vector3(-16.87f,1.514f,z+.27f),new Vector3(.110f,.042f,.066f));
                b.Tube(graphite,new Vector3(-16.76f,1.487f,z+.25f),new Vector3(-16.19f,1.56f,z+.22f),.008f,4);
                if(i==2)
                {
                    b.Box(porcelain,new Vector3(-16.48f,1.501f,z-.35f),new Vector3(.30f,.011f,.22f),Quaternion.Euler(0,-9,0));
                    b.Tube(blue,new Vector3(-16.52f,1.515f,z-.42f),new Vector3(-16.42f,1.515f,z-.33f),.006f);
                }
                if(i<2)
                    timingFaces.Add(TimingFace(group,"Desk clock "+i,display-Vector3.right*.057f,Vector3.left,.48f,.29f));
                else if(i==3) ReplayMonitor(group,display-Vector3.right*.064f);
                else
                {
                    var diagram=new ChampionshipArenaMesh();
                    Panel(diagram,display-Vector3.right*.057f,Vector3.left,.50f,.31f,new Vector2(0,1));
                    Draw(group,"Secretary work surface",diagram,screenGreen);
                    Label(group,"MATCH LOG",display-Vector3.right*.065f+Vector3.up*.075f,Vector3.left,.46f,.28f,Color.white);
                    for(int j=0;j<4;j++)
                        b.Box(rail,display+new Vector3(-.063f,.036f-j*.027f,0),new Vector3(.005f,.003f,.32f-j*.020f));
                }
                staff.Add(AddStaff(source,group,seat,Vector3.right,true,i,display,i==3));
            }
            b.Save();
        }

        void ReplayMonitor(Transform group,Vector3 point)
        {
            var box=Child(group,"Replay analysis monitor");
            box.localPosition=point;
            box.localRotation=Quaternion.LookRotation(Vector3.left);
            var b=new Parts(this,box);
            b.Box(screenGreen,Vector3.zero,new Vector3(.50f,.299f,.008f));
            foreach(int side in new[]{-1,1})
            {
                b.Box(monitorWhite,new Vector3(0,.015f+side*.080f,.006f),new Vector3(.375f,.004f,.004f));
                b.Box(monitorWhite,new Vector3(side*.187f,.015f,.006f),new Vector3(.004f,.164f,.004f));
                b.Box(monitorWhite,new Vector3(side*.203f,.015f,.006f),new Vector3(.026f,.046f,.004f));
            }
            b.Box(monitorWhite,new Vector3(0,.015f,.006f),new Vector3(.004f,.161f,.004f));
            b.Box(graphite,new Vector3(0,-.116f,.007f),new Vector3(.43f,.029f,.005f));
            b.Box(crimson,new Vector3(-.20f,-.116f,.011f),new Vector3(.013f,.011f,.006f));
            b.Save();
            operations.replayStatus=Label(box,"LIVE TRACK",new Vector3(0,.117f,.010f),Vector3.forward,.43f,.288f,Color.white);
            var dot=Child(box,"Recorded ball marker");
            var piece=new Parts(this,dot);
            piece.Part(crimson).Ellipsoid(Vector3.zero,Vector3.one*.022f,Quaternion.identity,8,3);
            piece.Save();
            operations.replayMarker=dot;
        }

        void BuildBroadcast(GameObject source)
        {
            foreach(int end in new[]{-1,1})
            {
                var group=Child(root,end<0?"South compact broadcast position":"North compact broadcast position");
                var b=new Parts(this,group);
                float baseY=end<0?1.12f:.90f;
                var center=new Vector3(-19.0f,baseY,end*8.70f);
                b.Bevel(graphite,center+new Vector3(0,-.054f,0),new Vector3(2.70f,.118f,2.12f),.035f);
                b.Floor(rubber,center+Vector3.up*.007f,2.61f,2.03f);
                foreach(float z in new[]{-.96f,.96f})
                {
                    foreach(float x in new[]{-1.20f,.60f})
                    {
                        var foot=center+new Vector3(x,0,z);
                        b.Tube(rail,foot+Vector3.down*(baseY-.71f),foot+Vector3.up*.94f,.023f);
                        b.Bevel(rail,foot+Vector3.down*(baseY-.735f),new Vector3(.14f,.048f,.14f));
                    }
                    b.Tube(rail,center+new Vector3(-1.20f,.92f,z),center+new Vector3(.60f,.92f,z),.025f);
                    b.Tube(graphite,center+new Vector3(-1.20f,.36f,z),center+new Vector3(.60f,.36f,z),.017f);
                }
                int steps=end<0?2:1;
                for(int s=1;s<=steps;s++)
                {
                    float height=(baseY-.70f)*s/(steps+1);
                    b.Bevel(graphite,new Vector3(center.x-1.38f-(steps-s+.5f)*.25f,.70f+height*.50f,center.z),
                        new Vector3(.27f,height,.83f),.023f);
                }
                var casePoint=center+new Vector3(.36f,.21f,-.76f);
                b.Bevel(graphite,casePoint,new Vector3(.62f,.41f,.36f),.038f);
                b.Box(rail,casePoint+new Vector3(0,.17f,.184f),new Vector3(.53f,.018f,.021f));
                for(int i=0;i<2;i++) b.Box(rail,casePoint+new Vector3(i*.31f-.16f,.11f,.187f),new Vector3(.055f,.053f,.012f));
                b.Tube(graphite,center+new Vector3(-1.11f,.022f,.62f),center+new Vector3(.52f,.023f,.61f),.015f);
                b.Save();
                Vector3 forward=new Vector3(1,0,-end*.42f).normalized;
                var cameraBase=Child(group,"Pedestal mount");
                cameraBase.localPosition=center+new Vector3(.42f,.014f,0);
                cameraBase.localRotation=Quaternion.LookRotation(forward);
                var support=new Parts(this,cameraBase);
                for(int i=0;i<3;i++)
                {
                    float angle=i*Mathf.PI*2/3+.5f;
                    var foot=new Vector3(.47f*Mathf.Cos(angle),.026f,.47f*Mathf.Sin(angle));
                    var neck=new Vector3(0,1.02f,0);
                    support.Tube(graphite,foot,neck,.026f);
                    support.Tube(rail,Vector3.Lerp(foot,neck,.22f),Vector3.Lerp(foot,neck,.57f),.019f);
                    support.Box(rail,foot,new Vector3(.110f,.033f,.090f));
                    support.Tube(graphite,Vector3.Lerp(foot,neck,.15f),new Vector3(0,.41f,0),.013f);
                }
                support.Tube(rail,new Vector3(0,.78f,0),new Vector3(0,1.13f,0),.048f,12);
                support.Bevel(graphite,new Vector3(0,1.11f,0),new Vector3(.28f,.105f,.23f),.035f);
                support.Save();
                var pan=Child(cameraBase,"Pan and tilt head");
                pan.localPosition=new Vector3(0,1.17f,0);
                var camera=new Parts(this,pan);
                camera.Bevel(graphite,new Vector3(0,.12f,0),new Vector3(.32f,.265f,.46f),.045f);
                camera.Bevel(blue,new Vector3(0,.228f,-.06f),new Vector3(.262f,.15f,.35f),.036f);
                camera.Bevel(graphite,new Vector3(0,.34f,-.065f),new Vector3(.21f,.048f,.21f),.017f);
                for(int k=0;k<6;k++)
                    camera.Box(rail,new Vector3(.164f,.165f,-.19f+k*.043f),new Vector3(.009f,.036f,.016f));
                camera.Tube(graphite,new Vector3(0,.105f,.20f),new Vector3(0,.105f,.53f),.097f,12);
                camera.Tube(rail,new Vector3(0,.105f,.36f),new Vector3(0,.105f,.402f),.101f,12);
                camera.Tube(darkLens,new Vector3(0,.105f,.51f),new Vector3(0,.105f,.535f),.077f,14);
                camera.Box(rail,new Vector3(0,.25f,.055f),new Vector3(.056f,.13f,.075f));
                camera.Bevel(graphite,new Vector3(0,.35f,-.02f),new Vector3(.225f,.13f,.055f),.017f);
                camera.Box(screenGreen,new Vector3(0,.35f,-.051f),new Vector3(.185f,.091f,.010f));
                camera.Box(crimson,new Vector3(.072f,.339f,.011f),new Vector3(.037f,.018f,.010f));
                camera.Tube(graphite,new Vector3(.13f,-.02f,-.08f),new Vector3(.25f,-.145f,-.54f),.020f);
                camera.Tube(rail,new Vector3(.10f,.005f,-.13f),new Vector3(.18f,-.085f,-.38f),.010f);
                camera.Save();
                var op=AddStaff(source,group,cameraBase.localPosition-forward*.79f+new Vector3(0,-.006f,0),
                    forward,false,end<0?4:5,Vector3.zero,false);
                op.tilt=pan;
                staff.Add(op);
            }
        }

        void BuildTimingUnits()
        {
            var group=Child(root,"Four poolside possession timers");
            var b=new Parts(this,group);
            foreach(int side in new[]{-1,1})
            foreach(int end in new[]{-1,1})
            {
                var pos=new Vector3(side*15.89f,1.99f,end*23.9f);
                var forward=new Vector3(-side*.92f,0,-end*.55f).normalized;
                var rotation=Quaternion.LookRotation(forward);
                b.Bevel(graphite,new Vector3(pos.x,.758f,pos.z),new Vector3(.54f,.108f,.46f),.038f,rotation);
                b.Tube(rail,new Vector3(pos.x,.79f,pos.z),new Vector3(pos.x,1.68f,pos.z),.048f,10);
                b.Bevel(graphite,pos,new Vector3(.90f,.64f,.26f),.058f,rotation);
                b.Bevel(rail,pos+forward*.128f,new Vector3(.84f,.57f,.044f),.025f,rotation);
                var face=pos+forward*.153f;
                timingFaces.Add(TimingFace(group,$"Possession display {side} {end}",face,forward,.772f,.500f));
                Label(group,"SHOT   /   GAME",face+forward*.005f+Vector3.up*.269f,forward,.77f,.36f,Color.white);
                for(int i=0;i<4;i++)
                    b.Box(rail,pos+rotation*new Vector3(.45f,.087f*i-.15f,0),new Vector3(.009f,.022f,.153f),rotation);
                b.Tube(graphite,new Vector3(pos.x,.714f,pos.z),new Vector3(pos.x+side*.62f,.714f,pos.z),.014f);
            }
            b.Save();
        }

        Renderer TimingFace(Transform group,string name,Vector3 p,Vector3 front,float width,float height)
        {
            var mesh=new ChampionshipArenaMesh();
            // The U axis follows the viewer's right from in front of the equipment.
            Panel(mesh,p,front,width,height,new Vector2(1,0));
            return Draw(group,name,mesh,timing);
        }

        void Chair(Parts b,Vector3 p,Quaternion rotation)
        {
            Vector3 Local(float x,float y,float z)=>p+rotation*new Vector3(x,y,z);
            b.Bevel(graphite,Local(0,.45f,0),new Vector3(.51f,.075f,.47f),.026f,rotation);
            b.Bevel(blue,Local(0,.70f,-.225f),new Vector3(.48f,.39f,.085f),.033f,rotation);
            foreach(int side in new[]{-1,1})
            {
                b.Tube(rail,Local(side*.225f,.02f,.23f),Local(side*.20f,.43f,.17f),.019f);
                b.Tube(rail,Local(side*.228f,.02f,-.27f),Local(side*.21f,.88f,-.24f),.019f);
                b.Tube(graphite,Local(side*.227f,.07f,-.252f),Local(side*.22f,.07f,.22f),.018f);
            }
        }

        CompetitionVenueOperations.Station AddStaff(GameObject prefab,Transform parent,Vector3 p,Vector3 forward,bool seated,
            int index,Vector3 monitor,bool replay)
        {
            var actor=Object.Instantiate(prefab,parent);
            actor.name=seated?new[]{"Period timekeeper","Possession operator","Match secretary","Replay operator"}[index]:
                index==4?"South camera operator":"North camera operator";
            actor.transform.SetPositionAndRotation(p,Quaternion.LookRotation(forward));
            actor.transform.localScale=Vector3.one*(.87f+index%4*.021f);
            var old=actor.GetComponent<ProfessionalRefereePose>();
            if(old!=null) Object.DestroyImmediate(old);
            var a=actor.GetComponent<Animator>();
            a.enabled=false;
            foreach(var r in actor.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.shadowCastingMode=ShadowCastingMode.Off;
                if(!seated || index==1 || index==3)
                {
                    var tint=seated ? new Color(.84f,.91f,.96f) :
                        index==4 ? new Color(.74f,.81f,.85f) : new Color(.89f,.83f,.78f);
                    r.sharedMaterial=Lit(actor.name+" cloth and skin finish", "Competition Polymer",tint,.29f);
                    foreach(string property in new[]{"_BaseMap","_BumpMap","_MetallicGlossMap"})
                        r.sharedMaterial.SetTexture(property,prefab.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial.GetTexture(property));
                    r.sharedMaterial.EnableKeyword("_NORMALMAP");
                }
            }
            Transform Bone(HumanBodyBones bone)=>a.GetBoneTransform(bone);
            var hips=Bone(HumanBodyBones.Hips);
            var head=Bone(HumanBodyBones.Head);
            if(seated) actor.transform.position+=Vector3.up*(p.y+.51f-hips.position.y);
            var torso=Bone(HumanBodyBones.Chest);
            if(torso!=null) torso.rotation=Quaternion.AngleAxis(seated?6+index%3:5,actor.transform.right)*torso.rotation;
            for(int side=-1;side<=1;side+=2)
            {
                bool left=side<0;
                var across=actor.transform.right*side;
                var thigh=Bone(left?HumanBodyBones.LeftUpperLeg:HumanBodyBones.RightUpperLeg);
                var calf=Bone(left?HumanBodyBones.LeftLowerLeg:HumanBodyBones.RightLowerLeg);
                var foot=Bone(left?HumanBodyBones.LeftFoot:HumanBodyBones.RightFoot);
                var toe=Bone(left?HumanBodyBones.LeftToes:HumanBodyBones.RightToes);
                if(seated)
                {
                    Aim(thigh,calf,forward+across*.13f-Vector3.up*.19f);
                    Aim(calf,foot,forward*.20f-Vector3.up);
                    Aim(foot,toe,forward-Vector3.up*.12f);
                }
                var upper=Bone(left?HumanBodyBones.LeftUpperArm:HumanBodyBones.RightUpperArm);
                var lower=Bone(left?HumanBodyBones.LeftLowerArm:HumanBodyBones.RightLowerArm);
                var hand=Bone(left?HumanBodyBones.LeftHand:HumanBodyBones.RightHand);
                Aim(upper,lower,forward*(seated?.78f:.59f)+across*.16f-Vector3.up);
                Aim(lower,hand,forward+(seated?.18f:.32f)*Vector3.up-across*.24f);
                Aim(hand,Bone(left?HumanBodyBones.LeftMiddleProximal:HumanBodyBones.RightMiddleProximal),
                    forward-Vector3.up*.11f);
            }
            return new CompetitionVenueOperations.Station{actor=actor.transform,head=head, hand=Bone(HumanBodyBones.RightHand),
                monitor=monitor,seated=seated,replay=replay};
        }

        static void Aim(Transform joint,Transform next,Vector3 direction)
        {
            if(joint!=null && next!=null && (next.position-joint.position).sqrMagnitude>.000001f)
                joint.rotation=Quaternion.FromToRotation(next.position-joint.position,direction)*joint.rotation;
        }
    }
}

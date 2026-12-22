using System.Collections.Generic;
using TMPro;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo
{
    // Reversible fit-out on the two existing CompetitionVenueBlueIdentity portal bays.
    // Baked vertex gradients, one shared material, no colliders or realtime lights.
    internal sealed class PrematchGallery
    {
        readonly List<Vector3> vertices=new();
        readonly List<Color> colors=new();
        readonly List<int> indices=new();
        readonly List<Mesh> meshes=new();
        readonly Material ink;
        readonly Transform root, ball, stand;
        readonly Vector3 seat;
        readonly float radius;
        readonly Color navy=new(.027f,.084f,.19f), ice=new(.50f,.81f,.98f), cyan=new(.02f,.58f,.87f);
        public bool Collected { get; private set; }
        public Vector3 Pickup => seat;

        public PrematchGallery(Transform parent,VenueIntroductionAnchors anchors, PrematchTeamIdentity blue,
            PrematchTeamIdentity white, TMP_FontAsset font, BallController source, Vector3 centre, bool premium)
        {
            root=new GameObject("Championship entrance").transform;
            root.SetParent(parent,false);
            ink=new Material(Resources.Load<Shader>("WPSGallery"));
            if (anchors.championshipEntrance == null)
            {
                Bay(anchors.blueEntranceRoute[1].position,-1,blue);
                Bay(anchors.whiteEntranceRoute[1].position,1,white);
                Bake(root);
            }
            if(!premium) return;
            var visual=source.transform.Find("Visual");
            if(!visual || !visual.TryGetComponent<MeshFilter>(out var filter)) return;
            radius=source.Radius;
            seat=centre+new Vector3(.77f,1.12f,-1.52f);
            stand=new GameObject("WPS match ball cradle").transform;
            stand.SetParent(root,false);
            Vector3 basePoint=seat-Vector3.up*1.12f;
            for(int i=0;i<24;i++)
            {
                Vector3 a=Quaternion.Euler(0,15*i,0)*Vector3.forward;
                Vector3 b=Quaternion.Euler(0,15*(i+1),0)*Vector3.forward;
                void Ring(float lower,float upper,float r1,float r2,Color c,Color d)
                {
                    var lo=basePoint+Vector3.up*lower;
                    var hi=basePoint+Vector3.up*upper;
                    Quad(lo+a*r1,lo+b*r1,hi+b*r2,hi+a*r2,c,d);
                }
                Ring(0,.065f,.25f,.21f,navy,ice);
                Ring(.065f,.90f,.21f,.12f,navy,cyan);
                Ring(.90f,.945f,.12f,.155f,ice,Color.white);
                Ring(.945f,1.12f-radius+.019f,.155f,.066f,navy,cyan);
            }
            Bake(stand);
            Label(stand,font,"WPS",basePoint+new Vector3(.04f,.71f,.145f),.106f,16);
            ball=new GameObject("Ceremonial competition ball").transform;
            ball.SetParent(stand,false);
            ball.position=seat;
            var model=new GameObject("Match ball surface",typeof(MeshFilter),typeof(MeshRenderer));
            model.transform.SetParent(ball,false);
            model.transform.localScale=visual.lossyScale;
            model.transform.localPosition=-Vector3.Scale(filter.sharedMesh.bounds.center,visual.lossyScale);
            model.GetComponent<MeshFilter>().sharedMesh=filter.sharedMesh;
            model.GetComponent<MeshRenderer>().sharedMaterials=visual.GetComponent<MeshRenderer>().sharedMaterials;

            void Bay(Vector3 entrance,int side,PrematchTeamIdentity team)
            {
                float x=entrance.x, z=entrance.z+1.34f;
                Color accent=Color.Lerp(cyan,team.accent,.47f);
                for(int i=0;i<5;i++)
                {
                    float bay=z-.92f-i*1.86f;
                    // White ceiling tiles and luminous seams flank the existing inset housings.
                    foreach(int edge in new[]{-1,1})
                    {
                        float rail=x+edge*1.38f;
                        var o=new Vector3(rail,3.20f,bay);
                        Panel(o,Vector3.right*.045f,Vector3.forward*1.8f,Color.white,ice);
                        Panel(o+Vector3.right*(edge*.23f),Vector3.right*.38f,Vector3.forward*1.8f,ice,navy);
                        Panel(new Vector3(rail,.731f,bay),Vector3.right*.055f,Vector3.forward*1.80f,ice,cyan);
                        for(int j=0;j<5;j++)
                            Panel(new Vector3(rail-edge*.15f,.732f,bay+j*.32f-.65f),Vector3.right*.13f,Vector3.forward*.023f,cyan,ice);
                    }
                    Panel(new Vector3(x,3.205f,bay),Vector3.right*2.06f,Vector3.forward*.085f,Color.white,Color.white);
                    for(int j=0;j<2;j++)
                    {
                        // Keep the stair landing on the outside wall open.
                        float wall=side*(j==0?.77f:7.26f);
                        var p=new Vector3(wall,1.98f,bay);
                        Panel(p,Vector3.forward*1.84f,Vector3.up*2.44f,navy,ice);
                        p.x+=side*(j==0?.012f:-.012f);
                        Panel(p,Vector3.forward*1.84f,Vector3.up*1.75f,accent,Color.white);
                        for(int wave=0;wave<3;wave++)
                        {
                            float height=1.55f+.105f*wave;
                            float Wave(float depth)=>height+.23f*Mathf.Sin(depth*1.47f);
                            for(int n=0;n<8;n++)
                            {
                                float t=bay-.93f+n*.2325f;
                                float wx=p.x+side*(j==0?.01f:-.01f);
                                Vector3 a=new(wx,Wave(t),t), b=new(wx,Wave(t+.2325f),t+.2325f);
                                Quad(a,b,b+Vector3.up*.055f,a+Vector3.up*.055f,navy,navy);
                            }
                        }
                    }
                }
                foreach(int edge in new[]{-1,1})
                {
                    Panel(new Vector3(x+edge*1.69f,1.87f,z+.29f),Vector3.right*.10f,Vector3.up*2.25f,cyan,ice);
                    Panel(new Vector3(x+edge*1.69f,1.87f,z-.21f),Vector3.right*.11f,Vector3.up*2.25f,ice,Color.white);
                }
                Panel(new Vector3(x,3.15f,z-.24f),Vector3.right*3.48f,Vector3.up*.30f,navy,cyan);
                Label(root,font,"WPS   /   "+team.displayName,new Vector3(x,3.14f,z-.26f),.166f,180);
                Panel(new Vector3(x,3.15f,z+.38f),Vector3.right*3.46f,Vector3.up*.29f,navy,accent);
                Label(root,font,"WPS   /   "+team.displayName,new Vector3(x,3.14f,z+.40f),.17f,0);
            }
        }

        public void Sample(PreMatchStage stage,float t, CeremonyPalm hand, Vector3 feet)
        {
            if(!ball) return;
            stand.gameObject.SetActive(stage is PreMatchStage.ArenaIntro or PreMatchStage.TeamWalkout or PreMatchStage.FormalLineup or PreMatchStage.TeamApplause or PreMatchStage.CaptainExchange or PreMatchStage.CaptainGreetings);
            if(!stand.gameObject.activeSelf || hand==null || !hand.Ready) return;
            float reach=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.55f,1.49f,t));
            if(reach<=0) return;
            float lift=Collected ? Mathf.SmoothStep(0,1,Mathf.InverseLerp(1.62f,2.42f,t)) : 0f;
            Vector3 normal=Vector3.Slerp(new Vector3(.52f,.78f,.35f).normalized,Vector3.up,lift);
            Vector3 target=Vector3.Lerp(seat,feet+new Vector3(.32f,1.22f,.30f),lift);
            target.y+=.095f*Mathf.Sin(lift*Mathf.PI);
            hand.Align(target-normal*radius,normal,Vector3.forward,feet+new Vector3(.65f,.81f,-.18f),reach,.98f,true);
            hand.Close(reach*(.26f+.28f*lift));
            var grip=hand.Position+hand.Normal*radius;
            if(!Collected && reach>.99f && Vector3.Distance(grip,seat)<.028f) Collected=true;
            if(Collected) ball.position=grip;
        }

        void Panel(Vector3 p,Vector3 width,Vector3 height,Color a,Color b)
        {
            var origin=p-(width+height)*.5f;
            Quad(origin,origin+width,origin+width+height,origin+height,a,b);
        }

        void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color low,Color high)
        {
            int i=vertices.Count;
            vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);
            colors.Add(low);colors.Add(low);colors.Add(high);colors.Add(high);
            indices.Add(i);indices.Add(i+1);indices.Add(i+2);
            indices.Add(i);indices.Add(i+2);indices.Add(i+3);
        }

        void Bake(Transform owner)
        {
            var mesh=new Mesh {name="Entrance trim"};
            meshes.Add(mesh);
            mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(indices,0);
            owner.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=owner.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=ink;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            vertices.Clear();colors.Clear();indices.Clear();
        }

        static void Label(Transform parent,TMP_FontAsset font,string value,Vector3 position,float size,float yaw)
        {
            var label=new GameObject("Event lettering",typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            label.transform.SetParent(parent,false);
            label.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw+180f,0));
            label.font=font;
            label.alignment=TextAlignmentOptions.Center;
            label.fontSize=size*10;
            label.text=value;
        }

        public void Dispose()
        {
            foreach(var mesh in meshes) Object.Destroy(mesh);
            Object.Destroy(ink);
        }
    }
}
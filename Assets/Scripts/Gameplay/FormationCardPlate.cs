using UnityEngine;
using UnityEngine.UI;

namespace ToduStudios.WaterPolo
{
    /// <summary>Original beveled card silhouette in a single world-space UI mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class FormationCardPlate : MaskableGraphic
    {
        static readonly Vector2[] Outline =
        {
            new(.12f,1f), new(.88f,1f), new(1f,.885f), new(1f,.22f),
            new(.82f,.09f), new(.50f,0f), new(.18f,.09f), new(0f,.22f), new(0f,.885f)
        };
        Color accent, edge;

        public void Configure(Color team, Color highlight)
        {
            accent=team;
            edge=highlight;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect=rectTransform.rect;
            AddRing(1f,Color.Lerp(edge,Color.white,.25f),edge*.47f);
            AddRing(.947f,new Color(.06f,.10f,.16f),new Color(.014f,.027f,.048f));
            AddRing(.88f,Color.Lerp(new Color(.05f,.10f,.15f),accent,.29f),new Color(.028f,.061f,.105f));
            for(int i=0;i<Outline.Length-2;i++)
                mesh.AddTriangle(Outline.Length*2,Outline.Length*2+i+1,Outline.Length*2+i+2);

            void AddRing(float scale, Color top, Color bottom)
            {
                int start=mesh.currentVertCount;
                int count=Outline.Length;
                for(int i=0;i<count;i++)
                {
                    Vector2 normalized=Vector2.Lerp(new Vector2(.5f,.5f),Outline[i],scale);
                    var point=new Vector2(rect.xMin+rect.width*normalized.x,rect.yMin+rect.height*normalized.y);
                    Color shade=Color.Lerp(bottom,top,normalized.y);
                    shade.a=1f;
                    mesh.AddVert(point,shade,Vector2.zero);
                    if(start==0) continue;
                    int next=(i+1)%count;
                    mesh.AddTriangle(start-count+i,start-count+next,start+next);
                    mesh.AddTriangle(start-count+i,start+next,start+i);
                }
            }
        }
    }
}

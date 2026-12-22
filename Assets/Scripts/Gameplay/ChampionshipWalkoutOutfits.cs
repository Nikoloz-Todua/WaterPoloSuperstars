using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Athlete=ToduStudios.WaterPolo.PrematchCast.Athlete;
using Object=UnityEngine.Object;

namespace ToduStudios.WaterPolo
{
    /// <summary>Presentation-only fitted clothing, sharing the copied athlete's production skin palette.</summary>
    internal sealed class ChampionshipWalkoutOutfits : IDisposable
    {
        sealed class Outfit
        {
            public Athlete Actor;
            public SkinnedMeshRenderer Body,Garment;
            public TMP_Text Back,Front;
            public SpriteRenderer Crest;
            public int[] Shapes;
            public float[] AppliedWeights;
        }
        readonly List<Outfit> outfits=new(14);
        readonly Material[] jackets=new Material[2];
        readonly Texture2D[] graphics=new Texture2D[2];
        readonly Material slides;
        public ChampionshipWalkoutOutfits(PrematchCast cast,PrototypeTeam home,PrematchTeamIdentity homeTeam,PrematchTeamIdentity awayTeam,TMP_FontAsset font)
        {
            slides=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Championship slide sandals"};
            slides.SetColor("_BaseColor",new Color(.025f,.05f,.11f));slides.SetFloat("_Smoothness",.12f);
            for(int side=0;side<2;side++)
            {
                var team=side==(int)home?homeTeam:awayTeam;
                var baseColor=Color.Lerp(team.accent,new Color(.035f,.065f,.17f),.52f);
                if(team.accent.grayscale>.83f)baseColor=Color.Lerp(team.accent,new Color(.62f,.72f,.84f),.45f);
                graphics[side]=Artwork(baseColor);
                var material=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=team.displayName+" ceremonial jacket"};
                material.SetColor("_BaseColor",Color.white);material.SetTexture("_BaseMap",graphics[side]);material.SetFloat("_Smoothness",.12f);
                material.EnableKeyword("_EMISSION");material.SetTexture("_EmissionMap",graphics[side]);material.SetColor("_EmissionColor",Color.white*.16f);
                jackets[side]=material;
                foreach(var actor in cast.StartingLine((PrototypeTeam)side))
                {
                    var body=actor.BodyRenderer;
                    var mesh=Resources.Load<Mesh>("ChampionshipWalkoutKit/"+actor.AppearanceId);
                    if(!body||!mesh||mesh.bindposeCount!=body.bones.Length)continue;
                    var node=new GameObject("Presentation jacket and slides",typeof(SkinnedMeshRenderer));
                    node.transform.SetParent(body.transform.parent,false);
                    node.transform.SetLocalPositionAndRotation(body.transform.localPosition,body.transform.localRotation);node.transform.localScale=body.transform.localScale;
                    var garment=node.GetComponent<SkinnedMeshRenderer>();
                    garment.sharedMesh=mesh;garment.bones=body.bones;garment.rootBone=body.rootBone;garment.localBounds=body.localBounds;
                    garment.quality=body.quality;garment.sharedMaterials=new[]{material,slides};garment.shadowCastingMode=ShadowCastingMode.Off;garment.receiveShadows=true;
                    var outfit=new Outfit{Actor=actor,Body=body,Garment=garment,Shapes=new int[mesh.blendShapeCount],AppliedWeights=new float[mesh.blendShapeCount]};
                    for(int i=0;i<outfit.Shapes.Length;i++)outfit.Shapes[i]=body.sharedMesh.GetBlendShapeIndex(mesh.GetBlendShapeName(i));
                    var ink=baseColor.grayscale>.65f?new Color(.035f,.07f,.20f):Color.white;
                    outfit.Back=Label(node.transform,font,string.IsNullOrWhiteSpace(team.emblem)?team.displayName:team.emblem,ink,.30f,.095f);
                    if(team.crest)
                    {
                        outfit.Crest=new GameObject("Team chest crest",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
                        outfit.Crest.transform.SetParent(node.transform,false);outfit.Crest.sprite=team.crest;
                    }
                    else outfit.Front=Label(node.transform,font,"WPS",ink,.11f,.045f);
                    outfits.Add(outfit);node.SetActive(false);
                }
            }
        }
        static TMP_Text Label(Transform parent,TMP_FontAsset font,string code,Color ink,float width,float height)
        {
            var text=new GameObject("Walkout team lettering",typeof(TextMeshPro)).GetComponent<TextMeshPro>();
            text.transform.SetParent(parent,false);text.font=font;text.text=code.ToUpperInvariant();text.color=ink;
            text.fontSize=height*10f;text.enableAutoSizing=true;text.fontSizeMin=.25f;text.fontSizeMax=height*11f;
            text.rectTransform.sizeDelta=new Vector2(width,height);text.alignment=TextAlignmentOptions.Center;
            text.fontStyle=FontStyles.Bold;text.textWrappingMode=TextWrappingModes.NoWrap;return text;
        }
        static Texture2D Artwork(Color color)
        {
            const int size=256;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Original championship zipper and stripes",wrapMode=TextureWrapMode.Repeat};
            var pixels=new Color32[size*size];
            Color rib=Color.Lerp(color,new Color(.025f,.04f,.10f),.35f);
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)
            {
                float u=(x+.5f)/size,v=(y+.5f)/size;
                float zipper=Mathf.Abs(u-.5f),edge=Mathf.Min(u,1-u);
                Color c=Color.Lerp(color,rib,(v<.055f||v>.94f)?.8f:.04f);
                if(zipper<.016f)c=rib;
                if(zipper<.006f)c=Color.white;
                if(v>.13f&&v<.76f&&(Mathf.Abs(edge-.028f)<.005f||Mathf.Abs(edge-.046f)<.005f||edge<.004f))c=Color.white;
                if(v>.12f&&v<.9f&&(Mathf.Abs(u-.25f)<.011f||Mathf.Abs(u-.75f)<.011f))c=Color.Lerp(Color.white,color,.11f);
                pixels[y*size+x]=c;
            }
            texture.SetPixels32(pixels);texture.Apply(true,true);return texture;
        }
        public void Present(PreMatchStage stage,bool draw)
        {
            bool dressed=stage is PreMatchStage.TeamWalkout or PreMatchStage.FormalLineup or PreMatchStage.CaptainExchange or PreMatchStage.CaptainGreetings;
            foreach(var outfit in outfits)
            {
                bool visible=dressed&&outfit.Actor.Root.gameObject.activeSelf;
                outfit.Garment.gameObject.SetActive(visible);
                if(!visible||!draw)continue;
                var actor=outfit.Actor;var root=actor.Root;
                for(int i=0;i<outfit.Shapes.Length;i++)if(outfit.Shapes[i]>=0)
                {
                    float weight=outfit.Body.GetBlendShapeWeight(outfit.Shapes[i]);
                    if(Mathf.Abs(weight-outfit.AppliedWeights[i])<.01f)continue;
                    outfit.Garment.SetBlendShapeWeight(i,weight);outfit.AppliedWeights[i]=weight;
                }
                Vector3 chest=actor.Chest.position;
                outfit.Back.transform.SetPositionAndRotation(chest-root.forward*.145f+Vector3.up*.075f,Quaternion.LookRotation(root.forward));
                var patch=chest+root.forward*.19f-root.right*.115f+Vector3.up*.075f;
                if(outfit.Front)outfit.Front.transform.SetPositionAndRotation(patch,Quaternion.LookRotation(-root.forward));
                if(outfit.Crest)
                {
                    outfit.Crest.transform.SetPositionAndRotation(patch,Quaternion.LookRotation(-root.forward));
                    outfit.Crest.transform.localScale=Vector3.one*(.075f/Mathf.Max(.01f,outfit.Crest.sprite.bounds.size.y));
                }
            }
        }
        public void Dispose()
        {
            foreach(var material in jackets)Object.Destroy(material);foreach(var texture in graphics)Object.Destroy(texture);Object.Destroy(slides);
        }
    }
}

using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ToduStudios.WaterPolo.Hub.HubWidgets;

namespace ToduStudios.WaterPolo
{
    /// <summary>Original screen-space WPS graphics sampled by the existing presentation clock.</summary>
    internal sealed class ChampionshipBroadcastGraphics : IDisposable
    {
        readonly RectTransform root, main, emblem, sport, title, motif, fixture, teamA, teamB, lineup;
        readonly CanvasGroup whole, identity, lineupGroup;
        readonly TMP_Text lineupName, lineupCode;
        readonly Image lineupCrest, lineupAccent;
        readonly Color dark=new(.012f,.071f,.18f), teal=new(.025f,.23f,.26f), mint=new(.80f,.93f,.92f), ink=new(.035f,.10f,.22f);
        readonly TMP_FontAsset font;

        public ChampionshipBroadcastGraphics(RectTransform parent,TMP_FontAsset font,PrematchTeamIdentity home,PrematchTeamIdentity away,string stage,bool studio)
        {
            this.font=font;
            root=Rect(parent,"Championship broadcast graphics",0,studio?.115f:0,1,studio?.885f:1);
            root.SetAsFirstSibling();whole=root.gameObject.AddComponent<CanvasGroup>();whole.blocksRaycasts=false;whole.interactable=false;
            main=Block(root,"Main title bar",.21f,.17f,.62f,.11f,dark);
            main.pivot=new Vector2(0,.5f);
            emblem=Block(root,"WPS emblem",.13f,.13f,.08f,.15f,teal);
            var mark=Rect(emblem,"Original water polo emblem",.18f,.29f,.64f,.64f).gameObject.AddComponent<ChampionshipMarkGraphic>();
            mark.color=new Color(.42f,.92f,.90f);mark.raycastTarget=false;
            Letter(emblem,"WPS","WPS",.05f,.055f,.90f,.23f,23,new Color(.42f,.92f,.90f),TextAlignmentOptions.Center);
            sport=Block(root,"Sport tab",.21f,.28f,.11f,.04f,teal);
            Letter(sport,"Sport","WATER POLO",.065f,0,.91f,1,24,Color.white);
            title=Rect(root,"Title",.222f,.17f,.45f,.11f);
            Letter(title,"Event","MEN'S WATER POLO",0,.10f,1,.80f,48,Color.white).fontStyle=FontStyles.Bold;
            motif=Block(root,"Geometric broadcast end",.68f,.17f,.15f,.11f,new Color(.027f,.33f,.36f));
            for(int i=0;i<5;i++)
            {
                var stripe=Block(motif,"Diagonal stripe",.10f+i*.17f,.12f,.08f,.76f,i%2==0?new Color(.20f,.77f,.72f):new Color(.015f,.19f,.24f));
                stripe.localRotation=Quaternion.Euler(0,0,-25f);
            }
            identity=emblem.gameObject.AddComponent<CanvasGroup>();
            fixture=Block(root,"Match stage",.21f,.13f,.59f,.04f,teal);
            Letter(fixture,"Stage",string.IsNullOrWhiteSpace(stage)?"QUICK MATCH":stage.ToUpperInvariant(),.021f,0,.96f,1,24,Color.white);
            teamA=TeamRow(home,.08f);teamB=TeamRow(away,.03f);
            lineup=Block(root,"Team lineup lower third",.20f,.085f,.60f,.092f,dark);lineupGroup=lineup.gameObject.AddComponent<CanvasGroup>();
            lineupAccent=Block(lineup,"Team accent",0,0,.015f,1,home.accent).GetComponent<Image>();
            lineupCrest=Badge(lineup,"Crest",.025f,.09f,.10f,.82f);
            lineupCode=Letter(lineup,"Code","",.025f,.1f,.10f,.8f,30,Color.white,TextAlignmentOptions.Center);
            lineupName=Letter(lineup,"Team name","",.15f,.07f,.80f,.86f,44,Color.white);lineupName.fontStyle=FontStyles.Bold;
            Present(PreMatchStage.Complete,0,home,away);
        }

        RectTransform TeamRow(PrematchTeamIdentity team,float bottom)
        {
            var row=Block(root,team.displayName,.21f,bottom,.59f,.05f,mint);
            Block(row,"Team colour",0,0,.014f,1,team.accent);
            var badge=Badge(row,"Team crest",.022f,.08f,.065f,.84f);badge.sprite=team.crest;badge.enabled=team.crest!=null;
            if(!team.crest)Letter(row,"Team code",team.emblem,.022f,.08f,.065f,.84f,24,ink,TextAlignmentOptions.Center);
            Letter(row,"Team name",team.displayName.ToUpperInvariant(),.105f,.06f,.87f,.88f,30,ink).fontStyle=FontStyles.Bold;
            return row;
        }
        static RectTransform Block(Transform parent,string name,float x,float y,float w,float h,Color color)
        {var r=Rect(parent,name,x,y,w,h);var graphic=r.gameObject.AddComponent<Image>();graphic.color=color;graphic.raycastTarget=false;return r;}
        static Image Badge(Transform parent,string name,float x,float y,float w,float h)
        {var i=Rect(parent,name,x,y,w,h).gameObject.AddComponent<Image>();i.raycastTarget=false;i.preserveAspect=true;return i;}
        TMP_Text Letter(Transform parent,string key,string text,float x,float y,float w,float h,float size,Color color,TextAlignmentOptions align=TextAlignmentOptions.Left)
        {var label=Text(parent,key,text,x,y,w,h,size,color,align);label.font=font;label.fontSizeMin=10;label.textWrappingMode=TextWrappingModes.NoWrap;return label;}
        static float Ease(float t)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
        static void Reveal(RectTransform r,float value)
        {r.gameObject.SetActive(value>0f);r.pivot=new Vector2(.5f,1);r.localScale=new Vector3(1,Mathf.Max(.001f,value),1);}
        static void Alpha(RectTransform r,float a)
        {var group=r.GetComponent<CanvasGroup>();if(!group)group=r.gameObject.AddComponent<CanvasGroup>();group.alpha=a;r.gameObject.SetActive(a>0f);}
        public void Present(PreMatchStage stage,float t,PrematchTeamIdentity home,PrematchTeamIdentity away)
        {
            bool intro=stage==PreMatchStage.ArenaIntro;
            float fade=intro?1-Ease((t-8f)/.8f):0;
            main.gameObject.SetActive(intro&&t>.3f&&fade>0);
            main.localScale=new Vector3(Mathf.Max(.001f,Ease((t-.3f)/.7f)),1,1);
            Alpha(main,fade);main.gameObject.SetActive(intro&&t>.3f&&fade>0);
            float labels=intro?Ease((t-1f)/.8f)*fade:0;
            identity.alpha=labels;emblem.gameObject.SetActive(labels>0);Alpha(sport,labels);Alpha(title,labels);Alpha(motif,labels);
            Reveal(fixture,intro?Ease((t-2.5f)/.24f)*fade:0);Reveal(teamA,intro?Ease((t-2.72f)/.24f)*fade:0);Reveal(teamB,intro?Ease((t-2.96f)/.24f)*fade:0);
            bool first=stage==PreMatchStage.FormalLineup&&t>=3f&&t<5.5f;
            bool second=stage==PreMatchStage.FormalLineup&&t>=6f&&t<7.7f;
            var team=first?home:away;
            float weight=first?Ease((t-3f)/.28f)*(1-Ease((t-5f)/.42f)):second?Ease((t-6f)/.28f)*(1-Ease((t-7.28f)/.42f)):0;
            lineup.gameObject.SetActive(weight>0);lineupGroup.alpha=weight;
            lineup.anchoredPosition=new Vector2(-70f*(1-weight),0);
            if(first||second){lineupName.text=team.displayName.ToUpperInvariant();lineupAccent.color=team.accent;lineupCrest.sprite=team.crest;lineupCrest.enabled=team.crest!=null;lineupCode.text=team.emblem;lineupCode.enabled=team.crest==null;}
        }
        public void Dispose(){if(root){root.gameObject.SetActive(false);UnityEngine.Object.Destroy(root.gameObject);}}
    }

    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ChampionshipMarkGraphic : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();var rect=GetPixelAdjustedRect();float size=Mathf.Min(rect.width,rect.height),r=size*.41f;
            Vector2 center=rect.center;float thickness=Mathf.Max(1f,size*.025f);
            void Line(Vector2 a,Vector2 b)
            {
                var d=(b-a).normalized;var side=new Vector2(-d.y,d.x)*thickness*.5f;int i=vh.currentVertCount;
                vh.AddVert(a-side,color,Vector2.zero);vh.AddVert(a+side,color,Vector2.zero);vh.AddVert(b+side,color,Vector2.zero);vh.AddVert(b-side,color,Vector2.zero);
                vh.AddTriangle(i,i+1,i+2);vh.AddTriangle(i,i+2,i+3);
            }
            Vector2 Circle(float a)=>center+new Vector2(Mathf.Cos(a),Mathf.Sin(a))*r;
            for(int i=0;i<32;i++)Line(Circle(i*Mathf.PI/16),Circle((i+1)*Mathf.PI/16));
            for(int seam=-1;seam<=1;seam+=2)
                for(int i=0;i<16;i++)
                {
                    Vector2 P(float t)=>center+new Vector2(seam*r*.59f*Mathf.Sin(t*Mathf.PI),Mathf.Lerp(-r,r,t));
                    Line(P(i/16f),P((i+1)/16f));
                }
            for(int i=0;i<20;i++)
            {
                Vector2 P(float t)=>center+new Vector2(Mathf.Lerp(-r,r,t),r*.21f*Mathf.Sin(t*Mathf.PI*2));
                Line(P(i/20f),P((i+1)/20f));
            }
        }
    }
}

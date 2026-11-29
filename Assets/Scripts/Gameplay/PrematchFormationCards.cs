using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ToduStudios.WaterPolo.Hub;

namespace ToduStudios.WaterPolo
{
    internal sealed class PrematchFormationCards : IDisposable
    {
        sealed class Card
        {
            public RectTransform Rect;
            public CanvasGroup Group;
            public Image Stripe, Portrait;
            public TMP_Text Number, Role, Name, Rating;
            public Vector3 FieldPoint;
            public SwimmerIdentity Identity;
        }

        readonly RectTransform root;
        readonly Card[] cards;
        readonly Image crest;
        readonly TMP_Text heading, monogram;
        readonly CanvasGroup titleGroup;
        readonly Canvas canvas;
        static readonly Color Night=new(.035f,.074f,.124f,.97f);
        static readonly Color Pale=new(.91f,.97f,1f);
        static readonly Color Gold=new(.96f,.76f,.31f);
        public int Count => cards.Length;

        public PrematchFormationCards(RectTransform parent,TMP_FontAsset font,int count)
        {
            root=Rect("Prematch formation cards",parent,Vector2.zero,Vector2.one);
            canvas=root.GetComponentInParent<Canvas>();
            root.SetAsFirstSibling();
            var title=Rect("Formation heading",root,new Vector2(.50f,.91f),new Vector2(.50f,.91f));
            title.sizeDelta=new Vector2(389,56);
            Fill(title,Night);
            titleGroup=title.gameObject.AddComponent<CanvasGroup>();
            crest=Fill(Rect("Team crest",title,new Vector2(.046f,.16f),new Vector2(.17f,.84f)),Color.white);
            crest.preserveAspect=true;
            monogram=Text(title,"Team emblem",font,new Vector2(.035f,.10f),new Vector2(.17f,.91f),30,TextAlignmentOptions.Center);
            heading=Text(title,"Team and formation",font,new Vector2(.20f,.1f),new Vector2(.96f,.90f),26,TextAlignmentOptions.Left);
            cards=new Card[count];
            for(int i=0;i<count;i++)
            {
                var card=Rect("Starting athlete "+(i+1),root,new Vector2(.5f,.5f),new Vector2(.5f,.5f));
                card.sizeDelta=new Vector2(128,101);
                Fill(card,Night);
                Fill(Rect("Portrait field",card,new Vector2(.018f,.25f),new Vector2(.982f,.957f)),new Color(.080f,.14f,.22f,1));
                var slot=Fill(Rect("Portrait",card,new Vector2(.17f,.28f),new Vector2(.83f,.86f)),Color.white);
                slot.preserveAspect=true;
                cards[i]=new Card
                {
                    Rect=card,Group=card.gameObject.AddComponent<CanvasGroup>(),
                    Portrait=slot, Stripe=Fill(Rect("Team band",card,new Vector2(0,.956f),Vector2.one),Gold),
                    Role=Text(card,"Position",font,new Vector2(.045f,.74f),new Vector2(.60f,.95f),16,TextAlignmentOptions.Left),
                    Rating=Text(card,"Rating",font,new Vector2(.60f,.74f),new Vector2(.94f,.95f),16,TextAlignmentOptions.Right),
                    Number=Text(card,"Cap",font,new Vector2(.06f,.27f),new Vector2(.94f,.81f),38,TextAlignmentOptions.Center),
                    Name=Text(card,"Player name",font,new Vector2(.055f,.029f),new Vector2(.945f,.24f),16,TextAlignmentOptions.Center)
                };
            }
        }

        public void Bind(PrematchCast cast,PrototypeMatch match,PrototypeTeam side,PrematchTeamIdentity team)
        {
            heading.text=team.displayName+"   /   STARTING SEVEN";
            crest.enabled=team.crest!=null;
            crest.sprite=team.crest;
            monogram.enabled=team.crest==null;
            monogram.text=team.emblem;
            monogram.color=Color.Lerp(team.accent,Color.white,.25f);
            var lineup=cast.StartingLine(side);
            var tactics=match.Team(side);
            var field=cast.Aquatic.Venue;
            Vector3 attack=tactics.AttackDirection;
            Vector3 lateral=Vector3.Cross(Vector3.up,attack);
            var progression=HubApplication.Instance?.Progression;
            var profile=progression?.Snapshot;
            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                var actor=lineup[i];
                var p=card.Identity=actor.Identity;
                bool keeper=!p.IsFieldPlayer;
                var def=progression?.Catalog?.Player(p.CollectionDefinitionId);
                var owned=def!=null ? profile?.collection.Find(a=>a.playerId==p.CollectionDefinitionId) : null;
                card.Role.text=(keeper?"GK":ShortRole(p.FieldPosition))+(actor.Captain?"  C":"")+
                    (def?.portrait!=null?$"  {p.CapNumber:00}":string.Empty);
                card.Number.text=p.CapNumber.ToString("00");
                card.Number.color=Color.Lerp(team.accent,Pale,.48f);
                card.Number.enabled=def?.portrait==null;
                card.Portrait.enabled=def?.portrait!=null;
                card.Portrait.sprite=def?.portrait;
                card.Name.text=string.IsNullOrWhiteSpace(actor.DisplayName)?(keeper?"GOALKEEPER":RoleName(p.FieldPosition)):actor.DisplayName;
                card.Rating.text=def!=null ? def.Overall(owned?.level??1).ToString() : string.Empty;
                card.Rating.color=Gold;
                card.Stripe.color=actor.Captain ? Gold : team.accent;
                Vector2 tactical=keeper ? new Vector2(0,-field.FieldHalfLength*.80f) : tactics.PresentationFormation(p.FieldPosition);
                float distance=keeper?tactical.y:Mathf.Lerp(-field.FieldHalfLength*.47f,field.FieldHalfLength*.62f,
                    Mathf.InverseLerp(3.5f,11f,tactical.y));
                // Give adjacent roles room for their projected cards while retaining tactical order.
                card.FieldPoint=field.FieldCenter+attack*distance+lateral*Mathf.Clamp(tactical.x*1.17f,-field.FieldHalfWidth*.85f,field.FieldHalfWidth*.85f);
            }
        }

        public void Present(Camera lens,float time,float duration)
        {
            float outro=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(duration-.43f,duration,time));
            titleGroup.alpha=Mathf.SmoothStep(0f,1f,time/.30f)*(1f-outro);
            float size=Mathf.Clamp(Mathf.Min(root.rect.width/1110f,root.rect.height/690f),.54f,1.22f);
            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                float fade=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.095f*i,.095f*i+.32f,time));
                var screen=lens.WorldToScreenPoint(card.FieldPoint);
                var uiCamera=canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera;
                RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,uiCamera,out var point);
                float x=Mathf.Clamp(point.x,root.rect.xMin+74*size,root.rect.xMax-74*size);
                float y=Mathf.Clamp(point.y,root.rect.yMin+147*size,root.rect.yMax-104*size);
                card.Rect.anchoredPosition=new Vector2(x,y-20f*(1f-fade)+12f*outro);
                card.Rect.localScale=Vector3.one*(size*Mathf.Lerp(.84f,1f,fade));
                card.Group.alpha=fade*(1f-outro);
            }
        }

        static string ShortRole(FieldPositionRole role) => role switch
        {
            FieldPositionRole.CentreForward=>"CF",FieldPositionRole.CentreBack=>"CB",
            FieldPositionRole.LeftWing=>"LW",FieldPositionRole.RightWing=>"RW",
            FieldPositionRole.LeftFlat=>"LF",_=>"RF"
        };

        static string RoleName(FieldPositionRole role) => role switch
        {
            FieldPositionRole.CentreForward=>"CENTRE FORWARD",FieldPositionRole.CentreBack=>"CENTRE BACK",
            FieldPositionRole.LeftWing=>"LEFT WING",FieldPositionRole.RightWing=>"RIGHT WING",
            FieldPositionRole.LeftFlat=>"LEFT FLAT",_=>"RIGHT FLAT"
        };

        static RectTransform Rect(string name,RectTransform parent,Vector2 min,Vector2 max)
        {
            var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            t.SetParent(parent,false);
            t.anchorMin=min;t.anchorMax=max;t.offsetMin=t.offsetMax=Vector2.zero;
            return t;
        }

        static Image Fill(RectTransform rect,Color color)
        {
            var image=rect.gameObject.AddComponent<Image>();
            image.color=color;
            image.raycastTarget=false;
            return image;
        }

        static TMP_Text Text(RectTransform parent,string name,TMP_FontAsset font,Vector2 min,Vector2 max,int size,TextAlignmentOptions align)
        {
            var label=Rect(name,parent,min,max).gameObject.AddComponent<TextMeshProUGUI>();
            label.font=font;
            label.fontSize=size;
            label.fontStyle=FontStyles.Bold;
            label.alignment=align;
            label.color=Pale;
            label.enableAutoSizing=true;
            label.fontSizeMin=size*.67f;
            label.fontSizeMax=size;
            label.textWrappingMode=TextWrappingModes.NoWrap;
            label.overflowMode=TextOverflowModes.Truncate;
            label.raycastTarget=false;
            return label;
        }

        public void Dispose()
        {
            if(root==null) return;
            root.gameObject.SetActive(false);
            UnityEngine.Object.Destroy(root.gameObject);
        }
    }
}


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
            public Canvas Canvas;
            public CanvasGroup Group;
            public FormationCardPlate Plate;
            public Image Portrait;
            public TMP_Text Number, Role, Name, Rating;
            public Vector3 FieldPoint;
            public int GroupIndex;
            public SwimmerIdentity Identity;
        }

        readonly RectTransform root;
        readonly Card[] cards;
        readonly Image crest;
        readonly TMP_Text heading, monogram;
        readonly CanvasGroup titleGroup;
        readonly Transform world;
        readonly Material cardMaterial, letterMaterial;
        Vector3 center, direction, across;
        static readonly Color Night=new(.035f,.074f,.124f,.97f);
        static readonly Color Pale=new(.91f,.97f,1f);
        static readonly Color Gold=new(.96f,.76f,.31f);
        public int Count => cards.Length;
        public int VisibleCount {get;private set;}

        public PrematchFormationCards(RectTransform parent,TMP_FontAsset font,int count)
        {
            root=Rect("Prematch formation cards",parent,Vector2.zero,Vector2.one);
            world=new GameObject("Starting-seven world cards").transform;
            // Both pool passes are transparent. Draw the upright UI after those passes while
            // retaining world depth testing against the opaque stadium and athletes.
            cardMaterial=new Material(Graphic.defaultGraphicMaterial) { renderQueue=3110 };
            letterMaterial=new Material(font.material) { renderQueue=3110 };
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
                var card=new GameObject("Starting athlete "+(i+1),typeof(RectTransform),typeof(Canvas)).GetComponent<RectTransform>();
                card.SetParent(world,false);
                card.sizeDelta=new Vector2(160,206);
                card.pivot=new Vector2(.5f,0f);
                var surface=card.GetComponent<Canvas>();
                surface.renderMode=RenderMode.WorldSpace;
                var plate=Rect("Card silhouette",card,Vector2.zero,Vector2.one).gameObject.AddComponent<FormationCardPlate>();
                plate.raycastTarget=false;
                plate.material=cardMaterial;
                var slot=Fill(Rect("Portrait",card,new Vector2(.14f,.29f),new Vector2(.86f,.76f)),Color.white);
                slot.preserveAspect=true;
                slot.material=cardMaterial;
                cards[i]=new Card
                {
                    Rect=card,Canvas=surface,Group=card.gameObject.AddComponent<CanvasGroup>(),Plate=plate,
                    Portrait=slot,
                    Role=Text(card,"Position",font,new Vector2(.10f,.765f),new Vector2(.64f,.935f),25,TextAlignmentOptions.Left),
                    Rating=Text(card,"Rating",font,new Vector2(.63f,.75f),new Vector2(.90f,.94f),31,TextAlignmentOptions.Right),
                    Number=Text(card,"Cap",font,new Vector2(.10f,.29f),new Vector2(.90f,.74f),56,TextAlignmentOptions.Center),
                    Name=Text(card,"Player name",font,new Vector2(.085f,.14f),new Vector2(.915f,.29f),20,TextAlignmentOptions.Center)
                };
                var built=cards[i];
                built.Role.fontSharedMaterial=built.Rating.fontSharedMaterial=built.Number.fontSharedMaterial=built.Name.fontSharedMaterial=letterMaterial;
                built.Group.alpha=0f;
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
            center=field.FieldCenter;
            direction=tactics.AttackDirection;
            across=Vector3.Cross(Vector3.up,direction);
            var progression=HubApplication.Instance?.Progression;
            var profile=progression?.Snapshot;
            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                var actor=lineup[i];
                var p=card.Identity=actor.Identity;
                bool keeper=!p.IsFieldPlayer;
                card.GroupIndex=keeper ? 0 : p.FieldPosition switch
                {
                    FieldPositionRole.CentreBack => 1,
                    FieldPositionRole.LeftFlat or FieldPositionRole.RightFlat => 2,
                    FieldPositionRole.LeftWing or FieldPositionRole.RightWing => 3,
                    _ => 4
                };
                var (def, level)=match.Rules.StartingAthleteCard(p);
                if(def==null)
                {
                    def=progression?.Catalog?.Player(p.CollectionDefinitionId);
                    level=def!=null ? profile?.collection.Find(a=>a.playerId==p.CollectionDefinitionId)?.level??1 : 1;
                }
                card.Role.text=(keeper?"GK":ShortRole(p.FieldPosition))+(actor.Captain?"  C":"")+
                    (def?.portrait!=null?$"  {p.CapNumber:00}":string.Empty);
                card.Number.text=p.CapNumber.ToString("00");
                card.Number.color=Color.Lerp(team.accent,Pale,.48f);
                card.Number.enabled=def?.portrait==null;
                card.Portrait.enabled=def?.portrait!=null;
                card.Portrait.sprite=def?.portrait;
                card.Name.text=def?.name ?? (keeper?"GOALKEEPER":RoleName(p.FieldPosition));
                card.Rating.text=def!=null ? def.Overall(level).ToString() : string.Empty;
                card.Rating.color=Gold;
                card.Plate.Configure(team.accent,keeper || actor.Captain ? Gold : Color.Lerp(team.accent,Pale,.44f));
                Vector2 tactical=keeper ? Vector2.zero : tactics.PresentationFormation(p.FieldPosition);
                // Widen the depth of the same role layout for perspective readability.
                float distance=keeper ? -field.FieldHalfLength*.86f : Mathf.Lerp(-field.FieldHalfLength*.28f,
                    field.FieldHalfLength*.81f,Mathf.InverseLerp(1f,8.5f,tactical.y));
                float spread=Mathf.Lerp(1.02f,1.29f,Mathf.InverseLerp(4f,7f,Mathf.Abs(tactical.x)));
                float lateral=Mathf.Clamp(tactical.x*spread,-field.FieldHalfWidth*.93f,field.FieldHalfWidth*.93f);
                card.FieldPoint=center+direction*distance+across*lateral;
                card.Group.alpha=0f;
            }
        }

        public void Present(Camera lens,float time,float duration)
        {
            float glide=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.12f,duration*.71f,time));
            float compact=1f-Mathf.InverseLerp(1.32f,1.72f,lens.aspect);
            VisibleCount=0;
            Vector3 eye=center-direction*Mathf.Lerp(20.1f,23.45f,glide)+across*Mathf.Lerp(4.2f,.32f,glide)+Vector3.up*Mathf.Lerp(6.55f,14.35f,glide);
            Vector3 look=center+direction*Mathf.Lerp(-9.3f,.40f,glide)+Vector3.up*Mathf.Lerp(2.05f,1.05f,glide);
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));
            lens.fieldOfView=44f+5f*compact;
            float outro=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(duration-.43f,duration,time));
            titleGroup.alpha=Mathf.SmoothStep(0f,1f,time/.30f)*(1f-outro);
            for(int i=0;i<cards.Length;i++)
            {
                var card=cards[i];
                float start=card.GroupIndex*duration*.143f;
                float fade=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(start,start+.36f,time));
                if(fade>.5f && outro<.5f) VisibleCount++;
                Vector3 point=card.FieldPoint+Vector3.up*(Mathf.Lerp(.20f,.66f,fade)-.24f*outro);
                Vector3 facing=Vector3.ProjectOnPlane(point-eye,Vector3.up);
                card.Canvas.worldCamera=lens;
                card.Rect.SetPositionAndRotation(point,Quaternion.LookRotation(facing));
                card.Rect.localScale=Vector3.one*(.0169f*Mathf.Lerp(.87f,1f,fade));
                card.Group.alpha=fade*(1f-outro);
            }
        }

        public void SetVisible(bool value) => world.gameObject.SetActive(value);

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
            if (root != null)
            {
                root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(root.gameObject);
            }
            if (world != null)
            {
                world.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(world.gameObject);
            }
            UnityEngine.Object.Destroy(cardMaterial);
            UnityEngine.Object.Destroy(letterMaterial);
        }
    }
}


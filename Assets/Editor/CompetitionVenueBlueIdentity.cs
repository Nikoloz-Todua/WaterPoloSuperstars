using System;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public sealed partial class CompetitionVenueSetup
    {
        const string BlueVenue = "Aquatic Series Blue Competition Identity";
        Material competitionBlue, technicalBlue, concourseBlue, entranceBlue, wetBlue;
        Material portalStone, portalMetal, portalLight, portalImpact;
        Texture2D graphicAtlas;

        [MenuItem("Tools/Water Polo/Arena/Apply Blue Competition Identity (33A.7B.2)")]
        public static void ApplyBlueIdentity()
        {
            var scene = SceneManager.GetActiveScene();
            if(scene.path != ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");
            var venue=Required(RootName);
            if(venue.Find(BlueVenue)!=null) return;
            new CompetitionVenueSetup().BuildBlueIdentity(scene,venue);
        }

        [MenuItem("Tools/Water Polo/Arena/Refresh Aquatic Series Banner Artwork")]
        public static void RefreshBannerArtwork()
        {
            var scene=SceneManager.GetActiveScene();
            if(scene.path!=ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");
            if(Required(RootName).Find(BlueVenue)==null)
                throw new InvalidOperationException("Apply the Blue Competition Identity first.");

            var setup=new CompetitionVenueSetup();
            foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(Assets))
                if(asset!=null) setup.stored[asset.name]=asset;
            var atlas=setup.Save(GeometricAtlas());
            var shader=Shader.Find("Water Polo/Aquatic Series Graphics");
            foreach(var asset in setup.stored.Values)
            {
                if(asset is not Material material || material.shader!=shader) continue;
                ApplyGraphicPalette(material,atlas);
                EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();
        }

        static void ApplyGraphicPalette(Material material,Texture2D atlas)
        {
            material.SetTexture("_Artwork",atlas);
            material.SetColor("_BaseColor",new Color(.012f,.038f,.28f));
            material.SetColor("_Royal",new Color(.028f,.31f,.88f));
            material.SetColor("_Aqua",new Color(.15f,.76f,1f));
        }

        void BuildBlueIdentity(Scene scene,Transform venue)
        {
            var entrance=Required("E Athlete Entrance and Anthem Presentation");
            var bands=Required("G Inter Tier Digital Ribbons");
            var display=Object.FindAnyObjectByType<ArenaEventDisplay>();
            var perimeter=venue.Find("Perimeter identity and sponsor faces");
            var formerGallery=venue.Find("Twin walkout galleries");
            if(display==null || perimeter==null || formerGallery==null)
                throw new InvalidOperationException("Apply the Aquatic Series venue before applying the blue identity.");

            font=display.primaryClock.font;
            glyphs=display.primaryClock.fontSharedMaterial;
            foreach(var asset in AssetDatabase.LoadAllAssetsAtPath(Assets))
                if(asset!=null) stored[asset.name]=asset;

            root=Child(venue,BlueVenue);
            var grain=Save(SportsFloorTexture());
            competitionBlue=Lit("Competition cobalt resilient deck","Competition Polymer",new Color(.16f,.48f,.88f),.16f,grain,new Vector2(.62f,.62f));
            wetBlue=Lit("Wet-side marine blue","Competition Polymer",new Color(.18f,.45f,.75f),.21f,grain,new Vector2(.62f,.62f));
            technicalBlue=Lit("Technical indigo rubber","Competition Polymer",new Color(.16f,.255f,.40f),.14f,grain,new Vector2(.82f,.82f));
            entranceBlue=Lit("Backstage blue aggregate","Competition Polymer",new Color(.12f,.245f,.44f),.13f,grain,new Vector2(.67f,.67f));
            concourseBlue=Lit("Muted concourse paving","Competition Polymer",new Color(.245f,.30f,.37f),.17f,grain,new Vector2(.48f,.48f));
            portalStone=Lit("Portal ceramic liner","Competition Polymer",new Color(.41f,.50f,.58f),.21f);
            portalMetal=Lit("Satin cobalt portal frames","Competition Polymer",new Color(.10f,.20f,.35f),.30f);
            portalImpact=Lit("Midnight wall protection","Competition Polymer",new Color(.065f,.125f,.21f),.20f);
            portalLight=Lit("Neutral recessed diffusers","Competition Polymer",new Color(.73f,.86f,.96f),.27f);
            portalLight.EnableKeyword("_EMISSION");
            portalLight.SetColor("_EmissionColor",new Color(.49f,.66f,.83f));

            graphicAtlas=Save(GeometricAtlas());
            ApplyBlueFloor(venue,entrance);
            ApplyGraphicZones(venue,bands,perimeter);
            RebuildPortals(entrance,formerGallery);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Blue competition identity did not save.");
        }

        void ApplyBlueFloor(Transform venue,Transform entrance)
        {
            SetFinish(Required("C Competition Deck Circulation and Coping"),"Textured cool porcelain",concourseBlue);
            var flush=Required("Flush competition deck circulation");
            SetFinish(flush,"Concourse slate",competitionBlue);
            SetFinish(flush,"Pale aggregate",wetBlue);
            var deck=new Parts(this,Child(root,"Competition deck surface"));
            foreach(int side in new[]{-1,1})
            {
                deck.Floor(competitionBlue,new Vector3(side*16.68f,.705f,0),6.92f,51.40f);
                deck.Floor(competitionBlue,new Vector3(0,.705f,side*27.09f),40.28f,2.78f);
            }
            deck.Save();
            foreach(var r in Object.FindObjectsByType<MeshRenderer>())
            {
                if(r.name is "East Platform Non Slip Walking Deck" or "West Platform Non Slip Walking Deck")
                    r.sharedMaterial=technicalBlue;
            }
            foreach(var name in new[]{"South squad facility","North squad facility","Four position competition desk",
                "South compact broadcast position","North compact broadcast position","Deck joints stanchions and concourse thresholds"})
                SetFinish(venue.Find(name),"Speckled rubber flooring",technicalBlue);
            SetFinish(entrance,"Navy Event Rubber",entranceBlue);
        }

        static void SetFinish(Transform group,string current,Material finish)
        {
            if(group==null) return;
            foreach(var r in group.GetComponentsInChildren<MeshRenderer>())
                if(r.sharedMaterial!=null && r.sharedMaterial.name==current) r.sharedMaterial=finish;
        }

        Material Graphic(string title,int motion,float hold,float duration,float offset,int design,float strength,bool goals=false)
        {
            var m=new Material(Shader.Find("Water Polo/Aquatic Series Graphics")){name=title};
            ApplyGraphicPalette(m,graphicAtlas);
            m.SetVector("_Schedule",new Vector4(hold,duration,offset,design));
            m.SetFloat("_Motion",motion);
            m.SetFloat("_Strength",strength);
            m.SetFloat("_Goal",goals ? 1 : 0);
            return Save(m);
        }

        void ApplyGraphicZones(Transform venue,Transform bands,Transform perimeter)
        {
            var east=Graphic("East perimeter horizontal change",1,7.2f,1.35f,1.4f,1,.79f);
            var west=Graphic("West perimeter vertical and goal",2,8.4f,1.25f,4.1f,4,.76f,true);
            var lower=Graphic("Lower ribbon segmented change",4,8.8f,1.60f,3.7f,2,.73f);
            var upper=Graphic("Upper ribbon soft renewal",5,11.3f,1.42f,6.2f,0,.68f);
            var suite=Graphic("Squad facility geometry",0,0,1,0,4,.75f);
            var desk=Graphic("Competition desk print",0,0,1,0,2,.69f);
            var media=Graphic("Broadcast portal print",0,0,1,0,5,.64f);
            var shortWipe=Graphic("Short display geometry wipe",3,8.7f,1.15f,2.7f,3,.73f);
            foreach(var r in bands.GetComponentsInChildren<MeshRenderer>())
                if(r.sharedMaterial!=null && (r.sharedMaterial.name=="Animated Aquatic Series ribbon" ||
                    r.sharedMaterial==lower || r.sharedMaterial==upper))
                    r.sharedMaterial=r.name.Contains("Ribbon 1") ? lower : upper;

            Hide(perimeter.Find("Poolside continuous geometric artwork"));
            var group=Child(root,"Perimeter panels");
            foreach(int side in new[]{-1,1})
            {
                var mesh=new ChampionshipArenaMesh();
                var spans=side>0 ? new[]{new Vector2(-26,-15.6f),new Vector2(-12.8f,12.8f),new Vector2(15.6f,26)} :
                    new[]{new Vector2(-26,-3.4f),new Vector2(3.4f,26)};
                foreach(var span in spans)
                    Panel(mesh,new Vector3(side*14.496f,1.181f,(span.x+span.y)*.5f),-side*Vector3.right,
                        span.y-span.x-.09f,.71f,new Vector2(span.x/6.1f+side*.29f,span.y/6.1f+side*.29f));
                Draw(group,side>0 ? "East perimeter" : "West perimeter",mesh,side>0 ? east : west);
            }

            foreach(var panel in venue.GetComponent<CompetitionVenueOperations>().benchPanels)
                panel.sharedMaterial=suite;
            SetFinish(venue.Find("Four position competition desk"),"Printed Aquatic Series panels",desk);
            var displayTrim=new ChampionshipArenaMesh();
            foreach(int end in new[]{-1,1})
                Panel(displayTrim,new Vector3(-41.527f,16.80f,end*7.57f),Vector3.right,.26f,6.90f,new Vector2(1.26f,1.31f));
            Draw(group,"Main scoreboard side graphic trim",displayTrim,media);
            foreach(int end in new[]{-1,1})
            {
                var print=new ChampionshipArenaMesh();
                float y=end<0?1.12f:.90f;
                Panel(print,new Vector3(-17.645f,y-.045f,end*8.70f),Vector3.right,1.89f,.09f,new Vector2(0,1));
                Draw(group,end<0?"South broadcast fascia":"North broadcast fascia",print,media);
                var shortPanel=new ChampionshipArenaMesh();
                Panel(shortPanel,new Vector3(-14.492f,1.18f,end*8.7f),Vector3.right,2.8f,.64f,new Vector2(0,1));
                Draw(group,end<0?"South short panel":"North short panel",shortPanel,shortWipe);
            }
        }

        void RebuildPortals(Transform original,Transform formerGallery)
        {
            formerGallery.gameObject.SetActive(false);
            foreach(Transform item in original)
            {
                if(item.name=="Cinematic Entrance Fitout") Hide(item);
                if(item.name.StartsWith("E Athlete Entrance and Anthem Presentation",StringComparison.Ordinal) &&
                    !item.name.EndsWith("Navy Event Rubber",StringComparison.Ordinal) &&
                    !item.name.EndsWith("Brushed Marine Alloy",StringComparison.Ordinal))
                    Hide(item);
                if(item.GetComponent<VenueCrestDisplay>()!=null || item.name.Contains("Club Crest"))
                    Hide(item);
            }
            foreach(var text in original.GetComponentsInChildren<TMPro.TextMeshPro>(true))
                if(text.transform.position.y>4.5f) text.enabled=false;
            SetFinish(original,"Championship Gold Trim",portalMetal);

            var anchors=original.GetComponent<VenueIntroductionAnchors>();
            float front=anchors.blueEntranceRoute[1].position.z+1.34f;
            float back=front-9.50f;
            const float deckY=.724f, soffit=3.24f;
            float centre=(front+back)*.5f;
            var group=Child(root,"Backstage portals and landings");
            var b=new Parts(this,group);
            var prints=new ChampionshipArenaMesh();
            var decor=Graphic("Backstage archway print",0,0,1,0,1,.67f);

            b.Box(portalMetal,new Vector3(0,3.43f,centre),new Vector3(14.85f,.23f,front-back+.30f));
            b.Box(portalStone,new Vector3(0,3.46f,front+.13f),new Vector3(14.9f,.45f,.31f));
            b.Box(portalImpact,new Vector3(0,1.96f,centre),new Vector3(1.08f,2.52f,front-back));
            b.Bevel(portalMetal,new Vector3(0,1.95f,front+.05f),new Vector3(1.80f,2.46f,.48f),.058f);
            Panel(prints,new Vector3(0,2.08f,front+.301f),Vector3.forward,1.53f,.70f,new Vector2(0,1));

            foreach(int side in new[]{-1,1})
            {
                float x=side*3.60f;
                b.Floor(entranceBlue,new Vector3(side*3.96f,deckY,centre),6.85f,front-back+.10f);
                b.Floor(competitionBlue,new Vector3(x,.725f,front+.78f),5.65f,1.54f);
                b.Box(portalStone,new Vector3(side*7.42f,2.01f,centre),new Vector3(.22f,2.62f,front-back+.24f));
                b.Box(portalImpact,new Vector3(x,2.03f,back),new Vector3(6.67f,2.62f,.18f));
                b.Box(portalMetal,new Vector3(x,3.15f,front+.13f),new Vector3(3.45f,.29f,.42f));
                foreach(float edge in new[]{-1.70f,1.70f})
                    b.Bevel(portalMetal,new Vector3(x+edge,1.91f,front+.07f),new Vector3(.22f,2.43f,.40f),.042f);
                Label(group,side<0?"A   /   ATHLETES":"B   /   ATHLETES",
                    new Vector3(x,3.15f,front+.356f),Vector3.forward,2.3f,1.28f,Color.white);
                b.Box(portalStone,new Vector3(side*1.83f,1.88f,front-.08f),new Vector3(1.61f,2.35f,.23f));
                b.Box(portalStone,new Vector3(side*6.99f,1.88f,front-.08f),new Vector3(.66f,2.35f,.23f));
                Panel(prints,new Vector3(side*1.82f,2.10f,front+.049f),Vector3.forward,1.45f,1.98f,
                    side<0 ? new Vector2(1.43f,1.62f) : new Vector2(2.16f,2.35f));

                for(int bay=0;bay<5;bay++)
                {
                    float z=front-.92f-bay*1.86f;
                    b.Box(portalStone,new Vector3(x,soffit+.043f,z),new Vector3(5.50f,.086f,1.80f));
                    b.Box(portalImpact,new Vector3(x,soffit-.008f,z),new Vector3(2.22f,.028f,.16f));
                    b.Box(portalLight,new Vector3(x,soffit-.027f,z),new Vector3(2.05f,.016f,.074f));
                    b.Box(portalImpact,new Vector3(side*.65f,1.20f,z),new Vector3(.17f,.82f,1.76f));
                    b.Box(portalMetal,new Vector3(side*.745f,1.64f,z),new Vector3(.036f,.047f,1.79f));
                }

                // The stairs connect to the raised service landing at the outside edge of each portal.
                // The athlete centreline and the ceremony walk surfaces remain level.
                float stairX=side*6.27f, start=front-3.25f, rise=.158f, run=.30f;
                for(int step=1;step<=5;step++)
                {
                    float z=start-(step-.5f)*run;
                    b.Box(portalImpact,new Vector3(stairX,deckY+rise*step*.5f,z),new Vector3(1.33f,rise*step,run+.001f));
                    b.Box(portalMetal,new Vector3(stairX,deckY+rise*step,z+run*.40f),new Vector3(1.33f,.022f,.043f));
                }
                float landing=deckY+5*rise, stairEnd=start-5*run;
                b.Box(portalImpact,new Vector3(stairX,(deckY+landing)*.5f,stairEnd-.59f),new Vector3(1.33f,landing-deckY,1.18f));
                foreach(float railOffset in new[]{-.65f,.65f})
                {
                    float rx=stairX+railOffset;
                    var bottom=new Vector3(rx,deckY+.88f,start);
                    var top=new Vector3(rx,landing+.88f,stairEnd);
                    b.Tube(portalMetal,bottom,top,.025f);
                    b.Tube(portalMetal,top,top-Vector3.forward*1.15f,.025f);
                    b.Tube(portalMetal,bottom-Vector3.up*.88f,bottom,.019f);
                    b.Tube(portalMetal,top-Vector3.up*.88f,top,.019f);
                    b.Tube(portalMetal,top-new Vector3(0,.88f,1.06f),top-Vector3.forward*1.06f,.019f);
                }
                float doorZ=stairEnd-1.22f;
                b.Box(portalStone,new Vector3(stairX,2.21f,doorZ),new Vector3(1.66f,2.94f,.22f));
                b.Bevel(portalMetal,new Vector3(stairX,landing+.86f,doorZ+.13f),new Vector3(1.21f,1.73f,.085f),.024f);
                b.Box(portalLight,new Vector3(stairX,landing+1.52f,doorZ+.178f),new Vector3(.38f,.12f,.012f));
                b.Box(portalStone,new Vector3(stairX+side*.40f,landing+.74f,doorZ+.181f),new Vector3(.19f,.035f,.036f));
                Label(group,"SERVICE",new Vector3(stairX,landing+1.87f,doorZ+.131f),Vector3.forward,1.28f,.71f,Color.white);
                b.Box(portalMetal,new Vector3(side*5.97f,2.00f,back+.12f),new Vector3(2.55f,2.55f,.22f));
                Panel(prints,new Vector3(x,2.16f,back+.106f),Vector3.forward,2.18f,1.40f,new Vector2(3,4));
            }
            b.Save();
            Draw(group,"Portal and corridor graphics",prints,decor);
        }

        static Texture2D SportsFloorTexture()
        {
            const int size=256;
            var texture=new Texture2D(size,size,TextureFormat.RGBA32,true,true)
            {
                name="Resilient sports surface micrograin",wrapMode=TextureWrapMode.Repeat,
                filterMode=FilterMode.Trilinear,anisoLevel=4
            };
            var pixels=new Color32[size*size];
            var random=new System.Random(33722);
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float scatter=(float)random.NextDouble();
                float drift=.038f*Mathf.Sin(2*Mathf.PI*(x+y*2)/size)+.025f*Mathf.Sin(4*Mathf.PI*(y-x)/size);
                float value=.80f+drift+(scatter-.5f)*.19f;
                if(scatter>.987f) value+=.085f;
                if(y==0 || x==0) value*=.87f;
                var tone=(byte)Mathf.Clamp(Mathf.RoundToInt(value*255),0,255);
                pixels[y*size+x]=new Color32(tone,tone,tone,255);
            }
            texture.SetPixels32(pixels);
            texture.Apply(true,true);
            return texture;
        }
    }
}

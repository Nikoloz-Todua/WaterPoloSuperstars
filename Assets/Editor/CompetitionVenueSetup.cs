using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using ToduStudios.WaterPolo.WaterVisuals;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ToduStudios.WaterPolo.Editor
{
    public sealed partial class CompetitionVenueSetup
    {
        const string ScenePath = "Assets/Scenes/OlympicMatchArena.unity";
        const string Assets = "Assets/Arena/CompetitionVenue/Competition Venue.asset";
        const string RootName = "Aquatic Series Competition Venue";
        const string Rebuild = "Assets/Arena/ChampionshipRebuild/Materials/";
        string assetPath = Assets;
        readonly Dictionary<string, Object> stored = new Dictionary<string, Object>();
        Transform root;
        Material graphite, rail, porcelain, rubber, timber, blue, lamp, glass, ribbon, artwork, timing;
        CompetitionVenueOperations operations;
        TMP_FontAsset font;
        Material glyphs;

        [MenuItem("Tools/Water Polo/Arena/Apply Aquatic Series Competition Venue (33A.7B.1)")]
        public static void Apply()
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath || scene.isDirty || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Open the saved OlympicMatchArena in Edit Mode.");
            if (scene.GetRootGameObjects().Any(o => o.name == RootName)) return;
            new CompetitionVenueSetup().Build(scene);
        }

        void Build(Scene scene)
        {
            Transform entrance = Required("E Athlete Entrance and Anthem Presentation");
            Transform media = Required("Media Platforms Commentary and Officials");
            Transform perimeter = Required("Pool Level Modular Advertising with Team Gates");
            Transform bands = Required("G Inter Tier Digital Ribbons");
            var facilities = Object.FindObjectsByType<VenueTeamFacility>().OrderBy(f => f.defendedEnd).ToArray();
            var display = Object.FindAnyObjectByType<ArenaEventDisplay>();
            var originalText = display.primaryClock;
            font = originalText.font;
            glyphs = originalText.fontSharedMaterial;
            if (facilities.Length != 2 || display.match == null ||
                Shader.Find("Water Polo/Aquatic Series Graphics") == null || Shader.Find("Water Polo/Competition Timing Segments") == null)
                throw new InvalidOperationException("The production architecture or venue shaders are missing.");

            root = new GameObject(RootName).transform;
            operations = root.gameObject.AddComponent<CompetitionVenueOperations>();
            operations.match = display.match;
            operations.ball = Object.FindAnyObjectByType<BallController>();
            LoadFinishes();
            Brand(perimeter, bands, entrance);
            Entrance(entrance);
            Deck(facilities);
            BuildOperations(media);
            ChampionshipVenueSetup.RefreshSpectatorGeometry();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new InvalidOperationException("The competition venue did not save.");
        }

        void LoadFinishes()
        {
            var main = AssetDatabase.LoadAssetAtPath<ChampionshipVenueGeometry>(Assets);
            if (main == null)
            {
                main = ScriptableObject.CreateInstance<ChampionshipVenueGeometry>();
                main.name = "Competition Venue";
                AssetDatabase.CreateAsset(main, Assets);
            }
            foreach (var item in AssetDatabase.LoadAllAssetsAtPath(Assets))
                if (item != null) stored[item.name] = item;

            var grain = Save(Texture("Slip resistant porcelain", 256, false));
            var resilient = Save(Texture("Rubber aggregate", 128, true));
            graphite = Lit("Slate powdercoat", "Acoustic Midnight Panels", new Color(.15f,.20f,.24f), .33f);
            rail = Lit("Brushed stainless steel", "Brushed Marine Alloy", new Color(.63f,.67f,.69f), .43f);
            rail.SetFloat("_Metallic",.47f);
            porcelain = Lit("Textured cool porcelain", "Competition Polymer", new Color(.66f,.73f,.76f), .21f, grain, new Vector2(1.38f,1.38f));
            rubber = Lit("Speckled rubber flooring", "Navy Event Rubber", new Color(.46f,.55f,.60f), .23f, resilient, new Vector2(.89f,.89f));
            timber = Lit("Sand composite panels", "Competition Polymer", new Color(.64f,.57f,.45f), .30f, resilient, new Vector2(.9f,.8f));
            blue = Lit("Marine blue enamel", "Competition Polymer", new Color(.071f,.27f,.42f), .37f);
            lamp = Lit("Warm ceiling diffusers", "Competition Polymer", new Color(.93f,.83f,.64f), .29f);
            lamp.EnableKeyword("_EMISSION");
            lamp.SetColor("_EmissionColor",new Color(.72f,.59f,.38f));
            glass = Lit("Smoke polycarbonate", "LED Black", new Color(.028f,.047f,.057f), .44f);
            graphicAtlas = Save(GeometricAtlas());
            ribbon = Graphic("Animated Aquatic Series ribbon",1,8.2f,1.35f,0,0,.82f);
            artwork = Graphic("Printed Aquatic Series panels",0,0,1,0,1,.72f);
            timing = Save(new Material(Shader.Find("Water Polo/Competition Timing Segments")) {name="Physical match timing"});
        }

        static Texture2D Texture(string name, int size, bool rubber)
        {
            var tex = new Texture2D(size,size,TextureFormat.RGBA32,true) {name=name, wrapMode=TextureWrapMode.Repeat,
                filterMode=FilterMode.Trilinear, anisoLevel=4};
            var random = new System.Random(rubber ? 33711 : 33712);
            var pixels = new Color32[size*size];
            for (int y=0; y<size; y++)
            for (int x=0; x<size; x++)
            {
                int cell=size/2;
                int tx=x%cell, ty=y%cell;
                int edge=Mathf.Min(tx,ty,cell-1-tx,cell-1-ty);
                float variance=(float)random.NextDouble();
                float tint=rubber ? .51f+.14f*variance : .76f+.075f*variance;
                if (rubber && variance>.975f) tint+=.09f;
                if (!rubber)
                {
                    tint += ((x/cell + 2*(y/cell))%3-1)*.023f;
                    if (edge==0) tint*=.77f;
                    else if (edge==1) tint*=.94f;
                }
                pixels[y*size+x]=new Color(tint,tint,tint,1);
            }
            tex.SetPixels32(pixels);
            tex.Apply(true);
            return tex;
        }

        Material Lit(string name, string source, Color tint, float smoothness, Texture2D tile=null, Vector2 scale=default)
        {
            var material=new Material(AssetDatabase.LoadAssetAtPath<Material>(Rebuild+source+".mat")){name=name};
            material.DisableKeyword("_EMISSION");
            material.SetColor("_EmissionColor",Color.black);
            material.SetColor("_BaseColor",tint);
            material.SetFloat("_Smoothness",smoothness);
            if(tile!=null)
            {
                material.SetTexture("_BaseMap",tile);
                material.SetTextureScale("_BaseMap",scale);
                material.SetTexture("_BumpMap",null);
                material.DisableKeyword("_NORMALMAP");
            }
            return Save(material);
        }

        T Save<T>(T value) where T:Object
        {
            if (stored.TryGetValue(value.name,out var existing))
            {
                EditorUtility.CopySerialized(value,existing);
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(value);
                return (T)existing;
            }
            AssetDatabase.AddObjectToAsset(value,assetPath);
            stored.Add(value.name,value);
            return value;
        }

        static Transform Required(string name) =>
            (GameObject.Find(name) ?? throw new InvalidOperationException("Missing venue group " + name)).transform;

        static Transform Child(Transform parent, string name)
        {
            var obj=new GameObject(name);
            obj.transform.SetParent(parent,false);
            return obj.transform;
        }

        MeshRenderer Draw(Transform parent, string label, ChampionshipArenaMesh builder, Material material, bool updateExisting = false)
        {
            var mesh = Save(builder.Mesh(label));
            var existing = updateExisting ? parent.Find(label) : null;
            if (existing != null)
            {
                existing.GetComponent<MeshFilter>().sharedMesh = mesh;
                return existing.GetComponent<MeshRenderer>();
            }
            var obj=Child(parent,label);
            obj.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=obj.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=material;
            r.shadowCastingMode=ShadowCastingMode.Off;
            r.receiveShadows=true;
            return r;
        }

        sealed class Parts
        {
            readonly CompetitionVenueSetup owner;
            readonly Transform root;
            readonly Dictionary<Material,ChampionshipArenaMesh> groups=new Dictionary<Material,ChampionshipArenaMesh>();
            public Parts(CompetitionVenueSetup owner, Transform root) { this.owner=owner; this.root=root; }

            public ChampionshipArenaMesh Part(Material m)
            {
                if(!groups.TryGetValue(m,out var mesh)) groups.Add(m,mesh=new ChampionshipArenaMesh());
                return mesh;
            }
            public void Box(Material m,Vector3 p,Vector3 size,Quaternion q=default) => Part(m).Box(p,size,q);
            public void Bevel(Material m,Vector3 p,Vector3 size,float radius=.025f,Quaternion q=default) => Part(m).Bevel(p,size,radius,q);
            public void Tube(Material m,Vector3 a,Vector3 b,float radius,int sides=7) => Part(m).Tube(a,b,radius,sides);

            public void Floor(Material m,Vector3 p,float x,float z)
            {
                var a=p-new Vector3(x*.5f,0,z*.5f);
                Part(m).Face(a,a+Vector3.right*x,a+new Vector3(x,0,z),a+Vector3.forward*z,Vector3.up);
            }

            public void Save(bool updateExisting = false)
            {
                foreach (var pair in groups)
                    owner.Draw(root, root.name + " - " + pair.Key.name, pair.Value, pair.Key, updateExisting);
            }
        }

        static void Panel(ChampionshipArenaMesh mesh, Vector3 center, Vector3 front, float width, float height, Vector2 u)
        {
            Vector3 dx=Vector3.Cross(Vector3.up,front).normalized*width*.5f, dy=Vector3.up*height*.5f;
            mesh.Face(center-dx-dy,center+dx-dy,center+dx+dy,center-dx+dy,front,
                new Vector2(u.x,0),new Vector2(u.y,0),new Vector2(u.y,1),new Vector2(u.x,1));
        }

        TMP_Text Label(Transform parent,string wording,Vector3 position,Vector3 front,float width,float size,Color color)
        {
            var obj=Child(parent,wording);
            obj.localPosition=position;
            obj.localRotation=Quaternion.LookRotation(-front);
            var text=obj.gameObject.AddComponent<TextMeshPro>();
            text.font=font; text.fontSharedMaterial=glyphs;
            text.text=wording; text.fontSize=size; text.alignment=TextAlignmentOptions.Center;
            text.textWrappingMode=TextWrappingModes.NoWrap;
            text.rectTransform.sizeDelta=new Vector2(width,Mathf.Max(.09f,size*.17f));
            text.color=color;
            return text;
        }

        static void Hide(Transform t)
        {
            foreach(var r in t.GetComponentsInChildren<Renderer>(true))
                if(r.enabled) { r.enabled=false; EditorUtility.SetDirty(r); }
        }

        void Brand(Transform perimeter,Transform bands,Transform entrance)
        {
            foreach(var text in Object.FindObjectsByType<TextMeshPro>(FindObjectsInactive.Include))
            {
                if(!text.enabled || !text.gameObject.activeInHierarchy) continue;
                string label=text.text.Replace("\n"," ").Replace("  "," ").Trim();
                bool repeated=label=="WATER POLO SUPERSTARS" || label=="CHAMPIONSHIP NIGHT" || label.Contains("/ TEAM FACILITY");
                bool scoped=text.transform.IsChildOf(perimeter)||text.transform.IsChildOf(bands)||text.transform.IsChildOf(entrance) ||
                    text.transform.GetComponentInParent<VenueTeamFacility>()!=null ||
                    text.transform.parent.name.Contains("Perimeter") || text.transform.parent.name.Contains("Backdrop");
                if(repeated&&scoped) Hide(text.transform);
            }
            foreach(var r in bands.GetComponentsInChildren<MeshRenderer>())
                if(r.sharedMaterial != null && r.sharedMaterial.name=="Replaceable Ribbon Graphics")
                { r.sharedMaterial=ribbon; EditorUtility.SetDirty(r); }

            var group=Child(root,"Perimeter identity and sponsor faces");
            var mesh=new ChampionshipArenaMesh();
            foreach(int side in new[]{-1,1})
            {
                var spans=side>0?new[]{new Vector2(-26,-15.6f),new Vector2(-12.8f,12.8f),new Vector2(15.6f,26)}:
                    new[]{new Vector2(-26,-3.4f),new Vector2(3.4f,26)};
                Vector3 front=-side*Vector3.right;
                foreach(var span in spans)
                {
                    float z=(span.x+span.y)*.5f;
                    Panel(mesh,new Vector3(side*14.496f,1.181f,z),front,span.y-span.x-.09f,.71f,
                        new Vector2(span.x/8+side*.29f,span.y/8+side*.29f));
                }
                foreach(var sign in side==1?new[]{("AQUATIC SERIES",0f),("ToduStudios",20.7f)}:
                    new[]{("PELAGIC EQUIPMENT",-17.0f),("AQUATIC SERIES",-8.3f),("TIDELINE SPORT",16f)})
                {
                    var p=new Vector3(side*14.482f,1.18f,sign.Item2);
                    var backing=new ChampionshipArenaMesh();
                    Panel(backing,p,front,3.6f,.43f,new Vector2(0,1));
                    Draw(group,sign.Item1+" deck plaque "+side,backing,graphite);
                    Label(group,sign.Item1,p+front*.008f,front,3.4f,2.12f,new Color(.90f,.94f,.88f));
                }
            }
            Draw(group,"Poolside continuous geometric artwork",mesh,ribbon);
        }

        void Entrance(Transform original)
        {
            var anchors=original.GetComponent<VenueIntroductionAnchors>();
            var old=original.Find("Cinematic Entrance Fitout");
            if(old!=null) Hide(old);
            float threshold=anchors.blueEntranceRoute[1].position.z+1.34f;
            float spawnZ=Mathf.Min(anchors.blueEntranceRoute[0].position.z,anchors.whiteEntranceRoute[0].position.z);
            float serviceZ=spawnZ-1.46f;
            float corridorDepth=threshold-serviceZ;
            float corridorCentre=(threshold+serviceZ)*.5f;
            var group=Child(root,"Twin walkout galleries");
            var b=new Parts(this,group);
            var prints=new ChampionshipArenaMesh();
            b.Box(graphite,new Vector3(0,4.02f,corridorCentre),new Vector3(13.95f,.24f,corridorDepth+.25f));
            b.Bevel(rail,new Vector3(0,3.42f,threshold),new Vector3(14.1f,.38f,.51f),.05f);
            b.Box(graphite,new Vector3(0,3.73f,threshold+.08f),new Vector3(14.1f,.31f,.40f));
            b.Box(lamp,new Vector3(0,3.22f,threshold+.09f),new Vector3(13.8f,.028f,.055f));
            b.Box(graphite,new Vector3(0,2.0f,corridorCentre-.12f),new Vector3(.42f,2.60f,corridorDepth-.24f));
            b.Bevel(rail,new Vector3(0,1.99f,threshold),new Vector3(.68f,2.56f,.50f),.065f);

            foreach(int side in new[]{-1,1})
            {
                float x=side*3.6f;
                b.Floor(rubber,new Vector3(x,.707f,corridorCentre),6.55f,corridorDepth+.23f);
                b.Floor(porcelain,new Vector3(x,.723f,threshold+1.1f),6.3f,2.7f);
                b.Box(porcelain,new Vector3(side*6.83f,2.04f,corridorCentre),new Vector3(.26f,2.61f,corridorDepth+.10f));
                b.Bevel(rail,new Vector3(side*6.83f,1.99f,threshold),new Vector3(.53f,2.60f,.57f),.05f);
                b.Box(timber,new Vector3(x,2.05f,serviceZ),new Vector3(6.45f,2.67f,.14f));
                b.Box(graphite,new Vector3(x-.55f*side,1.82f,serviceZ+.14f),new Vector3(2.46f,2.24f,.12f));
                b.Bevel(rail,new Vector3(x-.55f*side,2.85f,serviceZ+.25f),new Vector3(2.54f,.095f,.10f));
                b.Box(blue,new Vector3(x-.55f*side,2.02f,serviceZ+.235f),new Vector3(2.20f,1.70f,.037f));
                b.Box(rail,new Vector3(x-.83f*side,1.59f,serviceZ+.273f),new Vector3(.34f,.037f,.048f));
                Panel(prints,new Vector3(x+1.78f*side,2.25f,serviceZ+.10f),Vector3.forward,1.55f,1.34f,new Vector2(0,1));
                Label(group,side<0?"PLAYER ACCESS  A":"PLAYER ACCESS  B",new Vector3(x,3.45f,threshold+.275f),Vector3.forward,5.6f,2.45f,Color.white);
                Label(group,"SERVICE",new Vector3(x-.55f*side,2.65f,serviceZ+.285f),Vector3.forward,2.1f,1.40f,Color.white);
                for(int bay=0;bay<6;bay++)
                {
                    float z=threshold-.8f-1.93f*bay;
                    b.Box(timber,new Vector3(side*6.66f,1.23f,z),new Vector3(.095f,.88f,1.77f));
                    b.Box(graphite,new Vector3(side*.25f,1.13f,z),new Vector3(.11f,.66f,1.77f));
                    b.Box(rail,new Vector3(side*6.58f,1.81f,z),new Vector3(.096f,.087f,1.78f));
                    b.Box(blue,new Vector3(side*.29f,2.37f,z),new Vector3(.12f,1.15f,1.64f));
                    b.Box(rail,new Vector3(side*6.62f,2.04f,z-.88f),new Vector3(.22f,2.6f,.091f));
                    b.Box(porcelain,new Vector3(x,3.64f,z),new Vector3(5.9f,.10f,1.80f));
                    b.Box(graphite,new Vector3(x,3.58f,z+.87f),new Vector3(5.87f,.029f,.064f));
                    b.Box(lamp,new Vector3(x,3.58f,z-.33f),new Vector3(1.79f,.018f,.12f));
                    b.Box(blue,new Vector3(x-side*1.52f,.716f,z),new Vector3(.06f,.014f,1.77f));
                    if(bay==1 || bay==3)
                        Panel(prints,new Vector3(side*6.601f,2.44f,z),-side*Vector3.right,1.60f,.74f,new Vector2(bay*.35f,bay*.35f+1));
                }
                foreach(float z in new[]{threshold-2.3f,threshold-7.0f})
                for(int i=0;i<5;i++)
                    b.Box(graphite,new Vector3(side*6.688f,2.95f+.044f*i,z),new Vector3(.016f,.018f,.63f));
            }
            b.Save();
            Draw(group,"Tunnel inset graphics",prints,artwork);
        }

        void Deck(VenueTeamFacility[] facilities)
        {
            var deck=Required("C Competition Deck Circulation and Coping");
            foreach(var r in deck.GetComponentsInChildren<MeshRenderer>())
                if(r.name.EndsWith("Navy Event Rubber",StringComparison.Ordinal))
                { r.sharedMaterial=porcelain;EditorUtility.SetDirty(r); }

            var deckGroup=Child(root,"Deck joints stanchions and concourse thresholds");
            var b=new Parts(this,deckGroup);
            foreach(int side in new[]{-1,1})
            {
                b.Floor(rubber,new Vector3(side*20.30f,.721f,0),1.7f,56f);
                for(int i=-5;i<=5;i++) b.Box(rail,new Vector3(side*20.3f,.730f,i*5.2f),new Vector3(1.64f,.005f,.022f));
                foreach(int end in new[]{-1,1})
                {
                    b.Floor(rubber,new Vector3(0,.710f,end*25.85f),22.5f,1.25f);
                    for(int grate=-11;grate<=11;grate++)
                    {
                        b.Box(rail,new Vector3(grate*.89f,.72f,end*25.36f),new Vector3(.84f,.012f,.158f));
                        for(int slot=0;slot<7;slot++) b.Box(graphite,new Vector3(grate*.89f+(slot-3)*.103f,.729f,end*25.36f),new Vector3(.048f,.007f,.103f));
                    }
                }
            }
            b.Save();

            operations.benches=facilities;
            operations.benchPanels=new Renderer[facilities.Length];
            for(int i=0;i<facilities.Length;i++)
            {
                var facility=facilities[i];
                int end=facility.defendedEnd;
                if(facility.teamLabel!=null) Hide(facility.teamLabel.transform);
                var group=Child(root,end<0?"South squad facility":"North squad facility");
                var detail=new Parts(this,group);
                detail.Floor(rubber,new Vector3(18.87f,.936f,end*18.41f),3.65f,7.64f);
                detail.Box(rail,new Vector3(20.625f,1.42f,end*18.2f),new Vector3(.06f,.064f,8.1f));
                detail.Box(rail,new Vector3(20.625f,2.89f,end*18.2f),new Vector3(.06f,.078f,8.1f));
                for(int j=-2;j<=2;j++)
                    detail.Box(graphite,new Vector3(20.61f,2.15f,end*18.2f+j*1.62f),new Vector3(.06f,1.43f,.028f));
                foreach(float z in new[]{end*16.6f,end*20.6f})
                {
                    detail.Bevel(graphite,new Vector3(20.19f,1.13f,z),new Vector3(.48f,.37f,.58f),.05f);
                    detail.Box(blue,new Vector3(20.19f,1.321f,z),new Vector3(.43f,.035f,.53f));
                }
                for(int seat=0;seat<9;seat++)
                {
                    float z=end*(14.9f+seat*.78f);
                    detail.Bevel(blue,new Vector3(19.104f,1.744f,z),new Vector3(.058f,.28f,.455f),.025f);
                    detail.Box(rail,new Vector3(19.142f,1.855f,z),new Vector3(.018f,.024f,.294f));
                }
                for(int k=0;k<4;k++)
                {
                    var p=new Vector3(17.15f+k*.17f,1.66f,end*22.0f);
                    detail.Tube(blue,p,p+Vector3.up*.18f,.032f);
                    detail.Tube(rail,p+Vector3.up*.175f,p+Vector3.up*.198f,.018f);
                }
                detail.Save();
                var print=new ChampionshipArenaMesh();
                Panel(print,new Vector3(20.635f,2.17f,end*18.2f),Vector3.left,8.04f,1.40f,new Vector2(0,2));
                operations.benchPanels[i]=Draw(group,group.name+" printed back wall",print,artwork);
            }
        }
    }
}
